using System.Text.Json;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;
using JapaneseLearning.Api.Features.NewWords;

namespace JapaneseLearning.Tests;

/// <summary>Kiểm tra mọi file JSON trong thư mục content (đề + từ vựng) trước khi đồng bộ vào DB.</summary>
public class ContentFilesTests
{
    private static readonly string Root = FindContentRoot();

    private static string FindContentRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "content");
            if (Directory.Exists(Path.Combine(candidate, "exams"))) return candidate;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục content/exams.");
    }

    private static IEnumerable<string> Files(string folder) =>
        Directory.EnumerateFiles(Path.Combine(Root, folder), "*.json", SearchOption.AllDirectories);

    public static TheoryData<string> ExamFiles() => new(Files("exams").Select(f => Path.GetRelativePath(Root, f)));

    public static TheoryData<string> VocabularyFiles()
    {
        var files = Files("vocabularies").Select(f => Path.GetRelativePath(Root, f)).ToList();
        return files.Count > 0 ? new(files) : new(["<none>"]);
    }

    [Theory]
    [MemberData(nameof(ExamFiles))]
    public void Exam_file_is_valid(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        var req = JsonSerializer.Deserialize<ExamImportRequest>(File.ReadAllText(path), DbSeeder.JsonOptions)!;

        Assert.Empty(ModelValidator.Validate(req));
        Assert.Empty(ExamImportService.Validate(req));
        Assert.NotNull(req.Code);
        // Quy ước: content/exams/N2/N2-0001-ten-ngan.json
        Assert.StartsWith(req.Code, Path.GetFileName(path));
        Assert.Equal(req.Level.ToString(), new DirectoryInfo(Path.GetDirectoryName(path)!).Name);
    }

    [Fact]
    public void Exam_codes_are_unique()
    {
        var codes = Files("exams")
            .Select(f => JsonSerializer.Deserialize<ExamImportRequest>(File.ReadAllText(f), DbSeeder.JsonOptions)!.Code)
            .ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(VocabularyFiles))]
    public void Vocabulary_file_is_valid(string relativePath)
    {
        if (relativePath == "<none>") return;
        var req = JsonSerializer.Deserialize<VocabularyImportRequest>(
            File.ReadAllText(Path.Combine(Root, relativePath)), DbSeeder.JsonOptions)!;
        Assert.Empty(ModelValidator.Validate(req));
    }
}
