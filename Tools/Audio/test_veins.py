import hashlib
import json
from pathlib import Path
import unittest

from build_prologue import number
from build_sound_studies import APPROVED_TUNING_CENTS
from build_veins import HARMONIES, MELODIES, NAMES, ROWS, SPEED, module_data, score


class VeinsMusicTests(unittest.TestCase):
    def test_score_shape_and_complete_phrases(self):
        self.assertEqual((ROWS, SPEED, len(NAMES)), (48, 12, 8))
        self.assertEqual(len(HARMONIES), 9)
        for melody in MELODIES:
            self.assertEqual(sum(span for _, span in melody), ROWS)
        for pattern in score():
            self.assertEqual(len(pattern), 8)
            self.assertTrue(all(len(channel) == ROWS for channel in pattern))

    def test_only_approved_acoustic_roles_and_no_percussion_or_piano(self):
        pitches = {number(n) % 12 for n in ("D4", "E4", "F4", "G4", "A4", "B4", "C4")}
        used = set()
        for pattern in score():
            for channel in pattern:
                for row in channel:
                    if 1 <= row[0] <= 12:
                        used.add(row[2])
                        self.assertIn((row[1] * 12 + row[0]) % 12, pitches)
        self.assertEqual(used, {0, 1, 2, 3, 7})

    def test_native_master_matches_spec_and_is_reproducible(self):
        root = Path(__file__).resolve().parents[2] / "Audio/Veins"
        if not (root / "Veins.fur").exists():
            self.fail("Native candidate is missing")
        data = (root / "Veins.fur").read_bytes()
        spec = json.loads((root / "Veins_Track.json").read_text())
        self.assertEqual(data, module_data())
        self.assertEqual(hashlib.sha256(data).hexdigest(), spec["module_sha256"])
        self.assertEqual(spec["sample_tuning_cents"], APPROVED_TUNING_CENTS)
        self.assertEqual((spec["instrument_count"], spec["sample_count"]), (8, 9))


if __name__ == "__main__":
    unittest.main()
