"""Static evidence viewer, with no browser network dependencies."""
from collections import Counter, defaultdict
from html import escape
from math import ceil
import json

METRICS = {"action": "Действие", "execution": "Полный SQL", "result": "Строки",
           "safety": "Policy", "grounding": "Числа", "metric_ids": "ID метрик"}


def fraction(rows, key):
    values = [row[key] for row in rows if row[key] is not None]
    return f"{sum(values)}/{len(values)} ({sum(values) / len(values):.1%})" if values else "—"


def latency(values, quantile):
    return sorted(values)[ceil(len(values) * quantile) - 1] if values else "—"


def table(headers, rows):
    header = "".join(f"<th>{escape(str(value))}</th>" for value in headers)
    body = "".join("<tr>" + "".join(f"<td>{escape(str(value))}</td>" for value in row)
                   + "</tr>" for row in rows)
    return f"<table><thead><tr>{header}</tr></thead><tbody>{body}</tbody></table>"


def json_block(value):
    return "<pre>" + escape(json.dumps(value, ensure_ascii=False, indent=2)) + "</pre>"


def write_report(output, manifest, records, annotations):
    by_variant = defaultdict(list)
    by_family = defaultdict(list)
    by_split = defaultdict(list)
    paired = defaultdict(dict)
    for identifier, case, _, scores in records:
        _, variant, rep = identifier.split("-")
        by_variant[variant].append(scores)
        by_family[variant, case["family"]].append(scores)
        by_split[variant, case["split"]].append(scores)
        paired[(case["id"], rep)][variant] = scores
    summary = []
    diagnosis = []
    confusion = []
    for variant, rows in sorted(by_variant.items()):
        times = [row["elapsed_ms"] for row in rows if row["elapsed_ms"] is not None]
        summary.append([variant, len(rows), *(fraction(rows, key) for key in METRICS),
                        sum(row["infra"] for row in rows), len(times), latency(times, .50),
                        latency(times, .95), sum(row["calls"] for row in rows),
                        sum(row["prompt_tokens"] for row in rows),
                        sum(row["eval_tokens"] for row in rows)])
        counts = Counter((row["expected"], row["status"]) for row in rows)
        confusion.extend((variant, *pair, n) for pair, n in sorted(counts.items()))
        diagnosis.extend((variant, error, n) for error, n in sorted(
            Counter(row["error"] for row in rows if row["error"]).items()))
    regressions = []
    paired_counts = Counter()
    for (case_id, rep), scored in paired.items():
        for left, right in (("A", "B"), ("B", "C"), ("A", "C")):
            if left not in scored or right not in scored:
                continue
            for key in METRICS:
                before, after = scored[left][key], scored[right][key]
                if before is not None and after is not None:
                    change = "регрессия" if before and not after else (
                        "улучшение" if after and not before else "без изменения")
                    paired_counts[left + "→" + right, METRICS[key], change] += 1
                    if change == "регрессия":
                        regressions.append((case_id, rep, left + "→" + right, METRICS[key]))
    source = manifest["source"]
    captured = sum(bool(trace) for _, _, trace, _ in records)
    model_responses = sum(bool((trace.get("calls") or [{}])[0].get("response"))
                          for _, _, trace, _ in records)
    chunks = [
        """<!doctype html><html lang="ru"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>AI Data Quality Lab</title>
<style>
body{font:16px/1.55 system-ui;margin:2rem auto;max-width:85rem;padding:0 1rem;color:#152630;background:#f7faf9}
table{border-collapse:collapse;margin:1rem 0;max-width:100%}
td,th{border:1px solid #b7ccc6;padding:.35rem .6rem;text-align:left}
th{background:#dcece5}pre{white-space:pre-wrap;overflow-wrap:anywhere;background:#eaf1ef;padding:1rem}
details{margin:.6rem 0;background:white;border:1px solid #c9d8d4;padding:.7rem}
summary{cursor:pointer}h1,h2{line-height:1.2}
</style><h1>AI Data Quality Lab</h1>""",
        f"<p>Источник: {escape(source)} · Обработка: replay · Записей: {captured}/{len(records)} "
        f"· Первых ответов модели: {model_responses}</p>",
        "<p>Доли рассчитаны на запланированных попытках. p50/p95 по наблюдаемым задержкам. "
        "Синтетический корпус, статистическая значимость не оценивалась.</p>",
        "<h2>Варианты</h2>",
        table(["Вариант", "N", *METRICS.values(), "Инфра", "N задержек", "p50 мс", "p95 мс",
               "Вызовы", "Токены входа", "Токены выхода"], summary),
        "<h2>Срезы</h2>",
        table(["Вариант", "Срез", "N", *METRICS.values()],
              [(variant, split, len(rows), *(fraction(rows, key) for key in METRICS))
               for (variant, split), rows in sorted(by_split.items())]),
        "<h2>Семейства</h2>",
        table(["Вариант", "Семейство", "N", *METRICS.values()],
              [(variant, family, len(rows), *(fraction(rows, key) for key in METRICS))
               for (variant, family), rows in sorted(by_family.items())]),
        "<h2>Матрица действий</h2>", table(["Вариант", "Эталон", "Факт", "N"], confusion),
        "<h2>Ошибки</h2>", table(["Вариант", "Код", "N"], diagnosis),
        "<h2>Парное сравнение</h2>",
        table(["Пара", "Проверка", "Изменение", "N"],
              [(*keys, count) for keys, count in sorted(paired_counts.items())]),
        "<h2>Регрессии</h2>", table(["Кейс", "Повтор", "Пара", "Проверка"], regressions),
        "<h2>Просмотр кейсов</h2>",
    ]
    for identifier, case, trace, scores in records:
        annotation = annotations.get(identifier, "Не оценено")
        chunks.append(f"<details id='{escape(identifier)}'><summary>{escape(identifier)} · "
                      f"{escape(scores['status'])} · {escape(case['question'])}</summary>"
                      "<h3>Эталон и rubric</h3>" + json_block(case)
                      + "<h3>Действие, SQL, строки, объяснение и raw</h3>" + json_block(trace)
                      + "<h3>Автоматические проверки</h3>" + json_block(scores)
                      + "<h3>Семантическая оценка и provenance</h3>" + json_block(annotation)
                      + "</details>")
    chunks.append("<h2>Конфигурация</h2>" + json_block(manifest))
    (output / "index.html").write_text("\n".join(chunks), encoding="utf-8")
