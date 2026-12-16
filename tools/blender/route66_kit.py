"""Route 66 environment kit: motels, diners, gas stations, signs, farms,
trees, rocks, roadside junk and pickups.

Every prop faces -Y (toward the road when placed facing it), sits on the
ground and is centred on its footprint. Manifests add ``footprint`` (the
collision size in metres, width x length), ``category`` and ``solid`` (False
for things a car drives through: corn, bushes, pickups, slicks, caltrops).

    python tools/blender/build_all.py --kit route66
"""

from __future__ import annotations

import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Matrix, Vector  # noqa: E402

import kit_lib as K  # noqa: E402
from kit_lib import PAL, MeshBuilder, model  # noqa: E402

KIT = "route66"
P = K.PART_BASE
EMIT = K.PART_EMISSIVE
GLASS = K.PART_GLASS


def finish(name, display, category, solid=True, footprint=None, extra=None):
    e = {"category": category, "solid": solid}
    if extra:
        e.update(extra)
    return K.export_model(name, KIT, display_name=display, footprint=footprint, extra=e)


def recenter(objs_builders):
    """Shift builders so their combined XY bounds are centred on the origin."""
    lo = Vector((1e9, 1e9, 0))
    hi = Vector((-1e9, -1e9, 0))
    for b in objs_builders:
        l, h = b.bounds()
        lo.x, lo.y = min(lo.x, l.x), min(lo.y, l.y)
        hi.x, hi.y = max(hi.x, h.x), max(hi.y, h.y)
    off = Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, 0))
    for b in objs_builders:
        b.translate(off)
    return off


def text_centered(b, s, cx, z, y, height, color, part=P, depth=0.05, stroke=None, facing=-1):
    """Text on a face at depth y facing -Y (facing=-1) or +Y (facing=+1)."""
    w = K.text_width(s, height)
    if facing < 0:
        b.text(s, (cx - w / 2, y, z), height, right=(1, 0, 0), up=(0, 0, 1), depth=depth, stroke=stroke, color=color, part=part)
    else:
        b.text(s, (cx + w / 2, y, z), height, right=(-1, 0, 0), up=(0, 0, 1), depth=depth, stroke=stroke, color=color, part=part)


def window(b, x0, x1, z0, z1, y, frame_color=PAL["white"], facing=-1, frame=0.08):
    """A framed window on a wall at plane y."""
    d = 0.06 * facing
    b.box_minmax((x0, min(y, y + d), z0), (x1, max(y, y + d), z1), color=PAL["glass"], part=GLASS, cell="window")
    f = frame
    yy0, yy1 = min(y, y + d * 1.6), max(y, y + d * 1.6)
    b.box_minmax((x0 - f, yy0, z0 - f), (x1 + f, yy1, z0), color=frame_color)
    b.box_minmax((x0 - f, yy0, z1), (x1 + f, yy1, z1 + f), color=frame_color)
    b.box_minmax((x0 - f, yy0, z0), (x0, yy1, z1), color=frame_color)
    b.box_minmax((x1, yy0, z0), (x1 + f, yy1, z1), color=frame_color)


def door(b, x0, x1, z1, y, color, facing=-1):
    d = 0.08 * facing
    b.box_minmax((x0, min(y, y + d), 0.02), (x1, max(y, y + d), z1), color=color, cell="grime")
    kx = x1 - 0.12 if facing < 0 else x0 + 0.12
    b.box((kx, y + d * 1.6, z1 * 0.48), (0.06, 0.06, 0.06), color=PAL["chrome"])


# ---------------------------------------------------------------------------
# Buildings


@model(KIT)
def build_motel_block():
    b = MeshBuilder()
    # concrete walkway and base
    b.box_minmax((-12, -4.5, 0), (12, 5.0, 0.2), color=PAL["concrete"], cell="asphalt")
    # room block
    b.box_minmax((-12, -1.0, 0.2), (12, 5.0, 3.6), color=PAL["cream"], cell="siding", tile=2.0,
                 faces_attrs={"bottom": False})
    b.box_minmax((-12.1, -1.1, 0.2), (12.1, 5.1, 0.7), color=PAL["brick_red"], cell="brick", tile=1.0, faces_attrs={"bottom": False})
    # roof slab and parapet band
    b.box_minmax((-12.3, -1.3, 3.6), (12.3, 5.3, 4.0), color=PAL["teal"], cell="grime")
    # walkway canopy
    b.box_minmax((-12.3, -4.4, 3.0), (12.3, -1.0, 3.25), color=PAL["white"])
    b.box_minmax((-12.3, -4.45, 2.85), (12.3, -4.3, 3.25), color=PAL["teal"])
    for x in range(-12, 13, 4):
        xx = max(-12.0, min(12.0, float(x)))
        xx = xx + (0.1 if xx <= -12 else (-0.1 if xx >= 12 else 0))
        b.box((xx, -4.1, 1.6), (0.18, 0.18, 2.8), color=PAL["white"])
    # rooms: door + window each, alternating door colours
    door_cols = [PAL["teal"], PAL["mustard"], PAL["pink"], PAL["sky"]]
    for i in range(8):
        x0 = -12 + i * 3.0
        door(b, x0 + 0.4, x0 + 1.3, 2.3, -1.0, door_cols[i % 4])
        window(b, x0 + 1.7, x0 + 2.7, 1.1, 2.2, -1.0)
        # room number plate
        b.box((x0 + 0.85, -1.06, 2.55), (0.3, 0.04, 0.2), color=PAL["white"])
    # office at the west end, a step taller, with rooftop AC
    b.box_minmax((-12.6, -1.6, 4.0), (-7.0, 5.3, 4.7), color=PAL["cream"], cell="siding")
    text_centered(b, "OFFICE", -9.8, 4.12, -1.6, 0.42, PAL["teal"], depth=0.04)
    b.box_minmax((4.0, 1.5, 4.0), (5.4, 2.9, 4.9), color=PAL["steel"], cell="corrugated")
    b.box_minmax((-3.0, 2.0, 4.0), (-2.2, 2.8, 4.5), color=PAL["steel"])
    recenter([b])
    b.to_object("Body")
    return finish("motel_block", "Motel Block", "building")


@model(KIT)
def build_motel_sign():
    b = MeshBuilder()
    # poles
    for x in (-0.55, 0.55):
        b.cylinder((x, 0.0, 2.0), 0.09, 4.0, "z", 8, color=PAL["steel"])
    # main board with border
    b.box_minmax((-0.95, -0.25, 3.9), (0.95, 0.25, 7.6), color=PAL["teal"], cell="grime", bevel=0.04)
    b.box_minmax((-0.85, -0.28, 4.0), (0.85, -0.25, 7.5), color=PAL["cream"])
    # neon MOTEL stacked vertically
    letters = "MOTEL"
    for i, ch in enumerate(letters):
        z = 7.0 - i * 0.62
        text_centered(b, ch, 0.0, z, -0.28, 0.5, PAL["neon_pink"], part=EMIT, depth=0.05, stroke=0.07)
    # star on top
    star = []
    for k in range(10):
        r = 0.45 if k % 2 == 0 else 0.2
        a = math.pi / 2 + k * math.pi / 5
        star.append((r * math.cos(a), r * math.sin(a)))
    b.prism(star, -0.08, 0.08, origin=(0, 0, 7.98), color=PAL["neon_yellow"], part=EMIT)
    b.cylinder((0, 0, 7.6), 0.05, 0.1, "z", 6, color=PAL["steel"])
    # arrow with bulbs
    arrow = [(-1.5, 0.0), (-1.05, 0.35), (-1.05, 0.15), (1.5, 0.15), (1.5, -0.15), (-1.05, -0.15), (-1.05, -0.35)]
    b.prism(arrow, -0.1, 0.1, origin=(0, 0, 3.55), color=PAL["mustard"], cell="grime")
    for k in range(9):
        x = -1.2 + k * 0.32
        b.sphere((x, -0.13, 3.55), 0.05, 6, 4, color=PAL["neon_yellow"], part=EMIT)
    # VACANCY panel
    b.box_minmax((-0.8, -0.12, 2.6), (0.8, 0.12, 3.2), color=PAL["black"])
    text_centered(b, "VACANCY", 0.0, 2.75, -0.12, 0.28, PAL["neon_green"], part=EMIT, depth=0.04, stroke=0.045)
    recenter([b])
    b.to_object("Body")
    return finish("motel_sign", "Motel Sign", "sign", footprint=(1.4, 0.3))


@model(KIT)
def build_diner():
    b = MeshBuilder()
    bands = [
        (0.0, 0.45, dict(color=PAL["black"])),
        (0.45, 1.0, dict(color=PAL["cream"], cell="grime")),
        (1.0, 1.12, dict(color=PAL["chrome"])),
        (1.12, 1.28, dict(color=PAL["brick_red"])),
        (1.28, 1.4, dict(color=PAL["chrome"])),
        (1.4, 2.6, dict(color=PAL["glass"], part=GLASS, cell="window")),
        (2.6, 2.72, dict(color=PAL["chrome"])),
        (2.72, 3.9, dict(color=PAL["cream"], cell="siding")),
    ]
    outline = K.stadium(5.5, 2.5, 8)
    flat = dict(u=(1, 0, 0), w=(0, 1, 0))  # outline in XY, extruded along -Z
    for z0, z1, a in bands:
        b.prism(outline, -z0, -z1, caps=(False, False), **flat, **a)
    # roof: a slightly larger cap with a raised clerestory and vents
    b.prism(K.stadium(5.6, 2.7, 8), -3.9, -4.3, **flat, color=PAL["brick_red"])
    b.box_minmax((-4.0, -1.2, 4.3), (4.0, 1.2, 4.6), color=PAL["cream"], faces_attrs={"top": dict(color=PAL["brick_red"])})
    for x in (-2.5, 0.0, 2.5):
        b.cylinder((x, 0.6, 4.8), 0.22, 0.4, "z", 8, color=PAL["steel"])
    # window mullions
    for i in range(-5, 6):
        b.box((i * 1.0, -2.52, 2.0), (0.06, 0.06, 1.2), color=PAL["chrome"])
    # entry vestibule
    b.box_minmax((-1.4, -3.5, 0.0), (1.4, -2.4, 3.0), color=PAL["cream"], cell="grime")
    b.box_minmax((-0.7, -3.56, 0.05), (0.7, -3.5, 2.3), color=PAL["glass"], part=GLASS, cell="window")
    b.box_minmax((-1.7, -3.9, 3.0), (1.7, -2.4, 3.2), color=PAL["chrome"])
    # back kitchen
    b.box_minmax((-4.5, 2.2, 0.0), (2.5, 4.5, 3.2), color=PAL["white"], cell="siding", tile=1.5)
    b.cylinder((-3.0, 3.4, 3.6), 0.25, 0.8, "z", 8, color=PAL["steel"])
    b.box((1.0, 3.3, 3.5), (1.2, 1.0, 0.6), color=PAL["steel"], cell="corrugated")
    # steps
    b.box_minmax((-1.0, -4.3, 0.0), (1.0, -3.5, 0.2), color=PAL["concrete"])
    recenter([b])
    b.to_object("Body")
    return finish("diner", "Diner", "building")


@model(KIT)
def build_diner_sign():
    b = MeshBuilder()
    b.cylinder((0, 0, 2.0), 0.16, 4.0, "z", 10, color=PAL["steel"])
    # round board with ring
    b.cylinder((0, 0, 5.15), 1.85, 0.42, "y", 24, smooth=False, color=PAL["brick_red"])
    b.cylinder((0, -0.22, 5.15), 1.65, 0.04, "y", 24, smooth=False, color=PAL["cream"])
    # neon ring of bulbs
    for k in range(20):
        a = 2 * math.pi * k / 20
        b.sphere((1.75 * math.cos(a), -0.24, 5.15 + 1.75 * math.sin(a)), 0.05, 6, 4, color=PAL["neon_yellow"], part=EMIT)
    text_centered(b, "DINER", 0.0, 4.85, -0.24, 0.6, PAL["neon_red"], part=EMIT, depth=0.06, stroke=0.09)
    # EAT panel
    b.box_minmax((-1.2, -0.15, 3.25), (1.2, 0.15, 4.0), color=PAL["teal"], bevel=0.03)
    text_centered(b, "EAT", 0.0, 3.42, -0.15, 0.4, PAL["neon_blue"], part=EMIT, depth=0.05, stroke=0.07)
    recenter([b])
    b.to_object("Body")
    return finish("diner_sign", "Diner Sign", "sign", footprint=(0.4, 0.4))


@model(KIT)
def build_gas_station():
    b = MeshBuilder()
    # forecourt slab
    b.box_minmax((-6, -4, 0), (6, 4, 0.08), color=PAL["concrete"], cell="asphalt")
    # canopy
    b.box_minmax((-6.0, -4.0, 4.1), (2.0, 2.0, 4.4), color=PAL["white"])
    b.box_minmax((-6.1, -4.1, 4.4), (2.1, 2.1, 4.85), color=PAL["brick_red"], faces_attrs={"top": dict(color=PAL["steel"])})
    b.box_minmax((-6.12, -4.12, 4.55), (2.12, 2.12, 4.68), color=PAL["white"], faces_attrs={"top": False, "bottom": False})
    for x in (-5.4, 1.4):
        for y in (-3.4, 1.4):
            b.box((x, y, 2.05), (0.3, 0.3, 4.1), color=PAL["white"])
    text_centered(b, "GAS", -2.0, 4.48, -4.12, 0.3, PAL["white"], depth=0.03)
    # pump island + two pumps
    b.box_minmax((-3.6, -1.6, 0.08), (-0.4, -0.4, 0.28), color=PAL["concrete"], bevel=0.04)
    for x in (-2.8, -1.2):
        _pump(b, (x, -1.0, 0.28), 0.9)
    # shop
    b.box_minmax((2.4, -1.5, 0.0), (6.0, 4.0, 3.6), color=PAL["cream"], cell="siding", tile=1.5, faces_attrs={"bottom": False})
    b.box_minmax((2.3, -1.6, 3.6), (6.1, 4.1, 3.85), color=PAL["brick_red"])
    window(b, 2.8, 4.6, 0.9, 2.4, -1.5)
    door(b, 4.9, 5.7, 2.3, -1.5, PAL["teal"])
    # sign on the shop roof
    b.box_minmax((2.8, -0.5, 3.85), (5.6, -0.3, 4.95), color=PAL["white"], bevel=0.03)
    text_centered(b, "FUEL", 4.2, 4.1, -0.5, 0.6, PAL["brick_red"], depth=0.04)
    # oil can rack
    b.box_minmax((2.6, -2.0, 0.0), (3.4, -1.6, 0.9), color=PAL["steel"])
    recenter([b])
    b.to_object("Body")
    return finish("gas_station", "Gas Station", "building")


