using System.Text.Json;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;

namespace JapaneseLearning.Tests;

public class ExamImportValidationTests
{
    [Fact]
    public void Seed_files_are_valid()
    {
        var seedDir = Path.Combine(AppContext.BaseDirectory, "Data", "Seed");
        var files = Directory.GetFiles(seedDir, "*.json");
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var req = JsonSerializer.Deserialize<ExamImportRequest>(File.ReadAllText(file), DbSeeder.JsonOptions)!;
            Assert.Empty(ExamImportService.Validate(req));
            Assert.All(req.Questions, q => Assert.NotEmpty(q.Vocabularies));
        }
    }

    [Fact]
    public void Question_with_two_correct_options_is_rejected()
    {
        var req = new ExamImportRequest
        {
            Title = "x",
            Level = Api.Domain.JlptLevel.N5,
            Questions =
            [
                new QuestionImport
                {
                    Section = Api.Domain.QuestionSection.Grammar,
                    Content = "c",
                    Explanation = "e",
                    Options = [new() { Content = "a", IsCorrect = true }, new() { Content = "b", IsCorrect = true }],
                },
            ],
        };

        var errors = ExamImportService.Validate(req);

        Assert.True(errors.ContainsKey("Questions[0].Options"));
    }
}
