using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Vocabularies;

/// <summary>
/// Thêm hoặc cập nhật hàng loạt từ vựng, khoá theo (Term, Reading). Từ đã có: trường nào trong input có giá trị
/// sẽ ghi đè, trường để trống giữ nguyên dữ liệu cũ. Chưa gọi SaveChanges.
/// </summary>
public class VocabularyUpserter(AppDbContext db)
{
    public static (string Term, string Reading) Key(VocabularyInput v) => (v.Term.Trim(), v.Reading.Trim());

    public async Task<(Dictionary<(string, string), Vocabulary> Map, int Created, int Updated)> UpsertAsync(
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
