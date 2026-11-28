"""
Writes each vehicle's deck profile (kit_lib.deck_profile) into its manifest, from the exported model, so a car built
before the profile existed needn't be rebuilt. Every car built from now on gets it on export.

    <blender python> tools/blender/car_decks.py [names...]
"""
import glob
import json
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_lib as K  # noqa: E402

CARS = os.path.join(K.MODELS_DIR, "cars")


def main(names):
    paths = sorted(glob.glob(os.path.join(CARS, "*.fbx")))
    for fbx in paths:
        name = os.path.splitext(os.path.basename(fbx))[0]
        if names and name not in names:
            continue
        man = os.path.join(CARS, name + ".json")
        if not os.path.exists(man):
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=fbx)
        objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
        deck = K.deck_profile(objs)
        lo, hi = K.scene_bounds(objs)
        with open(man) as fh:
            data = json.load(fh)
        size = data.get("size", [0, 0, 0])
        # The import must come back at the size it went out at, or the profile is in the wrong units.
        if abs((hi.z - lo.z) - size[1]) > 0.05 or abs((hi.y - lo.y) - size[2]) > 0.05:
            print("SKIP", name, "imported size", round(hi.x - lo.x, 2), round(hi.z - lo.z, 2), round(hi.y - lo.y, 2), "manifest", size)
            continue
        data["deck"] = deck
        with open(man, "w") as fh:
            fh.write(K.dump_json(data) + "\n")
        print("DECK", name, "z", deck["z0"], "..", round(deck["z0"] + deck["step"] * (len(deck["mid"]) - 1), 2),
              "top", max(deck["mid"]))


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    main(set(argv))
