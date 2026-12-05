import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = "98c31eb0e096070e99fb4f0ef553edc9c55b965a"
SCOPE = "377cdc23919bc0cad374da17751b3a2a28e17dfb"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def encode(value):
    return json.dumps(value, ensure_ascii=False, sort_keys=True, allow_nan=False)


def load(path):
    return json.loads((ROOT / path).read_text())


def verify_frozen():
    manifest = (ROOT / "evaluation/FROZEN.sha256").read_bytes()
    for line in manifest.decode().splitlines():
        expected, path = line.split(maxsplit=1)
        if digest((ROOT / path).read_bytes()) != expected:
            raise ValueError(f"Frozen input changed: {path}")
    return digest(manifest)


def code_hash():
    paths = sorted(path for package in ("agent", "experiments", "evaluation")
                   for path in (ROOT / package).glob("*.py"))
    paths.append(ROOT / "requirements.txt")
    return digest(encode({str(path.relative_to(ROOT)): digest(path.read_bytes())
                          for path in paths}).encode())
