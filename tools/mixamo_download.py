"""Download Mixamo export results listed in tools/_cache/mixamo_urls.json.

The JSON maps "<Character>/<clip>" to the signed download URL returned by the
Mixamo export monitor (the browser session token never leaves the browser).

  XBot/<clip>        -> Art/Characters/Krypton/Anims/Mixamo/mx_<clip>.fbx
  <Monster>/<clip>   -> Art/Characters/Monsters/<Monster>/<Monster>_<clip>.fbx
"""
import json
import os
import sys
import urllib.request
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "CYPHER", "Assets", "_Project", "Art", "Characters")
URLS = os.path.join(ROOT, "tools", "_cache", "mixamo_urls.json")


def target(key):
    ch, clip = key.split("/", 1)
    if ch == "XBot":
        return os.path.join(ART, "Krypton", "Anims", "Mixamo", f"mx_{clip}.fbx")
    return os.path.join(ART, "Monsters", ch, f"{ch}_{clip}.fbx")


def fetch(item):
    key, url = item
    path = target(key)
    if os.path.exists(path) and os.path.getsize(path) > 0 and "--force" not in sys.argv:
        return key, "skip"
    os.makedirs(os.path.dirname(path), exist_ok=True)
    try:
        with urllib.request.urlopen(url, timeout=120) as r:
            data = r.read()
    except Exception as e:  # expired signed link: re-export that clip
        return key, f"FAILED {e}"
    with open(path, "wb") as f:
        f.write(data)
    return key, f"{len(data) // 1024} KB"


def main():
    with open(URLS, encoding="utf-8-sig") as f:
        urls = json.load(f)
    with ThreadPoolExecutor(max_workers=8) as pool:
        for key, status in pool.map(fetch, sorted(urls.items())):
            print(f"{key:32s} {status}")


if __name__ == "__main__":
    main()
