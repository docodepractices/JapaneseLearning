using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.Flashcards;

public record FlashcardDto(
    int Id,
    VocabularyDto Vocabulary,
    int ForgotCount,
    DateTime? LastReviewedAt,
    DateTime CreatedAt,
    int? SourceQuestionId,
    int? SourceExamId)
{
    public static readonly Expression<Func<Flashcard, FlashcardDto>> Projection = c => new FlashcardDto(
        c.Id,
        new VocabularyDto(
            c.Vocabulary.Id, c.Vocabulary.Term, c.Vocabulary.Reading, c.Vocabulary.Romaji, c.Vocabulary.HanViet,
            c.Vocabulary.Meaning, c.Vocabulary.WordType, c.Vocabulary.Level, c.Vocabulary.Example,
            c.Vocabulary.ExampleReading, c.Vocabulary.ExampleMeaning, c.Vocabulary.Origin, c.Vocabulary.Note, c.Id),
        c.ForgotCount, c.LastReviewedAt, c.CreatedAt,
        c.SourceQuestionId,
        c.SourceQuestion != null ? c.SourceQuestion.ExamId : null);
}

public record AddFlashcardRequest([Range(1, int.MaxValue)] int VocabularyId, int? SourceQuestionId);

/// <param name="Total">Số thẻ còn phải nhớ (thẻ đã nhớ bị xoá nên không tính).</param>
/// <param name="New">Chưa ôn lần nào.</param>
/// <param name="Forgotten">Đã từng chọn "Chưa nhớ" (thẻ vẫn còn).</param>
/// <param name="ReviewedToday">Số thẻ chọn "Chưa nhớ" trong hôm nay.</param>
public record FlashcardStatsDto(int Total, int New, int Forgotten, int ReviewedToday);
