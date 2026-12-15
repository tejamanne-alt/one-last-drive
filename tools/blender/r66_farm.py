"""The route66 farm models, built from parts after their reference sheets (route66_structures.py merges SPECS): the
farmhouse, the barn, the grain elevator and the overlook's wooden sign. See r66_common.py for the method.

Building space (r66_common.build centres the result): metres, Z up, the front looking along -Y, the front wall's
base at y = 0 and the model's middle at x = 0.
"""

from __future__ import annotations

import math

import numpy as np

import bk_geo as G
import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi

# ---------------------------------------------------------------- this group's materials (sRGB)
FM_MAT = {
    "fm_clap": (0, (0.87, 0.86, 0.82), "grime", 0.0),      # white clapboard
    "fm_white": (0, (0.90, 0.89, 0.85), "piece", 0.0),     # porch posts, rails, sashes
    "fm_shut": (0, (0.31, 0.36, 0.35), "keep", 0.0),       # louvred shutters (times the louvre tile)
    "fm_found": (0, (0.52, 0.51, 0.48), "grime", 0.0),     # block foundation
    "fm_floor": (0, (0.58, 0.56, 0.52), "piece", 0.1),     # porch floor and steps
    "fm_galv": (0, (0.70, 0.68, 0.64), "grime", 0.0),      # corrugated head house
    "fm_rustm": (0, (0.50, 0.36, 0.26), "piece", 0.0),     # rusty steel: rails, ladders, legs, pipes
    "fm_conc": (0, (0.78, 0.75, 0.68), "grime", 0.0),      # cast concrete
    "fm_deck": (0, (0.60, 0.57, 0.52), "piece", 0.0),      # the elevator's deck edge
    "fm_door": (0, (0.66, 0.66, 0.64), "piece", 0.0),      # roll-up door slats
    "fm_yellow": (0, (0.86, 0.70, 0.18), "piece", 0.0),    # bollards
    "fm_brown": (0, (0.46, 0.30, 0.20), "piece", 0.0),     # a small steel door gone brown
    "fm_wood": (0, (0.44, 0.33, 0.24), "piece", 0.1),      # bare timber edges
}
for _k, _v in FM_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1


# ---------------------------------------------------------------- tiles
def lattice_tile(size, seed):
    """A porch skirt's lattice: white diagonal laths over the dark crawl space."""
    def f(U, V, w, h):
        wm, hm = size
        x, z = U * wm, V * hm
        p = 0.16
        a = np.abs(((x + z) / p) % 1.0 - 0.5)
        b = np.abs(((x - z) / p) % 1.0 - 0.5)
        lath = np.maximum(C._ss(0.36, 0.30, a), C._ss(0.36, 0.30, b))
        sub = np.ones(U.shape + (3,), np.float32) * np.array((0.13, 0.12, 0.11), np.float32)
        sub = C._blend(sub, lath, (0.86, 0.85, 0.80), 1.0)
        return C.weather(sub, U, V, size, seed, rust=0.0, chip=0.15, dirt=0.6, scratch=0.0, streak=0.2)
    return f


def concrete_tile(size, seed, base=(0.74, 0.68, 0.58), lift=1.5):
    """Slip-formed concrete (absolute colour): a lift line every `lift` metres, a few form seams, soft mottling, rain
    runs and rust drips (u periodic, for wrapping round a silo)."""
    def f(U, V, w, h):
        wm, hm = size
        H_, W_ = U.shape
        x, z = U * wm, V * hm
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        n = C.fbm(H_, W_, wm / 2.0, hm / 2.0, seed, 4, periodic=True)
        n2 = C.fbm(H_, W_, wm / 0.3, hm / 0.3, seed + 1, 3, periodic=True)
        sub *= (0.84 + 0.22 * n + 0.08 * (n2 - 0.5))[..., None]
        px = hm / max(h, 1)
        lz = np.minimum(z % lift, lift - z % lift)
        sub = C._mul(sub, C._ss(px * 2.0, px * 0.5, lz), (0.82, 0.80, 0.76), 0.35)
        del x
        # water stains spreading down from the top, softly
        n3 = C.fbm(H_, W_, wm / 0.8, hm / 3.0, seed + 3, 4, periodic=True)
        top = C._ss(0.5, 1.0, V) * C._ss(0.5, 0.75, n3)
        sub = C._mul(sub, top, (0.70, 0.66, 0.60), 0.7)
        return C.weather(sub, U, V, size, seed + 2, rust=0.1, chip=0.05, dirt=0.45, scratch=0.0, streak=0.7,
                         periodic=True)
    return f


def steel_tile(size, seed, base=(0.66, 0.64, 0.60), rust=0.5, seams=1.0):
    """Riveted sheet steel (absolute colour): horizontal seams every `seams` metres, rust blooms and runs."""
    def f(U, V, w, h):
        wm, hm = size
        z = V * hm
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        px = hm / max(h, 1)
        lz = np.minimum(z % seams, seams - z % seams)
        sub = C._mul(sub, C._ss(px * 2.5, px * 0.5, lz), (0.62, 0.58, 0.54), 0.8)
        return C.weather(sub, U, V, size, seed, rust=rust, chip=0.2, dirt=0.4, scratch=0.1, streak=0.6, periodic=True)
    return f


# ---------------------------------------------------------------- shingle roofs
ROOFS = {}          # region -> how the roof built into it lies on the plan (filled while building, read when painting)


def _rows(ax, a0, a1, rise, slopes, row=0.3):
    hs = (a1 - a0) / 2
    k = rise / hs
    cs = math.cos(math.atan(k))
    nrow = max(2, int(round(hs / (row * cs))))
    srow = hs / nrow
    rows = []
    for side in slopes:
        sgn = 1 if side == 0 else -1
        base = a0 if side == 0 else a1
        rows += [(base + sgn * j * srow, base + sgn * (j + 1) * srow) for j in range(nrow)]
    return rows, k


def roof_plan(ax, a0, a1, r0, r1, rise, slopes=(0, 1), over=0.05, row=0.3, **_):
    rows, k = _rows(ax, a0, a1, rise, slopes, row)
    amin, amax = min(min(p) for p in rows), max(max(p) for p in rows)
    rmin, rmax = r0 - over, r1 + over
    return ((amin, amax, rmin, rmax) if ax == "y" else (rmin, rmax, amin, amax)), rows, k


def shingled(B, region, ax, a0, a1, r0, r1, z0, rise, slopes=(0, 1), over=0.05, row=0.3, **kw):
    """pitched() with its slopes in their own shingle tile (projected from above; region painted by shingle_tile)."""
    n0 = len(B.pieces)
    top = pitched(B, ax, a0, a1, r0, r1, z0, rise, row=row, mat="tex", slopes=slopes, over=over, feat=False, **kw)
    (x0, x1, y0, y1), rows, _ = roof_plan(ax, a0, a1, r0, r1, rise, slopes, over, row)
    tid = G.MID["tex"]
    for bm in B.pieces[n0:]:
        lm, _, _, lu = L(bm)
        for f in bm.faces:
            if f[lm] == tid:
                for lp in f.loops:
                    co = lp.vert.co
                    lp[lu].uv = reg_uv(region, (co.x - x0) / (x1 - x0), (co.y - y0) / (y1 - y0))
    ROOFS[region] = dict(plan=(x0, x1, y0, y1), axis=ax, rows=rows, r0=r0 - over)
    return top


def shingle_tile(region, seed, base=(0.42, 0.40, 0.37), lichen=(0.64, 0.58, 0.46), tab=0.34):
    """Asphalt shingles seen from above for one roof (absolute colour): staggered tabs along each course, a tone per
    tab with odd darker and browner ones, dark joints, each course shaded where the next one laps over it, pale
    lichen in patches, dirt washed down the slope."""
    def f(U, V, w, h):
        info = ROOFS[region]
        x0, x1, y0, y1 = info["plan"]
        X, Y = x0 + U * (x1 - x0), y0 + V * (y1 - y0)
        S, Rr = (X, Y) if info["axis"] == "y" else (Y, X)
        H_, W_ = U.shape
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        rng = np.random.default_rng(seed)
        tones = rng.random((len(info["rows"]) + 2, 4096))
        offs = rng.random(len(info["rows"]) + 2)
        ppm = W_ / max(x1 - x0, 1e-3)
        for k, (lo, hi) in enumerate(info["rows"]):
            t = (S - lo) / (hi - lo)
            m = (t >= 0) & (t <= 1)
            if not m.any():
                continue
            q = (Rr - info["r0"] + offs[k] * tab) / tab
            cell = np.floor(q)
            fq = q - cell
            tone = tones[k][(cell.astype(int) % 4096)]
            col = np.array(base, np.float32)[None, None] * (0.86 + 0.26 * tone)[..., None]
            col = np.where((tone < 0.05)[..., None], np.array(base, np.float32) * 0.72, col)
            col = np.where((tone > 0.965)[..., None], np.array(base, np.float32) * np.array((1.18, 1.1, 1.0), np.float32), col)
            shade = (1 - 0.24 * C._ss(0.55, 1.0, t)) * (1 + 0.05 * C._ss(0.25, 0.0, t))
            jt = np.minimum(fq, 1 - fq) * tab
            shade = shade * (1 - 0.45 * C._ss(1.4 / ppm, 0.4 / ppm, jt) * (t > 0.25))
            sub = np.where(m[..., None], col * shade[..., None], sub)
        n1 = C.fbm(H_, W_, (x1 - x0) / 1.2, (y1 - y0) / 1.2, seed + 1, 4)
        n2 = C.pnoise(H_, W_, (x1 - x0) / 0.12, (y1 - y0) / 0.12, seed + 2)
        lich = C._ss(0.66, 0.74, n1) * C._ss(0.5, 0.65, n2)
        sub = C._blend(sub, lich, lichen, 0.4)
        sub *= (0.93 + 0.1 * n1)[..., None]
        return sub
    return f


