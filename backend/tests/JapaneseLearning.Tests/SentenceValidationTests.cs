using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Sentences;

namespace JapaneseLearning.Tests;

public class SentenceValidationTests
{
    private static SentenceSetFile SetWith(SentenceSetKind kind, string code, params SentenceItem[] items) =>
        new() { Code = code, Level = JlptLevel.N3, Kind = kind, Difficulty = SentenceDifficulty.Medium, Title = "t", Items = [.. items] };

    private static readonly SentenceItem Pattern = new()
    {
        Meaning = "m",
        Chunks = ["私は", "毎朝", "飲む。"],
        Alternatives = [["毎朝", "私は", "飲む。"]],
        Distractors = ["を"],
    };

    private static readonly SentenceItem Star = new()
    {
        Meaning = "m",
        Prefix = "彼は",
        Chunks = ["日本に", "来た", "ばかり", "なので"],
        Suffix = "、まだ慣れていない。",
        Star = 2,
    };

    [Fact]
    public void Valid_sets_have_no_errors()
    {
        Assert.Empty(SentenceImportService.Validate(SetWith(SentenceSetKind.Pattern, "N3-M01", Pattern)));
        Assert.Empty(SentenceImportService.Validate(SetWith(SentenceSetKind.Jlpt, "N3-J01", Star)));
        Assert.Empty(SentenceImportService.Validate(
            SetWith(SentenceSetKind.Conversation, "N3-G01", Pattern with { Context = "A：何してるの？" })));
    }

    [Theory]
    [InlineData("N2-M01")] // sai cấp độ
    [InlineData("N3-J01")] // sai chữ cái loại
    [InlineData("N3-M1")]  // sai định dạng
    public void Code_must_match_level_and_kind(string code) =>
        Assert.NotEmpty(SentenceImportService.Validate(SetWith(SentenceSetKind.Pattern, code, Pattern)));

    [Fact]
    public void Alternative_must_be_a_permutation_of_chunks()
    {
        var item = Pattern with { Alternatives = [["毎朝", "私が", "飲む。"], ["私は", "毎朝", "飲む。"]] };
        Assert.Equal(2, SentenceImportService.Validate(SetWith(SentenceSetKind.Pattern, "N3-M01", item)).Count);
    }

    [Fact]
    public void Distractor_cannot_equal_a_correct_chunk()
    {
        var item = Pattern with { Alternatives = null, Distractors = ["私は"] };
        Assert.Single(SentenceImportService.Validate(SetWith(SentenceSetKind.Pattern, "N3-M01", item)));
    }

    [Fact]
    public void Jlpt_item_needs_star_four_chunks_and_given_text()
    {
        var errors = SentenceImportService.Validate(SetWith(SentenceSetKind.Jlpt, "N3-J01", Pattern));
        // thiếu Star, 3 ô, có Distractors, có Alternatives, thiếu Prefix/Suffix
        Assert.Equal(5, errors.Count);
    }

    [Fact]
    public void Conversation_item_needs_context() =>
        Assert.Single(SentenceImportService.Validate(SetWith(SentenceSetKind.Conversation, "N3-G01", Pattern)));

    [Fact]
    public void Text_includes_prefix_and_suffix() =>
        Assert.Equal("彼は日本に来たばかりなので、まだ慣れていない。", SentenceImportService.TextOf(Star));
}
