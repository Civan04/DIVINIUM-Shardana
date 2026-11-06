#!/usr/bin/env python3
"""Prepare a pinned CC0 palette for three listening studies, not Unity assets."""

import argparse
from array import array
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import wave

from prepare_prologue_samples import REPOSITORIES, download, pcm


REPOS = {**REPOSITORIES,
         "VSCO-2-CE": ("440300901dfe9275fd84e0b7763af1f8443ae62e",
                       "Versilian Studios / Sam Gossner and Simon Dalzell")}
SOURCES = (
    ("organ_c3", "VCSL", "Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet/NT5_Man3Quiet_C2_rr1.wav", "C3", 6.0, "organ"),
    ("organ_c4", "VCSL", "Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet/NT5_Man3Quiet_C3_rr1.wav", "C4", 6.0, "organ"),
    ("recorder_c5", "VCSL", "Aerophones/Edge-blown Aerophones/Baroque Alto Recorder/Sustain/AltRecorder_Sus_C4_rr1_Main.wav", "C5", 3.0, "recorder"),
    ("cello_d3", "VSCO-2-CE", "Strings/Cello Section/susvib/susvib_D2_v1_1.wav", "D3", 5.5, "strings"),
    ("viola_c5", "VSCO-2-CE", "Strings/Viola Section/susvib/ViolaEns_susvib_C4_v1_1.wav", "C5", 5.5, "strings"),
    ("pizz_c4", "VSCO-2-CE", "Strings/Cello Section/pizzT/pizzT_C3_v1_RR1.wav", "C4", 2.2, "pizz"),
    ("frame_low", "VCSL", "Membranophones/Struck Membranophones/Frame Drum/HDrumL_Hit_v2_rr1_Sum.wav", "C4", 1.5, "frame"),
    ("frame_tap", "VCSL", "Membranophones/Struck Membranophones/Frame Drum/HDrumS_Hit_v2_rr1_Sum.wav", "C4", 0.9, "frame"),
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cache", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    if any(args.output.iterdir()):
        parser.error("sample directory is not empty; never overwrite prepared or manual sources")
    entries, peaks = [], {}
    for name, repo, path, root, duration, group in SOURCES:
        original, url, author = download(repo, path, args.cache, REPOS)
        target = args.output / (name + ".wav")
        fade = 0.08 if group == "frame" else 0.35
        filters = ("silenceremove=start_periods=1:start_threshold=-65dB:start_duration=0.002,"
                   f"apad,atrim=duration={duration},afade=t=in:d=0.002,"
                   f"afade=t=out:st={duration-fade}:d={fade}")
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-n", "-i", str(original),
                        "-ac", "1", "-ar", "22050", "-af", filters,
                        "-c:a", "pcm_s16le", str(target)], check=True, timeout=30)
        data = pcm(target)
        peak = max(map(abs, data), default=0)
        if peak < 32:
            raise ValueError(f"Silent sample: {target}")
        peaks[group] = max(peaks.get(group, 0), peak)
        entries.append({"file": target.name, "source_url": url, "repository": repo,
                        "commit": REPOS[repo][0], "author": author, "license": "CC0-1.0",
                        "source_sha256": hashlib.sha256(original.read_bytes()).hexdigest(),
                        "root_note": root, "pitched": group != "frame", "group": group,
                        "maximum_duration_seconds": duration})
    for entry in entries:
        target = args.output / entry["file"]
        data = pcm(target)
        gain = 0.70 * 32767 / peaks[entry["group"]]
        adjusted = array("h", (round(value * gain) for value in data))
        if sys.byteorder != "little":
            adjusted.byteswap()
        with wave.open(str(target), "wb") as output:
            output.setparams((1, 2, 22050, 0, "NONE", "not compressed"))
            output.writeframes(adjusted.tobytes())
        entry.update(prepared_sha256=hashlib.sha256(target.read_bytes()).hexdigest(),
                     duration_seconds=len(data) / 22050, group_gain=gain)
    # Reuse the approved harp by reference instead of duplicating its WAV.
    harp_dir = Path(__file__).resolve().parents[2] / "Audio/Prologue/Samples"
    harp = next(x for x in json.loads((harp_dir / "Sources.json").read_text())["samples"]
                if x["file"] == "harp_c4.wav")
    entries.append({**harp, "file": "../../Prologue/Samples/harp_c4.wav", "pitched": True,
                    "reused_approved_source": True})
    for repo in REPOS:
        source, _, _ = download(repo, "LICENSE", args.cache, REPOS)
        (args.output / ("LICENSE-" + repo + ".txt")).write_bytes(source.read_bytes())
    manifest = {"license": "CC0-1.0", "recordings_not_original_compositions": True,
                "regional_provenance": "Generic instruments, not authenticated Sardinian recordings; no vocals",
                "transforms": "Trim leading silence; mono PCM16 22050Hz; bounded duration and edge fades; shared gain by group",
                "samples": entries}
    (args.output / "Sources.json").write_text(json.dumps(manifest, indent=2) + "\n")
    print("Prepared eight new samples and one shared harp reference:", args.output)


if __name__ == "__main__":
    main()
