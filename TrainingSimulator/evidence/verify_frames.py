#!/usr/bin/env python3
"""Verify actual output of the OpenGL smoke without image packages."""
import hashlib
import json
from pathlib import Path
import sys


def require(condition, message):
    if not condition:
        raise ValueError(message)


def verify(root, replay):
    report = json.loads((root / "report.json").read_text())
    require(all(isinstance(report[k], str) and report[k].strip()
                for k in ("glVersion", "vendor", "renderer", "shader")), "Missing GL metadata")
    require(report["matrixDepthProbe"] == "PASS", "Matrix/depth probe did not pass")
    expected = [
        ("shader-depth-probe", "Ready", 0, 100),
        ("ready", "Ready", 0, 100),
        ("collision-paused", "Paused", 80, 90),
        ("completed", "Completed", 310, 100),
    ]
    require(len(report["frames"]) == len(expected), "Expected four frames")
    sizes, hashes = [], set()
    for frame, (name, phase, tick, score) in zip(report["frames"], expected):
        require(frame["filename"] == name + ".ppm", f"{name}: unexpected filename")
        require((frame["phase"], frame["tick"], frame["score"]) == (phase, tick, score),
                f"{name}: unexpected simulation state")
        data = (root / frame["filename"]).read_bytes()
        digest = hashlib.sha256(data).hexdigest().upper()
        require(digest == frame["sha256"] and digest not in hashes, f"{name}: mismatched or repeated hash")
        hashes.add(digest)
        magic, dimensions, maxval, pixels = data.split(b"\n", 3)
        w, h = map(int, dimensions.split())
        require((magic, maxval) == (b"P6", b"255") and (w, h) == (frame["width"], frame["height"]),
                f"{name}: PPM header disagrees with report")
        require(w >= 320 and h >= 240 and len(pixels) == w * h * 3, f"{name}: invalid pixel dimensions")
        sizes.append((w, h))
        if name == "shader-depth-probe":
            def pixel(x, y):
                i = ((h - 1 - y) * w + x) * 3
                return tuple(pixels[i:i + 3])
            r, g, b = pixel(w * 3 // 4, h // 2)
            require(r > 120 and g == b == 0, f"{name}: expected red at depth probe")
            r, g, b = pixel(w // 4, h * 3 // 4)
            require(b > 120 and r == g == 0, f"{name}: expected blue at projection probe")
        else:
            colors = iter(pixels)
            distinct = set()
            for color in zip(colors, colors, colors):
                distinct.add(color)
                if len(distinct) == 8:
                    break
            require(len(distinct) == 8, f"{name}: insufficient color variation")
    require(sizes[0] == sizes[1] == sizes[2] and sizes[2] != sizes[3], "Expected resize before completed frame")
    final = report["frames"][-1]
    snapshot_hash = final["snapshotHash"]
    require(isinstance(snapshot_hash, str) and len(snapshot_hash) == 64
            and all(c in "0123456789ABCDEF" for c in snapshot_hash), "Invalid final snapshot hash")
    # Replay CLI uses the numeric Phase enum (Completed = 3).
    require((replay["phase"], replay["tick"], replay["score"], replay["hash"])
            == (3, final["tick"], final["score"], snapshot_hash),
            "Completed frame snapshot disagrees with verified replay")
    print(f"Four frame hashes, pixel checks and replay binding PASS | {report['renderer']} | {report['glVersion']}")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit(f"Usage: {sys.argv[0]} FRAME_DIRECTORY < VERIFIED_REPLAY_JSON")
    try:
        verify(Path(sys.argv[1]), json.load(sys.stdin))
    except (OSError, ValueError, KeyError, TypeError) as error:
        raise SystemExit(f"Frame verification failed: {error}") from error
