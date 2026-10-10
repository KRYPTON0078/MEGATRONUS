"""MetaHuman export -> Unity Krypton_MH (FBX + URP textures).

python tools/metahuman_to_unity.py [export_dir]      (default tools/_cache/mh_export from tools/ue/krypton_export.py)

1. Blender headless (tools/blender_metahuman.py) merges face + body skeletons into one Humanoid rig,
   keeps the face blendshapes, binds groom cards to the head, names slots MH_* and exports Krypton_MH.fbx.
2. Textures per slot (Pillow) into Art/Characters/Krypton/MetaHuman/Textures/<slot>_*.png:
   BaseColor (hair: neutral grey with card coverage in alpha), Normal (UE DirectX -> OpenGL green flip),
   Mask (R cavity, G roughness, B thickness) for skin, RootTip for hair cards.

Unity side: MEGATRONUS/Rebuild Krypton From Mixamo picks Krypton_MH.fbx up automatically.
"""
import json
import os
import subprocess
import sys

from PIL import Image, ImageOps

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.join(ROOT, "..", "CYPHER", "Assets", "_Project", "Art", "Characters", "Krypton", "MetaHuman")
BLENDER = r"C:\Program Files\Blender Foundation\Blender 4.5\blender.exe"
MAX_RES = 4096

# slot -> sources. "ue:" = tools/ue/krypton_export.py textures/, "dcc:" = Epic DCC package Maps/.
# Skin colour: the face lives in the UE material export (the DCC head map is a placeholder), the body in
# the DCC bake (the UE body map is the neutral template that the UE shader tints).
SKIN = {
    "MH_Face": {"color": "ue:T_Face_Basecolor", "normal": "ue:T_Face_Normal", "cavity": "ue:T_Face_Cavity",
                "srmf": "dcc:Head_SRMF", "thickness": 90},
    "MH_Body": {"color": "dcc:Body_Basecolor", "normal": "dcc:Body_Normal", "cavity": "ue:T_Body_Body_Cavity",
                "srmf": "dcc:Body_SRMF", "thickness": 60},
}
PLAIN = {
    "MH_Eye": {"color": "dcc:Eyes_Color", "normal": "dcc:Eyes_Normal"},
    "MH_Teeth": {"color": "dcc:Teeth_Color", "normal": "dcc:Teeth_Normal"},
}
# Garment colour is parametric in UE (tinted per preset by AppearanceApplier), so the base map is the baked AO.
CLOTH = {
    "MH_Cloth_Top": {"ao": "ue:DG_bodyShapeA_Shirt_AO", "normal": "ue:DG_bodyShapeA_Shirt_Normal"},
    "MH_Cloth_Pants": {"ao": "ue:DG_bodyShapeA_Short_AO", "normal": "ue:DG_bodyShapeA_Short_Normal"},
}
CARDS = {
    "MH_Hair": "ue:Hair_S_SideSweptFringe_CardsAtlas_Attribute",
    "MH_Brows": "ue:Eyebrows_M_Natural_CardsAtlas_Attribute",
}


def resolve(export_dir, ref):
    kind, name = ref.split(":", 1)
    folder = os.path.join(export_dir, "textures") if kind == "ue" else os.path.join(export_dir, "dcc", "Krypton", "Maps")
    path = os.path.join(folder, name + ".png")
    return path if os.path.exists(path) else None


def load(path, mode):
    im = Image.open(path)
    if max(im.size) > MAX_RES:
        im.thumbnail((MAX_RES, MAX_RES), Image.LANCZOS)
    return im.convert(mode)


def save_normal(src, dst):
    r, g, b = load(src, "RGB").split()
    Image.merge("RGB", (r, ImageOps.invert(g), b)).save(dst)


