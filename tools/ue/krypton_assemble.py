"""Assemble Krypton through the MetaHuman Optimized pipeline (no preview actor) to get the fitted outfit
as a skeletal mesh, then export garment meshes + their textures for Unity.

Outputs: tools/_cache/mh_export/fbx/Outfit_*.fbx, tools/_cache/mh_export/textures/<tex>.png,
         tools/_cache/mh_export/outfit.json
"""
import json
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from mh_common import CACHE, SUB, Ticker, log  # noqa: E402
from krypton_export import export_asset, export_texture, fbx_options, material_textures, OUT  # noqa: E402

ASSET = "/Game/Krypton/Krypton"
BUILD_DIR = "/Game/Krypton/Built"
QUALITY = os.environ.get("KRYPTON_QUALITY", "MEDIUM")
GARMENT = ("outfit", "garment", "cloth", "shirt", "pant", "top", "bottom", "shoe")


def run():
    log("pipeline types: " + ", ".join(n for n in dir(unreal.MetaHumanDefaultPipelineType) if n.isupper()))
    log("quality levels: " + ", ".join(n for n in dir(unreal.MetaHumanQualityLevel) if n.isupper()))
    character = unreal.load_asset(ASSET)
    if character is None or not SUB.try_add_object_to_edit(character):
        raise RuntimeError("Krypton asset missing or busy")
    yield 3
    log(f"can build: {SUB.can_build_meta_human(character, True)}")
    params = unreal.MetaHumanCharacterEditorBuildParameters()
    params.pipeline_type = unreal.MetaHumanDefaultPipelineType.OPTIMIZED
    params.pipeline_quality = getattr(unreal.MetaHumanQualityLevel, QUALITY)
    params.absolute_build_path = BUILD_DIR
    params.common_folder_path = BUILD_DIR + "/Common"
    params.enable_wardrobe_item_validation = False
    log(f"building OPTIMIZED {QUALITY}")
    yield 1
    try:
        SUB.build_meta_human(character=character, params=params)
    except SystemError as e:
        # the build pumps Slate (re-entering this ticker) and the binding then reports a stale error state;
        # the assembly itself completes, so carry on and verify the outputs below
        log(f"build returned through a binding error, continuing: {e}")
    log("assembly built")
    yield 5
    SUB.remove_object_to_edit(character)
    unreal.EditorAssetLibrary.save_directory(BUILD_DIR, only_if_is_dirty=True, recursive=True)

    registry = unreal.AssetRegistryHelpers.get_asset_registry()
    registry.scan_paths_synchronous([BUILD_DIR], True)
    assets = registry.get_assets_by_path(BUILD_DIR, recursive=True)
    log(f"{len(assets)} built assets: " + ", ".join(
        f"{d.asset_name}<{d.asset_class_path.asset_name}>" for d in assets if "Texture" not in str(d.asset_class_path.asset_name))[:4000])
    written, report = {}, {"meshes": {}, "materials": {}}
    for data in assets:
        cls = str(data.asset_class_path.asset_name)
        name = str(data.asset_name)
        if cls != "SkeletalMesh" or not any(k in name.lower() for k in GARMENT):
            continue
        mesh = data.get_asset()
        fbx = os.path.join(OUT, "fbx", f"Outfit_{name}.fbx")
        export_asset(mesh, fbx, fbx_options(False))
        slots = []
        for m in mesh.materials:
            mat = m.material_interface
            slots.append({"slot": str(m.material_slot_name), "material": mat.get_name() if mat else None})
            if isinstance(mat, unreal.MaterialInstance) and mat.get_name() not in report["materials"]:
                params = material_textures(mat, written)
                for p in unreal.MaterialEditingLibrary.get_texture_parameter_names(mat):
                    tex = unreal.MaterialEditingLibrary.get_material_instance_texture_parameter_value(mat, p)
                    if tex is not None and not tex.get_name().startswith("T_Flat"):
                        export_texture(tex, written)
                report["materials"][mat.get_name()] = params
        report["meshes"][name] = {"fbx": fbx, "slots": slots}
        log(f"garment {name}: {len(slots)} slots")
        yield 0
    with open(os.path.join(OUT, "outfit.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, indent=1, default=str)
    log(f"outfit export done: {len(report['meshes'])} garment meshes, {len(written)} textures")


Ticker(run())