def _pump(b, base, scale=1.0, body_color=None):
    x, y, z = base
    s = scale
    body_color = body_color or PAL["brick_red"]
    b.box((x, y, z + 0.05 * s), (0.75 * s, 0.55 * s, 0.1 * s), color=PAL["concrete"])
    b.box((x, y, z + 0.72 * s), (0.62 * s, 0.45 * s, 1.24 * s), color=body_color, cell="grime", bevel=0.05 * s)
    # dial window and price strip
    b.box((x, y - 0.23 * s, z + 1.05 * s), (0.42 * s, 0.03 * s, 0.32 * s), color=PAL["glass"], part=GLASS)
    b.box((x, y - 0.235 * s, z + 0.7 * s), (0.42 * s, 0.03 * s, 0.1 * s), color=PAL["white"])
    # cap and globe
    b.cylinder((x, y, z + 1.4 * s), 0.12 * s, 0.12 * s, "z", 10, color=PAL["chrome"])
    b.sphere((x, y, z + 1.6 * s), 0.19 * s, 12, 8, color=PAL["cream"], part=EMIT)
    # nozzle and hose
    b.box((x + 0.34 * s, y, z + 0.9 * s), (0.08 * s, 0.12 * s, 0.25 * s), color=PAL["black"])
    pts = [(x + 0.36 * s, y, z + 0.78 * s), (x + 0.45 * s, y, z + 0.45 * s), (x + 0.42 * s, y - 0.05 * s, z + 0.15 * s), (x + 0.32 * s, y - 0.1 * s, z + 0.9 * s)]
    for i in range(len(pts) - 1):
        b.beam(pts[i], pts[i + 1], 0.04 * s, color=PAL["black"], extend=0.02 * s)


@model(KIT)
def build_gas_pump():
    b = MeshBuilder()
    _pump(b, (0, 0, 0), 1.0)
    recenter([b])
    b.to_object("Body")
    return finish("gas_pump", "Gas Pump", "prop", footprint=(0.8, 0.6))


@model(KIT)
def build_garage():
    b = MeshBuilder()
    # apron
    b.box_minmax((-5, -6, 0), (5, -4.6, 0.08), color=PAL["concrete"], cell="asphalt")
    # walls
    b.box_minmax((-5, -4.8, 0), (5, 6, 5.0), color=PAL["brick_red"], cell="brick", tile=1.2, faces_attrs={"bottom": False})
    b.box_minmax((-5.15, -4.95, 5.0), (5.15, 6.15, 5.25), color=PAL["concrete"])
    # stepped false front
    b.box_minmax((-5.0, -4.95, 5.25), (5.0, -4.65, 5.75), color=PAL["cream"])
    b.box_minmax((-3.0, -4.95, 5.75), (3.0, -4.65, 6.0), color=PAL["cream"])
    b.box_minmax((-5.1, -5.0, 4.0), (5.1, -4.9, 5.2), color=PAL["cream"])
    text_centered(b, "GARAGE", 0.0, 4.25, -5.0, 0.75, PAL["barn_red"], depth=0.05)
    # roll-up door
    b.box_minmax((-4.2, -4.92, 0.05), (0.8, -4.8, 3.8), color=PAL["chrome"], cell="corrugated", tile=0.9)
    b.box_minmax((-4.4, -5.0, 3.8), (1.0, -4.8, 4.0), color=PAL["gunmetal"])
    for x in (-4.4, 0.8):
        b.box_minmax((x, -5.0, 0.0), (x + 0.2, -4.8, 3.8), color=PAL["gunmetal"])
    # side door and window
    door(b, 1.8, 2.7, 2.3, -4.8, PAL["teal"])
    window(b, 3.2, 4.4, 1.2, 2.4, -4.8)
    # tyre stack and oil drum by the door
    for k in range(3):
        b.lathe([(0.2, 0.0), (0.36, 0.02), (0.38, 0.12), (0.36, 0.22), (0.2, 0.24)], center=(4.3, -5.4, 0.08 + k * 0.24),
                axis="z", segments=12, color=PAL["tyre"], cell="tread", caps=False)
    b.cylinder((3.3, -5.4, 0.53), 0.3, 0.9, "z", 10, color=PAL["steel_blue"], cell="rust")
    # roof vent
    b.cylinder((2.0, 2.0, 5.6), 0.35, 0.7, "z", 10, color=PAL["steel"])
    recenter([b])
    b.to_object("Body")
    return finish("garage", "Garage", "building")


@model(KIT)
def build_grain_elevator():
    b = MeshBuilder()
    col = PAL["concrete"]
    for x in (-1.9, 1.9):
        for y in (-1.9, 1.9):
            b.cylinder((x, y, 12.0), 1.95, 24.0, "z", 16, smooth=True, color=col, cell="grime")
            b.frustum((x, y, 24.0), (x, y, 25.0), 1.95, 0.4, 16, color=PAL["steel"])
    # headhouse
    b.box_minmax((-1.6, -3.0, 24.0), (1.6, 3.0, 28.6), color=PAL["white"], cell="corrugated", tile=1.0)
    b.extrude_profile([(-3.2, 28.6), (3.2, 28.6), (0.0, 30.0)], 1.8, color=PAL["barn_red"])
    text_centered(b, "CO-OP", 0.0, 25.5, -3.0, 1.0, PAL["barn_red"], depth=0.08)
    # spout and leg
    b.beam((2.0, -3.2, 26.0), (4.3, -3.0, 18.0), 0.35, color=PAL["steel"])
    b.box_minmax((-0.6, -4.2, 0.0), (0.6, -3.6, 24.0), color=PAL["steel"], cell="corrugated")
    # loading shed
    b.box_minmax((-4.0, -4.2, 0.0), (-0.8, -2.0, 4.0), color=PAL["wood_grey"], cell="corrugated", tile=1.0)
    recenter([b])
    b.to_object("Body")
    return finish("grain_elevator", "Grain Elevator", "landmark")


@model(KIT)
def build_water_tower():
    b = MeshBuilder()
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p0 = Vector((sx * 2.55, sy * 2.55, 0.0))
            p1 = Vector((sx * 1.8, sy * 1.8, 12.2))
            legs.append((p0, p1))
            b.beam(p0, p1, 0.28, color=PAL["steel"])
            b.box((p0.x, p0.y, 0.2), (0.45, 0.45, 0.4), color=PAL["concrete"])
    # cross braces between adjacent legs
    pairs = [(0, 1), (1, 3), (3, 2), (2, 0)]
    for a, c in pairs:
        for t0, t1 in ((0.05, 0.5), (0.5, 0.95)):
            pa0 = legs[a][0].lerp(legs[a][1], t0)
            pc1 = legs[c][0].lerp(legs[c][1], t1)
            pc0 = legs[c][0].lerp(legs[c][1], t0)
            pa1 = legs[a][0].lerp(legs[a][1], t1)
            b.beam(pa0, pc1, 0.08, color=PAL["steel"])
            b.beam(pc0, pa1, 0.08, color=PAL["steel"])
        pm_a = legs[a][0].lerp(legs[a][1], 0.5)
        pm_c = legs[c][0].lerp(legs[c][1], 0.5)
        b.beam(pm_a, pm_c, 0.12, color=PAL["steel"])
    # tank
    b.lathe([(0.0, 12.0), (2.4, 12.0), (3.0, 12.6), (3.0, 16.0), (2.9, 16.1), (0.35, 17.6), (0.0, 17.7)],
            center=(0, 0, 0), axis="z", segments=20, smooth=False, color=PAL["sky"], cell="grime", caps=False)
    b.lathe([(3.0, 14.3), (3.06, 14.3), (3.06, 14.9), (3.0, 14.9)], center=(0, 0, 0), axis="z", segments=20, smooth=False,
            color=PAL["white"], caps=False)
    b.cylinder((0, 0, 17.85), 0.08, 0.4, "z", 6, color=PAL["steel"])
    # catwalk ring
    b.lathe([(3.0, 12.55), (3.28, 12.55), (3.28, 12.65), (3.0, 12.65)], axis="z", segments=20, smooth=False, color=PAL["steel"], caps=False)
    recenter([b])
    b.to_object("Body")
    return finish("water_tower", "Water Tower", "landmark", footprint=(6.0, 6.0))


@model(KIT)
def build_billboard():
    b = MeshBuilder()
    for x in (-3.5, 0.0, 3.5):
        b.box((x, 0.0, 1.6), (0.22, 0.22, 3.2), color=PAL["wood_dark"], cell="wood")
    # catwalk
    b.box_minmax((-5.0, -0.38, 2.85), (5.0, -0.15, 2.95), color=PAL["steel"])
    # panel frame and face
    b.box_minmax((-5.0, -0.15, 2.95), (5.0, 0.12, 7.0), color=PAL["wood_dark"], cell="wood")
    face_y = -0.17
    b.box_minmax((-4.85, face_y, 3.1), (4.85, -0.15, 6.85), color=PAL["sky"], cell="grime")
    # sea band and sun
    b.box_minmax((-4.85, face_y - 0.01, 3.1), (4.85, face_y + 0.01, 4.1), color=PAL["steel_blue"])
    for k in range(6):
        x0 = -4.8 + k * 1.6
        b.box_minmax((x0, face_y - 0.02, 4.05), (x0 + 0.9, face_y, 4.18), color=PAL["white"])
    b.cylinder((3.0, face_y - 0.01, 5.6), 0.8, 0.03, "y", 16, smooth=False, color=PAL["mustard"])
    text_centered(b, "SEE THE", -1.3, 5.75, face_y - 0.02, 0.6, PAL["white"], depth=0.03)
    text_centered(b, "PACIFIC", -1.3, 4.55, face_y - 0.02, 0.9, PAL["brick_red"], depth=0.03)
    # survivor graffiti
    b.text("KEEP DRIVING", (-4.4, face_y - 0.05, 3.25), 0.4, right=(1, 0, 0.06), up=(0, 0, 1), depth=0.02, stroke=0.06, color=PAL["neon_red"])
    # torn corner
    b.prism([(3.6, 6.85), (4.85, 6.85), (4.85, 5.9)], -0.2, -0.16, u=(1, 0, 0), w=(0, 0, 1), color=PAL["wood_dark"])
    recenter([b])
    b.to_object("Body")
    return finish("billboard", "Billboard", "sign", footprint=(7.5, 0.5))


def shield_outline(w=0.9, h=0.9):
    """A generic highway shield: flat top with two dips, curved sides,
    pointed bottom. Returns (x, z) points with the bottom tip at z=0."""
    pts = []
    hw = w / 2
    # bottom tip up the right side
    for k in range(9):
        t = k / 8
        a = math.pi * 0.5 * t
        x = hw * math.sin(a)
        z = h * 0.55 * (1 - math.cos(a)) ** 1.0
        pts.append((x, z))
    pts.append((hw, h * 0.86))
    pts.append((hw * 0.72, h))
    pts.append((hw * 0.36, h * 0.93))
    pts.append((0.0, h))
    pts.append((-hw * 0.36, h * 0.93))
    pts.append((-hw * 0.72, h))
    pts.append((-hw, h * 0.86))
    for k in range(8, 0, -1):
        t = k / 8
        a = math.pi * 0.5 * t
        pts.append((-hw * math.sin(a), h * 0.55 * (1 - math.cos(a))))
    return pts


@model(KIT)
def build_route66_shield():
    b = MeshBuilder()
    b.box((0, 0.04, 0.85), (0.1, 0.08, 1.7), color=PAL["steel"])
    outer = shield_outline(0.9, 0.92)
    inner = [(x * 0.86, z * 0.86 + 0.06) for x, z in outer]
    # A steel blank with the black printed on its face only: all black, its back showed black from behind (owner's
    # playtest, 29 Nov 2026), where a real shield's back is bare galvanised steel.
    b.prism(outer, -0.026, 0.0, origin=(0, 0, 1.58), color=PAL["steel"])
    b.prism(outer, -0.03, -0.026, origin=(0, 0, 1.58), color=PAL["black"])
    b.prism(inner, -0.05, -0.03, origin=(0, 0, 1.58), color=PAL["white"])
    text_centered(b, "ROUTE", 0.0, 1.58 + 0.64, -0.05, 0.1, PAL["black"], depth=0.02, stroke=0.018)
    text_centered(b, "66", 0.0, 1.58 + 0.22, -0.05, 0.36, PAL["black"], depth=0.02, stroke=0.06)
    recenter([b])
    b.to_object("Body")
    return finish("route66_shield", "Route 66 Shield", "sign", footprint=(0.15, 0.15))


@model(KIT)
def build_telephone_pole():
    b = MeshBuilder()
    b.frustum((0, 0, 0), (0, 0, 9.0), 0.15, 0.11, 8, color=PAL["wood_dark"], cell="wood")
    for z, w in ((8.3, 1.6), (7.5, 1.2)):
        b.box((0, 0, z), (w, 0.12, 0.12), color=PAL["wood_dark"], cell="wood")
        for x in (-w / 2 + 0.1, -w / 4, w / 4, w / 2 - 0.1):
            if abs(x) < 0.12:
                continue
            b.frustum((x, 0, z + 0.06), (x, 0, z + 0.24), 0.04, 0.03, 6, color="#5E8F7A")
    b.beam((0.0, 0.0, 8.2), (0.5, 0.0, 7.7), 0.05, color=PAL["steel"])
    b.cylinder((0.0, 0.18, 6.6), 0.22, 0.55, "z", 8, color=PAL["steel"])  # transformer can
    recenter([b])
    b.to_object("Body")
    return finish("telephone_pole", "Telephone Pole", "pole", footprint=(0.3, 0.3))


@model(KIT)
def build_fence_segment():
    b = MeshBuilder()
    for x in (-1.92, 0.0, 1.92):
        b.box((x, 0, 0.6), (0.12, 0.1, 1.2), color=PAL["wood_grey"], cell="wood")
    for z in (0.35, 0.7, 1.05):
        b.box((0, -0.06, z), (4.0, 0.04, 0.14), color=PAL["wood_grey"], cell="wood")
    recenter([b])
    b.to_object("Body")
    return finish("fence_segment", "Ranch Fence", "barrier", solid=False, footprint=(4.0, 0.15))


def _jersey(b, center=(0, 0, 0), length=3.0, color=None, rot=0.0):
    sub = MeshBuilder()
    prof = [(-0.3, 0.0), (0.3, 0.0), (0.3, 0.08), (0.15, 0.33), (0.08, 0.8), (-0.08, 0.8), (-0.15, 0.33), (-0.3, 0.08)]
    sub.extrude_profile(prof, length / 2, chamfer=0.02, color=color or PAL["concrete"], cell="grime")
    # red/white hazard band
    for k in range(5):
        x0 = -length / 2 + 0.2 + k * (length - 0.4) / 5
        c = PAL["brick_red"] if k % 2 == 0 else PAL["white"]
        sub.box_minmax((x0, -0.13, 0.55), (x0 + (length - 0.4) / 5, -0.105, 0.7), color=c)
    b.merge(sub, Matrix.Translation(Vector(center)) @ Matrix.Rotation(rot, 4, "Z"))


@model(KIT)
def build_jersey_barrier():
    b = MeshBuilder()
    _jersey(b)
    b.text("NO", (0.6, -0.16, 0.18), 0.25, right=(1, 0, 0), up=(0, 0.2, 1), depth=0.01, stroke=0.04, color=PAL["neon_red"])
    recenter([b])
    b.to_object("Body")
    return finish("jersey_barrier", "Jersey Barrier", "barrier")


def _tyre(b, center, r_out=0.36, r_in=0.2, h=0.24, axis="z"):
    hh = h / 2
    b.lathe([(r_in, -hh), (r_out * 0.94, -hh), (r_out, -hh * 0.5), (r_out, hh * 0.5), (r_out * 0.94, hh), (r_in, hh), (r_in, -hh)],
            center=center, axis=axis, segments=12, smooth=False, color=PAL["tyre"], cell="tread", caps=False)


def _barrel(b, center, color, r=0.3, h=0.9, axis="z", tilt=None):
    sub = MeshBuilder()
    sub.lathe([(0.0, 0.0), (r, 0.0), (r, h * 0.3), (r * 1.04, h * 0.32), (r, h * 0.34), (r, h * 0.66), (r * 1.04, h * 0.68),
               (r, h * 0.7), (r, h), (0.0, h)], axis="z", segments=12, smooth=False, color=color, cell="rust", caps=False)
    m = Matrix.Translation(Vector(center))
    if tilt is not None:
        m = m @ tilt
    b.merge(sub, m)


