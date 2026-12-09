using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Exams;

/// <summary>
/// Luồng luyện đề: bắt đầu lượt làm → trả lời từng câu (nhận ngay đáp án đúng, giải thích, từ vựng liên quan)
/// → nộp bài để xem kết quả theo từng phần thi.
/// </summary>
[ApiController]
public class AttemptsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    [HttpPost("api/exams/{examId:int}/attempts")]
    public async Task<ActionResult<AttemptDto>> Start(int examId, CancellationToken ct)
    {
        var questionCount = await db.Exams.Where(e => e.Id == examId)
            .Select(e => (int?)e.Questions.Count).FirstOrDefaultAsync(ct);
        if (questionCount is null) return NotFound();

        var attempt = new ExamAttempt { ExamId = examId, StartedAt = Now, TotalQuestions = questionCount.Value };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = attempt.Id }, await BuildAttemptAsync(attempt.Id, ct));
    }

    [HttpGet("api/attempts")]
    public async Task<PagedResult<AttemptSummaryDto>> List(
        int? examId, bool? completed, bool? mistakesPending, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.ExamAttempts.AsNoTracking();
        if (examId is not null) query = query.Where(a => a.ExamId == examId);
        if (completed is not null) query = query.Where(a => (a.CompletedAt != null) == completed);
        if (mistakesPending is not null)
            query = query.Where(a => (a.CompletedAt != null && a.MistakesResolvedAt == null) == mistakesPending);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.StartedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(AttemptMappings.Summary).ToListAsync(ct);
        return new PagedResult<AttemptSummaryDto>(items, total, page, pageSize);
    }

    /// <summary>Toàn bộ trạng thái lượt làm (dùng để tiếp tục làm dở hoặc xem lại).</summary>
    [HttpGet("api/attempts/{id:int}")]
    public async Task<ActionResult<AttemptDto>> Get(int id, CancellationToken ct)
    {
        var dto = await BuildAttemptAsync(id, ct);
        return dto is null ? NotFound() : dto;
    }

    /// <summary>Trả lời một câu. Trả về đáp án đúng, giải thích và các từ vựng có thể thêm vào flashcard.</summary>
    [HttpPost("api/attempts/{id:int}/answers")]
    public async Task<ActionResult<AnswerResultDto>> Answer(int id, SubmitAnswerRequest req, CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is not null)
            return Problem("Lượt làm bài này đã nộp, không thể trả lời thêm.", statusCode: 409);

        var question = await db.Questions
            .Include(q => q.Options)
            .Include(q => q.Vocabularies).ThenInclude(v => v.Flashcard)
            .AsSplitQuery()
            .FirstOrDefaultAsync(q => q.Id == req.QuestionId && q.ExamId == attempt.ExamId, ct);
        if (question is null)
            return Problem($"Câu hỏi #{req.QuestionId} không thuộc đề này.", statusCode: 400);

        var option = question.Options.FirstOrDefault(o => o.Id == req.SelectedOptionId);
        if (option is null)
            return Problem($"Đáp án #{req.SelectedOptionId} không thuộc câu hỏi này.", statusCode: 400);

        if (await db.AttemptAnswers.AnyAsync(a => a.AttemptId == id && a.QuestionId == question.Id, ct))
            return Problem("Câu này đã được trả lời trong lượt làm hiện tại.", statusCode: 409);

        db.AttemptAnswers.Add(new AttemptAnswer
        {
            AttemptId = id,
            QuestionId = question.Id,
            SelectedOptionId = option.Id,
            IsCorrect = option.IsCorrect,
            AnsweredAt = Now,
        });
        if (option.IsCorrect) attempt.CorrectCount++;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Hai request trả lời cùng lúc cho cùng một câu → vướng unique index.
            return Problem("Câu này đã được trả lời trong lượt làm hiện tại.", statusCode: 409);
        }

        return AttemptMappings.ToResult(question, option.Id);
    }

    /// <summary>Nộp bài. Câu chưa trả lời được tính là sai.</summary>
    [HttpPost("api/attempts/{id:int}/complete")]
    public async Task<ActionResult<AttemptResultDto>> Complete(int id, CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (attempt is null) return NotFound();

        if (attempt.CompletedAt is null)
        {
            var now = Now;
            attempt.CompletedAt = now;
            attempt.CorrectCount = await db.AttemptAnswers.CountAsync(a => a.AttemptId == id && a.IsCorrect, ct);
            attempt.MistakeCount = attempt.TotalQuestions - attempt.CorrectCount;
            if (attempt.MistakeCount == 0) attempt.MistakesResolvedAt = now;
            await db.SaveChangesAsync(ct);
        }
        return (await BuildResultAsync(id, ct))!;
    }

    /// <summary>
    /// Danh sách câu sai/bỏ trống cần làm lại sau khi nộp bài. Câu chưa sửa được trả về với thứ tự đáp án đã xáo.
    /// </summary>
    [HttpGet("api/attempts/{id:int}/mistakes")]
    public async Task<ActionResult<MistakeReviewDto>> Mistakes(int id, CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.AsNoTracking()
            .Include(a => a.Answers)
            .Include(a => a.RetryAnswers)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is null)
            return Problem("Hãy nộp bài trước khi sửa câu sai.", statusCode: 409);

        var questions = await MistakeQuestions(attempt)
            .Include(q => q.Options)
            .OrderBy(q => q.Order)
            .AsNoTracking()
            .ToListAsync(ct);

        var firstAnswers = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedOptionId);
        var retries = attempt.RetryAnswers.ToLookup(r => r.QuestionId);
        var items = questions.Select(q =>
        {
            var tries = retries[q.Id].ToList();
            return new MistakeItemDto(
                AttemptMappings.ToShuffledQuestionDto(q, ShuffleSeed(id, q.Id, tries.Count)),
                firstAnswers.TryGetValue(q.Id, out var sel) ? sel : null,
                tries.Count,
                tries.Any(r => r.IsCorrect));
        }).ToList();

        return new MistakeReviewDto(id, attempt.MistakeCount, items.Count(i => i.Resolved), attempt.MistakesResolvedAt, items);
    }

    /// <summary>
    /// Làm lại một câu sai. Đúng → câu được đánh dấu đã sửa. Sai → vẫn hiện đáp án + giải thích,
    /// câu ở lại hàng chờ (lấy lại qua GET mistakes để có thứ tự đáp án mới).
    /// </summary>
    [HttpPost("api/attempts/{id:int}/mistakes/answers")]
    public async Task<ActionResult<MistakeAnswerResultDto>> AnswerMistake(int id, SubmitAnswerRequest req, CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (attempt is null) return NotFound();
        if (attempt.CompletedAt is null)
            return Problem("Hãy nộp bài trước khi sửa câu sai.", statusCode: 409);

        var question = await MistakeQuestions(attempt)
            .Include(q => q.Options)
            .Include(q => q.Vocabularies).ThenInclude(v => v.Flashcard)
            .AsSplitQuery()
            .FirstOrDefaultAsync(q => q.Id == req.QuestionId, ct);
        if (question is null)
            return Problem($"Câu hỏi #{req.QuestionId} không nằm trong danh sách câu sai của lượt làm này.", statusCode: 400);

        var option = question.Options.FirstOrDefault(o => o.Id == req.SelectedOptionId);
        if (option is null)
            return Problem($"Đáp án #{req.SelectedOptionId} không thuộc câu hỏi này.", statusCode: 400);

        if (await db.RetryAnswers.AnyAsync(r => r.AttemptId == id && r.QuestionId == question.Id && r.IsCorrect, ct))
            return Problem("Câu này đã được sửa đúng rồi.", statusCode: 409);

        var now = Now;
        db.RetryAnswers.Add(new RetryAnswer
        {
            AttemptId = id,
            QuestionId = question.Id,
            SelectedOptionId = option.Id,
            IsCorrect = option.IsCorrect,
            AnsweredAt = now,
        });
        await db.SaveChangesAsync(ct);

        var resolvedCount = await db.RetryAnswers
            .Where(r => r.AttemptId == id && r.IsCorrect)
            .Select(r => r.QuestionId).Distinct().CountAsync(ct);
        var remaining = attempt.MistakeCount - resolvedCount;
        if (remaining == 0 && attempt.MistakesResolvedAt is null)
        {
            attempt.MistakesResolvedAt = now;
            await db.SaveChangesAsync(ct);
        }

        return new MistakeAnswerResultDto(
            AttemptMappings.ToResult(question, option.Id), option.IsCorrect, remaining, remaining == 0);
    }

    /// <summary>Câu thuộc đề mà lần làm đầu tiên không trả lời đúng (sai hoặc bỏ trống).</summary>
    private IQueryable<Question> MistakeQuestions(ExamAttempt attempt) =>
        db.Questions.Where(q => q.ExamId == attempt.ExamId &&
            !db.AttemptAnswers.Any(a => a.AttemptId == attempt.Id && a.QuestionId == q.Id && a.IsCorrect));

    private static int ShuffleSeed(int attemptId, int questionId, int retryCount) =>
        unchecked(attemptId * 7919 + questionId * 104729 + retryCount * 31);

    [HttpGet("api/attempts/{id:int}/result")]
    public async Task<ActionResult<AttemptResultDto>> Result(int id, CancellationToken ct)
    {
        var result = await BuildResultAsync(id, ct);
        return result is null ? NotFound() : result;
    }

    [HttpDelete("api/attempts/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.ExamAttempts.Where(a => a.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private async Task<AttemptDto?> BuildAttemptAsync(int id, CancellationToken ct)
    {
        var attempt = await db.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .Include(a => a.Answers)
            .Include(a => a.RetryAnswers)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (attempt is null) return null;

        var questions = await db.Questions.AsNoTracking()
            .Where(q => q.ExamId == attempt.ExamId)
            .Include(q => q.Options)
            .Include(q => q.Vocabularies).ThenInclude(v => v.Flashcard)
            .OrderBy(q => q.Order)
            .AsSplitQuery()
            .ToListAsync(ct);

        var answers = attempt.Answers.ToDictionary(a => a.QuestionId);
        var items = questions.Select(q => new AttemptQuestionDto(
            AttemptMappings.ToQuestionDto(q),
            answers.TryGetValue(q.Id, out var a) ? AttemptMappings.ToResult(q, a.SelectedOptionId) : null)).ToList();

        return new AttemptDto(
            attempt.Id, attempt.ExamId, attempt.Exam.Code, attempt.Exam.Title, attempt.Exam.Level, attempt.Exam.DurationMinutes,
            attempt.StartedAt, attempt.CompletedAt, attempt.TotalQuestions,
            attempt.Answers.Count, attempt.Answers.Count(a => a.IsCorrect),
            attempt.MistakeCount,
            attempt.RetryAnswers.Where(r => r.IsCorrect).Select(r => r.QuestionId).Distinct().Count(),
            attempt.MistakesResolvedAt,
            items);
    }

    private async Task<AttemptResultDto?> BuildResultAsync(int id, CancellationToken ct)
    {
        var summary = await db.ExamAttempts.AsNoTracking().Where(a => a.Id == id)
            .Select(AttemptMappings.Summary).FirstOrDefaultAsync(ct);
        if (summary is null) return null;

        var questions = await db.Questions.AsNoTracking()
            .Where(q => q.ExamId == summary.ExamId)
            .Select(q => new { q.Id, q.Section })
            .ToListAsync(ct);
        var correctIds = (await db.AttemptAnswers.AsNoTracking()
            .Where(a => a.AttemptId == id && a.IsCorrect)
            .Select(a => a.QuestionId)
            .ToListAsync(ct)).ToHashSet();

        var sections = questions.GroupBy(q => q.Section)
            .OrderBy(g => g.Key)
            .Select(g => new SectionScoreDto(g.Key, g.Count(q => correctIds.Contains(q.Id)), g.Count()))
            .ToList();

        return new AttemptResultDto(summary, sections);
    }
}
