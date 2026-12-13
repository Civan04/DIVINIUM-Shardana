#!/usr/bin/env python3
"""Functional C1 regression and earned-save scenarios, not art approval or a release build."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

PREFIXES = ("Combat", "GameSave", "ChapterOne", "ExpandedCombatRoster", "SharedCombatExperience",
            "ProgressionLevel100", "GameOver", "WorldAbility", "Journal", "InputGlyph", "UICommandGlyph",
            "GameSettingsStore", "LoadingTips", "ShopTrade", "ShopPresentation", "EconomyRevision",
            "MapVisibility", "MapControls", "MapCutaway", "GameIcon", "ItalianOrthography",
            "PlayerInteractionDensity", "CharacterWorldPresentation", "CharacterPlaceholder", "AruaProtection", "JonahTechnique",
            "SilarTechnique", "TiriaTechnique", "DialogueChoiceLayout", "VeinsBestiary", "VeinsColony",
            "ApprovedVeinsMigration", "VeinsClosureTests", "VeinsFinalPolishTests", "VeinsPlaythroughReviewTests",
            "MainMenuMusic", "PrologueMusic", "NarrativePresentation", "CurrentCharacterSprite",
            "KaeloSprite", "JonahSprite", "ShelterCompanion")
JOBS = {
    "regression": (None, None),
    "full": ("ChapterOneFunctionalChecks.Run", "C1 INTEGRAL ALPHA PASSED"),
    "restart": ("NewGameSavePlayModeSmokeTest.RunCompletedChapterOneLoadFromCommandLine", "C1 COMPLETED RESTART PASSED"),
    "blob-first": ("VeinsApprovedLayoutChecks.RunBlobFirst", "APPROVED BLOB FIRST PASS"),
    "right-route": ("VeinsApprovedLayoutChecks.RunRightAlternative", "APPROVED RIGHT O PASS"),
    "outlets": ("VeinsApprovedLayoutChecks.RunFromDam", "APPROVED ROUTE PASS"),
    "defeat-checkpoint": ("VeinsApprovedLayoutChecks.RunFunctionalCheckpointDefeat", "C1 EARNED DEFEAT CHECKPOINT PASSED"),
    "defeat-save": ("VeinsApprovedLayoutChecks.RunFunctionalSaveDefeat", "C1 EARNED DEFEAT SAVE PASSED"),
    "recovery-ui": ("GameOverPresentationPlayModeChecks.RunFromCommandLine", "Game Over presentation and real recovery Play Mode passed."),
    "legacy-checkpoint": ("VeinsApprovedLayoutChecks.RunFunctionalLegacyCheckpoint", "C1 LEGACY MIMIC CHECKPOINT PASSED"),
}
SOURCES = {"blob-first": "AfterPatrol", "right-route": "AfterCheckpoint", "outlets": "AfterDam",
           "defeat-checkpoint": "BeforeMimic", "defeat-save": "BeforeMimic", "legacy-checkpoint": "AfterMimic"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, required=True)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    parser.add_argument("--stages", nargs="+", choices=JOBS, default=list(JOBS))
    args = parser.parse_args()
    args.evidence.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, DIVINIUM_ALPHA_EVIDENCE=str(args.evidence))
    for stage in args.stages:
        if stage == "restart":
            if "C1 INTEGRAL ALPHA PASSED" not in (args.evidence / "full.log").read_text(errors="replace"):
                raise RuntimeError("Complete this run before checking its completed save")
            if json.loads((args.project / "ChapterOneMinimumCompleted.save.json").read_text()) != json.loads((args.evidence / "CompletedChapter.json").read_text()):
                raise RuntimeError("The completed-save restart must use this run's actual ending, not an old file")
        if stage in SOURCES:
            name = SOURCES[stage]
            earned = args.evidence / "EarnedSaves" / (name + ".json")
            fixture = args.project / "Library/ApprovedVeinsChecks" / (name + ".json")
            if not earned.exists() or earned.read_bytes() != fixture.read_bytes():
                raise RuntimeError("Scenario requires this run's earned save, not an old fixture: " + name)
            if (stage.startswith("defeat-") or stage == "legacy-checkpoint") and (args.evidence / "EarnedSaves" / (name + ".checkpoint.json")).read_bytes() != (args.project / "Library/ApprovedVeinsChecks" / (name + ".checkpoint.json")).read_bytes():
                raise RuntimeError("Checkpoint scenario requires the actual earned checkpoint file")
            if "C1 INTEGRAL ALPHA PASSED" not in (args.evidence / "full.log").read_text(errors="replace"):
                raise RuntimeError("Complete the real new-game run before alternative scenarios")
        method, marker = JOBS[stage]
        base = [str(args.unity), "-batchmode", "-projectPath", str(args.project),
                "-territory-evidence", str(args.evidence), "-logFile", str(args.evidence / (stage + ".log"))]
        if stage == "right-route":
            # This route also checks the radar against real Game View pixels.
            base.remove("-batchmode")
            base.append("-ability-real-frame")
        if stage == "regression":
            names = sorted(p.stem for p in (args.project / "Assets/Editor").glob("*Tests.cs") if p.stem.startswith(PREFIXES))
            (args.evidence / "RegressionScope.json").write_text(json.dumps(names, indent=2) + "\n")
            options = ["-nographics", "-runTests", "-testPlatform", "EditMode", "-testFilter", ";".join(names),
                       "-testResults", str(args.evidence / "Regression.xml")]
        else:
            options = ["-executeMethod", "DiviniumShardana.Editor." + method]
        print("Starting " + stage, flush=True)
        subprocess.run(base + options, cwd=args.project, env=env, timeout=3000, check=True)
        if stage == "regression":
            result = ET.parse(args.evidence / "Regression.xml").getroot()
            if result.attrib["result"] != "Passed":
                raise RuntimeError("Functional regression failed")
            print("Regression passed " + result.attrib["passed"] + "/" + result.attrib["total"], flush=True)
        elif marker not in (args.evidence / (stage + ".log")).read_text(errors="replace"):
            raise RuntimeError("Missing success marker for " + stage)
        print("Completed " + stage, flush=True)
        report = args.evidence / "FunctionalProgress.json"
        progress = json.loads(report.read_text()) if report.exists() else {}
        progress[stage] = {"passed": True, "log_sha256": hashlib.sha256((args.evidence / (stage + ".log")).read_bytes()).hexdigest()}
        report.write_text(json.dumps(progress, indent=2) + "\n")


if __name__ == "__main__":
    main()
