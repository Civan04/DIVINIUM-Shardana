#!/usr/bin/env python3
"""Fetch a small, pinned CC0 instrument set and prepare Furnace PCM sources.

Original recordings and licenses are cached; only derived mono PCM, licenses
and their provenance enter Audio/Prologue. No songs or melodies are imported.
"""

import argparse
from array import array
import hashlib
import json
from pathlib import Path
import subprocess
import sys
from urllib.parse import quote
from urllib.request import urlopen
import wave


REPOSITORIES = {
    "VCSL": ("c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e", "Versilian Studios / Sam Gossner"),
}
SOURCES = [
    # These libraries call middle C "C3"; use scientific octave names here.
    ("piano_c3", "VCSL", "Chordophones/Zithers/Grand Piano, Kawai/Sustains/GPiano_sus_C2_v2_rr1_Player.wav", "C3", 5.8, "piano"),
    ("piano_c4", "VCSL", "Chordophones/Zithers/Grand Piano, Kawai/Sustains/GPiano_sus_C3_v2_rr1_Player.wav", "C4", 5.8, "piano"),
    ("piano_c5", "VCSL", "Chordophones/Zithers/Grand Piano, Kawai/Sustains/GPiano_sus_C4_v2_rr1_Player.wav", "C5", 5.8, "piano"),
    ("harp_c4", "VCSL", "Chordophones/Composite Chordophones/Folk Harp/EWHarp_Normal_C3_v2_RR1.wav", "C4", 4.0, "harp"),
    ("marimba_b3", "VCSL", "Idiophones/Struck Idiophones/Marimba/Marimba_hit_Outrigger_B2_med_01.wav", "B3", 2.8, "marimba"),
]


def download(repo, path, cache, repositories=REPOSITORIES):
    commit, author = repositories[repo]
    url = f"https://raw.githubusercontent.com/sgossner/{repo}/{commit}/{quote(path)}"
    target = cache / repo / path
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists():
        with urlopen(url, timeout=60) as response:
            target.write_bytes(response.read())
    return target, url, author


def pcm(path):
    with wave.open(str(path)) as source:
        if source.getparams()[:3] != (1, 2, 22050):
            raise ValueError(f"Invalid prepared PCM: {path}")
        samples = array("h", source.readframes(source.getnframes()))
    if sys.byteorder != "little":
        samples.byteswap()
    return samples


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cache", type=Path, required=True)
    parser.add_argument("--replace-generated", action="store_true")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    manifest_path = args.output / "Sources.json"
    if not args.replace_generated and any(args.output.iterdir()):
        parser.error("sample folder is not empty; refusing an implicit overwrite")
    entries, groups = [], {}
    for name, repo, path, root, duration, group in SOURCES:
        original, url, author = download(repo, path, args.cache)
        target = args.output / f"{name}.wav"
        filters = ("silenceremove=start_periods=1:start_threshold=-65dB:start_duration=0.002,"
                   f"atrim=duration={duration},afade=t=in:d=0.002,"
                   f"afade=t=out:st={duration - min(0.6, duration / 3)}:d={min(0.6, duration / 3)}")
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-i", str(original),
                        "-ac", "1", "-ar", "22050", "-af", filters, "-c:a", "pcm_s16le", str(target)],
                       check=True, timeout=30)
        data = pcm(target)
        if not data or max(map(abs, data)) < 16:
            raise ValueError(f"Silent or invalid sample: {target}")
        groups[group] = max(groups.get(group, 0), max(map(abs, data)))
        entries.append({"file": target.name, "source_url": url, "repository": repo,
                        "source_sha256": hashlib.sha256(original.read_bytes()).hexdigest(),
                        "author": author, "license": "CC0-1.0", "root_note": root,
                        "group": group, "maximum_duration_seconds": duration})
    for entry in entries:
        target = args.output / entry["file"]
        data = pcm(target)
        gain = 0.75 * 32767 / groups[entry["group"]]
        adjusted = array("h", (round(value * gain) for value in data))
        if sys.byteorder != "little":
            adjusted.byteswap()
        with wave.open(str(target), "wb") as output:
            output.setparams((1, 2, 22050, 0, "NONE", "not compressed"))
            output.writeframes(adjusted.tobytes())
        entry.update({"prepared_sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
                      "duration_seconds": len(data) / 22050, "group_gain": gain})
    for repo in REPOSITORIES:
        source, _, _ = download(repo, "LICENSE", args.cache)
        (args.output / f"LICENSE-{repo}.txt").write_bytes(source.read_bytes())
    manifest = {"license": "CC0-1.0", "recordings_not_original_compositions": True,
                "regional_provenance": "Generic harp and marimba; this timbral trial makes no claim of Sardinian traditional instrumentation",
                "transforms": "Leading silence trim; mono PCM16 22050Hz; bounded length, edge fades; shared gain within each instrument group",
                "samples": entries}
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n")
    print(f"Prepared {len(entries)} licensed samples; {manifest_path}")


if __name__ == "__main__":
    main()
