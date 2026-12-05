#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
out="${1:-artifacts/gl-$(date -u +%Y%m%dT%H%M%SZ)}"
app=src/Simulation.OpenGL/bin/Release/net10.0/Simulation.OpenGL.dll
test -f "$app"
xvfb-run -a -s '-screen 0 1280x800x24 +extension GLX' dotnet "$app" smoke basic "$out"
dotnet "$app" verify basic "$out/session.replay.json" | python3 evidence/verify_frames.py "$out"
