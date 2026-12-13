using Microsoft.AspNetCore.Mvc;

namespace JapaneseLearning.Api.Features.Grammar;

/// <summary>Tra cứu ngữ pháp theo cấp độ, đọc thẳng từ <c>content/grammar/</c> (không lưu DB).</summary>
[ApiController]
public class GrammarController(GrammarService grammar) : ControllerBase
{
    /// <summary>Mọi cấp độ đã có file ngữ pháp, N5 → N1.</summary>
    [HttpGet("api/grammar")]
    public ActionResult<IReadOnlyList<GrammarBook>> List()
    {
        var errors = new List<string>();
        var books = grammar.Load(errors);
        if (errors.Count > 0) return Problem(string.Join("\n", errors), statusCode: 500, title: "File ngữ pháp bị lỗi");
        return books;
    }
}
