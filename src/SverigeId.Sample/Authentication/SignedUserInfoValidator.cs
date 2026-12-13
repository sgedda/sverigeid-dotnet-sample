using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace SverigeId.Sample.Authentication;

/// <summary>
/// Fetches UserInfo and validates application/jwt responses.
/// ASP.NET Core's OpenIdConnect handler parses signed UserInfo JWTs but does not
/// validate the signature (Swedish OIDC Profile §4.1 / OpenID Connect Core §5.3.4).
/// </summary>
public sealed class SignedUserInfoValidator
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly JwtSecurityTokenHandler _handler = new() { MapInboundClaims = false };

    public SignedUserInfoValidator(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<Claim>> FetchAndValidateAsync(
        OpenIdConnectConfiguration configuration,
        string accessToken,
        string expectedAudience,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration.UserInfoEndpoint);

        var client = _httpClientFactory.CreateClient(nameof(SignedUserInfoValidator));
        using var request = new HttpRequestMessage(HttpMethod.Get, configuration.UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/jwt"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (string.Equals(mediaType, "application/jwt", StringComparison.OrdinalIgnoreCase)
            || LooksLikeJwt(body))
        {
            return ValidateJwt(body, configuration, expectedAudience);
        }

        // Unsigned JSON is not compliant with the Swedish profile for UserInfo;
        // still parse so local/dev OPs that return JSON remain usable, but mark nothing trusted beyond TLS.
        using var document = JsonDocument.Parse(body);
        return ClaimMapping.MapJsonElementToClaims(document.RootElement);
    }

    public IReadOnlyList<Claim> ValidateJwt(
        string jwt,
        OpenIdConnectConfiguration configuration,
        string expectedAudience)
    {
        var parameters = new TokenValidationParameters
        {
            ValidIssuer = configuration.Issuer,
            ValidAudience = expectedAudience,
            IssuerSigningKeys = configuration.SigningKeys,
            ValidateIssuer = true,
            ValidateAudience = true,
            // Some OPs (including the local reference OP) omit exp on UserInfo JWTs.
            // Still validate lifetime when exp is present.
            RequireExpirationTime = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            NameClaimType = "name",
            // SverigeID signs UserInfo with ES384.
            ValidAlgorithms =
            [
                SecurityAlgorithms.EcdsaSha384,
                SecurityAlgorithms.EcdsaSha256,
                SecurityAlgorithms.EcdsaSha512,
                SecurityAlgorithms.RsaSha256,
                SecurityAlgorithms.RsaSha384,
                SecurityAlgorithms.RsaSha512
            ]
        };

        var principal = _handler.ValidateToken(jwt, parameters, out _);
        return principal.Claims.ToList();
    }

    private static bool LooksLikeJwt(string body)
    {
        var parts = body.Split('.');
        return parts.Length == 3 && parts.All(static p => p.Length > 0);
    }
}
