namespace JapaneseLearning.Api.Domain;

public class Vocabulary
{
    public int Id { get; set; }

    /// <summary>Cách viết (表記): 学校, 食べる, コーヒー...</summary>
    public required string Term { get; set; }

    /// <summary>Phiên âm kana: hiragana (がっこう) hoặc katakana với từ ngoại lai (コーヒー).</summary>
    public required string Reading { get; set; }

    public string? Romaji { get; set; }

    /// <summary>Âm Hán Việt, vd: HỌC HIỆU. Null với từ không có Kanji.</summary>
    public string? HanViet { get; set; }

    /// <summary>Nghĩa tiếng Việt.</summary>
    public required string Meaning { get; set; }

    /// <summary>Từ loại: danh từ, động từ nhóm 1, tính từ đuôi い...</summary>
    public string? WordType { get; set; }
    public JlptLevel? Level { get; set; }

    public string? Example { get; set; }
    public string? ExampleReading { get; set; }
    public string? ExampleMeaning { get; set; }
    /// <summary>Từ gốc của từ ngoại lai (katakana), vd: "coffee", "Arbeit (tiếng Đức)". Mặc định hiểu là tiếng Anh.</summary>
    public string? Origin { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Romaji + Hán Việt + nghĩa + từ gốc đã bỏ dấu, viết thường, để tìm kiếm không dấu.
    /// Tự cập nhật khi lưu (xem AppDbContext.SaveChangesAsync).
    /// </summary>
    public string SearchText { get; set; } = "";

    public List<Question> Questions { get; set; } = [];
    public Flashcard? Flashcard { get; set; }

    public string BuildSearchText() =>
        Common.TextNormalizer.RemoveDiacritics(string.Join(" | ", new[] { Romaji, HanViet, Meaning, Origin }.Where(s => !string.IsNullOrWhiteSpace(s))));
}
