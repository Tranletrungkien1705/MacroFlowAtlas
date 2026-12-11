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
    public async Task ServiceImpactAnalyzer_ShouldScoreAllEightNonServiceDrivers()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);
        var analyzer = new ServiceImpactAnalyzer(db, flowSvc);

        var report = await analyzer.AnalyzeAsync("VN-HN-CG-DV", 2026);

        Assert.Equal("VN-HN-CG-DV", report.GeoCode);
        Assert.InRange(report.ServiceHealthScore, 10, 100);
        Assert.Equal(8, report.CrossSectorElasticity.Count);
        Assert.Contains(report.CrossSectorElasticity, x => x.SectorCode == "TRANSPORT");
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
        Assert.Equal(90, persisted); // 9 sectors * 10 years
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
    public async Task KnowledgePackLoader_ShouldIngestAllTenHarvestedJsonPacks()
    {
        await using var db = await CreateSeededContextAsync();
        var kbDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "KnowledgeBase"));
        if (!Directory.Exists(kbDir)) return;

        var (inserted, _, files) = await KnowledgePackLoader.LoadPacksAsync(db, kbDir);
        Assert.Equal(10, files);
        Assert.True(inserted >= 70);

        var totalDossiers = await db.EconomicKnowledgeDocs.CountAsync();
        var totalTransitions = await db.IndustryTransitions.CountAsync();
        Assert.True(totalDossiers >= 75);
        Assert.True(totalTransitions >= 65);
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
        Assert.Equal(9, worldDto.Sectors.Count);
        Assert.Equal(45, worldDto.SubIndustries.Count);
        Assert.True(worldDto.TotalGdpBillionUsd >= 100_000);
        Assert.Equal(28, worldDto.OutboundFlows.Count);

        // 2. Russia (RU) authentic 9 sectors + 45 sub-industries + 4 transitions + inbound/outbound flows
        var ruRes = Assert.IsType<OkObjectResult>(await ctrl.GetRegionIndustries("ru", 2026));
        var ruDto = Assert.IsType<RegionIndustriesResponseDto>(ruRes.Value);
        Assert.Equal("RU", ruDto.Region.Code);
        Assert.Equal(9, ruDto.Sectors.Count);
        Assert.Equal(45, ruDto.SubIndustries.Count);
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
        Assert.Equal("https://www.worldbank.org/en/publication/global-economic-prospects", parsed[0].Link);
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
        Assert.Equal(4, Volatile.Read(ref upstreamCalls)); // 4 feed calls (FX, Crypto, VnExpress RSS, BBC Business RSS)

        // Caller #2 gọi ngay trong cửa sổ cooldown 15s -> trả về snapshot hiện tại với throttled: true, không gọi upstream thêm
        var res2 = Assert.IsType<OkObjectResult>(await ctrl.RefreshNow(CancellationToken.None));
        var snap2 = Assert.IsType<RealtimeSnapshotDto>(res2.Value);
        Assert.True(snap2.Throttled);
        Assert.True(snap2.FxLive);
        Assert.Equal(4, Volatile.Read(ref upstreamCalls));
    }

    [Fact]
    public async Task GlobalCountriesExpansionSeeder_ShouldUpgradePreExistingFlat3Point5SharePctRows()
    {
        await using var db = await CreateSeededContextAsync();

        // Giả lập bảng SubIndustryMetrics trên Neon Postgres cũ trước v3: toàn bộ 540 dòng (VN, US, CN, DE, JP, SG x 45 ngành x 2026/2036) bị kẹt ở DEFAULT 3.5
        var targetGeos = new[] { "VN", "US", "CN", "DE", "JP", "SG" };
        var preExistingRows = await db.SubIndustryMetrics
            .Where(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036))
            .ToListAsync();

        Assert.Equal(540, preExistingRows.Count);
        foreach (var row in preExistingRows)
        {
            row.SharePct = 3.5;
        }
        await db.SaveChangesAsync();

        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var upgradedRows = await db.SubIndustryMetrics.AsNoTracking()
            .Where(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036))
            .ToListAsync();

        Assert.Equal(540, upgradedRows.Count);
        foreach (var geo in targetGeos)
        {
            var geo2026 = upgradedRows.Where(x => x.GeoCode == geo && x.Year == 2026).ToList();
            Assert.Equal(45, geo2026.Count);
            Assert.Contains(geo2026, x => Math.Abs(x.SharePct - 3.5) > 0.2);
            Assert.InRange(geo2026.Sum(x => x.SharePct), 99.0, 101.0);
        }

        // Chạy lại lần 2 phải idempotent
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        Assert.Equal(540, await db.SubIndustryMetrics.AsNoTracking()
            .CountAsync(x => targetGeos.Contains(x.GeoCode) && (x.Year == 2026 || x.Year == 2036)));
    }

    [Fact]
    public void CorsOriginPolicy_ShouldAllowConfiguredOriginsAndRejectUnknownOrigins()
    {
        Assert.True(Program.IsAllowedCorsOrigin("https://macroflowatlas.onrender.com"));
        Assert.True(Program.IsAllowedCorsOrigin("https://minisso-pw2f.onrender.com"));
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

    [Fact]
    public void AdminAtlas_LoadsAll63VietnamProvinces696Districts10051Wards_AndAll46Countries()
    {
        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var summary = atlas.GetSummary();

        Assert.Equal(46, summary.CountriesCount);
        Assert.Equal(63, summary.VietnamProvinces);
        Assert.Equal(696, summary.VietnamDistricts);
        Assert.Equal(10051, summary.VietnamWards);
        Assert.True(summary.GlobalProvinces >= 160, $"Expected >= 160 global provinces, got {summary.GlobalProvinces}");
        Assert.True(summary.GlobalDistricts >= 320, $"Expected >= 320 global districts, got {summary.GlobalDistricts}");
        Assert.True(summary.GlobalWards >= 700, $"Expected >= 700 global wards, got {summary.GlobalWards}");
        Assert.True(summary.TotalBundledUnits >= 11700, $"Expected >= 11700 total bundled units, got {summary.TotalBundledUnits}");
        Assert.True(summary.SupportsGlobalLiveOsm);

        // Kiểm tra đủ 46 quốc gia trong Atlas
        var all46 = new[]
        {
            "VN", "US", "CN", "RU", "JP", "KR", "TW", "DE", "GB", "FR", "NL", "IT", "ES", "CH", "SE", "NO",
            "PL", "UA", "CA", "MX", "BR", "AR", "CL", "CO", "SG", "TH", "ID", "MY", "PH", "IN", "AU", "NZ",
            "SA", "AE", "QA", "IL", "TR", "PK", "BD", "KZ", "EG", "ZA", "NG", "KE", "MA", "ET"
        };
        foreach (var cc in all46)
        {
            var provs = atlas.GetProvinces(cc);
            Assert.True(provs.Count >= 3, $"Expected >= 3 provinces for {cc}, got {provs.Count}");
        }
    }

    [Fact]
    public void AdminAtlas_SearchFindsVietnamWardsWithoutDiacritics_AndGlobalCountryWards()
    {
        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());

        var vnWardHits = atlas.SearchLocal("yen trung", "VN", 15);
        Assert.Contains(vnWardHits, h => h.Code == "VN-BN-D258-W9205" && h.Name.Contains("Yên Trung"));

        var hcmHits = atlas.SearchLocal("long thanh my", "VN", 15);
        Assert.Contains(hcmHits, h => h.Code == "VN-HCM-D769-W26833");

        var twHits = atlas.SearchLocal("tan truc", "TW", 10);
        Assert.Contains(twHits, h => h.Code == "TW-HSQ-BAO-HSP");

        var mxHits = atlas.SearchLocal("hofusan", "MX", 10);
        Assert.Contains(mxHits, h => h.Code == "MX-NLE-APO-HOF");

        var ruHits = atlas.SearchLocal("skolkovo", "RU", 10);
        Assert.Contains(ruHits, h => h.Code == "RU-MOS-SKL-INO");
    }

    [Fact]
    public async Task EnrichedFlows_IncludeExactNamedWardDestinationMoneyChannelAndOrgShift()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);

        var edges = await flowSvc.GetFlowsAsync(2026, "ALL");
        Assert.True(edges.Count >= 200);

        var enriched = await prodSvc.EnrichFlowEdgesAsync(edges);
        Assert.Equal(edges.Count, enriched.Count);

        Assert.All(enriched, f =>
        {
            Assert.False(string.IsNullOrWhiteSpace(f.SourceAdminPath));
            Assert.False(string.IsNullOrWhiteSpace(f.TargetAdminPath));
            Assert.False(string.IsNullOrWhiteSpace(f.TargetProvinceName));
            Assert.False(string.IsNullOrWhiteSpace(f.TargetDistrictName));
            Assert.False(string.IsNullOrWhiteSpace(f.TargetWardName));
            Assert.False(string.IsNullOrWhiteSpace(f.TargetWardCode));
            Assert.False(string.IsNullOrWhiteSpace(f.MoneyFlowChannel));
            Assert.False(string.IsNullOrWhiteSpace(f.OrgRestructuringShift));
        });

        var usToBn = enriched.FirstOrDefault(f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN-BN");
        Assert.NotNull(usToBn);
        Assert.Equal("VN-BN-D258-W9205", usToBn!.TargetWardCode);
        Assert.Contains("Yên Trung", usToBn.TargetWardName);

        var krToTn = enriched.FirstOrDefault(f => f.SourceGeoCode == "KR" && f.TargetGeoCode == "VN-TN");
        Assert.NotNull(krToTn);
        Assert.Equal("VN-TN-D172-W5878", krToTn!.TargetWardCode);

        var cnToMx = enriched.FirstOrDefault(f => f.SourceGeoCode == "CN" && f.TargetGeoCode == "MX");
        Assert.NotNull(cnToMx);
        Assert.Equal("MX-NLE-APO-HOF", cnToMx!.TargetWardCode);
    }

    [Fact]
    public async Task YearlyStructuralShift_Returns11Years2026To2036_SummingTo100Pct_ForCountriesProvincesAndWards()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var shiftSvc = new YearlyStructuralShiftService(db, atlas);

        var targets = new[]
        {
            "WORLD", "VN", "US", "CN", "RU",
            "VN-BN", "VN-BN-D258-W9205", // Xã Yên Trung (Bắc Ninh)
            "US-CA-SC-SJC",             // North San Jose / Santa Clara
            "MX-NLE-APO-HOF",           // KCN Hofusan Monterrey
            "JP-43-KIK-JASM"            // Kumamoto TSMC JASM
        };

        foreach (var code in targets)
        {
            var resp = await shiftSvc.ComputeYearlyShiftAsync(code, 2026, 2036, "baseline");
            Assert.NotNull(resp);
            Assert.Equal(11, resp!.Years.Count);
            Assert.Equal(2026, resp.Years.First().Year);
            Assert.Equal(2036, resp.Years.Last().Year);

            foreach (var yr in resp.Years)
            {
                Assert.Equal(9, yr.SectorShares.Count);
                double sum = yr.SectorShares.Sum(s => s.SharePct);
                Assert.InRange(sum, 99.9, 100.1);
                Assert.All(yr.SectorShares, s =>
                {
                    Assert.False(double.IsNaN(s.SharePct) || double.IsInfinity(s.SharePct));
                    Assert.False(double.IsNaN(s.GdpBillionUsd) || double.IsInfinity(s.GdpBillionUsd));
                    Assert.True(s.SharePct > 0);
                });
                Assert.False(string.IsNullOrWhiteSpace(yr.MoneyFlowSummary));
                Assert.False(string.IsNullOrWhiteSpace(yr.OrgRestructuringFrom));
                Assert.False(string.IsNullOrWhiteSpace(yr.OrgRestructuringTo));
                Assert.False(string.IsNullOrWhiteSpace(yr.YearCatalyst));
                Assert.False(string.IsNullOrWhiteSpace(yr.YearRisk));
                Assert.NotEmpty(yr.NamedWardDestinations);
            }
        }

        // Kịch bản optimistic có tổng quy mô 2036 cao hơn stress
        var optVn = await shiftSvc.ComputeYearlyShiftAsync("VN", 2026, 2036, "optimistic");
        var stressVn = await shiftSvc.ComputeYearlyShiftAsync("VN", 2026, 2036, "stress");
        Assert.True(optVn!.Years.Last().TotalGdpOrScaleUsdBn > stressVn!.Years.Last().TotalGdpOrScaleUsdBn);
    }

    [Fact]
    public async Task AdminAtlasController_ValidatesInvalidScenarioAndEmptyQueriesCleanly()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var shiftSvc = new YearlyStructuralShiftService(db, atlas);
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);
        var ctrl = new AdminAtlasController(atlas, shiftSvc, flowSvc, prodSvc);

        // Kiểm tra tham số rỗng & kịch bản sai -> 400 BadRequest
        Assert.IsType<BadRequestObjectResult>(await ctrl.Search("   "));
        Assert.IsType<BadRequestObjectResult>(await ctrl.GetYearlyShift("VN", 2026, 2036, "invalid-scenario"));
        Assert.IsType<NotFoundObjectResult>(await ctrl.GetYearlyShift("ZZ-NONEXISTENT-999", 2026, 2036, "baseline"));
        Assert.IsType<NotFoundObjectResult>(await ctrl.GetLocationProfile("ZZ-NONEXISTENT-999", 2026));

        var summaryRes = Assert.IsType<OkObjectResult>(ctrl.GetSummary());
        var summaryDto = Assert.IsType<AdminAtlasSummaryDto>(summaryRes.Value);
        Assert.Equal(10051, summaryDto.VietnamWards);

        var locRes = Assert.IsType<OkObjectResult>(await ctrl.GetLocationProfile("VN-BN-D258-W9205", 2026));
        var locDto = Assert.IsType<AdminLocationCapitalProfileDto>(locRes.Value);
        Assert.Equal("VN-BN-D258-W9205", locDto.Unit.Code);
        Assert.NotEmpty(locDto.PrimaryMoneyChannels);
        Assert.NotEmpty(locDto.OrgBreakdown);

        // Kiểm tra HealthController bổ sung thống kê VN provinces / wards / totalAdminUnits
        var seedState = new DatabaseSeedState();
        seedState.MarkReady();
        var healthCtrl = new HealthController(db, NullLogger<HealthController>.Instance, seedState, atlas);
        var healthRes = Assert.IsType<OkObjectResult>(await healthCtrl.GetHealth(CancellationToken.None));
        var healthJson = JsonSerializer.Serialize(healthRes.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var doc = JsonDocument.Parse(healthJson);
        Assert.Equal(63, doc.RootElement.GetProperty("vnProvincesCount").GetInt32());
        Assert.Equal(10051, doc.RootElement.GetProperty("vnWardsCount").GetInt32());
        Assert.True(doc.RootElement.GetProperty("totalAdminUnits").GetInt32() >= 11700);
    }

    [Fact]
    public async Task EnrichedFlows_All331FlowsIn2026_HaveZeroCrossCountryWardLeaks()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);

        var edges = await flowSvc.GetFlowsAsync(2026, "ALL");
        Assert.Equal(356, edges.Count);

        var enriched = await prodSvc.EnrichFlowEdgesAsync(edges);
        Assert.Equal(356, enriched.Count);

        var expectedRegAnchor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["REG-EU"] = "DE",
            ["REG-NA"] = "US",
            ["REG-SEA"] = "SG",
            ["REG-SAME"] = "SA",
            ["REG-EURASIA"] = "RU",
            ["REG-EA"] = "CN",
            ["REG-LAF"] = "BR",
            ["WORLD"] = "US"
        };

        foreach (var f in enriched)
        {
            Assert.False(string.IsNullOrWhiteSpace(f.TargetWardCode), $"Flow {f.Id} ({f.SourceGeoCode} -> {f.TargetGeoCode}) missing TargetWardCode");

            string tgtUpper = f.TargetGeoCode.Trim().ToUpperInvariant();
            string expectedCountry = expectedRegAnchor.TryGetValue(tgtUpper, out var anchor)
                ? anchor
                : tgtUpper.Split('-')[0];

            Assert.True(
                f.TargetWardCode.StartsWith(expectedCountry + "-", StringComparison.OrdinalIgnoreCase) ||
                f.TargetWardCode.Equals(expectedCountry, StringComparison.OrdinalIgnoreCase),
                $"Cross-country ward leak on flow {f.Id}: TargetGeoCode={f.TargetGeoCode} (expected country {expectedCountry}), TargetWardCode={f.TargetWardCode}");
        }
    }

    [Fact]
    public void AdminAtlas_SearchLocal_RanksExactWardNameAboveTagMatches()
    {
        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());

        var hits = atlas.SearchLocal("yen trung", null, 15);
        Assert.NotEmpty(hits);

        // Xã Yên Trung (KCN Yên Phong) phải đứng #1, toàn bộ các Xã Yên Trung đứng đầu
        Assert.Equal("VN-BN-D258-W9205", hits[0].Code);
        Assert.Contains("Yên Trung", hits[0].Name);

        var topThree = hits.Take(3).ToList();
        Assert.All(topThree, h => Assert.Equal("Xã Yên Trung", h.Name));

        // Không được lọt Tỉnh Hà Nam ("tuyen trung") hay Ả Rập Xê Út / Nga ("quyen ... trung") lên trên Xã Yên Trung
        int firstNonWardIdx = hits.FindIndex(h => !h.Name.Contains("Yên Trung", StringComparison.OrdinalIgnoreCase));
        if (firstNonWardIdx >= 0)
        {
            int lastYenTrungIdx = hits.FindLastIndex(h => h.Name.Contains("Yên Trung", StringComparison.OrdinalIgnoreCase));
            Assert.True(lastYenTrungIdx < firstNonWardIdx,
                $"Non-name hit '{hits[firstNonWardIdx].Name}' ranked ahead of '{hits[lastYenTrungIdx].Name}'");
        }
        Assert.DoesNotContain(hits, h => h.Code is "VN-HNAM" or "SA" or "RU");
    }

    [Fact]
    public async Task YearlyStructuralShift_CamelCaseJsonContract_EmitsNonZeroYoyGrowthPctIn2026()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var shiftSvc = new YearlyStructuralShiftService(db, atlas);
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);
        var ctrl = new AdminAtlasController(atlas, shiftSvc, flowSvc, prodSvc);

        var ok = Assert.IsType<OkObjectResult>(await ctrl.GetYearlyShift("US-CA-SC-CUP", 2026, 2026, "baseline"));
        var json = JsonSerializer.Serialize(ok.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var doc = JsonDocument.Parse(json);

        var years = doc.RootElement.GetProperty("years");
        Assert.Equal(1, years.GetArrayLength());

        var shares = years[0].GetProperty("sectorShares");
        Assert.Equal(9, shares.GetArrayLength());

        foreach (var s in shares.EnumerateArray())
        {
            Assert.True(s.TryGetProperty("yoyGrowthPct", out var yoyEl), "Expected JSON property 'yoyGrowthPct' (lowercase y)");
            Assert.False(s.TryGetProperty("yoYGrowthPct", out _), "Unexpected old 'yoYGrowthPct' JSON property");
            Assert.NotEqual(0.0, yoyEl.GetDouble());
        }
    }

    [Fact]
    public async Task AdminAtlas_SearchGlobalLiveAsync_ParsesNominatimHandles429AndEvictsFifoDeterministically()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        // 1. Kiểm tra parse Nominatim hợp lệ & tính vốn tất định giữa 2 instance độc lập
        const string validPayload = """
        [
          {
            "name": "Apple Park",
            "display_name": "Apple Park, Cupertino, Santa Clara County, California, United States",
            "lat": "37.3346",
            "lon": "-122.0090",
            "address": {
              "country_code": "us",
              "country": "United States",
              "state": "California",
              "county": "Santa Clara County",
              "suburb": "Cupertino"
            }
          }
        ]
        """;

        var handlerA = new StubHttpMessageHandler(_ => JsonResponse(validPayload));
        var handlerB = new StubHttpMessageHandler(_ => JsonResponse(validPayload));
        var atlasA = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DelegateHttpClientFactory(handlerA));
        var atlasB = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DelegateHttpClientFactory(handlerB));

        var hitsA = await atlasA.SearchGlobalLiveAsync("Apple Park", null, 5);
        var hitsB = await atlasB.SearchGlobalLiveAsync("Apple Park", null, 5);

        Assert.Single(hitsA);
        Assert.Single(hitsB);
        Assert.Equal(hitsA[0].Code, hitsB[0].Code);
        Assert.Equal(hitsA[0].EstimatedCapitalUsdBn, hitsB[0].EstimatedCapitalUsdBn);
        Assert.StartsWith("OSM-US-", hitsA[0].Code);

        // 2. Kiểm tra lỗi HTTP 429 được truyền thẳng ra thành LiveAtlasUpstreamException & controller trả 429 JSON
        var rateLimitHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = new StringContent("Rate limited", Encoding.UTF8, "text/plain")
        });
        var atlas429 = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DelegateHttpClientFactory(rateLimitHandler));
        var ex = await Assert.ThrowsAsync<LiveAtlasUpstreamException>(() => atlas429.SearchGlobalLiveAsync("ZzzNonExistentPlace429", null, 5));
        Assert.Equal(429, ex.StatusCode);

        var ctrl429 = new AdminAtlasController(
            atlas429,
            new YearlyStructuralShiftService(db, atlas429),
            new MacroFlowService(db),
            new ProductCatalogService(db, atlas429));
        var res429 = Assert.IsType<ObjectResult>(await ctrl429.Search("ZzzNonExistentPlace429", null, live: true, limit: 10));
        Assert.Equal(429, res429.StatusCode);

        // 3. Kiểm tra FIFO eviction khi > 512 mục OSM: giữ lại mục mới nhất, loại mục cũ nhất
        var batchItems = Enumerable.Range(0, 520).Select(i => new
        {
            name = $"FifoPlace{i:D3}",
            display_name = $"FifoPlace{i:D3}, Berlin, Germany",
            lat = (52.5000 + i * 0.0001).ToString("F4", System.Globalization.CultureInfo.InvariantCulture),
            lon = "13.4000",
            address = new { country_code = "de", country = "Germany", state = "Berlin", city = "Berlin" }
        });
        string batchJson = JsonSerializer.Serialize(batchItems);
        var fifoHandler = new StubHttpMessageHandler(_ => JsonResponse(batchJson));
        var atlasFifo = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DelegateHttpClientFactory(fifoHandler));

        var fifoHits = await atlasFifo.SearchGlobalLiveAsync("FifoBatchTest", null, 20);
        Assert.Equal(520, fifoHits.Count);
        Assert.Null(atlasFifo.ResolveUnit(fifoHits[0].Code));
        Assert.Null(atlasFifo.ResolveUnit(fifoHits[7].Code));
        Assert.NotNull(atlasFifo.ResolveUnit(fifoHits[8].Code));
        Assert.NotNull(atlasFifo.ResolveUnit(fifoHits[^1].Code));
    }

    [Fact]
    public async Task TransportSectorAnd45SubIndustries_AreSeededIdempotentlyAcrossCountriesAndProducts()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        await EconomicCompletenessSeeder.SeedAsync(db);

        var sectorCountBefore = await db.Sectors.CountAsync();
        var subCountBefore = await db.SubIndustries.CountAsync();
        var prodCountBefore = await db.EconomicProducts.CountAsync();
        var edgeCountBefore = await db.SectorFlowEdges.CountAsync();
        var metricCountBefore = await db.SectorAnnualMetrics.CountAsync();
        var subMetricCountBefore = await db.SubIndustryMetrics.CountAsync();

        // Chạy lại EconomicCompletenessSeeder lần 2 phải không sinh thêm bất kỳ bản ghi trùng nào
        await EconomicCompletenessSeeder.SeedAsync(db);

        Assert.Equal(9, sectorCountBefore);
        Assert.Equal(45, subCountBefore);
        Assert.True(prodCountBefore >= 92, $"Expected >= 92 products, got {prodCountBefore}");
        Assert.Equal(sectorCountBefore, await db.Sectors.CountAsync());
        Assert.Equal(subCountBefore, await db.SubIndustries.CountAsync());
        Assert.Equal(prodCountBefore, await db.EconomicProducts.CountAsync());
        Assert.Equal(edgeCountBefore, await db.SectorFlowEdges.CountAsync());
        Assert.Equal(metricCountBefore, await db.SectorAnnualMetrics.CountAsync());
        Assert.Equal(subMetricCountBefore, await db.SubIndustryMetrics.CountAsync());

        var transportSector = await db.Sectors.AsNoTracking().FirstOrDefaultAsync(s => s.Code == "TRANSPORT");
        Assert.NotNull(transportSector);
        Assert.True(transportSector!.IsServiceDriver);
        Assert.Equal("#06b6d4", transportSector.ColorHex);

        var transportSubs = await db.SubIndustries.AsNoTracking().Where(s => s.SectorCode == "TRANSPORT").ToListAsync();
        Assert.Equal(5, transportSubs.Count);

        var transportFlows2026 = await db.SectorFlowEdges.AsNoTracking()
            .CountAsync(x => x.Year == 2026 && x.SectorCode == "TRANSPORT");
        Assert.True(transportFlows2026 >= 24, $"Expected >= 24 TRANSPORT corridors in 2026, got {transportFlows2026}");

        // Xác nhận tỷ trọng TRANSPORT 2026 thực tế tại SG / NL / VN / WORLD
        var sgMetrics = await db.SectorAnnualMetrics.AsNoTracking().Where(x => x.GeoCode == "SG" && x.Year == 2026).ToListAsync();
        var sgTotal = sgMetrics.Sum(m => m.GdpBillionUsd);
        var sgTrans = sgMetrics.First(m => m.SectorCode == "TRANSPORT").GdpBillionUsd;
        Assert.InRange((sgTrans / sgTotal) * 100.0, 10.5, 12.5);
    }

    [Fact]
    public async Task KnowledgePackLoader_IngestsAllTenEconomicPillarsIncludingTransportGeoeconomicsMonetaryAndMinerals()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var kbDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "KnowledgeBase"));
        Assert.True(Directory.Exists(kbDir), $"Missing KnowledgeBase directory at {kbDir}");

        var (inserted, _, files) = await KnowledgePackLoader.LoadPacksAsync(db, kbDir);
        Assert.Equal(10, files);
        Assert.True(inserted >= 70, $"Expected >= 70 inserted items across 10 packs, got {inserted}");

        // Kiểm tra idempotency khi load lần 2
        var (inserted2, _, files2) = await KnowledgePackLoader.LoadPacksAsync(db, kbDir);
        Assert.Equal(10, files2);
        Assert.Equal(0, inserted2);

        var docs = await db.EconomicKnowledgeDocs.AsNoTracking().ToListAsync();
        Assert.Contains(docs, d => d.SectorCode == "TRANSPORT" && d.FullNarrative.Contains("Malacca"));
        Assert.Contains(docs, d => d.FullNarrative.Contains("CBAM"));
        Assert.Contains(docs, d => d.FullNarrative.Contains("Fed") && d.FullNarrative.Contains("BoJ"));
        Assert.Contains(docs, d => d.FullNarrative.Contains("đất hiếm", StringComparison.OrdinalIgnoreCase) || d.FullNarrative.Contains("lithium", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(docs, d => d.FullNarrative.Contains("cáp quang biển", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task FlowsController_SupportsTransportLogisticsFlowTypeAndZeroCrossCountryLeaksAcrossAll2026Flows()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);
        var ctrl = new FlowsController(flowSvc, prodSvc);

        var trnRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "TRANSPORT_LOGISTICS"));
        var trnFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(trnRes.Value);
        Assert.True(trnFlows.Count >= 24, $"Expected >= 24 TRANSPORT_LOGISTICS flows, got {trnFlows.Count}");
        Assert.All(trnFlows, f => Assert.Equal("TRANSPORT_LOGISTICS", f.FlowType));
        Assert.Contains(trnFlows, f => f.SourceGeoCode == "CN" && f.TargetGeoCode == "NL" && f.TargetWardCode.StartsWith("NL-"));
        Assert.Contains(trnFlows, f => f.SourceGeoCode == "VN-VT" && f.TargetGeoCode == "US" && f.TargetWardCode.StartsWith("US-"));
        Assert.Contains(trnFlows, f => f.SourceGeoCode == "US" && f.TargetGeoCode == "VN-HCM" && f.TargetWardCode.StartsWith("VN-"));

        // Kiểm tra toàn bộ 2026 flows không rò rỉ quốc gia ở TargetWardCode
        var allRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "ALL"));
        var allFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(allRes.Value);
        Assert.True(allFlows.Count >= 356);

        var expectedRegAnchor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["REG-EU"] = "DE",
            ["REG-NA"] = "US",
            ["REG-SEA"] = "SG",
            ["REG-SAME"] = "SA",
            ["REG-EURASIA"] = "RU",
            ["REG-EA"] = "CN",
            ["REG-LAF"] = "BR",
            ["WORLD"] = "US"
        };

        foreach (var f in allFlows)
        {
            string tgtUpper = f.TargetGeoCode.Trim().ToUpperInvariant();
            string expectedCountry = expectedRegAnchor.TryGetValue(tgtUpper, out var anchor)
                ? anchor
                : tgtUpper.Split('-')[0];
            Assert.True(
                f.TargetWardCode.StartsWith(expectedCountry + "-", StringComparison.OrdinalIgnoreCase) ||
                f.TargetWardCode.Equals(expectedCountry, StringComparison.OrdinalIgnoreCase),
                $"Cross-country ward leak on flow {f.Id}: TargetGeoCode={f.TargetGeoCode}, TargetWardCode={f.TargetWardCode}");
        }
    }

    [Fact]
    public async Task YearlyStructuralShift_CoversAllNineSectorsIncludingTransport_SummingTo100PctAcross2026To2036()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var shiftSvc = new YearlyStructuralShiftService(db, atlas);

        foreach (var code in new[] { "WORLD", "VN", "US", "SG", "VN-VT" })
        {
            var resp = await shiftSvc.ComputeYearlyShiftAsync(code, 2026, 2036, "baseline");
            Assert.NotNull(resp);
            Assert.Equal(11, resp!.Years.Count);

            foreach (var yr in resp.Years)
            {
                Assert.Equal(9, yr.SectorShares.Count);
                Assert.Contains(yr.SectorShares, s => s.SectorCode == "TRANSPORT" && s.SharePct > 0);
                Assert.InRange(yr.SectorShares.Sum(s => s.SharePct), 99.95, 100.05);
            }
        }
    }

    [Fact]
    public async Task UpgradeFrom8SectorsTo9Sectors_BackfillsTransportAcross2028AndRegions_AndPreservesGdpSum()
    {
        await using var db = await CreateSeededContextAsync();

        // Giả lập DB v5.0 cũ chỉ có 8 nhóm ngành (xóa TRANSPORT và 17 phân ngành mới)
        var additionalSubCodes = EconomicCompletenessSeeder.BuildAdditionalSubIndustries()
            .Select(s => s.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        await db.SectorAnnualMetrics.Where(x => x.SectorCode == "TRANSPORT").ExecuteDeleteAsync();
        await db.SectorFlowEdges.Where(x => x.SectorCode == "TRANSPORT").ExecuteDeleteAsync();
        await db.Sectors.Where(x => x.Code == "TRANSPORT").ExecuteDeleteAsync();
        await db.SubIndustries.Where(x => additionalSubCodes.Contains(x.Code)).ExecuteDeleteAsync();

        Assert.Equal(8, await db.Sectors.CountAsync());
        Assert.Equal(8, await db.SectorAnnualMetrics.CountAsync(x => x.GeoCode == "VN" && x.Year == 2028));
        Assert.Equal(8, await db.SectorAnnualMetrics.CountAsync(x => x.GeoCode == "REG-SEA" && x.Year == 2028));

        var slices = new (string Geo, int Year)[]
        {
            ("VN", 2026),
            ("VN", 2028),
            ("REG-SEA", 2026),
            ("REG-SEA", 2028),
            ("VN-HN", 2028)
        };

        var beforeSums = new Dictionary<(string Geo, int Year), double>();
        var beforeSvc = new Dictionary<(string Geo, int Year), double>();
        foreach (var s in slices)
        {
            var rows = await db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode == s.Geo && x.Year == s.Year)
                .ToListAsync();
            Assert.Equal(8, rows.Count);
            beforeSums[s] = rows.Sum(x => x.GdpBillionUsd);
            beforeSvc[s] = rows.First(x => x.SectorCode == "SERVICES").GdpBillionUsd;
        }

        // Chạy nâng cấp v5.1 lần 1
        await EconomicCompletenessSeeder.SeedAsync(db);

        Assert.Equal(9, await db.Sectors.CountAsync());

        var afterFirstRunSvc = new Dictionary<(string Geo, int Year), double>();
        var afterFirstRunTrn = new Dictionary<(string Geo, int Year), double>();
        foreach (var s in slices)
        {
            var rows = await db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode == s.Geo && x.Year == s.Year)
                .ToListAsync();
            Assert.Equal(9, rows.Count);

            var trn = rows.FirstOrDefault(x => x.SectorCode == "TRANSPORT");
            var svc = rows.FirstOrDefault(x => x.SectorCode == "SERVICES");
            Assert.NotNull(trn);
            Assert.NotNull(svc);
            Assert.True(trn!.GdpBillionUsd > 0);
            Assert.True(svc!.GdpBillionUsd < beforeSvc[s], $"Expected SERVICES GDP to decrease on {s.Geo}/{s.Year}");

            double afterSum = rows.Sum(x => x.GdpBillionUsd);
            Assert.InRange(Math.Abs(afterSum - beforeSums[s]), 0.0, 0.05);

            afterFirstRunSvc[s] = svc.GdpBillionUsd;
            afterFirstRunTrn[s] = trn.GdpBillionUsd;
        }

        int metricCountAfterFirst = await db.SectorAnnualMetrics.CountAsync();

        // Chạy lần 2 không được tách trừ SERVICES thêm lần nữa
        await EconomicCompletenessSeeder.SeedAsync(db);

        Assert.Equal(metricCountAfterFirst, await db.SectorAnnualMetrics.CountAsync());
        foreach (var s in slices)
        {
            var rows = await db.SectorAnnualMetrics.AsNoTracking()
                .Where(x => x.GeoCode == s.Geo && x.Year == s.Year)
                .ToListAsync();
            Assert.Equal(afterFirstRunSvc[s], rows.First(x => x.SectorCode == "SERVICES").GdpBillionUsd);
            Assert.Equal(afterFirstRunTrn[s], rows.First(x => x.SectorCode == "TRANSPORT").GdpBillionUsd);
        }
    }

    [Fact]
    public async Task NonAnchorForecastYear2028_ReturnsTransportAndTransportLogisticsFlows()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var atlas = new AdminAtlasService(NullLogger<AdminAtlasService>.Instance, new DummyHttpClientFactory());
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db, atlas);
        var ctrl = new FlowsController(flowSvc, prodSvc);

        // Truy vấn theo sector=TRANSPORT ở năm phi neo 2028 phải snap về mốc gần nhất và trả đầy đủ hành lang
        var sector2028Res = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2028, sector: "TRANSPORT", flowType: "ALL"));
        var sector2028Flows = Assert.IsType<List<EnrichedFlowEdgeDto>>(sector2028Res.Value);
        Assert.True(sector2028Flows.Count >= 24, $"Expected >= 24 TRANSPORT flows for 2028, got {sector2028Flows.Count}");
        Assert.All(sector2028Flows, f => Assert.Equal("TRANSPORT", f.SectorCode));

        // Truy vấn theo flowType=TRANSPORT_LOGISTICS ở năm phi neo 2028 cũng phải trả đầy đủ hành lang vận tải
        var log2028Res = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2028, sector: "ALL", flowType: "TRANSPORT_LOGISTICS"));
        var log2028Flows = Assert.IsType<List<EnrichedFlowEdgeDto>>(log2028Res.Value);
        Assert.True(log2028Flows.Count >= 24, $"Expected >= 24 TRANSPORT_LOGISTICS flows for 2028, got {log2028Flows.Count}");
        Assert.All(log2028Flows, f => Assert.Equal("TRANSPORT_LOGISTICS", f.FlowType));

        // Kiểm tra phân loại SMART_COLD_LOGISTICS cảng Rotterdam (NL->DE) và Cái Mép (VN-HCM->VN-VT)
        Assert.Contains(log2028Flows, f => f.SourceGeoCode == "NL" && f.TargetGeoCode == "DE");
        Assert.Contains(log2028Flows, f => f.SourceGeoCode == "VN-HCM" && f.TargetGeoCode == "VN-VT");

        // Kiểm tra TW -> US air cargo chip trỏ đúng về San Jose (US-CA-SC-SJC)
        var twUsAir = log2028Flows.FirstOrDefault(f => f.SourceGeoCode == "TW" && f.TargetGeoCode == "US");
        Assert.NotNull(twUsAir);
        Assert.Equal("US-CA-SC-SJC", twUsAir!.TargetWardCode);

        // Kiểm tra các tuyến hạ tầng CONSTRUCTION vẫn giữ INFRASTRUCTURE
        var infraRes = Assert.IsType<OkObjectResult>(await ctrl.GetFlows(year: 2026, sector: "ALL", flowType: "INFRASTRUCTURE"));
        var infraFlows = Assert.IsType<List<EnrichedFlowEdgeDto>>(infraRes.Value);
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "SG" && f.TargetGeoCode == "VN-BD");
        Assert.Contains(infraFlows, f => f.SourceGeoCode == "CN" && f.TargetGeoCode == "ID");
    }

    [Fact]
    public async Task KnowledgePackLoader_MalformedJsonPack_ReportsFailureInsteadOfSuccess()
    {
        await using var db = await CreateSeededContextAsync();
        var tempDir = Path.Combine(Path.GetTempPath(), $"mfa_kb_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var validJson = """
            {
              "pillar": "Vận tải & Logistics Hàng hải",
              "dossiers": [
                {
                  "title": "Hành lang Hàng hải Malacca Test Pack",
                  "geoCode": "SG",
                  "sectorCode": "TRANSPORT",
                  "fullNarrative": "Phân tích chuỗi cung ứng container qua eo biển Malacca giai đoạn 2026–2036."
                }
              ]
            }
            """;
            await File.WriteAllTextAsync(Path.Combine(tempDir, "01_valid.json"), validJson, Encoding.UTF8);
            await File.WriteAllTextAsync(Path.Combine(tempDir, "02_malformed.json"), "{ invalid json !!!", Encoding.UTF8);

            var diag = await KnowledgePackLoader.LoadPacksWithDiagnosticsAsync(db, tempDir);
            Assert.Equal(1, diag.FilesSucceeded);
            Assert.Equal(1, diag.Inserted);
            Assert.Single(diag.FailedFiles);
            Assert.Equal("02_malformed.json", diag.FailedFiles[0]);

            // ReloadKnowledgePacksAsync không được báo Status = "Success" khi có tệp lỗi
            var svc = new KnowledgeComprehensionService(db);
            var partialLog = await svc.ReloadKnowledgePacksAsync(tempDir);
            Assert.NotEqual("Success", partialLog.Status);
            Assert.Equal("Partial", partialLog.Status);
            Assert.Contains("02_malformed.json", partialLog.Message);

            // Thư mục chỉ toàn tệp lỗi phải trả về Status = "Failed"
            File.Delete(Path.Combine(tempDir, "01_valid.json"));
            var failedLog = await svc.ReloadKnowledgePacksAsync(tempDir);
            Assert.Equal("Failed", failedLog.Status);
            Assert.Contains("02_malformed.json", failedLog.Message);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ForecastFlows2036_ShouldDifferStructurallyFrom2026AndExposeServiceSubSectorShifts()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var flowSvc = new MacroFlowService(db);
        var productSvc = new ProductCatalogService(db);
        var flowsCtrl = new FlowsController(flowSvc, productSvc);

        var res2026 = Assert.IsType<OkObjectResult>(await flowsCtrl.GetFlows(2026, "ALL"));
        var flows2026 = Assert.IsType<List<EnrichedFlowEdgeDto>>(res2026.Value);

        var res2031 = Assert.IsType<OkObjectResult>(await flowsCtrl.GetFlows(2031, "ALL"));
        var flows2031 = Assert.IsType<List<EnrichedFlowEdgeDto>>(res2031.Value);

        var res2036 = Assert.IsType<OkObjectResult>(await flowsCtrl.GetFlows(2036, "ALL"));
        var flows2036 = Assert.IsType<List<EnrichedFlowEdgeDto>>(res2036.Value);

        Assert.NotEmpty(flows2026);
        Assert.True(flows2036.Count > flows2026.Count, $"2036 should add emerging corridors ({flows2036.Count} vs {flows2026.Count})");
        Assert.Contains(flows2036, f => f.ShiftStatus == "EMERGING_2036" && f.VolumeChangePctVs2026 >= 100);
        Assert.Contains(flows2036, f => f.ShiftStatus == "SURGING" && f.VolumeChangePctVs2026 >= 80);
        Assert.Contains(flows2036, f => f.ShiftStatus == "DECLINING" && f.VolumeChangePctVs2026 <= -25);
        Assert.All(flows2036, f =>
        {
            Assert.Equal(2036, f.Year);
            Assert.False(string.IsNullOrWhiteSpace(f.ServiceImpactNote));
            Assert.Contains("2036", f.Narrative);
        });

        double vol2026 = flows2026.Sum(x => x.VolumeBillionUsd);
        double vol2031 = flows2031.Sum(x => x.VolumeBillionUsd);
        double vol2036 = flows2036.Sum(x => x.VolumeBillionUsd);
        Assert.True(vol2036 > vol2031 && vol2031 > vol2026, $"Expected vol2036 ({vol2036}) > vol2031 ({vol2031}) > vol2026 ({vol2026})");

        var analyzer = new ServiceImpactAnalyzer(db, flowSvc);
        var svcReport = await analyzer.AnalyzeAsync("VN", 2036);
        Assert.Equal(6, svcReport.ServiceSubSectorShifts.Count);
        Assert.Contains(svcReport.ServiceSubSectorShifts, s => s.Code == "AI_CLOUD_SAAS" && s.Change2026To2036Pct >= 260);
        Assert.Contains(svcReport.ServiceSubSectorShifts, s => s.Code == "LEGACY_MANUAL_SERVICES" && s.Change2026To2036Pct <= -40);
    }

    [Fact]
    public async Task GeopoliticalForecastEngine_ShouldDifferentiateUsCnTariffDragVsVietnamCatchUpAndConfidence()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);

        var geoEngine = new GeopoliticalForecastEngine();
        var fcEngine = new ForecastEngineService(db);
        var fcCtrl = new ForecastController(fcEngine, geoEngine);

        // 1. Endpoint GET /api/v1/forecast/geopolitics?year=2036 phải đủ 14 nền kinh tế lớn
        var overviewRes = Assert.IsType<OkObjectResult>(fcCtrl.GetGeopoliticsOverview(2036).Result);
        var overview = Assert.IsType<GeopoliticalOverviewResponseDto>(overviewRes.Value);
        Assert.Equal(2036, overview.Year);
        Assert.Equal(14, overview.Countries.Count);
        Assert.Contains(overview.Countries, c => c.GeoCode == "US" && c.LeaderName.Contains("Donald Trump"));
        Assert.Contains(overview.Countries, c => c.GeoCode == "CN" && c.LeaderName.Contains("Tập Cận Bình"));
        Assert.Contains(overview.Countries, c => c.GeoCode == "VN" && c.LeaderName.Contains("Tô Lâm") && c.FutureConfidenceIndex2036 > c.FutureConfidenceIndex2026);
        Assert.Contains(overview.Countries, c => c.GeoCode == "RU" && c.LeaderName.Contains("Vladimir Putin") && c.FutureConfidenceIndex2036 < c.FutureConfidenceIndex2026);
        Assert.All(overview.Countries, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.PersonalityAndDoctrine));
            Assert.NotEmpty(c.RivalsAndStrategicFriction);
            Assert.NotEmpty(c.Current2026Weaknesses);
            Assert.NotEmpty(c.CatchUpDrivers2027To2036);
        });

        // 2. Endpoint GET /api/v1/forecast/geopolitics/compare?a=US&b=CN&year=2036
        var cmpRes = Assert.IsType<OkObjectResult>(fcCtrl.CompareGeopolitics("US", "CN", 2036).Result);
        var cmp = Assert.IsType<GeopoliticalComparisonDto>(cmpRes.Value);
        Assert.Equal("US", cmp.CountryA.GeoCode);
        Assert.Equal("CN", cmp.CountryB.GeoCode);
        Assert.Equal("RIVAL_HIGH_FRICTION", cmp.BilateralRelation.RelationshipStatus);
        Assert.True(cmp.BilateralRelation.TariffDragPct < -20, $"Expected steep US-CN tariff drag, got {cmp.BilateralRelation.TariffDragPct}");
        Assert.False(string.IsNullOrWhiteSpace(cmp.VietnamSpilloverVi));

        // 3. Kiểm tra trực tiếp trên luồng 2036: US->CN bị kéo tụt bởi thuế quan & ma sát lãnh đạo,
        // trong khi CN->VN và US->VN bứt phá nhờ China+1 + bù đắp điểm yếu + niềm tin tăng mạnh
        var probeUsCn = new SectorFlowEdge
        {
            Id = 9991,
            Year = 2026,
            SectorCode = "INDUSTRY",
            SourceGeoCode = "US",
            TargetGeoCode = "CN",
            VolumeBillionUsd = 100,
            DirectionLabel = "Mỹ -> Trung Quốc (Thiết bị & Linh kiện)",
            Narrative = "Thương mại song phương công nghiệp."
        };
        var probeCnVn = new SectorFlowEdge
        {
            Id = 9992,
            Year = 2026,
            SectorCode = "INDUSTRY",
            SourceGeoCode = "CN",
            TargetGeoCode = "VN",
            VolumeBillionUsd = 100,
            DirectionLabel = "Trung Quốc -> Việt Nam (Linh kiện China+1)",
            Narrative = "Chuyển dịch chuỗi cung ứng sang Việt Nam."
        };
        var probeUsVn = new SectorFlowEdge
        {
            Id = 9993,
            Year = 2026,
            SectorCode = "SERVICES",
            SourceGeoCode = "US",
            TargetGeoCode = "VN",
            VolumeBillionUsd = 100,
            DirectionLabel = "Mỹ -> Việt Nam (AI Cloud & SaaS)",
            Narrative = "Dịch vụ AI và điện toán đám mây."
        };

        var usCnProj = geoEngine.EvaluateCorridorProjection(probeUsCn, 2036, 24.0, "Thương mại công nghiệp");
        var cnVnProj = geoEngine.EvaluateCorridorProjection(probeCnVn, 2036, 24.0, "Thương mại công nghiệp");
        var usVnProj = geoEngine.EvaluateCorridorProjection(probeUsVn, 2036, 86.0, "Dịch vụ AI Cloud");

        Assert.True(usCnProj.Breakdown.LeaderAndTariffPct <= -40, $"US->CN leader+tariff drag expected <= -40, got {usCnProj.Breakdown.LeaderAndTariffPct}");
        Assert.True(usCnProj.TotalChangePct < 0, $"US->CN 2036 total change expected < 0, got {usCnProj.TotalChangePct}");
        Assert.True(cnVnProj.Breakdown.ReroutingBonusPct >= 20, $"CN->VN China+1 rerouting bonus expected >= 20, got {cnVnProj.Breakdown.ReroutingBonusPct}");
        Assert.True(cnVnProj.Breakdown.CatchUpRealizationPct >= 20, $"CN->VN catch-up expected >= 20, got {cnVnProj.Breakdown.CatchUpRealizationPct}");
        Assert.True(cnVnProj.TotalChangePct > usCnProj.TotalChangePct + 80, $"CN->VN ({cnVnProj.TotalChangePct}%) should strongly outperform US->CN ({usCnProj.TotalChangePct}%)");
        Assert.True(usVnProj.TotalChangePct > 120 && usVnProj.Breakdown.FutureConfidencePct > 10, $"US->VN ({usVnProj.TotalChangePct}%) should surge with strong confidence delta");

        // 4. Toàn bộ luồng từ FlowsController năm 2036 đều phải có GeopoliticalThesis & ProjectionBreakdown
        var flowSvc = new MacroFlowService(db, geoEngine);
        var productSvc = new ProductCatalogService(db);
        var flowsCtrl = new FlowsController(flowSvc, productSvc);
        var flowsRes = Assert.IsType<OkObjectResult>(await flowsCtrl.GetFlows(2036, "ALL"));
        var flows2036 = Assert.IsType<List<EnrichedFlowEdgeDto>>(flowsRes.Value);
        Assert.NotEmpty(flows2036);
        Assert.All(flows2036, f =>
        {
            Assert.False(string.IsNullOrWhiteSpace(f.GeopoliticalThesis));
            Assert.NotNull(f.ProjectionBreakdown);
            Assert.False(string.IsNullOrWhiteSpace(f.ProjectionBreakdown!.FormulaSummaryVi));
        });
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
