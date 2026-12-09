using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.Vocabularies;

[ApiController]
[Route("api/vocabularies")]
public class VocabulariesController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Tìm kiếm từ vựng theo cách viết, kana, romaji, Hán Việt hoặc nghĩa.</summary>
    [HttpGet]
    public async Task<PagedResult<VocabularyDto>> Search(
        string? q, JlptLevel? level, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Vocabularies.AsNoTracking();
        if (level is not null) query = query.Where(v => v.Level == level);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(VocabularySearch.Matches(q));

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(v => v.Reading)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(VocabularyDto.Projection)
            .ToListAsync(ct);
        return new PagedResult<VocabularyDto>(items, total, page, pageSize);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VocabularyDto>> Get(int id, CancellationToken ct)
    {
        var dto = await db.Vocabularies.AsNoTracking().Where(v => v.Id == id)
            .Select(VocabularyDto.Projection).FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : dto;
    }

    [HttpPost]
    public async Task<ActionResult<VocabularyDto>> Create(VocabularyInput input, CancellationToken ct)
    {
        if (await ExistsAsync(input, excludeId: null, ct))
            return Problem($"Từ '{input.Term}' ({input.Reading}) đã tồn tại.", statusCode: 409);

        var entity = input.ToEntity(clock.GetUtcNow().UtcDateTime);
        db.Vocabularies.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = entity.Id }, await LoadAsync(entity.Id, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<VocabularyDto>> Update(int id, VocabularyInput input, CancellationToken ct)
    {
        var entity = await db.Vocabularies.FindAsync([id], ct);
        if (entity is null) return NotFound();
        if (await ExistsAsync(input, excludeId: id, ct))
            return Problem($"Từ '{input.Term}' ({input.Reading}) đã tồn tại.", statusCode: 409);

        input.ApplyTo(entity);
        await db.SaveChangesAsync(ct);
        return await LoadAsync(id, ct);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.Vocabularies.Where(v => v.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private Task<bool> ExistsAsync(VocabularyInput input, int? excludeId, CancellationToken ct)
    {
        var term = input.Term.Trim();
        var reading = input.Reading.Trim();
        return db.Vocabularies.AnyAsync(v => v.Term == term && v.Reading == reading && v.Id != excludeId, ct);
    }

    private Task<VocabularyDto> LoadAsync(int id, CancellationToken ct) =>
        db.Vocabularies.AsNoTracking().Where(v => v.Id == id).Select(VocabularyDto.Projection).FirstAsync(ct);
}
