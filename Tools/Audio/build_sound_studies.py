#!/usr/bin/env python3
"""Three short original timbral studies; no approved music or Unity asset edits."""

import argparse
import hashlib
import json
import math
from pathlib import Path
import struct
import wave

from build_prologue import (VERSION, CHANNELS, EMPTY_ROW, block, build_module,
                            cstring, feature, note, number)


ROOT = Path(__file__).resolve().parents[2]
SAMPLES = ROOT / "Audio/Studies/Samples"
APPROVED_TUNING_CENTS = {"recorder_c5.wav": -5, "cello_d3.wav": -16,
                         "viola_c5.wav": 2, "pizz_c4.wav": -9, "harp_c4.wav": 4}
SPECS = {
    "Atlantis": {"title": "Ordine di luce", "pattern_rows": 16, "speed": 10,
                 "time_signature": "4/4", "quarter_rows": 4, "bar_rows": 16,
                 "palette": "Organo quieto, archi sostenuti e arpa rada; niente piano o voce",
                 "names": ("Organo tema", "Organo basso", "Organo quinta", "Organo terza",
                           "Viole", "Violoncelli", "Arpa", "Spazio")},
    "Human": {"title": "Passi sulla terra", "pattern_rows": 24, "speed": 8,
              "time_signature": "6/8", "quarter_rows": 4, "bar_rows": 12,
              "score_gain": 0.45,
              "sample_tuning_cents": APPROVED_TUNING_CENTS,
              "palette": "Flauto dolce, arpa, basso pizzicato e tamburo a cornice; niente piano o voce",
              "names": ("Flauto tema", "Pizzicato basso", "Arpa bassa", "Arpa media",
                        "Arpa risposta", "Pelle grave", "Pelle piccola", "Spazio")},
    "Demonic": {"title": "Sotto la stessa volta", "pattern_rows": 28, "speed": 7,
                "time_signature": "7/8", "quarter_rows": 4, "bar_rows": 14,
                "sample_tuning_cents": APPROVED_TUNING_CENTS,
                "palette": "Archi in primo piano, organo discreto, pizzicato e pelle; niente piano o voce",
                "names": ("Viole tema", "Organo basso", "Organo quinta", "Violoncelli",
                          "Pizzicato", "Pelle grave", "Pelle piccola", "Arpa eco")},
}


def patch(name, sample_index, attack, mapping=None):
    release = [200, 170, 135, 100, 66, 38, 18, 5, 0]
    values = attack + release
    sustain = len(attack) - 1
    # A loop at/after release repeats the decay; hold without a loop instead.
    macro = (struct.pack("<H", 8)
             + bytes((0, len(values), 255, sustain, 0, 0, 0, 1))
             + bytes(values) + bytes([255]))
    sm = struct.pack("<HBB", sample_index, 3 if mapping else 2, 0)
    if mapping:
        sm += b"".join(struct.pack("<HH", key, mapping(key)) for key in range(120))
    return block("INS2", struct.pack("<HH", VERSION, 41)
                 + feature("NA", cstring(name)) + feature("SM", sm)
                 + feature("MA", macro) + feature("EN", b""))


def bank(directory=SAMPLES, *, tuning_cents=None):
    manifest = json.loads((directory / "Sources.json").read_text())
    tuning_cents = tuning_cents or {}
    known = {Path(entry["file"]).name for entry in manifest["samples"]}
    if set(tuning_cents) - known:
        raise ValueError("Tuning references an unknown sample")
    if any(not isinstance(value, (int, float)) or not math.isfinite(value) or abs(value) > 50
           for value in tuning_cents.values()):
        raise ValueError("Expected a finite fine-tuning offset within 50 cents")
    recordings = []
    for entry in manifest["samples"]:
        path = directory / entry["file"]
        if hashlib.sha256(path.read_bytes()).hexdigest() != entry["prepared_sha256"]:
            raise ValueError(f"Sample differs from manifest: {path}")
        with wave.open(str(path)) as source:
            if source.getparams()[:3] != (1, 2, 22050):
                raise ValueError("Expected mono PCM16/22050")
            frames, pcm = source.getnframes(), source.readframes(source.getnframes())
        center_rate = round(22050 * 2 ** ((48 - number(entry["root_note"])) / 12))
        cents = tuning_cents.get(path.name, 0)
        if cents and not entry["pitched"]:
            raise ValueError("Unpitched percussion must retain its recorded rate")
        center_rate = round(center_rate * 2 ** (cents / 1200))
        payload = (cstring(path.stem) + struct.pack("<III4Bii", frames, 22050, center_rate,
                                                   16, 0, 0, 0, -1, -1)
                   + bytes([255] * 16) + pcm)
        recordings.append(block("SMP2", payload))
    patches = [patch("Organo quieto CC0", 1, [45, 100, 160, 205, 230], lambda k: 0 if k < 48 else 1),
               patch("Viole sostenute CC0", 4, [15, 40, 75, 115, 155, 185, 205, 220]),
               patch("Violoncelli CC0", 3, [20, 55, 100, 150, 190, 220]),
               patch("Flauto dolce CC0", 2, [125, 205, 235]),
               patch("Cello pizzicato CC0", 5, [235]),
               patch("Tamburo cornice CC0", 6, [235]),
               patch("Tamburo piccolo CC0", 7, [235]),
               patch("Arpa condivisa CC0", 8, [235])]
    return patches, recordings


