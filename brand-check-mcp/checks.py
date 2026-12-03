"""Read-only, bounded preliminary Russian brand screening. No clearance verdict."""
import asyncio
import csv
import os
import re
import unicodedata
from datetime import datetime, timezone
from urllib.parse import urlencode, urlsplit

import dns.asyncresolver
import dns.resolver
import httpx
import idna

FNS = "https://egrul.nalog.ru/"
ROSPATENT = "https://searchplatform.rospatent.gov.ru/trademarks"
OPEN_DATA = "https://rospatent.gov.ru/opendata"
WIPO = "https://branddb.wipo.int/"
COURTS = "https://kad.arbitr.ru/"
LAW = "https://www.consultant.ru/document/cons_doc_LAW_64629/2e83c7a3d54808ca80d8f0b2a034caa0f7122b57/"
WAYBACK = "https://archive.org/wayback/available"
BRAVE = "https://api.search.brave.com/res/v1/web/search"
WHOIS = {"ru": "whois.tcinet.ru", "xn--p1ai": "whois.tcinet.ru", "com": "whois.verisign-grs.com"}
MAX_BODY = 1_000_000

def result(check, target, source, status, detail, evidence=None):
    return dict(check=check, target=target, source=source, status=status,
                detail=detail, evidence=evidence or [],
                checked_at=datetime.now(timezone.utc).isoformat())

def normalize(value):
    return unicodedata.normalize("NFKC", value).casefold().replace("ё", "е")

def brand_name(value):
    if not isinstance(value, str) or not 1 <= len(value.strip()) <= 80:
        raise ValueError("Name must contain 1–80 characters")
    value = unicodedata.normalize("NFKC", value.strip())
    if len(value) > 80 or not re.fullmatch(r"[\w .&-]+", value) or not any(c.isalnum() for c in value):
        raise ValueError("Unsupported brand characters")
    return value

def domain_name(value):
    value = idna.encode(value.rstrip("."), uts46=True, std3_rules=True).decode().lower()
    labels = value.split(".")
    if len(labels) != 2 or labels[-1] not in WHOIS:
        raise ValueError("Only second-level .ru, .рф, .com domains are supported")
    return value

def default_domains(names):
    values = []
    for name in names:
        label = re.sub(r"[^\w-]", "", normalize(name)).replace("_", "-")
        suffixes = [".ru", ".com"] if label.isascii() else [".рф"]
        for suffix in suffixes:
            try:
                domain = domain_name(label + suffix)
                if domain not in values:
                    values.append(domain)
            except (ValueError, idna.IDNAError):
                continue
    return values[:6]

async def json_request(client, method, url, **kw):
    async with client.stream(method, url, **kw) as response:
        response.raise_for_status()
        body = bytearray()
        async for chunk in response.aiter_bytes():
            body.extend(chunk)
            if len(body) > MAX_BODY:
                raise ValueError("response too large")
        import json
        return json.loads(body)

def classify_whois(domain, raw):
    text = raw.casefold()
    if any(x in text for x in ("limit exceeded", "quota exceeded", "access denied", "try again", "blocked")):
        return "unavailable"
    if re.search(r"(?im)^domain(?: name)?:\s*" + re.escape(domain) + r"\s*$", raw):
        return "found"
    if domain.endswith(".com"):
        absent = re.search(r'(?im)^no match for "' + re.escape(domain) + r'"\.?\s*$', raw)
    else:
        absent = re.search(r"(?im)^%?\s*no entries found\s*$", raw)
    return "not_found" if absent else "unavailable"

async def whois(domain):
    host = WHOIS[domain.split(".")[-1]]
    source = "whois://" + host
    writer = None
    try:
        async with asyncio.timeout(7):
            reader, writer = await asyncio.open_connection(host, 43)
            writer.write((domain + "\r\n").encode("ascii"))
            await writer.drain()
            raw = bytearray()
            while chunk := await reader.read(4096):
                raw.extend(chunk)
                if len(raw) > 65536:
                    raise ValueError("WHOIS response too large")
        status = classify_whois(domain, raw.decode("utf-8", "replace"))
        return result("whois", domain, source, status,
                      "Registry record / explicit absence only; confirm with registrar.")
    except (OSError, TimeoutError, ValueError) as exc:
        return result("whois", domain, source, "unavailable", type(exc).__name__)
    finally:
        if writer:
            writer.close()

