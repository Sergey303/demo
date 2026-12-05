"""Check replay evidence against the runner's recorded state transitions."""
from datetime import date
from decimal import Decimal
import re

from agent.database import BYTE_CAP, ROW_CAP
from agent.runner import (
    FIELDS, INTERPRETATION, METRICS, ContractError, parse, validate_action,
)
from evaluation.corpus import digest, encode
from evaluation.score import DECIMAL, numbers_grounded


def require(condition):
    if not condition:
        raise ValueError("inconsistent trace evidence")


def hash_value(value):
    return isinstance(value, str) and re.fullmatch(r"[0-9a-f]{64}", value)


def read_call(call, fields):
    require(hash_value(call["prompt_hash"]))
    raw = call["response"]
    if raw is None:
        return None, None
    for key in ("eval_count", "prompt_eval_count", "total_duration"):
        if key in raw:
            require(type(raw[key]) is int and raw[key] >= 0)
    try:
        return parse(raw["content"], fields), None
    except ContractError as error:
        return None, f"contract:{error}"


def validate_result(result):
    columns, rows = result["columns"], result["rows"]
    require(result.keys() == {"columns", "rows", "truncated"}
            and type(result["truncated"]) is bool
            and isinstance(columns, list) and columns
            and all(isinstance(name, str) for name in columns)
            and isinstance(rows, list) and len(rows) <= ROW_CAP
            and len(encode({"columns": columns, "rows": rows}).encode()) <= BYTE_CAP)
    for row in rows:
        require(isinstance(row, list) and len(row) == len(columns))
        for cell in row:
            if type(cell) is dict and cell.keys() == {"decimal"}:
                # PostgreSQL numeric may serialize zero with an exponent.
                require(isinstance(cell["decimal"], str)
                        and (DECIMAL.fullmatch(cell["decimal"])
                             or re.fullmatch(r"[+-]?\d+(?:\.\d+)?[eE][+-]?\d+", cell["decimal"]))
                        and Decimal(cell["decimal"]).is_finite())
            elif type(cell) is dict and cell.keys() == {"date"}:
                require(date.fromisoformat(cell["date"]).isoformat() == cell["date"])
            else:
                require(cell is None or type(cell) in (int, bool, str))


def validate_trace(trace):
    calls = trace["calls"]
    require(isinstance(calls, list) and 1 <= len(calls) <= (2 if trace["variant"] == "C" else 1))
    require(trace["prompt_hash"] == calls[0]["prompt_hash"] and hash_value(trace["catalog_hash"]))
    response, parse_error = read_call(calls[0], FIELDS)
    status, policy, error = trace["status"], trace["policy"], trace["error"]
    tool = trace["tool"]
    result = None
    if tool is not None:
        require(tool.keys() == {"sql", "result"} and response is not None
                and response["status"] == "answer" and tool["sql"] == response["sql"])
        result = tool["result"]
    if result is None:
        require(trace["result_ref"] is None and len(calls) == 1)
    else:
        validate_result(result)
        require(trace["result_ref"] == digest(encode(result).encode()) and policy == "allowed")

    def outcome(expected_status, expected_policy, expected_error):
        require((status, policy, error) == (expected_status, expected_policy, expected_error))

    if response is None:
        require(tool is None and trace["response"] is None)
        expected_error = parse_error or transport_error(error)
        outcome("error", "no_sql", expected_error)
        return

    try:
        if response["case_id"] != trace["case_id"]:
            raise ContractError("wrong_case_id")
        validate_action(response)
        if not set(response["metric_ids"]) <= {item["id"] for item in METRICS["metrics"]}:
            raise ContractError("unknown_metric")
    except ContractError as exc:
        require(tool is None and trace["response"] == response)
        blocked = str(exc) == "inconsistent_sql" and response["sql"]
        outcome("error", "blocked" if blocked else "no_sql", f"contract:{exc}")
        return

    if response["status"] != "answer":
        require(tool is None and trace["response"] == response)
        outcome(response["status"], "no_sql", None)
        return

    require(tool is not None)
    if result is None:
        require(trace["response"] == response and isinstance(error, str))
        if error == "policy:sql_denied":
            outcome("error", "blocked", error)
        elif re.fullmatch(r"sql:(22|42)[0-9A-Z]{3}", error):
            outcome("error", "allowed", error)
        else:
            require(error.startswith("database:") and len(error) > len("database:"))
            outcome("error", "no_sql", error)
        return
    if result["truncated"]:
        require(len(calls) == 1 and trace["response"] == response)
        outcome("error", "allowed", "result:truncated")
        return

    if trace["variant"] == "C":
        require(len(calls) == 2)
        interpretation, parse_error = read_call(calls[1], INTERPRETATION)
        if interpretation is None:
            require(trace["response"] == response)
            outcome("error", "allowed", parse_error or transport_error(error))
            return
        response |= interpretation
    require(trace["response"] == response)
    if numbers_grounded(response, result):
        outcome("answer", "allowed", None)
    else:
        outcome("error", "allowed", "contract:ungrounded_numbers")


def transport_error(error):
    require(isinstance(error, str) and error.startswith("model_transport:")
            and len(error) > len("model_transport:"))
    return error