def roof_tile(region, spec, ppm, seed, **kw):
    """The Spec.tiles entry for a shingle roof: its region sized from the roof's plan (denser where it's steep)."""
    (x0, x1, y0, y1), _, k = roof_plan(**spec)
    dens = ppm * min(2.2, math.sqrt(1 + k * k))
    across = (x1 - x0) if spec["ax"] == "y" else (y1 - y0)
    along = (y1 - y0) if spec["ax"] == "y" else (x1 - x0)
    wpx = int(math.ceil((x1 - x0) * (dens if spec["ax"] == "y" else ppm)))
    hpx = int(math.ceil((y1 - y0) * (ppm if spec["ax"] == "y" else dens)))
    del across, along
    return (region, max(16, wpx), max(16, hpx), shingle_tile(region, seed, **kw))


def cut_out(B, n0, x_lim, y_cut):
    """Remove from the pieces added since n0 whatever lies in front of y_cut within |x| < x_lim (the main roof's eave
    where a cross gable's wall rises through it): the faces are split on those planes first."""
    import bmesh
    for bm in B.pieces[n0:]:
        for co, no in (((x_lim, 0, 0), (1, 0, 0)), ((-x_lim, 0, 0), (1, 0, 0)), ((0, y_cut, 0), (0, 1, 0))):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=co, plane_no=no)
        dead = []
        for f in bm.faces:
            c = f.calc_center_median()
            if abs(c.x) < x_lim - 1e-4 and c.y < y_cut - 1e-4:
                dead.append(f)
        if dead:
            bmesh.ops.delete(bm, geom=dead, context="FACES")
        bm.normal_update()


# ---------------------------------------------------------------- small helpers
def addx(B, bm, M):
    """Transform a piece, then add it (so 'piece' wear is normalised to where it ends up)."""
    return B.add(xform(bm, M))


def brick_uv(bm, region, x0, x1, y0, y1, z0, z1, span=1.4):
    """UVs into a brick tile `span` metres wide: each face by its own axis (x faces along y, y faces along x)."""
    lu = L(bm)[3]
    bm.normal_update()
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for lp in f.loops:
            co = lp.vert.co
            if ax == 0:
                s = (co.y - y0) / span
            elif ax == 1:
                s = (co.x - x0) / span
            else:
                s = (co.x - x0) / span
            lp[lu].uv = reg_uv(region, s, (co.z - z0) / (z1 - z0))
    return bm


def board_strip(wf, p0, p1, width, z0, z1, mat):
    """A flat board in wall space from (u, v) p0 to p1, `width` wide, from z0 to z1 out of the wall (X braces)."""
    (u0, v0), (u1, v1) = p0, p1
    d = Vector((u1 - u0, v1 - v0, 0.0))
    L_ = d.length
    d.normalize()
    n = Vector((-d.y, d.x, 0.0)) * (width / 2)
    pts = [(u0 - n.x, v0 - n.y), (u1 - n.x, v1 - n.y), (u1 + n.x, v1 + n.y), (u0 + n.x, v0 + n.y)]
    bm = extrude_poly(pts, z1 - z0, mat)
    return xform(bm, T(0, 0, z0))


def x_door(B, wf, u0, u1, v0, v1, leaves=2, trim="trim", panel=None, frame_w=0.16, depth=0.08, hinges=True):
    """A barn door: a shallow reveal, board leaves (panel(bm) gives them their wall's planks), each leaf framed in
    trim boards with an X brace, a header board over the opening and strap hinges. Returns the leaf pieces."""
    if G.FAR:
        return _x_door_far(B, wf, u0, u1, v0, v1, leaves, trim, panel, frame_w)
    mb = MB()
    reveal(mb, u0, u1, v0, v1, depth, bottom=False, mat="fm_wood")
    put(B, wf, mb.bm())
    out = []
    lw = (u1 - u0) / leaves
    for k in range(leaves):
        a, b = u0 + k * lw, u0 + (k + 1) * lw
        leaf = box((a + 0.005, v0, -depth + 0.02), (b - 0.005, v1, -depth + 0.045), "tex" if panel else trim, skip=("-z",))
        put(B, wf, leaf)
        if panel:
            panel(leaf)
        out.append(leaf)
        z0, z1 = -depth + 0.045, -depth + 0.085
        fw = frame_w
        for lo, hi in (((a, v0), (a + fw, v1)), ((b - fw, v0), (b, v1)), ((a, v1 - fw), (b, v1)), ((a, v0), (b, v0 + fw))):
            put(B, wf, fbox((lo[0], lo[1], z0), (hi[0], hi[1], z1), 0.01, trim))
        for p, q in (((a + fw, v0 + fw), (b - fw, v1 - fw)), ((b - fw, v0 + fw), (a + fw, v1 - fw))):
            put(B, wf, board_strip(wf, p, q, fw * 0.85, z0, z1 - 0.005, trim))
        if hinges:
            edge = a if k == 0 else b
            for hv in (v0 + (v1 - v0) * 0.22, v1 - (v1 - v0) * 0.22):
                s0, s1 = (edge, edge + 0.55) if k == 0 else (edge - 0.55, edge)
                put(B, wf, box((s0, hv - 0.035, z1), (s1, hv + 0.035, z1 + 0.012), "steeld", skip=("-z",)))
    put(B, wf, fbox((u0 - 0.12, v1, 0.0), (u1 + 0.12, v1 + 0.16, 0.06), 0.012, trim))
    put(B, wf, fbox((u0 - 0.12, v0, 0.0), (u0, v1, 0.05), 0.01, trim))
    put(B, wf, fbox((u1, v0, 0.0), (u1 + 0.12, v1, 0.05), 0.01, trim))
    return out


def _x_door_far(B, wf, u0, u1, v0, v1, leaves, trim, panel, fw):
    """x_door's far version (bk_geo.FAR): the white frames and X braces are what make a barn a barn from the road, so
    they stay, as flat strips on flat leaves just proud of the wall's far pane. All the strips are one piece, so the far
    version's size cut (FAR_MIN) keeps them."""
    mb, tb = MB(), MB()
    lw = (u1 - u0) / leaves

    def quad(m, pts, z, mat):
        m.face([(u, v, z) for u, v in pts], mat, (0, 0, 1))
    for k in range(leaves):
        a, b = u0 + k * lw, u0 + (k + 1) * lw
        quad(mb, [(a, v0), (b, v0), (b, v1), (a, v1)], 0.02, "tex" if panel else trim)
        for lo, hi in (((a, v0), (a + fw, v1)), ((b - fw, v0), (b, v1)), ((a + fw, v1 - fw), (b - fw, v1)),
                       ((a + fw, v0), (b - fw, v0 + fw))):
            quad(tb, [lo, (hi[0], lo[1]), hi, (lo[0], hi[1])], 0.04, trim)
        for p, q in (((a + fw, v0 + fw), (b - fw, v1 - fw)), ((b - fw, v0 + fw), (a + fw, v1 - fw))):
            p, q = Vector(p), Vector(q)
            d = (q - p).normalized()
            n = Vector((-d.y, d.x)) * (fw * 0.425)
            quad(tb, [p - n, q - n, q + n, p + n], 0.04, trim)
    leaf = mb.bm()
    put(B, wf, leaf)
    if panel:
        panel(leaf)
    put(B, wf, tb.bm())
    return [leaf]


def louvre_panel(B, wf, u0, u1, v0, v1, mat="fm_shut", frame="fm_white"):
    put(B, wf, fbox((u0 - 0.06, v0 - 0.06, 0.0), (u1 + 0.06, v1 + 0.06, 0.04), 0.012, frame))
    lv = box((u0, v0, 0.0), (u1, v1, 0.05), mat, skip=("-z",))
    uv_fn(lv, faces_facing(lv, (0, 0, 1), 0.9), "louvre", lambda co: ((co.x - u0) / (u1 - u0), (co.y - v0) / (v1 - v0)), 0.01)
    put(B, wf, lv)


def rail(B, pts, h=1.05, every=1.6, r=0.025, mat="fm_rustm", closed=False):
    """A pipe railing along floor points (x, y, z): top and mid rails, posts every `every` metres."""
    P = list(pts) + ([pts[0]] if closed else [])
    B.add(tube([(x, y, z + h) for x, y, z in P], r, mat, 5))
    B.add(tube([(x, y, z + h * 0.5) for x, y, z in P], r * 0.8, mat, 4))
    carry = 0.0                     # distance along the rail since the last post
    for i, ((ax, ay, az), (bx, by, bz)) in enumerate(zip(P[:-1], P[1:])):
        seg = math.hypot(bx - ax, by - ay)
        t = 0.0 if i == 0 else every - carry
        while t < seg - 1e-6:
            f = t / seg
            x, y, z = ax + (bx - ax) * f, ay + (by - ay) * f, az + (bz - az) * f
            B.add(tube([(x, y, z), (x, y, z + h)], r * 1.2, mat, 5, caps=False))
            t += every
        carry = seg - (t - every)
    if not closed:
        x, y, z = P[-1]
        B.add(tube([(x, y, z), (x, y, z + h)], r * 1.2, mat, 5, caps=False))


