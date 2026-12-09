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
    public const int MatureIntervalDays = 21;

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

    /// <summary>Các thẻ đến hạn ôn (thẻ quá hạn lâu nhất trước).</summary>
    [HttpGet("due")]
    public async Task<IReadOnlyList<FlashcardDto>> Due(int limit = 20, CancellationToken ct = default)
    {
        var now = Now;
        var items = await db.Flashcards.AsNoTracking()
            .Where(c => c.DueAt <= now)
            .OrderBy(c => c.DueAt).ThenBy(c => c.Id)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(FlashcardDto.Projection).ToListAsync(ct);
        return items.Select(c => c.WithPreviews(now)).ToList();
    }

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
            DueNow: await cards.CountAsync(c => c.DueAt <= now, ct),
            New: await cards.CountAsync(c => c.LastReviewedAt == null, ct),
            Learning: await cards.CountAsync(c => c.LastReviewedAt != null && c.IntervalDays < MatureIntervalDays, ct),
            Mature: await cards.CountAsync(c => c.IntervalDays >= MatureIntervalDays, ct),
            ReviewedToday: await db.ReviewLogs.CountAsync(l => l.ReviewedAt >= startOfDay, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FlashcardDto>> Get(int id, CancellationToken ct)
    {
        var dto = await db.Flashcards.AsNoTracking().Where(c => c.Id == id)
            .Select(FlashcardDto.Projection).FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : dto.WithPreviews(Now);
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
            DueAt = now, // thẻ mới học được ngay
            CreatedAt = now,
        };
        db.Flashcards.Add(card);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = card.Id }, await LoadAsync(card.Id, ct));
    }

    /// <summary>Gỡ một từ khỏi bộ flashcard (theo id thẻ).</summary>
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

    /// <summary>Ghi nhận kết quả ôn một thẻ và tính lịch ôn tiếp theo bằng SM-2.</summary>
    [HttpPost("{id:int}/review")]
    public async Task<ActionResult<FlashcardDto>> Review(int id, ReviewRequest req, CancellationToken ct)
    {
        var card = await db.Flashcards.FindAsync([id], ct);
        if (card is null) return NotFound();

        var now = Now;
        var rating = req.Rating!.Value;
        var result = Sm2Scheduler.Review(Sm2Scheduler.StateOf(card), rating, now);
        Sm2Scheduler.Apply(card, result, now);
        db.ReviewLogs.Add(new ReviewLog
        {
            FlashcardId = card.Id,
            Rating = rating,
            IntervalDays = card.IntervalDays,
            EaseFactor = card.EaseFactor,
            ReviewedAt = now,
        });
        await db.SaveChangesAsync(ct);
        return await LoadAsync(id, ct);
    }

    private async Task<FlashcardDto> LoadAsync(int id, CancellationToken ct) =>
        (await db.Flashcards.AsNoTracking().Where(c => c.Id == id)
            .Select(FlashcardDto.Projection).FirstAsync(ct)).WithPreviews(Now);
}