def build(slot, export_dir, tex_dir):
    out = lambda kind: os.path.join(tex_dir, f"{slot}_{kind}.png")  # noqa: E731
    written = []
    if slot in SKIN or slot in PLAIN:
        spec = SKIN.get(slot) or PLAIN[slot]
        color = resolve(export_dir, spec["color"])
        if color:
            load(color, "RGB").save(out("BaseColor")); written.append("BaseColor")
        normal = resolve(export_dir, spec["normal"])
        if normal:
            save_normal(normal, out("Normal")); written.append("Normal")
        if slot in SKIN:
            size = Image.open(color).size if color else (2048, 2048)
            cav_src = resolve(export_dir, spec["cavity"])
            # MetaHuman cavity: white = crease. Unity skin mask R: 1 = open skin, darker = occluded crease.
            cavity = ImageOps.invert(load(cav_src, "RGB").split()[0].resize(size)) if cav_src else Image.new("L", size, 255)
            srmf = resolve(export_dir, spec["srmf"])
            rough = load(srmf, "RGBA").split()[1].resize(size) if srmf else Image.new("L", size, 150)
            Image.merge("RGBA", (cavity, rough, Image.new("L", size, spec["thickness"]), Image.new("L", size, 255))) \
                .save(out("Mask"))
            written.append("Mask")
    elif any(slot.startswith(k) for k in CLOTH):
        spec = CLOTH[next(k for k in CLOTH if slot.startswith(k))]
        ao = resolve(export_dir, spec["ao"])
        if ao:
            a = load(ao, "RGB").split()[0].point(lambda v: 90 + v * 165 // 255)
            Image.merge("RGB", (a, a, a)).save(out("BaseColor")); written.append("BaseColor")
        normal = resolve(export_dir, spec["normal"])
        if normal:
            save_normal(normal, out("Normal")); written.append("Normal")
    elif slot.startswith("MH_Lashes"):
        src = resolve(export_dir, "dcc:Eyelashes_Color")
        if src:
            im = load(src, "RGBA")
            a = im.split()[3]
            if a.getextrema()[1] < 8:  # coverage packed in colour instead of alpha
                a = ImageOps.grayscale(im.convert("RGB"))
            grey = Image.new("L", im.size, 40)
            Image.merge("RGBA", (grey, grey, grey, ImageOps.autocontrast(a))).save(out("BaseColor"))
            written.append("BaseColor")
    else:
        key = next((k for k in CARDS if slot.startswith(k)), None)
        src = resolve(export_dir, CARDS[key]) if key else None
        if src:
            r, g, _, _ = load(src, "RGBA").split()
            grey = Image.new("L", r.size, 128)
            Image.merge("RGBA", (grey, grey, grey, r)).save(out("BaseColor"))
            # Attribute G runs tip (dark) -> root (bright); the hair shader wants 0 at the root.
            ImageOps.invert(g).save(out("RootTip"))
            written += ["BaseColor", "RootTip"]
    print(f"{slot}: {', '.join(written) or 'no textures (shader defaults)'}")


def main():
    export_dir = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "_cache", "mh_export"))
    tex_dir = os.path.join(OUT_DIR, "Textures")
    os.makedirs(tex_dir, exist_ok=True)
    fbx = os.path.join(OUT_DIR, "Krypton_MH.fbx")
    manifest = os.path.join(ROOT, "_cache", "metahuman_manifest.json")
    if os.path.exists(manifest):
        os.remove(manifest)
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-P", os.path.join(ROOT, "blender_metahuman.py"), "--",
                        export_dir, fbx, manifest], capture_output=True, text=True, encoding="utf-8", errors="replace")
    print("\n".join(l for l in (r.stdout + r.stderr).splitlines() if l.startswith("[mh]") or "Error" in l or "Traceback" in l
                    or l.startswith("  File") or l.strip().startswith(("raise", "^"))))
    if r.returncode != 0 or not os.path.exists(manifest):
        raise SystemExit("Blender conversion failed")
    for slot in json.load(open(manifest, encoding="utf-8")):
        build(slot, export_dir, tex_dir)
    print(f"done -> {fbx}")


if __name__ == "__main__":
    main()