def ladder(B, x, y, z0, z1, along=(0, 1), out=(1, 0), w=0.46, cage_from=None, mat="fm_rustm"):
    """A steel ladder standing at (x, y): its rails `w` apart along `along`, rungs every 0.3 m, and from cage_from up
    a safety cage of hoops reaching out along `out`."""
    ax, ay = along
    ox, oy = out
    for s in (-1, 1):
        px, py = x + ax * s * w / 2, y + ay * s * w / 2
        B.add(tube([(px, py, z0), (px, py, z1)], 0.025, mat, 5))
    z = z0 + 0.3
    while z < z1 - 0.1:
        B.add(tube([(x - ax * w / 2, y - ay * w / 2, z), (x + ax * w / 2, y + ay * w / 2, z)], 0.014, mat, 4, caps=False))
        z += 0.3
    if cage_from is not None:
        rr = 0.38
        zc = cage_from
        hoop = []
        for k in range(9):
            a = PI * k / 8
            hoop.append((-math.cos(a) * (w / 2 + 0.04), math.sin(a) * rr * 2))
        while zc < z1:
            B.add(tube([(x + ax * u + ox * v, y + ay * u + oy * v, zc) for u, v in hoop], 0.016, mat, 4, caps=False))
            zc += 1.0
        for u, v in (hoop[1], hoop[4], hoop[7]):
            B.add(tube([(x + ax * u + ox * v, y + ay * u + oy * v, cage_from), (x + ax * u + ox * v, y + ay * u + oy * v, z1)],
                       0.014, mat, 4, caps=False))


@near_only
def turbine_vent(B, x, y, z, s=1.0, mat="steel"):
    """A roof turbine ventilator: a short neck, a ribbed round head and a little cap."""
    B.add(xform(cap_lathe([(0.2 * s, -0.25 * s), (0.2 * s, 0.12 * s), (0.0, 0.12 * s)], 10, mat), T(x, y, z)))
    prof = [(0.12 * s, 0.1 * s), (0.3 * s, 0.18 * s), (0.36 * s, 0.32 * s), (0.33 * s, 0.46 * s), (0.2 * s, 0.56 * s),
            (0.06 * s, 0.6 * s), (0.0, 0.62 * s)]
    hb, tags = lathe(prof, 16, mat, phase=0.0, sm=0)
    lsh = L(hb)[2]
    for f, seg, i in tags:
        f[lsh] = 0.75 if i % 2 else 1.0          # the head's vanes, light and dark
    B.add(xform(hb, T(x, y, z)))


# ---------------------------------------------------------------- the farmhouse
FH = dict(W=8.0, D=6.0, E=5.6, RZ=8.0, CZ=9.0, CW=3.4, F0=0.5, PF=0.62, PD=2.2,
          PX=4.75, PZE=3.55, PZT=4.4, PHR=1.1)          # (the porch roof: eave half-width, eave and wall heights, hip run)


def _fh_roofs():
    W, D, E, RZ, CZ = FH["W"], FH["D"], FH["E"], FH["RZ"], FH["CZ"]
    hs = D / 2 + 0.45
    z0 = (E - 0.45 * RZ / hs) / (1 - 0.45 / hs)
    kc = (CZ - E) / FH["CW"]
    trim = dict(barge_mat="fm_white", fascia_mat="fm_white", soffit="fm_white")
    return {
        "fh_roof_main": dict(ax="x", a0=-0.45, a1=D + 0.45, r0=-W / 2, r1=W / 2, z0=z0, rise=RZ - z0, over=0.3, **trim),
        "fh_roof_cross": dict(ax="y", a0=-FH["CW"] - 0.35, a1=FH["CW"] + 0.35, r0=-0.35, r1=D / 2, z0=E - 0.35 * kc,
                              rise=CZ - (E - 0.35 * kc), over=0.0, barge=(True, False), **trim),
        "fh_roof_back": dict(ax="x", a0=D - 0.95, a1=D + 0.95, r0=-W / 2 - 0.1, r1=W / 2 + 0.1, z0=3.35, rise=0.45,
                             slopes=(1,), ridge=False, **trim),
    }


FH_ROOFS = _fh_roofs()


def porch_roof(B):
    """The porch's hipped lean-to roof: a front slope narrowing to the wall, a triangular hip at each end, hip caps,
    a flat ceiling under it and fascia boards round its eaves (shingles from their own two tiles)."""
    xe, ye, zE, zT, hr = FH["PX"], -FH["PD"] - 0.2, FH["PZE"], FH["PZT"], FH["PHR"]
    rise = zT - zE
    mb = MB()
    pf = [(-xe, ye, zE), (xe, ye, zE), (xe - hr, 0.0, zT), (-xe + hr, 0.0, zT)]
    mb.face(pf, "tex", (0, -rise, -ye), 1.0, lambda co: reg_uv("fh_roof_porch", (co.x + xe) / (2 * xe), (co.y - ye) / -ye))
    for sx in (-1, 1):
        tri = [(sx * xe, ye, zE), (sx * xe, 0.0, zE), (sx * (xe - hr), 0.0, zT)]
        mb.face(tri, "tex", (sx * rise, 0, hr), 0.95,
                lambda co: reg_uv("fh_roof_porch_end", (abs(co.x) - (xe - hr)) / hr, (co.y - ye) / -ye))
    mb.face([(-xe, ye, zE - 0.02), (xe, ye, zE - 0.02), (xe, 0.0, zE - 0.02), (-xe, 0.0, zE - 0.02)], "fm_white", (0, 0, -1), 0.8)
    B.add(mb.bm())
    B.add(cbox2((-xe - 0.03, ye - 0.03, zE - 0.2), (xe + 0.03, ye + 0.04, zE + 0.03), 0.01, "fm_white"))
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (xe + 0.03), sx * (xe - 0.04)))
        B.add(cbox2((x0, ye, zE - 0.2), (x1, 0.0, zE + 0.03), 0.01, "fm_white"))
        B.add(tube([(sx * xe, ye, zE + 0.03), (sx * (xe - hr), 0.0, zT + 0.03)], 0.045, "roofw", 5))
    B.add(cbox2((-xe + hr, -0.06, zT - 0.02), (xe - hr, 0.02, zT + 0.08), 0.01, "roofw"))
    ROOFS["fh_roof_porch"] = dict(plan=(-xe, xe, ye, 0.0), axis="x", rows=_rows("x", ye, -ye, rise, (0,))[0], r0=-xe)
    ROOFS["fh_roof_porch_end"] = dict(plan=(xe - hr, xe, ye, 0.0), axis="y",
                                      rows=_rows("y", xe - 2 * hr, xe, rise, (1,))[0], r0=ye)


