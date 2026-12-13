using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Federation;

/// <summary>
/// Signs and publishes the RP OpenID Federation entity configuration
/// at /.well-known/openid-federation.
/// </summary>
public sealed class EntityStatementService
{
    private readonly SwedenConnectOptions _options;
    private readonly SecurityKey _oidcKey;
    private readonly JwtSecurityTokenHandler _handler = new();

    public EntityStatementService(
        IOptions<SwedenConnectOptions> options,
        SecurityKey oidcKey)
    {
        _options = options.Value;
        _oidcKey = oidcKey;
    }

    public bool IsEnabled => _options.Federation.Enabled;

    public string CreateEntityStatement()
    {
        var fed = _options.Federation;
        var entityId = _options.ClientId;
        var (key, alg) = ResolveFederationKey();
        var publicJwk = SigningKeyLoader.CreatePublicJwk(key, alg);
        var now = DateTime.UtcNow;

        var metadata = new JsonObject
        {
            ["openid_relying_party"] = new JsonObject
            {
                ["redirect_uris"] = ToJsonArray(fed.RedirectUris),
                ["response_types"] = new JsonArray("code"),
                ["grant_types"] = new JsonArray("authorization_code"),
                ["token_endpoint_auth_method"] = "private_key_jwt",
                ["token_endpoint_auth_signing_alg"] = _options.TokenEndpointAuthSigningAlg,
                ["application_type"] = "web",
                ["client_name#sv"] = fed.ClientNameSv,
                ["client_name#en"] = fed.ClientNameEn,
                ["client_name"] = fed.ClientNameSv,
                ["client_uri"] = fed.ClientUri,
                ["contacts"] = ToJsonArray(fed.Contacts),
                ["logo_uri"] = fed.LogoUri,
                ["jwks"] = new JsonObject
                {
                    ["keys"] = new JsonArray(JsonNode.Parse(JsonSerializer.Serialize(ToJwkDictionary(publicJwk)))!)
                },
                ["organization_name#sv"] = fed.OrganizationNameSv,
                ["organization_name#en"] = fed.OrganizationNameEn,
                ["organization_name"] = fed.OrganizationNameSv
            }
        };

        if (!string.IsNullOrWhiteSpace(fed.OrganizationIdentifier))
        {
            metadata["openid_relying_party"]!["organization_identifier"] = fed.OrganizationIdentifier;
        }

        var payload = new JwtPayload
        {
            { "iss", entityId },
            { "sub", entityId },
            { "iat", EpochTime.GetIntDate(now) },
            { "exp", EpochTime.GetIntDate(now.AddDays(7)) },
            { "jwks", new Dictionary<string, object>
                {
                    ["keys"] = new object[] { ToJwkDictionary(publicJwk) }
                }
            },
            { "metadata", JsonSerializer.Deserialize<Dictionary<string, object>>(metadata.ToJsonString())! }
        };

        if (fed.AuthorityHints.Count > 0)
        {
            payload["authority_hints"] = fed.AuthorityHints.ToArray();
        }

        var header = new JwtHeader(new SigningCredentials(key, SigningKeyLoader.MapAlgToSecurityAlgorithm(alg)));
        header["typ"] = "entity-statement+jwt";
        var token = new JwtSecurityToken(header, payload);
        return _handler.WriteToken(token);
    }

    public JsonWebKeySet CreatePublicJwks()
    {
        var jwks = new JsonWebKeySet();
        jwks.Keys.Add(SigningKeyLoader.CreatePublicJwk(_oidcKey, _options.TokenEndpointAuthSigningAlg));
        return jwks;
    }

    private (SecurityKey Key, string Alg) ResolveFederationKey()
    {
        var fed = _options.Federation;
        if (!string.IsNullOrWhiteSpace(fed.FederationPrivateKeyPem)
            || !string.IsNullOrWhiteSpace(fed.FederationPrivateKeyPath))
        {
            var keyId = string.IsNullOrWhiteSpace(fed.FederationKeyId) ? _options.KeyId : fed.FederationKeyId;
            var key = SigningKeyLoader.Load(fed.FederationPrivateKeyPem, fed.FederationPrivateKeyPath, keyId!);
            var alg = key is ECDsaSecurityKey ec
                ? GuessEcAlg(ec)
                : "RS256";
            return (key, alg);
        }

        return (_oidcKey, _options.TokenEndpointAuthSigningAlg);
    }

    private static string GuessEcAlg(ECDsaSecurityKey key)
    {
        var size = key.ECDsa.KeySize;
        return size switch
        {
            256 => "ES256",
            384 => "ES384",
            521 => "ES512",
            _ => "ES256"
        };
    }

    private static JsonArray ToJsonArray(IEnumerable<string> values)
    {
        var array = new JsonArray();
        foreach (var value in values)
        {
            array.Add(value);
        }

        return array;
    }

    private static Dictionary<string, object?> ToJwkDictionary(JsonWebKey jwk)
    {
        var dict = new Dictionary<string, object?>
        {
            ["kty"] = jwk.Kty,
            ["kid"] = jwk.Kid,
            ["use"] = jwk.Use,
            ["alg"] = jwk.Alg
        };

        if (jwk.Kty == "RSA")
        {
            dict["n"] = jwk.N;
            dict["e"] = jwk.E;
        }
        else if (jwk.Kty == "EC")
        {
            dict["crv"] = jwk.Crv;
            dict["x"] = jwk.X;
            dict["y"] = jwk.Y;
        }

        return dict;
    }
}
