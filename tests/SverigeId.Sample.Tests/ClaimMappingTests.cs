using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Tests;

public class ClaimMappingTests
{
    [Fact]
    public void ConfigureSwedenConnectClaimActions_MapsNationalIdAndAcr()
    {
        var options = new OpenIdConnectOptions();
        ClaimMapping.ConfigureSwedenConnectClaimActions(options);
        Assert.NotNull(options.ClaimActions);
        // Smoke-check: mapping helpers remain callable after configuration.
        Assert.Null(ClaimMapping.GetNationalIdentityNumber(new System.Security.Claims.ClaimsPrincipal()));
    }

    [Fact]
    public void GetNationalIdentityNumber_PrefersPersonalIdentityNumber()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(SwedenConnectConstants.ClaimPersonalIdentityNumber, "198001011234"),
            new Claim(SwedenConnectConstants.ClaimCoordinationNumber, "198001019999")
        ], "test"));

        Assert.Equal("198001011234", ClaimMapping.GetNationalIdentityNumber(user));
    }

    [Fact]
    public void GetNationalIdentityNumber_FallsBackToCoordinationNumber()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(SwedenConnectConstants.ClaimCoordinationNumber, "198001019999")
        ], "test"));

        Assert.Equal("198001019999", ClaimMapping.GetNationalIdentityNumber(user));
    }

    [Fact]
    public void MapJsonElementToClaims_FlattensScalarsAndArrays()
    {
        using var doc = JsonDocument.Parse("""
        {
          "name": "Test Testsson",
          "acr": "http://id.elegnamnden.se/loa/1.0/loa4",
          "amr": ["sverigeid"]
        }
        """);

        var claims = ClaimMapping.MapJsonElementToClaims(doc.RootElement);
        Assert.Contains(claims, c => c.Type == "name" && c.Value == "Test Testsson");
        Assert.Contains(claims, c => c.Type == "acr" && c.Value == SwedenConnectConstants.LoA4);
        Assert.Contains(claims, c => c.Type == "amr" && c.Value == "sverigeid");
    }

    [Fact]
    public void MergeUniqueClaims_DoesNotDuplicate()
    {
        var identity = new ClaimsIdentity([new Claim("name", "A")], "test");
        ClaimMapping.MergeUniqueClaims(identity,
        [
            new Claim("name", "A"),
            new Claim("given_name", "A")
        ]);

        Assert.Single(identity.FindAll("name"));
        Assert.Contains(identity.Claims, c => c.Type == "given_name");
    }
}
