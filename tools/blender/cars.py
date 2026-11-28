"""Vehicles: the nine fictional brands, the Rust Saints gang, the boss tow
rig, a semi trailer and a burnt-out wreck.

Most cars come out of :func:`build_car`, which takes a side profile of the
lower body, a greenhouse (cabin) profile, and a few rectangles for the hood,
doors, bumper and lights, and produces every node in the contract:

    Body, Wheel.FL/FR/RL/RR, Hood(.Damaged), Windshield(.Cracked),
    Door.L/R(.Damaged), Bumper.F(.Damaged), Light.Head, Light.Tail,
    Front, Attach.*

Profiles are drawn in Blender's side view: y runs front (-) to rear (+), z
up. The model's left is +X (the driver's side).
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

KIT = "cars"
BASE = K.PART_BASE
PAINT = K.PART_PAINT
EMIT = K.PART_EMISSIVE
GLASS = K.PART_GLASS

PAINT_ATTR = dict(color=PAL["paint_base"], part=PAINT)
GLASS_ATTR = dict(color=PAL["glass"], part=GLASS)
UNDER_ATTR = dict(color=PAL["black"], part=BASE, cell="grime")
CHROME = dict(color=PAL["chrome"], part=BASE)
BLACK = dict(color=PAL["black"], part=BASE)
TYRE = dict(color=PAL["tyre"], part=BASE)

# ---------------------------------------------------------------------------
# Profile helpers


def arch(cy, r, bottom_z, axle_z, segs=8):
    """Wheel-arch notch points, front to rear, over the top of the wheel."""
    dz = axle_z - bottom_z
    if dz >= r:
        return []
    half = math.sqrt(r * r - dz * dz)
    a0 = math.atan2(-dz, -half)  # left crossing, upper or lower left quadrant
    if a0 < 0:
        a0 += 2 * math.pi
    a1 = math.atan2(-dz, half)  # right crossing; the sweep a0 -> a1 passes over the top
    return [(cy + r * math.cos(a0 + (a1 - a0) * k / segs), axle_z + r * math.sin(a0 + (a1 - a0) * k / segs)) for k in range(segs + 1)]


def outline(bottom_z, front_y, rear_y, arches, upper):
    """Closed lower-body outline: the bottom (with arch notches) from front
    to rear, then ``upper`` from the rear bottom corner over the top to the
    front."""
    pts = [(front_y, bottom_z)]
    for cy, r, axle_z in sorted(arches):
        pts += arch(cy, r, bottom_z, axle_z)
    pts.append((rear_y, bottom_z))
    pts += upper
    return pts


def _edges(poly):
    n = len(poly)
    for i in range(n):
        yield poly[i], poly[(i + 1) % n]


def top_z(poly, y):
    best = None
    for (y0, z0), (y1, z1) in _edges(poly):
        if (y0 - y) * (y1 - y) <= 0 and y0 != y1:
            t = (y - y0) / (y1 - y0)
            z = z0 + (z1 - z0) * t
            best = z if best is None else max(best, z)
    return best if best is not None else 0.0


def front_y(poly, z):
    best = None
    for (y0, z0), (y1, z1) in _edges(poly):
        if (z0 - z) * (z1 - z) <= 0 and z0 != z1:
            t = (z - z0) / (z1 - z0)
            y = y0 + (y1 - y0) * t
            best = y if best is None else min(best, y)
    return best


def rear_y(poly, z):
    best = None
    for (y0, z0), (y1, z1) in _edges(poly):
        if (z0 - z) * (z1 - z) <= 0 and z0 != z1:
            t = (z - z0) / (z1 - z0)
            y = y0 + (y1 - y0) * t
            best = y if best is None else max(best, y)
    return best


def classify_lower(poly, paint=None, under=None):
    """Edge attributes: anything facing down is dark underbody."""
    paint = paint or PAINT_ATTR
    under = under or UNDER_ATTR
    out = []
    for (y0, z0), (y1, z1) in _edges(poly):
        dy = y1 - y0
        dz = z1 - z0
        ln = math.hypot(dy, dz) or 1
        nz = -dy / ln  # outward normal z for a CCW outline is (dz, -dy)
        out.append(dict(under) if nz < -0.6 else dict(paint))
    return out


def classify_greenhouse(poly, paint=None, glass=None, roof_glass=False):
    paint = paint or PAINT_ATTR
    glass = glass or GLASS_ATTR
    out = []
    for (y0, z0), (y1, z1) in _edges(poly):
        dy = y1 - y0
        dz = z1 - z0
        ln = math.hypot(dy, dz) or 1
        nz = -dy / ln
        if nz > 0.86 and not roof_glass:
            out.append(dict(paint))
        elif nz < -0.6:
            out.append(dict(paint))
        else:
            out.append(dict(glass))
    return out


# ---------------------------------------------------------------------------
# Wheels


def wheel_builder(r, w, style="muscle", rim_color=None):
    """A wheel centred on the origin, axle along X, outer face toward +X."""
    b = MeshBuilder()
    hw = w / 2
    r_in = r * 0.62
    # sidewalls (flat) and tread band
    b.lathe([(r_in, -hw), (r * 0.9, -hw), (r * 0.98, -hw * 0.8)], axis="x", segments=16, smooth=True, caps=False, **TYRE)
    b.lathe([(r * 0.98, hw * 0.8), (r * 0.9, hw), (r_in, hw)], axis="x", segments=16, smooth=True, caps=False, **TYRE)
    b.lathe([(r * 0.98, -hw * 0.8), (r, -hw * 0.5), (r, hw * 0.5), (r * 0.98, hw * 0.8)], axis="x", segments=16, smooth=True,
            caps=False, color=PAL["tyre"], cell="tread")
    b.cylinder((-hw * 0.1, 0, 0), r_in, w * 0.8, "x", 16, smooth=False, color=PAL["black"])  # inner barrel
    rim_c = rim_color or {"muscle": PAL["chrome"], "race": PAL["black"], "truck": PAL["steel"], "whitewall": PAL["chrome"],
                          "offroad": PAL["gunmetal"], "ev": "#C9D2D8", "steel": PAL["black"], "bike": PAL["chrome"]}.get(style, PAL["chrome"])
    face_x = hw * 0.75
    if style == "whitewall":
        b.lathe([(r * 0.86, hw + 0.002), (r * 0.66, hw + 0.002)], axis="x", segments=16, smooth=False, caps=False, color=PAL["white"])
        b.frustum((face_x, 0, 0), (hw + 0.03, 0, 0), r * 0.6, r * 0.42, 16, smooth=False, color=rim_c)
        b.frustum((hw + 0.03, 0, 0), (hw + 0.06, 0, 0), r * 0.18, r * 0.08, 10, smooth=False, color=rim_c)
    elif style == "race":
        b.cylinder((face_x, 0, 0), r_in * 0.98, 0.02, "x", 16, smooth=False, color=rim_c)
        for k in range(10):
            a = 2 * math.pi * k / 10
            b.beam((face_x + 0.015, 0, 0), (face_x + 0.015, math.cos(a) * r_in * 0.95, math.sin(a) * r_in * 0.95), 0.03, 0.02,
                   color=PAL["gunmetal"])
        b.cylinder((face_x + 0.03, 0, 0), r * 0.12, 0.05, "x", 6, smooth=False, color=PAL["mustard"])
    elif style == "offroad":
        b.cylinder((face_x, 0, 0), r_in * 0.98, 0.03, "x", 12, smooth=False, color=rim_c)
        for k in range(6):
            a = 2 * math.pi * k / 6
            b.cylinder((face_x + 0.02, math.cos(a) * r_in * 0.6, math.sin(a) * r_in * 0.6), 0.035, 0.03, "x", 6, smooth=False,
                       color=PAL["steel"])
        # chunky tread blocks
        for k in range(14):
            a = 2 * math.pi * (k + 0.5) / 14
            for side in (-1, 1):
                c = Vector((side * hw * 0.42, math.cos(a) * r, math.sin(a) * r))
                blk = MeshBuilder()
                blk.box((0, 0, 0), (hw * 0.75, 0.1, 0.05), color=PAL["rubber"])
                b.merge(blk, Matrix.Translation(c) @ Matrix.Rotation(a + math.pi / 2, 4, "X"))
    elif style == "ev":
        b.frustum((face_x, 0, 0), (hw + 0.012, 0, 0), r_in * 0.98, r_in * 0.9, 16, smooth=False, color=rim_c)
        for k in range(5):
            a = 2 * math.pi * k / 5
            b.beam((hw + 0.014, math.cos(a) * r_in * 0.25, math.sin(a) * r_in * 0.25),
                   (hw + 0.014, math.cos(a + 0.4) * r_in * 0.85, math.sin(a + 0.4) * r_in * 0.85), 0.035, 0.01, color=PAL["turquoise"])
    elif style in ("truck", "steel"):
        b.frustum((face_x, 0, 0), (hw + 0.02, 0, 0), r_in * 0.98, r_in * 0.55, 14, smooth=False, color=rim_c)
        for k in range(8):
            a = 2 * math.pi * k / 8
            b.cylinder((hw + 0.025, math.cos(a) * r_in * 0.4, math.sin(a) * r_in * 0.4), 0.02, 0.02, "x", 6, smooth=False,
                       color=PAL["chrome"])
        b.cylinder((hw + 0.03, 0, 0), r_in * 0.22, 0.04, "x", 10, smooth=False, color=PAL["chrome"])
    elif style == "bike":
        b.cylinder((0, 0, 0), r_in * 0.25, w * 1.3, "x", 10, smooth=False, color=PAL["chrome"])
        for k in range(16):
            a = 2 * math.pi * k / 16
            b.beam((0, 0, 0), (0, math.cos(a) * r_in, math.sin(a) * r_in), 0.008, color=PAL["chrome"])
    else:  # muscle: chrome slotted mag
        b.cylinder((face_x, 0, 0), r_in * 0.98, 0.02, "x", 16, smooth=False, color=PAL["gunmetal"])
        for k in range(5):
            a = 2 * math.pi * k / 5
            p = Vector((face_x + 0.015, math.cos(a) * r_in * 0.55, math.sin(a) * r_in * 0.55))
            sp = MeshBuilder()
            sp.box((0, 0, 0), (0.02, r_in * 0.75, r_in * 0.3), color=PAL["chrome"])
            b.merge(sp, Matrix.Translation(p) @ Matrix.Rotation(a, 4, "X"))
        b.lathe([(r_in * 0.98, face_x + 0.005), (r_in * 0.86, face_x + 0.03)], axis="x", segments=16, smooth=False, caps=False,
                color=PAL["chrome"])
        b.cylinder((face_x + 0.03, 0, 0), r * 0.13, 0.04, "x", 8, smooth=False, color=PAL["chrome"])
    return b


def add_wheel(name, hub, r, w, style, side, rim_color=None):
    """``side`` +1 for a left wheel (outer face +X), -1 for a right wheel."""
    b = wheel_builder(r, w, style, rim_color)
    m = Matrix.Translation(Vector(hub))
    if side < 0:
        m = m @ Matrix.Diagonal((-1, 1, 1, 1))
    out = MeshBuilder()
    out.merge(b, m)
    return out.to_object(name, origin=hub)


# ---------------------------------------------------------------------------
# Damage


def crumple(b, seed, amount, axis, centre, front=None, front_axis=None, front_sign=-1):
    """Dent a builder: a soft dent at ``centre`` pushed along -axis, random
    jitter, and (optionally) buckling near a front edge."""
    rng = random.Random(seed)
    ax = Vector(axis).normalized()
    c = Vector(centre)
    cache = {}

    def f(v):
        key = (round(v.x, 3), round(v.y, 3), round(v.z, 3))
        if key in cache:
            return cache[key]
        d = (v - c)
        d -= ax * d.dot(ax)
        dent = -amount * math.exp(-d.length_squared / 0.12)
        out = v + ax * dent
        if front is not None:
            t = max(0.0, 1.0 - abs(v[front_axis] - front) / 0.45)
            out += ax * (amount * 1.4 * t * (0.6 + 0.4 * math.sin(v.x * 9.0 + seed)))
        out += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount * 0.12
        cache[key] = out
        return out

    b.deform(f)
    return b


def scuff(b, seed, rate=0.14, scratch_color=PAL["steel"]):
    """Darken paint and turn some faces into bare scratched metal."""
    rng = random.Random(seed)

    def f(face):
        if face.part == PAINT:
            if rng.random() < rate:
                face.part = BASE
                face.color = K.hex_rgb(scratch_color)
                face.cell = "rust"
            else:
                face.color = tuple(min(1.0, x * 0.8) for x in face.color[:3]) + (1.0,)
                face.cell = "grime"
        elif face.part == BASE and face.cell == "flat":
            face.cell = "rust"

    b.recolor(f)
    return b


# ---------------------------------------------------------------------------
# Generic car


class Ctx:
    """What build_car learned about the car, for extras and attach points."""

    def __init__(self, **kw):
        self.__dict__.update(kw)


def hood_builder(lower, hw, y0, y1, stripes=None, extra=None, nx_extra=4, ny=6, lift=0.02, thick=0.035):
    """Hood skin following the lower body's top edge between y0 and y1."""
    xs = sorted(set([-hw, hw] + [x for band in (stripes or []) for x in band] + [-hw + 2 * hw * k / nx_extra for k in range(1, nx_extra)]))
    ys = [y0 + (y1 - y0) * k / ny for k in range(ny + 1)]

    def attr(i, j, u, v):
        if stripes:
            for a, c in stripes:
                if a <= u <= c:
                    return dict(color=PAL["white"], part=BASE)
        return None

    b = MeshBuilder()
    b.heightfield_slab(xs, ys, lambda x, y: top_z(lower, y) + lift, thick, attr_fn=attr, **PAINT_ATTR)
    if extra:
        extra(b)
    return b


def door_builder(side, x_plane, y0, y1, z0, z1, extra=None, nu=5, nv=3):
    """Door skin on the side plane x = side * x_plane."""
    us = [y0 + (y1 - y0) * k / nu for k in range(nu + 1)]
    vs = [z0 + (z1 - z0) * k / nv for k in range(nv + 1)]
    local = MeshBuilder()
    local.heightfield_slab(us, vs, lambda u, v: 0.0, 0.04, **PAINT_ATTR)
    # handle near the rear top
    local.box((y1 - 0.18, z1 - 0.12, 0.015), (0.16, 0.04, 0.03), color=PAL["chrome"])
    if extra:
        extra(local, side)
    # local (u = y, v = z, w = out) -> model
    m = Matrix(((0, 0, side, side * x_plane), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    out = MeshBuilder()
    out.merge(local, m)
    return out


def windshield_builder(a, b_, hw_a, hw_b, lift=0.012, cracked=False, seed=0):
    """Glass panel on the edge from a=(y, z) (base) to b=(y, z) (top)."""
    A = Vector((0, a[0], a[1]))
    B = Vector((0, b_[0], b_[1]))
    d = B - A
    L = d.length
    v = d.normalized()
    n = Vector((0, -d.z, d.y)).normalized()
    if n.y > 0:
        n = -n
    local = MeshBuilder()
    us = [-1.0, -0.5, 0.0, 0.5, 1.0]
    vs = [0.0, 0.5, 1.0]
    glass = dict(GLASS_ATTR)
    if cracked:
        glass["color"] = "#4A6470"
    local.heightfield_slab(us, vs, lambda u, vv: 0.0, 0.02, **glass)
    if cracked:
        rng = random.Random(seed)
        ic = Vector((0.35, 0.45, 0.0))
        for k in range(9):
            ang = 2 * math.pi * k / 9 + rng.uniform(-0.2, 0.2)
            ln = rng.uniform(0.35, 0.8)
            p0 = ic
            pts = [p0]
            for s in range(3):
                p = pts[-1] + Vector((math.cos(ang) * ln / 3 * 1.6, math.sin(ang) * ln / 3, 0)) + Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 0))
                p.x = max(-0.94, min(0.94, p.x))
                p.y = max(0.05, min(0.95, p.y))
                pts.append(p)
            for s in range(len(pts) - 1):
                local.beam(pts[s] + Vector((0, 0, 0.004)), pts[s + 1] + Vector((0, 0, 0.004)), 0.012, 0.004, up=(0, 0, 1),
                           color=PAL["white"], part=BASE)
        for ring in (0.12, 0.26):
            ring_pts = [ic + Vector((math.cos(t) * ring * 1.6, math.sin(t) * ring, 0.004)) for t in [2 * math.pi * k / 10 for k in range(11)]]
            for q in ring_pts:
                q.x = max(-0.94, min(0.94, q.x))
                q.y = max(0.05, min(0.95, q.y))
            for s in range(10):
                if rng.random() < 0.75:
                    local.beam(ring_pts[s], ring_pts[s + 1], 0.01, 0.004, up=(0, 0, 1), color=PAL["white"], part=BASE)

    def place(p):
        # u in [-1, 1] across, v in [0, 1] along, w out
        t = max(0.0, min(1.0, p.y))
        hw = hw_a + (hw_b - hw_a) * t
        return Vector((p.x * hw, 0, 0)) + A + v * (p.y * L) + n * (p.z + lift)

    local.deform(place)
    # the deform mapped (x, y, z) -> world; winding may be mirrored, fix by normals
    return local


