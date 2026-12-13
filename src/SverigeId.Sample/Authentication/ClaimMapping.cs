using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace SverigeId.Sample.Authentication;

public static class ClaimMapping
{
    /// <summary>
    /// Default OpenIdConnect ClaimActions drop acr (and iss/aud/exp/iat).
    /// Map the Swedish national identity claims and keep acr when present.
    /// </summary>
    public static void ConfigureSwedenConnectClaimActions(OpenIdConnectOptions options)
    {
        // Keep standard name claims; add Swedish-specific and birthdate.
        // Undo the default DeleteClaim("acr") so the value can be mapped into the cookie principal.
        options.ClaimActions.Remove("acr");
        options.ClaimActions.MapUniqueJsonKey("birthdate", "birthdate");
        options.ClaimActions.MapUniqueJsonKey(
            SwedenConnectConstants.ClaimPersonalIdentityNumber,
            SwedenConnectConstants.ClaimPersonalIdentityNumber);
        options.ClaimActions.MapUniqueJsonKey(
            SwedenConnectConstants.ClaimCoordinationNumber,
            SwedenConnectConstants.ClaimCoordinationNumber);
        options.ClaimActions.MapUniqueJsonKey(
            SwedenConnectConstants.ClaimPreviousCoordinationNumber,
            SwedenConnectConstants.ClaimPreviousCoordinationNumber);

        // Explicitly map acr so it survives into the cookie principal when present
        // on UserInfo or when re-added from the ID token in OnTokenValidated.
        options.ClaimActions.MapUniqueJsonKey("acr", "acr");
        options.ClaimActions.MapUniqueJsonKey("auth_time", "auth_time");
    }

    public static string? GetNationalIdentityNumber(ClaimsPrincipal user) =>
        user.FindFirst(SwedenConnectConstants.ClaimPersonalIdentityNumber)?.Value
        ?? user.FindFirst(SwedenConnectConstants.ClaimCoordinationNumber)?.Value;

    public static IReadOnlyList<Claim> MapJsonElementToClaims(JsonElement root)
    {
        var claims = new List<Claim>();
        foreach (var property in root.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in property.Value.EnumerateArray())
                {
                    if (item.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
                    {
                        claims.Add(new Claim(property.Name, item.ToString()));
                    }
                }
            }
            else if (property.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                claims.Add(new Claim(property.Name, property.Value.ToString()));
            }
        }

        return claims;
    }

    public static void MergeUniqueClaims(ClaimsIdentity identity, IEnumerable<Claim> claims)
    {
        foreach (var claim in claims)
        {
            if (identity.HasClaim(claim.Type, claim.Value))
            {
                continue;
            }

            // Prefer a single value for national id numbers.
            if (claim.Type is SwedenConnectConstants.ClaimPersonalIdentityNumber
                or SwedenConnectConstants.ClaimCoordinationNumber
                && identity.FindFirst(claim.Type) is not null)
            {
                continue;
            }

            identity.AddClaim(claim);
        }
    }
}
