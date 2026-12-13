using System.Text.Json;
using System.Text.RegularExpressions;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;

namespace JapaneseLearning.Api.Features.Grammar;

/// <summary>Đọc và kiểm tra các file <c>content/grammar/Nx.json</c>.</summary>
public partial class GrammarService(ContentSyncService content)
{
    [GeneratedRegex(@"^N[1-5]-\d{2,3}$")]
    private static partial Regex IdPattern();

    /// <summary>Kiểm tra ngoài DataAnnotations: mã mẫu đúng dạng, khớp cấp độ, không trùng; ví dụ có phần gạch chân.</summary>
    public static List<string> Validate(GrammarBook book)
    {
        var errors = ModelValidator.Validate(book);
        if (book.Level is { } lv && !Enum.IsDefined(lv)) errors.Add("Level không hợp lệ.");

        var seen = new HashSet<string>();
        foreach (var (item, i) in book.Items.Select((x, i) => (x, i)))
        {
            if (item.Id is not { } id) continue;
            if (!IdPattern().IsMatch(id)) errors.Add($"Items[{i}].Id \"{id}\" phải có dạng N3-01.");
            else if (book.Level is { } level && !id.StartsWith($"{level}-")) errors.Add($"Items[{i}].Id {id} không khớp Level {level}.");
            if (!seen.Add(id)) errors.Add($"Items[{i}].Id {id} bị trùng.");

            foreach (var (ex, j) in item.Usages.SelectMany(u => u.Examples).Select((x, j) => (x, j)))
                if (ex.Ja is { } ja && !ja.Contains("__"))
                    errors.Add($"{id}: ví dụ {j + 1} chưa gạch chân phần ngữ pháp (__…__).");
        }
        return errors;
    }

    public static GrammarBook Read(string path) =>
        JsonSerializer.Deserialize<GrammarBook>(File.ReadAllText(path), DbSeeder.JsonOptions)
        ?? throw new JsonException("File rỗng.");

    /// <summary>Mọi file ngữ pháp hợp lệ, sắp theo cấp độ N5 → N1; file lỗi được ghi vào <paramref name="errors"/>.</summary>
    public List<GrammarBook> Load(List<string> errors)
    {
        var dir = content.Root is { } root ? Path.Combine(root, "grammar") : null;
        if (dir is null || !Directory.Exists(dir)) return [];

        var books = new List<GrammarBook>();
        foreach (var file in Directory.EnumerateFiles(dir, "*.json"))
        {
            var name = Path.GetFileName(file);
            try
            {
                var book = Read(file);
                var problems = Validate(book);
                if (book.Level is { } level && name != $"{level}.json") problems.Add($"Tên file phải là {level}.json.");
                if (problems.Count > 0) errors.Add($"grammar/{name}: {string.Join("; ", problems)}");
                else books.Add(book);
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                errors.Add($"grammar/{name}: {ex.Message}");
            }
        }
        return books.OrderByDescending(b => b.Level).ToList();
    }
}
