using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;

namespace JapaneseLearning.Api.Features.Grammar;

/// <summary>
/// Một file <c>content/grammar/Nx.json</c>: toàn bộ mẫu ngữ pháp của một cấp độ.
/// Dùng chung làm DTO trả về cho trang Ngữ pháp (không lưu DB, đọc thẳng từ file).
/// </summary>
public record GrammarBook
{
    [Required] public JlptLevel? Level { get; init; }
    [Required, MaxLength(200)] public string? Title { get; init; }
    [MaxLength(1000)] public string? Description { get; init; }
    [Required, MinLength(1)] public List<GrammarPoint> Items { get; init; } = [];
}

public record GrammarPoint
{
    /// <summary>Mã dạng "N3-01": cấp độ + số thứ tự 2 chữ số. Đề và bộ ghép câu tham chiếu ngữ pháp bằng mã này.</summary>
    [Required, MaxLength(10)] public string? Id { get; init; }
    /// <summary>Mẫu ngữ pháp, vd "〜うちに".</summary>
    [Required, MaxLength(100)] public string? Pattern { get; init; }
    /// <summary>Nghĩa ngắn (tiếng Việt).</summary>
    [Required, MaxLength(200)] public string? Meaning { get; init; }
    /// <summary>Cách nối, vd "Vる・Vない／Nの ＋ うちに".</summary>
    [MaxLength(300)] public string? Form { get; init; }
    /// <summary>Nhóm để lọc trên trang (Thời gian, Nguyên nhân…).</summary>
    [Required, MaxLength(50)] public string? Group { get; init; }
    [Required, MinLength(1)] public List<GrammarUsage> Usages { get; init; } = [];
    /// <summary>Lưu ý / phân biệt (một hai câu).</summary>
    [MaxLength(500)] public string? Note { get; init; }
}

/// <summary>Một cách dùng của mẫu; mẫu chỉ có một nghĩa thì bỏ trống <see cref="Meaning"/>.</summary>
public record GrammarUsage
{
    [MaxLength(200)] public string? Meaning { get; init; }
    [MaxLength(300)] public string? Form { get; init; }
    [Required, MinLength(1), MaxLength(4)] public List<GrammarExample> Examples { get; init; } = [];
}

/// <param name="Ja">Câu tiếng Nhật, phần ngữ pháp viết <c>__như thế này__</c> để gạch chân.</param>
/// <param name="Vi">Nghĩa tiếng Việt.</param>
public record GrammarExample
{
    [Required, MaxLength(200)] public string? Ja { get; init; }
    [Required, MaxLength(200)] public string? Vi { get; init; }
}
