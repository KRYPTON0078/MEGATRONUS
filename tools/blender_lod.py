"""Headless Blender: glTF -> Unity-ready FBX with foliage-aware LODs.

blender -b -P tools/blender_lod.py -- <src.gltf> <dst.fbx> [tri budgets, e.g. 300000,80000,20000,5000]

Leaves (materials named *leaves*/*leaf*) are alpha cards: LODs thin whole cards (nested random subset,
so LOD n+1 is a subset of LOD n) and grow the survivors to keep canopy coverage. Trunk/branches get a
collapse decimate restricted to the wood vertex group. Objects are named <name>_LOD<i> so Unity builds a
LODGroup on import.
"""
import json
import os
import sys

import bmesh
import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, DST = argv[0], argv[1]
BUDGETS = [int(x) for x in argv[2].split(",")] if len(argv) > 2 and argv[2] else []
NAME = os.path.splitext(os.path.basename(DST))[0]
MAX_LEAF_GROWTH = 7.0
WOOD_SHARE = 0.2

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
scene = bpy.context.scene
meshes = [o for o in scene.objects if o.type == "MESH"]
bpy.ops.object.select_all(action="DESELECT")
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
if len(meshes) > 1:
    bpy.ops.object.join()
src = bpy.context.view_layer.objects.active
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(scene.objects):
    if o is not src:
        bpy.data.objects.remove(o, do_unlink=True)
src.name = src.data.name = "__src"


def tri_count(me):
    lt = np.empty(len(me.polygons), np.int32)
    me.polygons.foreach_get("loop_total", lt)
    return int((lt - 2).sum())


me = src.data
npoly, nvert = len(me.polygons), len(me.vertices)
mat_idx = np.empty(npoly, np.int32); me.polygons.foreach_get("material_index", mat_idx)
loop_start = np.empty(npoly, np.int32); me.polygons.foreach_get("loop_start", loop_start)
loop_total = np.empty(npoly, np.int32); me.polygons.foreach_get("loop_total", loop_total)
loop_vert = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", loop_vert)
poly_tris = loop_total - 2
leaf_mats = [i for i, m in enumerate(me.materials) if m and ("leaves" in m.name.lower() or "leaf" in m.name.lower())]
is_leaf = np.isin(mat_idx, leaf_mats) if leaf_mats else np.zeros(npoly, bool)
W = int(poly_tris[~is_leaf].sum())
L = int(poly_tris[is_leaf].sum())
print(f"[lod] {NAME}: {W + L} tris (wood {W}, leaves {L}), leaf mats {[me.materials[i].name for i in leaf_mats]}")

# Leaf-card islands: label propagation (poly <- min vertex label, vertex <- min poly label) + pointer jumping.
island = np.full(npoly, -1, np.int64)
if L:
    loop_poly = np.repeat(np.arange(npoly), loop_total)
    lmask = is_leaf[loop_poly]
    lv, lp = loop_vert[lmask], loop_poly[lmask]
    order = np.argsort(lv, kind="stable")
    lv_s, lp_s = lv[order], lp[order]
    vstarts = np.flatnonzero(np.r_[True, lv_s[1:] != lv_s[:-1]])
    vids = lv_s[vstarts]
    vlab = np.arange(nvert, dtype=np.int64)
    leaf_polys = np.flatnonzero(is_leaf)
    for _ in range(500):
        plab = np.minimum.reduceat(vlab[loop_vert], loop_start)
        new = vlab.copy()
        new[vids] = np.minimum(vlab[vids], np.minimum.reduceat(plab[lp_s], vstarts))
        new = new[new]
        if np.array_equal(new, vlab):
            break
        vlab = new
    island[leaf_polys] = np.minimum.reduceat(vlab[loop_vert], loop_start)[leaf_polys]
    uniq, inv = np.unique(island[leaf_polys], return_inverse=True)
    rnd = np.random.default_rng(1234).random(len(uniq))
    poly_u = np.ones(npoly)
    poly_u[leaf_polys] = rnd[inv]
    print(f"[lod] {len(uniq)} leaf cards")

