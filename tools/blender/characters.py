"""Characters: Cal, June, four zombie types and a Rust Saints rider.

Characters are segmented puppets (see docs/ASSET_CONTRACT.md): Torso, Head,
Arm.L, Arm.R, Leg.L, Leg.R (plus Prop.*), each its own mesh parented to the
root with its origin at its joint, so the game can pose them procedurally and
step their animation on twos.

Rest pose: standing, arms straight down, legs straight, facing -Y. The
character's left is +X. Skin is part 4 (tinted by ``_SkinColor``), clothes
part 5 (``_ClothColor``). Humans carry their real colours in the vertex
colours and ship white tints; zombies carry a neutral light skin and pale
clothes so the game's sick-green tint and outfit variety read.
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

KIT = "characters"
SKIN = K.PART_SKIN
CLOTH = K.PART_CLOTH
BASE = K.PART_BASE
EMIT = K.PART_EMISSIVE
GLASS = K.PART_GLASS


class Rig:
    """Joint positions (model space, metres) for a standing character."""

    def __init__(self, height, hip_z, shoulder_z, neck_z, shoulder_x, hip_x, lean=0.0):
        self.height = height
        self.hip = Vector((0, 0, hip_z))
        self.neck = Vector((0, -lean, neck_z))
        self.shoulder_l = Vector((shoulder_x, -lean * 0.85, shoulder_z))
        self.shoulder_r = Vector((-shoulder_x, -lean * 0.85, shoulder_z))
        self.hip_l = Vector((hip_x, 0, hip_z))
        self.hip_r = Vector((-hip_x, 0, hip_z))

    def nodes(self):
        return {
            "Torso": self.hip,
            "Head": self.neck,
            "Arm.L": self.shoulder_l,
            "Arm.R": self.shoulder_r,
            "Leg.L": self.hip_l,
            "Leg.R": self.hip_r,
        }


def c(col, part=BASE, cell="flat"):
    return dict(color=col, part=part, cell=cell)


# ---------------------------------------------------------------------------
# Part builders (all in model space)


def leg(rig, side, top_r, bottom_r, pants, shoe, shoe_len=0.28, shoe_h=0.1, knee=None, bare=False, skin=None):
    hipj = rig.hip_l if side > 0 else rig.hip_r
    b = MeshBuilder()
    ankle = Vector((hipj.x * 0.95, 0.0, shoe_h + 0.02))
    knee_p = Vector((hipj.x * 0.98, -0.02, hipj.z * 0.5))
    b.frustum(hipj + Vector((0, 0, 0.02)), knee_p, top_r, (top_r + bottom_r) / 2 * 1.02, 10, **pants)
    b.frustum(knee_p, ankle, (top_r + bottom_r) / 2, bottom_r, 10, **pants)
    if bare:
        b.box((ankle.x, -shoe_len * 0.3, shoe_h / 2 + 0.01), (bottom_r * 2.0, shoe_len, shoe_h), bevel=0.02, **(skin or pants))
    else:
        b.box((ankle.x, -shoe_len * 0.3, shoe_h / 2), (bottom_r * 2.3, shoe_len, shoe_h), bevel=0.025, **shoe)
    if knee:
        knee(b, knee_p, side)
    return b


def arm(rig, side, length, upper_r, fore_r, hand_r, sleeve, fore, hand, sleeve_len=0.5, splay=0.03):
    sh = rig.shoulder_l if side > 0 else rig.shoulder_r
    b = MeshBuilder()
    elbow = sh + Vector((side * splay, 0.0, -length * 0.48))
    wrist = sh + Vector((side * splay * 1.6, -0.02, -length * 0.88))
    hand_c = sh + Vector((side * splay * 1.8, -0.02, -length))
    b.sphere(sh, upper_r * 1.1, 8, 6, **sleeve)
    b.frustum(sh, elbow, upper_r, (upper_r + fore_r) / 2, 8, **sleeve)
    if sleeve_len >= 1.0:
        b.frustum(elbow, wrist, (upper_r + fore_r) / 2, fore_r, 8, **sleeve)
    elif sleeve_len > 0.5:
        mid = elbow.lerp(wrist, (sleeve_len - 0.5) * 2)
        b.frustum(elbow, mid, (upper_r + fore_r) / 2, fore_r * 1.05, 8, **sleeve)
        b.frustum(mid, wrist, fore_r * 0.95, fore_r * 0.9, 8, **fore)
    else:
        b.frustum(elbow, wrist, (upper_r + fore_r) / 2 * 0.9, fore_r * 0.9, 8, **fore)
    b.sphere(hand_c, (hand_r * 0.8, hand_r * 0.95, hand_r * 1.15), 8, 6, **hand)
    b.sphere(hand_c + Vector((side * -0.02, -hand_r * 0.75, hand_r * 0.15)), hand_r * 0.42, 6, 4, **hand)  # thumb
    return b, hand_c


def head(rig, rx, ry, rz, skin, hair, eye_white=PAL["white"], pupil=PAL["black"], neck_r=0.06, neck_len=0.08,
         brow=None, nose=True, mouth="#7A3A2E", glow_eyes=False):
    b = MeshBuilder()
    n = rig.neck
    b.cylinder(n + Vector((0, 0, neck_len / 2)), neck_r, neck_len + 0.02, "z", 8, **skin)
    hc = n + Vector((0, -0.01, neck_len + rz * 0.9))
    b.sphere(hc, (rx, ry, rz), 14, 10, **skin)
    # jaw: a slightly squarer lower face
    b.sphere(hc + Vector((0, -ry * 0.18, -rz * 0.42)), (rx * 0.86, ry * 0.78, rz * 0.55), 12, 8, **skin)
    # ears
    for s in (1, -1):
        b.sphere(hc + Vector((s * rx * 0.98, 0.0, -rz * 0.05)), (rx * 0.14, ry * 0.18, rz * 0.24), 6, 5, **skin)
    # eyes: big comic whites with pupils
    for s in (1, -1):
        ec = hc + Vector((s * rx * 0.38, -ry * 0.86, rz * 0.12))
        if glow_eyes:
            b.sphere(ec, (rx * 0.16, ry * 0.08, rz * 0.12), 8, 5, color="#E8F27A", part=EMIT)
        else:
            b.sphere(ec, (rx * 0.18, ry * 0.08, rz * 0.2), 8, 6, color=eye_white)
            b.sphere(ec + Vector((0, -ry * 0.07, -rz * 0.02)), (rx * 0.08, ry * 0.04, rz * 0.1), 6, 4, color=pupil)
        if brow:
            b.beam(ec + Vector((-rx * 0.17, -ry * 0.04, rz * 0.26)), ec + Vector((rx * 0.17, -ry * 0.04, rz * 0.24 + s * 0.0)),
                   rz * 0.07, ry * 0.06, color=brow)
    if nose:
        b.sphere(hc + Vector((0, -ry * 1.0, -rz * 0.12)), (rx * 0.13, ry * 0.16, rz * 0.17), 8, 5, **skin)
    if mouth:
        b.beam(hc + Vector((-rx * 0.25, -ry * 0.86, -rz * 0.45)), hc + Vector((rx * 0.25, -ry * 0.86, -rz * 0.43)), rz * 0.05,
               ry * 0.04, color=mouth)
    return b, hc


def finish(name, display, rig, parts, extra, kind):
    """parts: dict node name -> builder. Origins at the rig's joints."""
    joints = rig.nodes()
    for nm, b in parts.items():
        if b is None:
            continue
        origin = joints.get(nm)
        if origin is None:
            origin = getattr(b, "origin", Vector((0, 0, 0)))
        b.to_object(nm, origin=origin)
    e = {"kind": kind, "height": round(rig.height, 3)}
    e.update(extra)
    return K.export_model(name, KIT, display_name=display, extra=e)


