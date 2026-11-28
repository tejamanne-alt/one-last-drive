"""Route66 structures, the motel group: the motel block, the motel's arrow sign, the brick garage and the billboard,
modelled from parts after their reference sheets (art/references/<name>_views.png). route66_structures.py merges SPECS.

Conventions as in route66_structures.py: metres, Z up, the street face looking along -Y, the front wall's base at
y = 0 (r66_common.build centres the ground plan on the origin).
"""

from __future__ import annotations

import math

import numpy as np

import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi
_ss, _blend, _mul = C._ss, C._blend, C._mul

# The motel sign's orange-pink neon (a glowing part, like the kit's bulbs).
if "neono" not in C.G.MAT:
    C.G.MAT["neono"] = (0, (1.0, 0.56, 0.40), "white", 0.0)
    C.G.MATS.append("neono")
    C.G.MID["neono"] = len(C.G.MATS) - 1
C.G.PART["neono"] = 2


# ---------------------------------------------------------------- tile painters
def peel_band(base, under, size, seed, amount=0.5, dirt=0.4):
    """Painted plaster (absolute colour) flaking off in patches to the pale plaster under it, a darker lip round each
    patch, dirt splashed up from the ground and streaks run down from above."""
    def f(U, V, w, h):
        H_, W_ = U.shape
        wm, hm = size
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        n1 = C.fbm(H_, W_, wm / 0.9, hm / 0.9, seed, 4)
        n2 = C.fbm(H_, W_, wm / 0.18, hm / 0.18, seed + 1, 3)
        sub *= (0.93 + 0.1 * n1 + 0.04 * (n2 - 0.5))[..., None]
        p = n1 * 0.62 + n2 * 0.38 + 0.1 * (1 - V)
        t = 1 - 0.36 * amount
        m = _ss(t, t + 0.02, p)
        rim = _ss(t - 0.035, t, p) * (1 - m)
        und = np.array(under, np.float32)[None, None] * (0.92 + 0.12 * n2[..., None])
        sub = _mul(sub, rim, (0.78, 0.7, 0.64), 0.7)
        sub = _blend(sub, m, und, 0.95)
        return C.weather(sub, U, V, size, seed + 3, rust=0.0, chip=0.08, dirt=dirt, scratch=0.0, streak=0.35)
    return f


def brick_paint(size, seed, base=(0.64, 0.31, 0.21), effl=1.0, mortar=(0.74, 0.70, 0.64)):
    """Common red brick in running bond (absolute colour): each brick its own tone, some burnt darker, light mortar
    joints, white efflorescence and flaked limewash up to about `effl` metres with a ragged top edge, dirt and rust
    streaks run down the face."""
    def f(U, V, w, h):
        H_, W_ = U.shape
        wm, hm = size
        ppm = W_ / wm
        A, Z = U * wm, V * hm
        course, blen = 0.076, 0.228
        row = np.floor(Z / course)
        xo = A + (row % 2) * blen / 2
        col = np.floor(xo / blen)
        r = np.random.default_rng(seed)
        tones = r.random((512, 512)).astype(np.float32)
        ri, ci = row.astype(np.int64) % 512, col.astype(np.int64) % 512
        t = tones[ri, ci]
        t2 = tones[(ri * 7 + 3) % 512, (ci * 13 + 5) % 512]
        t3 = tones[(ri * 11 + 9) % 512, (ci * 3 + 1) % 512]
        b = np.array(base, np.float32)[None, None] * (0.80 + 0.34 * t)[..., None]
        b = b * np.where(t2 > 0.88, 0.72, 1.0)[..., None]
        b = b * np.stack([1 + 0.08 * (t3 - 0.5), 1 + 0.1 * (t3 - 0.5), np.ones_like(t3)], -1)
        jz = np.minimum(Z % course, course - Z % course)
        jx = np.minimum(xo % blen, blen - xo % blen)
        j = np.minimum(jz, jx)
        mort = _ss(1.3 / ppm, 0.35 / ppm, j)
        sub = _blend(b, mort, mortar, 0.85)
        n1 = C.fbm(H_, W_, wm / 0.8, hm / 0.8, seed + 1, 4)
        n2 = C.fbm(H_, W_, wm / 0.12, hm / 0.12, seed + 2, 3)
        # efflorescence and old limewash at the base, ragged at the top, brick showing through in places
        lvl = effl + 0.8 * (n1 - 0.5) + 0.3 * (n2 - 0.5)
        m = _ss(lvl, lvl - 0.18, Z) * _ss(0.32, 0.5, n2 * 0.6 + n1 * 0.4 + 0.15)
        sub = _blend(sub, m, np.array((0.90, 0.86, 0.80), np.float32), 0.82)
        spots = _ss(0.62, 0.7, n2) * _ss(lvl + 0.5, lvl - 0.2, Z)
        sub = _blend(sub, spots, (0.86, 0.80, 0.74), 0.5)
        return C.weather(sub, U, V, size, seed + 4, rust=0.0, chip=0.0, dirt=0.18, scratch=0.0, streak=0.45)
    return f


def sunset_paint(size, seed):
    """The billboard's painted picture: a sunset over the sea on horizontal boards; blue sky down to orange at the
    horizon, pink and orange clouds, a big low sun and its glitter on the water, waves breaking white at the bottom;
    then sun and rain: paint flaked to cream primer and grey wood, board joints, dirt."""
    def f(U, V, w, h):
        H_, W_ = U.shape
        wm, hm = size
        hz = 0.34                               # the horizon
        Vc = np.clip(V, 0, 1)
        t = np.clip((Vc - hz) / (1 - hz), 0, 1)[..., None]
        top, mid, low = np.array((0.42, 0.60, 0.76)), np.array((0.93, 0.58, 0.40)), np.array((0.99, 0.74, 0.40))
        sky = np.where(t > 0.45, mid + (top - mid) * _ss(0.45, 1.0, t), low + (mid - low) * _ss(0.0, 0.45, t))
        sub = sky.astype(np.float32) * np.ones(U.shape + (3,), np.float32)
        # clouds: soft heaps either side, lit pink-orange from below
        n1 = C.fbm(H_, W_, 9, 5, seed, 5)
        band = _ss(0.08, 0.0, np.abs(Vc - 0.55) - 0.1)
        side = _ss(0.08, 0.2, np.abs(U - 0.5))
        cm = _ss(0.5, 0.62, n1) * band * side
        sub = _blend(sub, cm, (0.96, 0.62, 0.52), 0.85)
        sub = _blend(sub, cm * _ss(0.6, 0.75, n1), (0.99, 0.80, 0.62), 0.6)
        # the sun, sitting on the horizon
        asp = wm / hm
        d = np.hypot((U - 0.5) * asp, Vc - 0.49)
        sun = _ss(0.215, 0.205, d) * (Vc > hz)
        sub = _blend(sub, _ss(0.42, 0.2, d) * (Vc > hz), (1.0, 0.76, 0.42), 0.35)
        sub = _blend(sub, sun, (1.0, 0.86, 0.48), 1.0)
        sub = _blend(sub, sun * _ss(0.1, 0.21, d), (1.0, 0.72, 0.36), 0.5)
        # the sea: deep blue, lighter toward the horizon, strokes of waves, the sun's glitter, foam at the bottom
        s = np.clip(Vc / hz, 0, 1)[..., None]
        sea = np.array((0.20, 0.38, 0.52)) + (np.array((0.38, 0.56, 0.68)) - np.array((0.20, 0.38, 0.52))) * s
        sub = np.where((Vc <= hz)[..., None], sea.astype(np.float32), sub)
        wv = C.pnoise(H_, W_, 60, 40, seed + 2)
        strokes = _ss(0.6, 0.75, wv) * (Vc <= hz)
        sub = _blend(sub, strokes, (0.55, 0.70, 0.80), 0.45)
        glit = _ss(0.12, 0.0, np.abs(U - 0.5) * asp - 0.02 * (hz - Vc) * 3) * (Vc <= hz) * _ss(0.55, 0.7, wv + 0.2 * Vc)
        sub = _blend(sub, glit, (1.0, 0.78, 0.42), 0.85)
        foam = _ss(0.05, 0.0, np.abs(Vc - 0.12 - 0.02 * np.sin(U * 40))) * _ss(0.4, 0.6, wv)
        sub = _blend(sub, foam, (0.95, 0.96, 0.94), 0.8)
        sub = _blend(sub, _ss(0.006, 0.0, np.abs(Vc - hz)), (0.30, 0.42, 0.55), 0.5)
        # boards: dark joints every third of a metre
        A, Z = U * wm, V * hm
        jz = np.minimum(Z % 0.33, 0.33 - Z % 0.33)
        sub = _mul(sub, _ss(2.0 / (H_ / hm), 0.3 / (H_ / hm), jz), (0.45, 0.38, 0.32), 0.85)
        # flaking paint: cream primer and grey wood, most at the edges and the bottom
        n2 = C.fbm(H_, W_, wm / 0.5, hm / 0.5, seed + 3, 4)
        n3 = C.fbm(H_, W_, wm / 0.08, hm / 0.25, seed + 4, 3)
        edge = np.minimum(np.minimum(U, 1 - U) * asp, np.minimum(Vc, 1 - Vc))
        p = n2 * 0.6 + n3 * 0.4 + 0.22 * _ss(0.16, 0.0, edge)
        m = _ss(0.72, 0.735, p)
        sub = _mul(sub, _ss(0.68, 0.72, p) * (1 - m), (0.8, 0.72, 0.64), 0.6)
        sub = _blend(sub, m, np.array((0.88, 0.82, 0.68), np.float32), 0.92)
        m2 = _ss(0.84, 0.86, p)
        sub = _blend(sub, m2, np.array((0.62, 0.58, 0.52), np.float32) * (0.9 + 0.2 * n3[..., None]), 0.85)
        return C.weather(sub, U, V, size, seed + 5, rust=0.0, chip=0.0, dirt=0.3, scratch=0.15, streak=0.35)
    return f