def sequential(channel, events, instrument, volume):
    cursor = 0
    for pitch, span in events:
        if pitch:
            note(channel, cursor, pitch, instrument, volume, span - 1)
        cursor += span
    if cursor != len(channel):
        raise ValueError("Phrase does not fill its pattern")


def score(cue):
    rows = SPECS[cue]["pattern_rows"]
    music = [[[[*EMPTY_ROW] for _ in range(rows)] for _ in range(CHANNELS)] for _ in range(9)]
    if cue == "Atlantis":
        harmonies = (("C3", "G3", "E4", "G4"), ("C3", "G3", "E4", "G4"),
                     ("D3", "A3", "F#4", "A4"), ("E3", "B3", "G4", "B4"),
                     ("G2", "D3", "B3", "D4"), ("C3", "G3", "E4", "G4"),
                     ("A2", "E3", "C4", "E4"), ("G2", "D3", "A3", "D4"),
                     ("C3", "G3", "E4", "G4"))
        melodies = ((), (("G4", 4), ("C5", 4), ("E5", 4), ("D5", 4)),
                    (("A4", 8), ("F#4", 4), ("E4", 4)),
                    (("G4", 4), ("B4", 4), ("E5", 8)),
                    (("D5", 6), ("B4", 4), ("G4", 6)),
                    (("E5", 4), ("D5", 4), ("C5", 8)),
                    (("A4", 6), ("G4", 4), ("E4", 6)),
                    (("D5", 4), ("C5", 4), ("B4", 8)),
                    (("C5", 8), (None, 8)))
        for i, c in enumerate(music):
            root, fifth, third, upper = harmonies[i]
            if melodies[i]:
                sequential(c[0], melodies[i], 0, 112 if i % 2 else 104)
            for ch, pitch, vol in ((1, root, 42), (2, fifth, 33), (3, third, 31)):
                note(c[ch], 0, pitch, 0, vol, 7 if i == 8 else 13)
            if i in (0, 2, 3, 5, 6):
                note(c[4], 2, upper, 1, 62, 11)
                note(c[5], 0, root, 2, 35, 12)
            if i in (0, 3, 6):
                note(c[6], 6, third, 7, 44, 5)
    elif cue == "Human":
        chords = (("D3", "F4", "A4"), ("D3", "F4", "A4"), ("G3", "B4", "D5"),
                  ("C3", "E4", "G4"), ("A2", "E4", "G4"), ("F3", "A4", "C5"),
                  ("G3", "B4", "D5"), ("A2", "E4", "G4"), ("D3", "F4", "A4"))
        melodies = ((), (("D5",4),("F5",2),("G5",6),("A5",4),("G5",2),("F5",6)),
                    (("G5",6),("D5",4),("E5",2),("F5",4),("E5",2),("D5",6)),
                    (("E5",4),("G5",2),("A5",6),("G5",4),("E5",2),("D5",6)),
                    (("E5",6),("D5",4),("C5",2),("A4",6),(None,6)),
                    (("F5",4),("A5",2),("G5",6),("F5",4),("E5",2),("D5",6)),
                    (("G5",6),("B5",4),("A5",2),("G5",4),("E5",2),("D5",6)),
                    (("E5",4),("G5",2),("A5",6),("G5",4),("E5",2),("C5",6)),
                    (("D5",6),("A4",4),("D5",2),("D5",4),(None,8)))
        for i, c in enumerate(music):
            root, third, fifth = chords[i]
            if melodies[i]:
                sequential(c[0], melodies[i], 3, 122 + (i % 3) * 5)
            for start in (0, 12):
                if i == 8 and start == 12:
                    continue
                note(c[1], start, root, 4, 88, 4)
                note(c[2], start + 2, third, 7, 58, 4)
                note(c[3], start + 6, fifth, 7, 53, 4)
                note(c[5], start, "C4", 5, 46 if start == 0 else 35, 3)
                note(c[6], start + 6, "C4", 6, 33, 3)
            if i in (2, 5, 6):
                note(c[4], 9, third, 7, 39, 4)
    else:
        chords = (("E3", "B3", "G4"), ("E3", "B3", "G4"), ("F3", "C4", "A4"),
                  ("A2", "E3", "C4"), ("C3", "G3", "E4"), ("E3", "B3", "G4"),
                  ("D3", "A3", "F4"), ("F3", "C4", "A4"), ("E3", "B3", "G4"))
        melodies = ((), (("B4",6),("E5",4),("G5",4),("F5",6),("E5",4),("D5",4)),
                    (("C5",6),("F5",4),("A5",4),("G5",4),("F5",4),("E5",6)),
                    (("E5",6),("C5",4),("A4",4),("B4",6),("C5",4),("E5",4)),
                    (("G5",6),("E5",4),("D5",4),("C5",6),("B4",4),("G4",4)),
                    (("B4",6),("E5",4),("G5",4),("A5",6),("G5",4),("E5",4)),
                    (("F5",6),("A5",4),("G5",4),("F5",6),("E5",4),("D5",4)),
                    (("C5",6),("F5",4),("E5",4),("D5",6),("C5",4),("B4",4)),
                    (("E5",8),("B4",4),("E5",6),(None,10)))
        for i, c in enumerate(music):
            root, fifth, third = chords[i]
            if melodies[i]:
                sequential(c[0], melodies[i], 1, 146 if i % 2 else 136)
            for start in (0, 14):
                if i == 8 and start == 14:
                    continue
                note(c[1], start, root, 0, 37, 11)
                note(c[2], start + 1, fifth, 0, 30, 10)
                note(c[3], start, third, 2, 48, 11)
                note(c[4], start, root, 4, 80, 4)
                note(c[5], start, "C4", 5, 53, 3)
                note(c[6], start + 6, "C4", 6, 33, 2)
                note(c[6], start + 10, "C4", 6, 24, 2)
            if i in (0, 3, 6):
                note(c[7], 9, fifth, 7, 33, 5)
    for c in music:
        for ch, pan in enumerate((0xCF, 0xFF, 0xFC, 0xBF, 0xFC, 0xEF, 0xFA, 0xDF)):
            c[ch][0][4:] = [0x08, pan]
        for channel in c:
            for row in channel:
                if row[3] >= 0:
                    row[3] = round(row[3] * SPECS[cue].get("score_gain", 1.0))
    # A short scored closing breath, not a WAV fade or an endless organ drone.
    for ch in range(CHANNELS):
        music[-1][ch][rows - 6][4:] = [0xFA, 0x0F]
        music[-1][ch][rows - 2][4:] = [0xFA, 0]
    return music