def build_car(cfg):
    """Build every node of a standard car from a config dict and export it."""
    name = cfg["name"]
    lower = cfg["lower"]
    hw = cfg["hw"]
    ch = cfg.get("chamfer", 0.05)
    body = MeshBuilder()
    lower_attrs = cfg.get("lower_edges") or classify_lower(lower)
    body.extrude_profile(lower, hw, chamfer=ch, taper=cfg.get("lower_taper", 0.0), edge_attrs=lower_attrs,
                         cap_attrs=dict(PAINT_ATTR), **PAINT_ATTR)
    gh = cfg.get("greenhouse")
    gh_hw = cfg.get("gh_hw", hw * 0.78)
    gh_taper = cfg.get("gh_taper", 0.12)
    if gh:
        body.extrude_profile(gh, gh_hw, chamfer=cfg.get("gh_chamfer", 0.05), taper=gh_taper,
                             edge_attrs=cfg.get("gh_edges") or classify_greenhouse(gh, roof_glass=cfg.get("roof_glass", False)),
                             cap_attrs=dict(GLASS_ATTR), chamfer_attrs=dict(PAINT_ATTR), **PAINT_ATTR)
        # B pillar
        zs = [p[1] for p in gh]
        zmin, zmax = min(zs), max(zs)
        if cfg.get("b_pillar") is not None:
            by = cfg["b_pillar"]
            for side in (1, -1):
                z0 = zmin + 0.02
                z1 = zmax - 0.04
                x0 = gh_hw * (1 - gh_taper * (z0 - zmin) / (zmax - zmin))
                x1 = gh_hw * (1 - gh_taper * (z1 - zmin) / (zmax - zmin))
                body.beam((side * (x0 + 0.005), by, z0), (side * (x1 + 0.005), by, z1), 0.07, 0.03, up=(side, 0, 0), **PAINT_ATTR)
    ctx = Ctx(cfg=cfg, lower=lower, hw=hw, body=body, gh_hw=gh_hw)

    # rear bumper, part of the body
    rb = cfg.get("rear_bumper")
    if rb:
        body.box_minmax((-rb["hw"], rb["y0"], rb["z0"]), (rb["hw"], rb["y1"], rb["z1"]), bevel=0.02, **(rb.get("attrs") or CHROME))

    if cfg.get("body_extra"):
        cfg["body_extra"](body, ctx)
    body.to_object("Body")

    # hood
    h = cfg["hood"]
    hprof = h.get("profile", lower)
    hood_hw = h.get("hw", hw - ch - 0.04)
    hb = hood_builder(hprof, hood_hw, h["y0"], h["y1"], stripes=h.get("stripes"), extra=h.get("extra"),
                      lift=h.get("lift", 0.02))
    hb.to_object("Hood")
    hd = hood_builder(hprof, hood_hw, h["y0"], h["y1"], stripes=h.get("stripes"), extra=h.get("extra"),
                      lift=h.get("lift", 0.02), ny=8, nx_extra=6)
    hc = Vector((0, h["y0"] + (h["y1"] - h["y0"]) * 0.45, top_z(hprof, h["y0"] + (h["y1"] - h["y0"]) * 0.45)))
    crumple(hd, 11, 0.07, (0, 0, 1), hc, front=h["y0"], front_axis=1)
    hd.deform(lambda v: v + Vector((0, 0, 0.06 * max(0.0, 1 - (v.y - h["y0"]) / max(0.4, h["y1"] - h["y0"])))))
    scuff(hd, 12)
    hd.to_object("Hood.Damaged")

    # doors
    d = cfg["doors"]
    xpl = d.get("x", hw + 0.01)
    for side, tag in ((1, "L"), (-1, "R")):
        db = door_builder(side, xpl, d["y0"], d["y1"], d["z0"], d["z1"], extra=d.get("extra"))
        db.to_object("Door." + tag)
        dd = door_builder(side, xpl, d["y0"], d["y1"], d["z0"], d["z1"], extra=d.get("extra"), nu=7, nv=4)
        crumple(dd, 20 + side, 0.06, (side, 0, 0), (side * xpl, (d["y0"] + d["y1"]) / 2 + 0.15 * side, (d["z0"] + d["z1"]) / 2))
        scuff(dd, 21 + side)
        dd.to_object("Door.%s.Damaged" % tag)

    # windshield
    w = cfg["windshield"]
    ws = windshield_builder(w["a"], w["b"], w["hw_a"], w["hw_b"], lift=w.get("lift", 0.012))
    ws.to_object("Windshield")
    wc = windshield_builder(w["a"], w["b"], w["hw_a"], w["hw_b"], lift=w.get("lift", 0.012), cracked=True, seed=5)
    wc.to_object("Windshield.Cracked")

    # front bumper + grille
    fb = cfg["bumper"]

    def bumper(damaged=False):
        bb = MeshBuilder()
        bb.box_minmax((-fb["hw"], fb["y0"], fb["z0"]), (fb["hw"], fb["y1"], fb["z1"]), bevel=fb.get("bevel", 0.03), **(fb.get("attrs") or CHROME))
        g = fb.get("grille")
        if g:
            bb.box_minmax((-g["hw"], g["y0"], g["z0"]), (g["hw"], g["y1"], g["z1"]), color=g.get("color", PAL["black"]), cell=g.get("cell", "corrugated"),
                          tile=g.get("tile"))
        if fb.get("extra"):
            fb["extra"](bb)
        if damaged:
            c = Vector((fb["hw"] * 0.4, fb["y0"], (fb["z0"] + fb["z1"]) / 2))
            crumple(bb, 31, 0.08, (0, -1, 0), c)
            bb.deform(lambda v: v + Vector((0, 0.07 * max(0.0, v.x / max(fb["hw"], 0.01)), -0.03 * max(0.0, v.x / max(fb["hw"], 0.01)))))
            scuff(bb, 32, rate=0.35)
        return bb

    bumper().to_object("Bumper.F")
    bumper(True).to_object("Bumper.F.Damaged")

    # lights
    lh = MeshBuilder()
    head_pts = []
    for L in cfg["headlights"]:
        yy = L["y"]
        if L.get("shape", "round") == "round":
            lh.cylinder((L["x"], yy, L["z"]), L["r"], 0.06, "y", 14, smooth=False, color=PAL["head_lamp"], part=EMIT)
        else:
            lh.box((L["x"], yy, L["z"]), (L["w"], 0.06, L["h"]), color=L.get("color", PAL["head_lamp"]), part=EMIT)
        head_pts.append(Vector((L["x"], yy - 0.03, L["z"])))
    lh.to_object("Light.Head")
    lt = MeshBuilder()
    for L in cfg["taillights"]:
        if L.get("shape", "rect") == "round":
            lt.cylinder((L["x"], L["y"], L["z"]), L["r"], 0.06, "y", 12, smooth=False, color=PAL["tail_lamp"], part=EMIT)
        else:
            lt.box((L["x"], L["y"], L["z"]), (L["w"], 0.06, L["h"]), color=PAL["tail_lamp"], part=EMIT)
    lt.to_object("Light.Tail")

    # wheels
    wh = cfg["wheels"]
    r_f = wh["r"]
    r_r = wh.get("r_rear", r_f)
    tf = wh["track"] / 2
    tr = wh.get("track_rear", wh["track"]) / 2
    style = wh.get("style", "muscle")
    rim = wh.get("rim")
    add_wheel("Wheel.FL", (tf, wh["front_y"], r_f), r_f, wh["w"], style, 1, rim)
    add_wheel("Wheel.FR", (-tf, wh["front_y"], r_f), r_f, wh["w"], style, -1, rim)
    add_wheel("Wheel.RL", (tr, wh["rear_y"], r_r), r_r, wh.get("w_rear", wh["w"]), style, 1, rim)
    add_wheel("Wheel.RR", (-tr, wh["rear_y"], r_r), r_r, wh.get("w_rear", wh["w"]), style, -1, rim)
    extra_wheels = []
    if wh.get("rear2_y") is not None:
        add_wheel("Wheel.RL2", (tr, wh["rear2_y"], r_r), r_r, wh.get("w_rear", wh["w"]), style, 1, rim)
        add_wheel("Wheel.RR2", (-tr, wh["rear2_y"], r_r), r_r, wh.get("w_rear", wh["w"]), style, -1, rim)
        extra_wheels = ["Wheel.RL2", "Wheel.RR2"]

    if cfg.get("roof"):
        cfg["roof"](ctx).to_object("Roof")
    if cfg.get("pre_export"):
        cfg["pre_export"](ctx)

    # empties
    a = default_attach(cfg, ctx, head_pts)
    a.update(cfg.get("attach", {}))
    for k, v in a.items():
        K.add_empty(k, v)

    rear_axle = wh["rear_y"] if wh.get("rear2_y") is None else (wh["rear_y"] + wh["rear2_y"]) / 2
    extra = {
        "kind": cfg.get("kind", "car"),
        "brand": cfg["brand"],
        "paint": cfg["paint"],
        "wheel_radius": round(r_f, 3),
        "wheel_radius_rear": round(r_r, 3),
        "wheelbase": round(rear_axle - wh["front_y"], 3),
        "track": round(wh["track"], 3),
        "wheels": 4 + len(extra_wheels),
    }
    if extra_wheels:
        extra["extra_wheels"] = extra_wheels
    if cfg.get("manifest"):
        extra.update(cfg["manifest"])
    return K.export_model(name, KIT, display_name=cfg["display"], extra=extra)


def default_attach(cfg, ctx, head_pts):
    lower = cfg["lower"]
    hw = cfg["hw"]
    fb = cfg["bumper"]
    h = cfg["hood"]
    d = cfg["doors"]
    zs = [p[1] for p in lower]
    ys = [p[0] for p in lower]
    gh = cfg.get("greenhouse")
    if gh:
        roof_z = max(p[1] for p in gh)
        roof_pts = [p for p in gh if p[1] > roof_z - 0.05]
        roof_y = sum(p[0] for p in roof_pts) / len(roof_pts)
        cab_y = (min(p[0] for p in gh) + max(p[0] for p in gh)) / 2
        belt = min(p[1] for p in gh)
    else:
        roof_z = max(zs)
        roof_y = cfg.get("roof_y", 0.0)
        cab_y = roof_y
        belt = roof_z - 0.5
    g = fb.get("grille") or fb
    hood_y = (h["y0"] + h["y1"]) / 2
    rb = cfg.get("rear_bumper")
    rear_z = (rb["z0"] + rb["z1"]) / 2 if rb else (min(zs) + 0.3)
    rear_y_v = max(ys) + (0.04 if not rb else 0.0)
    if rb:
        rear_y_v = max(rear_y_v, rb["y1"])
    hl = [p for p in head_pts if p.x > 0] or head_pts
    hr = [p for p in head_pts if p.x < 0] or head_pts
    hlc = sum(hl, Vector()) / len(hl)
    hrc = sum(hr, Vector()) / len(hr)
    seat_y = cfg.get("seat_y", (d["y0"] + d["y1"]) / 2 + 0.1)
    seat_z = cfg.get("seat_z", 0.45)
    seat_x = cfg.get("seat_x", 0.38)
    return {
        "Front": (0.0, fb["y0"], (fb["z0"] + fb["z1"]) / 2),
        "Attach.Ram": (0.0, fb["y0"] - 0.01, (fb["z0"] + fb["z1"]) / 2),
        "Attach.Grille": (0.0, g["y0"], (g["z0"] + g["z1"]) / 2),
        "Attach.Hood": (0.0, hood_y, top_z(h.get("profile", lower), hood_y) + 0.055),
        "Attach.Roof": (0.0, roof_y, roof_z),
        "Attach.ArmorL": (hw + 0.03, (d["y0"] + d["y1"]) / 2, (d["z0"] + d["z1"]) / 2),
        "Attach.ArmorR": (-hw - 0.03, (d["y0"] + d["y1"]) / 2, (d["z0"] + d["z1"]) / 2),
        "Attach.Rear": (0.0, rear_y_v, rear_z),
        "Attach.Cabin": (0.0, cab_y, (belt + roof_z) / 2),
        "Attach.Seat.Driver": (seat_x, seat_y, seat_z),
        "Attach.Seat.Passenger": (-seat_x, seat_y, seat_z),
        "Attach.Headlight.L": tuple(hlc),
        "Attach.Headlight.R": tuple(hrc),
        "Attach.Exhaust": cfg.get("exhaust", (0.45, rear_y_v, 0.25)),
    }


def mirrors(body, x, y, z, color=None):
    for s in (1, -1):
        body.beam((s * (x - 0.04), y, z - 0.04), (s * (x + 0.04), y + 0.02, z + 0.02), 0.03, color=PAL["chrome"])
        body.box((s * (x + 0.07), y + 0.02, z + 0.04), (0.08, 0.05, 0.08), bevel=0.01, **(color or PAINT_ATTR))


# ---------------------------------------------------------------------------
# Vance Stallion GT: Cal's own muscle coupe


