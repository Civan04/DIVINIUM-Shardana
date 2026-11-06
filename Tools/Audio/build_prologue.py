#!/usr/bin/env python3
"""Original melodic prologue, as an editable sample-based Furnace module.

Format 127 follows Furnace's papers/format.md and papers/newIns.md. Actual
playback/rendering is performed by Furnace's YMZ280B PCM engine. This authoring
tool is not a Unity dependency. Never regenerate over a hand-edited master.
"""

import argparse
import hashlib
import json
import os
from pathlib import Path
import struct
import wave


VERSION = 127
ROWS = 48
CHANNELS = 8
SPEED = 12
TICK_HZ = 60
LOOP_PATTERNS = 8
INTRO_PATTERNS = 1
CHANNEL_NAMES = ("Tema piano", "Fondamentale", "Quinta", "Voce interna",
                 "Risposta piano", "Arpa", "Riserva", "Marimba")
EMPTY_ROW = (0, 0, -1, -1, -1, -1)
ROOT = Path(__file__).resolve().parents[2]
SAMPLE_DIR = ROOT / "Audio/Prologue/Samples"
SAMPLE_NAMES = ("piano_c3", "piano_c4", "piano_c5", "harp_c4", "marimba_b3")
HARMONIES = {
    "d": ("D3","A3","D4","F4"), "c": ("C3","G3","D4","E4"),
    "b": ("Bb2","F3","A3","D4"), "a": ("A2","E3","G3","D4"),
    "g": ("G2","D3","Bb3","D4"), "f": ("F3","C4","E4","A4"),
}
PROGRESSION = ("ddba", "dcba", "bgda", "dfcb", "gbad", "bgca", "fgba", "dcba", "bgad")
PROPOSAL_NAMES = ("Piano memoria", "Cello respiro", "Arpa fondale", "Arpa risposta",
                  "Viole lontane", "Arpa radice", "Riserva", "Riserva")


def cstring(value):
    return value.encode("utf-8") + b"\0"


def block(tag, payload):
    return tag.encode("ascii") + struct.pack("<I", len(payload)) + payload


def feature(tag, payload):
    return tag.encode("ascii") + struct.pack("<H", len(payload)) + payload


def pitch(name):
    offset = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]]
    octave = int(name[-1])
    if len(name) == 3:
        offset += {"b": -1, "#": 1}[name[1]]
    return (offset, octave) if offset else (12, octave - 1)


def number(name):
    key, octave = pitch(name)
    return octave * 12 + key


def note(pattern, row, name, ins, volume, duration):
    if not 0 <= row < row + duration < len(pattern) or not 0 <= volume <= 255:
        raise ValueError("note, release or volume outside pattern range")
    if any(event[:2] != [0, 0] for event in pattern[row:row + duration + 1]):
        raise ValueError("overlapping note/release")
    held = False
    for event in pattern[:row]:
        if 1 <= event[0] <= 12:
            held = True
        elif event[0] in (100, 101):
            held = False
    if held:
        raise ValueError("new note starts inside a held note")
    pattern[row][:4] = [*pitch(name), ins, volume]
    # PCM envelopes release smoothly; hard OFF would cut the waveform.
    pattern[row + duration][:2] = [101, 0]


def instrument(name, sample_index, piano=False):
    attack = [235, 255]
    release = [240, 215, 180, 140, 100, 65, 36, 16, 4, 0]
    values = attack + release
    sustain = len(attack) - 1
    # No loop: retain the sustain point, then release once and remain at zero.
    macro = (struct.pack("<H", 8)
             + bytes((0, len(values), 255, sustain, 0, 0, 0, 1))
             + bytes(values) + bytes([255]))
    sm = struct.pack("<HBB", sample_index, 3 if piano else 2, 0)
    if piano:
        for key in range(120):
            sample = 0 if key < 42 else 1 if key < 54 else 2
            sm += struct.pack("<HH", key, sample)
    return block("INS2", struct.pack("<HH", VERSION, 41)
                 + feature("NA", cstring(name)) + feature("SM", sm)
                 + feature("MA", macro) + feature("EN", b""))


