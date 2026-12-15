"""Shared pieces of the route66 structures (route66_structures.py): the kit's colours and materials, its weathered
paint and timber tiles, the extra weathering painted into each building's wall maps, and the build driver that turns
one model into ``Models/route66/<name>.fbx`` + ``<name>.json`` + ``<name>_color.jpg``.

The method is the kick-off repository's buildings kit (bk_*.py, ported): every model is built from real parts (walls
with their openings cut, recessed windows and doors, trims, rails, posts, pipes), each face carries a material whose
base colour goes into the vertex colours, and one atlas per model multiplies them: weathering maps projected onto the
walls, wear normalised to each small part, and absolute-colour tiles (glass, painted metal skins, timber, signs).
"""

from __future__ import annotations

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402

import bk_atlas as ATL  # noqa: E402
import derived_normal  # noqa: E402
import bk_geo as G  # noqa: E402
import kit_lib as K  # noqa: E402
from bk_bits import *  # noqa: E402,F401,F403
from bk_geo import *  # noqa: E402,F401,F403
from bk_parts import *  # noqa: E402,F401,F403

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
REFS = os.path.join(ROOT, "art", "references")

# ---------------------------------------------------------------- colours (sRGB) and materials
PAL = {
    "wall": (0.90, 0.85, 0.74), "accent": (0.66, 0.17, 0.14), "roof": (0.50, 0.48, 0.46), "trim": (0.88, 0.84, 0.75),
    "stone": (0.70, 0.68, 0.64), "conc": (0.72, 0.70, 0.66), "frame": (0.86, 0.84, 0.78), "soffit": (0.84, 0.80, 0.72),
    "pipe": (0.62, 0.60, 0.57), "tile": (0.80, 0.80, 0.78),
}

# name: (part, colour, uv mode, gradient), as bk_geo.MAT ('grime': the building's wall maps, 'piece': wear
# normalised to the piece, 'keep': the part sets its own UVs, 'white': plain)
R66_MAT = {
    "red": (0, (0.66, 0.17, 0.14), "grime", 0.0), "redp": (0, (0.66, 0.17, 0.14), "piece", 0.0),
    "cream": (0, (0.90, 0.85, 0.74), "grime", 0.0), "creamp2": (0, (0.90, 0.85, 0.74), "piece", 0.0),
    "rust": (0, (0.48, 0.28, 0.16), "piece", 0.1), "rustd": (0, (0.32, 0.20, 0.13), "piece", 0.1),
    "steel": (0, (0.58, 0.58, 0.57), "piece", 0.0), "steeld": (0, (0.30, 0.30, 0.31), "piece", 0.0),
    "chromer": (0, (0.80, 0.81, 0.82), "piece", 0.0), "chromeg": (0, (0.80, 0.81, 0.82), "grime", 0.0),
    "teal": (0, (0.34, 0.52, 0.50), "piece", 0.0), "tealg": (0, (0.34, 0.52, 0.50), "grime", 0.0),
    "slate": (0, (0.36, 0.46, 0.52), "piece", 0.0), "blueg": (0, (0.42, 0.52, 0.60), "piece", 0.0),
    "coral": (0, (0.84, 0.48, 0.38), "grime", 0.0), "sand": (0, (0.92, 0.84, 0.68), "grime", 0.0),
    "brickw": (0, (0.62, 0.30, 0.20), "grime", 0.0), "barnred": (0, (0.58, 0.16, 0.13), "grime", 0.0),
    "clap": (0, (0.88, 0.87, 0.83), "grime", 0.0), "shingle": (0, (0.36, 0.34, 0.32), "roof", 0.0),
    "corr": (0, (0.62, 0.58, 0.54), "roof", 0.0), "concg": (0, (0.74, 0.72, 0.68), "grime", 0.0),
    "timber": (0, (0.55, 0.45, 0.35), "piece", 0.15), "timberd": (0, (0.38, 0.30, 0.23), "piece", 0.15),
    "greyw": (0, (0.70, 0.68, 0.64), "piece", 0.0), "black2": (0, (0.12, 0.12, 0.12), "piece", 0.0),
    "rubber2": (0, (0.16, 0.16, 0.16), "white", 0.0), "bulb": (0, (1.0, 0.86, 0.55), "white", 0.0),
    "lampw": (0, (1.0, 0.95, 0.80), "white", 0.0), "darkin": (0, (0.16, 0.14, 0.13), "white", 0.0),
    "grass": (0, (0.46, 0.50, 0.30), "white", 0.4), "soilg": (0, (0.42, 0.36, 0.28), "white", 0.0),
    "olive": (0, (0.40, 0.42, 0.30), "piece", 0.0), "yellowp": (0, (0.84, 0.66, 0.24), "piece", 0.0),
}
for _k, _v in R66_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1
G.PART.update({"bulb": 2, "lampw": 2})


