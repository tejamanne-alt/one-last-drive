"""
The land's own models (route66 kit), for the scenery the levels' land is dressed with off the road (Core/Scenery.cs):
the farmsteads' grain bins, stave silos, machine sheds and yard lights, round hay bales in the fields, and western
Oklahoma's wind turbines and oil pumpjacks. Built from parts like the rest of the kit (r66_common), lighter than the
roadside buildings since they stand a hundred metres and more off the road.

The turbine's blades and hub, and the pumpjack's walking beam, are each the model's Rotor: the game spins the
turbine's about its hub and rocks the pumpjack's about its bearing.
"""

from __future__ import annotations

import math

import numpy as np
from mathutils import Matrix, Vector

import bk_geo as G
import r66_common as C
from r66_common import *  # noqa: F401,F403
from r66_farm import concrete_tile, steel_tile

PI = math.pi

LAND_MAT = {
    "lgalv": (0, (0.66, 0.65, 0.62), "piece", 0.0), "lgalvd": (0, (0.46, 0.45, 0.43), "piece", 0.0),
    "lwhite": (0, (0.90, 0.90, 0.88), "piece", 0.0), "lgreen": (0, (0.24, 0.34, 0.26), "piece", 0.0),
    "lyellow": (0, (0.86, 0.68, 0.20), "piece", 0.0), "lpole": (0, (0.42, 0.33, 0.25), "piece", 0.15),
    "lconc": (0, (0.72, 0.70, 0.66), "grime", 0.0), "lred": (0, (0.62, 0.18, 0.14), "piece", 0.0),
    "beacon": (0, (1.0, 0.16, 0.10), "white", 0.0),
}
for _k, _v in LAND_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1
G.PART["beacon"] = 2       # glows at night: a turbine's red warning light


def _faces_where(tags, pred):
    return [f for f, s, i in tags if pred(s)]


# ---------------------------------------------------------------- tiles
def corrugated(base, size, seed, rib=0.2, seams=0.86, rust=0.35, vertical=True):
    """Corrugated sheet steel (absolute colour): ribs every `rib` metres, sheet laps every `seams` metres the other
    way, rust at the laps and in runs."""
    def f(U, V, w, h):
        wm, hm = size
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        a = (U * wm) if vertical else (V * hm)
        b = (V * hm) if vertical else (U * wm)
        shade = 0.86 + 0.14 * np.cos(2 * PI * a / rib)
        sub *= shade[..., None]
        lap = np.minimum(b % seams, seams - b % seams)
        px = (hm if vertical else wm) / max(h if vertical else w, 1)
        sub = C._mul(sub, C._ss(px * 2.0, px * 0.4, lap), (0.7, 0.66, 0.62), 0.7)
        return C.weather(sub, U, V, size, seed, rust=rust, chip=0.1, dirt=0.35, scratch=0.1, streak=0.6, periodic=True)
    return f


def _straw_side(U, V, w, h):
    """A round bale's rolled face: straw in long strands round it, the net wrap's faint lines, sun-bleached on top."""
    H_, W_ = U.shape
    base = np.array((0.80, 0.66, 0.38), np.float32)
    n = C.fbm(H_, W_, 6, 60, 501, 4, True)
    strands = C.pnoise(H_, W_, 4, 240, 502, True)
    sub = np.ones(U.shape + (3,), np.float32) * base
    sub *= (0.82 + 0.22 * n + 0.12 * strands)[..., None]
    net = (np.abs(((V * 9) % 1.0) - 0.5) < 0.04)
    sub = np.where(net[..., None], sub * 0.93, sub)
    return sub


def _straw_end(U, V, w, h):
    """A round bale's end: the spiral of its rolled layers, darker at the core."""
    X, Y = U - 0.5, V - 0.5
    r = np.hypot(X, Y) * 2
    a = np.arctan2(Y, X)
    spiral = np.cos(2 * PI * (r * 7 + a / (2 * PI)))
    n = C.fbm(*U.shape, 12, 12, 503, 3)
    sub = np.ones(U.shape + (3,), np.float32) * np.array((0.76, 0.62, 0.36), np.float32)
    sub *= (0.84 + 0.1 * spiral + 0.12 * n)[..., None]
    sub *= (0.8 + 0.2 * np.clip(r, 0, 1))[..., None]
    return sub


