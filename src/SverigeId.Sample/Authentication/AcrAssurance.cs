using System.Security.Claims;

namespace SverigeId.Sample.Authentication;

public static class AcrAssurance
{
    /// <summary>
    /// Validates that the authenticated principal (or raw ID token claims)
    /// carries the required acr value. Default OpenIdConnect ClaimActions drop acr
    /// from the final cookie identity, so this must run in OnTokenValidated.
    /// </summary>
    public static void EnsureRequiredAcr(ClaimsPrincipal? principal, string requiredAcr)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requiredAcr);

        var acr = principal?.FindFirst("acr")?.Value
                  ?? principal?.FindFirst("http://schemas.microsoft.com/claims/authnclassreference")?.Value;

        if (!string.Equals(acr, requiredAcr, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Insufficient assurance level. Expected acr '{requiredAcr}', got '{acr ?? "<missing>"}'.");
        }
    }

    public static bool IsLoA4(string? acr) =>
        string.Equals(acr, SwedenConnectConstants.LoA4, StringComparison.Ordinal);
}
