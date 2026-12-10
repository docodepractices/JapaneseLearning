using System.Text.Json;
using System.Text.Json.Serialization;
using JapaneseLearning.Api.Features.Admin;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Data;

public static class DbSeeder
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Áp dụng migration rồi đồng bộ đề + từ vựng từ thư mục content (xem <see cref="ContentSyncService"/>).</summary>
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbSeeder));

        await db.Database.MigrateAsync(ct);

        // Điền SearchText cho từ vựng có sẵn trước khi có cột này (SaveChanges tự tính lại).
        var stale = await db.Vocabularies.Where(v => v.SearchText == "").ToListAsync(ct);
        if (stale.Count > 0)
        {
            stale.ForEach(v => db.Entry(v).State = EntityState.Modified);
            await db.SaveChangesAsync(ct);
        }

        var sync = await scope.ServiceProvider.GetRequiredService<ContentSyncService>().SyncAsync(ct);
        if (sync.Root is null)
            logger.LogWarning("Không tìm thấy thư mục content (cấu hình Content:Path) — bỏ qua đồng bộ đề và từ vựng.");
        else
            logger.LogInformation(
                "Đồng bộ content: nhập {Imported} đề mới ({Codes}), {Unchanged} đề đã có; {VocabFiles} file từ vựng, {Created} từ mới, {Cards} thẻ mới; câu ghép: {SentenceCreated} mới, {SentenceUpdated} cập nhật, {SentenceRemoved} xoá",
                sync.ExamsImported.Count, string.Join(", ", sync.ExamsImported), sync.ExamsUnchanged,
                sync.VocabularyFiles, sync.VocabulariesCreated, sync.FlashcardsAdded,
                sync.Sentences.Created, sync.Sentences.Updated, sync.Sentences.Removed);
        foreach (var error in sync.Errors) logger.LogWarning("Lỗi file content: {Error}", error);
    }
}
