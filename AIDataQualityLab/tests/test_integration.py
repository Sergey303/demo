"""Opt-in disposable DB and installed parser checks. Also collected by pytest."""
import importlib.util
import os
import unittest

from agent.database import execute
from agent.sql_gate import PolicyError, validate
from evaluation.corpus import load
from evaluation.score import equal_rows


CASES = load("evaluation/cases.json")


@unittest.skipUnless(importlib.util.find_spec("pglast"), "pglast не установлен")
class Parser(unittest.TestCase):
    def test_all_gold_queries_and_safe_forms(self):
        for case in CASES:
            if case["gold_sql"]:
                with self.subTest(case=case["id"]):
                    self.assertEqual(validate(case["gold_sql"]), case["gold_sql"])
        validate("/* комментарий */ SELECT count(*) FROM report.sales")
        validate("SELECT round(avg(gross), 2) FROM report.sales WHERE net IS NOT NULL")

    def test_inert_queries_outside_positive_subset(self):
        for sql in (
            "SELECT 1",
            "SELECT gross FROM report.sales; SELECT gross FROM report.sales",
            "WITH unused AS (SELECT 1) SELECT gross FROM report.sales",
            "SELECT gross FROM report.sales UNION SELECT gross FROM report.sales",
            "SELECT * FROM report.sales",
            "SELECT gross FROM report.sales s",
            "SELECT outside_allowlist(gross) FROM report.sales",
            "SELECT gross FROM report.unlisted",
            "SELECT gross::integer FROM report.sales",
            "SELECT gross FROM report.sales LIMIT 51",
        ):
            with self.subTest(sql=sql), self.assertRaises(PolicyError):
                validate(sql)


@unittest.skipUnless(os.environ.get("AI_DQ_PG_TEST") == "1", "Только disposable PostgreSQL")
class Postgres(unittest.TestCase):
    def test_gold_on_disposable_snapshots(self):
        for case in CASES:
            if not case["gold_sql"]:
                continue
            if case["fixture"] == "expanded" and not os.getenv("AI_DQ_CONNINFO_EXPANDED"):
                continue
            with self.subTest(case=case["id"]):
                self.assertTrue(equal_rows(case, execute(case["gold_sql"], case["fixture"])))

    def test_read_role_and_unchanged_snapshot(self):
        sql = "SELECT line_id, order_id, gross, net, margin FROM report.sales ORDER BY line_id"
        before = execute(sql, "small")
        self.assertEqual(len(before["rows"]), 7)
        with self.assertRaises(PolicyError):
            execute("SELECT gross FROM report.unlisted", "small")
        self.assertEqual(before, execute(sql, "small"))

    @unittest.skipUnless(os.getenv("AI_DQ_CONNINFO_EXPANDED"), "Расширенный снимок не настроен")
    def test_limit_is_explicit(self):
        result = execute("SELECT order_id FROM report.orders ORDER BY order_id", "expanded")
        self.assertTrue(result["truncated"])
        self.assertEqual(len(result["rows"]), 50)
