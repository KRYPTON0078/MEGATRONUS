"""Dump the MetaHuman Creator Python surface and shipped wardrobe/preset assets to tools/_cache/ue_probe.json."""
import json
import os

import unreal

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "_cache", "ue_probe.json")
ROOTS = ["/MetaHumanCharacter", "/MetaHumanSDK"]


def members(cls_name):
    cls = getattr(unreal, cls_name, None)
    if cls is None:
        return None
    return sorted(m for m in dir(cls) if not m.startswith("_"))


def docs(cls_name, names):
    cls = getattr(unreal, cls_name)
    return {n: (getattr(cls, n).__doc__ or "").strip()[:900] for n in names if hasattr(cls, n)}


registry = unreal.AssetRegistryHelpers.get_asset_registry()
registry.scan_paths_synchronous(ROOTS, True)
counts, assets = {}, {}
for root in ROOTS:
    for data in registry.get_assets_by_path(root, recursive=True):
        cls = str(data.asset_class_path.asset_name)
        counts[cls] = counts.get(cls, 0) + 1
        if cls in ("MetaHumanWardrobeItem", "MetaHumanCharacter", "MetaHumanCollection", "MetaHumanCharacterPalette",
                   "GroomBindingAsset", "ChaosOutfitAsset"):
            assets.setdefault(cls, []).append(str(data.package_name))

report = {
    "counts": counts,
    "assets": {k: sorted(v) for k, v in assets.items()},
    "classes": {n: members(n) for n in (
        "MetaHumanCharacter", "MetaHumanCharacterSkinProperties", "MetaHumanCharacterBodyConstraint",
        "MetaHumanCharacterEyesSettings", "MetaHumanCharacterHeadModelSettings", "MetaHumanCollection",
        "MetaHumanCharacterInstance", "MetaHumanCharacterTemplateType", "MetaHumanCharacterAutoRiggingRequestParams",
        "MetaHumanCharacterTextureRequestParams", "MetaHumanRigType")},
    "docs": docs("MetaHumanCharacterEditorSubsystem", [
        "get_body_constraints", "set_body_constraints", "get_face_model_coefficients", "set_face_model_coefficients",
        "get_preset_body_key_points", "commit_body_state", "commit_face_state", "commit_eyes_settings",
        "commit_head_model_settings", "spawn_meta_human_actor", "request_texture_sources", "request_auto_rigging"]),
    "export_docs": docs("MetaHumanCharacterExportBlueprintLibrary", ["export_dcc", "export_geometry", "export_materials"]),
}
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(report, f, indent=1)
unreal.log(f"[krypton] probe written to {OUT}")
