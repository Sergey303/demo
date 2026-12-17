#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
# Do not alter the working tree or the real index.
idx="$(mktemp)"
trap 'rm -f "$idx"' EXIT
cp "$(git rev-parse --git-path index)" "$idx"
export GIT_INDEX_FILE="$idx"
stage() {
  blob=$(git hash-object -w --stdin)
  git update-index --add --cacheinfo "100644,$blob,$1"
}
must_fail() {
  if .githooks/pre-commit > /dev/null 2>&1; then echo "FAIL accepted $1"; exit 1; fi
  git update-index --force-remove "$1"
}
printf 'public partial class Probe {}\n' | stage server/Probe.cs
must_fail server/Probe.cs
python3 -c 'print("x"*12289)' | stage server/Oversize.cs
must_fail server/Oversize.cs
printf 'test only' | stage server/.env
must_fail server/.env
printf '// partial in a comment\nclass Probe { string s = "partial"; }\n' | stage server/Probe.cs
.githooks/pre-commit >/dev/null
git update-index --force-remove server/Probe.cs
# The overall budget must reject a collection of individually legal files.
for i in 1 2 3; do python3 -c 'print("x"*12000)' | stage "server/Extra$i.txt"; done
if .githooks/pre-commit >/dev/null 2>&1; then echo 'FAIL aggregate byte budget'; exit 1; fi
for i in 1 2 3; do git update-index --force-remove "server/Extra$i.txt"; done
for i in $(seq 1 41); do printf x | stage "server/Extra$i.txt"; done
if .githooks/pre-commit >/dev/null 2>&1; then echo 'FAIL file count budget'; exit 1; fi
echo 'PASS staged partial, file size, aggregate size, file count, sensitive filenames, comments/strings'
