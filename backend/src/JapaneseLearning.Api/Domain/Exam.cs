namespace JapaneseLearning.Api.Domain;

public class Exam
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public JlptLevel Level { get; set; }
    /// <summary>Thời gian làm bài gợi ý (phút), null = không giới hạn.</summary>
    public int? DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<Question> Questions { get; set; } = [];
    public List<ExamAttempt> Attempts { get; set; } = [];
}
