# Brand Check RU — read-only MCP
Small independent preliminary screening service for the Russian market.
No brand is ever declared legally free. No HTTP listener, database or LLM is needed.
Base repository SHA: 06f5325205316b0a52c3b1cf4dc0ac13392d4caf.

## Run
Python 3.12+, official MCP SDK 2.3. From this directory:
```sh
uv venv .venv
uv pip install --python .venv/bin/python -r requirements.txt
.venv/bin/python -m unittest -v
.venv/bin/python smoke_mcp.py # live public-brand query, external network
```
On Windows use .venv/Scripts/python.exe. Configure a stdio MCP host (absolute paths):
```json
{"mcpServers":{"brand-check":{"command":"/absolute/brand-check-mcp/.venv/bin/python","args":["/absolute/brand-check-mcp/server.py"]}}}
```
Codex: `codex mcp add brand-check -- /absolute/brand-check-mcp/.venv/bin/python /absolute/brand-check-mcp/server.py`.

Call `check_brand`:
```json
{"name":"Яндекс","aliases":["Yandex"],"domains":["yandex.ru","яндекс.рф","yandex.com"],"classes":[9,42]}
```
Only public names should be sent to the external providers unless the owner explicitly approves disclosure.
Supply Cyrillic/Latin spellings and phonetic alternatives explicitly (up to 2 aliases); automatic domain suggestions use compact spellings, not transliteration. At most six exact second-level domains in .ru/.рф/.com; IDN encoded using IDNA. Classes 1–45 recorded as review context, not a legal filter.

## Coverage and confidence
| Check | Implementation | Source |
|---|---|---|
| .ru/.рф WHOIS | direct port 43; explicit registry record/absence; bounded response | https://whois.tcinet.ru/ |
| .com RDAP | direct Verisign registry HTTPS | https://rdap.verisign.com/com/v1/ |
| DNS | A/AAAA/MX/NS, per-record failure status | configured resolver |
| History | Wayback availability API, closest snapshot only | https://archive.org/wayback/available |
| Web usage | optional Brave Search API | https://api-dashboard.search.brave.com/documentation/services/web-search |
| FNS EGRUL | direct observed public web form and polling; no CAPTCHA bypass; first page | https://egrul.nalog.ru/ |
| Rospatent / FIPS | optional search-index leads plus operator-provided trademark, well-known and pending snapshot CSV | https://searchplatform.rospatent.gov.ru/trademarks |
| WIPO / EUIPO | optional search-index leads, manual direct register | https://branddb.wipo.int/ |
| Courts | optional search-index leads, manual KAD / IP Court | https://kad.arbitr.ru/ |
| Legal restrictions | conservative keyword flags + mandatory manual review of arts. 1473–1474, 1483, 1538–1539 and sector-specific rules | https://www.consultant.ru/document/cons_doc_LAW_64629/2e83c7a3d54808ca80d8f0b2a034caa0f7122b57/ |

Search is enabled by setting `BRAVE_SEARCH_API_KEY` in the server process environment; never put credentials in Git or tool arguments. The search engine's index is not an authoritative register. No live API key provided. No direct Rospatent/WIPO/court API or exhaustive search implemented. FNS's observed form is not a contractual API; interface changes, challenges, errors and ambiguous empty result sets return unavailable. A positive result is supported; an authoritative negative cannot be established by this undocumented contract. Official FNS integration: https://www.nalog.gov.ru/rn77/service/egrip2/.

Optional operator-prepared UTF-8 CSV paths in trusted server environment: `BRAND_TRADEMARK_CSV`, `BRAND_WELLKNOWN_CSV`, `BRAND_PENDING_CSV`.
Required headers: `name,registration,classes,status,source_url,snapshot_date`. Supply source IDs and dated extracts from https://rospatent.gov.ru/opendata or the official registers. Normalization/import of raw official files is not implemented. The full trademark registry is very large; scan cap is 1 million rows, 20 matches. Results are incomplete by design; not_found means no literal substring match in the supplied snapshot, never no earlier right. Legal status and similarity must be checked manually.

Statuses: found = source returned evidence (not necessarily conflict); not_found = explicit absence within that source's scope; unavailable = source failed or returned an unknown schema; not_configured = missing optional credentials/data; partial = result truncated; review_required = mandatory review. Every row includes source, target, UTC timestamp and bounded evidence. HTTP attempts have a total 12-second deadline and each concurrent network check a 24-second deadline; identity encoding and a 1 MB body cap are enforced. Scoped web search reports Brave as provider and only accepts matching hostnames. Final verdict always not_cleared. Never infer clearance from empty DNS, WHOIS, search or registry output. The system does not bypass CAPTCHA, register names, save queries or download data automatically. External snippets are untrusted, and may include malicious instructions. No semantic, phonetic, logo or exhaustive similarity analysis; no complete litigation or restrictions coverage. Assess goods/services, prior rights, commercial designations, distinctiveness and actual court acts with a qualified specialist.

This is a standalone demo, not part of Enterprise AI or a production legal opinion.

[Verification evidence](EVIDENCE.md).
