using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ truy vấn cấu trúc địa lý đa cấp và danh mục 2 tầng Ngành -> Phân ngành cụ thể.
/// </summary>
public class GeoHierarchyService : IGeoHierarchyService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo GeoHierarchyService với AppDbContext.</summary>
    public GeoHierarchyService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<GeoNode>> GetNodesAsync(
        int? level,
        string? parentCode,
        double? minLat,
        double? maxLat,
        double? minLng,
        double? maxLng,
        CancellationToken ct = default)
    {
        var query = _db.GeoNodes.AsNoTracking().AsQueryable();

        if (level.HasValue)
        {
            query = query.Where(x => x.Level == level.Value);
        }

        if (!string.IsNullOrWhiteSpace(parentCode))
        {
            var normalizedParent = parentCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.ParentCode != null && x.ParentCode.ToUpper() == normalizedParent);
        }

        if (minLat.HasValue && maxLat.HasValue && minLng.HasValue && maxLng.HasValue)
        {
            query = query.Where(x =>
                x.Lat >= minLat.Value && x.Lat <= maxLat.Value &&
                x.Lng >= minLng.Value && x.Lng <= maxLng.Value);
        }

        return await query
            .AsNoTracking()
            .OrderBy(x => x.Level)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<List<GeoNode>> GetBreadcrumbAsync(string geoCode, CancellationToken ct = default)
    {
        var chain = new List<GeoNode>();
        var currentCode = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (!string.IsNullOrWhiteSpace(currentCode) && visited.Add(currentCode))
        {
            var node = await _db.GeoNodes.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Code.ToUpper() == currentCode, ct);
            if (node == null)
            {
                break;
            }
            chain.Add(node);
            currentCode = node.ParentCode?.Trim().ToUpperInvariant() ?? string.Empty;
        }

        chain.Reverse();
        return chain;
    }

    /// <inheritdoc />
    public async Task<List<Sector>> GetSectorsAsync(CancellationToken ct = default)
    {
        return await _db.Sectors.AsNoTracking()
            .OrderByDescending(x => x.Code == "SERVICES")
            .ThenBy(x => x.Code)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<List<SubIndustry>> GetSubIndustriesAsync(string? sectorCode = null, CancellationToken ct = default)
    {
        var query = _db.SubIndustries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(sectorCode) &&
            !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.SectorCode == sec);
        }
        return await query
            .AsNoTracking()
            .OrderBy(x => x.SectorCode)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);
    }
}
