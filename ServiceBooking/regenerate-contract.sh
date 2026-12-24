#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
ag="${APPFORGE_ROOT:-/workspace/.servicebooking-appforge-8fc3a29}"
cd "$here"
cfg="$here/generated/manifest/booking-contract.appsettings.json"
python3 - "$cfg" <<'PY'
import json,sys
from pathlib import Path
p=Path('generated/manifest/backend-contract.appsettings.json')
x=json.loads(p.read_text())
x['Output']['Root']=str(Path('generated/booking-contract').resolve())
Path(sys.argv[1]).write_text(json.dumps(x,indent=2))
PY
dotnet "$ag/src/generation/CanonicalBackendContractGeneration/bin/Debug/net10.0/CanonicalBackendContractGeneration.dll" "$cfg"
PYTHONPATH="$ag/src/generation/BackendContractWebTsGeneration/src" python3 -m backend_contract_web_ts_generation.cli pipeline --contract-root "$here/generated/booking-contract" --output-root "$here/generated/booking-client" --no-realtime