@model(KIT)
def build_roadblock_junk():
    b = MeshBuilder()
    rng = random.Random(7)
    # two barriers at the base, tilted a little
    _jersey(b, (-2.3, 0.2, 0.0), 3.0, rot=0.06)
    _jersey(b, (2.4, -0.1, 0.0), 3.0, rot=-0.08)
    # barrels and tyres
    _barrel(b, (-0.4, 0.4, 0.0), PAL["steel_blue"])
    _barrel(b, (0.35, -0.3, 0.0), PAL["rust_orange"])
    _barrel(b, (-3.3, -0.5, 0.3), PAL["olive"], tilt=Matrix.Rotation(math.radians(-90), 4, "Y"))
    for k, (x, y, z) in enumerate(((3.6, 0.5, 0.0), (3.6, 0.5, 0.24), (3.4, 0.4, 0.48), (-1.0, -0.6, 0.0))):
        _tyre(b, (x, y, z + 0.12))
    # crossed planks
    for (a, c) in (((-3.8, -0.3, 0.3), (-0.5, 0.1, 1.8)), ((-2.5, 0.2, 1.85), (1.2, -0.2, 0.6)), ((0.6, 0.0, 1.75), (3.9, 0.3, 0.4)),
                   ((1.5, -0.4, 0.5), (3.3, -0.2, 1.85))):
        b.beam(a, c, 0.25, 0.06, up=(0, 1, 0), color=PAL["wood"], cell="wood", extend=0.1)
    # a car door leaning in the middle
    door_m = Matrix.Translation(Vector((-1.3, -0.75, 0.05))) @ Matrix.Rotation(math.radians(-18), 4, "X") @ Matrix.Rotation(0.1, 4, "Z")
    d = MeshBuilder()
    d.box_minmax((0.0, 0.0, 0.0), (1.2, 0.08, 1.05), color="#5E7FA8", cell="rust", bevel=0.02)
    d.box_minmax((0.12, -0.02, 0.6), (1.08, 0.02, 1.0), color=PAL["glass"], part=GLASS)
    b.merge(d, door_m)
    # corrugated sheet with a warning sprayed on it
    s = MeshBuilder()
    s.box_minmax((0.0, 0.0, 0.0), (2.3, 0.05, 1.5), color=PAL["chrome"], cell="corrugated")
    s.text("TURN BACK", (0.12, -0.03, 0.5), 0.36, right=(1, 0, 0), up=(0, 0, 1), depth=0.02, stroke=0.06, color=PAL["neon_red"])
    b.merge(s, Matrix.Translation(Vector((0.9, -0.95, 0.15))) @ Matrix.Rotation(math.radians(-12), 4, "X"))
    # loose junk on top
    for k in range(6):
        x = rng.uniform(-3.4, 3.4)
        b.box((x, rng.uniform(-0.4, 0.4), rng.uniform(0.8, 1.6)), (rng.uniform(0.3, 0.7), rng.uniform(0.2, 0.5), rng.uniform(0.1, 0.3)),
              color=rng.choice([PAL["steel"], PAL["rust"], PAL["wood_grey"]]), cell="rust")
    recenter([b])
    b.to_object("Body")
    return finish("roadblock_junk", "Roadblock", "barrier")


@model(KIT)
def build_tire_pile():
    b = MeshBuilder()
    for (x, y, z) in ((-0.38, -0.2, 0.12), (0.38, -0.22, 0.12), (0.0, 0.42, 0.12), (0.0, 0.05, 0.36), (0.05, 0.02, 0.6), (-0.02, 0.06, 0.84)):
        _tyre(b, (x, y, z))
    # one leaning tyre
    t = MeshBuilder()
    _tyre(t, (0, 0, 0), axis="x")
    b.merge(t, Matrix.Translation(Vector((0.55, 0.45, 0.34))) @ Matrix.Rotation(0.3, 4, "Y"))
    recenter([b])
    b.to_object("Body")
    return finish("tire_pile", "Tyre Pile", "prop")


@model(KIT)
def build_oil_drum():
    b = MeshBuilder()
    _barrel(b, (0, 0, 0), PAL["steel_blue"])
    b.cylinder((0.12, 0.08, 0.905), 0.04, 0.02, "z", 6, color=PAL["steel"])
    recenter([b])
    b.to_object("Body")
    return finish("oil_drum", "Oil Drum", "prop")


@model(KIT)
def build_pickup_fuel_can():
    b = MeshBuilder()
    red = "#D0352B"
    b.box((0, 0, 0.19), (0.38, 0.2, 0.36), color=red, bevel=0.03)
    # embossed X on both faces
    for y, f in ((-0.1, -1), (0.1, 1)):
        b.beam((-0.13, y + 0.005 * f, 0.07), (0.13, y + 0.005 * f, 0.31), 0.03, 0.012, up=(0, 1, 0), color=shade(red, 0.82))
        b.beam((-0.13, y + 0.005 * f, 0.31), (0.13, y + 0.005 * f, 0.07), 0.03, 0.012, up=(0, 1, 0), color=shade(red, 0.82))
    # three handles
    for x in (-0.1, 0.0, 0.1):
        b.box((x, 0, 0.42), (0.03, 0.12, 0.03), color=red)
        b.box((x, -0.05, 0.395), (0.03, 0.02, 0.04), color=red)
        b.box((x, 0.05, 0.395), (0.03, 0.02, 0.04), color=red)
    # spout cap
    b.frustum((0.15, 0, 0.37), (0.17, 0, 0.45), 0.035, 0.03, 8, color=PAL["black"])
    recenter([b])
    b.to_object("Body")
    return finish("pickup_fuel_can", "Fuel Can", "pickup", solid=False, extra={"pickup": "fuel"})


def shade(c, f):
    return K.shade(c, f)


@model(KIT)
def build_pickup_scrap():
    b = MeshBuilder()
    rng = random.Random(3)
    for k in range(7):
        m = Matrix.Translation(Vector((rng.uniform(-0.22, 0.22), rng.uniform(-0.22, 0.22), 0.05 + k * 0.035))) @ \
            Matrix.Rotation(rng.uniform(0, math.pi), 4, "Z") @ Matrix.Rotation(rng.uniform(-0.25, 0.25), 4, "X")
        s = MeshBuilder()
        s.box((0, 0, 0), (rng.uniform(0.4, 0.62), rng.uniform(0.25, 0.42), 0.03), color=rng.choice([PAL["steel"], PAL["rust"], PAL["chrome"]]),
              cell="rust")
        b.merge(s, m)
    # pipe and a gear
    b.cylinder((0.0, 0.0, 0.3), 0.05, 0.75, (1, 0.35, 0.15), 8, color=PAL["steel"], cell="rust")
    g = MeshBuilder()
    g.cylinder((0, 0, 0), 0.14, 0.05, "z", 12, smooth=False, color=PAL["gunmetal"])
    for k in range(10):
        a = 2 * math.pi * k / 10
        g.box((0.16 * math.cos(a), 0.16 * math.sin(a), 0), (0.05, 0.05, 0.05), color=PAL["gunmetal"])
    b.merge(g, Matrix.Translation(Vector((-0.12, 0.12, 0.33))) @ Matrix.Rotation(0.5, 4, "X"))
    # bright bolt heads so the pile reads at speed
    for k in range(5):
        b.cylinder((rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), 0.33), 0.03, 0.03, "z", 6, color=PAL["mustard"])
    recenter([b])
    b.to_object("Body")
    return finish("pickup_scrap", "Scrap", "pickup", solid=False, extra={"pickup": "scrap"})


@model(KIT)
def build_pickup_part_battery():
    b = MeshBuilder()
    b.box((0, 0, 0.1), (0.35, 0.2, 0.2), color=PAL["black"], bevel=0.015)
    b.box((0, 0, 0.215), (0.35, 0.2, 0.03), color="#C9C2B0")
    b.box((0, -0.101, 0.1), (0.3, 0.004, 0.07), color=PAL["mustard"])
    b.cylinder((0.11, 0, 0.245), 0.025, 0.04, "z", 8, color="#D0352B")
    b.cylinder((-0.11, 0, 0.245), 0.025, 0.04, "z", 8, color=PAL["black"])
    b.box((0, 0, 0.25), (0.06, 0.16, 0.02), color=PAL["black"])
    recenter([b])
    b.to_object("Body")
    return finish("pickup_part_battery", "Car Battery", "pickup", solid=False, extra={"pickup": "part_battery"})


# ---------------------------------------------------------------------------
# Nature


def _canopy(b, center, radius, seed, colors, blobs=6, spread=1.0):
    rng = random.Random(seed)
    cx, cy, cz = center
    for k in range(blobs):
        r = radius * rng.uniform(0.55, 0.85)
        off = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.6, 0.8))) * radius * 0.55 * spread
        b.ico((cx + off.x, cy + off.y, cz + off.z), r, subdiv=2, jitter=0.1, seed=seed * 10 + k,
              color=colors[k % len(colors)], cell="flat", squash=(1, 1, 0.85), smooth=True)


@model(KIT)
def build_tree_cottonwood():
    b = MeshBuilder()
    b.frustum((0, 0, 0), (0, 0, 4.8), 0.38, 0.24, 8, color=PAL["wood_grey"], cell="wood")
    for (a, c) in (((0, 0, 3.6), (1.4, 0.3, 6.0)), ((0, 0, 4.0), (-1.3, -0.5, 6.4)), ((0, 0, 4.6), (0.2, 0.9, 7.2))):
        b.frustum(a, c, 0.18, 0.1, 6, color=PAL["wood_grey"], cell="wood")
    _canopy(b, (0, 0, 7.0), 2.6, 11, ["#6FA04A", "#5A8C3C", "#82B456", "#4F7F36"], blobs=8)
    recenter([b])
    b.to_object("Body")
    return finish("tree_cottonwood", "Cottonwood", "vegetation", footprint=(0.8, 0.8))


@model(KIT)
def build_tree_dead():
    b = MeshBuilder()
    rng = random.Random(5)
    col = "#8C7B6A"

    def branch(p, d, length, r, depth):
        q = p + d * length
        b.frustum(p, q, r, r * 0.65, 6, color=col, cell="wood")
        if depth == 0:
            return
        for k in range(2 if depth > 1 else 3):
            nd = (d + Vector((rng.uniform(-0.9, 0.9), rng.uniform(-0.9, 0.9), rng.uniform(0.0, 0.5)))).normalized()
            branch(q, nd, length * rng.uniform(0.5, 0.7), r * 0.6, depth - 1)

    branch(Vector((0, 0, 0)), Vector((0.05, 0.0, 1.0)), 3.0, 0.22, 3)
    lo, hi = b.bounds()
    # keep within 3 x 3 x 6
    sx = 3.0 / max(hi.x - lo.x, 1e-3)
    sy = 3.0 / max(hi.y - lo.y, 1e-3)
    sz = 6.0 / max(hi.z - lo.z, 1e-3)
    s = min(sx, sy)
    b.transform(Matrix.Diagonal((s, s, sz, 1.0)))
    recenter([b])
    b.to_object("Body")
    return finish("tree_dead", "Dead Tree", "vegetation", footprint=(0.5, 0.5))


@model(KIT)
def build_bush():
    b = MeshBuilder()
    for k, (x, y, r) in enumerate(((-0.3, 0.1, 0.55), (0.3, -0.1, 0.5), (0.0, 0.2, 0.45), (0.05, -0.25, 0.4))):
        b.ico((x, y, 0.42), r, subdiv=2, jitter=0.1, seed=40 + k, color=["#9BAE78", "#7E9A5E", "#A8B888", "#8CA06A"][k], cell="flat",
              squash=(1, 1, 0.85), smooth=True)
    lo, hi = b.bounds()
    b.translate((0, 0, -lo.z))
    recenter([b])
    b.to_object("Body")
    return finish("bush", "Sagebrush", "vegetation", solid=False)


@model(KIT)
def build_corn_patch():
    b = MeshBuilder()
    rng = random.Random(9)
    b.box_minmax((-3, -3, 0), (3, 3, 0.06), color=PAL["wood"], cell="dirt")
    for i in range(6):
        x = -2.5 + i * 1.0
        for j in range(7):
            y = -2.6 + j * 0.86 + rng.uniform(-0.1, 0.1)
            h = rng.uniform(1.7, 1.95)
            xx = x + rng.uniform(-0.08, 0.08)
            b.frustum((xx, y, 0.05), (xx, y, h), 0.04, 0.022, 5, smooth=False, color="#7FA243")
            for k in range(4):
                a = rng.uniform(0, 2 * math.pi)
                z = 0.4 + k * 0.32
                tip = Vector((xx + math.cos(a) * 0.48, y + math.sin(a) * 0.48, z + 0.18))
                col = "#C9B65A" if k == 3 else ("#8DB04A" if k % 2 else "#6E9A3A")
                b.beam((xx, y, z), tip, 0.15, 0.012, color=col)
            b.frustum((xx, y, h), (xx, y, h + 0.12), 0.05, 0.0, 4, caps=False, color=PAL["corn"])
            if j % 2 == 0:
                b.sphere((xx + 0.06, y, 1.0), (0.04, 0.04, 0.11), 6, 4, color=PAL["mustard"])
    recenter([b])
    b.to_object("Body")
    return finish("corn_patch", "Corn Patch", "vegetation", solid=False)


def _strata_rock(b, center, radius, seed, squash):
    sub = MeshBuilder()
    sub.ico(center, radius, subdiv=2, jitter=0.16, seed=seed, squash=squash, color=PAL["rock"], cell="dirt")
    bands = [PAL["rock"], PAL["rock_dark"], PAL["sand"], PAL["rock"], "#C08A5E"]

    def band(f):
        z = sum((sub.verts[i].z for i in f.verts), 0.0) / len(f.verts)
        f.color = K.hex_rgb(bands[int(max(0, z) / 0.38) % len(bands)])

    sub.recolor(band)
    b.merge(sub)


@model(KIT)
def build_rock_large():
    b = MeshBuilder()
    _strata_rock(b, (0, 0, 1.25), 1.9, 21, (1.05, 1.0, 0.8))
    _strata_rock(b, (1.1, -0.7, 0.5), 0.9, 22, (1.0, 1.0, 0.7))
    lo, hi = b.bounds()
    b.translate((0, 0, -lo.z - 0.04))  # sunk a little into the ground
    recenter([b])
    b.to_object("Body")
    return finish("rock_large", "Large Rock", "rock")


@model(KIT)
def build_rock_small():
    b = MeshBuilder()
    _strata_rock(b, (0, 0, 0.45), 0.72, 31, (1.0, 1.0, 0.72))
    lo, hi = b.bounds()
    b.translate((0, 0, -lo.z - 0.05))
    recenter([b])
    b.to_object("Body")
    return finish("rock_small", "Small Rock", "rock")


# ---------------------------------------------------------------------------
# Farm and landmarks


