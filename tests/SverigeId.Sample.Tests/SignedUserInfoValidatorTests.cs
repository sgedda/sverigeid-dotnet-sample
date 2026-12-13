using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Tests;

public class SignedUserInfoValidatorTests
{
    [Fact]
    public void ValidateJwt_AcceptsSignedUserInfo()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var key = new ECDsaSecurityKey(ecdsa) { KeyId = "op-key" };
        const string issuer = "https://op.sandbox.sverigeid.se";
        const string audience = "https://rp.example.se";

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", "user-1"),
                new Claim("name", "Test Testsson"),
                new Claim(SwedenConnectConstants.ClaimPersonalIdentityNumber, "198001011234")
            ]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha384)
        });

        var configuration = new OpenIdConnectConfiguration
        {
            Issuer = issuer
        };
        configuration.SigningKeys.Add(key);

        var validator = new SignedUserInfoValidator(new FakeHttpClientFactory());
        var claims = validator.ValidateJwt(jwt, configuration, audience);

        Assert.Contains(claims, c => c.Type == "name" && c.Value == "Test Testsson");
        Assert.Contains(claims, c =>
            c.Type == SwedenConnectConstants.ClaimPersonalIdentityNumber && c.Value == "198001011234");
    }

    [Fact]
    public void ValidateJwt_RejectsWrongAudience()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var key = new ECDsaSecurityKey(ecdsa) { KeyId = "op-key" };
        const string issuer = "https://op.sandbox.sverigeid.se";

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = "https://other-rp.example.se",
            Subject = new ClaimsIdentity([new Claim("sub", "user-1")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha384)
        });

        var configuration = new OpenIdConnectConfiguration { Issuer = issuer };
        configuration.SigningKeys.Add(key);

        var validator = new SignedUserInfoValidator(new FakeHttpClientFactory());
        Assert.ThrowsAny<Exception>(() =>
            validator.ValidateJwt(jwt, configuration, "https://rp.example.se"));
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
