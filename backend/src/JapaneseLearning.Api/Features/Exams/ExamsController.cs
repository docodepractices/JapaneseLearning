using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Exams;

[ApiController]
[Route("api/exams")]
public class ExamsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<ExamSummaryDto>> List(JlptLevel? level, CancellationToken ct)
    {
        var query = db.Exams.AsNoTracking();
        if (level is not null) query = query.Where(e => e.Level == level);
        return query
            .OrderByDescending(e => e.Level).ThenBy(e => e.Number)
            .Select(e => new ExamSummaryDto(
                e.Id, e.Code, e.Title, e.Description, e.Level, e.DurationMinutes,
                e.Questions.Count,
                e.Attempts.Count(a => a.CompletedAt != null),
                e.Attempts.Where(a => a.CompletedAt != null).Max(a => (int?)a.CorrectCount),
                e.Attempts.Where(a => a.CompletedAt == null).OrderByDescending(a => a.StartedAt).Select(a => (int?)a.Id).FirstOrDefault()))
            .ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExamDetailDto>> Get(int id, CancellationToken ct)
    {
        var exam = await db.Exams.AsNoTracking().Where(e => e.Id == id)
            .Select(e => new
            {
                e.Id, e.Code, e.Title, e.Description, e.Level, e.DurationMinutes,
                Sections = e.Questions.GroupBy(q => q.Section)
                    .Select(g => new SectionCountDto(g.Key, g.Count())).ToList(),
            })
            .FirstOrDefaultAsync(ct);
        if (exam is null) return NotFound();

        var recent = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.ExamId == id)
            .OrderByDescending(a => a.StartedAt).Take(10)
            .Select(AttemptMappings.Summary)
            .ToListAsync(ct);

        var sections = exam.Sections.OrderBy(s => s.Section).ToList();
        return new ExamDetailDto(exam.Id, exam.Code, exam.Title, exam.Description, exam.Level, exam.DurationMinutes,
            sections.Sum(s => s.QuestionCount), sections, recent);
    }
}
