#!/usr/bin/env python3
"""Original Veins exploration cue. Existing approved masters are never overwritten."""

import argparse
import hashlib
import json
import os
from pathlib import Path

from build_prologue import CHANNELS, EMPTY_ROW, build_module, note
from build_sound_studies import APPROVED_TUNING_CENTS, SAMPLES, bank

ROWS = 48
SPEED = 12
TITLE = "Correnti sotto Atlantide - Vene"
NAMES = ("Viole del canale", "Cello sulle pietre", "Organo distante", "Arpa riflessi",
         "Riserva", "Riserva", "Flauto di risposta", "Riserva")
CHORDS = {"d": ("D3", "A3", "F4"), "g": ("G2", "D3", "B3"),
          "c": ("C3", "G3", "E4"), "a": ("A2", "E3", "C4"),
          "f": ("F3", "C4", "A4"), "s": ("A2", "E3", "G4")}
HARMONIES = ("ddds", "dgcs", "dcga", "fgds", "gcad", "dgca", "fgca", "dcgs", "fgsd")
MELODIES = (
    ((None, 48),),
    (("A4", 8), ("D5", 8), ("C5", 8), ("A4", 10), ("G4", 6), (None, 8)),
    (("F4", 8), ("A4", 8), ("G4", 8), ("E4", 8), ("D4", 8), (None, 8)),
    (("C5", 10), ("D5", 6), ("E5", 8), ("D5", 8), ("A4", 8), (None, 8)),
    (("B4", 8), ("A4", 8), ("G4", 8), ("E4", 8), ("D4", 12), (None, 4)),
    (("D5", 8), ("F5", 8), ("E5", 8), ("C5", 8), ("A4", 8), (None, 8)),
    (("A4", 8), ("C5", 8), ("D5", 12), ("E5", 8), ("D5", 8), (None, 4)),
    (("E5", 8), ("D5", 8), ("C5", 8), ("A4", 8), ("G4", 8), (None, 8)),
    (("F4", 8), ("G4", 8), ("A4", 8), ("E4", 8), ("D4", 8), (None, 8)),
)


def score():
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    levels = (0, 106, 98, 112, 100, 116, 108, 102, 94)
    for phrase, channels in enumerate(music):
        for channel, pan in enumerate((0xDF, 0xEF, 0xFC, 0xBF, 0xFF, 0xFF, 0xFA, 0xFF)):
            channels[channel][0][4:] = [0x08, pan]
        cursor = 0
        for pitch, span in MELODIES[phrase]:
            if pitch:
                note(channels[0], cursor, pitch, 1, levels[phrase], span - 2)
            cursor += span
        if cursor != ROWS:
            raise ValueError("Each phrase must fill four bars of 6/8")
        # Long low strokes, not a metronomic ostinato or a synthetic drone.
        for bar in (0, 2):
            note(channels[1], bar * 12, CHORDS[HARMONIES[phrase][bar]][0], 2, 64, 19)
        for bar, chord in enumerate(HARMONIES[phrase]):
            root, fifth, third = CHORDS[chord]
            if bar in (1, 3):
                note(channels[2], bar * 12, fifth, 0, 24, 9)
            if phrase and bar in (0, 2):
                note(channels[3], bar * 12 + 4, third, 7, 32, 6)
        if phrase in (2, 4, 6):
            note(channels[6], 16, {2: "D5", 4: "G4", 6: "A4"}[phrase], 3, 40, 14)
    return music


def module_data():
    return build_module(music=score(), speed=SPEED, bank=bank(tuning_cents=APPROVED_TUNING_CENTS),
                        names=NAMES, title=TITLE,
                        description="Tema originale di esplorazione: viole, cello, organo discreto, arpa e flauto. "
                                    "Bank CC0 e accordatura relativa gia approvati. Nessuna voce, piano, "
                                    "percussione, drone sintetico o registrazione sarda autenticata. Da approvare all'ascolto.",
                        opening_note="Quattro battute introduttive; runtime esplorativo con il solo ciclo.",
                        loop_note="0B00: ciclo indipendente dalla lettura e dal tempo trascorso nel dungeon.")


def specification(data, target):
    manifest = SAMPLES / "Sources.json"
    return {"stem": "Veins", "title": TITLE, "speed": SPEED, "pattern_rows": ROWS,
            "quarter_rows": 4, "bar_rows": 12, "time_signature": "6/8",
            "instrument_count": 8, "sample_count": 9,
            "sample_tuning_cents": APPROVED_TUNING_CENTS,
            "module_sha256": hashlib.sha256(data).hexdigest(),
            "sample_manifest": Path(os.path.relpath(manifest, target.parent)).as_posix(),
            "sample_manifest_sha256": hashlib.sha256(manifest.read_bytes()).hexdigest(),
            "presentation_policy": "Local exploration loop; fade for combat, resume loop after battle/escape, "
                                   "remain under ordinary dialogue/pause, stop at the committed Veins exit and Game Over.",
            "audio_origin": "Original Veins score, generic acoustic CC0 VCSL/VSCO samples rendered by native Furnace "
                            "YMZ280B, approved relative tuning and single envelope releases; no copied melodies, "
                            "piano, percussion, vocals or authenticated traditional Sardinian recordings.",
            "status": "pending_author_listening_approval_not_integrated"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    if args.output.exists() or (args.output.parent / "Veins_Track.json").exists():
        parser.error("Preserve existing music and manual Furnace edits; no automatic replacement")
    data = module_data()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("xb") as target:
        target.write(data)
    (args.output.parent / "Veins_Track.json").write_text(json.dumps(specification(data, args.output), indent=2) + "\n")
    print(f"Created native Furnace candidate: {args.output}")


if __name__ == "__main__":
    main()
