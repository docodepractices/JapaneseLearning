using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.NewWords;

/// <summary>
/// Luồng từ mới: ghi từ chưa biết trong lúc làm đề (<c>api/word-notes</c>) → gửi danh sách cho Claude →
/// Claude soạn đủ thông tin và gọi <c>POST api/vocabularies/import</c> → từ vào flashcard, ghi chú được đánh dấu đã xử lý.
/// </summary>
[ApiController]
public class NewWordsController(AppDbContext db, VocabularyImportService importer, TimeProvider clock) : ControllerBase
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <param name="status">pending (mặc định) | processed | all</param>
    [HttpGet("api/word-notes")]
    public async Task<IReadOnlyList<WordNoteDto>> List(string status = "pending", int? attemptId = null, CancellationToken ct = default)
    {
        var query = db.WordNotes.AsNoTracking();
        query = status switch
        {
            "processed" => query.Where(n => n.ProcessedAt != null),
            "all" => query,
            _ => query.Where(n => n.ProcessedAt == null),
        };
        if (attemptId is not null) query = query.Where(n => n.AttemptId == attemptId);
        return await query.OrderBy(n => n.CreatedAt).Select(Projection).ToListAsync(ct);
    }

    /// <summary>Ghi một từ mới. Trùng chữ + câu hỏi với ghi chú chưa xử lý → trả lại ghi chú cũ (200).</summary>
    [HttpPost("api/word-notes")]
    public async Task<ActionResult<WordNoteDto>> Add(AddWordNoteRequest req, CancellationToken ct)
    {
        var text = req.Text!.Trim();
        if (text.Length == 0) return Problem("Từ không được để trống.", statusCode: 400);

        if (req.QuestionId is { } qid && !await db.Questions.AnyAsync(q => q.Id == qid, ct))
            return Problem($"Không tìm thấy câu hỏi #{qid}.", statusCode: 400);
        if (req.AttemptId is { } aid && !await db.ExamAttempts.AnyAsync(a => a.Id == aid, ct))
            return Problem($"Không tìm thấy lượt làm #{aid}.", statusCode: 400);

        var existing = await db.WordNotes
            .FirstOrDefaultAsync(n => n.ProcessedAt == null && n.Text == text && n.QuestionId == req.QuestionId, ct);
        if (existing is not null)
        {
            // Ghi lại ở lượt làm mới → chuyển ghi chú sang lượt đó (để hiện ở trang kết quả của lượt mới).
            if (req.AttemptId is not null && existing.AttemptId != req.AttemptId)
            {
                existing.AttemptId = req.AttemptId;
                await db.SaveChangesAsync(ct);
            }
            return Ok(await LoadAsync(existing.Id, ct));
        }

        var note = new WordNote { Text = text, QuestionId = req.QuestionId, AttemptId = req.AttemptId, CreatedAt = Now };
        db.WordNotes.Add(note);
        await db.SaveChangesAsync(ct);
        return Created($"/api/word-notes/{note.Id}", await LoadAsync(note.Id, ct));
    }

    [HttpDelete("api/word-notes/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.WordNotes.Where(n => n.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    /// <summary>
    /// Nhập hàng loạt từ vựng (upsert theo Term + Reading), mặc định thêm luôn vào flashcard.
    /// Ghi chú từ mới khớp (theo NoteId, hoặc chữ trùng Term/Reading) được đánh dấu đã xử lý;
    /// thẻ mới lấy câu hỏi của ghi chú làm nguồn.
    /// </summary>
    [HttpPost("api/vocabularies/import")]
    public Task<VocabularyImportResult> Import(VocabularyImportRequest req, CancellationToken ct) =>
        importer.ImportAsync(req, fromContentSync: false, ct);

    private Task<WordNoteDto> LoadAsync(int id, CancellationToken ct) =>
        db.WordNotes.AsNoTracking().Where(n => n.Id == id).Select(Projection).FirstAsync(ct);

    private static readonly System.Linq.Expressions.Expression<Func<WordNote, WordNoteDto>> Projection = n => new WordNoteDto(
        n.Id, n.Text, n.QuestionId, n.AttemptId,
        n.Question != null ? n.Question.ExamId : null,
        n.Question != null ? n.Question.Exam.Code : null,
        n.Question != null ? n.Question.Exam.Title : null,
        n.Question != null ? n.Question.Exam.Level : null,
        n.Question != null ? n.Question.Order : null,
        n.Question != null ? n.Question.Content : null,
        n.CreatedAt, n.ProcessedAt, n.VocabularyId);
}
