"""Headless Blender: MetaHuman export (tools/ue/krypton_export.py) -> one Unity humanoid FBX (Krypton_MH.fbx).

blender -b -P tools/blender_metahuman.py -- <export_dir> <out_fbx> <manifest_json>

- imports <export_dir>/fbx/*.fbx: Krypton_Body, Krypton_Head (FACIAL_* joints + blendshapes), groom card
  meshes (*_Cards_LOD0) and assembled garments (Outfit_*)
- merges the face skeleton into the body skeleton, so Unity sees a single Humanoid rig
- binds the static groom cards rigidly to the head bone
- names material slots from Unreal's slot names (<export_dir>/manifest.json) and deletes the translucent
  helper layers (eyeshell, eyeEdge, cartilage, saliva) that need UE-only shaders
- slots: MH_Face / MH_Body / MH_Eye / MH_Teeth / MH_Lashes / MH_Brows / MH_Hair / MH_Cloth_*
  (KryptonMetaHumanSetup + AppearanceApplier rely on these)
- writes {slot: {"source": ue slot / object}} for tools/metahuman_to_unity.py
"""
import json
import os
import re
import sys

import bmesh
import bpy
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:]
EXPORT_DIR, OUT_FBX, MANIFEST = argv[0], argv[1], argv[2]

DROP = re.compile(r"eyeshell|eye_shell|eyeedge|eye_edge|cartilage|saliva|lacrimal|peachfuzz|^m_hide$", re.I)
UNUSED_LOD = re.compile(r"_lod[1-9]\d*_|_lod57_", re.I)
SLOTS = [
    ("MH_Lashes", re.compile(r"lash", re.I)),
    ("MH_Brows", re.compile(r"brow", re.I)),
    ("MH_Eye", re.compile(r"eye_?(left|right)|eyeball|^eye_", re.I)),
    ("MH_Teeth", re.compile(r"teeth|tooth|tongue|mouth", re.I)),
    ("MH_Cloth_Shoes", re.compile(r"shoe|boot|sneaker", re.I)),
    ("MH_Cloth_Pants", re.compile(r"bottom|pant|jean|trouser|short", re.I)),
    ("MH_Cloth_Top", re.compile(r"top|shirt|hoodie|jacket|t_?shirt|sweater|coat|outfit|garment|cloth", re.I)),
    ("MH_Mustache", re.compile(r"mustache|moustache", re.I)),
    ("MH_Beard", re.compile(r"beard", re.I)),
    ("MH_Hair", re.compile(r"hair", re.I)),
    ("MH_Face", re.compile(r"head|face", re.I)),
    ("MH_Body", re.compile(r"body|torso|combined", re.I)),
]


def log(msg):
    print(f"[mh] {msg}", flush=True)


def classify(name):
    for slot, rx in SLOTS:
        if rx.search(name or ""):
            return slot
    return None


ue = {}
ue_manifest = os.path.join(EXPORT_DIR, "manifest.json")
if os.path.exists(ue_manifest):
    ue = json.load(open(ue_manifest, encoding="utf-8")).get("meshes", {})
outfit_manifest = os.path.join(EXPORT_DIR, "outfit.json")
if os.path.exists(outfit_manifest):
    ue.update(json.load(open(outfit_manifest, encoding="utf-8")).get("meshes", {}))

bpy.ops.wm.read_factory_settings(use_empty=True)
fbx_dir = os.path.join(EXPORT_DIR, "fbx")
fbx_files = sorted(os.path.join(fbx_dir, f) for f in os.listdir(fbx_dir) if f.lower().endswith(".fbx"))
if not fbx_files:
    raise SystemExit(f"[mh] no FBX files under {fbx_dir}")

source_of = {}  # object name -> fbx stem (UE mesh name)
for f in fbx_files:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f, use_custom_normals=True, ignore_leaf_bones=True,
                             automatic_bone_orientation=False, use_anim=False)
    stem = os.path.splitext(os.path.basename(f))[0]
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        source_of[o.name] = stem
    log(f"import {stem}: {len(new)} objects")

