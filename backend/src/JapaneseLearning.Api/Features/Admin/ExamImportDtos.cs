using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.Admin;

/// <summary>Định dạng JSON để nhập/xuất cả một đề thi.</summary>
public record ExamImportRequest
{
    /// <summary>Mã đề "Nx-xxxx". Có thì dùng đúng mã này (file trong thư mục content luôn ghi mã); bỏ trống thì tự cấp số tiếp theo.</summary>
    [RegularExpression(@"^N[1-5]-\d{4}$", ErrorMessage = "Mã đề phải có dạng N2-0001.")]
    public string? Code { get; init; }

    [Required, MaxLength(200)] public required string Title { get; init; }
    public string? Description { get; init; }
    [Required] public JlptLevel? Level { get; init; }
    [Range(1, 300)] public int? DurationMinutes { get; init; }
    [Required, MinLength(1)] public required List<QuestionImport> Questions { get; init; }
}

public record QuestionImport
{
    [Required] public QuestionSection? Section { get; init; }
    public string? Passage { get; init; }
    /// <summary>Phần gạch chân đặt trong __hai dấu gạch dưới__.</summary>
    [Required] public required string Content { get; init; }
    [Required] public required string Explanation { get; init; }
    [Required, MinLength(2), MaxLength(6)] public required List<OptionImport> Options { get; init; }
    public List<VocabularyInput> Vocabularies { get; init; } = [];
}

public record OptionImport
{
    [Required] public required string Content { get; init; }
    public bool IsCorrect { get; init; }
    public string? Explanation { get; init; }
}

public record ExamImportResult(int ExamId, string Code, int QuestionCount, int VocabulariesCreated, int VocabulariesUpdated);