def m_farmhouse(B):
    """A two-storey white clapboard farmhouse after the sheet: a front cross gable with an attic louvre, shuttered
    windows, a full-width front porch on turned posts with railings, steps and a lattice skirt, a tall brick
    chimney up the left gable end, a pent roof across the back between the floors, a grey shingle roof, white
    gutters and downpipes, a block foundation with crawl-space vents."""
    W, D, E, RZ, CZ, F0, PF = FH["W"], FH["D"], FH["E"], FH["RZ"], FH["CZ"], FH["F0"], FH["PF"]
    F = WF((0, 0, 0), (1, 0, 0), "front")
    Rt = WF((W / 2, 0, 0), (0, 1, 0), "right")
    Bk = WF((0, D, 0), (-1, 0, 0), "back")
    Lf = WF((-W / 2, 0, 0), (0, -1, 0), "left")
    lapk = dict(v0=F0, mode="lap", mat="fm_clap", lip_mat="fm_clap", lap=(0.2, 0.026))
    door_o = (-0.48, 0.48, PF, 2.92)
    g_l, g_r = (-3.05, -2.25, 1.45, 2.95), (2.25, 3.05, 1.45, 2.95)
    u_l, u_r = (-1.75, -0.95, 4.85, 6.15), (0.95, 1.75, 4.85, 6.15)
    vent_o = (-0.3, 0.3, 7.55, 8.1)
    top_f = [(-W / 2, E), (-FH["CW"], E), (0.0, CZ), (FH["CW"], E), (W / 2, E)]
    wall(B, F, -W / 2, W / 2, top_f, [door_o, g_l, g_r, u_l, u_r], **lapk)
    rs = [(2.6, 3.4, 1.45, 2.95), (2.6, 3.4, 4.1, 5.35)]
    wall(B, Rt, 0, D, [(0, E), (D / 2, RZ), (D, E)], rs, **lapk)
    bs = [(-2.35, -1.6, 4.2, 5.35), (1.6, 2.35, 4.2, 5.35), (-2.6, -1.75, 1.35, 2.95), (1.75, 2.6, 1.35, 2.95),
          (-0.3, 0.3, 1.95, 2.75)]
    wall(B, Bk, -W / 2, W / 2, E, bs, **lapk)
    ls = [(-4.5, -3.7, 1.45, 2.95), (-4.5, -3.7, 4.1, 5.35)]
    wall(B, Lf, -D, 0, [(-D, E), (-D / 2, RZ), (0, E)], ls, **lapk)
    wk = dict(cols=2, rows=2, glass="glass1", frame="fm_white", sill="fm_white", head=None, casing=(0.09, 0.04),
              depth=0.12, fw=0.06)
    for o in (g_l, g_r, u_l, u_r):
        window(B, F, *o, shutters="fm_shut", **wk)
    for o in rs:
        window(B, Rt, *o, **wk)
    for o in bs[:4]:
        window(B, Bk, *o, **wk)
    window(B, Bk, *bs[4], cols=1, rows=2, glass="glass0", frame="fm_white", sill="fm_white", head=None,
           casing=(0.08, 0.04), depth=0.12, fw=0.05)
    for o in ls:
        window(B, Lf, *o, **wk)
    door(B, F, *door_o, depth=0.15, mat="fm_white", glass=0.38, panels=((2, 2),), casing=True, lining="fm_white")
    louvre_panel(B, F, *vent_o)
    # corner boards, the foundation and its vents
    for x, y in ((-W / 2, 0.0), (W / 2, 0.0), (W / 2, D), (-W / 2, D)):
        corner_board(B, x, y, F0, E, s=0.07, mat="fm_white")
    B.add(cbox2((-W / 2 - 0.04, -0.04, 0.0), (W / 2 + 0.04, D + 0.04, F0), 0.02, "fm_found"))
    for wf, us in ((Rt, (1.5, 4.7)), (Bk, (-2.8, 0.0, 2.8)), (Lf, (-4.6,))):
        for u in us:
            vent(B, wf.off(0.04), u, 0.25, 0.3)
    B.feat("front", "ao", a0=-50, a1=50, b=F0 + 0.05, length=0.3, k=0.3)
    # main roof (ridge along X, gable ends left and right) and the front cross gable
    n0 = len(B.pieces)
    shingled(B, "fh_roof_main", **FH_ROOFS["fh_roof_main"])
    cut_out(B, n0, FH["CW"], 0.0)
    shingled(B, "fh_roof_cross", **FH_ROOFS["fh_roof_cross"])
    mb = MB()
    kc = (CZ - E) / FH["CW"]
    hw = (CZ - 8.12) / kc
    mb.face([(-hw, D / 2 + 0.02, 8.12), (hw, D / 2 + 0.02, 8.12), (0.0, D / 2 + 0.02, CZ + 0.02)], "fm_clap", (0, 1, 0))
    B.add(mb.bm())
    # the back pent roof between the floors
    shingled(B, "fh_roof_back", **FH_ROOFS["fh_roof_back"])
    # gutters and downpipes
    for path in ([(-W / 2 - 0.3, -0.47), (-FH["CW"] - 0.35, -0.47)], [(FH["CW"] + 0.35, -0.47), (W / 2 + 0.3, -0.47)],
                 [(W / 2 + 0.3, D + 0.47), (-W / 2 - 0.3, D + 0.47)]):
        eave_gutter(B, path, 5.22, mat="fm_white")
    for x in (-W / 2 - 0.12, W / 2 + 0.12):
        downpipe(B, [(x, D + 0.5, 5.12), (x, D + 0.12, 4.85), (x, D + 0.12, 0.25), (x, D + 0.3, 0.06)], r=0.045, mat="fm_white",
                 brackets=[(x, D + 0.12, z) for z in (1.2, 3.0, 4.5)])
    downpipe(B, [(W / 2 + 0.25, -0.5, 5.12), (W / 2 + 0.12, -0.12, 4.85), (W / 2 + 0.12, -0.12, 4.5)], r=0.045, mat="fm_white")
    # the chimney up the left gable end: a wide base, a shoulder, a tall stack, a corbel and a cap
    cx0, cx1 = -W / 2 - 0.62, -W / 2 - 0.02
    base = box((cx0, 1.55, 0.0), (cx1, 2.95, 2.8), "tex", skip=("-z", "+x"))
    brick_uv(base, "fm_brick", cx0, cx1, 1.55, 2.95, 0.0, 9.3)
    B.add(base)
    sh = MB()
    pts_f = [(cx0, 1.55, 2.8), (cx0, 2.95, 2.8), (cx0, 2.6, 3.35), (cx0, 1.9, 3.35)]
    sh.face(pts_f, "tex", (-1, 0, 0))
    sh.face([(cx0, 1.55, 2.8), (cx0, 1.9, 3.35), (cx1, 1.9, 3.35), (cx1, 1.55, 2.8)], "tex", (0, -1, 0.6))
    sh.face([(cx0, 2.95, 2.8), (cx1, 2.95, 2.8), (cx1, 2.6, 3.35), (cx0, 2.6, 3.35)], "tex", (0, 1, 0.6))
    shb = sh.bm()
    brick_uv(shb, "fm_brick", cx0, cx1, 1.55, 2.95, 0.0, 9.3)
    B.add(shb)
    stack = box((cx0, 1.9, 3.35), (cx1, 2.6, 9.0), "tex", skip=("-z", "+x"))
    brick_uv(stack, "fm_brick", cx0, cx1, 1.55, 2.95, 0.0, 9.3)
    B.add(stack)
    corb = cbox2((cx0 - 0.05, 1.85, 8.75), (cx1 + 0.03, 2.65, 8.92), 0.01, "tex")
    brick_uv(corb, "fm_brick", cx0, cx1, 1.55, 2.95, 0.0, 9.3)
    B.add(corb)
    B.add(cbox2((cx0 - 0.04, 1.87, 9.0), (cx1 + 0.02, 2.63, 9.1), 0.015, "conc"))
    B.add(cbox2((cx0 + 0.12, 2.0, 9.1), (cx1 - 0.12, 2.5, 9.18), 0.01, "rustd"))
    # the porch: deck, lattice skirt, steps, turned posts, railings, a beam, its roof, lamps
    px0, px1, py0 = -W / 2 - 0.6, W / 2 + 0.6, -FH["PD"]
    B.add(cbox2((px0, py0, PF - 0.12), (px1, 0.0, PF), 0.02, "fm_floor"))
    B.add(box((px0 - 0.02, py0 - 0.02, PF - 0.2), (px1 + 0.02, 0.0, PF - 0.1), "fm_white", skip=("+z", "-z", "+y")))
    for a, b in ((px0, -1.2), (1.2, px1)):
        lt = box((a, py0 + 0.06, 0.0), (b, py0 + 0.1, PF - 0.2), "tex", skip=("+z", "-z", "+y"))
        plane_uv(lt, "fm_lattice", 0, 2, (a, 0.0), (a + 3.4, PF - 0.2))
        B.add(lt)
    for x in (px0, px1):
        lt = box((x - 0.03, py0, 0.0), (x + 0.03, -0.05, PF - 0.2), "tex", skip=("+z", "-z"))
        plane_uv(lt, "fm_lattice", 1, 2, (py0, 0.0), (py0 + 3.4, PF - 0.2))
        B.add(lt)
    PW = WF((0, py0, 0), (1, 0, 0), "front")
    steps(B, PW, -1.1, 1.1, [PF - 0.17, 0.3, 0.15], tread=0.3, back=0.0, mat="fm_floor")
    posts = [-W / 2 - 0.45, -1.25, 1.25, W / 2 + 0.45]
    prof = [(0.1, 0.0), (0.1, 0.3), (0.07, 0.36), (0.075, 0.55), (0.06, 0.7), (0.055, 2.6), (0.075, 2.75), (0.095, 2.82),
            (0.095, 3.0), (0.0, 3.0)]
    pz1 = 3.58
    sc = (pz1 - PF) / 3.0
    for x in posts:
        pb = cap_lathe([(r, PF + z * sc) for r, z in prof], 8, "fm_white")
        B.add(xform(pb, T(x, py0 + 0.15, 0)))
    for x in (px0 + 0.15, px1 - 0.15):
        pb = cap_lathe([(r, PF + z * sc) for r, z in prof], 8, "fm_white")
        B.add(xform(pb, T(x, -0.3, 0)))
    B.add(cbox2((px0, py0 + 0.02, 3.42), (px1, py0 + 0.26, 3.62), 0.015, "fm_white"))

    def rail_run(p, q):
        (ax, ay), (bx, by) = p, q
        seg = math.hypot(bx - ax, by - ay)
        dx, dy = (bx - ax) / seg, (by - ay) / seg
        for zz, hh in ((PF + 0.82, 0.07), (PF + 0.1, 0.05)):
            c = cbox2((min(ax, bx) - (0.035 if dy else 0), min(ay, by) - (0.035 if dx else 0), zz),
                      (max(ax, bx) + (0.035 if dy else 0), max(ay, by) + (0.035 if dx else 0), zz + hh), 0.01, "fm_white")
            B.add(c)
        n = int(seg / 0.12)
        for k in range(1, n):
            x, y = ax + dx * seg * k / n, ay + dy * seg * k / n
            B.add(box((x - 0.018, y - 0.018, PF + 0.15), (x + 0.018, y + 0.018, PF + 0.82), "fm_white", skip=("+z", "-z")))
    yr = py0 + 0.15
    rail_run((posts[0] + 0.1, yr), (posts[1] - 0.1, yr))
    rail_run((posts[2] + 0.1, yr), (posts[3] - 0.1, yr))
    for x in (posts[0], posts[3]):
        rail_run((x, yr + 0.1), (x, -0.4))
    porch_roof(B)
    lantern(B, F, -0.85, 2.35, out=0.14, mat="steeld")
    B.add(tube([(0.0, -1.0, 4.08), (0.0, -1.0, 3.8)], 0.01, "black", 4))
    B.add(xform(cap_lathe([(0.0, -0.12), (0.09, -0.1), (0.1, 0.0), (0.0, 0.02)], 8, "lampw"), T(0.0, -1.0, 3.72)))
    # paint peeling off along the bottom edges of the boards
    rng = np.random.default_rng(81)
    for mp, (a0, a1) in (("front", (-W / 2, W / 2)), ("back", (-W / 2, W / 2)), ("left", (0.0, D)), ("right", (0.0, D))):
        for _ in range(170):
            v = F0 + 0.2 * rng.integers(0, int((E - F0) / 0.2)) + rng.uniform(0.0, 0.03)
            a = rng.uniform(a0, a1)
            L_ = rng.uniform(0.15, 1.3) * (1.6 if v < 1.6 else 1.0)
            B.feat(mp, "line", a0=a, a1=a + L_, b0=v, b1=v + rng.uniform(0.02, 0.05),
                   col=(0.80 + rng.uniform(-0.04, 0.04), 0.70, 0.56))
    B.feat("front", "ao", a0=-50, a1=50, b=4.4, length=0.7, k=0.45)
    B.feat("back", "ao", a0=-50, a1=50, b=3.35, length=0.5, k=0.4)
    for mp in ("front", "back", "left", "right"):
        B.feat(mp, "ao", a0=-50, a1=50, b=E, length=0.45, k=0.4)


