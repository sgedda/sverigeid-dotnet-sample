# E2E: local-federation reference OP (2026-12-13)

## Result

**Full login succeeded** against `https://local.fed.swedenconnect.se:11010` with this sample RP.

## Flow verified

1. RP `/login` → authorize with PKCE S256 + essential LoA4 `claims`
2. Reference OP accepted client `https://localhost:5001` (hosted OpenID Federation registration)
3. Simulated authentication as Jonas Smith / `199903011154` at LoA4
4. Token endpoint accepted `private_key_jwt` (ES384)
5. Signed UserInfo fetched and signature-validated
6. `/Claims` showed:

| Claim | Value |
| --- | --- |
| `acr` | `http://id.elegnamnden.se/loa/1.0/loa4` |
| `name` | Jonas Smith |
| `given_name` | Jonas |
| `family_name` | Smith |
| `birthdate` | 1999-03-01 |
| `https://id.oidc.se/claim/personalIdentityNumber` | 199903011154 |

See also `e2e-claims.html`.

## Environment notes

- Patched local-federation `trust-anchors.json` with top-level `entity-types` (required by openid-federation-services 1.1.2).
- Redis reached via `host.docker.internal:10900` because Docker bridge container-to-container TCP timed out in this VM.
