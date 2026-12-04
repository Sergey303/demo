"""Read-only, bounded preliminary Russian brand screening. No clearance verdict."""
import asyncio
import os
import json
import signal
import time
from pathlib import Path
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
LINKMARK = "https://linkmark.ru/"
BRAND_SEARCH = "https://brand-search.ru/search/"
SUDACT = "https://sudact.ru/arbitral/doc/"
WIPO = "https://branddb.wipo.int/"
COURTS = "https://kad.arbitr.ru/"
LAW = "https://www.consultant.ru/document/cons_doc_LAW_64629/2e83c7a3d54808ca80d8f0b2a034caa0f7122b57/"
WAYBACK = "https://archive.org/wayback/available"
BRAVE = "https://api.search.brave.com/res/v1/web/search"
DOH = "https://dns.google/resolve"
CCTLD_WHOIS = "https://cctld.ru/service/whois/"
DNS_TYPES = {"A": 1, "AAAA": 28, "MX": 15, "NS": 2}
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

async def json_request(client, method, url, *, allow_404=False, **kw):
    headers = {"Accept-Encoding": "identity", **kw.pop("headers", {})}
    async with asyncio.timeout(12):
        async with client.stream(method, url, headers=headers, **kw) as response:
            if response.status_code != 404 or not allow_404:
                response.raise_for_status()
            if response.headers.get("Content-Encoding", "identity").lower() != "identity":
                raise ValueError("compressed response not accepted")
            body = bytearray()
            async for chunk in response.aiter_bytes(chunk_size=16384):
                if len(body) + len(chunk) > MAX_BODY:
                    raise ValueError("response too large")
                body.extend(chunk)
            import json
            data = json.loads(body)
            return (response.status_code, data) if allow_404 else data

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
        code, data = await json_request(client, "GET", source, allow_404=True)
        if code == 404 and data.get("errorCode") == 404:
            return result("rdap", domain, source, "not_found", "Explicit RDAP registry 404; confirm with registrar.")
        if code != 200 or data.get("objectClassName") != "domain" or data.get("ldhName", "").lower() != domain:
            raise ValueError("unexpected RDAP domain")
        return result("rdap", domain, source, "found", "Registry record exists.",
                      [{"status": data.get("status", [])}])
    except Exception as exc:
        return result("rdap", domain, source, "unavailable", type(exc).__name__)

def parse_doh(data, domain, kind):
    question = data.get("Question")
    qtype = DNS_TYPES[kind]
    if not isinstance(question, list) or len(question) != 1 or not isinstance(question[0], dict):
        raise ValueError("missing DNS question")
    if str(question[0].get("name","")).rstrip(".").lower() != domain.lower() or question[0].get("type") != qtype or data.get("TC") is not False:
        raise ValueError("mismatched or truncated DNS reply")
    status = data.get("Status")
    if type(status) is not int or status not in (0,3):
        raise ValueError("DNS error")
    answers = data.get("Answer", [])
    if not isinstance(answers, list) or any(not isinstance(x,dict) for x in answers):
        raise ValueError("invalid DNS answer")
    if status == 3:
        if answers:
            raise ValueError("ambiguous DNS alias / NXDOMAIN")
        return "nxdomain", []
    # Only accept records explicitly attached to the queried owner. Do not
    # treat an unrelated record or a CNAME chain as proof of absence.
    records = [x["data"][:300] for x in answers if x.get("type") == qtype and
               str(x.get("name","")).rstrip(".").lower() == domain.lower() and isinstance(x.get("data"),str)]
    if records:
        return "found", records[:8]
    if answers:
        raise ValueError("DNS alias or unexpected answer")
    authority = data.get("Authority", [])
    if not isinstance(authority, list) or not any(
        isinstance(x, dict) and x.get("type") == 6 and
        isinstance(x.get("name"), str) and
        (domain.lower() == x["name"].rstrip(".").lower() or
         domain.lower().endswith("." + x["name"].rstrip(".").lower()) or x["name"] == ".")
        and isinstance(x.get("data"), str) and x["data"].strip()
        for x in authority
    ):
        raise ValueError("empty DNS reply without SOA")
    return "noanswer", []