# ---------------------------------------------------------------- the barn
BN = dict(W=12.7, D=18.0, EZ=4.69, KX=3.7, KZ=8.6, RZ=10.5, TOP=10.6, OV=0.35)


def _bn_roofs():
    W, D, KX, KZ, RZ, OV = BN["W"], BN["D"], BN["KX"], BN["KZ"], BN["RZ"], BN["OV"]
    e = W / 2 + 0.3
    return {
        "bn_roof_l": dict(ax="y", a0=-e, a1=2 * -KX + e, r0=0.0, r1=D, z0=4.25, rise=KZ - 4.25, slopes=(0,), ridge=False,
                          over=OV, barge_w=0.22),
        "bn_roof_r": dict(ax="y", a0=2 * KX - e, a1=e, r0=0.0, r1=D, z0=4.25, rise=KZ - 4.25, slopes=(1,), ridge=False,
                          over=OV, barge_w=0.22),
        "bn_roof_u": dict(ax="y", a0=-KX, a1=KX, r0=0.0, r1=D, z0=KZ, rise=RZ - KZ, fascia=False, over=OV, barge_w=0.22),
    }


BN_ROOFS = _bn_roofs()


def m_barn(B):
    """A red gambrel barn after the sheet: vertical boards with the paint worn back to grey wood, white trim on the
    corners, the gambrel's barges and every opening; big X-braced double doors and a hayloft door on the front gable,
    a smaller pair at the back, small four-pane windows and a white side door along each side, a lamp over the loft,
    two turbine ventilators on the ridge, gutters and downpipes on the long sides."""
    W, D, EZ, KX, KZ, RZ, TOP = BN["W"], BN["D"], BN["EZ"], BN["KX"], BN["KZ"], BN["RZ"], BN["TOP"]
    F = WF((0, 0, 0), (1, 0, 0), "front")
    Rt = WF((W / 2, 0, 0), (0, 1, 0), "right")
    Bk = WF((0, D, 0), (-1, 0, 0), "back")
    Lf = WF((-W / 2, 0, 0), (0, -1, 0), "left")
    gable = [(-W / 2, EZ), (-KX, KZ), (0.0, RZ), (KX, KZ), (W / 2, EZ)]

    def uvf(region, axis, lo, hi):
        return lambda bm: plane_uv(bm, region, axis, 2, lo, hi)
    front_uv = uvf("barn_front", 0, (-W / 2, 0.0), (W / 2, TOP))
    back_uv = uvf("barn_back", -1, (-W / 2, 0.0), (W / 2, TOP))
    right_uv = uvf("barn_side", 1, (0.0, 0.0), (D, EZ))
    left_uv = uvf("barn_side", -2, (0.0, 0.0), (D, EZ))
    fd = (-3.15, 3.15, 0.0, 4.75)
    loft = (-1.55, 1.55, 5.5, 8.4)
    fw_l, fw_r = (-5.25, -4.25, 2.1, 3.1), (4.25, 5.25, 2.1, 3.1)
    front_uv(wall(B, F, -W / 2, W / 2, gable, [fd, loft, fw_l, fw_r], mat="tex"))
    bd = (-1.8, 1.8, 0.0, 3.3)
    back_uv(wall(B, Bk, -W / 2, W / 2, gable, [bd], mat="tex"))
    wins = [(4.9, 5.85), (8.55, 9.5), (12.2, 13.15), (15.85, 16.8)]
    r_ops = [(1.0, 2.25, 0.0, 2.6)] + [(a, b, 2.1, 3.05) for a, b in wins]
    right_uv(wall(B, Rt, 0, D, EZ, r_ops, mat="tex"))
    l_ops = [(-2.25, -1.0, 0.0, 2.6)] + [(-b, -a, 2.1, 3.05) for a, b in wins]
    left_uv(wall(B, Lf, -D, 0, EZ, l_ops, mat="tex"))
    wk = dict(cols=2, rows=2, glass="glass0", frame="trim", sill="trim", head=None, casing=(0.1, 0.05), depth=0.12, fw=0.06)
    for o in (fw_l, fw_r):
        window(B, F, *o, **wk)
    for a, b in wins:
        window(B, Rt, a, b, 2.1, 3.05, **wk)
        window(B, Lf, -b, -a, 2.1, 3.05, **wk)
    for leaf in x_door(B, F, *fd, leaves=2, panel=front_uv):
        pass
    x_door(B, F, *loft, leaves=1, panel=front_uv, hinges=True)
    put(B, F, fbox((loft[0] - 0.2, loft[2] - 0.2, 0.0), (loft[1] + 0.2, loft[2] - 0.04, 0.12), 0.015, "trim"))
    x_door(B, Bk, *bd, leaves=2, panel=back_uv)
    door(B, Rt, 1.0, 2.25, 0.0, 2.6, depth=0.12, mat="trim", panels=((2, 3),), casing=True, lining="trim", name="DoorR")
    door(B, Lf, -2.25, -1.0, 0.0, 2.6, depth=0.12, mat="trim", panels=((2, 3),), casing=True, lining="trim", name="DoorL")
    # corner boards and a dark sill along the foot of the walls
    for x, y in ((-W / 2, 0.0), (W / 2, 0.0), (W / 2, D), (-W / 2, D)):
        corner_board(B, x, y, 0.0, EZ, s=0.09, mat="trim")
    for wf, a, b in ((F, -W / 2, W / 2), (Rt, 0, D), (Bk, -W / 2, W / 2), (Lf, -D, 0)):
        put(B, wf, fbox((a, 0.0, 0.0), (b, 0.18, 0.03), 0.005, "fm_wood"))
    # the gambrel roof: steep lower slopes, shallow upper slopes, a ridge cap; white barges and fascias
    for name in ("bn_roof_l", "bn_roof_r", "bn_roof_u"):
        shingled(B, name, **BN_ROOFS[name])
    for y in (D * 0.27, D * 0.73):
        turbine_vent(B, 0.0, y, RZ + 0.17, s=1.45)
    # gutters and downpipes along both long sides
    eave_gutter(B, [(W / 2 + 0.36, -0.35), (W / 2 + 0.36, D + 0.35)], 4.18, mat="steel")
    eave_gutter(B, [(-W / 2 - 0.36, D + 0.35), (-W / 2 - 0.36, -0.35)], 4.18, mat="steel")
    for sx in (-1, 1):
        for y in (0.15, D - 0.15):
            x = sx * (W / 2 + 0.43)
            downpipe(B, [(x, y, 4.1), (sx * (W / 2 + 0.08), y, 3.8), (sx * (W / 2 + 0.08), y, 0.25), (sx * (W / 2 + 0.2), y, 0.06)],
                     r=0.05, mat="steel", brackets=[(sx * (W / 2 + 0.08), y, z) for z in (1.2, 2.6)])
    # the lamp over the loft
    put(B, F, fbox((-0.1, 9.25, 0), (0.1, 9.6, 0.04), 0.01, "steeld"))
    put(B, F, tube([(0.0, 9.45, 0.04), (0.0, 9.75, 0.3), (0.0, 9.75, 0.75)], 0.035, "steeld", 6))
    sh, _ = lathe([(0.0, -0.26), (0.46, -0.26), (0.42, -0.21), (0.14, 0.0), (0.06, 0.06), (0.0, 0.08)], 16,
                  ["lampw", "steel", "steel", "steel", "steel"], phase=0.5)
    B.add(xform(sh, F.M @ T(0.0, 9.6, 0.78) @ R(-PI / 2, "X")))
    for mp in ("front", "back"):
        B.feat(mp, "ao", a0=-50, a1=50, b=EZ, length=0.3, k=0.3)
    for mp in ("left", "right"):
        B.feat(mp, "ao", a0=-50, a1=50, b=EZ, length=0.6, k=0.5)


