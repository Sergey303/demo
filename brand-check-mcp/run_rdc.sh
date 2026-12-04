#!/bin/sh
# Opt in to the local persistent RDC browser for public FNS/Rospatent tabs.
# This uses its existing site state; it never extracts credentials.
set -eu
cd "$(dirname "$0")"
export BRAND_BROWSER_CDP=http://127.0.0.1:9222
exec .venv/bin/python server.py
