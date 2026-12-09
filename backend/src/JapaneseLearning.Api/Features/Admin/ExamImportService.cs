using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Admin;

public class ExamImportService(AppDbContext db, TimeProvider clock)
{
    /// <summary>Kiểm tra các ràng buộc mà DataAnnotations không diễn tả được. Trả về rỗng nếu hợp lệ.</summary>
    public static Dictionary<string, string[]> Validate(ExamImportRequest req)
    {
        var errors = new Dictionary<string, string[]>();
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
        var (vocabMap, created, updated) = await UpsertVocabulariesAsync(
            req.Questions.SelectMany(q => q.Vocabularies), now, ct);

        var exam = new Exam
        {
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
                Vocabularies = q.Vocabularies.Select(v => vocabMap[Key(v)]).Distinct().ToList(),
            }).ToList(),
        };

        db.Exams.Add(exam);
        await db.SaveChangesAsync(ct);
        return new ExamImportResult(exam.Id, exam.Questions.Count, created, updated);
    }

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

    private static (string Term, string Reading) Key(VocabularyInput v) => (v.Term.Trim(), v.Reading.Trim());

    /// <summary>
    /// Từ trùng (cùng cách viết + kana) được dùng chung; trường nào trong JSON có giá trị sẽ ghi đè lên DB,
    /// trường để trống thì giữ nguyên dữ liệu cũ.
    /// </summary>
    private async Task<(Dictionary<(string, string), Vocabulary> Map, int Created, int Updated)> UpsertVocabulariesAsync(
        IEnumerable<VocabularyInput> inputs, DateTime now, CancellationToken ct)
    {
        var unique = inputs.GroupBy(Key).Select(g => g.First()).ToList();
        var terms = unique.Select(v => v.Term.Trim()).Distinct().ToList();
        var existing = await db.Vocabularies.Where(v => terms.Contains(v.Term)).ToListAsync(ct);

        var map = new Dictionary<(string, string), Vocabulary>();
        int created = 0, updated = 0;
        foreach (var input in unique)
        {
            var key = Key(input);
            var entity = existing.FirstOrDefault(v => v.Term == key.Item1 && v.Reading == key.Item2);
            if (entity is null)
            {
                entity = input.ToEntity(now);
                db.Vocabularies.Add(entity);
                created++;
            }
            else
            {
                entity.Romaji = input.Romaji ?? entity.Romaji;
                entity.HanViet = input.HanViet ?? entity.HanViet;
                entity.Meaning = string.IsNullOrWhiteSpace(input.Meaning) ? entity.Meaning : input.Meaning;
                entity.WordType = input.WordType ?? entity.WordType;
                entity.Level = input.Level ?? entity.Level;
                entity.Example = input.Example ?? entity.Example;
                entity.ExampleReading = input.ExampleReading ?? entity.ExampleReading;
                entity.ExampleMeaning = input.ExampleMeaning ?? entity.ExampleMeaning;
                entity.Origin = input.Origin ?? entity.Origin;
                entity.Note = input.Note ?? entity.Note;
                updated++;
            }
            map[key] = entity;
        }
        return (map, created, updated);
    }
}
