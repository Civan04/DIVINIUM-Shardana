from pathlib import Path
import hashlib
import json
import struct
import subprocess
import sys
import tempfile
import unittest
import wave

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


class PrologueRevisionTests(unittest.TestCase):
    def test_revision_preserves_every_original_lead_event_and_reading_independent_timing(self):
        old, new = music.score(), music.proposal_score()
        self.assertEqual([phrase[0] for phrase in new], [phrase[0] for phrase in old])
        self.assertEqual(len(new), 9)
        self.assertEqual(music.ROWS * music.SPEED * 8 / 60, 76.8)
        path = music.ROOT / 'Audio/Prologue/Prologue.fur'
        spec = music.proposal_spec(music.proposal_data(), path)
        self.assertIn('One continuous cue for all twelve slides', spec['presentation_policy'])
        self.assertNotIn('sections', spec)

    def test_piano_only_carries_the_melody_and_strings_leave_breathing_space(self):
        score = music.proposal_score()
        count = lambda source, instrument: sum(1 for phrase in source for channel in phrase for row in channel
            if 1 <= row[0] <= 12 and row[2] == instrument)
        self.assertLess(count(score, 0), count(music.score(), 0) / 2)
        self.assertGreater(count(score, 1), 60)
        for phrase in score:
            for channel in phrase[1:]:
                self.assertFalse(any(1 <= row[0] <= 12 and row[2] == 0 for row in channel))
            for channel in (6, 7):
                self.assertFalse(any(1 <= row[0] <= 12 for row in phrase[channel]))
            self.assertEqual(sum(1 <= row[0] <= 12 for row in phrase[1]), 2)
            self.assertEqual(sum(1 <= row[0] <= 12 for row in phrase[4]), 1 if phrase is score[0] else 2)
        for instrument in (0, 1, 2, 3): self.assertGreater(count(score, instrument), 0)

    def test_bank_keeps_piano_pcm_and_single_release_without_organ_or_percussion(self):
        import build_sound_studies as studies
        patches, recordings = music.proposal_bank()
        self.assertEqual(len(patches), 4)
        self.assertEqual(len(recordings), 6)
        self.assertEqual(recordings[:3], music.samples()[:3])
        source = studies.bank(tuning_cents=studies.APPROVED_TUNING_CENTS)[1]
        self.assertEqual(recordings[3:], [source[8], source[3], source[4]])
        for instrument in patches:
            cursor, macro = 12, None
            while cursor < len(instrument):
                tag, length = struct.unpack_from('<2sH', instrument, cursor)
                if tag == b'MA': macro = instrument[cursor + 4:cursor + 4 + length]
                cursor += 4 + length
            self.assertIsNotNone(macro)
            self.assertEqual(macro[4], 255)
            self.assertEqual(macro[-2], 0)

    def test_releases_and_recorded_samples_fit_even_at_the_loop_return(self):
        import build_sound_studies as studies
        piano = json.loads((music.SAMPLE_DIR / 'Sources.json').read_text())['samples']
        strings = json.loads((studies.SAMPLES / 'Sources.json').read_text())['samples']
        score = music.proposal_score()
        for channel in range(8):
            held = None
            previous_release = None
            previous_release_ticks = 0
            for index, phrase in enumerate(score + score[1:2]):
                for row, (key, octave, instrument, volume, fx, arg) in enumerate(phrase[channel]):
                    position = index * 48 + row
                    if 1 <= key <= 12:
                        self.assertIsNone(held)
                        self.assertIn(key % 12, {0, 2, 4, 5, 7, 9, 10})
                        self.assertIn(instrument, (0, 1, 2, 3))
                        self.assertLessEqual(volume, 200)
                        if previous_release is not None:
                            self.assertGreaterEqual((position - previous_release) * 12, previous_release_ticks)
                        midi = octave * 12 + key
                        if instrument == 0:
                            entry, cents = piano[0 if midi < 42 else 1 if midi < 54 else 2], 0
                        else:
                            entry = strings[{1: 8, 2: 4, 3: 3}[instrument]]
                            cents = studies.APPROVED_TUNING_CENTS.get(Path(entry['file']).name, 0)
                        ratio = 2 ** ((midi - music.number(entry['root_note'])) / 12 + cents / 1200)
                        held = position, entry['duration_seconds'] / ratio, 10 if instrument == 0 else 9
                    elif key == 101:
                        self.assertIsNotNone(held)
                        start, duration, ticks = held
                        self.assertLess((position - start) * 12 / 60 + ticks / 60, duration)
                        previous_release, previous_release_ticks, held = position, ticks, None
                    self.assertNotEqual(fx, 0xFA)
            self.assertIsNone(held)

    def test_native_layout_and_both_source_manifests_match_the_revision(self):
        data = music.proposal_data()
        self.assertEqual(data[:16], b'-Furnace module-')
        self.assertEqual(data.count(b'INS2'), 4)
        self.assertEqual(data.count(b'SMP2'), 6)
        self.assertEqual(struct.unpack_from('<H', data, 48)[0], 48)
        output = music.ROOT / 'Audio/Prologue/Prologue.fur'
        spec = music.proposal_spec(data, output)
        for entry in [{'path': spec['sample_manifest'], 'sha256': spec['sample_manifest_sha256']},
                      *spec['additional_sample_manifests']]:
            self.assertEqual(hashlib.sha256((output.parent / entry['path']).read_bytes()).hexdigest(), entry['sha256'])

    def test_cli_protects_manual_and_approved_masters_with_both_replacement_modes(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / 'Prologue.fur'
            path.write_bytes(b'manual author edits')
            for flags in ([], ['--replace-generated'], ['--proposal'], ['--proposal', '--replace-generated']):
                result = subprocess.run([sys.executable, '-B', music.__file__, str(path), *flags], capture_output=True)
                self.assertNotEqual(result.returncode, 0)
                self.assertEqual(path.read_bytes(), b'manual author edits')
            (path.parent / 'Prologue_Track.json').write_text(json.dumps({
                'module_sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'status': 'approved'}))
            result = subprocess.run([sys.executable, '-B', music.__file__, str(path), '--proposal', '--replace-generated'], capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertEqual(path.read_bytes(), b'manual author edits')

    def test_approved_revision_and_runtime_match_the_single_current_master(self):
        folder = music.ROOT / 'Audio/Prologue'
        path = folder / 'Prologue.fur'
        self.assertEqual(path.read_bytes(), music.proposal_data())
        spec = music.proposal_spec(path.read_bytes(), path)
        spec['status'] = 'approved_full_track_integrated'
        self.assertEqual(json.loads((folder / 'Prologue_Track.json').read_text()), spec)
        report = json.loads((folder / 'Prologue_Verification.json').read_text())
        self.assertEqual(report['module_sha256'], hashlib.sha256(path.read_bytes()).hexdigest())
        self.assertEqual(report['status'], 'user_approved_full_prologue_track_integrated')
        audio = folder / report['retained_reference']['file']
        self.assertEqual(hashlib.sha256(audio.read_bytes()).hexdigest(), report['retained_reference']['sha256'])
        approval = json.loads((folder / 'Approval.json').read_text())
        self.assertEqual(approval['master_sha256'], report['module_sha256'])
        self.assertEqual(approval['reference_sha256'], report['retained_reference']['sha256'])
        self.assertEqual(report['checks']['loop']['clipped_samples'], 0)
        self.assertEqual(report['checks']['loop']['wrap_delta_full_scale'], [0, 0])
        self.assertEqual(report['runtime_opening_wrap_delta_full_scale'], [0, 0])
        self.assertLess(report['metering']['phrase_rms_spread_db'], 8)
        with wave.open(str(audio)) as source:
            self.assertEqual(source.getparams()[:3], (2, 2, 44100))
            self.assertEqual(source.getnframes() / 44100, 96)
        self.assertEqual(list(folder.glob('*.wav')), [audio])
        self.assertFalse((folder / 'Proposal').exists())
        for part, name in (('opening', 'Prologue_Intro.wav'), ('loop', 'Prologue_Loop.wav')):
            runtime = report['runtime_exports'][part]
            self.assertEqual(hashlib.sha256((music.ROOT / runtime).read_bytes()).hexdigest(), report[name + '_sha256'])
            self.assertEqual(approval['runtime_exports'][part]['path'], runtime)
            self.assertEqual(approval['runtime_exports'][part]['sha256'], report[name + '_sha256'])


if __name__ == "__main__":
    unittest.main()
