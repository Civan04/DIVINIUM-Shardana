#!/usr/bin/env python3
"""Arena, Ordalia and common-battle themes, in native Furnace.

These are editable proposals, not imported Unity tracks or artistic approvals.
Never regenerate over a master edited by hand in Furnace.
"""

import argparse
import hashlib
import json
from pathlib import Path

from build_prologue import CHANNELS, EMPTY_ROW, build_module, note
from build_sound_studies import APPROVED_TUNING_CENTS, SAMPLES, bank


SPEEDS = {"Arena": 10, "Ordeal": 8, "Battle": 7}
TITLES = {"Arena": "La Concordia veglia - Arena",
          "Ordeal": "Il tributo e la pietra - Ordalia",
          "Battle": "Contro la corrente - Battaglie comuni"}
MODES = {"Arena": {"C", "D", "E", "F#", "G", "A", "B"},
         "Ordeal": {"E", "F#", "G", "A", "B", "C", "D"},
         "Battle": {"D", "E", "F", "G", "A", "B", "C"}}


ARENA_ROWS = 64
ARENA_NAMES = ("Tema organo e viole", "Organo basso", "Organo quinta", "Organo terza",
               "Archi di risposta", "Violoncelli", "Arpa rada", "Riserva")
ARENA_HARMONIES = ("ccgg", "cdeg", "cads", "ebad", "eadg", "cdeg", "cads", "aeds", "easc")
ARENA_CHORDS = {
    "c": ("C3", "G3", "E4", "G4"), "d": ("D3", "A3", "F#4", "A4"),
    "e": ("E3", "B3", "G4", "B4"), "g": ("G2", "D3", "B3", "D4"),
    "s": ("G2", "D3", "A3", "D4"), "a": ("A2", "E3", "C4", "E4"),
    "b": ("B2", "F#3", "D4", "F#4"),
}
ARENA_BARS = (
    # Four introductory bars, then A / B / A' / return, eight bars each.
    ((None,16),), ((None,16),), ((None,16),), ((None,16),),
    (("G4",4),("C5",4),("E5",4),("D5",4)),
    (("A4",8),("F#4",4),("E4",4)),
    (("G4",4),("B4",4),("E5",8)),
    (("D5",6),("B4",4),("G4",6)),
    (("E5",4),("D5",4),("C5",8)),
    (("A4",6),("G4",4),("E4",6)),
    (("D5",4),("C5",4),("B4",8)),
    (("A4",8),("G4",4),(None,4)),
    (("B4",6),("E5",4),("G5",6)),
    (("F#5",8),("D5",4),("B4",4)),
    (("E5",6),("C5",4),("A4",6)),
    (("F#5",4),("E5",4),("D5",8)),
    (("G5",8),("F#5",4),("E5",4)),
    (("E5",6),("D5",4),("C5",6)),
    (("A4",4),("D5",4),("F#5",4),("E5",4)),
    (("D5",8),("B4",4),("G4",4)),
    (("G4",4),("C5",4),("E5",8)),
    (("A4",8),("D5",4),("F#4",4)),
    (("E5",6),("D5",4),("B4",6)),
    (("D5",4),("B4",4),("G4",8)),
    (("G4",4),("C5",4),("E5",4),("D5",4)),
    (("C5",6),("A4",4),("E4",6)),
    (("A4",4),("D5",4),("F#4",4),("E4",4)),
    (("D5",8),("A4",4),("G4",4)),
    (("C5",8),("A4",4),("E4",4)),
    (("B4",6),("G4",4),("E4",6)),
    (("A4",4),("D5",4),("F#4",8)),
    (("D5",6),("B4",4),("A4",6)),
    (("G4",4),("B4",4),("E5",8)),
    (("C5",6),("A4",4),("E4",6)),
    (("D5",8),("B4",4),("G4",4)),
    (("G4",8),("C5",8)),
)


ORDEAL_ROWS = 64
ORDEAL_NAMES = ("Tema archi e organo", "Cello pulsazione", "Organo quinta", "Organo terza",
                "Basso pizzicato", "Pelle grave", "Pelle piccola", "Arpa di raccordo")
