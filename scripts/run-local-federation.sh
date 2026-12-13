#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TARGET="${LOCAL_FEDERATION_DIR:-$ROOT/.local/local-federation}"
REPO_URL="${LOCAL_FEDERATION_REPO:-https://github.com/swedenconnect/local-federation.git}"

if ! command -v docker >/dev/null 2>&1; then
  echo "Docker is required to run swedenconnect/local-federation." >&2
  exit 1
fi

if ! grep -q "local.fed.swedenconnect.se" /etc/hosts 2>/dev/null; then
  echo "Add this line to /etc/hosts (requires sudo):" >&2
  echo "127.0.0.1       local.fed.swedenconnect.se" >&2
fi

mkdir -p "$(dirname "$TARGET")"
if [[ ! -d "$TARGET/.git" ]]; then
  git clone --depth 1 "$REPO_URL" "$TARGET"
else
  git -C "$TARGET" pull --ff-only || true
fi

cd "$TARGET"
docker compose pull
docker compose up -d

echo
echo "Local federation starting from: $TARGET"
echo "Check: docker compose ps"
echo "Docs:  https://docs.swedenconnect.se/local-federation/"
echo "Then register this RP (see docs/local-federation.md) and run:"
echo "  ASPNETCORE_ENVIRONMENT=Local dotnet run --project src/SverigeId.Sample --launch-profile Local"
