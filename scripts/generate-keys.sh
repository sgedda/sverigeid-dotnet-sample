#!/usr/bin/env bash
# Generate RP signing keys for Sweden Connect / SverigeID.
# Prefer EC P-384 (ES384). RSA must be >= 3072 bits if used.
set -euo pipefail

OUT_DIR="${1:-./keys}"
KEY_TYPE="${2:-ec}" # ec | rsa
KID="${3:-rp-key-1}"

mkdir -p "$OUT_DIR"

case "$KEY_TYPE" in
  ec|EC|p384|P-384)
    openssl genpkey -algorithm EC -pkeyopt ec_paramgen_curve:P-384 -out "$OUT_DIR/rp-private.pem"
    openssl pkey -in "$OUT_DIR/rp-private.pem" -pubout -out "$OUT_DIR/rp-public.pem"
    ALG="ES384"
    ;;
  rsa|RSA|rsa3072)
    openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$OUT_DIR/rp-private.pem"
    openssl pkey -in "$OUT_DIR/rp-private.pem" -pubout -out "$OUT_DIR/rp-public.pem"
    ALG="RS256"
    ;;
  *)
    echo "Unknown KEY_TYPE='$KEY_TYPE' (use ec or rsa)" >&2
    exit 1
    ;;
esac

chmod 600 "$OUT_DIR/rp-private.pem"

# Emit a public JWK (no private material) for portal registration / jwks.
python3 - "$OUT_DIR" "$KID" "$ALG" <<'PY'
import base64, json, subprocess, sys
from pathlib import Path

out, kid, alg = Path(sys.argv[1]), sys.argv[2], sys.argv[3]
pem = (out / "rp-public.pem").read_bytes()

def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")

if alg.startswith("ES"):
    # Convert SPKI EC public key to JWK via OpenSSL text + asn1parse is brittle;
    # use cryptography if available, else openssl pkey -pubin -text.
    try:
        from cryptography.hazmat.primitives import serialization
        from cryptography.hazmat.backends import default_backend
        key = serialization.load_pem_public_key(pem, backend=default_backend())
        numbers = key.public_numbers()
        size = (numbers.curve.key_size + 7) // 8
        jwk = {
            "kty": "EC",
            "crv": {256: "P-256", 384: "P-384", 521: "P-521"}[numbers.curve.key_size],
            "x": b64url(numbers.x.to_bytes(size, "big")),
            "y": b64url(numbers.y.to_bytes(size, "big")),
            "kid": kid,
            "use": "sig",
            "alg": alg,
        }
    except Exception as ex:
        raise SystemExit(f"Install 'cryptography' (pip install cryptography) to emit EC JWK: {ex}")
else:
    try:
        from cryptography.hazmat.primitives import serialization
        from cryptography.hazmat.backends import default_backend
        key = serialization.load_pem_public_key(pem, backend=default_backend())
        numbers = key.public_numbers()
        n = numbers.n.to_bytes((numbers.n.bit_length() + 7) // 8, "big")
        e = numbers.e.to_bytes((numbers.e.bit_length() + 7) // 8, "big")
        jwk = {
            "kty": "RSA",
            "n": b64url(n),
            "e": b64url(e),
            "kid": kid,
            "use": "sig",
            "alg": alg,
        }
    except Exception as ex:
        raise SystemExit(f"Install 'cryptography' (pip install cryptography) to emit RSA JWK: {ex}")

jwks = {"keys": [jwk]}
(out / "rp-public.jwk.json").write_text(json.dumps(jwk, indent=2) + "\n")
(out / "rp-public.jwks.json").write_text(json.dumps(jwks, indent=2) + "\n")
print(f"Wrote {out}/rp-private.pem (secret), public PEM/JWK/JWKS. kid={kid} alg={alg}")
print("Do NOT commit rp-private.pem. Load it via user-secrets or env SwedenConnect__PrivateKeyPem.")
PY
