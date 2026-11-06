#!/usr/bin/env python3
"""Original restrained Cells cue, using the approved acoustic sample instruments."""

import argparse
import hashlib
import json
import os
from pathlib import Path
from build_prologue import EMPTY_ROW, ROWS, CHANNELS, ROOT, SAMPLE_DIR, note, build_module, instruments, samples

SPEED = 14
CHORDS = {"d":("D3","A3","F4"), "c":("C3","G3","E4"),
          "b":("Bb2","F3","D4"), "a":("A2","E3","C4")}
PROGRESSION = ("dddd","ddba","bbcd","ccad","bbad","ddbc","ccba","bbcd","aaad")
PROPOSAL_NAMES = ("Tema piano", "Pietra bassa", "Quinta rada", "Riflesso",
                  "Riserva", "Arpa rara", "Riserva", "Riserva")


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
    for index, channels in enumerate(music):
        for channel, pan in enumerate((0xCF,0xDF,0xFC,0xBF,0xFF,0xFA,0xFF,0xDF)):
            channels[channel][0][4:] = [0x08,pan]
        for event,(row,pitch,length) in enumerate(themes[index]):
            note(channels[0],row,pitch,0,126+(event%2)*5,length)
        for bar,harmony in enumerate(PROGRESSION[index]):
            root,fifth,third=CHORDS[harmony]
            note(channels[1],bar*12,root,0,52,10)
            note(channels[2],bar*12+5,fifth,0,42,6)
            if bar in (1,3): note(channels[3],bar*12+3,third,0,32,7)
        if index in (2,4,6):
            note(channels[5],26,CHORDS[PROGRESSION[index][2]][2],1,20,9)
        # No repeated cowbell ostinato or synthetic drone.
    return music


def proposal_score():
    original = score()
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    roots = ((0,26), (0,28), (8,30), (0,28), (6,32), (0,26), (8,32), (0,28), (4,28))
    fifths = ((8,), (12,36), (20,), (14,36), (18,), (12,36), (20,), (14,36), (18,38))
    for index, channels in enumerate(music):
        # Preserve the lead and rare harp accents; only rewrite accompaniment.
        for channel in (0, 5):
            channels[channel] = [row[:] for row in original[index][channel]]
        for channel in (1, 2, 3, 4, 6, 7):
            channels[channel][0][4:] = original[index][channel][0][4:]
        for row in roots[index]:
            note(channels[1], row, CHORDS[PROGRESSION[index][row // 12]][0], 0, 48, 8)
        for row in fifths[index]:
            note(channels[2], row, CHORDS[PROGRESSION[index][row // 12]][1], 0, 36, 6)
        if index in (1, 3, 5, 7):
            note(channels[3], 34, CHORDS[PROGRESSION[index][2]][2], 0, 28, 7)
    return music


def proposal_data():
    return build_module(music=proposal_score(), speed=SPEED,
        bank=(instruments()[:2], samples()[:4]), names=PROPOSAL_NAMES,
        title="Pietra e respiro - Celle",
        description="Revisione raccolta: stessa melodia e arpa rara, accompagnamento meno regolare, piu silenzi. "
                    "Campioni CC0 VCSL invariati, rilascio singolo; niente archi, organo, marimba, percussioni o voce. "
                    "Da approvare all'ascolto; nessuna integrazione automatica.",
        opening_note="Quattro battute introduttive; 0B01 ripete le 32 battute. La scena usa il solo ciclo.",
        loop_note="0B00: sottofondo continuo, indipendente da dialoghi e tempo di esplorazione.")


def proposal_spec(data, output):
    manifest = SAMPLE_DIR / 'Sources.json'
    return {"stem": "Cells", "title": "Pietra e respiro - Celle", "speed": SPEED,
            "pattern_rows": ROWS, "quarter_rows": 4, "bar_rows": 12, "time_signature": "6/8",
            "instrument_count": 2, "sample_count": 4,
            "module_sha256": hashlib.sha256(data).hexdigest(),
            "sample_manifest": Path(os.path.relpath(manifest, output.parent)).as_posix(),
            "sample_manifest_sha256": hashlib.sha256(manifest.read_bytes()).hexdigest(),
            "concept_approval_date": "2026-11-06",
            "presentation_policy": "Continuous Cells ambience; runtime uses the loop without the audition introduction; no dialogue timestamps or forced reading pace.",
            "audio_origin": "Original restrained Cells arrangement; unchanged piano melody/events/PCM and rare harp accents, reduced accompaniment, single envelope release. Shared CC0 VCSL recordings; no new samples, strings, organ, marimba, percussion, vocals or authenticated Sardinian recordings. Native Furnace YMZ280B.",
            "status": "full_cells_revision_pending_listening_approval_not_integrated"}


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output",type=Path)
    parser.add_argument("--proposal", action="store_true", help="write the separate sparser Cells revision")
    parser.add_argument("--replace-generated",action="store_true")
    args=parser.parse_args()
    if args.output.resolve() == ROOT / 'Audio/Cells/Cells.fur' and (args.proposal or args.output.exists()):
        parser.error("The approved Cells master is protected; use a separate candidate path")
    profile = args.output.parent / 'Cells_Track.json'
    if profile.exists() and not args.proposal:
        parser.error("A revision specification exists; select --proposal explicitly")
    if args.replace_generated and args.output.exists():
        current = hashlib.sha256(args.output.read_bytes()).hexdigest()
        guards = (profile, args.output.parent / 'Cells_Verification.json', args.output.parent / 'Approval.json')
        matching = [json.loads(path.read_text()) for path in guards if path.exists()]
        if (not any(item.get('module_sha256') == current for item in matching)
                or any('approved' in item.get('status', '') for item in matching)):
            parser.error("Refusing to overwrite an approved or manually edited master")
    if args.proposal and profile.exists() and not args.replace_generated:
        parser.error("Proposal specification already exists; explicit replacement required")
    data=proposal_data() if args.proposal else build_module(music=score(),speed=SPEED,title="Pietra e respiro - Celle",
        description="Tema originale delle Celle: piano essenziale, arpa rara, silenzi. "
                    "Campioni CC0 VCSL condivisi con prologo e menu. Candidato da approvare all'ascolto.")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target: target.write(data)
    if args.proposal:
        profile.write_text(json.dumps(proposal_spec(data, args.output), indent=2) + '\n')
    print(f"Created editable Cells candidate: {args.output}")


if __name__ == "__main__": main()