def _stave_skin(size, seed):
    """A concrete stave silo's skin: staves laid like bricks, 0.76 m by 0.25 m, the steel hoops every 0.6 m, streaks
    from the dome down."""
    conc = concrete_tile(size, seed, base=(0.78, 0.76, 0.70), lift=100.0)

    def f(U, V, w, h):
        wm, hm = size
        sub = conc(U, V, w, h)
        x, z = U * wm, V * hm
        row = np.floor(z / 0.25)
        xs = x + (row % 2) * 0.38
        jv = np.minimum(xs % 0.76, 0.76 - xs % 0.76)
        jh = np.minimum(z % 0.25, 0.25 - z % 0.25)
        px = hm / max(h, 1)
        sub = C._mul(sub, np.maximum(C._ss(px * 1.5, px * 0.3, jv), C._ss(px * 1.5, px * 0.3, jh)), (0.82, 0.8, 0.76), 0.8)
        hoop = np.minimum(z % 0.6, 0.6 - z % 0.6)
        sub = C._mul(sub, C._ss(px * 1.8, px * 0.4, hoop), (0.5, 0.45, 0.4), 0.85)
        return sub
    return f


# ---------------------------------------------------------------- the grain bin
GB = {"r": 4.6, "eave": 6.4, "peak": 8.95}


def m_grain_bin(B):
    """A corrugated steel grain bin: a concrete ring footing, the ribbed wall in sheet rings, a lipped eave, the
    ribbed cone roof up to its cap and fill ring, a ladder up the side and over the roof, a man door, an aeration
    fan on its transition at the foot."""
    r, ez, pz = GB["r"], GB["eave"], GB["peak"]
    prof = [(r + 0.18, 0.0), (r + 0.18, 0.22), (r, 0.22), (r, ez), (r + 0.14, ez + 0.06), (r + 0.06, ez + 0.14),
            (0.75, pz - 0.15), (0.75, pz + 0.05), (0.55, pz + 0.12), (0.0, pz + 0.14)]
    bm, tags = lathe(prof, 40, "tex", phase=0.0)
    foot = _faces_where(tags, lambda s: s in (0, 1))
    wall = _faces_where(tags, lambda s: s == 2)
    lip = _faces_where(tags, lambda s: s in (3, 4))
    roof = _faces_where(tags, lambda s: s == 5)
    cap = _faces_where(tags, lambda s: s >= 6)
    setmat(bm, "lconc", foot)
    setmat(bm, "lgalv", lip + cap)
    cyl_uv(bm, "gb_wall", 0, 0, 0.22, ez, faces=wall)
    cyl_uv(bm, "gb_roof", 0, 0, ez, pz, faces=roof)
    B.add(bm)
    # the ladder up the wall, then up the roof to the cap
    a = 0.35
    cx, cy = math.cos(a), math.sin(a)
    for side in (-0.22, 0.22):
        px, py = -cy * side, cx * side
        B.add(tube([((r + 0.25) * cx + px, (r + 0.25) * cy + py, 0.6), ((r + 0.25) * cx + px, (r + 0.25) * cy + py, ez + 0.4)], 0.025, "lgalvd", 5))
        B.add(tube([((r + 0.25) * cx + px, (r + 0.25) * cy + py, ez + 0.4), (1.0 * cx + px, 1.0 * cy + py, pz)], 0.022, "lgalvd", 5))
    for z in np.arange(0.9, ez + 0.2, 0.32):
        B.add(tube([((r + 0.25) * cx - cy * 0.22, (r + 0.25) * cy + cx * 0.22, z), ((r + 0.25) * cx + cy * 0.22, (r + 0.25) * cy - cx * 0.22, z)], 0.014, "lgalvd", 4))
    # a man door
    door = box((-0.4, -0.06, 0.4), (0.4, 0.06, 1.9), "lgalvd")
    B.add(xform(door, T(r * math.cos(-0.9), r * math.sin(-0.9), 0) @ R(-0.9 + PI / 2, "Z")))
    # the aeration fan on its transition
    ang = PI + 0.4
    fx, fy = (r + 0.7) * math.cos(ang), (r + 0.7) * math.sin(ang)
    duct = box((-0.6, -0.5, 0.3), (0.6, 0.5, 1.4), "lgalv")
    B.add(xform(duct, T(fx, fy, 0) @ R(ang + PI / 2, "Z")))
    fan = cap_lathe([(0.0, 0.0), (0.62, 0.0), (0.62, 0.7), (0.5, 0.75), (0.0, 0.75)], 18, "lgalvd")
    B.add(xform(fan, T((r + 1.4) * math.cos(ang), (r + 1.4) * math.sin(ang), 0.85) @ R(ang - PI / 2, "Z") @ R(PI / 2, "X")))


