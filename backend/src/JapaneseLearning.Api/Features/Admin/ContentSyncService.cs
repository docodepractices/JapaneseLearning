using System.Text.Json;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.NewWords;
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
    IReadOnlyList<string> Errors);

/// <summary>
/// Thư mục <c>content/</c> trong repo là nơi lưu gốc của đề và từ vựng (JSON); DB được dựng lại từ đó:
/// <list type="bullet">
/// <item><c>content/exams/Nx/Nx-xxxx-*.json</c> — định dạng <see cref="ExamImportRequest"/>, bắt buộc có <c>code</c>.
/// Đề chưa có mã trong DB sẽ được nhập; đề đã có thì bỏ qua (không ghi đè lịch sử làm bài).</item>
/// <item><c>content/vocabularies/*.json</c> — định dạng <see cref="VocabularyImportRequest"/>. Upsert từ vựng;
/// chỉ tạo flashcard cho từ mới xuất hiện trong DB.</item>
/// </list>
/// File lỗi được báo trong <see cref="ContentSyncResult.Errors"/>, không chặn các file khác.
/// </summary>
public class ContentSyncService(
    AppDbContext db,
    ExamImportService exams,
    VocabularyImportService vocabularies,
    IConfiguration config,
    IHostEnvironment env)
{
    public string? Root =>
        config["Content:Path"] is { Length: > 0 } path ? Path.GetFullPath(Path.Combine(env.ContentRootPath, path)) : null;

    public async Task<ContentSyncResult> SyncAsync(CancellationToken ct = default)
    {
        var root = Root;
        if (root is null || !Directory.Exists(root))
            return new ContentSyncResult(null, [], 0, 0, 0, 0, 0, []);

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

        return new ContentSyncResult(root, imported, unchanged, vocabFiles, created, updated, cards, errors);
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