# ---------------------------------------------------------------- noise and tile painters
_ss = ATL._ss


def _blend(img, mask, col, alpha=1.0):
    """Blend toward col (a colour, or an image of colours) where mask is set."""
    m = (np.clip(mask, 0, 1) * alpha)[..., None]
    c = np.asarray(col, np.float32)
    return img * (1 - m) + (c if c.ndim == 3 else c[None, None, :]) * m


def _mul(img, mask, col, alpha=1.0):
    """Multiply toward col where mask is set."""
    m = (np.clip(mask, 0, 1) * alpha)[..., None]
    c = np.asarray(col, np.float32)
    return img * (1 - m + m * (c if c.ndim == 3 else c[None, None, :]))


def pnoise(h, w, cu, cv, seed, periodic=False):
    """Smooth value noise over an h x w grid with about cu x cv cells; periodic across u when asked."""
    r = np.random.default_rng(seed)
    cu, cv = max(2, int(round(cu))), max(2, int(round(cv)))
    g = (r.random((cv, cu)) * 255).astype(np.uint8)
    if periodic:
        g3 = np.concatenate([g, g, g], 1)
        im = Image.fromarray(g3, "L").resize((w * 3, h), Image.BICUBIC)
        return np.asarray(im, np.float32)[:, w:2 * w] / 255.0
    return np.asarray(Image.fromarray(g, "L").resize((w, h), Image.BICUBIC), np.float32) / 255.0


def fbm(h, w, cu, cv, seed, octaves=4, periodic=False):
    tot, amp, s = 0.0, 1.0, 0.0
    for o in range(octaves):
        s = s + amp * pnoise(h, w, cu * 2 ** o, cv * 2 ** o, seed + 17 * o, periodic)
        tot += amp
        amp *= 0.5
    return s / tot


RUST = np.array((0.50, 0.28, 0.14), np.float32)
RUST_D = np.array((0.30, 0.17, 0.10), np.float32)
PRIMER = np.array((0.60, 0.57, 0.52), np.float32)


def weather(sub, U, V, size, seed, rust=0.3, chip=0.2, dirt=0.35, scratch=0.2, streak=0.3, periodic=False,
            under=None, edge=0.0):
    """Painted metal or plaster after decades of sun: rust blooms (rougher and darker at their cores, more of them
    low down), paint chipped to primer or rust, fine scratches, rust and dirt run down in streaks, road dust
    settled up from the bottom. size: the tile's (width, height) in metres, so every feature has its real scale."""
    H_, W_ = U.shape
    wm, hm = size
    n_big = fbm(H_, W_, wm / 0.6, hm / 0.6, seed, 4, periodic)
    n_mid = fbm(H_, W_, wm / 0.15, hm / 0.15, seed + 1, 3, periodic)
    n_fine = pnoise(H_, W_, wm / 0.025, hm / 0.025, seed + 2, periodic)
    low = np.clip(1 - V, 0, 1)
    if rust > 0:
        r = n_big * 0.7 + n_mid * 0.3 + 0.18 * low ** 2 + edge * _ss(0.12, 0.0, np.minimum(V, 1 - V))
        t = 1.0 - 0.42 * rust
        m = _ss(t - 0.05, t + 0.04, r)
        core = _ss(t + 0.03, t + 0.14, r)
        rc = RUST[None, None] * (0.85 + 0.3 * n_fine[..., None])
        sub = _blend(sub, m, rc if under is None else np.array(under, np.float32), 0.92)
        sub = _blend(sub, core * (n_fine > 0.45), RUST_D, 0.7)
        halo = _ss(t - 0.12, t - 0.04, r) * (1 - m)
        sub = _mul(sub, halo, (0.86, 0.76, 0.66), 0.5)
    if chip > 0:
        c = n_mid * 0.6 + n_fine * 0.4
        t = 1.0 - 0.3 * chip
        m = _ss(t, t + 0.02, c)
        sub = _blend(sub, m, PRIMER if rust < 0.2 else RUST * 1.1, 0.85)
    if streak > 0:
        cols = pnoise(H_, W_, wm / 0.05, 2, seed + 5, periodic)
        run = pnoise(H_, W_, wm / 0.08, hm / 1.2, seed + 6, periodic)
        m = _ss(0.62, 0.8, cols * 0.6 + run * 0.4) * (0.4 + 0.6 * low)
        sub = _mul(sub, m * streak, (0.66, 0.50, 0.38), 0.8)
    if scratch > 0:
        rng = np.random.default_rng(seed + 9)
        for _ in range(min(80, int(40 * scratch * max(1.0, wm * hm)))):
            # a short bright scratch, drawn only in its own little window of the tile
            x0, y0 = rng.random(), rng.random()
            ang = rng.uniform(-0.6, 0.6) + (math.pi / 2 if rng.random() < 0.3 else 0)
            ln = rng.uniform(0.02, 0.12)
            px0, py0 = x0 * W_, (1 - y0) * H_
            pdx, pdy = math.cos(ang) * ln / wm * W_, -math.sin(ang) * ln / hm * H_
            c0, c1 = int(max(0, min(px0, px0 + pdx) - 3)), int(min(W_, max(px0, px0 + pdx) + 4))
            r0, r1 = int(max(0, min(py0, py0 + pdy) - 3)), int(min(H_, max(py0, py0 + pdy) + 4))
            if c1 <= c0 or r1 <= r0:
                continue
            yy, xx = np.mgrid[r0:r1, c0:c1].astype(np.float32)
            t = np.clip(((xx - px0) * pdx + (yy - py0) * pdy) / (pdx * pdx + pdy * pdy + 1e-9), 0, 1)
            d = np.hypot(xx - px0 - t * pdx, yy - py0 - t * pdy)
            sub[r0:r1, c0:c1] = _blend(sub[r0:r1, c0:c1], _ss(1.2, 0.2, d), (0.92, 0.9, 0.86), 0.35)
    if dirt > 0:
        g = _ss(0.45, 0.0, V) * (0.55 + 0.45 * n_mid)
        sub = _mul(sub, g * dirt, (0.62, 0.55, 0.46), 0.9)
    sub *= (0.94 + 0.08 * n_big + 0.03 * (n_fine - 0.5))[..., None]
    return sub