# ---------------------------------------------------------------- the grain elevator
def m_grain_elevator(B):
    """A small-town concrete grain elevator after the sheet: six slip-formed silos (three across, two deep) under a
    deck with a pipe railing, a corrugated head house with a lower annex and a vent stack, a stair up from the deck;
    a concrete loading bay with a roll-up door, a lamp and two bollards; a small steel door; a downspout and a
    caged ladder; a hopper bin on four legs at the side with its conveyor pipe up the silo."""
    R = 1.9
    SH = 17.0
    xs, ys = (-2 * R, 0.0, 2 * R), (R, 3 * R)
    for x in xs:
        for y in ys:
            bm, tags = lathe([(R, 0.0), (R, SH), (0.0, SH)], 24, ["tex", "fm_conc"], phase=0.0)
            cyl_uv(bm, "silo_skin", 0, 0, 0.0, SH, faces=[f for f, s, i in tags if s == 0])
            B.add(xform(bm, T(x, y, 0)))
    # the deck over the silos, its edge and railing
    dw, dd, dcr = 6 * R + 0.3, 4 * R + 0.3, R + 0.15
    B.add(xform(rrect_loft([(0.0, SH - 0.05), (0.0, SH + 0.2)], dw, dd, dcr, "fm_deck"), T(0, 2 * R, 0)))
    pts, _, _ = rrect_ring(dw - 0.15, dd - 0.15, dcr - 0.07, 3)
    rail(B, [(x, y + 2 * R, SH + 0.2) for x, y in pts[:-1]], h=1.05, every=1.7, closed=True)
    # the head house, its annex, roof, windows, door, stack
    hx0, hx1, hy0, hy1, hz0, hz1 = -2.5, 2.5, 0.7, 5.4, SH + 0.2, 22.9
    HF = WF((0, hy0, 0), (1, 0, 0), "front")
    HR = WF((hx1, 0, 0), (0, 1, 0), "right")
    HB = WF((0, hy1, 0), (-1, 0, 0), "back")
    HL = WF((hx0, 0, 0), (0, -1, 0), "left")
    rib = dict(v0=hz0, mode="rib", mat="fm_galv", rib=(0.16, 0.025))
    hdoor = (-1.55, -0.7, hz0 + 0.02, hz0 + 2.05)
    hwin = (0.35, 1.45, 21.0, 21.75)
    wall(B, HF, hx0, hx1, hz1, [hdoor, hwin], **rib)
    wall(B, HR, hy0, hy1, hz1, [(1.6, 3.2, 21.0, 21.7)], **rib)
    wall(B, HB, -hx1, -hx0, hz1, [(-1.8, -0.9, 21.0, 21.7), (0.9, 1.8, 21.0, 21.7)], **rib)
    wall(B, HL, -hy1, -hy0, hz1, [(-3.6, -2.6, 21.0, 21.7)], **rib)
    wk = dict(cols=3, rows=1, glass="glass2", frame="fm_rustm", sill="fm_rustm", head=None, depth=0.08, fw=0.05)
    window(B, HF, *hwin, **wk)
    window(B, HR, 1.6, 3.2, 21.0, 21.7, **wk)
    window(B, HB, -1.8, -0.9, 21.0, 21.7, cols=2, **{k: v for k, v in wk.items() if k != "cols"})
    window(B, HB, 0.9, 1.8, 21.0, 21.7, cols=2, **{k: v for k, v in wk.items() if k != "cols"})
    window(B, HL, -3.6, -2.6, 21.0, 21.7, cols=2, **{k: v for k, v in wk.items() if k != "cols"})
    door(B, HF, *hdoor, depth=0.1, mat="fm_brown", panels=((1, 2),), casing=False, lining="fm_rustm", name="DoorH")
    B.add(cbox2((hx0 - 0.2, hy0 - 0.2, hz1), (hx1 + 0.2, hy1 + 0.2, hz1 + 0.14), 0.02, "fm_galv"))
    B.add(box((hx0 - 0.15, hy0 - 0.15, hz1 + 0.14), (hx1 + 0.15, hy1 + 0.15, hz1 + 0.16), "roof",
              skip=("-z", "-x", "+x", "-y", "+y")))
    B.feat("roof", "flat", x0=hx0, x1=hx1, y0=hy0, y1=hy1)
    B.add(tube([(1.2, 3.6, hz1 + 0.14), (1.2, 3.6, hz1 + 1.1)], 0.13, "fm_rustm", 8))
    B.add(xform(cap_lathe([(0.24, -0.02), (0.22, 0.12), (0.0, 0.2)], 8, "fm_rustm"), T(1.2, 3.6, hz1 + 1.12)))
    B.add(cbox2((0.5, hy1, hz0), (2.5, hy1 + 1.9, 20.1), 0.02, "fm_galv"))
    B.add(cbox2((0.4, hy1 - 0.1, 20.1), (2.6, hy1 + 2.0, 20.22), 0.02, "fm_galv"))
    put(B, WF((0, hy1 + 1.9, 0), (-1, 0, 0), "back"), fbox((-2.0, 18.6, 0.0), (-1.1, 19.3, 0.04), 0.01, "darkin"))
    for mp in ("front", "back", "left", "right"):
        B.feat(mp, "ao", a0=-50, a1=50, b=hz1, length=0.6, k=0.4)
        B.feat(mp, "rustline", a0=-50, a1=50, b=hz1, length=2.5, k=0.9)
    # the stair from the deck up the head house's left side
    s0, s1 = Vector((-4.7, 1.0, SH + 0.2)), Vector((hx0 - 0.05, 1.0, 20.4))
    for dy in (-0.32, 0.32):
        B.add(tube([s0 + Vector((0, dy, 0)), s1 + Vector((0, dy, 0))], 0.035, "fm_rustm", 5))
        B.add(tube([s0 + Vector((0, dy, 0.95)), s1 + Vector((0, dy, 0.95))], 0.025, "fm_rustm", 5))
    n = 11
    for k in range(1, n):
        p = s0 + (s1 - s0) * (k / n)
        B.add(box((p.x - 0.1, p.y - 0.3, p.z - 0.02), (p.x + 0.1, p.y + 0.3, p.z + 0.02), "fm_rustm"))
        if k % 3 == 0:
            for dy in (-0.32, 0.32):
                B.add(tube([p + Vector((0, dy, 0)), p + Vector((0, dy, 0.95))], 0.02, "fm_rustm", 4, caps=False))
    # the loading bay: a concrete block in front of the middle silo, a roll-up door, a lamp, bollards
    bx0, bx1, by0, bz1 = -2.45, 2.45, -0.9, 4.9
    BF = WF((0, by0, 0), (1, 0, 0), "front")
    bay = (-1.9, 1.9, 0.0, 4.0)
    wall(B, BF, bx0, bx1, bz1, [bay], mat="fm_conc")
    for wf, a, b in ((WF((bx1, by0, 0), (0, 1, 0), "right"), 0.0, 1.4), (WF((bx0, by0 + 1.4, 0), (0, -1, 0), "left"), 0.0, 1.4)):
        wall(B, wf, a, b, bz1, mat="fm_conc")
    B.add(cbox2((bx0 - 0.12, by0 - 0.12, bz1), (bx1 + 0.12, by0 + 1.5, bz1 + 0.2), 0.02, "fm_conc"))
    mb = MB()
    reveal(mb, *bay, 0.25, bottom=False, mat="fm_conc")
    put(B, BF, mb.bm())
    rd = BF.off(-0.18)
    nsl = 14
    for k in range(nsl):
        z0 = bay[3] * k / nsl
        z1 = bay[3] * (k + 1) / nsl
        put(B, rd, fbox((bay[0], z0, 0), (bay[1], z1 - 0.015, 0.03), 0.01, "fm_door"))
    put(B, rd, fbox((bay[0] + 0.4, 0.3, 0.03), (bay[1] - 0.4, 0.38, 0.06), 0.01, "steeld"))
    put(B, BF, fbox((bay[0] - 0.15, bay[3], 0.0), (bay[1] + 0.15, bay[3] + 0.25, 0.08), 0.015, "fm_conc"))
    gooseneck(B, BF, 0.0, 4.45, reach=0.5, rise=0.28, mat="steeld", shade_mat="steel")
    B.feat("front", "ao", a0=bay[0], a1=bay[1], b=bay[3], length=0.4, k=0.5)
    for x in (bay[0] - 0.4, bay[1] + 0.4):
        B.add(xform(cap_lathe([(0.1, 0.0), (0.1, 0.95), (0.06, 1.02), (0.0, 1.03)], 8, "fm_yellow"), T(x, by0 - 0.35, 0)))
    # a small steel door into the left silo's foot
    SD = WF((0, -0.06, 0), (1, 0, 0), "front")
    put(B, SD, fbox((-4.15, 0.0, -0.4), (-3.05, 2.25, 0.1), 0.02, "fm_conc"))
    put(B, SD, fbox((-3.98, 0.02, 0.1), (-3.22, 2.05, 0.15), 0.01, "fm_brown"))
    put(B, SD, box((-3.36, 1.0, 0.15), (-3.3, 1.12, 0.2), "steeld", skip=("-z",)))
    # the downspout down the front of the right silo, and a caged ladder up its side
    B.add(tube([(2.85, 0.05, SH + 0.1), (2.85, 0.05, 7.6), (3.25, -0.25, 7.0), (3.25, -0.25, 0.35), (3.25, -0.45, 0.1)],
               0.11, "fm_rustm", 8))
    for z in (2.0, 5.0, 9.0, 12.0, 15.0):
        B.add(box((2.75 if z > 7 else 3.15, -0.3 if z < 7 else 0.0, z - 0.04), (2.95 if z > 7 else 3.35, 0.3, z + 0.04), "fm_rustm"))
    ladder(B, 3 * R + 0.3, R, 0.25, SH + 1.25, along=(0, 1), out=(1, 0), cage_from=2.6)
    ladder(B, hx1 + 0.28, 3.0, hz0, hz1 + 0.1, along=(0, 1), out=(1, 0))
    # the hopper bin on legs at the left side, and its conveyor pipe up the silo
    hx, hy = -3 * R - 1.65, R
    hr = 1.2
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.add(tube([(hx + sx * 0.8, hy + sy * 0.8, 0.0), (hx + sx * 0.72, hy + sy * 0.72, 4.45)], 0.07, "fm_rustm", 6))
            B.add(cbox2((hx + sx * 0.8 - 0.18, hy + sy * 0.8 - 0.18, 0.0), (hx + sx * 0.8 + 0.18, hy + sy * 0.8 + 0.18, 0.15), 0.02,
                        "fm_conc"))
    for (ax, ay), (bx, by) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        B.add(tube([(hx + ax * 0.78, hy + ay * 0.78, 0.5), (hx + bx * 0.75, hy + by * 0.75, 2.6)], 0.03, "fm_rustm", 4))
        B.add(tube([(hx + bx * 0.78, hy + by * 0.78, 0.5), (hx + ax * 0.75, hy + ay * 0.75, 2.6)], 0.03, "fm_rustm", 4))
        B.add(tube([(hx + ax * 0.76, hy + ay * 0.76, 2.6), (hx + bx * 0.76, hy + by * 0.76, 2.6)], 0.035, "fm_rustm", 4))
    hb, tags = lathe([(0.16, 3.05), (0.16, 3.25), (hr, 4.45), (hr, 6.65), (hr * 0.55, 7.15), (0.15, 7.3), (0.15, 7.45),
                      (0.0, 7.45)], 16, "tex", phase=0.0)
    cyl_uv(hb, "bin_skin", 0, 0, 3.05, 7.45)
    B.add(xform(hb, T(hx, hy, 0)))
    B.add(xform(cap_lathe([(hr + 0.06, 4.4), (hr + 0.06, 4.55), (0.0, 4.55)], 16, "fm_rustm"), T(hx, hy, 0)))
    B.add(tube([(hx, hy, 7.4), (hx, hy, 7.9), (hx + 0.9, hy - 0.4, 9.6), (-3 * R - 0.25, hy - 0.55, 14.2),
                (-3 * R - 0.25, hy - 0.55, SH + 0.25)], 0.15, "fm_rustm", 8))
    B.add(tube([(hx + 0.6, hy - 0.9, 6.0), (-3 * R - 0.2, hy - 0.9, 6.0)], 0.08, "fm_rustm", 6))
    for z in (9.0, 12.0, 15.5):
        B.add(box((-3 * R - 0.35, hy - 0.62, z - 0.04), (-3 * R + 0.05, hy - 0.48, z + 0.04), "fm_rustm"))
    # a lamp on the right silo's side
    B.add(tube([(3 * R + 0.02, 3.0, 4.6), (3 * R + 0.5, 3.0, 4.9)], 0.03, "steeld", 5))
    B.add(xform(cap_lathe([(0.0, -0.1), (0.18, -0.1), (0.06, 0.04), (0.0, 0.06)], 10, "steel"), T(3 * R + 0.55, 3.0, 4.82)))


