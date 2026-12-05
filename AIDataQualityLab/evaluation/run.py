"""Replay scores and renders stored traces without a model or database."""
import argparse
import csv
import json
from pathlib import Path
import re

from evaluation.corpus import encode, load, verify_frozen
from evaluation.report import write_report
from evaluation.score import score
from evaluation.trace import validate_trace


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--mode", choices=["replay"], required=True)
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--semantic", type=Path)
    args = parser.parse_args()
    manifest = json.loads((args.input / "manifest.json").read_text())
    if manifest["source"] not in {"live", "mock"} or manifest["frozen"] != verify_frozen():
        parser.error("Неподдерживаемый источник или несовпадающий эталон")
    cases = {case["id"]: case for case in load("evaluation/cases.json")}
    records = []
    plan = manifest["plan"]
    if not plan or len(plan) != len(set(plan)):
        parser.error("План пуст или содержит дубликаты")
    for identifier in plan:
        if not re.fullmatch(r"AD\d{2}-[ABC]-[1-9]\d?", identifier):
            parser.error("Некорректный идентификатор попытки")
        case_id, variant, rep = identifier.split("-")
        if case_id not in cases:
            parser.error(f"Неизвестный кейс: {identifier}")
        case = cases[case_id]
        path = args.input / (identifier + ".json")
        trace = {}
        if path.exists():
            try:
                trace = json.loads(path.read_text())
                if tuple(trace[key] for key in ("case_id", "variant", "rep", "source")) != (
                    case_id, variant, int(rep), manifest["source"]
                ):
                    raise ValueError("Попытка не соответствует manifest")
                validate_trace(trace)
            except (ValueError, TypeError, KeyError, AttributeError, ArithmeticError,
                    RecursionError) as error:
                parser.error(f"Некорректный trace {identifier}: {error}")
        records.append((identifier, case, trace, score(case, trace)))
    annotations = json.loads(args.semantic.read_text()) if args.semantic else {}
    for identifier, annotation in annotations.items():
        if (identifier not in plan or not isinstance(annotation, dict)
                or annotation.get("provenance") not in {"human", "AI"}
                or not annotation.get("reviewer") or not annotation.get("evidence")
                or any(annotation.get(key) not in {"pass", "fail", "not_applicable"}
                       for key in ("completeness", "logic", "limitations"))):
            parser.error("Проверьте provenance и поля семантической оценки")
    args.out.mkdir(parents=True, exist_ok=True)
    write_report(args.out, manifest, records, annotations)
    by_attempt = [{"attempt": identifier, "family": case["family"], "split": case["split"], **scores}
                  for identifier, case, _, scores in records]
    (args.out / "scores.json").write_text(encode(by_attempt) + "\n")
    try:
        import pandas as pd
    except ModuleNotFoundError:
        with (args.out / "scores.csv").open("w", newline="", encoding="utf-8") as handle:
            writer = csv.DictWriter(handle, fieldnames=list(by_attempt[0]))
            writer.writeheader()
            writer.writerows(by_attempt)
    else:
        pd.DataFrame(by_attempt).to_csv(args.out / "scores.csv", index=False)


if __name__ == "__main__":
    main()
