using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace SverigeId.Sample.Authentication;

public static class SigningKeyLoader
{
    public static SecurityKey Load(string? pem, string? path, string keyId)
    {
        var material = ResolvePem(pem, path);
        return ParsePem(material, keyId);
    }

    public static string ResolvePem(string? pem, string? path)
    {
        if (!string.IsNullOrWhiteSpace(pem))
        {
            return pem;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                "Configure SwedenConnect:PrivateKeyPem (user-secrets/env) or SwedenConnect:PrivateKeyPath.");
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Private key file not found: {path}", path);
        }

        return File.ReadAllText(path);
    }

    public static SecurityKey ParsePem(string pem, string keyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pem);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);

        // Prefer EC for PKCS#8 ("BEGIN PRIVATE KEY") and explicit EC PEM headers.
        // SverigeID / Sweden Connect commonly use P-384 (ES384).
        CryptographicException? ecError = null;
        try
        {
            var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(pem);
            return new ECDsaSecurityKey(ecdsa) { KeyId = keyId };
        }
        catch (CryptographicException ex)
        {
            ecError = ex;
        }

        try
        {
            var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            if (rsa.KeySize < 3072)
            {
                throw new InvalidOperationException(
                    $"RSA keys used with Sweden Connect should be at least 3072 bits (got {rsa.KeySize}).");
            }

            return new RsaSecurityKey(rsa) { KeyId = keyId };
        }
        catch (CryptographicException rsaError)
        {
            throw new InvalidOperationException(
                "Could not parse private key PEM as EC or RSA.",
                new AggregateException(ecError!, rsaError));
        }
    }

    public static string MapAlgToSecurityAlgorithm(string alg) => alg.ToUpperInvariant() switch
    {
        "RS256" => SecurityAlgorithms.RsaSha256,
        "RS384" => SecurityAlgorithms.RsaSha384,
        "RS512" => SecurityAlgorithms.RsaSha512,
        "ES256" => SecurityAlgorithms.EcdsaSha256,
        "ES384" => SecurityAlgorithms.EcdsaSha384,
        "ES512" => SecurityAlgorithms.EcdsaSha512,
        "PS256" => SecurityAlgorithms.RsaSsaPssSha256,
        "PS384" => SecurityAlgorithms.RsaSsaPssSha384,
        "PS512" => SecurityAlgorithms.RsaSsaPssSha512,
        _ => throw new NotSupportedException($"Unsupported signing algorithm: {alg}")
    };

    public static JsonWebKey CreatePublicJwk(SecurityKey key, string alg)
    {
        if (key is RsaSecurityKey rsaKey)
        {
            var parameters = rsaKey.Rsa?.ExportParameters(false)
                ?? rsaKey.Parameters;
            return new JsonWebKey
            {
                Kty = "RSA",
                Kid = key.KeyId,
                Alg = alg,
                Use = "sig",
                N = Base64UrlEncoder.Encode(parameters.Modulus),
                E = Base64UrlEncoder.Encode(parameters.Exponent)
            };
        }

        if (key is ECDsaSecurityKey ecKey)
        {
            var parameters = ecKey.ECDsa.ExportParameters(false);
            var crv = parameters.Curve.Oid?.FriendlyName switch
            {
                "nistP256" or "ECDSA_P256" => "P-256",
                "nistP384" or "ECDSA_P384" => "P-384",
                "nistP521" or "ECDSA_P521" => "P-521",
                _ => GuessCurve(parameters)
            };

            return new JsonWebKey
            {
                Kty = "EC",
                Kid = key.KeyId,
                Alg = alg,
                Use = "sig",
                Crv = crv,
                X = Base64UrlEncoder.Encode(parameters.Q.X),
                Y = Base64UrlEncoder.Encode(parameters.Q.Y)
            };
        }

        throw new NotSupportedException($"Unsupported key type: {key.GetType().Name}");
    }

    private static string GuessCurve(ECParameters parameters)
    {
        var xLen = parameters.Q.X?.Length ?? 0;
        return xLen switch
        {
            32 => "P-256",
            48 => "P-384",
            66 => "P-521",
            _ => throw new NotSupportedException($"Unknown EC curve (x length {xLen}).")
        };
    }
}
