#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/server"
tmp=$(mktemp -d)
dotnet build --nologo >/dev/null
MARKET_ENABLE_RESET=1 MARKET_DB="$tmp/smoke.db" dotnet bin/Debug/net10.0/Market.dll --urls http://127.0.0.1:5189 > "$tmp/server.log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; rm -rf "$tmp"' EXIT
for i in {1..50}; do if curl -fsS http://127.0.0.1:5189/api/report > "$tmp/report.json" 2>/dev/null; then break; fi; sleep .2; done
python3 - "$tmp/report.json" <<'PY'
import json,sys
d=json.load(open(sys.argv[1])); t=next(r for r in d['summary'] if r['dimension']=='total')
assert (t['revenue'],t['cogs'],t['expenses'],t['profit'])==(690000,400000,129000,161000),t
assert sum(s['value'] for s in d['stock'])==280000
assert [a['value'] for a in d['sales'][0]['allocations']]==[80000,100000]
print('PASS HTTP baseline / SQL report / FIFO allocations')
PY
curl -fsS http://127.0.0.1:5189/ | grep -q 'MARKET'
echo 'PASS frontend served'
curl -fsS -H 'X-MARKET-Intent: write' -H 'Content-Type: application/json' -d '{"date":"2026-11-30","kind":"receipt","product":"A","market":"","qty":1,"unit":50000,"commission":0,"logistics":0,"advertising":0}' http://127.0.0.1:5189/api/operations >/dev/null
curl -fsS 'http://127.0.0.1:5189/api/report?from=2026-12-05&to=2026-12-05' | python3 -c 'import sys,json;d=json.load(sys.stdin);assert d["sales"][0]["cogs"]==130000;print("PASS retroactive mutation + period")'
code=$(curl -s -o /dev/null -w '%{http_code}' -H 'X-MARKET-Intent: write' -H 'Content-Type: application/json' -d '{"date":"2026-11-28","kind":"sale","product":"A","market":"WB","qty":1,"unit":100,"commission":0,"logistics":0,"advertising":0}' http://127.0.0.1:5189/api/operations)
test "$code" = 400
curl -fsS 'http://127.0.0.1:5189/api/report?from=2026-12-05&to=2026-12-05' | python3 -c 'import sys,json;assert json.load(sys.stdin)["sales"][0]["cogs"]==130000'
echo 'PASS overselling rejected without mutation'
curl -fsS -X POST -H "X-MARKET-Intent: write" http://127.0.0.1:5189/api/reset >/dev/null
curl -fsS http://127.0.0.1:5189/api/report | python3 -c 'import sys,json;assert next(r for r in json.load(sys.stdin)["summary"] if r["dimension"]=="total")["profit"]==161000'
echo 'PASS reset'
code=$(curl -s -o /dev/null -w '%{http_code}' -H 'X-MARKET-Intent: write' -H 'Content-Type: application/json' -d '{"date":"2026-12-08","kind":"sale","product":"A","market":"Ozon","qty":1,"commission":0,"logistics":0,"advertising":0}' http://127.0.0.1:5189/api/operations)
test "$code" = 400
echo 'PASS missing required price rejected'
curl -fsS -H 'X-MARKET-Intent: write' -H 'Content-Type: application/json' -d '{"date":"2026-12-08","kind":"sale","product":"A","market":"Ozon","qty":1,"unit":200000,"commission":0,"logistics":0,"advertising":0}' http://127.0.0.1:5189/api/operations >/dev/null
test "$(python3 -c 'import sqlite3,sys;print(sqlite3.connect(sys.argv[1]).execute("select count(*) from sale_facts").fetchone()[0])' "$tmp/smoke.db")" = 4
curl -fsS 'http://127.0.0.1:5189/api/report?from=2026-12-01&to=2026-12-05' >/dev/null
test "$(python3 -c 'import sqlite3,sys;print(sqlite3.connect(sys.argv[1]).execute("select count(*) from sale_facts").fetchone()[0])' "$tmp/smoke.db")" = 4
echo 'PASS write updates facts atomically; narrow GET preserves full facts'


curl -fsS 'http://127.0.0.1:5189/api/report?details=false' | python3 -c 'import sys,json;d=json.load(sys.stdin);assert not d["sales"] and not d["receipts"] and d["summary"];print("PASS compact report")'
python3 - <<'PYTEST'
import concurrent.futures, json, urllib.request
def write(i):
    op=dict(date="2026-12-08",kind="receipt",product="B",market="",qty=1,unit=100+i,commission=0,logistics=0,advertising=0)
    req=urllib.request.Request("http://127.0.0.1:5189/api/operations",data=json.dumps(op).encode(),headers={"Content-Type":"application/json","X-MARKET-Intent":"write"})
    with urllib.request.urlopen(req) as res: return json.load(res)["id"]
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool: ids=list(pool.map(write,range(8)))
assert len(set(ids))==8,ids
with urllib.request.urlopen("http://127.0.0.1:5189/api/report") as res: result=json.load(res)
assert next(x for x in result["stock"] if x["product"]=="B")["qty"]==11
print("PASS 8 concurrent writes, unique ids, no lost stock")
PYTEST

test "$(curl -s -o /dev/null -w '%{http_code}' -X POST http://127.0.0.1:5189/api/reset)" = 403
test "$(curl -s -o /dev/null -w '%{http_code}' -X POST -H 'X-MARKET-Intent: write' -H 'Origin: https://foreign.invalid' http://127.0.0.1:5189/api/reset)" = 403
test "$(curl -s -o /dev/null -w '%{http_code}' -H 'Host: foreign.invalid' http://127.0.0.1:5189/api/report)" = 400
echo 'PASS cross-origin POST, missing intent, foreign host rejected'
