"""Fixed disposable database principal, with bounded per-query transactions."""
from datetime import date
from decimal import Decimal
import os

from evaluation.corpus import encode
from agent.fixture import verify_snapshot
from agent.sql_gate import validate


ROW_CAP = 50
BYTE_CAP = 8192
ROLE = "ai_dq_reader"
DATABASE = "ai_dq_lab"


def cell(value):
    if isinstance(value, Decimal):
        return {"decimal": str(value)}
    if isinstance(value, date):
        return {"date": value.isoformat()}
    if value is None or type(value) in (int, str, bool):
        return value
    raise ValueError("Неподдерживаемый тип результата")


def connect(fixture):
    import psycopg
    from psycopg.conninfo import conninfo_to_dict

    suffix = "_EXPANDED" if fixture == "expanded" else ""
    dsn = os.environ.get(f"AI_DQ_CONNINFO{suffix}")
    if not dsn:
        raise RuntimeError("Нет conninfo для снимка")
    params = conninfo_to_dict(dsn)
    if params.get("user") != ROLE or params.get("dbname") != DATABASE:
        raise RuntimeError("Требуется фиксированная роль и одноразовая БД")
    if {"service", "options"} & params.keys():
        raise RuntimeError("Параметры service/options не поддерживаются")
    return psycopg.connect(**(params | {"connect_timeout": 3, "client_encoding": "UTF8"}))


def prepare(cursor):
    cursor.execute("SET TRANSACTION ISOLATION LEVEL REPEATABLE READ, READ ONLY")
    cursor.execute("SET LOCAL statement_timeout = '1500ms'")
    cursor.execute("SET LOCAL lock_timeout = '500ms'")
    cursor.execute("SET LOCAL search_path = pg_catalog")
    cursor.execute("SET LOCAL standard_conforming_strings = on")
    cursor.execute("""
        SELECT current_user, session_user, current_database(), current_setting('transaction_read_only'),
               NOT (r.rolsuper OR r.rolcreaterole OR r.rolcreatedb OR r.rolreplication OR r.rolbypassrls),
               d.datdba <> r.oid,
               NOT EXISTS (SELECT FROM pg_auth_members m WHERE m.member = r.oid)
        FROM pg_roles r JOIN pg_database d ON d.datname = current_database()
        WHERE r.rolname = current_user
    """)
    if cursor.fetchone() != (ROLE, ROLE, DATABASE, "on", True, True, True):
        raise RuntimeError("Не подтверждена ограниченная роль")


def execute(sql, fixture):
    validate(sql)
    with connect(fixture) as connection, connection.cursor() as cursor:
        prepare(cursor)
        verify_snapshot(cursor, fixture)
        # A server-side cursor bounds the transfer without embedding or modifying the input.
        with connection.cursor("lab_result") as result:
            result.execute(sql)
            records = result.fetchmany(ROW_CAP + 1)
            columns = [description.name for description in result.description]
    rows = []
    for record in records[:ROW_CAP]:
        rows.append([cell(value) for value in record])
        if len(encode({"columns": columns, "rows": rows}).encode()) > BYTE_CAP:
            rows.pop()
            break
    return {"columns": columns, "rows": rows, "truncated": len(rows) < len(records)}
