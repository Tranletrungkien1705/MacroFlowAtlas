using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ quản lý luồng dòng chảy vĩ mô, chỉ số ngành và sự kiện lịch sử từ Cổ đại đến 2036.
/// </summary>
public class MacroFlowService : IMacroFlowService
{
    private readonly AppDbContext _db;

    /// <summary>Khởi tạo MacroFlowService.</summary>
    public MacroFlowService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<SectorFlowEdge>> GetFlowsAsync(
        int year,
        string? sectorCode,
        int? level = null,
        string? parentCode = null,
        string? subIndustryCode = null,
        CancellationToken ct = default)
    {
        IQueryable<SectorFlowEdge> baseQuery = _db.SectorFlowEdges.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(sectorCode) &&
            !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(x => x.SectorCode == sec);
        }

        var availableYears = await baseQuery
            .Select(x => x.Year)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);

        if (availableYears.Count == 0)
        {
            return new List<SectorFlowEdge>();
        }

        var targetYear = availableYears.Contains(year)
            ? year
            : availableYears.OrderBy(y => Math.Abs((long)y - year)).First();

        var query = baseQuery.Where(x => x.Year == targetYear);

        List<SectorFlowEdge> edges;
        if (!string.IsNullOrWhiteSpace(subIndustryCode) &&
            !subIndustryCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sub = subIndustryCode.Trim().ToUpperInvariant();
            var subMatches = await query
                .Where(x => x.SubIndustryCode == sub)
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ThenByDescending(x => x.FlowIntensity)
                .ToListAsync(ct);

            if (subMatches.Count > 0)
            {
                edges = subMatches;
            }
            else
            {
                // Nếu chưa có cạnh gắn subIndustryCode riêng, fallback về nhóm ngành cha của sub-industry đó
                var subInfo = await _db.SubIndustries.AsNoTracking().FirstOrDefaultAsync(x => x.Code == sub, ct);
                if (subInfo != null)
                {
                    query = _db.SectorFlowEdges.AsNoTracking()
                        .Where(x => x.Year == targetYear && x.SectorCode == subInfo.SectorCode);
                }

                edges = await query
                    .OrderByDescending(x => x.VolumeBillionUsd)
                    .ThenByDescending(x => x.FlowIntensity)
                    .ToListAsync(ct);
            }
        }
        else
        {
            edges = await query
                .OrderByDescending(x => x.VolumeBillionUsd)
                .ThenByDescending(x => x.FlowIntensity)
                .ToListAsync(ct);
        }

        if (level.HasValue || !string.IsNullOrWhiteSpace(parentCode))
        {
            var nodes = await _db.GeoNodes.AsNoTracking().ToListAsync(ct);
            var nodeMap = nodes.ToDictionary(n => n.Code, StringComparer.OrdinalIgnoreCase);
            bool hasParent = !string.IsNullOrWhiteSpace(parentCode);
            var prefix = hasParent ? parentCode!.Trim().ToUpperInvariant() : string.Empty;

            var filtered = edges.Where(edge =>
            {
                nodeMap.TryGetValue(edge.SourceGeoCode, out var src);
                nodeMap.TryGetValue(edge.TargetGeoCode, out var tgt);
                int srcLvl = src?.Level ?? 1;
                int tgtLvl = tgt?.Level ?? 1;

                if (!hasParent)
                {
                    if (level == 1)
                    {
                        // Ở góc nhìn Toàn cầu (level = 1, không có parentCode): giữ hành lang quốc tế/khu vực, tránh nhiễu bởi các cạnh nội tỉnh
                        return srcLvl <= 1 && tgtLvl <= 1;
                    }

                    int targetLvl = level!.Value;
                    return Math.Max(srcLvl, tgtLvl) >= Math.Max(0, targetLvl - 1)
                           && Math.Min(srcLvl, tgtLvl) <= targetLvl + 1;
                }

                bool matchParent =
                    IsGeoInSubtree(edge.SourceGeoCode, src, prefix) ||
                    IsGeoInSubtree(edge.TargetGeoCode, tgt, prefix);
                if (!matchParent) return false;

                if (level.HasValue)
                {
                    int targetLevel = level.Value;
                    if (targetLevel == 2)
                    {
                        // Cấp tỉnh (Level 2): giữ cả FDI ngoại -> tỉnh (1->2), liên tỉnh (2->2) và xuất/nhập quốc gia (1<->1)
                        return Math.Max(srcLvl, tgtLvl) <= 2;
                    }

                    return Math.Max(srcLvl, tgtLvl) >= Math.Max(0, targetLevel - 1)
                           && Math.Min(srcLvl, tgtLvl) <= targetLevel + 1;
                }

                return true;
            }).ToList();

            if (hasParent && level == 2)
            {
                // Nếu nhà đầu tư nước ngoài đã có luồng tới tỉnh con (VD: US -> VN-HCM), ẩn luồng trùng về tâm quốc gia (US -> VN)
                var investorsWithProvincialTargets = filtered
                    .Where(e => !IsPrefixOrChild(e.SourceGeoCode, prefix) && IsChildOfPrefix(e.TargetGeoCode, prefix))
                    .Select(e => e.SourceGeoCode.ToUpperInvariant())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (investorsWithProvincialTargets.Count > 0)
                {
                    filtered = filtered
                        .Where(e => !(e.TargetGeoCode.Equals(prefix, StringComparison.OrdinalIgnoreCase) &&
                                      investorsWithProvincialTargets.Contains(e.SourceGeoCode.ToUpperInvariant())))
                        .ToList();
                }
            }

            if (filtered.Count > 0)
            {
                return filtered;
            }
        }

        return edges;
    }

    private static bool IsPrefixOrChild(string code, string prefix) =>
        code.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
        code.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase);

    private static bool IsChildOfPrefix(string code, string prefix) =>
        code.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase);

    private static bool IsGeoInSubtree(string code, GeoNode? node, string prefix) =>
        IsPrefixOrChild(code, prefix) ||
        (node?.ParentCode?.Equals(prefix, StringComparison.OrdinalIgnoreCase) ?? false);

    /// <inheritdoc />
    public async Task<List<SectorFlowEdge>> UpsertFlowBatchAsync(
        IEnumerable<FlowEdgeUpsertRequest> requests,
        CancellationToken ct = default)
    {
        var reqList = requests.ToList();
        if (reqList.Count == 0)
        {
            return new List<SectorFlowEdge>();
        }

        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var saved = new List<SectorFlowEdge>();

        foreach (var req in reqList)
        {
            var srcCode = Truncate((req.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
            var tgtCode = Truncate((req.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
            nodes.TryGetValue(srcCode, out var srcNode);
            nodes.TryGetValue(tgtCode, out var tgtNode);

            double srcLat = req.SourceLat ?? srcNode?.Lat ?? 21.0285;
            double srcLng = req.SourceLng ?? srcNode?.Lng ?? 105.8542;
            double tgtLat = req.TargetLat ?? tgtNode?.Lat ?? 10.7769;
            double tgtLng = req.TargetLng ?? tgtNode?.Lng ?? 106.7009;
            string sector = Truncate(string.IsNullOrWhiteSpace(req.SectorCode)
                ? "SERVICES"
                : req.SectorCode.Trim().ToUpperInvariant(), 32);
            string? subCode = string.IsNullOrWhiteSpace(req.SubIndustryCode)
                ? null
                : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48);

            var existing = await _db.SectorFlowEdges.FirstOrDefaultAsync(x =>
                x.Year == req.Year &&
                x.SectorCode == sector &&
                x.SourceGeoCode == srcCode &&
                x.TargetGeoCode == tgtCode, ct);

            string label = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel)
                ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}"
                : req.DirectionLabel.Trim(), 200);

            string narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative)
                ? $"Luồng dịch chuyển {sector} năm {req.Year} quy mô {req.VolumeBillionUsd:0.##} tỷ USD."
                : req.Narrative.Trim(), 600);

            if (existing != null)
            {
                existing.SubIndustryCode = subCode ?? existing.SubIndustryCode;
                existing.SourceLat = srcLat;
                existing.SourceLng = srcLng;
                existing.TargetLat = tgtLat;
                existing.TargetLng = tgtLng;
                existing.FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100);
                existing.VolumeBillionUsd = req.VolumeBillionUsd;
                existing.GrowthRatePct = req.GrowthRatePct;
                existing.DirectionLabel = label;
                existing.Narrative = narrative;
                saved.Add(existing);
            }
            else
            {
                var created = new SectorFlowEdge
                {
                    Year = req.Year,
                    SectorCode = sector,
                    SubIndustryCode = subCode,
                    SourceGeoCode = srcCode,
                    TargetGeoCode = tgtCode,
                    SourceLat = srcLat,
                    SourceLng = srcLng,
                    TargetLat = tgtLat,
                    TargetLng = tgtLng,
                    FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100),
                    VolumeBillionUsd = req.VolumeBillionUsd,
                    GrowthRatePct = req.GrowthRatePct,
                    DirectionLabel = label,
                    Narrative = narrative
                };
                _db.SectorFlowEdges.Add(created);
                saved.Add(created);
            }
        }

        await _db.SaveChangesAsync(ct);
        return saved;
    }

    /// <inheritdoc />
    public async Task<List<SectorAnnualMetric>> GetMetricsByGeoAndYearAsync(
        string geoCode,
        int year,
        CancellationToken ct = default)
    {
        var code = string.IsNullOrWhiteSpace(geoCode) ? "VN" : geoCode.Trim().ToUpperInvariant();

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (!string.IsNullOrWhiteSpace(code) && visited.Add(code))
        {
            var geoYears = await _db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode.ToUpper() == code)
                .Select(x => x.Year)
                .Distinct()
                .ToListAsync(ct);

            if (geoYears.Count > 0)
            {
                int nearestYear = geoYears.Contains(year)
                    ? year
                    : geoYears.OrderBy(y => Math.Abs((long)y - year)).First();

                return await _db.SectorAnnualMetrics.AsNoTracking()
                    .Where(x => x.GeoCode.ToUpper() == code && x.Year == nearestYear)
                    .OrderBy(x => x.SectorCode)
                    .ToListAsync(ct);
            }

            var node = await _db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code.ToUpper() == code, ct);
            code = !string.IsNullOrWhiteSpace(node?.ParentCode)
                ? node.ParentCode.Trim().ToUpperInvariant()
                : string.Empty;
        }

        return new List<SectorAnnualMetric>();
    }

    /// <inheritdoc />
    public async Task<List<HistoricalMacroEvent>> GetEventsAsync(
        int? year = null,
        string? era = null,
        string? geoCode = null,
        CancellationToken ct = default)
    {
        var query = _db.HistoricalMacroEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(era))
        {
            var e = era.Trim();
            query = query.Where(x => x.Era == e);
        }

        if (!string.IsNullOrWhiteSpace(geoCode))
        {
            var g = geoCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.GeoCode.ToUpper() == g || x.GeoCode == "WORLD" || g.StartsWith(x.GeoCode.ToUpper()));
        }

        var list = await query.OrderBy(x => x.Year).ToListAsync(ct);
        if (year.HasValue)
        {
            return list
                .OrderBy(x => Math.Abs((long)x.Year - year.Value))
                .Take(6)
                .OrderBy(x => x.Year)
                .ToList();
        }

        return list;
    }

    /// <inheritdoc />
    public async Task<List<int>> GetTimelineYearsAsync(CancellationToken ct = default)
    {
        return await _db.SectorAnnualMetrics.AsNoTracking()
            .Select(x => x.Year)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);
    }

    private static string Truncate(string input, int maxLen) =>
        input.Length <= maxLen ? input : input[..maxLen];

    /// <inheritdoc />
    public async Task<MacroPagedResponseDto<SectorFlowEdge>> GetCorridorsPagedAsync(
        int? year = null,
        string? sectorCode = null,
        string? q = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = _db.SectorFlowEdges.AsNoTracking().AsQueryable();

        if (year.HasValue)
        {
            query = query.Where(x => x.Year == year.Value);
        }

        if (!string.IsNullOrWhiteSpace(sectorCode) && !sectorCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var sec = sectorCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.SectorCode == sec);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = DbUtil.BuildContainsPattern(q.Trim());
            query = _db.Database.IsNpgsql()
                ? query.Where(x =>
                    EF.Functions.ILike(x.DirectionLabel, pattern, "\\") ||
                    EF.Functions.ILike(x.Narrative, pattern, "\\") ||
                    EF.Functions.ILike(x.SourceGeoCode, pattern, "\\") ||
                    EF.Functions.ILike(x.TargetGeoCode, pattern, "\\"))
                : query.Where(x =>
                    EF.Functions.Like(x.DirectionLabel, pattern, "\\") ||
                    EF.Functions.Like(x.Narrative, pattern, "\\") ||
                    EF.Functions.Like(x.SourceGeoCode, pattern, "\\") ||
                    EF.Functions.Like(x.TargetGeoCode, pattern, "\\"));
        }

        var safeSize = pageSize is 15 or 25 or 50 ? pageSize : 15;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(x => x.VolumeBillionUsd)
            .ThenByDescending(x => x.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(ct);

        return new MacroPagedResponseDto<SectorFlowEdge>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize,
            TotalPages = totalPages
        };
    }

    /// <inheritdoc />
    public async Task<SectorFlowEdge> CreateCorridorAsync(FlowEdgeUpsertRequest req, CancellationToken ct = default)
    {
        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var srcCode = Truncate((req.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
        var tgtCode = Truncate((req.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant(), 64);
        nodes.TryGetValue(srcCode, out var srcNode);
        nodes.TryGetValue(tgtCode, out var tgtNode);

        var sector = Truncate(string.IsNullOrWhiteSpace(req.SectorCode)
            ? "SERVICES"
            : req.SectorCode.Trim().ToUpperInvariant(), 32);

        var created = new SectorFlowEdge
        {
            Year = req.Year,
            SectorCode = sector,
            SubIndustryCode = string.IsNullOrWhiteSpace(req.SubIndustryCode) ? null : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48),
            SourceGeoCode = srcCode,
            TargetGeoCode = tgtCode,
            SourceLat = req.SourceLat ?? srcNode?.Lat ?? 21.0285,
            SourceLng = req.SourceLng ?? srcNode?.Lng ?? 105.8542,
            TargetLat = req.TargetLat ?? tgtNode?.Lat ?? 10.7769,
            TargetLng = req.TargetLng ?? tgtNode?.Lng ?? 106.7009,
            FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100),
            VolumeBillionUsd = Math.Max(0, req.VolumeBillionUsd),
            GrowthRatePct = req.GrowthRatePct,
            DirectionLabel = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel) ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}" : req.DirectionLabel.Trim(), 200),
            Narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative) ? $"Hành lang {sector} năm {req.Year}." : req.Narrative.Trim(), 600)
        };

        _db.SectorFlowEdges.Add(created);
        await _db.SaveChangesAsync(ct);
        return created;
    }

    /// <inheritdoc />
    public async Task<SectorFlowEdge?> UpdateCorridorAsync(int id, FlowEdgeUpsertRequest req, CancellationToken ct = default)
    {
        var entity = await _db.SectorFlowEdges.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return null;

        var nodes = await _db.GeoNodes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, ct);

        var srcCode = Truncate((req.SourceGeoCode ?? entity.SourceGeoCode).Trim().ToUpperInvariant(), 64);
        var tgtCode = Truncate((req.TargetGeoCode ?? entity.TargetGeoCode).Trim().ToUpperInvariant(), 64);
        nodes.TryGetValue(srcCode, out var srcNode);
        nodes.TryGetValue(tgtCode, out var tgtNode);

        entity.Year = req.Year;
        entity.SectorCode = Truncate(string.IsNullOrWhiteSpace(req.SectorCode) ? entity.SectorCode : req.SectorCode.Trim().ToUpperInvariant(), 32);
        entity.SubIndustryCode = string.IsNullOrWhiteSpace(req.SubIndustryCode) ? entity.SubIndustryCode : Truncate(req.SubIndustryCode.Trim().ToUpperInvariant(), 48);
        entity.SourceGeoCode = srcCode;
        entity.TargetGeoCode = tgtCode;
        entity.SourceLat = req.SourceLat ?? srcNode?.Lat ?? entity.SourceLat;
        entity.SourceLng = req.SourceLng ?? srcNode?.Lng ?? entity.SourceLng;
        entity.TargetLat = req.TargetLat ?? tgtNode?.Lat ?? entity.TargetLat;
        entity.TargetLng = req.TargetLng ?? tgtNode?.Lng ?? entity.TargetLng;
        entity.FlowIntensity = Math.Clamp(req.FlowIntensity, 1, 100);
        entity.VolumeBillionUsd = Math.Max(0, req.VolumeBillionUsd);
        entity.GrowthRatePct = req.GrowthRatePct;
        entity.DirectionLabel = Truncate(string.IsNullOrWhiteSpace(req.DirectionLabel) ? $"{srcNode?.Name ?? srcCode} -> {tgtNode?.Name ?? tgtCode}" : req.DirectionLabel.Trim(), 200);
        entity.Narrative = Truncate(string.IsNullOrWhiteSpace(req.Narrative) ? entity.Narrative : req.Narrative.Trim(), 600);

        await _db.SaveChangesAsync(ct);
        return entity;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteCorridorAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.SectorFlowEdges.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return false;

        _db.SectorFlowEdges.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
