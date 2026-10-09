"""MetaHuman DCC export -> Unity Krypton_MH (FBX + URP textures).

python tools/metahuman_to_unity.py <metahuman_export_dir>

1. Blender headless (tools/blender_metahuman.py) merges face + body skeletons into one Humanoid rig,
   keeps LOD0 + blendshapes, renames slots to MH_* and exports Krypton_MH.fbx.
2. Textures per slot (Pillow) into Art/Characters/Krypton/MetaHuman/Textures/<slot>_*.png:
   BaseColor (hair desaturated with coverage in alpha), Normal (UE DirectX -> OpenGL green flip),
   Mask (R cavity, G roughness, B thickness) for skin, RootTip for hair cards.
Unity side: MEGATRONUS/Rebuild Krypton From Mixamo picks Krypton_MH.fbx up automatically.
"""
import json
import os
import re
import subprocess
import sys

from PIL import Image, ImageOps

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.join(ROOT, "..", "CYPHER", "Assets", "_Project", "Art", "Characters", "Krypton", "MetaHuman")
BLENDER = r"C:\Program Files\Blender Foundation\Blender 4.5\blender.exe"
IMG_EXT = (".png", ".tga", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp")
MAX_RES = 4096

# slot -> filename keywords used to find textures in the export folder when the FBX materials carry none
SLOT_KEYS = {
    "MH_Face": ["head", "face"], "MH_Body": ["body"], "MH_Eye": ["eye"], "MH_Teeth": ["teeth"],
    "MH_Lashes": ["lash"], "MH_Brows": ["brow"], "MH_Hair": ["hair"], "MH_Beard": ["beard"],
    "MH_Mustache": ["mustache"], "MH_Cloth_Top": ["top", "shirt"], "MH_Cloth_Pants": ["bottom", "pant"],
    "MH_Cloth_Shoes": ["shoe"],
}
KIND = {
    "color": re.compile(r"base_?colou?r|albedo|diff|_bc\b|_d\b|colou?r|_col\b", re.I),
    "normal": re.compile(r"normal|nor_?(gl|dx)|_n\b|nrm", re.I),
    "rough": re.compile(r"rough", re.I),
    "cavity": re.compile(r"cavity|_ao\b|occlusion", re.I),
    "sss": re.compile(r"sss|scatter|transmission|translucen|thickness", re.I),
    "alpha": re.compile(r"alpha|opacity|coverage|mask", re.I),
    "root": re.compile(r"root|depth", re.I),
}


def all_images(d):
    out = []
    for r, _, files in os.walk(d):
        out += [os.path.join(r, f) for f in files if f.lower().endswith(IMG_EXT)]
    return out


def pick(cands, kind, keys=None):
    rx = KIND[kind]
    hits = [p for p in cands if rx.search(os.path.basename(p))]
    if keys:
        keyed = [p for p in hits if any(k in os.path.basename(p).lower() for k in keys)]
        hits = keyed or hits
    if kind == "color":
        hits = [p for p in hits if not KIND["normal"].search(os.path.basename(p))]
    # prefer LOD0 / largest file (highest resolution)
    hits.sort(key=lambda p: ("lod0" not in p.lower(), -os.path.getsize(p)))
    return hits[0] if hits else None


def load(path, mode):
    im = Image.open(path)
    if max(im.size) > MAX_RES:
        im.thumbnail((MAX_RES, MAX_RES), Image.LANCZOS)
    return im.convert(mode)


def process(slot, info, export_images, tex_dir):
    own = [p for p in info.get("images", []) if os.path.exists(p)]
    keys = SLOT_KEYS.get(re.sub(r"_\d+$", "", slot))
    cands = own or [p for p in export_images if keys and any(k in os.path.basename(p).lower() for k in keys)]
    color, normal = pick(cands, "color", keys), pick(cands, "normal", keys)
    hair = slot.startswith(("MH_Hair", "MH_Brows", "MH_Lashes", "MH_Beard", "MH_Mustache"))
    skin = slot.startswith(("MH_Face", "MH_Body"))
    written = []

    if color:
        im = load(color, "RGBA")
        if hair:
            lum = ImageOps.grayscale(im.convert("RGB"))
            mean = max(1, sum(i * c for i, c in enumerate(lum.histogram())) / max(1, lum.size[0] * lum.size[1]))
            lum = lum.point(lambda v: min(255, int(v * 128 / mean)))
            alpha_src = pick(cands, "alpha", keys)
            a = load(alpha_src, "L").resize(im.size) if alpha_src else im.split()[3]
            im = Image.merge("RGBA", (lum, lum, lum, a))
        im.save(os.path.join(tex_dir, f"{slot}_BaseColor.png")); written.append("BaseColor")
    if normal:
        r, g, b = load(normal, "RGB").split()
        Image.merge("RGB", (r, ImageOps.invert(g), b)).save(os.path.join(tex_dir, f"{slot}_Normal.png"))
        written.append("Normal")
    if skin:
        size = Image.open(color).size if color else (2048, 2048)
        size = (min(size[0], MAX_RES), min(size[1], MAX_RES))
        def chan(kind, default):
            p = pick(cands, kind, keys)
            return load(p, "L").resize(size) if p else Image.new("L", size, default)
        Image.merge("RGBA", (chan("cavity", 255), chan("rough", 128), chan("sss", 70), Image.new("L", size, 255))) \
            .save(os.path.join(tex_dir, f"{slot}_Mask.png"))
        written.append("Mask")
    if hair:
        root = pick(cands, "root", keys)
        if root:
            load(root, "L").save(os.path.join(tex_dir, f"{slot}_RootTip.png")); written.append("RootTip")
    print(f"{slot}: {', '.join(written) or 'no textures found'}")


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    export_dir = os.path.abspath(sys.argv[1])
    tex_dir = os.path.join(OUT_DIR, "Textures")
    os.makedirs(tex_dir, exist_ok=True)
    fbx = os.path.join(OUT_DIR, "Krypton_MH.fbx")
    manifest = os.path.join(ROOT, "_cache", "metahuman_manifest.json")
    os.makedirs(os.path.dirname(manifest), exist_ok=True)
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-P", os.path.join(ROOT, "blender_metahuman.py"), "--",
                        export_dir, fbx, manifest], capture_output=True, text=True, encoding="utf-8", errors="replace")
    print("\n".join(l for l in (r.stdout + r.stderr).splitlines() if l.startswith("[mh]") or "Error" in l or "Traceback" in l))
    if r.returncode != 0 or not os.path.exists(manifest):
        raise SystemExit("Blender conversion failed")
    export_images = all_images(export_dir)
    for slot, info in json.load(open(manifest, encoding="utf-8")).items():
        process(slot, info, export_images, tex_dir)
    print(f"done -> {fbx}")


if __name__ == "__main__":
    main()
