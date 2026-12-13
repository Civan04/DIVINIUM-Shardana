import hashlib
import itertools
import json
from pathlib import Path
import subprocess
import unittest

import mido
import numpy as np

from build_finale_r2 import OUTPUT, SF_HASH, shore, village, shelter, credits


class FinaleR2Tests(unittest.TestCase):
    def test_four_scores_have_independent_melodies_rhythms_and_palettes(self):
        scores = [composer() for composer in (shore, village, shelter, credits)]
        self.assertEqual(len({(s.key, s.bpm, s.meter) for s in scores}), 4)
        fingerprints = []
        for score in scores:
            lead = score.tracks[0]["notes"]
            sequence = [n["pitch"] for n in lead]
            intervals = [b - a for a, b in zip(sequence, sequence[1:])]
            fingerprints.append({tuple(intervals[i:i + 8]) for i in range(len(intervals) - 7)})
            self.assertTrue(all(t["program"] >= 8 or t["channel"] == 9 for t in score.tracks), "No piano replacement for the approved instrumentation")
        for left, right in itertools.combinations(fingerprints, 2):
            self.assertFalse(left & right, "Shared long melodic phrase, even after transposition")

    def test_native_midi_matches_documented_score_and_has_no_stuck_or_overlapping_keys(self):
        for stem in ("Shore", "MariErmi", "Shelter", "Credits"):
            folder = OUTPUT / stem
            data = json.loads((folder / "Score.json").read_text())
            path = folder / (stem + ".mid")
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), data["source_sha256"])
            midi = mido.MidiFile(path)
            self.assertEqual(len(midi.tracks), len(data["tracks"]) + 1)
            active = set()
            for message in midi:
                if message.is_meta or message.type not in ("note_on", "note_off"):
                    continue
                key = (message.channel, message.note)
                if message.type == "note_on" and message.velocity:
                    self.assertNotIn(key, active, (stem, "overlapping key", key))
                    active.add(key)
                else:
                    self.assertIn(key, active, (stem, "unmatched release", key))
                    active.remove(key)
            self.assertFalse(active)
            self.assertAlmostEqual(midi.length, data["score_seconds"], delta=.01)

    def test_every_master_is_finite_unclipped_and_has_a_complete_release_tail(self):
        for stem in ("Shore", "MariErmi", "Shelter", "Credits"):
            folder = OUTPUT / stem
            report = json.loads((folder / "Render.json").read_text())
            self.assertEqual(report["source_soundfont_sha256"], SF_HASH)
            self.assertEqual(report["clipped_samples"], 0)
            self.assertTrue(report["finite"])
            self.assertGreater(report["seconds"], 70)
            self.assertLess(report["peak_dbfs"], -3)
            self.assertEqual(report["final_sample"], 0)
            for suffix, key in ((".flac", "master_sha256"), (".mp3", "listening_sha256")):
                path = folder / (stem + suffix)
                self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), report[key])
                subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "null", "-"], check=True, capture_output=True)

    def test_listening_copy_comes_from_the_same_master_without_a_second_gain(self):
        for stem in ("Shore", "MariErmi", "Shelter", "Credits"):
            decoded = []
            for suffix in (".flac", ".mp3"):
                raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(OUTPUT / stem / (stem + suffix)),
                                               "-t", "35", "-f", "f32le", "-ac", "1", "-"])
                decoded.append(np.frombuffer(raw, dtype="<f4"))
            count = min(map(len, decoded))
            a, b = [v[:count] for v in decoded]
            self.assertGreater(float(np.corrcoef(a, b)[0, 1]), .985)
            ratio = float(np.sqrt(np.mean(b ** 2) / np.mean(a ** 2)))
            self.assertAlmostEqual(ratio, 1, delta=.06)


if __name__ == "__main__":
    unittest.main()