# ---------------------------------------------------------------- the stave silo
SS = {"r": 3.0, "top": 18.0}


def m_stave_silo(B):
    """A concrete stave silo: the staves banded by steel hoops on a footing, a galvanised dome, the chute up its side
    with its roof hood, and the ladder inside the chute's cage."""
    r, top = SS["r"], SS["top"]
    prof = [(r + 0.15, 0.0), (r + 0.15, 0.3), (r, 0.3), (r, top), (r + 0.1, top + 0.05), (r * 0.82, top + 1.2),
            (r * 0.45, top + 2.1), (0.4, top + 2.4), (0.0, top + 2.45)]
    bm, tags = lathe(prof, 32, "tex", phase=0.0)
    setmat(bm, "lconc", _faces_where(tags, lambda s: s in (0, 1)))
    cyl_uv(bm, "ss_wall", 0, 0, 0.3, top, faces=_faces_where(tags, lambda s: s == 2))
    setmat(bm, "lgalv", _faces_where(tags, lambda s: s >= 3))
    B.add(bm)
    # the chute: a narrow box up the side, open-fronted, with its hood over the eave
    chute = box((-0.42, -0.32, 0.3), (0.42, 0.32, top + 0.6), "lgalv")
    B.add(xform(chute, T(r + 0.3, 0, 0)))
    hood = box((-0.5, -0.4, top + 0.6), (0.9, 0.4, top + 1.5), "lgalvd")
    B.add(xform(hood, T(r + 0.2, 0, 0)))


# ---------------------------------------------------------------- the machine shed
MS = {"W": 18.0, "D": 12.0, "E": 5.4, "RH": 1.5}


def m_machine_shed(B):
    """A steel machine shed (a pole barn): ribbed walls in barn red on a concrete curb, white corner and eave trim, a
    galvanised gable roof with a ridge cap, a wide sliding door in the front and a man door beside it."""
    W, D, E, RH = MS["W"], MS["D"], MS["E"], MS["RH"]
    hx, hy = W / 2, D / 2
    B.add(box((-hx - 0.05, -hy - 0.05, 0.0), (hx + 0.05, hy + 0.05, 0.25), "lconc"))
    walls = box((-hx, -hy, 0.25), (hx, hy, E), "tex", skip=("-z", "+z"))
    box_uv_m(walls, "ms_wall", (2 * (W + D), E))
    B.add(walls)
    # gable ends: triangles over the end walls
    for sx in (-1, 1):
        tri = bm_from([(sx * hx, -hy, E), (sx * hx, hy, E), (sx * hx, 0.0, E + RH)], [[0, 1, 2] if sx > 0 else [0, 2, 1]], "tex")[0]
        plane_uv(tri, "ms_wall", 1, 2, (-hy, E), (hy, E + RH))
        B.add(tri)
    # the roof: two slopes with an overhang, a ridge cap
    ov = 0.35
    for sy in (-1, 1):
        y0, y1 = 0.0, sy * (hy + ov)
        z1 = E - RH * ov / hy
        V = [(-hx - ov, y0, E + RH), (hx + ov, y0, E + RH), (hx + ov, y1, z1), (-hx - ov, y1, z1)]
        F = [[0, 1, 2, 3]] if sy < 0 else [[0, 3, 2, 1]]
        sl = bm_from(V, F, "tex")[0]
        plane_uv(sl, "ms_roof", 0, 1, (-hx - ov, -hy - ov), (hx + ov, hy + ov))
        B.add(sl)
        under = bm_from([(p[0], p[1], p[2] - 0.08) for p in V], [list(reversed(F[0]))], "lgalvd")[0]
        B.add(under)
    B.add(xform(cbox2((-hx - ov, -0.25, -0.05), (hx + ov, 0.25, 0.12), 0.04, "lgalv"), T(0, 0, E + RH - 0.02)))
    # trim: corners and eaves in white
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.add(box((sx * hx - 0.12, sy * hy - 0.12, 0.25), (sx * hx + 0.12, sy * hy + 0.12, E), "lwhite"))
    for sy in (-1, 1):
        B.add(box((-hx - 0.1, sy * hy - 0.1, E - 0.2), (hx + 0.1, sy * hy + 0.1, E), "lwhite"))
    # the sliding door on the front (-y): two leaves on a track, X braces in white, and a man door
    dw, dh = 9.6, 4.6
    B.add(box((-dw / 2 - 0.3, -hy - 0.22, dh + 0.05), (dw / 2 + 0.3, -hy - 0.05, dh + 0.3), "lgalvd"))
    for k in (-1, 1):
        x0, x1 = (-dw / 2, 0.0) if k < 0 else (0.0, dw / 2)
        leaf = box((x0 + 0.02, -hy - 0.2, 0.25), (x1 - 0.02, -hy - 0.08, dh), "tex")
        box_uv_m(leaf, "ms_door", (dw / 2, dh))
        B.add(leaf)
        for a, b in (((x0, 0.3), (x1, dh - 0.1)), ((x0, dh - 0.1), (x1, 0.3))):
            B.add(beam((a[0], -hy - 0.22, a[1]), (b[0], -hy - 0.22, b[1]), 0.12, 0.04, "lwhite"))
        B.add(box((x0, -hy - 0.24, 0.25), (x1, -hy - 0.2, 0.4), "lwhite"))
        B.add(box((x0, -hy - 0.24, dh - 0.15), (x1, -hy - 0.2, dh), "lwhite"))
    B.add(box((hx - 3.0, -hy - 0.12, 0.25), (hx - 2.1, -hy - 0.04, 2.3), "lwhite"))