def instruments():
    return [instrument("Pianoforte Kawai - CC0", 1, piano=True),
            instrument("Arpa folk - CC0", 3),
            instrument("Marimba morbida - CC0", 4)]


def samples(directory=SAMPLE_DIR):
    manifest = json.loads((directory / "Sources.json").read_text())
    entries = {entry["file"]: entry for entry in manifest["samples"]}
    result = []
    for name in SAMPLE_NAMES:
        path = directory / f"{name}.wav"
        entry = entries[path.name]
        if hashlib.sha256(path.read_bytes()).hexdigest() != entry["prepared_sha256"]:
            raise ValueError(f"Prepared sample differs from its provenance: {path}")
        with wave.open(str(path)) as source:
            if source.getparams()[:3] != (1, 2, 22050):
                raise ValueError(f"Unexpected sample format: {path}")
            frames = source.getnframes()
            pcm = source.readframes(frames)
        center_rate = round(22050 * 2 ** ((48 - number(entry["root_note"])) / 12))
        payload = (cstring(name) + struct.pack("<III4Bii", frames, 22050, center_rate,
                                             16, 0, 0, 0, -1, -1)
                   + bytes([255] * 16) + pcm)
        result.append(block("SMP2", payload))
    return result


def score():
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    # Each bar has twelve rows: six eighth notes, two rows per eighth.
    themes = (
        (),
        (("A4",6),("D5",4),("E5",2),("F5",6),("E5",4),("D5",2),
         ("C5",6),("A4",6),("Bb4",4),("A4",4),("G4",4)),
        (("F4",4),("G4",2),("A4",6),("C5",4),("D5",2),("E5",6),
         ("D5",8),("C5",4),("A4",8),(None,4)),
        (("A4",6),("D5",4),("E5",2),("F5",6),("G5",2),("A5",4),
         ("G5",6),("F5",4),("E5",2),("D5",8),(None,4)),
        (("F5",6),("E5",4),("D5",2),("C5",6),("A4",4),("G4",2),
         ("Bb4",4),("C5",2),("D5",6),("E5",6),("D5",6)),
        (("F5",4),("A5",4),("G5",4),("F5",6),("E5",4),("D5",2),
         ("C5",4),("E5",4),("G5",4),("F5",6),("E5",2),("D5",4)),
        (("A4",6),("C5",2),("D5",4),("F5",6),("E5",4),("D5",2),
         ("C5",4),("Bb4",4),("A4",4),("G4",6),("E4",6)),
        (("A4",6),("D5",4),("E5",2),("F5",6),("E5",4),("D5",2),
         ("C5",6),("A4",6),("Bb4",4),("A4",4),("G4",4)),
        (("F4",4),("G4",2),("A4",6),("C5",4),("D5",2),("E5",6),
         ("D5",8),("A4",4),("D5",6),(None,6)),
    )
    for index, channels in enumerate(music):
        strength = (0.78, 0.88, 0.91, 1.0, 0.98, 1.04, 0.96, 0.87, 0.79)[index]
        for channel, pan in enumerate((0xAF, 0xFF, 0xFC, 0xBF, 0xCF, 0xFA, 0xFF, 0xDF)):
            channels[channel][0][4:] = [0x08, pan]
        cursor = 0
        for event_index, (name, span) in enumerate(themes[index]):
            if name:
                velocity = round((184 + (6, -4, 0, 3)[event_index % 4]) * strength)
                note(channels[0], cursor, name, 0, velocity, span - 1)
            cursor += span
        if index and cursor != ROWS:
            raise ValueError("Melody does not fill four bars of 6/8")
        for bar, harmony in enumerate(PROGRESSION[index]):
            root, fifth, inner, upper = HARMONIES[harmony]
            start = bar * 12
            closing = index == 8 and bar == 3
            note(channels[1], start, root, 0, round(78 * strength), 7 if closing else 10)
            note(channels[2], start + 2, fifth, 0, round(79 * strength), 6)
            note(channels[3], start + 4, inner, 0, round(67 * strength), 6)
            if not closing:
                note(channels[4], start + 6, upper, 0, round(65 * strength), 5)
            if index in (2, 3, 4, 5, 6, 7) and bar in (0, 2):
                note(channels[5], start + 1, inner, 1, round(30 * strength), 6)
        mallet_rows = {0: 30, 1: 18, 3: 40, 4: 8, 5: 30, 7: 12, 8: 24}
        if index in mallet_rows:
            row = mallet_rows[index]
            root = HARMONIES[PROGRESSION[index][row // 12]][0]
            mallet = root[:-1] + str(int(root[-1]) + 1)
            note(channels[7], row, mallet, 2, round(38 * strength), 5)
    return music


def proposal_bank():
    # Keep the shared writer independent of the study bank during module import.
    import build_sound_studies as studies
    _, recorded = studies.bank(tuning_cents=studies.APPROVED_TUNING_CENTS)
    patches = [instruments()[0],
               studies.patch("Arpa lontana CC0", 3, [235]),
               studies.patch("Viole lontane CC0", 5, [15, 40, 75, 115, 155, 185, 205, 220]),
               studies.patch("Cello respiro CC0", 4, [20, 55, 100, 150, 190, 220])]
    return patches, samples()[:3] + [recorded[8], recorded[3], recorded[4]]


def proposal_score():
    original = score()
    music = [[[[*EMPTY_ROW] for _ in range(ROWS)] for _ in range(CHANNELS)] for _ in range(9)]
    strength = (.68, .90, .86, .94, .92, 1.0, .94, .88, .82)
    for index, channels in enumerate(music):
        # Preserve every lead event, including timing, dynamics and panning.
        channels[0] = [row[:] for row in original[index][0]]
        for channel, pan in enumerate((0xAF, 0xEF, 0xFC, 0xBF, 0xFA, 0xDF, 0xFF, 0xDF)):
            if channel > 0: channels[channel][0][4:] = [0x08, pan]
        for bar, harmony in enumerate(PROGRESSION[index]):
            root, fifth, inner, upper = HARMONIES[harmony]
            start = bar * 12
            closing = index == 8 and bar == 3
            if bar % 2 == 0:
                note(channels[1], start, root, 3, round(54 * strength[index]), 8)
            else:
                note(channels[5], start, root, 1, round(38 * strength[index]), 5)
            note(channels[2], start + 2, fifth, 1, round(44 * strength[index]), 6)
            if not closing:
                note(channels[3], start + 7, upper, 1, round(32 * strength[index]), 4)
            if bar % 2 == 1 and (index > 0 or bar == 3):
                note(channels[4], start, inner, 2, round(84 * strength[index]), 9)
    return music


def proposal_data():
    return build_module(music=proposal_score(), speed=SPEED, bank=proposal_bank(), names=PROPOSAL_NAMES,
                        title="Memorie nella pietra - Prologo",
                        description="Revisione mitica e sospesa: melodia del piano preservata, arpa e archi radi. "
                                    "Nessun organo, marimba, percussione o voce; rilascio singolo degli strumenti. "
                                    "Una traccia per dodici tavole, indipendente dalla lettura. Da approvare all'ascolto.",
                        opening_note="Quattro battute introduttive; 0B01 ripete le 32 battute senza sincronizzare le tavole.",
                        loop_note="0B00: unico tema continuo, lettura manuale/auto indipendente dalla musica.")


def proposal_spec(data, output):
    import build_sound_studies as studies
    primary, strings = SAMPLE_DIR / 'Sources.json', studies.SAMPLES / 'Sources.json'
    relative = lambda path: Path(os.path.relpath(path, output.parent)).as_posix()
    tuning = {name: value for name, value in studies.APPROVED_TUNING_CENTS.items()
              if name in ('harp_c4.wav', 'cello_d3.wav', 'viola_c5.wav')}
    return {"stem": "Prologue", "title": "Memorie nella pietra - Prologo", "speed": SPEED,
            "pattern_rows": ROWS, "quarter_rows": 4, "bar_rows": 12, "time_signature": "6/8",
            "instrument_count": 4, "sample_count": 6,
            "module_sha256": hashlib.sha256(data).hexdigest(),
            "sample_manifest": relative(primary), "sample_manifest_sha256": hashlib.sha256(primary.read_bytes()).hexdigest(),
            "additional_sample_manifests": [{"path": relative(strings), "sha256": hashlib.sha256(strings.read_bytes()).hexdigest()}],
            "sample_tuning_cents": tuning, "concept_approval_date": "2026-11-06",
            "presentation_policy": "One continuous cue for all twelve slides; no slide timestamps, forced reading tempo or per-slide restart.",
            "audio_origin": "Original revised prologue arrangement; unchanged piano melody/events/PCM, shared CC0 VCSL/VSCO-2-CE harp and sparse strings. No vocals, organ, percussion, marimba or authenticated Sardinian recordings. Native Furnace YMZ280B.",
            "status": "full_prologue_revision_pending_listening_approval_not_integrated"}


def order_table(length):
    return bytes(range(length)) * CHANNELS


def channel_metadata(names=CHANNEL_NAMES):
    return (bytes([1] * CHANNELS * 2) + bytes(CHANNELS)
            + b"".join(cstring(name) for name in names)
            + b"".join(cstring(name[:3]) for name in names))


def timing(length, speed=SPEED, rows=ROWS, highlights=(2, 12)):
    return struct.pack("<BBBBfHHBB", 0, speed, speed, 1, TICK_HZ, rows, length, *highlights)


def pattern_block(rows, channel, index, subsong, names=CHANNEL_NAMES):
    payload = struct.pack("<HHHH", channel, index, subsong, 0)
    payload += b"".join(struct.pack("<6h", *row) for row in rows)
    return block("PATR", payload + cstring(f"{index:02d} {names[channel]}"))


def build_module(directory=SAMPLE_DIR, *, music=None, speed=SPEED,
                 title="Memorie nella pietra - tema del prologo", description=None,
                 bank=None, pattern_rows=ROWS, names=CHANNEL_NAMES, loop_note=None,
                 opening_note=None, highlights=(2, 12)):
    patches, recordings = (instruments(), samples(directory)) if bank is None else bank
    music = score() if music is None else music
    if len(music) != LOOP_PATTERNS + INTRO_PATTERNS or not 1 <= speed <= 255:
        raise ValueError("Expected an intro and eight complete loop patterns with valid speed")
    if (not 1 <= pattern_rows <= 256 or len(names) != CHANNELS
            or any(len(channels) != CHANNELS or any(len(rows) != pattern_rows for rows in channels)
                   for channels in music)):
        raise ValueError("Invalid pattern dimensions or channel names")
    all_patterns = []
    for subsong, source in enumerate((music, music[INTRO_PATTERNS:])):
        for index, channels in enumerate(source):
            for channel, rows in enumerate(channels):
                rows = [row[:] for row in rows]
                if index == len(source) - 1 and channel == 0:
                    rows[-1][4:] = [0x0B, INTRO_PATTERNS if subsong == 0 else 0]
                all_patterns.append(pattern_block(rows, channel, index, subsong, names))

    class Writer:
        def __init__(self):
            self.data, self.fixups = bytearray(), []

        def put(self, value):
            self.data.extend(value)

        def pointer(self, target):
            self.fixups.append((len(self.data), target))
            self.put(bytes(4))

    info = Writer()
    info.put(timing(len(music), speed, pattern_rows, highlights))
    info.put(struct.pack("<HHHI", len(patches), 0, len(recordings), len(all_patterns)))
    info.put(bytes([0xB8]) + bytes(31))
    info.put(bytes([96]) + bytes(31) + bytes(32) + bytes(128))
    info.put(cstring(title))
    info.put(cstring("Divano Studios / composizione assistita da Codex"))
    info.put(struct.pack("<f", 440.0))
    info.put(bytes([0, 2, 0, 1, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0]))
    for kind, collection in (("instrument", patches), ("sample", recordings), ("pattern", all_patterns)):
        for index in range(len(collection)):
            info.pointer((kind, index))
    info.put(order_table(len(music)) + channel_metadata(names))
    info.put(cstring(description or "Tema originale in 6/8. Melodia del piano invariata; accompagnamento con arpa, "
                     "marimba intonata da campioni CC0 Versilian; fonti in Samples/Sources.json. "
                     "Niente archi, tamburo, campanaccio o colpi secchi. Bozza timbrica da ascoltare, non musica tradizionale sarda."))
    info.put(struct.pack("<f", 0.8))
    flags = bytearray(28)
    flags[9] = flags[12] = flags[16] = flags[17] = flags[24] = 1
    flags[13] = 4
    info.put(flags + struct.pack("<HH", 1, 1))
    info.put(cstring("Introduzione e tema")
             + cstring(opening_note or "0B01: ciclo dopo quattro battute introduttive."))
    info.put(bytes([1, 0, 0, 0]))
    info.pointer(("subsong", 1))
    for value in ("YMZ280B PCM16", "DIVINIUM: SHARDANA", "", "", "", ""):
        info.put(cstring(value))
    loop = (timing(LOOP_PATTERNS, speed, pattern_rows, highlights) + struct.pack("<HH", 1, 1) + cstring("Tema continuo")
            + cstring(loop_note or "0B00: 32 battute in 6/8. Campioni inclusi nel modulo.")
            + order_table(LOOP_PATTERNS) + channel_metadata(names))
    chunks = [("info", 0, block("INFO", info.data)), ("subsong", 1, block("SONG", loop))]
    for kind, collection in (("instrument", patches), ("sample", recordings), ("pattern", all_patterns)):
        chunks.extend((kind, i, data) for i, data in enumerate(collection))
    offsets, offset = {}, 32
    for kind, index, chunk in chunks:
        offsets[kind, index] = offset
        offset += len(chunk)
    for position, target in info.fixups:
        struct.pack_into("<I", info.data, position, offsets[target])
    chunks[0] = ("info", 0, block("INFO", info.data))
    header = b"-Furnace module-" + struct.pack("<HHI", VERSION, 0, 32) + bytes(8)
    return header + b"".join(chunk for _, _, chunk in chunks)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--proposal", action="store_true", help="write the separate harp/strings prologue revision")
    parser.add_argument("--replace-generated", action="store_true",
                        help="replace only a generated candidate, never a manually edited master")
    args = parser.parse_args()
    if args.proposal and args.output.resolve() == ROOT / 'Audio/Prologue/Prologue.fur':
        parser.error("The approved prologue is protected; use the separate Proposal folder")
    profile = args.output.parent / 'Prologue_Track.json'
    if profile.exists() and not args.proposal:
        parser.error("A revision specification exists; select --proposal explicitly")
    if args.replace_generated and args.output.exists():
        current = hashlib.sha256(args.output.read_bytes()).hexdigest()
        guards = (profile, args.output.parent / 'Prologue_Verification.json')
        matching = [json.loads(path.read_text()) for path in guards if path.exists()]
        if (not any(item.get('module_sha256') == current for item in matching)
                or any('approved' in item.get('status', '') for item in matching)):
            parser.error("Refusing to overwrite an approved or manually edited master")
    if args.proposal and profile.exists() and not args.replace_generated:
        parser.error("Proposal specification already exists; explicit replacement required")
    data = proposal_data() if args.proposal else build_module()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target:
        target.write(data)
    if args.proposal:
        profile.write_text(json.dumps(proposal_spec(data, args.output), indent=2) + '\n')
    print(f"Furnace {VERSION}; PCM16, 8 channels; {args.output}")


if __name__ == "__main__":
    main()
