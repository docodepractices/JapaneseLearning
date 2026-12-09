using System.Linq.Expressions;
using JapaneseLearning.Api.Common;
using JapaneseLearning.Api.Domain;

namespace JapaneseLearning.Api.Features.Vocabularies;

public static class VocabularySearch
{
    /// <summary>
    /// Khớp theo cách viết / kana (nguyên văn) hoặc romaji / Hán Việt / nghĩa (không dấu, không phân biệt hoa thường).
    /// Vd: "hoc" khớp "HỌC HIỆU", "truong" khớp "trường học", "がっ" khớp がっこう.
    /// </summary>
    public static Expression<Func<Vocabulary, bool>> Matches(string q)
    {
        var raw = q.Trim();
        var normalized = TextNormalizer.RemoveDiacritics(raw);
        return v => v.Term.Contains(raw) || v.Reading.Contains(raw) ||
                    (normalized != "" && v.SearchText.Contains(normalized));
    }
}
