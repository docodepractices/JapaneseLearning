using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.NewWords;

/// <param name="Context">Nội dung câu hỏi chứa từ (để biết nghĩa đúng theo ngữ cảnh).</param>
public record WordNoteDto(
    int Id,
    string Text,
    int? QuestionId,
    int? AttemptId,
    int? ExamId,
    string? ExamCode,
    string? ExamTitle,
    JlptLevel? Level,
    int? QuestionOrder,
    string? Context,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    int? VocabularyId);

public record AddWordNoteRequest(
    [Required, MaxLength(100)] string? Text,
    int? QuestionId,
    int? AttemptId);

/// <summary>Một từ để nhập. <see cref="NoteId"/>: ghi chú từ mới tương ứng (không bắt buộc — nếu bỏ trống sẽ tự khớp
/// các ghi chú chưa xử lý có chữ trùng Term hoặc Reading).</summary>
public record VocabularyImportItem : VocabularyInput
{
    public int? NoteId { get; init; }
}

public record VocabularyImportRequest
{
    [Required, MinLength(1)] public required List<VocabularyImportItem> Items { get; init; }

    /// <summary>Thêm luôn vào bộ flashcard (mặc định có).</summary>
    public bool AddToFlashcards { get; init; } = true;
}

public record VocabularyImportItemResult(string Term, string Reading, int VocabularyId, int? FlashcardId, IReadOnlyList<int> ResolvedNoteIds);

public record VocabularyImportResult(
    int VocabulariesCreated,
    int VocabulariesUpdated,
    int FlashcardsAdded,
    int NotesResolved,
    IReadOnlyList<VocabularyImportItemResult> Items);
