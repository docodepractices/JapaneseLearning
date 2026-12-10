using System.Text.Json;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.NewWords;
using JapaneseLearning.Api.Features.Sentences;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Admin;

/// <param name="Root">Thư mục content đã dùng (null nếu chưa cấu hình / không tồn tại).</param>
/// <param name="ExamsImported">Mã các đề vừa nhập.</param>
/// <param name="ExamsUnchanged">Số đề đã có sẵn trong DB (bỏ qua).</param>
public record ContentSyncResult(
    string? Root,
    IReadOnlyList<string> ExamsImported,
    int ExamsUnchanged,
    int VocabularyFiles,
    int VocabulariesCreated,
    int VocabulariesUpdated,
    int FlashcardsAdded,
    SentenceSyncResult Sentences,
    IReadOnlyList<string> Errors);

/// <summary>
/// Thư mục <c>content/</c> trong repo là nơi lưu gốc của đề và từ vựng (JSON); DB được dựng lại từ đó:
/// <list type="bullet">
/// <item><c>content/exams/Nx/Nx-xxxx-*.json</c> — định dạng <see cref="ExamImportRequest"/>, bắt buộc có <c>code</c>.
/// Đề chưa có mã trong DB sẽ được nhập; đề đã có thì bỏ qua (không ghi đè lịch sử làm bài).</item>
/// <item><c>content/vocabularies/*.json</c> — định dạng <see cref="VocabularyImportRequest"/>. Upsert từ vựng;
/// chỉ tạo flashcard cho từ mới xuất hiện trong DB.</item>
/// <item><c>content/sentences/Nx/Nx-Knn-*.json</c> — định dạng <see cref="SentenceSetFile"/>, mỗi file một bộ câu ghép.
/// Upsert bộ theo mã, câu theo câu tiếng Nhật; câu/bộ không còn trong file nào thì bị xoá (chỉ khi mọi file hợp lệ).</item>
/// </list>
/// File lỗi được báo trong <see cref="ContentSyncResult.Errors"/>, không chặn các file khác.
/// </summary>
public class ContentSyncService(
    AppDbContext db,
    ExamImportService exams,
    VocabularyImportService vocabularies,
    SentenceImportService sentences,
    IConfiguration config,
    IHostEnvironment env)
{
    public string? Root =>
        config["Content:Path"] is { Length: > 0 } path ? Path.GetFullPath(Path.Combine(env.ContentRootPath, path)) : null;

    public async Task<ContentSyncResult> SyncAsync(CancellationToken ct = default)
    {
        var root = Root;
        if (root is null || !Directory.Exists(root))
            return new ContentSyncResult(null, [], 0, 0, 0, 0, 0, new SentenceSyncResult(0, 0, 0, 0), []);

        var errors = new List<string>();
        var imported = new List<string>();
        var unchanged = 0;
        var existingCodes = (await db.Exams.Select(e => e.Code).ToListAsync(ct)).ToHashSet();

        foreach (var file in Files(root, "exams"))
        {
            var name = Path.GetRelativePath(root, file);
            try
            {
                var req = await ReadAsync<ExamImportRequest>(file, ct);
                var problems = ModelValidator.Validate(req)
                    .Concat(ExamImportService.Validate(req).SelectMany(e => e.Value.Select(m => $"{e.Key}: {m}")))
                    .ToList();
                if (req.Code is null) problems.Add("Thiếu trường code (vd \"N2-0001\").");
                if (problems.Count > 0)
                {
                    errors.Add($"{name}: {string.Join("; ", problems)}");
                    continue;
                }
                if (!existingCodes.Add(req.Code!))
                {
                    unchanged++;
                    continue;
                }
                await exams.ImportAsync(req, ct);
                imported.Add(req.Code!);
            }
            catch (Exception ex) when (ex is JsonException or IOException or DbUpdateException)
            {
                db.ChangeTracker.Clear();
                errors.Add($"{name}: {ex.Message}");
            }
        }

        int vocabFiles = 0, created = 0, updated = 0, cards = 0;
        foreach (var file in Files(root, "vocabularies"))
        {
            var name = Path.GetRelativePath(root, file);
            try
            {
                var req = await ReadAsync<VocabularyImportRequest>(file, ct);
                var problems = ModelValidator.Validate(req);
                if (problems.Count > 0)
                {
                    errors.Add($"{name}: {string.Join("; ", problems)}");
                    continue;
                }
                var r = await vocabularies.ImportAsync(req, fromContentSync: true, ct);
                vocabFiles++;
                created += r.VocabulariesCreated;
                updated += r.VocabulariesUpdated;
                cards += r.FlashcardsAdded;
            }
            catch (Exception ex) when (ex is JsonException or IOException or DbUpdateException)
            {
                db.ChangeTracker.Clear();
                errors.Add($"{name}: {ex.Message}");
            }
        }

        var sentenceResult = await SyncSentencesAsync(root, errors, ct);

        return new ContentSyncResult(root, imported, unchanged, vocabFiles, created, updated, cards, sentenceResult, errors);
    }

    private async Task<SentenceSyncResult> SyncSentencesAsync(string root, List<string> errors, CancellationToken ct)
    {
        var files = new List<(string, SentenceSetFile)>();
        var allValid = true;
        foreach (var file in Files(root, "sentences"))
        {
            var name = Path.GetRelativePath(root, file);
            try
            {
                var req = await ReadAsync<SentenceSetFile>(file, ct);
                var problems = ModelValidator.Validate(req).Concat(SentenceImportService.Validate(req)).ToList();
                var folder = new DirectoryInfo(Path.GetDirectoryName(file)!).Name;
                if (req.Level is { } level && level.ToString() != folder)
                    problems.Add($"Level {level} không khớp thư mục {folder}.");
                if (req.Code is { } code && !Path.GetFileName(file).StartsWith(code + "-"))
                    problems.Add($"Tên file phải bắt đầu bằng mã bộ \"{code}-\".");
                if (problems.Count > 0)
                {
                    allValid = false;
                    errors.Add($"{name}: {string.Join("; ", problems)}");
                    continue;
                }
                files.Add((name, req));
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                allValid = false;
                errors.Add($"{name}: {ex.Message}");
            }
        }

        try
        {
            return await sentences.SyncAsync(files, removeMissing: allValid, errors, ct);
        }
        catch (DbUpdateException ex)
        {
            db.ChangeTracker.Clear();
            errors.Add($"sentences: {ex.Message}");
            return new SentenceSyncResult(files.Count, 0, 0, 0);
        }
    }

    private static IEnumerable<string> Files(string root, string folder)
    {
        var dir = Path.Combine(root, folder);
        return Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            : [];
    }

    private static async Task<T> ReadAsync<T>(string file, CancellationToken ct)
    {
        await using var stream = File.OpenRead(file);
        return await JsonSerializer.DeserializeAsync<T>(stream, DbSeeder.JsonOptions, ct)
               ?? throw new JsonException("File rỗng.");
    }
}
