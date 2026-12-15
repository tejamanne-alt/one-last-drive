"""Route66 props modelled from parts after their reference sheets (art/references/<name>_views.png): the oil drum, the
two pickups (car battery, jerry can), the water tower and the farm windmill. route66_structures.py merges SPECS.

Same method and conventions as route66_structures.py (see r66_common.py): metres, Z up, the front looking along -Y;
r66_common.build centres the ground plan on the origin. Round things are lathes built with phase 0 (a ring of
vertices on the seam) and wrapped into their own painted tiles with cyl_uv; small parts take the kit's wear tile.
"""

from __future__ import annotations

import math

import numpy as np
from mathutils import Matrix, Vector

import bk_geo as G
import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi

# The props' own colours (sRGB): (part, colour, uv mode, gradient), as r66_common.R66_MAT.
PROPS_MAT = {
    "twleg": (0, (0.55, 0.62, 0.66), "piece", 0.0), "twrod": (0, (0.42, 0.46, 0.48), "piece", 0.0),
    "twdeck": (0, (0.46, 0.48, 0.49), "piece", 0.0), "twrail": (0, (0.52, 0.57, 0.60), "piece", 0.0),
    "galvr": (0, (0.62, 0.59, 0.54), "piece", 0.0), "galvd": (0, (0.45, 0.42, 0.38), "piece", 0.0),
    "drumb": (0, (0.36, 0.48, 0.60), "piece", 0.0), "canred": (0, (0.60, 0.13, 0.11), "piece", 0.0),
    "batblk": (0, (0.14, 0.14, 0.14), "piece", 0.0), "batred": (0, (0.66, 0.14, 0.12), "white", 0.0),
    "batcap": (0, (0.10, 0.10, 0.10), "white", 0.0),
    "jbsteel": (0, (0.32, 0.22, 0.16), "piece", 0.0),
}
for _k, _v in PROPS_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1


# ---------------------------------------------------------------- helpers
def beam(p0, p1, sw, sh, mat, up=None):
    """A straight member of rectangular section sw x sh between two points."""
    p0, p1 = Vector(p0), Vector(p1)
    t = (p1 - p0).normalized()
    u = Vector(up) if up else (Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0)))
    sec = [(-sw / 2, -sh / 2), (sw / 2, -sh / 2), (sw / 2, sh / 2), (-sw / 2, sh / 2)]
    return sweep([p0, p1], u, sec, mat, caps=True)


def ring_path(r, z, n=32, cx=0.0, cy=0.0, a0=0.0, a1=2 * PI):
    return [(cx + r * math.cos(a0 + (a1 - a0) * k / n), cy + r * math.sin(a0 + (a1 - a0) * k / n), z) for k in range(n + 1)]


def lerp(a, b, t):
    return Vector(a) + (Vector(b) - Vector(a)) * t


def inset_poly(pts, d):
    """Offset a convex counter-clockwise outline inward by d (outward for d < 0), mitred at each corner."""
    n = len(pts)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(pts[i - 1]), Vector(pts[i]), Vector(pts[(i + 1) % n])
        e0, e1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((-e0.y, e0.x)), Vector((-e1.y, e1.x))      # inward normals (CCW outline)
        m = n0 + n1
        m = m / max(m.dot(n1), 1e-4) if m.length > 1e-6 else n1
        q = p1 + m * d
        out.append((q.x, q.y))
    return out


