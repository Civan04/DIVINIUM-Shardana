#!/usr/bin/env python3
"""Original restrained Cells cue, using the approved acoustic sample instruments."""

import argparse
from pathlib import Path
from build_prologue import EMPTY_ROW, ROWS, CHANNELS, note, build_module

SPEED = 14


def score():
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    # Sparse phrases leave room for footsteps, water and the anonymous neighbour.
    themes = (
        (),
        ((0,"D4",10),(14,"F4",6),(24,"E4",9),(38,"A3",7)),
        ((4,"D4",8),(18,"A4",8),(30,"G4",6),(40,"E4",6)),
        ((0,"F4",10),(16,"E4",6),(28,"D4",8),(40,"C4",6)),
        ((6,"E4",8),(22,"G4",9),(38,"F4",8)),
        ((0,"A4",9),(14,"F4",7),(28,"E4",6),(40,"D4",6)),
        ((4,"C4",9),(20,"E4",6),(32,"G4",7),(42,"E4",4)),
        ((0,"F4",9),(16,"D4",8),(30,"C4",8),(42,"A3",4)),
        ((6,"E4",9),(22,"F4",6),(34,"D4",10)),
    )
    chords = {"d":("D3","A3","F4"), "c":("C3","G3","E4"),
              "b":("Bb2","F3","D4"), "a":("A2","E3","C4")}
    progression = ("dddd","ddba","bbcd","ccad","bbad","ddbc","ccba","bbcd","aaad")
    for index, channels in enumerate(music):
        for channel, pan in enumerate((0xCF,0xDF,0xFC,0xBF,0xFF,0xFA,0xFF,0xDF)):
            channels[channel][0][4:] = [0x08,pan]
        for event,(row,pitch,length) in enumerate(themes[index]):
            note(channels[0],row,pitch,0,126+(event%2)*5,length)
        for bar,harmony in enumerate(progression[index]):
            root,fifth,third=chords[harmony]
            note(channels[1],bar*12,root,0,52,10)
            note(channels[2],bar*12+5,fifth,0,42,6)
            if bar in (1,3): note(channels[3],bar*12+3,third,0,32,7)
        if index in (2,4,6):
            note(channels[5],26,chords[progression[index][2]][2],1,20,9)
        # No repeated cowbell ostinato or synthetic drone.
    return music


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output",type=Path)
    parser.add_argument("--replace-generated",action="store_true")
    args=parser.parse_args()
    data=build_module(music=score(),speed=SPEED,title="Pietra e respiro - Celle",
        description="Tema originale delle Celle: piano essenziale, arpa rara, silenzi. "
                    "Campioni CC0 VCSL condivisi con prologo e menu. Candidato da approvare all'ascolto.")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target: target.write(data)
    print(f"Created editable Cells candidate: {args.output}")


if __name__ == "__main__": main()
