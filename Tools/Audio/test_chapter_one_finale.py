#!/usr/bin/env python3
"""Verify native masters, runtime exports and published render evidence."""

import hashlib
import json
from pathlib import Path
import unittest
import wave

from build_chapter_one_finale import ROWS, SPEEDS, score

ROOT = Path(__file__).resolve().parents[2]


class FinaleAudioTests(unittest.TestCase):
    def test_complete_native_phrases(self):
        for cue in SPEEDS:
            with self.subTest(cue=cue):
                music = score(cue)
                self.assertEqual(len(music), 9)
                self.assertTrue(all(len(pattern) == 8 and all(len(ch) == ROWS for ch in pattern) for pattern in music))

    def test_exact_native_and_runtime_hashes(self):
        for cue in SPEEDS:
            with self.subTest(cue=cue):
                folder = ROOT / "Audio/ChapterOneFinale" / cue
                report = json.loads((folder / (cue + "_Verification.json")).read_text())
                manifest = json.loads((folder / (cue + "_Track.json")).read_text())
                native = hashlib.sha256((folder / (cue + ".fur")).read_bytes()).hexdigest()
                runtime = ROOT / "Assets/Audio/Music/ChapterOneFinale" / (cue + "_Loop.wav")
                self.assertEqual(report["module_sha256"], native)
                self.assertEqual(manifest["module_sha256"], native)
                self.assertEqual(report[cue + "_Loop.wav_sha256"], hashlib.sha256(runtime.read_bytes()).hexdigest())
                self.assertEqual(report["checks"]["loop"]["clipped_samples"], 0)
                self.assertLessEqual(max(report["checks"]["loop"]["wrap_delta_full_scale"]), .002)
                with wave.open(str(runtime)) as source:
                    self.assertEqual(source.getparams()[:3], (2, 2, 44100))
                    self.assertAlmostEqual(source.getnframes() / 44100, 8 * ROWS * SPEEDS[cue] / 60, places=5)

    def test_rejected_archive_is_not_artistically_approved(self):
        runtime = ROOT / "Assets/Audio/Music/ChapterOneFinale"
        self.assertEqual(sorted(p.name for p in runtime.glob("*.wav")), sorted(c + "_Loop.wav" for c in SPEEDS))
        for cue in SPEEDS:
            manifest = json.loads((ROOT / "Audio/ChapterOneFinale" / cue / (cue + "_Track.json")).read_text())
            self.assertEqual("rejected_by_author_not_for_runtime", manifest["status"])
        approval = json.loads((ROOT / "Audio/ChapterOneFinale/Approval.json").read_text())
        self.assertEqual(approval["status"], "rejected_by_author_not_for_runtime")


if __name__ == "__main__":
    unittest.main()
