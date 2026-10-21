from pathlib import Path
import hashlib
import struct
import subprocess
import sys
import tempfile
import unittest

import build_prologue as music


class PrologueTests(unittest.TestCase):
    def test_pitch_octave_boundary(self):
        self.assertEqual(music.pitch("C4"), (12, 3))
        self.assertEqual(music.pitch("B3"), (11, 3))
        self.assertEqual(music.pitch("D4"), (2, 4))
        self.assertEqual(music.pitch("Eb4"), (3, 4))

    def test_note_release_and_collision_guard(self):
        pattern = [[*music.EMPTY_ROW] for _ in range(music.ROWS)]
        music.note(pattern, 4, "D4", 2, 127, 8)
        self.assertEqual(pattern[4][:4], [2, 4, 2, 127])
        self.assertEqual(pattern[12][:2], [101, 0])
        with self.assertRaises(ValueError):
            music.note(pattern, 12, "A4", 2, 70, 4)
        with self.assertRaises(ValueError):
            music.note(pattern, 60, "D4", 2, 70, 4)
        with self.assertRaises(ValueError):
            music.note(pattern, 6, "A4", 2, 70, 2)

    def test_pcm_volume_is_linear_not_fm_attenuation(self):
        pattern = [[*music.EMPTY_ROW] for _ in range(music.ROWS)]
        music.note(pattern, 0, "D4", 2, 64, 2)
        self.assertEqual(pattern[0][3], 64)

    def test_three_sample_instruments_with_soft_release(self):
        instruments = music.instruments()
        self.assertEqual(len(instruments), 3)
        for instrument in instruments:
            self.assertEqual(instrument[:4], b"INS2")
            self.assertEqual(struct.unpack_from("<HH", instrument, 8), (127, 41))
            cursor = 12
            features = {}
            while cursor < len(instrument):
                code, length = struct.unpack_from("<2sH", instrument, cursor)
                cursor += 4
                features[code] = instrument[cursor:cursor + length]
                cursor += length
            self.assertNotIn(b"FM", features)
            self.assertIn(b"SM", features)
            self.assertIn(b"MA", features)
            self.assertEqual(features[b"MA"][-2:], bytes([0, 255]))
            self.assertEqual(features[b"EN"], b"")

    def test_native_block_sizes_and_patterns(self):
        data = music.build_module()
        self.assertEqual(data[:16], b"-Furnace module-")
        self.assertEqual(struct.unpack_from("<HHI", data, 16), (127, 0, 32))
        cursor = 32
        blocks = []
        patterns = {}
        while cursor < len(data):
            tag, size = struct.unpack_from("<4sI", data, cursor)
            payload = data[cursor + 8:cursor + 8 + size]
            self.assertEqual(len(payload), size)
            blocks.append(tag)
            if tag == b"PATR":
                channel, index, subsong, reserved = struct.unpack_from("<4H", payload)
                self.assertEqual(reserved, 0)
                key = (subsong, channel, index)
                self.assertNotIn(key, patterns)
                patterns[key] = [struct.unpack_from("<6h", payload, 8 + row * 12)
                                 for row in range(music.ROWS)]
            cursor += 8 + size
        self.assertEqual(cursor, len(data))
        self.assertEqual(blocks.count(b"INFO"), 1)
        self.assertEqual(blocks.count(b"SONG"), 1)
        self.assertEqual(blocks.count(b"INS2"), 3)
        self.assertEqual(blocks.count(b"SMP2"), 5)
        self.assertEqual(len(patterns), 136)
        self.assertEqual(patterns[0, 0, 8][-1][4:], (11, 1))
        self.assertEqual(patterns[1, 0, 7][-1][4:], (11, 0))
        for rows in patterns.values():
            active = False
            for note, octave, ins, volume, fx, argument in rows:
                if 1 <= note <= 12:
                    self.assertFalse(active, "A held note was replaced without a release")
                    active = True
                    self.assertTrue(0 <= ins < 3)
                    self.assertTrue(0 <= volume <= 255)
                elif note == 101:
                    self.assertTrue(active)
                    active = False
            self.assertFalse(active, "An instrument remains keyed on at the loop")

    def test_all_tracker_channels_visible(self):
        metadata = music.channel_metadata()
        self.assertEqual(metadata[:8], bytes([1] * 8))
        self.assertEqual(metadata[8:16], bytes([1] * 8))

    def test_generation_does_not_overwrite_master_by_default(self):
        with tempfile.TemporaryDirectory() as temporary:
            target = Path(temporary) / "master.fur"
            target.write_bytes(b"author edits")
            result = subprocess.run([sys.executable, str(Path(music.__file__)), str(target)],
                                    stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(target.read_bytes(), b"author edits")

    def test_tempo_and_cycle_are_exact_at_export_sample_rate(self):
        self.assertEqual(music.ROWS * music.SPEED * 44100 % music.TICK_HZ, 0)
        self.assertAlmostEqual(music.ROWS * music.SPEED * music.LOOP_PATTERNS / music.TICK_HZ, 76.8)

    def test_sample_headers_preserve_pcm_and_correct_octaves(self):
        roots = (44100, 22050, 11025, 22050, round(22050 * 2 ** (1 / 12)))
        for sample, expected_rate in zip(music.samples(), roots):
            self.assertEqual(sample[:4], b"SMP2")
            end_name = sample.index(0, 8) + 1
            frames, compat, center = struct.unpack_from("<III", sample, end_name)
            self.assertEqual(compat, 22050)
            self.assertEqual(center, expected_rate)
            self.assertEqual(sample[end_name + 12], 16)
            self.assertEqual(len(sample) - end_name - 40, frames * 2)

    def test_theme_returns_without_an_automatic_echo_channel(self):
        score = music.score()
        self.assertEqual([row[:2] for row in score[1][0]], [row[:2] for row in score[7][0]])
        self.assertFalse(any(row[0] for row in score[0][0]))
        self.assertEqual(sum(1 for p in score for row in p[7] if 1 <= row[0] <= 12), 7)
        self.assertGreater(sum(1 for p in score for row in p[0] if 1 <= row[0] <= 12), 70)

    def test_user_approved_lead_piano_and_samples_are_unchanged(self):
        events = b"".join(struct.pack("<6h", *row) for p in music.score() for row in p[0])
        self.assertEqual(hashlib.sha256(events).hexdigest(),
                         "55b96fa921856fc93f1c9e683160b6ea00d90cff85964c93e4e8fb6479cf93f5")
        hashes = (
            "1cbe945a42af499060936a2bab504f2fefe6515db5f133faddc19ddfaf2dbd89",
            "01b1feeb5a2229708d0470ba6989fffe7e9575826d2c072a12b3d03fa1942884",
            "c12733f29203893712bebbf021f5cd3d8b5f372c112a1d540d177052fd8bd16f")
        for name, expected in zip(music.SAMPLE_NAMES[:3], hashes):
            self.assertEqual(hashlib.sha256((music.SAMPLE_DIR / (name + ".wav")).read_bytes()).hexdigest(), expected)

    def test_new_auxiliary_instruments_are_sparse_and_pitched_to_the_harmony(self):
        self.assertEqual(music.CHANNEL_NAMES[5:], ("Arpa", "Riserva", "Marimba"))
        score = music.score()
        self.assertFalse(any(row[0] for p in score for row in p[6]))
        for p in score:
            for row, event in enumerate(p[7]):
                if 1 <= event[0] <= 12:
                    bass = p[1][row // 12 * 12]
                    self.assertEqual(event[0], bass[0])
                    self.assertEqual(event[1], bass[1] + 1)


if __name__ == "__main__":
    unittest.main()
