using System.Text.Json;
using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Features.Admin;

namespace JapaneseLearning.Tests;

public class ExamImportValidationTests
{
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