# ---------------------------------------------------------------------------
# Cal Navarro, 41: stunt driver turned salvage runner


@model(KIT)
def build_cal():
    H = 1.8
    rig = Rig(H, hip_z=0.86, shoulder_z=1.42, neck_z=1.45, shoulder_x=0.24, hip_x=0.1)
    skin = c(PAL["skin_tan"], SKIN)
    jacket = c(PAL["leather"], CLOTH)
    tee = c(PAL["white"], CLOTH, "fabric")
    jeans = c(PAL["denim_dark"], CLOTH, "fabric")
    boots = c(PAL["leather_dark"])
    glove = c(PAL["leather_dark"])
    hair = PAL["hair_dark"]

    t = MeshBuilder()
    t.frustum((0, 0, 0.82), (0, 0, 1.0), 0.17, 0.165, 12, ry=0.72, **jeans)  # pelvis
    t.box((0, 0, 0.99), (0.34, 0.25, 0.05), color=PAL["leather_dark"])  # belt
    t.box((0, -0.125, 0.99), (0.07, 0.02, 0.05), color=PAL["chrome"])  # buckle
    t.frustum((0, 0, 0.97), (0, 0, 1.4), 0.19, 0.23, 12, ry=0.66, **tee)  # tee under the jacket
    # open jacket: two front panels and a back, collar
    for s in (1, -1):
        t.frustum((s * 0.1, -0.02, 0.95), (s * 0.12, -0.02, 1.42), 0.12, 0.13, 10, ry=1.28, **jacket)
    t.frustum((0, 0.05, 0.95), (0, 0.05, 1.43), 0.19, 0.22, 12, ry=0.55, **jacket)
    for s in (1, -1):
        t.beam((s * 0.07, -0.13, 1.44), (s * 0.15, -0.08, 1.36), 0.06, 0.03, color=PAL["leather_dark"])
    t.frustum((0, 0, 1.38), (0, 0, 1.47), 0.22, 0.12, 12, ry=0.6, **jacket)  # shoulders to collar
    tl = leg(rig, 1, 0.085, 0.065, jeans, boots)
    tr = leg(rig, -1, 0.085, 0.065, jeans, boots)
    al, _ = arm(rig, 1, 0.66, 0.065, 0.05, 0.065, jacket, skin, glove, sleeve_len=1.0)
    ar, _ = arm(rig, -1, 0.66, 0.065, 0.05, 0.065, jacket, skin, glove, sleeve_len=1.0)
    h, hc = head(rig, 0.13, 0.14, 0.158, skin, hair, brow=hair, mouth=None)
    # short swept-back hair, grey at the temples
    h.sphere(hc + Vector((0, 0.025, 0.07)), (0.136, 0.14, 0.115), 12, 7, color=hair)
    h.ico(hc + Vector((0.02, -0.07, 0.13)), (0.1, 0.07, 0.045), subdiv=2, jitter=0.1, seed=3, color=hair, smooth=True)
    for s in (1, -1):
        h.sphere(hc + Vector((s * 0.122, 0.03, 0.03)), (0.022, 0.07, 0.05), 8, 5, color="#9A948C")
    # five o'clock shadow: a slightly darker shell on the jaw, then the mouth
    h.sphere(hc + Vector((0, -0.028, -0.072)), (0.114, 0.111, 0.086), 12, 7, color="#A97E60")
    h.beam(hc + Vector((-0.035, -0.135, -0.075)), hc + Vector((0.035, -0.135, -0.07)), 0.009, 0.008, color="#6A3328")
    return finish("cal", "Cal \"Wheels\" Navarro", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": "#FFFFFF", "cloth": "#FFFFFF"}, "human")


# ---------------------------------------------------------------------------
# June Okafor, 10: yellow raincoat, big curly hair, sketchbook


@model(KIT)
def build_june():
    H = 1.4
    rig = Rig(H, hip_z=0.55, shoulder_z=0.93, neck_z=0.96, shoulder_x=0.17, hip_x=0.075)
    skin = c(PAL["skin_brown"], SKIN)
    coat = c(PAL["yellow_coat"], CLOTH)
    leggings = c("#5B4A8A", CLOTH, "fabric")
    shoe = c(PAL["white"])
    hair = PAL["hair_dark"]

    t = MeshBuilder()
    # A-line raincoat flaring to the knees, toggles, hood bunched at the back
    t.frustum((0, 0, 0.38), (0, 0, 0.91), 0.2, 0.15, 14, ry=0.78, **coat)
    t.frustum((0, 0, 0.88), (0, 0, 0.97), 0.16, 0.08, 12, ry=0.7, **coat)
    for z in (0.56, 0.68, 0.8):
        t.box((0, -0.125 - (0.91 - z) * 0.08, z), (0.05, 0.02, 0.02), color=PAL["wood_dark"])
    t.beam((0, -0.129, 0.41), (0, -0.115, 0.91), 0.012, 0.01, color=K.shade(PAL["yellow_coat"], 0.75))
    t.sphere((0, 0.12, 0.93), (0.13, 0.07, 0.07), 10, 6, **coat)
    for s in (1, -1):
        t.box((s * 0.12, -0.135, 0.54), (0.08, 0.02, 0.06), color=K.shade(PAL["yellow_coat"], 0.82))  # pockets
    tl = leg(rig, 1, 0.055, 0.045, leggings, shoe, shoe_len=0.2, shoe_h=0.075)
    tr = leg(rig, -1, 0.055, 0.045, leggings, shoe, shoe_len=0.2, shoe_h=0.075)
    for b_, s in ((tl, 1), (tr, -1)):
        b_.box((s * 0.075 * 0.95, -0.03 - 0.06, 0.04), (0.11, 0.02, 0.035), color="#D0352B")  # red sneaker stripe
    al, _ = arm(rig, 1, 0.47, 0.05, 0.042, 0.05, coat, skin, skin, sleeve_len=0.8)
    ar, hand_r = arm(rig, -1, 0.47, 0.05, 0.042, 0.05, coat, skin, skin, sleeve_len=0.8)
    h, hc = head(rig, 0.13, 0.135, 0.15, skin, hair, brow=hair, mouth="#5A2A22")
    # big curly hair puff
    rng = random.Random(10)
    for k in range(16):
        a = rng.uniform(0, 2 * math.pi)
        el = rng.uniform(-0.15, 1.2)
        d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el) * 0.9 + 0.04, math.sin(el)))
        if d.y < -0.55 and d.z < 0.6:
            d.y = -0.45
        p = hc + Vector((d.x * 0.16, d.y * 0.15 + 0.04, d.z * 0.12 + 0.08))
        h.ico(p, rng.uniform(0.075, 0.1), subdiv=2, jitter=0.12, seed=100 + k, color=hair, smooth=True)
    h.sphere(hc + Vector((0, 0.03, 0.12)), (0.17, 0.16, 0.12), 12, 8, color=hair)
    h.sphere(hc + Vector((0.17, 0.0, 0.1)), 0.032, 8, 5, color="#F2C230")  # hair tie
    for s in (1, -1):
        h.sphere(hc + Vector((s * 0.07, -0.107, -0.045)), (0.024, 0.008, 0.015), 6, 4, color="#B06A55")  # cheeks
    # sketchbook at her right hand
    sk = MeshBuilder()
    sk.box((0, 0, 0), (0.03, 0.22, 0.28), color="#B3302A", bevel=0.006)
    sk.box((0.0, 0.004, 0.0), (0.034, 0.2, 0.265), color=PAL["cream"])
    sk.box((0.0, 0.0, 0.0), (0.036, 0.22, 0.02), color="#B3302A")
    sk.box((-0.018, 0.0, 0.06), (0.004, 0.08, 0.08), color=PAL["mustard"])  # a star sticker
    skb = MeshBuilder()
    skb.merge(sk, Matrix.Translation(hand_r + Vector((-0.04, -0.02, -0.06))))
    skb.origin = hand_r
    return finish("june", "June Okafor", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr,
                                                "Prop.Sketchbook": skb},
                  {"skin": "#FFFFFF", "cloth": "#FFFFFF"}, "human")


