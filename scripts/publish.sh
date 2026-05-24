#!/usr/bin/env bash
set -euo pipefail

RID="${1:-osx-arm64}"
CONFIGURATION="${CONFIGURATION:-Release}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

dotnet publish "$ROOT/src/Image2Client.App/Image2Client.App.csproj" \
  -c "$CONFIGURATION" \
  -r "$RID" \
  --self-contained true \
  -p:PublishAot=true \
  -o "$ROOT/artifacts/publish/$RID"

echo "Published $RID to $ROOT/artifacts/publish/$RID"
