"""Export the rigged + textured Krypton MetaHuman for Unity.

Outputs (tools/_cache/mh_export/):
  fbx/<mesh>.fbx            full-body skeletal mesh (face + body, one skeleton, face blendshapes as morph targets)
  fbx/<groom>_cards.fbx     hair / eyebrow card meshes from the selected grooms
  textures/<name>.png       every texture used by the exported materials and card groups
  dcc/                      Epic DCC package (head/body DNA + source textures)
  manifest.json             material slot -> texture parameters, card mesh -> textures
"""
import json
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from mh_common import CACHE, SUB, Ticker, log  # noqa: E402

ASSET = "/Game/Krypton/Krypton"
EXPORT_DIR = "/Game/Krypton/ExportParts"
OUT = os.path.join(CACHE, "mh_export")
GROOMS = os.environ.get("KRYPTON_GROOMS", "Hair_S_SideSweptFringe,Eyebrows_M_Natural").split(",")


def export_asset(obj, filename, options=None, exporter=None):
    task = unreal.AssetExportTask()
    task.object = obj
    task.filename = filename
    task.automated = True
    task.prompt = False
    task.replace_identical = True
    if options is not None:
        task.options = options
    if exporter is not None:
        task.exporter = exporter
    ok = unreal.Exporter.run_asset_export_task(task)
    if not ok:
        log(f"export failed: {obj.get_path_name()} -> {filename}")
    return ok


def fbx_options(morphs=True):
    opt = unreal.FbxExportOption()
    opt.ascii = False
    opt.export_morph_targets = morphs
    opt.export_preview_mesh = False
    opt.level_of_detail = False
    opt.collision = False
    opt.vertex_color = True
    opt.map_skeletal_motion_to_root = False
    return opt


HDR_COMPRESSION = {"TC_HDR", "TC_HDR_COMPRESSED", "TC_HDR_F32", "TC_SINGLE_FLOAT", "TC_HALF_FLOAT",
                   "TC_ENCODED_REFLECTION_CAPTURE"}


def png_safe(tex):
    if type(tex) is not unreal.Texture2D:
        return False
    comp = str(tex.get_editor_property("compression_settings")).split(".")[-1].split(":")[0].strip()
    return comp.upper() not in HDR_COMPRESSION and "HDR" not in comp.upper()


def export_texture(tex, written):
    name = tex.get_name()
    if name in written:
        return name
    if not png_safe(tex):
        log(f"texture skipped (not PNG-exportable): {name} {type(tex).__name__}")
        return name
    path = os.path.join(OUT, "textures", name + ".png")
    exporter = unreal.TextureExporterPNG() if hasattr(unreal, "TextureExporterPNG") else None
    if export_asset(tex, path, exporter=exporter):
        written[name] = path
    return name


def material_textures(mat, written):
    params = {}
    for p in unreal.MaterialEditingLibrary.get_texture_parameter_names(mat) if isinstance(mat, unreal.MaterialInstance) else []:
        tex = unreal.MaterialEditingLibrary.get_material_instance_texture_parameter_value(mat, p)
        if tex is not None:
            params[str(p)] = tex.get_name()
    if isinstance(mat, unreal.MaterialInstance):
        for p in unreal.MaterialEditingLibrary.get_scalar_parameter_names(mat):
            params["scalar:" + str(p)] = unreal.MaterialEditingLibrary.get_material_instance_scalar_parameter_value(mat, p)
        for p in unreal.MaterialEditingLibrary.get_vector_parameter_names(mat):
            c = unreal.MaterialEditingLibrary.get_material_instance_vector_parameter_value(mat, p)
            params["vector:" + str(p)] = [c.r, c.g, c.b, c.a]
    return params


def find_groom(name):
    registry = unreal.AssetRegistryHelpers.get_asset_registry()
    for data in registry.get_assets_by_path("/MetaHumanCharacter/Optional/Grooms", recursive=True):
        if str(data.asset_class_path.asset_name) == "GroomAsset" and str(data.asset_name) in (name, "Groom_" + name, name + "_Groom"):
            return data.get_asset()
    for data in registry.get_assets_by_path("/MetaHumanCharacter/Optional/Grooms", recursive=True):
        if str(data.asset_class_path.asset_name) == "GroomAsset" and name.lower() in str(data.asset_name).lower():
            return data.get_asset()
    return None


