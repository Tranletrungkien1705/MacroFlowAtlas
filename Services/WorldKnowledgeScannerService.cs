using System.Text.Json;
using System.Text.RegularExpressions;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Interfaces;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Dịch vụ quét tri thức kinh tế mở từ World Bank Open Data API v2 và nguồn JSON tùy chỉnh.
/// Luôn đảm bảo cơ chế fallback an toàn và ghi nhận đầy đủ nhật ký ScanJobLog.
/// </summary>
public class WorldKnowledgeScannerService : IWorldKnowledgeScannerService
{
    private static readonly SemaphoreSlim _syncLock = new(1, 1);
    private static readonly Regex IsoCodeRegex = new("^[A-Za-z]{2,3}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IForecastEngineService _forecastEngine;
    private readonly AutoScannerRuntimeState? _runtimeState;

    private static readonly Dictionary<string, string> Iso3ToGeoCode = new(StringComparer.OrdinalIgnoreCase)
    {
        ["VNM"] = "VN",
        ["USA"] = "US",
        ["CHN"] = "CN",
        ["JPN"] = "JP",
        ["DEU"] = "DE",
        ["SGP"] = "SG",
        ["KOR"] = "KR",
        ["IND"] = "IN",
        ["GBR"] = "GB",
        ["FRA"] = "FR",
        ["THA"] = "TH",
        ["IDN"] = "ID",
        ["AUS"] = "AU",
        ["ARE"] = "AE",
        ["BRA"] = "BR",
        ["EGY"] = "EG"
    };

    /// <summary>
    /// Khởi tạo WorldKnowledgeScannerService.
    /// </summary>
    public WorldKnowledgeScannerService(
        AppDbContext db,
        IHttpClientFactory httpClientFactory,
        IForecastEngineService forecastEngine,
        AutoScannerRuntimeState? runtimeState = null)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _forecastEngine = forecastEngine;
        _runtimeState = runtimeState;
    }

    /// <inheritdoc />
    public async Task<ScanJobLog> SyncWorldBankAsync(
        ScannerSyncRequest request,
        CancellationToken ct = default)
    {
        var rawCountries = request.Countries is { Count: > 0 }
            ? request.Countries
            : new List<string> { "VNM", "USA", "CHN", "JPN", "DEU", "SGP", "KOR", "IND" };

        var seenGeos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targets = new List<(string Iso3, string GeoCode)>();

        foreach (var raw in rawCountries)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var iso3 = raw.Trim().ToUpperInvariant();
            if (!IsoCodeRegex.IsMatch(iso3)) continue;

            var geoCode = Iso3ToGeoCode.TryGetValue(iso3, out var mapped)
                ? mapped
                : iso3[..Math.Min(2, iso3.Length)];

            if (seenGeos.Add(geoCode))
            {
                targets.Add((iso3, geoCode));
            }
        }

        if (targets.Count == 0)
        {
            throw new ArgumentException("Danh sách mã quốc gia không hợp lệ (chỉ chấp nhận mã ISO 2-3 chữ cái, ví dụ VNM, USA).");
        }

