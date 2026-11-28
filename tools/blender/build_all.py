"""Rebuild every One Last Drive model, manifest and the shared atlas.

    python tools/blender/build_all.py              # everything
    python tools/blender/build_all.py --kit cars   # one kit
    python tools/blender/build_all.py --kit route66 --only diner garage

Run with the Python that has ``bpy`` 5.2.3 installed (see README.md).
"""

from __future__ import annotations

import argparse
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import kit_lib as K  # noqa: E402
import atlas  # noqa: E402

KITS = ["cars", "characters", "route66", "upgrades"]
MODULES = {"cars": "cars", "characters": "characters", "route66": "route66_kit", "upgrades": "upgrades_kit"}


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--kit", choices=KITS, action="append", help="kit(s) to build (default: all)")
    ap.add_argument("--only", nargs="*", help="model names to build (skips the kit manifest)")
    args = ap.parse_args(argv)
    kits = args.kit or KITS

    t0 = time.time()
    atlas.main()
    summary = []
    for kit in kits:
        __import__(MODULES[kit])
    import meshy_import  # noqa: F401  (the Meshy models replace their scripted stand-ins)
    import route66_structures  # noqa: F401  (props and buildings modelled from parts after their reference sheets)
    for kit in kits:
        print("[%s]" % kit)
        for m in K.build_kit(kit, only=args.only):
            summary.append(m)

    total_bytes = 0
    print()
    print("%-10s %-24s %8s %8s  %s" % ("kit", "model", "tris", "KB", "size (w, h, l) m"))
    for m in summary:
        path = os.path.join(K.MODELS_DIR, m["kit"], m["name"] + ".fbx")
        kb = os.path.getsize(path) / 1024.0
        total_bytes += os.path.getsize(path)
        print("%-10s %-24s %8d %8.0f  %s" % (m["kit"], m["name"], m["triangles"], kb, m["size"]))
    print("\n%d models, %.1f MB of FBX, %.0f s" % (len(summary), total_bytes / 1048576.0, time.time() - t0))


if __name__ == "__main__":
    main()
