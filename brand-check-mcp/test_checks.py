import asyncio
import json
import os
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
import httpx
from checks import *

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

    def test_snapshot(self):
        with tempfile.TemporaryDirectory() as tmp:
            file = Path(tmp)/"fixture.csv"
            file.write_text("name,registration,classes,status,source_url,snapshot_date\nТЁСТ,1,42,active,https://example.com,2026-12-01\n",encoding="utf-8")
            with patch.dict(os.environ, {"TEST_SNAPSHOT":str(file)}):
                self.assertEqual(registry_snapshot(["тест"],"snapshot","TEST_SNAPSHOT")["status"],"found")
                self.assertEqual(registry_snapshot(["other"],"snapshot","TEST_SNAPSHOT")["status"],"not_found")
                file.write_text("name,registration,classes,status,source_url,snapshot_date\nother,1\n",encoding="utf-8")
                self.assertEqual(registry_snapshot(["тест"],"snapshot","TEST_SNAPSHOT")["status"],"unavailable")
                file.write_text("invalid\n",encoding="utf-8")
                self.assertEqual(registry_snapshot(["тест"],"snapshot","TEST_SNAPSHOT")["status"],"unavailable")

    async def test_invalid_before_network(self):
        for args in [("bad/name",),("test",None,["http://test.ru"]),("test",None,None,[46])]:
            with self.assertRaises((ValueError,idna.IDNAError)):
                await screen(*args)

    async def test_no_clearance(self):
        async def empty(*args):
            return result("mock","test","fixture","not_found","fixture")
        with patch("checks.whois",empty), patch("checks.dns_check",empty), patch("checks.history",empty), patch("checks.fns",empty), patch("checks.web_search",empty):
            out = await screen("test",domains=["test.ru"])
        self.assertEqual(out["verdict"],"not_cleared")

if __name__ == "__main__":
    unittest.main()