def skin(base, size, seed=1, bands=(), periodic=False, **kw):
    """An absolute-colour tile of painted metal: base colour, horizontal bands (v0, v1, colour) of another paint,
    weathered (see weather())."""
    def f(U, V, w, h):
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        for v0, v1, c in bands:
            m = ((V >= v0) & (V < v1))[..., None]
            sub = np.where(m, np.array(c, np.float32), sub)
        return weather(sub, U, V, size, seed, periodic=periodic, **kw)
    return f


def planks(base, size, seed=1, board=0.2, vertical=True, grey=0.3, gaps=0.5, nails=True, paint_loss=0.0,
           under=(0.55, 0.50, 0.44)):
    """Weathered timber boards (absolute colour): each board its own tone and grain, dark joints, sun-greyed,
    paint (if base is a paint) worn back to bare grey wood in patches."""
    def f(U, V, w, h):
        H_, W_ = U.shape
        wm, hm = size
        A = U * wm if vertical else V * hm          # across the boards
        Lg = V * hm if vertical else U * wm         # along them
        k = np.floor(A / board)
        fa = A / board - k
        r = np.random.default_rng(seed)
        tones = r.random(4096)
        tone = tones[(k.astype(int) % 4096)]
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        sub *= (0.86 + 0.24 * tone)[..., None]
        grain = pnoise(H_, W_, (wm / 0.012) if vertical else (wm / 0.5), (hm / 0.5) if vertical else (hm / 0.012), seed + 3)
        sub *= (0.92 + 0.12 * grain)[..., None]
        if paint_loss > 0:
            n = fbm(H_, W_, wm / 0.4, hm / 0.4, seed + 4, 4) * 0.7 + grain * 0.3
            m = _ss(1 - 0.45 * paint_loss, 1 - 0.45 * paint_loss + 0.05, n)
            sub = _blend(sub, m, np.array(under, np.float32) * (0.9 + 0.2 * grain[..., None]), 0.9)
        if grey > 0:
            gm = fbm(H_, W_, wm / 1.0, hm / 1.0, seed + 5, 3)
            lum = sub.mean(axis=2, keepdims=True)
            sub = sub * (1 - grey * gm[..., None] * 0.6) + lum * np.array((1.0, 0.98, 0.95)) * grey * gm[..., None] * 0.6
        joint = np.minimum(fa, 1 - fa) * board
        px = board / max(1.0, (w / wm if vertical else h / hm) * board)
        sub = _mul(sub, _ss(px * 2.2, px * 0.4, joint), (0.30, 0.26, 0.22), 0.9 * gaps + 0.1)
        if nails:
            for along in np.arange(0.4, (hm if vertical else wm), 1.2):
                d = np.hypot((fa - 0.5) * board, Lg - along)
                sub = _mul(sub, _ss(0.012, 0.004, d), (0.35, 0.25, 0.2), 0.9)
        return weather(sub, U, V, size, seed + 7, rust=0.0, chip=0.0, dirt=0.4, scratch=0.0, streak=0.25)
    return f


