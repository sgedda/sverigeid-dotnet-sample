using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Tests;

public class ClientAssertionFactoryTests
{
    [Fact]
    public void Create_EmitsPrivateKeyJwt_WithRequiredClaims_AudTokenEndpoint()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var key = new ECDsaSecurityKey(ecdsa) { KeyId = "test-key" };
        var factory = new ClientAssertionFactory(key, "ES384", TimeProvider.System);

        const string clientId = "https://rp.example.se";
        const string tokenEndpoint = "https://op.sandbox.sverigeid.se/token";

        var assertion = factory.Create(clientId, tokenEndpoint);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var token = handler.ReadJwtToken(assertion);

        Assert.Equal(clientId, token.Issuer);
        Assert.Contains(tokenEndpoint, token.Audiences);
        Assert.Equal(clientId, token.Subject);
        Assert.False(string.IsNullOrWhiteSpace(token.Id));
        Assert.Equal("ES384", token.Header.Alg);
        Assert.Equal("test-key", token.Header.Kid);
        Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Iat);
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }

    [Fact]
    public void Create_UsesUniqueJti_PerCall()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var key = new ECDsaSecurityKey(ecdsa) { KeyId = "test-key" };
        var factory = new ClientAssertionFactory(key, "ES384");

        var a = factory.Create("https://rp.example.se", "https://op.example.se/token");
        var b = factory.Create("https://rp.example.se", "https://op.example.se/token");

        var handler = new JwtSecurityTokenHandler();
        Assert.NotEqual(handler.ReadJwtToken(a).Id, handler.ReadJwtToken(b).Id);
    }

    [Fact]
    public void Create_SignsWithRsa3072_WhenConfigured()
    {
        using var rsa = RSA.Create(3072);
        var key = new RsaSecurityKey(rsa) { KeyId = "rsa-key" };
        var factory = new ClientAssertionFactory(key, "RS256");

        var assertion = factory.Create("https://rp.example.se", "https://op.example.se/token");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(assertion);

        Assert.Equal("RS256", token.Header.Alg);
        Assert.Equal("rsa-key", token.Header.Kid);
    }
}