def beam(p0, p1, sw, sh, mat, up=None):
    """A straight member of rectangular section sw x sh between two points."""
    p0, p1 = Vector(p0), Vector(p1)
    t = (p1 - p0).normalized()
    u = Vector(up) if up else (Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0)))
    sec = [(-sw / 2, -sh / 2), (sw / 2, -sh / 2), (sw / 2, sh / 2), (-sw / 2, sh / 2)]
    return sweep([p0, p1], u, sec, mat, caps=True)


# ---------------------------------------------------------------- the round hay bale
def m_hay_bale(B):
    """A round bale lying on its side: 1.6 m across and 1.5 m wide, the rolled face slightly barrelled and flattened
    where it sits."""
    rr, hw = 0.8, 0.75
    prof = [(0.0, -hw), (rr * 0.9, -hw), (rr * 0.98, -hw + 0.05), (rr, -hw + 0.2), (rr * 1.02, 0.0), (rr, hw - 0.2),
            (rr * 0.98, hw - 0.05), (rr * 0.9, hw), (0.0, hw)]
    bm, tags = lathe(prof, 24, "tex", phase=0.0)
    ends = _faces_where(tags, lambda s: s in (0, len(prof) - 2))
    side = _faces_where(tags, lambda s: s not in (0, len(prof) - 2))
    cyl_uv(bm, "hb_side", 0, 0, -hw, hw, faces=side)
    plane_uv(bm, "hb_end", 0, 1, (-rr, -rr), (rr, rr), faces=ends)
    # on its side, axis along x, sitting on the ground (squashed a little where it rests)
    xform(bm, T(0, 0, rr * 0.96) @ R(PI / 2, "Y"))
    for v in bm.verts:
        if v.co.z < 0.12:
            v.co.z = 0.12 - (0.12 - v.co.z) * 0.4
    B.add(bm)


# ---------------------------------------------------------------- the wind turbine
WT = {"hub": 80.0, "blade": 44.0, "hub_y": -6.2}


