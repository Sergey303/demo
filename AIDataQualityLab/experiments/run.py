"""Reproducible, checkpointed A/B/C experiment."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import re

from agent.ollama_adapter import Ollama
from agent.runner import run_case
from evaluation.corpus import BASE, SCOPE, code_hash, encode, load, verify_frozen


def atomic_json(path, value):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(encode(value) + "\n", encoding="utf-8")
    temporary.replace(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--mode", choices=["live"], required=True)
    parser.add_argument("--variant", choices=["all", "A", "B", "C"], default="all")
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--model", default="qwen3:8b")
    parser.add_argument("--cases", nargs="+")
    parser.add_argument("--split", choices=["all", "core", "dev", "holdout"], default="all")
    parser.add_argument("--catalog", choices=["full", "retrieved"], default="full")
    parser.add_argument("--reps", type=int, default=3)
    parser.add_argument("--seed", type=int, default=1729)
    parser.add_argument("--workers", type=int, default=1)
    parser.add_argument("--timeout", type=int, default=90)
    parser.add_argument("--retry-infra", action="store_true")
    args = parser.parse_args()
    if not (1 <= args.reps <= 20 and 1 <= args.workers <= 8 and 1 <= args.timeout <= 300
            and 0 <= args.seed < 2**31 and re.fullmatch(r"[\w./:-]{1,100}", args.model)):
        parser.error("Некорректные параметры")
    frozen = verify_frozen()
    cases = load("evaluation/cases.json")
    if args.split == "core":
        cases = cases[:12]
    elif args.split != "all":
        cases = [case for case in cases if case["split"] == args.split]
    if args.cases:
        if set(args.cases) - {case["id"] for case in cases}:
            parser.error("Неизвестный кейс в выбранном срезе")
        cases = [case for case in cases if case["id"] in args.cases]
    variants = list("ABC") if args.variant == "all" else [args.variant]
    jobs = [(case, variant, rep) for case in cases for rep in range(1, args.reps + 1)
            for variant in variants]
    plan = [f'{case["id"]}-{variant}-{rep}' for case, variant, rep in jobs]
    config = {"source": "live", "base": BASE, "scope": SCOPE, "frozen": frozen,
              "code_hash": code_hash(), "model": args.model, "seed": args.seed,
              "temperature": 0, "think": False, "num_predict": 512, "num_ctx": 8192,
              "timeout": args.timeout, "workers": args.workers, "catalog": args.catalog,
              "plan": plan}
    args.out.mkdir(parents=True, exist_ok=True)
    lock = args.out / ".lock"
    try:
        lock.mkdir()
    except FileExistsError:
        parser.error("Каталог занят. После аварии проверьте процессы перед удалением .lock.")
    try:
        manifest = args.out / "manifest.json"
        if manifest.exists():
            if json.loads(manifest.read_text()) != config:
                parser.error("Параметры запуска изменились. Выберите другой --out.")
        else:
            atomic_json(manifest, config)

        def process(job):
            case, variant, rep = job
            path = args.out / f'{case["id"]}-{variant}-{rep}.json'
            previous = json.loads(path.read_text()) if path.exists() else None
            if previous and not (
                args.retry_infra and (previous.get("error") or "").startswith(
                    ("database:", "model_transport:"))
            ):
                return
            model = Ollama(os.environ.get("AI_DQ_OLLAMA_URL", "http://127.0.0.1:11434"),
                           args.model, args.seed, args.timeout)
            trace = run_case(case, variant, model, args.catalog)
            trace.update(rep=rep, model_id=args.model)
            if previous:
                trace["prior_attempts"] = previous.pop("prior_attempts", []) + [previous]
            atomic_json(path, trace)
            print(f"{path.stem} {trace['status']} {trace['error'] or ''}", flush=True)

        with ThreadPoolExecutor(max_workers=args.workers) as pool:
            for _ in pool.map(process, jobs):
                pass
    finally:
        lock.rmdir()


if __name__ == "__main__":
    main()
