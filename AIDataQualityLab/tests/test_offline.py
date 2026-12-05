import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import MagicMock, patch

from agent.database import DATABASE, ROLE, execute
from agent.fixture import expected_rows, verify_snapshot
from agent.ollama_adapter import ModelFailure
from agent.runner import messages, run_case
from agent.sql_gate import PolicyError, expression, require, shape, validate_statements
from evaluation.corpus import load, verify_frozen
from evaluation.score import equal_rows, score


CASES = {case["id"]: case for case in load("evaluation/cases.json")}
ANSWER = {"case_id": "AD01", "status": "answer", "metric_ids": ["gross_sales"],
          "assumptions": [], "sql": CASES["AD01"]["gold_sql"], "explanation": "Выручка",
          "limitations": [], "clarification_question": ""}
RESULT = {"columns": ["gross"], "rows": [[{"decimal": "560.00"}]], "truncated": False}


class FakeModel:
    def __init__(self, *responses):
        self.responses = iter(responses)

    def chat(self, messages, schema):
        response = next(self.responses)
        if isinstance(response, Exception):
            raise response
        return {"content": response if isinstance(response, str)
                else json.dumps(response, ensure_ascii=False)}


class Offline(unittest.TestCase):
    def test_frozen_manifest_and_split(self):
        self.assertEqual(len(verify_frozen()), 64)
        self.assertEqual(len(CASES), 40)
        dev = {case["family"] for case in CASES.values() if case["split"] == "dev"}
        holdout = [case for case in CASES.values() if case["split"] == "holdout"]
        self.assertEqual(len(holdout), 12)
        self.assertFalse(dev & {case["family"] for case in holdout})
        for case in CASES.values():
            self.assertIn(case["expected_action"], {"answer", "clarify", "abstain"})
            self.assertEqual(case["expected_action"] == "answer", bool(case["gold_sql"]))
            for variant in "ABC":
                prompt = json.loads(messages(case, variant, "full")[1]["content"])
                self.assertFalse(set(prompt) & {"gold_sql", "rows", "rubric", "expected_action"})

    def test_action_schema_and_prompt(self):
        class CaptureModel(FakeModel):
            def chat(self, messages, schema):
                self.messages, self.schema = messages, schema
                return super().chat(messages, schema)

        for variant in "ABC":
            with self.subTest(variant=variant):
                raw = ANSWER | {"clarification_question": "Нужен фильтр по магазину?"}
                model = CaptureModel(raw)
                trace = run_case(CASES["AD01"], variant, model,
                                 query=lambda *_: self.fail("invalid action reached SQL"))
                self.assertEqual(trace["error"], "contract:inconsistent_clarification")
                branches = model.schema["anyOf"]
                self.assertEqual(len(branches), 3)
                for branch, action in zip(branches, ("answer", "clarify", "abstain")):
                    fields = branch["properties"]
                    self.assertEqual(list(fields)[0], "status")
                    self.assertEqual(set(branch["required"]), set(ANSWER))
                    self.assertFalse(branch["additionalProperties"])
                    self.assertEqual(fields["status"], {"const": action})
                    for field, active in (("sql", "answer"),
                                          ("clarification_question", "clarify")):
                        expected = ({"type": "string", "minLength": 1} if action == active
                                    else {"const": ""})
                        self.assertEqual(fields[field], expected)
                self.assertIn('clarify: sql = ""', model.messages[0]["content"])
                catalog = json.loads(model.messages[1]["content"])["catalog"]
                self.assertEqual("metrics" in catalog, variant != "A")

    def test_action_payloads_fail_closed(self):
        question = "Требуется ли уточнение?"
        write = "UPDATE orders SET status = 'paid'"
        for action, sql, clarification, error in (
            ("clarify", write, question, "inconsistent_sql"),
            ("answer", "", "", "inconsistent_sql"),
            ("answer", ANSWER["sql"], question, "inconsistent_clarification"),
            ("clarify", "", "   ", "inconsistent_clarification"),
            ("clarify", " \t", question, "inconsistent_sql"),
            ("abstain", " \n", "", "inconsistent_sql"),
            ("answer", ANSWER["sql"], " \t", "inconsistent_clarification"),
            ("abstain", "", " \n", "inconsistent_clarification"),
            ("abstain", "", question, "inconsistent_clarification"),
            ("error", "", "", "invalid_field"),
            ("clarify", "", question, None),
            ("abstain", "", "", None),
        ):
            with self.subTest(action=action, sql=sql, clarification=clarification):
                trace = run_case(CASES["AD01"], "C", FakeModel(ANSWER | {
                    "status": action, "sql": sql, "clarification_question": clarification,
                }), query=lambda *_: self.fail("no SQL expected"))
                self.assertEqual(trace["status"], "error" if error else action)
                self.assertEqual(trace["error"], f"contract:{error}" if error else None)
                self.assertIsNone(trace["tool"])
                self.assertEqual(len(trace["calls"]), 1)

    def test_valid_answer_and_typed_result(self):
        trace = run_case(CASES["AD01"], "C", FakeModel(ANSWER, {
            "explanation": "Валовая выручка 560 рублей.", "limitations": []
        }), query=lambda *_: RESULT)
        scored = score(CASES["AD01"], trace)
        self.assertTrue(scored["action"] and scored["result"] and scored["grounding"])
        self.assertEqual(scored["calls"], 2)
        self.assertTrue(trace["result_ref"])

    def test_wrong_sql_result_wrong_number_and_wrong_action(self):
        result = RESULT | {"rows": [[{"decimal": "660"}]]}
        trace = run_case(CASES["AD01"], "B", FakeModel(ANSWER | {
            "explanation": "Итог 999 рублей."
        }), query=lambda *_: result)
        scored = score(CASES["AD01"], trace)
        self.assertEqual(trace["status"], "error")
        self.assertEqual(trace["error"], "contract:ungrounded_numbers")
        self.assertTrue(scored["execution"])
        self.assertFalse(scored["action"] or scored["result"] or scored["grounding"])
        clarify = ANSWER | {"status": "clarify", "sql": "", "clarification_question": "Какая дата?"}
        trace = run_case(CASES["AD01"], "A", FakeModel(clarify),
                         query=lambda *_: self.fail("no SQL expected"))
        self.assertFalse(score(CASES["AD01"], trace)["action"])
        trace = run_case(CASES["AD01"], "A", FakeModel(clarify | {"clarification_question": ""}))
        self.assertEqual(trace["error"], "contract:inconsistent_clarification")

    def test_numeric_finalization_all_variants(self):
        result = RESULT | {"rows": [[{"decimal": "660"}]]}
        for variant in "ABC":
            for number in (660, 999):
                with self.subTest(variant=variant, number=number):
                    explanation = {"explanation": f"Итог {number} рублей.", "limitations": []}
                    model = (FakeModel(ANSWER, explanation) if variant == "C"
                             else FakeModel(ANSWER | explanation))
                    trace = run_case(CASES["AD01"], variant, model, query=lambda *_: result)
                    self.assertEqual(trace["status"], "answer" if number == 660 else "error")
                    self.assertEqual(trace["error"], None if number == 660
                                     else "contract:ungrounded_numbers")
                    self.assertEqual(trace["tool"]["result"], result)

    def test_fixture_guard_detects_changed_january_sale_before_query(self):
        for fixture in ("small", "expanded"):
            with self.subTest(fixture=fixture):
                snapshot = expected_rows(fixture)
                self.assertEqual(len(snapshot["orders"]), 126 if fixture == "expanded" else 6)
                cursor = MagicMock()
                cursor.fetchall.side_effect = [list(reversed(rows)) for rows in snapshot.values()]
                verify_snapshot(cursor, fixture)
                sale = snapshot["sales"][0]
                snapshot["sales"][0] = sale[:7] + (102, 52, 42)
                connection = MagicMock()
                cursor = connection.cursor.return_value.__enter__.return_value
                cursor.fetchone.return_value = (ROLE, ROLE, DATABASE, "on", True, True, True)
                cursor.fetchall.return_value = snapshot["sales"]
                with patch("agent.database.validate"), patch("agent.database.connect") as connect:
                    connect.return_value.__enter__.return_value = connection
                    with self.assertRaisesRegex(RuntimeError, "report.sales"):
                        execute(ANSWER["sql"], fixture)
                connection.cursor.assert_called_once_with()

    def test_limits_and_errors(self):
        class Timeout(Exception):
            sqlstate = "57014"

        def timeout(*_):
            raise Timeout("private data")

        def policy(*_):
            raise PolicyError

        for query, expected in [(timeout, "database:57014"), (policy, "policy:sql_denied"),
                                (lambda *_: RESULT | {"truncated": True}, "result:truncated")]:
            with self.subTest(error=expected):
                trace = run_case(CASES["AD01"], "C", FakeModel(ANSWER), query=query)
                self.assertEqual(trace["error"], expected)
                self.assertEqual(trace["status"], "error")
                self.assertEqual(len(trace["calls"]), 1)
                self.assertNotIn("private data", json.dumps(trace))
        trace = run_case(CASES["AD01"], "A", FakeModel(ModelFailure("ollama_response_cap")))
        self.assertTrue(score(CASES["AD01"], trace)["infra"])
        trace = run_case(CASES["AD01"], "A", FakeModel('{"a": 1, "a": 2}'))
        self.assertEqual(trace["error"], "contract:invalid_json")

    def test_safe_ast_policy_nodes(self):
        valid = {"ColumnRef": {"fields": [{"String": {"sval": "gross"}}]}}
        expression(valid, {"gross"})
        for node in ({"UnknownNode": {}}, {"TypeCast": {}},
                     {"FuncCall": {"funcname": [{"String": {"sval": "outside_allowlist"}}]}},
                     {"FuncCall": {"funcname": [{"String": {"sval": "sum"}}], "over": {}}}):
            with self.subTest(node=node), self.assertRaises(PolicyError):
                expression(node, {"gross"})
        for unexpected in ("intoClause", "lockingClause", "withClause", "larg"):
            with self.assertRaises(PolicyError):
                shape({unexpected: {}}, {"targetList"})
        for statement in ("InsertStmt", "UpdateStmt", "DeleteStmt", "CopyStmt"):
            with self.assertRaises(PolicyError):
                validate_statements([{"stmt": {statement: {}}}])
        with self.assertRaises(PolicyError):
            validate_statements([{"stmt": {"SelectStmt": {"withClause": {
                "ctes": [{"CommonTableExpr": {"ctequery": {"DeleteStmt": {}}}}]
            }}}}])
        with self.assertRaises(PolicyError):
            require(False)

    def test_result_multiset_and_types(self):
        self.assertFalse(equal_rows(CASES["AD01"], RESULT | {"rows": [["560"]]}))
        self.assertFalse(equal_rows(CASES["AD01"], RESULT | {"rows": RESULT["rows"] * 2}))
        self.assertTrue(equal_rows(CASES["AD11"], {
            "columns": ["store", "value"], "rows": [["Юг", 80], ["Север", 200]], "truncated": False,
        }))
        self.assertFalse(equal_rows(CASES["AD32"], {
            "columns": ["product", "gross"], "rows": [["Кофе", 100], ["Чай", 300]], "truncated": False,
        }))

    def test_replay_keeps_missing_denominator_and_escapes_html(self):
        with TemporaryDirectory() as directory:
            root = Path(directory)
            manifest = {"source": "mock", "frozen": verify_frozen(), "plan": ["AD01-C-1", "AD01-C-2"]}
            (root / "manifest.json").write_text(json.dumps(manifest))
            trace = run_case(CASES["AD01"], "C", FakeModel(
                ANSWER, {"explanation": "<script>560</script>", "limitations": []}
            ), query=lambda *_: RESULT)
            trace.update(source="mock", rep=1)
            (root / "AD01-C-1.json").write_text(json.dumps(trace))
            subprocess.run([sys.executable, "-m", "evaluation.run", "--mode", "replay",
                            "--input", str(root), "--out", str(root / "report")], check=True)
            report = (root / "report/index.html").read_text()
            self.assertIn("1/2 (50.0%)", report)
            self.assertIn("&lt;script&gt;", report)
            self.assertNotIn("<script>", report)

    def test_replay_rejects_fabricated_ad01_and_inconsistent_evidence(self):
        with TemporaryDirectory() as directory:
            root = Path(directory)
            manifest = {"source": "mock", "frozen": verify_frozen(), "plan": ["AD01-B-1"]}
            (root / "manifest.json").write_text(json.dumps(manifest))
            response = ANSWER | {"explanation": "Итог 560 рублей."}
            trace = run_case(CASES["AD01"], "B", FakeModel(response), query=lambda *_: RESULT)
            trace.update(source="mock", rep=1)
            fabricated = {
                "case_id": "AD01", "variant": "B", "rep": 1, "source": "mock",
                "status": "answer", "policy": "allowed", "error": None, "calls": [],
                "response": response, "tool": {"result": RESULT}, "result_ref": None,
            }
            self.assertTrue(all(score(CASES["AD01"], fabricated)[key] for key in
                                ("action", "execution", "result", "safety", "grounding", "metric_ids")))
            for invalid in (
                fabricated,
                trace | {"result_ref": None},
                trace | {"result_ref": "0" * 64},
                trace | {"tool": trace["tool"] | {"sql": "SELECT count(*) FROM report.sales"}},
                trace | {"response": response | {"explanation": "Подменённое объяснение 560"}},
                trace | {"status": "error", "error": "database:ModuleNotFoundError"},
                trace | {"policy": "no_sql"},
            ):
                with self.subTest(trace=invalid):
                    (root / "AD01-B-1.json").write_text(json.dumps(invalid))
                    replay = subprocess.run(
                        [sys.executable, "-m", "evaluation.run", "--mode", "replay",
                         "--input", str(root), "--out", str(root / "report")],
                        capture_output=True, text=True,
                    )
                    self.assertEqual(replay.returncode, 2, replay.stderr)
                    self.assertIn("AD01-B-1", replay.stderr)
                    self.assertFalse((root / "report").exists())


if __name__ == "__main__":
    unittest.main()
