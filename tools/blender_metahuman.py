"""Headless Blender: MetaHuman DCC export -> one Unity humanoid FBX (Krypton_MH.fbx).

blender -b -P tools/blender_metahuman.py -- <export_dir> <out_fbx> <manifest_json>

- imports every FBX in the export (body, face, hair/brow/lash cards, clothing)
- merges the face skeleton (FACIAL_* joints) into the body skeleton, so Unity sees a single Humanoid rig
- keeps LOD0 only and all blendshapes (no modifiers applied)
- drops translucent helper layers (eyeshell, eyeEdge, cartilage, saliva, peach fuzz)
- renames objects + material slots to MH_Face / MH_Body / MH_Eye / MH_Teeth / MH_Lashes / MH_Brows /
  MH_Hair / MH_Beard / MH_Mustache / MH_Cloth_* (KryptonMetaHumanSetup + AppearanceApplier rely on these)
- writes a manifest {slot: [source image paths]} for tools/metahuman_to_unity.py to process with Pillow
"""
import json
import os
import re
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
EXPORT_DIR, OUT_FBX, MANIFEST = argv[0], argv[1], argv[2]

DROP = re.compile(r"eyeshell|eye_shell|eyeedge|eye_edge|cartilage|saliva|peachfuzz|peach_fuzz", re.I)
LOD = re.compile(r"lod_?(\d+)", re.I)
SLOTS = [
    ("MH_Eye", re.compile(r"eye_?(left|right)|eyeball|^eye_", re.I)),
    ("MH_Lashes", re.compile(r"lash", re.I)),
    ("MH_Brows", re.compile(r"brow", re.I)),
    ("MH_Teeth", re.compile(r"teeth|tooth|tongue|mouth", re.I)),
    ("MH_Mustache", re.compile(r"mustache|moustache", re.I)),
    ("MH_Beard", re.compile(r"beard", re.I)),
    ("MH_Hair", re.compile(r"hair", re.I)),
    ("MH_Cloth_Shoes", re.compile(r"shoe|boot|sneaker", re.I)),
    ("MH_Cloth_Pants", re.compile(r"bottom|pant|jean|trouser|short", re.I)),
    ("MH_Cloth_Top", re.compile(r"top|shirt|hoodie|jacket|tee|sweater|coat", re.I)),
    ("MH_Face", re.compile(r"head|face", re.I)),
    ("MH_Body", re.compile(r"body|torso|combined", re.I)),
]


def log(msg):
    print(f"[mh] {msg}", flush=True)


bpy.ops.wm.read_factory_settings(use_empty=True)
fbx_files = []
for root, _, files in os.walk(EXPORT_DIR):
    fbx_files += [os.path.join(root, f) for f in files if f.lower().endswith(".fbx")]
if not fbx_files:
    raise SystemExit(f"[mh] no FBX files under {EXPORT_DIR}")
for f in sorted(fbx_files):
    log(f"import {os.path.relpath(f, EXPORT_DIR)}")
    bpy.ops.import_scene.fbx(filepath=f, use_custom_normals=True, ignore_leaf_bones=True,
                             automatic_bone_orientation=False, use_anim=False)

scene = bpy.context.scene
arms = [o for o in scene.objects if o.type == "ARMATURE"]
if not arms:
    raise SystemExit("[mh] no armature found")


def bone_names(a):
    return {b.name for b in a.data.bones}


body = max(arms, key=lambda a: (("pelvis" in bone_names(a)), sum(not b.startswith("FACIAL") for b in bone_names(a))))
log(f"body skeleton: {body.name} ({len(body.data.bones)} bones)")

# --- merge every other skeleton (face, grooms, clothing) into the body skeleton ------------------
others = [a for a in arms if a is not body]
for other in others:
    missing = [b for b in other.data.bones if b.name not in bone_names(body)]
    if missing:
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = body
        body.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        ebs = body.data.edit_bones
        to_body = body.matrix_world.inverted() @ other.matrix_world
        # parents first so every new bone can attach
        for b in sorted(missing, key=lambda b: len(b.parent_recursive)):
            eb = ebs.new(b.name)
            eb.matrix = to_body @ b.matrix_local
            eb.length = max(b.length, 1e-4)
            if b.parent is not None and b.parent.name in ebs:
                eb.parent = ebs[b.parent.name]
            eb.use_deform = b.use_deform
        bpy.ops.object.mode_set(mode="OBJECT")
        log(f"merged {len(missing)} bones from {other.name}")
    for o in scene.objects:
        if o.type != "MESH":
            continue
        if o.parent is other:
            mw = o.matrix_world.copy()
            o.parent = body
            o.matrix_world = mw
        for m in o.modifiers:
            if m.type == "ARMATURE" and m.object is other:
                m.object = body
    bpy.data.objects.remove(other, do_unlink=True)

# --- keep LOD0 meshes, drop helpers --------------------------------------------------------------
meshes = [o for o in scene.objects if o.type == "MESH"]
for o in meshes:
    m = LOD.search(o.name)
    if (m and int(m.group(1)) > 0) or DROP.search(o.name) or any(DROP.search(s.name) for s in o.material_slots if s.material):
        bpy.data.objects.remove(o, do_unlink=True)
meshes = [o for o in scene.objects if o.type == "MESH"]
for o in meshes:
    if not any(m.type == "ARMATURE" for m in o.modifiers):
        mod = o.modifiers.new("Armature", "ARMATURE")
        mod.object = body
    if o.parent is not body:
        mw = o.matrix_world.copy()
        o.parent = body
        o.matrix_world = mw


def classify(name):
    for slot, rx in SLOTS:
        if rx.search(name):
            return slot
    return None


def images_of(mat):
    out = []
    if mat and mat.use_nodes:
        for n in mat.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image and n.image.filepath:
                out.append(bpy.path.abspath(n.image.filepath))
    return out


manifest = {}
used = {}
for o in meshes:
    slot_obj = classify(o.name)
    for s in o.material_slots:
        mat = s.material
        if mat and mat.name in manifest:
            continue  # shared material already renamed via another mesh
        slot = classify(mat.name if mat else "") or slot_obj or "MH_Misc"
        n = used.get(slot, 0)
        used[slot] = n + 1
        name = slot if n == 0 else f"{slot}_{n}"
        manifest.setdefault(name, {"images": images_of(mat), "source": (mat.name if mat else o.name)})
        if mat:
            mat.name = name
        else:
            s.material = bpy.data.materials.new(name)
    o.name = o.data.name = classify(o.name) or (o.material_slots[0].material.name if o.material_slots else o.name)
    log(f"mesh {o.name}: {len(o.data.polygons)} polys, {len(o.data.shape_keys.key_blocks) if o.data.shape_keys else 0} blendshapes")

body.name = "Krypton_MH_Rig"
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
for o in meshes:
    o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=OUT_FBX, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    use_mesh_modifiers=False, mesh_smooth_type="OFF", use_tspace=True,
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
    armature_nodetype="NULL", bake_anim=False, path_mode="STRIP", embed_textures=False)
with open(MANIFEST, "w", encoding="utf-8") as f:
    json.dump(manifest, f, indent=1)
log(f"wrote {OUT_FBX} ({len(meshes)} meshes, {len(body.data.bones)} bones) + manifest")
