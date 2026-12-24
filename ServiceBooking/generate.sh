#!/usr/bin/env bash
set -euo pipefail
here="$(cd -- "$(dirname -- "$0")" && pwd -P)"
ag="${APPFORGE_ROOT:-/workspace/appforge-admin-generator}"
[[ -f "$ag/src/experimental/md_ef_core/cli.py" ]] || { echo "Set APPFORGE_ROOT"; exit 2; }
case "${1:-preflight}" in
preflight)
 cd "$ag"; python3 src/experimental/md_ef_core/cli.py --repo-root "$ag" --spec "$here/service-booking.md" --output "$here/generated/backend" --runtime-profile production --database-provider Postgres --preflight-only ;;
admin)
 [[ ! -e "$here/generated" ]] || { echo "Refusing to overwrite generated root; use a fresh output or deliberate migration plan."; exit 2; }
 cd "$ag"; pwsh -NoProfile -File scripts/quality/run-md-ef-core-production-package.ps1 -SpecPath "$here/service-booking.md" -OutputRoot "$here/generated" -Clean ;;
*) echo "Usage: $0 {preflight|admin}"; exit 2 ;;
esac
