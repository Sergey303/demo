"""Positive policy for a single flat PostgreSQL SELECT; no query rewriting."""
import re

from evaluation.corpus import load

SCHEMA = load("metrics/metadata.json")["schema"]
FUNCTIONS = {"sum", "count", "avg", "min", "max", "round", "coalesce", "nullif"}
ARITHMETIC = {"+", "-", "*", "/"}
COMPARISONS = {"=", "<>", "<", ">", "<=", ">=", "!="}
IDENTIFIER = re.compile(r"[a-z_][a-z_0-9]{0,62}")


class PolicyError(ValueError):
    pass


def require(condition):
    if not condition:
        raise PolicyError("SQL за пределами разрешённого подмножества")


def shape(node, allowed):
    require(isinstance(node, dict) and not node.keys() - set(allowed) - {"location"})


def tag(node):
    require(isinstance(node, dict) and len(node) == 1)
    return next(iter(node.items()))


def name(node):
    kind, value = tag(node)
    require(kind == "String" and IDENTIFIER.fullmatch(value.get("sval", "")))
    return value["sval"]


def expression(node, columns, depth=0):
    require(depth <= 8)
    kind, value = tag(node)
    if kind == "ColumnRef":
        shape(value, {"fields"})
        fields = value["fields"]
        require(len(fields) == 1 and name(fields[0]) in columns)
    elif kind == "A_Const":
        shape(value, {"ival", "fval", "sval", "boolval", "isnull"})
        require(len(str(value)) <= 400)
        if "fval" in value:
            require(re.fullmatch(r"[+-]?\d{0,12}\.?\d{0,8}", value["fval"].get("fval", "")))
    elif kind in {"CoalesceExpr", "BoolExpr", "NullTest"}:
        if kind == "NullTest":
            shape(value, {"arg", "nulltesttype"})
            require(value.get("nulltesttype", "IS_NULL") in {"IS_NULL", "IS_NOT_NULL"})
            expression(value["arg"], columns, depth + 1)
        else:
            shape(value, {"args", "boolop"} if kind == "BoolExpr" else {"args"})
            for arg in value["args"]:
                expression(arg, columns, depth + 1)
    elif kind == "A_Expr":
        shape(value, {"kind", "name", "lexpr", "rexpr"})
        require(len(value["name"]) == 1)
        operator = value["name"][0].get("String", {}).get("sval")
        form = value.get("kind", "AEXPR_OP")
        require((form == "AEXPR_OP" and operator in ARITHMETIC | COMPARISONS)
                or (form == "AEXPR_NULLIF" and operator == "="))
        for field in ("lexpr", "rexpr"):
            if field in value:
                expression(value[field], columns, depth + 1)
    elif kind == "FuncCall":
        shape(value, {"funcname", "args", "agg_star", "agg_distinct", "funcformat"})
        require(len(value["funcname"]) == 1)
        function = name(value["funcname"][0])
        require(function in FUNCTIONS)
        args = value.get("args", [])
        if value.get("agg_star"):
            require(function == "count" and not args and not value.get("agg_distinct"))
        else:
            require(len(args) in ({1, 2} if function == "round" else {1}))
            require(not value.get("agg_distinct") or function in {"count", "sum", "avg", "min", "max"})
            if function == "round" and len(args) == 2:
                scale = args[1].get("A_Const", {}).get("ival")
                require(isinstance(scale, dict) and 0 <= scale.get("ival", 0) <= 6)
            for arg in args:
                expression(arg, columns, depth + 1)
    else:
        raise PolicyError("SQL содержит неподдерживаемое выражение")


def validate(sql):
    import json

    from pglast.parser import ParseError, parse_sql_json

    require(isinstance(sql, str) and 0 < len(sql.encode()) <= 4096)
    try:
        statements = json.loads(parse_sql_json(sql))["stmts"]
    except (ParseError, ValueError, RecursionError):
        raise PolicyError("SQL не разобран") from None
    validate_statements(statements)
    return sql


def validate_statements(statements):
    require(len(statements) == 1)
    kind, select = tag(statements[0]["stmt"])
    require(kind == "SelectStmt")
    shape(select, {"targetList", "fromClause", "whereClause", "groupClause", "havingClause",
                   "sortClause", "limitCount", "limitOption", "op"})
    require(select.get("op", "SETOP_NONE") == "SETOP_NONE")
    source = select.get("fromClause", [])
    require(len(source) == 1)
    kind, source = tag(source[0])
    require(kind == "RangeVar")
    shape(source, {"schemaname", "relname", "inh", "relpersistence"})
    require(source.get("schemaname") == "report" and source.get("relname") in SCHEMA)
    columns = set(SCHEMA[source["relname"]]["columns"])
    aliases = set()
    targets = select.get("targetList", [])
    require(0 < len(targets) <= 12)
    for target in targets:
        kind, body = tag(target)
        require(kind == "ResTarget")
        shape(body, {"name", "val"})
        if "name" in body:
            require(IDENTIFIER.fullmatch(body["name"]))
            aliases.add(body["name"])
        expression(body["val"], columns)
    for field in ("whereClause", "havingClause"):
        if field in select:
            expression(select[field], columns)
    for item in select.get("groupClause", []):
        expression(item, columns)
    for item in select.get("sortClause", []):
        kind, body = tag(item)
        require(kind == "SortBy")
        shape(body, {"node", "sortby_dir", "sortby_nulls"})
        expression(body["node"], aliases | columns)
    if "limitCount" in select:
        kind, body = tag(select["limitCount"])
        require(kind == "A_Const" and "ival" in body)
        require(0 <= body["ival"].get("ival", 0) <= 50)
        require(select.get("limitOption") in (None, "LIMIT_OPTION_COUNT"))
