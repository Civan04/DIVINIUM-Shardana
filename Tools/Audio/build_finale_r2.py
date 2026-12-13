#!/usr/bin/env python3
"""Four independent, editable compositions. Never publishes Unity music assets."""
import argparse
import ctypes as C
import ctypes.util
import hashlib
import json
import math
from pathlib import Path
import re
import subprocess

import mido
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Audio/ChapterOneFinaleR2"
RATE = 44100
PPQ = 960
SF_HASH = "74594e8f4250680adf590507a306655a299935343583256f3b722c48a1bc1cb0"


def pitch(value):
    match = re.fullmatch(r"([A-G])([#b]?)(-?\d)", value)
    name, accidental, octave = match.groups()
    return 12 * (int(octave) + 1) + dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)[name] + {"": 0, "#": 1, "b": -1}[accidental]


class Score:
    def __init__(self, stem, title, bpm, meter, bars, key, brief):
        self.stem, self.title, self.bpm, self.meter, self.bars, self.key, self.brief = stem, title, bpm, meter, bars, key, brief
        self.tracks, self.sections = [], []

    def track(self, name, program, volume, pan=64, percussion=False):
        channel = 9 if percussion else len([t for t in self.tracks if t["channel"] != 9])
        if channel >= 9 and not percussion:
            channel += 1
        item = dict(name=name, program=program, volume=volume, pan=pan, channel=channel, notes=[], expression=[])
        self.tracks.append(item)
        return item

    def note(self, track, beat, name, length, velocity):
        if name is None:
            return
        key = pitch(name) if isinstance(name, str) else name
        track["notes"].append(dict(beat=round(beat, 5), pitch=key, duration=round(length, 5), velocity=round(velocity)))

    def phrase(self, track, bar, events, velocity):
        cursor = bar * self.meter
        for i, (name, length) in enumerate(events):
            self.note(track, cursor, name, length * .965, velocity + (0, -3, 2, -1)[i % 4])
            cursor += length
        if abs(cursor - (bar + 1) * self.meter) > .001:
            raise ValueError(f"Incomplete bar {self.stem}/{bar}: {events}")

    def chord(self, track, bar, notes, velocity, length=None, spread=0):
        for i, name in enumerate(notes):
            self.note(track, bar * self.meter + i * spread, name,
                      (self.meter * .975 if length is None else length) - i * spread,
                      velocity + (0, -4, -2, -5)[i % 4])

    def swell(self, track, bar, start, peak, end):
        for fraction, value in ((0, start), (.22, peak - 4), (.48, peak), (.78, peak - 3), (.97, end)):
            track["expression"].append((bar * self.meter + fraction * self.meter, value))

    def section(self, name, bar):
        self.sections.append(dict(name=name, bar=bar, beat=bar * self.meter))

    def save(self):
        folder = OUTPUT / self.stem
        folder.mkdir(parents=True, exist_ok=True)
        target = folder / (self.stem + ".mid")
        if target.exists():
            raise FileExistsError("Preserve an existing audition: " + str(target))
        midi = mido.MidiFile(type=1, ticks_per_beat=PPQ)
        conductor = mido.MidiTrack()
        midi.tracks.append(conductor)
        conductor.extend([mido.MetaMessage("track_name", name=self.title),
                          mido.MetaMessage("set_tempo", tempo=mido.bpm2tempo(self.bpm)),
                          mido.MetaMessage("time_signature", numerator=self.meter, denominator=4),
                          mido.MetaMessage("key_signature", key=self.key),
                          mido.MetaMessage("copyright", text="Original composition for DIVINIUM Shardana; listening approval pending.")])
        cursor = 0
        for section in self.sections:
            tick = round(section["beat"] * PPQ)
            conductor.append(mido.MetaMessage("marker", text=section["name"], time=tick - cursor))
            cursor = tick
        conductor.append(mido.MetaMessage("end_of_track", time=self.bars * self.meter * PPQ - cursor))
        for instrument in self.tracks:
            track = mido.MidiTrack()
            midi.tracks.append(track)
            channel = instrument["channel"]
            events = [(0, 0, mido.MetaMessage("track_name", name=instrument["name"]))]
            for kind, value in ((7, instrument["volume"]), (10, instrument["pan"]), (11, 100), (91, 24), (93, 0)):
                events.append((0, 1, mido.Message("control_change", channel=channel, control=kind, value=value)))
            events.append((0, 1, mido.Message("program_change", channel=channel, program=instrument["program"])))
            for beat, value in instrument["expression"]:
                events.append((round(beat * PPQ), 1, mido.Message("control_change", channel=channel, control=11, value=value)))
            for n in instrument["notes"]:
                events.append((round(n["beat"] * PPQ), 3, mido.Message("note_on", channel=channel, note=n["pitch"], velocity=n["velocity"])))
                events.append((round((n["beat"] + n["duration"]) * PPQ), 2, mido.Message("note_off", channel=channel, note=n["pitch"], velocity=0)))
            last = 0
            for tick, _, message in sorted(events, key=lambda e: (e[0], e[1])):
                track.append(message.copy(time=tick - last))
                last = tick
            track.append(mido.MetaMessage("end_of_track", time=max(0, self.bars * self.meter * PPQ - last)))
        midi.save(target)
        document = dict(stem=self.stem, title=self.title, tempo=self.bpm, meter=f"{self.meter}/4", key=self.key,
                        bars=self.bars, brief=self.brief, sections=self.sections, tracks=self.tracks,
                        score_seconds=self.bars * self.meter * 60 / self.bpm,
                        status="direction_approved_listening_pending_not_in_runtime",
                        source_sha256=hashlib.sha256(target.read_bytes()).hexdigest())
        (folder / "Score.json").write_text(json.dumps(document, indent=2) + "\n")
        return target


