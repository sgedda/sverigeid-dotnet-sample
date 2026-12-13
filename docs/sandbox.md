# Sandbox: op.sandbox.sverigeid.se

## Discovery (kontrollerad 2026-12-13)

- Issuer: `https://op.sandbox.sverigeid.se`
- `token_endpoint_auth_methods_supported`: `private_key_jwt` only
- `code_challenge_methods_supported`: `S256`
- `acr_values_supported`: `http://id.elegnamnden.se/loa/1.0/loa4`
- ID token / UserInfo signing: `ES384`
- Scopes: `openid`, `https://id.oidc.se/scope/naturalPersonInfo`, `https://id.oidc.se/scope/naturalPersonNumber`, `https://id.oidc.se/scope/signApproval`

## Registrera RP

Följ [Registering with the Sandbox federation](https://docs.swedenconnect.se/federation/registering-with-sandbox.html) och guiden på eidguide.dev:

1. Mejla `swedenconnect@digg.se` och be att administratörer utses (sandbox, namn, e-post, personnummer enligt Diggs anvisning).
2. Logga in på `https://portal.sandbox.swedenconnect.se` / Organization Admin.
3. Registrera Entity. Praktiskt val: lämna metadata i portalen (hostad entity configuration). Alternativ: ange Entity Identifier och publicera `/.well-known/openid-federation` från den här appen (`SwedenConnect:Federation:Enabled=true`).
4. Metadata ska innehålla bland annat `client_name` (sv/en), `client_uri`, `contacts`, `logo_uri`, `redirect_uris`, `token_endpoint_auth_method=private_key_jwt`, JWKS.

Använd mallen `config/rp-metadata.template.json` och publika nycklar från `scripts/generate-keys.sh`.

## Kör appen mot sandbox

```bash
./scripts/generate-keys.sh ./keys ec rp-key-1
dotnet user-secrets set "SwedenConnect:PrivateKeyPem" "$(cat ./keys/rp-private.pem)" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:ClientId" "<din entity id>" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:KeyId" "rp-key-1" --project src/SverigeId.Sample
dotnet run --project src/SverigeId.Sample --launch-profile Sandbox
```

Trust Anchor (sandbox): `https://fed.sandbox.swedenconnect.se/trustanchor`  
RP Registration Intermediate: `https://fed.sandbox.swedenconnect.se/im-reg-sc`

## Testidentiteter

Testkort/app för SverigeID tillhandahålls av Polismyndigheten. Fråga `sverigeid@polisen.se` eller `swedenconnect@digg.se` om testdata i sandbox.
