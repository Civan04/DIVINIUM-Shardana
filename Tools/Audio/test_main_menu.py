import hashlib
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path
import unittest
import wave

import build_main_menu as menu
import build_prologue as prologue
import build_sound_studies as studies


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


class MainMenuRevisionTests(unittest.TestCase):
    def test_four_sections_share_the_previous_motif_instead_of_three_unrelated_themes(self):
        music = menu.proposal_score()
        self.assertEqual(len(menu.PROPOSAL_BARS), 54)
        for bar in menu.PROPOSAL_BARS:
            self.assertEqual(sum(span for _, span in bar), 12)
            self.assertTrue(all(span >= 4 for _, span in bar))
        pitches = lambda pattern: [row[0] % 12 for row in pattern if 1 <= row[0] <= 12]
        motif = pitches(menu.score()[1][0])[:8]
        for index in (1, 3, 5, 7):
            self.assertEqual(pitches(music[index][0])[:8], motif)
        self.assertEqual(menu.PROPOSAL_SECTIONS[1::2], ('Vicinanza', 'Grandezza', 'Ambiguita', 'Legame'))
        self.assertEqual([music[index][0][0][2] for index in (1, 3, 5, 7)], [0, 2, 3, 0])

    def test_ensemble_reduces_piano_attacks_and_keeps_percussion_sparse(self):
        counts = lambda music, instrument: sum(1 for phrase in music for channel in phrase
            for row in channel if 1 <= row[0] <= 12 and row[2] == instrument)
        music = menu.proposal_score()[1:]
        self.assertLess(counts(music, 0), counts(menu.score()[1:], 0))
        for instrument in range(8):
            self.assertGreater(counts(music, instrument), 0)
        self.assertLess(counts(music, 7), 20)
        for phrase in menu.proposal_score():
            self.assertEqual(len(phrase), 8)
            for channel in phrase:
                self.assertEqual(len(channel), 72)
                for row in channel:
                    if 1 <= row[0] <= 12:
                        self.assertLessEqual(row[3], 250)
                    self.assertNotEqual(row[4], 0xFA)

    def test_all_eight_envelopes_release_once_and_piano_uses_original_sample_headers(self):
        patches, recordings = menu.proposal_bank()
        self.assertEqual(len(patches), 8)
        self.assertEqual(len(recordings), 12)
        self.assertEqual(recordings[-3:], prologue.samples()[:3])
        self.assertEqual(recordings[:9], studies.bank(tuning_cents=studies.APPROVED_TUNING_CENTS)[1])
        for instrument in patches:
            cursor, macro = 12, None
            while cursor < len(instrument):
                code, length = struct.unpack_from('<2sH', instrument, cursor)
                if code == b'MA': macro = instrument[cursor + 4:cursor + 4 + length]
                cursor += 4 + length
            self.assertIsNotNone(macro)
            self.assertEqual(macro[4], 255)
            self.assertEqual(macro[-2], 0)

    def test_releases_and_recorded_sustains_fit_including_the_actual_loop_return(self):
        entries = json.loads((studies.SAMPLES / 'Sources.json').read_text())['samples']
        piano = json.loads((prologue.SAMPLE_DIR / 'Sources.json').read_text())['samples']
        music = menu.proposal_score()
        allowed = {0, 2, 4, 5, 7, 9, 11}
        for channel in range(8):
            held = None
            last_release = None
            for index, phrase in enumerate(music + music[1:2]):
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(phrase[channel]):
                    position = index * 72 + row
                    if 1 <= key <= 12:
                        self.assertIsNone(held)
                        if last_release is not None:
                            self.assertGreaterEqual((position - last_release) * menu.SPEED, 9)
                        midi = octave * 12 + key
                        if instrument != 7:
                            self.assertIn(midi % 12, allowed | ({3, 10} if index in (5, 6) else set()))
                        if instrument == 0:
                            entry = piano[0 if midi < 42 else 1 if midi < 54 else 2]
                            cents = 0
                        else:
                            source = {1: 8, 2: 4, 3: 3, 4: 0 if midi < 48 else 1, 5: 5, 6: 2, 7: 6}[instrument]
                            entry = entries[source]
                            cents = studies.APPROVED_TUNING_CENTS.get(Path(entry['file']).name, 0)
                        ratio = 2 ** ((midi - prologue.number(entry['root_note'])) / 12 + cents / 1200)
                        held = position, entry['duration_seconds'] / ratio
                    elif key == 101:
                        self.assertIsNotNone(held)
                        start, playable = held
                        self.assertLess((position - start) * menu.SPEED / 60 + 9 / 60, playable)
                        held = None
                        last_release = position
            self.assertIsNone(held)

    def test_native_revision_dimensions_and_timing_cover_both_source_manifests(self):
        data = menu.proposal_data()
        self.assertEqual(data[:16], b'-Furnace module-')
        self.assertEqual(struct.unpack_from('<H', data, 48)[0], 72)
        self.assertEqual(data.count(b'INS2'), 8)
        self.assertEqual(data.count(b'SMP2'), 12)
        output = menu.ROOT / 'Audio/MainMenu/MainMenu.fur'
        spec = menu.proposal_spec(data, output)
        self.assertEqual(spec['time_signature'], '6/8')
        self.assertEqual(72 * menu.SPEED * 8 / 60, 96)
        for entry in [{'path': spec['sample_manifest'], 'sha256': spec['sample_manifest_sha256']},
                      *spec['additional_sample_manifests']]:
            path = output.parent / entry['path']
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), entry['sha256'])
        self.assertEqual([entry['start_seconds'] for entry in spec['sections']], [12, 36, 60, 84])

    def test_proposal_cli_cannot_replace_approved_or_manually_edited_master(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / 'MainMenu.fur'
            path.write_bytes(b'manual edit')
            for args in ([], ['--replace-generated'], ['--proposal'], ['--proposal', '--replace-generated']):
                result = subprocess.run([sys.executable, '-B', menu.__file__, str(path), *args], capture_output=True)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(path.read_bytes(), b'manual edit')
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            (path.parent / 'MainMenu_Track.json').write_text(json.dumps({'module_sha256': digest, 'status': 'approved'}))
            result = subprocess.run([sys.executable, '-B', menu.__file__, str(path), '--proposal', '--replace-generated'], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(path.read_bytes(), b'manual edit')

    def test_renderer_rejects_changed_secondary_provenance_before_writing_exports(self):
        with tempfile.TemporaryDirectory() as temporary:
            temp = Path(temporary)
            module = menu.ROOT / 'Audio/MainMenu/MainMenu.fur'
            spec = menu.proposal_spec(module.read_bytes(), temp / 'MainMenu.fur')
            spec['additional_sample_manifests'][0]['sha256'] = '0' * 64
            (temp / 'Spec.json').write_text(json.dumps(spec))
            result = subprocess.run([sys.executable, '-B', str(menu.ROOT / 'Tools/Audio/render_prologue.py'), str(module),
                '--furnace', '/not/a/furnace', '--cache', str(temp / 'Cache'), '--stem', 'MainMenu',
                '--spec', str(temp / 'Spec.json'), '--export-dir', str(temp / 'Export')], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(b'additional sample provenance changed', result.stderr)
            self.assertFalse((temp / 'Export').exists())

    def test_approved_revision_and_runtime_match_the_single_current_master(self):
        folder = menu.ROOT / 'Audio/MainMenu'
        module = folder / 'MainMenu.fur'
        self.assertEqual(module.read_bytes(), menu.proposal_data())
        spec = menu.proposal_spec(module.read_bytes(), module)
        spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(json.loads((folder / 'MainMenu_Track.json').read_text()), spec)
        report = json.loads((folder / 'MainMenu_Verification.json').read_text())
        self.assertEqual(report['module_sha256'], hashlib.sha256(module.read_bytes()).hexdigest())
        self.assertEqual(report['status'], 'user_approved_full_menu_track_integrated')
        audition = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(audition.read_bytes()).hexdigest(), report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        self.assertLess(report['metering']['section_rms_spread_db'], 8)
        levels = report['metering']['loop_phrase_rms_dbfs']
        self.assertGreaterEqual(sum(levels[2:4]) / 2, sum(levels[:2]) / 2 - 3)
        with wave.open(str(audition)) as audio:
            self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
            self.assertEqual(audio.getnframes() / 44100, 120)
        self.assertEqual(list(folder.glob('*.wav')), [audition])
        self.assertFalse((folder / 'Proposal').exists())
        approved = json.loads((menu.ROOT / 'Audio/MainMenu/MainMenu_Verification.json').read_text())
        for path, expected in ((menu.ROOT / 'Audio/MainMenu/MainMenu.fur', approved['module_sha256']),
                               (menu.ROOT / approved['runtime_loop'], approved['MainMenu_Loop.wav_sha256'])):
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), expected)
