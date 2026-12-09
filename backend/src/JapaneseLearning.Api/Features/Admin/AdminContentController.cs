using Microsoft.AspNetCore.Mvc;

namespace JapaneseLearning.Api.Features.Admin;

[ApiController]
[Route("api/admin/content")]
public class AdminContentController(ContentSyncService sync) : ControllerBase
{
    /// <summary>
    /// Đồng bộ thư mục content vào DB ngay (không cần khởi động lại): nhập đề có mã chưa tồn tại, upsert từ vựng.
    /// </summary>
    [HttpPost("sync")]
    public Task<ContentSyncResult> Sync(CancellationToken ct) => sync.SyncAsync(ct);
}
