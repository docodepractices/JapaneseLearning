using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Sentences;

/// <summary>Trò ghép câu, chơi theo bộ (giao tiếp / JLPT ★ / mẫu câu).</summary>
[ApiController]
public class SentencesController(AppDbContext db, TimeProvider clock, ContentSyncService content) : ControllerBase
{
    /// <summary>Danh sách bộ câu kèm tiến độ (đã chơi, không sai, còn sai).</summary>
    [HttpGet("api/sentence-sets")]
    public async Task<IReadOnlyList<SentenceSetSummary>> List(JlptLevel? level, CancellationToken ct)
    {
        var query = db.SentenceSets.AsNoTracking();
        if (level is not null) query = query.Where(s => s.Level == level);
        var sets = await query.OrderBy(s => s.Code).ToListAsync(ct);
        var ids = sets.Select(s => s.Id).ToList();
        var stats = (await LatestResults(db.Sentences.Where(s => ids.Contains(s.SetId))).ToListAsync(ct))
            .ToLookup(r => r.SetId);
        return sets.Select(s => Summarize(s, stats[s.Id].Select(r => r.LastMistakes))).ToList();
    }

    /// <summary>Một bộ câu, đủ các câu theo thứ tự kèm số lần chơi và số lỗi lần gần nhất.</summary>
    [HttpGet("api/sentence-sets/{id:int}")]
    public async Task<ActionResult<SentenceSetDetail>> Get(int id, CancellationToken ct)
    {
        var set = await db.SentenceSets.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null) return NotFound();

        var rows = await db.Sentences.AsNoTracking().Where(s => s.SetId == id).OrderBy(s => s.Order)
            .Select(s => new
            {
                Sentence = s,
                PlayCount = s.Results.Count,
                LastMistakes = s.Results.OrderByDescending(r => r.CompletedAt).Select(r => (int?)r.Mistakes).FirstOrDefault(),
            })
            .ToListAsync(ct);
        var sentences = rows.Select(r => new SentenceDto(
            r.Sentence.Id, r.Sentence.Order, r.Sentence.Text, r.Sentence.Meaning,
            r.Sentence.Chunks, r.Sentence.Alternatives, r.Sentence.Distractors,
            r.Sentence.Prefix, r.Sentence.Suffix, r.Sentence.Star,
            r.Sentence.Context, r.Sentence.ContextMeaning,
            r.Sentence.Reading, r.Sentence.Grammar, r.Sentence.Note,
            r.PlayCount, r.LastMistakes)).ToList();
        return new SentenceSetDetail(Summarize(set, sentences.Select(s => s.LastMistakes)), sentences);
    }

    /// <summary>
    /// Xoá một bộ câu: xoá file nguồn trong <c>content/</c> (nếu không, lần đồng bộ sau sẽ tạo lại bộ)
    /// rồi xoá bộ khỏi DB, kèm các câu và kết quả chơi.
    /// </summary>
    [HttpDelete("api/sentence-sets/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var set = await db.SentenceSets.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (set is null) return Problem($"Không tìm thấy bộ câu #{id}.", statusCode: 404);

        if (content.Root is { } root && set.Source.Length > 0)
        {
            var folder = Path.GetFullPath(Path.Combine(root, "sentences")) + Path.DirectorySeparatorChar;
            var file = Path.GetFullPath(Path.Combine(root, set.Source));
            if (!file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) || !file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                return Problem($"File nguồn không hợp lệ: {set.Source}.", statusCode: 409);
            try
            {
                if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Problem($"Không xoá được file {set.Source}: {ex.Message}", statusCode: 409);
            }
        }

        db.SentenceSets.Remove(set);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Ghi nhận đã ghép xong một câu với số lần chọn sai.</summary>
    [HttpPost("api/sentences/{id:int}/results")]
    public async Task<IActionResult> AddResult(int id, SentenceResultRequest req, CancellationToken ct)
    {
        if (!await db.Sentences.AnyAsync(s => s.Id == id, ct))
            return Problem($"Không tìm thấy câu #{id}.", statusCode: 404);
        db.SentenceResults.Add(new SentenceResult
        {
            SentenceId = id,
            Mistakes = req.Mistakes,
            CompletedAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private record LatestResult(int SetId, int? LastMistakes);

    private static IQueryable<LatestResult> LatestResults(IQueryable<Sentence> sentences) =>
        sentences.Select(s => new LatestResult(
            s.SetId,
            s.Results.OrderByDescending(r => r.CompletedAt).Select(r => (int?)r.Mistakes).FirstOrDefault()));

    /// <param name="lastMistakes">Số lỗi lần gần nhất của từng câu trong bộ (null = chưa chơi).</param>
    private static SentenceSetSummary Summarize(SentenceSet s, IEnumerable<int?> lastMistakes)
    {
        var list = lastMistakes.ToList();
        return new SentenceSetSummary(
            s.Id, s.Code, s.Level, s.Kind, s.Difficulty, s.Title, s.Description,
            Total: list.Count,
            Played: list.Count(m => m is not null),
            Perfect: list.Count(m => m == 0),
            Pending: list.Count(m => m > 0));
    }
}
