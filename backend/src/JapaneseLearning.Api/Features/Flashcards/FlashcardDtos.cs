using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.Flashcards;

public record FlashcardDto(
    int Id,
    VocabularyDto Vocabulary,
    int Repetitions,
    double EaseFactor,
    int IntervalDays,
    int Lapses,
    DateTime DueAt,
    DateTime? LastReviewedAt,
    DateTime CreatedAt,
    int? SourceQuestionId,
    int? SourceExamId)
{
    /// <summary>Thời điểm ôn tiếp theo nếu chọn từng mức đánh giá (để hiển thị trên nút bấm).</summary>
    public IReadOnlyList<ReviewPreview> Previews { get; init; } = [];

    public static readonly Expression<Func<Flashcard, FlashcardDto>> Projection = c => new FlashcardDto(
        c.Id,
        new VocabularyDto(
            c.Vocabulary.Id, c.Vocabulary.Term, c.Vocabulary.Reading, c.Vocabulary.Romaji, c.Vocabulary.HanViet,
            c.Vocabulary.Meaning, c.Vocabulary.WordType, c.Vocabulary.Level, c.Vocabulary.Example,
            c.Vocabulary.ExampleReading, c.Vocabulary.ExampleMeaning, c.Vocabulary.Origin, c.Vocabulary.Note, c.Id),
        c.Repetitions, c.EaseFactor, c.IntervalDays, c.Lapses, c.DueAt, c.LastReviewedAt, c.CreatedAt,
        c.SourceQuestionId,
        c.SourceQuestion != null ? c.SourceQuestion.ExamId : null);

    public FlashcardDto WithPreviews(DateTime nowUtc)
    {
        var state = new SrsState(Repetitions, EaseFactor, IntervalDays, Lapses);
        return this with
        {
            Previews = Enum.GetValues<ReviewRating>()
                .Select(r => new ReviewPreview(r, Sm2Scheduler.Review(state, r, nowUtc).DueAt))
                .ToList(),
        };
    }
}

public record ReviewPreview(ReviewRating Rating, DateTime DueAt);

public record AddFlashcardRequest([Range(1, int.MaxValue)] int VocabularyId, int? SourceQuestionId);

public record ReviewRequest([Required] ReviewRating? Rating);

/// <param name="New">Chưa ôn lần nào.</param>
/// <param name="Learning">Đang học (khoảng cách &lt; 21 ngày).</param>
/// <param name="Mature">Đã nhớ lâu (khoảng cách ≥ 21 ngày).</param>
public record FlashcardStatsDto(int Total, int DueNow, int New, int Learning, int Mature, int ReviewedToday);
