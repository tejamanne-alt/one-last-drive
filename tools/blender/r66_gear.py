"""The car's bolt-on upgrades, what they drop on the road (the caltrops, the oil slick) and the scrap pickup, built from
real parts in worn, rusted steel (owner, 3 Dec 2026: "Take care of other props", after the cars were made "realistic
and cinematic"; until then these were the first kit's toy blocks, flat grey and mustard).

Same method as the other part-built models (r66_common.py): metres, Z up, the front looking along -Y. Each model is
made of a few materials, each a painted tile of its own (rusted bare steel, worn paint, chrome, rubber, a lamp's lens,
oil), laid on by a box projection at the tile's real size in metres (skin()), so rust, chips and scratches keep their
real scale on every part. The tiles also paint the surface map (rough rust, shiny scratches and chrome, glossy oil).

The upgrades (UPGRADES, built into the upgrades kit by upgrades_kit.py) keep their origin on the attach point they
bolt onto: front parts reach forward from it, rear parts backward, side plates outward. Their sizes are the first
kit's, so they still fit every car's Attach.* nodes (meshy_import.py). The road's models (SPECS, joined to the
route66 kit by route66_structures.py) stand on the ground, centred.
"""

from __future__ import annotations

import math

import numpy as np
from mathutils import Vector

import bk_geo as G
import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi

# The materials: each face's colour comes from its tile ('keep': white vertex colour, its own UVs); the lens glows.
GEAR_MAT = {k: (0, (1.0, 1.0, 1.0), "keep", 0.0) for k in (
    "g_steel", "g_paint", "g_dark", "g_chrome", "g_rubber", "g_rust", "g_oil", "g_blue", "g_mesh", "g_cable")}
GEAR_MAT["g_lens"] = (2, (1.0, 1.0, 1.0), "keep", 0.0)
for _k, _v in GEAR_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1
G.PART["g_lens"] = 2


# ---------------------------------------------------------------- tiles: worn metal, with its surface
def _n(H_, W_, wm, hm, cell, seed, octaves=1):
    """Noise with cells of about `cell` metres over a tile wm x hm metres (no finer than 3 pixels a cell)."""
    cu = min(wm / cell, W_ / 3.0)
    cv = min(hm / cell, H_ / 3.0)
    return C.fbm(H_, W_, cu, cv, seed, octaves) if octaves > 1 else C.pnoise(H_, W_, cu, cv, seed)


def _cut(q, frac, soft=0.012):
    """The part of the tile where q is in its top `frac` (a share of the tile's area, whatever q's spread)."""
    if frac <= 0:
        return np.zeros_like(q)
    t = float(np.quantile(q, 1.0 - min(frac, 1.0)))
    return C._ss(t - soft, t + soft, q)


def metal(size, seed, paint=None, cover=0.75, rust=0.4, dirt=0.3, scratch=0.3, streak=0.3, bare=(0.30, 0.31, 0.33),
          paint_rough=0.6, bare_rough=0.5, gloss=None):
    """Steel after years on the road, over a tile `size` = (width, height) metres: dark hot-rolled steel with its mill
    scale, or a coat of `paint` on `cover` of it, chipped away in ragged flakes to steel that has flash-rusted brown;
    rust blooming through both (rougher, darker at the cores, pitted), run down in streaks, a few scratches through to
    the steel, road dust from the bottom. Every share is of the tile's area (_cut), so `cover` 0.75 is three quarters
    painted, and rust 1 rusts about a third of it (scrap goes up to 2.4, nearly all). gloss: the paint's roughness if
    not paint_rough. Returns (colour, roughness, metal)."""
    wm, hm = size

    def f(U, V, w, h):
        H_, W_ = U.shape
        big = _n(H_, W_, wm, hm, 0.35, seed, 4)
        mid = _n(H_, W_, wm, hm, 0.08, seed + 1, 3)
        fine = _n(H_, W_, wm, hm, 0.012, seed + 2)
        grain = _n(H_, W_, wm, hm, 0.004, seed + 3)
        low = np.clip(1 - V, 0, 1)
        # bare steel: dark grey, blue-black mill scale in patches, a fine grain
        scale = C._ss(0.45, 0.6, big * 0.5 + mid * 0.5)
        col = np.ones(U.shape + (3,), np.float32) * np.array(bare, np.float32)
        col *= (0.9 + 0.16 * mid + 0.08 * (grain - 0.5))[..., None]
        col = C._blend(col, scale, (0.2, 0.21, 0.23), 0.45)
        rough = bare_rough + 0.1 * mid + 0.08 * scale
        met = 0.72 - 0.12 * scale
        gone = np.ones(U.shape, np.float32)          # where the steel is open to the weather
        if paint is not None:
            # the paint's chips: big worn patches broken up by small flakes at their edges
            q = 0.55 * big + 0.25 * mid + 0.2 * fine + 0.06 * (grain - 0.5) + 0.08 * low ** 2
            p = _cut(q, cover)
            gone = 1 - p
            # under the chips the steel has flash-rusted: brown-black, dull
            col = C._blend(col, 0.5 + 0.5 * C._ss(0.3, 0.7, fine), (0.22, 0.15, 0.1), 0.7)
            rough = rough + 0.15 * gone
            met = met * 0.6
            pc = np.array(paint, np.float32)[None, None] * (0.9 + 0.14 * big + 0.06 * (fine - 0.5))[..., None]
            # sun-faded on the top, a little chalky
            pc = pc * (1 - 0.12 * V[..., None]) + 0.12 * V[..., None] * pc.mean(axis=2, keepdims=True) * 1.15
            col = col * (1 - p[..., None]) + pc * p[..., None]
            rough = rough * (1 - p) + (gloss if gloss is not None else paint_rough) * p + 0.08 * p * mid
            met = met * (1 - p)
            # the chips' raised edge: a thin rim of lighter primer
            rim = C._ss(0.0, 0.6, p) * C._ss(1.0, 0.6, p)
            col = C._blend(col, rim, (0.46, 0.43, 0.40), 0.35)
        if rust > 0:
            # rust in a few blooms, heavier toward the bottom and where the paint has gone
            r = 0.6 * big + 0.22 * mid + 0.18 * fine + 0.3 * low ** 3 + 0.1 * gone
            m = _cut(r, 0.35 * rust, 0.01)
            core = _cut(r, min(0.15 * rust, 0.12), 0.03)
            rc = np.array((0.42, 0.24, 0.12), np.float32)[None, None] * (0.8 + 0.4 * fine[..., None])
            rc = C._blend(rc, C._ss(0.55, 0.8, grain), (0.52, 0.30, 0.14), 0.5)
            col = C._blend(col, m, rc, 0.95)
            col = C._blend(col, core * C._ss(0.4, 0.6, fine), (0.24, 0.13, 0.08), 0.6)
            # pits: dark specks in the rust
            pits = C._ss(0.72, 0.8, grain) * core
            col = C._mul(col, pits, (0.5, 0.45, 0.42), 0.8)
            halo = _cut(r, 0.55 * rust, 0.02) * (1 - m)
            col = C._mul(col, halo, (0.84, 0.74, 0.62), 0.4)
            rough = rough * (1 - m) + (0.88 + 0.08 * fine) * m
            met = met * (1 - m) + 0.06 * m
        if streak > 0:
            cols = C.pnoise(H_, W_, min(wm / 0.04, W_ / 3.0), 2, seed + 5)
            run = C.pnoise(H_, W_, min(wm / 0.06, W_ / 3.0), max(2, hm / 0.6), seed + 6)
            m = C._ss(0.62, 0.82, cols * 0.6 + run * 0.4) * (0.35 + 0.65 * low) * streak
            col = C._mul(col, m, (0.66, 0.5, 0.38), 0.8)
            rough = rough + 0.12 * m
        if scratch > 0:
            rng = np.random.default_rng(seed + 9)
            sc = np.zeros(U.shape, np.float32)
            for _ in range(min(90, int(35 * scratch * max(1.0, wm * hm)))):
                x0, y0 = rng.random(), rng.random()
                ang = rng.uniform(-0.5, 0.5) + (PI / 2 if rng.random() < 0.3 else 0)
                ln = rng.uniform(0.015, 0.07)
                px0, py0 = x0 * W_, (1 - y0) * H_
                pdx, pdy = math.cos(ang) * ln / wm * W_, -math.sin(ang) * ln / hm * H_
                c0, c1 = int(max(0, min(px0, px0 + pdx) - 2)), int(min(W_, max(px0, px0 + pdx) + 3))
                r0, r1 = int(max(0, min(py0, py0 + pdy) - 2)), int(min(H_, max(py0, py0 + pdy) + 3))
                if c1 <= c0 or r1 <= r0:
                    continue
                yy, xx = np.mgrid[r0:r1, c0:c1].astype(np.float32)
                t = np.clip(((xx - px0) * pdx + (yy - py0) * pdy) / (pdx * pdx + pdy * pdy + 1e-9), 0, 1)
                d = np.hypot(xx - px0 - t * pdx, yy - py0 - t * pdy)
                sc[r0:r1, c0:c1] = np.maximum(sc[r0:r1, c0:c1], C._ss(1.0, 0.2, d) * rng.uniform(0.3, 0.7))
            col = C._blend(col, sc, (0.5, 0.5, 0.52), 0.6)
            rough = rough * (1 - sc) + 0.35 * sc
            met = np.maximum(met, sc * 0.9)
        if dirt > 0:
            g = C._ss(0.5, 0.0, V) * (0.5 + 0.5 * mid) * dirt
            col = C._blend(col, g, (0.48, 0.42, 0.35), 0.6)
            rough = rough + 0.2 * g
            met = met * (1 - 0.6 * g)
        return col, np.clip(rough, 0.05, 1.0), np.clip(met, 0, 1)
    return f


def chrome(size, seed):
    """Old chrome: bright, a little hazy, pitted and freckled with rust."""
    wm, hm = size

    def f(U, V, w, h):
        H_, W_ = U.shape
        mid = _n(H_, W_, wm, hm, 0.05, seed, 3)
        grain = _n(H_, W_, wm, hm, 0.004, seed + 1)
        col = np.ones(U.shape + (3,), np.float32) * np.array((0.78, 0.79, 0.80), np.float32)
        col *= (0.9 + 0.15 * mid)[..., None]
        fr = C._ss(0.8, 0.86, grain * 0.7 + mid * 0.3)
        col = C._blend(col, fr, (0.44, 0.26, 0.14), 0.85)
        haze = C._ss(0.4, 0.8, mid)
        rough = 0.12 + 0.12 * haze + 0.7 * fr
        met = 1.0 - 0.9 * fr
        return col, rough, met
    return f


def rubber(size, seed):
    def f(U, V, w, h):
        H_, W_ = U.shape
        n = _n(H_, W_, size[0], size[1], 0.05, seed, 3)
        col = np.ones(U.shape + (3,), np.float32) * (0.075 + 0.03 * n)[..., None]
        col = C._blend(col, C._ss(0.4, 0.0, V) * n, (0.36, 0.32, 0.27), 0.5)
        return col, np.full(U.shape, 0.85, np.float32), np.zeros(U.shape, np.float32)
    return f


