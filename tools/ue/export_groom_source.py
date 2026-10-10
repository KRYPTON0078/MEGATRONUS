"""Export the template head that the MetaHuman grooms were authored on (GroomBindingAsset source mesh), so
tools/blender_metahuman.py can fit the card meshes onto Krypton's head (same MetaHuman head topology)."""
import json
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from krypton_export import OUT, export_asset, fbx_options  # noqa: E402

info = {}
registry = unreal.AssetRegistryHelpers.get_asset_registry()
for data in registry.get_assets_by_path("/Game/Krypton/Built/Krypton/Grooms", recursive=True):
    if str(data.asset_class_path.asset_name) != "GroomBindingAsset":
        continue
    b = data.get_asset()
    entry = {}
    for prop in ("source_skeletal_mesh", "target_skeletal_mesh", "groom", "binding_type", "num_interpolation_points",
                 "matching_section", "source_geometry_cache", "target_geometry_cache"):
        try:
            v = b.get_editor_property(prop)
            entry[prop] = v.get_path_name() if hasattr(v, "get_path_name") else str(v)
        except Exception as e:
            entry[prop] = "ERR " + str(e)[:120]
    info[str(data.asset_name)] = entry
    src = b.get_editor_property("source_skeletal_mesh")
    if src is not None:
        fbx = os.path.join(OUT, "groom_source", src.get_name() + ".fbx")
        os.makedirs(os.path.dirname(fbx), exist_ok=True)
        if not os.path.exists(fbx):
            export_asset(src, fbx, fbx_options(False))
        entry["source_fbx"] = fbx
with open(os.path.join(OUT, "groom_bindings.json"), "w", encoding="utf-8") as f:
    json.dump(info, f, indent=1)
