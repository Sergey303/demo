"""Exercise the frame CLI with synthetic pixels and real headless replay results."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
OFFLINE = ROOT / "tests/offline/bin/Release/net10.0/OfflineChecks.dll"


class FrameReplayTests(unittest.TestCase):
    def test_completed_frames_require_their_own_verified_replay(self):
        results = json.loads(subprocess.check_output(["dotnet", str(OFFLINE), "--frame-replay-results"]))
        completed, timeout = results["completed"], results["timeout"]
        self.assertEqual(completed["phase"], 3)
        self.assertEqual(timeout["phase"], 4)

        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            frames = []
            for index, (name, phase, tick, score) in enumerate([
                ("shader-depth-probe", "Ready", 0, 100),
                ("ready", "Ready", 0, 100),
                ("collision-paused", "Paused", 80, 90),
                ("completed", "Completed", 310, 100),
            ]):
                width, height = (320 if index < 3 else 321), 240
                pixels = bytearray(width * height * 3)
                if index == 0:
                    for x, y, color in [(240, 120, b"\xff\0\0"), (80, 180, b"\0\0\xff")]:
                        offset = ((height - 1 - y) * width + x) * 3
                        pixels[offset:offset + 3] = color
                else:
                    pixels[:24] = bytes(range(index, index + 24))
                data = f"P6\n{width} {height}\n255\n".encode() + pixels
                filename = name + ".ppm"
                (root / filename).write_bytes(data)
                frames.append(dict(filename=filename, phase=phase, tick=tick, score=score,
                                   width=width, height=height, sha256=hashlib.sha256(data).hexdigest().upper()))
            frames[-1]["snapshotHash"] = completed["hash"]
            report = dict(glVersion="fixture", vendor="fixture", renderer="fixture",
                          shader="fixture", matrixDepthProbe="PASS", frames=frames)
            (root / "report.json").write_text(json.dumps(report))

            def verify(replay):
                return subprocess.run([sys.executable, "-O", str(ROOT / "evidence/verify_frames.py"), directory],
                                      input=json.dumps(replay), capture_output=True, text=True)

            match = verify(completed)
            self.assertEqual(match.returncode, 0, match.stderr)
            for replay in (timeout, completed | {"hash": timeout["hash"]},
                           completed | {"phase": timeout["phase"]},
                           completed | {"tick": timeout["tick"]},
                           completed | {"score": timeout["score"]}):
                with self.subTest(replay=replay):
                    mismatch = verify(replay)
                    self.assertEqual(mismatch.returncode, 1)
                    self.assertIn("Completed frame snapshot disagrees with verified replay", mismatch.stderr)


if __name__ == "__main__":
    unittest.main()