scene = bpy.context.scene
arms = [o for o in scene.objects if o.type == "ARMATURE"]
if not arms:
    raise SystemExit("[mh] no armature found")


def bone_names(a):
    return {b.name for b in a.data.bones}


body = max(arms, key=lambda a: (("pelvis" in bone_names(a)), sum(not b.startswith("FACIAL") for b in bone_names(a))))
log(f"body skeleton: {body.name} ({len(body.data.bones)} bones)")

# --- UE slot names onto material slots (before any merging renames things) ------------------------
for o in [o for o in scene.objects if o.type == "MESH"]:
    stem = source_of.get(o.name, "")
    slots = ue.get(stem, {}).get("slots") or ue.get(stem.replace("Outfit_", ""), {}).get("slots")
    if slots and len(slots) == len(o.material_slots):
        for i, s in enumerate(o.material_slots):
            s.material = bpy.data.materials.new(slots[i]["slot"]) if s.material is None else s.material.copy()
            s.material.name = slots[i]["slot"]
    else:
        for s in o.material_slots:
            s.material = s.material.copy() if s.material else bpy.data.materials.new(o.name)
            s.material.name = stem or o.name
        if not o.material_slots:
            o.data.materials.append(bpy.data.materials.new(stem or o.name))

# --- merge every other skeleton (face, garments) into the body skeleton ----------------------------
for other in [a for a in arms if a is not body]:
    missing = [b for b in other.data.bones if b.name not in bone_names(body)]
    if missing:
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = body
        body.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        ebs = body.data.edit_bones
        to_body = body.matrix_world.inverted() @ other.matrix_world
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

head_bone = "head" if "head" in bone_names(body) else next(b for b in bone_names(body) if b.lower().startswith("head"))
meshes = [o for o in scene.objects if o.type == "MESH"]

# --- drop helper layers + unused LOD slots ----------------------------------------------------------
for o in meshes:
    drop = {i for i, s in enumerate(o.material_slots)
            if s.material and (DROP.search(s.material.name) or UNUSED_LOD.search(s.material.name))}
    if drop:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        faces = [f for f in bm.faces if f.material_index in drop]
        bmesh.ops.delete(bm, geom=faces, context="FACES")
        loose = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
        bm.to_mesh(o.data)
        bm.free()
        o.data.update()
        log(f"{o.name}: dropped {len(faces)} helper faces")
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.material_slot_remove_unused()

# --- every mesh skinned to the body skeleton; static groom cards ride the head bone ----------------
for o in meshes:
    arm_mod = next((m for m in o.modifiers if m.type == "ARMATURE"), None)
    if arm_mod is None:
        mw = o.matrix_world.copy()
        vg = o.vertex_groups.new(name=head_bone)
        vg.add(range(len(o.data.vertices)), 1.0, "REPLACE")
        arm_mod = o.modifiers.new("Armature", "ARMATURE")
        o.matrix_world = mw
        log(f"{o.name}: rigid to {head_bone}")
    arm_mod.object = body
    if o.parent is not body:
        mw = o.matrix_world.copy()
        o.parent = body
        o.matrix_world = mw