def grain(base, size, seed, vertical=True):
    """Weathered timber without joints (one board across the tile): grain along the long axis, sun-greyed."""
    return C.planks(base, size, seed, board=50.0, vertical=vertical, grey=0.45, gaps=0.0, nails=False)


def put_tile_uv(bm, region, axis_u, axis_v, lo, hi, mat="tex"):
    """Planar UVs into region for the faces of bm that carry `mat` (a wall's 'tex' zones)."""
    lm = L(bm)[0]
    faces = [f for f in bm.faces if f[lm] == MID[mat]]
    plane_uv(bm, region, axis_u, axis_v, lo, hi, faces=faces)
    return bm


# ---------------------------------------------------------------- shapes
def turbine(B, x, y, z, r=0.22, mat="steel"):
    """A roof turbine vent: a short neck and a fluted dome of vanes."""
    B.add(xform(cap_lathe([(r * 0.7, 0.0), (r * 0.7, 0.14), (r * 0.9, 0.16), (r * 0.9, 0.2), (0.0, 0.2)], 12, mat), T(x, y, z)))
    n = 20
    head, _ = lathe([(r * 0.9, 0.2), (r * 1.05, 0.27), (r * 1.12, 0.38), (r * 1.0, 0.5), (r * 0.6, 0.6), (r * 0.15, 0.64),
                     (0.0, 0.645)], n, mat, phase=0.0)
    for v in head.verts:
        rr = math.hypot(v.co.x, v.co.y)
        if rr < 1e-4:
            continue
        k = int(round(math.atan2(v.co.y, v.co.x) / (2 * PI / n))) % n
        s = 1.07 if k % 2 else 0.93
        v.co.x *= s
        v.co.y *= s
    B.add(xform(head, T(x, y, z)))


def drum(B, x, y, z0=0.0, r=0.29, h=0.9, mat="redp", tilt=0.0):
    """A 55-gallon drum: rolled rims at top and bottom, two rolling hoops."""
    prof = [(0.0, 0.0), (r - 0.01, 0.0), (r + 0.012, 0.015), (r, 0.035)]
    for zc in (h * 0.33, h * 0.66):
        prof += [(r, zc - 0.03), (r + 0.015, zc), (r, zc + 0.03)]
    prof += [(r, h - 0.035), (r + 0.012, h - 0.015), (r - 0.01, h), (r - 0.03, h - 0.01), (0.0, h - 0.01)]
    bm = cap_lathe(prof, 16, mat)
    if tilt:
        xform(bm, R(tilt, "X"))
    B.add(xform(bm, T(x, y, z0)))


def tire(B, c, axis=(0, 0, 1), R_=0.34, r=0.11, mat="rubber2", n=16):
    """A tyre: a torus about `axis` through c."""
    prof = []
    for k in range(9):
        a = -PI / 2 + PI * k / 8
        prof.append((R_ - r * 0.35 + r * math.cos(a) * 1.0, r * math.sin(a)))
    prof = [(R_ - r * 0.6, -r * 0.75)] + prof + [(R_ - r * 0.6, r * 0.75)]
    bm, _ = lathe(prof, n, mat)
    # inner wall (the bead) closing the section
    bm2, _ = lathe([(R_ - r * 0.6, r * 0.75), (R_ - r * 0.62, -r * 0.75)], n, mat)
    merge(bm, bm2)
    bm2.free()
    fix_normals(bm)
    M = frame(Vector(c), Vector(axis))
    B.add(xform(bm, M))


def timber(B, lo, hi, region, mat="tex"):
    """A timber member (axis-aligned box) wearing a grain tile."""
    bm = cbox2(lo, hi, 0.012, mat)
    uv_box(bm, list(bm.faces), region, 0.01)
    return B.add(bm)


def beam(B, p0, p1, w, h, mat="timber"):
    """A rectangular member between two points (braces), its section w wide and h deep."""
    sec = [(-h / 2, -w / 2), (h / 2, -w / 2), (h / 2, w / 2), (-h / 2, w / 2)]
    d = Vector(p1) - Vector(p0)
    up = (0, 0, 1) if abs(d.normalized().z) < 0.9 else (1, 0, 0)
    return B.add(sweep([p0, p1], up, sec, mat, caps=True))


def rr_xz(w, h, cr, nc=4, cx=0.0, cz=0.0):
    """A rounded rectangle in the XZ plane (counter-clockwise seen from -Y), as (x, z) points."""
    pts = []
    for qx, qz, a0 in ((w / 2 - cr, -h / 2 + cr, -PI / 2), (w / 2 - cr, h / 2 - cr, 0.0), (-w / 2 + cr, h / 2 - cr, PI / 2),
                       (-w / 2 + cr, -h / 2 + cr, PI)):
        for k in range(nc + 1):
            a = a0 + (PI / 2) * k / nc
            pts.append((cx + qx + cr * math.cos(a), cz + qz + cr * math.sin(a)))
    return pts


def slab_xz(B, outline, y0, y1, side_mat, front_mat=None, back_mat=None, front_uv=None, back_uv=None):
    """An outline in the XZ plane made solid between y0 (front, facing -Y) and y1 (back)."""
    mb = MB()
    n = len(outline)
    for i in range(n):
        (xa, za), (xb, zb) = outline[i], outline[(i + 1) % n]
        mid = ((xa + xb) / 2, (za + zb) / 2)
        cx = sum(p[0] for p in outline) / n
        cz = sum(p[1] for p in outline) / n
        e = (mid[0] - cx, 0.0, mid[1] - cz)
        mb.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], side_mat, e, 0.9)
    if front_mat:
        mb.face([(x, y0, z) for x, z in outline], front_mat, (0, -1, 0), 1.0, front_uv)
    if back_mat:
        mb.face([(x, y1, z) for x, z in reversed(outline)], back_mat, (0, 1, 0), 1.0, back_uv)
    return B.add(mb.bm())


