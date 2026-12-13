#!/usr/bin/env python3
"""Derive gameplay segments from the approved R2 recordings, never rewrite masters."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import wave

import mido
import numpy as np

from build_finale_r2 import OUTPUT, RATE, ROOT, SF_HASH, fluid_library

DESTINATION = ROOT / "Assets/Audio/Music/ChapterOneFinaleR2"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def decode(path):
    raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(path),
                                   "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-"])
    return np.frombuffer(raw, dtype="<f4").reshape(-1, 2).copy()


def join_boundary(data):
    # Correct only the three milliseconds next to the join, never silence the seam.
    size = round(.003 * RATE)
    middle = (data[0] + data[-1]) * .5
    correction = max(float(np.max(np.abs(middle - data[0]))), float(np.max(np.abs(middle - data[-1]))))
    data[:size] += np.linspace(1, 0, size)[:, None] * (middle - data[0])
    data[-size:] += np.linspace(0, 1, size)[:, None] * (middle - data[-1])
    return correction


def dialogue_loop(soundfont):
    document = json.loads((OUTPUT / "Shore/Score.json").read_text())
    first, last = 16, 48
    seconds_per_beat = 60 / document["tempo"]
    length = round((last - first) * seconds_per_beat * RATE)
    lib = fluid_library()
    settings = lib.new_fluid_settings()
    for name, value in {"synth.sample-rate": RATE, "synth.gain": .35, "synth.reverb.room-size": .42,
                        "synth.reverb.damp": .5, "synth.reverb.width": .8, "synth.reverb.level": .25}.items():
        if lib.fluid_settings_setnum(settings, name.encode(), value) != 0:
            raise RuntimeError(name)
    lib.fluid_settings_setint(settings, b"synth.chorus.active", 0)
    lib.fluid_settings_setint(settings, b"synth.reverb.active", 1)
    synth = lib.new_fluid_synth(settings)
    try:
        if lib.fluid_synth_sfload(synth, str(soundfont).encode(), 1) < 0:
            raise RuntimeError("SoundFont load failed")
        events = []
        for track in document["tracks"]:
            channel = track["channel"]
            lib.fluid_synth_program_change(synth, channel, track["program"])
            for control, value in ((7, track["volume"]), (10, track["pan"]), (11, 100), (91, 24), (93, 0)):
                lib.fluid_synth_cc(synth, channel, control, value)
            for cycle in range(3):
                offset = cycle * length
                for beat, value in track["expression"]:
                    if first <= beat < last:
                        events.append((offset + round((beat - first) * seconds_per_beat * RATE), 1, channel, value, 0))
                for note in track["notes"]:
                    beat, end = note["beat"], note["beat"] + note["duration"]
                    if beat < first < end or beat < last < end:
                        raise ValueError("Loop boundary would split a held note")
                    if first <= beat < last:
                        events.append((offset + round((beat - first) * seconds_per_beat * RATE), 3, channel, note["pitch"], note["velocity"]))
                        events.append((offset + round((end - first) * seconds_per_beat * RATE), 2, channel, note["pitch"], 0))
        data = np.zeros((3 * length, 2), dtype=np.float32)
        frame = 0

        def audio(end):
            nonlocal frame
            if end > frame:
                part = data[frame:end]
                if lib.fluid_synth_write_float(synth, len(part), part.ctypes.data, 0, 2, part.ctypes.data, 1, 2) != 0:
                    raise RuntimeError("FluidSynth render failed")
                frame = end

        for at, kind, channel, key, velocity in sorted(events):
            audio(at)
            if kind == 1:
                lib.fluid_synth_cc(synth, channel, 11, key)
            elif kind == 2:
                lib.fluid_synth_noteoff(synth, channel, key)
            else:
                lib.fluid_synth_noteon(synth, channel, key, velocity)
        audio(len(data))
        gain_db = json.loads((OUTPUT / "Shore/Render.json").read_text())["static_gain_db"]
        return data[-length:].copy() * 10 ** (gain_db / 20)
    finally:
        lib.delete_fluid_synth(synth)
        lib.delete_fluid_settings(settings)


def export(soundfont):
    approval = json.loads((OUTPUT / "Approval.json").read_text())
    if not approval["listening_approved"]:
        raise ValueError("Actual recordings must be approved before runtime export")
    if sha(soundfont) != SF_HASH:
        raise ValueError("SoundFont differs from the approved render")
    DESTINATION.mkdir(parents=True, exist_ok=True)
    report = {"approval": "Audio/ChapterOneFinaleR2/Approval.json", "sample_rate": RATE,
              "masters_unchanged": True, "segments": []}

    def write(name, data, source, loop, processing):
        correction = join_boundary(data) if loop else 0
        if not np.all(np.isfinite(data)) or np.max(np.abs(data)) >= .89:
            raise ValueError("Nonfinite or insufficient headroom: " + name)
        path = DESTINATION / (name + ".wav")
        if path.exists():
            raise FileExistsError("Preserve an existing runtime export: " + str(path))
        pcm = np.round(data * 32767).astype("<i2")
        with wave.open(str(path), "wb") as stream:
            stream.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
            stream.writeframes(pcm.tobytes())
        report["segments"].append(dict(name=name, file=str(path.relative_to(ROOT)), loop=loop,
            frames=len(data), seconds=len(data) / RATE, sha256=sha(path), source=source,
            source_sha256=sha(ROOT / source), processing=processing, boundary_correction_peak=correction,
            seam_delta=float(np.max(np.abs(data[0] - data[-1]))) if loop else None,
            peak_dbfs=float(20 * np.log10(np.max(np.abs(data)))),
            rms_dbfs=float(20 * np.log10(np.sqrt(np.mean(data.astype(np.float64) ** 2))))))

    shore = decode(OUTPUT / "Shore/Shore.flac")
    write("Shore_Intro", shore[:15 * RATE].copy(), "Audio/ChapterOneFinaleR2/Shore/Shore.flac", False,
          "Approved bars 0-4, original tempo and gain. DSP-scheduled into the dialogue loop.")
    write("Shore_Dialogue_Loop", dialogue_loop(soundfont), "Audio/ChapterOneFinaleR2/Shore/Score.json", True,
          "Approved bars 4-12, original instruments and master gain; third uninterrupted cycle preserves release/reverb across the join.")
    write("Shore_Reveal", shore[60 * RATE:].copy(), "Audio/ChapterOneFinaleR2/Shore/Shore.flac", False,
          "Approved bars 16-24 and release, original tempo and gain; starts on the camera/title cue, fades with scene transfer, never loops.")
    for stem in ("MariErmi", "Shelter", "Credits"):
        source = OUTPUT / stem / (stem + ".flac")
        data = decode(source)
        frames = round(mido.MidiFile(source.with_suffix(".mid")).length * RATE)
        loop = data[:frames].copy()
        tail = data[frames:]
        loop[:len(tail)] += tail
        write(stem + "_Loop", loop, str(source.relative_to(ROOT)), True,
              "Approved full performance at original tempo/gain; release tail folded over the next cycle, no six-second silent padding or repeated fade-out.")
    (OUTPUT / "Runtime.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--soundfont", type=Path, default=Path("/usr/share/sounds/sf2/FluidR3_GM.sf2"))
    export(parser.parse_args().soundfont)