def shore():
    s = Score("Shore", "Al di l\u00e0 delle mura", 64, 4, 24, "E",
              "Relief beneath an immense, beautiful but threatening Atlantis; strings, horns and a restrained wordless choral colour. Adaptive-dialogue sections marked, not yet integrated.")
    horn = s.track("Corno - respiro e orizzonte", 60, 82, 57)
    strings = s.track("Archi ampi", 48, 62, 78)
    low = s.track("Contrabbassi", 43, 61, 43)
    choir = s.track("Velo corale senza parole", 52, 33, 70)
    upper = s.track("Archi alti - apertura", 49, 51, 89)
    chords = [
        ("E2", "B2", "F#3", "G#3"), ("E2", "B2", "F#3", "G#3"), ("C#2", "G#2", "B3", "E4"), ("B1", "F#3", "A3", "C#4"),
        ("E2", "B2", "F#3", "G#3"), ("G#2", "B2", "E3", "F#3"), ("C#2", "G#2", "B3", "E4"), ("A2", "E3", "G#3", "C#4"),
        ("E2", "B2", "F#3", "G#3"), ("F#2", "C#3", "A3", "E4"), ("A2", "E3", "B3", "C#4"), ("B1", "F#3", "A3", "C#4"),
        ("C#2", "G#2", "B3", "E4"), ("A2", "E3", "G#3", "C#4"), ("F#2", "C#3", "A3", "E4"), ("B1", "F#3", "A3", "D#4"),
        ("E2", "B2", "F#3", "G#3"), ("E2", "B2", "A#3", "G#4"), ("A2", "E3", "G#3", "B3"), ("B1", "F#3", "A3", "D#4"),
        ("E2", "B2", "G#3", "F#4"), ("C#2", "G#2", "B3", "E4"), ("B1", "F#3", "A3", "C#4"), ("E2", "B2", "G#3", "F#4")]
    a = [(("F#4", 1.5), ("B4", 2.5)), (("G#4", 2), ("F#4", 1), ("E4", 1)),
         (("D#4", 2.5), ("E4", 1.5)), (("C#4", 3), (None, 1)),
         (("E4", 1), ("B4", 2), ("A#4", 1)), (("G#4", 2), ("F#4", 1), ("D#4", 1)),
         (("C#4", 2), ("E4", 1), ("F#4", 1)), (("B3", 3.5), (None, .5))]
    build = [(("E4", 1), ("G#4", 1), ("B4", 2)), (("C#5", 1.5), ("B4", 1.5), ("G#4", 1)),
             (("A4", 2), ("C#5", 1), ("B4", 1)), (("F#4", 1), ("D#4", 1), ("F#4", 2))]
    reveal = [(("G#4", 1.5), ("B4", 1.5), ("F#5", 1)), (("E5", 2), ("D#5", 1), ("B4", 1)),
              (("C#5", 2.5), ("B4", 1.5)), (("A4", 1), ("F#4", 1), ("D#4", 2))]
    for bar, chord in enumerate(chords):
        strength = 42 if bar < 4 else 54 if bar < 12 else 63 if bar < 16 else 73 if bar < 20 else 47
        s.chord(strings, bar, chord[1:], strength)
        s.swell(strings, bar, 76, 100, 82)
        s.note(low, bar * 4, chord[0], 3.93, strength - 5)
        if bar >= 12:
            s.chord(choir, bar, (chord[2], chord[3]), 40 if bar < 20 else 28)
            s.swell(choir, bar, 62, 84, 68)
        if 16 <= bar < 20:
            s.chord(upper, bar, (chord[2][:-1] + str(int(chord[2][-1]) + 1),), 53)
    s.phrase(horn, 2, ((None, 1), ("G#3", 1.5), ("B3", 1.5)), 48)
    for bar, phrase in enumerate(a, 4): s.phrase(horn, bar, phrase, 65)
    for bar, phrase in enumerate(build, 12): s.phrase(horn, bar, phrase, 73)
    for bar, phrase in enumerate(reveal, 16): s.phrase(horn, bar, phrase, 79)
    for bar, phrase in enumerate([(("G#4", 3), (None, 1)), (("E4", 2), ("D#4", 2)), (("F#4", 2), ("B3", 2)), (("E4", 3.8), (None, .2))], 20):
        s.phrase(horn, bar, phrase, 57)
    for name, bar in (("Alba e spazio", 0), ("Dialogo - sezione estendibile", 4), ("Avvicinamento alla citta", 12), ("Apertura del logo", 16), ("Titolo sul nero - coda", 20)):
        s.section(name, bar)
    return s