def m_wind_turbine(B):
    """A three-blade wind turbine: a tapering white tower on its footing, the nacelle with its cooler and the red
    warning light on top, the spinner and three blades (the Rotor) turning about the hub."""
    hz, L, hy = WT["hub"], WT["blade"], WT["hub_y"]
    tower = [(2.3, 0.0), (2.3, 0.4), (2.1, 0.4), (1.9, 20.0), (1.65, 50.0), (1.35, hz - 2.2), (1.3, hz - 1.8), (0.0, hz - 1.8)]
    bm, tags = lathe(tower, 20, "lwhite", phase=0.0)
    setmat(bm, "lconc", _faces_where(tags, lambda s: s in (0, 1)))
    B.add(bm)
    B.add(_nacelle(hz, hy))
    B.add(box((-0.25, 3.0, hz + 1.8), (0.25, 3.5, hz + 2.3), "beacon"))
    B.add(box((-0.7, 2.2, hz + 1.8), (0.7, 3.6, hz + 2.1), "lwhite"))
    RB = C.part(B, "Rotor")
    spinner = cap_lathe([(1.6, 0.0), (1.5, 1.2), (1.0, 2.3), (0.4, 2.9), (0.0, 3.0)], 16, "lwhite")
    RB.add(xform(spinner, T(0, hy + 0.6, hz) @ R(PI / 2, "X")))
    for k in range(3):
        a = 2 * PI * k / 3
        # a blade: root to tip along +z in its own frame, chord along x, thin in y, twisted a little toward the tip
        sec = []
        n = 9
        for i in range(n):
            t = i / (n - 1)
            z = 1.4 + t * (L - 1.4)
            chord = 3.2 * (1 - t) ** 0.8 + 0.6 if t > 0.08 else 1.8 + t * 10
            sec.append((z, chord))
        V, F = [], []
        for i, (z, c) in enumerate(sec):
            tw = math.radians(14 * (1 - i / (n - 1)))
            for (u, w_) in ((-0.35 * c, 0.0), (0.65 * c, 0.0), (0.2 * c, 0.18 * c * (1 - i / n) + 0.05), (-0.2 * c, 0.12 * c * (1 - i / n) + 0.04)):
                V.append((u * math.cos(tw) - w_ * math.sin(tw), u * math.sin(tw) + w_ * math.cos(tw), z))
        for i in range(n - 1):
            for j in range(4):
                a0, a1 = i * 4 + j, i * 4 + (j + 1) % 4
                F.append([a0, a1, a1 + 4, a0 + 4])
        F.append([3, 2, 1, 0])
        F.append([(n - 1) * 4, (n - 1) * 4 + 1, (n - 1) * 4 + 2, (n - 1) * 4 + 3])
        bb = bm_from(V, F, "lwhite")[0]
        fix_normals(bb)
        RB.add(xform(bb, T(0, hy, hz) @ R(a, "Y")))
    return RB, (0.0, hy, hz)


def _nacelle(hz, hy):
    """The nacelle: a rounded box from just behind the hub back over the tower."""
    nb = cbox2((-1.8, hy + 1.6, hz - 1.7), (1.8, 4.4, hz + 1.8), 0.45, "lwhite")
    return nb


# ---------------------------------------------------------------- the pumpjack
PJ = {"pivot_z": 4.2, "beam": 7.6, "shaft": (2.7, 1.25)}


def _side(pts, hw, mat):
    """A plate of outline pts in the side view (y, z), hw either side of x = 0, its edge faces smooth where the
    outline curves (a horsehead's face)."""
    bm = prism(pts, -hw, hw, mat, caps=(True, True))
    xform(bm, Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))))   # (y, z, x) to (x, y, z)
    bm.normal_update()
    return bm