def ring_xz(B, outer, inner, y, mat, shade=1.0, normal=(0, -1, 0)):
    """The band between two outlines with the same number of points, at depth y."""
    mb = MB()
    n = len(outer)
    for i in range(n):
        j = (i + 1) % n
        mb.face([(outer[i][0], y, outer[i][1]), (outer[j][0], y, outer[j][1]), (inner[j][0], y, inner[j][1]),
                 (inner[i][0], y, inner[i][1])], mat, normal, shade)
    return B.add(mb.bm())


def closed(path):
    return list(path) + [path[0]]


# ================================================================ the motel block
MB_W, MB_D, MB_H = 24.2, 4.85, 3.62       # walls' length and depth, the roof slab's underside
MB_BAND = 1.38


def m_motel_block(B):
    """A single-storey 1950s motor-court block after the sheet: eight rooms in a row, each a teal door with a lamp
    over it and a curtained window, cream render over a coral base band, all of it flaking; a covered walkway along
    the front on slim teal posts under the flat roof's thick fascia; turbine vents, vent stacks, a hatch and an
    air-conditioning box on the roof; small high windows, downpipes and a meter box round the back."""
    W, D, H = MB_W, MB_D, MB_H
    x0, x1 = -W / 2, W / 2
    F = WF((0, 0, 0), (1, 0, 0), "front")
    Rt = WF((x1, 0, 0), (0, 1, 0), "right")
    Bk = WF((0, D, 0), (-1, 0, 0), "back")
    Lf = WF((x0, 0, 0), (0, -1, 0), "left")
    step = 2.95
    doors, wins = [], []
    for i in range(8):
        dc = x0 + 1.08 + i * step
        doors.append((dc - 0.44, dc + 0.44, 0.3, 2.42))
        wins.append((dc + 0.62, dc + 1.92, 1.42, 2.66))
    band = MB_BAND
    fw = wall(B, F, x0, x1, H, doors + wins, zones=[(x0, x1, 0.0, band, "tex")])
    put_tile_uv(fw, "mb_band_f", 0, 2, (x0, 0.0), (x1, band))
    rw = wall(B, Rt, 0, D, H, [], zones=[(0, D, 0.0, band + 0.08, "tex")])
    put_tile_uv(rw, "mb_band_s", 1, 2, (0.0, 0.0), (D, band + 0.08))
    lw = wall(B, Lf, -D, 0, H, [], zones=[(-D, 0, 0.0, band + 0.08, "tex")])
    put_tile_uv(lw, "mb_band_s2", -2, 2, (0.0, 0.0), (D, band + 0.08))
    back_x = [10.26, 7.22, 4.25, 1.21, -1.82, -4.81, -7.85, -10.82]
    bwins = [(-x - 0.64, -x + 0.64, 2.12, 2.74) for x in back_x]
    bw = wall(B, Bk, -x1, -x0, H, bwins, zones=[(-x1, -x0, 0.0, band, "tex")])
    put_tile_uv(bw, "mb_band_b", -1, 2, (x0, 0.0), (x1, band))
    for i, (d, w_) in enumerate(zip(doors, wins)):
        door(B, F, *d, depth=0.12, mat="teal", panels=((1, 2),), casing=False, lining="cream", knob="brass",
             name="Door.%d" % i)
        window(B, F, *w_, cols=3, rows=2, glass="glass1", frame="timberd", sill="cream", head=None, depth=0.12, fw=0.06)
        gooseneck(B, F, (d[0] + d[1]) / 2, 2.62, reach=0.24, rise=0.1, name="Lamp.%d" % i, mat="steeld", shade_mat="steel")
        B.feat("front", "ao", a0=d[0] - 0.2, a1=d[1] + 0.2, b=2.62, length=0.4, k=0.35)
    for u0, u1, v0, v1 in bwins:
        window(B, Bk, u0, u1, v0, v1, cols=3, rows=1, glass="glass0", frame="cream", sill="cream", head=None, depth=0.1,
               fw=0.05)
    # the base slab under the rooms and the walkway's raised slab in front
    B.add(cbox2((x0 - 0.12, -0.05, -0.02), (x1 + 0.12, D + 0.12, 0.14), 0.02, "conc"))
    B.add(cbox2((x0 - 0.2, -2.92, -0.02), (x1 + 0.2, 0.02, 0.3), 0.025, "concg"))
    # the roof slab: a thick cream fascia all round, a teal soffit over the walkway, the roof surface on top
    rz0, rz1 = H, H + 0.44
    ry0, ry1 = -3.02, D + 0.28
    fas = cbox2((x0 - 0.32, ry0, rz0), (x1 + 0.32, ry1, rz1), 0.03, "cream")
    sides = [f for f in fas.faces if abs(f.normal.z) < 0.5]
    setmat(fas, "tex", sides)
    for f in sides:                 # the fascia wears its own rusty strip, along x on the long faces, y on the ends
        along_x = abs(f.normal.y) > abs(f.normal.x)
        lo_, hi_ = ((x0 - 0.32, x1 + 0.32) if along_x else (ry0, ry1))
        for lp in f.loops:
            a_ = lp.vert.co.x if along_x else lp.vert.co.y
            lp[L(fas)[3]].uv = reg_uv("mb_fascia", (a_ - lo_) / (hi_ - lo_), (lp.vert.co.z - rz0) / (rz1 - rz0))
    B.add(fas)
    B.add(box((x0 - 0.3, ry0 + 0.02, rz0 - 0.012), (x1 + 0.3, 0.0, rz0), "tealg", skip=("+z", "-x", "+x", "-y", "+y")))
    B.add(cbox2((x0 - 0.28, ry0 + 0.22, rz0 - 0.16), (x1 + 0.28, ry0 + 0.36, rz0), 0.01, "teal"))     # header over the posts
    B.add(box((x0 - 0.2, ry0 + 0.12, rz1), (x1 + 0.2, ry1 - 0.12, rz1 + 0.02), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
    B.feat("roof", "flat", x0=x0 - 0.2, x1=x1 + 0.2, y0=ry0 + 0.12, y1=ry1 - 0.12)
    for mp in ("front", "back", "right", "left"):
        B.feat(mp, "rustline", a0=-50, a1=50, b=rz1, length=0.5, k=1.0)
        B.feat(mp, "ao", a0=-50, a1=50, b=rz0, length=0.45, k=0.4)
    # the walkway's posts and its ceiling lights
    py = ry0 + 0.29
    for k in range(9):
        px = x0 + 0.15 + k * (W - 0.3) / 8
        B.add(tube([(px, py, 0.3), (px, py, rz0 - 0.16)], 0.048, "teal", 8))
        B.add(cbox2((px - 0.09, py - 0.09, 0.3), (px + 0.09, py + 0.09, 0.33), 0.01, "steeld"))
        if k < 8:
            lx = px + (W - 0.3) / 16
            B.add(xform(cap_lathe([(0.11, 0.0), (0.09, -0.05), (0.0, -0.06)], 8, "lampw"), T(lx, -1.45, rz0 - 0.012)))
    # on the roof: three turbines, two vent stacks, a hatch and the air conditioner
    for tx in (-9.1, 3.8, 10.0):
        turbine(B, tx, D - 1.3, rz1)
    for vx in (-6.8, 7.45):
        B.add(xform(cap_lathe([(0.06, 0.0), (0.06, 0.42), (0.1, 0.44), (0.1, 0.5), (0.0, 0.5)], 8, "steel"), T(vx, 1.2, rz1)))
    B.add(cbox2((1.4, 0.4, rz1), (2.8, 1.5, rz1 + 0.16), 0.02, "rust"))
    ac0 = (-5.25, D - 1.9)
    B.add(cbox2((ac0[0], ac0[1], rz1), (ac0[0] + 1.15, ac0[1] + 0.75, rz1 + 0.7), 0.02, "greyw"))
    for yy, sgn in ((ac0[1] - 0.004, -1), (ac0[1] + 0.754, 1)):
        g = box((ac0[0] + 0.07, yy - 0.001, rz1 + 0.08), (ac0[0] + 1.08, yy + 0.001, rz1 + 0.62), "tex",
                skip=("+y",) if sgn < 0 else ("-y",))
        plane_uv(g, "ac", 0, 2, (ac0[0] + 0.07, rz1 + 0.08), (ac0[0] + 1.08, rz1 + 0.62))
        B.add(g)
    # round the back: downpipes from the roof's edge, a meter box with its conduit
    for x in (11.7, 8.7, 2.73, -3.27, -9.25):
        downpipe(B, [(x, D + 0.08, rz0 + 0.1), (x, D + 0.08, 0.22), (x, D + 0.2, 0.1)], r=0.045, mat="steel",
                 brackets=[(x, D + 0.08, z) for z in (0.9, 2.3)])
        B.feat("back", "rustline", a0=x - 0.15, a1=x + 0.15, b=rz0, length=2.5, k=0.8)
    meter_box(B, Bk, 11.45, 1.25, mat="greyw")
    B.add(tube([(-11.45, D + 0.07, 1.75), (-11.45, D + 0.07, rz0)], 0.022, "steeld", 5))


def _fascia(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(230, 214, 182))
    dr.rectangle((0, 0, w, h * 0.12), fill=(196, 150, 118))


def _band_tiles():
    coral, plaster = (0.84, 0.47, 0.37), (0.90, 0.84, 0.72)
    return [
        ("mb_fascia", 1280, 40, weathered_tile(_fascia, (25.0, 0.44), 45, rust=0.42, chip=0.35, dirt=0.0, scratch=0.05,
                                                streak=0.6, edge=1.0)),
        ("mb_band_f", 1210, 69, peel_band(coral, plaster, (MB_W, MB_BAND), 41, 0.55)),
        ("mb_band_b", 1210, 69, peel_band(coral, plaster, (MB_W, MB_BAND), 42, 0.6)),
        ("mb_band_s", 243, 73, peel_band(coral, plaster, (MB_D, MB_BAND + 0.08), 43, 0.55)),
        ("mb_band_s2", 243, 73, peel_band(coral, plaster, (MB_D, MB_BAND + 0.08), 44, 0.6)),
    ]


# ================================================================ the motel sign
MS = dict(pw=1.74, ph=5.25, pd=0.42, z0=2.4, cr=0.24)


def _arrow_outline():
    """The sign's arrow (x, z): a leg down the panel's left side, turning right over its top into a shaft and a head."""
    pts = []
    for k in range(7):                                   # the leg's rounded foot
        a = PI + PI * k / 6
        pts.append((-1.12 + 0.28 * math.cos(a), 3.70 + 0.28 * math.sin(a)))
    pts += [(-0.84, 7.75), (0.88, 7.75), (0.88, 7.36), (1.57, 8.08), (0.88, 8.80), (0.88, 8.40)]
    for k in range(6):                                   # the outer bend, from the shaft's top round to the leg
        a = PI / 2 + (PI / 2) * k / 5
        pts.append((-0.85 + 0.55 * math.cos(a), 7.85 + 0.55 * math.sin(a)))
    return pts


def _inset_poly(pts, d):
    """A polygon's outline moved inwards by d (mitred; fine for these gentle shapes)."""
    n = len(pts)
    area = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
    s = 1.0 if area > 0 else -1.0
    out = []
    for i in range(n):
        p0, p1, p2 = Vector((*pts[i - 1], 0)), Vector((*pts[i], 0)), Vector((*pts[(i + 1) % n], 0))
        e0, e1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((-e0.y, e0.x, 0)) * s, Vector((-e1.y, e1.x, 0)) * s
        m = n0 + n1
        m = m / max(m.dot(n1), 0.3) if m.length > 1e-6 else n1
        q = p1 + m * d
        out.append((q.x, q.y))
    return out


def m_motel_sign(B):
    """The motel's pole sign after the sheet: a tall teal box with a rounded cream face edged in orange neon, a red
    neon arrow coming down its left side and bending over the top to point right, on two rusty pipe posts that run
    up its back as rails, tied with three cross rails; clamps on its sides."""
    pw, ph, pd, z0, cr = MS["pw"], MS["ph"], MS["pd"], MS["z0"], MS["cr"]
    cz = z0 + ph / 2
    outer = rr_xz(pw, ph, cr, 4, 0.0, cz)
    inner = rr_xz(pw - 0.34, ph - 0.34, cr - 0.12, 4, 0.0, cz)
    y0, y1 = -pd / 2, pd / 2
    lo_f, hi_f = (-(pw - 0.34) / 2, cz - (ph - 0.34) / 2), ((pw - 0.34) / 2, cz + (ph - 0.34) / 2)
    slab_xz(B, outer, y0, y1, "teal", None, "tex",
            back_uv=lambda co: reg_uv("ms_back", 1 - (co.x + pw / 2) / pw, (co.z - z0) / ph))
    ring_xz(B, outer, inner, y0, "teal")
    # the face, set back a little in its frame
    face_y = y0 + 0.035
    mb = MB()
    n = len(inner)
    for i in range(n):
        j = (i + 1) % n
        mb.face([(inner[i][0], y0, inner[i][1]), (inner[j][0], y0, inner[j][1]), (inner[j][0], face_y, inner[j][1]),
                 (inner[i][0], face_y, inner[i][1])], "teal", (-inner[i][0], 0, cz - inner[i][1]), 0.75)
    mb.face([(x, face_y, z) for x, z in inner], "tex", (0, -1, 0), 1.0,
            lambda co: reg_uv("ms_face", (co.x - lo_f[0]) / (hi_f[0] - lo_f[0]), (co.z - lo_f[1]) / (hi_f[1] - lo_f[1])))
    B.add(mb.bm())
    # neon round the face
    neon = _inset_poly(inner, -0.07)
    B.add(tube([(x, y0 - 0.04, z) for x, z in closed(neon)], 0.024, "neono", 5, caps=False))
    for x, z in neon[::3]:
        B.add(tube([(x, y0 - 0.005, z), (x, y0 - 0.045, z)], 0.008, "steeld", 4))
    # the arrow: a deeper red box, its own neon line, a darker red face inset
    ap = _arrow_outline()
    ad = 0.52
    head = [(-1.40, 7.45), (-0.84, 7.45), (-0.84, 7.75), (0.88, 7.75), (0.88, 7.36), (1.57, 8.08), (0.88, 8.80), (0.88, 8.40)]
    for k in range(6):
        a = PI / 2 + (PI / 2) * k / 5
        head.append((-0.85 + 0.55 * math.cos(a), 7.85 + 0.55 * math.sin(a)))
    ab = extrude_poly(head, ad, "redp", side_mat="redp", back=True)
    xform(ab, T(0, ad / 2, 0) @ R(PI / 2, "X"))
    B.add(ab)
    leg = [p_ for p_ in ap[:7]] + [(-0.84, 7.5), (-1.40, 7.5)]      # the leg: shallower, at the front, so the
    lb = extrude_poly(leg, 0.18, "redp", side_mat="redp", back=True)  # panel's side shows behind it
    xform(lb, T(0, -ad / 2 + 0.18, 0) @ R(PI / 2, "X"))
    B.add(lb)
    an = _inset_poly(ap, 0.08)
    B.add(tube([(x, -ad / 2 - 0.04, z) for x, z in closed(an)], 0.024, "neono", 5, caps=False))
    for x, z in an[::2]:
        B.add(tube([(x, -ad / 2 - 0.005, z), (x, -ad / 2 - 0.045, z)], 0.008, "steeld", 4))
    # posts: rusty pipes from base plates, running up the back as rails; three cross rails with clamps
    for sx in (-0.55, 0.55):
        B.add(cbox2((sx - 0.17, -0.17, 0.0), (sx + 0.17, 0.17, 0.04), 0.01, "rust"))
        B.add(xform(cap_lathe([(0.13, 0.04), (0.11, 0.1), (0.095, 0.12), (0.0, 0.12)], 10, "steel"), T(sx, 0.0, 0.0)))
        B.add(tube([(sx, 0.0, 0.04), (sx, 0.0, z0 + 0.25), (sx, y1 + 0.075, z0 + 0.55), (sx, y1 + 0.075, z0 + ph - 0.25)],
                   0.095, "steel", 10))
    for zr in (z0 + 0.95, z0 + 2.6, z0 + 4.25):
        B.add(tube([(-0.85, y1 + 0.075, zr), (0.85, y1 + 0.075, zr)], 0.05, "steel", 8))
        for sx in (-0.55, 0.55):
            B.add(cbox2((sx - 0.12, y1 + 0.0, zr - 0.09), (sx + 0.12, y1 + 0.2, zr + 0.09), 0.015, "rust"))
    # clamps on the sides
    for zc in (z0 + 0.9, z0 + 2.6, z0 + 4.3):
        for sx in (-1, 1):
            xa = sx * pw / 2
            B.add(cbox2((min(xa, xa + sx * 0.07), y0 + 0.06, zc - 0.05), (max(xa, xa + sx * 0.07), y1 - 0.06, zc + 0.05), 0.01,
                        "steeld"))


def _ms_face(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(232, 220, 192))


def _ms_back(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(84, 138, 128))


MS_TILES = [
    ("ms_face", 192, 576, weathered_tile(_ms_face, (1.4, 4.9), 51, rust=0.48, chip=0.3, dirt=0.25, scratch=0.25,
                                          streak=0.5, edge=0.4)),
    ("ms_back", 192, 576, weathered_tile(_ms_back, (1.74, 5.25), 52, rust=0.5, chip=0.35, dirt=0.3, scratch=0.25,
                                          streak=0.4, edge=0.4)),
]


# ================================================================ the garage
GA = dict(W=10.3, D=10.2, Hs=3.78, ridge=4.72)
GA_EAVE = 4.77                    # the front and back walls' height under the stepped parapets
GA_PARAPET = [(-4.1, 4.77), (-4.1, 5.38), (-2.9, 5.38), (-2.9, 5.9), (-1.47, 5.9), (-1.47, 6.57), (1.47, 6.57),
              (1.47, 5.9), (2.9, 5.9), (2.9, 5.38), (4.1, 5.38), (4.1, 4.77)]


def _stepped(x0, x1, inset=0.0):
    """The stepped false front's top outline over x0..x1 as [(u, v)], symmetric; inset moves it in and down."""
    i = inset
    return [(x0, 4.77 - i), (-4.1 + i, 4.77 - i), (-4.1 + i, 5.38 - i), (-2.9 + i, 5.38 - i), (-2.9 + i, 5.9 - i),
            (-1.47 + i, 5.9 - i), (-1.47 + i, 6.57 - i), (1.47 - i, 6.57 - i), (1.47 - i, 5.9 - i), (2.9 - i, 5.9 - i),
            (2.9 - i, 5.38 - i), (4.1 - i, 5.38 - i), (4.1 - i, 4.77 - i), (x1, 4.77 - i)]


def metric_uv(bm, region, a0, wm, hm, ax_off=0.0, ay_off=0.0):
    """UVs into a wall tile by real distances: faces facing x take y (+ay_off) across, the others x (+ax_off); up
    by z (tops by y). Lets a small piece (a chimney, a pilaster) wear a patch of a wall's brick tile at its scale."""
    lu = L(bm)[3]
    bm.normal_update()
    for f in bm.faces:
        n = f.normal
        for lp in f.loops:
            co = lp.vert.co
            a = co.y + ay_off if abs(n.x) > max(abs(n.y), abs(n.z)) else co.x + ax_off
            b = co.z
            lp[lu].uv = reg_uv(region, (a - a0) / wm, b / hm)
    return bm


def corrugated(B, xe, xr, y0, y1, ze, zr, region, pitch=0.14, depth=0.028, t=0.06):
    """One corrugated-iron slope from the eave (x = xe, z = ze) up to the ridge (x = xr, z = zr), across y0..y1, ribs
    running down the slope; UVs into region (u along y, v down the slope from the ridge), with the eave's edge and
    an underside."""
    mb = MB()
    sgn = 1 if xr > xe else -1
    ys = []
    k = 0
    while y0 + k * pitch < y1 - 1e-6:
        for fr in (0.0, 0.25, 0.5, 0.75):
            y = y0 + (k + fr) * pitch
            if y < y1 - 1e-6:
                ys.append(y)
        k += 1
    ys.append(y1)
    L_ = math.hypot(xr - xe, zr - ze)
    nrm = Vector((-(zr - ze), 0, (xr - xe) * 1.0)).normalized() * (1 if sgn > 0 else -1)
    if nrm.z < 0:
        nrm = -nrm

    def h(y):
        f = ((y - y0) / pitch) % 1.0
        return depth * (0.5 + 0.5 * math.cos(2 * PI * f))

    def P(x_t, y, off):
        x = xe + (xr - xe) * x_t
        z = ze + (zr - ze) * x_t
        return (x + nrm.x * off, y, z + nrm.z * off)

    def uv(co):
        tt = (co.x - xe) / (xr - xe)
        return reg_uv(region, (co.y - y0) / (y1 - y0), tt)
    for a, b in zip(ys[:-1], ys[1:]):
        mb.face([P(0, a, h(a)), P(0, b, h(b)), P(1, b, h(b)), P(1, a, h(a))], "tex", tuple(nrm), 1.0, uv)
        mb.face([P(0, a, h(a)), P(0, a, h(a) - t), P(0, b, h(b) - t), P(0, b, h(b))], "steeld", (-sgn, 0, 0), 0.6)
    mb.face([P(0, y0, -t), P(1, y0, -t), P(1, y1, -t), P(0, y1, -t)], "steeld", tuple(-nrm), 0.7)
    for y, s in ((y0, -1), (y1, 1)):
        mb.face([P(0, y, -t), P(0, y, h(y)), P(1, y, h(y)), P(1, y, -t)], "steeld", (0, s, 0), 0.7)
    B.add(mb.bm())


def propane(B, x, y, z, L_=2.4, r=0.52, mat="creamp2"):
    """A horizontal propane tank on two saddles, along y, its centre at (x, y, z), with a valve dome on top."""
    prof = [(0.0, -L_ / 2), (r * 0.55, -L_ / 2 + 0.05), (r * 0.85, -L_ / 2 + 0.16), (r, -L_ / 2 + 0.34),
            (r, L_ / 2 - 0.34), (r * 0.85, L_ / 2 - 0.16), (r * 0.55, L_ / 2 - 0.05), (0.0, L_ / 2)]
    bm = cap_lathe(prof, 16, mat)
    xform(bm, T(x, y, z) @ R(PI / 2, "X"))
    B.add(bm)
    for yy in (y - L_ * 0.3, y + L_ * 0.3):
        B.add(cbox2((x - r * 0.75, yy - 0.08, 0.0), (x + r * 0.75, yy + 0.08, z - r * 0.6), 0.02, "rust"))
    B.add(xform(cap_lathe([(0.12, 0.0), (0.12, 0.12), (0.0, 0.14)], 10, "steel"), T(x, y, z + r - 0.03)))
    B.add(tube([(x, y + 0.05, z + r + 0.1), (x, y + 0.05, z + r + 0.28), (x + 0.12, y + 0.05, z + r + 0.28)], 0.02, "steeld", 5))


def m_garage(B):
    """A small-town brick garage after the sheet: a stepped false front with a weathered cream panel, a stone ledge
    and caps, a blue door, a shop window and a big roll-up bay door under a steel header, gooseneck lamps; a low
    corrugated-iron gable roof behind with a turbine vent, gutters and downpipes; windows down both sides, a stepped
    back wall with a door, high windows, a meter and its conduit; a chimney stack; tyres, drums and a propane tank."""
    W, D, Hs, ridge = GA["W"], GA["D"], GA["Hs"], GA["ridge"]
    x0, x1 = -W / 2, W / 2
    F = WF((0, 0, 0), (1, 0, 0), "front")
    Rt = WF((x1, 0, 0), (0, 1, 0), "right")
    Bk = WF((0, D, 0), (-1, 0, 0), "back")
    Lf = WF((x0, 0, 0), (0, -1, 0), "left")
    door_o = (-4.3, -3.32, 0.14, 2.68)
    win = (-2.91, -1.37, 1.15, 2.77)
    bay = (-0.9, 3.62, 0.14, 3.36)
    fw = wall(B, F, x0, x1, GA_EAVE, [door_o, win, bay], mat="tex")
    put_tile_uv(fw, "ga_front", 0, 2, (x0 - 0.2, 0.0), (x1 + 0.2, 6.8))
    sw = [(2.87, 4.67, 1.48, 2.95), (6.56, 8.36, 1.48, 2.95)]
    rw = wall(B, Rt, 0, D, Hs, sw, mat="tex")
    put_tile_uv(rw, "ga_right", 1, 2, (-0.2, 0.0), (D + 0.4, 6.4))
    lw = wall(B, Lf, -D, 0, Hs, [(-u1, -u0, v0, v1) for u0, u1, v0, v1 in sw], mat="tex")
    put_tile_uv(lw, "ga_left", -2, 2, (-0.2, 0.0), (D + 0.4, 6.4))
    bdoor = (2.38, 3.33, 0.14, 2.4)
    bwin = [(-2.95, -1.65, 2.78, 3.25), (-0.05, 1.25, 2.78, 3.25)]
    bw = wall(B, Bk, -x1, -x0, GA_EAVE, [bdoor] + bwin, mat="tex")
    put_tile_uv(bw, "ga_back", -1, 2, (x0 - 0.2, 0.0), (x1 + 0.2, 6.8))
    # the front and back walls' inner faces above the roof, and the stepped parapets on them as solid brick
    for wf_y, sgn in ((0.3, 1), (D - 0.3, -1)):
        inner = WF((0, wf_y, 0), (-1, 0, 0) if sgn > 0 else (1, 0, 0), "back" if sgn > 0 else "front")
        iw = wall(B, inner, -x1 if sgn > 0 else x0, -x0 if sgn > 0 else x1, GA_EAVE, [], v0=3.4, mat="tex")
        put_tile_uv(iw, "ga_back" if sgn > 0 else "ga_front", -1 if sgn > 0 else 0, 2, (x0 - 0.2, 0.0), (x1 + 0.2, 6.8))
        pb = extrude_poly(GA_PARAPET, 0.3, "tex", back=True)
        if sgn > 0:
            xform(pb, T(0, 0.3, 0) @ R(PI / 2, "X"))
        else:
            xform(pb, T(0, D - 0.3, 0) @ R(PI, "Z") @ R(PI / 2, "X"))
        metric_uv(pb, "ga_front" if sgn > 0 else "ga_back", x0 - 0.2, 10.7, 6.8, ay_off=-4.1 - wf_y)
        B.add(pb)
        yy0, yy1 = (-0.06, 0.36) if sgn > 0 else (D - 0.36, D + 0.06)
        levels = [(x0 - 0.1, -4.1, GA_EAVE), (4.1, x1 + 0.1, GA_EAVE)]
        levels += [(ua, ub, va) for (ua, va), (ub, vb) in zip(GA_PARAPET[:-1], GA_PARAPET[1:]) if abs(va - vb) < 1e-6]
        for ua, ub, v in levels:            # a stone cap on every level step
            B.add(cbox2((ua - 0.07, yy0, v - 0.02), (ub + 0.07, yy1, v + 0.13), 0.02, "concg"))
    # pilasters at the four corners, proud of the front and back
    for px, py0, py1 in ((x0 - 0.1, -0.1, 0.25), (x1 - 0.62, -0.1, 0.25), (x0 - 0.1, D - 0.25, D + 0.1), (x1 - 0.62, D - 0.25, D + 0.1)):
        pb = cbox2((px, py0, 0.0), (px + 0.72, py1, GA_EAVE - 0.02), 0.015, "tex")
        metric_uv(pb, "ga_front" if py0 < 1 else "ga_back", x0 - 0.2, 10.7, 6.8, ay_off=(px - py0) if py0 < 1 else (px - D + 0.3))
        B.add(pb)
    # the stone ledge across the front, the weathered plaster panel above it in the stepped front
    B.add(cbox2((x0 + 0.35, -0.24, 3.93), (x1 - 0.35, 0.02, 4.18), 0.03, "concg"))
    B.add(cbox2((x0 + 0.3, -0.28, 4.14), (x1 - 0.3, 0.02, 4.22), 0.02, "concg"))
    pan = _stepped(-3.86, 3.86, inset=0.28)
    mbp = MB()
    xs = sorted({u for u, _ in pan} | {-3.86, 3.86})
    puv = (lambda co: reg_uv("ga_panel", (co.x + 3.86) / 7.72, (co.z - 4.22) / 2.08))
    for xa, xb in zip(xs[:-1], xs[1:]):
        tz = min(top_at(pan, xa + 1e-4), top_at(pan, xb - 1e-4))
        if tz <= 4.45:
            continue
        mbp.face([(xa, -0.03, 4.22), (xb, -0.03, 4.22), (xb, -0.03, tz), (xa, -0.03, tz)], "tex", (0, -1, 0), 1.0, puv)
    B.add(mbp.bm())
    # the door, the window, the roll-up door and its steel header
    door(B, F, *door_o, depth=0.16, mat="slate", glass=0.58, panels=((1, 1),), casing=False, lining="steeld", name="Door")
    window(B, F, *win, cols=4, rows=4, glass="glass0", frame="steeld", sill="concg", head=None, depth=0.16, fw=0.06)
    ua, ub, va, vb = bay
    mbr = MB()
    reveal(mbr, ua, ub, va, vb, 0.22, bottom=False)
    put(B, F, mbr.bm())
    rd = F.off(-0.15)
    n = 14
    for k in range(n):
        z0 = va + (vb - va) * k / n
        z1 = va + (vb - va) * (k + 1) / n
        if k == 7:
            for j in range(4):
                xa = ua + 0.3 + j * (ub - ua - 0.6) / 4
                xb = xa + (ub - ua - 0.6) / 4
                gm = MB()
                gm.face([(xa + 0.05, z0 + 0.04, 0.012), (xb - 0.05, z0 + 0.04, 0.012), (xb - 0.05, z1 - 0.04, 0.012),
                         (xa + 0.05, z1 - 0.04, 0.012)], "glass", (0, 0, 1), 1.0, glass_uv((xa, z0, xb, z1), "glass2"))
                put(B, rd, gm.bm())
            put(B, rd, box((ua, z0, -0.01), (ub, z1, 0.0), "chromeg", skip=("-z",)))
            continue
        put(B, rd, fbox((ua, z0, 0), (ub, z1 - 0.014, 0.035), 0.012, "chromeg"))
    put(B, rd, fbox((ua + 0.2, va + 0.22, 0.035), (ub - 0.2, va + 0.29, 0.07), 0.01, "steeld"))
    B.add(cbox2((ua - 0.25, -0.2, vb), (ub + 0.25, 0.02, vb + 0.46), 0.02, "steeld"))
    B.feat("front", "ao", a0=ua, a1=ub, b=vb, length=0.3, k=0.5)
    gooseneck(B, F, -2.15, 3.3, reach=0.5, rise=0.3, mat="steeld", shade_mat="steel", name="Lamp.0")
    gooseneck(B, F, 1.33, 4.3, reach=0.55, rise=0.25, mat="steeld", shade_mat="steel", name="Lamp.1")
    lantern(B, F, -3.82, 3.0, out=0.14, mat="steeld")
    # side windows (both sides), back door, back windows
    for wf, ops in ((Rt, sw), (Lf, [(-u1, -u0, v0, v1) for u0, u1, v0, v1 in sw])):
        for o in ops:
            window(B, wf, *o, cols=4, rows=3, glass="glass0", frame="steeld", sill="concg", head=None, depth=0.16, fw=0.06)
    door(B, Bk, *bdoor, depth=0.12, mat="greyw", panels=((1, 1),), casing=False, lining="steeld", name="BackDoor")
    for o in bwin:
        window(B, Bk, *o, cols=3, rows=1, glass="glass0", frame="steeld", sill="concg", head=None, depth=0.14, fw=0.05)
    # the roof: two corrugated slopes from the side eaves to the ridge, between the two parapets
    ry0, ry1 = 0.3, D - 0.3
    corrugated(B, x0 - 0.32, 0.0, ry0, ry1, Hs + 0.02, ridge, "ga_roof")
    corrugated(B, x1 + 0.32, 0.0, ry0, ry1, Hs + 0.02, ridge, "ga_roof2")
    B.add(tube([(0.0, ry0, ridge + 0.05), (0.0, ry1, ridge + 0.05)], 0.07, "steel", 6))
    turbine(B, 0.0, 2.8, ridge + 0.02, r=0.26)
    for sx, xg in ((-1, x0 - 0.36), (1, x1 + 0.36)):
        path = [(xg, ry1), (xg, ry0)] if sx < 0 else [(xg, ry0), (xg, ry1)]
        eave_gutter(B, path, Hs + 0.0, mat="steel", size=0.12)
        downpipe(B, [(xg + sx * 0.02, 0.45, Hs - 0.1), (x0 - 0.07 if sx < 0 else x1 + 0.07, 0.45, Hs - 0.45),
                     (x0 - 0.07 if sx < 0 else x1 + 0.07, 0.45, 0.25), (x0 - 0.18 if sx < 0 else x1 + 0.18, 0.45, 0.08)],
                 r=0.05, mat="steel", brackets=[(x0 - 0.07 if sx < 0 else x1 + 0.07, 0.45, z) for z in (1.0, 2.4)])
    # conduits and meter boxes
    meter_box(B, Lf, -1.9, 1.35, mat="greyw")
    B.add(tube([(x0 - 0.07, 1.9, 1.85), (x0 - 0.07, 1.9, Hs - 0.1)], 0.02, "steeld", 5))
    meter_box(B, Bk, -3.9, 1.3, mat="greyw")
    B.add(tube([(3.65, D + 0.07, 1.8), (3.65, D + 0.07, 4.05), (-4.9, D + 0.07, 4.05)], 0.035, "steel", 6))
    # the chimney stack in the middle of the back, hidden behind both parapets' tops but seen from the sides; lamps on
    # the back corners
    chx, chy = 0.0, D - 0.72
    cb = cbox2((chx - 0.36, chy - 0.36, 3.6), (chx + 0.36, chy + 0.36, 6.22), 0.01, "tex")
    metric_uv(cb, "ga_right", -0.2, 10.8, 6.4, ax_off=chy - chx)
    B.add(cb)
    B.add(cbox2((chx - 0.44, chy - 0.44, 6.22), (chx + 0.44, chy + 0.44, 6.32), 0.02, "concg"))
    for u in (-4.6, 4.6):
        gooseneck(B, Bk, u, 3.6, reach=0.5, rise=0.25, mat="steeld", shade_mat="steel", name="Lamp.%d" % (2 if u < 0 else 3))
    # the ground: a concrete apron in front of the bay, a footing round the walls
    B.add(cbox2((x0 - 0.15, -0.15, -0.02), (x1 + 0.15, D + 0.15, 0.14), 0.02, "conc"))
    B.add(cbox2((-1.3, -1.3, -0.02), (4.1, 0.0, 0.1), 0.02, "concg"))
    # things left by the walls: a tyre and a drum at the front, tyre stacks, two drums and the propane tank on the right
    tire(B, (3.95, -0.3, 0.56), axis=(0.0, 1.0, 0.18), R_=0.42, r=0.13)
    drum(B, 4.68, -0.42, 0.0, mat="rust")
    for ty in (8.05, 8.75):
        for k in range(3):
            tire(B, (x1 + 0.45, ty, 0.08 + k * 0.17), axis=(0, 0, 1), R_=0.33, r=0.085)
    drum(B, x1 + 0.42, 5.85, 0.0, mat="redp")
    drum(B, x1 + 0.42, 6.5, 0.0, mat="olive")
    propane(B, x1 + 0.78, 2.35, 0.72)


def _ga_roof(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(150, 146, 138))


def _ga_panel(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(222, 204, 170))


def _ga_tiles():
    return [
        ("ga_front", 820, 540, brick_paint((10.7, 6.8), 61, effl=1.05)),
        ("ga_back", 820, 540, brick_paint((10.7, 6.8), 62, effl=1.0)),
        ("ga_right", 680, 400, brick_paint((10.8, 6.4), 63, effl=1.1)),
        ("ga_left", 680, 400, brick_paint((10.8, 6.4), 64, effl=1.0)),
        ("ga_panel", 560, 160, weathered_tile(_ga_panel, (7.7, 2.1), 67, rust=0.45, chip=0.3, dirt=0.15, scratch=0.1,
                                               streak=0.8, edge=0.6)),
        ("ga_roof", 700, 360, weathered_tile(_ga_roof, (9.6, 5.5), 65, rust=0.62, chip=0.1, dirt=0.0, scratch=0.0,
                                              streak=0.7)),
        ("ga_roof2", 700, 360, weathered_tile(_ga_roof, (9.6, 5.5), 66, rust=0.62, chip=0.1, dirt=0.0, scratch=0.0,
                                               streak=0.7)),
    ]


# ================================================================ the billboard
BB = dict(bw=9.3, bz0=2.33, bz1=6.29, deck=2.2, posts=(-3.95, 0.0, 3.95))


def m_billboard(B):
    """A roadside billboard after the sheet: a painted sunset-over-the-sea picture on horizontal boards in a thin
    frame, three gooseneck lamps leaning over it, a catwalk with a timber rail along its foot on joists and knee
    braces, three heavy timber posts with diagonal braces; the back weathered grey boards on battens and rails with
    rusty bolt plates."""
    bw, z0, z1, dz = BB["bw"], BB["bz0"], BB["bz1"], BB["deck"]
    hx = bw / 2
    # the board: picture in front, grey boards behind, timber edges
    yb0, yb1 = 0.0, 0.07
    mb = MB()
    mb.face([(-hx, yb0, z0), (hx, yb0, z0), (hx, yb0, z1), (-hx, yb0, z1)], "tex", (0, -1, 0), 1.0,
            lambda co: reg_uv("bb_face", (co.x + hx) / bw, (co.z - z0) / (z1 - z0)))
    mb.face([(hx, yb1, z0), (-hx, yb1, z0), (-hx, yb1, z1), (hx, yb1, z1)], "tex", (0, 1, 0), 1.0,
            lambda co: reg_uv("bb_back", (hx - co.x) / bw, (co.z - z0) / (z1 - z0)))
    B.add(mb.bm())
    for lo, hi in (((-hx - 0.06, -0.035, z0 - 0.06), (hx + 0.06, yb1 + 0.02, z0)), ((-hx - 0.06, -0.035, z1), (hx + 0.06, yb1 + 0.02, z1 + 0.07)),
                   ((-hx - 0.06, -0.035, z0), (-hx, yb1 + 0.02, z1)), ((hx, -0.035, z0), (hx + 0.06, yb1 + 0.02, z1))):
        timber(B, lo, hi, "bb_grain_h" if hi[0] - lo[0] > 1 else "bb_grain_v")
    # the back: four battens up, three rails across, bolt plates where they cross
    bx = (-4.47, -1.5, 1.5, 4.47)
    for x in bx:
        timber(B, (x - 0.08, yb1, z0), (x + 0.08, yb1 + 0.1, z1), "bb_grain_v")
    rails = (2.97, 4.55, 6.13)
    for zr in rails:
        timber(B, (-hx, yb1 + 0.1, zr - 0.08), (hx, yb1 + 0.2, zr + 0.08), "bb_grain_h")
        for x in bx:
            B.add(cbox2((x - 0.1, yb1 + 0.2, zr - 0.1), (x + 0.1, yb1 + 0.215, zr + 0.1), 0.005, "rust"))
    # the posts: three heavy timbers from the ground to the board's top, bolt plates, braces up to the deck beam
    py0, py1 = yb1 + 0.2, yb1 + 0.45
    for px in BB["posts"]:
        timber(B, (px - 0.13, py0, 0.0), (px + 0.13, py1, z1 + 0.06), "bb_grain_v")
        for zb in (0.9, 1.9, z0 + 0.4, 4.0, 5.6):
            B.add(cbox2((px - 0.07, py0 - 0.012, zb - 0.07), (px + 0.07, py0, zb + 0.07), 0.004, "rust"))
        for sx in (-1, 1):
            beam(B, (px + sx * 0.1, py0 - 0.05, 1.2), (px + sx * 0.85, py0 - 0.05, dz - 0.2), 0.14, 0.12)
        # the joist under the catwalk and its knee brace
        timber(B, (px - 0.08, -1.0, dz - 0.32), (px + 0.08, py1, dz - 0.12), "bb_grain_h")
        beam(B, (px, py0 - 0.02, 1.35), (px, -0.82, dz - 0.3), 0.12, 0.12)
    # the beam the braces meet, the catwalk deck, its rail
    timber(B, (-hx - 0.4, py0 - 0.14, dz - 0.32), (hx + 0.4, py0, dz - 0.12), "bb_grain_h")
    timber(B, (-5.0, -1.02, dz - 0.32), (5.0, -0.88, dz - 0.12), "bb_grain_h")
    deck = cbox2((-5.0, -1.0, dz - 0.12), (5.0, -0.02, dz), 0.01, "tex")
    up = [f for f in deck.faces if f.normal.z > 0.9]
    plane_uv(deck, "bb_deck", 0, 1, (-5.0, -1.0), (5.0, -0.02), faces=up)
    uv_box(deck, [f for f in deck.faces if f.normal.z <= 0.9], "bb_grain_h", 0.01)
    B.add(deck)
    ry = -0.96
    xs = list(np.linspace(-4.96, 4.96, 9))
    for x in xs:
        B.add(cbox2((x - 0.035, ry - 0.035, dz), (x + 0.035, ry + 0.035, 3.02), 0.008, "timber"))
    for zr, th in ((3.0, 0.05), (2.62, 0.035)):
        B.add(cbox2((-4.98, ry - 0.03, zr - th), (4.98, ry + 0.03, zr), 0.008, "timber"))
        for sx in (-4.96, 4.96):
            B.add(cbox2((sx - 0.03, -0.96, zr - th), (sx + 0.03, -0.05, zr), 0.008, "timber"))
    for sx in (-4.96, 4.96):
        B.add(cbox2((sx - 0.035, -0.45, dz), (sx + 0.035, -0.38, 3.02), 0.008, "timber"))
    # three gooseneck lamps over the face from the board's top
    for lx in (-2.8, 0.0, 2.8):
        B.add(cbox2((lx - 0.08, yb1 + 0.02, z1 + 0.02), (lx + 0.08, yb1 + 0.12, z1 + 0.14), 0.01, "steeld"))
        path = [(lx, yb1 + 0.07, z1 + 0.1), (lx, yb1 + 0.07, z1 + 0.42)]
        for k in range(1, 7):
            a = PI / 2 * k / 6
            path.append((lx, yb1 + 0.07 - 0.32 * math.sin(a), z1 + 0.42 + 0.14 * math.sin(a) - 0.0 * k))
        path.append((lx, -0.55, z1 + 0.52))
        path.append((lx, -0.68, z1 + 0.46))
        B.add(tube(path, 0.028, "steel", 6))
        sh, _ = lathe([(0.0, -0.13), (0.2, -0.13), (0.19, -0.11), (0.07, 0.0), (0.04, 0.04), (0.0, 0.05)], 12,
                      ["lamp", "steel", "steel", "steel", "steel"], phase=0.5)
        xform(sh, T(lx, -0.72, z1 + 0.42) @ R(0.45, "X"))
        B.add(sh)


def _bb_tiles():
    return [
        ("bb_face", 1500, 640, sunset_paint((9.3, 3.96), 71)),
        ("bb_back", 900, 384, C.planks((0.62, 0.59, 0.54), (9.3, 3.96), 72, board=0.16, vertical=True, grey=0.6,
                                       gaps=0.7, nails=True, paint_loss=0.35, under=(0.82, 0.76, 0.64))),
        ("bb_grain_v", 96, 384, grain((0.56, 0.48, 0.38), (0.4, 3.0), 73, vertical=True)),
        ("bb_grain_h", 384, 96, grain((0.56, 0.48, 0.38), (3.0, 0.4), 74, vertical=False)),
        ("bb_deck", 512, 64, C.planks((0.55, 0.47, 0.37), (10.0, 1.0), 75, board=0.14, vertical=False, grey=0.5, gaps=0.8,
                                      nails=False)),
    ]


# ---------------------------------------------------------------- specs
SPECS = {
    "motel_block": Spec("motel_block", "Motel Block", "building", m_motel_block, (MB_W, MB_D, MB_H, 0.0), atlas=2048,
                        maps={"front": (-12.6, 12.6, 0.0, 4.9), "back": (-12.6, 12.6, 0.0, 4.9),
                              "right": (-3.2, 5.3, 0.0, 4.9), "left": (-3.2, 5.3, 0.0, 4.9), "roof": (-12.6, 12.6, -3.1, 5.3)},
                        ppm=56, tiles=_band_tiles(), pal={"wall": (0.91, 0.84, 0.70), "trim": (0.90, 0.84, 0.72)},
                        style={"wall": "render", "age": 1.0, "under": (0.82, 0.70, 0.58)}, footprint=(24.9, 8.3)),
    "motel_sign": Spec("motel_sign", "Motel Sign", "sign", m_motel_sign, (3.0, 0.8, 8.8, 0.0), atlas=1024, maps={},
                       tiles=MS_TILES, footprint=(1.4, 0.3)),
    "garage": Spec("garage", "Garage", "building", m_garage, (GA["W"], GA["D"], GA["Hs"], 1.0), atlas=2048,
                   maps={"front": (-5.6, 5.6, 0.0, 6.9)}, ppm=72, tiles=_ga_tiles(),
                   pal={"wall": (0.58, 0.30, 0.21), "trim": (0.80, 0.78, 0.74)},
                   style={"wall": "render", "age": 0.85, "under": (0.78, 0.68, 0.56)}, footprint=(10.3, 10.5),
                   centre=(0.0, GA["D"] / 2)),      # the building on the origin, not its yard clutter
    "billboard": Spec("billboard", "Billboard", "sign", m_billboard, (10.0, 1.5, 6.3, 0.0), atlas=2048, maps={},
                      tiles=_bb_tiles(), footprint=(7.5, 0.5)),
}
