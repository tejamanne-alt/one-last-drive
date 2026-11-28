"""Renders every game model for the asset review page, as the preview sheets do (re-importing the FBX, so it shows
what Unity gets), one 640 x 480 JPEG each.

    python tools/review/render.py -- <out_dir> [kit/name ...]        (with the bpy venv)

Writes <out_dir>/<kit>__<name>.jpg for every model in the four kit manifests, or only the ones named.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "blender"))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
sys.argv = [sys.argv[0]]

import render_previews as RP  # noqa: E402
import kit_lib as K  # noqa: E402
from PIL import Image  # noqa: E402

RP.TILE_W, RP.TILE_H = 640, 480
KITS = ("characters", "cars", "route66", "upgrades")


def main():
    out = os.path.abspath(ARGS[0])
    only = set(ARGS[1:])
    os.makedirs(out, exist_ok=True)
    for kit in KITS:
        names = [m["name"] for m in json.load(open(os.path.join(K.MODELS_DIR, kit, kit + "_kit.json")))["models"]]
        for n in names:
            if only and "%s/%s" % (kit, n) not in only:
                continue
            man = json.load(open(os.path.join(K.MODELS_DIR, kit, n + ".json")))
            png = os.path.join(out, "%s__%s.png" % (kit, n))
            RP.render_model(os.path.join(K.MODELS_DIR, kit, n + ".fbx"), man, png)
            Image.open(png).convert("RGB").save(png[:-4] + ".jpg", quality=82)
            os.remove(png)
            print("rendered", kit, n, flush=True)


main()
