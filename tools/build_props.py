"""Poly Haven cache -> Unity: LOD'd FBX (Blender headless) + URP-ready textures + material manifest.

python tools/build_props.py            # all assets in PROPS
python tools/build_props.py shrub_02   # selected

Output per asset: CYPHER/Assets/_Project/Art/Props/<asset>/<asset>.fbx, Textures/<mat>_{BaseMap,Normal,MetalSmooth}.png,
materials.json ([{name, alphaClip, transparent}]) consumed by UmCampusDressing in Unity.
"""
import json
import os
import subprocess
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.abspath(__file__))
CACHE = os.path.join(ROOT, "_cache", "polyhaven")
OUT = os.path.join(ROOT, "..", "CYPHER", "Assets", "_Project", "Art", "Props")
BLENDER = r"C:\Program Files\Blender Foundation\Blender 4.5\blender.exe"
TEX = 2048  # Ultra canopy detail; LODs still cull distant tris

# asset -> LOD triangle budgets (empty = single mesh)
PROPS = {
    "jacaranda_tree": "320000,120000,40000,12000",
    "island_tree_01": "320000,120000,40000,12000",
    "island_tree_02": "260000,100000,32000,10000",
    "shrub_02": "",
    "shrub_03": "",
    "shrub_04": "",
    "painted_wooden_bench": "",
    "metal_trash_can": "",
    "planter_box_02": "",
}


def textures(asset, out_dir):
    gltf = json.load(open(os.path.join(CACHE, asset, f"{asset}_2k.gltf"), encoding="utf-8"))
    tex_dir = os.path.join(CACHE, asset, "textures")
    uri = lambda ti: os.path.join(CACHE, asset, gltf["images"][gltf["textures"][ti]["source"]]["uri"])
    os.makedirs(os.path.join(out_dir, "Textures"), exist_ok=True)
    manifest = []
    for m in gltf["materials"]:
        name = m["name"]
        pbr = m.get("pbrMetallicRoughness", {})
        mode = m.get("alphaMode", "OPAQUE")
        diff = Image.open(uri(pbr["baseColorTexture"]["index"])).convert("RGB")
        stem = name if name.startswith(asset) else f"{asset}_{name}"
        suffix = stem[len(asset):]  # "", "_leaves", ...
        alpha_path = os.path.join(tex_dir, f"{asset}{suffix}_alpha_2k.png")
        clip = os.path.exists(alpha_path)
        if clip:
            a = Image.open(alpha_path).convert("L").resize(diff.size)
            diff = diff.copy(); diff.putalpha(a)
        diff.resize((TEX, TEX), Image.LANCZOS).save(os.path.join(out_dir, "Textures", f"{name}_BaseMap.png"))
        if "normalTexture" in m:
            Image.open(uri(m["normalTexture"]["index"])).convert("RGB").resize((TEX, TEX), Image.LANCZOS) \
                .save(os.path.join(out_dir, "Textures", f"{name}_Normal.png"))
        if "metallicRoughnessTexture" in pbr:
            arm = Image.open(uri(pbr["metallicRoughnessTexture"]["index"])).convert("RGB").resize((TEX, TEX), Image.LANCZOS)
            ao, rough, metal = arm.split()
            smooth = rough.point(lambda v: 255 - v)
            Image.merge("RGBA", (metal, ao, Image.new("L", arm.size, 0), smooth)) \
                .save(os.path.join(out_dir, "Textures", f"{name}_MetalSmooth.png"))
        manifest.append(dict(name=name, alphaClip=clip or mode == "MASK", transparent=(mode == "BLEND" and not clip)))
    json.dump(manifest, open(os.path.join(out_dir, "materials.json"), "w"), indent=1)


def build(asset):
    out_dir = os.path.join(OUT, asset)
    os.makedirs(out_dir, exist_ok=True)
    src = os.path.join(CACHE, asset, f"{asset}_2k.gltf")
    dst = os.path.join(out_dir, f"{asset}.fbx")
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-P", os.path.join(ROOT, "blender_lod.py"), "--",
                        src, dst, PROPS[asset]], capture_output=True, text=True, encoding="utf-8", errors="replace")
    lines = [l for l in r.stdout.splitlines() + r.stderr.splitlines() if "[lod]" in l or "Error" in l or "Traceback" in l]
    print("\n".join(lines))
    textures(asset, out_dir)
    print(f"{asset}: textures + manifest ok")


if __name__ == "__main__":
    for a in (sys.argv[1:] or PROPS):
        build(a)