def make_shoes(body_mesh, ankle=0.115, thickness=0.006):
    """Shoe shell from the body's own feet (the default MetaHuman garment is barefoot): faces below the ankle,
    pushed out along their normals, with the body's skin weights so it deforms with the foot."""
    mw = body_mesh.matrix_world
    local_thickness = thickness / mw.to_scale().x
    bm = bmesh.new()
    bm.from_mesh(body_mesh.data)
    below = {v for v in bm.verts if (mw @ v.co).z < ankle}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(v in below for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * local_thickness
    me = bpy.data.meshes.new("MH_Cloth_Shoes")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
        p.material_index = 0
    me.materials.clear()
    me.materials.append(bpy.data.materials.new("MH_Cloth_Shoes"))
    shoes = bpy.data.objects.new("MH_Cloth_Shoes", me)
    scene.collection.objects.link(shoes)
    for vg in body_mesh.vertex_groups:
        shoes.vertex_groups.new(name=vg.name)
    shoes.parent = body
    shoes.matrix_world = mw.copy()
    shoes.modifiers.new("Armature", "ARMATURE").object = body
    log(f"shoes: {len(me.polygons)} polys from {body_mesh.name}")
    return shoes


def hide_covered_skin(body_mesh, garments, reach=0.05, start=0.01):
    """Deletes body faces whose vertices all sit under a garment (outward ray hits cloth within `reach`), so
    skin can't poke through clothes when they deform differently. Hems keep skin: their rays miss the cloth."""
    verts, polys = [], []
    for g in garments:
        base = len(verts)
        verts += [g.matrix_world @ v.co for v in g.data.vertices]
        polys += [[base + i for i in p.vertices] for p in g.data.polygons]
    if not polys:
        return
    tree = BVHTree.FromPolygons(verts, polys)
    mw = body_mesh.matrix_world
    nmat = mw.to_3x3().inverted().transposed()
    bm = bmesh.new()
    bm.from_mesh(body_mesh.data)
    bm.normal_update()
    covered = set()
    for v in bm.verts:
        n = (nmat @ v.normal).normalized()
        if tree.ray_cast(mw @ v.co - n * start, n, reach + start)[0] is not None:
            covered.add(v)
    faces = [f for f in bm.faces if all(v in covered for v in f.verts)]
    bmesh.ops.delete(bm, geom=faces, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(body_mesh.data)
    bm.free()
    body_mesh.data.update()
    log(f"{body_mesh.name}: hid {len(faces)} faces under {[g.name for g in garments]}")


body_mesh = next((o for o in meshes if source_of.get(o.name) == "Krypton_Body"), None)
if body_mesh is not None and not any(classify(source_of.get(o.name, "")) == "MH_Cloth_Shoes" for o in meshes):
    meshes.append(make_shoes(body_mesh))
if body_mesh is not None:
    garments = [o for o in meshes if o is not body_mesh and
                (o.name.startswith("MH_Cloth") or (classify(source_of.get(o.name, "")) or "").startswith("MH_Cloth"))]
    hide_covered_skin(body_mesh, garments)

SHARED = {"MH_Eye", "MH_Lashes"}  # left/right eyes, lash LOD variants: one material each
manifest = {}
used = {}
shared = {}
for o in meshes:
    stem = source_of.get(o.name, o.name)
    obj_slot = classify(stem)
    for s in o.material_slots:
        if s.material.name in manifest:
            continue
        slot = classify(s.material.name) or obj_slot or "MH_Misc"
        if slot in shared:
            s.material = shared[slot]
            continue
        n = used.get(slot, 0)
        used[slot] = n + 1
        name = slot if n == 0 else f"{slot}_{n}"
        manifest[name] = {"source": s.material.name, "object": stem}
        s.material.name = name
        if slot in SHARED:
            shared[slot] = s.material
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.material_slot_remove_unused()
    o.name = o.data.name = obj_slot or o.material_slots[0].material.name
    sk = len(o.data.shape_keys.key_blocks) if o.data.shape_keys else 0
    bb = [o.matrix_world @ v.co for v in o.data.vertices]
    zs = [p.z for p in bb] or [0]
    log(f"mesh {o.name}: {len(o.data.polygons)} polys, {sk} blendshapes, slots "
        f"{[s.material.name for s in o.material_slots]}, z {min(zs):.2f}..{max(zs):.2f}")

body.name = "Krypton_MH_Rig"
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
for o in meshes:
    o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=OUT_FBX, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="Z", axis_up="Y",  # UE characters face +Y; Unity wants +Z
    use_mesh_modifiers=False, mesh_smooth_type="OFF", use_tspace=True,
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
    armature_nodetype="NULL", bake_anim=False, path_mode="STRIP", embed_textures=False)
with open(MANIFEST, "w", encoding="utf-8") as f:
    json.dump(manifest, f, indent=1)
log(f"wrote {OUT_FBX} ({len(meshes)} meshes, {len(body.data.bones)} bones) + manifest")
