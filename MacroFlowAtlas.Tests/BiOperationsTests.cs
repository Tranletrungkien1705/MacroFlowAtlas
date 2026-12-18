using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MacroFlowAtlas.Data;
using MacroFlowAtlas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MacroFlowAtlas.Tests;

public class BiOperationsTests : IClassFixture<MacroFlowAuthFixture>
{
    private readonly MacroFlowAuthFixture _authFixture;

    public BiOperationsTests(MacroFlowAuthFixture authFixture)
    {
        _authFixture = authFixture;
    }

    [Fact]
    public async Task ScheduledPulseAndThresholdAlerts_CreateSendTestAndWorkerEvaluatesCleanly()
    {
        using var client = _authFixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");

        // 1. Auth gate check: unauthenticated POST fails with 401
        using (var anonReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/bi/pulses"))
        {
            anonReq.Headers.Add("X-Test-Anonymous", "1");
            anonReq.Content = JsonContent.Create(new { name = "Anon Pulse", channel = "Email", recipient = "a@b.vn", frequency = "DAILY_0800" });
            var anonResp = await client.SendAsync(anonReq);
            Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);
        }

        // 2. Seeded pulses overview
        var overviewResp = await client.GetAsync("/api/v1/bi/pulses");
        Assert.Equal(HttpStatusCode.OK, overviewResp.StatusCode);
        var overview = await overviewResp.Content.ReadFromJsonAsync<BiPulsesOverviewDto>();
        Assert.NotNull(overview);
        Assert.True(overview!.Subscriptions.Count >= 3);
        Assert.NotEmpty(overview.RecentDigests);

        // 3. Create Pulse Subscription -> Verify PulseSchedule Cron resolved -> Send Test Digest
        var createPulseResp = await client.PostAsJsonAsync("/api/v1/bi/pulses", new UpsertPulseSubscriptionRequest
        {
            Code = $"PULSE-TEST-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            Name = "Cảnh báo Tỷ giá Sáng Test",
            Channel = "Telegram",
            Recipient = "@macroflow_test",
            Frequency = "WEEKLY_MON_0800",
            GeoScope = "VN",
            IncludedMetricsCsv = "USD/VND,CNY/VND",
            IsEnabled = true
        });
        Assert.Equal(HttpStatusCode.OK, createPulseResp.StatusCode);
        var createdPulse = await createPulseResp.Content.ReadFromJsonAsync<ReportPulseSubscription>();
        Assert.NotNull(createdPulse);
        Assert.Equal("0 8 * * 1", createdPulse!.CronExpression);

        var sendTestResp = await client.PostAsync($"/api/v1/bi/pulses/{createdPulse.Id}/send-test", null);
        Assert.Equal(HttpStatusCode.OK, sendTestResp.StatusCode);
        var testResult = await sendTestResp.Content.ReadFromJsonAsync<PulseSendTestResponse>();
        Assert.NotNull(testResult);
        Assert.True(testResult!.Digest.IsTest);
        Assert.Equal("TestSent", testResult.Digest.DeliveryStatus);
        Assert.Contains("KIỂM THỬ", testResult.Digest.DigestHeadline);

        // 4. Create ThresholdAlertRule -> Run AlertEvaluationWorker -> Verify AlertHistoryLog
        var ruleCode = $"BI-RULE-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var createRuleResp = await client.PostAsJsonAsync("/api/v1/bi/alert-rules", new UpsertThresholdAlertRuleRequest
        {
            RuleCode = ruleCode,
            RuleName = "Ngưỡng BI CNY/VND > 3300",
            AssetOrMetricCode = "CNY/VND",
            Category = "FX",
            Comparator = "GT",
            ThresholdValue = 3300,
            Unit = "VND",
            Severity = "Critical",
            IsEnabled = true
        });
        Assert.Equal(HttpStatusCode.OK, createRuleResp.StatusCode);
        var createdRule = await createRuleResp.Content.ReadFromJsonAsync<ThresholdAlertRule>();
        Assert.NotNull(createdRule);

        var evalResp = await client.PostAsync("/api/v1/bi/alert-rules/evaluate", null);
        Assert.Equal(HttpStatusCode.OK, evalResp.StatusCode);
        using var evalDoc = JsonDocument.Parse(await evalResp.Content.ReadAsStringAsync());
        Assert.True(evalDoc.RootElement.GetProperty("evaluatedRulesCount").GetInt32() >= 1);
        Assert.True(evalDoc.RootElement.GetProperty("triggeredAlertsCount").GetInt32() >= 1);

        var historyResp = await client.GetAsync("/api/v1/bi/alert-history?page=1&pageSize=15");
        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var history = await historyResp.Content.ReadFromJsonAsync<MacroPagedResponseDto<MacroTriggeredAlert>>();
        Assert.NotNull(history);
        Assert.Contains(history!.Items, a => a.RuleCode == ruleCode);