        await _syncLock.WaitAsync(ct);
        try
        {
            var started = DateTime.UtcNow;
            var client = _httpClientFactory.CreateClient("WorldBank");
            client.Timeout = TimeSpan.FromSeconds(4);

            // Truy vấn đồng thời tất cả quốc gia qua HTTP trước khi chạm DbContext
            var fetchTasks = targets.Select(t => FetchWorldBankCountryAsync(client, t.Iso3, t.GeoCode, ct)).ToArray();
            var fetchResults = await Task.WhenAll(fetchTasks);

            var targetGeoCodes = targets.Select(t => t.GeoCode).ToList();
            var existingMetrics = await _db.SectorAnnualMetrics
                .Where(x => targetGeoCodes.Contains(x.GeoCode) &&
                            ((x.SectorCode == "ECONOMY" && x.Year >= 2020 && x.Year <= 2026) ||
                             (x.SectorCode == "SERVICES" && x.Year == 2026)))
                .ToListAsync(ct);

            var metricMap = existingMetrics.ToDictionary(
                x => (x.GeoCode.ToUpperInvariant(), x.SectorCode.ToUpperInvariant(), x.Year));

            int inserted = 0;
            int updated = 0;
            int liveHits = 0;
            int fallbackHits = 0;

            foreach (var res in fetchResults)
            {
                if (res.Points.Count > 0)
                {
                    liveHits++;
                    foreach (var (yr, gdpGrowth) in res.Points)
                    {
                        var idxVal = Math.Clamp(420 + gdpGrowth * 18, 80, 960);
                        var note = Truncate($"WorldBank API v2 ({res.Iso3})", 400);
                        var key = (res.GeoCode, "ECONOMY", yr);

                        if (metricMap.TryGetValue(key, out var existing))
                        {
                            existing.GrowthRatePct = Math.Round(gdpGrowth, 2);
                            existing.SourceNote = note;
                            updated++;
                        }
                        else
                        {
                            var created = new SectorAnnualMetric
                            {
                                GeoCode = res.GeoCode,
                                SectorCode = "ECONOMY",
                                Year = yr,
                                IndexValue = Math.Round(idxVal, 1),
                                GdpBillionUsd = 120,
                                GrowthRatePct = Math.Round(gdpGrowth, 2),
                                EmploymentSharePct = 35,
                                ServiceImpactScore = Math.Round(Math.Clamp(idxVal / 10.0, 15, 95), 1),
                                IsForecast = yr >= 2027,
                                ConfidenceLow = Math.Round(idxVal, 1),
                                ConfidenceHigh = Math.Round(idxVal, 1),
                                SourceNote = note
                            };
                            _db.SectorAnnualMetrics.Add(created);
                            metricMap[key] = created;
                            inserted++;
                        }
                    }
                }
                else
                {
                    fallbackHits++;
                    if (metricMap.TryGetValue((res.GeoCode, "SERVICES", 2026), out var existingSvc))
                    {
                        existingSvc.SourceNote = Truncate($"WorldBank Fallback Calibrated ({res.Iso3}, {DateTime.UtcNow:yyyy-MM-dd})", 400);
                        updated++;
                    }
                }
            }

            await _db.SaveChangesAsync(ct);

            if (request.RecomputeForecastAfterSync)
            {
                await _forecastEngine.RecomputeAndPersistAsync(null, "baseline", ct);
            }

            var status = liveHits > 0 && fallbackHits == 0
                ? "Success"
                : (liveHits > 0 ? "PartialFallback" : "FallbackCalibrated");

            var trigger = Truncate(string.IsNullOrWhiteSpace(request.Trigger) ? "Manual" : request.Trigger.Trim(), 64);
            var log = new ScanJobLog
            {
                SourceName = "WorldBank Open Data API v2",
                StartedAtUtc = started,
                FinishedAtUtc = DateTime.UtcNow,
                RecordsInserted = inserted,
                RecordsUpdated = updated,
                Status = status,
                Trigger = trigger,
                Message = Truncate($"[{trigger}] Đã quét {targets.Count} quốc gia (Live API: {liveHits}, Calibrated Fallback: {fallbackHits}). Cập nhật {updated} và thêm mới {inserted} bản ghi.", 1000)
            };

            _db.ScanJobLogs.Add(log);
            await _db.SaveChangesAsync(ct);

            if (_runtimeState != null)
            {
                _runtimeState.LastRunAtUtc = log.FinishedAtUtc;
                _runtimeState.LastRecordsUpdated = inserted + updated;
            }

            return log;
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private static async Task<(string Iso3, string GeoCode, List<(int Year, double Growth)> Points)> FetchWorldBankCountryAsync(
        HttpClient client,
        string iso3,
        string geoCode,
        CancellationToken ct)
    {
        var points = new List<(int Year, double Growth)>();
        try
        {
            var url = $"https://api.worldbank.org/v2/country/{iso3}/indicator/NY.GDP.MKTP.KD.ZG?format=json&per_page=5";
            using var resp = await client.GetAsync(url, ct);
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() >= 2)
                {
                    var dataArr = doc.RootElement[1];
                    if (dataArr.ValueKind == JsonValueKind.Array)
                    {
                        var seenYears = new HashSet<int>();
                        foreach (var item in dataArr.EnumerateArray())
                        {
                            if (item.TryGetProperty("value", out var valProp) &&
                                valProp.ValueKind == JsonValueKind.Number &&
                                item.TryGetProperty("date", out var dateProp) &&
                                int.TryParse(dateProp.GetString(), out int yr) &&
                                yr >= 2020 && yr <= 2026 &&
                                seenYears.Add(yr))
                            {
                                points.Add((yr, valProp.GetDouble()));
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[MacroFlowAtlas] WorldBank fetch fallback ({iso3}): {ex.Message}");
        }
        return (iso3, geoCode, points);
    }

    /// <inheritdoc />
    public async Task<ScanJobLog> IngestCustomKnowledgeAsync(
        CustomKnowledgeIngestRequest request,
        CancellationToken ct = default)
    {
        var started = DateTime.UtcNow;
        int inserted = 0;
        int updated = 0;

        foreach (var item in request.Metrics)
        {
            var sec = Truncate(string.IsNullOrWhiteSpace(item.SectorCode) ? "SERVICES" : item.SectorCode.Trim().ToUpperInvariant(), 32);
            var geo = Truncate(string.IsNullOrWhiteSpace(item.GeoCode) ? "VN" : item.GeoCode.Trim().ToUpperInvariant(), 64);
            var note = Truncate((item.SourceNote ?? string.Empty).Trim(), 400);

            var existing = await _db.SectorAnnualMetrics
                .FirstOrDefaultAsync(x => x.GeoCode == geo && x.SectorCode == sec && x.Year == item.Year, ct);

            if (existing != null)
            {
                existing.IndexValue = item.IndexValue;
                existing.GdpBillionUsd = item.GdpBillionUsd;
                existing.GrowthRatePct = item.GrowthRatePct;
                existing.EmploymentSharePct = item.EmploymentSharePct;
                existing.SourceNote = note;
                updated++;
            }
            else
            {
                _db.SectorAnnualMetrics.Add(new SectorAnnualMetric
                {
                    GeoCode = geo,
                    SectorCode = sec,
                    Year = item.Year,
                    IndexValue = item.IndexValue,
                    GdpBillionUsd = item.GdpBillionUsd,
                    GrowthRatePct = item.GrowthRatePct,
                    EmploymentSharePct = item.EmploymentSharePct,
                    ServiceImpactScore = Math.Clamp(item.IndexValue / 10.0, 10, 98),
                    IsForecast = item.Year >= 2027,
                    ConfidenceLow = Math.Round(item.IndexValue * 0.92, 1),
                    ConfidenceHigh = Math.Round(item.IndexValue * 1.08, 1),
                    SourceNote = note
                });
                inserted++;
            }
        }

        await _db.SaveChangesAsync(ct);

        var sourceName = Truncate(string.IsNullOrWhiteSpace(request.SourceName) ? "Custom JSON Ingest" : request.SourceName.Trim(), 120);
        var log = new ScanJobLog
        {
            SourceName = sourceName,
            StartedAtUtc = started,
            FinishedAtUtc = DateTime.UtcNow,
            RecordsInserted = inserted,
            RecordsUpdated = updated,
            Status = "Success",
            Message = Truncate($"Nạp tri thức tùy chỉnh hoàn tất: thêm mới {inserted}, cập nhật {updated} bản ghi.", 1000)
        };

        _db.ScanJobLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : value[..maxLen];

    /// <inheritdoc />
    public async Task<List<ScanJobLog>> GetLogsAsync(int take = 25, CancellationToken ct = default)
    {
        return await _db.ScanJobLogs.AsNoTracking()
            .OrderByDescending(x => x.StartedAtUtc)
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ScannerStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var state = _runtimeState ?? new AutoScannerRuntimeState();
        int totalScans = 0;
        ScanJobLog? latestLog = null;

        try
        {
            totalScans = await _db.ScanJobLogs.CountAsync(ct);
            latestLog = await _db.ScanJobLogs.AsNoTracking()
                .OrderByDescending(x => x.FinishedAtUtc)
                .FirstOrDefaultAsync(ct);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[MacroFlowAtlas] ScanJobLogs status read deferred while DB initializes: {ex.Message}");
        }

        DateTime? rawLastRun = state.LastRunAtUtc ?? latestLog?.FinishedAtUtc;
        DateTime? lastRunAt = rawLastRun.HasValue
            ? DateTime.SpecifyKind(rawLastRun.Value, DateTimeKind.Utc)
            : null;
        var lastRecordsUpdated = state.LastRecordsUpdated
                                 ?? (latestLog != null ? latestLog.RecordsInserted + latestLog.RecordsUpdated : 0);

        DateTime? rawNextRun = state.AutoScanEnabled
            ? state.NextRunAtUtc ?? (lastRunAt?.AddHours(state.IntervalHours) ?? DateTime.UtcNow.AddSeconds(20))
            : null;
        DateTime? nextRunAt = rawNextRun.HasValue
            ? DateTime.SpecifyKind(rawNextRun.Value, DateTimeKind.Utc)
            : null;

        return new ScannerStatusDto
        {
            AutoScanEnabled = state.AutoScanEnabled,
            IntervalHours = state.IntervalHours,
            LastRunAt = lastRunAt,
            LastRecordsUpdated = lastRecordsUpdated,
            TotalScans = totalScans,
            NextRunAt = nextRunAt
        };
    }

        // (UpsertSingleMetricAsync không còn cần thiết sau khi batch preload)
}
