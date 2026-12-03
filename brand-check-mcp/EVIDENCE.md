# Verification — 2026-12-03, rdc-project
Base: 06f5325205316b0a52c3b1cf4dc0ac13392d4caf. Python 3.12.14, MCP 2.3.0.
- 11 deterministic tests passed: IDNA/input validation, WHOIS response parsing, RDAP positive/negative/error envelopes, FNS schema/challenge, Wayback response, unavailable search, snapshot parsing, no legal clearance.
- Actual official MCP SDK stdio tools/list and tools/call passed for Яндекс / yandex.ru / class 42. WHOIS found; DNS found; FNS found. Wayback returned no snapshot (not evidence that the domain has no history).
- Direct live RDAP for yandex.com returned a matching domain object and registry status.
- No Brave API key or normalized Rospatent snapshot configured. Live official CSV download attempt failed certificate verification; no insecure TLS fallback. Court/WIPO/Rospatent search results were not verified. Snapshot tests use synthetic fixtures.
- First smoke attempt used /tmp, where native shared objects could not be mapped; moving the venv to the workspace resolved it. The v2 SDK uses snake_case and plain-dict results may appear as JSON TextContent; the smoke handles both output shapes.
- No registration, no legal opinion, no claim that any brand is free.
