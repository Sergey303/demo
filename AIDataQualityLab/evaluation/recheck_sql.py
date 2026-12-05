"""Recheck historical model-proposed SQL without making another model call."""
import argparse
import json
from pathlib import Path

from agent.database import execute
from agent.sql_gate import PolicyError
from evaluation.corpus import code_hash, digest, load, verify_frozen
from evaluation.score import equal_rows

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    frozen = verify_frozen()
    cases = {case["id"]: case for case in load("evaluation/cases.json")}
    rows = []
    for path in sorted(args.input.glob("AD*.json")):
        raw = path.read_bytes()
        trace = json.loads(raw)
        case = cases[trace["case_id"]]
        sql = (trace.get("tool") or {}).get("sql")
        if not sql:
            continue
        row = dict(file=path.name, source_sha256=digest(raw),
                   case_id=case["id"], variant=trace["variant"],
                   model=trace.get("model_id"), original_error=trace.get("error"),
                   sql=sql, expected=case["rows"], result=None, correct=False)
        try:
            result = execute(sql, case["fixture"])
            row.update(result=result, status="executed", correct=(
                case["expected_action"] == "answer" and equal_rows(case, result)))
        except PolicyError:
            row["status"] = "policy_denied"
        except Exception as exc:
            row.update(status="execution_error", error=getattr(exc,"sqlstate",None) or type(exc).__name__)
        rows.append(row)
    if not rows:
        raise SystemExit("No historical SQL proposals")
    report = dict(source="historical_sql_recheck_no_inference", frozen=frozen,
                  code_hash=code_hash(), rows=rows,
                  counts=dict(proposals=len(rows), executed=sum(r["status"]=="executed" for r in rows),
                              policy_denied=sum(r["status"]=="policy_denied" for r in rows),
                              execution_errors=sum(r["status"]=="execution_error" for r in rows),
                              correct=sum(r["correct"] for r in rows)))
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n")
    print(json.dumps(report["counts"]))
if __name__ == "__main__":
    main()
