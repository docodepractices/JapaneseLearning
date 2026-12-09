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

    /// <summary>Áp dụng migration và nạp các đề mẫu trong Data/Seed nếu DB chưa có đề nào.</summary>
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

        if (await db.Exams.AnyAsync(ct)) return;

        var importer = scope.ServiceProvider.GetRequiredService<ExamImportService>();
        var seedDir = Path.Combine(AppContext.BaseDirectory, "Data", "Seed");
        if (!Directory.Exists(seedDir)) return;

        foreach (var file in Directory.EnumerateFiles(seedDir, "*.json").Order())
        {
            await using var stream = File.OpenRead(file);
            var req = await JsonSerializer.DeserializeAsync<ExamImportRequest>(stream, JsonOptions, ct)
                      ?? throw new InvalidOperationException($"File seed rỗng: {file}");
            var errors = ExamImportService.Validate(req);
            if (errors.Count > 0)
                throw new InvalidOperationException($"File seed không hợp lệ {file}: {string.Join("; ", errors.SelectMany(e => e.Value))}");

            var result = await importer.ImportAsync(req, ct);
            logger.LogInformation("Seeded exam '{Title}' ({Count} câu) từ {File}", req.Title, result.QuestionCount, Path.GetFileName(file));
        }
    }
}