def route66_wear(U, V, w, h):
    """The kit's wear tile (bk_atlas 'wear', used by every small painted part normalised to its bounds): rust at the
    edges and the bottom, chips and streaks."""
    sub = np.ones(U.shape + (3,), np.float32)
    return weather(sub, U, V, (1.0, 1.0), 77, rust=0.28, chip=0.25, dirt=0.4, scratch=0.15, streak=0.35, edge=0.6)


def wall_fn(B, mp):
    """The building's wall map (bk_atlas.wall_map) with the route's weathering over it: plaster or paint flaking in
    patches, rust bleeding from fixings and from the edges of metal bands, dust thick at the base."""
    base = ATL.wall_map(B, mp)
    a0, a1, b0, b1 = B.maps[mp]
    age = B.style.get("age", 0.6)
    seed = (sum(map(ord, B.name)) * 13 + sum(map(ord, mp))) % 9973

    def f(U, V, w, h):
        sub = base(U, V, w, h)
        H_, W_ = U.shape
        A = a0 + U * (a1 - a0)
        Z = b0 + V * (b1 - b0)
        wm, hm = a1 - a0, b1 - b0
        n1 = fbm(H_, W_, wm / 1.2, hm / 1.2, seed, 4)
        n2 = fbm(H_, W_, wm / 0.2, hm / 0.2, seed + 1, 3)
        # flaking: patches where the top coat is gone, a dark lip round each
        p = n1 * 0.65 + n2 * 0.35 + 0.12 * _ss(1.2, 0.0, Z)
        t = 1 - 0.32 * age
        m = _ss(t, t + 0.025, p)
        sub = _mul(sub, m, B.style.get("under", (0.80, 0.72, 0.62)), 0.85)
        rim = _ss(t - 0.03, t, p) * (1 - m)
        sub = _mul(sub, rim, (0.72, 0.66, 0.6), 0.6)
        # rust and dirt runs from the top and from the features
        cols = pnoise(H_, W_, wm / 0.06, 2, seed + 3)
        run = pnoise(H_, W_, wm / 0.1, hm / 1.5, seed + 4)
        st = _ss(0.66, 0.82, cols * 0.55 + run * 0.45) * (B.style.get("wall") != "adobe")   # (mud plaster: no runs)
        sub = _mul(sub, st * age * 0.7, (0.70, 0.56, 0.44), 0.8)
        for kind, kw in B.feats.get(mp, []):
            if kind == "rustline":      # a metal band or fixings bleeding rust downwards
                zb, L = kw["b"], kw.get("length", 0.8)
                m2 = _ss(zb - L, zb, Z) * (Z <= zb) * (A >= kw["a0"]) * (A <= kw["a1"])
                m2 = m2 * _ss(0.55, 0.75, cols * 0.7 + n2 * 0.3)
                sub = _mul(sub, m2, (0.62, 0.40, 0.26), 0.85 * kw.get("k", 1.0))
        sub *= (0.95 + 0.06 * n1)[..., None]
        return sub
    return f


def roof_fn(B, mp="roof"):
    base = ATL.roof_map(B, mp)
    a0, a1, b0, b1 = B.maps[mp]
    seed = sum(map(ord, B.name)) * 5 % 9973

    def f(U, V, w, h):
        sub = base(U, V, w, h)
        H_, W_ = U.shape
        n = fbm(H_, W_, (a1 - a0) / 1.5, (b1 - b0) / 1.5, seed, 4)
        sub *= (0.9 + 0.14 * n)[..., None]
        if B.style.get("roof_rust"):
            sub = weather(sub, U, V, (a1 - a0, b1 - b0), seed + 3, rust=B.style["roof_rust"], chip=0.0, dirt=0.0,
                          scratch=0.0, streak=0.5)
        return sub
    return f


# ---------------------------------------------------------------- swatches cut from the Meshy models
SW_DIR = os.path.join(ROOT, "art", "meshy", "swatches")
SW_PPM = 200          # meshy_swatches.SW_PPM: swatch pixels per metre
_SW = {}


