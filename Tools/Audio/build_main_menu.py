#!/usr/bin/env python3
"""Original menu candidate, sharing the approved instruments, not the prologue melody."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import build_prologue as prologue
import build_sound_studies as studies
from build_prologue import EMPTY_ROW, ROWS, CHANNELS, note, build_module

SPEED = 10
ROOT = Path(__file__).resolve().parents[2]
PROPOSAL_ROWS = 72
PROPOSAL_NAMES = ("Motivo condiviso", "Fondamentale", "Orizzonte", "Voce interna",
                  "Arpa in movimento", "Risposta", "Pizzicato", "Pelle discreta")
PROPOSAL_CHORDS = {
    "d": ("D3", "A3", "F4", "A4"), "f": ("F3", "C4", "A4", "C5"),
    "c": ("C3", "G3", "E4", "G4"), "g": ("G2", "D3", "B3", "D4"),
    "a": ("A2", "E3", "C4", "E4"), "s": ("A2", "E3", "G3", "B3"),
    "b": ("Bb2", "F3", "D4", "F4"), "m": ("G2", "D3", "Bb3", "D4"),
    "e": ("Eb3", "Bb3", "G4", "Bb4"),
}
PROPOSAL_HARMONIES = ("ddfgad", "dffgda", "cgadga", "dfcgda", "gfcgad",
                       "dbmcba", "ebmcas", "dffgda", "fgcgss")
PROPOSAL_SECTIONS = ("Introduzione", "Vicinanza", "Vicinanza", "Grandezza", "Grandezza",
                      "Ambiguita", "Ambiguita", "Legame", "Legame")
PROPOSAL_BARS = (
    (("D4",8),("A3",4)), ((None,12),), (("F4",6),("E4",6)),
    (("D4",8),(None,4)), (("G4",6),("E4",6)), (("A4",8),(None,4)),
    # The first eight pitches preserve the earlier menu's recognizable opening.
    (("D5",8),("A4",4)), (("F5",6),("E5",6)), (("D5",4),("G5",8)),
    (("F5",6),("E5",6)), (("D5",8),(None,4)), (("A4",6),("C5",6)),
    (("C5",8),("D5",4)), (("E5",6),("G5",6)), (("E5",4),("D5",8)),
    (("C5",6),("A4",6)), (("C5",8),("D5",4)), (("E5",6),(None,6)),
    (("D5",8),("A4",4)), (("F5",6),("E5",6)), (("D5",4),("G5",8)),
    (("F5",6),("E5",6)), (("D5",8),("C5",4)), (("A4",6),("B4",6)),
    (("G5",6),("A5",6)), (("F5",8),("E5",4)), (("D5",6),("F5",6)),
    (("E5",4),("C5",8)), (("B4",6),("D5",6)), (("E5",8),(None,4)),
    # The same gesture moves into the cello register, not an unrelated villain theme.
    (("D4",8),("A3",4)), (("F4",6),("E4",6)), (("D4",4),("G4",8)),
    (("F4",6),("E4",6)), (("D4",8),("Eb4",4)), (("A3",6),("C4",6)),
    (("Eb4",8),("D4",4)), (("F4",6),("Eb4",6)), (("D4",8),("Bb3",4)),
    (("C4",6),("G4",6)), (("A3",8),("C4",4)), (("B3",6),("E4",6)),
    (("D5",8),("A4",4)), (("F5",6),("E5",6)), (("D5",4),("G5",8)),
    (("F5",6),("E5",6)), (("D5",8),("C5",4)), (("A4",6),("D5",6)),
    (("F5",6),("A5",6)), (("G5",8),("E5",4)), (("D5",6),("C5",6)),
    (("B4",6),("G4",6)), (("E5",8),("D5",4)), (("A4",8),(None,4)),
)


def proposal_bank():
    patches, recordings = studies.bank(tuning_cents=studies.APPROVED_TUNING_CENTS)
    # Reuse original PCM/sample headers; only the piano's keymap points to its new slots.
    piano = studies.patch("Piano condiviso CC0", 10, [235, 255],
                          lambda key: 9 if key < 42 else 10 if key < 54 else 11)
    return ([piano, patches[7], patches[1], patches[2], patches[0], patches[4], patches[3], patches[5]],
            recordings + prologue.samples()[:3])


def proposal_score():
    music = [[[[*EMPTY_ROW] for _ in range(PROPOSAL_ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    lead_instruments = (0, 0, 0, 2, 2, 3, 3, 0, 0)
    lead_levels = (112, 142, 136, 238, 246, 200, 204, 146, 140)
    strength = (.72, .88, .90, .94, 1.0, .90, .94, 1.0, .94)
    for phrase, c in enumerate(music):
        for ch, pan in enumerate((0xCF, 0xEF, 0xFC, 0xBF, 0xFA, 0xDF, 0xEF, 0xFA)):
            c[ch][0][4:] = [0x08, pan]
        cursor = 0
        for pitch, span in (event for bar in PROPOSAL_BARS[phrase * 6:phrase * 6 + 6] for event in bar):
            if pitch:
                note(c[0], cursor, pitch, lead_instruments[phrase], lead_levels[phrase], span - 1)
            cursor += span
        if cursor != PROPOSAL_ROWS:
            raise ValueError("Menu phrase must fill six complete bars")
        for bar, chord in enumerate(PROPOSAL_HARMONIES[phrase]):
            start = bar * 12
            root, fifth, third, upper = PROPOSAL_CHORDS[chord]
            broad = phrase in (3, 4)
            uncertain = phrase in (5, 6)
            reunion = phrase in (7, 8)
            closing = phrase == 8 and bar == 5
            note(c[1], start, root, 0 if phrase < 3 else 3,
                 round((45 if phrase < 3 else 84 if broad else 62) * strength[phrase]), 8)
            if broad:
                note(c[2], start, fifth, 4, round(42 * strength[phrase]), 10)
                note(c[3], start, third, 2, round(110 * strength[phrase]), 10)
            elif uncertain:
                note(c[2], start, upper, 2, round(48 * strength[phrase]), 10)
                if bar % 2 == 0:
                    note(c[3], start, fifth, 4, round(18 * strength[phrase]), 10)
            elif reunion:
                note(c[2], start, upper, 2, round(66 * strength[phrase]), 10)
                if bar % 2 == 0:
                    note(c[3], start + 2, third, 1, round(24 * strength[phrase]), 4)
            else:
                note(c[2], start + 2, fifth, 1, round(24 * strength[phrase]), 5)
                if bar % 2 == 0:
                    note(c[3], start + 4, third, 1, round(20 * strength[phrase]), 4)
            if not closing:
                note(c[4], start + 6, fifth if uncertain else upper, 1,
                     round(25 * strength[phrase]), 4)
            if phrase in (0, 1, 2) and bar == 5:
                note(c[5], start + 6, upper, 6, round(28 * strength[phrase]), 4)
            elif broad and bar in (2, 5):
                note(c[5], start + 6, third, 0, round(48 * strength[phrase]), 4)
            elif uncertain and bar in (1, 3, 5):
                note(c[5], start + 1, third, 2, round(50 * strength[phrase]), 8)
            elif reunion and bar % 2 == 1:
                note(c[5], start + 4, third, 6, round(28 * strength[phrase]), 6)
            if phrase > 0 and not closing and (bar % 2 == 1 or reunion):
                note(c[6], start + 6, fifth, 5, round(32 * strength[phrase]), 3)
            if (broad or reunion) and bar % 2 == 0:
                note(c[7], start + 6, "C4", 7, round(20 * strength[phrase]), 3)
    return music


def proposal_data():
    return build_module(music=proposal_score(), speed=SPEED, bank=proposal_bank(),
                        pattern_rows=PROPOSAL_ROWS, names=PROPOSAL_NAMES, highlights=(2, 12),
                        title="La soglia del mare - Legami",
                        description="Un motivo condiviso: vicinanza, grandezza, ambiguita e legame. "
                                    "Piano/archi/arpa, organo quieto e accenti radi; nessuna natura equivale al bene o al male. "
                                    "Direzione approvata, brano da ascoltare; non sostituisce ancora il menu Unity.",
                        opening_note="Sei battute introduttive; 0B01 ripete il tema di 48 battute.",
                        loop_note="0B00: 6/8, quattro colori della stessa melodia, non tre temi di fazione.")


def proposal_spec(data, output):
    primary = studies.SAMPLES / 'Sources.json'
    piano = prologue.SAMPLE_DIR / 'Sources.json'
    relative = lambda path: Path(os.path.relpath(path, output.parent)).as_posix()
    return {"stem": "MainMenu", "title": "La soglia del mare - Legami", "speed": SPEED,
            "pattern_rows": PROPOSAL_ROWS, "quarter_rows": 4, "bar_rows": 12, "time_signature": "6/8",
            "instrument_count": 8, "sample_count": 12,
            "module_sha256": hashlib.sha256(data).hexdigest(),
            "sample_manifest": relative(primary), "sample_manifest_sha256": hashlib.sha256(primary.read_bytes()).hexdigest(),
            "additional_sample_manifests": [{"path": relative(piano), "sha256": hashlib.sha256(piano.read_bytes()).hexdigest()}],
            "sample_tuning_cents": studies.APPROVED_TUNING_CENTS,
            "concept_approval_date": "2026-11-06",
            "sections": [{"name": name, "start_seconds": start, "duration_seconds": 24}
                         for name, start in (("Vicinanza", 12), ("Grandezza", 36), ("Ambiguita", 60), ("Legame", 84))],
            "audio_origin": "Original revised menu score; shared VCSL/VSCO-2-CE CC0 piano, strings, harp, recorder, quiet organ, pizzicato and sparse frame drum. No vocals or authenticated Sardinian recordings. Native Furnace YMZ280B.",
            "status": "full_menu_revision_pending_listening_approval_not_integrated"}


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
    parser.add_argument("--proposal", action="store_true", help="write the separate shared-motif revision")
    parser.add_argument("--replace-generated", action="store_true")
    args = parser.parse_args()
    if args.proposal and args.output.resolve() == ROOT / 'Audio/MainMenu/MainMenu.fur':
        parser.error("The approved menu master is protected; use the separate Proposal folder")
    profile = args.output.parent / 'MainMenu_Track.json'
    if profile.exists() and not args.proposal:
        parser.error("A revision specification exists; select --proposal explicitly")
    if args.replace_generated and args.output.exists():
        current = hashlib.sha256(args.output.read_bytes()).hexdigest()
        guards = (profile, args.output.parent / 'MainMenu_Verification.json')
        matching = [json.loads(path.read_text()) for path in guards if path.exists()]
        if (not any(item.get('module_sha256') == current for item in matching)
                or any('approved' in item.get('status', '') for item in matching)):
            parser.error("Refusing to overwrite an approved or manually edited master")
    if args.proposal and profile.exists() and not args.replace_generated:
        parser.error("Proposal specification already exists; explicit replacement required")
    data = proposal_data() if args.proposal else build_module(music=score(), speed=SPEED, title="La soglia del mare - menu principale",
                        description="Tema menu originale in 6/8, Re dorico/minore. Piano, arpa e marimba "
                        "CC0 VCSL condivisi col prologo; nessun campanaccio, drone o percussione secca. "
                        "Candidato da approvare all'ascolto, non trascrizione di musica esistente.")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target: target.write(data)
    if args.proposal:
        profile.write_text(json.dumps(proposal_spec(data, args.output), indent=2) + '\n')
    print(f"Created editable menu candidate: {args.output}")


if __name__ == "__main__":
    main()