# ---------------------------------------------------------------------------
# Zombies


ZOMBIE_SKIN = c(PAL["zombie_base"], SKIN)
ZOMBIE_TINT = "#8FA876"


def torn_hem(b, centre, rx, ry, z, color, part=CLOTH, seed=0, teeth=10):
    """Jagged hem: little triangles hanging from a ring."""
    rng = random.Random(seed)
    for k in range(teeth):
        a0 = 2 * math.pi * k / teeth
        a1 = 2 * math.pi * (k + 1) / teeth
        am = (a0 + a1) / 2
        p0 = Vector((centre.x + math.cos(a0) * rx, centre.y + math.sin(a0) * ry, z))
        p1 = Vector((centre.x + math.cos(a1) * rx, centre.y + math.sin(a1) * ry, z))
        pm = Vector((centre.x + math.cos(am) * rx * 1.02, centre.y + math.sin(am) * ry * 1.02, z - rng.uniform(0.04, 0.12)))
        out = Vector((math.cos(am), math.sin(am), 0))
        b.tri(p0, p1, pm, expect=out, color=color, part=part)
        b.tri(p0, pm, p1, expect=-out, color=color, part=part)


@model(KIT)
def build_zombie_shambler():
    H = 1.75
    lean = 0.14
    rig = Rig(H, hip_z=0.84, shoulder_z=1.36, neck_z=1.38, shoulder_x=0.23, hip_x=0.1, lean=lean)
    shirt = c("#D8D2C4", CLOTH, "fabric")
    pants = c("#B8B2A6", CLOTH, "grime")
    shoe = c("#5A4A40")
    t = MeshBuilder()
    t.frustum((0, 0, 0.8), (0, 0, 0.98), 0.17, 0.16, 12, ry=0.72, **pants)
    t.frustum((0, 0, 0.95), (0, -lean * 0.8, 1.38), 0.18, 0.21, 12, ry=0.68, **shirt)
    t.frustum((0, -lean * 0.8, 1.34), (0, -lean, 1.42), 0.21, 0.1, 12, ry=0.6, **shirt)
    torn_hem(t, Vector((0, -0.02, 0)), 0.19, 0.13, 0.97, "#D8D2C4", seed=1)
    t.box((0.06, -0.15, 1.15), (0.1, 0.03, 0.12), color="#6E6A60")  # a rip showing dark
    t.box((-0.1, 0.02, 1.1), (0.12, 0.3, 0.1), color="#8A8478")
    tl = leg(rig, 1, 0.08, 0.06, pants, shoe)
    tr = leg(rig, -1, 0.08, 0.06, pants, shoe)
    al, _ = arm(rig, 1, 0.7, 0.06, 0.05, 0.065, shirt, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.45, splay=0.05)
    ar, _ = arm(rig, -1, 0.7, 0.06, 0.05, 0.065, shirt, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.6, splay=0.05)
    h, hc = head(rig, 0.13, 0.135, 0.15, ZOMBIE_SKIN, None, glow_eyes=True, mouth="#3A2A24")
    rng = random.Random(4)
    for k in range(7):  # messy hair tufts
        h.frustum(hc + Vector((rng.uniform(-0.08, 0.08), rng.uniform(-0.02, 0.1), 0.12)),
                  hc + Vector((rng.uniform(-0.14, 0.14), rng.uniform(0.0, 0.16), rng.uniform(0.17, 0.22))), 0.035, 0.0, 5, caps=False,
                  color="#4A3E36")
    h.box(hc + Vector((0.04, -0.12, -0.08)), (0.06, 0.02, 0.025), color="#E8E0C8")  # teeth
    return finish("zombie_shambler", "Shambler", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": ZOMBIE_TINT, "cloth": "#FFFFFF"}, "zombie")


@model(KIT)
def build_zombie_runner():
    H = 1.75
    lean = 0.2
    rig = Rig(H, hip_z=0.9, shoulder_z=1.38, neck_z=1.4, shoulder_x=0.2, hip_x=0.09, lean=lean)
    tank = c("#CFC8BA", CLOTH, "fabric")
    shorts = c("#A8B0B8", CLOTH)
    shoe = c("#E0DCD4")
    t = MeshBuilder()
    t.frustum((0, 0, 0.86), (0, 0, 1.02), 0.15, 0.14, 12, ry=0.72, **shorts)
    t.frustum((0, 0, 1.0), (0, -lean * 0.8, 1.4), 0.14, 0.18, 12, ry=0.62, **tank)
    t.frustum((0, -lean * 0.8, 1.36), (0, -lean, 1.43), 0.17, 0.08, 10, ry=0.6, **ZOMBIE_SKIN)
    torn_hem(t, Vector((0, -0.03, 0)), 0.15, 0.1, 1.01, "#CFC8BA", seed=2, teeth=8)
    tl = leg(rig, 1, 0.075, 0.05, shorts, shoe, shoe_len=0.26)
    tr = leg(rig, -1, 0.075, 0.05, shorts, shoe, shoe_len=0.26)
    for b_, s in ((tl, 1), (tr, -1)):  # bare shins below the shorts
        b_.frustum((s * 0.09 * 0.98, -0.02, 0.62), (s * 0.09 * 0.95, 0.0, 0.14), 0.056, 0.048, 8, **ZOMBIE_SKIN)
    al, _ = arm(rig, 1, 0.72, 0.05, 0.042, 0.06, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.06)
    ar, _ = arm(rig, -1, 0.72, 0.05, 0.042, 0.06, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.06)
    h, hc = head(rig, 0.12, 0.13, 0.145, ZOMBIE_SKIN, None, glow_eyes=True, mouth="#3A2A24")
    h.sphere(hc + Vector((0, 0.04, 0.05)), (0.115, 0.12, 0.1), 10, 6, color="#2E2620")
    h.box(hc + Vector((0, -0.115, -0.07)), (0.1, 0.03, 0.04), color="#2A1E1A")  # open mouth
    return finish("zombie_runner", "Runner", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": ZOMBIE_TINT, "cloth": "#FFFFFF"}, "zombie")


@model(KIT)
def build_zombie_bloater():
    H = 1.75
    rig = Rig(H, hip_z=0.62, shoulder_z=1.38, neck_z=1.42, shoulder_x=0.4, hip_x=0.17)
    rags = c("#C8C0B0", CLOTH, "grime")
    t = MeshBuilder()
    t.sphere((0, 0.0, 1.0), (0.58, 0.46, 0.5), 16, 12, **ZOMBIE_SKIN)  # swollen belly
    t.sphere((0, 0.04, 1.32), (0.42, 0.34, 0.16), 12, 6, **ZOMBIE_SKIN)
    t.frustum((0, 0, 0.6), (0, 0, 0.78), 0.3, 0.42, 12, ry=0.8, **rags)
    torn_hem(t, Vector((0, 0, 0)), 0.31, 0.25, 0.6, "#C8C0B0", seed=3, teeth=12)
    rng = random.Random(8)
    for k in range(16):  # glowing pustules over the belly and back
        a = rng.uniform(0, 2 * math.pi)
        z = rng.uniform(0.75, 1.3)
        rr = math.sqrt(max(0.05, 1 - ((z - 1.0) / 0.5) ** 2))
        p = Vector((math.cos(a) * 0.58 * rr, math.sin(a) * 0.46 * rr, z))
        t.sphere(p, rng.uniform(0.035, 0.06), 8, 5, color="#9BFF5A", part=EMIT)
    tl = leg(rig, 1, 0.12, 0.09, rags, c("#5A4A40"), shoe_len=0.3, bare=True, skin=ZOMBIE_SKIN)
    tr = leg(rig, -1, 0.12, 0.09, rags, c("#5A4A40"), shoe_len=0.3, bare=True, skin=ZOMBIE_SKIN)
    al, _ = arm(rig, 1, 0.62, 0.08, 0.065, 0.07, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.12)
    ar, _ = arm(rig, -1, 0.62, 0.08, 0.065, 0.07, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.12)
    h, hc = head(rig, 0.1, 0.11, 0.12, ZOMBIE_SKIN, None, glow_eyes=True, mouth="#3A2A24", neck_r=0.1, neck_len=0.04)
    h.sphere(hc + Vector((0.06, -0.06, 0.1)), 0.03, 6, 4, color="#9BFF5A", part=EMIT)
    return finish("zombie_bloater", "Bloater", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": ZOMBIE_TINT, "cloth": "#FFFFFF", "explodes": True}, "zombie")


@model(KIT)
def build_zombie_brute():
    H = 2.6
    lean = 0.25
    rig = Rig(H, hip_z=1.12, shoulder_z=2.15, neck_z=2.2, shoulder_x=0.52, hip_x=0.17, lean=lean)
    overalls = c("#A8B4C0", CLOTH, "fabric")
    shirt = c("#D0C6B4", CLOTH)
    boot = c("#4A3C32")
    t = MeshBuilder()
    t.frustum((0, 0, 1.06), (0, 0, 1.4), 0.3, 0.32, 12, ry=0.7, **overalls)
    t.frustum((0, 0, 1.36), (0, -lean * 0.8, 2.1), 0.33, 0.5, 14, ry=0.62, **shirt)
    t.frustum((0, -lean * 0.8, 2.05), (0, -lean, 2.26), 0.5, 0.2, 14, ry=0.6, **shirt)
    t.box((0, -0.2, 1.62), (0.42, 0.06, 0.5), **overalls)  # bib
    for s in (1, -1):
        t.beam((s * 0.18, -0.21, 1.85), (s * 0.3, -lean * 0.9, 2.18), 0.07, 0.02, **overalls)
        t.cylinder((s * 0.18, -0.235, 1.84), 0.03, 0.02, "y", 8, color=PAL["chrome"])
    t.sphere((0, -lean * 0.6, 2.1), (0.36, 0.25, 0.14), 10, 6, **ZOMBIE_SKIN)  # bulging traps
    torn_hem(t, Vector((0, -0.05, 0)), 0.34, 0.24, 1.4, "#D0C6B4", seed=6, teeth=12)
    tl = leg(rig, 1, 0.15, 0.11, overalls, boot, shoe_len=0.4, shoe_h=0.14)
    tr = leg(rig, -1, 0.15, 0.11, overalls, boot, shoe_len=0.4, shoe_h=0.14)
    al, _ = arm(rig, 1, 1.15, 0.15, 0.13, 0.17, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.1)
    ar, _ = arm(rig, -1, 1.15, 0.15, 0.13, 0.17, ZOMBIE_SKIN, ZOMBIE_SKIN, ZOMBIE_SKIN, sleeve_len=0.0, splay=0.1)
    h, hc = head(rig, 0.16, 0.17, 0.18, ZOMBIE_SKIN, None, glow_eyes=True, mouth="#3A2A24", neck_r=0.15, neck_len=0.05)
    h.box(hc + Vector((0, -0.135, 0.11)), (0.28, 0.06, 0.05), **ZOMBIE_SKIN)  # heavy brow
    return finish("zombie_brute", "Brute", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": ZOMBIE_TINT, "cloth": "#FFFFFF"}, "zombie")


# ---------------------------------------------------------------------------
# Rust Saints rider


@model(KIT)
def build_gang_rider():
    H = 1.8
    rig = Rig(H, hip_z=0.88, shoulder_z=1.42, neck_z=1.45, shoulder_x=0.25, hip_x=0.1)
    skin = c(PAL["skin_light"], SKIN)
    vest = c(PAL["leather_dark"], CLOTH)
    shirt = c("#3A3A40", CLOTH, "fabric")
    jeans = c(PAL["denim"], CLOTH, "fabric")
    boots = c(PAL["black"])
    rust = PAL["rust_orange"]
    t = MeshBuilder()
    t.frustum((0, 0, 0.84), (0, 0, 1.0), 0.17, 0.165, 12, ry=0.72, **jeans)
    t.box((0, 0, 1.0), (0.34, 0.25, 0.05), color=PAL["black"])
    t.frustum((0, 0, 0.97), (0, 0, 1.42), 0.2, 0.24, 12, ry=0.64, **shirt)
    for s in (1, -1):
        t.frustum((s * 0.11, 0.0, 0.98), (s * 0.13, 0.0, 1.43), 0.11, 0.12, 10, ry=1.3, **vest)
    t.frustum((0, 0, 1.38), (0, 0, 1.47), 0.23, 0.12, 12, ry=0.6, **shirt)
    # Rust Saints back patch: crossed wrenches on rust orange
    t.box((0, 0.165, 1.2), (0.26, 0.02, 0.24), color=rust)
    t.beam((-0.09, 0.18, 1.12), (0.09, 0.18, 1.28), 0.03, 0.01, color=PAL["white"])
    t.beam((0.09, 0.18, 1.12), (-0.09, 0.18, 1.28), 0.03, 0.01, color=PAL["white"])
    tl = leg(rig, 1, 0.088, 0.068, jeans, boots, shoe_h=0.12)
    tr = leg(rig, -1, 0.088, 0.068, jeans, boots, shoe_h=0.12)
    al, _ = arm(rig, 1, 0.66, 0.068, 0.054, 0.068, shirt, skin, c(PAL["black"]), sleeve_len=0.45)
    ar, _ = arm(rig, -1, 0.66, 0.068, 0.054, 0.068, shirt, skin, c(PAL["black"]), sleeve_len=0.45)
    # spiked shoulder pad on the left arm
    sp = rig.shoulder_l
    al.sphere(sp + Vector((0.02, 0, 0.03)), (0.11, 0.11, 0.07), 10, 6, color=PAL["steel"], cell="rust")
    for a in range(5):
        ang = -0.9 + a * 0.45
        base = sp + Vector((0.04 + math.cos(ang) * 0.04, math.sin(ang) * 0.06, 0.08))
        al.frustum(base, base + Vector((0.03, math.sin(ang) * 0.03, 0.09)), 0.022, 0.0, 6, caps=False, color=PAL["chrome"])
    h, hc = head(rig, 0.13, 0.14, 0.155, skin, None, brow=PAL["hair_brown"])
    # bandana over the lower face, goggles on the forehead, shaved sides + mohawk
    h.sphere(hc + Vector((0, -0.035, -0.08)), (0.128, 0.115, 0.08), 12, 6, color=rust)
    h.frustum(hc + Vector((0, -0.11, -0.12)), hc + Vector((0, -0.16, -0.2)), 0.07, 0.0, 6, caps=False, color=rust)
    h.sphere(hc + Vector((0, 0.01, 0.075)), (0.124, 0.13, 0.08), 12, 6, color="#3A2A20")
    for k in range(5):
        h.frustum(hc + Vector((0, -0.09 + k * 0.05, 0.14)), hc + Vector((0, -0.1 + k * 0.05, 0.22)), 0.03, 0.0, 6, caps=False,
                  color=rust)
    for s in (1, -1):
        h.cylinder(hc + Vector((s * 0.05, -0.12, 0.09)), 0.035, 0.03, "y", 10, smooth=False, color=PAL["glass"], part=GLASS)
        h.cylinder(hc + Vector((s * 0.05, -0.115, 0.09)), 0.042, 0.03, "y", 10, smooth=False, color=PAL["chrome"])
    h.lathe([(0.127, 0.07), (0.131, 0.08), (0.131, 0.1), (0.127, 0.11)], center=hc, axis="z", segments=14, smooth=False, caps=False,
            color=PAL["black"])
    return finish("gang_rider", "Rust Saints Rider", rig, {"Torso": t, "Head": h, "Arm.L": al, "Arm.R": ar, "Leg.L": tl, "Leg.R": tr},
                  {"skin": "#FFFFFF", "cloth": "#FFFFFF", "gang": "Rust Saints"}, "gang")
