using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Sentences;

/// <summary>Trò ghép câu, chơi theo bộ (giao tiếp / JLPT ★ / mẫu câu).</summary>
[ApiController]
public class SentencesController(AppDbContext db, TimeProvider clock) : ControllerBase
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
