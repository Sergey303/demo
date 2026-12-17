#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
root=$(pwd -P)
current=$(git rev-parse --show-toplevel 2>/dev/null || true)
if [ -z "$current" ]; then git init -q .; elif [ "$current" != "$root" ]; then echo "Use a standalone copy outside the parent repository" >&2; exit 1; fi
git config --local core.hooksPath .githooks
