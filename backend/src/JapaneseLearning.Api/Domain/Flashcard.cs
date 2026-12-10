namespace JapaneseLearning.Api.Domain;

/// <summary>
/// Một từ người học đang cần nhớ. Ôn chỉ có hai lựa chọn: "Chưa nhớ" → giữ thẻ (tăng <see cref="ForgotCount"/>),
/// "Đã nhớ" → xoá thẻ. Từ vựng (<see cref="Vocabulary"/>) vẫn giữ lại để đồng bộ <c>content/</c> không tạo lại thẻ.
/// </summary>
public class Flashcard
{
    public int Id { get; set; }
    public int VocabularyId { get; set; }
    public Vocabulary Vocabulary { get; set; } = null!;

    /// <summary>Câu hỏi mà từ này được thêm từ đó (để quay lại xem ngữ cảnh).</summary>
    public int? SourceQuestionId { get; set; }
    public Question? SourceQuestion { get; set; }

    /// <summary>Số lần ôn mà chọn "Chưa nhớ".</summary>
    public int ForgotCount { get; set; }
    public DateTime? LastReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
