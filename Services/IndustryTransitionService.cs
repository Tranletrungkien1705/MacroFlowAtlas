using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ truy vấn quy luật chuyển đổi thay thế ngành (ngành cũ suy giảm -> ngành mới thay thế)
/// hỗ trợ lọc đa khu vực bằng checkbox và khoảng thời gian tùy chọn kèm bằng chứng thực chứng.
/// </summary>
public class IndustryTransitionService : IIndustryTransitionService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo IndustryTransitionService.</summary>
    public IndustryTransitionService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<IndustryTransition>> GetTransitionsAsync(
        IEnumerable<string>? geoCodes,
        int? fromYear,
        int? toYear,
        CancellationToken ct = default)
    {
        var query = _db.IndustryTransitions.AsNoTracking().AsQueryable();

        var geoList = geoCodes?
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Select(g => g.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (geoList is { Count: > 0 })
        {
            query = query.Where(x => geoList.Contains(x.GeoCode));
        }

        if (fromYear.HasValue)
        {
            query = query.Where(x => x.ToYear >= fromYear.Value);
        }

        if (toYear.HasValue)
        {
            query = query.Where(x => x.FromYear <= toYear.Value);
        }

        return await query
            .AsNoTracking()
            .OrderBy(x => x.FromYear)
            .ThenByDescending(x => x.CapitalShiftPct)
            .ToListAsync(ct);
    }
}
