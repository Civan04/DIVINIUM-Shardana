#!/usr/bin/env python3
"""Capture only the Pulse streams belonging to one owned verification service."""
import argparse
import json
import os
from pathlib import Path
import signal
import subprocess
import time


def query(*args):
    return subprocess.check_output(args, text=True, env=dict(os.environ, LC_ALL="C.UTF-8")).strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unit", required=True)
    parser.add_argument("--sink", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    if args.output.exists():
        parser.error("Never overwrite existing audio evidence.")
    cgroup = query("systemctl", "--user", "show", args.unit, "--property=ControlGroup", "--value")
    processes = Path("/sys/fs/cgroup" + cgroup) / "cgroup.procs"
    sink = next(s["index"] for s in json.loads(query("pactl", "-f", "json", "list", "sinks")) if s["name"] == args.sink)
    log = args.output.with_suffix(".routes.jsonl")
    with args.output.with_suffix(".ffmpeg.log").open("w") as errors, log.open("w") as routes:
        recorder = subprocess.Popen(["ffmpeg", "-nostdin", "-hide_banner", "-nostats", "-n", "-f", "pulse", "-i", args.sink + ".monitor",
                                     "-ar", "44100", "-c:a", "pcm_s16le", str(args.output)], stdout=errors, stderr=subprocess.STDOUT)
        try:
            while processes.exists() and query("systemctl", "--user", "show", args.unit, "--property=ActiveState", "--value") == "active":
                pids = processes.read_text().split()
                streams = json.loads(query("pactl", "-f", "json", "list", "sink-inputs"))
                owned = [s for s in streams if s.get("properties", {}).get("application.process.id") in pids]
                for stream in owned:
                    if stream["sink"] != sink:
                        query("pactl", "move-sink-input", str(stream["index"]), args.sink)
                routes.write(json.dumps({"at": time.time(), "streams": owned}) + "\n")
                routes.flush()
                if recorder.poll() is not None:
                    raise RuntimeError("Audio capture exited before its owner service.")
                time.sleep(1)
        finally:
            if recorder.poll() is None:
                recorder.send_signal(signal.SIGINT)
                recorder.wait(timeout=15)


if __name__ == "__main__":
    main()
