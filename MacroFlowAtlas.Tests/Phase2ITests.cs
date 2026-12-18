using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using MacroFlowAtlas.Controllers;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using MacroFlowAtlas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MacroFlowAtlas.Tests;

public class Phase2ITests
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
    public async Task ProductsMasterCrud_CreateUpdateDelete_AndRejectsUnsafeUrls()
    {
        await using var db = await CreateSeededContextAsync();
        var svc = new ProductCatalogService(db);
        var ctrl = new ProductsController(svc);

        var createdResp = await ctrl.CreateProduct(new UpsertEconomicProductRequest
        {
            Code = "TEST-AI-CHIP-VN",
            NameVi = "Chip Edge AI Tối ưu",
            NameEn = "Edge AI Chip",
            HsCode = "8542.31",
            SectorCode = "SCIENCE",
            SubIndustryCode = "SEMICONDUCTOR",
            PrimaryRegions = "VN,WORLD",
            MarketSizeUsdBn = 42.5,
            GrossMarginPct = 38.0,
            Cagr2026To2036Pct = 22.4,
            ActionableOpportunityVi = "Đóng gói & kiểm thử ATP tại Bắc Ninh.",
            InvestmentVerdict = "ĐẦU TƯ MẠNH",
            EvidenceUrl = "https://www.wsts.org/",
            SummaryVi = "Sản phẩm bán dẫn kiểm thử."
        }) as CreatedAtActionResult;

        Assert.NotNull(createdResp);
        var created = Assert.IsType<EconomicProduct>(createdResp!.Value);
        Assert.Equal("TEST-AI-CHIP-VN", created.Code);

        // Reject unsafe javascript: URL
        var badUrlResp = await ctrl.CreateProduct(new UpsertEconomicProductRequest
        {
            Code = "TEST-BAD-URL",
            NameVi = "Bad",
            SectorCode = "SCIENCE",
            SubIndustryCode = "SEMICONDUCTOR",
            ActionableOpportunityVi = "Test",
            EvidenceUrl = "javascript:alert(1)",
            SummaryVi = "Test"
        });
        Assert.IsType<BadRequestObjectResult>(badUrlResp);

        // Update
        var updResp = await ctrl.UpdateProduct("TEST-AI-CHIP-VN", new UpsertEconomicProductRequest
        {
            Code = "TEST-AI-CHIP-VN",
            NameVi = "Chip Edge AI v2",
            HsCode = "8542.31",
            SectorCode = "SCIENCE",
            SubIndustryCode = "SEMICONDUCTOR",
            MarketSizeUsdBn = 55.0,
            GrossMarginPct = 41.0,
            Cagr2026To2036Pct = 24.0,
            ActionableOpportunityVi = "Mở rộng xuất khẩu sang EU.",
            EvidenceUrl = "https://www.worldbank.org/en/country/vietnam",
            SummaryVi = "Cập nhật v2"
        }) as OkObjectResult;
        Assert.NotNull(updResp);
        var updated = Assert.IsType<EconomicProduct>(updResp!.Value);
        Assert.Equal("Chip Edge AI v2", updated.NameVi);
        Assert.Equal(41.0, updated.GrossMarginPct);

        // Delete
        var delResp = await ctrl.DeleteProduct("TEST-AI-CHIP-VN");
        Assert.IsType<NoContentResult>(delResp);
        Assert.Null(await svc.GetByCodeAsync("TEST-AI-CHIP-VN"));
    }

    [Fact]
    public async Task CorridorsMasterCrud_Supports15_25_50_PagingAndPersistence()
    {
        await using var db = await CreateSeededContextAsync();
        var flowSvc = new MacroFlowService(db);
        var prodSvc = new ProductCatalogService(db);
        var ctrl = new FlowsController(flowSvc, prodSvc);

        var pagedResp = await ctrl.GetCorridorsPaged(2026, "ALL", null, 1, 15) as OkObjectResult;
        Assert.NotNull(pagedResp);
        var paged = Assert.IsType<MacroPagedResponseDto<SectorFlowEdge>>(pagedResp!.Value);
        Assert.Equal(15, paged.PageSize);
        Assert.True(paged.TotalCount > 0);
        Assert.True(paged.Items.Count <= 15);

        // 25 page size check
        var paged25 = Assert.IsType<MacroPagedResponseDto<SectorFlowEdge>>(
            ((OkObjectResult)await ctrl.GetCorridorsPaged(2026, "ALL", null, 1, 25)).Value);
        Assert.Equal(25, paged25.PageSize);

        // Create -> Update -> Delete
        var createRes = await ctrl.CreateCorridor(new FlowEdgeUpsertRequest
        {
            Year = 2026,
            SectorCode = "SERVICES",
            SourceGeoCode = "SG",
            TargetGeoCode = "VN",
            FlowIntensity = 88,
            VolumeBillionUsd = 19.5,
            GrowthRatePct = 13.4,
            DirectionLabel = "Singapore -> Việt Nam Fintech",
            Narrative = "Hành lang test."
        }) as OkObjectResult;
        var created = Assert.IsType<SectorFlowEdge>(createRes!.Value);
        Assert.True(created.Id > 0);

        var updRes = await ctrl.UpdateCorridor(created.Id, new FlowEdgeUpsertRequest
        {
            Year = 2026,
            SectorCode = "SCIENCE",
            SourceGeoCode = "SG",
            TargetGeoCode = "VN",
            FlowIntensity = 94,
            VolumeBillionUsd = 24.0,
            GrowthRatePct = 15.0,
            DirectionLabel = "Singapore -> VN AI Cloud"
        }) as OkObjectResult;
        var updated = Assert.IsType<SectorFlowEdge>(updRes!.Value);
        Assert.Equal("SCIENCE", updated.SectorCode);
        Assert.Equal(24.0, updated.VolumeBillionUsd);

        var delRes = await ctrl.DeleteCorridor(created.Id);
        Assert.IsType<NoContentResult>(delRes);
        Assert.False(await db.SectorFlowEdges.AnyAsync(e => e.Id == created.Id));
    }

    [Fact]
    public async Task ShockSimulator_ComputesSectorAndCommodityStress_WithoutMutatingBaselineDb()
    {
        await using var db = await CreateSeededContextAsync();
        var baselineIndustryGrowth = await db.SectorAnnualMetrics
            .AsNoTracking()
            .Where(m => m.GeoCode == "VN" && m.Year == 2026 && m.SectorCode == "INDUSTRY")
            .Select(m => m.GrowthRatePct)
            .FirstAsync();

        var simSvc = new MacroScenarioSimulatorService(db);
        var ctrl = new ScenarioSimulatorController(simSvc);

        var presets = Assert.IsAssignableFrom<IReadOnlyList<MacroShockPresetDto>>(
            ((OkObjectResult)ctrl.GetPresets()).Value);
        Assert.True(presets.Count >= 4);

        var simResult = Assert.IsType<MacroShockSimulationResultDto>(
            ((OkObjectResult)await ctrl.RunShockSimulation(new MacroShockRequest
            {
                GeoCode = "VN",
                Year = 2026,
                UsdVndChangePct = 5.0,
                CnyVndChangePct = 3.0,
                FreightSpikePct = 30.0,
                TariffShockPct = 15.0,
                OilPriceChangePct = 8.0,
                InterestRateBps = 50
            })).Value);

        Assert.Equal("VN", simResult.GeoCode);
        Assert.Equal(9, simResult.ImpactedSectors.Count);
        Assert.NotEmpty(simResult.ImpactedProducts);
        Assert.True(simResult.ShockSeverityScore > 50);
        Assert.NotEmpty(simResult.MitigationActions);

        // Verify physical products show compressed margin under +30% freight & +15% tariff shock
        Assert.Contains(simResult.ImpactedProducts, p => p.MarginDeltaPct < 0);

        // Verify baseline DB was NOT mutated
        var afterGrowth = await db.SectorAnnualMetrics
            .AsNoTracking()
            .Where(m => m.GeoCode == "VN" && m.Year == 2026 && m.SectorCode == "INDUSTRY")
            .Select(m => m.GrowthRatePct)
            .FirstAsync();
        Assert.Equal(baselineIndustryGrowth, afterGrowth);
    }

    [Fact]
    public async Task WatchlistRulesCrudAndEvaluate_DetectsBreachesAndLogsTriggeredAlerts()
    {
        await using var db = await CreateSeededContextAsync();
        var state = new RealtimeFeedState();
        var watchSvc = new MacroWatchlistService(db, state);
        var ctrl = new WatchlistController(watchSvc);

        var rulesPaged = Assert.IsType<MacroPagedResponseDto<MacroWatchAlertRule>>(
            ((OkObjectResult)await ctrl.GetRules(null, "ALL", null, 1, 15)).Value);
        Assert.True(rulesPaged.TotalCount >= 7);

        var createdRule = Assert.IsType<MacroWatchAlertRule>(
            ((OkObjectResult)await ctrl.CreateRule(new UpsertWatchAlertRuleRequest
            {
                RuleCode = "TEST-CNYVND-GUARD",
                RuleName = "Ngưỡng kiểm thử CNY/VND > 3400",
                AssetOrMetricCode = "CNY/VND",
                Category = "FX",
                Comparator = "GT",
                ThresholdValue = 3400,
                Unit = "VND",
                Severity = "Critical",
                IsEnabled = true
            })).Value);

        var eval = Assert.IsType<WatchlistEvaluateResponseDto>(
            ((OkObjectResult)await ctrl.EvaluateAll()).Value);
        Assert.True(eval.TriggeredCount >= 1);
        Assert.Contains(eval.Evaluations, e => e.RuleCode == "TEST-CNYVND-GUARD" && e.Triggered);

        var alerts = Assert.IsType<MacroPagedResponseDto<MacroTriggeredAlert>>(
            ((OkObjectResult)await ctrl.GetAlerts(1, 15)).Value);
        var testAlert = alerts.Items.FirstOrDefault(a => a.RuleCode == "TEST-CNYVND-GUARD");
        Assert.NotNull(testAlert);

        var acked = Assert.IsType<MacroTriggeredAlert>(
            ((OkObjectResult)await ctrl.AcknowledgeAlert(testAlert!.Id)).Value);
        Assert.True(acked.IsAcknowledged);

        var toggled = Assert.IsType<MacroWatchAlertRule>(
            ((OkObjectResult)await ctrl.ToggleRule(createdRule.Id)).Value);
        Assert.False(toggled.IsEnabled);

        var bulkEnable = Assert.IsType<WatchlistBulkMutationResponse>(
            ((OkObjectResult)await ctrl.BulkToggleRules(new BulkWatchToggleRequest { Ids = new List<int> { createdRule.Id, 999999 }, Enabled = true })).Value);
        Assert.Equal(1, bulkEnable.UpdatedCount);
        Assert.Contains(999999, bulkEnable.SkippedIds);

        var bulkAck = Assert.IsType<WatchlistBulkMutationResponse>(
            ((OkObjectResult)await ctrl.BulkAcknowledgeAlerts(new BulkWatchIdsRequest { Ids = new List<int> { testAlert!.Id } })).Value);
        Assert.Equal(0, bulkAck.UpdatedCount); // already acked above

        var digest = Assert.IsType<WatchlistPulseDigestDto>(
            ((OkObjectResult)await ctrl.GetPulseDigest()).Value);
        Assert.True(digest.EnabledRules >= 1);
        Assert.NotEmpty(digest.DigestHeadline);

        Assert.IsType<NoContentResult>(await ctrl.DeleteRule(createdRule.Id));
    }

    [Fact]
    public async Task ExecutiveBriefExports_Produce7SheetWorkbookAndValidPdf_AndPureReactAuditPasses()
    {
        await using var db = await CreateSeededContextAsync();
        await GlobalCountriesExpansionSeeder.SeedAsync(db);
        var exportSvc = new MacroExportService(db, new RealtimeFeedState());
        var ctrl = new ExportController(exportSvc);

        var xlsxRes = await ctrl.ExportScenarioExcel("VN", 2026, 5, 3, 30, 15, 8, 50) as FileContentResult;
        Assert.NotNull(xlsxRes);
        var xlsxBytes = xlsxRes!.FileContents;
        Assert.Equal((byte)'P', xlsxBytes[0]);
        Assert.Equal((byte)'K', xlsxBytes[1]);
        using (var ms = new MemoryStream(xlsxBytes))
        using (var wb = new XLWorkbook(ms))
        {
            Assert.True(wb.Worksheets.Count >= 8);
            Assert.True(wb.Worksheets.Contains("Sản phẩm & Mã HS"));
            Assert.True(wb.Worksheets.Contains("Watchlist & Sốc Vĩ mô"));
            Assert.True(wb.Worksheets.Contains("Lãi suất & Lợi suất NHTW"));
        }

        var pdfRes = await ctrl.ExportExecutiveBriefPdf("VN", 2026, 5, 3, 30, 15, 8, 50) as FileContentResult;
        Assert.NotNull(pdfRes);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfRes!.FileContents, 0, 5));

        // Pure React & Brand Hygiene audit + /healthz route verification + PdfSharpCore check
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var csprojText = File.ReadAllText(Path.Combine(repoRoot, "MacroFlowAtlas.csproj"));
        Assert.Contains("PdfSharpCore", csprojText);
        Assert.DoesNotContain("QuestPDF", csprojText, StringComparison.OrdinalIgnoreCase);

        var programText = File.ReadAllText(Path.Combine(repoRoot, "Program.cs"));
        Assert.Contains("MapGet(\"/healthz\"", programText);

        var clientSrc = Path.Combine(repoRoot, "clientapp", "src");
        foreach (var file in Directory.GetFiles(clientSrc, "*.*", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("<iframe", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("idoc" + "net", text, StringComparison.OrdinalIgnoreCase);
            Assert.False(Regex.IsMatch(text, @"\be-?core\b", RegexOptions.IgnoreCase), $"Legacy brand found in {file}");
        }

        var wwwroot = Path.Combine(repoRoot, "wwwroot");
        if (Directory.Exists(wwwroot))
        {
            var htmlFiles = Directory.GetFiles(wwwroot, "*.html", SearchOption.AllDirectories);
            Assert.All(htmlFiles, f => Assert.Equal("index.html", Path.GetFileName(f), StringComparer.OrdinalIgnoreCase));
        }

        var cshtmlFiles = Directory.GetFiles(repoRoot, "*.cshtml", SearchOption.AllDirectories)
            .Where(p => !p.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase) && !p.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.Empty(cshtmlFiles);
    }

    [Fact]
    public async Task MonetaryYieldCurveTracker_Seeds10Regions_SimulatesShift_AndExportsPdfExcel()
    {
        await using var db = await CreateSeededContextAsync();
        var svc = new MonetaryYieldService(db);
        var ctrl = new MonetaryPolicyController(svc);

        var listRes = await ctrl.GetYieldCurves(null, "ALL", 1, 15) as OkObjectResult;
        Assert.NotNull(listRes);
        var payload = Assert.IsType<YieldCurveTrackerResponseDto>(listRes!.Value);
        Assert.Equal(10, payload.TotalRegions);
        Assert.Contains(payload.Items, x => x.GeoCode == "VN" && x.CentralBank.Contains("SBV"));
        Assert.Contains(payload.Items, x => x.GeoCode == "US" && x.CentralBank.Contains("Fed"));

        var simRes = await ctrl.SimulateShift(new YieldShiftSimulationRequest(FedShiftBps: 75, SbvShiftBps: 0, InflationSurprisePct: 0.5)) as OkObjectResult;
        Assert.NotNull(simRes);
        var sim = Assert.IsType<YieldShiftSimulationResultDto>(simRes!.Value);
        Assert.True(sim.VnUsCarrySpreadBps < 0);
        Assert.True(sim.EstimatedUsdVndPressurePct > 0);
        Assert.Equal(10, sim.SimulatedCurves.Count);

        var xlsxRes = await ctrl.ExportExcel() as FileContentResult;
        Assert.NotNull(xlsxRes);
        Assert.Equal((byte)'P', xlsxRes!.FileContents[0]);
        Assert.Equal((byte)'K', xlsxRes.FileContents[1]);

        var pdfRes = await ctrl.ExportPdf() as FileContentResult;
        Assert.NotNull(pdfRes);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfRes!.FileContents, 0, 5));
    }
}