@model(KIT)
def build_vance_stallion_gt():
    """Cal's own car: a classic late-60s muscle coupe in plain cherry red with no stripes, armoured by
    hand: welded steel window grilles on all four sides (windscreen, both side windows, the fastback
    rear glass), a tube push bar, one guard over the whole grille, two riveted straps on the hood, and a
    roof rack carrying two yellow diesel cans standing upright, a rolled tent and a duffel bag. The parts follow tools/prompts/stallion.py,
    the list every image prompt of this car uses."""
    fy, ry = -2.35, 2.35
    axle = 0.36
    lower = outline(0.2, -2.28, 2.28, [(-1.4, 0.45, axle), (1.4, 0.47, axle)], [
        (2.34, 0.28), (2.38, 0.6), (2.34, 0.84), (2.2, 0.9), (1.6, 0.93), (0.6, 0.95), (-0.6, 0.95), (-0.8, 0.93),
        (-1.7, 0.9), (-2.25, 0.86), (-2.36, 0.8), (-2.39, 0.58), (-2.35, 0.3)])
    gh = [(-0.62, 0.9), (1.72, 0.9), (0.5, 1.29), (-0.12, 1.3)]

    def scoop(b):
        y = -1.45
        z = top_z(lower, y) + 0.055
        b.box((0, y, z + 0.06), (0.56, 0.75, 0.12), taper=(0.85, 0.9), color=PAL["paint_base"], part=PAINT)
        b.box((0, y - 0.38, z + 0.06), (0.42, 0.02, 0.07), color=PAL["black"])
        # two riveted steel straps along the hood's side edges, from the windscreen to the nose
        strap = dict(color="#3A3C40", part=BASE)
        ys = [-2.2 + 1.5 * k / 8 for k in range(9)]
        for x in (0.8, -0.8):
            b.ribbon([(yy, top_z(lower, yy) + 0.055) for yy in ys], x - 0.05, x + 0.05, lift=0.008, **strap)
            for yy in ys[1:-1:2]:
                b.cylinder((x, yy, top_z(lower, yy) + 0.068), 0.014, 0.012, "z", 6, **strap)

    def body_extra(b, ctx):
        # side scoop on the rear fender, black rocker trim, dual exhaust
        for s in (1, -1):
            b.box((s * 0.955, 0.95, 0.62), (0.03, 0.42, 0.14), color=PAL["black"])
            b.box((s * 0.953, 0.0, 0.25), (0.03, 2.0, 0.06), color=PAL["black"])
        for x in (0.48, -0.48):
            b.cylinder((x, 2.36, 0.25), 0.045, 0.24, "y", 8, color=PAL["chrome"])
        mirrors(b, 0.95, -0.45, 0.98)
        # duck-tail spoiler lip
        b.box((0, 2.24, 0.93), (1.6, 0.18, 0.05), **PAINT_ATTR)
        # gas cap
        b.cylinder((0.955, 1.55, 0.78), 0.06, 0.02, "x", 10, color=PAL["chrome"])

        # Cal's armour: welded steel grilles over the glass on all four sides
        weld = dict(color="#3A3C40", part=BASE)

        def window_x(z):
            return 0.74 * (1 - 0.14 * (z - 0.9) / (1.3 - 0.9))

        def y_front(z):   # the A-pillar line, (-0.62, 0.9) to (-0.12, 1.3)
            return -0.62 + (z - 0.9) * (0.5 / 0.4)

        def y_rear(z):    # the fastback line, (1.72, 0.9) to (0.5, 1.29)
            return 0.5 + (1.29 - z) * (1.22 / 0.39)

        for s in (1, -1):
            for z in (0.98, 1.1, 1.21):
                b.beam((s * (window_x(z) + 0.025), y_front(z) + 0.05, z),
                       (s * (window_x(z) + 0.025), min(y_rear(z) - 0.05, 1.45), z), 0.018, **weld)
            for y in (-0.3, 0.05, 0.42, 0.8, 1.15):
                ztop = min(1.25, 0.9 + (y + 0.62) * 0.4 / 0.5 - 0.04) if y < -0.12 else min(1.25, 1.29 - (y - 0.5) * 0.39 / 1.22 - 0.04)
                if ztop < 1.0:
                    continue
                b.beam((s * (window_x(0.94) + 0.025), y, 0.94), (s * (window_x(ztop) + 0.025), y, ztop), 0.018, **weld)
        # windscreen: a wide weave to drive by, a hair proud of the glass
        ws_a, ws_b = (-0.6, 0.92), (-0.14, 1.29)
        dy, dz = ws_b[0] - ws_a[0], ws_b[1] - ws_a[1]
        ln = (dy * dy + dz * dz) ** 0.5
        off = (-dz / ln * 0.03, dy / ln * 0.03)
        for k in range(3):
            t = (k + 0.5) / 3
            w = 0.66 - 0.08 * t - 0.07
            b.beam((w, ws_a[0] + dy * t + off[0], ws_a[1] + dz * t + off[1]),
                   (-w, ws_a[0] + dy * t + off[0], ws_a[1] + dz * t + off[1]), 0.016, **weld)
        for x in (-0.45, 0.0, 0.45):
            b.beam((x, ws_a[0] + off[0] + 0.02, ws_a[1] + off[1] + 0.02),
                   (x, ws_b[0] + off[0] - 0.02, ws_b[1] + off[1] - 0.02), 0.016, **weld)
        # the fastback's rear glass
        ra, rb = (0.62, 1.25), (1.5, 0.97)
        dy, dz = rb[0] - ra[0], rb[1] - ra[1]
        ln = (dy * dy + dz * dz) ** 0.5
        off = (-dz / ln * 0.03 * -1, dy / ln * 0.03 * -1)
        off = (abs(off[0]), abs(off[1]))   # outward: back and up
        for k in range(4):
            t = (k + 0.5) / 4
            z = ra[1] + dz * t
            w = window_x(z) - 0.1
            b.beam((w, ra[0] + dy * t + off[0], z + off[1]), (-w, ra[0] + dy * t + off[0], z + off[1]), 0.018, **weld)
        for x in (-0.4, 0.0, 0.4):
            b.beam((x, ra[0] + off[0], ra[1] + off[1]), (x, rb[0] + off[0], rb[1] + off[1]), 0.018, **weld)
        # one welded grid guard over the whole grille, all four headlights behind it
        for z in (0.5, 0.58, 0.66, 0.74):
            b.beam((0.84, -2.48, z), (-0.84, -2.48, z), 0.014, **weld)
        for x in (0.84, 0.62, 0.4, 0.18, -0.18, -0.4, -0.62, -0.84):
            b.beam((x, -2.48, 0.5), (x, -2.48, 0.74), 0.014, **weld)
        # roof rack: a basket of a lower and an upper rail on four bolted feet, over most of the roof
        for sx in (1, -1):
            for z in (1.35, 1.44):
                b.beam((sx * 0.5, -0.2, z), (sx * 0.5, 0.62, z), 0.025, color=PAL["black"])
            for y in (-0.2, 0.21, 0.62):
                b.beam((sx * 0.5, y, 1.35), (sx * 0.5, y, 1.44), 0.02, color=PAL["black"])
            for y, zr in ((-0.16, 1.27), (0.58, 1.26)):
                b.beam((sx * 0.5, y, zr), (sx * 0.5, y, 1.35), 0.025, color=PAL["black"])
        for y in (-0.2, 0.62):
            for z in (1.35, 1.44):
                b.beam((0.5, y, z), (-0.5, y, z), 0.025, color=PAL["black"])
        for y in (0.03, 0.21, 0.39):
            b.beam((0.5, y, 1.35), (-0.5, y, 1.35), 0.025, color=PAL["black"])
        # exactly two yellow diesel cans standing upright one behind the other, broad faces to the sides,
        # each under one brown strap over its top and down both broad faces
        diesel, leather = "#D9A520", "#6B4A2B"
        for y in (0.03, 0.39):
            b.box((0, y, 1.6), (0.165, 0.34, 0.47), bevel=0.02, color=diesel)
            for dy in (-0.1, 0.0, 0.1):  # three handles across the top
                b.box((0, y + dy, 1.848), (0.06, 0.05, 0.03), color=diesel)
            b.cylinder((0, y + 0.13, 1.85), 0.026, 0.05, "z", 8, color=PAL["black"])  # spout cap, top rear corner
            for sx in (1, -1):
                b.box((sx * 0.087, y, 1.6), (0.008, 0.04, 0.47), color=leather)
                b.box((sx * 0.089, y, 1.62), (0.006, 0.05, 0.04), color=PAL["chrome"])  # buckle
            b.box((0, y, 1.838), (0.182, 0.04, 0.008), color=leather)
        # Cal's luggage beside the cans (the model's left, +X, is the driver's side):
        # a rolled olive tent with two pole ends on the passenger side, a tan duffel bag on the driver's side
        b.cylinder((-0.3, 0.21, 1.485), 0.11, 0.86, "y", 12, color="#5E6343", cell="fabric")
        for y in (0.0, 0.42):
            b.cylinder((-0.3, y, 1.485), 0.116, 0.04, "y", 12, color=leather)
        for dx, dz in ((0.03, 0.02), (-0.025, -0.01)):
            b.cylinder((-0.3 + dx, -0.25, 1.485 + dz), 0.012, 0.1, "y", 6, color="#8A8C8E")  # tent pole ends
        b.box((0.3, 0.21, 1.49), (0.26, 0.7, 0.24), bevel=0.06, color="#A88B62", cell="fabric")
        for y in (-0.12, 0.54):
            b.box((0.3, y, 1.49), (0.27, 0.06, 0.25), bevel=0.05, color=leather)  # end patches
        b.box((0.3, 0.21, 1.618), (0.08, 0.2, 0.02), color=leather)  # handles
        b.box((0.3, 0.21, 1.49), (0.272, 0.04, 0.252), color=leather)  # lashing strap

    def push_bar(bb):
        # welded tube push bar across the nose, in front of the chrome bumper
        for s in (1, -1):
            bb.beam((s * 0.4, -2.52, 0.26), (s * 0.4, -2.52, 0.8), 0.06, color=PAL["black"])
            bb.beam((s * 0.4, -2.52, 0.32), (s * 0.4, -2.38, 0.32), 0.05, color=PAL["black"])
        # one curved top tube joining the uprights, and one straight crossbar halfway down
        hoop = [(0.4, 0.8), (0.3, 0.86), (0.12, 0.89), (-0.12, 0.89), (-0.3, 0.86), (-0.4, 0.8)]
        for (x0, z0), (x1, z1) in zip(hoop, hoop[1:]):
            bb.beam((x0, -2.52, z0), (x1, -2.52, z1), 0.06, color=PAL["black"])
        bb.beam((0.46, -2.52, 0.56), (-0.46, -2.52, 0.56), 0.05, color=PAL["black"])

    return build_car(dict(
        name="vance_stallion_gt", display="Vance Stallion GT", brand="Vance Motor Co.", paint="#8C1C13",
        lower=lower, hw=0.95, chamfer=0.06,
        greenhouse=gh, gh_hw=0.74, gh_taper=0.14, b_pillar=0.42,
        hood=dict(y0=-2.22, y1=-0.66, extra=scoop),
        doors=dict(y0=-0.55, y1=0.62, z0=0.32, z1=0.9),
        windshield=dict(a=(-0.6, 0.92), b=(-0.14, 1.29), hw_a=0.66, hw_b=0.58),
        bumper=dict(y0=-2.44, y1=-2.33, z0=0.3, z1=0.43, hw=0.92,
                    grille=dict(y0=-2.42, y1=-2.3, z0=0.46, z1=0.76, hw=0.86, cell="corrugated", tile=0.12),
                    extra=push_bar),
        rear_bumper=dict(y0=2.32, y1=2.44, z0=0.3, z1=0.43, hw=0.92),
        headlights=[dict(x=s * xx, y=-2.44, z=0.62, r=0.085) for s in (1, -1) for xx in (0.72, 0.52)],
        taillights=[dict(x=s * 0.6, y=2.4, z=0.68, w=0.48, h=0.1) for s in (1, -1)],
        wheels=dict(r=0.36, w=0.25, w_rear=0.3, track=1.56, front_y=-1.4, rear_y=1.4, style="muscle"),
        exhaust=(0.48, 2.48, 0.25), seat_y=0.25, seat_z=0.42,
        body_extra=body_extra,
    ))


# ---------------------------------------------------------------------------
# Hoshi Kite: Cal's compact four-door, sun-faded burgundy, armoured by hand


def _centroid(b, f):
    vs = [b.verts[i] for i in f.verts]
    return sum(vs, Vector()) / len(vs)


