using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Tests;

public class SigningKeyLoaderTests
{
    [Fact]
    public void ParsePem_LoadsEcP384()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var pem = ecdsa.ExportPkcs8PrivateKeyPem();
        var key = SigningKeyLoader.ParsePem(pem, "kid-1");
        Assert.IsType<ECDsaSecurityKey>(key);
        Assert.Equal("kid-1", key.KeyId);
    }

    [Fact]
    public void ParsePem_RejectsSmallRsa()
    {
        using var rsa = RSA.Create(2048);
        var pem = rsa.ExportPkcs8PrivateKeyPem();
        var ex = Assert.Throws<InvalidOperationException>(() => SigningKeyLoader.ParsePem(pem, "kid-1"));
        Assert.Contains("3072", ex.Message);
    }

    [Fact]
    public void CreatePublicJwk_ForEc_IncludesCrv()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var key = new ECDsaSecurityKey(ecdsa) { KeyId = "kid-1" };
        var jwk = SigningKeyLoader.CreatePublicJwk(key, "ES384");
        Assert.Equal("EC", jwk.Kty);
        Assert.Equal("P-384", jwk.Crv);
        Assert.Equal("ES384", jwk.Alg);
        Assert.False(string.IsNullOrWhiteSpace(jwk.X));
        Assert.False(string.IsNullOrWhiteSpace(jwk.Y));
    }
}