@model(KIT)
def build_windmill():
    b = MeshBuilder()
    top = 10.6
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p0 = Vector((sx * 1.4, sy * 1.4, 0.0))
            p1 = Vector((sx * 0.3, sy * 0.3, top))
            legs.append((p0, p1))
            b.beam(p0, p1, 0.1, color=PAL["steel"])
    for t in (0.2, 0.45, 0.7, 0.9):
        ring = [l[0].lerp(l[1], t) for l in legs]
        for a, c in ((0, 1), (1, 3), (3, 2), (2, 0)):
            b.beam(ring[a], ring[c], 0.05, color=PAL["steel"])
    for a, c in ((0, 1), (1, 3), (3, 2), (2, 0)):
        for t0, t1 in ((0.0, 0.2), (0.2, 0.45), (0.45, 0.7)):
            b.beam(legs[a][0].lerp(legs[a][1], t0), legs[c][0].lerp(legs[c][1], t1), 0.035, color=PAL["steel"])
    # platform, head and tail vane
    b.box((0, 0, top + 0.05), (1.0, 1.0, 0.1), color=PAL["wood"], cell="wood")
    b.box((0, 0.0, top + 0.4), (0.3, 0.7, 0.4), color=PAL["gunmetal"])
    b.beam((0, 0.2, top + 0.45), (0, 1.3, top + 0.55), 0.06, color=PAL["steel"])
    b.box((0.0, 1.25, top + 0.7), (0.04, 0.6, 0.6), color=PAL["white"])
    b.to_object("Body")
    # rotor, spinning about the forward axis (Blender -Y)
    r = MeshBuilder()
    r.cylinder((0, 0, 0), 0.14, 0.25, "y", 10, color=PAL["gunmetal"])
    blades = 16
    for k in range(blades):
        a = 2 * math.pi * k / blades
        d = Vector((math.cos(a), 0, math.sin(a)))
        side = Vector((-math.sin(a), 0, math.cos(a)))
        p0 = d * 0.4
        p1 = d * 1.48
        r.quad(p0 - side * 0.06, p1 - side * 0.14 + Vector((0, -0.04, 0)), p1 + side * 0.14 + Vector((0, 0.04, 0)), p0 + side * 0.06 + Vector((0, 0.02, 0)),
               expect=(0, -1, 0), color=PAL["white"] if k % 2 else PAL["brick_red"])
        r.quad(p0 - side * 0.06, p0 + side * 0.06 + Vector((0, 0.02, 0)), p1 + side * 0.14 + Vector((0, 0.04, 0)), p1 - side * 0.14 + Vector((0, -0.04, 0)),
               expect=(0, 1, 0), color=PAL["white"] if k % 2 else PAL["brick_red"])
        r.beam(Vector((0, 0, 0)), d * 0.45, 0.03, color=PAL["steel"])
    for rad in (0.75, 1.2):
        ring_pts = [Vector((math.cos(2 * math.pi * k / 24) * rad, 0.02, math.sin(2 * math.pi * k / 24) * rad)) for k in range(25)]
        for k in range(24):
            r.beam(ring_pts[k], ring_pts[k + 1], 0.03, color=PAL["steel"])
    hub = Vector((0, -0.45, top + 0.45))
    r.translate(hub)
    r.to_object("Rotor", origin=hub)
    return finish("windmill", "Farm Windmill", "landmark", footprint=(3.0, 3.0))


@model(KIT)
def build_farmhouse():
    b = MeshBuilder()
    b.box_minmax((-4.5, -3.0, 0.0), (4.5, 3.0, 0.5), color=PAL["concrete"], cell="brick")
    b.box_minmax((-4.4, -2.9, 0.5), (4.4, 2.9, 5.0), color=PAL["white"], cell="siding", tile=1.2, faces_attrs={"bottom": False})
    # gable roof, ridge along X
    b.extrude_profile([(-3.5, 4.9), (3.5, 4.9), (0.0, 7.0)], 4.9, chamfer=0.03, color=PAL["navy"], cell="grime",
                      cap_attrs=dict(color=PAL["white"], cell="siding"))
    # windows
    for x in (-3.0, -1.0, 1.4, 3.2):
        window(b, x - 0.45, x + 0.45, 3.0, 4.2, -2.9)
    for x in (-3.0, 3.2):
        window(b, x - 0.45, x + 0.45, 1.2, 2.4, -2.9)
    door(b, 0.6, 1.5, 2.6, -2.9, PAL["barn_red"])
    # porch
    b.box_minmax((-2.0, -4.0, 0.0), (3.6, -2.9, 0.45), color=PAL["wood"], cell="wood")
    for x in (-1.9, 0.0, 1.8, 3.5):
        b.box((x, -3.9, 1.7), (0.15, 0.15, 2.5), color=PAL["white"])
    b.box_minmax((-2.2, -4.2, 2.95), (3.8, -2.9, 3.2), color=PAL["navy"])
    # chimney
    b.box((-2.8, 1.0, 6.4), (0.6, 0.6, 2.2), color=PAL["brick_red"], cell="brick")
    recenter([b])
    b.to_object("Body")
    return finish("farmhouse", "Farmhouse", "building")


@model(KIT)
def build_barn():
    b = MeshBuilder()
    # built with the ridge along X, then turned so a gable end faces -Y
    prof = [(-6.0, 0.0), (6.0, 0.0), (6.0, 5.0), (4.5, 7.6), (0.0, 9.0), (-4.5, 7.6), (-6.0, 5.0)]
    red = PAL["barn_red"]
    roof = PAL["gunmetal"]
    edges = [dict(color=PAL["concrete"]), dict(color=red, cell="siding"), dict(color=roof, cell="corrugated"),
             dict(color=roof, cell="corrugated"), dict(color=roof, cell="corrugated"), dict(color=roof, cell="corrugated"),
             dict(color=red, cell="siding")]
    b.extrude_profile(prof, 8.0, chamfer=0.05, edge_attrs=edges, color=red, cap_attrs=dict(color=red, cell="siding"))
    # roof shell with overhang
    outer = [(6.35, 4.85), (4.65, 7.85), (0.0, 9.3), (-4.65, 7.85), (-6.35, 4.85)]
    inner = [(-6.05, 4.95), (-4.5, 7.55), (0.0, 8.95), (4.5, 7.55), (6.05, 4.95)]
    b.extrude_profile(outer + inner, 8.3, color=roof, cell="corrugated")
    # doors and trim on the +X gable end (becomes the front)
    x = 8.02
    sub = MeshBuilder()
    sub.box_minmax((x, -2.4, 0.0), (x + 0.1, 2.4, 4.0), color=red, cell="siding")
    for (a, c) in (((x + 0.1, -2.4, 0.0), (x + 0.1, 0.0, 4.0)), ((x + 0.1, 0.0, 0.0), (x + 0.1, -2.4, 4.0)),
                   ((x + 0.1, 0.0, 0.0), (x + 0.1, 2.4, 4.0)), ((x + 0.1, 2.4, 0.0), (x + 0.1, 0.0, 4.0))):
        sub.beam(a, c, 0.2, 0.06, up=(1, 0, 0), color=PAL["white"])
    for (a, c) in (((x + 0.12, -2.6, 4.0), (x + 0.12, 2.6, 4.0)), ((x + 0.12, -2.5, 0.0), (x + 0.12, -2.5, 4.1)),
                   ((x + 0.12, 2.5, 0.0), (x + 0.12, 2.5, 4.1)), ((x + 0.12, 0.0, 0.0), (x + 0.12, 0.0, 4.1))):
        sub.beam(a, c, 0.22, 0.06, up=(1, 0, 0), color=PAL["white"])
    sub.box_minmax((x, -1.0, 5.6), (x + 0.12, 1.0, 7.2), color=PAL["white"])
    sub.box_minmax((x + 0.05, -0.85, 5.75), (x + 0.15, 0.85, 7.05), color=PAL["wood_dark"])
    b.merge(sub)
    b.transform(Matrix.Rotation(math.radians(-90), 4, "Z"))
    recenter([b])
    b.to_object("Body")
    return finish("barn", "Barn", "building")


@model(KIT)
def build_overlook_sign():
    b = MeshBuilder()
    for x in (-0.6, 0.6):
        b.box((x, 0.03, 0.7), (0.1, 0.1, 1.4), color=PAL["wood_dark"], cell="wood")
    b.box_minmax((-0.75, -0.05, 1.0), (0.75, 0.03, 2.0), color="#6B4B32", cell="wood", bevel=0.02)
    text_centered(b, "SCENIC", 0.0, 1.58, -0.05, 0.24, PAL["cream"], depth=0.02, stroke=0.04)
    text_centered(b, "VIEW", 0.0, 1.2, -0.05, 0.24, PAL["cream"], depth=0.02, stroke=0.04)
    recenter([b])
    b.to_object("Body")
    return finish("overlook_sign", "Scenic View Sign", "sign", footprint=(1.4, 0.15))


@model(KIT)
def build_roadside_giant():
    """An original fiberglass mechanic: cap, big grin, coveralls, holding a
    giant wrench across his waist in both hands."""
    b = MeshBuilder()
    blue = "#3D6FB0"
    skin = PAL["skin_tan"]
    # plinth
    b.box_minmax((-1.0, -0.9, 0.0), (1.0, 0.9, 0.8), color=PAL["concrete"], cell="grime", bevel=0.05)
    # boots and legs
    for x in (-0.45, 0.45):
        b.box((x, -0.15, 1.0), (0.55, 0.95, 0.4), color=PAL["leather_dark"], bevel=0.08)
        b.frustum((x, 0.0, 1.15), (x, 0.0, 3.9), 0.3, 0.36, 10, color=blue, cell="fabric")
    # torso
    b.frustum((0, 0, 3.8), (0, 0, 6.3), 0.78, 0.92, 12, ry=0.62, color=blue, cell="fabric")
    b.box((0, -0.6, 5.5), (0.5, 0.08, 0.35), color=PAL["white"])  # name patch
    b.frustum((0, 0, 6.2), (0, 0, 6.45), 0.95, 0.5, 12, ry=0.6, color=blue)
    # head, cap and grin
    b.sphere((0, 0, 7.15), (0.58, 0.55, 0.66), 14, 10, color=skin)
    b.sphere((0, -0.55, 7.05), (0.12, 0.12, 0.12), 8, 6, color=K.shade(skin, 0.92))
    for x in (-0.2, 0.2):
        b.sphere((x, -0.5, 7.3), 0.07, 8, 6, color=PAL["black"])
        b.beam((x - 0.12, -0.53, 7.45), (x + 0.12, -0.53, 7.48), 0.04, color=PAL["hair_brown"])
    mouth = [(-0.28, -0.5, 6.85), (-0.14, -0.55, 6.74), (0.0, -0.56, 6.71), (0.14, -0.55, 6.74), (0.28, -0.5, 6.85)]
    for i in range(len(mouth) - 1):
        b.beam(mouth[i], mouth[i + 1], 0.05, color="#7A2A22", extend=0.02)
    b.frustum((0, 0, 7.55), (0, 0, 7.95), 0.6, 0.56, 14, color=PAL["brick_red"])
    b.box((0, -0.75, 7.58), (0.9, 0.5, 0.06), color=PAL["brick_red"])
    for x in (-0.6, 0.6):
        b.sphere((x, 0.0, 7.1), (0.08, 0.12, 0.16), 6, 5, color=skin)
    # arms reaching forward to the wrench
    for s in (-1, 1):
        sh = Vector((s * 0.95, 0.0, 6.05))
        el = Vector((s * 1.05, -0.25, 4.85))
        hand = Vector((s * 0.6, -0.85, 4.5))
        b.frustum(sh, el, 0.26, 0.22, 10, color=blue)
        b.frustum(el, hand, 0.22, 0.18, 10, color=skin)
        b.sphere(hand, 0.26, 10, 7, color=skin)
    # the wrench, held level across the waist
    w = MeshBuilder()
    w.box((0, 0, 0), (2.2, 0.12, 0.26), color=PAL["chrome"], bevel=0.04)
    jaw = [(-0.1, -0.35), (0.35, -0.35), (0.35, -0.12), (0.12, -0.12), (0.12, 0.12), (0.35, 0.12), (0.35, 0.35), (-0.1, 0.35)]
    w.prism(jaw, -0.08, 0.08, u=(1, 0, 0), w=(0, 0, 1), origin=(1.1, 0, 0), color=PAL["chrome"])
    w.cylinder((-1.2, 0, 0), 0.3, 0.14, "y", 14, smooth=False, color=PAL["chrome"])
    w.cylinder((-1.2, -0.01, 0), 0.16, 0.16, "y", 10, smooth=False, color=PAL["gunmetal"])
    b.merge(w, Matrix.Translation(Vector((0.0, -1.0, 4.5))))
    b.transform(Matrix.Diagonal((1.05, 1.05, 1.13, 1.0)))
    recenter([b])
    b.to_object("Body")
    return finish("roadside_giant", "Roadside Giant", "landmark", footprint=(2.0, 1.8))


@model(KIT)
def build_radio_tower():
    b = MeshBuilder()
    height = 40.0
    legs = []
    for k in range(3):
        a = math.pi / 2 + 2 * math.pi * k / 3
        legs.append((Vector((math.cos(a) * 0.95, math.sin(a) * 0.95, 0.0)), Vector((math.cos(a) * 0.45, math.sin(a) * 0.45, height))))
    bands = 8
    for li, (p0, p1) in enumerate(legs):
        for s in range(bands):
            c = PAL["neon_red"] if s % 2 == 0 else PAL["white"]
            c = K.shade("#C8382E", 1.0) if s % 2 == 0 else PAL["white"]
            b.beam(p0.lerp(p1, s / bands), p0.lerp(p1, (s + 1) / bands), 0.12, color=c)
    steps = 20
    for s in range(steps):
        t0 = s / steps
        t1 = (s + 1) / steps
        for a in range(3):
            c = (a + 1) % 3
            pa = legs[a][0].lerp(legs[a][1], t0)
            pc = legs[c][0].lerp(legs[c][1], t1)
            b.beam(pa, pc, 0.05, color=PAL["steel"])
            b.beam(legs[a][0].lerp(legs[a][1], t1), legs[c][0].lerp(legs[c][1], t1), 0.04, color=PAL["steel"])
    b.cylinder((0, 0, height + 0.6), 0.05, 1.2, "z", 6, color=PAL["steel"])
    b.sphere((0, 0, height + 1.25), 0.16, 8, 6, color=PAL["neon_red"], part=EMIT)
    for p0, p1 in legs:
        q = p0.lerp(p1, 0.5)
        b.sphere((q.x * 1.2, q.y * 1.2, q.z), 0.12, 8, 6, color=PAL["neon_red"], part=EMIT)
    for p0, p1 in legs:
        b.box((p0.x, p0.y, 0.25), (0.6, 0.6, 0.5), color=PAL["concrete"])
    recenter([b])
    b.to_object("Body")
    return finish("radio_tower", "Radio Tower", "landmark", footprint=(2.0, 2.0))


@model(KIT)
def build_street_light():
    b = MeshBuilder()
    px = -0.35
    b.frustum((px, 0, 0), (px, 0, 6.4), 0.1, 0.07, 8, color=PAL["steel"])
    b.box((px, 0, 0.3), (0.3, 0.3, 0.6), color=PAL["concrete"])
    arm = [Vector((px, 0, 6.2)), Vector((px + 0.05, 0, 6.6)), Vector((px + 0.3, 0, 6.85)), Vector((0.5, 0, 6.9))]
    for i in range(len(arm) - 1):
        b.beam(arm[i], arm[i + 1], 0.08, color=PAL["steel"], extend=0.03)
    b.box((0.45, 0, 6.85), (0.5, 0.26, 0.16), color=PAL["gunmetal"], bevel=0.03)
    b.box((0.45, 0, 6.76), (0.38, 0.18, 0.04), color=PAL["head_lamp"], part=EMIT)
    recenter([b])
    b.to_object("Body")
    return finish("street_light", "Street Light", "pole", footprint=(0.3, 0.3))


