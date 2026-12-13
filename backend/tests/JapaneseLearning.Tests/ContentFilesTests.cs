using System.Text.Json;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;
using JapaneseLearning.Api.Features.Grammar;
using JapaneseLearning.Api.Features.NewWords;
using JapaneseLearning.Api.Features.Sentences;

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

    public static TheoryData<string> SentenceFiles()
    {
        var dir = Path.Combine(Root, "sentences");
        var files = Directory.Exists(dir) ? Files("sentences").Select(f => Path.GetRelativePath(Root, f)).ToList() : [];
        return files.Count > 0 ? new(files) : new(["<none>"]);
    }

    private static SentenceSetFile ReadSentences(string path) =>
        JsonSerializer.Deserialize<SentenceSetFile>(File.ReadAllText(path), DbSeeder.JsonOptions)!;

    [Theory]
    [MemberData(nameof(SentenceFiles))]
    public void Sentence_set_file_is_valid(string relativePath)
    {
        if (relativePath == "<none>") return;
        var path = Path.Combine(Root, relativePath);
        var file = ReadSentences(path);

        Assert.Empty(ModelValidator.Validate(file));
        Assert.Empty(SentenceImportService.Validate(file));
        // Quy ước: content/sentences/N3/N3-G01-ten-ngan.json
        Assert.StartsWith(file.Code + "-", Path.GetFileName(path));
        Assert.Equal(file.Level.ToString(), new DirectoryInfo(Path.GetDirectoryName(path)!).Name);
    }

    [Fact]
    public void Sentence_sets_and_sentences_are_unique()
    {
        var dir = Path.Combine(Root, "sentences");
        if (!Directory.Exists(dir)) return;
        var files = Files("sentences").Select(ReadSentences).ToList();
        var codes = files.Select(f => f.Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
        var duplicates = files.SelectMany(f => f.Items.Select(SentenceImportService.TextOf))
            .GroupBy(t => t).Where(g => g.Count() > 1).Select(g => g.Key);
        Assert.Empty(duplicates);
    }

    public static TheoryData<string> GrammarFiles()
    {
        var dir = Path.Combine(Root, "grammar");
        var files = Directory.Exists(dir) ? Files("grammar").Select(f => Path.GetRelativePath(Root, f)).ToList() : [];
        return files.Count > 0 ? new(files) : new(["<none>"]);
    }

    [Theory]
    [MemberData(nameof(GrammarFiles))]
    public void Grammar_file_is_valid(string relativePath)
    {
        if (relativePath == "<none>") return;
        var path = Path.Combine(Root, relativePath);
        var book = GrammarService.Read(path);

        Assert.Empty(GrammarService.Validate(book));
        // Quy ước: content/grammar/N3.json
        Assert.Equal($"{book.Level}.json", Path.GetFileName(path));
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
