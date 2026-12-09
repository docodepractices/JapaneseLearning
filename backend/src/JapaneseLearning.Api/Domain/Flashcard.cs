namespace JapaneseLearning.Api.Domain;

/// <summary>Một từ người học đã chọn ghi nhớ, kèm trạng thái lặp lại ngắt quãng (SM-2).</summary>
public class Flashcard
{
    public int Id { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary Vocabulary { get; set; } = null!;

    /// <summary>Câu hỏi mà từ này được thêm từ đó (để quay lại xem ngữ cảnh).</summary>
    public int? SourceQuestionId { get; set; }
    public Question? SourceQuestion { get; set; }

    public int Repetitions { get; set; }
    public double EaseFactor { get; set; } = Srs.DefaultEaseFactor;
    public int IntervalDays { get; set; }
    public int Lapses { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? LastReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<ReviewLog> ReviewLogs { get; set; } = [];
}

public class ReviewLog
{
    public long Id { get; set; }
    public int FlashcardId { get; set; }
    public Flashcard Flashcard { get; set; } = null!;
    public ReviewRating Rating { get; set; }
    public int IntervalDays { get; set; }
    public double EaseFactor { get; set; }
    public DateTime ReviewedAt { get; set; }
}

public static class Srs
{
    public const double DefaultEaseFactor = 2.5;
    public const double MinEaseFactor = 1.3;
}