@model(KIT)
def build_lifeguard_tower():
    """A beach lifeguard tower (page 9's Santa Monica beach: the sand read as a flat sheet from the pier with nothing on
    it to give its scale, 14 Dec 2026). A pale cabin on timber stilts, windows all round under a flat roof, a railed
    deck at the front (-Y, the sea) and a ramp down the back to the sand. Parts no thinner than 0.1 m (no specks)."""
    b = MeshBuilder()
    fl, top = 1.9, 4.1                       # the cabin's floor and its roof's underside
    # Stilts on pads, with cross braces under the floor.
    for x in (-1.15, 1.15):
        for y in (-1.15, 1.15):
            b.box((x, y, fl / 2), (0.2, 0.2, fl), color=PAL["wood_grey"], cell="wood")
            b.box((x, y, 0.05), (0.4, 0.4, 0.1), color=PAL["concrete"])
    for y in (-1.15, 1.15):
        b.beam((-1.15, y, 0.25), (1.15, y, fl - 0.15), 0.12, color=PAL["wood_grey"], cell="wood")
    for x in (-1.15, 1.15):
        b.beam((x, -1.15, 0.25), (x, 1.15, fl - 0.15), 0.12, color=PAL["wood_grey"], cell="wood")
    # Floor slab and the deck out front.
    b.box((0, -0.45, fl - 0.08), (2.9, 3.8, 0.16), color=PAL["wood"], cell="wood")
    # The cabin: walls to sill height, a band of windows, a fascia, the roof slab overhanging.
    b.box((0, 0.2, fl + 0.5), (2.6, 2.6, 1.0), color=PAL["sky"], bevel=0.03)
    b.box((0, 0.2, fl + 1.5), (2.5, 2.5, 1.0), color=PAL["glass"], part=GLASS)
    for x in (-1.25, 1.25):
        for y in (-1.05, 1.45):
            b.box((x, y, fl + 1.5), (0.12, 0.12, 1.0), color=PAL["white"])
    b.box((0, 0.2, top - 0.1), (2.6, 2.6, 0.2), color=PAL["white"])
    b.box((0, 0.2, top + 0.08), (3.2, 3.2, 0.16), color=PAL["sky"], bevel=0.04)
    # The deck's railing: posts and a top rail on three sides.
    yd = -2.3
    for x in (-1.4, 0.0, 1.4):
        b.box((x, yd, fl + 0.5), (0.1, 0.1, 1.0), color=PAL["white"])
    for y in (-1.6, yd):
        for x in (-1.4, 1.4):
            b.box((x, y, fl + 0.5), (0.1, 0.1, 1.0), color=PAL["white"])
    b.box((0, yd, fl + 0.98), (2.9, 0.1, 0.1), color=PAL["white"])
    for x in (-1.4, 1.4):
        b.box((x, (yd - 1.1) / 2, fl + 0.98), (0.1, 1.2, 0.1), color=PAL["white"])
    # The ramp down the back, on its own two posts, with a hand rail.
    y0, y1 = 1.45, 6.2
    b.beam((0, y0, fl - 0.05), (0, y1, 0.05), 1.0, depth=0.1, color=PAL["wood"], cell="wood")
    for x in (-0.5, 0.5):
        b.beam((x, y0, fl + 0.9), (x, y1, 0.95), 0.08, color=PAL["white"])
        b.box((x, (y0 + y1) / 2, 0.45), (0.14, 0.14, 0.9), color=PAL["wood_grey"], cell="wood")
    # The door at the ramp's head, and the tower's number beside it and on the front under the windows.
    b.box((0, 1.53, fl + 0.98), (0.85, 0.06, 1.95), color=PAL["steel_blue"])
    text_centered(b, "26", -0.8, fl + 0.15, 1.52, 0.5, PAL["navy"], facing=1)
    text_centered(b, "26", 0, fl + 0.15, -1.12, 0.55, PAL["navy"])
    b.to_object("Body")
    return finish("lifeguard_tower", "Lifeguard Tower", "landmark", solid=False, footprint=(3.2, 8.5))


# ---------------------------------------------------------------------------
# Chicago's blocks (page 1): the city from the Skyway out to its skyline. Frame 1 has streets of brick to the horizon
# under the towers, where the panel showed green fields (review of 14 Dec 2026; owner: "Improve the landscape art for
# all the levels ... Don't miss the details of each asset"). Each model is a whole block side or a works, laid on the
# city's grid by Core (TownPlan.LayCity), seen from 70 m to 1.5 km: brick and windows, cornices, back porches and
# rooftop tanks, under 1000 triangles whole (SceneryView keeps a cheap model whole to 50 of its heights), and a far
# version ("Body.LOD2") of its walls and windows beyond. A row's lot runs from its street (-Y) to its alley (+Y).

CHI = {
    "red": "#8E3B2A", "red2": "#9A4733", "brown": "#6B4233", "common": "#B5845C", "buff": "#C9B089", "grey": "#B5AE9F",
    "trim": "#D9D1BF", "sash": "#E3DCCB", "tar": "#3E3C3A", "porch": "#8F877B", "porch2": "#6F7B78", "door": "#4A3428",
    "shingle": "#4B4541", "shingle2": "#5A4036", "zinc": "#9A9C98", "rust": "#7E4A33", "concrete": "#A8A397",
    "iron": "#2E2F30", "tank": "#6E5A48", "white": "#D8D4C8", "pale": "#B9BBB5",
}
LOT = 18.5          # half a lot's depth, street line to alley
BRICK, STONE = K.PART_BRICK, K.PART_WEATHERED


def _laid(wall):
    """A wall's part: a greystone's limestone weathered (STONE), any other wall brick laid course by course (BRICK; the
    model shader draws both by world position, ComicLight's OLD_PartDetail). One cell of grime stretched over a whole
    block side read as red card from page 1's road (preview, 16 Dec 2026)."""
    return STONE if wall == CHI["grey"] else BRICK


def _pane(b, corner, u, v, n, color=CHI["sash"], cell="window", part=GLASS):
    """One quad 3 cm proud of a wall: a window (the atlas's sash in it), a door, a shop front. corner + u + v spans it,
    n is the wall's outward normal."""
    c = Vector(corner) + Vector(n) * 0.03
    u, v = Vector(u), Vector(v)
    b.quad(c, c + u, c + u + v, c + v, expect=n, color=color, cell=cell, part=part)


def _windows_y(b, x0, x1, n_bays, zs, h, y, facing, w=0.95):
    """A row of windows on a wall at plane y facing -Y (-1) or +Y (+1): n_bays across x0..x1, one per floor at each z."""
    for z in zs:
        for k in range(n_bays):
            cx = x0 + (x1 - x0) * (k + 0.5) / n_bays
            _pane(b, (cx - w / 2, y, z), (w, 0, 0), (0, 0, h), (0, facing, 0))


def _windows_x(b, y0, y1, n_bays, zs, h, x, facing, w=0.9):
    for z in zs:
        for k in range(n_bays):
            cy = y0 + (y1 - y0) * (k + 0.5) / n_bays
            _pane(b, (x, cy - w / 2, z), (0, w, 0), (0, 0, h), (facing, 0, 0))


def _flat(b, f, x0, w, floors, wall, bay, ends, far):
    """A Chicago two- or three-flat on its lot: brick over a half-sunk garden flat, the first floor up a stoop, a
    greystone's full-height bay or a flat front with three windows a floor, a pressed-metal cornice over the parapet,
    and out the back the wooden porches stacked floor on floor with their stair, a door to each. `ends` the side walls
    the gangway doesn't hide (-1 its left, 1 its right). Far: the walls and windows alone."""
    y0, d, fh, base = -LOT + 4.0, 17.0, 3.2, 1.0
    x1 = x0 + w
    h = base + floors * fh + 0.3
    par = h + (0.9 if not far else 0.6)
    b.box_minmax((x0, y0, 0), (x1, y0 + d, h), color=wall, cell="grime", part=_laid(wall),
                 faces_attrs={"bottom": False, "top": {"color": CHI["tar"], "part": P}})
    zs = [base + k * fh + 0.75 for k in range(floors)]
    if bay:
        bx0, bx1 = x0 + 0.5, x0 + 0.5 + 3.4
        b.box_minmax((bx0, y0 - 0.9, 0), (bx1, y0, par - 0.1), color=wall, cell="grime", part=_laid(wall),
                     faces_attrs={"bottom": False, "back": False})
        _windows_y(b, bx0, bx1, 2, zs, 1.7, y0 - 0.9, -1)
        _windows_y(b, bx1 + 0.4, x1, 1, zs, 1.7, y0, -1)
        door_x = bx1 + 0.4 + (x1 - bx1 - 0.4) / 2
    else:
        _windows_y(b, x0, x1, 3, zs[1:], 1.7, y0, -1)
        _windows_y(b, x0, x0 + w * 2 / 3, 2, zs[:1], 1.7, y0, -1)
        door_x = x0 + w * 5 / 6
    # the front parapet over the roof and its cornice on brackets' depth
    b.box_minmax((x0, y0, h), (x1, y0 + 0.35, par), color=wall, cell="grime", part=_laid(wall), faces_attrs={"bottom": False})
    _windows_y(b, x0 + 0.5, x1 - 0.5, 2, [0.25], 0.6, y0, -1, w=1.2)                  # the garden flat's windows
    _windows_y(b, x0, x1, 2, zs, 1.6, y0 + d, 1)                                      # the back
    for side in ends:
        xx = x1 if side > 0 else x0
        _windows_x(b, y0 + 1.5, y0 + d - 1.5, 4, zs, 1.5, xx, side)
    if far:
        return
    b.box_minmax((x0 - 0.15, y0 - (1.35 if bay else 0.45), par - 0.45), (x1 + 0.15, y0 + 0.1, par),
                 color=f["cornice"], cell="grime", faces_attrs={"back": False})
    b.box_minmax((x0, y0 - 0.06, base + fh - 0.12), (x1, y0, base + fh + 0.1), color=CHI["trim"], part=STONE,
                 faces_attrs={"back": False, "bottom": False})                         # a limestone belt course
    # the stoop to the first floor and the door at its head
    b.box_minmax((door_x - 0.85, y0 - 2.4, 0), (door_x + 0.85, y0, base), color=CHI["grey"], cell="grime", part=STONE,
                 faces_attrs={"back": False, "bottom": False})
    _pane(b, (door_x - 0.55, y0, base), (1.1, 0, 0), (0, 0, 2.4), (0, -1, 0), color=CHI["door"], cell="wood", part=P)
    # the back porches: a deck to each floor on two posts, a rail round it, the stair zig-zagging up beside them
    py0, py1, px0, px1 = y0 + d, y0 + d + 2.8, x0 + 0.4, x0 + w * 0.62
    for x in (px0 + 0.1, px1 - 0.1):
        b.box_minmax((x - 0.1, py1 - 0.2, 0), (x + 0.1, py1, h - 0.4), color=f["porch"], cell="wood")
    for k in range(floors):
        z = base + k * fh
        b.box_minmax((px0, py0, z - 0.2), (px1, py1, z), color=f["porch"], cell="wood")
        _pane(b, (px0, py1, z), (px1 - px0, 0, 0), (0, 0, 1.0), (0, 1, 0), color=f["porch"], cell="wood", part=P)   # its rail
        _pane(b, (px0 + 0.4, py0, z), (0.95, 0, 0), (0, 0, 2.2), (0, 1, 0), color=CHI["door"], cell="wood", part=P)
        b.beam((px1 + 0.5, py0 + 0.6, z - fh + 0.1 if k else 0.05), (px1 + 0.5, py1 - 0.3, z), 0.9, depth=0.18,
               color=f["porch"], cell="wood")
    b.box_minmax((x1 - 1.6, y0 + d * 0.55, h), (x1 - 0.9, y0 + d * 0.55 + 0.7, h + 1.3), color=wall, cell="grime",
                 part=_laid(wall), faces_attrs={"bottom": False})                       # the chimney


FLATS = {
    "city_flats": dict(walls=[CHI["red"], CHI["grey"], CHI["brown"], CHI["red2"], CHI["common"]], floors=[2, 3, 2, 3, 2],
                       bays=[False, True, False, True, False], cornice=CHI["zinc"], porch=CHI["porch"]),
    "city_flats_buff": dict(walls=[CHI["buff"], CHI["common"], CHI["grey"], CHI["red"], CHI["buff"]], floors=[3, 2, 3, 3, 2],
                            bays=[True, False, True, False, False], cornice=CHI["iron"], porch=CHI["porch2"]),
}


def _flats_row(name, far):
    f = FLATS[name]
    b = MeshBuilder()
    widths = [8.0, 8.6, 7.6, 9.2, 7.8]
    gap = (44.0 - sum(widths)) / (len(widths) - 1)
    x = -22.0
    for i, w in enumerate(widths):
        ends = ([-1] if i == 0 else []) + ([1] if i == len(widths) - 1 else [])
        _flat(b, f, x, w, f["floors"][i], f["walls"][i], f["bays"][i], ends, far)
        x += w + gap
    return b


def _build_flats(name, display):
    _flats_row(name, False).to_object("Body")
    _flats_row(name, True).to_object("Body.LOD2")
    return finish(name, display, "building", footprint=(44.0, 2 * LOT), extra={"city": True})


@model(KIT)
def build_city_flats():
    """A block side of two- and three-flats in red brick and greystone (Chicago's South Side)."""
    return _build_flats("city_flats", "Chicago Flats")


@model(KIT)
def build_city_flats_buff():
    """A block side of three- and two-flats in buff and common brick."""
    return _build_flats("city_flats_buff", "Chicago Flats (Buff)")


def _bungalow(b, x0, w, wall, roof, garage, far):
    """A Chicago bungalow: a storey and a half of brick on a raised basement, a low hipped roof, the octagonal bay to
    the street, the entry up a stoop at its front corner; its garage on the alley behind (`_garage`). Far: its walls, roof and
    windows."""
    y0, d, eave, o = -LOT + 6.0, 15.5, 4.3, 0.45
    x1, cx = x0 + w, x0 + w / 2
    ridge = eave + 2.0
    b.box_minmax((x0, y0, 0), (x1, y0 + d, eave), color=wall, cell="grime", part=_laid(wall),
                 faces_attrs={"bottom": False, "top": False})
    e0, e1, f0, f1 = x0 - o, x1 + o, y0 - o, y0 + d + o
    r0, r1 = (cx, f0 + (w / 2 + o) * 0.9, ridge), (cx, f1 - (w / 2 + o) * 0.9, ridge)
    b.tri((e0, f0, eave), (e1, f0, eave), r0, expect=(0, -1, 1), color=roof, cell="grime")         # the hips
    b.tri((e1, f1, eave), (e0, f1, eave), r1, expect=(0, 1, 1), color=roof, cell="grime")
    b.quad((e0, f0, eave), r0, r1, (e0, f1, eave), expect=(-1, 0, 1), color=roof, cell="grime")     # the long slopes
    b.quad((e1, f0, eave), (e1, f1, eave), r1, r0, expect=(1, 0, 1), color=roof, cell="grime")
    # The bay: three faces out to the street, windows in each, its own low roof.
    bw, bf, bd = 3.8, 2.6, 1.1
    pts = [(cx - bw / 2, y0), (cx - bf / 2, y0 - bd), (cx + bf / 2, y0 - bd), (cx + bw / 2, y0)]
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        n = Vector((by - ay, -(bx - ax), 0)).normalized()
        b.quad((ax, ay, 0), (bx, by, 0), (bx, by, eave - 0.4), (ax, ay, eave - 0.4), expect=n, color=wall, cell="grime",
               part=_laid(wall))
        L = (Vector((bx, by, 0)) - Vector((ax, ay, 0)))
        _pane(b, Vector((ax, ay, 1.6)) + L * 0.12, L * 0.76, (0, 0, 1.7), n)
    apex = (cx, y0 - 0.1, eave + 0.25)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        b.tri((ax, ay, eave - 0.4), (bx, by, eave - 0.4), apex, expect=(0, -1, 1), color=roof, cell="grime")
    _windows_x(b, y0 + 2.0, y0 + d - 1.5, 3, [1.6], 1.5, x0, -1)
    _windows_x(b, y0 + 2.0, y0 + d - 1.5, 3, [1.6], 1.5, x1, 1)
    _windows_y(b, x0, x1, 2, [1.6], 1.5, y0 + d, 1)
    if far:
        return
    _windows_y(b, x0 + 0.6, x1 - 0.6, 2, [0.25], 0.55, y0, -1, w=1.1)                 # the basement's
    sx = x1 - 1.0
    b.box_minmax((sx - 0.8, y0 - 2.2, 0), (sx + 0.8, y0, 1.1), color=CHI["grey"], cell="grime", part=STONE,
                 faces_attrs={"back": False, "bottom": False})
    _pane(b, (sx - 0.5, y0, 1.1), (1.0, 0, 0), (0, 0, 2.2), (0, -1, 0), color=CHI["door"], cell="wood", part=P)
    b.box_minmax((x0 + 0.6, y0 + d * 0.6, eave), (x0 + 1.3, y0 + d * 0.6 + 0.7, ridge + 0.6), color=wall, cell="grime",
                 part=_laid(wall), faces_attrs={"bottom": False})
    _garage(b, x0, x1, garage, wall, roof)