def outline_loft(pts, rings, mat, side_region=None, cap_mat=None, cap_uv=None, y_range=(0.0, 1.0)):
    """A slab whose front outline pts (x, z; convex, counter-clockwise seen from -Y) is lofted along Y through rings
    [(y, inset)]: rounded edges, seams. Sides UV-wrapped into side_region (u round the outline, v across y); the
    two caps (first and last ring) get cap_mat and cap_uv(face_bm) if given."""
    mb = MB()
    loops = []
    for y, d in rings:
        o = inset_poly(pts, d)
        s = [0.0]
        for a, b in zip(o, o[1:] + o[:1]):
            s.append(s[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        loops.append(([(x, y, z) for x, z in o], [v / s[-1] for v in s]))
    y0, y1 = y_range
    for (A, ua), (Bq, ub) in zip(loops[:-1], loops[1:]):
        n = len(A)
        for i in range(n):
            j = (i + 1) % n
            quad = [A[i], A[j], Bq[j], Bq[i]]
            us = [ua[i], ua[i + 1], ub[i + 1], ub[i]]
            mid = Vector(((A[i][0] + A[j][0]) / 2, 0, (A[i][2] + A[j][2]) / 2))
            cen = Vector((sum(p[0] for p in pts) / len(pts), 0, sum(p[1] for p in pts) / len(pts)))
            e = mid - cen
            uvf = None
            if side_region:
                lut = {(round(p[0], 6), round(p[1], 6), round(p[2], 6)): (u, (p[1] - y0) / (y1 - y0)) for p, u in zip(quad, us)}
                uvf = (lambda co, q=lut, rg=side_region: reg_uv(rg, *q.get((round(co.x, 6), round(co.y, 6), round(co.z, 6)), (0.5, 0.5))))
            mb.face(quad, "tex" if side_region else mat, tuple(e), 1.0, uvf)
    for (L_, _), sg in ((loops[0], -1), (loops[-1], 1)):
        mb.face(L_ if sg > 0 else list(reversed(L_)), cap_mat or mat, (0, sg, 0), 1.0, cap_uv)
    return mb.bm()


def strip(p0, p1, w, h, mat, normal=(0, -1, 0)):
    """A raised strip from p0 to p1 lying on a face whose outward normal is `normal` (width w, height h)."""
    p0, p1, nv = Vector(p0), Vector(p1), Vector(normal).normalized()
    t = (p1 - p0).normalized()
    side = t.cross(nv).normalized()
    sec = [(0.0, -w / 2), (h, -w / 2 + h * 0.6), (h, w / 2 - h * 0.6), (0.0, w / 2)]
    return sweep([p0, p1], nv, sec, mat, caps=True) if side.length > 0 else None


# ---------------------------------------------------------------- tiles
DRUM_BLUE = np.array((0.33, 0.45, 0.57), np.float32)


def drips(spots, length_px, keep=0.94, cols=None):
    """Run a mask downward (rows go down the tile): each spot leaves a fading trail below it, thinned to the
    columns where cols is high."""
    out = spots.copy()
    for y in range(1, out.shape[0]):
        out[y] = np.maximum(out[y], out[y - 1] * keep)
    if cols is not None:
        out = out * cols
    return out


def _drum_wrap(tint, band=None, rust=0.3):
    """A drum's wrap painter: tint the paint's colour, band a colour painted round its middle between the hoops."""
    return lambda U, V, w, h: _drum_skin(U, V, w, h, tint, band, rust)


def _drum_skin(U, V, w, h, tint=DRUM_BLUE, band=None, rust=0.3):
    """The drum's wrap: dull blue paint gone chalky in places, the chimes rusted through, rust round the hoops,
    a scatter of rust pits each with its run of rust below it, a few blooms, light scratches."""
    H_, W_ = U.shape
    # the Meshy water tower's blue paint (meshy_swatches.py) in the drum's own blue, three repeats round
    sub = C.swatch_fill("blue_tank", (1.98, 0.98), tint=tint)(U, V, w, h)
    n = C.fbm(H_, W_, 24, 8, 401, 4, True)
    zs = V * 0.98
    if band is not None:
        sub = C._blend(sub, C._ss(0.335, 0.345, zs) * C._ss(0.645, 0.635, zs), band, 1.0)
    ragged = C.pnoise(H_, W_, 90, 20, 407, True)
    # the chimes, and the hoops
    rim = C._ss(0.075 + 0.04 * ragged, 0.04, zs) + C._ss(0.905 - 0.04 * ragged, 0.94, zs)
    sub = C._blend(sub, np.clip(rim, 0, 1), C.RUST, 0.92)
    for zc in (0.33, 0.65):
        band = C._ss(0.03, 0.008, np.abs(zs - zc)) * C._ss(0.3, 0.55, C.pnoise(H_, W_, 70, 10, 402 + int(zc * 10), True))
        sub = C._blend(sub, band, C.RUST * 0.95, 0.85)
    # pits and their runs
    pits = C._ss(0.78, 0.86, C.pnoise(H_, W_, 140, 70, 408, True)) * C._ss(0.4, 0.6, n)
    cols = C._ss(0.45, 0.7, C.pnoise(H_, W_, 260, 4, 409, True))
    run = drips(pits, 0, 0.965, cols)
    sub = C._blend(sub, np.clip(run, 0, 1), C.RUST * 1.05, 0.7)
    sub = C._blend(sub, pits, C.RUST_D, 0.8)
    rim_run = drips(np.clip(rim, 0, 1) * (zs > 0.5), 0, 0.97, cols)
    sub = C._mul(sub, np.clip(rim_run, 0, 1), (0.72, 0.52, 0.38), 0.75)
    sub = C.weather(sub, U, V, (1.95, 0.98), 403, rust=rust, chip=0.2, dirt=0.25, scratch=0.18, streak=0.35,
                    periodic=True, edge=0.3)
    return sub


def _drum_lid(U, V, w, h, tint=DRUM_BLUE):
    sub = C.swatch_fill("blue_tank", (0.62, 0.62), tint=tint)(U, V, w, h)
    r = np.hypot(U - 0.5, V - 0.5) * 2
    sub = C.weather(sub, U, V, (0.62, 0.62), 404, rust=0.55, chip=0.3, dirt=0.0, scratch=0.4, streak=0.0)
    sub = C._blend(sub, C._ss(0.8, 0.98, r) * (0.6 + 0.4 * C.pnoise(U.shape[0], U.shape[1], 30, 30, 405)), C.RUST, 0.85)
    return sub


def _bat_skin(U, V, w, h):
    H_, W_ = U.shape
    sub = np.ones(U.shape + (3,), np.float32) * np.array((0.15, 0.15, 0.155), np.float32)
    n1 = C.fbm(H_, W_, 6, 6, 411, 4)
    n2 = C.fbm(H_, W_, 30, 30, 412, 3)
    sub *= (0.85 + 0.3 * n1)[..., None]
    # dried mud and dust: thick at the bottom and in patches, lighter brown
    dust = C._ss(0.55, 0.75, n1 * 0.6 + n2 * 0.4 + 0.25 * C._ss(0.4, 0.0, V))
    sub = C._blend(sub, dust, (0.46, 0.38, 0.29), 0.75)
    speck = C._ss(0.7, 0.78, C.pnoise(H_, W_, 120, 120, 413)) * 0.6
    sub = C._blend(sub, speck, (0.52, 0.44, 0.34), 0.7)
    # the moulded panel's raised frame: a light upper edge and a dark lower one
    for (u0, u1, v0, v1) in ((0.08, 0.92, 0.16, 0.80),):
        inside = (U > u0) & (U < u1) & (V > v0) & (V < v1)
        edge = np.minimum(np.minimum(U - u0, u1 - U), np.minimum(V - v0, v1 - V))
        sub = np.where((inside & (edge < 0.012))[..., None], sub * 1.9 + 0.03, sub)
        sub = np.where((~inside & (edge > -0.012) & (edge < 0))[..., None], sub * 0.5, sub)
    return C.weather(sub, U, V, (0.5, 0.4), 414, rust=0.0, chip=0.0, dirt=0.0, scratch=0.3, streak=0.0)


CAN_RED = np.array((0.52, 0.13, 0.11), np.float32)
CAN_W, CAN_H, CAN_D = 0.375, 0.47, 0.17


def _can_face(U, V, w, h):
    """The jerry can's big face (x across, z up): the pressed X with its centre square, shaded as relief."""
    H_, W_ = U.shape
    X, Z = (U - 0.5) * CAN_W, V * CAN_H
    sub = np.ones(U.shape + (3,), np.float32) * CAN_RED
    cx, cz = 0.0, CAN_H * 0.47
    hw = 0.055
    # distance to the centre square's outline and the four diagonal ribs
    dsq = np.maximum(np.abs(X - cx), np.abs(Z - cz)) - hw
    d = np.abs(dsq)
    for sx in (-1, 1):
        for sz in (-1, 1):
            ax, az = cx + sx * hw, cz + sz * hw
            bx, bz = cx + sx * (CAN_W / 2 - 0.04), cz + sz * (CAN_H * 0.42)
            dx, dz = bx - ax, bz - az
            t = np.clip(((X - ax) * dx + (Z - az) * dz) / (dx * dx + dz * dz), 0, 1)
            d = np.minimum(d, np.hypot(X - ax - t * dx, Z - az - t * dz))
    rib = C._ss(0.016, 0.006, d)
    sub = sub * (1 + 0.18 * rib)[..., None]
    # light from the top left: a bright edge above each rib, a dark one below
    lit = C._ss(0.018, 0.012, d) * (1 - rib)
    sub = C._mul(sub, lit * (Z < cz + 0.2), (0.7, 0.7, 0.7), 0.4)
    edge = np.minimum(np.minimum(U, 1 - U) * CAN_W, np.minimum(V, 1 - V) * CAN_H)
    sub = C._mul(sub, C._ss(0.02, 0.0, edge), (0.75, 0.72, 0.7), 0.5)
    sub = C._mul(sub, C._ss(0.12, 0.0, V) * C.fbm(U.shape[0], U.shape[1], 12, 6, 423, 3), (0.35, 0.3, 0.28), 0.8)
    return C.weather(sub, U, V, (CAN_W, CAN_H), 421, rust=0.06, chip=0.3, dirt=0.35, scratch=0.3, streak=0.1)


def _can_side(U, V, w, h):
    sub = np.ones(U.shape + (3,), np.float32) * CAN_RED
    seam = C._ss(0.03, 0.0, np.abs(V - 0.5))
    sub = C._mul(sub, seam, (0.7, 0.7, 0.7), 0.5)
    return C.weather(sub, U, V, (1.5, CAN_D), 422, rust=0.08, chip=0.45, dirt=0.3, scratch=0.25, streak=0.0, periodic=True)


TW = dict(z_bowl=9.80, z_deck=11.45, z_band=11.70, z_eave=15.30, z_apex=16.95, r=2.68)
TW_Z0, TW_Z1 = 9.75, 17.15


def _tw_shell(U, V, w, h):
    """The water tower's shell, once round (u) by height (v: z from TW_Z0 to TW_Z1): pale blue riveted plates, the
    tank's seams, the roof's radial seams, rust bleeding from every seam and the eave."""
    H_, W_ = U.shape
    Z = TW_Z0 + V * (TW_Z1 - TW_Z0)
    P = 2 * PI * TW["r"]
    roof = Z > TW["z_eave"]
    sub = np.ones(U.shape + (3,), np.float32) * np.array((0.62, 0.70, 0.73), np.float32)
    sub = np.where(roof[..., None], np.array((0.57, 0.64, 0.67), np.float32), sub)
    n = C.fbm(H_, W_, 40, 10, 431, 4, True)
    sub *= (0.92 + 0.12 * n)[..., None]
    # plates: vertical seams (16 round the tank, 16 radial on the roof), horizontal seams on the tank
    fu = (U * 16) % 1.0
    du = np.minimum(fu, 1 - fu) * P / 16
    seams_z = [TW["z_deck"] + 0.02, TW["z_band"], 12.95, 14.15, TW["z_eave"] - 0.02]
    dz = np.min([np.abs(Z - s) for s in seams_z], axis=0)
    tank = (Z > TW["z_band"]) & ~roof
    line = (tank & (du < 0.012)) | ((dz < 0.012) & ~roof) | (roof & (du * (TW_Z1 - Z) / (TW_Z1 - TW["z_eave"]) < 0.01))
    sub = np.where(line[..., None], sub * 0.88, sub)
    # rivets along the seams
    rz = (Z % 0.1) - 0.05
    ru = ((U * P) % 0.1) - 0.05
    riv_v = tank & (np.hypot(du - 0.035, rz) < 0.013)
    riv_h = (np.hypot(dz - 0.035, ru) < 0.013) & ~roof
    sub = np.where((riv_v | riv_h)[..., None], sub * 1.12 + 0.02, sub)
    # rust: blooms, and long runs down from the seams and the eave
    sub = C.weather(sub, U, V, (P, TW_Z1 - TW_Z0), 432, rust=0.28, chip=0.2, dirt=0.0, scratch=0.15, streak=0.2, periodic=True)
    cols = C.pnoise(H_, W_, 300, 3, 433, True)
    lens = C.pnoise(H_, W_, 120, 2, 435, True)
    for zs, L in ((TW["z_eave"] - 0.05, 1.8), (14.15, 1.0), (12.95, 0.9), (TW["z_band"], 0.8)):
        ln = L * (0.3 + 0.9 * lens)
        run = np.clip((Z - (zs - ln)) / np.maximum(ln, 0.05), 0, 1) ** 1.5 * (Z < zs)
        run = run * C._ss(0.68, 0.84, cols + 0.15 * C.pnoise(H_, W_, 40, 6, 434 + int(zs), True))
        sub = C._mul(sub, run, (0.64, 0.44, 0.30), 0.6)
    return sub


def _galv(base, seed, rust=0.3, edge=1.0):
    def f(U, V, w, h):
        H_, W_ = U.shape
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        lines = C.pnoise(H_, W_, 80, 3, seed)
        sub *= (0.9 + 0.15 * lines)[..., None]
        return C.weather(sub, U, V, (1.0, 0.5), seed + 1, rust=rust, chip=0.0, dirt=0.15, scratch=0.2, streak=0.4,
                         edge=edge)
    return f


# ---------------------------------------------------------------- the oil drum
def m_oil_drum(B, skin="drum_skin", lid="drum_lid", n=28):
    """A 55-gallon drum: rolled chimes top and bottom, two rolling hoops, recessed lids with two bungs, blue paint
    gone to rust at the rims and in blooms, a couple of dents. skin, lid: its tiles; n: sides round it."""
    prof = [(0.0, 0.012), (0.27, 0.012), (0.283, 0.004), (0.30, 0.0), (0.311, 0.012), (0.311, 0.028), (0.302, 0.04),
            (0.293, 0.05), (0.293, 0.31), (0.304, 0.322), (0.307, 0.33), (0.304, 0.338), (0.293, 0.35), (0.293, 0.63),
            (0.304, 0.642), (0.307, 0.65), (0.304, 0.658), (0.293, 0.67), (0.293, 0.93), (0.302, 0.94), (0.311, 0.952),
            (0.311, 0.972), (0.30, 0.98), (0.287, 0.976), (0.279, 0.962), (0.0, 0.962)]
    bm, tags = lathe(prof, n, "tex", phase=0.0)
    nseg = len(prof) - 1
    lids = [f for f, s, i in tags if s in (0, nseg - 1)]
    sides = [f for f, s, i in tags if s not in (0, nseg - 1)]
    cyl_uv(bm, skin, 0, 0, 0.0, 0.98, faces=sides)
    plane_uv(bm, lid, 0, 1, (-0.3, -0.3), (0.3, 0.3), faces=lids)
    # dents: soft pushes into the side
    for ang, zc, depth, rad in ((0.6, 0.8, 0.03, 0.11), (2.9, 0.5, 0.022, 0.1), (4.4, 0.2, 0.018, 0.09), (5.4, 0.55, 0.015, 0.12)):
        c = Vector((math.cos(ang) * 0.293, math.sin(ang) * 0.293, zc))
        for v in bm.verts:
            r = math.hypot(v.co.x, v.co.y)
            if r < 0.28:
                continue
            d = (v.co - c).length
            if d < rad * 2:
                k = depth * math.exp(-(d / rad) ** 2)
                v.co.x -= v.co.x / r * k
                v.co.y -= v.co.y / r * k
    B.add(bm)
    for x, rr in ((0.17, 0.032), (-0.16, 0.022)):
        b = cap_lathe([(rr, 0.962), (rr, 0.978), (rr * 0.8, 0.984), (0.0, 0.984)], 10, "drumb")
        B.add(xform(b, T(x, 0.05, 0)))


# ---------------------------------------------------------------- the car battery
def m_pickup_part_battery(B):
    """A car battery: a black case with a moulded panel, ribbed ends and a footed skirt; a lid with an overhanging
    lip and raised blocks; a black and a red terminal cap at the back; a hinged carry strap with a ribbed grip."""
    w, d = 0.33, 0.19
    case = cbox2((-w / 2, -d / 2, 0.022), (w / 2, d / 2, 0.19), 0.006, "tex")
    uv_box(case, list(case.faces), "bat_skin", 0.0)
    B.add(case)
    skirt = cbox2((-w / 2 - 0.007, -d / 2 - 0.007, 0.0), (w / 2 + 0.007, d / 2 + 0.007, 0.03), 0.004, "batblk")
    B.add(skirt)
    # slots in the skirt's front and back
    for sy in (-1, 1):
        for x in (-0.11, 0.0, 0.11):
            B.add(box((x - 0.03, sy * (d / 2 + 0.0075) - 0.001, 0.008), (x + 0.03, sy * (d / 2 + 0.0075) + 0.001, 0.02), "batcap"))
    # ribs down the ends
    for sx in (-1, 1):
        for y in (-0.06, -0.035, 0.035, 0.06):
            B.add(box((sx * w / 2 - 0.004, y - 0.004, 0.03), (sx * w / 2 + 0.004, y + 0.004, 0.185), "batblk"))
    # the lid: an overhanging lip all round, the top a little higher, with raised blocks
    lid = cbox2((-w / 2 - 0.009, -d / 2 - 0.009, 0.178), (w / 2 + 0.009, d / 2 + 0.009, 0.2), 0.004, "tex")
    uv_box(lid, list(lid.faces), "bat_skin", 0.0)
    B.add(lid)
    B.add(cbox2((-w / 2 + 0.012, -d / 2 + 0.012, 0.2), (w / 2 - 0.012, d / 2 - 0.012, 0.212), 0.004, "batblk"))
    for x0, x1 in ((-0.1, -0.03), (0.03, 0.1)):
        B.add(cbox2((x0, -0.07, 0.212), (x1, 0.02, 0.222), 0.003, "batblk"))
    # vent ribs under the lip on the front
    for k in range(8):
        x = -0.13 + k * 0.034
        B.add(box((x, -d / 2 - 0.002, 0.158), (x + 0.024, -d / 2, 0.17), "batblk"))
    # terminals: black at the left, red at the right (seen from the front), toward the back
    for x, mat in ((-0.118, "batcap"), (0.118, "batred")):
        t = cap_lathe([(0.026, 0.212), (0.026, 0.222), (0.021, 0.226), (0.019, 0.252), (0.016, 0.256), (0.0, 0.256)], 12, mat)
        B.add(xform(t, T(x, 0.05, 0)))
    # the carry strap: pivots at the middle of each end, up and over; a ribbed grip in the middle
    for sx in (-1, 1):
        bolt = cap_lathe([(0.011, 0.0), (0.011, 0.006), (0.0, 0.008)], 8, "rust")
        B.add(xform(bolt, T(sx * (w / 2 + 0.017), 0.0, 0.19) @ R(sx * PI / 2, "Y")))
    path = [(-0.181, 0, 0.19), (-0.181, 0, 0.235), (-0.168, 0, 0.27), (-0.14, 0, 0.295), (-0.09, 0, 0.307),
            (0.09, 0, 0.307), (0.14, 0, 0.295), (0.168, 0, 0.27), (0.181, 0, 0.235), (0.181, 0, 0.19)]
    sec = [(-0.005, -0.012), (0.005, -0.012), (0.005, 0.012), (-0.005, 0.012)]
    B.add(sweep(path, lambda i, p, t: Vector((0, 1, 0)).cross(t), sec, "batblk", caps=True))
    gp = [(x, 0, 0.312) for x in np.linspace(-0.085, 0.085, 13)]
    scales = [1.0 if k % 2 == 0 else 1.18 for k in range(len(gp))]
    gsec = [(0.016 * math.cos(2 * PI * k / 8), 0.016 * math.sin(2 * PI * k / 8)) for k in range(8)]
    B.add(sweep(gp, (0, 0, 1), gsec, "batblk", caps=True, scales=scales))


# ---------------------------------------------------------------- the jerry can
def _can_outline():
    """The can's front outline (x, z), counter-clockwise: rounded corners, the top right corner cut off for the
    spout."""
    w2, H, r = CAN_W / 2, CAN_H, 0.03
    pts = []
    for cx, cz, a0 in ((w2 - r, r, -PI / 2), (w2 - r, H - 0.09, 0.0), (w2 - 0.09, H - r, PI / 4), (-w2 + r, H - r, PI / 2),
                       (-w2 + r, r, PI)):
        span = PI / 2 if a0 not in (0.0, PI / 4) else PI / 4
        for k in range(4):
            a = a0 + span * k / 3
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts


def m_pickup_fuel_can(B):
    """A steel jerry can: a slab with rounded edges and a welded seam round its middle, the pressed X on both faces,
    three carrying handles joined along the top, the spout with its clamped cap on the cut-off corner."""
    pts = _can_outline()
    d2 = CAN_D / 2
    rings = [(-d2, 0.014), (-d2 + 0.006, 0.004), (-d2 + 0.016, 0.0), (-0.005, 0.0), (-0.003, -0.004), (0.003, -0.004),
             (0.005, 0.0), (d2 - 0.016, 0.0), (d2 - 0.006, 0.004), (d2, 0.014)]

    def cap_uv(co):
        return reg_uv("can_face", (co.x + CAN_W / 2) / CAN_W, co.z / CAN_H)
    body = outline_loft(pts, rings, "canred", "can_side", "tex", cap_uv, (-d2, d2))
    B.add(body)
    # the pressed X: raised strips on both faces
    cz, hw, sw = CAN_H * 0.47, 0.055, 0.026
    for sy in (-1, 1):
        # the centre square: one raised frame with sloped sides (local: x across, y up, z out of the face)
        mb = MB()
        o, i = (-hw - sw / 2, -hw - sw / 2, hw + sw / 2, hw + sw / 2), (-hw + sw / 2, -hw + sw / 2, hw - sw / 2, hw - sw / 2)
        e = 0.004
        ot, it = (o[0] + e, o[1] + e, o[2] - e, o[3] - e), (i[0] - e, i[1] - e, i[2] + e, i[3] + e)
        ring(mb, ot, it, 0.0055, 0.0055, "tex", "front")
        ring(mb, o, ot, 0.0, 0.0055, "tex", "front")
        ring(mb, it, i, 0.0055, 0.0, "tex", "front")
        fr = mb.bm()
        M = T(0, sy * (d2 + 0.0004), cz) @ (R(PI / 2, "X") if sy < 0 else R(-PI / 2, "X") @ R(PI, "Z"))
        xform(fr, M)
        plane_uv(fr, "can_face", 0, 2, (-CAN_W / 2, 0.0), (CAN_W / 2, CAN_H))
        B.add(fr)
        # the four diagonal ribs, starting under the frame's corners
        y = sy * (d2 + 0.0004)
        for sx in (-1, 1):
            for sz in (-1, 1):
                s = strip((sx * hw, y, cz + sz * hw), (sx * (CAN_W / 2 - 0.045), y, cz + sz * CAN_H * 0.4), sw, 0.0045, "tex",
                          (0, sy, 0))
                plane_uv(s, "can_face", 0, 2, (-CAN_W / 2, 0.0), (CAN_W / 2, CAN_H))
                B.add(s)
    # three handles across the top, joined by a spine
    top = CAN_H - 0.002
    for x in (-0.125, -0.045, 0.035):
        B.add(tube([(x, -0.04, top - 0.01), (x, -0.04, top + 0.035), (x, -0.022, top + 0.05), (x, 0.022, top + 0.05),
                    (x, 0.04, top + 0.035), (x, 0.04, top - 0.01)], 0.0075, "canred", 6))
    B.add(tube([(-0.137, 0.0, top + 0.052), (0.047, 0.0, top + 0.052)], 0.0085, "canred", 6))
    # the spout on the cut corner, tilted out, and its cap with the clamp lever
    base = Vector((CAN_W / 2 - 0.06, 0.0, CAN_H - 0.04))
    ax = Vector((1, 0, 1)).normalized()
    M = T(base) @ R(PI / 4, "Y")
    sp = cap_lathe([(0.022, -0.01), (0.022, 0.035), (0.0, 0.035)], 10, "canred")
    B.add(xform(sp, M))
    capb = cap_lathe([(0.028, 0.035), (0.028, 0.06), (0.024, 0.066), (0.0, 0.066)], 10, "canred")
    B.add(xform(capb, M))
    lever = cbox2((-0.01, -0.012, 0.062), (0.05, 0.012, 0.074), 0.003, "canred")
    B.add(xform(lever, M))
    B.add(xform(cbox2((-0.035, -0.008, 0.0), (-0.024, 0.008, 0.06), 0.002, "canred"), M))


# ---------------------------------------------------------------- the water tower
def m_water_tower(B):
    """A small-town water tower: a riveted pale-blue tank with a conical roof and a finial, a bowl under it, a
    catwalk with a pipe railing round the tank's foot; four splayed legs on concrete footings, two rings of struts,
    rod X-braces between them, a centre riser; a ladder up the front-right leg to the catwalk and on up the tank."""
    t = TW
    r = t["r"]
    # the shell: bowl, band, tank, eave, cone, finial
    bowl = [(0.0, t["z_bowl"])] + [(r * math.sin(PI / 2 * k / 6), t["z_deck"] - (t["z_deck"] - t["z_bowl"]) * math.cos(PI / 2 * k / 6))
                                   for k in range(1, 7)]
    prof = bowl + [(r + 0.06, t["z_deck"] + 0.02), (r + 0.06, t["z_band"]), (r, t["z_band"] + 0.02), (r, 12.94),
                   (r + 0.025, 12.96), (r, 12.98), (r, 14.14), (r + 0.025, 14.16), (r, 14.18), (r, t["z_eave"]),
                   (r + 0.36, t["z_eave"] - 0.08), (r + 0.38, t["z_eave"] + 0.02), (r + 0.3, t["z_eave"] + 0.06),
                   (0.45, t["z_apex"] - 0.12), (0.0, t["z_apex"])]
    shell, _ = lathe(prof, 36, "tex", phase=0.0)
    cyl_uv(shell, "tw_shell", 0, 0, TW_Z0, TW_Z1)
    B.add(shell)
    B.add(cap_lathe([(0.12, t["z_apex"] - 0.08), (0.1, t["z_apex"] + 0.25), (0.14, t["z_apex"] + 0.3), (0.1, t["z_apex"] + 0.36),
                     (0.0, t["z_apex"] + 0.38)], 10, "twleg"))
    B.add(xform(sphere(0.1, 10, 6, "twleg"), T(0, 0, t["z_apex"] + 0.46)))
    # catwalk deck and its brackets
    zd = t["z_deck"]
    B.add(cap_lathe([(r - 0.05, zd - 0.06), (3.28, zd - 0.06), (3.28, zd + 0.02), (r - 0.05, zd + 0.02), (r - 0.05, zd - 0.06)],
                    36, "twdeck"))
    for k in range(12):
        a = 2 * PI * (k + 0.5) / 12
        c, s = math.cos(a), math.sin(a)
        B.add(beam((c * (r - 0.25), s * (r - 0.25), zd - 0.9), (c * 3.2, s * 3.2, zd - 0.07), 0.06, 0.06, "twrod"))
    # railing: posts, top and mid rails
    for k in range(20):
        a = 2 * PI * (k + 0.5) / 20
        B.add(tube([(math.cos(a) * 3.22, math.sin(a) * 3.22, zd + 0.02), (math.cos(a) * 3.22, math.sin(a) * 3.22, zd + 1.08)],
                   0.028, "twrail", 5))
    for z, rr in ((zd + 1.08, 0.032), (zd + 0.56, 0.024)):
        B.add(tube(ring_path(3.22, z, 40), rr, "twrail", 5, caps=False))
    # legs: from footings at +-3.25 to the bowl's rim at +-1.92
    ztop = 10.35
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p0 = Vector((sx * 3.25, sy * 3.25, 0.32))
            p1 = Vector((sx * 1.92, sy * 1.92, ztop))
            legs.append((p0, p1))
            B.add(beam(p0, p1 + (p1 - p0).normalized() * 0.55, 0.42, 0.42, "twleg"))
            B.add(cbox2((p0.x - 0.55, p0.y - 0.55, 0.0), (p0.x + 0.55, p0.y + 0.55, 0.34), 0.03, "conc"))
            B.add(cbox2((p0.x - 0.3, p0.y - 0.3, 0.34), (p0.x + 0.3, p0.y + 0.3, 0.42), 0.01, "twrod"))

    def leg_at(i, z):
        p0, p1 = legs[i]
        return lerp(p0, p1, (z - p0.z) / (p1.z - p0.z))
    order = [0, 1, 3, 2]          # round the tower: (-,-) (-,+) (+,+) (+,-)
    for z in (2.2, 6.8):
        for a, b in zip(order, order[1:] + order[:1]):
            B.add(beam(leg_at(a, z), leg_at(b, z), 0.16, 0.24, "twleg"))
    # X braces in the two upper panels of every face, a ring where each pair crosses
    for za, zb in ((2.35, 6.65), (6.95, 10.0)):
        for a, b in zip(order, order[1:] + order[:1]):
            pa0, pa1, pb0, pb1 = leg_at(a, za), leg_at(a, zb), leg_at(b, za), leg_at(b, zb)
            B.add(tube([pa0, pb1], 0.03, "twrod", 5))
            B.add(tube([pb0, pa1], 0.03, "twrod", 5))
            m = (pa0 + pb1) / 2
            B.add(xform(cap_lathe([(0.07, -0.03), (0.07, 0.03), (0.0, 0.03)], 8, "twrod"), T(m)))
    # the centre riser, flanged
    B.add(tube([(0, 0, 0.0), (0, 0, t["z_bowl"] + 0.1)], 0.2, "twleg", 10))
    for z in (0.15, 3.5, 7.0):
        B.add(cap_lathe([(0.27, z - 0.05), (0.27, z + 0.05), (0.0, z + 0.05)], 10, "twleg"))
    B.add(cbox2((-0.45, -0.45, 0.0), (0.45, 0.45, 0.12), 0.02, "conc"))
    # the ladder: up the front-right leg (+x, -y) to the deck, then up the tank to the eave, caged at the top
    dg = Vector((1, -1, 0)).normalized()          # out along the diagonal
    sd = Vector((1, 1, 0)).normalized()           # across the ladder
    b0 = Vector((0, 0, 0.0)) + dg * (3.25 * math.sqrt(2) + 0.5)
    b1 = Vector((0, 0, zd + 0.02)) + dg * 3.36
    for s in (-1, 1):
        B.add(tube([b0 + sd * 0.23 * s, b1 + sd * 0.23 * s + Vector((0, 0, 1.0))], 0.025, "twrail", 5))
    n = int((zd - 0.3) / 0.32)
    for k in range(1, n + 1):
        p = lerp(b0, b1, k / (n + 1))
        B.add(tube([p - sd * 0.23, p + sd * 0.23], 0.014, "twrail", 4, caps=False))
    lr = r + 0.46                                  # clear of the eave
    u0 = Vector((0, 0, zd + 0.02)) + dg * lr
    u1 = Vector((0, 0, t["z_eave"] + 0.55)) + dg * lr
    for s in (-1, 1):
        B.add(tube([u0 + sd * 0.22 * s, u1 + sd * 0.22 * s], 0.022, "twrail", 5))
    for z in np.arange(zd + 0.35, t["z_eave"] + 0.2, 0.32):
        p = Vector((0, 0, z)) + dg * lr
        B.add(tube([p - sd * 0.22, p + sd * 0.22], 0.013, "twrail", 4, caps=False))
    for z in np.arange(zd + 2.3, t["z_eave"] + 0.1, 0.75):
        c0 = Vector((0, 0, z)) + dg * lr
        hoop = [c0 + sd * 0.38 * math.cos(a) + dg * 0.38 * math.sin(a) for a in np.linspace(0, PI, 9)]
        B.add(tube(hoop, 0.016, "twrail", 4, caps=False))
    for a in (PI * 0.25, PI * 0.5, PI * 0.75):
        p0 = Vector((0, 0, zd + 2.3)) + dg * lr + sd * 0.38 * math.cos(a) + dg * 0.38 * math.sin(a)
        B.add(tube([p0, p0 + Vector((0, 0, t["z_eave"] - zd - 2.25))], 0.012, "twrail", 4))
    # the roof hatch beside the ladder's top
    hp = Vector((0, 0, 0)) + dg * (r - 0.25)
    hz = t["z_eave"] + 0.25
    B.add(cbox2((hp.x - 0.3, hp.y - 0.3, hz - 0.05), (hp.x + 0.3, hp.y + 0.3, hz + 0.18), 0.02, "twleg"))


# ---------------------------------------------------------------- the windmill
WM = dict(base=1.02, top=0.30, z_top=6.30, hub_z=8.02, hub_y=-0.53, R=1.47, r_in=0.55)


def m_windmill(B):
    """A farm windmill: a tapering four-leg steel tower with girts and X braces on every face, a platform at its top,
    the head on a short mast, the tail boom and vane behind; the 18-blade sail wheel is the Rotor."""
    w = WM
    zt = w["z_top"]
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p0 = Vector((sx * w["base"], sy * w["base"], 0.12))
            p1 = Vector((sx * w["top"], sy * w["top"], zt))
            legs.append((p0, p1))
            B.add(beam(p0, p1, 0.09, 0.09, "galvr"))
            B.add(cbox2((p0.x - 0.15, p0.y - 0.15, 0.0), (p0.x + 0.15, p0.y + 0.15, 0.14), 0.02, "conc"))

    def leg_at(i, z):
        p0, p1 = legs[i]
        return lerp(p0, p1, (z - p0.z) / (p1.z - p0.z))
    order = [0, 1, 3, 2]
    levels = [0.4, 1.75, 3.0, 4.15, 5.2, 6.15]
    for z in levels:
        for a, b in zip(order, order[1:] + order[:1]):
            B.add(beam(leg_at(a, z), leg_at(b, z), 0.05, 0.05, "galvr"))
    for za, zb in zip(levels[:-1], levels[1:]):
        for a, b in zip(order, order[1:] + order[:1]):
            B.add(tube([leg_at(a, za + 0.04), leg_at(b, zb - 0.04)], 0.013, "galvd", 4))
            B.add(tube([leg_at(b, za + 0.04), leg_at(a, zb - 0.04)], 0.013, "galvd", 4))
    # the pump rod down the middle
    B.add(tube([(0, 0, 0.15), (0, 0, zt + 0.4)], 0.022, "galvd", 5))
    # the platform: a frame and boards
    B.add(cbox2((-0.69, -0.69, zt), (0.69, 0.69, zt + 0.07), 0.015, "galvr"))
    for k in range(6):
        y0 = -0.66 + k * 0.22
        B.add(cbox2((-0.66, y0 + 0.01, zt + 0.07), (0.66, y0 + 0.2, zt + 0.1), 0.01, "galvd"))
    # the mast and the head
    hz, hy = w["hub_z"], w["hub_y"]
    B.add(tube([(0, 0, zt + 0.1), (0, 0, hz - 0.12)], 0.06, "galvd", 8))
    B.add(cap_lathe([(0.12, hz - 0.25), (0.14, hz - 0.12), (0.0, hz - 0.1)], 10, "galvd"))
    head = rrect_loft([(0.0, hz - 0.16), (0.0, hz + 0.08), (0.03, hz + 0.16), (0.08, hz + 0.2)], 0.24, 0.5, 0.08, "galvr")
    B.add(xform(head, T(0, -0.08, 0)))
    dome = cap_lathe([(0.12, 0.0), (0.12, 0.08), (0.09, 0.15), (0.0, 0.18)], 10, "galvr")
    B.add(xform(dome, T(0, -0.2, hz + 0.18)))
    B.add(xform(cap_lathe([(0.075, 0.0), (0.075, 0.2), (0.0, 0.2)], 10, "galvd"), T(0, -0.32, hz) @ R(PI / 2, "X")))
    # the tail: a boom of two rods and the vane
    tail_y0, tail_y1 = 1.15, 2.22
    B.add(tube([(0, 0.15, hz + 0.02), (0, tail_y0 + 0.15, hz + 0.12)], 0.035, "galvd", 6))
    B.add(tube([(0, 0.15, hz - 0.1), (0, tail_y0 + 0.4, hz + 0.08)], 0.02, "galvd", 5))
    vane = [(tail_y0, -0.2), (tail_y1, -0.48), (tail_y1, 0.48), (tail_y0, 0.2)]
    vb = extrude_poly([(y, z) for y, z in vane], 0.012, "tex", side_mat="galvd", back=True)
    xform(vb, T(0.006, 0, hz + 0.12) @ R(-PI / 2, "Y") @ R(PI / 2, "Z"))
    plane_uv(vb, "wm_vane", 1, 2, (tail_y0, hz + 0.12 - 0.48), (tail_y1, hz + 0.12 + 0.48))
    # (the extrusion's sides keep their wear material)
    for f in vb.faces:
        f[L(vb)[0]] = G.MID["tex"] if abs(f.normal.x) > 0.9 else G.MID["galvd"]
    B.add(vb)
    B.add(tube([(0, tail_y0, hz - 0.08), (0, tail_y1, hz - 0.44)], 0.012, "galvd", 4))
    B.add(tube([(0, tail_y0, hz + 0.32), (0, tail_y1, hz + 0.6)], 0.012, "galvd", 4))
    # the wheel (Rotor): in the plane y = hub_y, centred on the hub
    RB = C.part(B, "Rotor")
    Rr, ri = w["R"], w["r_in"]
    for k in range(18):
        a = 2 * PI * k / 18
        cw, ow = 0.085, 0.215                        # half widths at the inner and outer ends
        blade = [(ri, -cw), (Rr, -ow), (Rr, ow), (ri, cw)]
        bb = extrude_poly(blade, 0.008, "tex", side_mat="galvr", back=True)
        for f in bb.faces:
            f[L(bb)[0]] = G.MID["tex"] if abs(f.normal.z) > 0.9 else G.MID["galvr"]
        plane_uv(bb, "wm_blade", 0, 1, (ri, -ow), (Rr, ow))
        # pitch each blade about its own radius, then turn it into place in the wheel's plane (x-z at y = hub_y)
        xform(bb, T(0, hy, hz) @ R(PI / 2, "X") @ R(a, "Z") @ R(math.radians(32), "X"))
        RB.add(bb)
    for rr, rad in ((ri + 0.02, 0.018), (1.0, 0.014), (Rr - 0.03, 0.02)):
        path = [(rr * math.cos(b), hy - 0.01, hz + rr * math.sin(b)) for b in np.linspace(0, 2 * PI, 37)]
        RB.add(tube(path, rad, "galvd", 4, caps=False))
    for k in range(6):
        a = 2 * PI * (k + 0.25) / 6
        RB.add(tube([(0.08 * math.cos(a), hy - 0.02, hz + 0.08 * math.sin(a)),
                     (Rr * math.cos(a), hy + 0.0, hz + Rr * math.sin(a))], 0.016, "galvd", 4))
    hub = cap_lathe([(0.0, -0.1), (0.1, -0.08), (0.11, 0.06), (0.06, 0.12), (0.0, 0.12)], 10, "galvd")
    RB.add(xform(hub, T(0, hy, hz) @ R(PI / 2, "X")))
    return RB, (0.0, hy, hz)


# ---------------------------------------------------------------- the jersey barrier
# Precast, 3.05 m long (ten feet), the New Jersey shape as half-widths up the section: a 75 mm upright curb, a slope
# at 55 degrees to 330 mm, then a near-upright face to a 150 mm top, 810 mm up. A slot through the foot near each end
# takes a forklift's tines and lets water through. (Until 15 Dec 2026 page 8's barrier was the first kit's stand-in:
# a pale wood-grained block, the pieces 1.2 m apart.)
JB = {"L": 3.05, "H": 0.81}
JB_SEC = [(0.305, 0.0), (0.305, 0.075), (0.18, 0.33), (0.075, 0.81)]
JB_SLOTS = ((-1.1, -0.75), (0.75, 1.1))
JB_SLOT_H = 0.1
JB_LIFT = (-0.8, 0.8)
CONCRETE = np.array((0.6, 0.595, 0.57), np.float32)


def _jb_ring(z0):
    """The section round its outside, (y, z), from z0 up: the foot cut level at z0 under a slot."""
    w0 = JB_SEC[0][0]
    for (wa, za), (wb, zb) in zip(JB_SEC, JB_SEC[1:]):
        if za <= z0 <= zb and zb > za:
            w0 = wa + (wb - wa) * (z0 - za) / (zb - za)
    up = [(w, z) for w, z in JB_SEC if z > z0 + 1e-4]
    return [(-w0, z0), (w0, z0)] + up + [(-w, z) for w, z in reversed(up)]


def _jb_piece(x0, x1, z0):
    """The section run from x0 to x1, its ends closed in two convex parts (the section bends in at the slope's top)."""
    ring = _jb_ring(z0)
    m = len(ring)
    V = [(x, y, z) for x in (x0, x1) for y, z in ring]
    F = [[k, (k + 1) % m, m + (k + 1) % m, m + k] for k in range(m)]
    lo = [k for k, (_, z) in enumerate(ring) if z <= 0.331]
    hi = [k for k, (_, z) in enumerate(ring) if z >= 0.329]
    for cap in (lo, hi):
        F.append(list(reversed(cap)))
        F.append([m + k for k in cap])
    bm, _ = G.bm_from(V, F, "tex")
    return G.fix_normals(bm)


def m_jersey_barrier(B, road=None):
    """A precast concrete New Jersey barrier: the section, the slot through the foot near each end, two lifting loops
    cast into the top, and a steel loop or two at each end to pin it to the next. road: another tile for its +y face,
    the one an oncoming car sees once exported (Unity's z is Blender's -y), laid to read from outside."""
    Lh, H = JB["L"] / 2, JB["H"]
    xs = [-Lh, JB_SLOTS[0][0], JB_SLOTS[0][1], JB_SLOTS[1][0], JB_SLOTS[1][1], Lh]
    for k in range(5):
        bm = _jb_piece(xs[k], xs[k + 1], JB_SLOT_H if k in (1, 3) else 0.0)
        bm.normal_update()
        ends = [f for f in bm.faces if abs(f.normal.x) > 0.9 or f.normal.z < -0.9]
        top = [f for f in bm.faces if f.normal.z > 0.9]
        sides = [f for f in bm.faces if f not in ends and f not in top]
        plane_uv(bm, "jb_side", 0, 2, (-Lh, 0.0), (Lh, H), faces=[f for f in sides if road is None or f.normal.y < 0])
        if road:
            plane_uv(bm, road, -1, 2, (-Lh, 0.0), (Lh, H), faces=[f for f in sides if f.normal.y >= 0])
        plane_uv(bm, "jb_side", 0, 1, (-Lh, -1.2), (Lh, 0.4), faces=top)
        plane_uv(bm, "jb_end", 1, 2, (-0.305, 0.0), (0.305, H), faces=ends)
        B.add(bm)
    for xc in JB_LIFT:
        path = [(xc + 0.055 * math.cos(a), 0.0, H - 0.02 + 0.07 * math.sin(a)) for a in np.linspace(0, PI, 7)]
        B.add(tube(path, 0.009, "jbsteel", 6, caps=False))
    for sx, zs in ((-1, (0.22, 0.58)), (1, (0.14, 0.5))):
        for z in zs:
            x = sx * Lh
            path = [(x, -0.045, z), (x + sx * 0.05, -0.045, z), (x + sx * 0.065, 0.0, z), (x + sx * 0.05, 0.045, z),
                    (x, 0.045, z)]
            B.add(tube(path, 0.011, "jbsteel", 6, caps=False))


def _jb_side(U, V, w, h):
    """A barrier's long face, 3.05 m by its 0.81 m height (V up): grey concrete mottled by the pour, fine aggregate,
    a darker line where each slope meets the next, the arrises chipped, the foot dirtied by the road's spray, black
    scuffs where tyres have ridden up the slope, rain runs from the top and rust run down from the lifting loops."""
    H_, W_ = U.shape
    wm, hm = JB["L"], JB["H"]
    x, z = U * wm, V * hm
    sub = np.ones(U.shape + (3,), np.float32) * CONCRETE
    pour = C.fbm(H_, W_, wm / 0.5, hm / 0.5, 731, 4)
    grain = C.pnoise(H_, W_, wm / 0.03, hm / 0.03, 732)
    sub *= (0.86 + 0.2 * pour + 0.03 * (grain - 0.5))[..., None]
    # the breaks in the section, and the arrises chipped to the paler, rougher stuff inside
    px = hm / max(h, 1)
    for zb in (0.075, 0.33):
        sub = C._mul(sub, C._ss(px * 3.0, px * 0.6, np.abs(z - zb)), (0.82, 0.81, 0.78), 0.5)
    chips = C._ss(0.7, 0.78, C.pnoise(H_, W_, wm / 0.06, hm / 0.06, 733)) * C._ss(0.05, 0.0, np.abs(z - hm + 0.01))
    chips = chips + C._ss(0.72, 0.8, C.pnoise(H_, W_, wm / 0.05, hm / 0.05, 734)) * C._ss(0.04, 0.0, np.minimum(x, wm - x))
    sub = C._blend(sub, np.clip(chips, 0, 1), (0.74, 0.72, 0.68), 0.8)
    # road spray up the foot, its edge ragged, thickest at the bottom
    ragged = C.fbm(H_, W_, wm / 0.15, 4, 735, 3)
    spray = C._ss(0.3 + 0.12 * ragged, 0.02, z) * (0.75 + 0.25 * C.pnoise(H_, W_, wm / 0.02, hm / 0.02, 736))
    sub = C._blend(sub, spray, (0.42, 0.37, 0.32), 0.85)
    # tyre scuffs: short rubbed smudges on the slope here and there, longer than tall, never one ruled line
    smear = C.pnoise(H_, W_, wm / 0.35, hm / 0.06, 737) * C._ss(0.45, 0.65, C.pnoise(H_, W_, wm / 1.2, 2, 738))
    sub = C._mul(sub, C._ss(0.55, 0.8, smear) * C._ss(0.08, 0.14, z) * C._ss(0.34, 0.24, z), (0.55, 0.54, 0.52), 0.5)
    # rust run from the loops, down the face below each
    run = np.zeros(U.shape, np.float32)
    for xc in JB_LIFT:
        xr = xc + wm / 2
        run = np.maximum(run, C._ss(0.05, 0.015, np.abs(x - xr)) * C._ss(0.25, 0.8, z))
    run = run * (0.5 + 0.5 * C.pnoise(H_, W_, wm / 0.03, hm / 0.3, 739))
    sub = C._mul(sub, run, (0.8, 0.66, 0.54), 0.55)
    # rain stains, grey and broad, run from the top a little way down; weather()'s streaks are rust's, thin and many
    # (they and the normal map drawn from them read as corrugated board, preview of 15 Dec 2026)
    # (narrow ones, seen along the row, closed up into stripes)
    reach = 0.12 + 0.4 * C.pnoise(H_, W_, wm / 0.6, 1, 743)
    stain = C._ss(0.5, 0.8, C.pnoise(H_, W_, wm / 0.5, 1.5, 742)) * C._ss(hm - reach, hm - 0.01, z)
    sub = C._mul(sub, stain, (0.84, 0.84, 0.83), 0.4)
    return C.weather(sub, U, V, (wm, hm), 740, rust=0.0, chip=0.0, dirt=0.0, scratch=0.0, streak=0.0)


def _jb_end(U, V, w, h):
    """Its ends, top and the slots' roofs: the same concrete, the foot dirtied."""
    H_, W_ = U.shape
    sub = np.ones(U.shape + (3,), np.float32) * CONCRETE
    sub *= (0.88 + 0.18 * C.fbm(H_, W_, 3, 4, 741, 3))[..., None]
    sub = C._blend(sub, C._ss(0.35, 0.02, V), (0.42, 0.37, 0.32), 0.8)
    return sub


# ---------------------------------------------------------------- the junk roadblock
# A barricade thrown across a road (pages 3 and 5, rammed through), after its sheet (art/references/
# roadblock_junk_views.png): two jersey barriers in faded hazard stripes, the gap between them filled with drums, planks
# crossed on posts across its road side, two pallets stood up behind, tyres stacked at the barriers' ends and dropped
# on the drums. (Until 15 Dec 2026 it was the first kit's stand-in: two pale blocks under flat-lit timbers.)
class _At:
    """Another model's parts laid into this one, moved by M."""
    def __init__(self, B, M):
        self.B, self.M = B, M

    def add(self, bm, *a, **k):
        return self.B.add(xform(bm, self.M), *a, **k)


def _board(L, w, t, seed, tile=("rb_wood", 0.1, 1.25)):
    """A sawn board along y, centred on the origin, its bottom at z 0: one strip of the wood tile across its width
    (tile = (region, strip width, length in metres); the tile is three strips, which one by seed), the tile's length
    along it (stretched on a board longer than the tile)."""
    reg, sw, tl = tile
    bm = box((-w / 2, -L / 2, 0.0), (w / 2, L / 2, t), "tex")
    lu = G.L(bm)[3]
    bm.normal_update()
    off = (seed % 3) * sw
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for lp in f.loops:
            co = lp.vert.co
            across = off + (co.x + w / 2) / w * sw if ax != 0 else off + sw / 2
            along = (co.y + L / 2) / max(L, tl) if ax != 1 else co.z / tl
            lp[lu].uv = G.reg_uv(reg, across / (3 * sw), along)
    return bm


def _plank(p0, p1, w, t, seed, face=(0, 1, 0), tile=("rb_wood", 0.1, 1.25)):
    """A board from p0 to p1 (the centre line of its back face), its broad face turned to face."""
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    n = Vector(face)
    n = (n - n.dot(d) * d).normalized()
    w_ = d.cross(n)
    M = Matrix.Translation((p0 + p1) / 2) @ Matrix((w_, d, n)).transposed().to_4x4()
    return xform(_board((p1 - p0).length, w, t, seed, tile), M)


def _pallet(B):
    """A stringer pallet, 1.2 by 1.0 m: seven top boards, three stringers, three bottom boards."""
    for k, x in enumerate(np.linspace(-0.55, 0.55, 7)):
        B.add(xform(_board(1.0, 0.1, 0.022, k), T(x, 0, 0.122)))
    for k, y in enumerate((-0.45, 0.0, 0.45)):
        B.add(xform(_board(1.2, 0.09, 0.1, k + 1), T(0, y, 0.022) @ R(PI / 2, "Z")))
        B.add(xform(_board(1.0, 0.14, 0.022, k + 2), T((k - 1) * 0.53, 0, 0)))


def _tyre(B, M):
    """A car tyre lying flat, its axis up z: tread round the outside, sidewalls, the bead's hole."""
    prof = [(0.215, 0.012), (0.26, 0.0), (0.31, 0.0), (0.336, 0.025), (0.345, 0.07), (0.345, 0.15), (0.336, 0.195),
            (0.31, 0.22), (0.26, 0.22), (0.215, 0.208), (0.205, 0.11), (0.215, 0.012)]
    bm, tags = lathe(prof, 16, "tex", phase=0.0)
    tread = [f for f, sg, i in tags if sg in (3, 4, 5)]
    cyl_uv(bm, "rb_tread", 0, 0, 0.025, 0.195, faces=tread)
    plane_uv(bm, "rb_wall", 0, 1, (-0.35, -0.35), (0.35, 0.35), faces=[f for f, sg, i in tags if sg not in (3, 4, 5)])
    B.add(xform(fix_normals(bm), M))


def _stack(B, x, y, n, seed):
    rng = np.random.default_rng(seed)
    for k in range(n):
        _tyre(B, T(x + rng.normal(0, 0.03), y + rng.normal(0, 0.03), 0.22 * k) @ R(rng.uniform(0, 2 * PI), "Z"))


def m_roadblock_junk(B):
    """The road (the side a car comes from) is +y; see m_jersey_barrier."""
    m_jersey_barrier(_At(B, T(-2.5, 0.0, 0) @ R(0.03, "Z")), road="rb_face")
    m_jersey_barrier(_At(B, T(2.5, 0.05, 0) @ R(-0.04, "Z")), road="rb_face")
    # the gap: three drums, a tyre dropped on the middle one
    for (x, y, yaw), (skin, lid) in zip(((-0.62, 0.05, 0.4), (0.02, -0.1, 2.0), (0.64, 0.08, 4.1)),
                                        (("drum_redw", "drum_lidr"), ("drum_skin", "drum_lid"), ("drum_red", "drum_lidr"))):
        m_oil_drum(_At(B, T(x, y, 0) @ R(yaw, "Z")), skin, lid, 18)
    _tyre(B, T(0.04, -0.12, 0.985) @ R(0.3, "Y"))
    # across its road side: two posts against the barriers' ends and two planks crossed on them
    for x in (-0.98, 0.99):
        B.add(_plank((x, 0.46, 0.0), (x, 0.46, 1.2), 0.1, 0.08, 1))
    B.add(_plank((-1.1, 0.54, 0.22), (1.1, 0.54, 1.08), 0.18, 0.04, 2))
    B.add(_plank((-1.1, 0.58, 1.12), (1.1, 0.58, 0.2), 0.18, 0.04, 0))
    # behind: two pallets stood up against the drums, a loose board leant on them
    for x, y, yaw in ((-0.5, -0.5, 0.04), (0.58, -0.56, -0.05)):
        _pallet(_At(B, T(x, y, 0) @ R(PI + yaw, "Z") @ R(PI / 2 + 0.14, "X") @ T(0, 0.5, -0.144)))
    B.add(_plank((0.95, -0.95, 0.0), (0.75, -0.62, 1.35), 0.12, 0.03, 2, face=(0, -1, 0)))
    # tyres stacked at the barriers' ends, behind and in front
    _stack(B, -1.32, -0.66, 3, 760)
    _stack(B, 1.36, -0.64, 2, 761)
    _stack(B, -1.5, 0.72, 2, 762)
    _tyre(B, T(1.65, 0.72, 0.345) @ R(math.radians(14), "X") @ R(PI / 2, "X") @ T(0, 0, -0.11))


def _rb_face(U, V, w, h):
    """A roadblock barrier's road face: its concrete under red and white hazard stripes painted on the diagonal,
    sun-faded, chipped back to the concrete, the road's dust over their foot."""
    sub = _jb_side(U, V, w, h)
    H_, W_ = U.shape
    wm, hm = JB["L"], JB["H"]
    x, z = U * wm, V * hm
    q = (x + z) / 0.3
    f = q - np.floor(q)
    red = (np.floor(q) % 2 == 0)[..., None]
    col = np.where(red, np.array((0.62, 0.24, 0.17), np.float32), np.array((0.72, 0.7, 0.64), np.float32))
    keep = C._ss(0.4, 0.44, C.fbm(H_, W_, wm / 0.6, hm / 0.6, 752, 5)) * (0.55 + 0.45 * C.pnoise(H_, W_, wm / 1.2, 1, 753))
    edge = C._ss(0.0, 0.03, np.minimum(f, 1 - f) * 0.3)
    area = C._ss(0.06, 0.1, z) * C._ss(0.79, 0.76, z)
    sub = C._blend(sub, area * keep, col * (0.85 + 0.15 * edge[..., None]), 0.6)
    return C._blend(sub, C._ss(0.32, 0.05, z) * C._ss(0.4, 0.7, C.fbm(H_, W_, wm / 0.15, 4, 754, 3)), (0.45, 0.4, 0.34), 0.6)


def _rb_tread(U, V, w, h):
    """A tyre's tread, once round (2.17 m) by across it (0.17 m): blocks between zigzag lateral grooves and two round
    it, the rubber greyed by road dust."""
    H_, W_ = U.shape
    x, y = U * 2.17, V * 0.17
    lat = np.abs(((x + 0.012 * np.abs(y / 0.17 - 0.5) * 4) / 0.035) % 1.0 - 0.5)
    circ = np.minimum(np.abs(y - 0.057), np.abs(y - 0.113))
    groove = np.maximum(C._ss(0.36, 0.44, lat), C._ss(0.007, 0.004, circ))
    sub = np.ones(U.shape + (3,), np.float32) * np.array((0.1, 0.1, 0.105), np.float32)
    sub = C._blend(sub, C._ss(0.4, 0.7, C.fbm(H_, W_, 30, 3, 748, 3)), (0.3, 0.27, 0.24), 0.35)
    return C._mul(sub, groove, (0.4, 0.4, 0.4), 0.9)


def _rb_wall(U, V, w, h):
    """Its sidewall, seen flat (0.7 m across): dark rubber, a moulded ring, dust settled on the upper face."""
    H_, W_ = U.shape
    r = np.hypot(U - 0.5, V - 0.5) * 0.7
    sub = np.ones(U.shape + (3,), np.float32) * np.array((0.095, 0.095, 0.1), np.float32)
    sub = C._mul(sub, C._ss(0.004, 0.0015, np.abs(r - 0.3)), (1.6, 1.6, 1.6), 0.5)
    return C._blend(sub, C._ss(0.45, 0.75, C.fbm(H_, W_, 8, 8, 749, 3)), (0.33, 0.3, 0.27), 0.45)


# ---------------------------------------------------------------- the ranch fence
# A 4 m bay of board fence (the pasture fences along pages 2 to 6, a bay every 4.2 m, and two bays the Dust Kings
# dragged across page 5's road): three sawn posts and three rails nailed to their road face, in sun-greyed timber.
# Until 15 Dec 2026 it was the first kit's stand-in, six flat boxes in a pale grey (#9A8F80) that in page 5's low sun
# read as a white-painted fence and glowed (checker's Unity run at beb05cc: "a plain white 3-rail wooden fence").
FN_WOOD = ("fn_wood", 0.15, 4.1)


def m_fence_segment(B):
    """The rails are on the -y face (Unity's +z), as the stand-in had them. Hand-built, not machined: each post leans
    a little its own way and the bottom rail runs a little out of level."""
    for k, (x, lean) in enumerate(((-1.92, 0.03), (0.0, -0.015), (1.92, 0.02))):
        B.add(_plank((x, 0.0, 0.0), (x + lean, 0.0, 1.22), 0.12, 0.1, k, face=(0, -1, 0), tile=FN_WOOD))
    for k, (z0, z1) in enumerate(((0.33, 0.3), (0.68, 0.68), (1.04, 1.04))):
        B.add(_plank((-2.0, -0.1, z0), (2.0, -0.1, z1), 0.14, 0.032, k + 1, face=(0, -1, 0), tile=FN_WOOD))


# ---------------------------------------------------------------- specs
SPECS = {
    "oil_drum": Spec("oil_drum", "Oil Drum", "prop", m_oil_drum, (0.62, 0.62, 0.98, 0.0), atlas=1024,
                     tiles=[("drum_skin", 768, 384, _drum_skin), ("drum_lid", 192, 192, _drum_lid)], footprint=(0.6, 0.6)),
    "pickup_part_battery": Spec("pickup_part_battery", "Car Battery", "pickup", m_pickup_part_battery, (0.35, 0.21, 0.31, 0.0),
                                atlas=1024, tiles=[("bat_skin", 384, 320, _bat_skin)], solid=False,
                                extra={"pickup": "part_battery"}),
    "pickup_fuel_can": Spec("pickup_fuel_can", "Fuel Can", "pickup", m_pickup_fuel_can, (0.39, 0.19, 0.53, 0.0), atlas=1024,
                            tiles=[("can_face", 320, 400, _can_face), ("can_side", 512, 96, _can_side)], solid=False,
                            extra={"pickup": "fuel"}),
    "water_tower": Spec("water_tower", "Water Tower", "landmark", m_water_tower, (8.0, 8.0, 17.2, 0.0), atlas=2048,
                        tiles=[("tw_shell", 1536, 480, _tw_shell)], footprint=(7.4, 7.4)),
    "windmill": Spec("windmill", "Farm Windmill", "landmark", m_windmill, (2.96, 3.47, 9.4, 0.0), atlas=1024,
                     tiles=[("wm_blade", 256, 96, _galv((0.64, 0.64, 0.62), 441, 0.42)),
                            ("wm_vane", 256, 224, _galv((0.64, 0.64, 0.62), 443, 0.35, 0.8))],
                     footprint=(3.0, 3.0), centre=(0.0, 0.0)),      # the tower's feet on the origin, not the tail
    "jersey_barrier": Spec("jersey_barrier", "Jersey Barrier", "barrier", m_jersey_barrier, (JB["L"], 0.61, JB["H"], 0.0),
                           atlas=1024, tiles=[("jb_side", 768, 204, _jb_side), ("jb_end", 96, 128, _jb_end)],
                           footprint=(JB["L"], 0.61)),
    "fence_segment": Spec("fence_segment", "Ranch Fence", "barrier", m_fence_segment, (4.0, 0.13, 1.22, 0.0), atlas=1024,
                          tiles=[("fn_wood", 96, 832, C.planks((0.5, 0.46, 0.41), (0.45, 4.1), 770, board=0.15, grey=0.8,
                                                               gaps=0.25, nails=False))],
                          footprint=(4.0, 0.15), solid=False),
    "roadblock_junk": Spec("roadblock_junk", "Roadblock", "barrier", m_roadblock_junk, (8.0, 2.0, 1.4, 0.0), atlas=2048,
                           tiles=[("jb_side", 768, 204, _jb_side), ("rb_face", 768, 204, _rb_face), ("jb_end", 96, 128, _jb_end),
                                  ("drum_skin", 512, 256, _drum_skin), ("drum_lid", 128, 128, _drum_lid),
                                  ("drum_red", 512, 256, _drum_wrap((0.5, 0.17, 0.13), rust=0.5)),
                                  ("drum_redw", 512, 256, _drum_wrap((0.55, 0.16, 0.12), band=(0.8, 0.78, 0.72), rust=0.4)),
                                  ("drum_lidr", 128, 128, lambda U, V, w, h: _drum_lid(U, V, w, h, (0.5, 0.17, 0.13))),
                                  ("rb_tread", 512, 48, _rb_tread), ("rb_wall", 192, 192, _rb_wall),
                                  ("rb_wood", 96, 400, C.planks((0.56, 0.46, 0.34), (0.3, 1.25), 750, board=0.1,
                                                                grey=0.5, gaps=0.2, nails=False))],
                           footprint=(8.0, 2.0)),
}
