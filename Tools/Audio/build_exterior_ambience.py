#!/usr/bin/env python3
"""Prepare documented CC0 field-recording excerpts, not new music."""
import argparse
import array
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import wave

SOURCES = {
    "Wind": ("Wind_Source.wav", "Thimras", "https://opengameart.org/content/park-ambiences",
             "https://opengameart.org/sites/default/files/park_ambience_wind.wav", "original WAV", 12, 32),
    "Lagoon": ("Lagoon_Source.mp3", "TRP", "https://freesound.org/people/TRP/sounds/573163/",
               "https://cdn.freesound.org/previews/573/573163_97550-hq.mp3", "public HQ MP3 preview, not master", 8, 24),
    "Foliage": ("Foliage_Source.mp3", "Anya_Media", "https://freesound.org/people/Anya_Media/sounds/523389/",
                "https://cdn.freesound.org/previews/523/523389_2010973-hq.mp3", "public HQ MP3 preview, not master", 30, 24),
    "Birds": ("Birds_Source.mp3", "otad", "https://freesound.org/people/otad/sounds/266601/",
              "https://cdn.freesound.org/previews/266/266601_2151664-hq.mp3", "public HQ MP3 preview, not master", 12, 4),
}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sources", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[2]
    target = root / "Assets/Audio/World/Exterior"
    target.mkdir(parents=True, exist_ok=True)
    args.evidence.mkdir(parents=True, exist_ok=True)
    records = []
    for name in ("Wind", "Lagoon", "Foliage", "Birds", "IndoorWind"):
        spec = SOURCES["Wind" if name == "IndoorWind" else name]
        filename, author, page, url, quality, start, duration = spec
        source = args.sources / filename
        intermediate = args.evidence / (name + ".wav")
        filters = "highpass=f=90,lowpass=f=" + ("850" if name == "IndoorWind" else "9000")
        filters += ",loudnorm=I=-24:LRA=9:TP=-8"
        if name == "Birds":
            filters += ",afade=t=in:d=0.15,afade=t=out:st=3.7:d=0.3"
        subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-n", "-ss", str(start), "-t", str(duration),
                        "-i", str(source), "-af", filters, "-ar", "44100", "-ac", "2", "-c:a", "pcm_s16le", str(intermediate)], check=True)
        with wave.open(str(intermediate)) as audio:
            samples = array.array("h", audio.readframes(audio.getnframes()))
        if sys.byteorder != "little":
            samples.byteswap()
        if name != "Birds":
            overlap = 22050
            cut = overlap * 2
            result = samples[cut:]
            for frame in range(overlap):
                t = frame / (overlap - 1)
                for channel in range(2):
                    i = frame * 2 + channel
                    result[len(result) - cut + i] = round(samples[len(samples) - cut + i] * (1 - t) + samples[i] * t)
            samples = result
            # Match both sides of the wrap over 2.9 ms without fading the whole loop to silence.
            for channel in range(2):
                bridge = (samples[channel] + samples[-2 + channel]) / 2
                for frame in range(128):
                    t = frame / 127
                    w = t * t * (3 - 2 * t)
                    for i in (frame * 2 + channel, len(samples) - 2 - frame * 2 + channel):
                        samples[i] = round(bridge * (1 - w) + samples[i] * w)
        peak = max(abs(s) for s in samples) / 32768
        rms = (sum((s / 32768) ** 2 for s in samples) / len(samples)) ** .5
        if not .0001 < rms < .2 or peak >= .9:
            raise RuntimeError("Invalid ambient level: " + name)
        wrap = max(abs(samples[c] - samples[-2 + c]) for c in range(2)) / 32768
        runtime = target / (name + ("_Call.wav" if name == "Birds" else "_Loop.wav"))
        if sys.byteorder != "little":
            samples.byteswap()
        with wave.open(str(runtime), "wb") as audio:
            audio.setparams((2, 2, 44100, 0, "NONE", "not compressed"))
            audio.writeframes(samples.tobytes())
        intermediate.unlink()
        records.append(dict(name=name, author=author, page=page, download=url, sourceQuality=quality,
                            license="CC0-1.0", sourceSha256=sha(source), excerptStart=start, excerptSeconds=duration,
                            filters=filters, loopCrossfadeSeconds=0 if name == "Birds" else .5,
                            runtime=runtime.relative_to(root).as_posix(), runtimeSha256=sha(runtime),
                            peak=peak, rms=rms, wrapDelta=wrap, status="author_authorized_environmental_integration"))
    manifest = root / "Audio/WorldEffects/ExteriorSources.json"
    manifest.write_text(json.dumps({"date": "2026-12-05", "sources": records,
        "scope": "Environmental recordings only. Not Sardinian field recordings; no music or speech intended."}, indent=2) + "\n")
    print(json.dumps(records, indent=2))


if __name__ == "__main__":
    main()
