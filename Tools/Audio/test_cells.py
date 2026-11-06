import hashlib
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path
import unittest
import wave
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


class CellsRevisionTests(unittest.TestCase):
    def test_lead_harp_samples_and_reading_independent_timing_are_preserved(self):
        old, new = cells.score(), cells.proposal_score()
        for channel in (0, 5):
            self.assertEqual([p[channel] for p in new], [p[channel] for p in old])
        self.assertEqual(sum(1 <= row[0] <= 12 for p in new[1:] for row in p[0]), 30)
        self.assertEqual(sum(1 <= row[0] <= 12 for p in new[1:] for row in p[5]), 3)
        self.assertEqual(cells.ROWS * cells.SPEED * 8 / 60, 89.6)
        output = prologue.ROOT / 'Audio/Cells/Cells.fur'
        spec = cells.proposal_spec(cells.proposal_data(), output)
        self.assertIn('runtime uses the loop', spec['presentation_policy'])
        self.assertNotIn('sections', spec)

    def test_accompaniment_has_fewer_attacks_and_more_real_rests(self):
        old, new = cells.score(), cells.proposal_score()
        count = lambda music: sum(1 <= row[0] <= 12 for p in music[1:] for c in p[1:5] for row in c)
        self.assertEqual(count(old), 80)
        self.assertEqual(count(new), 33)
        root_patterns = {tuple(i for i, row in enumerate(p[1]) if 1 <= row[0] <= 12) for p in new[1:]}
        self.assertGreater(len(root_patterns), 4)

        def rest_ticks(music):
            active = set()
            for index, phrase in enumerate(music[1:]):
                for channel in phrase:
                    start = None
                    for row, event in enumerate(channel):
                        position = (index * 48 + row) * 14
                        if 1 <= event[0] <= 12: start = position
                        elif event[0] == 101:
                            active.update(range(start, position + 10))
                            start = None
            return 48 * 14 * 8 - len(active)

        self.assertGreater(rest_ticks(new), rest_ticks(old))
        for p in new:
            for channel in (4, 6, 7):
                self.assertFalse(any(1 <= row[0] <= 12 for row in p[channel]))

    def test_bank_only_contains_original_piano_and_harp_with_single_release(self):
        data = cells.proposal_data()
        self.assertEqual(data.count(b'INS2'), 2)
        self.assertEqual(data.count(b'SMP2'), 4)
        for instrument in prologue.instruments()[:2]:
            self.assertIn(instrument, data)
            cursor, macro = 12, None
            while cursor < len(instrument):
                tag, length = struct.unpack_from('<2sH', instrument, cursor)
                if tag == b'MA': macro = instrument[cursor + 4:cursor + 4 + length]
                cursor += 4 + length
            self.assertIsNotNone(macro)
            self.assertEqual(macro[4], 255)
            self.assertEqual(macro[-2], 0)
        for sample in prologue.samples()[:4]: self.assertIn(sample, data)

    def test_note_gates_samples_and_releases_fit_at_the_loop_return(self):
        entries = json.loads((prologue.SAMPLE_DIR / 'Sources.json').read_text())['samples']
        music = cells.proposal_score()
        for channel in range(8):
            held = previous_release = None
            for index, phrase in enumerate(music + music[1:2]):
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(phrase[channel]):
                    position = (index * 48 + row) * 14
                    if 1 <= key <= 12:
                        self.assertIsNone(held)
                        self.assertIn(instrument, (0, 1))
                        self.assertLessEqual(volume, 140)
                        if previous_release is not None:
                            self.assertGreaterEqual(position - previous_release, 10)
                        midi = octave * 12 + key
                        entry = entries[3 if instrument == 1 else 0 if midi < 42 else 1 if midi < 54 else 2]
                        ratio = 2 ** ((midi - prologue.number(entry['root_note'])) / 12)
                        held = position, entry['duration_seconds'] / ratio
                        harmony = cells.CHORDS[cells.PROGRESSION[index if index < 9 else 1][row // 12]]
                        if channel in (1, 2, 3):
                            self.assertEqual((key, octave), prologue.pitch(harmony[channel - 1]))
                    elif key == 101:
                        self.assertIsNotNone(held)
                        self.assertLess((position - held[0] + 10) / 60, held[1])
                        held, previous_release = None, position
                    self.assertNotEqual(fx, 0xFA)
            self.assertIsNone(held)

    def test_native_format_patterns_and_source_manifest_match(self):
        data = cells.proposal_data()
        self.assertEqual(data[:16], b'-Furnace module-')
        self.assertEqual(data[40:44], bytes([0,14,14,1]))
        output = prologue.ROOT / 'Audio/Cells/Cells.fur'
        spec = cells.proposal_spec(data, output)
        self.assertEqual(hashlib.sha256((output.parent / spec['sample_manifest']).read_bytes()).hexdigest(), spec['sample_manifest_sha256'])
        cursor, patterns = 32, {}
        while cursor < len(data):
            tag, size = struct.unpack_from('<4sI', data, cursor)
            if tag == b'PATR':
                channel, index, subsong, _ = struct.unpack_from('<4H', data, cursor + 8)
                rows = [list(struct.unpack_from('<6h', data, cursor + 16 + row * 12)) for row in range(48)]
                expected = [row[:] for row in cells.proposal_score()[index + (1 if subsong else 0)][channel]]
                if index == (7 if subsong else 8) and channel == 0:
                    expected[-1][4:] = [11, 0 if subsong else 1]
                self.assertEqual(rows, expected)
                patterns[subsong, channel, index] = rows
            cursor += 8 + size
        self.assertEqual(cursor, len(data))
        self.assertEqual(len(patterns), 136)

    def test_cli_never_replaces_approved_or_manual_masters(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / 'Cells.fur'
            path.write_bytes(b'manual author edits')
            for flags in ([], ['--replace-generated'], ['--proposal'], ['--proposal', '--replace-generated']):
                result = subprocess.run([sys.executable, '-B', cells.__file__, str(path), *flags], capture_output=True)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(path.read_bytes(), b'manual author edits')
            (path.parent / 'Cells_Track.json').write_text(json.dumps({
                'module_sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'status': 'approved'}))
            result = subprocess.run([sys.executable, '-B', cells.__file__, str(path), '--proposal', '--replace-generated'], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(path.read_bytes(), b'manual author edits')
        master = prologue.ROOT / 'Audio/Cells/Cells.fur'
        original = master.read_bytes()
        for flags in (['--replace-generated'], ['--proposal', '--replace-generated']):
            result = subprocess.run([sys.executable, '-B', cells.__file__, str(master), *flags], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(master.read_bytes(), original)

    def test_legacy_score_only_differs_in_three_corrected_envelope_loop_bytes(self):
        corrected = prologue.build_module(music=cells.score(), speed=cells.SPEED,
            title='Pietra e respiro - Celle',
            description='Tema originale delle Celle: piano essenziale, arpa rara, silenzi. '
                        "Campioni CC0 VCSL condivisi con prologo e menu. Candidato da approvare all'ascolto.")
        original = bytearray(corrected)
        positions, cursor = [], 32
        while cursor < len(corrected):
            tag, size = struct.unpack_from('<4sI', corrected, cursor)
            if tag == b'INS2':
                field = cursor + 12
                while field < cursor + 8 + size:
                    code, length = struct.unpack_from('<2sH', corrected, field)
                    if code == b'MA':
                        positions.append(field + 8)
                        original[field + 8] = 1
                    field += 4 + length
            cursor += 8 + size
        changes = [i for i, (a, b) in enumerate(zip(original, corrected)) if a != b]
        self.assertEqual(changes, positions)
        self.assertEqual(len(changes), 3)
        for i in changes: self.assertEqual((original[i], corrected[i]), (1, 255))
        self.assertEqual(hashlib.sha256(original).hexdigest(), '1b63d8f4df65530cd92c15edbc6a348dfe03b8672e89468ff2aea7625a942a27')

    def test_approved_revision_and_runtime_match_the_single_current_master(self):
        folder = prologue.ROOT / 'Audio/Cells'
        master = folder / 'Cells.fur'
        self.assertEqual(master.read_bytes(), cells.proposal_data())
        spec = cells.proposal_spec(master.read_bytes(), master)
        spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(json.loads((folder / 'Cells_Track.json').read_text()), spec)
        report = json.loads((folder / 'Cells_Verification.json').read_text())
        self.assertEqual(report['status'], 'user_approved_full_cells_track_integrated')
        self.assertEqual(report['module_sha256'], hashlib.sha256(master.read_bytes()).hexdigest())
        audio = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(audio.read_bytes()).hexdigest(), report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertLess(report['metering']['phrase_rms_spread_db'], 8)
        self.assertEqual(list(folder.glob('*.wav')), [audio])
        with wave.open(str(audio)) as source:
            self.assertEqual(source.getparams()[:3], (2, 2, 44100))
            self.assertEqual(source.getnframes() / 44100, 112)
        self.assertFalse((folder / 'Proposal').exists())
        runtime = prologue.ROOT / report['runtime_loop']
        self.assertEqual(hashlib.sha256(runtime.read_bytes()).hexdigest(), report['Cells_Loop.wav_sha256'])
        self.assertEqual(approval['runtime_loop'], report['runtime_loop'])
        self.assertEqual(approval['runtime_loop_sha256'], report['Cells_Loop.wav_sha256'])
        self.assertNotIn('runtime_opening', approval)
