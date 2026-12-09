namespace JapaneseLearning.Api.Domain;

public class Exam
{
    public int Id { get; set; }
    /// <summary>Số thứ tự của đề trong cùng cấp độ (1, 2, 3...), tự cấp khi nhập đề.</summary>
    public int Number { get; set; }

    /// <summary>Mã đề dạng "N3-0001" (cấp độ + số thứ tự 4 chữ số).</summary>
    public string Code { get; set; } = "";

    public required string Title { get; set; }
    public string? Description { get; set; }
    public JlptLevel Level { get; set; }
    /// <summary>Thời gian làm bài gợi ý (phút), null = không giới hạn.</summary>
    public int? DurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }

    public static string FormatCode(JlptLevel level, int number) => $"{level}-{number:D4}";

    public List<Question> Questions { get; set; } = [];
    public List<ExamAttempt> Attempts { get; set; } = [];
}