@model(KIT)
def build_hoshi_kite():
    """A plain economy compact: short sloped nose, tall cab-forward glasshouse,
    stubby trunk. Paint is sun-faded (lighter on top than down the sides), one
    front fender is a grey-primer replacement, rust eats the arches, and the
    armour is the kind a getaway driver welds on himself: push bar, a riveted
    plate over the engine, sill plates, welded mesh grilles over the glass on all
    four sides (windscreen, both side windows front and back, rear window), lamp
    cages, and a roof rack with a jerry can."""
    axle = 0.31
    hw = 0.88
    lower = outline(0.2, -2.16, 2.18, [(-1.31, 0.39, axle), (1.31, 0.39, axle)], [
        (2.2, 0.3), (2.24, 0.56), (2.22, 0.86), (2.1, 0.95), (1.55, 0.97), (1.38, 0.94),
        (-0.84, 0.9), (-1.05, 0.86), (-1.85, 0.77), (-2.12, 0.71), (-2.21, 0.62), (-2.22, 0.32)])
    gh = [(-0.84, 0.9), (1.4, 0.92), (0.9, 1.4), (-0.1, 1.42)]
    gh_hw, gh_taper = 0.7, 0.16
    b_pillar = 0.36
    steel = dict(color=PAL["gunmetal"], part=BASE, cell="rivets")
    weld = dict(color="#3A3C40", part=BASE)

    # Paint fades: bleached on the sun-facing tops, deeper burgundy down the sides.
    TOP = K.hex_rgb("#F7F3F3")
    SIDE = K.hex_rgb("#DCD3D4")
    LOW = K.hex_rgb("#CBC1C2")
    PRIMER = K.hex_rgb("#8E918C")

    def fade(b):
        def f(face):
            if face.part != PAINT:
                return
            c = _centroid(b, face)
            face.color = TOP if c.z > 0.93 else (SIDE if c.z > 0.5 else LOW)
            # rust round the arches and along the bottom
            near_arch = abs(c.y + 1.31) < 0.52 or abs(c.y - 1.31) < 0.52
            if (c.z < 0.62 and near_arch) or c.z < 0.3:
                face.cell = "rust"
        b.recolor(f)

    def window_x(z):
        zmin, zmax = 0.9, 1.42
        return gh_hw * (1 - gh_taper * (z - zmin) / (zmax - zmin))

    def body_extra(b, ctx):
        fade(b)
        # the grey-primer replacement fender, front left: a skin over the wing,
        # cut round the wheel arch, with the bare-metal edge showing
        x = hw + 0.006
        arch_pts = arch(-1.31, 0.41, 0.2, axle, 8)
        top = lambda y: top_z(lower, y) - 0.05
        primer = dict(color=PRIMER, part=BASE, cell="grime")
        b.box_minmax((x - 0.012, -2.08, 0.32), (x + 0.012, arch_pts[0][0], top(-1.9)), **primer)
        b.box_minmax((x - 0.012, arch_pts[-1][0], 0.32), (x + 0.012, -0.83, top(-0.86)), **primer)
        for i in range(len(arch_pts) - 1):
            (y0, z0), (y1, z1) = arch_pts[i], arch_pts[i + 1]
            yl, yr = min(y0, y1), max(y0, y1)
            b.box_minmax((x - 0.012, yl, max(z0, z1)), (x + 0.012, yr, top((yl + yr) / 2)), **primer)
        b.beam((x + 0.014, -2.08, top(-2.0)), (x + 0.014, -0.83, top(-0.86)), 0.012, color=PAL["steel"])
        # rocker armour: riveted steel strips along both sills, under the doors
        for s in (1, -1):
            b.box_minmax((s * (hw + 0.005) - (0.035 if s > 0 else 0), -1.0, 0.24),
                         (s * (hw + 0.005) + (0.035 if s < 0 else 0), 1.0, 0.41), **steel)
            # bolted guards over the rear wheel arch lips
            pts = arch(1.31, 0.42, 0.2, axle, 8)
            for i in range(len(pts) - 1):
                b.beam((s * (hw + 0.012), pts[i][0], pts[i][1]), (s * (hw + 0.012), pts[i + 1][0], pts[i + 1][1]), 0.045, 0.02,
                       up=(s, 0, 0), color=PAL["gunmetal"], extend=0.01)
        # welded mesh grilles over the glass on all four sides; the windscreen's is a wide weave to drive by
        a_slope = (-0.1 + 0.84) / (1.42 - 0.9)   # the A-pillar line: y = -0.84 + (z - 0.9) * a_slope
        for s in (1, -1):
            # front side windows: bars from the A-pillar back to the B-pillar
            for z in (0.97, 1.13, 1.29):
                y0 = -0.84 + (z - 0.9) * a_slope + 0.06
                b.beam((s * (window_x(z) + 0.025), y0, z), (s * (window_x(z) + 0.025), b_pillar - 0.06, z), 0.018, **weld)
            for y in (-0.45, -0.15, 0.15):
                ztop = min(1.38, 0.9 + (y + 0.84) / a_slope - 0.04)
                if ztop < 1.0:
                    continue
                b.beam((s * (window_x(0.95) + 0.025), y, 0.95), (s * (window_x(ztop) + 0.025), y, ztop), 0.018, **weld)
        # windscreen: along the glass from its base (-0.82, 0.92) to its top (-0.12, 1.41), a hair proud of it
        ws_a, ws_b = (-0.82, 0.92), (-0.12, 1.41)
        dy, dz = ws_b[0] - ws_a[0], ws_b[1] - ws_a[1]
        ln = (dy * dy + dz * dz) ** 0.5
        off = (-dz / ln * 0.03, dy / ln * 0.03)   # outward normal (forward and up)
        for k in range(3):
            t = (k + 0.5) / 3
            y = ws_a[0] + dy * t + off[0]
            z = ws_a[1] + dz * t + off[1]
            w = 0.66 - 0.06 * t - 0.07
            b.beam((w, y, z), (-w, y, z), 0.016, **weld)
        for x in (-0.45, 0.0, 0.45):
            b.beam((x, ws_a[0] + off[0] + 0.02, ws_a[1] + off[1] + 0.02),
                   (x, ws_b[0] + off[0] - 0.02, ws_b[1] + off[1] - 0.02), 0.016, **weld)
        # rear side windows
        for s in (1, -1):
            zs = [0.97, 1.13, 1.29]
            for z in zs:
                y1 = 0.9 + (1.4 - 0.9) * (1.4 - z) / (1.4 - 0.92) - 0.06
                b.beam((s * (window_x(z) + 0.025), b_pillar + 0.06, z), (s * (window_x(z) + 0.025), y1, z), 0.018, **weld)
            for y in (0.52, 0.72, 0.92, 1.12):
                ztop = 1.38 if y < 0.9 else 1.4 - (y - 0.9) * (1.4 - 0.92) / (1.4 - 0.9) - 0.04
                if ztop < 1.0:
                    continue
                b.beam((s * (window_x(0.95) + 0.025), y, 0.95), (s * (window_x(ztop) + 0.025), y, ztop), 0.018, **weld)
        # mesh over the rear window
        for k in range(4):
            t = (k + 0.5) / 4
            z = 0.95 + (1.38 - 0.95) * t
            y = 1.37 - (1.37 - 0.93) * t
            w = window_x(z) - 0.06
            b.beam((w, y + 0.03, z), (-w, y + 0.03, z), 0.018, **weld)
        for x in (-0.4, 0.0, 0.4):
            b.beam((x, 1.38, 0.95), (x, 0.93, 1.38), 0.018, **weld)
        # roof rack: rails, cross bars, a jerry can and a strapped tarp roll
        for s in (1, -1):
            b.beam((s * 0.52, -0.05, 1.47), (s * 0.52, 0.86, 1.47), 0.035, color=PAL["black"])
            for y in (-0.02, 0.83):
                b.beam((s * 0.52, y, 1.42), (s * 0.52, y, 1.47), 0.03, color=PAL["black"])
        for y in (0.1, 0.45, 0.78):
            b.beam((0.54, y, 1.48), (-0.54, y, 1.48), 0.03, color=PAL["black"])
        b.box((0.24, 0.42, 1.62), (0.2, 0.36, 0.26), bevel=0.02, color=PAL["tail_lamp"])
        b.box((0.24, 0.42, 1.765), (0.06, 0.06, 0.04), color=PAL["black"])
        b.cylinder((-0.2, 0.42, 1.58), 0.11, 0.72, "y", 10, color="#6E7356", cell="fabric")
        for y in (0.2, 0.64):
            b.beam((-0.33, y, 1.48), (-0.33, y, 1.7), 0.02, color=PAL["black"])
        # cages over the headlights
        for s in (1, -1):
            for dz in (-0.04, 0.04):
                b.beam((s * 0.42, -2.27, 0.63 + dz), (s * 0.78, -2.27, 0.63 + dz), 0.014, **weld)
            for x in (0.5, 0.7):
                b.beam((s * x, -2.27, 0.56), (s * x, -2.27, 0.7), 0.014, **weld)
        # a blank, sun-bleached licence plate on the trunk lid
        b.box((0, 2.245, 0.66), (0.42, 0.014, 0.14), color=PAL["black"])
        b.box((0, 2.254, 0.66), (0.38, 0.012, 0.11), color=PAL["cream"], cell="grime")
        # mirrors, a little lip spoiler, the dented exhaust, a wrench-shaped antenna
        mirrors(b, 0.8, -0.62, 0.98, color=dict(color=PAL["black"]))
        b.box((0, 2.0, 0.985), (1.3, 0.14, 0.03), color=PAL["black"])
        b.cylinder((0.48, 2.25, 0.24), 0.035, 0.16, "y", 8, color=PAL["steel"])
        b.beam((-0.6, 1.8, 0.97), (-0.62, 1.95, 1.62), 0.008, color=PAL["black"])

    def hood_plate(hb):
        # riveted steel plate bolted over the engine
        y = -1.45
        z = top_z(lower, y) + 0.05
        hb.box((0, y, z + 0.02), (1.0, 0.82, 0.025), color=PAL["gunmetal"], cell="rivets")
        for s in (1, -1):
            hb.cylinder((s * 0.46, y - 0.36, z + 0.04), 0.022, 0.02, "z", 6, color=PAL["steel"])
            hb.cylinder((s * 0.46, y + 0.36, z + 0.04), 0.022, 0.02, "z", 6, color=PAL["steel"])

    def door_extra(local, side):
        # the seam between front and rear doors, and the rear door's handle
        local.box((b_pillar, 0.66, 0.02), (0.02, 0.48, 0.01), color=PAL["black"])
        local.box((b_pillar + 0.5, 0.78, 0.015), (0.14, 0.035, 0.025), color=PAL["chrome"])

    def push_bar(bb):
        # welded tube push bar across the nose
        for s in (1, -1):
            bb.beam((s * 0.4, -2.36, 0.26), (s * 0.4, -2.36, 0.8), 0.06, color=PAL["black"])
            bb.beam((s * 0.4, -2.36, 0.3), (s * 0.4, -2.2, 0.3), 0.05, color=PAL["black"])
        bb.beam((0.46, -2.36, 0.8), (-0.46, -2.36, 0.8), 0.06, color=PAL["black"])
        bb.beam((0.46, -2.36, 0.56), (-0.46, -2.36, 0.56), 0.05, color=PAL["black"])
        bb.box((0, -2.37, 0.4), (0.74, 0.04, 0.16), color=PAL["gunmetal"], cell="rivets")

    return build_car(dict(
        name="hoshi_kite", display="Hoshi Kite", brand="Hoshi Motors", paint="#93545D",
        lower=lower, hw=hw, chamfer=0.07,
        greenhouse=gh, gh_hw=gh_hw, gh_taper=gh_taper, gh_chamfer=0.06, b_pillar=b_pillar,
        hood=dict(y0=-2.12, y1=-0.9, extra=hood_plate),
        doors=dict(y0=-0.8, y1=1.24, z0=0.42, z1=0.88, extra=door_extra),
        windshield=dict(a=(-0.82, 0.92), b=(-0.12, 1.41), hw_a=0.66, hw_b=0.6),
        bumper=dict(y0=-2.3, y1=-2.18, z0=0.26, z1=0.46, hw=0.86, attrs=dict(color=PAL["gunmetal"], cell="rivets"),
                    grille=dict(y0=-2.25, y1=-2.17, z0=0.5, z1=0.62, hw=0.36, color=PAL["black"], cell="corrugated", tile=0.08),
                    extra=push_bar),
        rear_bumper=dict(y0=2.17, y1=2.29, z0=0.26, z1=0.44, hw=0.86, attrs=dict(color=PAL["black"], cell="grime")),
        headlights=[dict(x=s * 0.6, y=-2.2, z=0.63, w=0.34, h=0.12, shape="rect") for s in (1, -1)],
        taillights=[dict(x=s * 0.62, y=2.24, z=0.78, w=0.34, h=0.14) for s in (1, -1)],
        wheels=dict(r=0.31, w=0.21, track=1.5, front_y=-1.31, rear_y=1.31, style="steel", rim=PAL["gunmetal"]),
        exhaust=(0.48, 2.34, 0.24), seat_y=0.05, seat_z=0.42, seat_x=0.36,
        body_extra=body_extra,
    ))


# ---------------------------------------------------------------------------
# Stratos R9: low wedge race car


@model(KIT)
def build_stratos_r9():
    axle = 0.33
    lower = outline(0.12, -2.12, 2.12, [(-1.3, 0.41, axle), (1.3, 0.43, axle)], [
        (2.18, 0.2), (2.2, 0.62), (2.12, 0.74), (1.7, 0.78), (0.9, 0.78), (-0.6, 0.72), (-1.4, 0.55), (-2.1, 0.34),
        (-2.2, 0.28), (-2.18, 0.16)])
    gh = [(-0.75, 0.68), (1.0, 0.74), (0.5, 1.07), (-0.02, 1.1)]
    stripes = [(-0.26, -0.1), (0.1, 0.26)]

    def body_extra(b, ctx):
        for x0, x1 in stripes:
            b.ribbon([(-0.02, 1.1), (0.5, 1.07), (1.0, 0.76)], x0, x1, lift=0.006, color=PAL["white"])
            b.ribbon([(1.05, 0.78), (1.7, 0.78), (2.12, 0.74)], x0, x1, lift=0.006, color=PAL["white"])
        # rear wing on two struts
        for x in (0.55, -0.55):
            b.beam((x, 1.85, 0.76), (x, 1.92, 1.0), 0.05, 0.12, color=PAL["black"])
        wing = [(1.72, 1.03), (2.15, 1.0), (2.15, 1.04), (1.74, 1.09)]
        b.extrude_profile(wing, 0.92, color=PAL["black"])
        for s in (1, -1):
            b.box((s * 0.93, 1.95, 1.0), (0.03, 0.5, 0.22), color=PAL["paint_base"], part=PAINT)
            # side intake behind the door
            b.box((s * 0.975, 0.95, 0.5), (0.03, 0.5, 0.2), color=PAL["black"], cell="corrugated")
        # splitter and diffuser
        b.box((0, -2.08, 0.13), (1.9, 0.3, 0.03), color=PAL["black"])
        b.box((0, 2.02, 0.18), (1.6, 0.3, 0.08), color=PAL["black"], cell="corrugated")
        for x in (0.12, -0.12):
            b.cylinder((x, 2.2, 0.3), 0.05, 0.12, "y", 8, color=PAL["chrome"])
        mirrors(b, 0.7, -0.35, 0.86)

    def roundel(local, side):
        # white disc with a 9 on the door (local u = y, v = z, w = out);
        # on the right side the world mirrors x, so write the digit backwards
        local.cylinder((-0.05, 0.42, 0.012), 0.17, 0.012, "z", 16, smooth=False, color=PAL["white"])
        if side > 0:
            local.text("9", (-0.11, 0.3, 0.02), 0.24, right=(1, 0, 0), up=(0, 1, 0), depth=0.006, stroke=0.04, color=PAL["black"])
        else:
            local.text("9", (0.01, 0.3, 0.026), 0.24, right=(-1, 0, 0), up=(0, 1, 0), depth=-0.006, stroke=0.04, color=PAL["black"])

    return build_car(dict(
        name="stratos_r9", display="Stratos R9", brand="Stratos Racing", paint="#2B5DA8",
        lower=lower, hw=0.975, chamfer=0.07,
        greenhouse=gh, gh_hw=0.66, gh_taper=0.28, gh_chamfer=0.06,
        hood=dict(y0=-2.05, y1=-0.8, stripes=stripes),
        doors=dict(y0=-0.62, y1=0.62, z0=0.22, z1=0.7, extra=roundel),
        windshield=dict(a=(-0.73, 0.7), b=(-0.04, 1.08), hw_a=0.6, hw_b=0.45),
        bumper=dict(y0=-2.24, y1=-2.14, z0=0.16, z1=0.28, hw=0.85, attrs=dict(color=PAL["black"]),
                    grille=dict(y0=-2.22, y1=-2.12, z0=0.18, z1=0.26, hw=0.4, cell="corrugated")),
        rear_bumper=dict(y0=2.15, y1=2.24, z0=0.2, z1=0.34, hw=0.9, attrs=dict(color=PAL["black"])),
        headlights=[dict(x=s * 0.66, y=-2.08, z=0.33, w=0.36, h=0.06, shape="rect") for s in (1, -1)],
        taillights=[dict(x=s * xx, y=2.21, z=0.56, r=0.07, shape="round") for s in (1, -1) for xx in (0.72, 0.52)],
        wheels=dict(r=0.33, w=0.27, w_rear=0.34, track=1.66, front_y=-1.3, rear_y=1.3, style="race"),
        exhaust=(0.12, 2.27, 0.3), seat_y=0.15, seat_z=0.32, seat_x=0.36,
        body_extra=body_extra,
    ))


# ---------------------------------------------------------------------------
# Ridgeback Outlaw 4x4: lifted pickup


@model(KIT)
def build_ridgeback_outlaw():
    axle = 0.45
    bottom = 0.5
    lower = outline(bottom, -2.62, 2.66, [(-1.65, 0.56, axle), (1.65, 0.56, axle)], [
        (2.7, 0.55), (2.7, 0.92), (0.62, 0.92), (0.62, 1.3), (-0.75, 1.3), (-0.9, 1.27), (-2.55, 1.24), (-2.7, 1.18),
        (-2.72, 0.6)])
    gh = [(-0.78, 1.26), (0.62, 1.26), (0.62, 1.86), (-0.12, 1.88)]

    def body_extra(b, ctx):
        # bed walls, tailgate and floor
        for s in (1, -1):
            b.box_minmax((s * 0.9 - 0.06, 0.64, 0.92), (s * 0.9 + 0.06, 2.7, 1.3), **PAINT_ATTR)
            b.box_minmax((s * 0.88 - 0.05, 0.64, 1.3), (s * 0.88 + 0.05, 2.7, 1.34), color=PAL["black"])
        b.box_minmax((-0.86, 2.6, 0.92), (0.86, 2.72, 1.28), **PAINT_ATTR)
        b.box_minmax((-0.84, 0.64, 0.92), (0.84, 2.6, 0.95), color=PAL["black"], cell="corrugated", tile=0.3)
        # roll bar with four lamps
        for s in (1, -1):
            b.beam((s * 0.82, 0.8, 1.3), (s * 0.72, 0.8, 1.92), 0.07, color=PAL["black"])
        b.beam((0.75, 0.8, 1.92), (-0.75, 0.8, 1.92), 0.07, color=PAL["black"])
        b.beam((0.8, 0.8, 1.3), (0.72, 1.4, 1.3), 0.06, color=PAL["black"])
        b.beam((-0.8, 0.8, 1.3), (-0.72, 1.4, 1.3), 0.06, color=PAL["black"])
        for x in (-0.45, -0.15, 0.15, 0.45):
            b.cylinder((x, 0.74, 1.92), 0.07, 0.07, "y", 10, smooth=False, color=PAL["black"])
            b.cylinder((x, 0.7, 1.92), 0.055, 0.02, "y", 10, smooth=False, color=PAL["head_lamp"], part=EMIT)
        # spare in the bed, fender flares, rock sliders
        sp = wheel_builder(0.42, 0.28, "offroad")
        b.merge(sp, Matrix.Translation(Vector((0.0, 1.9, 1.08))) @ Matrix.Rotation(math.radians(90), 4, "Y"))
        for s in (1, -1):
            for cy in (-1.65, 1.65):
                pts = arch(cy, 0.64, 0.6, axle, 8)
                for i in range(len(pts) - 1):
                    b.beam((s * 1.0, pts[i][0], pts[i][1]), (s * 1.0, pts[i + 1][0], pts[i + 1][1]), 0.12, 0.08, up=(s, 0, 0),
                           color=PAL["black"], extend=0.02)
            b.box((s * 1.0, 0.0, 0.55), (0.1, 2.0, 0.08), color=PAL["black"])
        mirrors(b, 0.95, -0.6, 1.38)
        b.cylinder((0.55, 2.7, 0.55), 0.05, 0.2, "y", 8, color=PAL["chrome"])
        # snorkel
        b.beam((-1.0, -0.85, 0.95), (-1.0, -0.85, 1.85), 0.08, color=PAL["black"])
        b.box((-1.0, -0.9, 1.88), (0.1, 0.16, 0.1), color=PAL["black"])

    def bullbar(bb):
        for s in (1, -1):
            bb.beam((s * 0.55, -2.86, 0.55), (s * 0.55, -2.86, 1.2), 0.07, color=PAL["black"])
        bb.beam((0.6, -2.86, 1.2), (-0.6, -2.86, 1.2), 0.07, color=PAL["black"])
        bb.beam((0.6, -2.86, 0.9), (-0.6, -2.86, 0.9), 0.06, color=PAL["black"])
        bb.box((0, -2.78, 0.58), (1.8, 0.14, 0.16), color=PAL["black"], cell="rivets")

    return build_car(dict(
        name="ridgeback_outlaw", display="Ridgeback Outlaw 4x4", brand="Ridgeback", paint="#6B7140",
        lower=lower, hw=0.96, chamfer=0.06,
        greenhouse=gh, gh_hw=0.84, gh_taper=0.07, b_pillar=-0.02,
        hood=dict(y0=-2.6, y1=-0.86),
        doors=dict(y0=-0.72, y1=0.55, z0=0.62, z1=1.24),
        windshield=dict(a=(-0.76, 1.28), b=(-0.14, 1.86), hw_a=0.76, hw_b=0.72),
        bumper=dict(y0=-2.86, y1=-2.7, z0=0.5, z1=0.66, hw=0.95, attrs=dict(color=PAL["black"]),
                    grille=dict(y0=-2.75, y1=-2.68, z0=0.72, z1=1.12, hw=0.6, cell="corrugated", tile=0.15, color=PAL["gunmetal"]),
                    extra=bullbar),
        rear_bumper=dict(y0=2.66, y1=2.8, z0=0.52, z1=0.68, hw=0.95, attrs=dict(color=PAL["black"])),
        headlights=[dict(x=s * 0.76, y=-2.73, z=1.0, w=0.24, h=0.14, shape="rect") for s in (1, -1)],
        taillights=[dict(x=s * 0.9, y=2.73, z=1.15, w=0.1, h=0.26) for s in (1, -1)],
        wheels=dict(r=0.45, w=0.32, track=1.68, front_y=-1.65, rear_y=1.65, style="offroad"),
        exhaust=(0.55, 2.82, 0.55), seat_y=-0.05, seat_z=0.95, seat_x=0.42,
        body_extra=body_extra,
    ))