# Chicago's alley garages, each lot its own: the one frame garage behind every bungalow stood as a row of identical
# sheds where page 1's road runs down an alley (preview, chase at 800 m, 16 Dec 2026; owner, 14 Dec 2026: "Don't miss
# the details of each asset"). (kind, width, side of the lot, siding, door): "gable" a frame garage, its gable to the
# alley; "side" its ridge along the alley; "brick" the house's brick under a flat tar roof and a stone coping; "pad" no
# garage, a concrete parking pad. 6 m wide for two cars, 3.8 m for one. A door the colour of its walls hid it: a white
# garage under a white door stood as a blank shed (same preview).
GARAGES = {
    "city_bungalows": [("gable", 6.0, -1, "white", "porch2"), ("side", 3.8, 1, "porch2", "door"),
                       ("brick", 6.0, -1, None, "pale"), ("pad", 5.5, 1, None, None)],
    "city_bungalows_b": [("brick", 3.8, 1, None, "door"), ("gable", 6.0, -1, "porch", "sash"),
                         ("pad", 5.5, -1, None, None), ("side", 6.0, 1, "pale", "porch2")],
}


def _garage(b, x0, x1, spec, wall, roof):
    """A bungalow's garage on the alley (GARAGES), its door to the alley, a window in each side wall and the service
    door to the yard. A frame garage's walls are the siding cell three times up, boards 17 cm: once up a wall it drew
    five boards half a metre high, and from page 1's road the garages stood as dark log boxes (preview, chase at
    1,200 m, 15 Dec 2026). Against the low sun a blank wall stood dark (same review)."""
    kind, gw, side, siding, door = spec
    gy0, gy1, gh = LOT - 7.0, LOT - 0.6, 2.7
    gx0 = x0 + 0.5 if side < 0 else x1 - 0.5 - gw
    gx1 = gx0 + gw
    if kind == "pad":
        b.quad((gx0, gy0, 0.05), (gx1, gy0, 0.05), (gx1, LOT, 0.05), (gx0, LOT, 0.05), expect=(0, 0, 1),
               color=CHI["concrete"], cell="grime")
        return
    if kind == "brick":
        b.box_minmax((gx0, gy0, 0), (gx1, gy1, gh), color=wall, cell="grime", part=_laid(wall),
                     faces_attrs={"bottom": False, "top": False})
        b.box_minmax((gx0 - 0.06, gy0 - 0.06, gh), (gx1 + 0.06, gy1 + 0.06, gh + 0.14), color=CHI["grey"], cell="grime",
                     part=STONE, faces_attrs={"bottom": False, "top": {"color": CHI["tar"], "part": P}})
    else:
        for o, u, n in (((gx0, gy0, 0), (gw, 0, 0), (0, -1, 0)), ((gx1, gy1, 0), (-gw, 0, 0), (0, 1, 0)),
                        ((gx1, gy0, 0), (0, gy1 - gy0, 0), (1, 0, 0)), ((gx0, gy1, 0), (0, gy0 - gy1, 0), (-1, 0, 0))):
            b.grid(o, u, (0, 0, gh), 1, 3, expect=n, color=CHI[siding], cell="siding")
        if kind == "gable":
            gc, gr = (gx0 + gx1) / 2, gh + 0.2 * gw
            b.quad((gx0 - 0.2, gy0, gh), (gc, gy0, gr), (gc, gy1, gr), (gx0 - 0.2, gy1, gh), expect=(-1, 0, 1), color=roof,
                   cell="grime")
            b.quad((gc, gy0, gr), (gx1 + 0.2, gy0, gh), (gx1 + 0.2, gy1, gh), (gc, gy1, gr), expect=(1, 0, 1), color=roof,
                   cell="grime")
            for y, n in ((gy0, -1), (gy1, 1)):
                b.tri((gx0, y, gh), (gx1, y, gh), (gc, y, gr), expect=(0, n, 0), color=CHI[siding], cell="siding")
        else:
            gm, gr = (gy0 + gy1) / 2, gh + 1.0
            b.quad((gx0 - 0.2, gy0 - 0.2, gh), (gx1 + 0.2, gy0 - 0.2, gh), (gx1 + 0.2, gm, gr), (gx0 - 0.2, gm, gr),
                   expect=(0, -1, 1), color=roof, cell="grime")
            b.quad((gx1 + 0.2, gy1 + 0.2, gh), (gx0 - 0.2, gy1 + 0.2, gh), (gx0 - 0.2, gm, gr), (gx1 + 0.2, gm, gr),
                   expect=(0, 1, 1), color=roof, cell="grime")
            for x, n in ((gx0, -1), (gx1, 1)):
                b.tri((x, gy0, gh), (x, gy1, gh), (x, gm, gr), expect=(n, 0, 0), color=CHI[siding], cell="siding")
    _windows_x(b, gy0, gy1, 1, [1.2], 0.8, gx0, -1)
    _windows_x(b, gy0, gy1, 1, [1.2], 0.8, gx1, 1)
    _pane(b, (gx1 - 1.6, gy0, 0.02), (0.9, 0, 0), (0, 0, 2.0), (0, -1, 0), color=CHI["door"], cell="wood", part=P)
    _pane(b, (gx0 + 0.6, gy1, 0.02), (gw - 1.2, 0, 0), (0, 0, 2.2), (0, 1, 0), color=CHI[door], cell="siding", part=P)


# A row's houses, each its brick and roof; the second row in another order, so two rows side by side differ.
ROWS = {
    "city_bungalows": ([CHI["common"], CHI["red"], CHI["brown"], CHI["red2"]],
                       [CHI["shingle"], CHI["shingle2"], CHI["shingle"], CHI["tar"]]),
    "city_bungalows_b": ([CHI["red2"], CHI["brown"], CHI["common"], CHI["red"]],
                         [CHI["shingle2"], CHI["tar"], CHI["shingle"], CHI["shingle"]]),
}


def _bungalow_row(name, far):
    b = MeshBuilder()
    walls, roofs = ROWS[name]
    w, gap = 9.4, 1.8
    for i in range(4):
        _bungalow(b, -22.0 + i * (w + gap), w, walls[i], roofs[i], GARAGES[name][i], far)
    return b