# ---------------------------------------------------------------- laying the tiles on
class Tiles:
    """A model's materials and their tiles: mat -> (region, (width, height) metres, painter). skin(B) lays each tile on
    every face of its material by a box projection from the model's lower corner, at the tile's real size: each tile
    is sized (the model's longest side, its next), so no face runs off its edge."""

    def __init__(self, ppm, **tiles):
        self.ppm = ppm
        self.t = {"g_" + k: v for k, v in tiles.items()}

    def specs(self):
        return [(m[2:], max(16, int(s[0] * self.ppm)), max(16, int(s[1] * self.ppm)), fn) for m, (s, fn) in self.t.items()]

    def skin(self, B):
        mats = {G.MID[m]: (m[2:], s) for m, (s, _) in self.t.items()}
        vs = [v.co for bm in B.pieces for v in bm.verts]
        lo = [min(v[i] for v in vs) for i in range(3)]
        ext = [max(v[i] for v in vs) - lo[i] for i in range(3)]
        # each facing's two axes, the model's longer one along the tile's width (tiles are sized (longest, next))
        pairs = [tuple(sorted(ab, key=lambda i: -ext[i])) for ab in ((1, 2), (0, 2), (0, 1))]
        for bm in B.pieces:
            lm, lu = G.L(bm)[0], G.L(bm)[3]
            bm.normal_update()
            for f in bm.faces:
                if f[lm] not in mats:
                    continue
                region, (sw, sh) = mats[f[lm]]
                ax = max(range(3), key=lambda i: abs(f.normal[i]))
                a, b = pairs[ax]
                for lp in f.loops:
                    co = lp.vert.co
                    lp[lu].uv = G.reg_uv(region, (co[a] - lo[a]) / sw, (co[b] - lo[b]) / sh)


# ---------------------------------------------------------------- small parts
def at(bm, M):
    return G.xform(bm, M)


def hexagon(r):
    return [(r * math.cos(PI / 6 + k * PI / 3), r * math.sin(PI / 6 + k * PI / 3)) for k in range(6)]


def bolt(B, p, n, r=0.012, mat="g_steel", washer=True):
    """A hex bolt head (with its washer) on a face at p whose outward normal is n."""
    M = G.frame(p, n)
    if washer:
        B.add(at(G.cap_lathe([(r * 1.7, 0.0), (r * 1.7, r * 0.25), (0.0, r * 0.25)], 10, mat), M))
    B.add(at(G.prism(hexagon(r), r * 0.2, r * 0.95, mat, caps=(False, True)), M))


def rod(path, r, mat, sides=8, caps=True):
    return G.tube(path, r, mat, sides, caps)


def plate(lo, hi, mat, r=0.003):
    return G.cbox2(lo, hi, r, mat)


def cone(p0, p1, r, mat, sides=8):
    """A spike from p0 (its base, radius r) to a point at p1."""
    sec = [(r * math.cos(2 * PI * (k + 0.5) / sides), r * math.sin(2 * PI * (k + 0.5) / sides)) for k in range(sides)]
    t = Vector(p1) - Vector(p0)
    up = (0, 0, 1) if abs(t.normalized().z) < 0.9 else (1, 0, 0)
    return G.sweep([p0, Vector(p0) + t * 0.55, p1], up, sec, mat, caps=True, scales=[1.0, 0.46, 0.02])


def weld(B, path, r=0.006, mat="g_steel"):
    """A weld bead along a path: a row of small flattened beads."""
    P = [Vector(p) for p in path]
    for a, b in zip(P, P[1:]):
        n = max(2, int((b - a).length / (r * 1.6)))
        for k in range(n):
            q = a + (b - a) * (k + 0.5) / n
            B.add(at(C.sphere(r, 6, 3, mat), G.T(q) @ G.S(1.0, 1.0, 0.7)))


def annulus(outer, inner, z0, z1, mat):
    """A flat ring between two outlines of as many points (x, y), from z0 to z1: top, bottom and both walls."""
    n = len(outer)
    V = [(x, y, z0) for x, y in outer] + [(x, y, z1) for x, y in outer] + \
        [(x, y, z0) for x, y in inner] + [(x, y, z1) for x, y in inner]
    o0, o1, i0, i1 = 0, n, 2 * n, 3 * n
    F = []
    for k in range(n):
        j = (k + 1) % n
        F += [(o1 + k, o1 + j, i1 + j, i1 + k), (o0 + j, o0 + k, i0 + k, i0 + j),
              (o0 + k, o0 + j, o1 + j, o1 + k), (i0 + j, i0 + k, i1 + k, i1 + j)]
    bm, _ = G.bm_from(V, F, mat)
    return G.fix_normals(bm)


def ring_pts(r, n, a0=0.0):
    return [(r * math.cos(a0 + 2 * PI * k / n), r * math.sin(a0 + 2 * PI * k / n)) for k in range(n)]


def gear(B, M, teeth=16, r_tip=0.15, r_root=0.128, r_rim=0.108, r_hub=0.04, r_bore=0.02, thick=0.022, spokes=5,
         mat="g_rust"):
    """A cast spur gear on its local XY plane (axis Z): toothed rim, spokes, hub with its bore."""
    outer, inner = [], []
    for k in range(teeth):
        a = 2 * PI * k / teeth
        da = 2 * PI / teeth
        for frac, rr in ((-0.25, r_root), (-0.12, r_tip), (0.12, r_tip), (0.25, r_root)):
            outer.append((rr * math.cos(a + frac * da), rr * math.sin(a + frac * da)))
            inner.append((r_rim * math.cos(a + frac * da), r_rim * math.sin(a + frac * da)))
    B.add(at(annulus(outer, inner, 0.0, thick, mat), M))
    B.add(at(annulus(ring_pts(r_hub, 16), ring_pts(r_bore, 16), -0.004, thick + 0.004, mat), M))
    for k in range(spokes):
        a = 2 * PI * (k + 0.5) / spokes
        d = Vector((math.cos(a), math.sin(a), 0))
        B.add(at(G.sweep([d * (r_hub - 0.004) + Vector((0, 0, thick / 2)), d * (r_rim + 0.004) + Vector((0, 0, thick / 2))],
                         (0, 0, 1), [(-thick * 0.35, -0.011), (thick * 0.35, -0.011), (thick * 0.35, 0.011),
                                     (-thick * 0.35, 0.011)], mat), M))


def helix(B, M, r=0.055, wire=0.009, turns=6.5, length=0.22, mat="g_rust"):
    """A coil spring along its local Z."""
    n = int(turns * 11)
    path = [(r * math.cos(2 * PI * turns * k / n), r * math.sin(2 * PI * turns * k / n), length * k / n) for k in range(n + 1)]
    B.add(at(rod(path, wire, mat, 6), M))


def bent_plate(B, M, length, width, thick=0.008, bend=0.0, at_frac=0.6, mat="g_rust"):
    """A cut plate along its local X, width along Y, bent up by `bend` radians at at_frac of its length."""
    x_b = -length / 2 + length * at_frac
    rest = length * (1 - at_frac)
    path = [(-length / 2, 0, 0), (x_b - 0.02, 0, 0), (x_b + 0.02 * math.cos(bend), 0, 0.02 * math.sin(bend)),
            (x_b + rest * math.cos(bend), 0, rest * math.sin(bend))]
    sec = [(-thick / 2, -width / 2), (thick / 2, -width / 2), (thick / 2, width / 2), (-thick / 2, width / 2)]
    B.add(at(G.sweep(path, lambda i, p, t: Vector((-t.z, 0, t.x)), sec, mat), M))


# ================================================================ the upgrades
STEEL_GREY = (0.40, 0.41, 0.43)
OLIVE = (0.29, 0.30, 0.20)
BLACK_PAINT = (0.07, 0.07, 0.075)


def _plow_tiles():
    return Tiles(240, steel=((2.35, 0.95), metal((2.35, 0.95), 501, rust=0.55, scratch=0.5, streak=0.5)),
                 dark=((2.35, 0.95), metal((2.35, 0.95), 502, paint=BLACK_PAINT, cover=0.68, rust=0.45)))


PLOW = _plow_tiles()


