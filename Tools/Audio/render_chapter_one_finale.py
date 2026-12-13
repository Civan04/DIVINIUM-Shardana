#!/usr/bin/env python3
"""Render native finale modules, verify loops and publish only the four runtime cues."""

import argparse
import json
from pathlib import Path
import shutil
import subprocess
import sys

from build_chapter_one_finale import SPEEDS


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--furnace", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[2]
    approval = root / "Audio/ChapterOneFinale/Approval.json"
    if approval.exists() and json.loads(approval.read_text())["status"].startswith("rejected"):
        parser.error("The author rejected these four cues. Do not republish them as runtime music.")
    runtime = root / "Assets/Audio/Music/ChapterOneFinale"
    runtime.mkdir(parents=True, exist_ok=True)
    results = {}
    for cue in SPEEDS:
        master = root / "Audio/ChapterOneFinale" / cue
        output = args.evidence / "Audio" / cue
        subprocess.run([sys.executable, str(root / "Tools/Audio/render_prologue.py"), str(master / (cue + ".fur")),
                        "--furnace", str(args.furnace), "--cache", str(output / "Native"), "--stem", cue,
                        "--spec", str(master / (cue + "_Track.json")), "--export-dir", str(output)], check=True)
        report = output / (cue + "_Verification.json")
        results[cue] = json.loads(report.read_text())
        shutil.copy2(report, master / report.name)
        shutil.copy2(output / (cue + "_Loop.wav"), runtime / (cue + "_Loop.wav"))
        # These intermediates are not game assets or listening deliverables.
        for suffix in ("_Preview.wav", "_Intro.wav"):
            (output / (cue + suffix)).unlink()
    (args.evidence / "FinaleAudio.json").write_text(json.dumps(results, indent=2) + "\n")
    print("C1 FINALE AUDIO RENDER PASSED")


if __name__ == "__main__":
    main()
