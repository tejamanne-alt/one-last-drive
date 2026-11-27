"""Upgrade parts that bolt onto a car's Attach.* points.

Each part's origin is the attach point it mounts on, and it faces forward
like the car (-Y in Blender, +Z in Unity). Front parts reach forward from the
origin, rear parts reach backward, side plates reach outward. The manifest
adds ``attach`` (the node it mounts on) and ``tree`` (Ram, Armor, Engine or
Gear, matching the upgrade trees in the design doc).

``cage_windows`` is sized for a 1.9 m wide car; scale it on X by
(car width / 1.9) for other cars.
"""

from __future__ import annotations

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Matrix, Vector  # noqa: E402

import kit_lib as K  # noqa: E402
from kit_lib import PAL, MeshBuilder, model  # noqa: E402

KIT = "upgrades"
EMIT = K.PART_EMISSIVE
GLASS = K.PART_GLASS
STEEL = dict(color=PAL["steel"], cell="rivets")
DARK = dict(color=PAL["gunmetal"])
HAZ = PAL["mustard"]


def finish(name, display, attach, tree):
    return K.export_model(name, KIT, display_name=display, extra={"attach": attach, "tree": tree})


@model(KIT)
def build_plow_blade():
    b = MeshBuilder()
    # curved blade: profile in (y, z) relative to the bumper, extruded across X
    prof = []
    for k in range(9):
        t = k / 8
        a = math.radians(-60 + 120 * t)
        prof.append((-0.62 - 0.18 * math.cos(a), 0.05 + 0.4 * math.sin(a)))
    back = [(p[0] + 0.07, p[1]) for p in reversed(prof)]
    b.extrude_profile(prof + back, 1.1, chamfer=0.02, color=PAL["steel"], cell="rivets")
    # hazard chevrons on the face
    for k in range(6):
        x = -0.95 + k * 0.38
        b.box((x + 0.1, -0.81, 0.05), (0.16, 0.02, 0.5), color=HAZ if k % 2 == 0 else PAL["black"])
    # cutting edge teeth along the bottom
    for k in range(11):
        x = -1.0 + k * 0.2
        b.frustum((x, -0.72, -0.28), (x, -0.86, -0.36), 0.04, 0.0, 4, caps=False, color=PAL["chrome"])
    # mounting arms back to the bumper
    for x in (-0.55, 0.55):
        b.beam((x, 0.0, 0.0), (x, -0.62, 0.05), 0.1, color=PAL["gunmetal"])
        b.box((x, -0.02, 0.0), (0.2, 0.04, 0.2), **DARK)
    b.to_object("Body")
    return finish("plow_blade", "Plow Blade", "Attach.Ram", "Ram")


@model(KIT)
def build_spiked_bumper():
    b = MeshBuilder()
    b.box((0, -0.08, 0.0), (2.0, 0.16, 0.2), bevel=0.03, **STEEL)
    b.box((0, -0.17, 0.0), (1.9, 0.03, 0.08), color=PAL["black"])
    for k in range(9):
        x = -0.88 + k * 0.22
        b.frustum((x, -0.16, 0.0), (x, -0.5, 0.0), 0.05, 0.0, 6, caps=False, color=PAL["chrome"])
    for x in (-0.6, 0.6):
        b.frustum((x, -0.16, 0.12), (x, -0.42, 0.18), 0.04, 0.0, 6, caps=False, color=PAL["chrome"])
    b.to_object("Body")
    return finish("spiked_bumper", "Spiked Bumper", "Attach.Ram", "Ram")


@model(KIT)
def build_reinforced_grille():
    b = MeshBuilder()
    b.box((0, -0.03, 0.0), (1.4, 0.06, 0.5), color=PAL["gunmetal"], faces_attrs={"front": False, "back": False})
    for k in range(8):
        x = -0.63 + k * 0.18
        b.box((x, -0.1, 0.0), (0.05, 0.12, 0.48), **STEEL)
    for z in (-0.16, 0.0, 0.16):
        b.box((0, -0.17, z), (1.36, 0.05, 0.05), color=PAL["chrome"])
    for x in (-0.68, 0.68):
        b.box((x, -0.08, 0.0), (0.06, 0.16, 0.5), **DARK)
    b.to_object("Body")
    return finish("reinforced_grille", "Reinforced Grille", "Attach.Grille", "Ram")