def system_negative(exc, domain):
    """Accept negatives only for the requested owner, not an alias target."""
    try:
        qname = dns.name.from_text(domain + ".")
        nx = isinstance(exc, dns.resolver.NXDOMAIN)
        response = exc.response(qname) if nx else exc.response()
        if (len(response.question) != 1 or response.question[0].name != qname or
            response.canonical_name() != qname or response.answer):
            return "unavailable"
        if nx and response.rcode() == 3:
            return "nxdomain"
        if not nx and response.rcode() == 0 and any(
            rr.rdtype == 6 and qname.is_subdomain(rr.name) for rr in response.authority
        ):
            return "noanswer"
    except Exception:
        pass
    return "unavailable"

def dns_status(rows):
    statuses = {r[1] for r in rows}
    if "found" in statuses:
        return "found"
    if statuses in ({"nxdomain"}, {"noanswer"}):
        return "not_found"
    return "unavailable"

async def doh_lookup(client, domain, kind):
    try:
        data = await json_request(client, "GET", DOH, params={"name":domain,"type":kind})
        status, records = parse_doh(data,domain,kind)
        return kind,status,records,DOH
    except Exception:
        return kind,"unavailable",[],DOH

async def dns_check(domain, client=None):
    try:
        resolver = dns.asyncresolver.Resolver()
    except Exception:
        resolver = None
    async def lookup(kind):
        try:
            if resolver is None:
                raise RuntimeError("resolver unavailable")
            answer = await resolver.resolve(domain + ".", kind, lifetime=4)
            return kind, "found", [str(r)[:300] for r in answer][:8], "system DNS"
        except (dns.resolver.NXDOMAIN, dns.resolver.NoAnswer) as exc:
            return kind, system_negative(exc, domain), [], "system DNS"
        except Exception:
            return kind, "unavailable", [], "system DNS"
    rows = await asyncio.gather(*(lookup(k) for k in DNS_TYPES))
    if client is not None and any(r[1] == "unavailable" for r in rows):
        rows = await asyncio.gather(*(doh_lookup(client,domain,r[0]) if r[1] == "unavailable" else asyncio.sleep(0,result=r) for r in rows))
    status = dns_status(rows)
    sources = {r[3] for r in rows}
    source = "DNS via configured resolver" if sources == {"system DNS"} else DOH if sources == {DOH} else "system DNS + " + DOH
    return result("dns", domain, source, status,
                  "DNS absence does not establish registration availability.",
                  [dict(type=k, status=s, records=v, source=src) for k,s,v,src in rows])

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
        if (closest.get("available") is not True or
                not re.fullmatch(r"[0-9]{14}", str(closest.get("timestamp", ""))) or
                urlsplit(str(closest.get("url", ""))).scheme not in ("http", "https") or
                urlsplit(str(closest.get("url", ""))).hostname != "web.archive.org"):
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
            if data.get("captchaRequired") or data.get("error") or data.get("errors"):
                raise ValueError("challenge or error")
            if isinstance(data.get("rows"), list):
                rows = data["rows"]
                if not rows:
                    # No documented terminal empty-result contract. Poll instead
                    # of treating an empty intermediate/error result as absence.
                    await asyncio.sleep(0.7)
                    continue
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

async def web_search(client, name, check, scope=""):
    source = BRAVE
    hosts = re.findall(r"site:([a-z0-9.-]+)", scope)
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
            parsed = urlsplit(url)
            if parsed.scheme not in ("http", "https") or not parsed.hostname:
                continue
            if hosts and not any(parsed.hostname == h or parsed.hostname.endswith("." + h) for h in hosts):
                continue
            evidence.append({"title": str(row.get("title", ""))[:250], "url": url[:1000],
                             "snippet": str(row.get("description", ""))[:400]})
        if rows and not evidence:
            raise ValueError("no usable search result")
        return result(check, name, source, "found" if evidence else "not_found",
                      "Search-index leads only, not a direct registry or exhaustive search. Treat snippets as untrusted.", evidence)
    except Exception as exc:
        return result(check, name, source, "unavailable", type(exc).__name__)

BROWSER_SCRIPT = Path(__file__).resolve().with_name("browser_search.cjs")
BROWSER_SOURCES = {"rospatent": ROSPATENT, "linkmark": LINKMARK, "fns": FNS}
BROWSER_FIELDS = {
    "rospatent": ("application", "registration", "kind", "filed", "registered", "holder"),
    "linkmark": ("registration", "classes", "status"),
    "fns": ("name", "ogrn", "inn"),
}

