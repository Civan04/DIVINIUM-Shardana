import hashlib
import json
import math
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest
import wave

import build_prologue as prologue
import build_sound_studies as studies
from prepare_prologue_samples import pcm


class SoundStudiesTests(unittest.TestCase):
    def test_default_writer_only_changes_the_three_legacy_release_loop_bytes(self):
        corrected = prologue.build_module()
        original = bytearray(corrected)
        expected_changes, cursor = [], 32
        while cursor < len(corrected):
            tag, size = struct.unpack_from("<4sI", corrected, cursor)
            end = cursor + 8 + size
            if tag == b"INS2":
                field = cursor + 12
                while field < end:
                    code, length = struct.unpack_from("<2sH", corrected, field)
                    if code == b"MA":
                        expected_changes.append(field + 8)
                        original[field + 8] = 1
                    field += 4 + length
            cursor = end
        changes = [i for i, (old, new) in enumerate(zip(original, corrected)) if old != new]
        self.assertEqual(changes, expected_changes)
        self.assertEqual(len(changes), 3)
        for index in changes:
            self.assertEqual((original[index], corrected[index]), (1, 255))
        self.assertEqual(hashlib.sha256(original).hexdigest(),
                         "5058026e557d608f75bad03135f95934a18677fa1448b36e0133cca74900323f")

    def test_all_volume_envelopes_release_once_without_restarting_the_decay(self):
        for instrument in prologue.instruments() + studies.bank()[0]:
            cursor, macro = 12, None
            while cursor < len(instrument):
                code, length = struct.unpack_from("<2sH", instrument, cursor)
                if code == b"MA":
                    macro = instrument[cursor + 4:cursor + 4 + length]
                    break
                cursor += 4 + length
            self.assertIsNotNone(macro)
            self.assertEqual(macro[4], 255, "release must not jump back into its decay")
            self.assertLess(macro[5], macro[3])
            values = macro[10:-1]
            tail = values[macro[5]:]
            self.assertEqual(tail[-1], 0)
            self.assertEqual(list(tail), sorted(tail, reverse=True))

    def test_three_distinct_meters_tempos_and_melodic_arrangements(self):
        self.assertEqual({s["time_signature"] for s in studies.SPECS.values()}, {"4/4", "6/8", "7/8"})
        self.assertEqual(len({s["speed"] for s in studies.SPECS.values()}), 3)
        self.assertEqual(len({repr(studies.score(c)[1:]) for c in studies.SPECS}), 3)
        roles = {c: {row[2] for phrase in studies.score(c) for channel in phrase
                     for row in channel if 1 <= row[0] <= 12} for c in studies.SPECS}
        self.assertEqual(roles["Atlantis"], {0, 1, 2, 7})
        self.assertEqual(roles["Human"], {3, 4, 5, 6, 7})
        self.assertEqual(roles["Demonic"], {0, 1, 2, 4, 5, 6, 7})

    def test_note_pairs_ranges_modes_and_closing_breath(self):
        modes = {"Atlantis": {0, 2, 4, 6, 7, 9, 11},
                 "Human": {0, 2, 4, 5, 7, 9, 11}, "Demonic": {0, 2, 4, 5, 7, 9, 11}}
        for cue, spec in studies.SPECS.items():
            music = studies.score(cue)
            self.assertEqual(len(music), 9)
            for phrase in music:
                self.assertEqual(len(phrase), 8)
                for channel in phrase:
                    self.assertEqual(len(channel), spec["pattern_rows"])
                    held = False
                    for key, octave, instrument, volume, fx, arg in channel:
                        if 1 <= key <= 12:
                            self.assertFalse(held, cue)
                            self.assertIn(instrument, range(8))
                            self.assertTrue(0 < volume <= 150)
                            if instrument not in (5, 6):
                                self.assertIn(key % 12, modes[cue])
                            held = True
                        elif key == 101:
                            self.assertTrue(held, cue)
                            held = False
                    self.assertFalse(held, cue)
            for channel in music[-1]:
                self.assertEqual(channel[-6][4:], [0xFA, 0x0F])
                self.assertEqual(channel[-2][4:], [0xFA, 0])
                self.assertFalse(any(1 <= row[0] <= 12 for row in channel[-6:]))

    def test_bank_sources_license_shared_harp_and_native_format(self):
        manifest = json.loads((studies.SAMPLES / "Sources.json").read_text())
        self.assertEqual(len(manifest["samples"]), 9)
        self.assertEqual(sum(s.get("reused_approved_source", False) for s in manifest["samples"]), 1)
        for sample in manifest["samples"]:
            self.assertEqual(sample["license"], "CC0-1.0")
            self.assertNotIn("piano", sample["file"])
            path = studies.SAMPLES / sample["file"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), sample["prepared_sha256"])
            data = pcm(path)
            self.assertGreater(max(map(abs, data)), 32)
            self.assertLess(max(map(abs, data)), 32767)
        patches, samples = studies.bank()
        self.assertEqual((len(patches), len(samples)), (8, 9))
        for chunk in patches + samples:
            self.assertEqual(struct.unpack_from("<I", chunk, 4)[0], len(chunk) - 8)

    def test_pitched_samples_are_not_mislabeled_by_an_octave(self):
        manifest = json.loads((studies.SAMPLES / "Sources.json").read_text())

        def energy(signal, frequency):
            coeff = 2 * math.cos(2 * math.pi * frequency / 11025)
            previous = before = 0
            for value in signal:
                current = value + coeff * previous - before
                before, previous = previous, current
            return max(0, previous * previous + before * before - coeff * previous * before)

        for sample in manifest["samples"]:
            if not sample["pitched"]:
                continue
            signal = pcm(studies.SAMPLES / sample["file"])[6615:13230:2]
            root = 261.625565 * 2 ** ((prologue.number(sample["root_note"]) - 48) / 12)
            # Permit acoustic tuning/vibrato, but reject a strong lower-octave fundamental.
            root_power = max(energy(signal, root * 2 ** (c / 1200)) for c in (-30, -15, 0, 15, 30))
            lower_power = max(energy(signal, root / 2 * 2 ** (c / 1200)) for c in (-30, 0, 30))
            self.assertGreater(root_power, lower_power * 4, sample["file"])

    def test_approved_tuning_only_changes_sample_center_rates(self):
        original_patches, original_samples = studies.bank()
        patches, corrected = studies.bank(tuning_cents=studies.APPROVED_TUNING_CENTS)
        manifest = json.loads((studies.SAMPLES / "Sources.json").read_text())
        self.assertEqual(patches, original_patches)
        changed = []
        for entry, old, new in zip(manifest["samples"], original_samples, corrected):
            offset = old.index(0, 8) + 1 + 8
            self.assertEqual(old[:offset], new[:offset])
            self.assertEqual(old[offset + 4:], new[offset + 4:])
            name = Path(entry["file"]).name
            cents = studies.APPROVED_TUNING_CENTS.get(name, 0)
            expected = round(struct.unpack_from("<I", old, offset)[0] * 2 ** (cents / 1200))
            self.assertEqual(struct.unpack_from("<I", new, offset)[0], expected)
            if old != new:
                changed.append(name)
        self.assertEqual(set(changed), set(studies.APPROVED_TUNING_CENTS))
        self.assertNotIn("sample_tuning_cents", studies.SPECS["Atlantis"])

    def test_tuning_rejects_unknown_invalid_or_unpitched_sources(self):
        for offsets in ({"missing.wav": 1}, {"pizz_c4.wav": 51}, {"pizz_c4.wav": float("nan")},
                        {"pizz_c4.wav": "9"}, {"frame_low.wav": 1}):
            with self.assertRaises(ValueError):
                studies.bank(tuning_cents=offsets)

    def test_approval_locks_exact_masters_and_retained_reference_audio(self):
        root = studies.ROOT / "Audio/Studies"
        approval = json.loads((root / "Approval.json").read_text())
        for cue, record in approval["studies"].items():
            self.assertEqual(hashlib.sha256((root / record["master"]).read_bytes()).hexdigest(),
                             record["master_sha256"])
            reference = root / record["reference"]
            self.assertEqual(hashlib.sha256(reference.read_bytes()).hexdigest(), record["reference_sha256"])
            report = json.loads((root / cue / (cue + "_Verification.json")).read_text())
            self.assertEqual(report["module_sha256"], record["master_sha256"])
            self.assertEqual(report["retained_reference"]["sha256"], record["reference_sha256"])
            with wave.open(str(reference)) as audio:
                self.assertEqual(audio.getparams()[:3], (2, 2, 44100))
                self.assertAlmostEqual(audio.getnframes() / 44100,
                                       report["checks"]["preview"]["duration_seconds"])
            if cue in ("Human", "Demonic"):
                self.assertEqual(record["status"], "user_approved_direction_reference")
                self.assertEqual(record["sample_tuning_cents"], studies.APPROVED_TUNING_CENTS)

    def test_stored_masters_specs_and_dimensions_match(self):
        for cue, spec in studies.SPECS.items():
            folder = studies.ROOT / "Audio/Studies" / cue
            data = (folder / (cue + ".fur")).read_bytes()
            metadata = json.loads((folder / (cue + "_Study.json")).read_text())
            self.assertEqual(metadata["module_sha256"], hashlib.sha256(data).hexdigest())
            self.assertEqual(struct.unpack_from("<H", data, 48)[0], spec["pattern_rows"])
            self.assertEqual(tuple(data[52:54]), (2, spec["bar_rows"]))
            self.assertEqual(data.count(b"SMP2"), 9)
            self.assertEqual(data.count(b"INS2"), 8)
            self.assertIn("non importato".encode(), data)
            with tempfile.TemporaryDirectory() as tmp:
                path = studies.build(cue, Path(tmp))
                self.assertEqual(path.read_bytes(), data)

    def test_authoring_and_spec_guard_never_overwrite_manual_masters(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            master = folder / "Atlantis.fur"
            master.write_bytes(b"manual source")
            with self.assertRaises(FileExistsError):
                studies.build("Atlantis", folder)
            self.assertEqual(master.read_bytes(), b"manual source")
            spec = folder / "Atlantis_Study.json"
            spec.write_text(json.dumps({"module_sha256": "stale", "stem": "Atlantis"}))
            result = subprocess.run([sys.executable, "-B", str(studies.ROOT / "Tools/Audio/render_prologue.py"),
                                     str(master), "--stem", "Atlantis", "--spec", str(spec),
                                     "--furnace", "/must-not-be-invoked", "--cache", str(folder / "cache")],
                                    capture_output=True)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(b"specification does not match", result.stderr)
            self.assertFalse((folder / "cache").exists())


if __name__ == "__main__":
    unittest.main()