@model(KIT)
def build_cage_windows():
    """A welded cage over the windshield and side windows of a 1.9 m car,
    centred on the cabin attach point."""
    b = MeshBuilder()
    w = 0.78  # half width at the side windows
    yf, yr = -0.85, 0.95
    zb, zt = -0.2, 0.25
    bar = dict(color=PAL["gunmetal"])
    # windshield grid on a slope
    for k in range(7):
        x = -0.6 + k * 0.2
        b.beam((x, yf, zb), (x * 0.92, yf + 0.38, zt), 0.035, **bar)
    for t in (0.0, 0.5, 1.0):
        z = zb + (zt - zb) * t
        y = yf + 0.38 * t
        b.beam((-0.68, y, z), (0.68, y, z), 0.04, **bar)
    # side bars
    for s in (1, -1):
        for k in range(8):
            y = yf + 0.45 + k * 0.2
            b.beam((s * w, y, zb), (s * (w - 0.08), y, zt), 0.035, **bar)
        b.beam((s * w, yf + 0.38, zb), (s * w, yr, zb), 0.045, **bar)
        b.beam((s * (w - 0.08), yf + 0.38, zt), (s * (w - 0.08), yr, zt), 0.045, **bar)
    # roof rails tie it together
    for y in (yf + 0.38, 0.1, yr):
        b.beam((-w + 0.08, y, zt + 0.02), (w - 0.08, y, zt + 0.02), 0.04, **bar)
    b.to_object("Body")
    return finish("cage_windows", "Cage Windows", "Attach.Cabin", "Armor")


def _plate(side):
    b = MeshBuilder()
    # riveted plate standing off the door, origin at the inner face centre
    b.box((side * 0.05, 0, 0), (0.06, 2.8, 0.6), bevel=0.02, color=PAL["steel"], cell="rivets")
    for y in (-1.1, 0.0, 1.1):
        b.box((side * 0.015, y, 0), (0.03, 0.2, 0.4), **DARK)
    b.box((side * 0.085, 0.0, 0.0), (0.02, 2.6, 0.06), color=HAZ)
    return b


@model(KIT)
def build_armor_plate_l():
    _plate(1).to_object("Body")
    return finish("armor_plate_l", "Armor Plate (left)", "Attach.ArmorL", "Armor")


@model(KIT)
def build_armor_plate_r():
    _plate(-1).to_object("Body")
    return finish("armor_plate_r", "Armor Plate (right)", "Attach.ArmorR", "Armor")


@model(KIT)
def build_roof_spotlight():
    b = MeshBuilder()
    b.box((0, 0, 0.03), (0.5, 0.4, 0.06), **DARK)
    b.cylinder((0, 0, 0.12), 0.06, 0.14, "z", 8, color=PAL["gunmetal"])
    for s in (1, -1):
        b.box((s * 0.17, 0, 0.22), (0.03, 0.06, 0.18), color=PAL["gunmetal"])
    b.frustum((0, 0.12, 0.27), (0, -0.14, 0.27), 0.12, 0.15, 14, smooth=False, color=PAL["black"])
    b.cylinder((0, -0.145, 0.27), 0.135, 0.02, "y", 14, smooth=False, color="#FFF6D0", part=EMIT)
    b.cylinder((0, 0.13, 0.27), 0.08, 0.04, "y", 10, color=PAL["gunmetal"])
    b.to_object("Body")
    return finish("roof_spotlight", "Roof Spotlight", "Attach.Roof", "Gear")


@model(KIT)
def build_harpoon_launcher():
    b = MeshBuilder()
    b.cylinder((0, 0, 0.04), 0.18, 0.08, "z", 12, smooth=False, **DARK)
    b.box((0, 0.05, 0.16), (0.22, 0.3, 0.16), bevel=0.02, color=PAL["olive"], cell="rivets")
    b.cylinder((0, -0.15, 0.2), 0.06, 0.75, "y", 10, smooth=False, color=PAL["gunmetal"])
    b.cylinder((0, 0.25, 0.2), 0.09, 0.2, "y", 10, smooth=False, color=PAL["black"])
    # harpoon head poking out of the barrel
    b.cylinder((0, -0.56, 0.2), 0.02, 0.12, "y", 6, color=PAL["chrome"])
    b.frustum((0, -0.6, 0.2), (0, -0.72, 0.2), 0.05, 0.0, 6, caps=False, color=PAL["chrome"])
    for a in range(3):
        ang = a * 2 * math.pi / 3
        b.beam((0, -0.6, 0.2), (math.cos(ang) * 0.07, -0.55, 0.2 + math.sin(ang) * 0.07), 0.015, color=PAL["chrome"])
    # cable reel
    b.cylinder((0.13, 0.12, 0.17), 0.08, 0.05, "x", 10, smooth=False, color=HAZ)
    b.to_object("Body")
    return finish("harpoon_launcher", "Harpoon Launcher", "Attach.Roof", "Gear")


