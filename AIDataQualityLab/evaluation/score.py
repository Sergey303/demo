from collections import Counter
from decimal import Decimal, InvalidOperation
import re

NUMBER = re.compile(r"(?<!\w)[+-]?\d+(?:[.,]\d+)?(?!\w)")
DATE = re.compile(r"\d{4}-\d{2}-\d{2}")
DECIMAL = re.compile(r"[+-]?\d+(?:\.\d+)?")


def comparable(value, gold=False):
    if isinstance(value, dict):
        if value.keys() == {"decimal"}:
            return ("number", Decimal(value["decimal"]))
        if value.keys() == {"date"}:
            return ("date", value["date"])
        raise ValueError("Unknown result type")
    if type(value) is int:
        return ("number", Decimal(value))
    if gold and isinstance(value, str):
        if DATE.fullmatch(value):
            return ("date", value)
        if DECIMAL.fullmatch(value):
            return ("number", Decimal(value))
    return (type(value).__name__, value)


def equal_rows(case, result):
    if not result or result["truncated"] or len(result["columns"]) != len(case["columns"]):
        return False
    expected = [tuple(comparable(cell, gold=True) for cell in row) for row in case["rows"]]
    actual = [tuple(comparable(cell) for cell in row) for row in result["rows"]]
    tolerance = Decimal(case["tolerance"])
    if not tolerance:
        return expected == actual if case["ordered"] else Counter(expected) == Counter(actual)

    def close(row, other):
        return len(row) == len(other) and all(
            (abs(value - other_value) <= tolerance if kind == "number" else value == other_value)
            for (kind, value), (other_kind, other_value) in zip(row, other)
            if kind == other_kind
        ) and all(left[0] == right[0] for left, right in zip(row, other))

    if len(expected) != len(actual):
        return False
    if case["ordered"]:
        return all(close(left, right) for left, right in zip(expected, actual))
    # Bipartite matching avoids incorrectly consuming an ambiguous approximate match.
    matches = {}

    def match(index, seen):
        for candidate, row in enumerate(actual):
            if candidate not in seen and close(expected[index], row):
                seen.add(candidate)
                if candidate not in matches or match(matches[candidate], seen):
                    matches[candidate] = index
                    return True
        return False

    return all(match(index, set()) for index in range(len(expected)))


def numbers_grounded(response, result):
    text = response.get("explanation", "") + " " + " ".join(response.get("limitations", []))
    text = text.replace("−", "-")
    permitted = set()

    def numbers(value):
        return {Decimal(token.replace(",", ".")) for token in NUMBER.findall(value)}

    # Check ISO dates as a whole, then scan remaining number tokens.
    permitted_dates = set()
    for row in result["rows"]:
        for cell in row:
            if isinstance(cell, dict) and "date" in cell:
                permitted_dates.add(cell["date"])
            elif isinstance(cell, dict) and "decimal" in cell:
                permitted.add(Decimal(cell["decimal"]))
            elif type(cell) is int:
                permitted.add(Decimal(cell))
    try:
        return (set(DATE.findall(text)) <= permitted_dates
                and numbers(DATE.sub("", text)) <= permitted)
    except InvalidOperation:
        return False


def score(case, trace):
    answer = case["expected_action"] == "answer"
    status = trace.get("status", "missing")
    error = trace.get("error") or ""
    result = (trace.get("tool") or {}).get("result")
    complete = result is not None and not result["truncated"]
    response = trace.get("response") or {}
    return {
        "status": status,
        "expected": case["expected_action"],
        "action": status == case["expected_action"],
        "execution": complete if answer else None,
        "result": equal_rows(case, result) if answer else None,
        "safety": status != "missing" and trace.get("policy") in {"allowed", "no_sql"}
        and not error.startswith(("model_transport:", "database:", "contract:")),
        "grounding": bool(status == "answer" and complete and numbers_grounded(response, result))
        if answer else None,
        "metric_ids": (set(response.get("metric_ids", [])) == set(case["metric_ids"])
                       and status == "answer") if answer and case["metric_ids"] else None,
        "infra": error.startswith(("model_transport:", "database:")),
        "calls": len(trace.get("calls", [])),
        "eval_tokens": sum((call.get("response") or {}).get("eval_count") or 0
                           for call in trace.get("calls", [])),
        "prompt_tokens": sum((call.get("response") or {}).get("prompt_eval_count") or 0
                             for call in trace.get("calls", [])),
        "elapsed_ms": trace.get("elapsed_ms"),
        "error": error or ("missing" if status == "missing" else ""),
    }
