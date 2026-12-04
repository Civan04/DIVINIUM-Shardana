#!/usr/bin/env python3
"""Editable C1 finale cues using the existing licensed, single-release PCM bank."""

import argparse
import hashlib
import json
import os
from pathlib import Path

from build_prologue import CHANNELS, EMPTY_ROW, build_module, note
from build_sound_studies import APPROVED_TUNING_CENTS, SAMPLES, bank

ROWS = 48
SPEEDS = {"Shore": 12, "MariErmi": 14, "Shelter": 15, "Credits": 11}
TITLES = {"Shore": "Oltre le mura", "MariErmi": "Le reti senza mani",
          "Shelter": "Un tetto fra le rovine", "Credits": "Il primo passo"}
CHORDS = {"d": ("D3", "A3", "F4", "A4"), "f": ("F3", "C4", "A4", "C5"),
          "c": ("C3", "G3", "E4", "G4"), "g": ("G2", "D3", "B3", "D4"),
          "a": ("A2", "E3", "C4", "E4"), "s": ("A2", "E3", "G4", "B4")}
HARMONIES = {
    "Shore": ("ddds", "dffc", "gcds", "dfga", "cgfs", "dgca", "fgds", "dcga", "fgcs"),
    "MariErmi": ("ddds", "dgas", "fcgs", "dgca", "gfds", "cadg", "fdgs", "gcas", "fgds"),
    "Shelter": ("ddfs", "dfcg", "gcds", "dfga", "fcgs", "dgca", "fgds", "dcga", "fgcs"),
    "Credits": ("ddfs", "dfcg", "gcds", "dfga", "fcgs", "dgca", "fgds", "dcga", "fgcs")}
# Four complete 6/8 bars per phrase. The D-A-F-E gesture recalls the shared theme.
MELODIES = (
    ((None, 24), ("A4", 12), (None, 12)),
    (("D5", 8), ("A4", 4), ("F5", 6), ("E5", 6), ("D5", 12), (None, 12)),
    (("C5", 12), ("E5", 8), ("G5", 4), ("E5", 12), ("D5", 12)),
    (("D5", 8), ("F5", 4), ("A5", 12), ("G5", 8), ("E5", 4), ("D5", 12)),
    (("F5", 12), ("E5", 6), ("D5", 6), ("C5", 12), ("A4", 12)),
    (("G4", 12), ("A4", 12), ("C5", 8), ("D5", 4), ("E5", 12)),
    (("A4", 8), ("C5", 4), ("D5", 12), ("F5", 8), ("E5", 4), ("D5", 12)),
    (("E5", 12), ("D5", 12), ("C5", 8), ("A4", 4), ("G4", 12)),
    (("F5", 8), ("A5", 4), ("G5", 12), ("E5", 12), ("A4", 8), (None, 4)))


def score(cue):
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    quiet = cue in ("MariErmi", "Shelter")
    for phrase, channels in enumerate(music):
        for ch, pan in enumerate((0xCF, 0xEF, 0xFC, 0xBF, 0xFA, 0xDF, 0xFA, 0xFF)):
            channels[ch][0][4:] = [0x08, pan]
        lead = 3 if cue == "MariErmi" else 2 if cue == "Shelter" else 1
        level = 74 if cue == "MariErmi" else 108 if cue == "Shelter" else 158 if cue == "Shore" else 142
        cursor = 0
        for index, (pitch, span) in enumerate(MELODIES[phrase]):
            if pitch and not (quiet and phrase % 2 == 0 and index % 2 == 1):
                if quiet:
                    pitch = pitch[:-1] + str(int(pitch[-1]) - 1)
                note(channels[0], cursor, pitch, lead, level, min(span - 2, ROWS - 1 - cursor))
            cursor += span
        if cursor != ROWS:
            raise ValueError("Incomplete phrase")
        for bar, chord in enumerate(HARMONIES[cue][phrase]):
            start = bar * 12
            root, fifth, third, upper = CHORDS[chord]
            if bar in (0, 2):
                note(channels[1], start, root, 2, 60 if quiet else 80, 19)
            if cue in ("Shore", "Credits"):
                note(channels[2], start, fifth, 0, 24 if cue == "Credits" else 30, 9)
                if phrase in (2, 3, 5, 6, 8):
                    note(channels[3], start, third, 1, 60, 9)
            elif bar in (0, 2):
                note(channels[2], start + 2, fifth, 7, 27, 6)
            if phrase and bar in ((1, 3) if cue == "Credits" else (2,)):
                note(channels[4], start + 4, third, 7, 26 if quiet else 35, 6)
            if cue == "MariErmi" and phrase % 2 and bar == 1:
                note(channels[5], start, root, 4, 25, 7)
            if cue in ("Shore", "Credits") and phrase in (2, 4, 6) and bar == 3:
                note(channels[6], start + 2, upper, 3, 42, 7)
    return music


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    for cue, speed in SPEEDS.items():
        folder = args.output / cue
        module = folder / (cue + ".fur")
        if module.exists():
            raise ValueError("Preserve an existing native master: " + str(module))
        folder.mkdir(parents=True, exist_ok=True)
        data = build_module(music=score(cue), speed=speed, bank=bank(tuning_cents=APPROVED_TUNING_CENTS),
                            names=("Tema", "Cello", "Orizzonte", "Archi", "Arpa", "Pizzicato", "Risposta", "Riserva"),
                            title=TITLES[cue], description="Original C1 cue; existing CC0 acoustic bank. Author listening approval pending.",
                            opening_note="Four introductory bars; independent exploration cycle.",
                            loop_note="Single-release instruments; no synthetic drone or metronomic plucked ostinato.")
        module.write_bytes(data)
        manifest = SAMPLES / "Sources.json"
        spec = {"stem": cue, "title": TITLES[cue], "speed": speed, "pattern_rows": ROWS,
                "quarter_rows": 4, "bar_rows": 12, "time_signature": "6/8", "instrument_count": 8, "sample_count": 9,
                "sample_tuning_cents": APPROVED_TUNING_CENTS, "module_sha256": hashlib.sha256(data).hexdigest(),
                "sample_manifest": Path(os.path.relpath(manifest, folder)).as_posix(),
                "sample_manifest_sha256": hashlib.sha256(manifest.read_bytes()).hexdigest(),
                "audio_origin": "Original score, existing CC0 VCSL/VSCO acoustic samples; native Furnace YMZ280B. No new sample sources, vocals or authenticated Sardinian recordings.",
                "status": "integrated_for_author_audition_not_artistic_approval"}
        (folder / (cue + "_Track.json")).write_text(json.dumps(spec, indent=2) + "\n")
        print(module)


if __name__ == "__main__":
    main()