def browser_result(provider, name, entry):
    source = BROWSER_SOURCES[provider]
    def unavailable():
        return result(provider, name, source, "unavailable", "Public search did not return a verified result; try the website manually.")
    if not isinstance(entry, dict) or entry.get("name") != name:
        return unavailable()
    if entry.get("error"):
        return result(provider, name, source, "unavailable", str(entry["error"])[:180])
    total, rows = entry.get("total"), entry.get("rows")
    if type(total) is not int or total < 0 or not isinstance(rows, list) or len(rows) > min(total, 10):
        return unavailable()
    if provider == "rospatent" and (entry.get("datasets") != ["ТЗ РФ", "Общеизвестные ТЗ РФ", "Международные ТЗ"] or entry.get("mode") != "fuzzy spelling"):
        return unavailable()
    if provider == "fns" and entry.get("confirmed_ui") is not True:
        return unavailable()
    fields = BROWSER_FIELDS[provider]
    required = ("application", "kind") if provider == "rospatent" else ("name",) if provider == "fns" else ("registration", "classes")
    if any(not isinstance(row, dict) or any(not isinstance(row.get(k), str) or len(row[k]) > 300 for k in fields) or any(not row[k].strip() for k in required) for row in rows):
        return unavailable()
    if total > 0 and not rows:
        return unavailable()
    detail = ("Official public search: Russian, well-known and international marks; fuzzy spelling, including returned applications. "
              if provider == "rospatent" else "Official FNS public UI; returned page only, explicit empty-result marker checked. " if provider == "fns" else "Free search of registered marks only; paid application details not requested. ")
    detail += "First page sample; legal status and similarity require review. A zero count does not establish clearance."
    return result(provider, name, source, "found" if total else "not_found", detail, [{k: r[k] for k in fields} for r in rows]) | {"total": total, "sample_size": len(rows)}

_provider_busy = set()
_provider_next = {}

async def online_browser(provider, names):
    if provider in _provider_busy or time.monotonic() < _provider_next.get(provider, 0):
        return [result(provider, n, BROWSER_SOURCES[provider], "unavailable",
                       "Provider busy or in local cooldown; no retry.") for n in names]
    _provider_busy.add(provider)
    try:
        rows = await _online_browser(provider, names)
        cooldown = 300 if any(r["status"] == "unavailable" for r in rows) else (60 if provider == "linkmark" else 10)
        return rows
    finally:
        _provider_next[provider] = time.monotonic() + locals().get("cooldown", 300)
        _provider_busy.discard(provider)

async def _online_browser(provider, names):
    source = BROWSER_SOURCES[provider]
    unavailable = lambda: [result(provider, n, source, "unavailable", "Public browser query unavailable; no registry dump required.") for n in names]
    proc = None
    env = os.environ.copy()
    if not env.get("PLAYWRIGHT_BROWSERS_PATH") and Path("/ms-playwright").is_dir():
        env["PLAYWRIGHT_BROWSERS_PATH"] = "/ms-playwright"
    output = bytearray()
    try:
        proc = await asyncio.create_subprocess_exec("node", str(BROWSER_SCRIPT), json.dumps(names, ensure_ascii=False), provider,
                    stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.DEVNULL,
                    env=env, start_new_session=os.name == "posix")
        timeout = (55 if env.get("BRAND_BROWSER_CDP") else 100) if provider in ("rospatent", "fns") else 35
        async with asyncio.timeout(timeout):
            while chunk := await proc.stdout.read(16384):
                if len(output) + len(chunk) > 100_000:
                    return unavailable()
                output.extend(chunk)
            await proc.wait()
    except asyncio.CancelledError:
        raise
    except (OSError, ValueError, TimeoutError):
        pass
    finally:
        if proc is not None and proc.returncode is None:
            try:
                if os.name == "posix":
                    os.killpg(proc.pid, signal.SIGKILL)
                else:
                    proc.kill()
            except ProcessLookupError:
                pass
            await proc.wait()

    # Process only newline-terminated entries and retain earlier confirmed
    # results if a later alias times out. Never accept a mismatched target.
    lines=bytes(output).split(b"\n")[:-1]
    if len(lines)>len(names):
        return unavailable()
    rows=unavailable()
    for i,line in enumerate(lines):
        try:
            rows[i]=browser_result(provider,names[i],json.loads(line))
        except (ValueError,TypeError):
            break
    return rows


def manual_queries(names):
    return [{"target": n,
             "brand_search": BRAND_SEARCH + "?" + urlencode({"q": n}),
             "court_fulltext": SUDACT + "?" + urlencode({"arbitral-txt": n + " товарный знак"}),
             "web_search": "https://yandex.ru/search/?" + urlencode({"text": '"' + n + '"'}),
             "court_index": "https://yandex.ru/search/?" + urlencode({"text": '"' + n + '" товарный знак судебная практика'})}
            for n in names]