def village():
    s = Score("MariErmi", "Le case e il vento", 72, 6, 22, "Em",
              "An abandoned fishing village: absence, curiosity and remembered everyday life, never horror. Dorian flute, sparse harp, occasional bassoon; long spaces for field ambience.")
    flute = s.track("Flauto - memoria del villaggio", 73, 72, 58)
    harp = s.track("Arpa rada", 46, 57, 78)
    bassoon = s.track("Fagotto lontano", 70, 38, 42)
    harmonies = [("E3", "G3", "B3", "F#4"), ("D3", "F#3", "A3", "C#4"),
                 ("A2", "G3", "C#4", "E4"), ("B2", "D3", "F#3", "A3"),
                 ("G2", "B3", "D4", "A4"), ("E3", "G3", "B3", "F#4")]
    a = [((None, 1.5), ("B4", 1.5), ("G4", 2), ("A4", 1)),
         (("F#4", 1), ("E4", 2), (None, 3)),
         (("E5", 2), ("D5", 1), ("B4", 2), (None, 1)),
         (("A4", 1.5), ("C#5", .5), ("B4", 1), ("G4", 2), (None, 1)),
         (("F#4", 2), ("A4", 1), ("B4", 1), ("D5", 1.5), (None, .5)),
         (("G4", 2.5), ("F#4", .5), ("E4", 2), (None, 1))]
    b = [(("B4", 1), ("D5", 1), ("F#5", 2), ("E5", 1), (None, 1)),
         (("C#5", 1.5), ("A4", 1.5), ("B4", 2), (None, 1)),
         (("D5", 1), ("E5", 2), ("C#5", 1), ("A4", 2)),
         (("B4", 2), ("F#4", 1), ("A4", 1), (None, 2)),
         (("G4", 1.5), ("B4", 1.5), ("D5", 1), ("C#5", 1), (None, 1)),
         (("B4", 2), ("G4", 1), ("F#4", 1), ("E4", 1), (None, 1))]
    for bar in range(22):
        chord = harmonies[0 if bar < 2 or bar >= 20 else (bar - 2) % 6]
        for i, (beat, name) in enumerate(((0, chord[0]), (.6, chord[2]), (3.4, chord[3]))):
            if bar % 3 == 1 and i == 2: continue
            s.note(harp, bar * 6 + beat, name, 2.1, 49 - i * 4)
        if bar in (0, 4, 8, 12, 16, 20):
            s.note(bassoon, bar * 6 + .3, chord[0], 4.7, 42)
    s.phrase(flute, 1, ((None, 2), ("G4", 1.5), ("F#4", 1), (None, 1.5)), 45)
    for start, phrases, velocity in ((2, a, 60), (8, b, 62), (14, a, 54)):
        for i, phrase in enumerate(phrases): s.phrase(flute, start + i, phrase, velocity)
    s.phrase(flute, 20, (("G4", 2), ("F#4", 1), ("E4", 2), (None, 1)), 48)
    for name, bar in (("Vie vuote", 0), ("Tracce di vita", 2), ("Curiosita", 8), ("Fra le case", 14), ("Il vento rimane", 20)):
        s.section(name, bar)
    return s


