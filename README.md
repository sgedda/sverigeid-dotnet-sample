# SverigeID + Sweden Connect för ASP.NET Core

Referensapplikation (MIT) som visar hur en ASP.NET Core-RP loggar in med **SverigeID** via **Sweden Connect** (OpenID Connect + OpenID Federation).

**Guide:** [SverigeID via Sweden Connect: OIDC i .NET](https://eidguide.dev/guider/sverigeid-sweden-connect-dotnet/)  
**Ägare:** Sebastian Gedda ([@sgedda](https://github.com/sgedda))

## Funktioner

- Authorization code + **PKCE S256**
- Klientautentisering med **`private_key_jwt`** (byggs i `OnAuthorizationCodeReceived` via `ConfigurationManager`)
- Begär och **verifierar LoA4** (`http://id.elegnamnden.se/loa/1.0/loa4`)
- Mappar svenska claims (personnummer/samordningsnummer, namn, `acr`)
- Validerar **signerad UserInfo-JWT** (OP:n signerar med ES384)
- Valfri publicering av **`/.well-known/openid-federation`** + `/jwks`
- Profiler för **sandbox** och **local-federation**
- Enhetstester + GitHub Actions CI

## Versioner

| Komponent | Version |
| --- | --- |
| Target framework | `net10.0` (.NET 10 LTS) |
| SDK (utveckling/CI) | 10.0.x |
| `Microsoft.AspNetCore.Authentication.OpenIdConnect` | **10.0.16** |
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` | **8.25.0** |
| `System.IdentityModel.Tokens.Jwt` | **8.25.0** |

Versionerna är verifierade mot NuGet (2026-12-13).

## Snabbstart

```bash
./scripts/generate-keys.sh ./keys ec rp-key-1
dotnet user-secrets init --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:PrivateKeyPem" "$(cat ./keys/rp-private.pem)" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:ClientId" "https://localhost:5001" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:KeyId" "rp-key-1" --project src/SverigeId.Sample

dotnet restore
dotnet test
dotnet run --project src/SverigeId.Sample --launch-profile Sandbox
```

Lägg aldrig privata nycklar i git. Använd user-secrets, miljövariabler (`SwedenConnect__PrivateKeyPem`) eller Key Vault.

## OpenID Providers

| Miljö | Issuer |
| --- | --- |
| Sandbox | `https://op.sandbox.sverigeid.se` |
| QA | `https://op.qa.sverigeid.se` |
| Produktion | `https://op.sverigeid.se` |
| Lokal referens-OP | `https://local.fed.swedenconnect.se:11010` |

SverigeID stöder enbart **LoA4**, **private_key_jwt**, **PKCE S256** och ID-token/UserInfo-signering med **ES384** (enligt discovery 2026-12-13).

## Dokumentation i repot

- [docs/sandbox.md](docs/sandbox.md) — registrering mot sandbox
- [docs/local-federation.md](docs/local-federation.md) — Docker-baserad lokal federation
- [config/rp-metadata.template.json](config/rp-metadata.template.json) — RP-metadata
- [config/local-federation/](config/local-federation/) — fragment för local-federation

### Federation / entity statement

Två vägar:

1. **Portal-hostad metadata** (rekommenderas i sandbox): lämna metadata i Sweden Connect-portalen.
2. **Självhostad:** sätt `SwedenConnect:Federation:Enabled=true` så att appen signerar och serverar `/.well-known/openid-federation`.

## Repostruktur

```
src/SverigeId.Sample/           # ASP.NET Core-app
  Authentication/               # private_key_jwt, acr, UserInfo, claim mapping
  Federation/                   # entity statement + JWKS-endpoints
  Pages/                        # Start, Claims, Error
tests/SverigeId.Sample.Tests/   # Enhetstester
scripts/                        # Nyckelgenerering + local-federation
config/                         # Metadata-mallar
docs/                           # Sandbox- och lokaltestdokumentation
.github/workflows/ci.yml        # Build + test
```

## Licens

MIT — se [LICENSE](LICENSE).

---

## English

Open-source ASP.NET Core sample Relying Party for **SverigeID** through **Sweden Connect** (OIDC + OpenID Federation). Companion repository to the Swedish guide at [eidguide.dev](https://eidguide.dev/guider/sverigeid-sweden-connect-dotnet/).

Highlights: PKCE S256, `private_key_jwt` via `OnAuthorizationCodeReceived`, LoA4 `acr` enforcement, Swedish national identity claim mapping, signed UserInfo JWT validation, optional `/.well-known/openid-federation`, sandbox + local-federation profiles, unit tests and GitHub Actions.

See the Swedish sections above for setup, versions, and documentation links. Owner: Sebastian Gedda ([@sgedda](https://github.com/sgedda)).