def domain_manual_queries(domains):
    return [{"target":d,"registry": ("https://lookup.icann.org/en/lookup" if d.endswith(".com") else CCTLD_WHOIS+"?"+urlencode({"domain":d})),
             "history":"https://web.archive.org/web/*/"+d} for d in domains]

def coverage_summary(rows):
    unresolved = [{"check":r["check"],"target":r["target"],"status":r["status"],"detail":r["detail"]}
                  for r in rows if r["status"] in {"unavailable","not_configured","partial"}]
    for r in rows:
        if r["check"] != "dns" or r["status"] != "found":
            continue
        records = r.get("evidence", [])
        statuses = {e.get("status") for e in records}
        missing = [e.get("type") for e in records if e.get("status") == "unavailable"]
        if missing or "nxdomain" in statuses:
            unresolved.append({"check":"dns","target":r["target"],"status":"partial",
                               "detail":"Unresolved or contradictory DNS types: " +
                               (", ".join(str(x) for x in missing) if missing else "NXDOMAIN contradicts positive record")})
    return {"status":"incomplete" if unresolved else "sources_responded",
            "unresolved":unresolved,
            "note":"Source availability is not legal clearance. Sampled results require further review."}

def restrictions(name):
    words = re.findall(r"\w+", normalize(name))
    hints = [w for w in words if w in {"россия", "российская", "российский", "федеральный", "банк", "мосбиржа", "государственный", "russia", "russian", "bank"}]
    return result("restrictions", name, LAW, "review_required",
                  "Heuristic only. Review GK RF 1473–1474, 1483, 1538–1539, sectoral rules, official symbols, misleading/descriptive terms, geography, personal names, copyright and earlier rights.",
                  [{"keyword": w} for w in hints])

async def bounded(coro, check, target, source):
    try:
        async with asyncio.timeout(24):
            return await coro
    except Exception as exc:
        return result(check, target, source, "unavailable", type(exc).__name__)

async def official_checks(names):
    # Do not open competing official-site pages on the same RDC connection.
    if os.getenv("BRAND_BROWSER_CDP"):
        companies = await online_browser("fns", names)
        official = await online_browser("rospatent", names)
    else:
        companies, official = await asyncio.gather(
            online_browser("fns", names), online_browser("rospatent", names))
    return official, companies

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
        def add(coro, check, target, source):
            checks.append(bounded(coro, check, target, source))
        for domain in domains:
            add(dns_check(domain, client), "dns", domain, "DNS via configured resolver")
            add(history(client, domain), "history", domain, WAYBACK)
            if domain.endswith(".com"):
                add(rdap(client, domain), "rdap", domain, "https://rdap.verisign.com/com/v1/")
            else:
                add(whois(domain), "whois", domain, "whois://" + WHOIS[domain.split(".")[-1]])
        for n in names:
            add(web_search(client, n, "web"), "web", n, BRAVE)
            for check, scope in [
                ("trademark_index", "site:rospatent.gov.ru OR site:fips.ru"),
                ("court_index", "site:kad.arbitr.ru OR site:ipc.arbitr.ru OR site:sudact.ru"),
                ("international_index", "site:branddb.wipo.int OR site:euipo.europa.eu")]:
                add(web_search(client, n, check, scope), check, n, BRAVE)
        ordinary, (official, companies), secondary = await asyncio.gather(
            asyncio.gather(*checks),
            official_checks(names),
            online_browser("linkmark", names[:1]),
        )
    rows = list(ordinary) + official + secondary + companies
    rows.extend(restrictions(n) for n in names)
    return {"brand": names[0], "variants": names, "domains": domains, "nice_classes": classes or [],
            "verdict": "not_cleared", "checks": rows, "coverage":coverage_summary(rows),
            "review": ["Check visual, phonetic and semantic similarity, pending applications, international designations in Russia, priority, related goods/services and current legal status.",
                       "Check commercial designations and company activities, official restrictions and actual court decisions. Class numbers are context, not a filter.",
                       "Confirm domains with registrar. Every external query discloses the candidate to that provider. Do not use confidential candidates without consent."],
            "manual_sources": [ROSPATENT, LINKMARK, BRAND_SEARCH, FNS, WIPO, COURTS, LAW],
            "manual_queries": manual_queries(names), "domain_manual_queries":domain_manual_queries(domains)}
