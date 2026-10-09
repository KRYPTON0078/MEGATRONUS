"""Download CC0 Poly Haven models (glTF + textures) into tools/_cache/polyhaven/<id>/.

Usage: python tools/fetch_polyhaven.py [--res 2k] id1 id2 ...
"""
import json
import os
import sys
import urllib.request

UA = {"User-Agent": "Mozilla/5.0 (MEGATRONUS asset fetch)"}
ROOT = os.path.join(os.path.dirname(__file__), "_cache", "polyhaven")


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120).read()


def fetch(asset, res):
    files = json.loads(get(f"https://api.polyhaven.com/files/{asset}"))
    gltf = files["gltf"]
    if res not in gltf:
        res = sorted(gltf.keys(), key=lambda r: int(r[:-1]))[0]
    entry = gltf[res]["gltf"]
    out = os.path.join(ROOT, asset)
    os.makedirs(out, exist_ok=True)
    jobs = [(entry["url"], os.path.basename(entry["url"]))]
    for rel, inc in entry.get("include", {}).items():
        jobs.append((inc["url"], rel))
    # glTF bakes alpha into JPEG base colour (lost); fetch the separate alpha maps.
    for key, maps in files.items():
        if "alpha" in key.lower() and isinstance(maps, dict):
            r = res if res in maps else sorted(maps.keys(), key=lambda x: int(x[:-1]))[0]
            png = maps[r].get("png")
            if png:
                jobs.append((png["url"], "textures/" + os.path.basename(png["url"])))
    for url, rel in jobs:
        dst = os.path.join(out, rel)
        if os.path.exists(dst) and os.path.getsize(dst) > 0:
            continue
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        with open(dst, "wb") as f:
            f.write(get(url))
    print(f"{asset}: {len(jobs)} files @ {res}")


if __name__ == "__main__":
    args = sys.argv[1:]
    res = "1k"
    if args and args[0] == "--res":
        res, args = args[1], args[2:]
    for a in args:
        fetch(a, res)