def m_pumpjack(B):
    """An oil pumpjack (a nodding donkey): a skid, the samson post's A-frame, the gearbox on its pedestal with a crank
    and a counterweight either side, and the walking beam (the Rotor) with the pitman arms down to the cranks and the
    horsehead over the well, its bridle's two wire ropes over its face to the carrier bar and the polished rod.
    The horsehead's face is an arc about the beam's bearing, so the ropes leave it plumb over the well at any nod; it
    was a yellow box (preview close-up, 15 Dec 2026)."""
    pz, bl = PJ["pivot_z"], PJ["beam"]
    sy, sz = PJ["shaft"]
    R = bl * 0.5 + 0.95                                        # the bearing to the polished rod
    B.add(box((-0.55, -3.6, 0.0), (0.55, 3.4, 0.35), "lgreen"))
    for sx in (-1, 1):
        B.add(beam((sx * 0.55, -0.9, 0.35), (sx * 0.12, 0.0, pz - 0.2), 0.16, 0.16, "lgreen"))
        B.add(beam((sx * 0.55, 0.9, 0.35), (sx * 0.12, 0.0, pz - 0.2), 0.16, 0.16, "lgreen"))
    B.add(box((-0.3, -0.25, pz - 0.35), (0.3, 0.25, pz - 0.1), "lgalvd"))
    # the gearbox on its pedestal, the crankshaft through it, and a crank either side: an arm and a counterweight
    # (a ring's sector, as cast) pointing down and back
    B.add(box((-0.45, sy - 0.45, 0.35), (0.45, sy + 0.45, 0.62), "lgreen"))
    B.add(cbox2((-0.55, sy - 0.5, 0.62), (0.55, sy + 0.5, sz + 0.42), 0.14, "lgreen"))
    B.add(tube([(-0.86, sy, sz), (0.86, sy, sz)], 0.09, "lgalvd", 8))
    ca = math.radians(55.0)                                    # the crank from straight down toward the back
    for sx in (-1, 1):
        arm = [(sy - 0.14 * math.cos(ca), sz - 0.14 * math.sin(ca)), (sy + 0.14 * math.cos(ca), sz + 0.14 * math.sin(ca)),
               (sy + 0.62 * math.sin(ca) + 0.1 * math.cos(ca), sz - 0.62 * math.cos(ca) + 0.1 * math.sin(ca)),
               (sy + 0.62 * math.sin(ca) - 0.1 * math.cos(ca), sz - 0.62 * math.cos(ca) - 0.1 * math.sin(ca))]
        B.add(xform(_side(arm, 0.05, "lgalvd"), T(sx * 0.70, 0, 0)))
        seg = [(sy + r * math.sin(ca + w), sz - r * math.cos(ca + w))
               for r, ws in ((1.05, (-0.42, -0.21, 0.0, 0.21, 0.42)), (0.5, (0.42, -0.42))) for w in ws]
        B.add(xform(_side(seg, 0.08, "lgreen"), T(sx * 0.70, 0, 0)))
    # the wellhead and its stuffing box
    B.add(xform(cap_lathe([(0.22, 0.0), (0.22, 0.7), (0.1, 0.8), (0.1, 1.5), (0.0, 1.5)], 10, "lgalvd"), T(0, -R, 0)))
    RB = C.part(B, "Rotor")
    RB.add(box((-0.18, -bl * 0.5 + 0.3, pz), (0.18, bl * 0.5, pz + 0.45), "lgreen"))
    # the horsehead: its face an arc of R about the bearing from 12 degrees over the beam to 22 under it, its back
    # running in to the beam's end
    arc = [(-R * math.cos(math.radians(a)), pz + R * math.sin(math.radians(a))) for a in range(12, -23, -4)]
    head = [(-R * math.cos(math.radians(12)) + 0.45, pz + 1.02)] + arc + [(-R + 0.55, pz - 1.6), (-bl * 0.5 + 0.35, pz - 0.05),
                                                                         (-bl * 0.5 + 0.35, pz + 0.5)]
    hb = _side(head, 0.3, "lyellow")
    ls = L(hb)[1]
    for f in hb.faces:
        f[ls] = 1 if f.normal.y < -0.85 else 0
    RB.add(hb)
    # the bridle: two wire ropes from the head's top over its face, then plumb to the carrier bar; the polished rod
    # below it to the stuffing box
    for x in (-0.13, 0.13):
        rope = [(x, -(R + 0.04) * math.cos(math.radians(a)), pz + (R + 0.04) * math.sin(math.radians(a))) for a in (11, 8, 5, 2, 0)]
        RB.add(tube(rope + [(x, -R - 0.04, 2.15)], 0.035, "lgalvd", 4))
    RB.add(box((-0.2, -R - 0.1, 2.05), (0.2, -R + 0.02, 2.17), "lgalvd"))
    RB.add(tube([(0, -R, 2.05), (0, -R, 1.55)], 0.04, "lgalv", 6))
    # the equaliser at the beam's back end and the pitman arms down to the cranks' pins
    RB.add(box((-0.92, bl * 0.5 - 0.6, pz - 0.2), (0.92, bl * 0.5, pz + 0.1), "lgreen"))
    pin = (sy + 0.55 * math.sin(ca), sz - 0.55 * math.cos(ca))
    for sx in (-1, 1):
        RB.add(beam((sx * 0.84, bl * 0.5 - 0.3, pz - 0.1), (sx * 0.84, pin[0], pin[1]), 0.12, 0.1, "lgalvd"))
    return RB, (0.0, 0.0, pz)


