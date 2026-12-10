using System.Text.RegularExpressions;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Sentences;

/// <summary>Đồng bộ các file <c>content/sentences/Nx/*.json</c> (mỗi file một bộ) vào bảng SentenceSets + Sentences.</summary>
public partial class SentenceImportService(AppDbContext db)
{
    [GeneratedRegex(@"^N[1-5]-[GJM]\d{2}$")]
    private static partial Regex CodePattern();

    public static string TextOf(SentenceItem item) =>
        (item.Prefix ?? "") + string.Concat(item.Chunks ?? []) + (item.Suffix ?? "");

    /// <summary>Kiểm tra logic ngoài DataAnnotations: mã bộ, ràng buộc theo loại bộ, thứ tự thay thế, ô nhiễu.</summary>
    public static List<string> Validate(SentenceSetFile file)
    {
        var errors = new List<string>();
        if (file.Level is { } level && !Enum.IsDefined(level)) errors.Add("Level không hợp lệ.");
        if (file.Kind is { } k && !Enum.IsDefined(k)) errors.Add("Kind không hợp lệ.");
        if (file.Difficulty is { } d && !Enum.IsDefined(d)) errors.Add("Difficulty không hợp lệ.");

        if (file.Code is { } code)
        {
            if (!CodePattern().IsMatch(code))
                errors.Add($"Code \"{code}\" phải có dạng N3-G01 (G = giao tiếp, J = JLPT ★, M = mẫu câu).");
            else
            {
                if (file.Level is { } lv && !code.StartsWith($"{lv}-")) errors.Add($"Code {code} không khớp Level {lv}.");
                if (file.Kind is { } kind && code[3] != SentenceSet.KindLetter(kind))
                    errors.Add($"Code {code}: loại {kind} phải dùng chữ {SentenceSet.KindLetter(kind)}.");
            }
        }

        for (var i = 0; i < file.Items.Count; i++)
        {
            var item = file.Items[i];
            var p = $"Items[{i}]";
            var chunks = item.Chunks ?? [];
            if (chunks.Any(string.IsNullOrWhiteSpace)) errors.Add($"{p}.Chunks: có ô rỗng.");
            if (chunks.Any(c => c.Length > 40)) errors.Add($"{p}.Chunks: ô dài quá 40 ký tự.");

            var sorted = chunks.Order(StringComparer.Ordinal).ToList();
            foreach (var (alt, j) in (item.Alternatives ?? []).Select((a, j) => (a, j)))
            {
                if (!alt.Order(StringComparer.Ordinal).SequenceEqual(sorted))
                    errors.Add($"{p}.Alternatives[{j}]: phải gồm đúng các ô của Chunks (chỉ đổi thứ tự).");
                else if (alt.SequenceEqual(chunks))
                    errors.Add($"{p}.Alternatives[{j}]: trùng thứ tự với Chunks.");
            }

            foreach (var dis in item.Distractors ?? [])
            {
                if (string.IsNullOrWhiteSpace(dis)) errors.Add($"{p}.Distractors: có ô rỗng.");
                else if (chunks.Contains(dis)) errors.Add($"{p}.Distractors: \"{dis}\" trùng với một ô đúng.");
            }

            switch (file.Kind)
            {
                case SentenceSetKind.Jlpt:
                    // Đúng dạng đề thật: 4 lựa chọn, một thứ tự duy nhất, có phần câu cho sẵn.
                    if (item.Star is null) errors.Add($"{p}: bộ JLPT bắt buộc có Star (0–3).");
                    if (chunks.Count != 4) errors.Add($"{p}: bộ JLPT phải có đúng 4 ô.");
                    if (item.Distractors is { Count: > 0 }) errors.Add($"{p}: bộ JLPT không dùng Distractors.");
                    if (item.Alternatives is { Count: > 0 }) errors.Add($"{p}: câu ★ chỉ được có một thứ tự đúng.");
                    if (string.IsNullOrWhiteSpace(item.Prefix) && string.IsNullOrWhiteSpace(item.Suffix))
                        errors.Add($"{p}: bộ JLPT cần Prefix hoặc Suffix (phần câu cho sẵn).");
                    break;
                case SentenceSetKind.Conversation:
                    if (string.IsNullOrWhiteSpace(item.Context)) errors.Add($"{p}: bộ giao tiếp bắt buộc có Context (câu của người kia).");
                    if (item.Star is not null) errors.Add($"{p}: Star chỉ dùng cho bộ JLPT.");
                    break;
                default:
                    if (item.Star is not null) errors.Add($"{p}: Star chỉ dùng cho bộ JLPT.");
                    break;
            }
        }
        return errors;
    }