def swatch(name):
    """A material swatch photographed off a Meshy model (meshy_swatches.py), as floats; its pixels are 1/SW_PPM m."""
    if name not in _SW:
        _SW[name] = np.asarray(Image.open(os.path.join(SW_DIR, name + ".jpg")).convert("RGB"), np.float32) / 255.0
    return _SW[name]


def swatch_fill(name, size, tint=None):
    """A painter: the swatch repeated at its real scale over a tile size = (width, height) metres. tint: an sRGB
    colour the swatch's mean is moved to (its texture kept), for a part painted another colour than its source."""
    def f(U, V, w, h):
        a = swatch(name)
        if tint is not None:
            a = np.clip(a * (np.array(tint, np.float32) / np.maximum(a.reshape(-1, 3).mean(0), 1e-3)), 0, 1)
        sh, sw = a.shape[:2]
        X = np.mod(U * size[0] * SW_PPM, sw).astype(int).clip(0, sw - 1)
        Y = np.mod((1 - V) * size[1] * SW_PPM, sh).astype(int).clip(0, sh - 1)
        return a[Y, X].copy()
    return f


def swatch_paste(sub, U, V, name, u0, u1, v0, v1, flip=False):
    """Paste a whole swatch (a part's face) over the tile rectangle u0..u1, v0..v1."""
    a = swatch(name)
    sh, sw = a.shape[:2]
    m = (U >= u0) & (U < u1) & (V >= v0) & (V < v1)
    s_ = (U - u0) / max(u1 - u0, 1e-6)
    X = ((1 - s_ if flip else s_) * sw).astype(int).clip(0, sw - 1)
    Y = ((1 - (V - v0) / max(v1 - v0, 1e-6)) * sh).astype(int).clip(0, sh - 1)
    sub[m] = a[Y[m], X[m]]
    return sub


def box_uv_m(bm, region, size, faces=None):
    """Box-projected UVs in metres into a tile `size` = (w, h) m: each face by the axis its normal is nearest, from
    the piece's own lower corner (a tile filled with swatch_fill keeps the material at its real scale)."""
    lu = L(bm)[3]
    vs = [v.co for v in bm.verts]
    lo = [min(v[i] for v in vs) for i in range(3)]
    bm.normal_update()
    for f in (bm.faces if faces is None else faces):
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        a, b = [(1, 2), (0, 2), (0, 1)][ax]
        for lp in f.loops:
            co = lp.vert.co
            lp[lu].uv = reg_uv(region, (co[a] - lo[a]) / size[0], (co[b] - lo[b]) / size[1])
    return bm


# ---------------------------------------------------------------- UV helpers for absolute-colour tiles
def cyl_uv(bm, region, cx, cy, z0, z1, faces=None):
    """Cylindrical UVs about the vertical axis through (cx, cy): u once round it, v up z0..z1. Build the piece with
    lathe(..., phase=0) so a ring of vertices sits on the seam (angle 0) and no face crosses it."""
    lu = L(bm)[3]
    for f in (bm.faces if faces is None else faces):
        us = [(math.atan2(lp.vert.co.y - cy, lp.vert.co.x - cx) / (2 * math.pi)) % 1.0 for lp in f.loops]
        if max(us) - min(us) > 0.5:
            us = [u + 1.0 if u < 0.5 else u for u in us]
        for lp, u in zip(f.loops, us):
            lp[lu].uv = reg_uv(region, min(u, 1.0), (lp.vert.co.z - z0) / max(z1 - z0, 1e-4))
    return bm


def plane_uv(bm, region, axis_u, axis_v, lo, hi, faces=None, margin=0.0):
    """Planar UVs: u along world axis axis_u (0 x, 1 y, 2 z) from lo[0] to hi[0], v along axis_v from lo[1] to hi[1]
    (a negative axis index -1..-3 runs that axis backwards)."""
    lu = L(bm)[3]
    for f in (bm.faces if faces is None else faces):
        for lp in f.loops:
            co = lp.vert.co
            a = co[abs(axis_u) - 1] if axis_u < 0 else co[axis_u]
            b = co[axis_v]
            s = (a - lo[0]) / (hi[0] - lo[0])
            if axis_u < 0:
                s = 1 - s
            lp[lu].uv = reg_uv(region, s, (b - lo[1]) / (hi[1] - lo[1]), margin)
    return bm


def tex(bm, region=None):
    """Mark every face of a piece 'tex' (white vertex colour, its own UVs)."""
    return setmat(bm, "tex")