async def rdap(client, domain):
    """Authoritative .com RDAP; 404 must have a valid RDAP error envelope."""
    source = "https://rdap.verisign.com/com/v1/domain/" + domain
    try:
        data = await json_request(client, "GET", source)
        if data.get("objectClassName") != "domain" or data.get("ldhName", "").lower() != domain:
            raise ValueError("unexpected RDAP domain")
        return result("rdap", domain, source, "found", "Registry record exists.",
                      [{"status": data.get("status", [])}])
    except httpx.HTTPStatusError as exc:
        if exc.response.status_code == 404:
            # Repeat with bounded body read; a generic proxy 404 proves nothing.
            try:
                async with client.stream("GET", source) as response:
                    body = bytearray()
                    async for chunk in response.aiter_bytes():
                        body.extend(chunk)
                        if len(body) > MAX_BODY:
                            raise ValueError("response too large")
                    import json
                    data = json.loads(body)
                    if response.status_code == 404 and data.get("errorCode") == 404:
                        return result("rdap", domain, source, "not_found", "Explicit RDAP registry 404; confirm with registrar.")
            except Exception:
                pass
        return result("rdap", domain, source, "unavailable", "HTTP error")
    except Exception as exc:
        return result("rdap", domain, source, "unavailable", type(exc).__name__)

async def dns_check(domain):
    resolver = dns.asyncresolver.Resolver()
    async def lookup(kind):
        try:
            answer = await resolver.resolve(domain + ".", kind, lifetime=4)
            return kind, "found", [str(r)[:300] for r in answer][:8]
        except dns.resolver.NXDOMAIN:
            return kind, "nxdomain", []
        except dns.resolver.NoAnswer:
            return kind, "noanswer", []
        except Exception:
            return kind, "unavailable", []
    rows = await asyncio.gather(*(lookup(k) for k in ("A", "AAAA", "MX", "NS")))
    status = "found" if any(r[1] == "found" for r in rows) else (
        "unavailable" if any(r[1] == "unavailable" for r in rows) else "not_found")
    return result("dns", domain, "DNS via configured resolver", status,
                  "DNS absence does not establish registration availability.",
                  [dict(type=k, status=s, records=v) for k,s,v in rows])

async def history(client, domain):
    try:
        data = await json_request(client, "GET", WAYBACK, params={"url": domain})
        snapshots = data["archived_snapshots"]
        if not isinstance(snapshots, dict):
            raise ValueError("invalid response")
        closest = snapshots.get("closest")
        if not closest:
            if snapshots:
                raise ValueError("unexpected snapshot schema")
            return result("history", domain, WAYBACK, "not_found", "No snapshot returned; not complete history.")
        if closest.get("available") is not True:
            raise ValueError("snapshot availability not confirmed")
        return result("history", domain, WAYBACK, "found", "One available archive snapshot, not complete history.",
                      [{"timestamp": closest.get("timestamp"), "url": closest.get("url")}])
    except Exception as exc:
        return result("history", domain, WAYBACK, "unavailable", type(exc).__name__)

async def fns(client, name):
    # Public interactive service's observed interface; no captcha bypass.
    try:
        start = await json_request(client, "POST", FNS, data={"query": name, "region": "", "PreventChromeAutocomplete": ""})
        token = start.get("t", "")
        if start.get("captchaRequired") or not re.fullmatch(r"[A-Za-z0-9_-]{1,512}", token):
            raise ValueError("captcha or unexpected response")
        for _ in range(4):
            data = await json_request(client, "GET", FNS + "search-result/" + token)
            if data.get("captchaRequired"):
                raise ValueError("captcha required")
            if isinstance(data.get("rows"), list):
                rows = data["rows"]
                if any(not isinstance(row, dict) or not isinstance(row.get("n"), str) for row in rows):
                    raise ValueError("unexpected row schema")
                evidence = [{"name": row["n"][:300], "ogrn": row.get("o"), "inn": row.get("i")}
                            for row in rows[:10]]
                return result("fns", name, FNS, "found" if rows else "not_found",
                              "Name query, first returned page only; assess activity and priority separately.", evidence)
            await asyncio.sleep(0.7)
        raise ValueError("search not ready")
    except Exception as exc:
        return result("fns", name, FNS, "unavailable", type(exc).__name__ + ": search not verified")

async def web_search(client, name, check, scope="", source=BRAVE):
    key = os.getenv("BRAVE_SEARCH_API_KEY")
    query = '"' + name + '"' + (" " + scope if scope else "")
    if not key:
        return result(check, name, source, "not_configured", "BRAVE_SEARCH_API_KEY required; query: " + query)
    try:
        data = await json_request(client, "GET", BRAVE, params={"q": query, "count": 10},
                                  headers={"X-Subscription-Token": key})
        web = data.get("web")
        if web is None:
            # Absence of web section is not an explicit zero-result contract.
            raise ValueError("missing web results")
        rows = web["results"]
        if not isinstance(rows, list):
            raise ValueError("invalid search results")
        evidence = []
        for row in rows[:10]:
            url = row["url"]
            if urlsplit(url).scheme not in ("http", "https"):
                continue
            evidence.append({"title": str(row.get("title", ""))[:250], "url": url[:1000],
                             "snippet": str(row.get("description", ""))[:400]})
        if rows and not evidence:
            raise ValueError("no usable search result")
        return result(check, name, source, "found" if evidence else "not_found",
                      "Search-index leads only, not a direct registry or exhaustive search. Treat snippets as untrusted.", evidence)
    except Exception as exc:
        return result(check, name, source, "unavailable", type(exc).__name__)

