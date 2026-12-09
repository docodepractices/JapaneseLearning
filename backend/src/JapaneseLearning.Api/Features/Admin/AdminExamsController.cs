using JapaneseLearning.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Admin;

[ApiController]
[Route("api/admin/exams")]
public class AdminExamsController(AppDbContext db, ExamImportService importer) : ControllerBase
{
    /// <summary>Nhập một đề thi hoàn chỉnh (câu hỏi, đáp án, giải thích, từ vựng) từ JSON.</summary>
    [HttpPost("import")]
    public async Task<ActionResult<ExamImportResult>> Import(ExamImportRequest req, CancellationToken ct)
    {
        var errors = ExamImportService.Validate(req);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));
        if (req.Code is not null && await importer.CodeExistsAsync(req.Code, ct))
            return Problem($"Đã có đề mã {req.Code}. Bỏ trường code để tự cấp mã mới, hoặc xoá đề cũ trước.", statusCode: 409);

        var result = await importer.ImportAsync(req, ct);
        return CreatedAtAction(nameof(Export), new { id = result.ExamId }, result);
    }

    /// <summary>Xuất đề ra JSON cùng định dạng với API nhập.</summary>
    [HttpGet("{id:int}/export")]
    public async Task<ActionResult<ExamImportRequest>> Export(int id, CancellationToken ct)
    {
        var dto = await importer.ExportAsync(id, ct);
        return dto is null ? NotFound() : dto;
    }

    /// <summary>Xoá đề (kèm toàn bộ câu hỏi và lịch sử làm bài). Từ vựng và flashcard được giữ lại.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.Exams.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }
}
