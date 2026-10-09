"""Headless Blender: re-export a Quaternius 'Ultimate Animated Character' .blend as a Unity Humanoid FBX.

blender -b <Character.blend> -P tools/quaternius_reexport.py -- <out_fbx>

- The pack's shipped FBX files carry only 11 of the 17 actions (no Run / Death / Jump / Roll /
  SwordSlash); several actions hold curves for finger bones this armature lacks, and Blender's
  exporter skips any action with an unresolvable path.
- The feet are IK targets parented to the root bone, so Unity cannot build a Humanoid avatar
  (UpperLeg -> LowerLeg -> Foot must be one chain). Every action is baked from its evaluated pose,
  the IK constraints are removed, Foot.L/R are re-parented under LowerLeg.L/R, and the actions are
  re-keyed so the motion is identical.
- The pelvis bone 'Body' is renamed 'Pelvis' (vertex groups follow the rename).
"""
import sys

import bpy

OUT_FBX = sys.argv[sys.argv.index("--") + 1:][0]
REPARENT = {"Foot.L": "LowerLeg.L", "Foot.R": "LowerLeg.R"}
# The pelvis bone shares its name with the mesh object; Humanoid mapping needs unique names.
RENAME = {"Body": "Pelvis"}

scene = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
bones = {b.name for b in arm.data.bones}
actions = [a for a in bpy.data.actions
           if any(fc.data_path.startswith('pose.bones["') and fc.data_path.split('"')[1] in bones
                  for fc in a.fcurves)]

if arm.animation_data is None:
    arm.animation_data_create()
for track in list(arm.animation_data.nla_tracks):
    arm.animation_data.nla_tracks.remove(track)


def assign(action):
    arm.animation_data.action = action
    if action.slots and arm.animation_data.action_slot is None:
        arm.animation_data.action_slot = action.slots[0]


recorded = {}
for a in actions:
    assign(a)
    f0, f1 = int(round(a.frame_range[0])), int(round(a.frame_range[1]))
    frames = []
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        frames.append({pb.name: pb.matrix.copy() for pb in arm.pose.bones})
    recorded[a.name] = (f0, frames)

for pb in arm.pose.bones:
    for c in list(pb.constraints):
        pb.constraints.remove(c)

for o in bpy.context.view_layer.objects:
    o.hide_set(False)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
edit = arm.data.edit_bones
for child, parent in REPARENT.items():
    edit[child].use_connect = False
    edit[child].parent = edit[parent]
for old, new in RENAME.items():
    edit[old].name = new
bpy.ops.object.mode_set(mode="OBJECT")
for pose in (p for _, frames in recorded.values() for p in frames):
    for old, new in RENAME.items():
        pose[new] = pose.pop(old)

rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
parent_of = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}

names = [a.name for a in actions]
for a in actions:
    a.name += "__src"
arm.animation_data.action = None

baked = []
for name in names:
    f0, frames = recorded[name]
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    prev = {}
    for i, pose in enumerate(frames):
        for pb in arm.pose.bones:
            p = parent_of[pb.name]
            if p is None:
                basis = rest[pb.name].inverted() @ pose[pb.name]
            else:
                basis = (pose[p] @ rest[p].inverted() @ rest[pb.name]).inverted() @ pose[pb.name]
            loc, rot, scl = basis.decompose()
            if pb.name in prev and prev[pb.name].dot(rot) < 0.0:
                rot.negate()
            prev[pb.name] = rot
            pb.rotation_mode = "QUATERNION"
            pb.location, pb.rotation_quaternion, pb.scale = loc, rot, scl
            for path in ("location", "rotation_quaternion", "scale"):
                pb.keyframe_insert(path, frame=f0 + i, group=pb.name)
    baked.append(act)

for a in actions:
    bpy.data.actions.remove(a)

err = 0.0
for act in baked:
    assign(act)
    f0, frames = recorded[act.name]
    for i in range(0, len(frames), 5):
        scene.frame_set(f0 + i)
        for pb in arm.pose.bones:
            err = max(err, (pb.matrix.translation - frames[i][pb.name].translation).length)
print("QUATERNIUS_BAKE_MAX_ERROR", round(err, 6))
walk = recorded["Walk"][1]
print("QUATERNIUS_WALK_FOOT_TRAVEL", round(max((p["Foot.L"].translation - walk[0]["Foot.L"].translation).length
                                               for p in walk), 4))
arm.animation_data.action = next(a for a in baked if a.name == "Idle")

for o in bpy.context.view_layer.objects:
    o.select_set(o.type in {"ARMATURE", "MESH"})

bpy.ops.export_scene.fbx(
    filepath=OUT_FBX,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z",
    axis_up="Y",
    add_leaf_bones=False,
    armature_nodetype="NULL",
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0,
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
)
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
print("QUATERNIUS_GROUPS", sorted(g.name for g in mesh.vertex_groups))
print("QUATERNIUS_EXPORT", OUT_FBX, sorted(a.name for a in baked))
