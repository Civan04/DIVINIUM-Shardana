#!/usr/bin/env python3
"""Original melodic prologue, as an editable sample-based Furnace module.

Format 127 follows Furnace's papers/format.md and papers/newIns.md. Actual
playback/rendering is performed by Furnace's YMZ280B PCM engine. This authoring
tool is not a Unity dependency. Never regenerate over a hand-edited master.
"""

import argparse
import hashlib
import json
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
SAMPLE_DIR = Path(__file__).resolve().parents[2] / "Audio/Prologue/Samples"
SAMPLE_NAMES = ("piano_c3", "piano_c4", "piano_c5", "harp_c4", "marimba_b3")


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
    if not 0 <= row < row + duration < ROWS or not 0 <= volume <= 255:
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
    macro = (struct.pack("<H", 8)
             + bytes((0, len(values), sustain, sustain, 0, 0, 0, 1))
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
    chords = {
        "d": ("D3","A3","D4","F4"), "c": ("C3","G3","D4","E4"),
        "b": ("Bb2","F3","A3","D4"), "a": ("A2","E3","G3","D4"),
        "g": ("G2","D3","Bb3","D4"), "f": ("F3","C4","E4","A4"),
    }
    progression = ("ddba", "dcba", "bgda", "dfcb", "gbad", "bgca", "fgba", "dcba", "bgad")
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
        for bar, harmony in enumerate(progression[index]):
            root, fifth, inner, upper = chords[harmony]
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
            root = chords[progression[index][row // 12]][0]
            mallet = root[:-1] + str(int(root[-1]) + 1)
            note(channels[7], row, mallet, 2, round(38 * strength), 5)
    return music


def order_table(length):
    return bytes(range(length)) * CHANNELS


def channel_metadata():
    return (bytes([1] * CHANNELS * 2) + bytes(CHANNELS)
            + b"".join(cstring(name) for name in CHANNEL_NAMES)
            + b"".join(cstring(name[:3]) for name in CHANNEL_NAMES))


def timing(length, speed=SPEED):
    return struct.pack("<BBBBfHHBB", 0, speed, speed, 1, TICK_HZ, ROWS, length, 2, 12)


def pattern_block(rows, channel, index, subsong):
    payload = struct.pack("<HHHH", channel, index, subsong, 0)
    payload += b"".join(struct.pack("<6h", *row) for row in rows)
    return block("PATR", payload + cstring(f"{index:02d} {CHANNEL_NAMES[channel]}"))


def build_module(directory=SAMPLE_DIR, *, music=None, speed=SPEED,
                 title="Memorie nella pietra - tema del prologo", description=None):
    patches, recordings = instruments(), samples(directory)
    music = score() if music is None else music
    if len(music) != LOOP_PATTERNS + INTRO_PATTERNS or not 1 <= speed <= 255:
        raise ValueError("Expected an intro and eight complete loop patterns with valid speed")
    all_patterns = []
    for subsong, source in enumerate((music, music[INTRO_PATTERNS:])):
        for index, channels in enumerate(source):
            for channel, rows in enumerate(channels):
                rows = [row[:] for row in rows]
                if index == len(source) - 1 and channel == 0:
                    rows[-1][4:] = [0x0B, INTRO_PATTERNS if subsong == 0 else 0]
                all_patterns.append(pattern_block(rows, channel, index, subsong))

    class Writer:
        def __init__(self):
            self.data, self.fixups = bytearray(), []

        def put(self, value):
            self.data.extend(value)

        def pointer(self, target):
            self.fixups.append((len(self.data), target))
            self.put(bytes(4))

    info = Writer()
    info.put(timing(len(music), speed))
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
    info.put(order_table(len(music)) + channel_metadata())
    info.put(cstring(description or "Tema originale in 6/8. Melodia del piano invariata; accompagnamento con arpa, "
                     "marimba intonata da campioni CC0 Versilian; fonti in Samples/Sources.json. "
                     "Niente archi, tamburo, campanaccio o colpi secchi. Bozza timbrica da ascoltare, non musica tradizionale sarda."))
    info.put(struct.pack("<f", 0.8))
    flags = bytearray(28)
    flags[9] = flags[12] = flags[16] = flags[17] = flags[24] = 1
    flags[13] = 4
    info.put(flags + struct.pack("<HH", 1, 1))
    info.put(cstring("Introduzione e tema") + cstring("0B01: ciclo dopo quattro battute introduttive."))
    info.put(bytes([1, 0, 0, 0]))
    info.pointer(("subsong", 1))
    for value in ("YMZ280B PCM16", "DIVINIUM: SHARDANA", "", "", "", ""):
        info.put(cstring(value))
    loop = (timing(LOOP_PATTERNS, speed) + struct.pack("<HH", 1, 1) + cstring("Tema continuo")
            + cstring("0B00: 32 battute in 6/8. Campioni inclusi nel modulo.")
            + order_table(LOOP_PATTERNS) + channel_metadata())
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
    parser.add_argument("--replace-generated", action="store_true",
                        help="replace only a generated candidate, never a manually edited master")
    args = parser.parse_args()
    data = build_module()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb" if args.replace_generated else "xb") as target:
        target.write(data)
    print(f"Furnace {VERSION}; PCM16, 8 channels, 3 instruments, 5 licensed samples; {args.output}")


if __name__ == "__main__":
    main()