# ---------------------------------------------------------------------------
# Bulwark M7: armored truck


@model(KIT)
def build_bulwark_m7():
    axle = 0.55
    bottom = 0.55
    lower = outline(bottom, -2.95, 3.05, [(-1.9, 0.66, axle), (1.75, 0.66, axle)], [
        (3.1, 0.7), (3.1, 2.42), (2.98, 2.52), (-0.9, 2.52), (-1.45, 2.32), (-2.35, 1.82), (-3.05, 1.6), (-3.1, 0.75)])
    paint = dict(color=PAL["paint_base"], part=PAINT, cell="rivets")

    def body_extra(b, ctx):
        # slit windows on the sides and rear, gun ports
        for s in (1, -1):
            for y0, y1 in ((-1.15, -0.4), (0.3, 1.2), (1.5, 2.4)):
                b.box_minmax((s * 1.25 - 0.02, y0, 2.0), (s * 1.25 + 0.02, y1, 2.14), color=PAL["glass"], part=GLASS)
            for y in (0.75, 1.95):
                b.box((s * 1.255, y, 1.4), (0.03, 0.16, 0.1), color=PAL["black"])
            # side armour skirts over the wheels
            b.box_minmax((s * 1.28 - 0.03, -2.6, 1.0), (s * 1.28 + 0.03, 2.6, 1.3), **paint)
        b.box_minmax((-0.5, 3.1, 1.95), (0.5, 3.14, 2.1), color=PAL["glass"], part=GLASS)
        # rear doors, step, spare wheel
        b.box_minmax((-0.9, 3.1, 0.8), (-0.02, 3.14, 2.3), **paint)
        b.box_minmax((0.02, 3.1, 0.8), (0.9, 3.14, 2.3), **paint)
        b.box((0, 3.25, 0.6), (1.8, 0.25, 0.08), color=PAL["black"], cell="corrugated")
        # roof hatch, antenna, beacon
        b.cylinder((0.0, 0.6, 2.56), 0.38, 0.1, "z", 12, smooth=False, **paint)
        b.box((0.6, 2.2, 2.6), (0.4, 0.5, 0.16), color=PAL["black"])
        b.beam((-0.95, 2.6, 2.52), (-0.95, 2.65, 2.85), 0.02, color=PAL["black"])
        mirrors(b, 1.25, -1.6, 2.0, color=dict(color=PAL["black"]))
        b.cylinder((-0.7, 3.12, 0.6), 0.06, 0.2, "y", 8, color=PAL["steel"])

    def push_bar(bb):
        bb.box((0, -3.22, 0.95), (2.1, 0.1, 0.12), color=PAL["black"], cell="rivets")
        for s in (1, -1):
            bb.beam((s * 0.7, -3.22, 0.62), (s * 0.7, -3.08, 1.5), 0.1, color=PAL["black"])

    hood_lift = 0.02
    return build_car(dict(
        name="bulwark_m7", display="Bulwark M7", brand="Bulwark Defense", paint="#4A5560",
        lower=lower, hw=1.24, chamfer=0.14, lower_edges=None,
        greenhouse=None,
        hood=dict(y0=-2.95, y1=-1.5, hw=1.0, lift=hood_lift),
        doors=dict(y0=-1.3, y1=-0.25, z0=0.8, z1=1.9),
        windshield=dict(a=(-2.0, 1.99), b=(-1.6, 2.24), hw_a=0.95, hw_b=0.9),
        bumper=dict(y0=-3.2, y1=-3.02, z0=0.62, z1=0.86, hw=1.15, attrs=dict(color=PAL["black"], cell="rivets"),
                    grille=dict(y0=-3.12, y1=-3.04, z0=0.95, z1=1.45, hw=0.7, cell="corrugated", tile=0.12, color=PAL["gunmetal"]),
                    extra=push_bar),
        rear_bumper=dict(y0=3.05, y1=3.2, z0=0.62, z1=0.8, hw=1.15, attrs=dict(color=PAL["black"])),
        headlights=[dict(x=s * 0.95, y=-3.08, z=1.32, w=0.22, h=0.12, shape="rect") for s in (1, -1)],
        taillights=[dict(x=s * 1.05, y=3.13, z=1.0, w=0.14, h=0.22) for s in (1, -1)],
        wheels=dict(r=0.55, w=0.36, track=2.0, front_y=-1.9, rear_y=1.75, style="truck"),
        exhaust=(-0.7, 3.25, 0.6), seat_y=-0.8, seat_z=1.3, seat_x=0.5,
        roof_y=0.0, body_extra=body_extra,
        attach={"Attach.Roof": (0.0, 0.0, 2.52), "Attach.Cabin": (0.0, -0.8, 1.9)},
    ))


# ---------------------------------------------------------------------------
# Coronet Skyliner: 1950s convertible, roof comes off


@model(KIT)
def build_coronet_skyliner():
    axle = 0.36
    bottom = 0.24
    # the cabin is a notch down to the floor; doors and quarter walls close it
    lower = outline(bottom, -2.62, 2.62, [(-1.55, 0.45, axle), (1.5, 0.45, axle)], [
        (2.68, 0.36), (2.72, 0.62), (2.66, 0.9), (2.2, 0.94), (1.36, 0.95), (1.36, 0.5), (-0.62, 0.5), (-0.62, 0.92),
        (-0.8, 0.92), (-2.0, 0.88), (-2.6, 0.82), (-2.72, 0.66), (-2.7, 0.36)])
    paint = PAINT_ATTR
    cream = dict(color=PAL["cream"], part=BASE)

    def body_extra(b, ctx):
        hw = ctx.hw
        # quarter walls behind the doors and a cowl wall in front
        for s in (1, -1):
            b.box_minmax((s * hw - 0.06 if s > 0 else -hw, 0.6, 0.5), (hw if s > 0 else -hw + 0.06, 1.36, 0.95), **paint)
            b.box_minmax((s * hw - 0.08 if s > 0 else -hw, 0.6, 0.95), (hw if s > 0 else -hw + 0.08, 1.36, 0.98), **CHROME)
        # tailfins
        for s in (1, -1):
            fin = [(1.2, 0.94), (2.66, 0.9), (2.68, 1.2), (2.45, 1.22)]
            fb = MeshBuilder()
            fb.extrude_profile(fin, 0.07, chamfer=0.02, **paint)
            b.merge(fb, Matrix.Translation(Vector((s * (hw - 0.08), 0, 0))))
            # cream side-spear insert behind the door, chrome strip along the side
            b.prism([(0.62, 0.62), (2.6, 0.56), (2.6, 0.76), (0.62, 0.74)], 0.0, 0.014, u=(0, 1, 0), w=(0, 0, 1),
                    origin=(hw + 0.003 if s > 0 else -hw + 0.011, 0, 0), **cream)
            b.prism([(-2.3, 0.66), (-0.66, 0.62), (-0.66, 0.74)], 0.0, 0.014, u=(0, 1, 0), w=(0, 0, 1),
                    origin=(hw + 0.003 if s > 0 else -hw + 0.011, 0, 0), **cream)
            b.beam((s * (hw + 0.028), -2.3, 0.76), (s * (hw + 0.028), 2.6, 0.77), 0.022, color=PAL["chrome"])
        # floor, bench seats, dash, steering wheel
        b.box_minmax((-0.9, -0.62, 0.48), (0.9, 1.36, 0.52), color=PAL["black"], cell="fabric")
        red = dict(color=PAL["red_seat"], cell="fabric")
        b.box_minmax((-0.86, -0.05, 0.5), (0.86, 0.45, 0.68), bevel=0.04, **red)
        b.box_minmax((-0.86, 0.42, 0.62), (0.86, 0.58, 1.06), bevel=0.04, **red)
        b.box_minmax((-0.86, 0.78, 0.5), (0.86, 1.18, 0.66), bevel=0.04, **red)
        b.box_minmax((-0.86, 1.16, 0.6), (0.86, 1.34, 1.02), bevel=0.04, **red)
        b.box_minmax((-0.88, -0.66, 0.7), (0.88, -0.44, 0.96), color=PAL["paint_base"], part=PAINT)
        b.box_minmax((-0.8, -0.45, 0.82), (0.8, -0.43, 0.88), **CHROME)
        sw = MeshBuilder()
        ring = [Vector((math.cos(t) * 0.19, 0, math.sin(t) * 0.19)) for t in [2 * math.pi * k / 16 for k in range(17)]]
        for k in range(16):
            sw.beam(ring[k], ring[k + 1], 0.025, color=PAL["cream"], extend=0.01)
        sw.beam((0, 0, 0), (0.18, 0, 0), 0.02, color=PAL["chrome"])
        sw.beam((0, 0, 0), (-0.18, 0, 0), 0.02, color=PAL["chrome"])
        sw.beam((0, 0, 0), (0, 0.28, -0.12), 0.04, color=PAL["chrome"])
        b.merge(sw, Matrix.Translation(Vector((0.4, -0.3, 0.92))) @ Matrix.Rotation(math.radians(-25), 4, "X"))
        # windshield frame
        a = Vector((0, -0.6, 0.93))
        t = Vector((0, -0.38, 1.3))
        for s in (1, -1):
            b.beam((s * 0.84, a.y, a.z), (s * 0.8, t.y, t.z), 0.04, color=PAL["chrome"])
        b.beam((0.8, t.y, t.z), (-0.8, t.y, t.z), 0.04, color=PAL["chrome"])
        # hood ornament and bumper bullets
        b.beam((0, -2.5, 0.86), (0, -2.25, 0.93), 0.03, color=PAL["chrome"])
        # skirts over the rear wheels
        for s in (1, -1):
            b.box_minmax((s * hw if s > 0 else -hw - 0.025, 1.02, 0.36) if s > 0 else (-hw - 0.025, 1.02, 0.36),
                         (hw + 0.025, 1.98, 0.82) if s > 0 else (-hw, 1.98, 0.82), **paint)
            b.beam((s * (hw + 0.03), 1.05, 0.38), (s * (hw + 0.03), 1.95, 0.38), 0.025, color=PAL["chrome"])
        mirrors(b, 0.96, -0.55, 0.98, color=CHROME)

    def coronet_door(local, side):
        local.box((0.0, 0.68, 0.008), (1.2, 0.12, 0.014), **cream)
        local.box((0.0, 0.6, 0.012), (1.22, 0.04, 0.02), **CHROME)

    def bumper_extra(bb):
        for s in (1, -1):
            bb.frustum((s * 0.45, -2.78, 0.52), (s * 0.45, -2.95, 0.52), 0.09, 0.04, 10, color=PAL["chrome"])
        bb.box((0, -2.74, 0.66), (1.2, 0.04, 0.05), color=PAL["chrome"])

    def roof(ctx):
        r = MeshBuilder()
        prof = [(-0.4, 0.95), (1.3, 0.95), (1.0, 1.36), (-0.28, 1.4)]
        canvas = dict(color=PAL["cream"], cell="fabric")
        r.extrude_profile(prof, 0.88, chamfer=0.05, cap_attrs=canvas, **canvas)
        for s in (1, -1):
            r.box_minmax((s * 0.882 - 0.005 if s > 0 else -0.892, -0.25, 1.0), (0.892 if s > 0 else -0.882 + 0.005, 0.55, 1.3), **GLASS_ATTR)
        r.box_minmax((-0.5, 1.12, 1.12), (0.5, 1.2, 1.3), color=PAL["glass"], part=GLASS)
        return r

    return build_car(dict(
        name="coronet_skyliner", display="Coronet Skyliner", brand="Coronet", paint="#7FC8C0",
        lower=lower, hw=0.96, chamfer=0.06,
        greenhouse=None,
        hood=dict(y0=-2.55, y1=-0.84),
        doors=dict(y0=-0.62, y1=0.6, z0=0.34, z1=0.94, x=0.97, extra=coronet_door),
        windshield=dict(a=(-0.6, 0.94), b=(-0.4, 1.28), hw_a=0.82, hw_b=0.78),
        bumper=dict(y0=-2.82, y1=-2.66, z0=0.36, z1=0.56, hw=0.98, bevel=0.06, extra=bumper_extra,
                    grille=dict(y0=-2.76, y1=-2.66, z0=0.58, z1=0.76, hw=0.62, cell="corrugated", tile=0.1, color=PAL["chrome"])),
        rear_bumper=dict(y0=2.66, y1=2.8, z0=0.36, z1=0.54, hw=0.98),
        headlights=[dict(x=s * 0.72, y=-2.72, z=0.7, r=0.11) for s in (1, -1)],
        taillights=[dict(x=s * 0.89, y=2.7, z=1.08, r=0.07, shape="round") for s in (1, -1)],
        wheels=dict(r=0.36, w=0.22, track=1.6, front_y=-1.55, rear_y=1.5, style="whitewall"),
        exhaust=(0.5, 2.82, 0.3), seat_y=0.2, seat_z=0.68, seat_x=0.42,
        roof=roof, body_extra=body_extra,
        attach={"Attach.Roof": (0.0, 0.4, 1.4), "Attach.Cabin": (0.0, 0.35, 1.05)},
        manifest={"roof_removable": True},
    ))


# ---------------------------------------------------------------------------
# Volta Arc: rounded electric car with a light bar


