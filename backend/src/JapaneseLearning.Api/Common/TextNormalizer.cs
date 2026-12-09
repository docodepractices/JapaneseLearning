using System.Globalization;
using System.Text;

namespace JapaneseLearning.Api.Common;

public static class TextNormalizer
{
    /// <summary>
    /// Bỏ dấu tiếng Việt + chữ thường: "HỌC HIỆU" → "hoc hieu", "Đường" → "duong".
    /// Chỉ dùng cho văn bản Latin: với kana, NFD sẽ tách cả dấu ゛ (が → か).
    /// </summary>
    public static string RemoveDiacritics(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var decomposed = text.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