# ---------------------------------------------------------------- small shared shapes
def rrect_ring(w, d, cr, nc=5, inset=0.0):
    """A rounded rectangle's outline (counter-clockwise from above), starting at the middle of the back (+Y) edge
    and heading to -X; with the arc length of each point (u from 0 to 1 once round)."""
    w2, d2, r = w / 2 - inset, d / 2 - inset, max(cr - inset, 0.005)
    pts = [(0.0, d2)]
    for cx, cy, a0 in ((-w2 + r, d2 - r, PI / 2), (-w2 + r, -d2 + r, PI), (w2 - r, -d2 + r, 1.5 * PI), (w2 - r, d2 - r, 0.0)):
        for k in range(nc + 1):
            a = a0 + (PI / 2) * k / nc
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts.append((0.0, d2))
    s = [0.0]
    for a, b in zip(pts[:-1], pts[1:]):
        s.append(s[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    return pts, [x / s[-1] for x in s], s[-1]


def rrect_loft(rings, w, d, cr, mat, region=None, v0=0.0, v1=1.0, cap=True, nc=5):
    """A loft of rounded-rectangle rings [(inset, z)], bottom to top, closed with a flat cap; with a region, the sides
    are UV-wrapped into it (u once round from the back, v by height v0..v1). Far (bk_geo.FAR): its first and last
    rings, each corner one chamfer."""
    if G.FAR:
        rings, nc = [rings[0], rings[-1]], 1
    mb = MB()
    loops = []
    for inset, z in rings:
        pts, us, _ = rrect_ring(w, d, cr, nc, inset)
        loops.append([(x, y, z, u) for (x, y), u in zip(pts, us)])
    for A, Bq in zip(loops[:-1], loops[1:]):
        for i in range(len(A) - 1):
            a, b, c, dd = A[i], A[i + 1], Bq[i + 1], Bq[i]
            ctr = Vector(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0))
            uvf = None
            if region:
                quad = {(round(p[0], 6), round(p[1], 6), round(p[2], 6)): (p[3], (p[2] - v0) / (v1 - v0)) for p in (a, b, c, dd)}
                uvf = (lambda co, q=quad, rg=region: reg_uv(rg, *q.get((round(co.x, 6), round(co.y, 6), round(co.z, 6)), (0.5, 0.5))))
            mb.face([a[:3], b[:3], c[:3], dd[:3]], "tex" if region else mat, tuple(ctr) if ctr.length > 1e-6 else (0, 0, 1),
                    1.0, uvf)
    if cap:
        top = loops[-1][:-1]
        mb.face([p[:3] for p in top], mat, (0, 0, 1), 1.0)
    return mb.bm()


def sphere(r, n=12, rings=8, mat="tex"):
    prof = [(0.0, -r)] + [(r * math.sin(PI * k / rings), -r * math.cos(PI * k / rings)) for k in range(1, rings)] + [(0.0, r)]
    return lathe(prof, n, mat, phase=0.0, sm=1)[0]


def post(B, x, y, z0, z1, r, mat, sides=8):
    B.add(tube([(x, y, z0), (x, y, z1)], r, mat, sides))


# ---------------------------------------------------------------- tiles drawn with PIL
def pil_tile(img, region, draw, bg, ss=3):
    """Draw a tile with PIL (draw(dr, w, h) in supersampled pixels) and put it in the atlas region with bleed."""
    x0, y0, x1, y1 = reg_px(region)
    w, h = x1 - x0, y1 - y0
    im = Image.new("RGB", (w * ss, h * ss), tuple(int(c * 255) for c in bg))
    draw(ImageDraw.Draw(im), w * ss, h * ss)
    a = np.asarray(im.resize((w, h), Image.LANCZOS), np.float32) / 255.0
    pad = 6
    a = np.pad(a, ((pad, pad), (pad, pad), (0, 0)), mode="edge")
    H, W = img.shape[:2]
    ya, xa = y0 - pad, x0 - pad
    cy0, cx0 = max(0, -ya), max(0, -xa)
    cy1 = a.shape[0] - max(0, ya + a.shape[0] - H)
    cx1 = a.shape[1] - max(0, xa + a.shape[1] - W)
    img[ya + cy0:ya + cy1, xa + cx0:xa + cx1] = a[cy0:cy1, cx0:cx1]


def weathered_tile(base_draw, size, seed, **kw):
    """A PIL-drawn tile (base_draw(dr, w, h)) weathered like painted metal; returns a numpy painter for ATL.put."""
    def f(U, V, w, h):
        H_, W_ = U.shape
        im = Image.new("RGB", (W_ * 2, H_ * 2), (255, 255, 255))
        base_draw(ImageDraw.Draw(im), W_ * 2, H_ * 2)
        sub = np.asarray(im.resize((W_, H_), Image.LANCZOS), np.float32) / 255.0
        return weather(sub, U, V, size, seed, **kw)
    return f


def wall_maps(x0, x1, y0, y1, h):
    return {"front": (x0, x1, 0.0, h), "back": (x0, x1, 0.0, h), "right": (y0, y1, 0.0, h), "left": (y0, y1, 0.0, h),
            "roof": (x0, x1, y0, y1)}



def part(B, name):
    """Another Bld for a separately moving part (the windmill's Rotor): the model's colours, no wall maps."""
    P = Bld(name, B.W, B.H, B.D, B.RH, B.pal)
    P.style = dict(B.style)
    P.maps = {}
    return P


# ---------------------------------------------------------------- the build driver
class Spec:
    def __init__(self, name, display, category, fn, size, atlas=2048, maps=None, ppm=60, tiles=(), pal=None,
                 style=None, footprint=None, solid=True, extra=None, rotor=None, centre=None, kit="route66",
                 keep_origin=False):
        self.name, self.display, self.category, self.fn = name, display, category, fn
        # kit: the folder it exports into (the upgrades: "upgrades"); keep_origin: the model's origin stays where it
        # was built (an upgrade's is the attach point it bolts onto), not moved to its footprint's centre on the ground.
        self.kit, self.keep_origin = kit, keep_origin
        self.W, self.D, self.H, self.RH = size        # width (x), depth (y), wall height, roof rise
        self.atlas, self.maps, self.ppm, self.tiles = atlas, maps or {}, ppm, list(tiles)
        self.pal = dict(PAL, **(pal or {}))
        self.style = style or {}
        self.footprint, self.solid, self.extra, self.rotor = footprint, solid, extra or {}, rotor
        self.centre = centre          # the build-space (x, y) that goes to the origin (default: the bounds' centre)
        # far: it gets a far version ("Body.LOD2", built with bk_geo.FAR on), as every building and farm building does
        self.far = category in ("building", "farm")


SHARED = [("glass0", 128, 192), ("glass1", 128, 192), ("glass2", 128, 192), ("glass3", 128, 192),
          ("louvre", 64, 256), ("wear", 256, 256), ("ac", 192, 128), ("vent", 64, 64), ("brick", 128, 384),
          ("wood", 256, 128)]
SHARED_FN = {"glass0": ATL.glass(0), "glass1": ATL.glass(1), "glass2": ATL.glass(2), "glass3": ATL.glass(3),
             "louvre": ATL.louvre, "wear": route66_wear, "ac": ATL.ac, "vent": ATL.vent, "brick": ATL.brick,
             "wood": ATL.wood}


# A tile painter may return (colour, roughness, metal) instead of the colour alone: then the model also gets a surface
# map, <name>_surface.jpg (glTF's packing, as the Meshy models': green the roughness, blue the metal), so its bare
# steel shines, its rust stays dull and its paint sits between (ComicToon's _SurfaceMap). Other tiles read as the base
# part's material there: roughness 0.72, no metal. A fourth map goes in the surface map's red: the oil slick's, how much
# of the road it hides (r66_gear._slick, read by ComicOil). ComicToon reads red only as a Meshy vehicle's lamp lenses.
SURF_DEFAULT = (0.0, 0.72, 0.0)


def build(spec):
    """Build one model from its spec and export it into its kit (route66 unless the spec says otherwise)."""
    K.reset_scene()
    G.set_atlas(spec.atlas, spec.atlas)
    B = Bld(spec.name, spec.W, spec.H, spec.D, spec.RH, spec.pal)
    B.style = dict(spec.style)
    B.maps = dict(spec.maps)
    small = spec.atlas <= 1024
    shared = [(n, w // 2, h // 2) if small else (n, w, h) for n, w, h in SHARED]
    maps = list(shared) + [(n, w, h) for n, w, h, _ in spec.tiles]
    for mp, (a0, a1, b0, b1) in B.maps.items():
        ppm = spec.ppm if mp in ("front", "back") else int(spec.ppm * 0.8)
        maps.append((spec.name + "." + mp, max(8, int(math.ceil((a1 - a0) * ppm))), max(8, int(math.ceil((b1 - b0) * ppm)))))
    allocate([("white", 128 if not small else 64, 128 if not small else 64)], maps)
    rotor = spec.fn(B)
    # the atlas
    img = np.ones((G.ATH, G.ATW, 3), np.float32)
    surf = None
    for n, _, _ in shared:
        ATL.put(img, n, SHARED_FN[n])
    for n, _, _, fn in spec.tiles:
        if callable(fn):
            sl, U, V, w, h = ATL.grid(n)
            out = fn(U, V, w, h)
            if isinstance(out, tuple):
                out, rough, metal, *red = out
                if surf is None:
                    surf = np.ones((G.ATH, G.ATW, 3), np.float32) * np.array(SURF_DEFAULT, np.float32)
                surf[sl + (1,)] = np.clip(rough, 0, 1)
                surf[sl + (2,)] = np.clip(metal, 0, 1)
                if red:
                    surf[sl + (0,)] = np.clip(red[0], 0, 1)
            img[sl] = np.clip(out, 0, 1)
        else:
            fn[0](img, n, *fn[1:])          # (painter(img, region, ...), args...): a PIL-drawn tile
    for mp in B.maps:
        nm = spec.name + "." + mp
        ATL.put(img, nm, roof_fn(B, mp) if mp.startswith("roof") else wall_fn(B, mp))
    x0, y0, x1, y1 = reg_px("white")
    img[y0 - 6:, x0 - 6:] = 1.0
    tex_name = spec.name + "_color"
    out_dir = os.path.join(K.MODELS_DIR, spec.kit)
    Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(
        os.path.join(out_dir, tex_name + ".jpg"), quality=92)
    # Its relief, from the same map (derived_normal.py): mortar, board edges, shingles and frames for the sun to rake.
    Image.fromarray(derived_normal.normal_from_colour(np.clip(img, 0, 1)), "RGB").save(
        os.path.join(out_dir, spec.name + "_normal.jpg"), quality=92)
    surf_path = os.path.join(out_dir, spec.name + "_surface.jpg")
    if surf is not None:
        Image.fromarray((surf * 255 + 0.5).astype(np.uint8), "RGB").save(surf_path, quality=92)
    elif os.path.exists(surf_path):
        os.remove(surf_path)
    body = to_object(B)
    parts = [body]
    far = None
    if spec.far:
        # Its far version, drawn past 50 of its heights (SceneryView, ModelLibrary.AddLods): the same builder over the
        # same maps with bk_geo.FAR on, so the walls keep their picture and the windows their places.
        FB = Bld(spec.name, spec.W, spec.H, spec.D, spec.RH, spec.pal)
        FB.style, FB.maps = dict(spec.style), dict(B.maps)
        G.FAR = True
        try:
            spec.fn(FB)
        finally:
            G.FAR = False
        far = to_object(FB)
        if len(far.data.polygons) * 2 > len(body.data.polygons):      # not worth a version of its own (a bin, a bale)
            bpy.data.objects.remove(far)
            far = None
    if rotor is not None:
        RB, hub = rotor
        rob = to_object(RB)
        rob.name = rob.data.name = "Rotor"
        parts.append(rob)
    # centre the footprint on the origin (the body's ground plan), ground at z = 0
    co = np.array([body.matrix_world @ v.co for v in body.data.vertices])
    lo, hi = co.min(0), co.max(0)
    cx, cy = spec.centre if spec.centre is not None else ((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2)
    shift = Vector((0.0, 0.0, 0.0)) if spec.keep_origin else Vector((-cx, -cy, -lo[2]))
    for ob in parts + ([far] if far else []):
        ob.data.transform(__import__("mathutils").Matrix.Translation(shift))
    body.name = body.data.name = "Body"
    if far:
        far.name = far.data.name = "Body.LOD2"
    if rotor is not None:
        rob = parts[1]
        hub = Vector(rotor[1]) + shift
        rob.data.transform(__import__("mathutils").Matrix.Translation(-hub))
        rob.location = hub
    front = bpy.data.objects.new("Front", None)
    bpy.context.scene.collection.objects.link(front)
    front.location = (0, (lo[1] - hi[1]) / 2 - 1.0, 0)
    e = {"category": spec.category, "solid": spec.solid, "texture": tex_name, "method": "parts"}
    ref = os.path.join(REFS, spec.name + "_views.png")
    if os.path.exists(ref):
        e["source"] = os.path.relpath(ref, ROOT)
    e.update(spec.extra)
    return K.export_model(spec.name, spec.kit, display_name=spec.display, footprint=spec.footprint, extra=e,
                          smooth=True)
