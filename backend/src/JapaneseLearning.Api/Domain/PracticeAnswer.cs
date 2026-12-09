namespace JapaneseLearning.Api.Domain;

/// <summary>Một lần trả lời trong chế độ "Ôn câu sai" (câu lấy từ lịch sử làm đề, không gắn với lượt làm nào).</summary>
public class PracticeAnswer
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int SelectedOptionId { get; set; }
    public QuestionOption SelectedOption { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public DateTime AnsweredAt { get; set; }
}
