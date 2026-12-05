#!/usr/bin/env python3
"""Record the opt-in full-chapter runner from an existing Linux shipping build."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import time
import xml.etree.ElementTree as ET


def command(*args):
    return subprocess.check_output(args, text=True).strip()


def stop(process, sig=signal.SIGTERM):
    if process is None or process.poll() is not None:
        return
    process.send_signal(sig)
    try:
        process.wait(timeout=15)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait()


def route_game_audio(pid, sink, sink_index):
    streams = json.loads(command("pactl", "-f", "json", "list", "sink-inputs"))
    owned = [s for s in streams if s.get("properties", {}).get("application.process.id") == str(pid)]
    for stream in owned:
        if stream["sink"] != sink_index:
            command("pactl", "move-sink-input", str(stream["index"]), sink)
    return bool(owned)


def window_for(pid, ready_frame, deadline):
    while time.monotonic() < deadline:
        # Settings may resize the initial window. Wait for the runner's actual menu frame.
        if not ready_frame.exists():
            time.sleep(.02)
            continue
        result = subprocess.run(["xdotool", "search", "--onlyvisible", "--pid", str(pid)],
                                text=True, capture_output=True)
        for window in result.stdout.splitlines():
            geometry = command("xdotool", "getwindowgeometry", "--shell", window)
            size = dict(line.split("=", 1) for line in geometry.splitlines() if "=" in line)
            if int(size.get("WIDTH", 0)) >= 600 and int(size.get("HEIGHT", 0)) >= 350:
                return window, int(size["WIDTH"]), int(size["HEIGHT"])
        time.sleep(.1)
    raise RuntimeError("The game did not create its own visible recording window.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--resolution-index", type=int, required=True,
                        help="Index of 1280x720 in this machine's Unity display mode list.")
    args = parser.parse_args()
    for binary in ("ffmpeg", "ffprobe", "xdotool", "pactl"):
        if shutil.which(binary) is None:
            raise RuntimeError("Missing recording dependency: " + binary)
    build = args.build.resolve()
    evidence = args.evidence.resolve()
    output = args.output.resolve()
    if evidence.exists() or output.exists():
        raise RuntimeError("Use new evidence/output paths; never overwrite a previous recording.")
    manifest = json.loads((build / "BuildInfo.json").read_text())
    for filename, expected in manifest["sha256"].items():
        actual = hashlib.sha256((build / filename).read_bytes()).hexdigest()
        if actual != expected:
            raise RuntimeError("Shipping build hash mismatch: " + filename)
    evidence.mkdir(parents=True)
    home = evidence / "Home"
    (home / ".config").mkdir(parents=True)
    # Unity Linux reads this early native preference location on this shipping build.
    # These are display preferences only, in the new isolated profile, never campaign data.
    prefs = home / ".config/unity3d/unknown/unknown/prefs"
    prefs.parent.mkdir(parents=True)
    tree = ET.Element("unity_prefs", version_major="1", version_minor="1")
    for name, value in {
        "divinium.settings.display.mode": 3,
        "divinium.settings.display.resolution": args.resolution_index,
        "Screenmanager Fullscreen mode": 3,
        "Screenmanager Resolution Width": 1280,
        "Screenmanager Resolution Height": 720,
    }.items():
        ET.SubElement(tree, "pref", name=name, type="int").text = str(value)
    ET.ElementTree(tree).write(prefs, encoding="utf-8")
    (evidence / "AllowNativeVerification").touch()
    output.parent.mkdir(parents=True, exist_ok=True)
    sink = "divinium_gameplay_" + str(os.getpid())
    module = command("pactl", "load-module", "module-null-sink", "sink_name=" + sink,
                     "sink_properties=device.description=DIVINIUM-Gameplay-Recording")
    sink_index = next(s["index"] for s in json.loads(command("pactl", "-f", "json", "list", "sinks")) if s["name"] == sink)
    game = recorder = None
    suspended = False
    raw = evidence / "Gameplay_R30.mkv"
    try:
        env = dict(os.environ, HOME=str(home), XDG_CONFIG_HOME=str(home / ".config"),
                   DIVINIUM_VERIFICATION_ROOT=str(evidence), PULSE_SINK=sink)
        with (evidence / "Launch.log").open("w") as launch, (evidence / "Recording.log").open("w") as recording:
            game = subprocess.Popen([str(build / "DIVINIUM_Shardana.x86_64"),
                "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720",
                "-logFile", str(evidence / "Player.log"), "--verify-chapter-one"],
                env=env, stdout=launch, stderr=subprocess.STDOUT)
            # FMOD may restore a previous hardware output despite PULSE_SINK.
            # Move only streams owned by this exact game process, never other applications.
            audio_deadline = time.monotonic() + 60
            while not route_game_audio(game.pid, sink, sink_index):
                if game.poll() is not None or time.monotonic() > audio_deadline:
                    raise RuntimeError("The game did not open its own audio output.")
                time.sleep(.1)
            window, width, height = window_for(game.pid, evidence / "Native_Menu.png", time.monotonic() + 90)
            if (width, height) != (1280, 720):
                raise RuntimeError(f"Display mode index did not select 1280x720: {width}x{height}.")
            game.send_signal(signal.SIGSTOP)
            suspended = True
            width -= width % 2
            height -= height % 2
            recorder = subprocess.Popen(["ffmpeg", "-hide_banner", "-nostdin", "-n",
                "-thread_queue_size", "512", "-f", "x11grab", "-draw_mouse", "0",
                "-window_id", window, "-video_size", f"{width}x{height}", "-framerate", "30",
                "-i", os.environ.get("DISPLAY", ":0"), "-thread_queue_size", "512",
                "-f", "pulse", "-i", sink + ".monitor", "-c:v", "libx264", "-preset", "veryfast",
                "-crf", "21", "-threads", "2", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k",
                str(raw)], stdout=recording, stderr=subprocess.STDOUT)
            time.sleep(1)
            if recorder.poll() is not None:
                raise RuntimeError("Window/audio capture failed; see Recording.log.")
            game.send_signal(signal.SIGCONT)
            suspended = False
            print(f"Recording only game window {window}, {width}x{height}, dedicated audio.", flush=True)
            until = time.monotonic() + 3100
            last_walk = None
            while game.poll() is None:
                if time.monotonic() > until:
                    raise RuntimeError("The full chapter exceeded the recording deadline.")
                route_game_audio(game.pid, sink, sink_index)
                if recorder.poll() is not None:
                    result = evidence / "StandaloneIntegral.txt"
                    if result.exists() and result.read_text().strip() == "PASS":
                        game.wait(timeout=15)
                        break
                    raise RuntimeError("Capture stopped before the game; see Recording.log.")
                geometry_query = subprocess.run(["xdotool", "getwindowgeometry", "--shell", window],
                                                text=True, capture_output=True)
                if geometry_query.returncode:
                    result = evidence / "StandaloneIntegral.txt"
                    if result.exists() and result.read_text().strip() == "PASS":
                        game.wait(timeout=15)
                        break
                    raise RuntimeError("The recording window closed before chapter completion.")
                geometry = dict(line.split("=", 1) for line in geometry_query.stdout.splitlines() if "=" in line)
                if (int(geometry["WIDTH"]), int(geometry["HEIGHT"])) != (width, height):
                    raise RuntimeError("The game window resized; do not deliver a cropped recording.")
                log = evidence / "Player.log"
                if log.exists():
                    walks = [line for line in log.read_text(errors="replace").splitlines()
                             if line.startswith(("NATIVE WALK", "C1 NATIVE MUSIC:"))]
                    if walks and walks[-1] != last_walk:
                        last_walk = walks[-1]
                        print(last_walk, flush=True)
                time.sleep(1)
            stop(recorder, signal.SIGINT)
        result = evidence / "StandaloneIntegral.txt"
        if game.returncode != 0 or not result.exists() or result.read_text().strip() != "PASS":
            raise RuntimeError("Native chapter did not pass; keep the recording as diagnostic evidence only.")
        subprocess.run(["ffmpeg", "-hide_banner", "-nostdin", "-n", "-i", str(raw),
                        "-map", "0:v:0", "-map", "0:a:0", "-c", "copy", "-movflags", "+faststart",
                        str(output)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        probe = json.loads(command("ffprobe", "-v", "error", "-show_format", "-show_streams",
                                   "-of", "json", str(output)))
        if not any(s["codec_type"] == "audio" for s in probe["streams"]):
            raise RuntimeError("The gameplay file has no audio stream.")
        report = {"passed": True, "build": str(build), "buildHashes": manifest["sha256"],
                  "output": str(output), "capture": "game window only + dedicated audio monitor",
                  "route": "actual menu New Game through chapter completion and Main Menu",
                  "control": "opt-in automated runner; dialogue advances rapidly; no campaign outcome injection",
                  "durationSeconds": float(probe["format"]["duration"]),
                  "streams": [{k: s[k] for k in ("codec_type", "codec_name", "width", "height", "sample_rate") if k in s}
                              for s in probe["streams"]]}
        (evidence / "RecordingReport.json").write_text(json.dumps(report, indent=2) + "\n")
        print(json.dumps(report, indent=2), flush=True)
    finally:
        if suspended and game is not None and game.poll() is None:
            game.send_signal(signal.SIGCONT)
        stop(game)
        stop(recorder, signal.SIGINT)
        subprocess.run(["pactl", "unload-module", module], check=True)


if __name__ == "__main__":
    def terminate(_signal, _frame):
        raise KeyboardInterrupt
    signal.signal(signal.SIGTERM, terminate)
    main()
