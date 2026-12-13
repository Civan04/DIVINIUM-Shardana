import json
import unittest
import wave

import numpy as np

from export_finale_r2_runtime import OUTPUT, RATE, ROOT, sha


class FinaleRuntimeTests(unittest.TestCase):
    def setUp(self):
        self.report = json.loads((OUTPUT / "Runtime.json").read_text())

    def test_only_approved_sources_are_exported_without_touching_masters(self):
        approval = json.loads((OUTPUT / "Approval.json").read_text())
        self.assertTrue(approval["listening_approved"])
        self.assertEqual(len(self.report["segments"]), 6)
        for segment in self.report["segments"]:
            self.assertEqual(sha(ROOT / segment["source"]), segment["source_sha256"])
            self.assertEqual(sha(ROOT / segment["file"]), segment["sha256"])

    def test_stereo_pcm_lengths_headroom_and_no_padding_at_loop_seams(self):
        for segment in self.report["segments"]:
            with wave.open(str(ROOT / segment["file"])) as stream:
                self.assertEqual((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()), (2, 2, RATE))
                self.assertEqual(stream.getnframes(), segment["frames"])
                data = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").reshape(-1, 2).astype(float) / 32768
            self.assertLess(float(np.max(np.abs(data))), .89)
            if segment["loop"]:
                self.assertLessEqual(float(np.max(np.abs(data[0] - data[-1]))), 1 / 32768)
                for end in (data[:RATE // 10], data[-RATE // 10:]):
                    self.assertGreater(float(np.sqrt(np.mean(end ** 2))), .00001)
                if segment["name"] == "Shore_Dialogue_Loop":
                    self.assertEqual(segment["seconds"], 30)
                else:
                    stem = segment["name"].removesuffix("_Loop")
                    score = json.loads((OUTPUT / stem / "Score.json").read_text())
                    self.assertAlmostEqual(segment["seconds"], score["score_seconds"], delta=.001)


if __name__ == "__main__":
    unittest.main()