co = np.empty(nvert * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
leaf_vert = np.zeros(nvert, bool)
if L:
    leaf_vert[loop_vert[np.repeat(is_leaf, loop_total)]] = True
vert_island = vlab if L else None


def build_lod(i, budget):
    obj = src.copy()
    obj.data = src.data.copy()
    obj.name = obj.data.name = f"{NAME}_LOD{i}"
    scene.collection.objects.link(obj)
    if budget <= 0 or budget >= W + L:
        return obj
    rw = min(1.0, (budget * WOOD_SHARE) / W) if W else 1.0
    rl = min(1.0, max(0.0, budget - W * rw) / L) if L else 1.0
    if L and rl < 1.0:
        keep_poly = ~is_leaf | (poly_u < rl)
        growth = min(MAX_LEAF_GROWTH, 1.0 / max(rl, 1e-4) ** 0.5)
        newco = co.copy()
        sel = leaf_vert.copy()
        labs = vert_island[sel]
        cnt = np.bincount(labs, minlength=nvert).astype(np.float64)
        cnt[cnt == 0] = 1
        cen = np.stack([np.bincount(labs, weights=co[sel, k], minlength=nvert) / cnt for k in range(3)], 1)
        newco[sel] = cen[labs] + (co[sel] - cen[labs]) * growth
        obj.data.vertices.foreach_set("co", newco.ravel())
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.faces.ensure_lookup_table()
        drop = np.flatnonzero(~keep_poly)
        bmesh.ops.delete(bm, geom=[bm.faces[j] for j in drop], context="FACES")
        bm.to_mesh(obj.data)
        bm.free()
    if W and rw < 1.0:
        vg = obj.vertex_groups.new(name="wood")
        # vertex indices shift after deletion; recompute wood verts from surviving polygons
        m2 = obj.data
        mi = np.empty(len(m2.polygons), np.int32); m2.polygons.foreach_get("material_index", mi)
        lt2 = np.empty(len(m2.polygons), np.int32); m2.polygons.foreach_get("loop_total", lt2)
        lv2 = np.empty(len(m2.loops), np.int32); m2.loops.foreach_get("vertex_index", lv2)
        wood_poly = ~np.isin(mi, leaf_mats)
        wood_verts = np.unique(lv2[np.repeat(wood_poly, lt2)])
        vg.add(wood_verts.tolist(), 1.0, "REPLACE")
        wood_target = int((lt2 - 2)[wood_poly].sum() * rw)
        bpy.context.view_layer.objects.active = obj
        for _ in range(4):  # weighted collapse undershoots; iterate towards the wood budget
            cur = tri_count(obj.data)
            mi = np.empty(len(obj.data.polygons), np.int32); obj.data.polygons.foreach_get("material_index", mi)
            lt3 = np.empty(len(obj.data.polygons), np.int32); obj.data.polygons.foreach_get("loop_total", lt3)
            wood_now = int((lt3 - 2)[~np.isin(mi, leaf_mats)].sum())
            if wood_now <= wood_target * 1.15:
                break
            mod = obj.modifiers.new("dec", "DECIMATE")
            mod.decimate_type = "COLLAPSE"
            mod.ratio = max(0.0005, (cur - wood_now + wood_target) / cur)
            mod.vertex_group = "wood"
            mod.use_collapse_triangulate = True
            bpy.ops.object.modifier_apply(modifier="dec")
        obj.vertex_groups.clear()
    return obj


outs = [build_lod(i, b) for i, b in enumerate(BUDGETS)] if BUDGETS else [build_lod(0, 0)]
if not BUDGETS:
    outs[0].name = outs[0].data.name = NAME
bpy.data.objects.remove(src, do_unlink=True)
stats = {o.name: tri_count(o.data) for o in outs}
print("[lod] result " + json.dumps(stats))

os.makedirs(os.path.dirname(DST), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in outs:
    o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=DST, use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="OFF", use_tspace=True, add_leaf_bones=False, path_mode="STRIP", embed_textures=False)
print(f"[lod] wrote {DST}")
