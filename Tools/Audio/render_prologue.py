#!/usr/bin/env python3
"""Render the prologue or menu master with Furnace, retaining reproducible evidence.

This trims whole musical cycles and applies a closing fade only to the preview.
Furnace plays the included, licensed acoustic samples; no external synth,
reverb, mastering limiter or export normalization is used.
The render uses a separate config so an open Furnace session is not disturbed.
"""

import argparse
from array import array
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import sys
import wave

from build_prologue import ROWS, SPEED, TICK_HZ, LOOP_PATTERNS, INTRO_PATTERNS, SAMPLE_DIR


def run(command, log, env=None):
    with log.open("wb") as target:
        subprocess.run([str(item) for item in command], env=env, stdout=target,
                       stderr=subprocess.STDOUT, check=True, timeout=120)
    contents = log.read_text(errors="replace").lower()
    if "[warning]" in contents or "[error]" in contents:
        raise RuntimeError(f"Furnace diagnostic: inspect {log}")


def read_pcm(path):
    with wave.open(str(path)) as source:
        if (source.getnchannels(), source.getsampwidth(), source.getframerate()) != (2, 2, 44100):
            raise ValueError(f"Unexpected PCM format: {path}")
        data = array("h", source.readframes(source.getnframes()))
    if sys.byteorder != "little":
        data.byteswap()
    return data


def write_pcm(path, data):
    samples = array("h", data)
    if sys.byteorder != "little":
        samples.byteswap()
    with wave.open(str(path), "wb") as target:
        target.setparams((2, 2, 44100, 0, "NONE", "not compressed"))
        target.writeframes(samples.tobytes())


