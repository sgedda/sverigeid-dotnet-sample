using System.Security.Claims;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Tests;

public class AcrAssuranceTests
{
    [Fact]
    public void EnsureRequiredAcr_AcceptsLoA4()
    {
        var principal = PrincipalWithAcr(SwedenConnectConstants.LoA4);
        AcrAssurance.EnsureRequiredAcr(principal, SwedenConnectConstants.LoA4);
    }

    [Fact]
    public void EnsureRequiredAcr_RejectsMissingAcr()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "abc")], "test"));
        var ex = Assert.Throws<InvalidOperationException>(() =>
            AcrAssurance.EnsureRequiredAcr(principal, SwedenConnectConstants.LoA4));
        Assert.Contains("Insufficient assurance level", ex.Message);
    }

    [Fact]
    public void EnsureRequiredAcr_RejectsLowerLoa()
    {
        var principal = PrincipalWithAcr("http://id.elegnamnden.se/loa/1.0/loa3");
        Assert.Throws<InvalidOperationException>(() =>
            AcrAssurance.EnsureRequiredAcr(principal, SwedenConnectConstants.LoA4));
    }

    [Theory]
    [InlineData(SwedenConnectConstants.LoA4, true)]
    [InlineData("http://id.elegnamnden.se/loa/1.0/loa3", false)]
    [InlineData(null, false)]
    public void IsLoA4_MatchesExactUri(string? acr, bool expected)
    {
        Assert.Equal(expected, AcrAssurance.IsLoA4(acr));
    }

    private static ClaimsPrincipal PrincipalWithAcr(string acr) =>
        new(new ClaimsIdentity(
        [
            new Claim("sub", "abc"),
            new Claim("acr", acr)
        ], "test"));
}