    /// <param name="files">Các file đã đọc và kiểm tra hợp lệ (tên file tương đối, nội dung).</param>
    /// <param name="removeMissing">Xoá câu/bộ không còn trong file nào (chỉ bật khi mọi file hợp lệ, để file lỗi không làm mất dữ liệu).</param>
    public async Task<SentenceSyncResult> SyncAsync(
        IReadOnlyList<(string Name, SentenceSetFile File)> files, bool removeMissing, List<string> errors, CancellationToken ct)
    {
        var sets = await db.SentenceSets.ToDictionaryAsync(s => s.Code, ct);
        var sentences = await db.Sentences.ToDictionaryAsync(s => s.Text, ct);
        var seenSets = new Dictionary<string, string>();
        var seenTexts = new Dictionary<string, string>();
        int created = 0, updated = 0;

        foreach (var (name, file) in files)
        {
            var code = file.Code!;
            if (!seenSets.TryAdd(code, name))
            {
                errors.Add($"{name}: trùng mã bộ {code} với {seenSets[code]}.");
                continue;
            }
            if (!sets.TryGetValue(code, out var set))
            {
                set = new SentenceSet { Code = code };
                db.SentenceSets.Add(set);
                sets[code] = set;
            }
            set.Level = file.Level!.Value;
            set.Kind = file.Kind!.Value;
            set.Difficulty = file.Difficulty!.Value;
            set.Title = file.Title!;
            set.Description = file.Description;
            set.Source = name.Replace('\\', '/');

            for (var i = 0; i < file.Items.Count; i++)
            {
                var item = file.Items[i];
                var text = TextOf(item);
                if (!seenTexts.TryAdd(text, name))
                {
                    errors.Add($"{name}: Items[{i}] trùng câu với {seenTexts[text]}: {text}");
                    continue;
                }

                if (!sentences.TryGetValue(text, out var s))
                {
                    s = new Sentence { Text = text };
                    db.Sentences.Add(s);
                    created++;
                }
                else updated++;

                s.Set = set;
                s.Order = i;
                s.Meaning = item.Meaning!;
                s.Chunks = [.. item.Chunks!];
                s.Alternatives = (item.Alternatives ?? []).Select(a => a.ToList()).ToList();
                s.Distractors = [.. item.Distractors ?? []];
                s.Prefix = item.Prefix;
                s.Suffix = item.Suffix;
                s.Star = item.Star;
                s.Context = item.Context;
                s.ContextMeaning = item.ContextMeaning;
                s.Reading = item.Reading;
                s.Grammar = item.Grammar;
                s.Note = item.Note;
            }
        }
        await db.SaveChangesAsync(ct);

        var removed = 0;
        if (removeMissing)
        {
            // Xoá câu trước (đã chuyển bộ thì giữ nguyên lịch sử), rồi mới xoá bộ trống.
            var staleSentences = sentences.Values.Where(s => !seenTexts.ContainsKey(s.Text)).ToList();
            db.Sentences.RemoveRange(staleSentences);
            removed = staleSentences.Count;
            await db.SaveChangesAsync(ct);

            db.SentenceSets.RemoveRange(sets.Values.Where(s => !seenSets.ContainsKey(s.Code)));
            await db.SaveChangesAsync(ct);
        }

        return new SentenceSyncResult(seenSets.Count, created, updated, removed);
    }
}
