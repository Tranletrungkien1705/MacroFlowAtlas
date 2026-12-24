using MacroFlowAtlas.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Controllers;

/// <summary>Số liệu gọn cho trang tổng quan: các tuyến dòng tiền giữa hai nền kinh tế, tổng theo năm mốc và theo nhóm ngành.</summary>
[ApiController]
[Route("api/v1/flows/overview")]
public class OverviewController(AppDbContext db) : ControllerBase
{
    // Chỉ các năm này có đủ mọi tuyến, các năm xen giữa chỉ ghi vài chục tuyến nên không cộng để so sánh được.
    private static readonly int[] FullYears = [2010, 2020, 2026, 2031, 2036];

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int year = 2026, CancellationToken ct = default)
    {
        var names = await db.GeoNodes.AsNoTracking().Where(n => n.Level == 1).ToDictionaryAsync(n => n.Code, n => new { n.Name, n.Lat, n.Lng }, ct);
        var edges = await db.SectorFlowEdges.AsNoTracking().Where(e => FullYears.Contains(e.Year) || e.Year == year)
            .Select(e => new { e.Year, e.SectorCode, e.SourceGeoCode, e.TargetGeoCode, e.VolumeBillionUsd, e.GrowthRatePct }).ToListAsync(ct);
        var sectors = await db.Sectors.AsNoTracking().ToDictionaryAsync(s => s.Code, s => s.Name, ct);
        var now = edges.Where(e => e.Year == year).ToList();

        var corridors = now.Where(e => e.SourceGeoCode != e.TargetGeoCode && names.ContainsKey(e.SourceGeoCode) && names.ContainsKey(e.TargetGeoCode))
            .GroupBy(e => (e.SourceGeoCode, e.TargetGeoCode))
            .Select(g =>
            {
                var volume = g.Sum(e => e.VolumeBillionUsd);
                var (a, b) = (names[g.Key.SourceGeoCode], names[g.Key.TargetGeoCode]);
                return new
                {
                    source = g.Key.SourceGeoCode, target = g.Key.TargetGeoCode, sourceName = a.Name, targetName = b.Name,
                    from = new[] { a.Lng, a.Lat }, to = new[] { b.Lng, b.Lat }, volume = Math.Round(volume, 1),
                    growth = Math.Round(volume > 0 ? g.Sum(e => e.GrowthRatePct * e.VolumeBillionUsd) / volume : g.Average(e => e.GrowthRatePct), 1),
                    sector = g.GroupBy(e => e.SectorCode).OrderByDescending(s => s.Sum(e => e.VolumeBillionUsd)).Select(s => sectors.GetValueOrDefault(s.Key, s.Key)).First()
                };
            }).OrderByDescending(c => c.volume).ToList();

        return Ok(new
        {
            year,
            volume = Math.Round(now.Sum(e => e.VolumeBillionUsd), 0),
            corridorCount = corridors.Count,
            corridors = corridors.Take(80),
            years = edges.Where(e => FullYears.Contains(e.Year)).GroupBy(e => e.Year).OrderBy(g => g.Key).Select(g => new { year = g.Key, volume = Math.Round(g.Sum(e => e.VolumeBillionUsd), 0), forecast = g.Key > DateTime.UtcNow.Year }),
            sectors = now.GroupBy(e => e.SectorCode).Select(g => new { code = g.Key, name = sectors.GetValueOrDefault(g.Key, g.Key), volume = Math.Round(g.Sum(e => e.VolumeBillionUsd), 0) }).OrderByDescending(s => s.volume)
        });
    }
}