def metrics(data):
    peak = max(abs(item) for item in data)
    rms = math.sqrt(sum(item * item for item in data) / len(data))
    return {"duration_seconds": len(data) / 2 / 44100,
            "peak_dbfs": 20 * math.log10(peak / 32768) if peak else None,
            "rms_dbfs": 20 * math.log10(rms / 32768) if rms else None,
            "clipped_samples": sum(abs(item) >= 32767 for item in data),
            "stereo_difference_samples": sum(data[i] != data[i + 1] for i in range(0, len(data), 2))}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("module", type=Path)
    parser.add_argument("--furnace", type=Path, required=True)
    parser.add_argument("--cache", type=Path, required=True)
    parser.add_argument("--stem", default="Prologue", choices=("Prologue", "MainMenu", "Cells", "Arena", "Ordeal", "Battle",
                                                            "Atlantis", "Human", "Demonic", "Veins",
                                                            "Shore", "MariErmi", "Shelter", "Credits"))
    parser.add_argument("--speed", type=int)
    parser.add_argument("--spec", type=Path, help="native study timing, bank and provenance JSON")
    parser.add_argument("--export-dir", type=Path,
                        help="write derived WAVs/report outside the master folder")
    parser.add_argument("--replace-generated", action="store_true")
    args = parser.parse_args()
    spec = json.loads(args.spec.read_text()) if args.spec else {}
    module_hash = hashlib.sha256(args.module.read_bytes()).hexdigest()
    if spec and (spec["module_sha256"] != module_hash or spec["stem"] != args.stem):
        parser.error("study specification does not match this master")
    speed = args.speed if args.speed is not None else spec.get("speed", SPEED)
    if spec and speed != spec["speed"]:
        parser.error("speed differs from the study specification")
    rows = spec.get("pattern_rows", ROWS)
    quarter_rows = spec.get("quarter_rows", 4)
    manifest = args.spec.parent / spec["sample_manifest"] if spec else SAMPLE_DIR / "Sources.json"
    if spec and hashlib.sha256(manifest.read_bytes()).hexdigest() != spec["sample_manifest_sha256"]:
        parser.error("study sample provenance changed")
    for entry in spec.get("additional_sample_manifests", []):
        source = args.spec.parent / entry["path"]
        if hashlib.sha256(source.read_bytes()).hexdigest() != entry["sha256"]:
            parser.error("additional sample provenance changed")
    output = (args.export_dir or args.module.resolve().parent).resolve()
    output.mkdir(parents=True, exist_ok=True)
    preview_path, loop_path = output / f"{args.stem}_Preview.wav", output / f"{args.stem}_Loop.wav"
    intro_path = output / f"{args.stem}_Intro.wav"
    report_path = output / f"{args.stem}_Verification.json"
    if not args.replace_generated and any(p.exists() for p in (preview_path, loop_path, intro_path, report_path)):
        parser.error("exports already exist; explicit --replace-generated required")
    args.cache.mkdir(parents=True, exist_ok=True)
    config = args.cache / "config"
    config.mkdir(exist_ok=True)
    env = dict(os.environ, XDG_CONFIG_HOME=str(config))
    prefix = [args.furnace, "-console", "-nostatus", "-nocontrols", "-noreport", "-loglevel", "warning"]
    text_path = args.cache / "FurnaceExport.txt"
    run([*prefix, "-txtout", text_path, args.module], args.cache / "Load.log", env)
    text = text_path.read_text()
    if (text.count("- type: 41") != spec.get("instrument_count", 3)
            or f"- samples: {spec.get('sample_count', 5)}\n" not in text
            or "0B01" not in text or "0B00" not in text or "Yamaha YMZ280B" not in text):
        raise RuntimeError("Native read-back lost instruments or loop commands")
    native = []
    for subsong, name in enumerate(("Intro", "Loop")):
        path = args.cache / f"Native{name}.wav"
        run([*prefix, "-audio", "pipe", "-output", path, "-loops", 2, "-subsong", subsong,
             args.module], args.cache / f"Render{name}.log", env)
        native.append(read_pcm(path))

    pattern_frames = rows * speed * 44100 // TICK_HZ
    loop_frames = LOOP_PATTERNS * pattern_frames
    intro_frames = INTRO_PATTERNS * pattern_frames
    for data, expected in zip(native, (intro_frames + loop_frames * 3, loop_frames * 3)):
        if abs(len(data) // 2 - expected) > 4:
            raise RuntimeError("Export length does not match three actual tracker cycles")

    # A later cycle includes the actual PCM envelope state at the return.
    loop = native[1][2 * loop_frames:4 * loop_frames]
    preview = native[0][:2 * (intro_frames + loop_frames + pattern_frames)]
    fade_frames = 4 * 44100
    for frame in range(fade_frames):
        gain = (fade_frames - 1 - frame) / (fade_frames - 1)
        offset = len(preview) - 2 * fade_frames + 2 * frame
        preview[offset] = round(preview[offset] * gain)
        preview[offset + 1] = round(preview[offset + 1] * gain)

    checks = {"preview": metrics(preview), "loop": metrics(loop)}
    seam = [abs(loop[-2 + c] - loop[c]) / 32768 for c in range(2)]
    checks["loop"]["wrap_delta_full_scale"] = seam
    for name in ("preview", "loop"):
        if checks[name]["clipped_samples"] or checks[name]["peak_dbfs"] < -25:
            raise RuntimeError(f"Unusable export level: {checks[name]}")
    if max(seam) > 0.002:
        raise RuntimeError(f"Loop boundary discontinuity: {seam}")
    write_pcm(preview_path, preview)
    write_pcm(loop_path, loop)
    # Include the first theme cycle in the opening clip: its release tails then
    # match the repeating cycle exactly, without splicing the introductory chord.
    opening = native[0][:2 * (intro_frames + loop_frames)]
    write_pcm(intro_path, opening)
    opening_seam = [abs(opening[-2 + c] - loop[c]) / 32768 for c in range(2)]
    if any(opening[-2 + c] - loop[c] != native[0][2 * (intro_frames + loop_frames) - 2 + c]
           - native[0][2 * (intro_frames + loop_frames) + c] for c in range(2)):
        raise RuntimeError("Opening-to-loop splice differs from the native continuous render")
    report = {"status": "native_render_verified_see_README_for_approval_and_integration",
              "furnace_version": "0.6.8.3", "native_format": 127,
              "module_sha256": module_hash,
              "sample_manifest_sha256": hashlib.sha256(manifest.read_bytes()).hexdigest(),
              "audio_origin": spec.get("audio_origin", "Original score; piano, harp and pitched marimba from CC0 VCSL recordings, rendered by Furnace YMZ280B"),
              "sample_rate": 44100, "channels": 2, "pcm_bits": 16,
              "time_signature": spec.get("time_signature", "6/8"),
              "quarter_bpm": 60 * TICK_HZ / (speed * quarter_rows),
              "intro_seconds": intro_frames / 44100, "cycle_seconds": loop_frames / 44100,
              "runtime_opening_seconds": (intro_frames + loop_frames) / 44100,
              "runtime_opening_wrap_delta_full_scale": opening_seam,
              "postprocessing": "Exact cycle trimming; 4s preview-only fade, no loop fade or export normalization",
              "checks": checks,
              "not_verified_by_renderer": ["Artistic approval and physical speaker/headphone audition",
                                           "Unity playback and integration: see operational note"]}
    if report["time_signature"] == "6/8":
        report["dotted_quarter_bpm"] = report["quarter_bpm"] * 2 / 3
    if spec.get("additional_sample_manifests"):
        report["additional_sample_manifests"] = spec["additional_sample_manifests"]
    for path in (preview_path, loop_path, intro_path):
        report[path.name + "_sha256"] = hashlib.sha256(path.read_bytes()).hexdigest()
    report_path.write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(checks, indent=2))
    print(f"Native read-back and render logs: {args.cache}")


if __name__ == "__main__":
    main()