# ---------------------------------------------------------------- the yard light
def m_yard_light(B):
    """A farmyard light: a creosoted pole with a short arm and a cobra-head lamp that glows at night, its
    transformer can and the service drop."""
    B.add(tube([(0, 0, 0.0), (0, 0, 9.0)], 0.13, "lpole", 8))
    B.add(tube([(0, 0, 8.3), (0, -1.5, 8.5)], 0.04, "lgalvd", 6))
    head = cap_lathe([(0.0, 0.0), (0.22, 0.02), (0.26, 0.25), (0.18, 0.55), (0.0, 0.6)], 10, "lgalv")
    B.add(xform(head, T(0, -1.55, 8.5) @ R(PI / 2, "X")))
    B.add(box((-0.18, -1.95, 8.36), (0.18, -1.45, 8.42), "lamp"))
    B.add(xform(cap_lathe([(0.0, 0.0), (0.24, 0.0), (0.26, 0.7), (0.0, 0.72)], 10, "lgalvd"), T(0.32, 0, 6.8)))


# ---------------------------------------------------------------- specs
SPECS = {
    "grain_bin": Spec("grain_bin", "Grain Bin", "farm", m_grain_bin, (9.6, 9.6, 6.4, 2.6), atlas=1024, ppm=40,
                      tiles=[("gb_wall", 768, 192, corrugated((0.72, 0.71, 0.68), (2 * PI * GB["r"], GB["eave"]), 601, rib=0.25)),
                             ("gb_roof", 768, 96, corrugated((0.70, 0.69, 0.66), (2 * PI * GB["r"], 3.0), 602, rib=0.5, seams=9.0))],
                      footprint=(9.6, 9.6), centre=(0.0, 0.0)),
    "stave_silo": Spec("stave_silo", "Stave Silo", "farm", m_stave_silo, (6.4, 6.4, 18.0, 2.4), atlas=1024, ppm=30,
                       tiles=[("ss_wall", 512, 512, _stave_skin((2 * PI * SS["r"], SS["top"]), 611))],
                       footprint=(6.4, 6.4), centre=(0.0, 0.0)),
    "machine_shed": Spec("machine_shed", "Machine Shed", "farm", m_machine_shed, (MS["W"], MS["D"], MS["E"], MS["RH"]),
                         atlas=1024, ppm=30,
                         tiles=[("ms_wall", 768, 128, corrugated((0.62, 0.20, 0.16), (2 * (MS["W"] + MS["D"]), MS["E"]), 621, rib=0.23, seams=99.0)),
                                ("ms_roof", 384, 256, corrugated((0.70, 0.69, 0.66), (MS["W"] + 0.7, MS["D"] + 0.7), 622, rib=0.23, seams=99.0, vertical=False)),
                                ("ms_door", 192, 192, corrugated((0.64, 0.22, 0.17), (MS["W"] / 2, 4.6), 623, rib=0.23, seams=99.0))],
                         footprint=(MS["W"], MS["D"])),
    "hay_bale": Spec("hay_bale", "Round Hay Bale", "farm", m_hay_bale, (1.5, 1.6, 1.6, 0.0), atlas=512, ppm=60,
                     tiles=[("hb_side", 256, 128, _straw_side), ("hb_end", 128, 128, _straw_end)], footprint=(1.5, 1.6)),
    "wind_turbine": Spec("wind_turbine", "Wind Turbine", "landmark", m_wind_turbine, (4.6, 10.0, 80.0, 0.0), atlas=512,
                         ppm=10, tiles=[], footprint=(4.6, 4.6), centre=(0.0, 0.0)),
    "pumpjack": Spec("pumpjack", "Oil Pumpjack", "prop", m_pumpjack, (1.6, 8.5, 5.2, 0.0), atlas=512, ppm=30, tiles=[],
                     footprint=(1.6, 7.2), centre=(0.0, 0.0)),
    "yard_light": Spec("yard_light", "Yard Light", "prop", m_yard_light, (0.6, 2.0, 9.0, 0.0), atlas=512, ppm=30, tiles=[],
                       footprint=(0.4, 0.4), centre=(0.0, 0.0)),
}