def shelter():
    s = Score("Shelter", "Un posto per stanotte", 84, 3, 32, "G",
              "First shared shelter: warmth and tentative trust. Nylon guitar and cello, with a quiet viola response. Intended to enter after the preparation blackout; no secret-identity motif.")
    cello = s.track("Violoncello - dialogo umano", 42, 75, 58)
    guitar = s.track("Chitarra classica", 24, 76, 77)
    viola = s.track("Viola - risposta discreta", 41, 43, 43)
    chords = [("G2", "D3", "G3", "B3"), ("E2", "B2", "E3", "G3"),
              ("D3", "A3", "D4", "F#4"), ("G2", "D3", "G3", "B3"),
              ("C3", "G3", "C4", "E4"), ("E2", "B2", "G3", "B3"),
              ("D3", "A3", "C4", "F#4"), ("G2", "D3", "A3", "B3")]
    a = [(("D3", 1), ("G3", 1), ("B3", 1)), (("A3", 1.5), ("G3", .5), ("E3", 1)),
         (("F#3", 1), ("A3", 1), ("D4", 1)), (("B3", 2), (None, 1)),
         (("E3", .75), ("G3", .75), ("A3", 1.5)), (("B3", 1), ("G3", .5), ("F#3", .5), ("E3", 1)),
         (("D3", 1), ("F#3", 1), ("A3", 1)), (("G3", 2.5), (None, .5))]
    b = [(("G3", 1), ("A3", 1), ("B3", 1)), (("D4", 1.5), ("B3", .5), ("G3", 1)),
         (("A3", 2), ("F#3", 1)), (("E3", 2.5), (None, .5)),
         (("E4", 1.5), ("D4", .5), ("C4", 1)), (("B3", 1), ("G3", 2)),
         (("A3", 1), ("F#3", 1), ("E3", 1)), (("D3", 2), (None, 1))]
    for bar in range(32):
        chord = chords[(bar - 4) % 8] if 4 <= bar < 28 else chords[bar % 4 if bar < 4 else 7]
        s.chord(guitar, bar, chord[1:], 56 if bar < 4 else 49, length=1.65 if bar % 2 == 0 else 2.6, spread=.055)
        if bar % 2 == 0: s.note(guitar, bar * 3 + 1.8, chord[-1], 1.1, 40)
        if 12 <= bar < 20 and bar % 2 == 1:
            s.note(viola, bar * 3 + .2, chord[2], 2.6, 44)
            s.swell(viola, bar, 66, 87, 67)
    for start, phrases, velocity in ((4, a, 63), (12, b, 56), (20, a, 59)):
        for i, phrase in enumerate(phrases): s.phrase(cello, start + i, phrase, velocity)
    for bar, phrase in enumerate([(("B3", 2), ("A3", 1)), (("G3", 2), ("E3", 1)), (("D3", 2), ("F#3", 1)), (("G3", 2.8), (None, .2))], 28):
        s.phrase(cello, bar, phrase, 47)
    for name, bar in (("La casa sistemata", 0), ("Un posto condiviso", 4), ("Fiducia ancora fragile", 12), ("Restare per stanotte", 20), ("Riposo", 28)):
        s.section(name, bar)
    return s


