namespace JapaneseLearning.Api.Domain;

/// <summary>
/// Một lượt làm đề, gồm 2 giai đoạn:
/// 1. Làm bài: trả lời mỗi câu một lần, nộp bài → chốt điểm (<see cref="CorrectCount"/>).
/// 2. Sửa câu sai: các câu sai/bỏ trống phải được làm lại tới khi chọn đúng
///    (<see cref="MistakesResolvedAt"/> khác null = đã sửa xong).
/// </summary>
public class ExamAttempt
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }

    /// <summary>Số câu sai + bỏ trống, chốt lúc nộp bài.</summary>
    public int MistakeCount { get; set; }
    public DateTime? MistakesResolvedAt { get; set; }

    public List<AttemptAnswer> Answers { get; set; } = [];
    public List<RetryAnswer> RetryAnswers { get; set; } = [];
}

public class AttemptAnswer
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int SelectedOptionId { get; set; }
    public QuestionOption SelectedOption { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public DateTime AnsweredAt { get; set; }
}

/// <summary>Một lần làm lại câu sai sau khi nộp bài. Câu được coi là "đã sửa" khi có một lần làm lại đúng.</summary>
public class RetryAnswer
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int SelectedOptionId { get; set; }
    public QuestionOption SelectedOption { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public DateTime AnsweredAt { get; set; }
}
