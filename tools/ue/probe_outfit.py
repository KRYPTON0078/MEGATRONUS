import json
import os

import unreal

out = {}
names = [n for n in dir(unreal) if any(k in n.lower() for k in ("outfit", "garment", "chaoscloth", "clothasset", "dataflow"))]
out["classes"] = names
for n in names:
    cls = getattr(unreal, n)
    try:
        out[n] = [m for m in dir(cls) if not m.startswith("_")][:200]
    except Exception as e:
        out[n] = str(e)
oa = unreal.load_asset("/MetaHumanCharacter/Optional/Clothing/OA_DefaultGarment")
out["oa_class"] = type(oa).__name__ if oa else None
if oa:
    out["oa_dir"] = [m for m in dir(oa) if not m.startswith("_")]
    props = {}
    for p in ("outfit", "skeletal_meshes", "bodies", "sizes", "body_sizes", "pieces", "dataflow", "outfit_collection"):
        try:
            props[p] = str(oa.get_editor_property(p))[:2000]
        except Exception as e:
            props[p] = "ERR " + str(e)[:200]
    out["oa_props"] = props
registry = unreal.AssetRegistryHelpers.get_asset_registry()
deps = registry.get_dependencies("/MetaHumanCharacter/Optional/Clothing/OA_DefaultGarment", unreal.AssetRegistryDependencyOptions())
out["oa_deps"] = [str(d) for d in (deps or [])]
with open(os.path.join(os.path.dirname(__file__), "..", "_cache", "ue_outfit_probe.json"), "w") as f:
    json.dump(out, f, indent=1)
