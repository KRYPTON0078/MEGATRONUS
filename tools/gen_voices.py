"""Voice every story line with Kokoro (local open-source neural TTS, kokoro-onnx).

Reads CYPHER/Assets/_Project/Resources/Story/ch*.json and writes Resources/Voice/<id>.wav.
Lines whose speaker is "UNKNOWN NUMBER" are phone texts and stay silent.
Model files (kokoro-v1.0.onnx, voices-v1.0.bin) live in tools/_cache/kokoro.
Usage: python tools/gen_voices.py [--force]
"""
import glob
import json
import os
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np
import soundfile as sf
from kokoro_onnx import Kokoro

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "CYPHER", "Assets", "_Project")
SCRIPTS = os.path.join(ROOT, "Resources", "Story", "ch*.json")
OUT = os.path.join(ROOT, "Resources", "Voice")
MODEL = os.path.join(HERE, "_cache", "kokoro")

# speaker -> (voice, speed, lang)
VOICES = {
    "NARRATOR": ("bm_george", 0.92, "en-gb"),
    "KRYPTON": ("am_fenrir", 1.0, "en-us"),
    "ZHANG XIAN": ("af_heart", 0.95, "en-us"),
    "REGISTRAR": ("bf_emma", 1.0, "en-gb"),
    "DANIEL": ("am_michael", 0.9, "en-us"),
    "LIBRARIAN": ("bf_isabella", 0.95, "en-gb"),
}
SILENT = {"UNKNOWN NUMBER"}


def main():
    force = "--force" in sys.argv
    os.makedirs(OUT, exist_ok=True)
    lines = []
    for script in sorted(glob.glob(SCRIPTS)):
        with open(script, encoding="utf-8") as f:
            lines += [l for l in json.load(f)["lines"] if l["speaker"] not in SILENT]
    kokoro = Kokoro(os.path.join(MODEL, "kokoro-v1.0.onnx"), os.path.join(MODEL, "voices-v1.0.bin"))

    def voice(line):
        path = os.path.join(OUT, line["id"] + ".wav")
        if os.path.exists(path) and not force:
            return line["id"], "cached"
        name, speed, lang = VOICES.get(line["speaker"], VOICES["NARRATOR"])
        samples, rate = kokoro.create(line["text"], voice=name, speed=speed, lang=lang)
        pad = np.zeros(int(rate * 0.12), dtype=samples.dtype)
        sf.write(path, np.concatenate([pad, samples, pad]), rate, subtype="PCM_16")
        return line["id"], f"{len(samples) / rate:.1f}s {name}"

    with ThreadPoolExecutor(max_workers=os.cpu_count() or 4) as pool:
        for lid, info in pool.map(voice, lines):
            print(f"{lid:16s} {info}")


if __name__ == "__main__":
    main()
