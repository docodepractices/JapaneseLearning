using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Flashcards;

[ApiController]
[Route("api/flashcards")]
public class FlashcardsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Danh sách toàn bộ flashcard (có tìm kiếm, phân trang).</summary>
    [HttpGet]
    public async Task<PagedResult<FlashcardDto>> List(
        string? q, JlptLevel? level, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Flashcards.AsNoTracking();
        if (level is not null) query = query.Where(c => c.Vocabulary.Level == level);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var matchingIds = db.Vocabularies.Where(VocabularySearch.Matches(q)).Select(v => v.Id);
            query = query.Where(c => matchingIds.Contains(c.VocabularyId));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(FlashcardDto.Projection).ToListAsync(ct);
        return new PagedResult<FlashcardDto>(items, total, page, pageSize);
    }

    /// <summary>
    /// Thẻ để ôn: mọi thẻ còn lại đều ôn được (không có lịch). Thẻ chưa ôn lần nào trước,
    /// sau đó thẻ ôn lâu nhất (thẻ vừa chọn "Chưa nhớ" xuống cuối).
    /// </summary>
    [HttpGet("review")]
    public async Task<IReadOnlyList<FlashcardDto>> ReviewQueue(int limit = 20, CancellationToken ct = default) =>
        await db.Flashcards.AsNoTracking()
            .OrderBy(c => c.LastReviewedAt != null).ThenBy(c => c.LastReviewedAt).ThenBy(c => c.Id)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(FlashcardDto.Projection).ToListAsync(ct);

    /// <param name="tzOffsetMinutes">Độ lệch múi giờ của client so với UTC theo phút (Việt Nam = 420), để xác định "hôm nay".</param>
    [HttpGet("stats")]
    public async Task<FlashcardStatsDto> Stats(int tzOffsetMinutes = 0, CancellationToken ct = default)
    {
        var now = Now;
        var offset = TimeSpan.FromMinutes(Math.Clamp(tzOffsetMinutes, -14 * 60, 14 * 60));
        var startOfDay = DateTime.SpecifyKind((now + offset).Date - offset, DateTimeKind.Utc);
        var cards = db.Flashcards.AsNoTracking();
        return new FlashcardStatsDto(
            Total: await cards.CountAsync(ct),
            New: await cards.CountAsync(c => c.LastReviewedAt == null, ct),
            Forgotten: await cards.CountAsync(c => c.ForgotCount > 0, ct),
            ReviewedToday: await cards.CountAsync(c => c.LastReviewedAt >= startOfDay, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FlashcardDto>> Get(int id, CancellationToken ct)
    {
        var dto = await db.Flashcards.AsNoTracking().Where(c => c.Id == id)
            .Select(FlashcardDto.Projection).FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : dto;
    }

    /// <summary>Thêm từ vào bộ flashcard. Nếu đã có thì trả về thẻ hiện tại (idempotent).</summary>
    [HttpPost]
    public async Task<ActionResult<FlashcardDto>> Add(AddFlashcardRequest req, CancellationToken ct)
    {
        if (!await db.Vocabularies.AnyAsync(v => v.Id == req.VocabularyId, ct))
            return Problem($"Không tìm thấy từ vựng #{req.VocabularyId}.", statusCode: 404);

        var existingId = await db.Flashcards.Where(c => c.VocabularyId == req.VocabularyId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync(ct);
        if (existingId is not null)
            return Ok(await LoadAsync(existingId.Value, ct));

        int? sourceQuestionId = req.SourceQuestionId is { } qid && await db.Questions.AnyAsync(q => q.Id == qid, ct)
            ? qid : null;

        var now = Now;
        var card = new Flashcard
        {
            VocabularyId = req.VocabularyId,
            SourceQuestionId = sourceQuestionId,
            CreatedAt = now,
        };
        db.Flashcards.Add(card);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = card.Id }, await LoadAsync(card.Id, ct));
    }

    /// <summary>Gỡ một từ khỏi bộ flashcard (theo id thẻ). Khi ôn, chọn "Đã nhớ" cũng gọi API này.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.Flashcards.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    /// <summary>Gỡ từ khỏi bộ flashcard theo id từ vựng (tiện cho màn hình làm đề).</summary>
    [HttpDelete("by-vocabulary/{vocabularyId:int}")]
    public async Task<IActionResult> DeleteByVocabulary(int vocabularyId, CancellationToken ct)
    {
        var deleted = await db.Flashcards.Where(c => c.VocabularyId == vocabularyId).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    /// <summary>Ôn mà chưa nhớ: giữ thẻ, đếm thêm một lần, đưa xuống cuối hàng ôn.</summary>
    [HttpPost("{id:int}/forgot")]
    public async Task<ActionResult<FlashcardDto>> Forgot(int id, CancellationToken ct)
    {
        var card = await db.Flashcards.FindAsync([id], ct);
        if (card is null) return NotFound();
        card.ForgotCount++;
        card.LastReviewedAt = Now;
        await db.SaveChangesAsync(ct);
        return await LoadAsync(id, ct);
    }

    private async Task<FlashcardDto> LoadAsync(int id, CancellationToken ct) =>
        (await db.Flashcards.AsNoTracking().Where(c => c.Id == id)
            .Select(FlashcardDto.Projection).FirstAsync(ct));
}
