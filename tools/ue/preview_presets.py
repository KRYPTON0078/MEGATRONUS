"""Render head portraits of candidate MetaHuman presets to tools/_cache/mh_preview_<name>.png."""
import os
import sys

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from mh_common import CACHE, SUB, Ticker, duplicate, log, make_capture, shoot, wait_for_shaders  # noqa: E402

CANDIDATES = os.environ.get("KRYPTON_PRESETS", "Bo,Kelvin,Victor,Orlando,Lorenzo,Bruce").split(",")


def run():
    cap, rt = make_capture()
    for i, name in enumerate(CANDIDATES):
        src = f"/MetaHumanCharacter/Optional/Presets/{name}"
        character = duplicate(src, f"/Game/Previews/{name}")
        if character is None or not SUB.try_add_object_to_edit(character):
            log(f"{name}: could not open for edit")
            continue
        actor = SUB.spawn_meta_human_actor(character, True)
        x = i * 300.0
        actor.set_actor_location(unreal.Vector(x, 0, 0), False, False)
        log(f"{name}: spawned")
        yield 5
        yield from wait_for_shaders()
        yield 15
        head = unreal.Vector(x, 0, 160)
        shoot(cap, rt, head, 110, 162, os.path.join(CACHE, f"mh_preview_{name}.png"))
        shoot(cap, rt, unreal.Vector(x, 0, 95), 420, 110, os.path.join(CACHE, f"mh_preview_{name}_body.png"))
        log(f"{name}: captured")
        actor.destroy_actor()
        SUB.remove_object_to_edit(character)


Ticker(run())
