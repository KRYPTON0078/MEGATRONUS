"""Interactive MetaHuman cloud sign-in + first auto-rig of Krypton.

Blocking (scripted) cloud requests only try persisted EOS credentials. A non-blocking request falls back to the
Epic Account Portal (browser) login once; afterwards the persisted credentials make krypton_build.py unattended.
"""
import os
import re
import sys
import time

import unreal

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from mh_common import ROOT, SUB, Ticker, log  # noqa: E402

EDITOR_LOG = os.path.join(ROOT, "tools", "ue", "KryptonMH", "Saved", "Logs", "KryptonMH.log")
DONE = re.compile(r"User name is|Auto-Rigging finished|Auto-Rigging (of Face )?failed|Login failed|AutorigRequestComplete|Updating face DNA")


def tail_since(offset):
    with open(EDITOR_LOG, "r", encoding="utf-8", errors="replace") as f:
        f.seek(offset)
        return f.read(), f.tell()


def run():
    character = unreal.load_asset("/Game/Krypton/Krypton")
    if character is None or not SUB.try_add_object_to_edit(character):
        raise RuntimeError("Krypton asset missing; run krypton_build.py first")
    offset = os.path.getsize(EDITOR_LOG)
    params = unreal.MetaHumanCharacterAutoRiggingRequestParams()
    params.blocking = False
    params.report_progress = True
    params.rig_type = unreal.MetaHumanRigType.JOINTS_AND_BLEND_SHAPES
    SUB.request_auto_rigging(character, params)
    log("auto-rig requested (non-blocking); waiting for Epic sign-in / rig result")
    start, signed_in = time.time(), False
    while time.time() - start < 1200:
        yield 5
        text, offset = tail_since(offset)
        for line in text.splitlines():
            if "[krypton]" in line:
                continue
            if DONE.search(line) or "LogMetaHumanAuth" in line:
                log("editor: " + line.split("]", 2)[-1].strip()[:240])
            if "User name is" in line:
                signed_in = True
            if "Auto-Rigging finished" in line or "Auto-Rigging of Face failed" in line or "Login failed" in line:
                unreal.EditorAssetLibrary.save_loaded_asset(character, False)
                SUB.remove_object_to_edit(character)
                log(f"signed_in={signed_in}")
                return
    log(f"timed out; signed_in={signed_in}")
    SUB.remove_object_to_edit(character)


Ticker(run())
