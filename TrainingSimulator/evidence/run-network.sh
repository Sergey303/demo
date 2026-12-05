#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
app=src/Simulation.OpenGL/bin/Release/net10.0/Simulation.OpenGL.dll
checks=tests/offline/bin/Release/net10.0/OfflineChecks.dll
port="${1:-47077}"
test -f "$app"
test -f "$checks"
mkdir -p artifacts
log="$(mktemp artifacts/network.XXXXXX)"
dotnet "$app" server basic "$port" > "$log" 2>&1 &
server=$!
trap 'kill "$server" 2>/dev/null || true; wait "$server" 2>/dev/null || true' EXIT
for ((attempt=0; attempt<50; attempt++)); do
    if rg -q '^Listening on 127.0.0.1:' "$log"; then break; fi
    if ! kill -0 "$server" 2>/dev/null; then break; fi
    sleep .1
done
cat "$log"
rg -q '^Listening on 127.0.0.1:' "$log"
dotnet "$checks" --network "$port"
