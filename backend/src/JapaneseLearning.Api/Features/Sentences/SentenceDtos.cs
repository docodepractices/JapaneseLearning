using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;

namespace JapaneseLearning.Api.Features.Sentences;

/// <summary>Một file <c>content/sentences/Nx/Nx-Knn-ten.json</c>: một bộ câu.</summary>
public record SentenceSetFile
{
    /// <summary>Vd "N3-G01" (G = giao tiếp, J = JLPT ★, M = mẫu câu).</summary>
    [Required, MaxLength(10)] public string? Code { get; init; }
    [Required] public JlptLevel? Level { get; init; }
    [Required] public SentenceSetKind? Kind { get; init; }
    [Required] public SentenceDifficulty? Difficulty { get; init; }
    [Required, MaxLength(200)] public string? Title { get; init; }
    [MaxLength(500)] public string? Description { get; init; }
    [Required, MinLength(1)] public List<SentenceItem> Items { get; init; } = [];
}

public record SentenceItem
{
    /// <summary>Nghĩa tiếng Việt của câu cần ghép.</summary>
    [Required, MaxLength(300)] public string? Meaning { get; init; }
    /// <summary>Các ô chữ theo thứ tự đúng.</summary>
    [Required, MinLength(2), MaxLength(14)] public List<string>? Chunks { get; init; }
    public List<List<string>>? Alternatives { get; init; }
    public List<string>? Distractors { get; init; }
    [MaxLength(200)] public string? Prefix { get; init; }
    [MaxLength(200)] public string? Suffix { get; init; }
    [Range(0, 3)] public int? Star { get; init; }
    [MaxLength(300)] public string? Context { get; init; }
    [MaxLength(300)] public string? ContextMeaning { get; init; }
    [MaxLength(300)] public string? Reading { get; init; }
    [MaxLength(100)] public string? Grammar { get; init; }
    [MaxLength(1000)] public string? Note { get; init; }
}

public record SentenceDto(
    int Id,
    int Order,
    string Text,
    string Meaning,
    IReadOnlyList<string> Chunks,
    IReadOnlyList<List<string>> Alternatives,
    IReadOnlyList<string> Distractors,
    string? Prefix,
    string? Suffix,
    int? Star,
    string? Context,
    string? ContextMeaning,
    string? Reading,
    string? Grammar,
    string? Note,
    int PlayCount,
    int? LastMistakes);

/// <param name="Played">Số câu đã ghép ít nhất một lần.</param>
/// <param name="Perfect">Số câu lần gần nhất ghép không sai.</param>
/// <param name="Pending">Số câu lần gần nhất còn sai (cần ôn lại).</param>
public record SentenceSetSummary(
    int Id,
    string Code,
    JlptLevel Level,
    SentenceSetKind Kind,
    SentenceDifficulty Difficulty,
    string Title,
    string? Description,
    int Total,
    int Played,
    int Perfect,
    int Pending);

public record SentenceSetDetail(SentenceSetSummary Set, IReadOnlyList<SentenceDto> Sentences);

public record SentenceResultRequest([Range(0, 1000)] int Mistakes);

public record SentenceSyncResult(int Sets, int Created, int Updated, int Removed);
