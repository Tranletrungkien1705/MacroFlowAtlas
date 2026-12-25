using System.Security.Claims;
using MacroFlowAtlas.Services;
using Xunit;

namespace MacroFlowAtlas.Tests;

public class AccessRulesTests
{
    [Theory]
    [InlineData("Dealer", null, true)]
    [InlineData("service", null, true)]
    [InlineData("VaiLa", null, true)]
    [InlineData("User", "CHUA-GAN", true)]
    [InlineData("User", "ACME", false)]
    [InlineData("PortfolioManager", null, false)]
    [InlineData("Dealer,Admin", null, false)]
    public void UnknownRoles_AndUnassignedAccounts_AreExternal(string role, string? tenant, bool external)
    {
        var id = new ClaimsIdentity([new("role", role)], "test");
        if (tenant != null) id.AddClaim(new("tenant", tenant));
        Assert.Equal(external, AccessRules.IsExternal(new(id)));
        Assert.Equal(external ? 403 : null, AccessRules.Block(new(id), "GET", "/api/v1/bi/digests"));
        Assert.Null(AccessRules.Block(new(id), "GET", "/api/v1/flows"));
    }
}