@model(KIT)
def build_city_bungalows():
    """A block side of Chicago bungalows, the city's commonest house, each with its garage on the alley."""
    _bungalow_row("city_bungalows", False).to_object("Body")
    _bungalow_row("city_bungalows", True).to_object("Body.LOD2")
    return finish("city_bungalows", "Chicago Bungalows", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


@model(KIT)
def build_city_bungalows_b():
    """The same street of bungalows, its houses and garages in another order (Chicago)."""
    _bungalow_row("city_bungalows_b", False).to_object("Body")
    _bungalow_row("city_bungalows_b", True).to_object("Body.LOD2")
    return finish("city_bungalows_b", "Chicago Bungalows B", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


def _tall_block(far):
    """A six-storey brick block on an arterial's corner: shop fronts under a sign band, five floors of windows, a
    cornice, and on the roof the wooden water tank on its steel legs and the lift's penthouse; a fire escape down the
    side street's wall."""
    b = MeshBuilder()
    W, D, g, fh = 30.0, 24.0, 4.5, 3.3
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    h = g + 5 * fh
    b.box_minmax((x0, y0, 0), (x1, y1, h + 1.0), color=CHI["red"], cell="grime", part=BRICK,
                 faces_attrs={"bottom": False, "top": {"color": CHI["tar"], "part": P}})
    zs = [g + k * fh + 0.7 for k in range(5)]
    _windows_y(b, x0, x1, 9, zs, 1.9, y0, -1, w=1.3)
    _windows_y(b, x0, x1, 5, zs, 1.9, y1, 1, w=1.3)
    _windows_x(b, y0, y1, 7, zs, 1.9, x0, -1, w=1.3)
    _windows_x(b, y0, y1, 7, zs, 1.9, x1, 1, w=1.3)
    for k in range(4):                                                                   # the shop fronts
        sx = x0 + 1.0 + k * 7.1
        _pane(b, (sx, y0, 0.3), (6.0, 0, 0), (0, 0, 3.0), (0, -1, 0), color=CHI["sash"])
    for k in range(3):
        sy = y0 + 1.0 + k * 7.6
        _pane(b, (x1, sy, 0.3), (0, 6.4, 0), (0, 0, 3.0), (1, 0, 0), color=CHI["sash"])
    # the roof: the water tank on its legs, its conical cap
    tx, ty, tz = x0 + 7.0, y1 - 7.0, h + 1.0
    for dx in (-1.5, 1.5):
        for dy in (-1.5, 1.5):
            b.box((tx + dx, ty + dy, tz + 1.6), (0.25, 0.25, 3.2), color=CHI["iron"])
    b.frustum((tx, ty, tz + 3.2), (tx, ty, tz + 7.0), 2.3, 2.3, 10 if far else 14, caps=False, smooth=True, color=CHI["tank"], cell="wood")
    b.frustum((tx, ty, tz + 7.0), (tx, ty, tz + 8.3), 2.45, 0.15, 10 if far else 14, caps=True, smooth=True, color=CHI["tar"])
    b.box_minmax((x1 - 8.0, y0 + 6.0, h + 1.0), (x1 - 3.5, y0 + 10.5, h + 4.2), color=CHI["red"], cell="grime",
                 part=BRICK, faces_attrs={"bottom": False, "top": {"color": CHI["tar"], "part": P}})
    if far:
        return b
    b.box_minmax((x0 - 0.3, y0 - 0.3, h), (x1 + 0.3, y0 + 0.4, h + 1.0), color=CHI["zinc"], cell="grime",
                 faces_attrs={"back": False})                                             # the cornice, front and side
    b.box_minmax((x1 - 0.4, y0, h), (x1 + 0.3, y1 + 0.3, h + 1.0), color=CHI["zinc"], cell="grime",
                 faces_attrs={"right": False})
    b.box_minmax((x0, y0 - 0.15, 3.4), (x1, y0, 4.3), color=CHI["trim"], faces_attrs={"back": False})   # the sign band
    b.box_minmax((x1, y0, 3.4), (x1 + 0.15, y1, 4.3), color=CHI["trim"], faces_attrs={"right": False})
    # The fire escape on the side street's wall: a landing to each floor, a rail, the stair slanting between.
    ey0, ey1 = y0 + 9.0, y0 + 13.0
    for k in range(5):
        z = g + k * fh
        b.box_minmax((x1, ey0, z - 0.1), (x1 + 1.2, ey1, z), color=CHI["iron"])
        b.box_minmax((x1 + 1.12, ey0, z), (x1 + 1.2, ey1, z + 1.0), color=CHI["iron"], faces_attrs={"top": False, "bottom": False})
        if k:
            b.beam((x1 + 0.6, ey0 + 0.3, z - fh), (x1 + 0.6, ey1 - 0.4, z), 0.7, depth=0.12, color=CHI["iron"])
    return b


@model(KIT)
def build_city_block_tall():
    """A six-storey brick block, shops below and a water tank on the roof, at an arterial's corners."""
    _tall_block(False).to_object("Body")
    _tall_block(True).to_object("Body.LOD2")
    return finish("city_block_tall", "Chicago Corner Block", "building", footprint=(30.0, 24.0), extra={"city": True})


def _works_hall(far):
    """A steel works' shed by the Calumet: a long hall in rusted corrugated sheet over a concrete plinth, glazing along
    its eaves, a sawtooth roof of north lights, two loading doors, and at one end its brick stack."""
    b = MeshBuilder()
    W, D, H = 64.0, 30.0, 13.0
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    b.box_minmax((x0, y0, 0), (x1, y1, 2.4), color=CHI["concrete"], cell="grime", faces_attrs={"bottom": False, "top": False})
    b.box_minmax((x0, y0, 2.4), (x1, y1, H), color=CHI["rust"], cell="flat" if far else "corrugated", tile=None if far else 4.5,
                 faces_attrs={"bottom": False, "top": False})
    for y, n in ((y0, -1), (y1, 1)):                                                     # the glazing under the eaves
        if far:
            _pane(b, (x0 + 1.0, y, H - 3.4), (W - 2.0, 0, 0), (0, 0, 2.2), (0, n, 0), color=CHI["pale"], cell="flat")
        else:
            b.grid((x0 + 1.0, y + 0.03 * n, H - 3.4), (W - 2.0, 0, 0), (0, 0, 2.2), 20, 1, expect=(0, n, 0),
                   color=CHI["sash"], cell="window", part=GLASS)
    for k in range(2):                                                                   # the loading doors
        _pane(b, (x0 + 10.0 + k * 30.0, y0, 0.02), (7.0, 0, 0), (0, 0, 6.5), (0, -1, 0), color=CHI["zinc"], cell="corrugated", part=P)
    # The sawtooth: five teeth across the depth, each a glazed upright facing +Y and a slope falling back to the next.
    teeth, rise = 5, 3.0
    step = D / teeth
    for k in range(teeth):
        ya, yb = y0 + k * step, y0 + (k + 1) * step
        b.quad((x0, ya, H), (x1, ya, H), (x1, yb, H + rise), (x0, yb, H + rise), expect=(0, -1, 1), color=CHI["zinc"], cell="grime")
        _pane(b, (x1, yb, H), (-W, 0, 0), (0, 0, rise), (0, 1, 0), color=CHI["pale"], cell="flat" if far else "window",
              part=GLASS)
        for x, n in ((x0, -1), (x1, 1)):
            b.tri((x, ya, H), (x, yb, H), (x, yb, H + rise), expect=(n, 0, 0), color=CHI["rust"], cell="grime")
    sx, sy = x1 - 5.0, y1 + 4.0
    b.frustum((sx, sy, 0), (sx, sy, 44.0), 2.1, 1.4, 8 if far else 12, caps=True, smooth=True, color=CHI["red"], cell="grime")
    if not far:
        for z in (30.0, 42.5):
            b.frustum((sx, sy, z), (sx, sy, z + 0.6), 1.75, 1.7, 12, caps=False, smooth=True, color=CHI["iron"])
        for k in range(3):                                                               # ventilators on the ridges
            b.box((x0 + 14.0 + k * 18.0, y0 + 2.5 * step, H + rise + 0.6), (1.4, 1.4, 1.2), color=CHI["zinc"])
    return b


@model(KIT)
def build_city_hall():
    """A steel works' shed on the Calumet: rusted sheet, north-light roof, a brick stack."""
    _works_hall(False).to_object("Body")
    _works_hall(True).to_object("Body.LOD2")
    return finish("city_hall", "Calumet Works Shed", "building", footprint=(64.0, 38.0), extra={"city": True})


def _tank_farm(far):
    """A tank farm on the river: three storage tanks, white, pale and rust-streaked, with their low conical roofs, a
    stair round each, a pipe between them on its rack, inside a low concrete bund."""
    b = MeshBuilder()
    tanks = [(-12.0, -2.0, 10.5, 13.0, CHI["white"]), (11.0, -6.0, 8.0, 11.0, CHI["pale"]), (10.0, 12.5, 6.0, 9.0, CHI["rust"])]
    for x, y, r, h, col in tanks:
        n = 12 if far else (24 if r > 7 else 18)
        b.frustum((x, y, 0), (x, y, h), r, r, n, caps=False, smooth=True, color=col, cell="grime")
        b.frustum((x, y, h), (x, y, h + r * 0.12), r + 0.15, 0.4, n, caps=True, smooth=True, color=CHI["zinc"])
        if not far:
            for k in range(3):                                                           # the stair round its side
                a0, a1 = 0.6 + k * 0.7, 0.6 + (k + 1) * 0.7
                p0 = (x + math.cos(a0) * (r + 0.6), y + math.sin(a0) * (r + 0.6), max(0.1, h * k / 3))
                p1 = (x + math.cos(a1) * (r + 0.6), y + math.sin(a1) * (r + 0.6), h * (k + 1) / 3)
                b.beam(p0, p1, 0.9, depth=0.15, color=CHI["iron"])
    if not far:
        b.beam((-1.5, -2.0, 4.5), (3.0, -5.0, 4.5), 0.6, depth=0.6, color=CHI["iron"])
        b.beam((10.5, 1.8, 4.0), (10.2, 6.6, 4.0), 0.5, depth=0.5, color=CHI["iron"])
        for (ax, ay), (bx, by) in zip([(-24, -16), (21, -16), (21, 21), (-24, 21)], [(21, -16), (21, 21), (-24, 21), (-24, -16)]):
            b.beam((ax, ay, 0.6), (bx, by, 0.6), 0.4, depth=1.2, color=CHI["concrete"], cell="grime")
    return b


@model(KIT)
def build_city_tanks():
    """Three storage tanks in their bund, by the river (the Calumet's tank farms)."""
    _tank_farm(False).to_object("Body")
    _tank_farm(True).to_object("Body.LOD2")
    return finish("city_tanks", "Calumet Tank Farm", "landmark", footprint=(46.0, 38.0), extra={"city": True})


# ---------------------------------------------------------------------------
# Los Angeles' blocks (page 9): the basin is city to the hills, where the town along the road had stood in golden grass,
# 160 m deep, from the high camera (15 Dec 2026; owner, 14 Dec: "Improve the landscape art for all the levels ... Don't
# miss the details of each asset"). The same grid and lot as Chicago's (TownPlan.LayCity), each model a block side:
# Spanish bungalows in stucco under tile, shingle or a flat roof, in two orders; fifties ranch houses under shingle
# gables; two-storey apartments over their carports; on the boulevards a strip of one-storey shops behind parapets; a
# pool in some back yards. Seen from 70 m to 1.5 km; under 1000 triangles whole, and a far version of each that keeps
# the garages, drives and pools (without them the rows stood in bare yards from the high camera, 15 Dec 2026).

LA = {
    "white": "#E6E0D2", "cream": "#E4D3B0", "peach": "#E2B48E", "pink": "#DBA79C", "sand": "#CDB893", "mint": "#B4CBB4",
    "sky": "#B3C6CC", "lemon": "#E2CD8C", "tile": "#A9563A", "tile2": "#97472F", "gravel": "#8E8A82", "trim": "#5E4330",
    "door": "#4A3428", "shade": "#6B645C", "concrete": "#BEB7A7", "iron": "#2E2F30", "teal": "#2F5E58", "maroon": "#7E3328",
    "navy": "#34445E", "sign": "#D9CFB6", "ac": "#A9ABA6", "glass": "#7C878A", "bin": "#557F72",
    "comp": "#8C8985", "comp2": "#8A6E5B", "comp3": "#7A827C", "flat": "#B9B4AA", "brick": "#8A5646", "pool": "#58BCC2",
    "deck": "#D2CCBE",
}


def _hip_roof(b, x0, x1, y0, y1, eave, rise, o, roof):
    """A low hipped roof of clay tile over a box x0..x1 by y0..y1, its eaves o past the walls."""
    w, d = x1 - x0, y1 - y0
    e0, e1, f0, f1 = x0 - o, x1 + o, y0 - o, y1 + o
    cx, cy, run = (x0 + x1) / 2, (y0 + y1) / 2, min(w, d) / 2 + o
    if d >= w:
        r0, r1 = (cx, f0 + run, eave + rise), (cx, f1 - run, eave + rise)
        b.tri((e0, f0, eave), (e1, f0, eave), r0, expect=(0, -1, 1), color=roof, cell="grime")
        b.tri((e1, f1, eave), (e0, f1, eave), r1, expect=(0, 1, 1), color=roof, cell="grime")
        b.quad((e0, f0, eave), r0, r1, (e0, f1, eave), expect=(-1, 0, 1), color=roof, cell="grime")
        b.quad((e1, f0, eave), (e1, f1, eave), r1, r0, expect=(1, 0, 1), color=roof, cell="grime")
    else:
        r0, r1 = (e0 + run, cy, eave + rise), (e1 - run, cy, eave + rise)
        b.tri((e0, f1, eave), (e0, f0, eave), r0, expect=(-1, 0, 1), color=roof, cell="grime")
        b.tri((e1, f0, eave), (e1, f1, eave), r1, expect=(1, 0, 1), color=roof, cell="grime")
        b.quad((e0, f0, eave), (e1, f0, eave), r1, r0, expect=(0, -1, 1), color=roof, cell="grime")
        b.quad((e1, f1, eave), (e0, f1, eave), r0, r1, expect=(0, 1, 1), color=roof, cell="grime")


def _pool(b, cx, cy, l, w):
    """A back yard's pool, long across the lot: its deck of pale concrete a step over the grass, the water in it. From
    the high camera the turquoise oblongs among the yards are Los Angeles; the rows stood in bare yards (15 Dec 2026)."""
    for hx, hy, z, col, cell in ((l / 2 + 0.9, w / 2 + 0.9, 0.08, LA["deck"], "grime"), (l / 2, w / 2, 0.1, LA["pool"], "flat")):
        b.quad((cx - hx, cy - hy, z), (cx + hx, cy - hy, z), (cx + hx, cy + hy, z), (cx - hx, cy + hy, z),
               expect=(0, 0, 1), color=col, cell=cell)


def _la_bungalow(b, x0, w, wall, roof, wing, drive, pool, far):
    """A Spanish bungalow of the twenties: one storey of stucco on its slab, the big front window and the door on a
    stoop; its roof a low hip of red tile, or of grey shingle where it was roofed again, or flat behind a parapet with a
    strip of tile pitched over the front (`roof` None); now and then a front wing to the street, a stuccoed chimney. A
    concrete drive down one side (`drive` -1 its left, 1 its right) to the garage at the back of the lot, stucco under
    a flat roof, its door to the drive; in some back yards a pool. Far: all but the stoop, door and chimney."""
    y0, d, eave = -LOT + 7.0, 12.0, 3.1
    x1 = x0 + w
    top = eave if roof else eave + 0.5                                                   # a flat roof's parapet
    lid = False if roof else {"color": LA["flat"]}
    b.box_minmax((x0, y0, 0), (x1, y0 + d, top), color=wall, cell="grime", faces_attrs={"bottom": False, "top": lid})
    if roof:
        _hip_roof(b, x0, x1, y0, y0 + d, eave, 1.3, 0.35, roof)
    _windows_x(b, y0 + 1.5, y0 + d - 1.5, 3, [1.0], 1.4, x0, -1, w=1.1)
    _windows_x(b, y0 + 1.5, y0 + d - 1.5, 3, [1.0], 1.4, x1, 1, w=1.1)
    _windows_y(b, x0, x1, 2, [1.0], 1.3, y0 + d, 1, w=1.2)
    fx0, fx1, fy = x0, x1, y0                                                            # the front the visor runs along
    if wing:
        # the wing: 4.2 m of the front brought 2.2 m forward, the big window in it
        wx0 = x0 + 0.6 if drive > 0 else x1 - 4.8
        b.box_minmax((wx0, y0 - 2.2, 0), (wx0 + 4.2, y0, top), color=wall, cell="grime",
                     faces_attrs={"bottom": False, "top": lid, "back": False})
        if roof:
            _hip_roof(b, wx0, wx0 + 4.2, y0 - 2.2, y0 + 0.4, eave, 1.1, 0.3, roof)
        _pane(b, (wx0 + 0.8, y0 - 2.2, 0.9), (2.6, 0, 0), (0, 0, 1.7), (0, -1, 0))
        door_x = wx0 + 5.6 if drive > 0 else wx0 - 1.6
        fx0, fx1, fy = wx0, wx0 + 4.2, y0 - 2.2
    else:
        _pane(b, (x0 + 1.2, y0, 0.9), (2.8, 0, 0), (0, 0, 1.7), (0, -1, 0))
        _windows_y(b, x0 + w * 0.62, x1, 1, [1.0], 1.4, y0, -1, w=1.1)
        door_x = x0 + w * 0.5
    # the drive, a hand's breadth over the ground, and the garage at its end
    dx0 = x1 - 0.1 if drive > 0 else x0 - 3.0
    b.quad((dx0, -LOT, 0.06), (dx0 + 3.1, -LOT, 0.06), (dx0 + 3.1, LOT - 7.5, 0.06), (dx0, LOT - 7.5, 0.06),
           expect=(0, 0, 1), color=LA["concrete"], cell="grime")
    gx0 = dx0 - 1.6 if drive > 0 else dx0 - 1.3
    gx1, gy0, gy1, gh = gx0 + 6.0, LOT - 7.2, LOT - 0.8, 2.7
    b.box_minmax((gx0, gy0, 0), (gx1, gy1, gh), color=wall, cell="grime",
                 faces_attrs={"bottom": False, "top": {"color": LA["gravel"]}})
    _pane(b, (gx0 + 0.7, gy0, 0.02), (4.6, 0, 0), (0, 0, 2.1), (0, -1, 0), color=LA["sign"], cell="siding", part=P)
    if pool:                                                                             # off the drive's side
        _pool(b, (x0 + x1) / 2 - drive * 0.5, y0 + d + 4.0, 5.4, 3.0)
    if far:
        return
    b.box_minmax((gx0, gy0, gh), (gx1, gy0 + 0.25, gh + 0.35), color=wall, cell="grime", faces_attrs={"bottom": False})
    if not roof:                                                                         # the tile over the front
        b.quad((fx0 - 0.15, fy - 0.55, top - 0.45), (fx1 + 0.15, fy - 0.55, top - 0.45), (fx1 + 0.15, fy, top - 0.05),
               (fx0 - 0.15, fy, top - 0.05), expect=(0, -1, 1), color=LA["tile"], cell="grime")
    # the door on its stoop, under a little hood of tile
    b.box_minmax((door_x - 0.8, y0 - 1.2, 0), (door_x + 0.8, y0, 0.3), color=LA["concrete"], cell="grime",
                 faces_attrs={"back": False, "bottom": False})
    _pane(b, (door_x - 0.48, y0, 0.3), (0.96, 0, 0), (0, 0, 2.15), (0, -1, 0), color=LA["door"], cell="wood", part=P)
    b.box_minmax((door_x - 0.75, y0 - 0.6, 2.55), (door_x + 0.75, y0, 2.7), color=roof or LA["tile"], cell="grime",
                 faces_attrs={"back": False})
    cx = x1 if drive < 0 else x0                                                         # the chimney, off the drive's side
    cs = 1 if drive < 0 else -1
    b.box_minmax((min(cx, cx + cs * 0.7), y0 + d * 0.45, 0), (max(cx, cx + cs * 0.7), y0 + d * 0.45 + 1.1, top + 1.6),
                 color=wall, cell="grime", faces_attrs={"bottom": False})


def _la_ranch(b, x0, w, wall, roof, garage, pool, back, far):
    """A ranch house of the fifties, as the flats past the bungalows filled with them: one long low storey of stucco
    under a shallow gable of grey or brown shingle, the ridge along the street and the eaves wide; the garage under the
    same roof at one end (`garage` -1 its left, 1 its right), its door to the street and the drive straight out to it;
    the picture window, the door beside the garage, a brick chimney at the far end. Out the back a patio slab, or a
    pool. `back`: metres it stands back past the others. Far: all but the door and chimney."""
    y0, d, eave, rise, o, gw = -LOT + 7.5 + back, 9.5, 2.75, 1.3, 0.7, 5.4
    x1, ym = x0 + w, y0 + d / 2
    top = eave + rise
    b.box_minmax((x0, y0, 0), (x1, y0 + d, eave), color=wall, cell="grime", faces_attrs={"bottom": False, "top": False})
    for x, n in ((x0, -1), (x1, 1)):                                                     # the gable ends
        b.tri((x, y0, eave), (x, y0 + d, eave), (x, ym, top), expect=(n, 0, 0), color=wall, cell="grime")
    e0, e1, f0, f1, zf = x0 - 0.45, x1 + 0.45, y0 - o, y0 + d + o, eave - o * rise / (d / 2)
    b.quad((e0, f0, zf), (e1, f0, zf), (e1, ym, top), (e0, ym, top), expect=(0, -1, 1), color=roof, cell="grime")
    b.quad((e1, f1, zf), (e0, f1, zf), (e0, ym, top), (e1, ym, top), expect=(0, 1, 1), color=roof, cell="grime")
    gx0 = x1 - gw if garage > 0 else x0
    lx0, lx1 = (x0, x1 - gw) if garage > 0 else (x0 + gw, x1)                           # the house beside its garage
    _pane(b, (gx0 + 0.5, y0, 0.02), (gw - 1.0, 0, 0), (0, 0, 2.1), (0, -1, 0), color=LA["sign"], cell="siding", part=P)
    b.quad((gx0 + 0.3, -LOT, 0.06), (gx0 + gw - 0.3, -LOT, 0.06), (gx0 + gw - 0.3, y0, 0.06), (gx0 + 0.3, y0, 0.06),
           expect=(0, 0, 1), color=LA["concrete"], cell="grime")
    far_end = lx0 if garage > 0 else lx1 - 3.4                                          # the picture window there
    _pane(b, (far_end + 0.4, y0, 0.75), (3.0, 0, 0), (0, 0, 1.5), (0, -1, 0))
    door_x = lx1 - 1.1 if garage > 0 else lx0 + 1.1
    _windows_y(b, x0, x1, 5, [1.0], 1.2, y0 + d, 1, w=1.3)
    _windows_x(b, y0 + 1.0, y0 + d - 1.0, 2, [1.0], 1.2, x0 if garage > 0 else x1, -1 if garage > 0 else 1, w=1.2)
    if pool:
        _pool(b, (lx0 + lx1) / 2, y0 + d + 4.5, 6.0, 3.4)
    else:
        b.quad((lx0 + 0.6, y0 + d, 0.07), (lx1 - 0.6, y0 + d, 0.07), (lx1 - 0.6, y0 + d + 3.2, 0.07),
               (lx0 + 0.6, y0 + d + 3.2, 0.07), expect=(0, 0, 1), color=LA["concrete"], cell="grime")
    if far:
        return
    _pane(b, (door_x - 0.48, y0, 0.05), (0.96, 0, 0), (0, 0, 2.1), (0, -1, 0), color=LA["door"], cell="wood", part=P)
    b.quad((door_x - 0.9, y0 - 1.6, 0.07), (door_x + 0.9, y0 - 1.6, 0.07), (door_x + 0.9, y0, 0.07),
           (door_x - 0.9, y0, 0.07), expect=(0, 0, 1), color=LA["concrete"], cell="grime")     # the step to it
    cx = lx0 + 1.6 if garage > 0 else lx1 - 1.6
    b.box_minmax((cx - 0.55, ym + 0.6, 0.5 * eave), (cx + 0.55, ym + 1.5, top + 0.7), color=LA["brick"], cell="grime",
                 faces_attrs={"bottom": False})


# A row's houses, left to right from the street: wall, roof (LA's colour; None flat), front wing, drive side, a pool; a
# ranch's wall, roof, garage side, a pool, how far it stands back. The end houses' drives turn in, so a row keeps to its
# 44 m. Each block side of houses is one of three rows, so the city from above is roofs of tile, shingle and gravel, not
# one row repeated.
_LA_ROWS = {
    "city_la_bungalows": [("white", "tile", True, 1, False), ("peach", "comp", False, -1, True),
                          ("cream", None, False, 1, False), ("pink", "tile2", True, -1, False)],
    "city_la_bungalows_b": [("sand", None, True, 1, False), ("white", "tile2", False, -1, True),
                            ("sky", "comp2", True, 1, False), ("peach", "tile", False, -1, False)],
    "city_la_ranch": [("cream", "comp", 1, True, 0.0), ("sky", "comp3", -1, False, 1.6), ("white", "comp2", 1, False, 0.6)],
}


def _la_house_row(name, far):
    b = MeshBuilder()
    houses = _LA_ROWS[name]
    if name == "city_la_ranch":
        for i, (wall, roof, garage, pool, back) in enumerate(houses):                  # three to the row, 14.7 m lots
            _la_ranch(b, -20.6 + i * 14.67, 11.6, LA[wall], LA[roof], garage, pool, back, far)
        return b
    w, gap = 7.6, 3.5                                                                    # the gap: a drive's width
    for i, (wall, roof, wing, drive, pool) in enumerate(houses):
        _la_bungalow(b, -20.0 + i * (w + gap), w, LA[wall], roof and LA[roof], wing, drive, pool, far)
    return b


@model(KIT)
def build_city_la_bungalows():
    """A block side of Los Angeles' Spanish bungalows, stucco under tile, shingle or a flat roof, a drive to each garage."""
    _la_house_row("city_la_bungalows", False).to_object("Body")
    _la_house_row("city_la_bungalows", True).to_object("Body.LOD2")
    return finish("city_la_bungalows", "Los Angeles Bungalows", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


@model(KIT)
def build_city_la_bungalows_b():
    """The same street of Spanish bungalows, its houses in another order (Los Angeles)."""
    _la_house_row("city_la_bungalows_b", False).to_object("Body")
    _la_house_row("city_la_bungalows_b", True).to_object("Body.LOD2")
    return finish("city_la_bungalows_b", "Los Angeles Bungalows B", "building", footprint=(44.0, 2 * LOT),
                  extra={"city": True})


@model(KIT)
def build_city_la_ranch():
    """A block side of fifties ranch houses under shingle gables, garages to the street (Los Angeles)."""
    _la_house_row("city_la_ranch", False).to_object("Body")
    _la_house_row("city_la_ranch", True).to_object("Body.LOD2")
    return finish("city_la_ranch", "Los Angeles Ranch Houses", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


def _la_apartment(b, x0, w, wall, band, far):
    """A two-storey apartment house of the fifties: a stucco box with a flat roof, the upper floor carried over a row of
    carports on the street side on thin posts, the flats behind them below; wide sliding windows, a coloured band at the
    roof's edge, the stair up its side to a walkway. Far: the box, the carports' shade and the windows."""
    y0, d, fh = -LOT + 3.0, 16.0, 2.8
    x1, top = x0 + w, 2 * fh + 0.2
    cp = 5.6                                                                             # the carports' depth
    b.box_minmax((x0, y0 + cp, 0), (x1, y0 + d, fh), color=wall, cell="grime", faces_attrs={"bottom": False, "top": False})
    b.box_minmax((x0, y0, fh), (x1, y0 + d, top), color=wall, cell="grime",
                 faces_attrs={"top": {"color": LA["gravel"]}})
    _pane(b, (x0 + 0.15, y0 + cp, 0.0), (w - 0.3, 0, 0), (0, 0, fh - 0.05), (0, -1, 0), color=LA["shade"], cell="flat", part=P)
    _windows_y(b, x0, x1, 3, [fh + 0.8], 1.2, y0, -1, w=2.0)
    _windows_y(b, x0, x1, 3, [0.9, fh + 0.8], 1.2, y0 + d, 1, w=1.8)
    _windows_x(b, y0 + cp, y0 + d, 3, [0.9], 1.2, x0, -1, w=1.6)
    _windows_x(b, y0, y0 + cp + 2.0, 2, [fh + 0.8], 1.2, x0, -1, w=1.6)                # over the carports, clear of the stair
    _windows_x(b, y0, y0 + d, 4, [fh + 0.8], 1.2, x1, 1, w=1.6)
    b.box_minmax((x0 - 0.05, y0 - 0.05, top - 0.55), (x1 + 0.05, y0 + 0.4, top + 0.05), color=band, cell="flat",
                 faces_attrs={"back": False, "bottom": False})
    if far:
        return
    for k in range(4):                                                                   # the carports' posts
        px = x0 + 0.2 + (w - 0.4) * k / 3
        b.box_minmax((px - 0.09, y0 + 0.2, 0), (px + 0.09, y0 + 0.38, fh), color=LA["iron"])
    b.box_minmax((x0 + 0.3, y0 + cp - 0.02, 1.0), (x0 + 0.5, y0 + cp, 1.6), color=LA["sign"])   # a lamp in the shade
    # the stair up the left side to a walkway along the back, its rail
    b.beam((x0 - 0.7, y0 + d - 1.0, 0.05), (x0 - 0.7, y0 + cp + 1.0, fh), 1.0, depth=0.2, color=LA["concrete"], cell="grime")
    b.box_minmax((x0, y0 + d, fh - 0.15), (x1, y0 + d + 1.3, fh), color=LA["concrete"], cell="grime")
    _pane(b, (x0, y0 + d + 1.3, fh), (w, 0, 0), (0, 0, 0.95), (0, 1, 0), color=LA["iron"], cell="flat", part=P)
    for k in range(3):                                                                   # the flats' doors on it
        _pane(b, (x0 + 1.2 + k * (w - 2.4) / 2 - 0.45, y0 + d, fh), (0.9, 0, 0), (0, 0, 2.1), (0, 1, 0),
              color=LA["door"], cell="wood", part=P)
    b.box_minmax((x1 - 3.0, y0 + d * 0.6, top), (x1 - 1.8, y0 + d * 0.6 + 1.0, top + 0.7), color=LA["ac"], cell="grime",
                 faces_attrs={"bottom": False})                                         # a cooler on the roof


def _la_apartment_row(far):
    b = MeshBuilder()
    walls = [LA["white"], LA["sky"], LA["sand"]]
    bands = [LA["teal"], LA["white"], LA["maroon"]]
    w, gap = 12.4, 2.8
    for i in range(3):
        _la_apartment(b, -20.8 + i * (w + gap), w, walls[i], bands[i], far)
    return b


@model(KIT)
def build_city_la_apartments():
    """A block side of two-storey stucco apartments over their carports (Los Angeles, the fifties)."""
    _la_apartment_row(False).to_object("Body")
    _la_apartment_row(True).to_object("Body.LOD2")
    return finish("city_la_apartments", "Los Angeles Apartments", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


def _la_shops(far):
    """A boulevard's strip of shops: one storey at the walk's edge, each front its own height, parapets stepped against
    the sky, plate glass under a sign band, canvas awnings over some; a two-storey block at the corner with offices over
    it; the car park behind, the coolers on the roofs, a pole sign at the kerb with its blank panel. Far: the boxes, the
    glass and the sign bands."""
    b = MeshBuilder()
    y0, d = -LOT + 0.6, 15.0
    fronts = [(-22.0, 11.0, 7.4, LA["cream"], LA["teal"]), (-11.0, 7.5, 4.4, LA["peach"], None),
              (-3.5, 9.0, 5.0, LA["white"], LA["maroon"]), (5.5, 7.0, 4.2, LA["lemon"], None),
              (12.5, 9.5, 4.8, LA["mint"], LA["navy"])]
    for k, (x0, w, h, wall, awn) in enumerate(fronts):
        x1 = x0 + w
        b.box_minmax((x0, y0, 0), (x1, y0 + d, h), color=wall, cell="grime", faces_attrs={"bottom": False,
                     "top": {"color": LA["gravel"]}})
        _pane(b, (x0 + 0.5, y0, 0.25), (w - 1.0, 0, 0), (0, 0, 2.6), (0, -1, 0), color=LA["glass"], cell="window", part=GLASS)
        b.box_minmax((x0 + 0.3, y0 - 0.12, 3.05), (x1 - 0.3, y0, 3.75), color=LA["sign"], cell="flat",
                     faces_attrs={"back": False, "bottom": False})
        if h > 6.0:
            _windows_y(b, x0, x1, 4, [4.4], 1.4, y0, -1, w=1.4)
            _windows_y(b, x0, x1, 3, [4.4], 1.4, y0 + d, 1, w=1.4)
            _windows_x(b, y0 + 1.0, y0 + d - 1.0, 4, [4.4], 1.4, x0, -1, w=1.4)
        _windows_y(b, x0, x1, 1, [0.3], 2.1, y0 + d, 1, w=1.0)                          # the back door
        if far:
            continue
        # the back, to the car park and often to the road: its coping, and a bin by every other door
        b.box_minmax((x0, y0 + d - 0.25, h), (x1, y0 + d + 0.08, h + 0.3), color=LA["concrete"], cell="grime",
                     faces_attrs={"bottom": False})
        if k % 2 == 0:
            b.box_minmax((x0 + w * 0.25 - 0.9, y0 + d + 0.3, 0), (x0 + w * 0.25 + 0.9, y0 + d + 1.4, 1.3), color=LA["bin"],
                         cell="grime", faces_attrs={"bottom": False})
        b.box_minmax((x0, y0 - 0.08, h), (x1, y0 + 0.25, h + 0.4 + 0.2 * (k % 2)), color=wall, cell="grime",
                     faces_attrs={"bottom": False})                                       # its parapet
        if awn:
            b.quad((x0 + 0.4, y0 - 1.6, 2.6), (x1 - 0.4, y0 - 1.6, 2.6), (x1 - 0.4, y0, 3.0), (x0 + 0.4, y0, 3.0),
                   expect=(0, -1, 1), color=awn, cell="stripes")
            b.quad((x0 + 0.4, y0 - 1.6, 2.6), (x0 + 0.4, y0, 3.0), (x0 + 0.4, y0, 2.6), (x0 + 0.4, y0 - 1.6, 2.35),
                   expect=(-1, 0, 0), color=awn, cell="stripes")
            b.quad((x1 - 0.4, y0 - 1.6, 2.35), (x1 - 0.4, y0, 2.6), (x1 - 0.4, y0, 3.0), (x1 - 0.4, y0 - 1.6, 2.6),
                   expect=(1, 0, 0), color=awn, cell="stripes")
        b.box_minmax((x0 + w * 0.6, y0 + d * 0.5, h), (x0 + w * 0.6 + 1.3, y0 + d * 0.5 + 1.0, h + 0.8), color=LA["ac"],
                     cell="grime", faces_attrs={"bottom": False})
    # the pole sign at the kerb, its panel blank to the boulevard both ways
    b.box_minmax((17.0, -LOT - 0.2, 0), (17.3, -LOT + 0.1, 7.5), color=LA["iron"])
    b.box_minmax((15.6, -LOT - 0.35, 7.5), (18.7, -LOT + 0.25, 9.3), color=LA["sign"], cell="grime")
    b.box_minmax((15.5, -LOT - 0.4, 9.3), (18.8, -LOT + 0.3, 9.55), color=LA["maroon"], cell="flat")
    return b


@model(KIT)
def build_city_la_shops():
    """A boulevard's strip of one-storey shops behind parapets, a corner block of two, a pole sign (Los Angeles)."""
    _la_shops(False).to_object("Body")
    _la_shops(True).to_object("Body.LOD2")
    return finish("city_la_shops", "Los Angeles Shops", "building", footprint=(44.0, 2 * LOT), extra={"city": True})


@model(KIT)
def build_oil_slick_decal():
    b = MeshBuilder()
    rng = random.Random(13)

    def blob(radius, n, seed_off):
        r2 = random.Random(13 + seed_off)
        pts = []
        for k in range(n):
            a = 2 * math.pi * k / n
            r = radius * (0.78 + 0.22 * math.sin(a * 3 + seed_off) + r2.uniform(-0.08, 0.08))
            pts.append((math.cos(a) * r, math.sin(a) * r))
        return pts

    b.prism(blob(1.45, 18, 0), 0.0, 0.012, u=(1, 0, 0), w=(0, 1, 0), color="#121216")
    b.prism(blob(0.9, 14, 2), 0.012, 0.016, u=(1, 0, 0), w=(0, 1, 0), origin=(0.2, -0.1, 0), color="#2C2A44")
    b.prism(blob(0.45, 10, 4), 0.016, 0.02, u=(1, 0, 0), w=(0, 1, 0), origin=(0.35, -0.05, 0), color="#3E3060")
    # prism extrudes along w x u = Y x X = -Z, so flip to sit on the ground
    b.transform(Matrix.Diagonal((1, 1, -1, 1)))
    lo, hi = b.bounds()
    b.translate((0, 0, -lo.z))
    recenter([b])
    b.to_object("Body")
    return finish("oil_slick_decal", "Oil Slick", "hazard", solid=False, footprint=(3.0, 3.0))


@model(KIT)
def build_caltrops():
    b = MeshBuilder()
    rng = random.Random(17)
    dirs = [Vector((0, 0, 1)), Vector((0.94, 0, -0.33)), Vector((-0.47, 0.82, -0.33)), Vector((-0.47, -0.82, -0.33))]
    for k in range(26):
        c = Vector((rng.uniform(-0.92, 0.92), rng.uniform(-0.92, 0.92), 0.035))
        rot = Matrix.Rotation(rng.uniform(0, math.pi * 2), 3, "Z")
        for d in dirs:
            dd = rot @ d
            b.frustum(c, c + dd * 0.07, 0.012, 0.0, 4, caps=False, smooth=False, color=PAL["gunmetal"])
    lo, hi = b.bounds()
    b.translate((0, 0, -lo.z))
    recenter([b])
    b.to_object("Body")
    return finish("caltrops", "Caltrops", "hazard", solid=False, footprint=(2.0, 2.0))
