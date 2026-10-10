"""Shared helpers for the Krypton MetaHuman scripts (run inside UnrealEditor via -ExecutePythonScript)."""
import os
import time

import unreal

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CACHE = os.path.join(ROOT, "tools", "_cache")
SUB = unreal.get_editor_subsystem(unreal.MetaHumanCharacterEditorSubsystem)
LOG = os.path.join(CACHE, "ue_krypton.log")


def log(msg):
    line = f"[krypton] {msg}"
    unreal.log(line)
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(time.strftime("%H:%M:%S ") + line + "\n")


def duplicate(src, dst_path):
    if unreal.EditorAssetLibrary.does_asset_exist(dst_path):
        return unreal.load_asset(dst_path)
    return unreal.EditorAssetLibrary.duplicate_asset(src, dst_path)


def world():
    return unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()


def make_capture(width=1024, height=1024):
    rt = unreal.RenderingLibrary.create_render_target2d(world(), width, height, unreal.TextureRenderTargetFormat.RTF_RGBA8_SRGB)
    actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    cap = actors.spawn_actor_from_class(unreal.SceneCapture2D, unreal.Vector(0, 0, 0))
    comp = cap.capture_component2d
    comp.texture_target = rt
    comp.capture_source = unreal.SceneCaptureSource.SCS_FINAL_COLOR_LDR
    comp.fov_angle = 30.0
    comp.capture_every_frame = False
    for light_cls, rot, intensity in ((unreal.DirectionalLight, unreal.Rotator(0, -35, -150), 6.0),
                                      (unreal.DirectionalLight, unreal.Rotator(0, -10, 40), 1.5)):
        light = actors.spawn_actor_from_class(light_cls, unreal.Vector(0, 0, 300), rot)
        light.light_component.set_intensity(intensity)
    sky = actors.spawn_actor_from_class(unreal.SkyLight, unreal.Vector(0, 0, 400))
    sky.light_component.set_editor_property("source_type", unreal.SkyLightSourceType.SLS_SPECIFIED_CUBEMAP)
    sky.light_component.set_intensity(1.0)
    return cap, rt


def shoot(cap, rt, target, distance, height, out_png, yaw=0.0):
    """Point the capture at target (UE units, cm) from `distance` in front (+Y faces the camera for MetaHumans)."""
    import math
    a = math.radians(yaw + 90.0)
    loc = unreal.Vector(target.x + math.cos(a) * distance, target.y + math.sin(a) * distance, height)
    rot = unreal.MathLibrary.find_look_at_rotation(loc, target)
    cap.set_actor_location_and_rotation(loc, rot, False, False)
    cap.capture_component2d.capture_scene()
    folder, name = os.path.split(out_png)
    unreal.RenderingLibrary.export_render_target(world(), rt, folder, name)
    return out_png


class Ticker:
    """Run a generator across editor ticks; `yield seconds` waits without blocking rendering/shader compiles."""

    def __init__(self, gen, quit_when_done=True):
        self.gen, self.quit, self.wait_until, self.busy = gen, quit_when_done, 0.0, False
        # -ExecutePythonScript closes the editor as soon as the script returns unless kept alive
        unreal.EditorPythonScripting.set_keep_python_script_alive(True)
        self.handle = unreal.register_slate_post_tick_callback(self.tick)

    def tick(self, _dt):
        # editor operations with progress dialogs pump Slate, which re-enters this callback
        if self.busy or time.time() < self.wait_until:
            return
        self.busy = True
        try:
            delay = next(self.gen)
            self.wait_until = time.time() + float(delay or 0)
        except StopIteration:
            self.finish()
        except Exception as e:
            import traceback
            log("FAILED: " + "".join(traceback.format_exception(e)))
            self.finish()
        finally:
            self.busy = False

    def finish(self):
        unreal.unregister_slate_post_tick_callback(self.handle)
        log("done")
        if self.quit:
            unreal.EditorPythonScripting.set_keep_python_script_alive(False)


def wait_for_shaders():
    while True:
        remaining = unreal.ShaderCompilingLibrary.get_num_remaining_jobs() if hasattr(unreal, "ShaderCompilingLibrary") else 0
        if remaining <= 0:
            return
        log(f"shaders remaining {remaining}")
        yield 10
