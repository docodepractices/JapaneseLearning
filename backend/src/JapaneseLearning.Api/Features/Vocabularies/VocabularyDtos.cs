using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using JapaneseLearning.Api.Domain;

namespace JapaneseLearning.Api.Features.Vocabularies;

/// <param name="FlashcardId">Khác null nếu từ đã có trong bộ flashcard.</param>
public record VocabularyDto(
    int Id,
    string Term,
    string Reading,
    string? Romaji,
    string? HanViet,
    string Meaning,
    string? WordType,
    JlptLevel? Level,
    string? Example,
    string? ExampleReading,
    string? ExampleMeaning,
    string? Origin,
    string? Note,
    int? FlashcardId)
{
    public static readonly Expression<Func<Vocabulary, VocabularyDto>> Projection = v => new VocabularyDto(
        v.Id, v.Term, v.Reading, v.Romaji, v.HanViet, v.Meaning, v.WordType, v.Level,
        v.Example, v.ExampleReading, v.ExampleMeaning, v.Origin, v.Note,
        v.Flashcard != null ? v.Flashcard.Id : null);
}

public record VocabularyInput
{
    [Required, MaxLength(100)] public required string Term { get; init; }
    [Required, MaxLength(100)] public required string Reading { get; init; }
    [MaxLength(100)] public string? Romaji { get; init; }
    [MaxLength(100)] public string? HanViet { get; init; }
    [Required] public required string Meaning { get; init; }
    [MaxLength(50)] public string? WordType { get; init; }
    public JlptLevel? Level { get; init; }
    public string? Example { get; init; }
    public string? ExampleReading { get; init; }
    public string? ExampleMeaning { get; init; }
    [MaxLength(100)] public string? Origin { get; init; }
    public string? Note { get; init; }

    public void ApplyTo(Vocabulary v)
    {
        v.Term = Term.Trim();
        v.Reading = Reading.Trim();
        v.Romaji = Romaji;
        v.HanViet = HanViet;
        v.Meaning = Meaning;
        v.WordType = WordType;
        v.Level = Level;
        v.Example = Example;
        v.ExampleReading = ExampleReading;
        v.ExampleMeaning = ExampleMeaning;
        v.Origin = Origin;
        v.Note = Note;
    }

    public Vocabulary ToEntity(DateTime nowUtc)
    {
        var v = new Vocabulary { Term = "", Reading = "", Meaning = "", CreatedAt = nowUtc };
        ApplyTo(v);
        return v;
    }
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
