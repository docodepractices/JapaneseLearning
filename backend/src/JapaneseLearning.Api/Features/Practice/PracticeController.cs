using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Exams;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Practice;

/// <summary>
/// Ôn câu sai theo lịch sử: gom các câu từng làm sai qua mọi lượt làm đề, ưu tiên câu sai nhiều nhất.
/// Một câu rời danh sách khi trả lời đúng 2 lần liên tiếp.
/// </summary>
[ApiController]
[Route("api/practice")]
public class PracticeController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<PracticeSummaryDto> Summary(JlptLevel? level, CancellationToken ct)
    {
        var weaknesses = await ComputeAsync(ct);
        var info = await QuestionInfoAsync(weaknesses.Select(w => w.QuestionId), ct);
        var scoped = weaknesses.Where(w => info.TryGetValue(w.QuestionId, out var i) && (level is null || i.Level == level)).ToList();
        var pending = scoped.Where(w => !w.Mastered).ToList();

        return new PracticeSummaryDto(
            pending.Count,
            scoped.Count - pending.Count,
            pending.GroupBy(w => info[w.QuestionId].Section)
                .Select(g => new SectionCountDto(g.Key, g.Count())).OrderBy(s => s.Section).ToList(),
            weaknesses.Where(w => !w.Mastered && info.ContainsKey(w.QuestionId))
                .GroupBy(w => info[w.QuestionId].Level)
                .Select(g => new LevelCountDto(g.Key, g.Count())).OrderByDescending(l => l.Level).ToList());
    }

    /// <summary>Lấy một phiên ôn: các câu yếu nhất, thứ tự đáp án được xáo ngẫu nhiên mỗi lần.</summary>
    [HttpGet("questions")]
    public async Task<IReadOnlyList<PracticeQuestionDto>> Questions(
        JlptLevel? level, QuestionSection? section, int limit = 20, CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 100);
        var weaknesses = await ComputeAsync(ct);
        var pending = WeaknessTracker.Pending(weaknesses).ToList();
        var ids = pending.Select(w => w.QuestionId).ToList();

        var questions = await db.Questions.AsNoTracking()
            .Where(q => ids.Contains(q.Id))
            .Where(q => level == null || q.Exam.Level == level)
            .Where(q => section == null || q.Section == section)
            .Include(q => q.Options)
            .Include(q => q.Exam)
            .AsSplitQuery()
            .ToDictionaryAsync(q => q.Id, ct);

        return pending
            .Where(w => questions.ContainsKey(w.QuestionId))
            .Take(limit)
            .Select(w =>
            {
                var q = questions[w.QuestionId];
                return new PracticeQuestionDto(
                    AttemptMappings.ToShuffledQuestionDto(q, Random.Shared.Next()),
                    q.ExamId, q.Exam.Code, q.Exam.Title, q.Exam.Level, w.WrongCount, w.CorrectStreak);
            })
            .ToList();
    }

    [HttpPost("answers")]
    public async Task<ActionResult<PracticeAnswerResultDto>> Answer(PracticeAnswerRequest req, CancellationToken ct)
    {
        var question = await db.Questions
            .Include(q => q.Options)
            .Include(q => q.Vocabularies).ThenInclude(v => v.Flashcard)
            .AsSplitQuery()
            .FirstOrDefaultAsync(q => q.Id == req.QuestionId, ct);
        if (question is null) return NotFound();

        var option = question.Options.FirstOrDefault(o => o.Id == req.SelectedOptionId);
        if (option is null)
            return Problem($"Đáp án #{req.SelectedOptionId} không thuộc câu hỏi này.", statusCode: 400);

        db.PracticeAnswers.Add(new PracticeAnswer
        {
            QuestionId = question.Id,
            SelectedOptionId = option.Id,
            IsCorrect = option.IsCorrect,
            AnsweredAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);

        var w = (await ComputeAsync(ct, question.Id)).SingleOrDefault();
        return new PracticeAnswerResultDto(
            AttemptMappings.ToResult(question, option.Id),
            w?.WrongCount ?? 0,
            w?.CorrectStreak ?? 0,
            w?.Mastered ?? true);
    }

    /// <summary>
    /// Gom mọi lần trả lời: lần làm đầu tiên trong các lượt đã nộp (câu bỏ trống tính là sai, tại thời điểm nộp),
    /// các lần sửa câu sai và các lần ôn tập.
    /// </summary>
    private async Task<List<QuestionWeakness>> ComputeAsync(CancellationToken ct, int? questionId = null)
    {
        var completed = db.ExamAttempts.Where(a => a.CompletedAt != null);

        var firstAnswers = await db.AttemptAnswers
            .Where(a => a.Attempt.CompletedAt != null && (questionId == null || a.QuestionId == questionId))
            .Select(a => new AnswerEvent(a.QuestionId, a.IsCorrect, a.AnsweredAt))
            .ToListAsync(ct);

        var skipped = await completed
            .SelectMany(a => a.Exam.Questions
                .Where(q => (questionId == null || q.Id == questionId) && !a.Answers.Any(x => x.QuestionId == q.Id))
                .Select(q => new AnswerEvent(q.Id, false, a.CompletedAt!.Value)))
            .ToListAsync(ct);

        var retries = await db.RetryAnswers
            .Where(r => questionId == null || r.QuestionId == questionId)
            .Select(r => new AnswerEvent(r.QuestionId, r.IsCorrect, r.AnsweredAt))
            .ToListAsync(ct);

        var practice = await db.PracticeAnswers
            .Where(r => questionId == null || r.QuestionId == questionId)
            .Select(r => new AnswerEvent(r.QuestionId, r.IsCorrect, r.AnsweredAt))
            .ToListAsync(ct);

        return WeaknessTracker.Compute(firstAnswers.Concat(skipped).Concat(retries).Concat(practice));
    }

    private Task<Dictionary<int, (JlptLevel Level, QuestionSection Section)>> QuestionInfoAsync(
        IEnumerable<int> ids, CancellationToken ct)
    {
        var list = ids.ToList();
        return db.Questions.AsNoTracking().Where(q => list.Contains(q.Id))
            .Select(q => new { q.Id, q.Exam.Level, q.Section })
            .ToDictionaryAsync(q => q.Id, q => (q.Level, q.Section), ct);
    }
}
