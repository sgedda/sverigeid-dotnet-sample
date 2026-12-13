# Fragment för registrering i local-federation

Kopiera och anpassa filerna här in i en checkout av
[swedenconnect/local-federation](https://github.com/swedenconnect/local-federation)
enligt [dokumentationen](https://docs.swedenconnect.se/local-federation/openid-federation.html).

`hosted-rp.entities.fragment.json` och `hosted-rp.trust-anchors.fragment.json`
är **fragment** (inte kompletta filer). Merga dem manuellt i
`config/openid-federation/entities.json` respektive `trust-anchors.json`.

Ersätt `REPLACE_*` med värden från `scripts/generate-keys.sh` (`rp-public.jwk.json`).
