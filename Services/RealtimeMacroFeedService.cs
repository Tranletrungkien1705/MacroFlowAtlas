using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using MacroFlowAtlas.Hubs;
using MacroFlowAtlas.Models;
using Microsoft.AspNetCore.SignalR;

namespace MacroFlowAtlas.Services;

/// <summary>
/// Bộ nhớ trạng thái thread-safe lưu snapshot dữ liệu kinh tế thời gian thực (FX, Web3 Global Watch, Tin tức Kinh tế).
/// </summary>
public class RealtimeFeedState
{
    private readonly object _sync = new();
    private int _connectedClients;
    private RealtimeSnapshotDto _snapshot = CreateBaselineSnapshot();

    public int IncrementClients()
    {
        int next = Interlocked.Increment(ref _connectedClients);
        lock (_sync)
        {
            _snapshot.ConnectedClients = next;
        }
        return next;
    }

    public int DecrementClients()
    {
        int next;
        while (true)
        {
            int current = Volatile.Read(ref _connectedClients);
            int target = Math.Max(0, current - 1);
            if (Interlocked.CompareExchange(ref _connectedClients, target, current) == current)
            {
                next = target;
                break;
            }
        }
        lock (_sync)
        {
            _snapshot.ConnectedClients = next;
        }
        return next;
    }

    public RealtimeSnapshotDto GetSnapshot(bool throttled = false)
    {
        lock (_sync)
        {
            return new RealtimeSnapshotDto
            {
                UpdatedAtUtc = _snapshot.UpdatedAtUtc,
                FxAsOfDate = _snapshot.FxAsOfDate,
                FxSource = _snapshot.FxSource,
                FxLive = _snapshot.FxLive,
                CryptoLive = _snapshot.CryptoLive,
                NewsLive = _snapshot.NewsLive,
                Throttled = throttled,
                ConnectedClients = Volatile.Read(ref _connectedClients),
                RefreshIntervalSeconds = _snapshot.RefreshIntervalSeconds,
                FxRates = _snapshot.FxRates.Select(x => new RealtimeFxRateDto
                {
                    Currency = x.Currency,
                    Label = x.Label,
                    RatePerUsd = x.RatePerUsd
                }).ToList(),
                CryptoWatch = _snapshot.CryptoWatch.Select(x => new RealtimeCryptoAssetDto
                {
                    Id = x.Id,
                    Symbol = x.Symbol,
                    Name = x.Name,
                    PriceUsd = x.PriceUsd,
                    Change24hPct = x.Change24hPct
                }).ToList(),
                News = _snapshot.News.Select(x => new RealtimeNewsItemDto
                {
                    Title = x.Title,
                    Source = x.Source,
                    Link = x.Link,
                    PublishedAt = x.PublishedAt,
                    Summary = x.Summary
                }).ToList()
            };
        }
    }

    public void UpdateSnapshot(RealtimeSnapshotDto next)
    {
        lock (_sync)
        {
            next.ConnectedClients = Volatile.Read(ref _connectedClients);
            _snapshot = next;
        }
    }

