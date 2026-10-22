import struct
import subprocess
import sys
import tempfile
from pathlib import Path
import unittest
import build_cells as cells
import build_prologue as prologue
import build_main_menu as menu


class CellsMusicTests(unittest.TestCase):
    def test_distinct_sparse_score_with_approved_instruments(self):
        music=cells.score()
        self.assertEqual(len(music),9)
        self.assertNotEqual([p[0] for p in music],[p[0] for p in menu.score()])
        self.assertNotEqual([p[0] for p in music],[p[0] for p in prologue.score()])
        for phrase in music:
            self.assertEqual(len(phrase),8)
            for channel in phrase:
                self.assertEqual(len(channel),48)
                active=False
                for key,octave,instrument,volume,fx,arg in channel:
                    if 1<=key<=12:
                        self.assertFalse(active)
                        self.assertIn(instrument,(0,1))
                        self.assertLessEqual(volume,140)
                        active=True
                    if key==101:
                        self.assertTrue(active)
                        active=False
                self.assertFalse(active)
        self.assertFalse(any(1<=row[0]<=12 for p in music for c in p[6:] for row in c))

    def test_native_format_tempo_and_shared_samples(self):
        data=prologue.build_module(music=cells.score(),speed=cells.SPEED,title="Cells test")
        self.assertEqual(data[:16],b"-Furnace module-")
        self.assertEqual(data[40:44],bytes([0,14,14,1]))
        self.assertEqual(struct.unpack_from("<f",data,44)[0],60)
        self.assertEqual(data.count(b"SMP2"),5)
        self.assertEqual(data.count(b"INS2"),3)

    def test_manual_master_is_preserved(self):
        with tempfile.TemporaryDirectory() as folder:
            path=Path(folder)/"Cells.fur"
            path.write_bytes(b"manual edit")
            result=subprocess.run([sys.executable,cells.__file__,str(path)],capture_output=True)
            self.assertNotEqual(result.returncode,0)
            self.assertEqual(path.read_bytes(),b"manual edit")