def m_plow_blade(B):
    """A plough blade off a snow truck, cut down to the car: a curved moldboard 2.2 m across, concave to the front,
    with a rolled top lip and a cutting edge bolted along its foot; behind it, horizontal ribs and vertical stiffeners,
    and two push frames with their pivot lugs back to the bumper (art/references/plow_blade_views.png)."""
    W = 1.1
    # the moldboard's profile (y, z), concave to the front (-Y): an arc about a centre ahead of it
    prof = []
    for k in range(13):
        a = math.radians(-50 + 110 * k / 12)
        prof.append((-0.65 + 0.4 * math.cos(a), 0.06 + 0.4 * math.sin(a)))
    th = 0.012
    for sx0, sx1 in ((-W, W),):
        mb = []
        for (y0, z0), (y1, z1) in zip(prof, prof[1:]):
            # one band of the plate, front and back faces and its thickness
            n = Vector((0, z1 - z0, -(y1 - y0))).normalized() * th   # toward the back
            q = [Vector((sx0, y0, z0)), Vector((sx1, y0, z0)), Vector((sx1, y1, z1)), Vector((sx0, y1, z1))]
            mb.append((q, n))
        V, F = [], []
        for q, n in mb:
            i = len(V)
            V += [tuple(v) for v in q] + [tuple(v + n) for v in q]
            F += [(i, i + 1, i + 2, i + 3), (i + 7, i + 6, i + 5, i + 4), (i, i + 4, i + 5, i + 1), (i + 3, i + 2, i + 6, i + 7),
                  (i, i + 3, i + 7, i + 4), (i + 1, i + 5, i + 6, i + 2)]
        bm, _ = G.bm_from(V, F, "g_steel")
        B.add(G.fix_normals(bm))
    top_y, top_z = prof[-1]
    bot_y, bot_z = prof[0]
    # the rolled lip along the top
    B.add(rod([(-W - 0.005, top_y + 0.005, top_z), (W + 0.005, top_y + 0.005, top_z)], 0.016, "g_steel", 10))
    # end plates closing each side of the curve
    for sx in (-1, 1):
        pts = list(prof) + [(-0.2, prof[-1][1] - 0.07), (-0.2, prof[0][1] + 0.07)]
        ep = G.extrude_poly(pts, 0.012, "g_steel", back=True)
        at(ep, G.T(sx * (W + (0.0 if sx > 0 else 0.012)), 0, 0) @ G.R(PI / 2, "Y") @ G.R(PI / 2, "Z"))
        B.add(G.fix_normals(ep))
    # the cutting edge: a flat bar bolted along the foot, a row of bolts
    ce = plate((-W, bot_y - 0.01, bot_z - 0.05), (W, bot_y + 0.012, bot_z + 0.07), "g_dark", 0.004)
    B.add(ce)
    for k in range(15):
        x = -W + 0.08 + k * (2 * W - 0.16) / 14
        bolt(B, (x, bot_y - 0.01, bot_z + 0.025), (0, -1, 0), 0.011, "g_steel", washer=False)
    # behind: three horizontal ribs following the curve's back, vertical stiffeners
    for zf in (0.25, 0.55, 0.8):
        i = int(zf * (len(prof) - 1))
        y, z = prof[i]
        B.add(plate((-W + 0.02, y + 0.012, z - 0.03), (W - 0.02, y + 0.06, z + 0.03), "g_dark", 0.004))
    for x in (-0.95, -0.55, -0.18, 0.18, 0.55, 0.95):
        path = [(x, y + 0.012, z) for y, z in prof[1:-1]]
        sec = [(0.0, -0.006), (0.05, -0.006), (0.05, 0.006), (0.0, 0.006)]
        B.add(G.sweep(path, lambda i, p, t: Vector((0, t.z, -t.y)), sec, "g_dark"))
    # the push frames: an A of box section from the blade's back into the bumper (its origin is the bumper's face,
    # Attach.Ram), the pivot lugs. The blade stood 45 cm off the face with frames stopping short of it, and on the
    # Stratos it looked a metre off the nose with its arms in the air (Unity check, 3 Dec 2026).
    for sx in (-0.52, 0.52):
        mid_y, mid_z = prof[len(prof) // 2]
        for zz in (mid_z + 0.14, mid_z - 0.14):
            B.add(G.sweep([(sx, mid_y + 0.05, zz), (sx, 0.2, 0.03)], (0, 0, 1),
                          [(-0.03, -0.03), (0.03, -0.03), (0.03, 0.03), (-0.03, 0.03)], "g_dark"))
        B.add(plate((sx - 0.06, -0.08, -0.08), (sx + 0.06, 0.0, 0.14), "g_dark", 0.004))
        for dx in (-0.035, 0.035):
            B.add(plate((sx + dx - 0.008, -0.16, -0.05), (sx + dx + 0.008, -0.06, 0.09), "g_steel", 0.003))
        B.add(rod([(sx - 0.06, -0.12, 0.02), (sx + 0.06, -0.12, 0.02)], 0.014, "g_steel", 8))
        for dz in (-0.05, 0.1):
            bolt(B, (sx - 0.03, 0.0, dz), (0, 1, 0), 0.012)
            bolt(B, (sx + 0.03, 0.0, dz), (0, 1, 0), 0.012)
    PLOW.skin(B)


SPIKE = Tiles(260, steel=((2.1, 0.6), metal((2.1, 0.6), 511, rust=0.6, scratch=0.4, streak=0.45)),
              dark=((2.1, 0.6), metal((2.1, 0.6), 512, paint=BLACK_PAINT, cover=0.7, rust=0.5)))


def m_spiked_bumper(B):
    """A welded box-section bumper 2 m across with angled end caps, nine ground spikes on square base plates along its
    face, a tube rail on short posts above it and two mounting brackets behind (art/references/spiked_bumper_views.png)."""
    W, y0, y1, z0, z1 = 0.98, -0.2, -0.02, -0.11, 0.11
    B.add(plate((-W + 0.06, y0, z0), (W - 0.06, y1, z1), "g_dark", 0.006))
    # the face plate, a little proud, and the angled end caps
    B.add(plate((-W + 0.07, y0 - 0.01, z0 + 0.012), (W - 0.07, y0 + 0.002, z1 - 0.012), "g_steel", 0.004))
    for sx in (-1, 1):
        cap = G.extrude_poly([(0.0, z0), (0.06, z0 + 0.02), (0.06, z1 - 0.02), (0.0, z1)], y1 - y0 + 0.004, "g_dark",
                             back=True)
        at(cap, G.T(sx * (W - 0.06), y1 + 0.002, 0) @ G.R(PI / 2, "X") @ G.S(sx, 1, 1))
        B.add(G.fix_normals(cap))
        weld(B, [(sx * (W - 0.06), y0, z0 + 0.01), (sx * (W - 0.06), y0, z1 - 0.01)], 0.005)
    # spikes on square plates, each plate with four bolts
    for k in range(9):
        x = -0.8 + k * 0.2
        B.add(plate((x - 0.045, y0 - 0.022, -0.045), (x + 0.045, y0 - 0.008, 0.045), "g_steel", 0.003))
        B.add(at(G.cap_lathe([(0.036, 0.0), (0.036, 0.024), (0.032, 0.03), (0.0, 0.03)], 12, "g_steel"),
                 G.frame((x, y0 - 0.022, 0), (0, -1, 0))))
        B.add(cone((x, y0 - 0.05, 0.0), (x, y0 - 0.2, 0.0), 0.031, "g_steel", 12))
        for dx in (-0.032, 0.032):
            for dz in (-0.032, 0.032):
                bolt(B, (x + dx, y0 - 0.022, dz), (0, -1, 0), 0.006, washer=False)
    # the tube rail on posts
    rz = z1 + 0.085
    B.add(rod([(-W + 0.09, -0.11, z1 - 0.01), (-W + 0.11, -0.11, rz), (W - 0.11, -0.11, rz), (W - 0.09, -0.11, z1 - 0.01)],
              0.022, "g_dark", 10))
    for x in (-0.5, 0.0, 0.5):
        B.add(rod([(x, -0.11, z1), (x, -0.11, rz)], 0.016, "g_dark", 8))
        weld(B, [(x - 0.02, -0.11, z1 + 0.004), (x + 0.02, -0.11, z1 + 0.004)], 0.005)
    # mounting brackets back to the car, with their pins
    for sx in (-0.55, 0.55):
        B.add(plate((sx - 0.05, y1, -0.06), (sx + 0.05, 0.04, 0.08), "g_dark", 0.004))
        for dx in (-0.045, 0.045):
            B.add(plate((sx + dx - 0.006, y1, z1 - 0.02), (sx + dx + 0.006, 0.06, z1 + 0.09), "g_steel", 0.002))
        B.add(rod([(sx - 0.06, 0.03, z1 + 0.05), (sx + 0.06, 0.03, z1 + 0.05)], 0.01, "g_steel", 8))
        bolt(B, (sx, 0.04, 0.0), (0, 1, 0), 0.012)
    SPIKE.skin(B)


GRILLE = Tiles(300, steel=((1.5, 0.6), metal((1.5, 0.6), 521, rust=0.45, scratch=0.4)),
               dark=((1.5, 0.6), metal((1.5, 0.6), 522, paint=BLACK_PAINT, cover=0.7, rust=0.35, gloss=0.5)))


def m_reinforced_grille(B):
    """A welded grille guard over the radiator: a frame of square tube, vertical flat bars welded between its rails,
    two round cross bars, gussets at the corners and bolted tabs to the car's grille."""
    W, H, y = 0.7, 0.25, -0.06
    t = 0.02
    for z in (-H, H):
        B.add(plate((-W, y - t, z - t), (W, y + t, z + t), "g_dark", 0.004))
    for x in (-W, W):
        B.add(plate((x - t, y - t, -H + t), (x + t, y + t, H - t), "g_dark", 0.004))
    for k in range(9):
        x = -0.56 + k * 0.14
        B.add(plate((x - 0.005, y - 0.03, -H + t), (x + 0.005, y + 0.01, H - t), "g_steel", 0.002))
        weld(B, [(x - 0.008, y - 0.025, H - t - 0.004), (x + 0.008, y - 0.025, H - t - 0.004)], 0.004)
        weld(B, [(x - 0.008, y - 0.025, -H + t + 0.004), (x + 0.008, y - 0.025, -H + t + 0.004)], 0.004)
    for z in (-0.08, 0.08):
        B.add(rod([(-W + t, y - 0.042, z), (W - t, y - 0.042, z)], 0.012, "g_steel", 8))
    for sx in (-1, 1):
        for sz in (-1, 1):
            g = G.extrude_poly([(0, 0), (0.07, 0), (0, 0.07)], 0.006, "g_dark", back=True)
            at(g, G.T(sx * (W - t), y - 0.003, sz * (H - t)) @ G.R(PI / 2, "X") @ G.S(-sx, -sz, 1))
            B.add(G.fix_normals(g))
    for x in (-0.45, 0.45):
        for z in (-H, H):
            B.add(plate((x - 0.03, y + t, z - 0.015), (x + 0.03, 0.0, z + 0.015), "g_steel", 0.003))
            bolt(B, (x, y - t, z), (0, -1, 0), 0.01)
    GRILLE.skin(B)


CAGE = Tiles(260, steel=((1.9, 1.9), metal((1.9, 1.9), 531, rust=0.35, scratch=0.3)),
             dark=((1.9, 1.9), metal((1.9, 1.9), 532, paint=BLACK_PAINT, cover=0.65, rust=0.4, gloss=0.55)))
CAGE_T = 0.017          # the frame's square tube, half its side


def _tube(B, path):
    B.add(G.sweep(path, (0, 0, 1), [(-CAGE_T, -CAGE_T), (CAGE_T, -CAGE_T), (CAGE_T, CAGE_T), (-CAGE_T, CAGE_T)], "g_dark"))


def m_cage_windows(B):
    """Bars over a side window: square tube along its sill and its head, a post at each end, round bar welded between
    them every 18 cm, tabs bolted down to the sill and in to the roof. Built for the left side, standing upright, 1.3 m
    long and 0.45 m from sill to head, its origin the sill's front end. VehicleView sets one on each side of the cabin
    (the right one mirrored), each leant in with the glass and scaled to it (kit_lib.upgrade_fit). One box over the
    whole cabin stood off the Stratos's narrow canopy like a fence (3 Dec 2026)."""
    L, top = 1.3, 0.45
    _tube(B, [(0.0, 0.0, 0.0), (0.0, L, 0.0)])
    _tube(B, [(0.0, 0.0, top), (0.0, L, top)])
    for y in (0.0, L):
        _tube(B, [(0.0, y, 0.0), (0.0, y, top)])
    n = int(L / 0.18)
    for k in range(1, n):
        y = k * L / n
        B.add(rod([(0.0, y, 0.0), (0.0, y, top)], 0.011, "g_steel", 6))
        weld(B, [(0.0, y - 0.012, CAGE_T), (0.0, y + 0.012, CAGE_T)], 0.006)
        weld(B, [(0.0, y - 0.012, top - CAGE_T), (0.0, y + 0.012, top - CAGE_T)], 0.006)
    for y in (0.15, L - 0.15):
        B.add(plate((-0.05, y - 0.04, -0.006), (-CAGE_T, y + 0.04, 0.006), "g_steel", 0.003))
        bolt(B, (-0.035, y, 0.006), (0, 0, 1), 0.009)
        B.add(plate((-0.05, y - 0.04, top - 0.006), (-CAGE_T, y + 0.04, top + 0.006), "g_steel", 0.003))
        bolt(B, (-0.035, y, top + 0.006), (0, 0, 1), 0.009)
    CAGE.skin(B)


def m_cage_windshield(B):
    """The windscreen's guard: square tube across its foot and its head and up each pillar, round bar welded between
    foot and head every 18 cm, tabs bolted to the scuttle and the roof. Its origin is the windscreen's foot on the
    centre line (Attach.Windshield); the head runs 0.5 m back and 0.4 m up, 1.3 m across the foot. Every bar is
    straight from foot to head, so scaled to any car's screen (kit_lib.upgrade_fit) it lies along the glass."""
    w, L, top = 0.65, 0.5, 0.4
    wt = 0.92 * w
    _tube(B, [(-w, 0.0, 0.0), (w, 0.0, 0.0)])
    _tube(B, [(-wt, L, top), (wt, L, top)])
    for s in (1, -1):
        _tube(B, [(s * w, 0.0, 0.0), (s * wt, L, top)])
    n = int(2 * w / 0.18)
    for k in range(1, n):
        f = -1 + 2 * k / n
        B.add(rod([(f * w, 0.0, 0.0), (f * wt, L, top)], 0.011, "g_steel", 6))
        weld(B, [(f * w - 0.012, 0.02, CAGE_T), (f * w + 0.012, 0.02, CAGE_T)], 0.006)
    for x in (-0.4, 0.4):
        B.add(plate((x - 0.03, -0.05, -0.012), (x + 0.03, 0.0, CAGE_T), "g_steel", 0.003))
        bolt(B, (x, -0.025, CAGE_T), (0, 0, 1), 0.009)
        B.add(plate((x * 0.92 - 0.03, L, top - 0.012), (x * 0.92 + 0.03, L + 0.05, top + CAGE_T), "g_steel", 0.003))
        bolt(B, (x * 0.92, L + 0.025, top + CAGE_T), (0, 0, 1), 0.009)
    CAGE.skin(B)


def _armor_tiles(seed):
    return Tiles(220, steel=((1.9, 0.6), metal((1.9, 0.6), seed, rust=0.4, scratch=0.5)),
                 paint=((1.9, 0.6), metal((1.9, 0.6), seed + 1, paint=(0.44, 0.44, 0.40), cover=0.72, rust=0.45,
                                         streak=0.5)))


ARMOR = {1: _armor_tiles(541), -1: _armor_tiles(543)}


def _armor(B, side):
    """A door's armour: a 10 mm plate 1.8 m long and 0.5 m tall with its corners cut, standing off the side on
    spacer blocks, each bolted through, and a lip turned in from its top edge to the body,
    grey primer worn to the steel and rusting. Its origin is on the body midway along it (Attach.ArmorL/R);
    VehicleView scales its length and height to each car's gap between the wheel arches, sill to shoulder
    (kit_lib.upgrade_fit). One 2.8 m pair of plates on every car ran from wheel to wheel on the Stratos, its top
    standing clear of the body with sky behind it (Unity check, 3 Dec 2026); the lip closes that gap."""
    t, off = 0.012, 0.045
    L, H, cut = 0.9, 0.25, 0.06
    pts = [(-L + cut, -H), (L - cut, -H), (L, -H + cut), (L, H - cut), (L - cut, H), (-L + cut, H), (-L, H - cut),
           (-L, -H + cut)]
    p = G.extrude_poly(pts, t, "g_paint", back=True)
    # local (x, y) is the car's (y, z); local z points out of the side
    at(p, G.T(side * off, 0, 0) @ G.basis((0, 0, 0), (0, 1, 0), (0, 0, 1), (side, 0, 0)))
    B.add(G.fix_normals(p))
    # the lip: turned in from the plate's top edge, down to the body
    lip = G.extrude_poly([(-L + cut, 0.0), (L - cut, 0.0), (L - cut - 0.06, 0.09), (-L + cut + 0.06, 0.09)], 0.008,
                         "g_paint", back=True)
    at(lip, G.T(side * off, 0, H - 0.004) @ G.basis((0, 0, 0), (0, 1, 0), (-side * 0.7071, 0, -0.7071),
                                                    (-0.7071, 0, side * 0.7071)))
    B.add(G.fix_normals(lip))
    # no angle along the face's top: its 3 cm lit top and the shadow under it, a pixel each at play distance, drew a
    # broken white line along every plate, first with its weld beads, then bare (Unity checks, 3 Dec 2026)
    o = side * (off + t)
    for y in (-0.65, -0.22, 0.22, 0.65):
        for z in (-0.12, 0.1):
            B.add(plate((min(0, side * off), y - 0.05, z - 0.05), (max(0, side * off), y + 0.05, z + 0.05), "g_steel",
                        0.003))
            bolt(B, (o, y, z), (side, 0, 0), 0.013)
    ARMOR[side].skin(B)


def m_armor_plate_l(B):
    _armor(B, 1)


def m_armor_plate_r(B):
    _armor(B, -1)


def _lens(U, V, w, h):
    """A sealed-beam spotlight's lens, lit: the prism grid over the reflector, the bulb's shield at the centre."""
    X, Y = U * 2 - 1, V * 2 - 1
    r = np.hypot(X, Y)
    col = np.ones(U.shape + (3,), np.float32) * np.array((1.0, 0.93, 0.78), np.float32)
    # a Fresnel lens: stepped rings, each brightest at its outer edge
    rings = (r * 14.0) % 1.0
    col *= (0.8 + 0.2 * C._ss(0.1, 0.95, rings) - 0.1 * C._ss(0.95, 1.0, rings))[..., None]
    gx = np.abs(((X + 1) * 9) % 1 - 0.5)
    gy = np.abs(((Y + 1) * 7) % 1 - 0.5)
    grid = C._ss(0.06, 0.0, np.minimum(gx, gy)) * C._ss(0.92, 0.7, r)
    col = C._mul(col, grid, (0.78, 0.72, 0.6), 0.6)
    shield = C._ss(0.2, 0.15, r)
    col = C._mul(col, shield, (0.85, 0.8, 0.72), 0.5)
    col = C._mul(col, C._ss(0.85, 1.0, r), (0.6, 0.55, 0.5), 0.8)
    return col, np.full(U.shape, 0.08, np.float32), np.zeros(U.shape, np.float32)


LAMP = Tiles(800, dark=((0.4, 0.4), metal((0.4, 0.4), 551, paint=BLACK_PAINT, cover=0.75, rust=0.6, gloss=0.45)),
             steel=((0.4, 0.4), metal((0.4, 0.4), 552, rust=0.55, scratch=0.3)),
             chrome=((0.4, 0.4), chrome((0.4, 0.4), 553)))


def m_roof_spotlight(B):
    """A roof spotlight: a deep round housing in black paint gone to rust, a chrome bezel with its three screws round a
    sealed-beam lens, hung in a yoke of bent bar on a swivel, on a foot plate bolted to the roof
    (art/references/roof_spotlight_views.png)."""
    zc, R = 0.25, 0.13
    lamp = G.frame((0, 0.0, zc), (0, -1, 0))           # the lamp's local Z looks forward
    # the housing: a deep bowl from the bezel back
    bowl = G.cap_lathe([(0.0, 0.17), (0.05, 0.165), (0.09, 0.145), (0.118, 0.11), (0.128, 0.07), (R, 0.03), (R, 0.0)],
                       20, "g_dark")
    B.add(at(G.fix_normals(bowl), lamp @ G.T(0, 0, -0.17) @ G.R(PI, "X") @ G.T(0, 0, -0.17)))
    # the bezel: a rolled chrome ring round the lens
    bez = G.cap_lathe([(R - 0.004, -0.004), (R + 0.008, 0.0), (R + 0.01, 0.012), (R + 0.004, 0.022), (R - 0.012, 0.024)],
                      24, "g_chrome")
    B.add(at(bez, lamp))
    lens, tags = G.lathe([(R - 0.012, 0.016), (0.08, 0.022), (0.0, 0.026)], 24, "g_lens")
    G.uv_fn(lens, list(lens.faces), "lens", lambda co: ((co.x / (R - 0.012) + 1) / 2, (co.y / (R - 0.012) + 1) / 2))
    B.add(at(lens, lamp))
    for k in range(3):
        a = PI / 2 + 2 * PI * k / 3
        bolt(B, lamp @ Vector(((R + 0.003) * math.cos(a), (R + 0.003) * math.sin(a), 0.02)), (0, -1, 0), 0.006, "g_chrome",
             washer=False)
    # the yoke: a bent bar from the pivots on either side down to the swivel
    for sx in (-1, 1):
        B.add(at(G.cap_lathe([(0.022, 0.0), (0.022, 0.018), (0.0, 0.018)], 10, "g_steel"), G.frame((sx * (R + 0.008), 0, zc), (sx, 0, 0))))
        bolt(B, (sx * (R + 0.026), 0, zc), (sx, 0, 0), 0.012)
    path = [(-R - 0.01, 0, zc), (-R - 0.02, 0, zc - 0.07), (-R + 0.01, 0, zc - 0.15), (-0.03, 0, 0.085),
            (0.03, 0, 0.085), (R - 0.01, 0, zc - 0.15), (R + 0.02, 0, zc - 0.07), (R + 0.01, 0, zc)]
    B.add(G.sweep(path, (0, 1, 0), [(-0.006, -0.016), (0.006, -0.016), (0.006, 0.016), (-0.006, 0.016)], "g_dark"))
    # the swivel and its nut, the foot plate and its bolts
    B.add(G.cap_lathe([(0.03, 0.012), (0.03, 0.05), (0.024, 0.056), (0.024, 0.085), (0.0, 0.085)], 12, "g_steel"))
    B.add(G.prism(hexagon(0.022), 0.05, 0.068, "g_steel", caps=(False, True)))
    B.add(plate((-0.13, -0.08, 0.0), (0.13, 0.08, 0.014), "g_dark", 0.004))
    for x in (-0.1, 0.1):
        for y in (-0.055, 0.055):
            bolt(B, (x, y, 0.014), (0, 0, 1), 0.009)
    LAMP.skin(B)


HARPOON = Tiles(420, steel=((1.45, 0.5), metal((1.45, 0.5), 561, bare=(0.50, 0.51, 0.52), rust=0.4, scratch=0.4,
                                                     bare_rough=0.38)),
                dark=((1.45, 0.5), metal((1.45, 0.5), 562, paint=(0.33, 0.34, 0.34), cover=0.6, rust=0.45)),
                cable=((1.45, 0.5), metal((1.45, 0.5), 563, bare=(0.24, 0.24, 0.25), rust=0.2, scratch=0.0, dirt=0.4)))


def m_harpoon_launcher(B):
    """A harpoon gun on a pedestal: a long steel barrel and the wider chamber behind it with its bands, the harpoon's
    shaft and barbed head out of the muzzle, a yoke on a swivel, a pedestal of gusset plates on a foot plate, and the
    cable drum at the back wound with steel cable (art/references/harpoon_launcher_views.png)."""
    zc = 0.24
    ax = lambda y: Vector((0, y, zc))  # noqa: E731
    fwd = G.frame(ax(0), (0, -1, 0))
    # the barrel, the chamber, their bands
    B.add(at(G.cap_lathe([(0.0, -0.18), (0.075, -0.18), (0.08, -0.17), (0.08, 0.13), (0.06, 0.135), (0.045, 0.14),
                          (0.045, 0.62), (0.05, 0.625), (0.05, 0.66), (0.03, 0.66), (0.0, 0.66)], 16, "g_steel"), fwd))
    for z in (-0.12, 0.08):
        B.add(at(G.cap_lathe([(0.084, z), (0.084, z + 0.025), (0.0, z + 0.025)], 16, "g_dark"), fwd))
    # the harpoon: a shaft out of the muzzle, a head of four barbs
    B.add(rod([ax(-0.6), ax(-0.82)], 0.011, "g_steel", 8))
    B.add(cone(ax(-0.8), ax(-0.94), 0.026, "g_steel", 8))
    for k in range(4):
        a = PI / 4 + k * PI / 2
        d = Vector((math.cos(a), 0, math.sin(a)))
        B.add(cone(ax(-0.86) + d * 0.01, ax(-0.8) + d * 0.05, 0.007, "g_steel", 4))
    # the yoke: two cheek plates on the pivot pin, a cross plate, on the swivel
    for sx in (-1, 1):
        B.add(plate((sx * 0.085 - 0.006, -0.05, 0.1), (sx * 0.085 + 0.006, 0.05, zc + 0.03), "g_dark", 0.003))
        bolt(B, (sx * 0.092, 0.0, zc - 0.01), (sx, 0, 0), 0.013)
    B.add(plate((-0.09, -0.05, 0.09), (0.09, 0.05, 0.105), "g_dark", 0.003))
    B.add(G.cap_lathe([(0.04, 0.06), (0.04, 0.09), (0.0, 0.09)], 14, "g_steel"))
    # the pedestal: a post and four gussets on the foot plate
    B.add(G.cap_lathe([(0.03, 0.014), (0.03, 0.06), (0.0, 0.06)], 12, "g_steel"))
    for a in (0.0, PI / 2):
        g = G.extrude_poly([(-0.1, 0.0), (0.1, 0.0), (0.03, 0.065), (-0.03, 0.065)], 0.01, "g_dark", back=True)
        at(g, G.T(0, 0, 0.014) @ G.R(a, "Z") @ G.R(PI / 2, "X") @ G.T(0, 0, -0.005))
        B.add(G.fix_normals(g))
    B.add(plate((-0.15, -0.11, 0.0), (0.15, 0.11, 0.014), "g_dark", 0.004))
    for x in (-0.12, 0.12):
        for y in (-0.08, 0.08):
            bolt(B, (x, y, 0.014), (0, 0, 1), 0.009)
    # the cable drum behind, on its own bracket: flanges, the wound cable, the crank
    dc = Vector((0, 0.32, zc))
    side = G.frame(dc, (1, 0, 0))
    for z in (-0.07, 0.06):
        B.add(at(G.cap_lathe([(0.0, z), (0.12, z), (0.12, z + 0.01), (0.0, z + 0.01)], 20, "g_dark"), side))
    B.add(at(G.cap_lathe([(0.0, -0.06), (0.08, -0.06), (0.084, -0.04), (0.08, -0.02), (0.084, 0.0), (0.08, 0.02),
                          (0.084, 0.04), (0.08, 0.06), (0.0, 0.06)], 20, "g_cable"), side))
    B.add(rod([(-0.09, dc.y, zc), (0.09, dc.y, zc)], 0.012, "g_steel", 8))
    B.add(rod([(0.09, dc.y, zc), (0.1, dc.y, zc - 0.07), (0.13, dc.y, zc - 0.07)], 0.007, "g_steel", 6))
    for sx in (-1, 1):
        B.add(plate((sx * 0.085 - 0.005, 0.12, zc - 0.02), (sx * 0.085 + 0.005, dc.y + 0.02, zc + 0.02), "g_dark", 0.002))
    # the cable's end, out of the drum to the harpoon along the barrel's underside
    B.add(rod([(0.0, dc.y - 0.06, zc - 0.075), (0.0, -0.1, zc - 0.085), (0.0, -0.58, zc - 0.05), (0.0, -0.62, zc - 0.012)],
              0.0045, "g_cable", 5, caps=False))
    HARPOON.skin(B)


OIL_DROP = Tiles(700, dark=((0.62, 0.42), metal((0.62, 0.42), 571, paint=(0.06, 0.06, 0.06), cover=0.75, rust=0.4,
                                                    streak=0.8, gloss=0.3)),
                 steel=((0.62, 0.42), metal((0.62, 0.42), 572, rust=0.5, scratch=0.3)),
                 rubber=((0.62, 0.42), rubber((0.62, 0.42), 573)))


def m_oil_dropper(B):
    """An oil dropper: a 20-litre drum on its side in a cradle of two strapped saddles, a bung on top, a ball valve on
    its drain and a spray bar pointing at the road behind, run with oil; on a plate bolted to the car's back."""
    B.add(plate((-0.26, 0.0, -0.1), (0.26, 0.012, 0.1), "g_steel", 0.003))
    for x in (-0.15, 0.15):
        for z in (-0.07, 0.07):
            bolt(B, (x, 0.012, z), (0, 1, 0), 0.01)
    yc, zc, r = 0.17, 0.02, 0.135
    drum = G.cap_lathe([(0.0, -0.25), (0.13, -0.25), (r, -0.24), (r, -0.17), (r + 0.005, -0.165), (r, -0.16), (r, 0.16),
                        (r + 0.005, 0.165), (r, 0.17), (r, 0.24), (0.13, 0.25), (0.0, 0.25)], 20, "g_dark")
    B.add(at(drum, G.T(0, yc, zc) @ G.R(PI / 2, "Y")))
    B.add(at(G.cap_lathe([(0.025, 0.0), (0.025, 0.022), (0.0, 0.022)], 10, "g_steel"), G.T(0.1, yc, zc + r - 0.004)))
    # the saddles and their straps
    for x in (-0.16, 0.16):
        B.add(plate((x - 0.025, 0.012, -0.11), (x + 0.025, yc + 0.07, -0.08), "g_steel", 0.004))
        strap = [(x, yc + r * math.cos(a), zc + r * math.sin(a)) for a in np.linspace(-PI * 0.95, PI * 0.15, 14)]
        strap = [(x, y + (y - yc) * 0.04, z + (z - zc) * 0.04) for x, y, z in strap]
        B.add(G.sweep(strap, (1, 0, 0), [(-0.018, -0.002), (0.018, -0.002), (0.018, 0.002), (-0.018, 0.002)], "g_steel"))
    # the drain: a pipe down from the drum's underside, a ball valve with its lever, the spray bar
    B.add(rod([(0.0, yc + 0.04, zc - r + 0.01), (0.0, yc + 0.06, -0.15), (0.0, yc + 0.12, -0.17)], 0.012, "g_steel", 8))
    B.add(at(G.cap_lathe([(0.0, -0.03), (0.022, -0.03), (0.025, 0.0), (0.022, 0.03), (0.0, 0.03)], 10, "g_steel"),
             G.T(0, yc + 0.055, -0.11)))
    B.add(plate((0.0, yc + 0.05, -0.085), (0.07, yc + 0.06, -0.078), "g_rubber", 0.002))
    B.add(rod([(-0.18, yc + 0.12, -0.17), (0.18, yc + 0.12, -0.17)], 0.011, "g_steel", 8))
    for x in (-0.15, -0.075, 0.0, 0.075, 0.15):
        B.add(rod([(x, yc + 0.12, -0.17), (x, yc + 0.15, -0.19)], 0.005, "g_steel", 6))
    OIL_DROP.skin(B)


CALT_DROP = Tiles(700, paint=((0.62, 0.36), metal((0.62, 0.36), 581, paint=OLIVE, cover=0.7, rust=0.45)),
                  steel=((0.62, 0.36), metal((0.62, 0.36), 582, rust=0.5, scratch=0.5)),
                  dark=((0.62, 0.36), metal((0.62, 0.36), 583, paint=BLACK_PAINT, cover=0.75, rust=0.35)))


def caltrop(B, M, L=0.07, r=0.0045, mat="g_steel", region=None, u0=0.0):
    """A caltrop: two bent bars welded where they cross, so one spike always stands up whichever way it lands; ground
    to points. Built resting on three spikes, its centre L/3 up. region: a tile laid along each spike (u across from
    u0, v from the weld out to the point) instead of the model's box projection."""
    th = math.asin(1.0 / 3.0)
    dirs = [Vector((0, 0, 1))] + [Vector((math.cos(th) * math.cos(a), math.cos(th) * math.sin(a), -math.sin(th)))
                                  for a in (0.0, 2 * PI / 3, 4 * PI / 3)]
    c = Vector((0, 0, L / 3))
    for k, d in enumerate(dirs):
        sp = cone(c - d * r, c + d * L, r, mat, 6)
        if region:
            G.uv_fn(sp, list(sp.faces), region,
                    lambda co, d=d, k=k: ((u0 + 0.06 * k + 0.05 * (co - c).cross(d).length / r) % 1.0,
                                          max(0.0, (co - c).dot(d)) / L))
        B.add(at(sp, M))
    blob = C.sphere(r * 1.7, 6, 4, mat)
    if region:
        G.uv_fn(blob, list(blob.faces), region, lambda co: ((u0 + 0.3) % 1.0, 0.02))
    B.add(at(blob, M @ G.T(c)))


def m_caltrop_dropper(B):
    """A caltrop dropper: a welded hopper of olive sheet steel, its rolled lip full of caltrops, a sloped floor down to
    a hinged trap door at the back held shut by a solenoid on its side; bracket plate bolted to the car."""
    B.add(plate((-0.26, 0.0, -0.1), (0.26, 0.012, 0.1), "g_dark", 0.003))
    for x in (-0.18, 0.18):
        for z in (-0.07, 0.07):
            bolt(B, (x, 0.012, z), (0, 1, 0), 0.01)
    # the hopper: walls of sheet, open at the top, a lip rolled round it
    x0, x1, y0, y1, z0, z1 = -0.25, 0.25, 0.03, 0.29, -0.1, 0.15
    th = 0.006
    for lo, hi in (((x0, y0, z0), (x0 + th, y1, z1)), ((x1 - th, y0, z0), (x1, y1, z1)), ((x0, y0, z0), (x1, y0 + th, z1)),
                   ((x0, y1 - th, z0 + 0.06), (x1, y1, z1))):
        B.add(plate(lo, hi, "g_paint", 0.002))
    # the sloped floor and the trap door at its foot
    floor = G.extrude_poly([(y0, z0 + 0.1), (y1 - 0.01, z0 + 0.02), (y1 - 0.01, z0 + 0.014), (y0, z0 + 0.094)],
                           x1 - x0 - 2 * th, "g_paint", back=True)
    at(floor, G.T(x0 + th, 0, 0) @ G.R(PI / 2, "Y") @ G.R(PI / 2, "Z"))
    B.add(G.fix_normals(floor))
    B.add(plate((x0 + 0.01, y1 - 0.004, z0), (x1 - 0.01, y1 + 0.006, z0 + 0.062), "g_dark", 0.002))
    B.add(rod([(x0 + 0.02, y1 + 0.006, z0 + 0.062), (x1 - 0.02, y1 + 0.006, z0 + 0.062)], 0.008, "g_steel", 8))
    B.add(rod([(x0 - 0.004, y0, z1), (x0 - 0.004, y1, z1), (x1 + 0.004, y1, z1), (x1 + 0.004, y0, z1), (x0 - 0.004, y0, z1)],
              0.008, "g_paint", 6))
    # the solenoid on the side, its plunger to the door's arm
    B.add(at(G.cap_lathe([(0.0, 0.0), (0.03, 0.0), (0.03, 0.09), (0.012, 0.09), (0.012, 0.13), (0.0, 0.13)], 12, "g_dark"),
             G.T(x1 + 0.035, y0 + 0.08, z0 + 0.02) @ G.R(-PI / 2, "X")))
    B.add(plate((x1 + 0.004, y0 + 0.05, z0 + 0.0), (x1 + 0.012, y0 + 0.18, z0 + 0.045), "g_steel", 0.002))
    # caltrops heaped in the top
    rng = np.random.default_rng(7)
    for k in range(9):
        p = Vector((rng.uniform(x0 + 0.06, x1 - 0.06), rng.uniform(y0 + 0.05, y1 - 0.05), z1 - 0.035 + rng.uniform(0, 0.02)))
        caltrop(B, G.T(p) @ G.R(rng.uniform(0, 2 * PI), "Z") @ G.R(rng.uniform(-0.5, 0.5), "X"), 0.04, 0.003)
    CALT_DROP.skin(B)


SMOKE = Tiles(700, paint=((0.62, 0.36), metal((0.62, 0.36), 591, paint=OLIVE, cover=0.85, rust=0.25, gloss=0.65)),
              steel=((0.62, 0.36), metal((0.62, 0.36), 592, rust=0.45, scratch=0.4)),
              rubber=((0.62, 0.36), rubber((0.62, 0.36), 593)),
              cable=((0.62, 0.36), metal((0.62, 0.36), 594, paint=(0.08, 0.08, 0.08), cover=0.95, rust=0.0, gloss=0.5)))


def m_smoke_canister(B):
    """A smoke discharger off an army truck: three launch tubes welded in a block, angled back and up, each stopped
    with a rubber cap, their firing leads in a conduit, on a bracket bolted to the car's back."""
    B.add(plate((-0.28, 0.0, -0.1), (0.28, 0.012, 0.1), "g_steel", 0.003))
    for x in (-0.2, 0.2):
        for z in (-0.07, 0.07):
            bolt(B, (x, 0.012, z), (0, 1, 0), 0.01)
    B.add(plate((-0.24, 0.012, -0.06), (0.24, 0.07, -0.045), "g_paint", 0.003))
    aim = Vector((0, 1, 0.35)).normalized()
    for k, x in enumerate((-0.17, 0.0, 0.17)):
        base = Vector((x, 0.03, -0.02))
        M = G.frame(base, aim)
        B.add(at(G.cap_lathe([(0.0, 0.0), (0.05, 0.0), (0.05, 0.012), (0.046, 0.016), (0.046, 0.22), (0.052, 0.225),
                              (0.052, 0.24), (0.0, 0.24)], 16, "g_paint"), M))
        B.add(at(G.cap_lathe([(0.0, 0.236), (0.055, 0.236), (0.057, 0.25), (0.05, 0.262), (0.0, 0.266)], 16, "g_rubber"), M))
        B.add(at(G.cap_lathe([(0.0, -0.03), (0.02, -0.03), (0.02, 0.0), (0.0, 0.0)], 8, "g_steel"), M))
        B.add(rod([base - aim * 0.03 + Vector((0, 0, -0.01)), Vector((x, 0.03, -0.065)), Vector((0.0, 0.03, -0.075))],
                  0.006, "g_cable", 5))
    weld(B, [(-0.12, 0.05, -0.045), (0.12, 0.05, -0.045)], 0.006)
    B.add(rod([(-0.26, 0.03, -0.075), (0.26, 0.03, -0.075)], 0.012, "g_cable", 8))
    SMOKE.skin(B)


def _bottle_tile(size, seed):
    return metal(size, seed, paint=(0.10, 0.22, 0.50), cover=0.93, rust=0.0, dirt=0.25, scratch=0.5, streak=0.0,
                 bare=(0.70, 0.71, 0.72), bare_rough=0.3, gloss=0.3)


NITRO = Tiles(450, blue=((1.0, 0.3), _bottle_tile((1.0, 0.3), 601)), chrome=((1.0, 0.3), chrome((1.0, 0.3), 602)),
              dark=((1.0, 0.3), metal((1.0, 0.3), 603, paint=BLACK_PAINT, cover=0.7, rust=0.3)),
              cable=((1.0, 0.3), metal((1.0, 0.3), 604, bare=(0.55, 0.55, 0.56), rust=0.05, scratch=0.0, dirt=0.4)))


def m_nitrous_tanks(B):
    """Two nitrous bottles lying across the back: blue-painted aluminium, scuffed, with polished valves and their hand
    wheels, braided lines out to a T, each held in two clamps on a black rail."""
    B.add(plate((-0.42, 0.0, -0.1), (0.42, 0.012, 0.05), "g_dark", 0.004))
    B.add(plate((-0.42, 0.012, -0.095), (0.42, 0.27, -0.074), "g_dark", 0.004))
    for x in (-0.38, 0.38):
        for y in (0.06, 0.22):
            bolt(B, (x, y, -0.074), (0, 0, 1), 0.009)
    yc, zc, r = 0.16, 0.03, 0.1
    tee = Vector((0, yc + 0.03, zc + 0.11))
    for s in (-1, 1):
        cx = s * 0.2
        M = G.T(cx, yc, zc) @ G.R(s * PI / 2, "Y")       # bottle's axis out from the middle
        B.add(at(G.cap_lathe([(0.0, -0.18), (0.06, -0.175), (0.09, -0.16), (r, -0.13), (r, 0.12), (0.09, 0.15),
                              (0.06, 0.17), (0.03, 0.18), (0.022, 0.19), (0.0, 0.19)], 20, "g_blue"), M))
        # the valve: body, outlet, hand wheel
        B.add(at(G.cap_lathe([(0.02, 0.19), (0.02, 0.24), (0.0, 0.24)], 10, "g_chrome"), M))
        B.add(at(G.cap_lathe([(0.032, 0.24), (0.032, 0.25), (0.0, 0.25)], 12, "g_chrome"), M))
        B.add(at(rod([(0, 0, 0.215), (0, 0.04, 0.215)], 0.008, "g_chrome", 8), M))
        # two clamps round it, bolted to the rail
        for z in (-0.08, 0.08):
            band = [(math.cos(a) * (r + 0.004), math.sin(a) * (r + 0.004), z) for a in np.linspace(0, 2 * PI, 22)]
            B.add(at(G.sweep(band, (0, 0, 1), [(-0.012, -0.003), (0.012, -0.003), (0.012, 0.003), (-0.012, 0.003)], "g_dark"), M))
        # the braided line from the valve to the T in the middle
        v = M @ Vector((0, 0.04, 0.215))
        B.add(rod([v, v + Vector((0, 0.03, 0.02)), tee + Vector((s * 0.03, 0, 0)), tee], 0.0065, "g_cable", 6))
    B.add(at(G.cap_lathe([(0.0, -0.02), (0.014, -0.02), (0.014, 0.02), (0.0, 0.02)], 8, "g_chrome"), G.T(tee) @ G.R(PI / 2, "Y")))
    B.add(rod([tee, Vector((0, 0.05, zc + 0.12)), Vector((0, 0.014, zc + 0.04))], 0.0065, "g_cable", 6))
    NITRO.skin(B)


SCOOP = Tiles(500, dark=((0.9, 0.6), metal((0.9, 0.6), 611, paint=(0.09, 0.09, 0.09), cover=0.88, rust=0.2,
                                                 scratch=0.45, gloss=0.7)),
              steel=((0.9, 0.6), metal((0.9, 0.6), 612, rust=0.3, scratch=0.3)),
              mesh=((0.9, 0.6), None))


def _mesh(U, V, w, h):
    """The scoop's mouth: woven wire mesh over the dark throat."""
    wm, hm = SCOOP.t["g_mesh"][0]
    X, Y = U * wm, V * hm
    p = 0.012
    gx = np.abs((X / p) % 1 - 0.5)
    gy = np.abs((Y / p) % 1 - 0.5)
    wire = np.maximum(C._ss(0.38, 0.5, gx), C._ss(0.38, 0.5, gy))
    col = np.ones(U.shape + (3,), np.float32) * 0.03
    col = col * (1 - wire[..., None]) + np.array((0.32, 0.31, 0.3), np.float32) * wire[..., None]
    return col, 0.5 + 0.3 * (1 - wire), 0.8 * wire


SCOOP.t["g_mesh"] = (SCOOP.t["g_mesh"][0], _mesh)


def m_turbo_scoop(B):
    """A ram-air scoop on the hood: a pressed shell in worn satin black, its mouth wide and low to the front and
    sweeping back into the hood, wire mesh across the throat, a flange round its foot riveted to the hood."""
    # the shell: sections (y, half width, height, corner radius) from the mouth back
    secs = [(-0.36, 0.25, 0.15), (-0.3, 0.25, 0.155), (-0.15, 0.245, 0.14), (0.0, 0.235, 0.11), (0.15, 0.22, 0.07),
            (0.3, 0.2, 0.03), (0.4, 0.18, 0.006)]
    n = 18

    def outline(hw, ht, inset=0.0):
        # a rounded arch: straight sides, a curved top, open at the bottom (x, z)
        pts = []
        for k in range(n + 1):
            a = PI * k / n
            x = (hw - inset) * math.cos(a) * (1 - 0.25 * math.sin(a) ** 6) / 0.999
            z = (ht - inset) * (math.sin(a) ** 0.55)
            pts.append((-x, z))
        return pts
    rings = [[(x, y, z + 0.012) for x, z in outline(hw, ht)] for y, hw, ht in secs]
    inner = [[(x, y, z + 0.012) for x, z in outline(hw, ht, 0.012)] for y, hw, ht in secs[:2]]
    V, F = [], []
    for ring in rings:
        V += ring
    m = n + 1
    for i in range(len(rings) - 1):
        for k in range(n):
            F.append((i * m + k, i * m + k + 1, (i + 1) * m + k + 1, (i + 1) * m + k))
    base = len(V)
    for ring in inner:
        V += ring
    for k in range(n):        # the mouth's lip: from the outer ring in to the inner one, and the inner wall back
        F.append((0 * m + k + 1, 0 * m + k, base + k, base + k + 1))
        F.append((base + k, base + m + k, base + m + k + 1, base + k + 1))
    bm, _ = G.bm_from(V, F, "g_dark")
    B.add(G.fix_normals(bm))
    # the mesh across the throat, set back from the lip
    y, hw, ht = secs[1]
    mesh = [(x, y + 0.005, z + 0.012) for x, z in outline(hw, ht, 0.012)]
    mb, _ = G.bm_from(mesh, [list(range(len(mesh)))], "g_mesh")
    B.add(G.fix_normals(mb))
    # the flange round its foot and its rivets
    fl = [(y, hw + 0.035) for y, hw, ht in secs]
    pts = [(-0.29, -0.4), (0.29, -0.4)] + [(w, y) for y, w in fl[1:]] + [(0.0, 0.46)] + [(-w, y) for y, w in reversed(fl[1:])]
    B.add(G.fix_normals(G.extrude_poly(pts, 0.012, "g_dark", back=True)))
    for y, w in fl[1:-1]:
        for s in (-1, 1):
            B.add(at(G.cap_lathe([(0.006, 0.0), (0.006, 0.003), (0.0, 0.005)], 8, "g_steel"), G.T(s * (w - 0.017), y, 0.012)))
    for x in (-0.2, 0.0, 0.2):
        B.add(at(G.cap_lathe([(0.006, 0.0), (0.006, 0.003), (0.0, 0.005)], 8, "g_steel"), G.T(x, -0.385, 0.012)))
    SCOOP.skin(B)


def _u(name, display, fn, tiles, attach, tree, atlas=1024, spans=None):
    """An upgrade. ``spans``: for one a car's fit scales, the lengths that fit gives, as built (Unity axes: across,
    up, along; 0 is not scaled): rail to rail, sill to roof rail, plate height and length."""
    extra = {"attach": attach, "tree": tree}
    if spans:
        extra["spans"] = list(spans)
    return Spec(name, display, "upgrade", fn, (1.0, 1.0, 1.0, 0.0), atlas=atlas, tiles=tiles.specs(), solid=False,
                extra=extra, kit="upgrades", keep_origin=True)


UPGRADES = {
    "plow_blade": _u("plow_blade", "Plow Blade", m_plow_blade, PLOW, "Attach.Ram", "Ram", 2048),
    "spiked_bumper": _u("spiked_bumper", "Spiked Bumper", m_spiked_bumper, SPIKE, "Attach.Ram", "Ram", 2048),
    "reinforced_grille": _u("reinforced_grille", "Reinforced Grille", m_reinforced_grille, GRILLE, "Attach.Grille", "Ram"),
    "cage_windows": _u("cage_windows", "Cage Windows", m_cage_windows, CAGE, "Attach.Cabin", "Armor",
                       spans=(0.0, 0.45, 1.3)),
    "cage_windshield": _u("cage_windshield", "Cage Windows (windscreen)", m_cage_windshield, CAGE, "Attach.Windshield",
                          "Armor", spans=(1.3, 0.4, 0.5)),
    "armor_plate_l": _u("armor_plate_l", "Armor Plate (left)", m_armor_plate_l, ARMOR[1], "Attach.ArmorL", "Armor",
                        spans=(0.0, 0.5, 1.8)),
    "armor_plate_r": _u("armor_plate_r", "Armor Plate (right)", m_armor_plate_r, ARMOR[-1], "Attach.ArmorR", "Armor",
                        spans=(0.0, 0.5, 1.8)),
    "roof_spotlight": _u("roof_spotlight", "Roof Spotlight", m_roof_spotlight, LAMP, "Attach.Roof", "Gear"),
    "harpoon_launcher": _u("harpoon_launcher", "Harpoon Launcher", m_harpoon_launcher, HARPOON, "Attach.Roof", "Gear"),
    "oil_dropper": _u("oil_dropper", "Oil Slick Dropper", m_oil_dropper, OIL_DROP, "Attach.Rear", "Gear"),
    "caltrop_dropper": _u("caltrop_dropper", "Caltrop Dropper", m_caltrop_dropper, CALT_DROP, "Attach.Rear", "Gear"),
    "smoke_canister": _u("smoke_canister", "Smoke Screen", m_smoke_canister, SMOKE, "Attach.Rear", "Gear"),
    "nitrous_tanks": _u("nitrous_tanks", "Nitrous Tanks", m_nitrous_tanks, NITRO, "Attach.Rear", "Engine"),
    "turbo_scoop": _u("turbo_scoop", "Turbo Scoop", m_turbo_scoop, SCOOP, "Attach.Hood", "Engine"),
}
# The lens is the spotlight's own tile, painted as lit glass.
UPGRADES["roof_spotlight"].tiles.append(("lens", 192, 192, _lens))


# ================================================================ on the road
def _calt(U, V, w, h):
    """The caltrops' bar, along a spike (v from the weld to the point): rusted, the rust giving way to steel ground
    bright toward the point."""
    col, rough, met = metal((0.4, 0.12), 621, bare=(0.34, 0.35, 0.37), rust=1.6, scratch=0.2, dirt=0.0, streak=0.0)(U, V, w, h)
    tip = C._ss(0.55, 0.92, V + 0.1 * (C.pnoise(U.shape[0], U.shape[1], 12, 4, 622) - 0.5))
    col = col * (1 - tip[..., None]) + np.array((0.58, 0.58, 0.59), np.float32) * tip[..., None]
    return col, rough * (1 - tip) + 0.28 * tip, met * (1 - tip) + 0.95 * tip


def m_caltrops(B):
    """A scatter of caltrops thrown on the road: two 8 mm bars bent and welded, ground to points, rusty with their tips
    worn bright, some on their own and some landed in twos and threes."""
    rng = np.random.default_rng(31)
    pts = []
    while len(pts) < 30:
        p = Vector((rng.uniform(-0.95, 0.95), rng.uniform(-0.9, 0.9), 0.0))
        if (p.x / 0.95) ** 2 + (p.y / 0.9) ** 2 > 1.0 or any((p - q).length < 0.14 for q in pts):
            continue
        pts.append(p)
    for p in pts:
        caltrop(B, G.T(p) @ G.R(rng.uniform(0, 2 * PI), "Z"), rng.uniform(0.06, 0.075), 0.0045, "g_rust", "calt",
                rng.random())


# The oil slick: one pool with a ragged edge, flecks thrown round it. Its outline is drawn the same way here and in its
# tile, so the tile knows where the pool thins out to its rim. Its whole spread is about 3 m, as the game scales it.
SLICK_R = 0.9
SLICK_DROPS = []


def _slick_r(a, seed=41):
    rng = np.random.default_rng(seed)
    r = np.ones_like(a)
    for k, amp in ((2, 0.16), (3, 0.12), (5, 0.07), (8, 0.04), (13, 0.025)):
        r = r + amp * np.cos(k * a + rng.uniform(0, 2 * PI))
    return SLICK_R * r


def _slick(U, V, w, h):
    """The oil: near black where it's deep, browner as it thins to the rim, a thin film's colours where it's thinnest,
    a darker soaked edge, wet gloss over the pool, duller where it has soaked into the road. Its fourth map is how much
    of the road it hides (the surface map's red; ComicOil lays the oil over the road by it): nearly all of it in the
    pool at the heart, three-fifths where it has spread thin, a darker tide line along the soaked edge. Drawn opaque, the
    whole spread printed as one solid black mound from the drone and the crane (diag/channel, 15 Dec 2026)."""
    X, Y = (U - 0.5) * 3.0, (V - 0.5) * 3.0
    a = np.arctan2(Y, X)
    rho = np.hypot(X, Y) / _slick_r(a)
    for cx, cy, rr in SLICK_DROPS:
        rho = np.minimum(rho, np.hypot(X - cx, Y - cy) / rr)
    H_, W_ = U.shape
    n = C.fbm(H_, W_, 12, 12, 43, 4)
    swirl = C.fbm(H_, W_, 5, 5, 44, 3)
    thin = C._ss(0.6, 1.0, rho + 0.2 * (n - 0.5))
    col = np.ones(U.shape + (3,), np.float32) * np.array((0.018, 0.016, 0.015), np.float32)
    col = C._blend(col, thin, (0.09, 0.062, 0.035), 0.9)
    # the film's colours: bands where it's thin, and faint swirls of it across the pool
    ph = rho * 9.0 + swirl * 6.0
    film = np.stack([0.5 + 0.5 * np.cos(ph), 0.5 + 0.5 * np.cos(ph + 2.1), 0.5 + 0.5 * np.cos(ph + 4.2)], -1)
    film = (film * 0.5 + 0.25) * np.array((0.45, 0.4, 0.5), np.float32)
    fm = C._ss(0.72, 0.95, rho) * (1 - C._ss(0.97, 1.0, rho)) * (0.4 + 0.6 * n)
    fm = np.maximum(fm, C._ss(0.64, 0.76, swirl) * (1 - C._ss(0.8, 0.95, rho)) * 0.35)
    col = col * (1 - fm[..., None] * 0.5) + film * (fm[..., None] * 0.5)
    col = C._mul(col, C._ss(0.94, 1.0, rho), (0.5, 0.46, 0.42), 0.8)
    rough = 0.07 + 0.05 * n + 0.25 * C._ss(0.85, 1.0, rho)
    hide = 0.93 - 0.33 * C._ss(0.3, 0.85, rho + 0.25 * (n - 0.5)) + 0.24 * C._ss(0.9, 1.0, rho)
    return col, rough, np.zeros(U.shape, np.float32), hide


def m_oil_slick_decal(B):
    """An oil slick on the road: a pool with a ragged edge, flecks thrown round it, lying just on the surface. The pool
    is an even mesh (its rim, a grid inside it) so no long thin triangles meet at one point: a fan of them shades in a
    star."""
    from mathutils.geometry import delaunay_2d_cdt
    SLICK_DROPS.clear()
    z, step = 0.012, 0.16
    na = 96
    a = np.linspace(0, 2 * PI, na, endpoint=False)
    rr = _slick_r(a)
    pts = [Vector((float(r * math.cos(t)), float(r * math.sin(t)))) for t, r in zip(a, rr)]
    for gx in np.arange(-1.6, 1.6 + 1e-6, step):
        for gy in np.arange(-1.6, 1.6 + 1e-6, step):
            d = math.hypot(gx, gy)
            if d < float(_slick_r(np.array([math.atan2(gy, gx)]))[0]) - 0.6 * step:
                pts.append(Vector((float(gx), float(gy))))
    out = delaunay_2d_cdt(pts, [(k, (k + 1) % na) for k in range(na)], [list(range(na))], 1, 1e-6)
    V2, F2 = out[0], out[2]
    F = []
    for f in F2:
        p0, p1, p2 = V2[f[0]], V2[f[1]], V2[f[2]]
        up = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y) > 0
        F.append(tuple(f) if up else tuple(reversed(f)))
    bm, _ = G.bm_from([(v.x, v.y, z) for v in V2], F, "g_oil")
    B.add(bm)
    rng = np.random.default_rng(45)
    for _ in range(16):
        t = rng.uniform(0, 2 * PI)
        d = float(_slick_r(np.array([t]))[0]) * rng.uniform(1.04, 1.2)
        r = rng.uniform(0.02, 0.06)
        cx, cy = d * math.cos(t), d * math.sin(t)
        SLICK_DROPS.append((cx, cy, r))
        # a fleck, drawn out along the way it was thrown (its points counter-clockwise, so it faces up)
        ring = [(r * (1 + 0.2 * math.sin(3 * u + t)) * math.cos(u), r * (1 + 0.2 * math.sin(3 * u + t)) * math.sin(u))
                for u in np.linspace(0, 2 * PI, 10, endpoint=False)]
        ring = [(cx + 1.3 * x * math.cos(t) - y * math.sin(t), cy + 1.3 * x * math.sin(t) + y * math.cos(t)) for x, y in ring]
        db, _ = G.bm_from([(x, y, z) for x, y in ring], [list(range(len(ring)))], "g_oil")
        B.add(db)
    for bm in B.pieces:
        G.uv_fn(bm, list(bm.faces), "oil", lambda co: (co.x / 3.0 + 0.5, co.y / 3.0 + 0.5))