    private static RealtimeSnapshotDto CreateBaselineSnapshot() => new()
    {
        UpdatedAtUtc = DateTime.UtcNow,
        FxAsOfDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
        FxSource = "ECB / Frankfurter (Baseline Cache)",
        FxLive = false,
        CryptoLive = false,
        NewsLive = false,
        RefreshIntervalSeconds = 60,
        FxRates = new List<RealtimeFxRateDto>
        {
            new() { Currency = "EUR", Label = "Euro", RatePerUsd = 0.92 },
            new() { Currency = "JPY", Label = "Yên Nhật", RatePerUsd = 152.4 },
            new() { Currency = "CNY", Label = "Nhân dân tệ", RatePerUsd = 7.24 },
            new() { Currency = "GBP", Label = "Bảng Anh", RatePerUsd = 0.78 },
            new() { Currency = "INR", Label = "Rupee Ấn Độ", RatePerUsd = 84.5 },
            new() { Currency = "SGD", Label = "Đô la Singapore", RatePerUsd = 1.34 },
            new() { Currency = "KRW", Label = "Won Hàn Quốc", RatePerUsd = 1385.0 },
            new() { Currency = "BRL", Label = "Real Brazil", RatePerUsd = 5.75 },
            new() { Currency = "AUD", Label = "Đô la Úc", RatePerUsd = 1.53 },
            new() { Currency = "CAD", Label = "Đô la Canada", RatePerUsd = 1.39 },
            new() { Currency = "CHF", Label = "Franc Thụy Sĩ", RatePerUsd = 0.88 },
            new() { Currency = "TRY", Label = "Lira Thổ Nhĩ Kỳ", RatePerUsd = 34.4 }
        },
        CryptoWatch = new List<RealtimeCryptoAssetDto>
        {
            new() { Id = "bitcoin", Symbol = "BTC", Name = "Bitcoin", PriceUsd = 91500, Change24hPct = 1.2 },
            new() { Id = "ethereum", Symbol = "ETH", Name = "Ethereum", PriceUsd = 3150, Change24hPct = 0.8 },
            new() { Id = "solana", Symbol = "SOL", Name = "Solana", PriceUsd = 195, Change24hPct = 2.1 }
        },
        News = new List<RealtimeNewsItemDto>
        {
            new()
            {
                Title = "World Bank Global Economic Prospects: Triển vọng tăng trưởng & dòng vốn toàn cầu",
                Source = "World Bank",
                Link = "https://www.worldbank.org/en/publication/global-economic-prospects",
                PublishedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                Summary = "Báo cáo vĩ mô định kỳ của Ngân hàng Thế giới về tăng trưởng GDP, thương mại hàng hóa và dòng vốn đầu tư xuyên biên giới."
            },
            new()
            {
                Title = "VnExpress Kinh doanh: Dòng vốn FDI, xuất nhập khẩu và diễn biến vĩ mô Việt Nam",
                Source = "VnExpress Kinh doanh",
                Link = "https://vnexpress.net/kinh-doanh/vi-mo",
                PublishedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                Summary = "Tổng hợp số liệu điều hành vĩ mô, tỷ giá, đầu tư công và làn sóng dịch chuyển chuỗi cung ứng vào các khu công nghiệp Việt Nam."
            },
            new()
            {
                Title = "WTO World Trade Statistics: Xu hướng thương mại hàng hóa & dịch vụ số toàn cầu",
                Source = "WTO",
                Link = "https://www.wto.org/english/res_e/statis_e/wts_e.htm",
                PublishedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                Summary = "Dữ liệu thống kê chính thức của Tổ chức Thương mại Thế giới về dòng chảy xuất nhập khẩu, thuế quan và dịch vụ xuyên biên giới."
            }
        }
    };
}

/// <summary>
/// Dịch vụ nền thu thập dữ liệu kinh tế thời gian thực (FX Frankfurter, Crypto CoinGecko, Tin tức RSS BBC Business)
/// mỗi 60 giây và phát qua SignalR Hub /hubs/macro-live.
/// </summary>
public class RealtimeMacroFeedService : BackgroundService
{
    public const int MaxFeedResponseBytes = 1_048_576; // Giới hạn tối đa 1 MB mỗi phản hồi HTTP từ upstream
    public static readonly TimeSpan ManualRefreshCooldown = TimeSpan.FromSeconds(15);

    private static readonly (string Code, string Label)[] TargetCurrencies =
    {
        ("EUR", "Euro"),
        ("JPY", "Yên Nhật"),
        ("CNY", "Nhân dân tệ"),
        ("GBP", "Bảng Anh"),
        ("INR", "Rupee Ấn Độ"),
        ("SGD", "Đô la Singapore"),
        ("KRW", "Won Hàn Quốc"),
        ("BRL", "Real Brazil"),
        ("AUD", "Đô la Úc"),
        ("CAD", "Đô la Canada"),
        ("CHF", "Franc Thụy Sĩ"),
        ("TRY", "Lira Thổ Nhĩ Kỳ")
    };

    private static readonly Regex HtmlTagRegex = new("<.*?>", RegexOptions.Compiled);

    private readonly IHttpClientFactory _httpFactory;
    private readonly IHubContext<MacroLiveHub> _hubContext;
    private readonly RealtimeFeedState _state;
    private readonly ILogger<RealtimeMacroFeedService> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly object _refreshSync = new();
    private DateTime _lastRefreshUtc = DateTime.MinValue;
    private Task? _inFlightRefreshTask;