@model(KIT)
def build_oil_dropper():
    b = MeshBuilder()
    b.box((0, 0.04, 0), (0.5, 0.08, 0.2), **DARK)
    b.cylinder((0, 0.18, 0.02), 0.13, 0.55, "x", 12, smooth=True, color="#2A2A30", cell="rust")
    b.lathe([(0.135, -0.24), (0.14, -0.22), (0.14, -0.2), (0.135, -0.18)], center=(0, 0.18, 0.02), axis="x", segments=12, smooth=False,
            caps=False, color=HAZ)
    b.beam((0.0, 0.2, -0.1), (0.0, 0.3, -0.14), 0.05, color=PAL["black"])
    b.cylinder((0.0, 0.31, -0.15), 0.035, 0.04, "y", 8, color=PAL["chrome"])
    b.to_object("Body")
    return finish("oil_dropper", "Oil Slick Dropper", "Attach.Rear", "Gear")


@model(KIT)
def build_caltrop_dropper():
    b = MeshBuilder()
    b.box((0, 0.04, 0), (0.5, 0.08, 0.2), **DARK)
    b.box((0, 0.17, 0.03), (0.55, 0.2, 0.24), taper=(1.0, 1.0), color=PAL["olive"], cell="rivets", bevel=0.0)
    b.box((0, 0.27, -0.08), (0.36, 0.06, 0.06), color=PAL["black"])
    for k in range(5):
        x = -0.16 + k * 0.08
        b.frustum((x, 0.17, 0.15), (x, 0.17, 0.2), 0.018, 0.0, 4, caps=False, color=PAL["chrome"])
    for k in range(3):
        b.box((-0.2 + k * 0.2, 0.275, 0.05), (0.12, 0.012, 0.03), color=HAZ)
    b.to_object("Body")
    return finish("caltrop_dropper", "Caltrop Dropper", "Attach.Rear", "Gear")


@model(KIT)
def build_smoke_canister():
    b = MeshBuilder()
    b.box((0, 0.04, 0), (0.55, 0.08, 0.2), **DARK)
    for k, x in enumerate((-0.18, 0.0, 0.18)):
        b.cylinder((x, 0.17, 0.0), 0.075, 0.24, "y", 10, smooth=True, color="#8A9A8A" if k != 1 else "#A8B0A0", cell="grime")
        b.cylinder((x, 0.295, 0.0), 0.05, 0.02, "y", 10, smooth=False, color=PAL["black"])
        b.box((x, 0.17, 0.08), (0.05, 0.1, 0.01), color=HAZ)
    b.to_object("Body")
    return finish("smoke_canister", "Smoke Screen", "Attach.Rear", "Gear")


@model(KIT)
def build_nitrous_tanks():
    b = MeshBuilder()
    b.box((0, 0.03, -0.06), (0.8, 0.06, 0.06), **DARK)
    for x in (-0.2, 0.2):
        b.cylinder((x, 0.16, 0.02), 0.11, 0.36, "x", 12, smooth=True, color="#2F6FB3")
        b.sphere((x - 0.18 if x < 0 else x + 0.18, 0.16, 0.02), (0.05, 0.11, 0.11), 10, 6, color="#2F6FB3")
        b.box((x, 0.16, 0.02), (0.14, 0.235, 0.05), color=PAL["white"])
        b.cylinder((x + (-0.25 if x < 0 else 0.25), 0.16, 0.02), 0.03, 0.08, "x", 8, color=PAL["chrome"])
    b.beam((-0.4, 0.16, 0.06), (0.4, 0.16, 0.06), 0.015, color=PAL["chrome"])
    b.to_object("Body")
    return finish("nitrous_tanks", "Nitrous Tanks", "Attach.Rear", "Engine")


@model(KIT)
def build_turbo_scoop():
    b = MeshBuilder()
    b.box((0, 0.0, 0.03), (0.6, 0.8, 0.06), color=PAL["gunmetal"], bevel=0.02)
    b.box((0, 0.05, 0.12), (0.46, 0.55, 0.14), color=PAL["chrome"], cell="corrugated", bevel=0.02)
    # twin intakes with butterfly flaps facing forward
    for x in (-0.12, 0.12):
        b.box((x, -0.2, 0.22), (0.18, 0.28, 0.12), color=PAL["chrome"], bevel=0.015)
        b.box((x, -0.345, 0.22), (0.14, 0.01, 0.08), color=PAL["black"])
        b.box((x, -0.35, 0.22), (0.12, 0.012, 0.012), color=PAL["chrome"])
    b.cylinder((0.0, 0.3, 0.16), 0.08, 0.2, "y", 10, color=PAL["chrome"])
    b.box((0.0, 0.0, 0.29), (0.3, 0.12, 0.02), color=PAL["brick_red"])
    b.to_object("Body")
    return finish("turbo_scoop", "Turbo Scoop", "Attach.Hood", "Engine")