@model(KIT)
def build_volta_arc():
    axle = 0.34
    nose = [(-2.12, 0.34), (-2.15, 0.46), (-2.1, 0.56), (-1.96, 0.65), (-1.7, 0.72), (-1.0, 0.79), (-0.6, 0.82)]
    tail = [(2.06, 0.24), (2.13, 0.38), (2.14, 0.56), (2.08, 0.72), (1.9, 0.84), (1.4, 0.88)]
    upper = list(tail[1:]) + [(0.4, 0.88)] + list(reversed(nose))
    lower = outline(0.18, -2.06, 2.0, [(-1.375, 0.42, axle), (1.375, 0.42, axle)], upper)
    gh = [(-0.8, 0.8), (1.5, 0.86), (1.25, 1.12), (0.85, 1.36), (0.35, 1.44), (-0.05, 1.42), (-0.4, 1.2)]
    white = dict(color=PAL["paint_base"], part=PAINT)

    def body_extra(b, ctx):
        # turquoise accent line and charge port
        for s in (1, -1):
            b.beam((s * 0.93, -1.9, 0.42), (s * 0.93, 1.9, 0.44), 0.03, color=PAL["turquoise"])
        b.box((-0.935, 1.6, 0.72), (0.02, 0.18, 0.12), color=PAL["black"])
        b.box((-0.94, 1.6, 0.72), (0.02, 0.1, 0.06), color=PAL["neon_blue"], part=EMIT)
        b.box((0, -2.08, 0.25), (1.6, 0.2, 0.06), color=PAL["black"])
        mirrors(b, 0.75, -0.55, 0.9)

    return build_car(dict(
        name="volta_arc", display="Volta Arc", brand="Volta", paint="#DDE6EA",
        lower=lower, hw=0.92, chamfer=0.1,
        greenhouse=gh, gh_hw=0.78, gh_taper=0.2, gh_chamfer=0.08, roof_glass=True,
        hood=dict(y0=-1.95, y1=-0.84),
        doors=dict(y0=-0.68, y1=0.95, z0=0.3, z1=0.8),
        windshield=dict(a=(-0.78, 0.82), b=(-0.06, 1.41), hw_a=0.68, hw_b=0.6),
        bumper=dict(y0=-2.18, y1=-2.08, z0=0.24, z1=0.36, hw=0.8, attrs=dict(color=PAL["black"]),
                    grille=dict(y0=-2.17, y1=-2.1, z0=0.37, z1=0.46, hw=0.5, color=PAL["black"], cell="flat")),
        rear_bumper=dict(y0=2.02, y1=2.12, z0=0.24, z1=0.34, hw=0.8, attrs=dict(color=PAL["black"])),
        headlights=[dict(x=0.0, y=-2.1, z=0.6, w=1.62, h=0.05, shape="rect", color=PAL["neon_blue"]),
                    dict(x=0.72, y=-2.07, z=0.53, w=0.2, h=0.08, shape="rect"),
                    dict(x=-0.72, y=-2.07, z=0.53, w=0.2, h=0.08, shape="rect")],
        taillights=[dict(x=0.0, y=2.12, z=0.66, w=1.6, h=0.05)],
        wheels=dict(r=0.34, w=0.22, track=1.58, front_y=-1.375, rear_y=1.375, style="ev"),
        exhaust=(0.0, 2.1, 0.3), seat_y=0.1, seat_z=0.42,
        body_extra=body_extra,
        manifest={"electric": True},
    ))


# ---------------------------------------------------------------------------
# Pioneer Wanderer: RV


@model(KIT)
def build_pioneer_wanderer():
    axle = 0.42
    bottom = 0.45
    # the house box (with the over-cab bunk) and the cab are two extrusions
    house = outline(bottom, -2.3, 4.2, [(1.6, 0.52, axle)], [
        (4.25, 0.55), (4.25, 3.12), (4.15, 3.22), (-3.3, 3.22), (-3.68, 3.0), (-3.72, 2.5), (-3.5, 2.22), (-2.3, 2.22)])
    cab = outline(bottom, -4.18, -2.25, [(-3.0, 0.52, axle)], [
        (-2.25, 2.25), (-2.9, 2.25), (-3.25, 1.5), (-3.8, 1.38), (-4.2, 1.2), (-4.25, 0.55)])
    stripes = [("#6B4B32", 1.35, 1.5), ("#C25A26", 1.5, 1.62), (PAL["mustard"], 1.62, 1.72)]

    def body_extra(b, ctx):
        b.extrude_profile(cab, 1.12, chamfer=0.06, edge_attrs=classify_lower(cab), cap_attrs=dict(PAINT_ATTR), **PAINT_ATTR)
        # cab side windows
        for s in (1, -1):
            b.box_minmax((s * 1.12 - 0.01 if s > 0 else -1.13, -3.1, 1.6), (1.13 if s > 0 else -1.12 + 0.01, -2.4, 2.1), **GLASS_ATTR)
        # 70s stripes along the house
        for col, z0, z1 in stripes:
            for s in (1, -1):
                b.box_minmax((s * 1.25 - 0.012 if s > 0 else -1.262, -3.5, z0), (1.262 if s > 0 else -1.25 + 0.012, 4.2, z1), color=col)
            b.box_minmax((-1.2, 4.25, z0), (1.2, 4.262, z1), color=col)
        # windows, entry door (right side), awning roll
        for s in (1, -1):
            for y0, y1 in ((-1.6, -0.6), (2.4, 3.6)):
                b.box_minmax((s * 1.25 - 0.015 if s > 0 else -1.265, y0, 1.85), (1.265 if s > 0 else -1.25 + 0.015, y1, 2.55), **GLASS_ATTR)
            b.box_minmax((s * 1.25 - 0.01 if s > 0 else -1.26, -3.66, 2.55), (1.26 if s > 0 else -1.25 + 0.01, -2.6, 2.9), **GLASS_ATTR)
        b.box_minmax((-1.27, 0.0, 0.62), (-1.25, 0.75, 2.6), color=PAL["cream"], cell="grime")
        b.box_minmax((-1.29, 0.3, 1.0), (-1.26, 0.65, 1.6), **GLASS_ATTR)
        b.cylinder((-1.32, 1.0, 2.95), 0.09, 4.2, "y", 8, color=PAL["white"])
        b.box_minmax((-0.9, 0.0, 0.45), (-0.4, 0.75, 0.6), color=PAL["black"])
        # roof AC, vent, ladder, rear spare and window
        b.box((0.0, 0.8, 3.36), (0.9, 1.1, 0.28), color=PAL["white"], bevel=0.05)
        b.box((0.0, 2.8, 3.28), (0.5, 0.5, 0.12), color=PAL["steel"])
        for x in (0.55, 0.95):
            b.beam((x, 4.3, 0.7), (x, 4.3, 3.2), 0.035, color=PAL["chrome"])
        for z in [0.9 + 0.32 * k for k in range(8)]:
            b.beam((0.55, 4.3, z), (0.95, 4.3, z), 0.03, color=PAL["chrome"])
        sp = wheel_builder(0.42, 0.24, "truck")
        b.merge(sp, Matrix.Translation(Vector((-0.45, 4.38, 1.2))) @ Matrix.Rotation(math.radians(90), 4, "Z"))
        b.box_minmax((-0.9, 4.25, 2.3), (-0.1, 4.27, 2.8), **GLASS_ATTR)
        mirrors(b, 1.12, -3.2, 1.75, color=dict(color=PAL["black"]))

    return build_car(dict(
        name="pioneer_wanderer", display="Pioneer Wanderer RV", brand="Pioneer Coach", paint="#E9DFC4",
        lower=house, hw=1.25, chamfer=0.08,
        greenhouse=None,
        hood=dict(y0=-4.12, y1=-3.35, hw=0.98, profile=cab),
        doors=dict(y0=-3.05, y1=-2.35, z0=0.65, z1=1.55, x=1.124),
        windshield=dict(a=(-3.22, 1.5), b=(-2.9, 2.18), hw_a=1.0, hw_b=0.98),
        bumper=dict(y0=-4.36, y1=-4.22, z0=0.5, z1=0.68, hw=1.12,
                    grille=dict(y0=-4.28, y1=-4.2, z0=0.72, z1=1.1, hw=0.7, cell="corrugated", tile=0.1, color=PAL["chrome"])),
        rear_bumper=dict(y0=4.22, y1=4.4, z0=0.5, z1=0.68, hw=1.2),
        headlights=[dict(x=s * 0.86, y=-4.26, z=0.92, r=0.1) for s in (1, -1)],
        taillights=[dict(x=s * 1.12, y=4.27, z=1.0, w=0.12, h=0.4) for s in (1, -1)],
        wheels=dict(r=0.42, w=0.24, w_rear=0.44, track=2.0, track_rear=1.88, front_y=-3.0, rear_y=1.6, style="truck"),
        exhaust=(0.9, 4.42, 0.5), seat_y=-2.7, seat_z=1.15, seat_x=0.5,
        body_extra=body_extra, roof_y=0.0,
        attach={"Attach.Roof": (0.0, 0.0, 3.22), "Attach.Cabin": (0.0, -2.7, 1.8), "Attach.ArmorL": (1.28, 1.0, 1.4),
                "Attach.ArmorR": (-1.28, 1.0, 1.4)},
        manifest={"mobile_safe_stop": True},
    ))


# ---------------------------------------------------------------------------
# Halvorsen Titan 18: semi tractor (+ trailer below)


@model(KIT)
def build_halvorsen_titan18():
    axle = 0.52
    bottom = 0.75
    # cab + sleeper box (the hood is its own narrower extrusion)
    cabbox = outline(1.15, -1.25, 1.45, [], [(1.45, 3.45), (1.3, 3.55), (-0.25, 3.55), (-0.95, 3.4), (-1.25, 2.1)])
    hood_prof = outline(0.95, -3.45, -1.2, [], [(-1.2, 2.05), (-2.9, 1.98), (-3.4, 1.85), (-3.5, 1.2)])
    paint = PAINT_ATTR

    def body_extra(b, ctx):
        b.extrude_profile(hood_prof, 0.78, chamfer=0.08, edge_attrs=classify_lower(hood_prof), cap_attrs=dict(paint), **paint)
        # front fenders (quarter round) over the steer axle
        for s in (1, -1):
            fender = [(-2.45, 0.95), (-2.35, 1.2), (-3.0, 1.32), (-3.55, 1.0), (-3.5, 0.9)]
            fb = MeshBuilder()
            fb.extrude_profile([(-3.62, 0.95), (-2.38, 0.95), (-2.42, 1.15), (-2.7, 1.3), (-3.2, 1.3), (-3.55, 1.12)], 0.2, chamfer=0.04,
                               **paint)
            b.merge(fb, Matrix.Translation(Vector((s * 1.12, 0, 0))))
        # chassis rails, fifth wheel, deck plate
        for s in (1, -1):
            b.box_minmax((s * 0.45 - 0.08, -3.4, 0.75), (s * 0.45 + 0.08, 3.5, 1.0), color=PAL["black"])
        b.box((0, 2.3, 1.1), (1.5, 1.4, 0.16), color=PAL["black"], cell="rivets")
        b.cylinder((0, 2.4, 1.2), 0.62, 0.06, "z", 14, smooth=False, color=PAL["gunmetal"])
        b.box((0, 1.55, 1.04), (2.2, 0.3, 0.06), color=PAL["steel"], cell="corrugated")
        # fuel tanks under the cab, steps, chrome
        for s in (1, -1):
            b.cylinder((s * 1.02, -0.3, 0.84), 0.3, 1.3, "y", 14, color=PAL["chrome"])
            b.box((s * 1.16, -1.05, 0.62), (0.3, 0.25, 0.06), color=PAL["steel"], cell="corrugated")
            b.box((s * 0.8, -0.3, 0.95), (0.5, 1.6, 0.4), color=PAL["black"])
        # exhaust stacks behind the sleeper
        for s in (1, -1):
            b.cylinder((s * 1.15, 1.55, 2.6), 0.1, 2.8, "z", 10, color=PAL["chrome"])
            b.frustum((s * 1.15, 1.55, 4.0), (s * 1.15, 1.65, 4.05), 0.1, 0.1, 10, color=PAL["black"])
        # roof fairing and sun visor
        b.extrude_profile([(-0.2, 3.55), (1.3, 3.55), (1.3, 3.95), (0.8, 3.95)], 1.2, chamfer=0.05, **paint)
        b.box((0, -1.12, 3.45), (2.5, 0.3, 0.08), **paint)
        # side windows and sleeper window
        for s in (1, -1):
            b.box_minmax((s * 1.3 - 0.012 if s > 0 else -1.312, -1.05, 2.35), (1.312 if s > 0 else -1.3 + 0.012, 0.0, 3.1), **GLASS_ATTR)
            b.box_minmax((s * 1.3 - 0.012 if s > 0 else -1.312, 0.7, 2.6), (1.312 if s > 0 else -1.3 + 0.012, 1.1, 2.9), **GLASS_ATTR)
        # brand script on the sleeper
        for s in (1, -1):
            if s > 0:
                b.text("TITAN", (1.32, 0.2, 2.0), 0.28, right=(0, 1, 0), up=(0, 0, 1), depth=0.02, color=PAL["chrome"])
            else:
                b.text("TITAN", (-1.32, 1.32, 2.0), 0.28, right=(0, -1, 0), up=(0, 0, 1), depth=0.02, color=PAL["chrome"])
        mirrors(b, 1.3, -1.15, 2.6, color=CHROME)
        # cab marker lights
        for x in (-0.6, -0.3, 0.0, 0.3, 0.6):
            b.box((x, -1.28, 3.5), (0.08, 0.04, 0.05), color=PAL["amber"], part=EMIT)

    return build_car(dict(
        name="halvorsen_titan18", display="Halvorsen Titan 18", brand="Halvorsen Freight", paint="#1E3F66",
        lower=cabbox, hw=1.3, chamfer=0.08,
        greenhouse=None,
        hood=dict(y0=-3.3, y1=-1.25, hw=0.68, lift=0.02, profile=hood_prof),
        doors=dict(y0=-1.1, y1=0.1, z0=1.25, z1=2.25),
        windshield=dict(a=(-1.12, 2.3), b=(-0.93, 3.3), hw_a=1.15, hw_b=1.15),
        bumper=dict(y0=-3.66, y1=-3.46, z0=0.62, z1=0.95, hw=1.25, bevel=0.06,
                    grille=dict(y0=-3.53, y1=-3.43, z0=0.98, z1=1.84, hw=0.68, cell="corrugated", tile=0.1, color=PAL["chrome"])),
        rear_bumper=None,
        headlights=[dict(x=s * 1.05, y=-3.52, z=1.12, w=0.26, h=0.16, shape="rect") for s in (1, -1)],
        taillights=[dict(x=s * 0.7, y=3.52, z=0.9, w=0.2, h=0.1) for s in (1, -1)],
        wheels=dict(r=0.52, w=0.32, w_rear=0.56, track=2.1, track_rear=1.82, front_y=-2.95, rear_y=1.6, rear2_y=2.9, style="truck"),
        exhaust=(1.15, 1.6, 4.0), seat_y=-0.45, seat_z=1.75, seat_x=0.55,
        body_extra=body_extra, roof_y=0.0,
        attach={"Attach.Roof": (0.0, 0.3, 3.95), "Attach.Cabin": (0.0, -0.5, 2.7), "Attach.Rear": (0.0, 3.5, 1.0),
                "Attach.Hitch": (0.0, 2.4, 1.24)},
        manifest={"tow_hitch": True},
    ))