ORDEAL_HARMONIES = ("eebs", "ecgd", "eadb", "cagd", "eadb", "ecgd", "cadb", "eagd", "eabe")
ORDEAL_BARS = (
    ((None,8),("E4",8)), (("B3",8),("F#4",8)),
    (("G4",4),("F#4",4),("E4",8)), (("B4",8),("E5",8)),
    (("B4",4),("E5",4),("G5",4),("F#5",4)),
    (("E5",8),("D5",4),("B4",4)),
    (("C5",4),("E5",4),("G5",8)),
    (("F#5",8),("E5",4),("D5",4)),
    (("G5",6),("F#5",6),("E5",4)),
    (("E5",4),("D5",4),("C5",8)),
    (("D5",4),("F#5",4),("A4",4),("B4",4)),
    (("D5",8),("B4",4),("F#4",4)),
    # The public Arena motif returns in the quieter organ bridge.
    (("G4",4),("C5",4),("E5",4),("D5",4)),
    (("A4",8),("G4",4),("E4",4)),
    (("G4",4),("B4",4),("D5",8)),
    (("F#4",8),("E4",4),("D4",4)),
    (("G4",6),("B4",6),("E5",4)),
    (("D5",4),("C5",4),("A4",8)),
    (("F#4",4),("A4",4),("D5",4),("C5",4)),
    (("B4",8),("F#4",4),("B3",4)),
    (("B4",4),("E5",4),("G5",8)),
    (("F#5",4),("E5",4),("D5",4),("B4",4)),
    (("C5",6),("E5",6),("G5",4)),
    (("A4",4),("D5",4),("F#5",8)),
    (("G5",4),("F#5",4),("E5",4),("D5",4)),
    (("C5",8),("B4",4),("A4",4)),
    (("A4",4),("D5",4),("F#5",4),("E5",4)),
    (("D5",6),("B4",6),("F#4",4)),
    (("E5",4),("G5",4),("F#5",4),("E5",4)),
    (("C5",8),("A4",4),("E5",4)),
    (("G5",6),("F#5",6),("D5",4)),
    (("D5",4),("C5",4),("B4",8)),
    (("G5",8),("E5",4),("D5",4)),
    (("C5",6),("A4",6),("E5",4)),
    (("D5",4),("F#5",4),("B4",8)),
    (("F#5",8),("E5",8)),
)


