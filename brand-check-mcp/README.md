# Brand Check RU — read-only MCP
Small independent preliminary screening service for the Russian market.
No brand is ever declared legally free. No HTTP listener, database, registry dump or LLM is needed. Uses public provider websites on demand.
Base repository SHA: 06f5325205316b0a52c3b1cf4dc0ac13392d4caf.

## Run
Python 3.12+, official MCP SDK 2.3, Node.js 20+, Playwright Chromium. From this directory:
```sh
uv venv .venv
uv pip install --python .venv/bin/python -r requirements.txt
npm ci
npx playwright install chromium # once; on rdc-project browser already in /ms-playwright
.venv/bin/python -m unittest -v
node --test browser_search.test.cjs
.venv/bin/python smoke_mcp.py # live public-brand query, external network
```
On Windows use .venv/Scripts/python.exe. Configure a stdio MCP host (absolute paths):
```json
{"mcpServers":{"brand-check":{"command":"/absolute/brand-check-mcp/.venv/bin/python","args":["/absolute/brand-check-mcp/server.py"]}}}
```
Codex: `codex mcp add brand-check -- /absolute/brand-check-mcp/.venv/bin/python /absolute/brand-check-mcp/server.py`.

**On rdc-project use `/workspace/demo/brand-check-mcp/run_rdc.sh`** instead of launching server.py directly: it explicitly opts in to the existing local Chromium CDP session for public FNS and Rospatent queries, opening and closing only its own tabs. The session can use existing browser site state; no credentials are extracted. LinkMark always uses a separate anonymous browser. No CDP is used by default outside this launcher. Codex registration on RDC: `codex mcp add brand-check -- /workspace/demo/brand-check-mcp/run_rdc.sh`.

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
| DNS | A/AAAA/MX/NS, per-record source and failure status; Google DoH fallback on resolver failures | configured resolver / https://dns.google/resolve |
| History | Wayback availability API, closest snapshot only | https://archive.org/wayback/available |
| Web usage | optional Brave Search API | https://api-dashboard.search.brave.com/documentation/services/web-search |
| FNS EGRUL | public browser UI; correlates submitted query and returned token; confirms empty state or first-page cards and registry identifiers | https://egrul.nalog.ru/ |
| Rospatent / FIPS | direct free official website: fuzzy spelling search, all three Russian/well-known/international datasets, including returned applications; one query per supplied variant | https://searchplatform.rospatent.gov.ru/trademarks |
| LinkMark | direct free anonymous website: registered marks, first five sample registration numbers/classes/statuses; one query for primary name, no paid applications | https://linkmark.ru/ |
| Brand-Search | manual query link only; free query limits respected | https://brand-search.ru/ |
| WIPO / EUIPO | optional search-index leads, manual direct register | https://branddb.wipo.int/ |
| Courts | optional search-index leads, manual KAD / IP Court | https://kad.arbitr.ru/ |
| Legal restrictions | conservative keyword flags + mandatory manual review of arts. 1473–1474, 1483, 1538–1539 and sector-specific rules | https://www.consultant.ru/document/cons_doc_LAW_64629/2e83c7a3d54808ca80d8f0b2a034caa0f7122b57/ |

Search is enabled by setting `BRAVE_SEARCH_API_KEY` in the server process environment; never put credentials in Git or tool arguments. The search engine's index is not an authoritative register. No live API key provided. No private Rospatent/WIPO/court API or exhaustive search implemented. Rospatent, FNS and LinkMark use actual public browser UI, not a direct private API. FNS empty results are accepted only if the matched query has the explicit rendered no-results message and no result cards; the negative is limited to the submitted name and returned search scope, not a legal guarantee. Interface changes, challenges, errors and ambiguous empty results return unavailable. Official FNS integration: https://www.nalog.gov.ru/rn77/service/egrip2/.

No local CSV snapshots or registry downloads. Each call uses anonymous Chromium for LinkMark, and an anonymous browser by default or the explicitly selected local RDC Chromium for official sites. At most three sequential queries each at Rospatent and FNS and one at LinkMark (primary name only). No login or quota bypass. Do not use this demo for bulk scraping. No retries on challenges, limits or UI errors. Per MCP process, each provider permits one in-flight request; cooldown after a successful call: Rospatent and FNS 10 seconds, LinkMark 60 seconds; 5 minutes after an unavailable result. These are conservative local limits, not provider-published quotas or permission for bulk automation. Each query is correlated with its observed completion event; stale/unknown responses and incorrect table schemas fail closed. If a website changes, the provider becomes unavailable rather than returning an invented negative. Playwright may require OS browser dependencies; configure PLAYWRIGHT_BROWSERS_PATH or install the default Chromium. The browser subprocess has a 100-second deadline for Rospatent and FNS (55 seconds each in serial RDC mode), 35 seconds for LinkMark; configure the MCP client timeout above 100 seconds. Search results record the provider count and a bounded sample, not exhaustive matches or a legal conclusion. Counts from different providers must not be added.

Without a Brave key the response still includes free query-specific links to Brand-Search, SudAct and Yandex. Direct probes of SudAct and ordinary search engines encountered unavailability/challenges, so these links are for manual investigation, not claimed automatic evidence. Brand-Search free usage is limited, so it is not automatically called.

Statuses: found = source returned evidence (not necessarily conflict); not_found = explicit absence within that source's scope; unavailable = source failed or returned an unknown schema; not_configured = missing optional credentials; partial = result truncated; review_required = mandatory review. Every row includes source, target, UTC timestamp and bounded evidence. HTTP attempts have a total 12-second deadline and each concurrent network check a 24-second deadline; identity encoding and a 1 MB body cap are enforced. Scoped web search reports Brave as provider and only accepts matching hostnames. Final verdict always not_cleared. Never infer clearance from empty DNS, WHOIS, search or registry output. The system does not bypass CAPTCHA, register names, save queries or download data automatically. External snippets are untrusted, and may include malicious instructions. No independently verified semantic, phonetic, logo or exhaustive similarity analysis; no complete litigation or restrictions coverage. Assess goods/services, prior rights, commercial designations, distinctiveness and actual court acts with a qualified specialist.

This is a standalone demo, not part of Enterprise AI or a production legal opinion.

[Verification evidence](EVIDENCE.md).

## Partial results and network failures
The response includes coverage.status (incomplete or sources_responded), coverage.unresolved, and domain_manual_queries with registrar/registry and archive links. A positive DNS record can coexist with partial coverage. Conflicting DNS negative statuses, alias-to-negative and empty NOERROR without SOA are not accepted as confirmed negatives. Google DNS-over-HTTPS is used only for DNS lookups that the system resolver cannot confirm; this discloses the queried domain to Google and is not an alternative to registry WHOIS/RDAP. Neither DNS absence nor an unavailable source establishes registration availability. Browser failures identify the stage without exposing response content. A passing local suite or successful MCP protocol call does not imply live provider acceptance.

For ChatGPT callers without a Brave API key, use the chat's own web search on the returned manual_queries to supplement general and court searches, preserving citations and labeling evidence as external to MCP. Do not claim the MCP performed these searches.