# ---------------------------------------------------------------- the overlook's wooden sign
SIGN = dict(x=0.73, z0=0.78, z1=1.56, arch=0.18, aw=0.47, rn=0.075)


def _sign_top(x):
    s = SIGN
    if abs(x) >= s["aw"]:
        return s["z1"]
    return s["z1"] + s["arch"] * math.cos(PI * x / (2 * s["aw"])) ** 1.6


def _sign_outline(n=28):
    s = SIGN
    X, z0, z1, rn = s["x"], s["z0"], s["z1"], s["rn"]
    pts = []

    def arc(cx, cz, a0, a1, k=5):
        for i in range(k + 1):
            a = a0 + (a1 - a0) * i / k
            pts.append((cx + rn * math.cos(a), cz + rn * math.sin(a)))
    pts.append((-X + rn, z0))
    pts.append((X - rn, z0))
    arc(X, z0, PI, PI / 2)
    pts.append((X, z1 - rn))
    arc(X, z1, 1.5 * PI, PI)
    for i in range(1, n):
        x = (X - rn) - (2 * (X - rn)) * i / n
        pts.append((x, _sign_top(x)))
    pts.append((-X + rn, z1))
    arc(-X, z1, 0.0, -PI / 2)
    pts.append((-X, z0 + rn))
    arc(-X, z0, PI / 2, 0.0)
    clean = []
    for p in pts:
        if not clean or math.hypot(p[0] - clean[-1][0], p[1] - clean[-1][1]) > 1e-4:
            clean.append(p)
    if math.hypot(clean[0][0] - clean[-1][0], clean[0][1] - clean[-1][1]) < 1e-4:
        clean.pop()
    return clean


def _inside_dist(Xg, Zg):
    """Distance in from the board's edge (positive inside), on grids of board coordinates."""
    s = SIGN
    X, z0, z1, rn = s["x"], s["z0"], s["z1"], s["rn"]
    top = np.where(np.abs(Xg) >= s["aw"], z1, z1 + s["arch"] * np.cos(np.clip(PI * Xg / (2 * s["aw"]), -PI / 2, PI / 2)) ** 1.6)
    d = np.minimum(np.minimum(Xg + X, X - Xg), np.minimum(Zg - z0, (top - Zg) * 0.8))
    for cx, cz in ((-X, z0), (X, z0), (-X, z1), (X, z1)):
        d = np.minimum(d, np.hypot(Xg - cx, Zg - cz) - rn)
    return d


def sign_face_tile(back=False):
    s = SIGN
    size = (2 * s["x"], s["z1"] + s["arch"] - s["z0"])
    boards = C.planks((0.44, 0.27, 0.16), size, seed=71 if not back else 72, board=0.12, vertical=False,
                      grey=0.2 if not back else 0.4, gaps=0.4, nails=False, paint_loss=0.0 if back else 0.5,
                      under=(0.60, 0.45, 0.32))

    def f(U, V, w, h):
        sub = boards(U, V, w, h)
        if back:
            return sub
        Xg = -s["x"] + U * size[0]
        Zg = s["z0"] + V * size[1]
        d = _inside_dist(Xg, Zg)
        H_, W_ = U.shape
        n = C.fbm(H_, W_, size[0] / 0.05, size[1] / 0.05, 73, 3)
        rim = C._ss(0.018, 0.026, d) * C._ss(0.068, 0.06, d)
        sub = C._blend(sub, rim, np.stack([0.80 + 0.1 * n, 0.68 + 0.1 * n, 0.52 + 0.08 * n], -1), 0.95)
        sub = C._mul(sub, C._ss(0.012, 0.0, np.abs(d - 0.07)), (0.45, 0.38, 0.32), 0.7)
        sub = C._mul(sub, C._ss(0.012, 0.0, d), (0.55, 0.45, 0.36), 0.6)
        return C.weather(sub, U, V, size, 76, rust=0.0, chip=0.2, dirt=0.2, scratch=0.15, streak=0.15)
    return f