        // Cleanup created pulse & rule
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/bi/pulses/{createdPulse.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/watchlist/rules/{createdRule!.Id}")).StatusCode);
    }

    [Fact]
    public async Task BulkActionEndpoint_HandlesRulesAlertsAndCorridorsBatchMutations()
    {
        using var client = _authFixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");

        // Create 2 temporary rules
        var r1 = await (await client.PostAsJsonAsync("/api/v1/watchlist/rules", new UpsertWatchAlertRuleRequest
        {
            RuleCode = $"BULK-R1-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            RuleName = "Bulk Test Rule 1",
            AssetOrMetricCode = "USD/VND",
            Category = "FX",
            Comparator = "GT",
            ThresholdValue = 24000,
            Severity = "Warning",
            IsEnabled = true
        })).Content.ReadFromJsonAsync<MacroWatchAlertRule>();

        var r2 = await (await client.PostAsJsonAsync("/api/v1/watchlist/rules", new UpsertWatchAlertRuleRequest
        {
            RuleCode = $"BULK-R2-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            RuleName = "Bulk Test Rule 2",
            AssetOrMetricCode = "CNY/VND",
            Category = "FX",
            Comparator = "GT",
            ThresholdValue = 3200,
            Severity = "Info",
            IsEnabled = true
        })).Content.ReadFromJsonAsync<MacroWatchAlertRule>();

        Assert.NotNull(r1);
        Assert.NotNull(r2);

        // Bulk Disable + 1 non-existent ID
        var disableResp = await client.PostAsJsonAsync("/api/v1/watchlist/bulk-action", new
        {
            target = "rules",
            action = "Disable",
            ids = new[] { r1!.Id, r2!.Id, 999888 }
        });
        Assert.Equal(HttpStatusCode.OK, disableResp.StatusCode);
        var disableResult = await disableResp.Content.ReadFromJsonAsync<BatchMutationResult>();
        Assert.NotNull(disableResult);
        Assert.Equal(3, disableResult!.RequestedCount);
        Assert.Equal(2, disableResult.SucceededCount);
        Assert.Equal(1, disableResult.SkippedCount);
        Assert.Contains(999888, disableResult.SkippedIds);

        // Bulk SetSeverity -> Critical
        var sevResp = await client.PostAsJsonAsync("/api/v1/watchlist/bulk-action", new
        {
            target = "rules",
            action = "SetSeverity",
            ids = new[] { r1.Id, r2.Id },
            severity = "Critical"
        });
        Assert.Equal(HttpStatusCode.OK, sevResp.StatusCode);
        var sevResult = await sevResp.Content.ReadFromJsonAsync<BatchMutationResult>();
        Assert.Equal(2, sevResult!.SucceededCount);

        // Evaluate rules, then bulk Acknowledge triggered alerts
        await client.PostAsync("/api/v1/watchlist/evaluate", null);
        var alerts = await (await client.GetAsync("/api/v1/watchlist/alerts?page=1&pageSize=15")).Content
            .ReadFromJsonAsync<MacroPagedResponseDto<MacroTriggeredAlert>>();
        var unackedIds = alerts!.Items.Where(a => !a.IsAcknowledged).Select(a => a.Id).Take(3).ToList();
        if (unackedIds.Count > 0)
        {
            var ackResp = await client.PostAsJsonAsync("/api/v1/watchlist/bulk-action", new
            {
                target = "alerts",
                action = "Acknowledge",
                ids = unackedIds
            });
            Assert.Equal(HttpStatusCode.OK, ackResp.StatusCode);
            var ackResult = await ackResp.Content.ReadFromJsonAsync<BatchMutationResult>();
            Assert.Equal(unackedIds.Count, ackResult!.SucceededCount);
        }

        // Bulk Delete created rules
        var delResp = await client.PostAsJsonAsync("/api/v1/watchlist/bulk-action", new
        {
            target = "rules",
            action = "Delete",
            ids = new[] { r1.Id, r2.Id }
        });
        Assert.Equal(HttpStatusCode.OK, delResp.StatusCode);
        var delResult = await delResp.Content.ReadFromJsonAsync<BatchMutationResult>();
        Assert.Equal(2, delResult!.SucceededCount);
    }

