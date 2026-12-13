using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace SverigeId.Sample.Authentication;

/// <summary>
/// Builds private_key_jwt client assertions per OpenID Connect Core §9
/// and the Swedish OIDC Profile §3.1.1.
/// </summary>
public sealed class ClientAssertionFactory
{
    private readonly SecurityKey _signingKey;
    private readonly string _signingAlgorithm;
    private readonly TimeProvider _timeProvider;
    private readonly JwtSecurityTokenHandler _handler = new();

    public ClientAssertionFactory(
        SecurityKey signingKey,
        string tokenEndpointAuthSigningAlg,
        TimeProvider? timeProvider = null)
    {
        _signingKey = signingKey ?? throw new ArgumentNullException(nameof(signingKey));
        _signingAlgorithm = SigningKeyLoader.MapAlgToSecurityAlgorithm(tokenEndpointAuthSigningAlg);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Create(string clientId, string tokenEndpoint, TimeSpan? lifetime = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenEndpoint);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.Add(lifetime ?? TimeSpan.FromMinutes(1));

        var token = new JwtSecurityToken(
            issuer: clientId,
            audience: tokenEndpoint,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, clientId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(
                    JwtRegisteredClaimNames.Iat,
                    EpochTime.GetIntDate(now).ToString(),
                    ClaimValueTypes.Integer64)
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(_signingKey, _signingAlgorithm));

        return _handler.WriteToken(token);
    }
}
