namespace SverigeId.Sample.Authentication;

/// <summary>
/// Constants for Sweden Connect / SverigeID OpenID Connect.
/// LoA4 acr URI: Sweden Connect Registry for Identifiers §3.1.1.
/// Scopes/claims: Claims and Scopes Specification for the Swedish OIDC Profile.
/// </summary>
public static class SwedenConnectConstants
{
    /// <summary>Assurance level 4 (Tillitsnivå 4).</summary>
    public const string LoA4 = "http://id.elegnamnden.se/loa/1.0/loa4";

    public const string ScopeNaturalPersonNumber = "https://id.oidc.se/scope/naturalPersonNumber";
    public const string ScopeNaturalPersonInfo = "https://id.oidc.se/scope/naturalPersonInfo";

    public const string ClaimPersonalIdentityNumber = "https://id.oidc.se/claim/personalIdentityNumber";
    public const string ClaimCoordinationNumber = "https://id.oidc.se/claim/coordinationNumber";
    public const string ClaimPreviousCoordinationNumber = "https://id.oidc.se/claim/previousCoordinationNumber";

    public const string PrivateKeyJwtAssertionType =
        "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";

    public const string OpenIdFederationContentType = "application/entity-statement+jwt";
}
