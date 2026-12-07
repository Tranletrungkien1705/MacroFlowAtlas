using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MacroFlowAtlas.Models;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Ngoại lệ chuẩn hóa khi tra cứu OpenStreetMap Nominatim gặp lỗi rate-limit (429), quá tải hoặc lỗi mạng.
/// </summary>
public sealed class LiveAtlasUpstreamException : Exception
{
    /// <summary>Mã HTTP đề xuất trả về cho client (429 / 503 / 504).</summary>
    public int StatusCode { get; }

    /// <summary>Khởi tạo LiveAtlasUpstreamException.</summary>
    public LiveAtlasUpstreamException(int statusCode, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

/// <summary>
/// Dịch vụ tra cứu địa lý hành chính 4 tầng (10.051 xã/phường Việt Nam + 45 quốc gia trọng điểm toàn cầu)
/// kèm cơ chế tra cứu trực tiếp OpenStreetMap Nominatim (có rate-limit 1.1s &amp; cache giới hạn 512 mục).
/// </summary>
public sealed class AdminAtlasService
{
    private const int MaxOsmCacheEntries = 512;
    private const int MaxNominatimResponseBytes = 512 * 1024;
    private const int MaxSearchQueryLength = 120;

    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly ILogger<AdminAtlasService> _logger;

    private readonly Dictionary<string, AdminUnitDto> _byCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<AdminUnitDto>> _provincesByCountry = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<AdminUnitDto>> _districtsByProvince = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<AdminUnitDto>> _wardsByDistrict = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<AdminUnitDto>> _wardsByProvince = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<AdminUnitDto>> _wardsByCountry = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SearchIndexEntry> _searchIndex = new();

    private readonly SemaphoreSlim _nominatimGate = new(1, 1);
    private DateTime _lastNominatimCallUtc = DateTime.MinValue;
    private readonly object _osmCacheLock = new();
    private readonly Queue<string> _osmUnitOrder = new();
    private readonly ConcurrentDictionary<string, AdminUnitDto> _osmUnits = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, OsmSearchCacheEntry> _osmSearchCache = new(StringComparer.OrdinalIgnoreCase);

    private int _countriesCount;
    private int _vnProvinces;
    private int _vnDistricts;
    private int _vnWards;
    private int _globalProvinces;
    private int _globalDistricts;
    private int _globalWards;

    /// <summary>Khởi tạo AdminAtlasService và nạp cả 2 gói atlas nén gzip vào bộ nhớ.</summary>
    public AdminAtlasService(
        ILogger<AdminAtlasService> logger,
        IHttpClientFactory? httpClientFactory = null)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        LoadAllAtlases();
    }

    /// <summary>Trả về thống kê tổng số quốc gia, tỉnh/bang, quận/huyện và xã/phường đã nạp.</summary>
    public AdminAtlasSummaryDto GetSummary() => new()
    {
        CountriesCount = _countriesCount,
        VietnamProvinces = _vnProvinces,
        VietnamDistricts = _vnDistricts,
        VietnamWards = _vnWards,
        GlobalProvinces = _globalProvinces,
        GlobalDistricts = _globalDistricts,
        GlobalWards = _globalWards,
        TotalBundledUnits = _byCode.Count,
        SupportsGlobalLiveOsm = true
    };

    /// <summary>Lấy danh sách Tỉnh/Thành phố hoặc Bang/Vùng thuộc một quốc gia.</summary>
    public List<AdminUnitDto> GetProvinces(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode)) return new List<AdminUnitDto>();
        return _provincesByCountry.TryGetValue(countryCode.Trim(), out var list)
            ? list
            : new List<AdminUnitDto>();
    }

    /// <summary>Lấy danh sách Quận/Huyện/Thành phố thuộc một Tỉnh hoặc Bang.</summary>
    public List<AdminUnitDto> GetDistricts(string provinceCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode)) return new List<AdminUnitDto>();
        return _districtsByProvince.TryGetValue(provinceCode.Trim(), out var list)
            ? list
            : new List<AdminUnitDto>();
    }

    /// <summary>Lấy danh sách Xã/Phường/Đặc khu/KCN thuộc một Quận/Huyện.</summary>
    public List<AdminUnitDto> GetWards(string districtCode)
    {
        if (string.IsNullOrWhiteSpace(districtCode)) return new List<AdminUnitDto>();
        return _wardsByDistrict.TryGetValue(districtCode.Trim(), out var list)
            ? list
            : new List<AdminUnitDto>();
    }

    /// <summary>Giải mã bất kỳ mã hành chính nào (Quốc gia / Tỉnh / Huyện / Xã / OSM live).</summary>
    public AdminUnitDto? ResolveUnit(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var clean = code.Trim();
        if (_byCode.TryGetValue(clean, out var unit)) return unit;

        lock (_osmCacheLock)
        {
            if (_osmUnits.TryGetValue(clean, out var osmUnit)) return osmUnit;
        }

        // Hỗ trợ toàn bộ mã huyện/xã từ MacroSeeder cũ ánh xạ sang bản ghi chuẩn trong Atlas
        if (LegacyMacroCodeAliases.TryGetValue(clean, out var mapped) &&
            _byCode.TryGetValue(mapped, out var mappedUnit))
        {
            return mappedUnit;
        }

        return null;
    }

    /// <summary>Tìm kiếm nhanh trong hơn 12.100 đơn vị hành chính nội bộ (hỗ trợ không dấu, &lt;5ms).</summary>
    public List<AdminSearchHitDto> SearchLocal(string query, string? countryCode = null, int limit = 25)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<AdminSearchHitDto>();
        string boundedQuery = query.Trim();
        if (boundedQuery.Length > MaxSearchQueryLength)
        {
            boundedQuery = boundedQuery[..MaxSearchQueryLength];
        }

        int safeLimit = Math.Clamp(limit, 1, 100);
        string normQ = NormalizeSearchText(boundedQuery);
        if (string.IsNullOrWhiteSpace(normQ)) return new List<AdminSearchHitDto>();

        var tokens = SplitWords(normQ);
        if (tokens.Length == 0) return new List<AdminSearchHitDto>();

        string? filterCountry = string.IsNullOrWhiteSpace(countryCode) ||
                                countryCode.Equals("ALL", StringComparison.OrdinalIgnoreCase)
            ? null
            : countryCode.Trim().ToUpperInvariant();

        var scored = new List<AdminSearchHitDto>();

        foreach (var entry in _searchIndex)
        {
            if (filterCountry != null &&
                !entry.Unit.CountryCode.Equals(filterCountry, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            double score = ScoreSearchEntry(entry, normQ, tokens);
            if (score <= 0) continue;

            scored.Add(new AdminSearchHitDto
            {
                Code = entry.Unit.Code,
                Name = entry.Unit.Name,
                AdminPath = entry.Unit.AdminPath,
                CountryCode = entry.Unit.CountryCode,
                CountryName = entry.Unit.CountryName,
                ProvinceCode = entry.Unit.ProvinceCode,
                ProvinceName = entry.Unit.ProvinceName,
                DistrictCode = entry.Unit.DistrictCode,
                DistrictName = entry.Unit.DistrictName,
                Level = entry.Unit.Level,
                Lat = entry.Unit.Lat,
                Lng = entry.Unit.Lng,
                ZoneTag = entry.Unit.TagOrZone,
                DominantSector = entry.Unit.DominantSector,
                EstimatedCapitalUsdBn = entry.Unit.EstimatedCapitalUsdBn,
                IsLiveOsm = false,
                Score = Math.Round(score, 2)
            });
        }

        return scored
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.EstimatedCapitalUsdBn ?? 0)
            .ThenBy(x => x.Level)
            .Take(safeLimit)
            .ToList();
    }

    /// <summary>
    /// Tra cứu địa danh thực tế toàn cầu (195 quốc gia) qua OpenStreetMap Nominatim (có cache 512 mục &amp; rate-limit 1.1s).
    /// </summary>
    public async Task<List<AdminSearchHitDto>> SearchGlobalLiveAsync(
        string query,
        string? countryCode = null,
        int limit = 10,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<AdminSearchHitDto>();
        int safeLimit = Math.Clamp(limit, 1, 20);
        string cleanQ = query.Trim();
        if (cleanQ.Length > MaxSearchQueryLength)
        {
            cleanQ = cleanQ[..MaxSearchQueryLength];
        }

        string? cleanCountry = string.IsNullOrWhiteSpace(countryCode) ||
                               countryCode.Equals("ALL", StringComparison.OrdinalIgnoreCase)
            ? null
            : countryCode.Trim().ToLowerInvariant();

        string cacheKey = $"{cleanCountry ?? "ALL"}|{safeLimit}|{cleanQ.ToLowerInvariant()}";
        if (TryGetCachedOsmSearch(cacheKey, out var cachedResults))
        {
            return cachedResults;
        }

        if (_httpClientFactory == null)
        {
            return new List<AdminSearchHitDto>();
        }

        // Chỉ giữ semaphore trong tích tắc để tính khung thời gian rate-limit 1.1s, giải phóng ngay trước khi await HTTP I/O
        if (!await _nominatimGate.WaitAsync(TimeSpan.FromSeconds(4), ct))
        {
            throw new LiveAtlasUpstreamException(429, "Hệ thống tra cứu OSM Live đang bận, vui lòng thử lại sau vài giây.");
        }

        TimeSpan waitSlot;
        try
        {
            if (TryGetCachedOsmSearch(cacheKey, out cachedResults))
            {
                return cachedResults;
            }

            var now = DateTime.UtcNow;
            var nextAllowed = _lastNominatimCallUtc.AddMilliseconds(1100);
            if (nextAllowed > now)
            {
                waitSlot = nextAllowed - now;
                if (waitSlot > TimeSpan.FromSeconds(4))
                {
                    throw new LiveAtlasUpstreamException(429, "Hàng đợi tra cứu OSM Live đang quá tải, vui lòng thử lại sau.");
                }
                _lastNominatimCallUtc = nextAllowed;
            }
            else
            {
                waitSlot = TimeSpan.Zero;
                _lastNominatimCallUtc = now;
            }
        }
        finally
        {
            _nominatimGate.Release();
        }

        if (waitSlot > TimeSpan.Zero)
        {
            await Task.Delay(waitSlot, ct);
        }

        var url = $"https://nominatim.openstreetmap.org/search?format=jsonv2&addressdetails=1&limit={safeLimit}&q={Uri.EscapeDataString(cleanQ)}";
        if (!string.IsNullOrWhiteSpace(cleanCountry) && cleanCountry.Length == 2)
        {
            url += $"&countrycodes={Uri.EscapeDataString(cleanCountry)}";
        }

        try
        {
            var client = _httpClientFactory.CreateClient("Nominatim");
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

            if (!resp.IsSuccessStatusCode)
            {
                int code = (int)resp.StatusCode;
                _logger.LogWarning("Nominatim trả về mã lỗi HTTP {StatusCode} cho truy vấn '{Query}'.", code, cleanQ);
                if (code == 429)
                {
                    throw new LiveAtlasUpstreamException(429, "OpenStreetMap Nominatim đang giới hạn tần suất (HTTP 429). Vui lòng đợi vài giây rồi thử lại.");
                }
                throw new LiveAtlasUpstreamException(503, $"Dịch vụ OpenStreetMap Nominatim tạm thời phản hồi lỗi (HTTP {code}).");
            }

            if (resp.Content.Headers.ContentLength is > MaxNominatimResponseBytes)
            {
                throw new LiveAtlasUpstreamException(503, "Phản hồi từ OpenStreetMap Nominatim vượt quá giới hạn 512 KB.");
            }

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var ms = new MemoryStream();
            var buffer = new byte[16384];
            int totalBytes = 0;
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > MaxNominatimResponseBytes)
                {
                    throw new LiveAtlasUpstreamException(503, "Phản hồi từ OpenStreetMap Nominatim vượt quá giới hạn 512 KB.");
                }
                ms.Write(buffer, 0, bytesRead);
            }

            ms.Position = 0;
            using var doc = await JsonDocument.ParseAsync(ms, cancellationToken: ct);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return new List<AdminSearchHitDto>();
            }

            var hits = new List<AdminSearchHitDto>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                string displayName = item.TryGetProperty("display_name", out var dn) ? dn.GetString() ?? "" : "";
                string rawName = item.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "";
                if (string.IsNullOrWhiteSpace(rawName) && !string.IsNullOrWhiteSpace(displayName))
                {
                    rawName = displayName.Split(',')[0].Trim();
                }

                if (!double.TryParse(
                        item.TryGetProperty("lat", out var latEl) ? latEl.GetString() : null,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double lat) ||
                    !double.TryParse(
                        item.TryGetProperty("lon", out var lonEl) ? lonEl.GetString() : null,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double lng))
                {
                    continue;
                }

                string iso2 = "GL";
                string countryName = "Quốc tế";
                string stateName = "";
                string districtName = "";
                string wardName = rawName;

                if (item.TryGetProperty("address", out var addr) && addr.ValueKind == JsonValueKind.Object)
                {
                    if (addr.TryGetProperty("country_code", out var ccEl))
                    {
                        iso2 = (ccEl.GetString() ?? "GL").Trim().ToUpperInvariant();
                    }
                    if (addr.TryGetProperty("country", out var cnEl))
                    {
                        countryName = cnEl.GetString() ?? iso2;
                    }
                    stateName = GetFirstString(addr, "state", "province", "region", "state_district");
                    districtName = GetFirstString(addr, "county", "city", "town", "municipality");
                    var sub = GetFirstString(addr, "suburb", "quarter", "neighbourhood", "village", "hamlet", "city_district");
                    if (!string.IsNullOrWhiteSpace(sub))
                    {
                        wardName = sub;
                    }
                }

                if (_byCode.TryGetValue(iso2, out var countryUnit))
                {
                    countryName = countryUnit.Name;
                }

                string osmCode = BuildOsmCode(iso2, displayName, lat, lng);
                var pathParts = new List<string> { countryName };
                if (!string.IsNullOrWhiteSpace(stateName)) pathParts.Add(stateName);
                if (!string.IsNullOrWhiteSpace(districtName) && !districtName.Equals(stateName, StringComparison.OrdinalIgnoreCase))
                    pathParts.Add(districtName);
                if (!string.IsNullOrWhiteSpace(wardName) && !wardName.Equals(districtName, StringComparison.OrdinalIgnoreCase))
                    pathParts.Add(wardName);

                string adminPath = string.Join(" › ", pathParts);
                string guessedSector = GuessSectorFromName(displayName);
                double estCap = Math.Round(0.8 + (ComputeStableHash(osmCode) % 35) * 0.25, 2);

                var unit = new AdminUnitDto
                {
                    Code = osmCode,
                    Name = wardName,
                    CountryCode = iso2,
                    CountryName = countryName,
                    Level = 4,
                    ParentCode = _byCode.ContainsKey(iso2) ? iso2 : "WORLD",
                    ProvinceName = string.IsNullOrWhiteSpace(stateName) ? countryName : stateName,
                    DistrictName = string.IsNullOrWhiteSpace(districtName) ? wardName : districtName,
                    AdminPath = adminPath,
                    Lat = Math.Round(lat, 5),
                    Lng = Math.Round(lng, 5),
                    TagOrZone = $"OpenStreetMap Live · {displayName}",
                    DominantSector = guessedSector,
                    EstimatedCapitalUsdBn = estCap,
                    IsLiveOsm = true,
                    ChildCount = 0
                };

                CacheOsmUnit(osmCode, unit);

                hits.Add(new AdminSearchHitDto
                {
                    Code = osmCode,
                    Name = wardName,
                    AdminPath = adminPath,
                    CountryCode = iso2,
                    CountryName = countryName,
                    ProvinceName = unit.ProvinceName,
                    DistrictName = unit.DistrictName,
                    Level = 4,
                    Lat = unit.Lat,
                    Lng = unit.Lng,
                    ZoneTag = unit.TagOrZone,
                    DominantSector = guessedSector,
                    EstimatedCapitalUsdBn = estCap,
                    IsLiveOsm = true,
                    Score = 75.0
                });
            }

            CacheOsmSearch(cacheKey, hits);
            return hits;
        }
        catch (LiveAtlasUpstreamException)
        {
            throw;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Tra cứu OSM Nominatim cho '{Query}' bị quá thời gian chờ.", cleanQ);
            throw new LiveAtlasUpstreamException(504, "Tra cứu OpenStreetMap Nominatim vượt quá thời gian chờ. Vui lòng thử lại.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Tra cứu OSM Nominatim cho '{Query}' gặp lỗi kết nối mạng.", cleanQ);
            throw new LiveAtlasUpstreamException(503, "Không thể kết nối tới dịch vụ OpenStreetMap Nominatim.", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Dữ liệu JSON từ OSM Nominatim cho '{Query}' không hợp lệ.", cleanQ);
            throw new LiveAtlasUpstreamException(503, "Phản hồi dữ liệu từ OpenStreetMap Nominatim không hợp lệ.", ex);
        }
    }

    /// <summary>
    /// Làm giàu mọi dòng chảy với đường dẫn hành chính tới tận Xã/Phường/KCN đích, kênh luồng tiền và tái cấu trúc tổ chức.
    /// </summary>
    public void EnrichFlowDestination(EnrichedFlowEdgeDto dto)
    {
        if (dto == null) return;

        var srcWard = ResolveBestWardForSource(dto);
        dto.SourceAdminPath = srcWard?.AdminPath
            ?? ResolveUnit(dto.SourceGeoCode)?.AdminPath
            ?? dto.SourceGeoCode;

        var tgtWard = ResolveBestWardForTarget(dto);
        if (tgtWard != null)
        {
            dto.TargetAdminPath = tgtWard.AdminPath;
            dto.TargetProvinceName = string.IsNullOrWhiteSpace(tgtWard.ProvinceName) ? tgtWard.Name : tgtWard.ProvinceName;
            dto.TargetDistrictName = string.IsNullOrWhiteSpace(tgtWard.DistrictName) ? tgtWard.Name : tgtWard.DistrictName;
            dto.TargetWardName = string.IsNullOrWhiteSpace(tgtWard.TagOrZone)
                ? tgtWard.Name
                : $"{tgtWard.Name} ({ShortZoneLabel(tgtWard.TagOrZone)})";
            dto.TargetWardCode = tgtWard.Code;
            dto.TargetWardLat = tgtWard.Lat;
            dto.TargetWardLng = tgtWard.Lng;
        }
        else
        {
            var fallbackUnit = ResolveUnit(dto.TargetGeoCode);
            dto.TargetAdminPath = fallbackUnit?.AdminPath ?? dto.TargetGeoCode;
            dto.TargetProvinceName = fallbackUnit?.ProvinceName ?? fallbackUnit?.Name ?? dto.TargetGeoCode;
            dto.TargetDistrictName = fallbackUnit?.DistrictName ?? dto.TargetProvinceName;
            dto.TargetWardName = fallbackUnit?.Name ?? dto.TargetGeoCode;
            dto.TargetWardCode = fallbackUnit?.Code ?? dto.TargetGeoCode;
            dto.TargetWardLat = dto.TargetLat;
            dto.TargetWardLng = dto.TargetLng;
        }

        dto.MoneyFlowChannel = BuildMoneyFlowChannel(dto, tgtWard);
        dto.OrgRestructuringShift = BuildOrgRestructuringShift(dto, tgtWard);
    }

    /// <summary>
    /// Tổng hợp hồ sơ vốn, kênh truyền dẫn tiền tệ và phân rã tái cấu trúc tổ chức cho một Tỉnh/Huyện/Xã/KCN bất kỳ.
    /// </summary>
    public AdminLocationCapitalProfileDto? GetLocationCapitalProfile(
        string code,
        int year,
        IReadOnlyList<EnrichedFlowEdgeDto> relatedFlows)
    {
        var unit = ResolveUnit(code);
        if (unit == null) return null;

        var inbound = new List<EnrichedFlowEdgeDto>();
        var outbound = new List<EnrichedFlowEdgeDto>();
        var codeUpper = unit.Code.ToUpperInvariant();
        var provUpper = unit.ProvinceCode?.ToUpperInvariant() ?? "";
        var countryUpper = unit.CountryCode.ToUpperInvariant();

        foreach (var f in relatedFlows)
        {
            if (f.TargetWardCode.Equals(codeUpper, StringComparison.OrdinalIgnoreCase) ||
                f.TargetGeoCode.Equals(codeUpper, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(provUpper) && f.TargetGeoCode.Equals(provUpper, StringComparison.OrdinalIgnoreCase)) ||
                (unit.Level == 1 && f.TargetGeoCode.Equals(countryUpper, StringComparison.OrdinalIgnoreCase)))
            {
                inbound.Add(f);
            }
            else if (f.SourceGeoCode.Equals(codeUpper, StringComparison.OrdinalIgnoreCase) ||
                     (!string.IsNullOrEmpty(provUpper) && f.SourceGeoCode.Equals(provUpper, StringComparison.OrdinalIgnoreCase)) ||
                     (unit.Level == 1 && f.SourceGeoCode.Equals(countryUpper, StringComparison.OrdinalIgnoreCase)))
            {
                outbound.Add(f);
            }
        }

        double flowCap = inbound.Sum(x => x.VolumeBillionUsd);
        double unitCap = unit.EstimatedCapitalUsdBn ?? (unit.Level switch
        {
            1 => 45.0,
            2 => 14.5,
            3 => 4.2,
            _ => 1.8
        });

        double estimatedLocal = Math.Round(Math.Max(unitCap, flowCap > 0 ? flowCap * 0.55 + unitCap * 0.45 : unitCap), 2);

        var channels = inbound
            .Concat(outbound)
            .Select(f => f.MoneyFlowChannel)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .Take(4)
            .ToList();

        if (channels.Count == 0)
        {
            channels.Add(DefaultMoneyChannelForSector(unit.DominantSector ?? "INDUSTRY", unit.CountryCode));
            channels.Add("Tín dụng hợp vốn ngân hàng thương mại & Tài trợ chuỗi cung ứng nội địa");
        }

        var sector = unit.DominantSector ?? "INDUSTRY";
        var (orgSummary, breakdown) = BuildOrgProfileForUnit(unit, sector, year);

        return new AdminLocationCapitalProfileDto
        {
            Unit = unit,
            Year = year,
            EstimatedLocalCapitalUsdBn = estimatedLocal,
            PrimaryMoneyChannels = channels,
            OrgRestructuringSummary = orgSummary,
            OrgBreakdown = breakdown,
            InboundFlows = inbound.OrderByDescending(x => x.VolumeBillionUsd).Take(20).ToList(),
            OutboundFlows = outbound.OrderByDescending(x => x.VolumeBillionUsd).Take(20).ToList()
        };
    }

    private void LoadAllAtlases()
    {
        var vnPath = ResolveAtlasFilePath("vn_admin_full.json.gz");
        if (vnPath != null)
        {
            LoadVietnamAtlas(vnPath);
        }
        else
        {
            _logger.LogWarning("Không tìm thấy file Data/AdminAtlas/vn_admin_full.json.gz");
        }

        var worldPath = ResolveAtlasFilePath("world_admin_atlas.json.gz");
        if (worldPath != null)
        {
            LoadWorldAtlas(worldPath);
        }
        else
        {
            _logger.LogWarning("Không tìm thấy file Data/AdminAtlas/world_admin_atlas.json.gz");
        }
    }

    private static string? ResolveAtlasFilePath(string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Data", "AdminAtlas", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "AdminAtlas", fileName),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Data", "AdminAtlas", fileName))
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private void LoadVietnamAtlas(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        using var gz = new GZipStream(fs, CompressionMode.Decompress);
        var root = JsonSerializer.Deserialize<VnAtlasRoot>(gz, AtlasJsonOptions);
        if (root == null) return;

        const string countryCode = "VN";
        const string countryName = "Việt Nam";
        var vnCountry = new AdminUnitDto
        {
            Code = countryCode,
            Name = countryName,
            CountryCode = countryCode,
            CountryName = countryName,
            Level = 1,
            ParentCode = "REG-SEA",
            AdminPath = countryName,
            Lat = 16.05,
            Lng = 107.80,
            TagOrZone = "Trung tâm Sản xuất Bán dẫn, Điện tử & Logistics ASEAN",
            DominantSector = "INDUSTRY",
            EstimatedCapitalUsdBn = 38.4,
            ChildCount = root.Provinces.Count
        };
        RegisterUnit(vnCountry);
        _countriesCount++;

        var vnProvs = new List<AdminUnitDto>(root.Provinces.Count);
        foreach (var prov in root.Provinces)
        {
            _vnProvinces++;
            string provSector = InferSectorFromTag(prov.Tag, "INDUSTRY");
            double provLat = prov.Lat;
            double provLng = prov.Lng;
            var provUnit = new AdminUnitDto
            {
                Code = prov.Code,
                Name = prov.Name,
                CountryCode = countryCode,
                CountryName = countryName,
                Level = 2,
                ParentCode = countryCode,
                ProvinceCode = prov.Code,
                ProvinceName = prov.Name,
                AdminPath = $"{countryName} › {prov.Name}",
                Lat = provLat,
                Lng = provLng,
                TagOrZone = prov.Tag,
                DominantSector = provSector,
                EstimatedCapitalUsdBn = 0,
                ChildCount = prov.Districts.Count
            };

            double provCapSum = 0;
            var distList = new List<AdminUnitDto>(prov.Districts.Count);
            foreach (var dist in prov.Districts)
            {
                _vnDistricts++;
                var distUnit = new AdminUnitDto
                {
                    Code = dist.Code,
                    Name = dist.Name,
                    CountryCode = countryCode,
                    CountryName = countryName,
                    Level = 3,
                    ParentCode = prov.Code,
                    ProvinceCode = prov.Code,
                    ProvinceName = prov.Name,
                    DistrictCode = dist.Code,
                    DistrictName = dist.Name,
                    AdminPath = $"{countryName} › {prov.Name} › {dist.Name}",
                    Lat = dist.Lat,
                    Lng = dist.Lng,
                    DominantSector = provSector,
                    ChildCount = dist.Wards.Count
                };

                double distCapSum = 0;
                var wardList = new List<AdminUnitDto>(dist.Wards.Count);
                foreach (var ward in dist.Wards)
                {
                    _vnWards++;
                    string wSec = !string.IsNullOrWhiteSpace(ward.Zone)
                        ? InferSectorFromTag(ward.Zone, provSector)
                        : provSector;
                    double wCap = ward.Cap > 0 ? ward.Cap : 0.15;
                    distCapSum += wCap;

                    var wardUnit = new AdminUnitDto
                    {
                        Code = ward.Code,
                        Name = ward.Name,
                        CountryCode = countryCode,
                        CountryName = countryName,
                        Level = 4,
                        ParentCode = dist.Code,
                        ProvinceCode = prov.Code,
                        ProvinceName = prov.Name,
                        DistrictCode = dist.Code,
                        DistrictName = dist.Name,
                        AdminPath = $"{countryName} › {prov.Name} › {dist.Name} › {ward.Name}",
                        Lat = ward.Lat,
                        Lng = ward.Lng,
                        TagOrZone = ward.Zone,
                        DominantSector = wSec,
                        EstimatedCapitalUsdBn = Math.Round(wCap, 2),
                        ChildCount = 0
                    };

                    RegisterUnit(wardUnit);
                    wardList.Add(wardUnit);
                    AddToBucket(_wardsByProvince, prov.Code, wardUnit);
                    AddToBucket(_wardsByCountry, countryCode, wardUnit);
                }

                distUnit.EstimatedCapitalUsdBn = Math.Round(Math.Max(0.4, distCapSum), 2);
                provCapSum += distCapSum;
                RegisterUnit(distUnit);
                distList.Add(distUnit);
                _wardsByDistrict[dist.Code] = wardList;
            }

            provUnit.EstimatedCapitalUsdBn = Math.Round(Math.Max(1.2, provCapSum), 2);
            RegisterUnit(provUnit);
            vnProvs.Add(provUnit);
            _districtsByProvince[prov.Code] = distList;
        }

        _provincesByCountry[countryCode] = vnProvs;
    }

    private void LoadWorldAtlas(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        using var gz = new GZipStream(fs, CompressionMode.Decompress);
        var root = JsonSerializer.Deserialize<WorldAtlasRoot>(gz, AtlasJsonOptions);
        if (root == null) return;

        foreach (var c in root.Countries)
        {
            _countriesCount++;
            double countryCap = 0;
            var provList = new List<AdminUnitDto>(c.Provinces.Count);
            string topCountrySec = c.Provinces.FirstOrDefault()?.Sector ?? "ECONOMY";

            foreach (var prov in c.Provinces)
            {
                _globalProvinces++;
                string pSec = string.IsNullOrWhiteSpace(prov.Sector) ? topCountrySec : prov.Sector;
                var provUnit = new AdminUnitDto
                {
                    Code = prov.Code,
                    Name = prov.Name,
                    CountryCode = c.Code,
                    CountryName = c.NameVi,
                    Level = 2,
                    ParentCode = c.Code,
                    ProvinceCode = prov.Code,
                    ProvinceName = prov.Name,
                    AdminPath = $"{c.NameVi} › {prov.Name}",
                    Lat = prov.Lat,
                    Lng = prov.Lng,
                    TagOrZone = prov.Tag,
                    DominantSector = pSec,
                    ChildCount = prov.Districts.Count
                };

                double provCap = 0;
                var distList = new List<AdminUnitDto>(prov.Districts.Count);
                foreach (var dist in prov.Districts)
                {
                    _globalDistricts++;
                    var distUnit = new AdminUnitDto
                    {
                        Code = dist.Code,
                        Name = dist.Name,
                        CountryCode = c.Code,
                        CountryName = c.NameVi,
                        Level = 3,
                        ParentCode = prov.Code,
                        ProvinceCode = prov.Code,
                        ProvinceName = prov.Name,
                        DistrictCode = dist.Code,
                        DistrictName = dist.Name,
                        AdminPath = $"{c.NameVi} › {prov.Name} › {dist.Name}",
                        Lat = dist.Lat,
                        Lng = dist.Lng,
                        DominantSector = pSec,
                        ChildCount = dist.Wards.Count
                    };

                    double distCap = 0;
                    var wardList = new List<AdminUnitDto>(dist.Wards.Count);
                    foreach (var ward in dist.Wards)
                    {
                        _globalWards++;
                        string wSec = string.IsNullOrWhiteSpace(ward.Sector) ? pSec : ward.Sector;
                        double wCap = ward.Cap > 0 ? ward.Cap : 8.5;
                        distCap += wCap;

                        var wardUnit = new AdminUnitDto
                        {
                            Code = ward.Code,
                            Name = ward.Name,
                            CountryCode = c.Code,
                            CountryName = c.NameVi,
                            Level = 4,
                            ParentCode = dist.Code,
                            ProvinceCode = prov.Code,
                            ProvinceName = prov.Name,
                            DistrictCode = dist.Code,
                            DistrictName = dist.Name,
                            AdminPath = $"{c.NameVi} › {prov.Name} › {dist.Name} › {ward.Name}",
                            Lat = ward.Lat,
                            Lng = ward.Lng,
                            TagOrZone = ward.Zone,
                            DominantSector = wSec,
                            EstimatedCapitalUsdBn = Math.Round(wCap, 2),
                            ChildCount = 0
                        };

                        RegisterUnit(wardUnit);
                        wardList.Add(wardUnit);
                        AddToBucket(_wardsByProvince, prov.Code, wardUnit);
                        AddToBucket(_wardsByCountry, c.Code, wardUnit);
                    }

                    distUnit.EstimatedCapitalUsdBn = Math.Round(distCap, 2);
                    provCap += distCap;
                    RegisterUnit(distUnit);
                    distList.Add(distUnit);
                    _wardsByDistrict[dist.Code] = wardList;
                }

                provUnit.EstimatedCapitalUsdBn = Math.Round(provCap, 2);
                countryCap += provCap;
                RegisterUnit(provUnit);
                provList.Add(provUnit);
                _districtsByProvince[prov.Code] = distList;
            }

            var countryUnit = new AdminUnitDto
            {
                Code = c.Code,
                Name = c.NameVi,
                CountryCode = c.Code,
                CountryName = c.NameVi,
                Level = 1,
                ParentCode = "WORLD",
                AdminPath = c.NameVi,
                Lat = provList.FirstOrDefault()?.Lat ?? 0,
                Lng = provList.FirstOrDefault()?.Lng ?? 0,
                TagOrZone = provList.FirstOrDefault()?.TagOrZone,
                DominantSector = topCountrySec,
                EstimatedCapitalUsdBn = Math.Round(countryCap, 2),
                ChildCount = provList.Count
            };
            RegisterUnit(countryUnit);
            _provincesByCountry[c.Code] = provList;
        }
    }

    private void RegisterUnit(AdminUnitDto unit)
    {
        _byCode[unit.Code] = unit;
        string normName = NormalizeSearchText(unit.Name);
        string normPath = NormalizeSearchText(unit.AdminPath);
        string normZone = NormalizeSearchText(unit.TagOrZone ?? string.Empty);
        string normCode = NormalizeSearchText(unit.Code);

        _searchIndex.Add(new SearchIndexEntry(
            unit,
            normName,
            StripAdminPrefix(normName),
            normPath,
            normZone,
            normCode,
            SplitWords(normName),
            SplitWords(normPath),
            SplitWords(normZone)));
    }

    private static void AddToBucket(Dictionary<string, List<AdminUnitDto>> dict, string key, AdminUnitDto item)
    {
        if (!dict.TryGetValue(key, out var list))
        {
            list = new List<AdminUnitDto>();
            dict[key] = list;
        }
        list.Add(item);
    }

    private AdminUnitDto? ResolveBestWardForSource(EnrichedFlowEdgeDto dto)
    {
        var src = (dto.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(src)) return null;

        var directUnit = ResolveUnit(src);
        if (directUnit != null && directUnit.Level == 4)
        {
            return directUnit;
        }

        string countryOrProv = directUnit?.Code ?? MapRegionAliasToCountry(src);
        var pool = GetWardPoolForGeo(countryOrProv);
        if (pool.Count == 0) return null;

        string context = NormalizeSearchText($"{dto.DirectionLabel} {dto.Narrative}");
        return SelectBestMatchedWard(pool, dto.SectorCode, dto.SubIndustryCode, context, dto.Id + 17);
    }

    private AdminUnitDto? ResolveBestWardForTarget(EnrichedFlowEdgeDto dto)
    {
        var src = (dto.SourceGeoCode ?? string.Empty).Trim().ToUpperInvariant();
        var tgt = (dto.TargetGeoCode ?? string.Empty).Trim().ToUpperInvariant();
        var text = $"{dto.DirectionLabel} {dto.Narrative}";

        // Quy tắc ánh xạ chính xác các hành lang FDI / bán dẫn / hạ tầng trọng điểm
        string? explicitCode = MatchExplicitCorridorWard(src, tgt, dto.SectorCode, dto.SubIndustryCode, text);
        if (explicitCode != null && _byCode.TryGetValue(explicitCode, out var explicitWard))
        {
            return explicitWard;
        }

        var directUnit = ResolveUnit(tgt);
        if (directUnit != null && directUnit.Level == 4)
        {
            return directUnit;
        }

        string resolvedGeo = directUnit?.Code ?? MapRegionAliasToCountry(tgt);
        var pool = GetWardPoolForGeo(resolvedGeo);
        if (pool.Count == 0) return null;

        string normContext = NormalizeSearchText(text);
        return SelectBestMatchedWard(pool, dto.SectorCode, dto.SubIndustryCode, normContext, dto.Id);
    }

    private string? MatchExplicitCorridorWard(string src, string tgt, string sector, string? sub, string text)
    {
        if (tgt == "VN-BN")
        {
            if (src == "SG" || text.Contains("VSIP", StringComparison.OrdinalIgnoreCase))
                return "VN-BN-D261-W9397"; // P. Phù Chẩn (KCN VSIP Bắc Ninh)
            if (src == "TW" || text.Contains("Foxconn", StringComparison.OrdinalIgnoreCase) || text.Contains("Goertek", StringComparison.OrdinalIgnoreCase))
                return "VN-BN-D256-W9271"; // P. Vân Dương (KCN Quế Võ)
            return "VN-BN-D258-W9205"; // Xã Yên Trung (KCN Yên Phong I & II-C Samsung / Amkor)
        }
        if (tgt == "VN-HCM")
        {
            if (sector == "ECONOMY" || text.Contains("Tài chính", StringComparison.OrdinalIgnoreCase) || text.Contains("Fintech", StringComparison.OrdinalIgnoreCase))
                return text.Contains("Thủ Thiêm", StringComparison.OrdinalIgnoreCase)
                    ? "VN-HCM-D769-W27118"
                    : "VN-HCM-D760-W26740";
            return "VN-HCM-D769-W26833"; // P. Long Thạnh Mỹ (Khu CNC Thủ Đức - Intel/Samsung)
        }
        if (tgt == "VN-HN")
        {
            if (src == "JP" || text.Contains("Sumitomo", StringComparison.OrdinalIgnoreCase) || text.Contains("Đông Anh", StringComparison.OrdinalIgnoreCase))
                return "VN-HN-D17-W508"; // Xã Hải Bối (TP Thông minh Bắc Hà Nội)
            if (text.Contains("Duy Tân", StringComparison.OrdinalIgnoreCase) || text.Contains("Phần mềm", StringComparison.OrdinalIgnoreCase))
                return "VN-HN-D5-W166"; // P. Dịch Vọng
            return "VN-HN-D276-W9988"; // Xã Thạch Hoà (Khu CNC Hòa Lạc)
        }
        if (tgt == "VN-TN") return "VN-TN-D172-W5878"; // P. Đồng Tiến (KCN Yên Bình Samsung SEVT)
        if (tgt == "VN-HP")
        {
            if (src == "KR" || text.Contains("LG", StringComparison.OrdinalIgnoreCase))
                return "VN-HP-D312-W11626"; // P. Hồng Thái (KCN Tràng Duệ LG)
            if (text.Contains("VinFast", StringComparison.OrdinalIgnoreCase) || text.Contains("Cát Hải", StringComparison.OrdinalIgnoreCase))
                return "VN-HP-D317-W11923"; // Xã Đồng Bài (VinFast Cát Hải)
            return "VN-HP-D306-W11411"; // P. Đông Hải 2 (Deep C / Lạch Huyện)
        }
        if (tgt == "VN-BG")
        {
            return text.Contains("Vân Trung", StringComparison.OrdinalIgnoreCase)
                ? "VN-BG-D222-W7801"
                : "VN-BG-D222-W7807"; // P. Quang Châu (Foxconn AI Server)
        }
        if (tgt == "VN-QN") return "VN-QN-D206-W7144"; // Xã Sông Khoai (Amata / JinkoSolar)
        if (tgt == "VN-DN")
        {
            return sector == "SCIENCE" && !text.Contains("Liên Chiểu", StringComparison.OrdinalIgnoreCase)
                ? "VN-DN-D492-W20233"
                : "VN-DN-D497-W20296";
        }
        if (tgt == "VN-BD") return "VN-BD-D718-W25760"; // P. Hoà Phú (TPM Bình Dương / VSIP II-III)
        if (tgt == "VN-DNA")
        {
            return sector == "CONSTRUCTION" || text.Contains("Long Thành", StringComparison.OrdinalIgnoreCase) || text.Contains("Sân bay", StringComparison.OrdinalIgnoreCase)
                ? "VN-DNA-D740-W26395" // Xã Bình Sơn (Sân bay Long Thành)
                : "VN-DNA-D731-W26020"; // P. Long Bình (KCN Amata)
        }
        if (tgt == "VN-VT")
        {
            return src == "TH" || text.Contains("Hóa dầu", StringComparison.OrdinalIgnoreCase) || text.Contains("Long Sơn", StringComparison.OrdinalIgnoreCase)
                ? "VN-VT-D747-W26545" // Xã Long Sơn
                : "VN-VT-D754-W26713"; // P. Phước Hoà (Cảng Cái Mép - Thị Vải)
        }
        if (tgt == "VN-LA") return "VN-LA-D807-W28207"; // Xã Tân Tập (Cảng Quốc tế Long An)

        if (tgt == "MX")
        {
            if (src == "CN" || text.Contains("Hofusan", StringComparison.OrdinalIgnoreCase) || text.Contains("Monterrey", StringComparison.OrdinalIgnoreCase))
                return "MX-NLE-APO-HOF";
            if (sector == "SCIENCE" || sub == "SEMICONDUCTOR" || sub == "AI_AUTOMATION")
                return "MX-JAL-ZAP-ELS";
            return "MX-NLE-APO-STC";
        }
        if (tgt == "TW" && (sector == "SCIENCE" || sub == "SEMICONDUCTOR" || src == "US" || src == "NL" || src == "JP"))
            return "TW-HSQ-BAO-HSP";
        if (tgt == "VN") return "VN-HCM-D769-W26833";
        if (tgt == "ID" && (text.Contains("Niken", StringComparison.OrdinalIgnoreCase) || text.Contains("Pin", StringComparison.OrdinalIgnoreCase) || src == "CN"))
            return "ID-ST-MOR-IMP";
        if (tgt == "ID" && (sector == "CONSTRUCTION" || text.Contains("Whoosh", StringComparison.OrdinalIgnoreCase)))
            return "ID-JB-KRW-HLI";

        if (sector == "TRANSPORT" || sub is "MARITIME_SHIPPING" or "AVIATION_AIRCARGO" or "RAIL_FREIGHT" or "ROAD_LASTMILE_EV" or "PORT_ICD_3PL")
        {
            if (tgt == "NL")
                return sub == "AVIATION_AIRCARGO" ? "NL-NH-SCH-AIR" : "NL-ZH-RTM-MV2";
            if (tgt == "SG")
                return sub == "AVIATION_AIRCARGO" ? "SG-EST-CHA-AIR" : "SG-WST-TUA-MGP";
            if (tgt == "KR")
                return sub == "AVIATION_AIRCARGO" ? "KR-41-INC-ICN" : "KR-26-BSN-NEW";
            if (tgt == "DE")
                return (text.Contains("Duisport", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("Rhine", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("Hamburg", StringComparison.OrdinalIgnoreCase))
                    ? "DE-NW-DUI-PRT"
                    : "DE-SN-LEI-BMW";
            if (tgt == "PL")
                return text.Contains("Gdańsk", StringComparison.OrdinalIgnoreCase)
                    ? "PL-22-GDN-BHB"
                    : "PL-14-RDM-LDZ";
            if (tgt == "US")
                return sub == "AVIATION_AIRCARGO" ? "US-CA-SC-SJC" : "US-CA-LA-PORT";
            if (tgt == "JP") return "JP-23-NGO-PORT";
            if (tgt == "CN") return text.Contains("Ninh Ba", StringComparison.OrdinalIgnoreCase) ? "CN-ZJ-NB-BEI" : "CN-SH-PD-LIN";
            if (tgt == "TH") return "TH-20-LCH-PRT";
            if (tgt == "AU") return text.Contains("Hedland", StringComparison.OrdinalIgnoreCase) ? "AU-WA-PIL-HED" : "AU-NSW-SYD-BOT";
            if (tgt == "AE") return "AE-DU-JBL-JAF";
            if (tgt == "IN") return "IN-GJ-JAM-MUN";
        }

        return null;
    }

    private List<AdminUnitDto> GetWardPoolForGeo(string geoCode)
    {
        if (string.IsNullOrWhiteSpace(geoCode)) return new List<AdminUnitDto>();

        string clean = geoCode.Trim().ToUpperInvariant();
        if (LegacyMacroCodeAliases.TryGetValue(clean, out var aliasTarget))
        {
            clean = aliasTarget;
        }

        if (_wardsByDistrict.TryGetValue(clean, out var dw) && dw.Count > 0) return dw;
        if (_wardsByProvince.TryGetValue(clean, out var pw) && pw.Count > 0) return pw;
        if (_wardsByCountry.TryGetValue(clean, out var cw) && cw.Count > 0) return cw;

        // Lùi dần theo phân cấp dấu '-' trong cùng quốc gia (VD: VN-HCM-Q7 -> VN-HCM -> VN), tuyệt đối không nhảy sang quốc gia khác
        string probe = clean;
        while (true)
        {
            int dash = probe.LastIndexOf('-');
            if (dash <= 0) break;
            probe = probe[..dash];
            if (_wardsByDistrict.TryGetValue(probe, out var dParent) && dParent.Count > 0) return dParent;
            if (_wardsByProvince.TryGetValue(probe, out var pParent) && pParent.Count > 0) return pParent;
            if (_wardsByCountry.TryGetValue(probe, out var cParent) && cParent.Count > 0) return cParent;
        }

        return new List<AdminUnitDto>();
    }

    private static string MapRegionAliasToCountry(string code) => code switch
    {
        "WORLD" => "US",
        "REG-NA" => "US",
        "REG-EA" => "CN",
        "REG-EU" => "DE",
        "REG-SEA" => "SG",
        "REG-SAME" => "SA",
        "REG-LAF" => "BR",
        "REG-EURASIA" => "RU",
        _ => code
    };

    private static AdminUnitDto SelectBestMatchedWard(
        IReadOnlyList<AdminUnitDto> pool,
        string sectorCode,
        string? subIndustryCode,
        string normalizedContext,
        int tieSeed)
    {
        string targetSec = (sectorCode ?? string.Empty).Trim().ToUpperInvariant();
        var subHints = GetSubIndustryKeywords(subIndustryCode);

        AdminUnitDto? best = null;
        double bestScore = double.MinValue;

        for (int i = 0; i < pool.Count; i++)
        {
            var w = pool[i];
            double score = 0;

            if (!string.IsNullOrWhiteSpace(w.TagOrZone))
            {
                score += 18.0;
                var zNorm = NormalizeSearchText(w.TagOrZone);
                var nNorm = NormalizeSearchText(w.Name);
                var dNorm = NormalizeSearchText(w.DistrictName ?? "");

                foreach (var kw in subHints)
                {
                    if (zNorm.Contains(kw, StringComparison.Ordinal)) score += 16.0;
                }

                // Khớp từ khóa giữa mô tả dòng chảy và cụm kinh tế tại xã/phường
                foreach (var tok in normalizedContext.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (tok.Length < 3) continue;
                    if (nNorm.Contains(tok, StringComparison.Ordinal)) score += 24.0;
                    else if (zNorm.Contains(tok, StringComparison.Ordinal)) score += 14.0;
                    else if (dNorm.Contains(tok, StringComparison.Ordinal)) score += 9.0;
                }
            }

            if (string.Equals(w.DominantSector, targetSec, StringComparison.OrdinalIgnoreCase))
            {
                score += 22.0;
            }

            score += Math.Min(12.0, (w.EstimatedCapitalUsdBn ?? 0) * 0.35);

            // Tạo độ phân bổ tất định nếu nhiều xã cùng điểm
            score += ((Math.Abs(tieSeed * 31 + i * 17) % 100) * 0.001);

            if (score > bestScore)
            {
                bestScore = score;
                best = w;
            }
        }

        return best ?? pool[0];
    }

    private static string[] GetSubIndustryKeywords(string? sub) => (sub ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        "SEMICONDUCTOR" => new[] { "ban dan", "chip", "fab", "tsmc", "samsung", "intel", "amkor", "asml", "wafer" },
        "AI_AUTOMATION" => new[] { "ai", "robot", "tu dong", "data", "nvidia", "phan mem", "cong nghe cao" },
        "CLOUD_CYBER" => new[] { "cloud", "data center", "du lieu", "an ninh mang", "fintech" },
        "EV_BATTERY_STORAGE" => new[] { "pin", "ev", "xe dien", "niken", "lithium", "vinfast", "byd", "catl" },
        "SOLAR_WIND" => new[] { "dien mat troi", "dien gio", "hydro", "nang luong sach", "solar" },
        "SMART_COLD_LOGISTICS" => new[] { "cang", "logistics", "kho van", "container", "san bay" },
        "MARITIME_SHIPPING" => new[] { "cang", "container", "tau", "hang hai", "rotterdam", "tuas", "cai mep", "busan" },
        "AVIATION_AIRCARGO" => new[] { "air", "cargo", "san bay", "changi", "schiphol", "incheon", "long thanh", "freight" },
        "RAIL_FREIGHT" => new[] { "duong sat", "rail", "lien van", "icd", "lodz", "a-au" },
        "ROAD_LASTMILE_EV" => new[] { "logistics", "xe dien", "fulfillment", "cao toc", "monterrey", "van tai" },
        "PORT_ICD_3PL" => new[] { "cang", "icd", "kho", "3pl", "4pl", "duisport", "rotterdam", "tuas", "cai mep" },
        "CRITICAL_MINERALS" => new[] { "khoang san", "dat hiem", "lithium", "dong", "niken", "morowali" },
        "PETROCHEM_METALS" => new[] { "hoa dau", "thep", "luyen kim", "long son", "nhom" },
        "AEROSPACE_DEFENSE" => new[] { "hang khong", "vu tru", "spacex", "ve tinh", "quoc phong", "uav" },
        "TELECOM_SUBSEA" => new[] { "cap quang", "5g", "6g", "vien thong", "subsea", "ams-ix", "de-cix" },
        "MODERN_RETAIL_FMCG" => new[] { "ban le", "fmcg", "thuong mai", "tieu dung" },
        "CREATIVE_GAMING_IP" => new[] { "game", "sang tao", "truyen thong", "media", "ip" },
        "DEMOGRAPHICS_LABOR" => new[] { "lao dong", "nhan luc", "dan so", "kieu hoi" },
        "INSURANCE_REITS" => new[] { "bao hiem", "reit", "bat dong san", "tai chinh" },
        "SOVEREIGN_MONETARY" => new[] { "ngan hang trung uong", "ecb", "fed", "trai phieu", "ngoai hoi", "fx" },
        "GEOPOLITICAL_TRADE" => new[] { "thue quan", "cbam", "xuat xu", "nearshoring", "thuong mai" },
        "NUCLEAR_HYDROGEN" => new[] { "hat nhan", "smr", "hydro", "rosatom", "amoniac" },
        "CIRCULAR_WATER_ENV" => new[] { "nuoc", "tuan hoan", "moi truong", "desalination" },
        "INFRASTRUCTURE_HIGHWAY" => new[] { "san bay", "duong sat", "cang", "cao toc", "ha tang" },
        "INDUSTRIAL_PARKS" => new[] { "kcn", "vsip", "khu cong nghiep", "dac khu" },
        "FINTECH" or "DIGITAL_BANKING" or "CRYPTO_WEB3" => new[] { "tai chinh", "fintech", "ngan hang", "cbd", "web3" },
        "BIOPHARMA" or "MEDTECH_DEVICES" => new[] { "duoc", "y te", "vac-xin", "sinh hoc", "bio" },
        "AGRITECH_PRECISION" or "SEAFOOD_EXPORT" => new[] { "nong", "thuy san", "lua", "ca phe", "thuc pham" },
        _ => Array.Empty<string>()
    };

    private static string BuildMoneyFlowChannel(EnrichedFlowEdgeDto dto, AdminUnitDto? tgtWard)
    {
        string flowType = dto.FlowType ?? "TRADE_GOODS";
        string tgtName = tgtWard?.ProvinceName ?? dto.TargetGeoCode;
        string zoneShort = tgtWard != null && !string.IsNullOrWhiteSpace(tgtWard.TagOrZone)
            ? ShortZoneLabel(tgtWard.TagOrZone)
            : tgtName;

        return flowType switch
        {
            "TRANSPORT_LOGISTICS" => $"Tài trợ đội tàu xanh, tín dụng L/C vận tải đa phương thức & Vốn hạ tầng cảng/logistics tại {zoneShort}",
            "TECH_AI" => $"FDI góp vốn cổ phần & Tài trợ R&D đa quốc gia (USD/EUR ➔ nội tệ) giải ngân cho cụm {zoneShort}",
            "FDI_CAPITAL" => $"Giải ngân vốn FDI dài hạn, hợp vốn tín dụng xanh & Quỹ PE/VC qua định chế ngân hàng vào {zoneShort}",
            "INFRASTRUCTURE" => $"Tín dụng dự án PPP, trái phiếu hạ tầng & Vốn ODA/JBIC/AIIB giải ngân theo tiến độ EPC tại {zoneShort}",
            _ => dto.SectorCode switch
            {
                "TRANSPORT" => $"Tín dụng L/C hàng hải/air cargo, tài trợ đội tàu xanh IMO & Hợp đồng 4PL tại {zoneShort}",
                "ENERGY" => $"Hợp đồng bao tiêu dài hạn (PPA/LNG), L/C thương mại năng lượng & Tài trợ chuyển dịch xanh JETP vào {zoneShort}",
                "ECONOMY" => $"Thanh khoản liên ngân hàng xuyên biên giới, ETF cổ phiếu & Tín dụng tài trợ thương mại tại {zoneShort}",
                "AGRICULTURE" => $"Thanh toán L/C xuất khẩu nông sản, tài trợ chuỗi lạnh & Bảo hiểm giá hàng hóa kỳ hạn tại {zoneShort}",
                _ => $"Tín dụng xuất nhập khẩu L/C, thanh toán chuỗi cung ứng SCF & Đầu tư mở rộng dây chuyền tại {zoneShort}"
            }
        };
    }

    private static string BuildOrgRestructuringShift(EnrichedFlowEdgeDto dto, AdminUnitDto? tgtWard)
    {
        string zone = tgtWard?.Name ?? dto.TargetGeoCode;
        return dto.FlowType switch
        {
            "TRANSPORT_LOGISTICS" => $"Chuyển từ vận tải đơn phương thức, tàu dầu nặng & kho thủ công tại {zone} ➔ Logistics 4PL đa phương thức, tàu methanol xanh & cảng tự động hóa AI",
            "TECH_AI" => $"Thu hẹp dây chuyền gia công thủ công tại {zone} ➔ Mở rộng Trung tâm R&D AI, kỹ sư thiết kế vi mạch & đóng gói tự động hóa (nâng tỷ trọng nhân lực chất lượng cao lên 45%+)",
            "FDI_CAPITAL" => $"Chuyển từ nhà máy lắp ráp đơn lẻ ➔ Tổ hợp sản xuất tích hợp chuỗi cung ứng cấp 1-2, áp dụng quản trị ERP/ESG chuẩn toàn cầu tại {zone}",
            "INFRASTRUCTURE" => $"Chuyển từ nhà thầu xây lắp phân mảnh ➔ Tổng thầu EPC số hóa BIM/AI, hình thành doanh nghiệp vận hành cảng/KCN thông minh tại {zone}",
            _ => dto.SectorCode switch
            {
                "TRANSPORT" => $"Tái cấu trúc từ đội xe/tàu rời rạc phát thải cao ➔ Chuỗi vận tải đa phương thức số hóa & cảng xanh tại {zone}",
                "ENERGY" => $"Tái cấu trúc từ nhiệt điện/hóa thạch truyền thống ➔ Mô hình doanh nghiệp điện lực tái tạo, lưu trữ BESS & quản trị tín chỉ carbon tại {zone}",
                "ECONOMY" => $"Cắt giảm quy trình giao dịch giấy truyền thống ➔ Chuyển sang ngân hàng lõi đám mây, Open API Fintech & phân tích rủi ro bằng AI tại {zone}",
                _ => $"Chuyển dịch từ xuất khẩu thô biên lợi nhuận thấp ➔ Chế biến sâu, truy xuất nguồn gốc số & tự động hóa logistics lạnh tại {zone}"
            }
        };
    }

    private static (string Summary, List<OrgShiftBreakdownItemDto> Breakdown) BuildOrgProfileForUnit(
        AdminUnitDto unit,
        string sector,
        int year)
    {
        double aiAdoptionBoost = Math.Clamp((year - 2026) * 2.4, 0, 24);
        string loc = string.IsNullOrWhiteSpace(unit.TagOrZone) ? unit.Name : ShortZoneLabel(unit.TagOrZone);

        string summary = sector switch
        {
            "TRANSPORT" => $"Tại {unit.Name} ({loc}), hạ tầng vận tải & logistics dịch chuyển mạnh sang cảng tự động, đội tàu xanh methanol, đường sắt liên vận và quản trị chuỗi cung ứng 4PL bằng AI.",
            "SCIENCE" => $"Tại {unit.Name} ({loc}), dòng vốn R&D thúc đẩy doanh nghiệp chuyển mạnh từ gia công thuần túy sang làm chủ thiết kế vi mạch, phần mềm AI & vận hành nhà máy tự động.",
            "ECONOMY" => $"Tại {unit.Name} ({loc}), định chế tài chính chuyển đổi sang kiến trúc số Open Banking, thanh toán tức thời & quản trị danh mục bằng AI.",
            "ENERGY" => $"Tại {unit.Name} ({loc}), các tập đoàn năng lượng tái cấu trúc danh mục sang điện sạch, lưu trữ pin BESS, hydro xanh & tuân thủ cơ chế biên giới carbon CBAM.",
            "CONSTRUCTION" => $"Tại {unit.Name} ({loc}), doanh nghiệp hạ tầng và KCN dịch chuyển sang chuẩn KCN sinh thái Net-Zero, quản trị BIM & cảng/kho tự động hóa.",
            _ => $"Tại {unit.Name} ({loc}), doanh nghiệp sản xuất và dịch vụ tái cấu trúc mạnh sang tự động hóa dây chuyền, nâng cấp chuỗi cung ứng xanh và đội ngũ kỹ sư số."
        };

        var breakdown = new List<OrgShiftBreakdownItemDto>
        {
            new()
            {
                Dimension = "Cơ cấu Nhân lực & Kỹ năng",
                FromModel = "Lao động phổ thông lắp ráp / vận hành thủ công",
                ToModel = "Kỹ sư tự động hóa, chuyên gia AI/ESG & kỹ thuật viên bậc cao",
                ShiftPct = Math.Round(24.5 + aiAdoptionBoost * 0.9, 1)
            },
            new()
            {
                Dimension = "Công nghệ & Tự động hóa Vận hành",
                FromModel = "Quản trị rời rạc trên chứng từ giấy / Excel nội bộ",
                ToModel = "Nhà máy thông minh IoT, ERP đám mây & AI dự báo chuỗi cung ứng",
                ShiftPct = Math.Round(31.0 + aiAdoptionBoost * 1.1, 1)
            },
            new()
            {
                Dimension = "Mô hình Tổ chức & Chuỗi Giá trị",
                FromModel = "Đơn vị gia công OEM biên lợi nhuận thấp (<10%)",
                ToModel = "Trung tâm R&D / ODM tích hợp chuỗi cung ứng cấp 1 chuẩn toàn cầu",
                ShiftPct = Math.Round(21.5 + aiAdoptionBoost * 0.75, 1)
            },
            new()
            {
                Dimension = "Cấu trúc Vốn & Tài chính Xanh",
                FromModel = "Tín dụng ngắn hạn thế chấp tài sản truyền thống",
                ToModel = "Vốn FDI chiến lược, tín dụng xanh ESG & tài trợ chuỗi cung ứng số",
                ShiftPct = Math.Round(27.0 + aiAdoptionBoost * 0.85, 1)
            }
        };

        return (summary, breakdown);
    }

    private static string DefaultMoneyChannelForSector(string sector, string countryCode) => sector switch
    {
        "TRANSPORT" => $"Tài trợ đội tàu xanh, tín dụng cảng biển/ICD & Vận tải đa phương thức 4PL ({countryCode})",
        "SCIENCE" => $"Vốn FDI công nghệ cao, Quỹ VC/PE & Tín dụng R&D ngoại tệ ➔ nội tệ ({countryCode})",
        "ECONOMY" => $"Thị trường vốn liên ngân hàng, Trái phiếu xanh & Thanh khoản Fintech ({countryCode})",
        "ENERGY" => $"Tài trợ dự án chuyển dịch năng lượng (JETP), PPA dài hạn & Tín chỉ carbon ({countryCode})",
        "CONSTRUCTION" => $"Vốn đầu tư công, PPP hạ tầng & Tín dụng phát triển KCN ({countryCode})",
        _ => $"Dòng vốn FDI sản xuất, Tín dụng thương mại L/C & Tài trợ chuỗi cung ứng ({countryCode})"
    };

    private static string ShortZoneLabel(string zone)
    {
        var idx = zone.IndexOf('(');
        if (idx > 6 && idx < 48)
        {
            return zone[..idx].Trim();
        }
        return zone.Length > 52 ? zone[..52].Trim() + "..." : zone;
    }

    private static double ScoreSearchEntry(SearchIndexEntry entry, string normQ, string[] tokens)
    {
        double score = 0;

        // Tầng 1: Khớp trực tiếp tên đơn vị hành chính / mã / đường dẫn (ưu tiên cao nhất)
        if (entry.NormCode.Equals(normQ, StringComparison.Ordinal) ||
            entry.NormName.Equals(normQ, StringComparison.Ordinal) ||
            entry.StrippedName.Equals(normQ, StringComparison.Ordinal))
        {
            score = 300.0;
        }
        else if (ContainsWholeWordPhrase(entry.NameWords, tokens))
        {
            score = 220.0;
        }
        else if (AllTokensMatchWordStart(entry.NameWords, tokens))
        {
            score = 170.0;
        }
        else if (AllTokensMatchWordStart(entry.PathWords, tokens))
        {
            score = 120.0;
        }
        // Tầng 2: Khớp theo từ khóa cụm kinh tế/KCN trên ranh giới từ (luôn thấp hơn mọi kết quả khớp tên Tầng 1)
        else if (entry.ZoneWords.Length > 0 && AllTokensMatchWordStart(entry.ZoneWords, tokens))
        {
            score = ContainsWholeWordPhrase(entry.ZoneWords, tokens) ? 67.0 : 58.0;
        }

        if (score > 0 && !string.IsNullOrWhiteSpace(entry.Unit.TagOrZone))
        {
            // Cộng nhẹ +8 trong cùng tầng để Xã Yên Trung (KCN Yên Phong) đứng đầu nhóm Xã Yên Trung, không đẩy Tầng 2 lên Tầng 1
            score += 8.0;
        }

        return score;
    }

    private static string[] SplitWords(string normText) =>
        string.IsNullOrWhiteSpace(normText)
            ? Array.Empty<string>()
            : normText.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string StripAdminPrefix(string normName)
    {
        if (string.IsNullOrEmpty(normName)) return string.Empty;
        ReadOnlySpan<string> prefixes = new[]
        {
            "thanh pho ",
            "thi xa ",
            "thi tran ",
            "phuong ",
            "quan ",
            "huyen ",
            "tinh ",
            "xa "
        };

        foreach (var prefix in prefixes)
        {
            if (normName.StartsWith(prefix, StringComparison.Ordinal) && normName.Length > prefix.Length)
            {
                return normName[prefix.Length..].Trim();
            }
        }
        return normName;
    }

    private static bool ContainsWholeWordPhrase(string[] words, string[] tokens)
    {
        if (tokens.Length == 0 || words.Length < tokens.Length) return false;
        int limit = words.Length - tokens.Length;
        for (int i = 0; i <= limit; i++)
        {
            bool match = true;
            for (int j = 0; j < tokens.Length; j++)
            {
                if (!words[i + j].Equals(tokens[j], StringComparison.Ordinal))
                {
                    match = false;
                    break;
                }
            }
            if (match) return true;
        }
        return false;
    }

    private static bool AllTokensMatchWordStart(string[] words, string[] tokens)
    {
        if (tokens.Length == 0 || words.Length == 0) return false;
        foreach (var tok in tokens)
        {
            bool found = false;
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].StartsWith(tok, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;
        }
        return true;
    }

    /// <summary>Chuẩn hóa chuỗi tiếng Việt / quốc tế về chữ thường không dấu để tìm kiếm nhanh.</summary>
    public static string NormalizeSearchText(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var replaced = input
            .Replace('đ', 'd')
            .Replace('Đ', 'D')
            .Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder(replaced.Length);
        bool prevSpace = false;
        foreach (char ch in replaced)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;

            char lower = char.ToLowerInvariant(ch);
            if (char.IsLetterOrDigit(lower) || lower == '-')
            {
                sb.Append(lower);
                prevSpace = false;
            }
            else if (!prevSpace)
            {
                sb.Append(' ');
                prevSpace = true;
            }
        }
        return sb.ToString().Trim();
    }

    private static string InferSectorFromTag(string? tag, string fallback)
    {
        if (string.IsNullOrWhiteSpace(tag)) return fallback;
        string t = NormalizeSearchText(tag);
        if (t.Contains("ban dan") || t.Contains("chip") || t.Contains("ai ") || t.Contains("cong nghe cao") || t.Contains("phan mem"))
            return "SCIENCE";
        if (t.Contains("tai chinh") || t.Contains("fintech") || t.Contains("ngan hang"))
            return "ECONOMY";
        if (t.Contains("dien") || t.Contains("nang luong") || t.Contains("hoa dau") || t.Contains("lng") || t.Contains("hydro"))
            return "ENERGY";
        if (t.Contains("san bay") || t.Contains("cao toc") || t.Contains("do thi") || t.Contains("ha tang"))
            return "CONSTRUCTION";
        if (t.Contains("cang") || t.Contains("logistics") || t.Contains("du lich"))
            return "SERVICES";
        if (t.Contains("y te") || t.Contains("duoc") || t.Contains("sinh hoc"))
            return "HEALTHCARE";
        if (t.Contains("nong") || t.Contains("thuy san") || t.Contains("lua") || t.Contains("ca phe"))
            return "AGRICULTURE";
        return "INDUSTRY";
    }

    private static string GuessSectorFromName(string text) => InferSectorFromTag(text, "SERVICES");

    private static string GetFirstString(JsonElement obj, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (obj.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.String)
            {
                var v = el.GetString();
                if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            }
        }
        return string.Empty;
    }

    private static string BuildOsmCode(string iso2, string displayName, double lat, double lng)
    {
        var input = $"{iso2}|{displayName}|{lat:F4}|{lng:F4}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var hex = Convert.ToHexString(bytes)[..8];
        return $"OSM-{iso2}-{hex}";
    }

    private static uint ComputeStableHash(string s)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char c in s)
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return hash;
        }
    }

    private bool TryGetCachedOsmSearch(string key, out List<AdminSearchHitDto> hits)
    {
        lock (_osmCacheLock)
        {
            if (_osmSearchCache.TryGetValue(key, out var cached) &&
                DateTime.UtcNow - cached.CreatedUtc < TimeSpan.FromMinutes(30))
            {
                hits = cached.Results;
                return true;
            }
        }
        hits = new List<AdminSearchHitDto>();
        return false;
    }

    private void CacheOsmUnit(string code, AdminUnitDto unit)
    {
        lock (_osmCacheLock)
        {
            if (!_osmUnits.ContainsKey(code))
            {
                while (_osmUnits.Count >= MaxOsmCacheEntries && _osmUnitOrder.Count > 0)
                {
                    var oldest = _osmUnitOrder.Dequeue();
                    _osmUnits.TryRemove(oldest, out _);
                }
                _osmUnitOrder.Enqueue(code);
            }
            _osmUnits[code] = unit;
        }
    }

    private void CacheOsmSearch(string key, List<AdminSearchHitDto> hits)
    {
        lock (_osmCacheLock)
        {
            if (_osmSearchCache.Count >= MaxOsmCacheEntries && !_osmSearchCache.ContainsKey(key))
            {
                var oldest = _osmSearchCache
                    .OrderBy(kv => kv.Value.CreatedUtc)
                    .Take(64)
                    .Select(kv => kv.Key)
                    .ToList();
                foreach (var k in oldest) _osmSearchCache.TryRemove(k, out _);
            }
            _osmSearchCache[key] = new OsmSearchCacheEntry(DateTime.UtcNow, hits);
        }
    }

    private static readonly JsonSerializerOptions AtlasJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Dictionary<string, string> LegacyMacroCodeAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        // Cấp Quận/Huyện/TP (Level 3) từ MacroSeeder
        ["VN-HN-BD"] = "VN-HN-D1",
        ["VN-HN-HK"] = "VN-HN-D2",
        ["VN-HN-CG"] = "VN-HN-D5",
        ["VN-HN-DD"] = "VN-HN-D6",
        ["VN-HN-HM"] = "VN-HN-D8",
        ["VN-HCM-Q1"] = "VN-HCM-D760",
        ["VN-HCM-TD"] = "VN-HCM-D769",
        ["VN-HCM-Q7"] = "VN-HCM-D778",
        ["VN-DN-HC"] = "VN-DN-D492",
        ["VN-DN-ST"] = "VN-DN-D493",
        ["VN-HP-HB"] = "VN-HP-D303",
        ["VN-HP-LC"] = "VN-HP-D305",
        ["VN-HP-AD"] = "VN-HP-D312",
        ["VN-CT-NK"] = "VN-CT-D916",
        ["VN-BD-DA"] = "VN-BD-D724",
        ["VN-BD-TA"] = "VN-BD-D725",
        ["VN-BD-TDM"] = "VN-BD-D718",
        ["VN-BN-TP"] = "VN-BN-D256",
        ["VN-BN-YP"] = "VN-BN-D258",
        ["VN-KH-NT"] = "VN-KH-D568",

        // Cấp Xã/Phường (Level 4) từ MacroSeeder
        ["VN-HN-BD-PX"] = "VN-HN-D1-W1",
        ["VN-HN-BD-DB"] = "VN-HN-D1-W19",
        ["VN-HN-BD-KM"] = "VN-HN-D1-W28",
        ["VN-HN-HK-HB"] = "VN-HN-D2-W61",
        ["VN-HN-HK-TT"] = "VN-HN-D2-W79",
        ["VN-HN-HK-PCT"] = "VN-HN-D2-W85",
        ["VN-HN-CG-ND"] = "VN-HN-D5-W157",
        ["VN-HN-CG-DV"] = "VN-HN-D5-W166",
        ["VN-HN-CG-TH"] = "VN-HN-D5-W175",
        ["VN-HN-DD-OCD"] = "VN-HN-D6-W190",
        ["VN-HN-DD-LH"] = "VN-HN-D6-W199",
        ["VN-HCM-Q1-DK"] = "VN-HCM-D760-W26737",
        ["VN-HCM-Q1-BN"] = "VN-HCM-D760-W26740",
        ["VN-HCM-Q1-BT"] = "VN-HCM-D760-W26743",
        ["VN-HCM-TD-LT"] = "VN-HCM-D769-W26800",
        ["VN-HCM-TD-LTM"] = "VN-HCM-D769-W26833",
        ["VN-HCM-TD-TD"] = "VN-HCM-D769-W27088",
        ["VN-HCM-TD-AP"] = "VN-HCM-D769-W27091",
        ["VN-HCM-Q7-TP"] = "VN-HCM-D778-W27490",
        ["VN-HCM-Q7-PM"] = "VN-HCM-D778-W27493",
        ["VN-DN-HC-TT"] = "VN-DN-D492-W20233",
        ["VN-DN-HC-HC1"] = "VN-DN-D492-W20236",
        ["VN-DN-ST-AHB"] = "VN-DN-D493-W20272",
        ["VN-DN-ST-PM"] = "VN-DN-D493-W20275",
        ["VN-HP-HB-MK"] = "VN-HP-D303-W11311",
        ["VN-HP-HB-HVT"] = "VN-HP-D303-W11320",
        ["VN-HP-LC-AB"] = "VN-HP-D305-W11371",
        ["VN-HP-LC-KD"] = "VN-HP-D305-W11405",
        ["VN-HP-AD-HT"] = "VN-HP-D312-W11626",
        ["VN-CT-NK-TA"] = "VN-CT-D916-W31135",
        ["VN-CT-NK-XK"] = "VN-CT-D916-W31144",
        ["VN-BD-DA-DA"] = "VN-BD-D724-W25942",
        ["VN-BD-DA-TDH"] = "VN-BD-D724-W25948",
        ["VN-BD-TA-LT"] = "VN-BD-D725-W25966",
        ["VN-BD-TA-AP"] = "VN-BD-D725-W25975",
        ["VN-BN-TP-DP"] = "VN-BN-D256-W9181",
        ["VN-BN-TP-SH"] = "VN-BN-D256-W9187",
        ["VN-BN-YP-YT"] = "VN-BN-D258-W9205",
        ["VN-KH-NT-LT"] = "VN-KH-D568-W22363",
        ["VN-KH-NT-VN"] = "VN-KH-D568-W22375"
    };

    private sealed record SearchIndexEntry(
        AdminUnitDto Unit,
        string NormName,
        string StrippedName,
        string NormPath,
        string NormZone,
        string NormCode,
        string[] NameWords,
        string[] PathWords,
        string[] ZoneWords);

    private sealed record OsmSearchCacheEntry(DateTime CreatedUtc, List<AdminSearchHitDto> Results);

    private sealed class VnAtlasRoot
    {
        [JsonPropertyName("p")] public List<VnProvinceRaw> Provinces { get; set; } = new();
    }

    private sealed class VnProvinceRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("t")] public string? Tag { get; set; }
        [JsonPropertyName("d")] public List<VnDistrictRaw> Districts { get; set; } = new();
    }

    private sealed class VnDistrictRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("w")] public List<VnWardRaw> Wards { get; set; } = new();
    }

    private sealed class VnWardRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("z")] public string? Zone { get; set; }
        [JsonPropertyName("cap")] public double Cap { get; set; }
    }

    private sealed class WorldAtlasRoot
    {
        [JsonPropertyName("countries")] public List<WorldCountryRaw> Countries { get; set; } = new();
    }

    private sealed class WorldCountryRaw
    {
        [JsonPropertyName("code")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("nameVi")] public string NameVi { get; set; } = string.Empty;
        [JsonPropertyName("p")] public List<WorldProvinceRaw> Provinces { get; set; } = new();
    }

    private sealed class WorldProvinceRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("t")] public string? Tag { get; set; }
        [JsonPropertyName("sec")] public string? Sector { get; set; }
        [JsonPropertyName("d")] public List<WorldDistrictRaw> Districts { get; set; } = new();
    }

    private sealed class WorldDistrictRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("w")] public List<WorldWardRaw> Wards { get; set; } = new();
    }

    private sealed class WorldWardRaw
    {
        [JsonPropertyName("c")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("n")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("la")] public double Lat { get; set; }
        [JsonPropertyName("ln")] public double Lng { get; set; }
        [JsonPropertyName("z")] public string? Zone { get; set; }
        [JsonPropertyName("sec")] public string? Sector { get; set; }
        [JsonPropertyName("cap")] public double Cap { get; set; }
    }
}