    /// <summary>Khởi tạo RealtimeMacroFeedService.</summary>
    public RealtimeMacroFeedService(
        IHttpClientFactory httpFactory,
        IHubContext<MacroLiveHub> hubContext,
        RealtimeFeedState state,
        ILogger<RealtimeMacroFeedService> logger)
    {
        _httpFactory = httpFactory;
        _hubContext = hubContext;
        _state = state;
        _logger = logger;
    }

    /// <summary>Vòng lặp nền: chạy ngay sau 5 giây khởi động và lặp lại mỗi 60 giây.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await TriggerSharedRefreshAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
                await TriggerSharedRefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Chu kỳ cập nhật Realtime Macro Feed gặp lỗi không mong đợi.");
            }
        }
    }

    /// <summary>
    /// Kích hoạt làm mới dữ liệu trực tiếp với cooldown tối thiểu 15 giây (chống spam CoinGecko/SignalR)
    /// và tách rời tác vụ fetch/broadcast khỏi CancellationToken của một HTTP client đơn lẻ.
    /// </summary>
    public async Task<RealtimeSnapshotDto> RefreshNowAsync(CancellationToken ct = default)
    {
        Task? sharedTask = null;
        lock (_refreshSync)
        {
            if (_inFlightRefreshTask != null && !_inFlightRefreshTask.IsCompleted)
            {
                sharedTask = _inFlightRefreshTask;
            }
            else if (_lastRefreshUtc != DateTime.MinValue &&
                     (DateTime.UtcNow - _lastRefreshUtc) < ManualRefreshCooldown)
            {
                return _state.GetSnapshot(throttled: true);
            }
            else
            {
                // Dùng CancellationToken.None để một browser đóng tab/hủy request KHÔNG làm hủy fetch & broadcast chung
                sharedTask = SafeRefreshAndBroadcastAsync(CancellationToken.None);
                _inFlightRefreshTask = sharedTask;
            }
        }

        // Chỉ đợi theo token của HTTP caller; tác vụ dùng chung vẫn tiếp tục chạy tới khi hoàn tất
        await sharedTask.WaitAsync(ct);
        return _state.GetSnapshot(throttled: false);
    }

    private Task TriggerSharedRefreshAsync(CancellationToken stoppingToken)
    {
        Task sharedTask;
        lock (_refreshSync)
        {
            if (_inFlightRefreshTask != null && !_inFlightRefreshTask.IsCompleted)
            {
                sharedTask = _inFlightRefreshTask;
            }
            else
            {
                sharedTask = SafeRefreshAndBroadcastAsync(stoppingToken);
                _inFlightRefreshTask = sharedTask;
            }
        }
        return sharedTask;
    }

    private async Task SafeRefreshAndBroadcastAsync(CancellationToken ct)
    {
        if (!await _refreshLock.WaitAsync(TimeSpan.FromSeconds(2), ct))
        {
            return;
        }

        try
        {
            var prev = _state.GetSnapshot();
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            linkedCts.CancelAfter(TimeSpan.FromSeconds(10));

            var fxTask = FetchFxRatesAsync(prev, linkedCts.Token);
            var cryptoTask = FetchCryptoWatchAsync(prev, linkedCts.Token);
            var newsTask = FetchWorldBusinessNewsAsync(prev, linkedCts.Token);

            await Task.WhenAll(fxTask, cryptoTask, newsTask);

            var fxRes = await fxTask;
            var cryptoRes = await cryptoTask;
            var newsRes = await newsTask;

            var next = new RealtimeSnapshotDto
            {
                UpdatedAtUtc = DateTime.UtcNow,
                FxAsOfDate = fxRes.AsOfDate,
                FxSource = fxRes.IsLive ? "Frankfurter (ECB Live)" : prev.FxSource,
                FxLive = fxRes.IsLive,
                CryptoLive = cryptoRes.IsLive,
                NewsLive = newsRes.IsLive,
                Throttled = false,
                RefreshIntervalSeconds = 60,
                FxRates = fxRes.Rates,
                CryptoWatch = cryptoRes.Assets,
                News = newsRes.Items
            };

            _state.UpdateSnapshot(next);
            lock (_refreshSync)
            {
                _lastRefreshUtc = DateTime.UtcNow;
            }

            var broadcastSnap = _state.GetSnapshot();

            try
            {
                await _hubContext.Clients.All.SendAsync("ReceiveLiveTick", broadcastSnap, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể phát sự kiện ReceiveLiveTick qua SignalR.");
            }
        }
        finally
        {
            lock (_refreshSync)
            {
                _inFlightRefreshTask = null;
            }
            _refreshLock.Release();
        }
    }

    private async Task<(bool IsLive, string AsOfDate, List<RealtimeFxRateDto> Rates)> FetchFxRatesAsync(
        RealtimeSnapshotDto fallback,
        CancellationToken ct)
    {
        try
        {
            var client = _httpFactory.CreateClient("RealtimeFeed");
            using var resp = await client.GetAsync(
                "https://api.frankfurter.app/latest?from=USD",
                HttpCompletionOption.ResponseHeadersRead,
                ct);
            resp.EnsureSuccessStatusCode();

            var jsonText = await ReadBoundedUtf8Async(resp, MaxFeedResponseBytes, ct);
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;

            string asOf = root.TryGetProperty("date", out var dEl)
                ? (dEl.GetString() ?? DateTime.UtcNow.ToString("yyyy-MM-dd"))
                : DateTime.UtcNow.ToString("yyyy-MM-dd");

            if (!root.TryGetProperty("rates", out var ratesEl))
            {
                return (false, fallback.FxAsOfDate, fallback.FxRates);
            }

            var list = new List<RealtimeFxRateDto>();
            foreach (var (code, label) in TargetCurrencies)
            {
                if (ratesEl.TryGetProperty(code, out var valEl) && valEl.TryGetDouble(out var rate))
                {
                    list.Add(new RealtimeFxRateDto
                    {
                        Currency = code,
                        Label = label,
                        RatePerUsd = Math.Round(rate, rate >= 50 ? 2 : 4)
                    });
                }
            }

            if (list.Count == 0)
            {
                return (false, fallback.FxAsOfDate, fallback.FxRates);
            }

            return (true, asOf, list);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tạm fallback tỷ giá FX (Frankfurter API không phản hồi hoặc vượt ngưỡng kích thước).");
            return (false, fallback.FxAsOfDate, fallback.FxRates);
        }
    }

    private async Task<(bool IsLive, List<RealtimeCryptoAssetDto> Assets)> FetchCryptoWatchAsync(
        RealtimeSnapshotDto fallback,
        CancellationToken ct)
    {
        try
        {
            var client = _httpFactory.CreateClient("RealtimeFeed");
            using var resp = await client.GetAsync(
                "https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum,solana&vs_currencies=usd&include_24hr_change=true",
                HttpCompletionOption.ResponseHeadersRead,
                ct);
            resp.EnsureSuccessStatusCode();

            var jsonText = await ReadBoundedUtf8Async(resp, MaxFeedResponseBytes, ct);
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;

            var specs = new[]
            {
                ("bitcoin", "BTC", "Bitcoin"),
                ("ethereum", "ETH", "Ethereum"),
                ("solana", "SOL", "Solana")
            };

            var assets = new List<RealtimeCryptoAssetDto>();
            foreach (var (id, sym, name) in specs)
            {
                if (root.TryGetProperty(id, out var el) &&
                    el.TryGetProperty("usd", out var priceEl) &&
                    priceEl.TryGetDouble(out var price))
                {
                    double chg = el.TryGetProperty("usd_24h_change", out var chgEl) && chgEl.TryGetDouble(out var c)
                        ? Math.Round(c, 2)
                        : 0;
                    assets.Add(new RealtimeCryptoAssetDto
                    {
                        Id = id,
                        Symbol = sym,
                        Name = name,
                        PriceUsd = Math.Round(price, 2),
                        Change24hPct = chg
                    });
                }
            }

            if (assets.Count == 0)
            {
                return (false, fallback.CryptoWatch);
            }

            return (true, assets);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tạm fallback chỉ số Web3 Global Watch (CoinGecko API giới hạn tốc độ, ngoại tuyến hoặc vượt ngưỡng kích thước).");
            return (false, fallback.CryptoWatch);
        }
    }

    private async Task<(bool IsLive, List<RealtimeNewsItemDto> Items)> FetchWorldBusinessNewsAsync(
        RealtimeSnapshotDto fallback,
        CancellationToken ct)
    {
        var combined = new List<RealtimeNewsItemDto>();
        var sources = new (string FeedUrl, string SourceLabel, string FallbackPage, int TakeCount)[]
        {
            ("https://vnexpress.net/rss/kinh-doanh.rss", "VnExpress Kinh doanh Live", "https://vnexpress.net/kinh-doanh", 6),
            ("https://feeds.bbci.co.uk/news/business/rss.xml", "BBC Business Live", "https://www.worldbank.org/en/publication/global-economic-prospects", 6)
        };

        var client = _httpFactory.CreateClient("RealtimeFeed");
        foreach (var src in sources)
        {
            try
            {
                using var resp = await client.GetAsync(
                    src.FeedUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    ct);
                resp.EnsureSuccessStatusCode();

                var xmlText = await ReadBoundedUtf8Async(resp, MaxFeedResponseBytes, ct);
                var parsed = ParseRssItemsSafely(xmlText, src.SourceLabel, src.FallbackPage, src.TakeCount);
                combined.AddRange(parsed);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Tạm bỏ qua nguồn RSS {Source} ({Url}) do không khả dụng hoặc quá hạn.", src.SourceLabel, src.FeedUrl);
            }
        }

        if (combined.Count == 0)
        {
            return (false, fallback.News);
        }

        return (true, combined.Take(12).ToList());
    }

    /// <summary>
    /// Đọc nội dung UTF-8 từ HttpResponseMessage với giới hạn dung lượng cứng (mặc định 1 MB) chống OOM.
    /// </summary>
    public static async Task<string> ReadBoundedUtf8Async(
        HttpResponseMessage resp,
        int maxBytes = MaxFeedResponseBytes,
        CancellationToken ct = default)
    {
        if (resp.Content.Headers.ContentLength is long declaredLen && declaredLen > maxBytes)
        {
            throw new InvalidOperationException($"Phản hồi upstream vượt quá giới hạn {maxBytes} bytes ({declaredLen} bytes).");
        }

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        int totalRead = 0;

        while (true)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
            if (read == 0) break;

            totalRead += read;
            if (totalRead > maxBytes)
            {
                throw new InvalidOperationException($"Luồng dữ liệu upstream vượt quá giới hạn {maxBytes} bytes.");
            }

            ms.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }

    /// <summary>
    /// Phân tích XML RSS an toàn: cấm hoàn toàn DTD/XXE và giới hạn ký tự thực thể/tài liệu.
    /// Giữ nguyên 100% đường dẫn bài viết gốc (HTTPS) từ nguồn RSS.
    /// </summary>
    public static List<RealtimeNewsItemDto> ParseRssItemsSafely(
        string xmlText,
        string sourceLabel = "BBC Business Live",
        string fallbackUrl = "https://www.worldbank.org/en/publication/global-economic-prospects",
        int maxItems = 10)
    {
        var xmlSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 1024,
            MaxCharactersInDocument = 1_500_000
        };

        using var stringReader = new StringReader(xmlText);
        using var reader = XmlReader.Create(stringReader, xmlSettings);
        var xdoc = XDocument.Load(reader);

        return xdoc.Descendants("item")
            .Select(item =>
            {
                var title = CleanText(item.Element("title")?.Value);
                var rawLink = (item.Element("link")?.Value ?? string.Empty).Trim();
                var pubDate = (item.Element("pubDate")?.Value ?? string.Empty).Trim();
                var desc = CleanText(item.Element("description")?.Value);
                var safeLink = IsSafeHttpsUrl(rawLink) ? rawLink : fallbackUrl;

                return new RealtimeNewsItemDto
                {
                    Title = title,
                    Source = sourceLabel,
                    Link = safeLink,
                    PublishedAt = pubDate,
                    Summary = desc.Length > 220 ? desc[..220] + "…" : desc
                };
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Title))
            .Take(maxItems)
            .ToList();
    }

    /// <summary>Chỉ cho phép URL tuyệt đối sử dụng giao thức HTTPS an toàn.</summary>
    public static bool IsSafeHttpsUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
               string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    private static string CleanText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var decoded = WebUtility.HtmlDecode(raw);
        return HtmlTagRegex.Replace(decoded, string.Empty).Trim();
    }

    /// <summary>Giải phóng semaphore khi dừng dịch vụ.</summary>
    public override void Dispose()
    {
        _refreshLock.Dispose();
        base.Dispose();
    }
}