def build(cue, output):
    spec = SPECS[cue]
    module_path, spec_path = output / (cue + ".fur"), output / (cue + "_Study.json")
    if module_path.exists() or spec_path.exists():
        raise FileExistsError("Never overwrite a study or a manually edited master")
    data = build_module(music=score(cue), speed=spec["speed"],
                        bank=bank(tuning_cents=spec.get("sample_tuning_cents")),
                        pattern_rows=spec["pattern_rows"], names=spec["names"],
                        title=spec["title"] + " - studio " + cue,
                        description=spec["palette"] + ". Studio da approvare, non importato nel gioco.",
                        loop_note="0B00: studio timbrico " + spec["time_signature"] + "; nessuno spoiler narrativo.",
                        opening_note="0B01: ciclo dopo un pattern introduttivo dello studio.",
                        highlights=(2, spec["bar_rows"]))
    output.mkdir(parents=True, exist_ok=True)
    with module_path.open("xb") as target:
        target.write(data)
    metadata = {**spec, "stem": cue, "module_sha256": hashlib.sha256(data).hexdigest(),
                "sample_manifest": "../Samples/Sources.json", "instrument_count": 8, "sample_count": 9,
                "sample_manifest_sha256": hashlib.sha256((SAMPLES / "Sources.json").read_bytes()).hexdigest(),
                "audio_origin": "Original score; CC0 VCSL and VSCO-2-CE samples, native Furnace YMZ280B; no piano, vocals or authenticated Sardinian recordings",
                "status": "listening_study_not_approved_not_integrated"}
    with spec_path.open("x") as target:
        target.write(json.dumps(metadata, indent=2) + "\n")
    return module_path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("cue", choices=SPECS)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    print(build(args.cue, args.output))


if __name__ == "__main__":
    main()