    [Fact]
    public async Task CrossDrilldown_SavedViews_AndExpiringHmacSnapshots_WorkEndToEnd()
    {
        using var client = _authFixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");

        // 1. Cross-filter Drilldown across flows, sector GDP, and products
        var flowDrillResp = await client.GetAsync("/api/v1/bi/drilldown?metric=flow_volume&dimension=sector&value=SERVICES&year=2026");
        Assert.Equal(HttpStatusCode.OK, flowDrillResp.StatusCode);
        var flowDrill = await flowDrillResp.Content.ReadFromJsonAsync<DrilldownResultDto>();
        Assert.NotNull(flowDrill);
        Assert.True(flowDrill!.TotalCount > 0);
        Assert.True(flowDrill.AggregateValue > 0);
        Assert.NotEmpty(flowDrill.Breadcrumb);

        var prodDrillResp = await client.GetAsync("/api/v1/bi/drilldown?metric=margin&dimension=sector&value=SCIENCE&year=2026");
        Assert.Equal(HttpStatusCode.OK, prodDrillResp.StatusCode);
        var prodDrill = await prodDrillResp.Content.ReadFromJsonAsync<DrilldownResultDto>();
        Assert.NotNull(prodDrill);
        Assert.True(prodDrill!.TotalCount > 0);

        // 2. /api/v1/views CRUD lifecycle
        var viewResp = await client.PostAsJsonAsync("/api/v1/views", new
        {
            appCode = "macroflowatlas",
            screenKey = "workspace:corridors",
            name = "Góc nhìn Dịch vụ VN 2026",
            filtersJson = "{\"sector\":\"SERVICES\",\"geoCode\":\"VN\",\"year\":2026}",
            isPinned = true
        });
        Assert.Equal(HttpStatusCode.OK, viewResp.StatusCode);
        using var viewDoc = JsonDocument.Parse(await viewResp.Content.ReadAsStringAsync());
        var viewId = viewDoc.RootElement.GetProperty("id").GetString();
        Assert.False(string.IsNullOrWhiteSpace(viewId));

        var listViewsResp = await client.GetAsync("/api/v1/views?appCode=macroflowatlas&screenKey=workspace:corridors");
        Assert.Equal(HttpStatusCode.OK, listViewsResp.StatusCode);
        var listViewsText = await listViewsResp.Content.ReadAsStringAsync();
        Assert.Contains("Góc nhìn Dịch vụ VN 2026", listViewsText);

        var delViewResp = await client.DeleteAsync($"/api/v1/views/{Uri.EscapeDataString(viewId!)}");
        Assert.Equal(HttpStatusCode.OK, delViewResp.StatusCode);

        // 3. HMAC-Signed Expiring Snapshot Share -> Public Anonymous Read -> Tamper Reject -> Expiry Reject
        var snapCreateResp = await client.PostAsJsonAsync("/api/v1/bi/snapshots", new CreateSnapshotShareRequest
        {
            Title = "Snapshot Dịch chuyển VN 2026",
            ScreenKey = "workspace:yearly-shift",
            FiltersJson = "{\"geoCode\":\"VN\",\"year\":2026}",
            PayloadJson = "{\"servicesGrowth\":7.4}",
            ExpiresInHours = 24
        });
        Assert.Equal(HttpStatusCode.OK, snapCreateResp.StatusCode);
        var snapCreated = await snapCreateResp.Content.ReadFromJsonAsync<SnapshotShareResponseDto>();
        Assert.NotNull(snapCreated);
        Assert.Contains(".", snapCreated!.Token);

        // Public anonymous GET succeeds with 200 OK
        using (var pubReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/bi/snapshots/{Uri.EscapeDataString(snapCreated.Token)}"))
        {
            pubReq.Headers.Add("X-Test-Anonymous", "1");
            var pubResp = await client.SendAsync(pubReq);
            Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);
            var pubData = await pubResp.Content.ReadFromJsonAsync<SnapshotShareResponseDto>();
            Assert.NotNull(pubData);
            Assert.Equal("Snapshot Dịch chuyển VN 2026", pubData!.Title);
            Assert.True(pubData.AccessCount >= 1);
        }

        // Tampered HMAC token rejected with 401
        var tamperedToken = snapCreated.Token[..^4] + "AAAA";
        var tamperResp = await client.GetAsync($"/api/v1/bi/snapshots/{Uri.EscapeDataString(tamperedToken)}");
        Assert.Equal(HttpStatusCode.Unauthorized, tamperResp.StatusCode);

        // Expired token rejected with 410 Gone
        using var scope = _authFixture.Factory.Services.CreateScope();
        var signer = scope.ServiceProvider.GetRequiredService<PublicSnapshotToken>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expiredId = $"snap_{Guid.NewGuid():N}";
        var expiredAt = DateTime.UtcNow.AddMinutes(-10);
        db.BiSnapshotShares.Add(new SnapshotShare
        {
            TokenId = expiredId,
            Title = "Expired Snapshot",
            ScreenKey = "workspace",
            CreatedAtUtc = expiredAt.AddHours(-1),
            ExpiresAtUtc = expiredAt
        });
        await db.SaveChangesAsync();

        var expiredToken = signer.MintToken(expiredId, expiredAt);
        var expiredResp = await client.GetAsync($"/api/v1/bi/snapshots/{Uri.EscapeDataString(expiredToken)}");
        Assert.Equal(HttpStatusCode.Gone, expiredResp.StatusCode);
    }
}
