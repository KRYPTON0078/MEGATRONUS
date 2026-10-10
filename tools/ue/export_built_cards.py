"""Replace the template groom cards in tools/_cache/mh_export/fbx with the ones the Optimized assembly
(tools/ue/krypton_assemble.py) fitted to Krypton's head; the Optional/Grooms originals sit on the archetype head.

UnrealEditor-Cmd KryptonMH.uproject -run=pythonscript -script=tools/ue/export_built_cards.py
"""
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from krypton_export import OUT, export_asset, fbx_options  # noqa: E402

GROOMS = os.environ.get("KRYPTON_GROOMS", "Hair_S_SideSweptFringe,Eyebrows_M_Natural").split(",")
for groom in GROOMS:
    path = f"/Game/Krypton/Built/Krypton/Grooms/{groom}_CardsMesh_Group0_LOD0"
    mesh = unreal.load_asset(path)
    if mesh is None:
        unreal.log_error(f"[krypton] fitted cards missing: {path}")
        continue
    export_asset(mesh, os.path.join(OUT, "fbx", f"{groom}_Cards_LOD0.fbx"), fbx_options(False))
    unreal.log(f"[krypton] fitted cards exported: {groom}")
