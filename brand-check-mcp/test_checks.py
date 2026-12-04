import asyncio
import json
import os
import unittest
from unittest.mock import patch
import httpx
from checks import *
from checks import _online_browser

class Checks(unittest.IsolatedAsyncioTestCase):
    def test_idn(self):
        self.assertEqual(domain_name("пример.рф"), "xn--e1afmkfd.xn--p1ai")
        for bad in ["https://a.ru", "a.ru/path", "localhost", "a.b.ru", "a.xyz"]:
            with self.assertRaises((ValueError, idna.IDNAError)):
                domain_name(bad)

    def test_whois(self):
        self.assertEqual(classify_whois("a.ru", "domain: A.RU\n"), "found")
        self.assertEqual(classify_whois("a.ru", "% No entries found\n"), "not_found")
        self.assertEqual(classify_whois("a.ru", "% No entries found\nLimit exceeded"), "unavailable")
        self.assertEqual(classify_whois("a.ru", "<html>error</html>"), "unavailable")
        self.assertEqual(classify_whois("a.com", 'No match for "A.COM".'), "not_found")
        self.assertEqual(classify_whois("a.com", 'No match for "B.COM".'), "unavailable")

    async def test_fns(self):
        def mock(req):
            return httpx.Response(200, json={"t":"abc","captchaRequired":False} if req.method=="POST" else {"rows":[{"n":"ООО ТЕСТ", "o":"123"}]})
        async with httpx.AsyncClient(transport=httpx.MockTransport(mock)) as c:
            self.assertEqual((await fns(c, "Тест"))["status"], "found")

    async def test_fns_captcha_and_invalid(self):
        for value in [{"captchaRequired":True,"t":"abc"}, {"t":"../abc"}, {"error":"captcha"}]:
            async with httpx.AsyncClient(transport=httpx.MockTransport(lambda req: httpx.Response(200,json=value))) as c:
                self.assertEqual((await fns(c, "Тест"))["status"], "unavailable")

    async def test_rdap(self):
        for code, data, status in [
            (200, {"objectClassName":"domain","ldhName":"A.COM"}, "found"),
            (200, {"objectClassName":"domain","ldhName":"B.COM"}, "unavailable"),
            (404, {"errorCode":404}, "not_found"),
            (404, {"message":"proxy"}, "unavailable"),
            (429, {}, "unavailable")]:
            async with httpx.AsyncClient(transport=httpx.MockTransport(lambda req: httpx.Response(code,json=data))) as c:
                self.assertEqual((await rdap(c, "a.com"))["status"], status)

    async def test_history_fail_closed(self):
        for data,status in [({}, "unavailable"), ({"archived_snapshots":{}}, "not_found"), ({"archived_snapshots":{"closest":{"available":True}}}, "unavailable"),
                            ({"archived_snapshots":{"closest":{"available":True,"timestamp":"20200101000000","url":"https://web.archive.org/web/20200101000000/http://a.ru"}}}, "found")]:
            async with httpx.AsyncClient(transport=httpx.MockTransport(lambda req: httpx.Response(200,json=data))) as c:
                self.assertEqual((await history(c, "a.ru"))["status"], status)

    async def test_fns_poll_error(self):
        def mock(req):
            return httpx.Response(200, json={"t":"abc"} if req.method=="POST" else {"rows":[], "error":"pending"})
        async with httpx.AsyncClient(transport=httpx.MockTransport(mock)) as c:
            self.assertEqual((await fns(c, "Тест"))["status"], "unavailable")

    async def test_dns_setup_error(self):
        with patch("checks.dns.asyncresolver.Resolver", side_effect=RuntimeError):
            self.assertEqual((await dns_check("a.ru"))["status"], "unavailable")

    def test_doh_correlation(self):
        good={"Question":[{"name":"a.ru.","type":2}],"Status":3,"TC":False}
        self.assertEqual(parse_doh(good,"a.ru","NS"),("nxdomain",[]))
        self.assertRaises(ValueError,parse_doh,good,"b.ru","NS")
        self.assertRaises(ValueError,parse_doh,{**good,"Status":2},"a.ru","NS")
        self.assertRaises(ValueError,parse_doh,{**good,"TC":True},"a.ru","NS")

    def test_doh_ambiguous_negative(self):
        good={"Question":[{"name":"a.ru.","type":2}],"Status":0,"TC":False}
        self.assertRaises(ValueError,parse_doh,good,"a.ru","NS")
        soa={"name":"ru.","type":6,"data":"ns.ru. hostmaster.ru. 1 2 3 4 5"}
        self.assertEqual(parse_doh({**good,"Authority":[soa]},"a.ru","NS"),("noanswer",[]))
        alias={"name":"a.ru.","type":5,"data":"b.ru."}
        self.assertRaises(ValueError,parse_doh,{**good,"Status":3,"Answer":[alias]},"a.ru","NS")

    def test_system_negative_alias(self):
        import dns.message,dns.rrset,dns.rcode
        q=dns.message.make_query("a.ru.","A")
        response=dns.message.make_response(q)
        response.set_rcode(dns.rcode.NXDOMAIN)
        qname=q.question[0].name
        exc=dns.resolver.NXDOMAIN(qnames=[qname],responses={qname:response})
        self.assertEqual(system_negative(exc,"a.ru"),"nxdomain")
        response.answer.append(dns.rrset.from_text("a.ru.",60,"IN","CNAME","b.ru."))
        self.assertEqual(system_negative(exc,"a.ru"),"unavailable")

    def test_dns_mixed_and_partial(self):
        self.assertEqual(dns_status([("A","nxdomain",[],"x"),("NS","noanswer",[],"y")]),"unavailable")
        hit=result("dns","a.ru","x","found","positive",[{"type":"A","status":"found"},{"type":"NS","status":"unavailable"}])
        self.assertEqual(coverage_summary([hit])["status"],"incomplete")

    async def test_doh_fallback(self):
        def mock(req):
            types=DNS_TYPES
            return httpx.Response(200,json={"Question":[{"name":"a.ru.","type":types[req.url.params["type"]]}],"Status":3,"TC":False})
        with patch("checks.dns.asyncresolver.Resolver",side_effect=RuntimeError):
            async with httpx.AsyncClient(transport=httpx.MockTransport(mock)) as c:
                r=await dns_check("a.ru",c)
        self.assertEqual(r["status"],"not_found")
        self.assertEqual(r["source"],DOH)
        self.assertIn("does not establish registration",r["detail"])

    def test_coverage_incomplete(self):
        rows=[result("fns","Test",FNS,"unavailable","timeout"),result("web","Test",BRAVE,"not_configured","no key")]
        self.assertEqual(coverage_summary(rows)["status"],"incomplete")
        self.assertEqual(len(coverage_summary(rows)["unresolved"]),2)
        self.assertIn("domain=a.ru",domain_manual_queries(["a.ru"])[0]["registry"])

    async def test_scoped_web_result(self):
        with patch.dict(os.environ, {"BRAVE_SEARCH_API_KEY":"fake"}):
            data = {"web":{"results":[{"url":"https://rospatent.gov.ru.evil.example/", "title":"fake"}]}}
            async with httpx.AsyncClient(transport=httpx.MockTransport(lambda req: httpx.Response(200,json=data))) as c:
                out = await web_search(c, "Test", "trademark_index", "site:rospatent.gov.ru")
                self.assertEqual(out["status"], "unavailable")
                self.assertEqual(out["source"], BRAVE)

    async def test_web_no_key(self):
        with patch.dict(os.environ, {"BRAVE_SEARCH_API_KEY":""}):
            async with httpx.AsyncClient() as c:
                self.assertEqual((await web_search(c,"Тест","web"))["status"], "not_configured")

    async def test_web_http_error(self):
        with patch.dict(os.environ, {"BRAVE_SEARCH_API_KEY":"fake"}):
            async with httpx.AsyncClient(transport=httpx.MockTransport(lambda req: httpx.Response(429))) as c:
                self.assertEqual((await web_search(c,"Тест","web"))["status"], "unavailable")

    def test_browser_result(self):
        good = {"name":"Тест","total":4,"rows":[{"application":"123","registration":"","kind":"Заявка","filed":"2026","registered":"","holder":"ООО"}],
                "datasets":["ТЗ РФ","Общеизвестные ТЗ РФ","Международные ТЗ"],"mode":"fuzzy spelling"}
        self.assertEqual(browser_result("rospatent","Тест",good)["total"],4)
        self.assertEqual(browser_result("rospatent","Тест",good)["status"],"found")
        self.assertEqual(browser_result("rospatent","Тест",{**good,"name":"other"})["status"],"unavailable")
        self.assertEqual(browser_result("rospatent","Тест",{**good,"datasets":[]})["status"],"unavailable")
        self.assertEqual(browser_result("rospatent","Тест",{**good,"rows":[]})["status"],"unavailable")
        self.assertEqual(browser_result("rospatent","Тест",{**good,"total":0,"rows":[]})["status"],"not_found")
        self.assertEqual(browser_result("linkmark","Тест",{"name":"Тест","total":1,"rows":[{"registration":"123","classes":"9,42","status":"действует"}]})["status"],"found")

    def test_fns_browser_confirmed_empty(self):
        good={"name":"Test","total":0,"rows":[],"confirmed_ui":True}
        self.assertEqual(browser_result("fns","Test",good)["status"],"not_found")
        self.assertEqual(browser_result("fns","Test",{**good,"confirmed_ui":False})["status"],"unavailable")
        self.assertEqual(browser_result("fns","Other",good)["status"],"unavailable")
        positive={**good,"total":1,"rows":[{"name":"ООО ТЕСТ","inn":"123","ogrn":"456"}]}
        self.assertEqual(browser_result("fns","Test",positive)["status"],"found")

    async def test_rdc_official_queries_serial(self):
        events=[]
        async def fake(provider,names):
            events.append(provider+" start")
            await asyncio.sleep(0)
            events.append(provider+" finish")
            return []
        with patch.dict(os.environ,{"BRAND_BROWSER_CDP":"http://127.0.0.1:9222"}), patch("checks.online_browser",fake):
            await official_checks(["Test"])
        self.assertEqual(events,["fns start","fns finish","rospatent start","rospatent finish"])

    async def test_browser_missing(self):
        with patch("checks.asyncio.create_subprocess_exec",side_effect=FileNotFoundError):
            self.assertEqual((await _online_browser("rospatent",["Test"]))[0]["status"],"unavailable")

    async def test_browser_cooldown(self):
        with patch("checks._provider_busy",set()), patch("checks._provider_next",{}), patch("checks._online_browser",return_value=[result("linkmark","Test",LINKMARK,"found","fixture")]) as provider:
            self.assertEqual((await online_browser("linkmark",["Test"]))[0]["status"],"found")
            self.assertEqual((await online_browser("linkmark",["Other"]))[0]["status"],"unavailable")
            self.assertEqual(provider.await_count,1)

    def test_manual_query(self):
        self.assertIn("arbitral-txt=",manual_queries(["Тест"])[0]["court_fulltext"])

    async def test_invalid_before_network(self):
        for args in [("bad/name",),("test",None,["http://test.ru"]),("test",None,None,[46])]:
            with self.assertRaises((ValueError,idna.IDNAError)):
                await screen(*args)

    async def test_no_clearance(self):
        async def empty(*args):
            return result("mock","test","fixture","not_found","fixture")
        async def empty_browser(*args):
            return []
        with patch("checks.online_browser",empty_browser), patch("checks.whois",empty), patch("checks.dns_check",empty), patch("checks.history",empty), patch("checks.fns",empty), patch("checks.web_search",empty):
            out = await screen("test",domains=["test.ru"])
        self.assertEqual(out["verdict"],"not_cleared")

if __name__ == "__main__":
    unittest.main()
