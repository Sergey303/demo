#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
(cd client && npm ci --no-audit --no-fund && npm run check && npm run build)
(cd server && dotnet restore --locked-mode && dotnet build --no-restore --nologo && dotnet run --no-build -- --self-test)
bash smoke.sh
if git rev-parse --is-inside-work-tree >/dev/null 2>&1 && git show :scripts/quality.py >/dev/null 2>&1; then
  python3 scripts/quality.py
  sh scripts/test-quality.sh
else
  echo 'Git checks skipped: initialize hooks and stage source to verify index'
fi