# ---------------------------------------------------------------- the scrap heap: dropped into place
def _heights(pieces, x0, y0, nx, ny, step, top):
    """The highest (top) or lowest surface point of these pieces in each cell of a grid on the ground (nan where they
    don't reach): their triangles, and their edges so faces seen edge-on still count."""
    hf = np.full((ny, nx), -np.inf if top else np.inf)
    pick = np.maximum if top else np.minimum
    for bm in pieces:
        for f in bm.faces:
            P = np.array([tuple(v.co) for v in f.verts])
            for i in range(1, len(P) - 1):
                a, b, c = P[0], P[i], P[i + 1]
                det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
                if abs(det) < 1e-9:
                    continue
                lo, hi = np.minimum(np.minimum(a, b), c), np.maximum(np.maximum(a, b), c)
                i0, i1 = max(0, int((lo[0] - x0) / step)), min(nx, int((hi[0] - x0) / step) + 1)
                j0, j1 = max(0, int((lo[1] - y0) / step)), min(ny, int((hi[1] - y0) / step) + 1)
                if i1 <= i0 or j1 <= j0:
                    continue
                XX, YY = np.meshgrid(x0 + (np.arange(i0, i1) + 0.5) * step, y0 + (np.arange(j0, j1) + 0.5) * step)
                l1 = ((XX - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (YY - a[1])) / det
                l2 = ((b[0] - a[0]) * (YY - a[1]) - (XX - a[0]) * (b[1] - a[1])) / det
                ins = (l1 >= 0) & (l2 >= 0) & (l1 + l2 <= 1)
                Z = a[2] + l1 * (b[2] - a[2]) + l2 * (c[2] - a[2])
                sub = hf[j0:j1, i0:i1]
                hf[j0:j1, i0:i1] = np.where(ins, pick(sub, Z), sub)
            for p, q in zip(P, np.roll(P, -1, 0)):
                n = int(np.hypot(*(q - p)[:2]) / (step * 0.5)) + 2
                S = p[None] + (q - p)[None] * np.linspace(0, 1, n)[:, None]
                I = np.clip(((S[:, 0] - x0) / step).astype(int), 0, nx - 1)
                J = np.clip(((S[:, 1] - y0) / step).astype(int), 0, ny - 1)
                pick.at(hf, (J, I), S[:, 2])
    hf[np.isinf(hf)] = np.nan
    return hf


class Heap:
    """Scrap thrown on a heap a piece at a time. drop(): the piece falls straight down until it rests on the ground or
    on what is already there, settling up to `nestle` into the gaps (never into the ground). lean(): a flat piece stood
    on its edge at the heap's foot and tipped in until it rests on the heap (60 degrees at the most). So nothing hangs
    in the air."""

    def __init__(self, B, half=0.7, step=0.01, nestle=0.02):
        self.B, self.step, self.nestle = B, step, nestle
        self.o, self.n = -half, int(2 * half / step) + 1
        self.top = np.zeros((self.n, self.n))

    def _h(self, g, top):
        return _heights(g, self.o, self.o, self.n, self.n, self.step, top)

    def drop(self, fn, *a, **k):
        n0 = len(self.B.pieces)
        fn(*a, **k)
        g = self.B.pieces[n0:]
        bot = self._h(g, False)
        ok = ~np.isnan(bot)
        fall = min(float(np.min(bot[ok] - self.top[ok])) + self.nestle, float(np.min(bot[ok])))
        for bm in g:
            for v in bm.verts:
                v.co.z -= fall
        hi = self._h(g, True)
        self.top = np.where(np.isnan(hi), self.top, np.fmax(self.top, hi))

    def lean(self, phi, d, length, width, build, roll=0.0):
        """build(M) makes a flat piece `length` along its local X, `width` across, local Z its face's normal. It is
        stood with its foot on the ground `d` out from the heap's middle toward angle phi, leaning in as steeply as
        the heap under it needs (between about 15 and 60 degrees)."""
        out = Vector((math.cos(phi), math.sin(phi), 0.0))
        side = Vector((-out.y, out.x, 0.0))
        foot = out * d

        def top(u, w):
            q = foot - out * u + side * w
            i, j = int((q.x - self.o) / self.step), int((q.y - self.o) / self.step)
            return self.top[j, i] if 0 <= i < self.n and 0 <= j < self.n else 0.0
        ws = (-0.4 * width, 0.0, 0.4 * width)
        # its foot stands on whatever is there; it leans in as steeply as what's under it further in needs
        h0 = max(top(u, w) for u in (0.0, 0.015, 0.03) for w in ws)
        tilt = max([0.25] + [math.atan2(top(u, w) - h0 + 0.01, u) for u in np.linspace(0.06, length, 60) for w in ws])
        tilt = min(tilt, 1.05)
        up = Vector((-out.x * math.cos(tilt), -out.y * math.cos(tilt), math.sin(tilt)))
        M = G.T(foot + up * (length / 2) + Vector((0, 0, h0 + 0.03))) @ G.R(phi + PI, "Z") @ G.R(-tilt, "Y") @ \
            G.R(roll, "X")
        self.drop(build, M)


def tab_plate(B, M, w=0.11, length=0.2, hole=0.018, thick=0.007, mat="g_rust"):
    """A flat bar ending in a rounded tab with a bolt hole (a bracket torn off something), on its local XY: the hole at
    the origin, the bar running down -Y."""
    n = 24
    outer, inner = [], []
    for k in range(n):
        t = 2 * PI * k / n
        c, s_ = math.cos(t), math.sin(t)
        r = w / 2 if s_ >= 0 else min(w / 2 / max(abs(c), 1e-6), length / max(-s_, 1e-6))
        outer.append((r * c, r * s_))
        inner.append((hole * c, hole * s_))
    B.add(at(annulus(outer, inner, 0.0, thick, mat), M))


SCRAP = Tiles(500, rust=((1.0, 0.9), metal((1.0, 0.9), 631, rust=2.4, scratch=0.15, streak=0.4, dirt=0.2)),
              paint=((1.0, 0.9), metal((1.0, 0.9), 633, paint=(0.25, 0.34, 0.44), cover=0.55, rust=1.1, scratch=0.2,
                                        streak=0.3, dirt=0.2, gloss=0.75)),
              steel=((1.0, 0.9), metal((1.0, 0.9), 632, rust=1.8, scratch=0.3, dirt=0.2)))


def drum(B, M, r=0.13, length=0.3, mat="g_paint", seed=53):
    """A steel drum with its two rolling hoops, dented in on one side, on its local Z."""
    hoop = lambda z: [(r, z - 0.012), (r + 0.006, z), (r, z + 0.012)]  # noqa: E731
    prof = [(0.0, 0.0), (r - 0.006, 0.0), (r, 0.008)] + hoop(length / 3) + hoop(2 * length / 3) + \
        [(r, length - 0.008), (r - 0.006, length), (0.0, length)]
    bm = G.cap_lathe(prof, 18, mat)
    rng = np.random.default_rng(seed)
    a0 = rng.uniform(0, 2 * PI)
    for v in bm.verts:
        rr = math.hypot(v.co.x, v.co.y)
        if rr > 1e-4:
            da = (math.atan2(v.co.y, v.co.x) - a0 + PI) % (2 * PI) - PI
            k = 1 - 0.18 * math.exp(-(da / 0.6) ** 2) * math.sin(PI * min(1, max(0, v.co.z / length)))
            v.co.x, v.co.y = v.co.x * k, v.co.y * k
    B.add(at(bm, M))


def m_pickup_scrap(B):
    """A heap of scrap worth picking up: a dented drum on its side at its heart, torn and bent plates (some still with
    old blue paint) leaning in on it all round and thrown on top, brackets with their bolt holes sticking out, a spur
    gear stood on its edge against the front, a brake disc against the side, angle iron at the back, a coil spring and
    a length of pipe at the foot with nuts and bolts; all of it rusted (art/references/pickup_scrap_views.png). Each
    piece falls or leans into place in turn (Heap), so they rest on each other."""
    R = G.R
    H = Heap(B)
    plate = lambda L, W, bend=0.0, at_frac=0.6, mat="g_rust", t=0.007: (  # noqa: E731
        lambda M: bent_plate(B, M, L, W, t, bend, at_frac, mat))
    H.drop(drum, B, G.T(-0.15, 0.02, 0.4) @ R(PI / 2, "Y") @ R(0.4, "Z"))
    # plates leaning in on it all round, the longest at the back
    ell = lambda phi, k=1.0: k * 0.46 * 0.40 / math.hypot(0.40 * math.cos(phi), 0.46 * math.sin(phi))  # noqa: E731
    for phi, L, W, bend, mat, roll in ((1.6, 0.42, 0.3, -0.25, "g_rust", 0.1), (0.75, 0.38, 0.28, 0.2, "g_paint", -0.2),
                                       (2.4, 0.38, 0.26, 0.3, "g_rust", 0.15), (3.2, 0.36, 0.26, 0.0, "g_paint", 0.0),
                                       (0.0, 0.36, 0.24, -0.3, "g_rust", -0.1), (-0.8, 0.34, 0.24, 0.35, "g_paint", 0.2),
                                       (-2.3, 0.34, 0.22, -0.2, "g_rust", -0.15), (-1.45, 0.32, 0.22, 0.45, "g_rust", 0.1),
                                       (4.0, 0.32, 0.22, 0.25, "g_rust", 0.0)):
        H.lean(phi, ell(phi, 1.05), L, W, plate(L, W, bend, 0.55, mat), roll)
    # a second ring, shorter, in the first one's gaps
    for phi, L, W, bend, mat, roll in ((1.15, 0.3, 0.22, 0.3, "g_rust", 0.0), (2.0, 0.28, 0.2, -0.2, "g_paint", 0.2),
                                       (2.8, 0.28, 0.2, 0.4, "g_rust", -0.1), (-0.4, 0.28, 0.2, -0.3, "g_rust", 0.15),
                                       (-1.1, 0.26, 0.2, 0.2, "g_paint", -0.2), (0.4, 0.26, 0.18, 0.0, "g_rust", 0.1),
                                       (3.7, 0.26, 0.18, -0.4, "g_rust", 0.0)):
        H.lean(phi, ell(phi, 1.22), L, W, plate(L, W, bend, 0.5, mat, 0.006), roll)
    # smaller plates thrown on top, and the brackets with their holes sticking out
    H.drop(plate(0.3, 0.2, 0.4, 0.5, "g_paint"), G.T(0.02, 0.02, 0.7) @ R(0.9, "Z") @ R(-0.3, "X"))
    H.drop(plate(0.26, 0.18, -0.5, 0.5), G.T(-0.1, 0.08, 0.7) @ R(2.2, "Z") @ R(0.35, "X"))
    H.drop(tab_plate, B, G.T(0.06, 0.08, 0.8) @ R(0.4, "Z") @ R(1.1, "X"), 0.11, 0.22)
    H.lean(2.0, ell(2.0, 0.85), 0.2, 0.1, lambda M: tab_plate(B, M @ R(-PI / 2, "Z") @ G.T(0, 0.09, 0), 0.09, 0.16))
    H.lean(-0.4, ell(-0.4, 0.85), 0.18, 0.08,
           lambda M: tab_plate(B, M @ R(-PI / 2, "Z") @ G.T(0, 0.08, 0), 0.08, 0.15, 0.015, 0.006, "g_paint"))
    # angle iron across the back of the foot, the brake disc against the right side, the gear on its edge against the
    # front
    ang = G.sweep([(-0.23, 0.0, 0.0), (0.23, 0.0, 0.0)], (0, 0, 1),
                  [(0.0, 0.0), (0.0, 0.04), (0.005, 0.04), (0.005, 0.005), (0.04, 0.005), (0.04, 0.0)], "g_steel")
    H.drop(B.add, at(ang, G.T(0.0, 0.52, 0.6) @ R(0.2, "Z") @ R(0.15, "Y") @ R(0.5, "X")))

    def disc(M):
        B.add(at(annulus(ring_pts(0.13, 24), ring_pts(0.075, 24), 0.0, 0.02, "g_steel"), M))
        B.add(at(G.cap_lathe([(0.08, 0.02), (0.08, 0.06), (0.03, 0.06), (0.03, 0.02)], 16, "g_rust"), M))
    H.lean(0.25, ell(0.25, 1.15), 0.26, 0.26, disc)
    H.lean(-1.95, ell(-1.95, 1.12), 0.3, 0.3, lambda M: gear(B, M, mat="g_steel"))
    # at the foot: the spring and the pipe on the ground, nuts and bolts
    H.drop(helix, B, G.T(0.16, -0.5, 0.5) @ R(PI / 2, "Y") @ R(0.3, "X"), 0.05, 0.008, 5.5, 0.2, "g_rust")
    pipe = G.cap_lathe([(0.04, 0.0), (0.048, 0.0), (0.048, 0.24), (0.04, 0.24), (0.04, 0.0)], 14, "g_rust")
    H.drop(B.add, at(pipe, G.T(-0.52, -0.22, 0.5) @ R(1.3, "Z") @ R(PI / 2, "Y")))
    rng = np.random.default_rng(51)
    for k in range(12):
        t = rng.uniform(0, 2 * PI)
        p = Vector((0.56 * math.cos(t) * rng.uniform(0.95, 1.08), 0.5 * math.sin(t) * rng.uniform(0.95, 1.08), 0.5))
        M = G.T(p) @ R(rng.uniform(0, 2 * PI), "Z")
        if k % 2:
            H.drop(B.add, at(annulus(hexagon(0.022), ring_pts(0.011, 6, PI / 6), 0.0, 0.016, "g_steel"), M))
        else:
            # a bolt lying on its side: the head's axis along local Y, the shank on from it
            def bolt_lying(M):
                B.add(at(G.prism(hexagon(0.016), 0.0, 0.012, "g_steel", caps=(True, True)), M @ R(PI / 2, "X") @ G.T(0, 0.016, 0)))
                B.add(at(rod([(0, 0.0, 0.016), (0, 0.08, 0.016)], 0.009, "g_steel", 6), M))
            H.drop(bolt_lying, M)
    SCRAP.skin(B)


SPECS = {
    "caltrops": Spec("caltrops", "Caltrops", "hazard", m_caltrops, (2.0, 2.0, 0.1, 0.0), atlas=1024,
                     tiles=[("calt", 256, 128, _calt)],
                     solid=False, footprint=(2.0, 2.0)),
    "oil_slick_decal": Spec("oil_slick_decal", "Oil Slick", "hazard", m_oil_slick_decal, (3.0, 3.0, 0.02, 0.0), atlas=1024,
                            tiles=[("oil", 640, 640, _slick)], solid=False, footprint=(3.0, 3.0), centre=(0.0, 0.0)),
    "pickup_scrap": Spec("pickup_scrap", "Scrap", "pickup", m_pickup_scrap, (1.0, 0.9, 0.45, 0.0), atlas=1024,
                         tiles=SCRAP.specs(), solid=False, extra={"pickup": "scrap"}),
}
