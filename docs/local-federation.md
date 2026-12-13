# Lokal federation (swedenconnect/local-federation)

Den här guiden beskriver hur du kör [swedenconnect/local-federation](https://github.com/swedenconnect/local-federation) och registrerar den här ASP.NET Core-RP:n mot referens-OP:n.

## Förutsättningar

- Docker + Docker Compose
- .NET 10 SDK
- Rad i `/etc/hosts`:

```
127.0.0.1       local.fed.swedenconnect.se
```

## Starta federationen

```bash
./scripts/run-local-federation.sh
```

Scriptet klonar `swedenconnect/local-federation` (om det saknas), kör `docker compose pull` och `docker compose up -d`, och skriver ut start-URL:er.

Startsidan (när tjänsterna är uppe): `https://local.fed.swedenconnect.se/` (se Sweden Connects dokumentation för exakta länkar och portar).

Referens-OP issuer i lokal federation:

`https://local.fed.swedenconnect.se:11010`

Trust Anchor:

`https://local.fed.swedenconnect.se:11040/trustanchor`

RP Registration Intermediate:

`https://local.fed.swedenconnect.se:11040/im-reg-sc`

## Generera nycklar och konfigurera RP:n

```bash
./scripts/generate-keys.sh ./keys ec rp-key-1
dotnet user-secrets init --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:PrivateKeyPem" "$(cat ./keys/rp-private.pem)" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:ClientId" "https://localhost:5001" --project src/SverigeId.Sample
dotnet user-secrets set "SwedenConnect:KeyId" "rp-key-1" --project src/SverigeId.Sample
```

Kör appen med Local-profilen:

```bash
dotnet run --project src/SverigeId.Sample --launch-profile Local
```

Med `Federation:Enabled=true` publicerar appen:

- `https://localhost:5001/.well-known/openid-federation`
- `https://localhost:5001/jwks`

## Registrera RP:n i local-federation

Två alternativ enligt [OpenID Federation i local-federation](https://docs.swedenconnect.se/local-federation/openid-federation.html):

### A) Hostad entity configuration (enklast för lokal demo)

Lägg in RP-metadata under RP Registration Intermediate i `config/openid-federation/entities.json` och motsvarande subordinate i `trust-anchors.json`, med din publika JWK i `jwks` (inte `jwks_uri`, så slipper du lita på localhost-cert i OP-containern). Se exempelfragment i `config/local-federation/`.

Starta om:

```bash
docker compose restart openid-federation
```

### B) Självpublicerad entity configuration

1. Lägg till din publika federation-nyckel i `application-compose.yml` under `federation.keys.additional-keys`.
2. Lägg till subordinate under `im-reg-sc` i `trust-anchors.json`.
3. Se till att appens entity statement har `authority_hints` = `https://local.fed.swedenconnect.se:11040/im-reg-sc`.
4. Starta om `openid-federation`.

## Första inloggningen

1. Acceptera self-signed-certifikat för federationstjänsterna i webbläsaren.
2. Öppna `https://localhost:5001/` och klicka på **Logga in med SverigeID**.
3. Autentisera hos referens-OP:n (simulerad e-legitimation i local-federation).
4. Du ska landa på `/Claims` med `acr` = `http://id.elegnamnden.se/loa/1.0/loa4` och personuppgifter.

## Felsökning

| Symptom | Åtgärd |
| --- | --- |
| OP hittar inte klienten | Kontrollera subordinate-listing på `im-reg-sc`, att entity statement går att hämta, och att resolver har läst om (ca 15 s). Referens-OP:n kan också resolva klienten vid första authorize-anropet. |
| `invalid_client` | Fel `aud` i assertion (ska vara token endpoint), fel `kid`, eller JWKS matchar inte. |
| Certifikatfel i containrar | Föredra inline `jwks` i hostad metadata framför `jwks_uri` mot localhost. |
| Docker saknas i CI/VM | Dokumentera hur långt du kom; local-federation kräver Docker Compose. |
| `openid-federation` crashar med `entity-types is missing` | `openid-federation-services` ≥ 1.1.2 kräver `entity-types` på varje subordinate i `trust-anchors.json` (utöver `constraints.allowed-entity-types`). Se [service-configuration](https://github.com/swedenconnect/openid-federation-services/blob/main/docs/configuration/service-configuration.md). Upstream `local-federation` (commit `5b67bed`, 2026-11-03) saknade fältet när det testades 2026-12-13. |
| Referens-OP kan inte nå Redis (`redis/<unresolved>` / timeout) | I vissa VM:er fungerar inte container-till-container på Docker-bryggan. Workaround som verifierats: publicera Redis på host (`10900`) och peka `spring.data.redis.host` till `host.docker.internal` med port `10900`, plus `extra_hosts: host.docker.internal:host-gateway`. |
| UserInfo JWT saknar `exp` | Lokala referens-OP:n kan utfärda signerad UserInfo utan `exp`. Sample-appen sätter `RequireExpirationTime = false` men validerar fortfarande signatur, issuer och audience. |

## Verifierat e2e (2026-12-13)

I Cursor Cloud VM:

1. `docker compose up -d` för local-federation (efter hosts-rad och patcharna ovan).
2. Hostad RP `https://localhost:5001` registrerad under `im-reg-sc` med inline JWKS (EC P-384 / ES384).
3. Sample-appen mot `https://local.fed.swedenconnect.se:11010` med `private_key_jwt`, PKCE S256 och essential LoA4.
4. Simulerad inloggning som Jonas Smith (`199903011154`) gav claims-sida med
   `acr = http://id.elegnamnden.se/loa/1.0/loa4` och
   `https://id.oidc.se/claim/personalIdentityNumber = 199903011154`.

## Källor

- https://docs.swedenconnect.se/local-federation/
- https://docs.swedenconnect.se/local-federation/openid-federation.html
- https://github.com/swedenconnect/local-federation
