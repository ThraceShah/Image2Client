#!/usr/bin/env bash
set -euo pipefail

HOST="${WINDOWS_HOST:-thrace@192.168.31.146}"
REMOTE_DIR="${WINDOWS_REMOTE_DIR:-Image2Client-build}"
RID="${1:-win-x64}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

ssh "$HOST" "powershell -NoProfile -Command \"New-Item -ItemType Directory -Force -Path '$REMOTE_DIR' | Out-Null\""
COPYFILE_DISABLE=1 tar \
  --exclude './bin' \
  --exclude './obj' \
  --exclude './artifacts' \
  --exclude './.DS_Store' \
  --exclude './._*' \
  --exclude '._*' \
  --exclude './src/*/bin' \
  --exclude './src/*/obj' \
  --exclude './tests/*/bin' \
  --exclude './tests/*/obj' \
  -C "$ROOT" -czf - . | ssh "$HOST" "tar -xzf - -C $REMOTE_DIR"

ssh "$HOST" "powershell -NoProfile -ExecutionPolicy Bypass -File $REMOTE_DIR/scripts/windows-remote-build.ps1 -Rid $RID -Workspace $REMOTE_DIR"

mkdir -p "$ROOT/artifacts/windows"
scp -r "$HOST:$REMOTE_DIR/artifacts/." "$ROOT/artifacts/windows/" || true
echo "Windows artifacts copied to $ROOT/artifacts/windows"