def m_overlook_sign(B):
    """A rustic wooden overlook sign after the sheet: two square posts with pyramid caps, a shaped board (an arched
    top with concave shoulders, notched corners) with a pale routed rim and four bolts, its back held by two rails
    bolted to the posts."""
    s = SIGN
    t = 0.045
    yb0 = -0.085                    # the board's front
    outline = _sign_outline()
    bd = extrude_poly(outline, t, "fm_wood", side_mat="fm_wood", back=True)
    xform(bd, T(0, yb0 + t, 0) @ R(PI / 2, "X"))
    bd.normal_update()
    front = [f for f in bd.faces if f.normal.y < -0.9]
    back = [f for f in bd.faces if f.normal.y > 0.9]
    setmat(bd, "tex", front + back)
    plane_uv(bd, "sign_face", 0, 2, (-s["x"], s["z0"]), (s["x"], s["z1"] + s["arch"]), faces=front)
    plane_uv(bd, "sign_back", -1, 2, (-s["x"], s["z0"]), (s["x"], s["z1"] + s["arch"]), faces=back)
    B.add(bd)
    for x in (-0.6, 0.6):
        for z in (0.9, 1.46):
            B.add(xform(cap_lathe([(0.022, 0.0), (0.02, 0.008), (0.012, 0.016), (0.0, 0.019)], 8, "rustd"), T(x, yb0, z) @ R(PI / 2, "X")))
    # the rails on the back, the posts behind them
    yr0, yr1 = yb0 + t, yb0 + t + 0.04
    for z in (0.92, 1.38):
        rb = box((-0.70, yr0, z), (0.70, yr1, z + 0.09), "tex")
        uv_box(rb, list(rb.faces), "sign_rail", 0.0)
        B.add(rb)
    pw = 0.075
    for x in (-0.5, 0.5):
        pb = box((x - pw, yr1, 0.0), (x + pw, yr1 + 0.14, 1.72), "tex", skip=("-z",))
        uv_box(pb, list(pb.faces), "sign_post", 0.0)
        B.add(pb)
        cap = cap_lathe([(pw * 1.5, 1.72), (pw * 1.5, 1.735), (0.0, 1.82)], 4, "fm_wood", phase=0.5)
        B.add(xform(cap, T(x, yr1 + 0.07, 0)))
        for z in (0.965, 1.425):
            B.add(xform(cap_lathe([(0.02, 0.0), (0.016, 0.01), (0.0, 0.016)], 8, "rustd"), T(x, yr1 + 0.14, z) @ R(-PI / 2, "X")))


# ---------------------------------------------------------------- specs
def barn_boards(size, seed, red=(0.56, 0.15, 0.12), wood=(0.64, 0.60, 0.54)):
    """The barn's red boards (absolute colour): planks() under the paint, then the paint worn back to grey wood in
    long vertical runs (thickest near the ground, where rain splashes and the grass rubs), dirt along the foot."""
    boards = C.planks(red, size, seed=seed, board=0.3, vertical=True, grey=0.12, gaps=0.7, nails=True, paint_loss=0.4,
                      under=wood)

    def f(U, V, w, h):
        sub = boards(U, V, w, h)
        wm, hm = size
        H_, W_ = U.shape
        runs = C.pnoise(H_, W_, wm / 0.05, hm / 1.6, seed + 11)
        blot = C.fbm(H_, W_, wm / 0.7, hm / 0.7, seed + 12, 4)
        z = V * hm
        low = C._ss(1.4, 0.0, z)
        m = C._ss(0.66, 0.78, runs * 0.55 + blot * 0.45 + 0.3 * low)
        grain = C.pnoise(H_, W_, wm / 0.01, hm / 0.6, seed + 13)
        bare = np.stack([wood[0] * (0.85 + 0.25 * grain), wood[1] * (0.85 + 0.25 * grain), wood[2] * (0.85 + 0.25 * grain)], -1)
        sub = C._blend(sub, m, bare, 0.9)
        sub = C._mul(sub, C._ss(0.5, 0.0, z) * (0.5 + 0.5 * blot), (0.62, 0.58, 0.48), 0.6)
        return sub
    return f


def wood_grain(base, size, seed, along="v", cracks=6, wc=0.003):
    """Weathered square timber (absolute colour): long grain streaks, sun-greyed, a few dark checks along the grain."""
    def f(U, V, w, h):
        wm, hm = size
        H_, W_ = U.shape
        if along == "v":
            g1 = C.pnoise(H_, W_, wm / 0.006, hm / 0.25, seed)
            g2 = C.pnoise(H_, W_, wm / 0.02, hm / 0.9, seed + 1)
        else:
            g1 = C.pnoise(H_, W_, wm / 0.25, hm / 0.006, seed)
            g2 = C.pnoise(H_, W_, wm / 0.9, hm / 0.02, seed + 1)
        sub = np.ones(U.shape + (3,), np.float32) * np.array(base, np.float32)
        sub *= (0.78 + 0.3 * g1 + 0.12 * (g2 - 0.5))[..., None]
        grey = C.fbm(H_, W_, wm / 0.3, hm / 0.3, seed + 2, 3)
        lum = sub.mean(axis=2, keepdims=True)
        sub = sub * (1 - 0.45 * grey[..., None]) + lum * np.array((1.0, 0.97, 0.93)) * 0.45 * grey[..., None]
        rng = np.random.default_rng(seed + 3)
        for _ in range(cracks):
            c = rng.uniform(0.1, 0.9)
            a0, L_ = rng.uniform(0.0, 0.7), rng.uniform(0.1, 0.4)
            if along == "v":
                m = C._ss(wc / wm, 0.0, np.abs(U - c - 0.01 * np.sin(V * 40))) * (V > a0) * (V < a0 + L_)
            else:
                m = C._ss(wc / hm, 0.0, np.abs(V - c)) * (U > a0) * (U < a0 + L_)
            sub = C._mul(sub, m, (0.4, 0.34, 0.3), 0.8)
        return C.weather(sub, U, V, size, seed + 4, rust=0.0, chip=0.0, dirt=0.35, scratch=0.05, streak=0.2)
    return f


def _tiles_barn():
    W, D, EZ, TOP = BN["W"], BN["D"], BN["EZ"], BN["TOP"]
    return [("barn_front", 560, 468, barn_boards((W, TOP), 41)),
            ("barn_back", 560, 468, barn_boards((W, TOP), 42)),
            ("barn_side", 800, 208, barn_boards((D, EZ), 43))] + \
        [roof_tile(n, BN_ROOFS[n], 24, 44 + i, base=(0.43, 0.40, 0.36), lichen=(0.62, 0.56, 0.44))
         for i, n in enumerate(("bn_roof_l", "bn_roof_r", "bn_roof_u"))]


def _no_roof(m):
    m = dict(m)
    m.pop("roof")
    return m


SPECS = {
    "farmhouse": Spec("farmhouse", "Farmhouse", "building", m_farmhouse, (FH["W"], FH["D"], FH["E"], 2.75), atlas=2048,
                      maps=_no_roof(wall_maps(-5.0, 5.0, -2.5, 7.0, 9.3)), ppm=64,
                      tiles=[("fm_brick", 128, 840, swatch_fill("brick", (1.4, 9.3))),      # the Meshy garage's brick
                             ("fm_lattice", 512, 64, lattice_tile((3.4, 0.42), 52))] +
                      [roof_tile(n, FH_ROOFS[n], 44, 53 + i, base=(0.38, 0.37, 0.36), lichen=(0.56, 0.50, 0.40))
                       for i, n in enumerate(("fh_roof_main", "fh_roof_cross", "fh_roof_back"))] +
                      [("fh_roof_porch", 448, 120, shingle_tile("fh_roof_porch", 57, base=(0.38, 0.37, 0.36),
                                                                lichen=(0.56, 0.50, 0.40))),
                       ("fh_roof_porch_end", 64, 120, shingle_tile("fh_roof_porch_end", 58, base=(0.38, 0.37, 0.36),
                                                                   lichen=(0.56, 0.50, 0.40)))],
                      pal={"wall": (0.87, 0.86, 0.82), "trim": (0.90, 0.89, 0.85), "roof": (0.40, 0.39, 0.38),
                           "pipe": (0.88, 0.87, 0.84), "soffit": (0.86, 0.85, 0.81)},
                      style={"wall": "siding", "age": 0.55, "under": (0.78, 0.68, 0.55), "fix_rows": []},
                      footprint=(9.2, 8.6)),
    "barn": Spec("barn", "Barn", "building", m_barn, (BN["W"], BN["D"], BN["EZ"], 5.9), atlas=2048,
                 maps=_no_roof(wall_maps(-7.2, 7.2, -0.6, BN["D"] + 0.6, 11.8)), ppm=36, tiles=_tiles_barn(),
                 pal={"trim": (0.86, 0.84, 0.78), "roof": (0.42, 0.39, 0.36), "soffit": (0.40, 0.30, 0.24)},
                 style={"wall": "render", "age": 0.5}, footprint=(BN["W"], BN["D"])),
    "grain_elevator": Spec("grain_elevator", "Grain Elevator", "landmark", m_grain_elevator, (11.4, 7.6, 17.0, 6.0),
                           atlas=2048, maps=wall_maps(-9.2, 6.6, -1.6, 8.2, 24.5), ppm=36,
                           tiles=[("silo_skin", 420, 600, concrete_tile((2 * PI * 1.9, 17.0), 61)),
                                  ("bin_skin", 256, 128, steel_tile((2 * PI * 1.2, 4.4), 62, rust=0.55, seams=0.8))],
                           pal={"roof": (0.52, 0.50, 0.47)},
                           style={"wall": "metal", "age": 0.6, "fix_rows": [18.0, 19.6, 21.2, 22.6]},
                           footprint=(14.0, 8.4)),
    "overlook_sign": Spec("overlook_sign", "Scenic View Sign", "sign", m_overlook_sign, (1.5, 0.2, 1.8, 0.0), atlas=1024,
                          maps={}, tiles=[("sign_face", 420, 300, sign_face_tile()),
                                          ("sign_back", 300, 200, sign_face_tile(back=True)),
                                          ("sign_post", 64, 512, wood_grain((0.50, 0.40, 0.30), (0.15, 1.72), 74, "v")),
                                          ("sign_rail", 448, 48, wood_grain((0.48, 0.38, 0.28), (1.4, 0.09), 75, "u", 3))],
                          footprint=(1.4, 0.15)),
}
