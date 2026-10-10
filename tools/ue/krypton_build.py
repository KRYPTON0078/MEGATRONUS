"""Create Krypton (MetaHuman) from the Kelvin preset, dress him, run the cloud steps and assemble him.

Run via tools/ue/run_ue.ps1 -Script tools/ue/krypton_build.py
Writes portraits to tools/_cache/krypton_*.png and an inventory of built assets to tools/_cache/krypton_build.json.
"""
import json
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from mh_common import CACHE, SUB, Ticker, duplicate, log, make_capture, shoot, wait_for_shaders  # noqa: E402

PRESET = os.environ.get("KRYPTON_PRESET", "Kelvin")
ASSET = "/Game/Krypton/Krypton"
BUILD_DIR = "/Game/Krypton/Built"
GROOMS = "/MetaHumanCharacter/Optional/Grooms/Bindings"
WARDROBE = {
    "Hair": f"{GROOMS}/Hair/WI_Hair_S_SideSweptFringe",
    "Eyebrows": f"{GROOMS}/Eyebrows/WI_Eyebrows_M_Natural",
    "Outfits": "/MetaHumanCharacter/Optional/Clothing/WI_DefaultGarment",
}
# Zenitex cyberpunk-lite: near-black shirt with a cyan accent, charcoal trousers
OUTFIT_COLORS = {
    "PrimaryColorShirt": unreal.LinearColor(0.02, 0.022, 0.026, 1),
    "SecondaryColorShirt": unreal.LinearColor(0.0, 0.55, 0.65, 1),
    "PrimaryColorPants": unreal.LinearColor(0.035, 0.035, 0.04, 1),
    "SecondaryColorPants": unreal.LinearColor(0.02, 0.02, 0.02, 1),
}


def collection_state(character):
    coll = character.internal_collection
    state = {}
    for slot in coll.get_slot_names():
        keys = coll.get_item_keys_for_slot(str(slot))
        state[str(slot)] = [str(coll.get_item_display_name(k)) for k in keys]
    return state


def dress(character):
    coll = character.internal_collection
    instance = coll.default_instance
    keys = {}
    for slot, path in WARDROBE.items():
        item = unreal.load_asset(path)
        if item is None:
            log(f"wardrobe item missing: {path}")
            continue
        key = coll.try_add_item_from_wardrobe_item(slot, item)
        instance.try_add_slot_selection(unreal.MetaHumanPipelineSlotSelection(slot_name=slot, selected_item=key))
        keys[slot] = key
        log(f"selected {slot}: {path.rsplit('/', 1)[-1]}")
    return keys


def set_params(character, keys):
    instance = character.internal_collection.default_instance
    report = {}
    for slot, key in keys.items():
        params = instance.get_instance_parameters(item_path=unreal.MetaHumanPaletteItemPath(item_key=key))
        report[slot] = [str(p.name) for p in params]
        for p in params:
            name = str(p.name)
            if slot == "Hair" and name == "Melanin":
                p.set_float(value=0.92)
            elif slot == "Hair" and name == "Redness":
                p.set_float(value=0.1)
            elif slot == "Eyebrows" and name == "Melanin":
                p.set_float(value=0.9)
            elif slot == "Outfits" and name in OUTFIT_COLORS:
                p.set_color(value=OUTFIT_COLORS[name])
    return report


def inventory(path):
    registry = unreal.AssetRegistryHelpers.get_asset_registry()
    registry.scan_paths_synchronous([path], True)
    out = {}
    for data in registry.get_assets_by_path(path, recursive=True):
        out.setdefault(str(data.asset_class_path.asset_name), []).append(str(data.package_name))
    return {k: sorted(v) for k, v in out.items()}


def run():
    report = {"preset": PRESET}
    character = duplicate(f"/MetaHumanCharacter/Optional/Presets/{PRESET}", ASSET)
    if character is None or not SUB.try_add_object_to_edit(character):
        raise RuntimeError("could not open Krypton for edit")
    log(f"Krypton created from {PRESET}")
    report["slots_before"] = collection_state(character)

    keys = dress(character)
    cap, rt = make_capture()
    actor = SUB.spawn_meta_human_actor(character, True)
    SUB.assemble_for_preview(character=character)
    yield 5
    yield from wait_for_shaders()
    yield 10
    report["params"] = set_params(character, keys)
    SUB.assemble_for_preview(character=character)
    unreal.EditorAssetLibrary.save_loaded_asset(character, False)
    yield 5
    yield from wait_for_shaders()
    yield 10
    shoot(cap, rt, unreal.Vector(0, 0, 160), 110, 162, os.path.join(CACHE, "krypton_face.png"))
    shoot(cap, rt, unreal.Vector(0, 0, 160), 110, 162, os.path.join(CACHE, "krypton_face34.png"), yaw=35)
    shoot(cap, rt, unreal.Vector(0, 0, 95), 420, 110, os.path.join(CACHE, "krypton_body.png"))
    log(f"dressed portraits captured; params {report['params']}")

    log("requesting auto-rigging with blendshapes (cloud)")
    rig = unreal.MetaHumanCharacterAutoRiggingRequestParams()
    rig.blocking = True
    rig.report_progress = False
    rig.rig_type = unreal.MetaHumanRigType.JOINTS_AND_BLEND_SHAPES
    SUB.request_auto_rigging(character, rig)
    yield 2
    unreal.EditorAssetLibrary.save_loaded_asset(character, False)

    log("requesting high-resolution texture sources (cloud)")
    tex = unreal.MetaHumanCharacterTextureRequestParams()
    tex.blocking = True
    tex.report_progress = False
    SUB.request_texture_sources(character, tex)
    report["has_high_res_textures"] = bool(character.has_high_resolution_textures)
    log(f"high-res textures: {report['has_high_res_textures']}")
    yield 2
    unreal.EditorAssetLibrary.save_loaded_asset(character, False)

    report["can_build"] = bool(SUB.can_build_meta_human(character, True))
    log(f"can build: {report['can_build']}")
    if report["can_build"]:
        params = unreal.MetaHumanCharacterEditorBuildParameters()
        params.pipeline_type = unreal.MetaHumanDefaultPipelineType.OPTIMIZED
        params.pipeline_quality = unreal.MetaHumanQualityLevel.HIGH
        params.absolute_build_path = BUILD_DIR
        params.common_folder_path = BUILD_DIR + "/Common"
        params.enable_wardrobe_item_validation = False
        SUB.build_meta_human(character=character, params=params)
        log("optimized assembly built")
        yield 5
        report["built"] = inventory(BUILD_DIR)

    actor.destroy_actor()
    SUB.remove_object_to_edit(character)
    with open(os.path.join(CACHE, "krypton_build.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, indent=1, default=str)
    unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)


Ticker(run())
