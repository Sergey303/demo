#!/usr/bin/env python3
"""Check the entire staged Git snapshot; never infer quality from line count."""
import json
import math
import re
import subprocess
import sys

MAX_FILE = 12 * 1024
MAX_BYTES = 72 * 1024
MAX_FILES = 40
# Generated/review artifacts are measured separately, never counted as authored code.
ARTIFACTS = {"client/package-lock.json", "server/packages.lock.json", "docs/dashboard.png"}
PARTIAL = re.compile(r"\bpartial\b")
# Ignore normal, verbatim/raw strings, character literals and comments.
NON_CODE = re.compile(r'/\*[\s\S]*?\*/|//[^\n]*|(?:\$+)?("{3,})[\s\S]*?\1|(?:\$@|@\$|@)"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'')

def git(*args):
    return subprocess.check_output(["git", *args])

def main():
    errors, files, generated, context = [], {}, {}, {}
    for record in git("ls-files", "--stage", "-z").split(b"\0"):
        if not record:
            continue
        meta, rawpath = record.split(b"\t", 1)
        mode, oid, stage = meta.decode().split()
        path = rawpath.decode("utf-8")
        if stage != "0" or mode not in ("100644", "100755"):
            errors.append(f"{path}: unresolved or non-regular file")
            continue
        if re.search(r"(^|/)(?:\.env(?:\.[^/]+)?|credentials\.json|serviceAccountKey\.json)$|\.(?:pem|key|pfx|p12)$", path, re.I):
            errors.append(f"{path}: sensitive file name forbidden")
        data = git("cat-file", "blob", oid)
        if path in ARTIFACTS or (path == "server/wwwroot/index.html" or re.fullmatch(r"server/wwwroot/assets/index-[A-Za-z0-9_-]+\.(?:js|css)", path)):
            generated[path] = len(data)
            continue
        files[path] = len(data)
        if len(data) > MAX_FILE:
            errors.append(f"{path}: {len(data)} bytes > {MAX_FILE}")
        try:
            source = data.decode("utf-8")
        except UnicodeDecodeError:
            errors.append(f"{path}: unexpected binary")
            continue
        # Reproducible heuristic, not a model tokenizer. Estimate per text character.
        context[path] = len(source)
        if path.endswith(".cs") and PARTIAL.search(NON_CODE.sub(" ", source)):
            errors.append(f"{path}: C# partial is forbidden")
        if source.count("\x00"):
            errors.append(f"{path}: NUL is forbidden in authored files")
    total = sum(files.values())
    if total > MAX_BYTES:
        errors.append(f"authored bytes {total} > {MAX_BYTES}")
    if len(files) > MAX_FILES:
        errors.append(f"authored files {len(files)} > {MAX_FILES}")
    if sum(generated.values()) > 768 * 1024:
        errors.append("generated/delivery artifacts exceed 768 KiB")
    chars = sum(context.values())
    guide = context.get("AGENTS.md", 0)
    if guide > 4500:
        errors.append("AGENTS.md exceeds 4500 characters; move task-specific guidance")
    result = {"authored_files": len(files), "authored_bytes": total,
              "authored_chars": chars,
              "approx_authored_tokens_range": [math.ceil(chars / 4), math.ceil(chars / 2.5)],
              "approx_root_instruction_tokens_range": [math.ceil(guide / 4), math.ceil(guide / 2.5)],
              "estimate_method": "characters / 4 to / 2.5; not measured tokenizer tokens",
              "largest_authored_file_bytes": max(files.values(), default=0),
              "artifact_bytes": sum(generated.values()), "errors": errors}
    print(json.dumps(result, ensure_ascii=False, indent=2))
    return bool(errors)

if __name__ == "__main__":
    sys.exit(main())
