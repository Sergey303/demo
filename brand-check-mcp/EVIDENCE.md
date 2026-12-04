# Verification — 2026-12-03, rdc-project
Base: 06f5325205316b0a52c3b1cf4dc0ac13392d4caf. Python 3.12.14, MCP 2.3.0.
- 11 deterministic tests passed: IDNA/input validation, WHOIS response parsing, RDAP positive/negative/error envelopes, FNS schema/challenge, Wayback response, unavailable search, snapshot parsing, no legal clearance.
- Actual official MCP SDK stdio tools/list and tools/call passed for Яндекс / yandex.ru / class 42. WHOIS found; DNS found; FNS found. Wayback returned no snapshot (not evidence that the domain has no history).
- Direct live RDAP for yandex.com returned a matching domain object and registry status.
- No Brave API key or normalized Rospatent snapshot configured. Live official CSV download attempt failed certificate verification; no insecure TLS fallback. Court/WIPO/Rospatent search results were not verified. Snapshot tests use synthetic fixtures.
- First smoke attempt used /tmp, where native shared objects could not be mapped; moving the venv to the workspace resolved it. The v2 SDK uses snake_case and plain-dict results may appear as JSON TextContent; the smoke handles both output shapes.
- No registration, no legal opinion, no claim that any brand is free.

## Independent review and follow-up
Codex CLI reviewed supplied source in read-only mode (filesystem sandbox could not create a namespace, so source was piped explicitly). No P0; two P1 and four P2 findings addressed: total network deadlines and identity encoding, ambiguous FNS empty/pending response, scoped search provenance and hostname validation, Wayback snapshot URL and timestamp, malformed CSV rows, DNS resolver startup. 14 deterministic tests passed and live stdio smoke passed again: DNS/WHOIS/FNS **and Wayback** found. This later archive observation supersedes the initial empty archive response for this sample. A synthetic nonexistent-name FNS request returned only {"rows":[]}; without a documented terminal marker the service deliberately abstains on ambiguous empty responses. This reduces negative coverage.

## Online registry search — 2026-12-03
Replaced CSV snapshot adapters with on-demand free public web UI searches; no registry dump. Headless Playwright Chromium on rdc-project:
- Official Rospatent: verified all three dataset checkboxes and fuzzy spelling mode, query Яндекс, 808 matches; first 10 rows include application 2024839259 and registrations. Counts may change.
- LinkMark: one anonymous free query Яндекс, 1645 registered marks; returned sample includes registration 739549 and classes 1–45, registration 165 and classes 35,42. Paid application details were not requested.
- Brand-Search public browser returned high-risk result for Яндекс; not integrated as an automatic provider due to free-query restrictions. Manual query link included.
- SudAct returned search unavailable; Yandex and DuckDuckGo produced challenges; no bypass or automated search results claimed. General web/court index still optional Brave key.
- 16 deterministic tests passed (new online result validation, missing browser, manual query links).

Official SDK stdio end-to-end smoke passed after integration: Rospatent and LinkMark found; WHOIS/DNS/FNS/Wayback found. No search API key.

Independent Codex review found query/result correlation, table scope, concurrency/rate limits and buffered output issues. Hardened with completed UI request correlation and count consistency, verified table headers and per-card extraction, per-process provider concurrency/cooldown, capped stream read. Final run: 17 Python tests and 2 Node tests passed; real stdio smoke passed with both Rospatent and LinkMark found. LinkMark's free anonymous search is limited to one query for the primary name per call, no retry; bulk automation permission is not established.

## Resilience regression — 2026-12-04
Repeated screening of Agentellect reproduced failures reported by another chat. Direct probes outside MCP confirmed system DNS failures and TLS/navigation timeouts for several external providers; no broad host network changes were made. Google DNS and Cloudflare DoH responded to direct probes. Implemented bounded Google DoH fallback for failed per-type DNS queries, explicit partial coverage, manual registry/history links, and browser failure stages. Direct live DNS adapter checks returned NXDOMAIN for all four record types on agentellect.ru and agentillect.com; neither domain is declared free. Codex review identified ambiguous negative DNS and hidden partial coverage; added owner/negative evidence validation, contradiction handling and regression tests. 23 Python + 2 Node tests pass. Full live source acceptance remains blocked by external source availability; no legal-clearance verdict or paid key is implied.