@model(KIT)
def build_halvorsen_trailer():
    b = MeshBuilder()
    paint = dict(color=PAL["paint_base"], part=PAINT)
    b.box_minmax((-1.3, -7.0, 1.2), (1.3, 7.0, 4.1), color=PAL["white"], cell="corrugated", tile=0.9, faces_attrs={"bottom": dict(color=PAL["black"])})
    b.box_minmax((-1.32, -7.02, 3.95), (1.32, 7.02, 4.12), **paint)
    b.box_minmax((-1.32, -7.02, 1.15), (1.32, 7.02, 1.35), **paint)
    for s in (1, -1):
        if s > 0:
            b.text("HALVORSEN", (1.33, -4.6, 2.75), 0.8, right=(0, 1, 0), up=(0, 0, 1), depth=0.03, color="#1E3F66")
            b.text("FREIGHT", (1.33, -2.6, 1.75), 0.6, right=(0, 1, 0), up=(0, 0, 1), depth=0.03, color=PAL["brick_red"])
        else:
            b.text("HALVORSEN", (-1.33, 4.6, 2.75), 0.8, right=(0, -1, 0), up=(0, 0, 1), depth=0.03, color="#1E3F66")
            b.text("FREIGHT", (-1.33, 2.6, 1.75), 0.6, right=(0, -1, 0), up=(0, 0, 1), depth=0.03, color=PAL["brick_red"])
    # rear doors, bars, bumper
    b.box_minmax((-1.25, 7.0, 1.4), (-0.02, 7.04, 4.0), color=PAL["white"], cell="corrugated")
    b.box_minmax((0.02, 7.0, 1.4), (1.25, 7.04, 4.0), color=PAL["white"], cell="corrugated")
    for x in (-0.9, -0.35, 0.35, 0.9):
        b.beam((x, 7.07, 1.45), (x, 7.07, 3.95), 0.04, color=PAL["steel"])
    b.box((0, 7.05, 0.75), (2.3, 0.12, 0.14), color=PAL["black"])
    for s in (1, -1):
        b.box((s * 0.9, 7.03, 1.0), (0.3, 0.04, 0.12), color=PAL["tail_lamp"], part=EMIT)
    # landing gear, rails, axle frame
    for s in (1, -1):
        b.box((s * 0.9, -4.6, 0.6), (0.12, 0.12, 1.2), color=PAL["black"])
        b.box((s * 0.9, -4.6, 0.05), (0.3, 0.3, 0.1), color=PAL["black"])
        b.box_minmax((s * 0.45 - 0.08, 3.6, 0.9), (s * 0.45 + 0.08, 6.8, 1.2), color=PAL["black"])
    b.box((0, 5.15, 1.05), (2.0, 2.2, 0.1), color=PAL["black"])
    b.to_object("Body")
    r = 0.52
    for yy, sfx in ((4.5, ""), (5.8, "2")):
        add_wheel("Wheel.RL" + sfx, (0.91, yy, r), r, 0.56, "truck", 1)
        add_wheel("Wheel.RR" + sfx, (-0.91, yy, r), r, 0.56, "truck", -1)
    K.add_empty("Front", (0, -7.0, 2.6))
    K.add_empty("Attach.Hitch", (0, -6.2, 1.2))
    K.add_empty("Attach.Rear", (0, 7.1, 0.75))
    return K.export_model("halvorsen_trailer", KIT, display_name="Halvorsen Freight Trailer", extra={
        "kind": "trailer", "brand": "Halvorsen Freight", "paint": "#1E3F66", "wheel_radius": r, "wheels": 4,
        "extra_wheels": ["Wheel.RL2", "Wheel.RR2"], "track": 1.82, "wheelbase": 0.0})


# ---------------------------------------------------------------------------
# Rust Saints


@model(KIT)
def build_rust_saints_raider():
    axle = 0.35
    lower = outline(0.24, -2.32, 2.32, [(-1.45, 0.45, axle), (1.45, 0.45, axle)], [
        (2.38, 0.32), (2.42, 0.62), (2.38, 0.9), (1.4, 0.94), (-0.7, 0.94), (-0.9, 0.92), (-2.3, 0.86), (-2.4, 0.78),
        (-2.42, 0.36)])
    gh = [(-0.72, 0.9), (1.28, 0.9), (0.95, 1.35), (-0.25, 1.38)]
    rust_patch = dict(color=PAL["rust"], cell="rust")
    primer = dict(color="#8A8F8C", cell="grime")

    def body_extra(b, ctx):
        rng = random.Random(41)
        # welded scrap plates
        for s in (1, -1):
            for y0, y1, z0, z1 in ((-2.1, -1.1, 0.5, 0.82), (1.0, 2.2, 0.48, 0.85)):
                b.box_minmax((s * 0.96 - 0.02 if s > 0 else -0.98, y0, z0), (0.98 if s > 0 else -0.96 + 0.02, y1, z1), cell="rivets",
                             color=rng.choice([PAL["steel"], PAL["rust"], "#7D7466"]))
        # roof spikes and rack with junk
        for x in (-0.5, 0.0, 0.5):
            for y in (-0.1, 0.45):
                b.frustum((x, y, 1.38), (x, y, 1.6), 0.05, 0.0, 6, caps=False, color=PAL["steel"])
        b.box((0.2, 0.9, 1.42), (0.9, 0.5, 0.1), color=PAL["wood"], cell="wood")
        _t = MeshBuilder()
        _t.lathe([(0.2, -0.1), (0.33, -0.1), (0.35, 0.0), (0.33, 0.1), (0.2, 0.1)], axis="z", segments=12, caps=False, color=PAL["tyre"],
                 cell="tread")
        b.merge(_t, Matrix.Translation(Vector((-0.35, 0.95, 1.5))))
        # window cage over the side glass
        for s in (1, -1):
            for y in (-0.4, 0.0, 0.4, 0.8):
                b.beam((s * 0.86, y, 0.92), (s * 0.78, y - 0.05, 1.33), 0.03, color=PAL["black"])
        # tail pipe, side exhaust
        b.cylinder((0.6, 2.42, 0.3), 0.06, 0.25, "y", 8, color=PAL["rust"])
        # Rust Saints mark: a painted cross-wrench on the trunk
        b.beam((-0.25, 1.8, 0.95), (0.25, 2.2, 0.93), 0.06, 0.01, up=(0, 0, 1), color=PAL["white"])
        b.beam((0.25, 1.8, 0.95), (-0.25, 2.2, 0.93), 0.06, 0.01, up=(0, 0, 1), color=PAL["white"])

    def spikes(bb):
        for x in (-0.75, -0.45, -0.15, 0.15, 0.45, 0.75):
            bb.frustum((x, -2.5, 0.44), (x, -2.85, 0.44), 0.06, 0.0, 6, caps=False, color=PAL["steel"])
        bb.box((0, -2.52, 0.62), (1.6, 0.08, 0.25), color=PAL["rust"], cell="rivets")

    def door_extra(local, side):
        local.box((0.0, 0.62, 0.012), (0.7, 0.4, 0.02), **primer)

    def hood_extra(hb):
        hb.box((0.35, -1.6, top_z(lower, -1.6) + 0.06), (0.6, 0.6, 0.02), **rust_patch)

    return build_car(dict(
        name="rust_saints_raider", display="Rust Saints Raider", brand="Rust Saints", paint="#B4532A", kind="gang",
        lower=lower, hw=0.95, chamfer=0.05,
        greenhouse=gh, gh_hw=0.82, gh_taper=0.1, b_pillar=0.3,
        hood=dict(y0=-2.32, y1=-0.92, extra=hood_extra),
        doors=dict(y0=-0.66, y1=1.2, z0=0.34, z1=0.9, extra=door_extra),
        windshield=dict(a=(-0.7, 0.92), b=(-0.27, 1.36), hw_a=0.74, hw_b=0.68),
        bumper=dict(y0=-2.56, y1=-2.42, z0=0.32, z1=0.54, hw=0.95, attrs=dict(color=PAL["steel"], cell="rust"), extra=spikes,
                    grille=dict(y0=-2.46, y1=-2.38, z0=0.56, z1=0.76, hw=0.7, cell="corrugated", tile=0.12)),
        rear_bumper=dict(y0=2.38, y1=2.5, z0=0.32, z1=0.48, hw=0.92, attrs=dict(color=PAL["steel"], cell="rust")),
        headlights=[dict(x=s * 0.7, y=-2.44, z=0.68, r=0.09) for s in (1, -1)],
        taillights=[dict(x=s * 0.72, y=2.42, z=0.72, w=0.3, h=0.12) for s in (1, -1)],
        wheels=dict(r=0.35, w=0.24, track=1.56, front_y=-1.45, rear_y=1.45, style="steel"),
        exhaust=(0.6, 2.55, 0.3), seat_y=0.2, seat_z=0.45,
        body_extra=body_extra,
    ))


@model(KIT)
def build_rust_saints_towrig():
    """Boss: a tow-truck war-rig. Hook swings about its pivot (local X);
    the side fuel tanks and the rear winch are the weak points."""
    axle = 0.55
    bottom = 0.7
    cabbox = outline(1.15, -2.15, -0.55, [], [(-0.55, 3.0), (-0.75, 3.08), (-1.9, 3.08), (-2.15, 2.0)])
    hood_prof = outline(0.95, -4.15, -2.1, [], [(-2.1, 1.95), (-3.7, 1.88), (-4.1, 1.7), (-4.2, 1.1)])
    paint = dict(color=PAL["paint_base"], part=PAINT, cell="rust")
    hazard_y = PAL["mustard"]

    def body_extra(b, ctx):
        b.extrude_profile(hood_prof, 0.76, chamfer=0.08, edge_attrs=classify_lower(hood_prof, paint=paint), cap_attrs=dict(paint), **paint)
        # rails and the wrecker body (tool boxes) behind the cab
        for s in (1, -1):
            b.box_minmax((s * 0.45 - 0.09, -4.0, 0.7), (s * 0.45 + 0.09, 4.2, 1.0), color=PAL["black"])
            b.box_minmax((0.25 if s > 0 else -1.3, -0.45, 1.15), (1.3 if s > 0 else -0.25, 3.9, 1.85), cell="rivets",
                         **{k: v for k, v in paint.items() if k != "cell"})
            for y in (0.2, 1.4, 2.6):
                b.box_minmax((1.29 if s > 0 else -1.31, y, 1.25), (1.31 if s > 0 else -1.29, y + 0.9, 1.75), color=PAL["steel"],
                             cell="corrugated")
        b.box_minmax((-0.8, -0.45, 1.05), (0.8, 3.9, 1.15), color=PAL["black"], cell="rivets")
        # boom base turret
        b.cylinder((0, 1.0, 1.95), 0.55, 0.5, "z", 12, smooth=False, color=PAL["gunmetal"])
        # hazard stripes on the rear
        for k in range(6):
            x0 = -1.25 + k * 0.42
            b.box_minmax((x0, 3.9, 1.4), (x0 + 0.21, 3.92, 1.8), color=hazard_y)
        # welded cab armour: plates over the side windows with slits, roof spikes, light bar
        for s in (1, -1):
            b.box_minmax((s * 1.3 - 0.03 if s > 0 else -1.33, -2.0, 2.0), (1.33 if s > 0 else -1.3 + 0.03, -0.7, 2.9), color=PAL["steel"], cell="rivets")
            b.box_minmax((s * 1.33 - 0.005 if s > 0 else -1.34, -1.8, 2.45), (1.34 if s > 0 else -1.33 + 0.005, -0.9, 2.55), **GLASS_ATTR)
        for x in (-0.9, -0.45, 0.0, 0.45, 0.9):
            b.frustum((x, -1.3, 3.08), (x, -1.3, 3.35), 0.06, 0.0, 6, caps=False, color=PAL["steel"])
        # exhaust stacks
        for s in (1, -1):
            b.cylinder((s * 1.15, -0.4, 2.5), 0.1, 2.2, "z", 10, color=PAL["rust"])
            b.cylinder((s * 1.15, -0.4, 3.55), 0.12, 0.1, "z", 10, color=PAL["black"])
        # front fenders
        for s in (1, -1):
            fb = MeshBuilder()
            fb.extrude_profile([(-3.55, 0.95), (-2.25, 0.95), (-2.3, 1.15), (-2.6, 1.3), (-3.1, 1.3), (-3.45, 1.12)], 0.22, chamfer=0.04, **paint)
            b.merge(fb, Matrix.Translation(Vector((s * 1.12, 0, 0))))
        mirrors(b, 1.3, -2.05, 2.6, color=dict(color=PAL["black"]))
        # skull-free gang mark: crossed wrenches painted on the doors' armour
        for s in (1, -1):
            b.beam((s * 1.335, -1.75, 2.1), (s * 1.335, -0.95, 2.4), 0.08, 0.01, up=(s, 0, 0), color=PAL["white"])
            b.beam((s * 1.335, -0.95, 2.1), (s * 1.335, -1.75, 2.4), 0.08, 0.01, up=(s, 0, 0), color=PAL["white"])

    def plow(bb):
        prof = [(-4.6, 0.55), (-4.25, 0.55), (-4.25, 1.55), (-4.55, 1.45), (-4.75, 1.05)]
        pb = MeshBuilder()
        pb.extrude_profile(prof, 1.32, chamfer=0.04, color=PAL["steel"], cell="rivets")
        bb.merge(pb)
        for x in (-1.0, -0.5, 0.0, 0.5, 1.0):
            bb.frustum((x, -4.7, 1.05), (x, -5.0, 1.05), 0.07, 0.0, 6, caps=False, color=PAL["chrome"])
        for k in range(7):
            x0 = -1.3 + k * 0.38
            bb.box_minmax((x0, -4.62, 1.2), (x0 + 0.19, -4.58, 1.4), color=hazard_y)

    rig = build_car(dict(
        name="rust_saints_towrig", display="Rust Saints Tow Rig", brand="Rust Saints", paint="#7A3B1E", kind="boss",
        lower=cabbox, hw=1.3, chamfer=0.08, lower_edges=classify_lower(cabbox, paint=paint),
        greenhouse=None,
        hood=dict(y0=-4.05, y1=-2.15, hw=0.66, profile=hood_prof),
        doors=dict(y0=-2.0, y1=-0.8, z0=1.25, z1=1.95),
        windshield=dict(a=(-2.05, 2.35), b=(-1.88, 2.95), hw_a=1.1, hw_b=1.1),
        bumper=dict(y0=-4.62, y1=-4.25, z0=0.55, z1=0.75, hw=1.3, attrs=dict(color=PAL["steel"], cell="rivets"), extra=plow,
                    grille=dict(y0=-4.25, y1=-4.18, z0=1.0, z1=1.7, hw=0.66, cell="corrugated", tile=0.12, color=PAL["gunmetal"])),
        rear_bumper=dict(y0=3.9, y1=4.2, z0=0.6, z1=0.85, hw=1.3, attrs=dict(color=PAL["black"])),
        headlights=[dict(x=s * 0.95, y=-4.24, z=1.35, w=0.25, h=0.15, shape="rect") for s in (1, -1)] +
                   [dict(x=x, y=-1.3, z=3.12, w=0.22, h=0.08, shape="rect", color=PAL["amber"]) for x in (-0.68, -0.23, 0.23, 0.68)],
        taillights=[dict(x=s * 1.1, y=4.22, z=0.95, w=0.25, h=0.12) for s in (1, -1)],
        wheels=dict(r=0.55, w=0.36, w_rear=0.58, track=2.08, track_rear=1.86, front_y=-2.9, rear_y=1.7, rear2_y=3.0, style="steel"),
        exhaust=(1.15, -0.4, 3.6), seat_y=-1.4, seat_z=1.75, seat_x=0.55,
        body_extra=body_extra, roof_y=-1.3,
        attach={"Attach.Roof": (0.0, -1.3, 3.08), "Attach.Cabin": (0.0, -1.35, 2.5), "Attach.Rear": (0.0, 4.2, 0.72)},
        manifest={"weak_points": ["WeakPoint.TankL", "WeakPoint.TankR", "WeakPoint.Winch"], "hook_pivot_axis": "x"},
        pre_export=lambda ctx: _towrig_extras(),
    ))
    return rig