def credits():
    s = Score("Credits", "La strada di domani", 108, 4, 40, "Eb",
              "The chapter ends, not the journey: forward motion, curiosity and resolve. Clarinet, violin responses, acoustic bass, restrained steel guitar and light percussion. An original melody, not a medley.")
    clarinet = s.track("Clarinetto - il viaggio riprende", 71, 77, 59)
    violin = s.track("Violini - risposta", 40, 47, 82)
    guitar = s.track("Chitarra ritmica leggera", 25, 52, 42)
    bass = s.track("Basso acustico", 32, 71, 55)
    pizz = s.track("Archi pizzicati", 45, 37, 76)
    drums = s.track("Pulsazione leggera", 0, 44, 64, percussion=True)
    harmony = [("Eb2", "G3", "Bb3", "Eb4"), ("G2", "Bb3", "Eb4", "F4"),
               ("Ab2", "C4", "Eb4", "G4"), ("F2", "Ab3", "C4", "Eb4"),
               ("Bb1", "F3", "Ab3", "C4"), ("Bb1", "F3", "D4", "Bb4"),
               ("C2", "G3", "Bb3", "Eb4"), ("Bb1", "F3", "Ab3", "D4")]
    a = [(("Bb4", .5), ("Eb5", .5), ("G5", 1), ("F5", .5), ("Eb5", .5), ("C5", 1)),
         (("D5", 1), ("Bb4", .5), ("G4", .5), ("Bb4", 1.5), (None, .5)),
         (("C5", .5), ("Eb5", .5), ("Ab5", 1.5), ("G5", .5), ("Eb5", 1)),
         (("F5", 1), ("C5", 1), ("Ab4", 1.5), (None, .5)),
         (("Bb4", 1), ("C5", .5), ("Eb5", .5), ("F5", 1), ("Eb5", 1)),
         (("D5", 1.5), ("C5", .5), ("Bb4", 1), (None, 1)),
         (("G4", .5), ("Bb4", .5), ("C5", 1), ("Eb5", 1), ("G5", 1)),
         (("F5", 1), ("D5", 1), ("Bb4", 1.5), (None, .5))]
    b = [(("G5", 1.5), ("F5", .5), ("Eb5", 1), ("Bb4", 1)),
         (("D5", .5), ("Eb5", .5), ("F5", 1), ("Bb5", 1), ("G5", 1)),
         (("Ab5", 1), ("G5", .5), ("F5", .5), ("Eb5", 2)),
         (("C5", 1), ("Ab4", 1), ("C5", 1), ("Eb5", 1)),
         (("F5", .75), ("Eb5", .75), ("C5", .5), ("Bb4", 1), ("Ab4", 1)),
         (("Bb4", 1), ("D5", 1), ("F5", 1.5), (None, .5)),
         (("Eb5", 1), ("C5", .5), ("Bb4", .5), ("G4", 1), ("Bb4", 1)),
         (("D5", 1), ("F5", 1), ("Eb5", 1.5), (None, .5))]
    for bar in range(40):
        chord = harmony[(bar - 4) % 8] if bar < 36 else (harmony[2], harmony[3], harmony[7], harmony[0])[bar - 36]
        s.chord(guitar, bar, chord[1:], 48, length=1.65, spread=.025)
        s.chord(guitar, bar, chord[1:], 39, length=1.3, spread=.025)
        # A second, quieter strum belongs on the back half, not on top of the first.
        for n in guitar["notes"][-3:]: n["beat"] += 2
        s.note(bass, bar * 4, chord[0], 1.75, 63)
        s.note(bass, bar * 4 + 2.5, chord[0], 1.3, 51)
        if 4 <= bar < 36:
            for beat, key, velocity in ((0, 36, 34), (1.5, 37, 25), (2.5, 41, 26), (3.5, 37, 22)):
                s.note(drums, bar * 4 + beat, key, .22, velocity)
            for beat, key in ((1, chord[1]), (3, chord[2])):
                s.note(pizz, bar * 4 + beat, key, .65, 42)
        if 12 <= bar < 20 or 32 <= bar < 36:
            s.note(violin, bar * 4 + .15, chord[-1], 3.7, 48)
            s.swell(violin, bar, 70, 91, 75)
    for start, phrases, velocity in ((4, a, 66), (12, b, 68), (24, a, 65)):
        for i, phrase in enumerate(phrases): s.phrase(clarinet, start + i, phrase, velocity)
    for bar, phrase in enumerate(b[:4], 32): s.phrase(clarinet, bar, phrase, 62)
    for bar, phrase in enumerate([(("C5", 1), ("Eb5", 1), ("G5", 2)), (("F5", 1), ("Eb5", 1), ("C5", 2)), (("D5", 1), ("Bb4", 1), ("F5", 2)), (("Eb5", 3.8), (None, .2))], 36):
        s.phrase(clarinet, bar, phrase, 56)
    for name, bar in (("Partenza", 0), ("La strada aperta", 4), ("Oltre il primo capitolo", 12), ("Un respiro", 20), ("Riprendere il cammino", 24), ("Verso domani", 32), ("Conclusione del capitolo", 36)):
        s.section(name, bar)
    return s


