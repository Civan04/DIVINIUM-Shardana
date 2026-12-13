import hashlib
import json
from pathlib import Path
import unittest
import wave
import array

ROOT = Path(__file__).resolve().parents[2]


class ExteriorAmbienceTests(unittest.TestCase):
    def test_sources_are_documented_field_recordings_with_cc0(self):
        manifest = json.loads((ROOT / "Audio/WorldEffects/ExteriorSources.json").read_text())
        self.assertEqual(len(manifest["sources"]), 5)
        for source in manifest["sources"]:
            self.assertEqual(source["license"], "CC0-1.0")
            self.assertTrue(source["page"].startswith("https://"))
            self.assertEqual(len(source["sourceSha256"]), 64)
            path = ROOT / source["runtime"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), source["runtimeSha256"])

    def test_pcm_levels_and_wraps(self):
        manifest = json.loads((ROOT / "Audio/WorldEffects/ExteriorSources.json").read_text())
        for source in manifest["sources"]:
            with self.subTest(source=source["name"]), wave.open(str(ROOT / source["runtime"])) as audio:
                self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
                data = array.array("h", audio.readframes(audio.getnframes()))
                self.assertTrue(any(abs(v) > 32 for v in data))
                self.assertLess(max(abs(v) for v in data), 30000)
                self.assertEqual(data[:2], data[-2:])
                self.assertGreater(source["rms"], .001)


if __name__ == "__main__":
    unittest.main()