def _towrig_extras():
    """Hook and weak points, added by build_car's pre_export hook."""
    paint = dict(color=PAL["paint_base"], part=PAINT, cell="rust")
    pivot = Vector((0, 1.0, 2.2))
    h = MeshBuilder()
    tip = Vector((0, 3.65, 3.35))
    h.beam(pivot, tip, 0.34, 0.3, up=(1, 0, 0), color=PAL["mustard"], cell="rust")
    h.beam(pivot + Vector((0, 0.2, -0.3)), pivot + Vector((0, 1.4, 0.4)), 0.16, color=PAL["gunmetal"])  # hydraulic ram
    h.cylinder(pivot, 0.2, 0.5, "x", 10, smooth=False, color=PAL["gunmetal"])
    h.cylinder(tip, 0.18, 0.4, "x", 10, smooth=False, color=PAL["gunmetal"])
    h.beam(tip, tip + Vector((0, 0.05, -1.05)), 0.03, color=PAL["black"])  # cable
    hook = tip + Vector((0, 0.05, -1.1))
    h.box(hook + Vector((0, 0, 0.05)), (0.12, 0.2, 0.18), color=PAL["steel"])
    arc = [hook + Vector((0, math.sin(t) * 0.18, -0.12 - math.cos(t) * 0.18 + 0.18)) for t in [math.pi * k / 6 for k in range(7)]]
    for k in range(6):
        h.beam(arc[k], arc[k + 1], 0.07, color=PAL["steel"], extend=0.02)
    for k in range(5):  # hazard stripes on the boom
        p = pivot.lerp(tip, 0.15 + k * 0.17)
        h.beam(p - (tip - pivot).normalized() * 0.08, p + (tip - pivot).normalized() * 0.08, 0.36, 0.32, up=(1, 0, 0), color=PAL["black"])
    h.to_object("Hook", origin=pivot)
    for s, tag in ((1, "L"), (-1, "R")):
        c = Vector((s * 1.12, -1.4, 0.95))
        t = MeshBuilder()
        t.cylinder(c, 0.32, 1.1, "y", 14, color="#D8B43A", cell="rust")
        for k in range(4):
            t.cylinder(c + Vector((0, -0.4 + k * 0.27, 0)), 0.335, 0.08, "y", 14, smooth=False, color=PAL["black"])
        t.cylinder(c + Vector((s * 0.0, -0.1, 0.33)), 0.07, 0.08, "z", 8, color=PAL["neon_red"], part=EMIT)
        t.to_object("WeakPoint.Tank" + tag, origin=c)
    c = Vector((0, 4.05, 1.25))
    w = MeshBuilder()
    w.cylinder(c, 0.28, 1.1, "x", 14, smooth=False, color=PAL["brick_red"], cell="rust")
    for x in (-0.6, 0.6):
        w.cylinder(c + Vector((x, 0, 0)), 0.36, 0.08, "x", 14, smooth=False, color=PAL["gunmetal"])
    for k in range(5):
        w.cylinder(c + Vector((-0.4 + k * 0.2, 0, 0)), 0.3, 0.05, "x", 14, smooth=False, color=PAL["black"])
    w.cylinder(c + Vector((0, -0.05, 0.3)), 0.06, 0.06, "z", 8, color=PAL["neon_red"], part=EMIT)
    w.to_object("WeakPoint.Winch", origin=c)


# ---------------------------------------------------------------------------
# Rust Saints chopper


@model(KIT)
def build_rust_saints_bike():
    """Two wheels (Wheel.FL front, Wheel.RL rear). The contract's swap meshes
    map onto bike parts: Hood = fuel tank, Windshield = fairing screen,
    Door.L/R = saddlebags, Bumper.F = front fender with crash bar."""
    body = MeshBuilder()
    fr = 0.33
    rr = 0.34
    fy = -0.78
    ry = 0.68
    chrome = dict(color=PAL["chrome"])
    blk = dict(color=PAL["black"])
    # frame
    neck = Vector((0, -0.42, 0.95))
    seat = Vector((0, 0.2, 0.66))
    axle_r = Vector((0, ry, rr))
    body.beam(neck, (0, 0.05, 0.75), 0.06, **blk)
    body.beam(neck, (0, -0.05, 0.32), 0.06, **blk)
    body.beam((0, -0.05, 0.32), (0, 0.35, 0.3), 0.06, **blk)
    body.beam((0, 0.35, 0.3), axle_r, 0.05, **blk)
    body.beam((0, 0.05, 0.75), (0, 0.55, 0.7), 0.05, **blk)
    body.beam((0, 0.55, 0.7), axle_r, 0.05, **blk)
    # raked fork to the front hub
    for s in (1, -1):
        body.beam((s * 0.08, neck.y, neck.z), (s * 0.08, fy, fr), 0.045, **chrome)
    body.cylinder((0, neck.y, neck.z), 0.06, 0.2, "x", 8, **chrome)
    # V-twin engine
    for ang in (-28, 28):
        e = MeshBuilder()
        e.cylinder((0, 0, 0.16), 0.1, 0.32, "z", 10, smooth=False, **chrome)
        for k in range(4):
            e.cylinder((0, 0, 0.06 + k * 0.07), 0.125, 0.025, "z", 10, smooth=False, color=PAL["gunmetal"])
        body.merge(e, Matrix.Translation(Vector((0, 0.05, 0.33))) @ Matrix.Rotation(math.radians(ang), 4, "X"))
    body.box((0, 0.06, 0.3), (0.26, 0.42, 0.2), color=PAL["gunmetal"], bevel=0.03)
    # exhaust pipes along the right side
    body.beam((-0.15, -0.05, 0.55), (-0.2, 0.2, 0.28), 0.05, **chrome)
    body.beam((-0.2, 0.2, 0.28), (-0.22, 0.95, 0.32), 0.06, **chrome)
    body.beam((-0.15, 0.15, 0.6), (-0.24, 0.4, 0.38), 0.05, **chrome)
    body.beam((-0.24, 0.4, 0.38), (-0.26, 1.0, 0.42), 0.06, **chrome)
    # seat, sissy bar, rear fender
    body.box((0, 0.25, 0.7), (0.3, 0.45, 0.08), color=PAL["leather"], bevel=0.03)
    body.box((0, 0.5, 0.74), (0.22, 0.18, 0.08), color=PAL["leather"], bevel=0.02)
    for s in (1, -1):
        body.beam((s * 0.12, 0.62, 0.7), (s * 0.1, 0.72, 1.18), 0.025, **chrome)
    body.beam((0.1, 0.72, 1.18), (-0.1, 0.72, 1.18), 0.025, **chrome)
    fender = [(ry - 0.38, 0.55), (ry - 0.1, 0.72), (ry + 0.25, 0.68), (ry + 0.4, 0.45)]
    for i in range(len(fender) - 1):
        body.beam((0, fender[i][0], fender[i][1]), (0, fender[i + 1][0], fender[i + 1][1]), 0.22, 0.03, up=(0, 0, 1),
                  color=PAL["paint_base"], part=PAINT, extend=0.02)
    # ape-hanger bars and grips
    for s in (1, -1):
        body.beam((s * 0.08, neck.y - 0.02, neck.z + 0.05), (s * 0.16, neck.y - 0.08, 1.16), 0.025, **chrome)
        body.beam((s * 0.16, neck.y - 0.08, 1.16), (s * 0.34, neck.y + 0.05, 1.12), 0.025, **chrome)
        body.cylinder((s * 0.37, neck.y + 0.06, 1.12), 0.022, 0.1, "x", 6, **blk)
    # Rust Saints pennant on the sissy bar
    body.prism([(0, 0), (0.0, 0.18), (0.3, 0.09)], -0.005, 0.005, u=(0, 1, 0), w=(0, 0, 1), origin=(0.0, 0.72, 1.0),
               color=PAL["rust_orange"])
    body.to_object("Body")

    # tank (Hood)
    def tank(damaged=False):
        t = MeshBuilder()
        t.sphere((0, -0.15, 0.86), (0.15, 0.32, 0.12), 12, 8, **PAINT_ATTR)
        t.box((0, -0.15, 0.97), (0.06, 0.06, 0.03), **chrome)
        if damaged:
            crumple(t, 51, 0.04, (0, 0, 1), (0.05, -0.2, 0.95))
            scuff(t, 52)
        return t

    tank().to_object("Hood")
    tank(True).to_object("Hood.Damaged")

    def screen(cracked=False):
        s = MeshBuilder()
        top = neck + Vector((0, -0.12, 0.42))
        base = neck + Vector((0, -0.06, 0.12))
        s.quad((0.2, base.y, base.z), (-0.2, base.y, base.z), (-0.17, top.y, top.z), (0.17, top.y, top.z), expect=(0, -1, 0.3), **GLASS_ATTR)
        s.quad((0.2, base.y + 0.01, base.z), (0.17, top.y + 0.01, top.z), (-0.17, top.y + 0.01, top.z), (-0.2, base.y + 0.01, base.z),
               expect=(0, 1, -0.3), **GLASS_ATTR)
        if cracked:
            c = neck + Vector((0.05, -0.1, 0.3))
            for k in range(6):
                a = 2 * math.pi * k / 6
                s.beam(c + Vector((0, -0.006, 0)), c + Vector((math.cos(a) * 0.12, -0.006 - math.sin(a) * 0.02, math.sin(a) * 0.1)), 0.01, 0.003,
                       up=(0, -1, 0), color=PAL["white"])
        return s

    screen().to_object("Windshield")
    screen(True).to_object("Windshield.Cracked")

    for side, tag in ((1, "L"), (-1, "R")):
        def bag(damaged=False):
            b = MeshBuilder()
            b.box((side * 0.25, 0.55, 0.5), (0.14, 0.42, 0.28), color=PAL["leather"], bevel=0.04, cell="fabric")
            b.box((side * 0.32, 0.55, 0.55), (0.02, 0.3, 0.04), color=PAL["chrome"])
            if damaged:
                crumple(b, 60 + side, 0.03, (side, 0, 0), (side * 0.32, 0.55, 0.5))
                b.recolor(lambda f: setattr(f, "cell", "rust"))
            return b

        bag().to_object("Door." + tag)
        bag(True).to_object("Door.%s.Damaged" % tag)

    def front_fender(damaged=False):
        f = MeshBuilder()
        pts = arch(fy, fr + 0.06, fr - 0.05, fr, 6)
        for i in range(len(pts) - 1):
            f.beam((0, pts[i][0], pts[i][1]), (0, pts[i + 1][0], pts[i + 1][1]), 0.16, 0.025, up=(0, 0, 1), extend=0.01, **PAINT_ATTR)
        f.beam((0.22, -0.2, 0.42), (-0.22, -0.2, 0.42), 0.035, **chrome)  # crash bar
        for s in (1, -1):
            f.beam((s * 0.22, -0.2, 0.42), (s * 0.1, -0.05, 0.6), 0.03, **chrome)
        for x in (-0.05, 0.05):
            f.frustum((x, fy - 0.36, 0.55), (x, fy - 0.5, 0.58), 0.025, 0.0, 6, caps=False, color=PAL["steel"])
        if damaged:
            crumple(f, 71, 0.04, (0, -1, 0), (0.05, fy - 0.3, 0.55))
            scuff(f, 72)
        return f

    front_fender().to_object("Bumper.F")
    front_fender(True).to_object("Bumper.F.Damaged")

    lh = MeshBuilder()
    lh.cylinder((0, neck.y - 0.2, neck.z - 0.02), 0.09, 0.06, "y", 14, smooth=False, color=PAL["head_lamp"], part=EMIT)
    lh.cylinder((0, neck.y - 0.14, neck.z - 0.02), 0.11, 0.1, "y", 14, smooth=False, **chrome)
    lh.to_object("Light.Head")
    lt = MeshBuilder()
    lt.box((0, ry + 0.42, 0.5), (0.1, 0.04, 0.06), color=PAL["tail_lamp"], part=EMIT)
    lt.to_object("Light.Tail")

    add_wheel("Wheel.FL", (0, fy, fr), fr, 0.12, "bike", 1)
    add_wheel("Wheel.RL", (0, ry, rr), rr, 0.2, "bike", 1)

    nodes = {
        "Front": (0, fy - 0.5, 0.55),
        "Attach.Ram": (0, fy - 0.5, 0.55),
        "Attach.Grille": (0, neck.y - 0.22, neck.z - 0.02),
        "Attach.Hood": (0, -0.15, 0.98),
        "Attach.Roof": (0, 0.2, 1.2),
        "Attach.ArmorL": (0.33, 0.55, 0.5),
        "Attach.ArmorR": (-0.33, 0.55, 0.5),
        "Attach.Rear": (0, ry + 0.42, 0.5),
        "Attach.Cabin": (0, 0.15, 0.95),
        "Attach.Seat.Driver": (0, 0.18, 0.74),
        "Attach.Seat.Passenger": (0, 0.5, 0.8),
        "Attach.Headlight.L": (0.02, neck.y - 0.24, neck.z - 0.02),
        "Attach.Headlight.R": (-0.02, neck.y - 0.24, neck.z - 0.02),
        "Attach.Exhaust": (-0.26, 1.0, 0.42),
    }
    for k, v in nodes.items():
        K.add_empty(k, v)
    return K.export_model("rust_saints_bike", KIT, display_name="Rust Saints Chopper", extra={
        "kind": "gang", "brand": "Rust Saints", "paint": "#C25A26", "wheel_radius": fr, "wheel_radius_rear": rr,
        "wheelbase": round(ry - fy, 3), "track": 0.0, "wheels": 2})


# ---------------------------------------------------------------------------
# Wreck: burnt-out sedan (scenery)


@model(KIT)
def build_wreck_sedan():
    axle = 0.3
    lower = outline(0.16, -2.22, 2.22, [(-1.4, 0.42, axle), (1.4, 0.42, axle)], [
        (2.28, 0.25), (2.32, 0.6), (2.25, 0.86), (1.3, 0.9), (-0.7, 0.9), (-0.9, 0.86), (-2.2, 0.8), (-2.32, 0.7),
        (-2.3, 0.28)])
    gh = [(-0.7, 0.86), (1.2, 0.86), (0.9, 1.22), (-0.2, 1.25)]
    rng = random.Random(99)
    burnt = ["#3A2E28", "#5A3A26", "#2A2624", "#7A4A2A", "#4A4440"]
    b = MeshBuilder()
    b.extrude_profile(lower, 0.94, chamfer=0.05, color=burnt[0], cell="rust")
    b.extrude_profile(gh, 0.78, chamfer=0.04, taper=0.1, color=burnt[2], cell="rust", cap_attrs=dict(color="#141414"))
    # crush the roof and sag the body
    b.deform(lambda v: v + Vector((0, 0, -0.22 * max(0.0, (v.z - 0.95) / 0.3) * (1.0 - min(1.0, abs(v.y - 0.3) / 1.2)))))
    dark = K.hex_rgb("#141414")
    b.recolor(lambda f: None if f.color == dark else setattr(f, "color", K.hex_rgb(rng.choice(burnt))))
    crumple(b, 7, 0.08, (0, -1, 0), (0.3, -2.3, 0.6))
    # bare rims sunk into the dirt, popped hood
    for s in (1, -1):
        for yy in (-1.4, 1.4):
            rim = MeshBuilder()
            rim.cylinder((0, 0, 0), 0.24, 0.18, "x", 12, smooth=False, color="#5A5450", cell="rust")
            rim.cylinder((0.08, 0, 0), 0.1, 0.06, "x", 8, smooth=False, color="#3A3430")
            m = Matrix.Translation(Vector((s * 0.76, yy, 0.2)))
            if s < 0:
                m = m @ Matrix.Diagonal((-1, 1, 1, 1))
            b.merge(rim, m)
    hood = MeshBuilder()
    hood.box((0, 0, 0), (1.6, 1.2, 0.04), color=burnt[3], cell="rust")
    b.merge(hood, Matrix.Translation(Vector((0.05, -1.45, 1.15))) @ Matrix.Rotation(math.radians(-38), 4, "X"))
    b.to_object("Body")
    K.add_empty("Front", (0, -2.35, 0.5))
    return K.export_model("wreck_sedan", KIT, display_name="Burnt-out Sedan", extra={"kind": "wreck", "paint": "#3A2E28"})