def fluid_library():
    lib = C.CDLL(ctypes.util.find_library("fluidsynth"))
    def bind(name, result, *args):
        fn = getattr(lib, name); fn.restype = result; fn.argtypes = list(args); return fn
    ptr, integer, string = C.c_void_p, C.c_int, C.c_char_p
    bind("new_fluid_settings", ptr)
    bind("fluid_settings_setnum", integer, ptr, string, C.c_double)
    bind("fluid_settings_setint", integer, ptr, string, integer)
    bind("new_fluid_synth", ptr, ptr)
    bind("fluid_synth_sfload", integer, ptr, string, integer)
    bind("fluid_synth_noteon", integer, ptr, integer, integer, integer)
    bind("fluid_synth_noteoff", integer, ptr, integer, integer)
    bind("fluid_synth_cc", integer, ptr, integer, integer, integer)
    bind("fluid_synth_program_change", integer, ptr, integer, integer)
    bind("fluid_synth_write_float", integer, ptr, integer, ptr, integer, integer, ptr, integer, integer)
    bind("delete_fluid_synth", None, ptr)
    bind("delete_fluid_settings", None, ptr)
    bind("fluid_version_str", string)
    return lib


def render(module, soundfont, evidence):
    lib = fluid_library()
    settings = lib.new_fluid_settings()
    for name, value in {"synth.sample-rate": RATE, "synth.gain": .35, "synth.reverb.room-size": .42,
                        "synth.reverb.damp": .5, "synth.reverb.width": .8, "synth.reverb.level": .25}.items():
        if lib.fluid_settings_setnum(settings, name.encode(), value) != 0:
            raise RuntimeError("Invalid synth setting: " + name)
    lib.fluid_settings_setint(settings, b"synth.chorus.active", 0)
    lib.fluid_settings_setint(settings, b"synth.reverb.active", 1)
    synth = lib.new_fluid_synth(settings)
    chunks, frame = [], 0
    def audio(count):
        if count <= 0: return
        data = np.zeros((count, 2), dtype=np.float32)
        if lib.fluid_synth_write_float(synth, count, data.ctypes.data, 0, 2, data.ctypes.data, 1, 2) != 0:
            raise RuntimeError("FluidSynth render failed")
        chunks.append(data)
    try:
        if lib.fluid_synth_sfload(synth, str(soundfont).encode(), 1) < 0: raise RuntimeError("Cannot load SoundFont")
        elapsed = 0
        for message in mido.MidiFile(module):
            elapsed += message.time
            target = round(elapsed * RATE)
            audio(target - frame); frame = target
            if message.is_meta: continue
            args = (synth, message.channel)
            if message.type == "note_on": lib.fluid_synth_noteon(*args, message.note, message.velocity)
            elif message.type == "note_off": lib.fluid_synth_noteoff(*args, message.note)
            elif message.type == "control_change": lib.fluid_synth_cc(*args, message.control, message.value)
            elif message.type == "program_change": lib.fluid_synth_program_change(*args, message.program)
        audio(6 * RATE)
        data = np.concatenate(chunks)
        data[-2 * RATE:] *= np.linspace(1, 0, 2 * RATE, dtype=np.float32)[:, None]
        data[:round(.015 * RATE)] *= np.linspace(0, 1, round(.015 * RATE), dtype=np.float32)[:, None]
        peak = float(np.max(np.abs(data)))
        rms = float(np.sqrt(np.mean(data.astype(np.float64) ** 2)))
        # One gain for the whole performance; never boost individual notes or sections.
        gain = min(10 ** (-3.5 / 20) / peak, 10 ** (-23 / 20) / rms)
        data *= gain
        raw = evidence / (module.stem + ".f32")
        data.tofile(raw)
        master = module.with_suffix(".flac")
        preview = module.with_suffix(".mp3")
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-n", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", str(raw), "-c:a", "flac", "-sample_fmt", "s16", str(master)], check=True)
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-n", "-i", str(master), "-c:a", "libmp3lame", "-b:a", "256k", str(preview)], check=True)
        raw.unlink()
        check = dict(seconds=len(data) / RATE, peak_dbfs=20 * math.log10(float(np.max(np.abs(data)))),
                     rms_dbfs=20 * math.log10(float(np.sqrt(np.mean(data.astype(np.float64) ** 2)))),
                     clipped_samples=int(np.sum(np.abs(data) >= .999)),
                     finite=bool(np.all(np.isfinite(data))), final_sample=float(np.max(np.abs(data[-1]))),
                     render_engine="FluidSynth " + lib.fluid_version_str().decode(),
                     source_soundfont_sha256=SF_HASH, master_sha256=hashlib.sha256(master.read_bytes()).hexdigest(),
                     listening_sha256=hashlib.sha256(preview.read_bytes()).hexdigest(),
                     postprocessing="Six-second release tail, two-second tail fade, one static whole-track gain; listening MP3 encoded from the identical FLAC master, no extra normalization.",
                     static_gain_db=20 * math.log10(gain), status="technical_render_verified_artistic_approval_pending")
        if not check["finite"] or check["clipped_samples"] or check["peak_dbfs"] < -18:
            raise RuntimeError("Invalid music master: " + str(check))
        module.with_name("Render.json").write_text(json.dumps(check, indent=2) + "\n")
        print(module.stem + ": " + json.dumps(check), flush=True)
    finally:
        lib.delete_fluid_synth(synth); lib.delete_fluid_settings(settings)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--soundfont", type=Path, default=Path("/usr/share/sounds/sf2/FluidR3_GM.sf2"))
    parser.add_argument("--evidence", type=Path, required=True)
    parser.add_argument("--render-existing", action="store_true", help="Render existing MIDI scores without overwriting them")
    parser.add_argument("--cue", choices=("Shore", "MariErmi", "Shelter", "Credits"))
    args = parser.parse_args()
    if hashlib.sha256(args.soundfont.read_bytes()).hexdigest() != SF_HASH:
        raise ValueError("SoundFont differs from the documented source")
    args.evidence.mkdir(parents=True, exist_ok=True)
    for composer in (shore, village, shelter, credits):
        score = composer()
        if args.cue and args.cue != score.stem: continue
        module = OUTPUT / score.stem / (score.stem + ".mid") if args.render_existing else score.save()
        render(module, args.soundfont, args.evidence)


if __name__ == "__main__":
    main()
