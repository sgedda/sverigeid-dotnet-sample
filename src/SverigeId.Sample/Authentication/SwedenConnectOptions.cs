using System.ComponentModel.DataAnnotations;

namespace SverigeId.Sample.Authentication;

public sealed class SwedenConnectOptions
{
    public const string SectionName = "SwedenConnect";

    /// <summary>OpenID Provider issuer URL (Authority).</summary>
    [Required]
    public string Authority { get; set; } = "";

    /// <summary>Registered client_id / entity identifier.</summary>
    [Required]
    public string ClientId { get; set; } = "";

    /// <summary>Path to PEM private key used for private_key_jwt (and optionally federation).</summary>
    public string? PrivateKeyPath { get; set; }

    /// <summary>
    /// PEM private key contents. Prefer user-secrets or env
    /// (SwedenConnect__PrivateKeyPem) over committing key material.
    /// </summary>
    public string? PrivateKeyPem { get; set; }

    /// <summary>JWK kid for the signing key.</summary>
    [Required]
    public string KeyId { get; set; } = "rp-key-1";

    /// <summary>
    /// JWS alg for client_assertion. SverigeID accepts RS* and ES*.
    /// Prefer ES384 with a P-384 key for Sweden Connect.
    /// </summary>
    public string TokenEndpointAuthSigningAlg { get; set; } = "ES384";

    /// <summary>Required acr value after authentication (default LoA4).</summary>
    public string RequiredAcr { get; set; } = SwedenConnectConstants.LoA4;

    /// <summary>Request acr as an essential claim via the claims parameter.</summary>
    public bool RequestAcrAsEssential { get; set; } = true;

    /// <summary>Fetch UserInfo and validate a signed JWT response when present.</summary>
    public bool ValidateSignedUserInfo { get; set; } = true;

    /// <summary>Public base URL of this RP (used for metadata / federation).</summary>
    public string? PublicOrigin { get; set; }

    public FederationOptions Federation { get; set; } = new();
}

public sealed class FederationOptions
{
    /// <summary>Publish /.well-known/openid-federation from this app.</summary>
    public bool Enabled { get; set; }

    /// <summary>authority_hints, e.g. RP Registration Intermediate.</summary>
    public List<string> AuthorityHints { get; set; } = [];

    public string ClientNameSv { get; set; } = "SverigeID .NET-exempel";
    public string ClientNameEn { get; set; } = "SverigeID .NET sample";
    public string ClientUri { get; set; } = "https://localhost:5001";
    public List<string> Contacts { get; set; } = ["ops@example.se"];
    public string LogoUri { get; set; } = "https://localhost:5001/logo.svg";
    public List<string> RedirectUris { get; set; } = ["https://localhost:5001/signin-oidc"];
    public string OrganizationNameSv { get; set; } = "Exempelorganisation";
    public string OrganizationNameEn { get; set; } = "Example Organization";
    public string? OrganizationIdentifier { get; set; }

    /// <summary>
    /// Optional separate federation signing key. Falls back to the OIDC private key.
    /// </summary>
    public string? FederationPrivateKeyPath { get; set; }
    public string? FederationPrivateKeyPem { get; set; }
    public string? FederationKeyId { get; set; }
}
