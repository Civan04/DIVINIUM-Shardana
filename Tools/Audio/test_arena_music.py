import hashlib
import json
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest
import wave

import build_arena_music as arena
import build_cells as cells
import build_main_menu as menu
import build_prologue as prologue
import build_sound_studies as studies


class ArenaMusicTests(unittest.TestCase):
    def test_three_distinct_melodies_and_tempos_not_recycled_from_approved_cues(self):
        signatures = set()
        for cue in arena.SPEEDS:
            music = arena.score(cue)
            melody = repr([phrase[0] for phrase in music])
            signatures.add(hashlib.sha256(melody.encode()).hexdigest())
            for prior in (prologue.score(), menu.score(), cells.score()):
                self.assertNotEqual([phrase[0] for phrase in music], [phrase[0] for phrase in prior])
        self.assertEqual(len(signatures), 3)
        self.assertEqual(len(set(arena.SPEEDS.values())), 3)

    def test_scores_have_balanced_notes_releases_valid_modes_and_approved_instruments(self):
        for cue in arena.SPEEDS:
            music = arena.score(cue)
            self.assertEqual(len(music), 9)
            for phrase in music:
                self.assertEqual(len(phrase), 8)
                for channel in phrase:
                    self.assertEqual(len(channel), 64)
                    held = False
                    for key, octave, instrument, volume, fx, arg in channel:
                        if 1 <= key <= 12:
                            self.assertFalse(held, cue)
                            allowed = ((0, 1, 2, 7) if cue == "Arena" else
                                       (0, 1, 2, 4, 5, 6, 7) if cue == "Ordeal" else
                                       (1, 2, 3, 4, 5, 6, 7))
                            self.assertIn(instrument, allowed)
                            self.assertTrue(0 < volume <= 190)
                            pitch_class = (key % 12)
                            valid = {prologue.number(name + '4') % 12 for name in arena.MODES[cue]}
                            self.assertIn(pitch_class, valid, (cue, key, octave))
                            held = True
                        elif key == 101:
                            self.assertTrue(held, cue)
                            held = False
                    self.assertFalse(held, cue)
                if cue == "Arena":
                    self.assertFalse(any(1 <= row[0] <= 12 for row in phrase[7]))

    def test_native_format_matches_each_cue_bank_and_timing(self):
        for cue, speed in arena.SPEEDS.items():
            data = arena.module_data(cue)
            self.assertEqual(data[:16], b'-Furnace module-')
            self.assertEqual(data[40:44], bytes([0, speed, speed, 1]))
            self.assertEqual(struct.unpack_from('<f', data, 44)[0], 60)
            self.assertEqual(data.count(b'SMP2'), 9)
            self.assertEqual(data.count(b'INS2'), 8)
            self.assertEqual(struct.unpack_from('<H', data, 48)[0], 64)

    def test_final_release_is_authored_in_tracker_and_stops_before_the_jump(self):
        for cue in arena.SPEEDS:
            music = arena.score(cue)
            for channel in music[-1]:
                self.assertFalse(any(1 <= row[0] <= 12 for row in channel[62:]))
                self.assertFalse(any(row[4] == 0xFA for row in channel))

    def test_authoring_never_overwrites_a_manual_master(self):
        with tempfile.TemporaryDirectory() as temporary:
            for cue in arena.SPEEDS:
                path = Path(temporary) / (cue + '.fur')
                path.write_bytes(b'manual Furnace edit')
                for flags in ([], ['--replace-generated']):
                    result = subprocess.run([sys.executable, '-B', arena.__file__, cue, str(path), *flags],
                                            capture_output=True)
                    self.assertNotEqual(result.returncode, 0)
                    self.assertEqual(path.read_bytes(), b'manual Furnace edit')

    def test_full_arena_develops_the_angelic_motif_with_a_distinct_string_section(self):
        music = arena.score("Arena")
        self.assertEqual(len(arena.ARENA_BARS), 36)
        for bar in arena.ARENA_BARS:
            self.assertEqual(sum(span for _, span in bar), 16)
        motif = lambda rows: [(i, r[0], r[1]) for i, r in enumerate(rows) if 1 <= r[0] <= 12]
        self.assertEqual(motif(music[1][0][:16]), motif(studies.score("Atlantis")[1][0]))
        for i, phrase in enumerate(music):
            instruments = {r[2] for r in phrase[0] if 1 <= r[0] <= 12}
            self.assertEqual(instruments, set() if i == 0 else {1} if i in (3, 4) else {0})
        self.assertNotEqual(arena.ARENA_BARS[4:12], arena.ARENA_BARS[20:28])
        spec = arena.track_spec("Arena", arena.module_data("Arena"))
        self.assertEqual(spec["time_signature"], "4/4")
        self.assertEqual(spec["sample_tuning_cents"], studies.APPROVED_TUNING_CENTS)

    def test_arena_gates_and_releases_fit_inside_the_actual_sustain_recordings(self):
        manifest = json.loads((studies.SAMPLES / 'Sources.json').read_text())['samples']
        for phrase in arena.score("Arena"):
            for channel in phrase:
                held = None
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(channel):
                    if 1 <= key <= 12 and instrument in (0, 1, 2):
                        midi = octave * 12 + key
                        sample_index = (0 if midi < 48 else 1) if instrument == 0 else 4 if instrument == 1 else 3
                        entry = manifest[sample_index]
                        cents = studies.APPROVED_TUNING_CENTS.get(Path(entry['file']).name, 0)
                        speed = 2 ** ((midi - prologue.number(entry['root_note'])) / 12 + cents / 1200)
                        held = row, entry['duration_seconds'] / speed
                    elif key == 101 and held is not None:
                        start, playable_seconds = held
                        gate_and_release = (row - start) * arena.SPEEDS['Arena'] / 60 + 9 / 60
                        self.assertLess(gate_and_release, playable_seconds)
                        held = None

    def test_approved_arena_master_and_single_reference_match_the_native_report(self):
        folder = Path(arena.__file__).resolve().parents[2] / 'Audio/Arena'
        master = (folder / 'Arena.fur').read_bytes()
        self.assertEqual(master, arena.module_data('Arena'))
        spec = json.loads((folder / 'Arena_Track.json').read_text())
        expected_spec = arena.track_spec('Arena', master)
        expected_spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(spec, expected_spec)
        report = json.loads((folder / 'Arena_Verification.json').read_text())
        self.assertEqual(hashlib.sha256(master).hexdigest(), report['module_sha256'])
        reference = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(reference.read_bytes()).hexdigest(),
                         report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(approval['date'], '2026-11-06')
        self.assertEqual(report['status'], 'user_approved_full_arena_track_integrated')
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        with wave.open(str(reference)) as audio:
            self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
            self.assertAlmostEqual(audio.getnframes() / 44100, 106 + 2 / 3)
        self.assertAlmostEqual(report['cycle_seconds'], 85 + 1 / 3)
        self.assertFalse(list(folder.glob('*_Preview.wav')))
        self.assertFalse((folder / 'Arena_Audition.wav').exists())

    def test_ordeal_theme_transforms_and_quotes_the_arena_without_a_piano(self):
        music = arena.score('Ordeal')
        self.assertEqual(len(arena.ORDEAL_BARS), 36)
        for bar in arena.ORDEAL_BARS:
            self.assertEqual(sum(span for _, span in bar), 16)
            self.assertTrue(all(span >= 4 for _, span in bar))
        motif = lambda rows: [(i, r[0], r[1]) for i, r in enumerate(rows) if 1 <= r[0] <= 12]
        self.assertEqual(motif(music[3][0][:16]), motif(arena.score('Arena')[1][0][:16]))
        self.assertEqual([r[0] for r in music[1][0][:16] if 1 <= r[0] <= 12], [11, 4, 7, 6])
        for i, phrase in enumerate(music):
            lead = {r[2] for r in phrase[0] if 1 <= r[0] <= 12}
            self.assertEqual(lead, {0} if i in (0, 3, 4) else {1})
        spec = arena.track_spec('Ordeal', arena.module_data('Ordeal'))
        self.assertEqual(spec['time_signature'], '4/4')
        self.assertEqual(spec['speed'], 8)
        self.assertEqual(spec['sample_tuning_cents'], studies.APPROVED_TUNING_CENTS)

    def test_ordeal_releases_finish_before_retrigger_and_sustains_fit_the_samples(self):
        music = arena.score('Ordeal')
        manifest = json.loads((studies.SAMPLES / 'Sources.json').read_text())['samples']
        for channel_index in range(8):
            last_release, held = None, None
            for phrase_index, phrase in enumerate(music):
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(phrase[channel_index]):
                    position = phrase_index * 64 + row
                    if 1 <= key <= 12:
                        if last_release is not None:
                            self.assertGreaterEqual((position - last_release) * 8, 9)
                        if instrument in (0, 1, 2):
                            midi = octave * 12 + key
                            index = (0 if midi < 48 else 1) if instrument == 0 else 4 if instrument == 1 else 3
                            entry = manifest[index]
                            cents = studies.APPROVED_TUNING_CENTS.get(Path(entry['file']).name, 0)
                            ratio = 2 ** ((midi - prologue.number(entry['root_note'])) / 12 + cents / 1200)
                            held = position, entry['duration_seconds'] / ratio
                    elif key == 101:
                        last_release = position
                        if held is not None:
                            start, duration = held
                            self.assertLess((position - start) * 8 / 60 + 9 / 60, duration)
                            held = None

    def test_approved_ordeal_master_and_single_reference_match_the_native_report(self):
        folder = Path(arena.__file__).resolve().parents[2] / 'Audio/Ordeal'
        master = (folder / 'Ordeal.fur').read_bytes()
        self.assertEqual(master, arena.module_data('Ordeal'))
        expected_spec = arena.track_spec('Ordeal', master)
        expected_spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(json.loads((folder / 'Ordeal_Track.json').read_text()), expected_spec)
        report = json.loads((folder / 'Ordeal_Verification.json').read_text())
        self.assertEqual(hashlib.sha256(master).hexdigest(), report['module_sha256'])
        reference = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(reference.read_bytes()).hexdigest(),
                         report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(approval['date'], report['approval_date'])
        self.assertEqual(report['status'], 'user_approved_full_ordeal_track_integrated')
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        with wave.open(str(reference)) as audio:
            self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
            self.assertAlmostEqual(audio.getnframes() / 44100, 85 + 1 / 3)
        self.assertAlmostEqual(report['cycle_seconds'], 68 + 4 / 15)
        self.assertFalse(list(folder.glob('*_Preview.wav')))
        self.assertFalse((folder / 'Ordeal_Audition.wav').exists())

    def test_common_battle_has_a_hook_and_more_active_rhythm_without_piano_or_organ(self):
        music = arena.score('Battle')
        self.assertEqual(len(arena.BATTLE_BARS), 36)
        for bar in arena.BATTLE_BARS:
            self.assertEqual(sum(span for _, span in bar), 16)
            self.assertTrue(all(span >= 4 for _, span in bar))
        self.assertEqual(arena.BATTLE_BARS[4], arena.BATTLE_BARS[20])
        self.assertNotEqual(arena.BATTLE_BARS[4:12], arena.BATTLE_BARS[20:28])
        for i, phrase in enumerate(music):
            lead = {r[2] for r in phrase[0] if 1 <= r[0] <= 12}
            self.assertEqual(lead, {1} if i in (3, 4, 7) else {3})
            self.assertFalse(any(r[2] == 0 for channel in phrase for r in channel if 1 <= r[0] <= 12))
            self.assertEqual(sum(1 <= r[0] <= 12 for r in phrase[2]), 14)
            pitches = {(r[0], r[1]) for r in phrase[2] if 1 <= r[0] <= 12}
            self.assertGreaterEqual(len(pitches), 3)
        count = lambda score: sum(1 <= r[0] <= 12 for p in score for ch in (6, 7) for r in p[ch])
        ordeal_drums = sum(1 <= r[0] <= 12 for p in arena.score('Ordeal') for ch in (5, 6) for r in p[ch])
        self.assertGreater(count(music), ordeal_drums)
        self.assertLess(arena.SPEEDS['Battle'], arena.SPEEDS['Ordeal'])
        spec = arena.track_spec('Battle', arena.module_data('Battle'))
        self.assertEqual(spec['time_signature'], '4/4')
        self.assertEqual(spec['sample_tuning_cents'], studies.APPROVED_TUNING_CENTS)

    def test_common_battle_releases_finish_before_retrigger_and_samples_do_not_run_out(self):
        music = arena.score('Battle')
        entries = json.loads((studies.SAMPLES / 'Sources.json').read_text())['samples']
        for channel in range(8):
            last_release, held = None, None
            # Include the return to the first loop phrase, not just pattern interiors.
            for phrase_index, phrase in enumerate(music + music[1:2]):
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(phrase[channel]):
                    position = phrase_index * 64 + row
                    if 1 <= key <= 12:
                        if last_release is not None:
                            self.assertGreaterEqual((position - last_release) * 7, 9)
                        index = {1: 4, 2: 3, 3: 2, 4: 5, 5: 6, 6: 7, 7: 8}[instrument]
                        entry = entries[index]
                        midi = octave * 12 + key
                        cents = studies.APPROVED_TUNING_CENTS.get(Path(entry['file']).name, 0)
                        ratio = 2 ** ((midi - prologue.number(entry['root_note'])) / 12 + cents / 1200)
                        held = position, entry['duration_seconds'] / ratio
                    elif key == 101:
                        last_release = position
                        self.assertIsNotNone(held)
                        start, duration = held
                        self.assertLess((position - start) * 7 / 60 + 9 / 60, duration)
                        held = None
            self.assertIsNone(held)

    def test_approved_common_battle_master_and_single_reference_match_the_native_report(self):
        folder = Path(arena.__file__).resolve().parents[2] / 'Audio/Battle'
        master = (folder / 'Battle.fur').read_bytes()
        self.assertEqual(master, arena.module_data('Battle'))
        spec = arena.track_spec('Battle', master)
        spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(json.loads((folder / 'Battle_Track.json').read_text()), spec)
        report = json.loads((folder / 'Battle_Verification.json').read_text())
        self.assertEqual(hashlib.sha256(master).hexdigest(), report['module_sha256'])
        audition = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(audition.read_bytes()).hexdigest(),
                         report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(report['status'], 'user_approved_full_common_battle_track_integrated')
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        self.assertLess(report['metering']['section_rms_spread_db'], 8)
        with wave.open(str(audition)) as audio:
            self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
            self.assertAlmostEqual(audio.getnframes() / 44100, 74 + 2 / 3)
        self.assertAlmostEqual(report['cycle_seconds'], 59 + 11 / 15)
        self.assertFalse(list(folder.glob('*_Preview.wav')))
        self.assertFalse((folder / 'Battle_Audition.wav').exists())

    def test_runtime_exports_match_the_approved_masters_and_verified_manifest(self):
        root = Path(arena.__file__).resolve().parents[2]
        integration = json.loads((root / 'Audio/MusicIntegration.json').read_text())
        self.assertEqual(integration['status'], 'approved_tracks_integrated_runtime_verified')
        self.assertEqual(set(integration['tracks']), {'Arena', 'Ordeal', 'Battle'})
        for cue, entry in integration['tracks'].items():
            folder = root / 'Audio' / cue
            approval = json.loads((folder / 'Approval.json').read_text())
            self.assertEqual(entry['module_sha256'], approval['master_sha256'])
            self.assertEqual(entry['reference_sha256'], approval['reference_sha256'])
            self.assertEqual(len(list(folder.glob('*.wav'))), 1)
            self.assertEqual(len(entry['runtime_exports']), 2)
            for clip in entry['runtime_exports']:
                path = root / clip['path']
                self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), clip['sha256'])
                self.assertTrue(Path(str(path) + '.meta').is_file())
                with wave.open(str(path)) as audio:
                    self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
                    duration = entry['opening_seconds'] if path.stem.endswith('_Intro') else entry['loop_seconds']
                    self.assertAlmostEqual(audio.getnframes() / 44100, duration)


if __name__ == '__main__':
    unittest.main()
