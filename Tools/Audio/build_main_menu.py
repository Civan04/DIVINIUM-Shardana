#!/usr/bin/env python3
"""Original menu candidate, sharing the approved instruments, not the prologue melody."""

import argparse
from pathlib import Path
from build_prologue import EMPTY_ROW, ROWS, CHANNELS, note, build_module

SPEED = 10


def score():
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    # Four bars of 6/8 per phrase; a more open Dorian colour and a restrained cadence.
    themes = (
        (),
        (("D5",8),("A4",4),("F5",6),("E5",4),("D5",2),("G5",6),("F5",4),("E5",2),("D5",8),(None,4)),
        (("C5",6),("D5",2),("E5",4),("G5",8),("E5",4),("D5",6),("C5",4),("A4",2),("C5",8),(None,4)),
        (("B4",6),("D5",6),("F5",4),("E5",4),("D5",4),("G5",8),("A5",4),("G5",8),(None,4)),
        (("F5",6),("E5",4),("D5",2),("E5",6),("C5",6),("A4",8),("C5",4),("D5",8),(None,4)),
        (("D5",4),("F5",4),("A5",4),("G5",8),("F5",4),("E5",6),("D5",4),("C5",2),("D5",8),(None,4)),
        (("E5",8),("D5",4),("C5",6),("A4",6),("B4",4),("D5",4),("E5",4),("G5",8),(None,4)),
        (("F5",8),("E5",4),("D5",8),("A4",4),("C5",6),("D5",6),("E5",8),(None,4)),
        (("G5",6),("F5",6),("E5",6),("D5",6),("C5",6),("A4",6),("D5",8),(None,4)),
    )
    chords = {
        "d": ("D3", "A3", "D4", "F4"), "f": ("F3", "C4", "F4", "A4"),
        "c": ("C3", "G3", "E4", "G4"), "g": ("G2", "D3", "B3", "D4"),
        "a": ("A2", "E3", "G3", "D4"),
    }
    progression = ("dfgd", "dfgd", "ccad", "ggcd", "fcad", "dfca", "ccgd", "dfca", "gcad")
    for index, channels in enumerate(music):
        strength = (0.72, 0.88, 0.84, 0.9, 0.82, 0.94, 0.88, 0.83, 0.8)[index]
        for channel, pan in enumerate((0xAF, 0xFF, 0xFC, 0xBF, 0xCF, 0xFA, 0xFF, 0xDF)):
            channels[channel][0][4:] = [0x08, pan]
        cursor = 0
        for event, (name, span) in enumerate(themes[index]):
            if name: note(channels[0], cursor, name, 0, round((172 + (4, -3, 1)[event % 3]) * strength), span - 1)
            cursor += span
        if index and cursor != ROWS: raise ValueError("Incomplete menu phrase")
        for bar, harmony in enumerate(progression[index]):
            root, fifth, third, upper = chords[harmony]
            start = bar * 12
            note(channels[1], start, root, 0, round(65 * strength), 9)
            note(channels[2], start + 2, fifth, 0, round(59 * strength), 7)
            note(channels[3], start + 4, third, 0, round(53 * strength), 6)
            if not (index == 8 and bar == 3):
                note(channels[4], start + 6, upper, 0, round(48 * strength), 5)
            if index in (2, 3, 5, 6) and bar in (0, 2):
                note(channels[5], start + 1, third, 1, round(24 * strength), 6)
        if index in (0, 3, 6):
            root = chords[progression[index][2]][0]
            name = root[:-1] + str(int(root[-1]) + 1)
            note(channels[7], 26, name, 2, 24, 5)
    return music


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--replace-generated", action="store_true")
    args = parser.parse_args()
    data = build_module(music=score(), speed=SPEED, title="La soglia del mare - menu principale",
                        description="Tema menu originale in 6/8, Re dorico/minore. Piano, arpa e marimba "
                        "CC0 VCSL condivisi col prologo; nessun campanaccio, drone o percussione secca. "
                        "Candidato da approvare all'ascolto, non trascrizione di musica esistente.")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target: target.write(data)
    print(f"Created editable menu candidate: {args.output}")


if __name__ == "__main__":
    main()
