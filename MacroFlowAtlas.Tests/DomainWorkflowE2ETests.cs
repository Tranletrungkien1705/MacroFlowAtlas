using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace MacroFlowAtlas.Tests;

public sealed class MacroFlowAuthFixture : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"macroflow_e2e_shared_{Guid.NewGuid():N}.db");
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public Task InitializeAsync()
    {
        Factory = DomainWorkflowE2ETests.CreateTestFactory(_dbPath, enableTestAuth: true);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (Factory != null)
        {
            await Factory.DisposeAsync();
        }
        DomainWorkflowE2ETests.TryDeleteDb(_dbPath);
    }
}

public class DomainWorkflowE2ETests : IClassFixture<MacroFlowAuthFixture>
{
    private readonly MacroFlowAuthFixture _authFixture;

    public DomainWorkflowE2ETests(MacroFlowAuthFixture authFixture)
    {
        _authFixture = authFixture;
    }

    internal sealed class TestJwtAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestJwtAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers.ContainsKey("X-Test-Anonymous"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var roleValue = Request.Headers.TryGetValue("X-Test-Role", out var roleHdr) && !string.IsNullOrWhiteSpace(roleHdr)
                ? roleHdr.ToString().Trim()
                : "Admin";

            var claims = new[]
            {
                new Claim("sub", "macro-test-operator"),
                new Claim(ClaimTypes.NameIdentifier, "macro-test-operator"),
                new Claim(ClaimTypes.Name, "Macro Analyst"),
                new Claim("name", "Macro Analyst"),
                new Claim("email", "analyst@macroflowatlas.test"),
                new Claim(ClaimTypes.Role, roleValue),
                new Claim("role", roleValue),
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }

    internal static WebApplicationFactory<Program> CreateTestFactory(string testDbPath, bool enableTestAuth = true)
        => new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={testDbPath}");
                builder.UseSetting("ENABLE_AUTO_SCAN", "false");
                if (enableTestAuth)
                {
                    builder.ConfigureServices(services =>
                    {
                        services.AddTransient<TestJwtAuthHandler>();
                        services.PostConfigure<AuthenticationOptions>(opts =>
                        {
                            if (opts.SchemeMap.TryGetValue(JwtBearerDefaults.AuthenticationScheme, out var scheme))
                            {
                                scheme.HandlerType = typeof(TestJwtAuthHandler);
                            }
                        });
                    });
                }
            });

    [Fact]
    public async Task AuthGate_GuestReceives401OnMutatingEndpoints_WhilePublicReadAndStaffWritesSucceed()
    {
        var testDbPath = Path.Combine(Path.GetTempPath(), $"macroflow_e2e_anon_{Guid.NewGuid():N}.db");
        try
        {
            // 1. Anonymous / Guest without token: public GETs succeed, mutating endpoints return 401
            await using (var anonFactory = CreateTestFactory(testDbPath, enableTestAuth: false))
            {
                using var anonClient = anonFactory.CreateClient();

                Assert.Equal(HttpStatusCode.OK, (await anonClient.GetAsync("/healthz")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await anonClient.GetAsync("/api/v1/flows?year=2026")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await anonClient.GetAsync("/api/v1/products")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await anonClient.GetAsync("/api/v1/watchlist/rules")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await anonClient.GetAsync("/api/v1/monetary/yield-curves")).StatusCode);

                var unauthCalls = new Func<Task<HttpResponseMessage>>[]
                {
                    () => anonClient.PostAsJsonAsync("/api/v1/flows", new { year = 2026, sectorCode = "SCIENCE", sourceGeoCode = "SG", targetGeoCode = "VN" }),
                    () => anonClient.PostAsJsonAsync("/api/v1/flows/batch", new[] { new { year = 2026, sectorCode = "SCIENCE", sourceGeoCode = "SG", targetGeoCode = "VN" } }),
                    () => anonClient.PostAsJsonAsync("/api/v1/products", new { code = "UNAUTH-PROD", nameVi = "Test", sectorCode = "SCIENCE", subIndustryCode = "SEMICONDUCTOR", actionableOpportunityVi = "Test", summaryVi = "Test" }),
                    () => anonClient.PostAsJsonAsync("/api/v1/watchlist/rules", new { ruleName = "Unauth Rule", assetOrMetricCode = "USD/VND", category = "FX", comparator = "GT", thresholdValue = 25000 }),
                    () => anonClient.PostAsJsonAsync("/api/v1/forecast/recompute", new { geoCode = "VN", scenario = "baseline" }),
                    () => anonClient.PostAsJsonAsync("/api/v1/simulator/shock", new { geoCode = "VN", year = 2026, usdVndChangePct = 5.0 }),
                    () => anonClient.PostAsJsonAsync("/api/v1/monetary/simulate-shift", new { fedShiftBps = 25.0 }),
                    () => anonClient.PostAsJsonAsync("/api/v1/export/table.xlsx", new { title = "Test", columns = new[] { "Col1" }, rows = new[] { new[] { "Val1" } } })
                };

                foreach (var call in unauthCalls)
                {
                    var resp = await call();
                    Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
                }
            }

            // 2. Authenticated Staff/Analyst access succeeds on mutating endpoints; X-Test-Anonymous gets 401
            using var staffClient = _authFixture.Factory.CreateClient();
            staffClient.DefaultRequestHeaders.Add("X-Test-Role", "Staff");

            var shockResp = await staffClient.PostAsJsonAsync("/api/v1/simulator/shock", new
            {
                geoCode = "VN",
                year = 2026,
                usdVndChangePct = 5.0,
                freightSpikePct = 20.0,
                tariffShockPct = 10.0
            });
            Assert.Equal(HttpStatusCode.OK, shockResp.StatusCode);

            using var guestReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/watchlist/evaluate");
            guestReq.Headers.Add("X-Test-Anonymous", "1");
            var guestResp = await staffClient.SendAsync(guestReq);
            Assert.Equal(HttpStatusCode.Unauthorized, guestResp.StatusCode);
        }
        finally
        {
            TryDeleteDb(testDbPath);
        }
    }

    [Fact]
    public async Task MultiStep_MacroFlowCorridor_Product_Watchlist_ForecastRecalc_AndExports_WorkEndToEnd()
    {
        using var client = _authFixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");

        // Step 1: MacroFlow Corridor Create -> Paged Query -> Update -> Batch Upsert -> Delete
        var createCorridorResp = await client.PostAsJsonAsync("/api/v1/flows", new
        {
            year = 2026,
            sectorCode = "SCIENCE",
            sourceGeoCode = "SG",
            targetGeoCode = "VN",
            flowIntensity = 91,
            volumeBillionUsd = 18.4,
            growthRatePct = 14.2,
            directionLabel = "Singapore -> VN AI Data Center E2E",
            narrative = "Kiểm thử luồng đầu tư hạ tầng AI E2E."
        });
        Assert.Equal(HttpStatusCode.OK, createCorridorResp.StatusCode);
        using var corrDoc = JsonDocument.Parse(await createCorridorResp.Content.ReadAsStringAsync());
        var corridorId = corrDoc.RootElement.GetProperty("id").GetInt32();
        Assert.True(corridorId > 0);

        var pagedResp = await client.GetAsync("/api/v1/flows/corridors?year=2026&q=AI%20Data%20Center%20E2E&page=1&pageSize=15");
        Assert.Equal(HttpStatusCode.OK, pagedResp.StatusCode);
        using var pagedDoc = JsonDocument.Parse(await pagedResp.Content.ReadAsStringAsync());
        Assert.True(pagedDoc.RootElement.GetProperty("totalCount").GetInt32() >= 1);

        var updCorridorResp = await client.PutAsJsonAsync($"/api/v1/flows/{corridorId}", new
        {
            year = 2026,
            sectorCode = "SCIENCE",
            sourceGeoCode = "SG",
            targetGeoCode = "VN",
            flowIntensity = 96,
            volumeBillionUsd = 22.8,
            growthRatePct = 16.5,
            directionLabel = "Singapore -> VN AI Data Center V2",
            narrative = "Cập nhật E2E"
        });
        Assert.Equal(HttpStatusCode.OK, updCorridorResp.StatusCode);
        using var updCorrDoc = JsonDocument.Parse(await updCorridorResp.Content.ReadAsStringAsync());
        Assert.Equal(22.8, updCorrDoc.RootElement.GetProperty("volumeBillionUsd").GetDouble());

        var batchResp = await client.PostAsJsonAsync("/api/v1/flows/batch", new[]
        {
            new
            {
                year = 2026,
                sectorCode = "TRANSPORT",
                sourceGeoCode = "CN",
                targetGeoCode = "VN",
                flowIntensity = 89,
                volumeBillionUsd = 31.5,
                growthRatePct = 11.4,
                directionLabel = "Thâm Quyến -> Hải Phòng Smart Port E2E",
                narrative = "Batch upsert E2E"
            }
        });
        Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
        using var batchDoc = JsonDocument.Parse(await batchResp.Content.ReadAsStringAsync());
        Assert.Equal(1, batchDoc.RootElement.GetProperty("count").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/flows/{corridorId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/v1/flows/{corridorId}")).StatusCode);

        // Step 2: Economic Product CRUD lifecycle
        var prodCode = $"E2E-PROD-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var createProdResp = await client.PostAsJsonAsync("/api/v1/products", new
        {
            code = prodCode,
            nameVi = "Cảm biến công nghiệp E2E",
            nameEn = "Industrial IoT Sensor E2E",
            hsCode = "9032.89",
            sectorCode = "SCIENCE",
            subIndustryCode = "SEMICONDUCTOR",
            marketSizeUsdBn = 18.5,
            grossMarginPct = 34.0,
            cagr2026To2036Pct = 17.5,
            actionableOpportunityVi = "Lắp ráp mô-đun cảm biến tại Khu CNC Hòa Lạc.",
            investmentVerdict = "ĐẦU TƯ MẠNH",
            evidenceUrl = "https://www.worldbank.org/en/country/vietnam",
            summaryVi = "Sản phẩm E2E kiểm thử."
        });
        Assert.Equal(HttpStatusCode.Created, createProdResp.StatusCode);

        var updProdResp = await client.PutAsJsonAsync($"/api/v1/products/{prodCode}", new
        {
            code = prodCode,
            nameVi = "Cảm biến công nghiệp E2E V2",
            sectorCode = "SCIENCE",
            subIndustryCode = "SEMICONDUCTOR",
            marketSizeUsdBn = 21.0,
            grossMarginPct = 37.5,
            cagr2026To2036Pct = 19.0,
            actionableOpportunityVi = "Mở rộng xuất khẩu sang EU.",
            evidenceUrl = "https://www.worldbank.org/en/country/vietnam",
            summaryVi = "Cập nhật V2."
        });
        Assert.Equal(HttpStatusCode.OK, updProdResp.StatusCode);
        using var updProdDoc = JsonDocument.Parse(await updProdResp.Content.ReadAsStringAsync());
        Assert.Equal("Cảm biến công nghiệp E2E V2", updProdDoc.RootElement.GetProperty("nameVi").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/products/{prodCode}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/products/{prodCode}")).StatusCode);

        // Step 3: Watchlist Rule Create -> Evaluate -> Acknowledge Alert -> Toggle -> Delete
        var ruleCode = $"E2E-WATCH-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var createRuleResp = await client.PostAsJsonAsync("/api/v1/watchlist/rules", new
        {
            ruleCode,
            ruleName = "Cảnh báo USD/VND E2E vượt 1000",
            assetOrMetricCode = "USD/VND",
            category = "FX",
            comparator = "GT",
            thresholdValue = 1000.0,
            unit = "VND",
            severity = "Critical",
            isEnabled = true
        });
        Assert.Equal(HttpStatusCode.OK, createRuleResp.StatusCode);
        using var ruleDoc = JsonDocument.Parse(await createRuleResp.Content.ReadAsStringAsync());
        var ruleId = ruleDoc.RootElement.GetProperty("id").GetInt32();

        var evalResp = await client.PostAsync("/api/v1/watchlist/evaluate", null);
        Assert.Equal(HttpStatusCode.OK, evalResp.StatusCode);
        using var evalDoc = JsonDocument.Parse(await evalResp.Content.ReadAsStringAsync());
        Assert.True(evalDoc.RootElement.GetProperty("triggeredCount").GetInt32() >= 1);

        var alertsResp = await client.GetAsync("/api/v1/watchlist/alerts?page=1&pageSize=15");
        Assert.Equal(HttpStatusCode.OK, alertsResp.StatusCode);
        using var alertsDoc = JsonDocument.Parse(await alertsResp.Content.ReadAsStringAsync());
        var matchingAlert = alertsDoc.RootElement.GetProperty("items").EnumerateArray()
            .First(a => a.GetProperty("ruleCode").GetString() == ruleCode);
        var alertId = matchingAlert.GetProperty("id").GetInt32();

        var ackResp = await client.PostAsync($"/api/v1/watchlist/alerts/{alertId}/ack", null);
        Assert.Equal(HttpStatusCode.OK, ackResp.StatusCode);

        var toggleResp = await client.PostAsync($"/api/v1/watchlist/rules/{ruleId}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleResp.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/watchlist/rules/{ruleId}")).StatusCode);

        // Step 4: Forecast Recompute + Simulator + Monetary Policy Shift
        var recomputeResp = await client.PostAsJsonAsync("/api/v1/forecast/recompute", new
        {
            geoCode = "VN",
            scenario = "optimistic"
        });
        Assert.Equal(HttpStatusCode.OK, recomputeResp.StatusCode);
        using var recDoc = JsonDocument.Parse(await recomputeResp.Content.ReadAsStringAsync());
        Assert.Equal(90, recDoc.RootElement.GetProperty("updatedRecords").GetInt32());

        var shiftResp = await client.PostAsJsonAsync("/api/v1/monetary/simulate-shift", new
        {
            fedShiftBps = -50.0,
            sbvShiftBps = -25.0,
            inflationSurprisePct = -0.3,
            targetGeoCode = "VN"
        });
        Assert.Equal(HttpStatusCode.OK, shiftResp.StatusCode);

        // Step 5: Binary Exports (.xlsx PK & .pdf %PDF-)
        var macroXlsxResp = await client.GetAsync("/api/v1/export/macro.xlsx");
        Assert.Equal(HttpStatusCode.OK, macroXlsxResp.StatusCode);
        var macroXlsxBytes = await macroXlsxResp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', macroXlsxBytes[0]);
        Assert.Equal((byte)'K', macroXlsxBytes[1]);
        using (var ms = new MemoryStream(macroXlsxBytes))
        using (var wb = new XLWorkbook(ms))
        {
            Assert.True(wb.Worksheets.Contains("9 Ngành Vĩ mô"));
        }

        var tableXlsxResp = await client.PostAsJsonAsync("/api/v1/export/table.xlsx", new
        {
            title = "Báo cáo E2E MacroFlowAtlas",
            fileName = "macro-e2e",
            columns = new[] { "Địa bàn", "Kịch bản", "Bản ghi" },
            rows = new[] { new object?[] { "VN", "optimistic", 90 } }
        });
        Assert.Equal(HttpStatusCode.OK, tableXlsxResp.StatusCode);
        var tableXlsxBytes = await tableXlsxResp.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', tableXlsxBytes[0]);
        Assert.Equal((byte)'K', tableXlsxBytes[1]);

        var macroPdfResp = await client.GetAsync("/api/v1/export/macro.pdf");
        Assert.Equal(HttpStatusCode.OK, macroPdfResp.StatusCode);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(await macroPdfResp.Content.ReadAsByteArrayAsync(), 0, 5));

        var tablePdfResp = await client.PostAsJsonAsync("/api/v1/export/table.pdf", new
        {
            title = "Báo cáo PDF E2E",
            fileName = "macro-e2e",
            columns = new[] { "Địa bàn", "Kịch bản" },
            rows = new[] { new object?[] { "VN", "optimistic" } }
        });
        Assert.Equal(HttpStatusCode.OK, tablePdfResp.StatusCode);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(await tablePdfResp.Content.ReadAsByteArrayAsync(), 0, 5));
    }

    [Fact]
    public async Task InvalidPayloadsAndMissingEntities_ReturnExpected400And404()
    {
        using var client = _authFixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");

        // Empty corridor source/target -> 400
        var badCorridorResp = await client.PostAsJsonAsync("/api/v1/flows", new
        {
            year = 2026,
            sectorCode = "SCIENCE",
            sourceGeoCode = "",
            targetGeoCode = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, badCorridorResp.StatusCode);

        // Empty batch -> 400
        var badBatchResp = await client.PostAsJsonAsync("/api/v1/flows/batch", Array.Empty<object>());
        Assert.Equal(HttpStatusCode.BadRequest, badBatchResp.StatusCode);

        // Unsafe javascript: evidenceUrl -> 400
        var badProdUrlResp = await client.PostAsJsonAsync("/api/v1/products", new
        {
            code = "BAD-PROD-URL",
            nameVi = "Bad Product",
            sectorCode = "SCIENCE",
            subIndustryCode = "SEMICONDUCTOR",
            actionableOpportunityVi = "Test",
            evidenceUrl = "javascript:alert(1)",
            summaryVi = "Test"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badProdUrlResp.StatusCode);

        // Empty knowledge analyze-text -> 400
        var badAnalyzeResp = await client.PostAsJsonAsync("/api/v1/knowledge/analyze-text", new
        {
            title = "Empty",
            content = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, badAnalyzeResp.StatusCode);

        // Empty table export columns -> 400
        var badExportResp = await client.PostAsJsonAsync("/api/v1/export/table.xlsx", new
        {
            title = "Empty",
            columns = Array.Empty<string>(),
            rows = Array.Empty<string[]>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, badExportResp.StatusCode);

        // Nonexistent resources -> 404
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/products/NONEXISTENT-CODE-999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/v1/products/NONEXISTENT-CODE-999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/v1/flows/999999", new { year = 2026, sectorCode = "SCIENCE", sourceGeoCode = "SG", targetGeoCode = "VN" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/v1/flows/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/v1/watchlist/rules/999999")).StatusCode);
    }

    [Fact]
    public async Task Copilot_IsClosedToGuests_ReadOnlyRoleCannotWrite_AndAnalystStillWorks()
    {
        using var client = _authFixture.Factory.CreateClient();
        const string write = "Thêm cảnh báo Watchlist tỷ giá CNY/VND vượt 3600 VND";
        const string read = "Xem đường cong lợi suất và lãi suất NHTW 10 nền kinh tế (Fed, SBV, ECB, BOJ)";
        async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? message, params (string Name, string Value)[] headers)
        {
            using var req = new HttpRequestMessage(method, "/api/v1/copilot/" + path);
            foreach (var (name, value) in headers) req.Headers.Add(name, value);
            if (message is not null) req.Content = JsonContent.Create(new { message, role = "Admin" });
            return await client.SendAsync(req);
        }

        // Vai tự khai trong header không được tính.
        foreach (var claimed in new[] { new[] { ("X-Test-Anonymous", "1") }, new[] { ("X-Test-Anonymous", "1"), ("X-Copilot-Role", "Admin"), ("X-Copilot-User", "macro-test-operator") } })
        {
            foreach (var (method, path, message) in new[]
            {
                (HttpMethod.Post, "chat", read), (HttpMethod.Post, "chat", write), (HttpMethod.Post, "confirm/x", null),
                (HttpMethod.Post, "cancel/x", null), (HttpMethod.Get, "apis", null), (HttpMethod.Get, "history", null), (HttpMethod.Get, "audit", (string?)null)
            })
            {
                using var denied = await Send(method, path, message, claimed);
                Assert.True(denied.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} trả {denied.StatusCode} cho khách");
            }

            using var meta = await Send(HttpMethod.Get, "meta", null, claimed);
            using var doc = JsonDocument.Parse(await meta.Content.ReadAsStringAsync());
            Assert.False(doc.RootElement.GetProperty("authenticated").GetBoolean());
            Assert.Equal(0, doc.RootElement.GetProperty("allowedTools").GetArrayLength());
        }

        using (var viewer = await Send(HttpMethod.Post, "chat", write, ("X-Test-Role", "Viewer"))) Assert.Equal(HttpStatusCode.Forbidden, viewer.StatusCode);
        using (var analyst = await Send(HttpMethod.Post, "chat", read, ("X-Test-Role", "MacroAnalyst")))
        {
            Assert.Equal(HttpStatusCode.OK, analyst.StatusCode);
            using var doc = JsonDocument.Parse(await analyst.Content.ReadAsStringAsync());
            Assert.Equal("get_yield_curve_and_central_bank_rates", doc.RootElement.GetProperty("toolExecuted").GetString());
        }
    }

    [Fact]
    public async Task OutsideAccounts_CanReadPublicFigures_ButCannotWriteOrSeeRecipients()
    {
        using var client = _authFixture.Factory.CreateClient();
        foreach (var url in new[] { "/api/v1/bi/pulses", "/api/v1/bi/digests", "/api/v1/bi/alert-rules", "/api/v1/bi/alert-history", "/api/v1/scanner/logs" })
        {
            using var anon = new HttpRequestMessage(HttpMethod.Get, url);
            anon.Headers.Add("X-Test-Anonymous", "1");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anon)).StatusCode);
        }

        client.DefaultRequestHeaders.Add("X-Test-Role", "Dealer");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/flows/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/bi/pulses")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/v1/flows/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/watchlist/evaluate", new { })).StatusCode);
    }

    internal static void TryDeleteDb(string testDbPath)
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(testDbPath))
        {
            try { File.Delete(testDbPath); } catch { /* best-effort temp db cleanup */ }
        }
    }
}
