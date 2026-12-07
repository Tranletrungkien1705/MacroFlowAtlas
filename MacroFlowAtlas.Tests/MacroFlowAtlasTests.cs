using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Xml;
using MacroFlowAtlas.Controllers;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Hubs;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MacroFlowAtlas.Tests;

/// <summary>
/// Bộ kiểm thử đơn vị và tích hợp cốt lõi cho MacroFlow Atlas:
/// phân cấp địa lý 5 tầng (tới Xã/Phường), lưu trữ dòng chảy DB, phân tích Ngành Dịch vụ,
/// dự báo 10 năm (2027-2036) 3 kịch bản, dòng thời gian Cổ đại -> Hiện đại và nhật ký Scanner.
/// </summary>
public class MacroFlowAtlasTests
{
    private static async Task<AppDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await DbUtil.EnsureDatabaseReadyAsync(db);
        await MacroSeeder.SeedAsync(db);
        await ProductCatalogSeeder.SeedAsync(db);
        return db;
    }

    [Fact]
    public async Task GeoHierarchy_ShouldDrillDownFromWorldToWard()
    {
        await using var db = await CreateSeededContextAsync();
        var geo = new GeoHierarchyService(db);

        var regions = await geo.GetNodesAsync(0, null, null, null, null, null);
        var countries = await geo.GetNodesAsync(1, null, null, null, null, null);
        var provinces = await geo.GetNodesAsync(2, "VN", null, null, null, null);
        var districts = await geo.GetNodesAsync(3, "VN-HN", null, null, null, null);
        var wards = await geo.GetNodesAsync(4, "VN-HN-CG", null, null, null, null);
        var allWards = await geo.GetNodesAsync(4, null, null, null, null, null);

        Assert.Equal(6, regions.Count);
        Assert.Equal(16, countries.Count);
        Assert.Equal(8, provinces.Count);
        Assert.Equal(4, districts.Count);
        Assert.True(wards.Count >= 3);
        Assert.True(allWards.Count >= 32);

        var breadcrumb = await geo.GetBreadcrumbAsync("VN-HN-CG-DV");
        Assert.Equal(5, breadcrumb.Count);
        Assert.Equal(new[] { "REG-SEA", "VN", "VN-HN", "VN-HN-CG", "VN-HN-CG-DV" }, breadcrumb.Select(x => x.Code).ToArray());
    }

    [Fact]
    public async Task MacroFlowService_ShouldPersistAndQueryServerFlows()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);

        var initial2026 = await flowSvc.GetFlowsAsync(2026, "ALL");
        Assert.NotEmpty(initial2026);

        var saved = await flowSvc.UpsertFlowBatchAsync(new[]
        {
            new FlowEdgeUpsertRequest
            {
                Year = 2026,
                SectorCode = "SCIENCE",
                SourceGeoCode = "VN-HN",
                TargetGeoCode = "VN-HN-CG-DV",
                FlowIntensity = 95,
                VolumeBillionUsd = 14.2,
                GrowthRatePct = 12.8,
                DirectionLabel = "Trung tâm R&D Hà Nội -> P. Dịch Vọng",
                Narrative = "Kiểm thử lưu luồng AI server."
            }
        });

        Assert.Single(saved);
        Assert.Equal(95, saved[0].FlowIntensity);

        var reloaded = await flowSvc.GetFlowsAsync(2026, "SCIENCE", level: 4, parentCode: "VN-HN-CG");
        Assert.Contains(reloaded, x => x.TargetGeoCode == "VN-HN-CG-DV" && x.DirectionLabel.Contains("Dịch Vọng"));
    }

    [Fact]
    public async Task ServiceImpactAnalyzer_ShouldScoreAllSevenNonServiceDrivers()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);
        var analyzer = new ServiceImpactAnalyzer(db, flowSvc);

        var report = await analyzer.AnalyzeAsync("VN-HN-CG-DV", 2026);

        Assert.Equal("VN-HN-CG-DV", report.GeoCode);
        Assert.InRange(report.ServiceHealthScore, 10, 100);
        Assert.Equal(7, report.CrossSectorElasticity.Count);
        Assert.Equal(3, report.TopPositiveDrivers.Count);
        Assert.NotEmpty(report.TopRiskFactors);
        Assert.Contains("Dịch Vọng", report.ExecutiveNarrative);
    }

    [Fact]
    public async Task ForecastEngine_ShouldGenerate10Years2027To2036AcrossScenarios()
    {
        await using var db = await CreateSeededContextAsync();
        var engine = new ForecastEngineService(db);

        var baseline = await engine.GetForecastSeriesAsync("VN", "SERVICES", "baseline");
        var optimistic = await engine.GetForecastSeriesAsync("VN", "SERVICES", "optimistic");
        var stress = await engine.GetForecastSeriesAsync("VN", "SERVICES", "stress");

        var fBase = baseline.Points.Where(p => p.IsForecast).ToList();
        var fOpt = optimistic.Points.Where(p => p.IsForecast).ToList();
        var fStress = stress.Points.Where(p => p.IsForecast).ToList();

        Assert.Equal(10, fBase.Count);
        Assert.Equal(2027, fBase.First().Year);
        Assert.Equal(2036, fBase.Last().Year);
        Assert.All(fBase, p => Assert.True(p.P10 <= p.P50 && p.P50 <= p.P90));

        // Kịch bản lạc quan năm 2036 phải cao hơn cơ sở, cơ sở phải cao hơn kịch bản rủi ro
        Assert.True(fOpt.Last().P50 > fBase.Last().P50);
        Assert.True(fBase.Last().P50 > fStress.Last().P50);

        int persisted = await engine.RecomputeAndPersistAsync("VN", "optimistic");
        Assert.Equal(80, persisted); // 8 sectors * 10 years
    }

    [Fact]
    public async Task Timeline_ShouldCoverAncientToModernAndEvents()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);

        var years = await flowSvc.GetTimelineYearsAsync();
        Assert.Contains(-3000, years);
        Assert.Contains(1986, years);
        Assert.Contains(2026, years);
        Assert.Contains(2036, years);

        var ancientFlows = await flowSvc.GetFlowsAsync(-3000, "ALL");
        Assert.NotEmpty(ancientFlows);

        var events = await flowSvc.GetEventsAsync(year: 1986, geoCode: "VN");
        Assert.Contains(events, e => e.Year == 1986 && e.Title.Contains("Đổi mới"));
    }

    [Fact]
    public async Task ScannerService_ShouldIngestCustomKnowledgeAndLog()
    {
        await using var db = await CreateSeededContextAsync();
        var engine = new ForecastEngineService(db);
        var scanner = new WorldKnowledgeScannerService(db, new DummyHttpClientFactory(), engine);

        var log = await scanner.IngestCustomKnowledgeAsync(new CustomKnowledgeIngestRequest
        {
            SourceName = "UnitTest Custom Feed",
            Metrics = new List<CustomMetricItem>
            {
                new()
                {
                    GeoCode = "VN",
                    SectorCode = "SERVICES",
                    Year = 2026,
                    IndexValue = 812.5,
                    GdpBillionUsd = 265.4,
                    GrowthRatePct = 8.9,
                    EmploymentSharePct = 44.2,
                    SourceNote = "UnitTest Verified"
                }
            }
        });

        Assert.Equal("Success", log.Status);
        Assert.Equal(1, log.RecordsUpdated);

        var logs = await scanner.GetLogsAsync(10);
        Assert.Contains(logs, l => l.SourceName == "UnitTest Custom Feed");

        var status = await scanner.GetStatusAsync();
        Assert.True(status.IntervalHours >= 1);
        Assert.True(status.TotalScans >= 1);
    }

    [Fact]
    public async Task InvestmentAdvisor_ShouldFollowGlobalEconomyForCryptoAndBoostInfraLogistics()
    {
        await using var db = await CreateSeededContextAsync();
        var advisor = new InvestmentAdvisorService(db);

        var advice = await advisor.EvaluateInvestmentAsync("VN", 2026, "baseline");

        Assert.NotEmpty(advice.TopInvest);
        Assert.NotEmpty(advice.WatchList);

        // Tuân thủ nguyên tắc đi theo kinh tế thế giới: CRYPTO_WEB3 ở WatchList với trạng thái THEO DÕI TOÀN CẦU, không đánh giá vội là TRÁNH
        var crypto = advice.WatchList.FirstOrDefault(x => x.SubIndustryCode == "CRYPTO_WEB3");
        Assert.NotNull(crypto);
        Assert.Equal("THEO DÕI TOÀN CẦU", crypto!.Recommendation);
        Assert.True(crypto.GlobalTrajectoryScore >= 60);
        Assert.DoesNotContain(advice.AvoidList, x => x.SubIndustryCode == "CRYPTO_WEB3");

        Assert.Contains(advice.TopInvest, x => x.SubIndustryCode == "SEMICONDUCTOR" && x.InvestmentScore >= 85);
        Assert.Contains(advice.TopInvest, x => x.SubIndustryCode == "SMART_COLD_LOGISTICS");
        Assert.Contains(advice.TopInvest, x => x.SubIndustryCode == "INFRASTRUCTURE_HIGHWAY");
    }

    [Fact]
    public async Task IndustryTransitionService_ShouldFilterMultiGeoAndTimeRangeWithEvidenceUrls()
    {
        await using var db = await CreateSeededContextAsync();
        var svc = new IndustryTransitionService(db);

        var filtered = await svc.GetTransitionsAsync(new[] { "VN", "US", "CN" }, 2015, 2036);
        Assert.True(filtered.Count >= 10);
        Assert.All(filtered, t =>
        {
            Assert.Contains(t.GeoCode, new[] { "VN", "US", "CN" });
            Assert.False(string.IsNullOrWhiteSpace(t.EvidenceUrl));
            Assert.StartsWith("https://", t.EvidenceUrl);
        });

        var ancientIndustrial = await svc.GetTransitionsAsync(new[] { "US", "DE" }, 1700, 1950);
        Assert.NotEmpty(ancientIndustrial);
    }

    [Fact]
    public async Task KnowledgeComprehension_ShouldAnalyzeFullTextWithoutBrittleKeywords()
    {
        await using var db = await CreateSeededContextAsync();
        var svc = new KnowledgeComprehensionService(db);

        // Nạp một báo cáo dùng thuật ngữ mới ("kinh tế tầm thấp", "drone vận tải hàng hóa y tế") không nằm trong bảng keyword cố định
        var res = await svc.AnalyzeAndStoreFullTextAsync(new FullTextComprehensionRequest
        {
            Title = "Kinh tế Tầm thấp & Drone Vận tải Y tế Vùng sâu",
            DomainPillar = "Công nghệ & AI",
            EvidenceSource = "WEF Aviation Report",
            EvidenceUrl = "https://www.weforum.org/",
            GeoCode = "VN",
            Year = 2026,
            Content = "Nhu cầu vận chuyển mẫu xét nghiệm y tế tới vùng hải đảo tạo ra thị trường kinh tế tầm thấp. Dòng vốn đầu tư mạo hiểm đang chảy vào thiết bị bay không người lái tự hành kết hợp chính sách thử nghiệm hành lang bay an toàn theo chuẩn quốc tế."
        });

        Assert.Equal("Kinh tế Tầm thấp & Drone Vận tải Y tế Vùng sâu", res.Dossier.Title);
        Assert.Contains("tầm thấp", res.Dossier.FullNarrative);
        Assert.NotEmpty(res.Dossier.DemandDrivers);
        Assert.NotEmpty(res.Dossier.CapitalFlowMechanism);
        Assert.NotEmpty(res.SynthesizedSignals);

        var dossiers = await svc.GetDossiersAsync(query: "tầm thấp");
        Assert.Contains(dossiers.Dossiers, d => d.Title.Contains("Tầm thấp"));
        Assert.True(dossiers.AvailablePillars.Count >= 5);
    }

    [Fact]
    public async Task KnowledgePackLoader_ShouldIngestAllSixHarvestedJsonPacks()
    {
        await using var db = await CreateSeededContextAsync();
        var kbDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "KnowledgeBase"));
        if (!Directory.Exists(kbDir)) return;

        var (inserted, _, files) = await KnowledgePackLoader.LoadPacksAsync(db, kbDir);
        Assert.Equal(6, files);
        Assert.True(inserted >= 50);

        var totalDossiers = await db.EconomicKnowledgeDocs.CountAsync();
        var totalTransitions = await db.IndustryTransitions.CountAsync();
        Assert.True(totalDossiers >= 55);
        Assert.True(totalTransitions >= 50);
    }

    [Fact]
    public async Task ProductsApi_ShouldReturn60PlusRichProductsAcrossAllSectors()
    {
        await using var db = await CreateSeededContextAsync();
        var productSvc = new ProductCatalogService(db);
        var controller = new ProductsController(productSvc);

        var actionResult = await controller.GetProducts();
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var payload = Assert.IsType<ProductCatalogResponseDto>(okResult.Value);

        Assert.True(payload.TotalCount >= 60, $"Expected >= 60 products, got {payload.TotalCount}");
        Assert.True(payload.TotalMarketSizeUsdBn > 5000);
        Assert.True(payload.SectorBreakdown.Count >= 8);

        Assert.All(payload.Items, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.ActionableOpportunityVi), $"Empty ActionableOpportunityVi for {p.Code}");
            Assert.False(string.IsNullOrWhiteSpace(p.ReplacesProduct), $"Empty ReplacesProduct for {p.Code}");
            Assert.False(string.IsNullOrWhiteSpace(p.NextGenReplacement), $"Empty NextGenReplacement for {p.Code}");
            Assert.False(string.IsNullOrWhiteSpace(p.EvidenceUrl), $"Empty EvidenceUrl for {p.Code}");
            Assert.StartsWith("https://", p.EvidenceUrl);
        });

        // Kiểm thử lọc từ khóa không phân biệt hoa thường và theo ngành
        var gpuResult = await controller.GetProducts(sectorCode: "SCIENCE", q: "nvidia");
        var gpuOk = Assert.IsType<OkObjectResult>(gpuResult);
        var gpuPayload = Assert.IsType<ProductCatalogResponseDto>(gpuOk.Value);
        Assert.Contains(gpuPayload.Items, p => p.Code == "SCI-AI-GPU-B200");

        // Kiểm thử RWA / Crypto vẫn giữ thái độ THEO DÕI TOÀN CẦU
        var rwaResult = await controller.GetProducts(q: "Stablecoin");
        var rwaOk = Assert.IsType<OkObjectResult>(rwaResult);
        var rwaPayload = Assert.IsType<ProductCatalogResponseDto>(rwaOk.Value);
        Assert.Contains(rwaPayload.Items, p => p.InvestmentVerdict == "THEO DÕI TOÀN CẦU");
    }

    [Fact]
    public async Task FlowsAndRegionDetail_ShouldIncludeFeaturedProductsAndTopProducts()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);
        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);

        var flowsCtrl = new FlowsController(flowSvc, productSvc);
        var flowRes = Assert.IsType<OkObjectResult>(await flowsCtrl.GetFlows(2026, "ALL"));
        var enrichedFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(flowRes.Value);
        Assert.NotEmpty(enrichedFlows);
        Assert.Contains(enrichedFlows, f => f.FeaturedProducts.Count > 0);

        var lifecycleSvc = new IndustryLifecycleService(db, geoSvc);
        var geoCtrl = new GeoController(geoSvc, productSvc, flowSvc, lifecycleSvc, db);
        var detailRes = Assert.IsType<OkObjectResult>(await geoCtrl.GetRegionDetail(code: null, id: "VN-HN-CG-DV", year: 2026));
        var detail = Assert.IsType<RegionDetailResponseDto>(detailRes.Value);
        Assert.Equal("VN-HN-CG-DV", detail.Region.Code);
        Assert.NotEmpty(detail.TopProducts);
    }

    [Fact]
    public async Task GeoCodeLookups_ShouldResolveLowercaseCodesAcrossAllServices()
    {
        await using var db = await CreateSeededContextAsync();
        var forecastSvc = new ForecastEngineService(db);
        var advisorSvc = new InvestmentAdvisorService(db);
        var flowSvc = new MacroFlowService(db);
        var analyzerSvc = new ServiceImpactAnalyzer(db, flowSvc);
        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);
        var knowledgeSvc = new KnowledgeComprehensionService(db);

        // "us" phải trả về Hoa Kỳ (US), không fallback nhầm sang VN
        var usForecast = await forecastSvc.GetForecastSeriesAsync("us", "services", "baseline");
        Assert.Equal("US", usForecast.GeoCode);
        Assert.Equal("Hoa Kỳ", usForecast.GeoName);

        // "de" phải trả về Đức (DE), không fallback sang US
        var deAdvice = await advisorSvc.EvaluateInvestmentAsync("de", 2026, "baseline");
        Assert.Equal("DE", deAdvice.GeoCode);
        Assert.Equal("Đức", deAdvice.GeoName);

        // "vn" phải tính đúng điểm thực tế từ dữ liệu VN
        var vnUpper = await analyzerSvc.AnalyzeAsync("VN", 2026);
        var vnLower = await analyzerSvc.AnalyzeAsync("vn", 2026);
        Assert.Equal("VN", vnLower.GeoCode);
        Assert.Equal(vnUpper.ServiceHealthScore, vnLower.ServiceHealthScore);

        var vnMetrics = await flowSvc.GetMetricsByGeoAndYearAsync("vn", 2026);
        Assert.NotEmpty(vnMetrics);

        var vnCrumb = await geoSvc.GetBreadcrumbAsync("vn-hn-cg");
        Assert.Equal(4, vnCrumb.Count);
        Assert.Equal(new[] { "REG-SEA", "VN", "VN-HN", "VN-HN-CG" }, vnCrumb.Select(x => x.Code).ToArray());

        var vnProds = await productSvc.QueryProductsAsync(regionCode: "vn");
        Assert.NotEmpty(vnProds.Items);

        var vnDossiers = await knowledgeSvc.GetDossiersAsync(geoCode: "vn");
        Assert.NotNull(vnDossiers);
    }

    [Fact]
    public async Task KnowledgeComprehension_ShouldRejectJavascriptEvidenceUrlAndBoundSourceName()
    {
        await using var db = await CreateSeededContextAsync();
        var svc = new KnowledgeComprehensionService(db);
        var ctrl = new KnowledgeController(svc);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            svc.AnalyzeAndStoreFullTextAsync(new FullTextComprehensionRequest
            {
                Title = "XSS Probe",
                EvidenceUrl = "javascript:alert(document.cookie)",
                Content = "Nội dung kiểm thử bảo mật đường dẫn bằng chứng không hợp lệ."
            }));

        var badResult = await ctrl.AnalyzeFullText(new FullTextComprehensionRequest
        {
            Title = "XSS Probe Controller",
            EvidenceUrl = "javascript:alert(1)",
            Content = "Nội dung kiểm thử bảo mật controller."
        });
        Assert.IsType<BadRequestObjectResult>(badResult);

        // Chuỗi EvidenceSource dài > 150 ký tự phải được cắt gọn vừa ScanJobLog.SourceName (120)
        var longSource = new string('A', 200);
        var ok = await svc.AnalyzeAndStoreFullTextAsync(new FullTextComprehensionRequest
        {
            Title = "Long Source Test",
            EvidenceSource = longSource,
            EvidenceUrl = "https://www.worldbank.org/",
            Content = "Dòng vốn FDI công nghệ cao tiếp tục tăng trưởng ổn định tại Đông Nam Á."
        });
        Assert.NotNull(ok.Dossier);
        var latestLog = await db.ScanJobLogs.OrderByDescending(x => x.Id).FirstAsync();
        Assert.True(latestLog.SourceName.Length <= 120);
    }

    [Fact]
    public async Task WorldBankScanner_ShouldDeduplicateMappedIso3AndRejectInvalidCodes()
    {
        await using var db = await CreateSeededContextAsync();
        var engine = new ForecastEngineService(db);
        var scanner = new WorldKnowledgeScannerService(db, new FailingHttpClientFactory(), engine);

        // ["VNM", "VN", "vnm"] đều ánh xạ về "VN" -> chỉ xử lý 1 quốc gia duy nhất, không trùng khóa
        var log = await scanner.SyncWorldBankAsync(new ScannerSyncRequest
        {
            Countries = new List<string> { "VNM", "VN", "vnm", "USA", "us" },
            RecomputeForecastAfterSync = false,
            Trigger = "DedupTest"
        });

        Assert.Contains("Đã quét 2 quốc gia", log.Message);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            scanner.SyncWorldBankAsync(new ScannerSyncRequest
            {
                Countries = new List<string> { "../etc/passwd", "12345" }
            }));
    }

    [Fact]
    public async Task DatabaseSeedState_ShouldSignalReadiness()
    {
        var state = new DatabaseSeedState();
        Assert.False(state.IsReady);
        state.MarkReady();
        Assert.True(state.IsReady);
        await state.WaitForReadyAsync();
    }

    [Fact]
    public async Task GlobalExpansion_ShouldSeedWorldAnd45PlusCountriesIncludingRussiaWith180PlusFlows()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        // Chạy lần 2 để kiểm tra idempotent không sinh trùng bản ghi
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var world = await db.GeoNodes.AsNoTracking().FirstOrDefaultAsync(x => x.Code == "WORLD");
        Assert.NotNull(world);
        Assert.Equal(-1, world!.Level);
        Assert.Equal("Toàn cầu", world.Name);

        var countries = await db.GeoNodes.AsNoTracking().Where(x => x.Level == 1).ToListAsync();
        Assert.True(countries.Count >= 45, $"Expected >= 45 countries, got {countries.Count}");
        Assert.Contains(countries, c => c.Code == "RU" && c.Name.Contains("Nga"));
        Assert.Contains(countries, c => c.Code == "SA");
        Assert.Contains(countries, c => c.Code == "TR");
        Assert.Contains(countries, c => c.Code == "TW");
        Assert.Contains(countries, c => c.Code == "ZA");

        var flows2026 = await db.SectorFlowEdges.AsNoTracking().CountAsync(x => x.Year == 2026);
        Assert.True(flows2026 >= 180, $"Expected >= 180 flows in 2026, got {flows2026}");
    }

    [Fact]
    public async Task RegionIndustriesEndpoint_ShouldReturnWorldAggregateAndAuthenticRussiaBreakdown()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);
        var flowSvc = new MacroFlowService(db);
        var lifecycleSvc = new IndustryLifecycleService(db, geoSvc);
        var ctrl = new GeoController(geoSvc, productSvc, flowSvc, lifecycleSvc, db);

        // 1. WORLD aggregate
        var worldRes = Assert.IsType<OkObjectResult>(await ctrl.GetRegionIndustries("WORLD", 2026));
        var worldDto = Assert.IsType<RegionIndustriesResponseDto>(worldRes.Value);
        Assert.Equal("WORLD", worldDto.Region.Code);
        Assert.Equal(8, worldDto.Sectors.Count);
        Assert.Equal(28, worldDto.SubIndustries.Count);
        Assert.True(worldDto.TotalGdpBillionUsd >= 100_000);
        Assert.Equal(28, worldDto.OutboundFlows.Count);

        // 2. Russia (RU) authentic 8 sectors + 28 sub-industries + 4 transitions + inbound/outbound flows
        var ruRes = Assert.IsType<OkObjectResult>(await ctrl.GetRegionIndustries("ru", 2026));
        var ruDto = Assert.IsType<RegionIndustriesResponseDto>(ruRes.Value);
        Assert.Equal("RU", ruDto.Region.Code);
        Assert.Equal(8, ruDto.Sectors.Count);
        Assert.Equal(28, ruDto.SubIndustries.Count);
        Assert.InRange(ruDto.Sectors.Sum(s => s.SharePct), 99.0, 101.0);
        Assert.InRange(ruDto.SubIndustries.Sum(s => s.SharePct), 98.5, 101.5);
        Assert.True(ruDto.Transitions.Count >= 4, $"Expected >= 4 RU transitions, got {ruDto.Transitions.Count}");
        Assert.All(ruDto.Transitions, t =>
        {
            Assert.Equal("RU", t.GeoCode);
            Assert.StartsWith("https://", t.EvidenceUrl);
        });
        Assert.Contains(ruDto.OutboundFlows, f => f.SourceGeoCode == "RU" && f.TargetGeoCode == "CN" && f.VolumeBillionUsd >= 120);
        Assert.Contains(ruDto.OutboundFlows, f => f.SourceGeoCode == "RU" && f.TargetGeoCode == "IN");
        Assert.Contains(ruDto.InboundFlows, f => f.SourceGeoCode == "CN" && f.TargetGeoCode == "RU" && f.VolumeBillionUsd >= 100);

        // Đảm bảo RU (#1 ENERGY) và US (#1 SERVICES) có cơ cấu ngành riêng biệt (không fallback chéo)
        var usRes = Assert.IsType<OkObjectResult>(await ctrl.GetRegionIndustries("US", 2026));
        var usDto = Assert.IsType<RegionIndustriesResponseDto>(usRes.Value);
        Assert.Equal("ENERGY", ruDto.Sectors.First().SectorCode);
        Assert.Equal("SERVICES", usDto.Sectors.First().SectorCode);
        Assert.NotEqual(ruDto.Sectors.First().SectorCode, usDto.Sectors.First().SectorCode);
    }

    [Fact]
    public void RealtimeController_ShouldReturn200SnapshotWithFxCryptoAndNews()
    {
        var state = new RealtimeFeedState();
        var service = new RealtimeMacroFeedService(
            new FailingHttpClientFactory(),
            new DummyHubContext(),
            state,
            NullLogger<RealtimeMacroFeedService>.Instance);

        var ctrl = new RealtimeController(state, service);
        var res = Assert.IsType<OkObjectResult>(ctrl.GetSnapshot());
        var snap = Assert.IsType<RealtimeSnapshotDto>(res.Value);

        Assert.Equal(12, snap.FxRates.Count);
        Assert.Contains(snap.FxRates, x => x.Currency == "EUR" && x.RatePerUsd > 0);
        Assert.Contains(snap.FxRates, x => x.Currency == "JPY" && x.RatePerUsd > 0);
        Assert.Equal(3, snap.CryptoWatch.Count);
        Assert.NotEmpty(snap.News);
    }

    [Fact]
    public void IsSafeHttpsUrl_ShouldAcceptHttpsAndRejectHttpAndJavascript()
    {
        Assert.True(RealtimeMacroFeedService.IsSafeHttpsUrl("https://www.bbc.com/news/business-123"));
        Assert.True(RealtimeMacroFeedService.IsSafeHttpsUrl("  https://api.worldbank.org/v2  "));
        Assert.False(RealtimeMacroFeedService.IsSafeHttpsUrl("http://www.bbc.com/news/business-123"));
        Assert.False(RealtimeMacroFeedService.IsSafeHttpsUrl("javascript:alert(1)"));
        Assert.False(RealtimeMacroFeedService.IsSafeHttpsUrl("data:text/html,<script>alert(1)</script>"));
        Assert.False(RealtimeMacroFeedService.IsSafeHttpsUrl(""));
        Assert.False(RealtimeMacroFeedService.IsSafeHttpsUrl(null));
    }

    [Fact]
    public async Task RealtimeFeed_ShouldRejectDtdXxeXmlAndOversizedPayloadsSafely()
    {
        const string xxeXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE rss [<!ENTITY lol "lol"><!ENTITY lol2 "&lol;&lol;&lol;">]>
            <rss version="2.0"><channel><item><title>&lol2;</title><link>https://evil.test</link></item></channel></rss>
            """;

        // 1. Parse trực tiếp phải chặn DTD/XXE bằng XmlException
        Assert.Throws<XmlException>(() => RealtimeMacroFeedService.ParseRssItemsSafely(xxeXml));

        // 2. RSS hợp lệ nhưng chứa link http:// / javascript: phải bị fallback sang https://
        const string mixedLinkRss = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0">
              <channel>
                <item>
                  <title>Global Trade Rebounds</title>
                  <link>http://insecure.bbc.co.uk/news</link>
                  <pubDate>Mon, 07 Dec 2026 04:00:00 GMT</pubDate>
                  <description>Trade volume grows.</description>
                </item>
                <item>
                  <title>AI Capex Surges</title>
                  <link>https://www.bbc.com/news/business-ai</link>
                  <pubDate>Mon, 07 Dec 2026 04:05:00 GMT</pubDate>
                  <description>Semiconductor demand rises.</description>
                </item>
              </channel>
            </rss>
            """;
        var parsed = RealtimeMacroFeedService.ParseRssItemsSafely(mixedLinkRss);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("https://www.bbc.com/news/business", parsed[0].Link);
        Assert.Equal("https://www.bbc.com/news/business-ai", parsed[1].Link);

        // 3. ReadBoundedUtf8Async phải chặn payload vượt ngưỡng byte
        using var oversizedResp = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(new string('A', 2048)))
        };
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => RealtimeMacroFeedService.ReadBoundedUtf8Async(oversizedResp, maxBytes: 1024));

        // 4. RefreshNowAsync gặp DTD/XXE từ RSS upstream phải fallback an toàn, không crash
        var handler = new StubHttpMessageHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("frankfurter"))
            {
                return JsonResponse("{\"date\":\"2026-12-07\",\"rates\":{\"EUR\":0.91,\"JPY\":150.2}}");
            }
            if (url.Contains("coingecko"))
            {
                return JsonResponse("{\"bitcoin\":{\"usd\":92000,\"usd_24h_change\":1.5}}");
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(xxeXml, Encoding.UTF8, "application/xml")
            };
        });

        var state = new RealtimeFeedState();
        using var service = new RealtimeMacroFeedService(
            new DelegateHttpClientFactory(handler),
            new DummyHubContext(),
            state,
            NullLogger<RealtimeMacroFeedService>.Instance);

        var snap = await service.RefreshNowAsync();
        Assert.True(snap.FxLive);
        Assert.True(snap.CryptoLive);
        Assert.False(snap.NewsLive);
        Assert.NotEmpty(snap.News);
    }

    [Fact]
    public async Task RealtimeRefresh_ShouldEnforce15sCooldownAndDecoupleBroadcastFromCallerAbort()
    {
        var upstreamStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowUpstreamFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int upstreamCalls = 0;

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            Interlocked.Increment(ref upstreamCalls);
            upstreamStarted.TrySetResult();
            await allowUpstreamFinish.Task.WaitAsync(ct);

            var url = req.RequestUri!.ToString();
            if (url.Contains("frankfurter"))
            {
                return JsonResponse("{\"date\":\"2026-12-07\",\"rates\":{\"EUR\":0.93}}");
            }
            if (url.Contains("coingecko"))
            {
                return JsonResponse("{\"bitcoin\":{\"usd\":93000,\"usd_24h_change\":2.2}}");
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<rss version=\"2.0\"><channel><item><title>Live Macro</title><link>https://www.bbc.com/news/business-1</link></item></channel></rss>", Encoding.UTF8, "application/xml")
            };
        });

        var hub = new RecordingHubContext();
        var state = new RealtimeFeedState();
        using var service = new RealtimeMacroFeedService(
            new DelegateHttpClientFactory(handler),
            hub,
            state,
            NullLogger<RealtimeMacroFeedService>.Instance);
        var ctrl = new RealtimeController(state, service);

        // Caller #1 kích hoạt refresh rồi hủy HttpContext.RequestAborted giữa chừng
        using var callerCts = new CancellationTokenSource();
        var req1Task = ctrl.RefreshNow(callerCts.Token);
        await upstreamStarted.Task;
        callerCts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => req1Task);

        // Cho phép upstream hoàn tất -> shared broadcast vẫn chạy xong dù caller #1 đã ngắt kết nối
        allowUpstreamFinish.TrySetResult();
        for (int i = 0; i < 40 && hub.BroadcastTokens.IsEmpty; i++)
        {
            await Task.Delay(25);
        }

        Assert.Single(hub.BroadcastTokens);
        Assert.Equal(CancellationToken.None, hub.BroadcastTokens.First());
        Assert.Equal(3, Volatile.Read(ref upstreamCalls)); // 3 feed calls (FX, Crypto, News)

        // Caller #2 gọi ngay trong cửa sổ cooldown 15s -> trả về snapshot hiện tại với throttled: true, không gọi upstream thêm
        var res2 = Assert.IsType<OkObjectResult>(await ctrl.RefreshNow(CancellationToken.None));
        var snap2 = Assert.IsType<RealtimeSnapshotDto>(res2.Value);
        Assert.True(snap2.Throttled);
        Assert.True(snap2.FxLive);
        Assert.Equal(3, Volatile.Read(ref upstreamCalls));
    }

    [Fact]
    public async Task GlobalCountriesExpansionSeeder_ShouldUpgradePreExistingFlat3Point5SharePctRows()
    {
        await using var db = await CreateSeededContextAsync();

        // Giả lập bảng SubIndustryMetrics trên Neon Postgres cũ trước v3: toàn bộ 336 dòng (VN, US, CN, DE, JP, SG x 28 ngành x 2026/2036) bị kẹt ở DEFAULT 3.5
        var targetGeos = new[] { "VN", "US", "CN", "DE", "JP", "SG" };
        var preExistingRows = await db.SubIndustryMetrics
            .Where(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036))
            .ToListAsync();

        Assert.Equal(336, preExistingRows.Count);
        foreach (var row in preExistingRows)
        {
            row.SharePct = 3.5;
        }
        await db.SaveChangesAsync();

        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var upgradedRows = await db.SubIndustryMetrics.AsNoTracking()
            .Where(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036))
            .ToListAsync();

        Assert.Equal(336, upgradedRows.Count);
        foreach (var geo in targetGeos)
        {
            var geo2026 = upgradedRows.Where(x => x.GeoCode == geo && x.Year == 2026).ToList();
            Assert.Equal(28, geo2026.Count);
            Assert.Contains(geo2026, x => Math.Abs(x.SharePct - 3.5) > 0.2);
            Assert.InRange(geo2026.Sum(x => x.SharePct), 99.0, 101.0);
        }

        // Chạy lại lần 2 phải idempotent
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        Assert.Equal(336, await db.SubIndustryMetrics.AsNoTracking()
            .CountAsync(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036)));
    }

    [Fact]
    public void CorsOriginPolicy_ShouldAllowConfiguredOriginsAndRejectUnknownOrigins()
    {
        Assert.True(Program.IsAllowedCorsOrigin("https://macroflowatlas.onrender.com"));
        Assert.True(Program.IsAllowedCorsOrigin("https://minisso.onrender.com"));
        Assert.True(Program.IsAllowedCorsOrigin("https://vinacore-portal.pages.dev"));
        Assert.True(Program.IsAllowedCorsOrigin("http://localhost:5173"));
        Assert.True(Program.IsAllowedCorsOrigin("http://127.0.0.1:8170"));
        Assert.True(Program.IsAllowedCorsOrigin("https://custom.example.com", "https://custom.example.com"));

        Assert.False(Program.IsAllowedCorsOrigin("https://evil.pages.dev"));
        Assert.False(Program.IsAllowedCorsOrigin("https://preview-abc.pages.dev"));
        Assert.False(Program.IsAllowedCorsOrigin("http://macroflowatlas.onrender.com"));
        Assert.False(Program.IsAllowedCorsOrigin("https://evil-attacker.com"));
        Assert.False(Program.IsAllowedCorsOrigin(null));
    }

    [Fact]
    public async Task RegionLifecycleEndpoint_ShouldReturn4StagesSankeyAndConversionRateForAllCountries()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);
        var flowSvc = new MacroFlowService(db);
        var lifecycleSvc = new IndustryLifecycleService(db, geoSvc);
        var ctrl = new GeoController(geoSvc, productSvc, flowSvc, lifecycleSvc, db);

        foreach (var code in new[] { "RU", "VN", "US", "WORLD" })
        {
            var res = Assert.IsType<OkObjectResult>(await ctrl.GetRegionLifecycle(code, 2026));
            var dto = Assert.IsType<CountryLifecycleResponseDto>(res.Value);
            Assert.Equal(code, dto.GeoCode);
            Assert.True(dto.ConversionSummary.OverallConversionRatePct > 0);
            Assert.True(dto.ConversionSummary.CapitalShiftedUsdBn > 0);
            Assert.NotEmpty(dto.Matured);
            Assert.NotEmpty(dto.Rising);
            Assert.NotEmpty(dto.Emerging);
            Assert.NotEmpty(dto.Declining);
            Assert.NotEmpty(dto.SankeyLinks);

            Assert.All(dto.Rising, r => Assert.StartsWith("https://", r.EvidenceUrl));
            Assert.All(dto.Emerging, e => Assert.StartsWith("https://", e.EvidenceUrl));
        }

        // Kiểm tra VN cấp phường kế thừa + tùy biến địa phương
        var wardRes = Assert.IsType<OkObjectResult>(await ctrl.GetRegionLifecycle("VN-HN-CG-DV", 2026));
        var wardDto = Assert.IsType<CountryLifecycleResponseDto>(wardRes.Value);
        Assert.Equal("VN-HN-CG-DV", wardDto.GeoCode);
        Assert.NotEmpty(wardDto.Rising);

        // Kiểm tra ma trận summary 46+ quốc gia
        var sumRes = Assert.IsType<OkObjectResult>(await ctrl.GetAllRegionLifecycleSummaries(2026));
        var sumList = Assert.IsType<List<CountryLifecycleSummaryDto>>(sumRes.Value);
        Assert.True(sumList.Count >= 47, $"Expected >= 47 summaries (WORLD + 46 countries), got {sumList.Count}");
        Assert.Contains(sumList, x => x.GeoCode == "RU" && x.ConversionRatePct > 0);
        Assert.Contains(sumList, x => x.GeoCode == "VN" && x.ConversionRatePct > 0);
    }

    [Fact]
    public async Task MapConfigEndpoint_ShouldNeverExposeRawKeyAndIncludeProxyPrefix()
    {
        await using var db = await CreateSeededContextAsync();
        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);
        var flowSvc = new MacroFlowService(db);
        var lifecycleSvc = new IndustryLifecycleService(db, geoSvc);
        var ctrl = new GeoController(geoSvc, productSvc, flowSvc, lifecycleSvc, db);

        var cacheAttr = typeof(GeoController)
            .GetMethod(nameof(GeoController.GetMapConfig))?
            .GetCustomAttributes(typeof(ResponseCacheAttribute), false)
            .OfType<ResponseCacheAttribute>()
            .FirstOrDefault();
        Assert.NotNull(cacheAttr);
        Assert.True(cacheAttr!.NoStore);
        Assert.Equal(ResponseCacheLocation.None, cacheAttr.Location);

        var prev = Environment.GetEnvironmentVariable("MAPTILER_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", null);
            var noKeyRes = Assert.IsType<OkObjectResult>(ctrl.GetMapConfig());
            var noKeyDto = Assert.IsType<MapConfigDto>(noKeyRes.Value);
            Assert.False(noKeyDto.HasMapTiler);
            Assert.Equal("esri-dark", noKeyDto.DefaultStyle);
            Assert.Equal("/api/v1/map/tiles", noKeyDto.TileProxyPrefix);

            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", "dummy-test-key");
            var withKeyRes = Assert.IsType<OkObjectResult>(ctrl.GetMapConfig());
            var withKeyDto = Assert.IsType<MapConfigDto>(withKeyRes.Value);
            Assert.True(withKeyDto.HasMapTiler);
            Assert.Equal("maptiler-dataviz-dark", withKeyDto.DefaultStyle);
            Assert.Equal("/api/v1/map/tiles", withKeyDto.TileProxyPrefix);

            var serialized = JsonSerializer.Serialize(withKeyDto, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.DoesNotContain("mapTilerKey", serialized, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("dummy-test-key", serialized, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", prev);
        }
    }

    [Fact]
    public async Task MapTileProxyEndpoint_ShouldValidateStyleAndCoordsAndProxyTileBytes()
    {
        await using var db = await CreateSeededContextAsync();
        var geoSvc = new GeoHierarchyService(db);
        var productSvc = new ProductCatalogService(db);
        var flowSvc = new MacroFlowService(db);
        var lifecycleSvc = new IndustryLifecycleService(db, geoSvc);

        Uri? capturedUri = null;
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var handler = new StubHttpMessageHandler(req =>
        {
            capturedUri = req.RequestUri;
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(pngBytes)
            };
            resp.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return resp;
        });

        var ctrl = new GeoController(geoSvc, productSvc, flowSvc, lifecycleSvc, db, new DelegateHttpClientFactory(handler))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var prev = Environment.GetEnvironmentVariable("MAPTILER_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", "secret-maptiler-xyz");

            // Invalid style / zoom / coordinates must return 400
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("evil-style", 2, 1, 1));
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("dataviz-dark", -1, 0, 0));
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("dataviz-dark", 19, 0, 0));
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("dataviz-dark", 2, -1, 0));
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("dataviz-dark", 2, 4, 1));
            Assert.IsType<BadRequestObjectResult>(await ctrl.GetMapTile("dataviz-dark", 2, 1, 4));
            Assert.Null(capturedUri);

            // Missing server key must return 404
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", null);
            Assert.IsType<NotFoundObjectResult>(await ctrl.GetMapTile("dataviz-dark", 2, 1, 1));

            // Valid tile request proxies PNG bytes and sets Cache-Control
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", "secret-maptiler-xyz");
            var okRes = Assert.IsType<FileContentResult>(await ctrl.GetMapTile("dataviz-dark", 2, 1, 3));
            Assert.Equal("image/png", okRes.ContentType);
            Assert.Equal(pngBytes, okRes.FileContents);
            Assert.Equal("public, max-age=86400", ctrl.Response.Headers["Cache-Control"].ToString());
            Assert.NotNull(capturedUri);
            Assert.Equal("https://api.maptiler.com/maps/dataviz-dark/256/2/1/3@2x.png?key=secret-maptiler-xyz", capturedUri!.ToString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("MAPTILER_API_KEY", prev);
        }
    }

    [Fact]
    public async Task HealthEndpoint_ShouldExposeSeedReadyFromDatabaseSeedState()
    {
        await using var db = await CreateSeededContextAsync();
        var seedState = new DatabaseSeedState();
        var ctrl = new HealthController(db, NullLogger<HealthController>.Instance, seedState);

        var initRes = Assert.IsType<OkObjectResult>(await ctrl.GetHealth(CancellationToken.None));
        var initJson = JsonSerializer.Serialize(initRes.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using (var doc = JsonDocument.Parse(initJson))
        {
            Assert.False(doc.RootElement.GetProperty("seedReady").GetBoolean());
            Assert.Equal("initializing", doc.RootElement.GetProperty("status").GetString());
        }

        seedState.MarkReady();
        var readyRes = Assert.IsType<OkObjectResult>(await ctrl.GetHealth(CancellationToken.None));
        var readyJson = JsonSerializer.Serialize(readyRes.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using (var doc = JsonDocument.Parse(readyJson))
        {
            Assert.True(doc.RootElement.GetProperty("seedReady").GetBoolean());
            Assert.Equal("healthy", doc.RootElement.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task UsOutboundFdiAndInfrastructure_AreSeededAcrossKeySectorsAndGlobalDestinations()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        // Xác minh idempotent khi gọi lại lần 2
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var usOutbound2026 = await db.SectorFlowEdges.AsNoTracking()
            .Where(x => x.Year == 2026 && x.SourceGeoCode == "US")
            .ToListAsync();

        var economyOutbound = usOutbound2026.Where(x => x.SectorCode == "ECONOMY").ToList();
        var constructionOutbound = usOutbound2026.Where(x => x.SectorCode == "CONSTRUCTION").ToList();
        var distinctTargets = usOutbound2026.Select(x => x.TargetGeoCode).Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.True(economyOutbound.Count >= 8, $"Expected >= 8 US ECONOMY outbound flows, got {economyOutbound.Count}");
        Assert.True(constructionOutbound.Count >= 6, $"Expected >= 6 US CONSTRUCTION outbound flows, got {constructionOutbound.Count}");
        Assert.True(distinctTargets.Count >= 15, $"Expected >= 15 US outbound destinations, got {distinctTargets.Count}");

        foreach (var required in new[] { "NL", "GB", "SG", "DE", "JP", "IN", "MX", "CA", "AU", "TW", "VN" })
        {
            Assert.Contains(required, distinctTargets);
        }
    }

    [Fact]
    public async Task VietnamProvincialFdiFanOut_DistributesAcrossTenPlusProvinces()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db);
        var ctrl = new FlowsController(flowSvc, prodSvc);

        var actionResult = await ctrl.GetFlows(year: 2026, sector: "ALL", level: 2, parentCode: "VN");
        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var flows = Assert.IsType<List<EnrichedFlowEdgeDto>>(ok.Value);

        var foreignToProvince = flows
            .Where(f => !f.SourceGeoCode.StartsWith("VN", StringComparison.OrdinalIgnoreCase) &&
                        f.TargetGeoCode.StartsWith("VN-", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var distinctProvinces = foreignToProvince
            .Select(f => f.TargetGeoCode.ToUpperInvariant())
            .Distinct()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Kiểm tra cả luồng nội địa kết nối các tỉnh còn lại (VD: VN-CT / VN-KH) và FDI ngoại đổ trực tiếp vào >= 10 tỉnh/TP
        Assert.True(distinctProvinces.Count >= 10, $"Expected foreign FDI into >= 10 VN provinces, got {distinctProvinces.Count}");

        var allTargetedProvinces = flows
            .Where(f => f.TargetGeoCode.StartsWith("VN-", StringComparison.OrdinalIgnoreCase))
            .Select(f => f.TargetGeoCode.ToUpperInvariant())
            .Distinct()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var prov in new[] { "VN-HN", "VN-BN", "VN-TN", "VN-BG", "VN-HP", "VN-QN", "VN-DN", "VN-BD", "VN-DNA", "VN-HCM", "VN-VT", "VN-LA", "VN-CT" })
        {
            Assert.Contains(prov, allTargetedProvinces);
        }

        // Không còn cạnh trùng lặp về tâm VN khi nhà đầu tư đã có luồng trực tiếp xuống tỉnh
        Assert.DoesNotContain(flows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN");
        Assert.DoesNotContain(flows, f => f.SourceGeoCode == "KR" && f.TargetGeoCode == "VN");
    }

    [Fact]
    public async Task FlowTypeFilter_SeparatesFdiInfrastructureTechAndTrade()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db);
        var ctrl = new FlowsController(flowSvc, prodSvc);

        var fdiRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "FDI_CAPITAL"));
        var fdiFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(fdiRes.Value);
        Assert.NotEmpty(fdiFlows);
        Assert.All(fdiFlows, f => Assert.Equal("FDI_CAPITAL", f.FlowType));
        Assert.Contains(fdiFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "SG");

        var infraRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "INFRASTRUCTURE"));
        var infraFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(infraRes.Value);
        Assert.NotEmpty(infraFlows);
        Assert.All(infraFlows, f => Assert.Equal("INFRASTRUCTURE", f.FlowType));
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "CN" && f.TargetGeoCode == "ID");
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "MX");
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "JP" && f.TargetGeoCode == "ID");
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "SG" && f.TargetGeoCode == "VN-BD");

        var techRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "TECH_AI"));
        var techFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(techRes.Value);
        Assert.NotEmpty(techFlows);
        Assert.All(techFlows, f => Assert.Equal("TECH_AI", f.FlowType));
        Assert.Contains(techFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "TW");
        Assert.Contains(techFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN-HCM");
        Assert.Contains(techFlows, f => f.SourceGeoCode == "KR" && f.TargetGeoCode == "VN-BN");

        var tradeRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "TRADE_GOODS"));
        var tradeFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(tradeRes.Value);
        Assert.NotEmpty(tradeFlows);
        Assert.All(tradeFlows, f => Assert.Equal("TRADE_GOODS", f.FlowType));

        // Kiểm tra trim khoảng trắng quanh ALL và trả 400 với flowType không hợp lệ
        var paddedAllRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "  ALL  "));
        var paddedAllFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(paddedAllRes.Value);
        Assert.NotEmpty(paddedAllFlows);

        Assert.IsType<BadRequestObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "INVALID_TYPE"));
    }

    [Fact]
    public async Task GeoController_VietnamRegionIndustries_IncludesAllProvincialFdiAndSeederIsStrictlyIdempotent()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var nodesBefore = await db.GeoNodes.CountAsync();
        var edgesBefore = await db.SectorFlowEdges.CountAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        Assert.Equal(nodesBefore, await db.GeoNodes.CountAsync());
        Assert.Equal(edgesBefore, await db.SectorFlowEdges.CountAsync());

        // Kiểm tra đủ 6 tỉnh công nghiệp mới được bổ sung ở cấp 2 dưới VN
        var vnProvinces = await db.GeoNodes.AsNoTracking()
            .Where(n => n.ParentCode == "VN" && n.Level == 2)
            .Select(n => n.Code)
            .ToListAsync();
        foreach (var p in new[] { "VN-TN", "VN-BG", "VN-QN", "VN-DNA", "VN-VT", "VN-LA" })
        {
            Assert.Contains(p, vnProvinces);
        }

        var geoSvc = new GeoHierarchyService(db);
        var prodSvc = new ProductCatalogService(db);
        var flowSvc = new MacroFlowService(db);
        var lifeSvc = new IndustryLifecycleService(db, geoSvc);
        var geoCtrl = new GeoController(geoSvc, prodSvc, flowSvc, lifeSvc, db);

        var indRes = Assert.IsType<OkObjectResult>(await geoCtrl.GetRegionIndustries("VN", 2026));
        var indDto = Assert.IsType<RegionIndustriesResponseDto>(indRes.Value);
        var inboundTargets = indDto.InboundFlows
            .Select(f => f.TargetGeoCode.ToUpperInvariant())
            .Distinct()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.True(inboundTargets.Count >= 10, $"Expected VN InboundFlows to span >= 10 distinct provinces, got {inboundTargets.Count}");
        Assert.DoesNotContain(indDto.InboundFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN");
        Assert.Contains(indDto.InboundFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN-HCM");
        Assert.Contains(indDto.InboundFlows, f => f.SourceGeoCode == "KR" && f.TargetGeoCode == "VN-BN");
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class RecordingHubContext : IHubContext<MacroLiveHub>
    {
        public System.Collections.Concurrent.ConcurrentQueue<CancellationToken> BroadcastTokens { get; } = new();
        public IHubClients Clients => new RecordingHubClients(BroadcastTokens);
        public IGroupManager Groups => throw new NotImplementedException();

        private sealed class RecordingHubClients(System.Collections.Concurrent.ConcurrentQueue<CancellationToken> tokens) : IHubClients
        {
            public IClientProxy All => new RecordingClientProxy(tokens);
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => All;
            public IClientProxy Client(string connectionId) => All;
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => All;
            public IClientProxy Group(string groupName) => All;
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => All;
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => All;
            public IClientProxy User(string userId) => All;
            public IClientProxy Users(IReadOnlyList<string> userIds) => All;
        }

        private sealed class RecordingClientProxy(System.Collections.Concurrent.ConcurrentQueue<CancellationToken> tokens) : IClientProxy
        {
            public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
            {
                tokens.Enqueue(cancellationToken);
                return Task.CompletedTask;
            }
        }
    }

    private sealed class DelegateHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _fn;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> syncFn)
        {
            _fn = (req, _) => Task.FromResult(syncFn(req));
        }

        public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> asyncFn)
        {
            _fn = asyncFn;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _fn(request, cancellationToken);
    }

    private sealed class DummyHubContext : IHubContext<MacroLiveHub>
    {
        public IHubClients Clients => new DummyHubClients();
        public IGroupManager Groups => throw new NotImplementedException();

        private sealed class DummyHubClients : IHubClients
        {
            public IClientProxy All => new DummyClientProxy();
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => new DummyClientProxy();
            public IClientProxy Client(string connectionId) => new DummyClientProxy();
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => new DummyClientProxy();
            public IClientProxy Group(string groupName) => new DummyClientProxy();
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new DummyClientProxy();
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => new DummyClientProxy();
            public IClientProxy User(string userId) => new DummyClientProxy();
            public IClientProxy Users(IReadOnlyList<string> userIds) => new DummyClientProxy();
        }

        private sealed class DummyClientProxy : IClientProxy
        {
            public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
                => Task.CompletedTask;
        }
    }

    private sealed class DummyHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    private sealed class FailingHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new AlwaysFailHandler());

        private sealed class AlwaysFailHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => throw new HttpRequestException("Simulated offline test");
        }
    }
}
