namespace JapaneseLearning.Api.Domain;

public class Question
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;

    /// <summary>Thứ tự câu trong đề (1, 2, 3...).</summary>
    public int Order { get; set; }
    public QuestionSection Section { get; set; }

    /// <summary>Đoạn văn cho câu đọc hiểu (tuỳ chọn).</summary>
    public string? Passage { get; set; }

    /// <summary>Nội dung câu hỏi. Quy ước: phần gạch chân viết trong __hai dấu gạch dưới__.</summary>
    public required string Content { get; set; }

    /// <summary>Giải thích vì sao đáp án đúng.</summary>
    public required string Explanation { get; set; }

    public List<QuestionOption> Options { get; set; } = [];

    /// <summary>Các từ vựng liên quan mà người học có thể thêm vào flashcard.</summary>
    public List<Vocabulary> Vocabularies { get; set; } = [];
}

public class QuestionOption
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;

    /// <summary>Số thứ tự đáp án hiển thị (1-4).</summary>
    public int Order { get; set; }
    public required string Content { get; set; }
    public bool IsCorrect { get; set; }

    /// <summary>Giải thích riêng cho đáp án này (vd: vì sao sai) - tuỳ chọn.</summary>
    public string? Explanation { get; set; }
}
