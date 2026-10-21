import struct
import subprocess
import sys
import tempfile
from pathlib import Path
import unittest

import build_main_menu as menu
import build_prologue as prologue


class MainMenuTests(unittest.TestCase):
    def test_distinct_melody_with_the_approved_instrument_set(self):
        music = menu.score()
        self.assertNotEqual([phrase[0] for phrase in music], [phrase[0] for phrase in prologue.score()])
        self.assertEqual(len(music), 9)
        for phrase in music:
            self.assertEqual(len(phrase), 8)
            for channel in phrase:
                self.assertEqual(len(channel), 48)
                active = False
                for key, octave, instrument, volume, fx, arg in channel:
                    if 1 <= key <= 12:
                        self.assertFalse(active)
                        self.assertIn(instrument, (0, 1, 2))
                        self.assertLessEqual(volume, 180)
                        active = True
                    if key == 101:
                        self.assertTrue(active)
                        active = False
                self.assertFalse(active)
        self.assertFalse(any(1 <= row[0] <= 12 for phrase in music for row in phrase[6]))
        self.assertEqual(sum(1 <= row[0] <= 12 for phrase in music for row in phrase[7]), 3)

    def test_native_module_has_the_menu_tempo_and_samples(self):
        data = prologue.build_module(music=menu.score(), speed=menu.SPEED, title="Menu test")
        self.assertEqual(data[:16], b"-Furnace module-")
        self.assertEqual(data[40:44], bytes([0, 10, 10, 1]))
        self.assertEqual(struct.unpack_from("<f", data, 44)[0], 60)
        self.assertEqual(prologue.ROWS * menu.SPEED * 8 / prologue.TICK_HZ, 64)
        self.assertEqual(data.count(b"SMP2"), 5)
        self.assertEqual(data.count(b"INS2"), 3)

    def test_manual_master_is_not_overwritten(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "MainMenu.fur"
            path.write_bytes(b"manual edits")
            result = subprocess.run([sys.executable, str(Path(menu.__file__)), str(path)], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(path.read_bytes(), b"manual edits")