def export_cards(groom, written, manifest):
    try:
        groups = groom.get_editor_property("hair_groups_cards")
    except Exception as e:
        log(f"{groom.get_name()}: no card groups ({e})")
        return
    for i, group in enumerate(groups):
        lod = None
        try:
            lod = group.get_editor_property("lod_index")
        except Exception:
            pass
        if i == 0:
            log(f"{groom.get_name()} card group fields: " + ", ".join(f for f in dir(group) if not f.startswith("_")))
        if lod not in (None, 0, -1) or i > 0:
            continue
        entry = {"group": i, "lod": lod}
        for field in ("imported_mesh", "procedural_mesh"):
            try:
                mesh = group.get_editor_property(field)
            except Exception:
                mesh = None
            if mesh is not None:
                fbx = os.path.join(OUT, "fbx", f"{groom.get_name()}_Cards_LOD0.fbx")
                if export_asset(mesh, fbx, fbx_options(False)):
                    entry["mesh"] = fbx
                break
        try:
            textures = group.get_editor_property("textures")
            log(f"card textures fields: " + ", ".join(f for f in dir(textures) if not f.startswith("_")))
            for field in ("textures", "layout"):
                try:
                    value = textures.get_editor_property(field)
                except Exception:
                    continue
                if isinstance(value, unreal.Texture2D):
                    entry[field] = export_texture(value, written)
                else:
                    try:
                        entry[field] = [export_texture(t, written) for t in value if isinstance(t, unreal.Texture2D)]
                    except TypeError:
                        entry[field] = str(value)
        except Exception as e:
            entry["texture_error"] = str(e)
        folder = groom.get_path_name().rsplit("/", 1)[0]
        stem = groom.get_name().replace("Groom_", "")
        registry = unreal.AssetRegistryHelpers.get_asset_registry()
        related = []
        for root in {folder, folder.rsplit("/", 1)[0]}:
            for data in registry.get_assets_by_path(root, recursive=True):
                if str(data.asset_class_path.asset_name) == "Texture2D" and stem.lower() in str(data.asset_name).lower():
                    related.append(export_texture(data.get_asset(), written))
        entry["related_textures"] = sorted(set(related))
        manifest["cards"].setdefault(groom.get_name(), []).append(entry)
        log(f"{groom.get_name()}: LOD0 cards, textures {entry.get('textures')} related {entry['related_textures']}")


def run():
    os.makedirs(os.path.join(OUT, "fbx"), exist_ok=True)
    os.makedirs(os.path.join(OUT, "textures"), exist_ok=True)
    exported = [d for d in unreal.AssetRegistryHelpers.get_asset_registry().get_assets_by_path(EXPORT_DIR, recursive=True)
                if str(d.asset_class_path.asset_name) == "SkeletalMesh"]
    if exported and os.path.exists(os.path.join(OUT, "dcc", "Krypton", "ExportManifest.json")):
        log("character export already present, skipped")
        yield from collect()
        return
    character = unreal.load_asset(ASSET)
    if character is None or not SUB.try_add_object_to_edit(character):
        raise RuntimeError("Krypton asset missing or busy")
    yield 2

    geo = unreal.MetaHumanGeometryExportParams()
    geo.project_path = EXPORT_DIR
    geo.full_body_skeletal_mesh = False
    geo.head_skeletal_mesh = True
    geo.body_skeletal_mesh = True
    geo.overwrite_existing_assets = True
    unreal.MetaHumanCharacterExportBlueprintLibrary.export_geometry(character, geo)
    log("geometry exported")
    yield 2

    mats = unreal.MetaHumanMaterialsExportParams()
    mats.project_path = EXPORT_DIR
    mats.apply_as_overrides = False
    unreal.MetaHumanCharacterExportBlueprintLibrary.export_materials(character, mats)
    log("materials exported")
    yield 2

    unreal.EditorAssetLibrary.save_directory(EXPORT_DIR, only_if_is_dirty=False, recursive=True)

    if os.path.exists(os.path.join(OUT, "dcc", "Krypton", "ExportManifest.json")):
        log("DCC package already present, skipped")
    else:
        dcc = unreal.MetaHumanDCCExportParams()
        dcc.external_path = os.path.join(OUT, "dcc").replace("\\", "/")
        dcc.bake_make_up = True
        dcc.compress_in_zip_file = False
        dcc.archive_name = "Krypton"
        unreal.MetaHumanCharacterExportBlueprintLibrary.export_dcc(character, dcc)
        log("DCC package exported")
        yield 2
    SUB.remove_object_to_edit(character)
    yield from collect()


def collect():
    registry = unreal.AssetRegistryHelpers.get_asset_registry()
    registry.scan_paths_synchronous([EXPORT_DIR], True)
    written = {}
    manifest = {"meshes": {}, "materials": {}, "cards": {}, "textures": written}
    assets = registry.get_assets_by_path(EXPORT_DIR, recursive=True)
    log(f"{len(assets)} assets under {EXPORT_DIR}: " + ", ".join(
        f"{d.asset_name}<{d.asset_class_path.asset_name}>" for d in assets[:60]))
    for data in assets:
        cls = str(data.asset_class_path.asset_name)
        asset = data.get_asset()
        if cls == "SkeletalMesh":
            fbx = os.path.join(OUT, "fbx", asset.get_name() + ".fbx")
            if not os.path.exists(fbx):
                export_asset(asset, fbx, fbx_options(True))
            slots = [{"slot": str(m.material_slot_name),
                      "material": m.material_interface.get_name() if m.material_interface else None}
                     for m in asset.materials]
            manifest["meshes"][asset.get_name()] = {"fbx": fbx, "slots": slots,
                                                    "morphs": len(asset.get_all_morph_target_names()) if hasattr(asset, "get_all_morph_target_names") else None}
            log(f"FBX {asset.get_name()}: {len(slots)} slots")
        elif cls == "Texture2D":
            export_texture(asset, written)
        elif cls in ("MaterialInstanceConstant",):
            manifest["materials"][asset.get_name()] = {
                "parent": asset.parent.get_name() if asset.parent else None,
                "params": material_textures(asset, written)}
        yield 0

    for name in GROOMS:
        groom = find_groom(name)
        if groom is None:
            log(f"groom not found: {name}")
            continue
        export_cards(groom, written, manifest)
        yield 0

    with open(os.path.join(OUT, "manifest.json"), "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=1, default=str)
    log(f"export done: {len(manifest['meshes'])} meshes, {len(manifest['materials'])} materials, {len(written)} textures")


if __name__ == "__main__":
    Ticker(run())