def ordeal_score():
    music = [[[[*EMPTY_ROW] for _ in range(ORDEAL_ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    lead_levels = (60, 164, 172, 102, 110, 180, 184, 172, 160)
    strength = (.65, .90, .96, .80, .86, 1.0, 1.02, .96, .88)
    for phrase, c in enumerate(music):
        for ch, pan in enumerate((0xCF, 0xEF, 0xFC, 0xBF, 0xFF, 0xEF, 0xFA, 0xDF)):
            c[ch][0][4:] = [0x08, pan]
        bridge = phrase in (3, 4)
        cursor = 0
        for pitch, span in (event for bar in ORDEAL_BARS[phrase * 4:phrase * 4 + 4] for event in bar):
            if pitch:
                # At this tempo one row is shorter than the envelope release.
                duration = min(span - 2, 62 - cursor) if phrase == 8 else span - 2
                note(c[0], cursor, pitch, 0 if phrase == 0 or bridge else 1, lead_levels[phrase], duration)
            cursor += span
        if cursor != ORDEAL_ROWS:
            raise ValueError("Ordalia phrase must fill four complete bars")
        for bar, chord in enumerate(ORDEAL_HARMONIES[phrase]):
            start = bar * 16
            closing = phrase == 8 and bar == 3
            root, fifth, third, upper = ARENA_CHORDS[chord]
            note(c[1], start, root, 2, round(90 * strength[phrase]), 6)
            note(c[2], start, fifth, 0, round(30 * strength[phrase]), 14)
            if bridge or bar in (1, 3):
                note(c[3], start, third, 0, round(24 * strength[phrase]), 14)
            # Bowed and plucked bass alternate rather than doubling the same attack.
            if phrase > 0 or bar >= 2:
                note(c[4], start + 8, root, 4, round(100 * strength[phrase]), 2)
                note(c[4], start + 12, fifth, 4, round(76 * strength[phrase]), 2)
            for offset in ((0,) if closing else (0, 8)):
                note(c[5], start + offset, "C4", 5, round((48 if bridge else 64) * strength[phrase]), 4)
            taps = () if closing else (12,) if phrase == 0 or bridge else (4, 12)
            for offset in taps:
                note(c[6], start + offset, "C4", 6, round((30 if bridge else 38) * strength[phrase]), 3)
            if phrase in (0, 2, 4, 6, 8) and bar == 3:
                note(c[7], start + 8, third, 7, round(22 * strength[phrase]), 4)
    return music


def arena_score():
    music = [[[[*EMPTY_ROW] for _ in range(ARENA_ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    lead_levels = (0, 104, 108, 158, 164, 110, 114, 106, 96)
    strength = (.70, .90, .92, .88, .94, 1.0, 1.0, .90, .80)
    for phrase, c in enumerate(music):
        for ch, pan in enumerate((0xCF, 0xFF, 0xFC, 0xBF, 0xFC, 0xEF, 0xFA, 0xDF)):
            c[ch][0][4:] = [0x08, pan]
        cursor = 0
        for pitch, span in (event for bar in ARENA_BARS[phrase * 4:phrase * 4 + 4] for event in bar):
            if pitch:
                duration = min(span - 1, 62 - cursor) if phrase == 8 else span - 1
                note(c[0], cursor, pitch, 1 if phrase in (3, 4) else 0, lead_levels[phrase], duration)
            cursor += span
        if cursor != ARENA_ROWS:
            raise ValueError("Arena phrase must fill four complete bars")
        for bar, chord in enumerate(ARENA_HARMONIES[phrase]):
            start = bar * 16
            root, fifth, third, upper = ARENA_CHORDS[chord]
            in_strings = phrase in (3, 4)
            bass_in_cello = phrase in (2, 3, 4, 6, 8)
            if not bass_in_cello:
                note(c[1], start, root, 0, round(44 * strength[phrase]), 14)
            note(c[2], start, fifth, 0, round((30 if not in_strings else 26) * strength[phrase]), 14)
            if not in_strings or bar in (1, 3):
                note(c[3], start, third, 0, round(26 * strength[phrase]), 14)
            if (phrase == 0 and bar in (2, 3)) or (phrase > 0 and bar in (1, 3)):
                note(c[4], start + 1, upper, 1, round((54 if in_strings else 45) * strength[phrase]), 13)
            if bass_in_cello:
                note(c[5], start, root, 2, round(64 * strength[phrase]), 14)
            harp_bar = 2 if phrase in (0, 7) else 3 if phrase in (3, 4, 8) else 1
            if bar == harp_bar:
                note(c[6], start + (8 if phrase == 8 else 10), third, 7,
                     round(25 * strength[phrase]), 4)
    # All final releases finish inside the phrase; no global fade disguises the loop.
    return music


BATTLE_ROWS = 64
BATTLE_NAMES = ("Tema flauto e viole", "Archi aperti", "Basso in movimento", "Arpa risposta",
                "Arpa levare", "Cello sostegno", "Pelle grave", "Pelle piccola")
BATTLE_CHORDS = {
    "d": ("D3", "A3", "F4", "A4"), "g": ("G2", "D3", "B3", "D4"),
    "c": ("C3", "G3", "E4", "G4"), "a": ("A2", "E3", "C4", "E4"),
    "f": ("F3", "C4", "A4", "C5"), "e": ("E3", "B3", "G4", "B4"),
    "s": ("A2", "E3", "G4", "B4"),
}
BATTLE_HARMONIES = ("ddgs", "dgca", "fgds", "fcgd", "egas", "dgfa", "dcgs", "fgdc", "fgas")
BATTLE_BARS = (
    ((None,16),), ((None,8),("A4",4),("C5",4)),
    (("D5",6),("F5",6),("E5",4)), (("G5",8),("E5",4),(None,4)),
    # A: a short hook, then a rising answer rather than repeated single notes.
    (("D5",4),("A4",4),("C5",4),("D5",4)),
    (("E5",4),("G5",4),("F5",4),("D5",4)),
    (("E5",6),("G5",4),("C5",6)),
    (("E5",4),("D5",4),("C5",8)),
    (("F5",4),("A5",4),("G5",4),("F5",4)),
    (("G5",6),("E5",4),("D5",6)),
    (("F5",4),("E5",4),("D5",4),("A4",4)),
    (("B4",4),("D5",4),("E5",8)),
    # B: longer string phrases leave room for the rhythmic accompaniment.
    (("A5",8),("G5",4),("F5",4)),
    (("G5",6),("E5",6),("C5",4)),
    (("B4",4),("D5",4),("G5",8)),
    (("F5",8),("E5",4),("D5",4)),
    (("G5",6),("B4",4),("E5",6)),
    (("E5",4),("G5",4),("A5",4),("G5",4)),
    (("E5",6),("C5",6),("A4",4)),
    (("B4",4),("D5",4),("E5",4),(None,4)),
    # A': the hook returns, with a different second half and accompaniment.
    (("D5",4),("A4",4),("C5",4),("D5",4)),
    (("G5",6),("F5",4),("E5",6)),
    (("F5",4),("A5",4),("G5",8)),
    (("E5",6),("C5",4),("A4",6)),
    (("F5",4),("E5",4),("D5",4),("F5",4)),
    (("G5",8),("E5",4),("C5",4)),
    (("D5",4),("G5",4),("F5",4),("D5",4)),
    (("E5",6),("B4",6),("A4",4)),
    # Return: keep the suspended dominant; this is not a victory cue.
    (("F5",6),("A5",4),("G5",6)),
    (("B4",4),("D5",4),("G5",8)),
    (("F5",4),("E5",4),("D5",8)),
    (("E5",8),("G5",4),("C5",4)),
    (("F5",4),("A5",4),("G5",4),("E5",4)),
    (("D5",6),("B4",4),("G4",6)),
    (("C5",6),("E5",6),("D5",4)),
    (("B4",8),("A4",8)),
)


def battle_score():
    music = [[[[*EMPTY_ROW] for _ in range(BATTLE_ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    strength = (.80, .96, 1.0, .90, .94, 1.02, 1.04, .98, .94)
    for phrase, c in enumerate(music):
        for ch, pan in enumerate((0xCF, 0xFC, 0xEF, 0xBF, 0xFB, 0xDF, 0xEF, 0xFA)):
            c[ch][0][4:] = [0x08, pan]
        strings = phrase in (3, 4, 7)
        cursor = 0
        for pitch, span in (event for bar in BATTLE_BARS[phrase * 4:phrase * 4 + 4] for event in bar):
            if pitch:
                note(c[0], cursor, pitch, 1 if strings else 3,
                     round((174 if strings else 84) * strength[phrase]), span - 2)
            cursor += span
        if cursor != BATTLE_ROWS:
            raise ValueError("Battle phrase must fill four complete bars")
        for bar, chord in enumerate(BATTLE_HARMONIES[phrase]):
            start = bar * 16
            closing = phrase == 8 and bar == 3
            root, fifth, third, upper = BATTLE_CHORDS[chord]
            note(c[1], start, third if strings else upper, 1,
                 round((44 if strings else 52) * strength[phrase]), 14)
            bass_steps = ((0, root), (6, fifth), (12, root)) if bar % 2 == 0 else (
                (0, root), (4, fifth), (8, root), (12, fifth))
            for offset, pitch in bass_steps:
                note(c[2], start + offset, pitch, 4,
                     round((80 if offset in (0, 8) else 66) * strength[phrase]), 2)
            for offset, pitch in ((2, third), (10, upper)):
                if not closing or offset == 2:
                    note(c[3], start + offset, pitch, 7, round(28 * strength[phrase]), 4)
            if bar in (1, 3) and not closing and phrase not in (3, 4):
                note(c[4], start + 6, fifth, 7, round(22 * strength[phrase]), 4)
            if bar in (0, 2):
                note(c[5], start, root, 2, round(48 * strength[phrase]), 6)
            for offset in ((0, 8) if closing else (0, 6, 10)):
                note(c[6], start + offset, "C4", 5,
                     round((62 if offset == 0 else 42) * strength[phrase]), 2)
            for offset in ((4,) if closing else (4, 12)):
                note(c[7], start + offset, "C4", 6, round(40 * strength[phrase]), 2)
    return music


def score(cue):
    builders = {"Arena": arena_score, "Ordeal": ordeal_score, "Battle": battle_score}
    if cue not in builders:
        raise ValueError("Unknown musical cue")
    return builders[cue]()


def module_data(cue):
    if cue == "Battle":
        return build_module(music=score(cue), speed=SPEEDS[cue],
                            bank=bank(tuning_cents=APPROVED_TUNING_CENTS),
                            pattern_rows=BATTLE_ROWS, names=BATTLE_NAMES, highlights=(4, 16),
                            title=TITLES[cue],
                            description="Tema comune originale in 4/4: flauto, archi, arpa, basso mobile e pelli. "
                                        "Re dorico, nessun piano, organo o voce. "
                                        "Proposta completa da approvare, non importata in Unity.",
                            opening_note="Quattro battute d'ingresso ritmato; 0B01 ripete il tema di 32 battute.",
                            loop_note="0B00: 32 battute in 4/4, tema/archi/ripresa/rientro senza fanfara.")
    if cue == "Ordeal":
        return build_module(music=score(cue), speed=SPEEDS[cue],
                            bank=bank(tuning_cents=APPROVED_TUNING_CENTS),
                            pattern_rows=ORDEAL_ROWS, names=ORDEAL_NAMES, highlights=(4, 16),
                            title=TITLES[cue],
                            description="Tema Ordalia originale in 4/4: archi, organo, basso pizzicato e pelli. "
                                        "Motivo della cerimonia trasformato, nessun piano o voce. "
                                        "Proposta completa da approvare, non importata in Unity.",
                            opening_note="Quattro battute di avvicinamento; 0B01 ripete il tema di 32 battute.",
                            loop_note="0B00: 32 battute in 4/4, tensione/Arena/ripresa/rientro. Non e una vittoria.")
    if cue == "Arena":
        return build_module(music=score(cue), speed=SPEEDS[cue],
                            bank=bank(tuning_cents=APPROVED_TUNING_CENTS),
                            pattern_rows=ARENA_ROWS, names=ARENA_NAMES, highlights=(4, 16),
                            title=TITLES[cue],
                            description="Tema Arena originale in 4/4: organo quieto, archi e arpa rada. "
                                        "Studio angelico sviluppato in 32 battute, senza piano o voce. "
                                        "Proposta completa da approvare, non importata in Unity.",
                            opening_note="Quattro battute introduttive; 0B01 ripete il tema di 32 battute.",
                            loop_note="0B00: 32 battute in 4/4, A/B/A'/ritorno. Campioni inclusi.")
    raise ValueError("Unknown musical cue")


def track_spec(cue, data):
    origins = {
        "Arena": "Original full Arena score; quiet organ, strings and sparse harp from CC0 VCSL/VSCO-2-CE. ",
        "Ordeal": "Original full Ordalia score; strings, quiet organ, pizzicato and frame drums from CC0 VCSL/VSCO-2-CE. ",
        "Battle": "Original full common-battle score; recorder, strings, harp, moving pizzicato bass and frame drums from CC0 VCSL/VSCO-2-CE. ",
    }
    return {"stem": cue, "title": TITLES[cue], "speed": SPEEDS[cue],
            "pattern_rows": {"Arena": ARENA_ROWS, "Ordeal": ORDEAL_ROWS, "Battle": BATTLE_ROWS}[cue],
            "quarter_rows": 4, "time_signature": "4/4",
            "bar_rows": 16, "instrument_count": 8, "sample_count": 9,
            "module_sha256": hashlib.sha256(data).hexdigest(),
            "sample_manifest": "../Studies/Samples/Sources.json",
            "sample_manifest_sha256": hashlib.sha256((SAMPLES / "Sources.json").read_bytes()).hexdigest(),
            "sample_tuning_cents": APPROVED_TUNING_CENTS,
            "audio_origin": origins[cue] + "Approved relative tuning, no piano, vocals or claimed authentic Sardinian recordings. Native Furnace YMZ280B.",
            "status": "full_candidate_pending_listening_approval_not_integrated"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("cue", choices=SPEEDS)
    parser.add_argument("output", type=Path)
    parser.add_argument("--replace-generated", action="store_true",
                        help="only replace an untouched generated candidate, never a manual master")
    args = parser.parse_args()
    data = module_data(args.cue)
    profile = args.output.parent / (args.cue + "_Track.json")
    if args.replace_generated and args.output.exists():
        current = hashlib.sha256(args.output.read_bytes()).hexdigest()
        guards = (profile, args.output.parent / (args.cue + "_Verification.json"))
        if not any(p.exists() and json.loads(p.read_text()).get("module_sha256") == current for p in guards):
            parser.error("master has no matching generated hash; refusing to overwrite manual work")
    if profile.exists() and not args.replace_generated:
        parser.error("Track specification already exists; refusing an implicit overwrite")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target:
        target.write(data)
    profile.write_text(json.dumps(track_spec(args.cue, data), indent=2) + "\n")
    print("Created editable candidate:", args.output)


if __name__ == "__main__":
    main()
