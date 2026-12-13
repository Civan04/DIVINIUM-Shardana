#!/usr/bin/env python3
"""Sequential Unity preflight with durable logs and explicit isolated project paths."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

FILTERS = (
    "ChapterOneAlphaClosureTests", "ChapterOneTerritoryTests", "ChapterOnePanoramaTests", "ChapterOneVeinsExitTests",
    "ChapterOneMorningTests", "ChapterOneShelterTests", "ChapterOneCrossroadsTests", "ChapterOneCheckpointTests",
    "ChapterOneIntegralTests", "ChapterOneQuestTests", "GameSaveStorageTests", "GameSaveCommitTests",
    "GameSaveRestorePlanTests", "LoadingTipsTests", "InputGlyphTests", "CombatTransitionTests", "CombatReserveTests",
    "CombatRewardsTests", "CombatPanelDeckTests", "CombatDirectFlowTests", "CombatInspectionInputTests",
    "ChapterOneWorldAudioTests", "MainMenuMusicTests", "CombatMusicTests", "NarrativePresentationTests",
    "CurrentCharacterSpriteTests", "KaeloSpriteTests", "JonahSpriteTests", "ChapterOneFinaleRevisionTests", "ChapterOneAmbientTests", "ShelterCompanionTests", "ChapterOneFinalMusicTests")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, required=True)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    parser.add_argument("--presentation-only", action="store_true", help="Run regression and the post-Veins diagnostic, without claiming a fresh complete chapter run.")
    parser.add_argument("--native-audio", action="store_true", help="Render the final-scene PCM checks in an interactive Editor, not a batch audio backend.")
    parser.add_argument("--finale-music", action="store_true", help="Also verify approved cues, natural dialogue loop, streaming wraps and independent Music/SFX routing.")
    args = parser.parse_args()
    args.evidence.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, DIVINIUM_ALPHA_EVIDENCE=str(args.evidence))
    base = [str(args.unity), "-batchmode", "-projectPath", str(args.project)]
    jobs = [
        ("EditMode", ["-nographics", "-runTests", "-testPlatform", "EditMode", "-testFilter", ";".join(FILTERS),
                      "-testResults", str(args.evidence / "EditMode.xml")], None),
        ("PlayModeGpu", ["-executeMethod", "DiviniumShardana.Editor." +
                        ("ChapterOneFinalMusicPCMChecks.Run" if args.finale_music else "ChapterOneAmbientPCMChecks.Run" if args.native_audio else "ChapterOneAlphaClosurePlayModeChecks.Run")], "C1 ALPHA TAIL PLAY MODE PASSED"),
        ("Integral", ["-executeMethod", "DiviniumShardana.Editor.NewGameSavePlayModeSmokeTest.RunIntegralChapterOneFromCommandLine"], "C1 INTEGRAL ALPHA PASSED")]
    if args.presentation_only:
        jobs = jobs[:2]
    for name, options, marker in jobs:
        print("Starting " + name, flush=True)
        log = args.evidence / (name + ".log")
        launch = base if not (args.native_audio or args.finale_music) or name != "PlayModeGpu" else [str(args.unity), "-projectPath", str(args.project)]
        subprocess.run(launch + options + ["-territory-evidence", str(args.evidence), "-logFile", str(log)],
                       env=env, cwd=args.project, check=True, timeout=2200)
        if marker and marker not in log.read_text(errors="replace"):
            raise RuntimeError("Success marker missing: " + name)
        if name == "EditMode":
            result = ET.parse(args.evidence / "EditMode.xml").getroot()
            if result.attrib["result"] != "Passed":
                raise RuntimeError("Regression failed")
            print("EditMode passed " + result.attrib["passed"] + "/" + result.attrib["total"], flush=True)
        print("Completed " + name, flush=True)
    (args.evidence / "Preflight.json").write_text(json.dumps({"passed": True, "scope": [j[0] for j in jobs]}, indent=2) + "\n")


if __name__ == "__main__":
    main()
