using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MacroFlowAtlas.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VinaCore.Core.Pdf;
using Xunit;

namespace MacroFlowAtlas.Tests;

public class CopilotAndConsentTests
{
    private static WebApplicationFactory<Program> CreateTestFactory(string testDbPath)
        => new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={testDbPath}");
                builder.UseSetting("ENABLE_AUTO_SCAN", "false");
            });

    [Fact]
    public async Task CachedRead_StaysReadable_WhenTheBrowserAcceptsCompression()
    {
        var testDbPath = Path.Combine(Path.GetTempPath(), $"macroflow_gzip_{Guid.NewGuid():N}.db");
        await using var factory = CreateTestFactory(testDbPath);
        using var client = factory.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/flows/overview?year=2026");
            req.Headers.TryAddWithoutValidation("Accept-Encoding", i == 2 ? "identity" : "gzip");
            using var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            Stream body = await resp.Content.ReadAsStreamAsync();
            if (resp.Content.Headers.ContentEncoding.Contains("gzip")) body = new System.IO.Compression.GZipStream(body, System.IO.Compression.CompressionMode.Decompress);
            using var doc = await JsonDocument.ParseAsync(body);
            Assert.True(doc.RootElement.TryGetProperty("corridors", out _));
        }
    }

    [Fact]
    public async Task MacroFlowAtlas_Copilot4Tools_ConfirmCard_Rbac_VinaConsent_AndPdfCooperation()
    {
        var testDbPath = Path.Combine(Path.GetTempPath(), $"macroflow_copilot_{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = CreateTestFactory(testDbPath);
            using var client = factory.CreateClient();

            // 1. VinaConsentEndpoints (/api/v1/consent/*) wired cleanly via UseVinaCorePlatform
            var policyResp = await client.GetAsync("/api/v1/consent/policy");
            Assert.Equal(HttpStatusCode.OK, policyResp.StatusCode);

            // Đồng thuận chỉ mở cho chính chủ đã đăng nhập.
            await using var ownerFactory = DomainWorkflowE2ETests.CreateTestFactory(testDbPath);
            using var owner = ownerFactory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/consent/me?email=analyst%40macroflowatlas.test")).StatusCode);

            var rejectResp = await owner.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                email = "analyst@macroflowatlas.test",
                fullName = "Chuyên viên Vĩ mô",
                consentProfileAndLogin = false,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.BadRequest, rejectResp.StatusCode);

            var acceptResp = await owner.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                email = "analyst@macroflowatlas.test",
                fullName = "Chuyên viên Vĩ mô",
                role = "MacroAnalyst",
                consentProfileAndLogin = true,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.OK, acceptResp.StatusCode);

            var meResp = await owner.GetFromJsonAsync<JsonElement>("/api/v1/consent/me?email=analyst%40macroflowatlas.test");
            Assert.True(meResp.GetProperty("hasAcceptedTier1").GetBoolean());
            Assert.True(meResp.GetProperty("hasAcceptedTier2").GetBoolean());

            var revokeT2 = await owner.PostAsJsonAsync("/api/v1/consent/revoke", new
            {
                email = "analyst@macroflowatlas.test",
                revokeTier2Only = true
            });
            Assert.Equal(HttpStatusCode.OK, revokeT2.StatusCode);
            var afterRevokeT2 = await owner.GetFromJsonAsync<JsonElement>("/api/v1/consent/me?email=analyst%40macroflowatlas.test");
            Assert.True(afterRevokeT2.GetProperty("hasAcceptedTier1").GetBoolean());
            Assert.False(afterRevokeT2.GetProperty("hasAcceptedTier2").GetBoolean());

            var exportResp = await owner.GetAsync("/api/v1/consent/export?email=analyst%40macroflowatlas.test&download=1");
            Assert.Equal(HttpStatusCode.OK, exportResp.StatusCode);
            Assert.Equal("application/json", exportResp.Content.Headers.ContentType?.MediaType);

            // 2. MacroCopilot /api/v1/copilot/meta exposes 4 tools
            var metaResp = await owner.GetAsync("/api/v1/copilot/meta");
            Assert.Equal(HttpStatusCode.OK, metaResp.StatusCode);
            using var metaDoc = JsonDocument.Parse(await metaResp.Content.ReadAsStringAsync());
            Assert.Equal("MacroCopilot", metaDoc.RootElement.GetProperty("persona").GetProperty("botName").GetString());
            Assert.Equal(4, metaDoc.RootElement.GetProperty("allowedTools").GetArrayLength());

            // 3. All 3 ReadOnly macro tools execute against real DB / Services
            var readCases = new[]
            {
                ("get_yield_curve_and_central_bank_rates", "Xem đường cong lợi suất và lãi suất NHTW 10 nền kinh tế (Fed, SBV, ECB, BOJ)"),
                ("list_macro_capital_flow_signals", "Liệt kê tín hiệu dòng vốn vĩ mô, tỷ giá FX và tin tức Live mới nhất"),
                ("run_macro_shock_simulation", "Mô phỏng cú sốc vĩ mô VN khi USD/VND +5%, cước biển +30%, thuế quan +15%")
            };

            foreach (var (expectedTool, prompt) in readCases)
            {
                var chatResp = await owner.PostAsJsonAsync("/api/v1/copilot/chat", new { message = prompt });
                Assert.Equal(HttpStatusCode.OK, chatResp.StatusCode);
                using var doc = JsonDocument.Parse(await chatResp.Content.ReadAsStringAsync());
                Assert.Equal(expectedTool, doc.RootElement.GetProperty("toolExecuted").GetString());
                Assert.True(doc.RootElement.GetProperty("table").GetProperty("rows").GetArrayLength() >= 1);
            }

            // 4. Mutating tool add_watchlist_alert_draft -> Confirm Card -> Persist Rule to DB
            var alertDraftResp = await owner.PostAsJsonAsync("/api/v1/copilot/chat", new
            {
                message = "Thêm cảnh báo Watchlist tỷ giá CNY/VND vượt 3600 VND"
            });
            Assert.Equal(HttpStatusCode.OK, alertDraftResp.StatusCode);
            using var draftDoc = JsonDocument.Parse(await alertDraftResp.Content.ReadAsStringAsync());
            var pending = draftDoc.RootElement.GetProperty("pendingAction");
            var actionId = pending.GetProperty("actionId").GetString()!;
            Assert.Equal("add_watchlist_alert_draft", pending.GetProperty("toolName").GetString());

            var confirmResp = await owner.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
            Assert.Equal(HttpStatusCode.OK, confirmResp.StatusCode);
            using var confDoc = JsonDocument.Parse(await confirmResp.Content.ReadAsStringAsync());
            var ruleCode = confDoc.RootElement.GetProperty("entityCode").GetString();
            Assert.False(string.IsNullOrWhiteSpace(ruleCode));
            Assert.StartsWith("WATCH-", ruleCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var savedRule = await db.MacroWatchAlertRules.AsNoTracking().FirstOrDefaultAsync(r => r.RuleCode == ruleCode);
                Assert.NotNull(savedRule);
                Assert.Equal("CNY/VND", savedRule!.AssetOrMetricCode);
                Assert.Equal(3600d, savedRule.ThresholdValue);
            }

            // 5. RBAC Enforcement for Guest role (VinaCore auth-guard returns 401 Unauthorized + blockedByRbac=true)
            using var guestReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/copilot/chat")
            {
                Content = JsonContent.Create(new { message = "Thêm cảnh báo Watchlist tỷ giá CNY/VND vượt 3600 VND" })
            };
            var guestResp = await client.SendAsync(guestReq);
            Assert.True(
                guestResp.StatusCode == HttpStatusCode.Unauthorized || guestResp.StatusCode == HttpStatusCode.Forbidden,
                $"Expected 401 or 403 for Guest role, got {guestResp.StatusCode}");
            using var gDoc = JsonDocument.Parse(await guestResp.Content.ReadAsStringAsync());
            Assert.True(gDoc.RootElement.GetProperty("blockedByRbac").GetBoolean());

            // 6. FontResolver cooperation between VinaPdfWriter and MacroExportService PdfLayoutWriter
            var vPdf = VinaPdfWriter.Generate(new VinaPdfDocumentRequest
            {
                Title = "Kiểm định Font Unicode MacroFlowAtlas",
                SystemName = "MacroFlowAtlas",
                Columns = [new VinaPdfColumn("Khu vực"), new VinaPdfColumn("Lãi suất", AlignRight: true)],
                Rows = [["Việt Nam (SBV)", "4.50%"]]
            });
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(vPdf, 0, 5));

            var macroPdf = await client.GetAsync("/api/v1/export/macro.pdf");
            Assert.Equal(HttpStatusCode.OK, macroPdf.StatusCode);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(await macroPdf.Content.ReadAsByteArrayAsync(), 0, 5));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(testDbPath)) File.Delete(testDbPath);
        }
    }
}
