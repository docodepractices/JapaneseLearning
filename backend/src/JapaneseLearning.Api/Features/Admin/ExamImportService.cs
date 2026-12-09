using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Admin;

public class ExamImportService(AppDbContext db, VocabularyUpserter upserter, TimeProvider clock)
{
    /// <summary>Kiểm tra các ràng buộc mà DataAnnotations không diễn tả được. Trả về rỗng nếu hợp lệ.</summary>
    public static Dictionary<string, string[]> Validate(ExamImportRequest req)
    {
        var errors = new Dictionary<string, string[]>();
        if (req.Code is not null && req.Level is not null && !req.Code.StartsWith($"{req.Level}-"))
            errors["Code"] = [$"Mã đề {req.Code} không khớp cấp độ {req.Level}."];
        for (var i = 0; i < req.Questions.Count; i++)
        {
            var correct = req.Questions[i].Options.Count(o => o.IsCorrect);
            if (correct != 1)
                errors[$"Questions[{i}].Options"] = [$"Mỗi câu hỏi phải có đúng 1 đáp án đúng (hiện có {correct})."];
        }
        return errors;
    }

    public async Task<ExamImportResult> ImportAsync(ExamImportRequest req, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var (vocabMap, created, updated) = await upserter.UpsertAsync(
            req.Questions.SelectMany(q => q.Vocabularies), now, ct);

        var number = req.Code is not null
            ? int.Parse(req.Code[3..])
            : (await db.Exams.Where(e => e.Level == req.Level).MaxAsync(e => (int?)e.Number, ct) ?? 0) + 1;
        var exam = new Exam
        {
            Number = number,
            Code = Exam.FormatCode(req.Level!.Value, number),
            Title = req.Title.Trim(),
            Description = req.Description,
            Level = req.Level!.Value,
            DurationMinutes = req.DurationMinutes,
            CreatedAt = now,
            Questions = req.Questions.Select((q, qi) => new Question
            {
                Order = qi + 1,
                Section = q.Section!.Value,
                Passage = q.Passage,
                Content = q.Content,
                Explanation = q.Explanation,
                Options = q.Options.Select((o, oi) => new QuestionOption
                {
                    Order = oi + 1,
                    Content = o.Content,
                    IsCorrect = o.IsCorrect,
                    Explanation = o.Explanation,
                }).ToList(),
                Vocabularies = q.Vocabularies.Select(v => vocabMap[VocabularyUpserter.Key(v)]).Distinct().ToList(),
            }).ToList(),
        };

        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);
        return new ExamImportResult(exam.Id, exam.Code, exam.Questions.Count, created, updated);
    }

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        db.Exams.AnyAsync(e => e.Code == code, ct);

    /// <summary>Xuất đề ra đúng định dạng nhập (để sao lưu hoặc chỉnh sửa rồi nhập lại).</summary>
    public async Task<ExamImportRequest?> ExportAsync(int examId, CancellationToken ct = default)
    {
        var exam = await db.Exams.AsNoTracking()
            .Include(e => e.Questions).ThenInclude(q => q.Options)
            .Include(e => e.Questions).ThenInclude(q => q.Vocabularies)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == examId, ct);
        if (exam is null) return null;

        return new ExamImportRequest
        {
            Code = exam.Code,
            Title = exam.Title,
            Description = exam.Description,
            Level = exam.Level,
            DurationMinutes = exam.DurationMinutes,
            Questions = exam.Questions.OrderBy(q => q.Order).Select(q => new QuestionImport
            {
                Section = q.Section,
                Passage = q.Passage,
                Content = q.Content,
                Explanation = q.Explanation,
                Options = q.Options.OrderBy(o => o.Order)
                    .Select(o => new OptionImport { Content = o.Content, IsCorrect = o.IsCorrect, Explanation = o.Explanation })
                    .ToList(),
                Vocabularies = q.Vocabularies.Select(v => new VocabularyInput
                {
                    Term = v.Term, Reading = v.Reading, Romaji = v.Romaji, HanViet = v.HanViet, Meaning = v.Meaning,
                    WordType = v.WordType, Level = v.Level, Example = v.Example, ExampleReading = v.ExampleReading,
                    ExampleMeaning = v.ExampleMeaning, Origin = v.Origin, Note = v.Note,
                }).ToList(),
            }).ToList(),
        };
    }
}
