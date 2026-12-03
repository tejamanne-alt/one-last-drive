"""Upgrade parts that bolt onto a car's Attach.* points.

Each is built from real parts in worn, rusted steel by r66_gear.py (UPGRADES; owner, 3 Dec 2026: "Take care of
other props", once the cars were realistic). Each part's origin is the attach point it mounts on, and it faces
forward like the car (-Y in Blender, +Z in Unity). Front parts reach forward from the origin, rear parts reach
backward, side plates reach outward. The manifest adds ``attach`` (the node it mounts on) and ``tree`` (Ram,
Armor, Engine or Gear, matching the upgrade trees in the design doc), and each part has its own colour, normal and
surface maps beside it (``<name>_color.jpg``, ``_normal.jpg``, ``_surface.jpg``).

The door armour (``armor_plate_l``/``_r``) and the window cage (``cage_windows``, with ``cage_windshield`` over the
windscreen) are built for one car; each car's manifest gives the size they take on it ("fit", measured off the body
by kit_lib.upgrade_fit), and VehicleView scales them to it.
"""

from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import kit_lib as K  # noqa: E402
import r66_common as C  # noqa: E402
import r66_gear  # noqa: E402

KIT = "upgrades"


def _build(spec):
    def run():
        return C.build(spec)
    return run


for _name, _spec in r66_gear.UPGRADES.items():
    K.REGISTRY.setdefault(KIT, []).append(K.ModelDef(_name, KIT, _build(_spec), _spec.display))
