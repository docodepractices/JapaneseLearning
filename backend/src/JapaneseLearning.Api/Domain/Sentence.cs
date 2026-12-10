namespace JapaneseLearning.Api.Domain;

/// <summary>Loại bộ câu ghép.</summary>
public enum SentenceSetKind
{
    /// <summary>Giao tiếp: có câu của người kia (<see cref="Sentence.Context"/>), người học ghép câu đáp. Mã G.</summary>
    Conversation,
    /// <summary>Dạng 文の文法2 (★) của đề JLPT: câu có sẵn đầu/cuối, 4 ô trống, một ô đánh dấu ★. Mã J.</summary>
    Jlpt,
    /// <summary>Mẫu câu ngữ pháp: ghép cả câu từ nghĩa tiếng Việt. Mã M.</summary>
    Pattern,
}

/// <summary>
/// Độ khó do người soạn đánh giá cho cả bộ: không chỉ theo độ dài câu mà theo ngữ pháp
/// (mẫu cơ bản ↔ mẫu hay ra đề), văn phong (thân mật ↔ kính ngữ) và mức dễ nhầm trật tự.
/// </summary>
public enum SentenceDifficulty { Easy, Medium, Hard }

/// <summary>Một bộ câu ghép = một file <c>content/sentences/Nx/Nx-Knn-*.json</c>. Chơi theo bộ để không lặp lại.</summary>
public class SentenceSet
{
    public int Id { get; set; }
    /// <summary>Mã dạng "N3-G01": cấp độ + chữ cái loại (G/J/M) + số thứ tự.</summary>
    public string Code { get; set; } = "";
    public JlptLevel Level { get; set; }
    public SentenceSetKind Kind { get; set; }
    public SentenceDifficulty Difficulty { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>File nguồn trong content/.</summary>
    public string Source { get; set; } = "";

    public List<Sentence> Sentences { get; set; } = [];

    public static char KindLetter(SentenceSetKind kind) => kind switch
    {
        SentenceSetKind.Conversation => 'G',
        SentenceSetKind.Jlpt => 'J',
        _ => 'M',
    };
}

/// <summary>
/// Một câu trong bộ: người học bấm các ô chữ (<see cref="Chunks"/>) theo thứ tự.
/// Khoá tự nhiên là <see cref="Text"/> = Prefix + Chunks + Suffix (duy nhất toàn hệ thống).
/// </summary>
public class Sentence
{
    public int Id { get; set; }
    public int SetId { get; set; }
    public SentenceSet Set { get; set; } = null!;
    /// <summary>Vị trí trong bộ (0, 1, 2…).</summary>
    public int Order { get; set; }

    public string Text { get; set; } = "";
    /// <summary>Nghĩa tiếng Việt của câu cần ghép.</summary>
    public string Meaning { get; set; } = "";

    /// <summary>Các ô chữ theo thứ tự đúng.</summary>
    public List<string> Chunks { get; set; } = [];
    /// <summary>Các thứ tự khác cũng đúng, mỗi phần tử là một hoán vị của <see cref="Chunks"/>.</summary>
    public List<List<string>> Alternatives { get; set; } = [];
    /// <summary>Ô gây nhiễu, không thuộc câu.</summary>
    public List<string> Distractors { get; set; } = [];

    /// <summary>Phần câu cho sẵn trước / sau các ô trống (dạng ★ JLPT).</summary>
    public string? Prefix { get; set; }
    public string? Suffix { get; set; }
    /// <summary>Vị trí ô ★ (0–3) trong dạng JLPT; null với loại khác.</summary>
    public int? Star { get; set; }

    /// <summary>Câu của người kia trong hội thoại (tiếng Nhật) và nghĩa của nó.</summary>
    public string? Context { get; set; }
    public string? ContextMeaning { get; set; }

    public string? Reading { get; set; }
    /// <summary>Mẫu ngữ pháp chính, vd "〜おかげで".</summary>
    public string? Grammar { get; set; }
    /// <summary>Giải thích ngắn (tiếng Việt), hiện sau khi ghép xong.</summary>
    public string? Note { get; set; }

    public List<SentenceResult> Results { get; set; } = [];
}

/// <summary>Một lần ghép xong một câu.</summary>
public class SentenceResult
{
    public int Id { get; set; }
    public int SentenceId { get; set; }
    public Sentence Sentence { get; set; } = null!;
    /// <summary>Số lần chọn sai (dùng gợi ý cũng tính là một lần sai).</summary>
    public int Mistakes { get; set; }
    public DateTime CompletedAt { get; set; }
}