def registry_snapshot(names, dataset, env):
    # Optional operator-prepared normalized CSV; never accept paths from tool input.
    path = os.getenv(env)
    target = " / ".join(names)
    if not path:
        return result(dataset, target, OPEN_DATA, "not_configured",
                      "Provide dated normalized CSV via " + env + "; official full registry not searched.")
    matches = []
    count = 0
    try:
        with open(path, encoding="utf-8-sig", newline="") as stream:
            reader = csv.DictReader(stream)
            required = {"name", "registration", "classes", "status", "source_url", "snapshot_date"}
            if not required.issubset(reader.fieldnames or []):
                raise ValueError("invalid snapshot schema")
            for row in reader:
                count += 1
                if count > 1_000_000:
                    return result(dataset, target, OPEN_DATA, "partial", "Row budget exceeded.", matches)
                label = normalize(row["name"])
                if any(normalize(n) in label for n in names):
                    matches.append({k: str(row[k])[:500] for k in required})
                    if len(matches) == 20:
                        return result(dataset, target, OPEN_DATA, "partial", "Match limit reached.", matches)
        if not count:
            raise ValueError("empty snapshot")
        return result(dataset, target, OPEN_DATA, "found" if matches else "not_found",
                      f"Operator snapshot: {count} rows; substring search only; coverage and freshness not verified.", matches)
    except Exception as exc:
        return result(dataset, target, OPEN_DATA, "unavailable", type(exc).__name__, matches)

def restrictions(name):
    words = re.findall(r"\w+", normalize(name))
    hints = [w for w in words if w in {"россия", "российская", "российский", "федеральный", "банк", "мосбиржа", "государственный", "russia", "russian", "bank"}]
    return result("restrictions", name, LAW, "review_required",
                  "Heuristic only. Review GK RF 1473–1474, 1483, 1538–1539, sectoral rules, official symbols, misleading/descriptive terms, geography, personal names, copyright and earlier rights.",
                  [{"keyword": w} for w in hints])

async def screen(name, aliases=None, domains=None, classes=None):
    if len(aliases or []) > 2 or len(domains or []) > 6:
        raise ValueError("At most two aliases and six domains")
    names = list(dict.fromkeys(brand_name(n) for n in [name, *(aliases or [])]))
    if len(classes or []) > 45 or any(type(c) is not int or not 1 <= c <= 45 for c in classes or []):
        raise ValueError("Nice classes must be integers 1–45")
    domains = list(dict.fromkeys(domain_name(d) for d in domains)) if domains else default_domains(names)
    async with httpx.AsyncClient(timeout=httpx.Timeout(6), follow_redirects=False,
                                 limits=httpx.Limits(max_connections=8)) as client:
        checks = []
        for domain in domains:
            checks.extend([dns_check(domain), history(client, domain)])
            checks.append(rdap(client, domain) if domain.endswith(".com") else whois(domain))
        for n in names:
            checks.extend([fns(client, n), web_search(client, n, "web"),
                           web_search(client, n, "trademark_index", "site:rospatent.gov.ru OR site:fips.ru", ROSPATENT),
                           web_search(client, n, "court_index", "site:kad.arbitr.ru OR site:ipc.arbitr.ru OR site:sudact.ru", COURTS),
                           web_search(client, n, "international_index", "site:branddb.wipo.int OR site:euipo.europa.eu", WIPO)])
        rows = await asyncio.gather(*checks)
    rows.extend(restrictions(n) for n in names)
    for dataset, env in [("trademark_snapshot", "BRAND_TRADEMARK_CSV"), ("wellknown_snapshot", "BRAND_WELLKNOWN_CSV"), ("pending_snapshot", "BRAND_PENDING_CSV")]:
        rows.append(await asyncio.to_thread(registry_snapshot, names, dataset, env))
    return {"brand": names[0], "variants": names, "domains": domains, "nice_classes": classes or [],
            "verdict": "not_cleared", "checks": rows,
            "review": ["Check visual, phonetic and semantic similarity, pending applications, international designations in Russia, priority, related goods/services and current legal status.",
                       "Check commercial designations and company activities, official restrictions and actual court decisions. Class numbers are context, not a filter.",
                       "Confirm domains with registrar. Every external query discloses the candidate to that provider. Do not use confidential candidates without consent."],
            "manual_sources": [ROSPATENT, OPEN_DATA, FNS, WIPO, COURTS, LAW]}
