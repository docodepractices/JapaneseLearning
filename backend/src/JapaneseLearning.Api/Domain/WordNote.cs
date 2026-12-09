namespace JapaneseLearning.Api.Domain;

/// <summary>
/// Từ mới người học ghi lại trong lúc làm đề (chỉ có chữ, chưa có nghĩa). Sau đó danh sách được gửi cho Claude
/// soạn đầy đủ thông tin và nhập qua <c>POST /api/vocabularies/import</c> → từ được thêm vào flashcard,
/// ghi chú được đánh dấu đã xử lý.
/// </summary>
public class WordNote
{
    public int Id { get; set; }
    public required string Text { get; set; }

    /// <summary>Câu hỏi đang làm khi ghi từ (để biết ngữ cảnh / nghĩa đúng).</summary>
    public int? QuestionId { get; set; }
    public Question? Question { get; set; }
    public int? AttemptId { get; set; }
    public ExamAttempt? Attempt { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Khác null khi từ đã được nhập vào từ điển + flashcard.</summary>
    public DateTime? ProcessedAt { get; set; }
    public int? VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
}
