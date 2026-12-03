"""The route66 props and buildings, modelled from parts after their reference sheets (art/references/<name>_views.png).

    python tools/blender/build_all.py --kit route66 --only gas_station gas_pump      (with the bpy venv)

Importing this module registers an override for each model in SPECS: build_all then builds it here. The method is the
kick-off repository's buildings kit (bk_*.py; see r66_common.py): walls with their openings cut, recessed windows and
doors, trims, rails, posts, pipes and roofs as real geometry; colour in the vertex colours; one atlas per model with
weathering maps projected onto the walls and painted-metal, timber, glass and sign tiles.

Conventions while building (r66_common.build moves the result): metres, Z up, the street face looking along -Y, the
front wall's base at y = 0; the export centres the ground plan on the origin.
"""

from __future__ import annotations

import importlib
import math
import os

import numpy as np
from PIL import ImageDraw  # noqa: F401

import kit_lib as K
import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi


# ---------------------------------------------------------------- the gas pump (also four small ones at the station)
PUMP_RED = (0.66, 0.15, 0.12)
PUMP_CREAM = (0.90, 0.85, 0.72)
PUMP = dict(w=0.62, d=0.42, cr=0.09, z0=0.14, z1=1.44)


def _pump_globe(dr, w, h):
    dr.rectangle((0, 0, w, h), fill=(236, 228, 210))
    dr.rectangle((0, h * 0.40, w, h * 0.60), fill=(170, 40, 32))
    dr.rectangle((0, h * 0.42, w, h * 0.58), fill=(236, 228, 210))


def _pump_skin_meshy(U, V, w, h):
    """The body's wrap from the Meshy gas station's own pumps (meshy_swatches.py): its red paint all round, a
    pump's front photographed off the station over the front (the flat and half of each rounded corner) and a
    pump's back over the back, across the wrap's seam."""
    P = 2 * (PUMP["w"] + PUMP["d"]) - (8 - 2 * PI) * PUMP["cr"]
    sub = swatch_fill("red_paint", (P, 1.3))(U, V, w, h)
    hf = (PUMP["w"] / 2 - PUMP["cr"] + PUMP["cr"] * PI / 4) / P
    swatch_paste(sub, U, V, "pump_front", 0.5 - hf, 0.5 + hf, 0.0, 1.0)
    swatch_paste(sub, np.where(U < 0.5, U + 1.0, U), V, "pump_back", 1.0 - hf, 1.0 + hf, 0.0, 1.0)
    return sub


PUMP_TILES = [
    ("pump_skin", 512, 384, _pump_skin_meshy),
    ("pump_globe", 128, 64, weathered_tile(_pump_globe, (1.0, 0.33), 33, rust=0.05, chip=0.1, dirt=0.2, scratch=0.0,
                                            streak=0.2)),
]


def pump(B, x, y, s=1.0, base=True):
    """A 1950s gas pump standing at (x, y), facing -Y, s times full size (1.8 m to the top of its globe)."""
    P = PUMP
    w, d, cr, z0, z1 = P["w"] * s, P["d"] * s, P["cr"] * s, P["z0"] * s, P["z1"] * s

    def at(bm):
        return xform(bm, T(x, y, 0))
    if base:
        B.add(at(cbox2((-0.42 * s, -0.30 * s, 0.0), (0.42 * s, 0.30 * s, z0), 0.02 * s, "conc")))
    # the body: straight sides, then a rounded shoulder into a flat top
    rings = [(0.0, z0), (0.0, z1 - 0.1 * s)]
    for k in range(1, 5):
        a = (PI / 2) * k / 4
        rings.append((0.1 * s * (1 - math.cos(a)), z1 - 0.1 * s + 0.1 * s * math.sin(a)))
    body = rrect_loft(rings, w, d, cr, "redp", "pump_skin", z0, z1)
    B.add(at(body))
    B.add(at(cbox2((-w / 2 - 0.01 * s, -d / 2 - 0.01 * s, z0), (w / 2 + 0.01 * s, d / 2 + 0.01 * s, z0 + 0.05 * s), 0.01 * s, "redp")))
    # (the dials, panel and weathering are the Meshy station pump's, in the skin)
    # the globe on its neck
    B.add(at(cap_lathe([(0.05 * s, z1), (0.06 * s, z1 + 0.03 * s), (0.045 * s, z1 + 0.07 * s), (0.0, z1 + 0.075 * s)], 10,
                       "chromer")))
    gz = z1 + 0.07 * s + 0.15 * s
    gl = sphere(0.16 * s, 14, 8)
    xform(gl, T(0, 0, gz))
    cyl_uv(gl, "pump_globe", 0, 0, gz - 0.16 * s, gz + 0.16 * s)
    B.add(at(gl))
    B.add(at(cap_lathe([(0.05 * s, gz + 0.15 * s), (0.04 * s, gz + 0.19 * s), (0.0, gz + 0.2 * s)], 8, "chromer")))
    # the hose: from the nozzle in its holster on the right side, down in a loop and back into the pump
    hx = w / 2
    B.add(at(cbox2((hx - 0.01 * s, -0.06 * s, 1.08 * s), (hx + 0.05 * s, 0.06 * s, 1.24 * s), 0.01 * s, "steeld")))
    noz = [(hx + 0.07 * s, 0.0, 1.18 * s), (hx + 0.09 * s, 0.0, 1.05 * s)]
    B.add(at(tube(noz, 0.03 * s, "chromer", 6)))
    B.add(at(tube([(hx + 0.035 * s, 0.0, 1.22 * s), (hx + 0.12 * s, 0.0, 1.3 * s), (hx + 0.13 * s, 0.0, 1.22 * s)], 0.012 * s,
                  "chromer", 5)))
    path = [(hx + 0.09 * s, 0.0, 1.03 * s), (hx + 0.12 * s, 0.0, 0.85 * s), (hx + 0.14 * s, 0.0, 0.6 * s),
            (hx + 0.13 * s, 0.0, 0.42 * s), (hx + 0.08 * s, 0.0, 0.36 * s), (hx + 0.03 * s, 0.0, 0.42 * s), (hx - 0.01 * s, 0.0, 0.5 * s)]
    B.add(at(tube(path, 0.022 * s, "rubber2", 7)))
    return gz + 0.2 * s


def m_gas_pump(B):
    pump(B, 0.0, 0.0)


# ---------------------------------------------------------------- the gas station
def m_gas_station(B):
    """A 1950s roadside filling station after the sheet: a cream rendered office and service bay with a red band
    under its coping and a red base, a big multi-pane window, a door with a lamp over it, a roll-up bay door; a flat
    canopy on four slim posts over a pump island with two pumps; a turbine vent and an air-conditioning box on the
    roof; small windows round the sides and back."""
    D = B.D
    bx0, bx1 = -0.9, 6.1          # the building
    H = 3.35                      # top of the walls (the coping sits on it)
    cx0, cx1 = -6.1, bx0          # the canopy
    F = WF((0, 0, 0), (1, 0, 0), "front")
    Rt = WF((bx1, 0, 0), (0, 1, 0), "right")
    Bk = WF((0, D, 0), (-1, 0, 0), "back")
    Lf = WF((bx0, 0, 0), (0, -1, 0), "left")
    win = (0.15, 2.05, 0.95, 2.35)
    door_o = (2.45, 3.35, 0.12, 2.3)
    bay = (3.75, 5.85, 0.12, 2.75)
    wall(B, F, bx0, bx1, H, [win, door_o, bay])
    wall(B, Rt, 0, D, H, [(2.4, 3.6, 1.0, 2.1)])
    wall(B, Bk, -bx1, -bx0, H, [(-5.4, -4.6, 1.75, 2.25), (-3.4, -2.6, 1.75, 2.25), (-1.4, -0.6, 1.75, 2.25)])
    wall(B, Lf, -D, 0, H, [(-4.2, -3.0, 1.0, 2.1)])
    window(B, F, *win, cols=4, rows=3, glass="glass3", depth=0.14, fw=0.07, frame="cream", sill="cream", head=None)
    door(B, F, *door_o, mat="teal", glass=0.45, panels=((1, 1),), casing=False, lining="cream")
    window(B, Rt, 2.4, 3.6, 1.0, 2.1, cols=3, rows=2, glass="glass0", frame="cream", sill="cream", head=None)
    window(B, Lf, -4.2, -3.0, 1.0, 2.1, cols=3, rows=2, glass="glass2", frame="cream", sill="cream", head=None)
    for u in (-5.4, -3.4, -1.4):
        window(B, Bk, u, u + 0.8, 1.75, 2.25, cols=3, rows=1, glass="glass0", frame="cream", sill="cream", head=None, fw=0.05)
    # the roll-up bay door: horizontal slats, a row of small windows, a lock bar at the bottom
    ua, ub, va, vb = bay
    mb = MB()
    reveal(mb, ua, ub, va, vb, 0.18, bottom=False)
    put(B, F, mb.bm())
    rd = F.off(-0.12)
    n = 13
    for k in range(n):
        z0 = va + (vb - va) * k / n
        z1 = va + (vb - va) * (k + 1) / n
        if k == 8:
            for j in range(5):
                xa = ua + 0.12 + j * (ub - ua - 0.24) / 5
                xb = xa + (ub - ua - 0.24) / 5
                gm = MB()
                gm.face([(xa + 0.03, z0 + 0.03, 0.01), (xb - 0.03, z0 + 0.03, 0.01), (xb - 0.03, z1 - 0.03, 0.01),
                         (xa + 0.03, z1 - 0.03, 0.01)], "glass", (0, 0, 1), 1.0, glass_uv((xa, z0, xb, z1), "glass2"))
                put(B, rd, gm.bm())
            put(B, rd, box((ua, z0, -0.01), (ub, z1, 0.0), "chromeg", skip=("-z",)))
            continue
        put(B, rd, fbox((ua, z0, 0), (ub, z1 - 0.012, 0.03), 0.01, "chromeg"))
    put(B, rd, fbox((ua + 0.3, va + 0.25, 0.03), (ub - 0.3, va + 0.32, 0.06), 0.01, "steeld"))
    B.feat("front", "ao", a0=ua, a1=ub, b=vb, length=0.3, k=0.5)
    # bands: red under the coping, red at the base, a cream lip between the red band and the wall
    for wf, a, b in ((F, bx0 - 0.03, bx1 + 0.03), (Rt, -0.03, D + 0.03), (Bk, -bx1 - 0.03, -bx0 + 0.03), (Lf, -D - 0.03, 0.03)):
        put(B, wf, fbox((a, H - 0.62, 0.0), (b, H, 0.08), 0.015, "red"))
        put(B, wf, fbox((a, H - 0.7, 0.0), (b, H - 0.62, 0.11), 0.02, "cream"))
        put(B, wf, fbox((a, 0.0, 0.0), (b, 0.42, 0.05), 0.01, "red"))
        B.feat(wf.mp, "rustline", a0=-50, a1=50, b=H - 0.7, length=1.1, k=0.9)
    # coping and the flat roof
    path = [(bx0, 0.0), (bx1, 0.0), (bx1, D), (bx0, D)]
    B.add(box((bx0 + 0.2, 0.2, H - 0.12), (bx1 - 0.2, D - 0.2, H - 0.02), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
    B.feat("roof", "flat", x0=bx0 + 0.2, x1=bx1 - 0.2, y0=0.2, y1=D - 0.2)
    B.add(band(path, [(-0.22, H), (-0.22, H - 0.1)], "cream", closed=True), shade=0.85)
    coping(B, path, H, mat="cream", inner=0.24, out=0.1, h=0.12)
    # the lamp over the door, a light over the window
    gooseneck(B, F, (door_o[0] + door_o[1]) / 2, 2.75, reach=0.45, rise=0.25, mat="steeld", shade_mat="steel")
    # roof: a turbine vent and an AC box
    tv = 2.4
    B.add(xform(cap_lathe([(0.12, H), (0.12, H + 0.25), (0.0, H + 0.25)], 10, "steel"), T(tv, D * 0.45, 0)))
    tb = sphere(0.22, 12, 7, "steel")
    xform(tb, T(tv, D * 0.45, H + 0.42))
    B.add(tb)
    ac = cbox2((3.3, D * 0.4, H), (4.1, D * 0.4 + 0.6, H + 0.62), 0.02, "greyw")
    B.add(ac)
    grille = box((3.36, D * 0.4 - 0.005, H + 0.08), (4.04, D * 0.4, H + 0.56), "tex", skip=("+y",))
    plane_uv(grille, "ac", 0, 2, (3.36, H + 0.08), (4.04, H + 0.56))
    B.add(grille)
    # meter boxes and a pipe on the right wall, a downpipe at the back corner
    meter_box(B, Rt, 0.9, 1.3, mat="greyw")
    meter_box(B, Rt, 1.35, 1.4, w=0.28, h=0.36, mat="greyw")
    downpipe(B, [(bx1 + 0.08, D - 0.15, H - 0.1), (bx1 + 0.08, D - 0.15, 0.25), (bx1 + 0.2, D - 0.15, 0.08)],
             brackets=[(bx1 + 0.08, D - 0.15, z) for z in (0.9, 2.2)])
    # the canopy: a deep slab with a red fascia band and a cream lip, lights under it, on four slim posts
    cz0, cz1 = 3.55, 4.25
    y0, y1 = -0.35, D - 0.6
    B.add(cbox2((cx0, y0, cz0 + 0.08), (cx1 + 0.02, y1, cz1), 0.03, "red"))
    B.add(cbox2((cx0 - 0.05, y0 - 0.05, cz0), (cx1 + 0.02, y1 + 0.05, cz0 + 0.12), 0.03, "cream"))
    B.add(cbox2((cx0 + 0.05, y0 + 0.05, cz1 - 0.02), (cx1, y1 - 0.05, cz1 + 0.06), 0.02, "creamroof"))
    under = box((cx0 + 0.05, y0 + 0.05, cz0 - 0.005), (cx1, y1 - 0.05, cz0), "soffit", skip=("+z", "-x", "+x", "-y", "+y"))
    B.add(under)
    for lx in (cx0 + 1.1, (cx0 + cx1) / 2, cx1 - 1.1):
        for ly in (y0 + 1.2, y1 - 1.2):
            B.add(xform(cap_lathe([(0.17, cz0), (0.15, cz0 - 0.05), (0.0, cz0 - 0.06)], 10, "lampw"), T(lx, ly, 0)))
    for px, py in ((cx0 + 0.35, y0 + 0.4), (cx0 + 0.35, y1 - 0.4), (cx1 - 0.45, y0 + 0.4), (cx1 - 0.45, y1 - 0.4)):
        post(B, px, py, 0.15, cz0, 0.075, "creamp2")
        B.add(tube([(px, py, 0.15), (px, py, 0.85)], 0.085, "redp", 8))
        B.add(cbox2((px - 0.14, py - 0.14, 0.0), (px + 0.14, py + 0.14, 0.17), 0.02, "conc"))
    # the pump island and its two pumps
    B.add(cbox2((cx0 + 0.7, 0.9, 0.0), (cx1 - 0.7, 2.4, 0.15), 0.03, "conc"))
    for x in (cx0 + 1.9, cx1 - 1.9):
        pump(B, x, 1.65, s=1.0, base=True)
    # the forecourt slab under it all
    B.add(cbox2((cx0 - 0.1, -0.7, -0.02), (bx1 + 0.1, D + 0.1, 0.06), 0.02, "conc"))
    for wf in (F, Rt, Bk, Lf):
        B.feat(wf.mp, "ao", a0=-50, a1=50, b=H - 0.7, length=0.35, k=0.4)


# ---------------------------------------------------------------- the diner
for _k, _v in {"chromeroof": (0, (0.64, 0.65, 0.67), "roof", 0.0), "chromed": (0, (0.63, 0.64, 0.66), "grime", 0.0),
               "creamroof": (0, (0.88, 0.84, 0.74), "roof", 0.0),
               "reddin": (0, (0.58, 0.15, 0.13), "grime", 0.0)}.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1


def ring_pts(w, d, cr, cx=0.0, cy=0.0, inset=0.0, nc=6):
    pts, us, P = rrect_ring(w, d, cr, nc, inset)
    return [(x + cx, y + cy) for x, y in pts], us, P


def rr_stack(w, d, cr, rings, mats, cx=0.0, cy=0.0, nc=6, cap=None):
    """A stack of rounded-rectangle rings [(inset, z)], bottom to top; the faces between ring k and k+1 take
    mats[k]; cap: the top's material (None for open)."""
    mb = MB()
    loops = [ring_pts(w, d, cr, cx, cy, ins, nc)[0] for ins, _ in rings]
    for k in range(len(rings) - 1):
        z0, z1 = rings[k][1], rings[k + 1][1]
        A, Bq = loops[k], loops[k + 1]
        for i in range(len(A) - 1):
            mx, my = (A[i][0] + A[i + 1][0]) / 2 - cx, (A[i][1] + A[i + 1][1]) / 2 - cy
            mb.face([(A[i][0], A[i][1], z0), (A[i + 1][0], A[i + 1][1], z0), (Bq[i + 1][0], Bq[i + 1][1], z1),
                     (Bq[i][0], Bq[i][1], z1)], mats[k], (mx, my, 0.3 if rings[k + 1][0] > rings[k][0] + 0.05 else 0.0))
    if cap:
        mb.face([(x, y, rings[-1][1]) for x, y in loops[-1][:-1]], cap, (0, 0, 1))
    return mb.bm()


def perimeter(w, d, cr, cx, cy, inset, nc=6):
    """The ring's points with their running arc length (m)."""
    pts, us, P = ring_pts(w, d, cr, cx, cy, inset, nc)
    return pts, [u * P for u in us], P


def at_s(pts, ss, s):
    for (a, sa), (b, sb) in zip(zip(pts[:-1], ss[:-1]), zip(pts[1:], ss[1:])):
        if sa - 1e-9 <= s <= sb + 1e-9:
            t = (s - sa) / max(sb - sa, 1e-9)
            return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
    return pts[-1]


def panes(B, w, d, cr, cx, cy, inset, z0, z1, pane, region, keep=lambda x, y: True, nc=6, mull="chromer",
          transom=0.78):
    """A band of glazing round a rounded plan: panes about `pane` metres wide (the corners curved), each mapped to
    the region, chrome mullions between them and a transom bar."""
    pts, ss, P = perimeter(w, d, cr, cx, cy, inset, nc)
    n = max(4, int(round(P / pane)))
    cuts = [P * k / n for k in range(n + 1)]
    mb = MB()
    for a, b in zip(cuts[:-1], cuts[1:]):
        mid = at_s(pts, ss, (a + b) / 2)
        if not keep(*mid):
            continue
        inner = [s for s in ss if a < s < b]
        chain = [a] + inner + [b]
        for sa, sb in zip(chain[:-1], chain[1:]):
            pa, pb = at_s(pts, ss, sa), at_s(pts, ss, sb)
            ua, ub = (sa - a) / (b - a), (sb - a) / (b - a)
            nx, ny = pb[1] - pa[1], -(pb[0] - pa[0])
            quad = [(pa[0], pa[1], z0), (pb[0], pb[1], z0), (pb[0], pb[1], z1), (pa[0], pa[1], z1)]
            uvs = {(round(pa[0], 5), round(pa[1], 5), round(z0, 5)): (ua, 0), (round(pb[0], 5), round(pb[1], 5), round(z0, 5)): (ub, 0),
                   (round(pb[0], 5), round(pb[1], 5), round(z1, 5)): (ub, 1), (round(pa[0], 5), round(pa[1], 5), round(z1, 5)): (ua, 1)}
            mb.face(quad, "glass", (nx, ny, 0), 1.0,
                    lambda co, q=uvs: reg_uv(region, *q.get((round(co.x, 5), round(co.y, 5), round(co.z, 5)), (0.5, 0.5)), 0.01))
        for s in (a, b):
            p = at_s(pts, ss, s)
            B.add(tube([(p[0], p[1], z0), (p[0], p[1], z1)], 0.045, mull, 4))
    B.add(mb.bm())
    # the transom bar and the window head/sill rails, all round
    path = pts[:-1]
    zt = z0 + (z1 - z0) * transom
    B.add(band(path, [(-0.02, zt - 0.03), (0.035, zt - 0.03), (0.035, zt + 0.03), (-0.02, zt + 0.03)], mull, closed=True))


def _diner_glass(dr, w, h):
    """The view in through the diner's windows: a warm dim room, red booths along the bottom with a table top, a
    pendant lamp glowing high up, the far windows pale, and the sky's sheen on the glass."""
    dr.rectangle((0, 0, w, h), fill=(58, 46, 38))
    for k in range(12):
        c = int(58 + k * 4)
        dr.rectangle((0, h * k / 24, w, h * (k + 1) / 24), fill=(c, int(c * 0.82), int(c * 0.66)))
    dr.rectangle((w * 0.08, h * 0.30, w * 0.92, h * 0.55), fill=(150, 150, 140))           # far windows
    for x in (0.33, 0.66):
        dr.rectangle((w * (x - 0.01), h * 0.30, w * (x + 0.01), h * 0.55), fill=(70, 60, 52))
    dr.rectangle((0, h * 0.80, w, h * 0.84), fill=(150, 140, 124))                         # table top
    dr.rectangle((0, h * 0.84, w, h), fill=(84, 30, 26))                                   # booths
    for x in (0.0, 0.5, 1.0):
        dr.rounded_rectangle((w * (x - 0.2), h * 0.72, w * (x + 0.2), h * 0.84), radius=int(h * 0.03), fill=(96, 34, 28))
    dr.line((w * 0.5, 0, w * 0.5, h * 0.12), fill=(30, 26, 22), width=max(1, int(w * 0.01)))
    dr.polygon([(w * 0.42, h * 0.2), (w * 0.58, h * 0.2), (w * 0.53, h * 0.12), (w * 0.47, h * 0.12)], fill=(236, 186, 92))
    dr.ellipse((w * 0.44, h * 0.18, w * 0.56, h * 0.24), fill=(255, 232, 160))
    for k in range(8):                                                                     # sheen
        dr.line((w * (0.55 + k * 0.03), 0, w * (0.15 + k * 0.03), h), fill=(150, 160, 170), width=max(1, int(w * 0.006)))


def _flutes(dr, w, h):
    """Vertical flutes on stainless trim (absolute colour)."""
    n = 40
    for k in range(n):
        x0, x1 = w * k / n, w * (k + 1) / n
        dr.rectangle((x0, 0, x1, h), fill=(196, 198, 200))
        dr.rectangle((x0, 0, x0 + (x1 - x0) * 0.25, h), fill=(130, 132, 136))
        dr.rectangle((x1 - (x1 - x0) * 0.2, 0, x1, h), fill=(228, 230, 232))


DINER_TILES = [
    ("diner_glass", 256, 256, weathered_tile(_diner_glass, (1.5, 1.6), 41, rust=0.0, chip=0.0, dirt=0.3, scratch=0.05,
                                              streak=0.15)),
    ("diner_flute", 512, 256, weathered_tile(_flutes, (6.0, 3.0), 42, rust=0.3, chip=0.1, dirt=0.5, scratch=0.1,
                                              streak=0.5, edge=0.2)),
]


def m_diner(B):
    """A streamlined stainless dining car after the sheet: a rounded plan, a concrete base, red and stainless
    stripes below a long band of windows (booths and pendant lamps inside), a chrome band, a rounded loaf roof with
    seams, a red monitor on top and mushroom vents; the vestibule in the middle of the front with fluted sides,
    double glass doors, its own rounded roof, steps and rusty handrails; a cream rendered kitchen annex across the
    back with small windows, doors, lamps, pipes and roof plant."""
    w, d, cr = 16.6, 7.4, 1.7
    cy = d / 2
    zb, zw0, zw1, zr = 0.62, 2.0, 3.85, 4.22
    # base and the striped lower body
    B.add(rr_stack(w - 0.1, d - 0.1, cr - 0.05, [(0.0, 0.0), (0.0, zb)], ["concg"], 0, cy))
    st = [(0.0, zb), (0.0, 0.78), (0.03, 0.80), (0.03, 0.98), (0.0, 1.0), (0.0, 1.1), (0.03, 1.12), (0.03, 1.3),
          (0.0, 1.32), (0.0, 1.42), (0.03, 1.44), (0.03, 1.62), (0.0, 1.64), (-0.04, 1.8), (-0.06, 1.95), (0.02, zw0)]
    mats = ["chromed", "chromed", "reddin", "chromed", "chromed", "chromed", "reddin", "chromed", "chromed", "chromed",
            "reddin", "chromed", "chromed", "chromed", "chromed"]
    B.add(rr_stack(w, d, cr, st, mats, 0, cy))
    # the window band
    keep = (lambda x, y: not (abs(x) < 2.15 and y < 1.0))
    panes(B, w, d, cr, 0, cy, 0.06, zw0, zw1, 1.55, "diner_glass", keep)
    B.add(rr_stack(w, d, cr, [(0.08, zw0), (0.08, zw1)], ["darkin"], 0, cy))     # (behind the glass: never seen bare)
    # the band over the windows and the roof
    up = [(0.02, zw1), (-0.03, zw1 + 0.05), (-0.03, 3.98), (0.0, 4.0), (0.0, 4.07), (-0.03, 4.09), (-0.03, zr)]
    B.add(rr_stack(w, d, cr, up, ["chromed", "chromed", "chromed", "reddin", "chromed", "chromed"], 0, cy))
    roof = [(-0.03, zr), (0.12, zr + 0.3), (0.38, zr + 0.6), (0.78, zr + 0.82), (1.25, zr + 0.94), (1.65, zr + 0.98)]
    B.add(rr_stack(w, d, cr, roof, ["chromeroof"] * 5, 0, cy, cap="chromeroof"))
    for x in np.arange(-w / 2 + cr + 0.2, w / 2 - cr, 1.8):          # roof seams over the barrel
        for side in (-1, 1):
            path = [(float(x), cy + side * (d / 2 - ins) + side * 0.01, z + 0.01) for ins, z in roof]
            B.add(tube(path, 0.02, "chromer", 4, caps=False))
    B.feat("roof", "flat", x0=-w / 2, x1=w / 2, y0=0, y1=d)
    # the red monitor and the vents
    B.add(cbox2((-2.9, cy - 1.0, zr + 0.9), (2.9, cy + 1.0, zr + 1.3), 0.05, "redp"))
    B.add(cbox2((-2.95, cy - 1.05, zr + 0.86), (2.95, cy + 1.05, zr + 0.94), 0.02, "steel"))
    for vx in (-5.6, 5.6):
        B.add(xform(cap_lathe([(0.2, 0.0), (0.2, 0.32), (0.34, 0.34), (0.36, 0.42), (0.26, 0.55), (0.0, 0.6)], 12, "steel"),
                    T(vx, cy, zr + 0.9)))
    # the vestibule: fluted sides, a dome roof, double glass doors
    vw, vd, vcr, vy = 4.1, 2.6, 0.9, 0.1
    B.add(rr_stack(vw, vd, vcr, [(0.0, 0.0), (0.0, zb)], ["concg"], 0, vy))
    fl = rr_stack(vw, vd, vcr, [(0.0, zb), (0.0, zw1 + 0.15)], ["tex"], 0, vy)
    cyl_uv(fl, "diner_flute", 0, vy, zb, zw1 + 0.15)
    B.add(fl)
    vroof = [(-0.05, zw1 + 0.15), (-0.05, 4.3), (0.1, 4.6), (0.35, 4.88), (0.7, 5.05), (1.0, 5.1)]
    B.add(rr_stack(vw, vd, vcr, vroof, ["chromed", "chromeroof", "chromeroof", "chromeroof", "chromeroof"], 0, vy,
                   cap="chromeroof"))
    B.add(rr_stack(vw + 0.06, vd + 0.06, vcr + 0.03, [(0.0, 4.0), (0.0, 4.1)], ["reddin"], 0, vy))
    fy = vy - vd / 2 - 0.02
    F = WF((0, fy, 0), (1, 0, 0), "front")
    mb = MB()
    for x0, x1 in ((-0.85, 0.0), (0.0, 0.85)):
        mb.face([(x0 + 0.08, zb + 0.08, 0.0), (x1 - 0.08, zb + 0.08, 0.0), (x1 - 0.08, 3.05, 0.0), (x0 + 0.08, 3.05, 0.0)],
                "glass", (0, 0, 1), 1.0, glass_uv((x0, zb, x1, 3.1), "diner_glass"))
    put(B, F, mb.bm())
    for a, b, c, dd in ((-0.95, -0.85, zb, 3.15), (0.85, 0.95, zb, 3.15), (-0.06, 0.06, zb, 3.15), (-0.95, 0.95, 3.05, 3.15),
                        (-0.95, 0.95, zb, zb + 0.1), (-0.95, 0.95, 1.2, 1.26)):
        put(B, F, fbox((a, c, -0.02), (b, dd, 0.05), 0.01, "chromer"))
    for x in (-0.25, 0.25):
        put(B, F, tube([(x, 1.15, 0.07), (x, 1.75, 0.07)], 0.018, "chromer", 5))
    for x0, x1 in ((-1.9, -1.15), (1.15, 1.9)):                        # side lights beside the doors
        gm = MB()
        gm.face([(x0, zw0, 0.0), (x1, zw0, 0.0), (x1, zw1, 0.0), (x0, zw1, 0.0)], "glass", (0, 0, 1), 1.0,
                glass_uv((x0, zw0, x1, zw1), "diner_glass"))
        put(B, F, gm.bm())
        for xx in (x0, x1):
            put(B, F, fbox((xx - 0.04, zw0, 0.0), (xx + 0.04, zw1, 0.05), 0.01, "chromer"))
    lantern(B, F, 0.0, 3.5, out=0.15, mat="chromer", glow="bulb")
    # steps and handrails
    for k, (hh, out) in enumerate(((zb, 0.0), (zb * 0.66, 0.38), (zb * 0.33, 0.76))):
        B.add(cbox2((-1.75 - 0.1 * k, fy - 0.38 - out, 0.0), (1.75 + 0.1 * k, fy + 0.05 - out, hh), 0.02, "concg"))
    for sx in (-1, 1):
        x = sx * 1.6
        rail = [(x, fy - 1.35, 0.95), (x, fy - 1.15, 0.95), (x, fy - 0.15, zb + 0.95), (x, fy + 0.05, zb + 0.95)]
        B.add(tube(rail, 0.025, "rust", 6))
        for p in (rail[1], rail[2]):
            B.add(tube([(p[0], p[1], p[2]), (p[0], p[1], p[2] - 0.95)], 0.022, "rust", 6))
    # the kitchen annex across the back
    ax0, ax1, ay0, ay1, ah = -6.5, 6.5, d - 0.6, d + 4.0, 4.25
    Bk = WF((0, ay1, 0), (-1, 0, 0), "back")
    Rt = WF((ax1, 0, 0), (0, 1, 0), "right")
    Lf = WF((ax0, 0, 0), (0, -1, 0), "left")
    bw = [(-1.0, 0.0, 1.55, 2.25), (-3.2, -2.2, 1.55, 2.25), (-5.4, -4.4, 1.55, 2.25)]
    bdoor = (4.0, 5.0, 0.0, 2.2)
    wall(B, Bk, -ax1, -ax0, ah, bw + [(-bdoor[1], -bdoor[0], 0.0, 2.2)])
    for u0, u1, v0, v1 in bw:
        window(B, Bk, u0, u1, v0, v1, cols=2, rows=2, glass="glass2", frame="steeld", sill="trim", head=None, fw=0.06)
    door(B, Bk, -bdoor[1], -bdoor[0], 0.0, 2.2, mat="greyw", panels=((1, 2),), casing=False, lining="steeld")
    gooseneck(B, Bk, -4.5, 2.6, reach=0.35, rise=0.2, mat="rust", shade_mat="rust")
    wall(B, Rt, ay0, ay1, ah, [(ay0 + 1.6, ay0 + 2.5, 0.0, 2.2)])
    door(B, Rt, ay0 + 1.6, ay0 + 2.5, 0.0, 2.2, mat="greyw", panels=((1, 2),), casing=False, lining="steeld", name="Door.Side")
    gooseneck(B, Rt, ay0 + 2.05, 2.6, reach=0.35, rise=0.2, mat="rust", shade_mat="rust")
    wall(B, Lf, -ay1, -ay0, ah, [(-ay1 + 1.6, -ay1 + 2.3, 1.5, 2.2)])
    window(B, Lf, -ay1 + 1.6, -ay1 + 2.3, 1.5, 2.2, cols=2, rows=2, glass="glass0", frame="steeld", sill="trim", head=None,
           fw=0.05)
    path = [(ax0, ay0), (ax1, ay0), (ax1, ay1), (ax0, ay1)]
    B.add(box((ax0 + 0.2, ay0 + 0.2, ah - 0.1), (ax1 - 0.2, ay1 - 0.2, ah + 0.01), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
    B.add(band(path, [(-0.2, ah + 0.25), (-0.2, ah)], "wallw", closed=True), shade=0.85)
    coping(B, path, ah + 0.25, mat="concg", inner=0.22, out=0.08, h=0.12)
    for wf, u0, u1 in ((Bk, -ax1, -ax0), (Rt, ay0, ay1), (Lf, -ay1, -ay0)):
        B.feat(wf.mp, "top", b=ah + 0.2, k=1.0)
        put(B, wf, fbox((u0 - 0.02, 0.0, 0.0), (u1 + 0.02, 0.3, 0.04), 0.01, "concg"))
    # pipes, boxes and roof plant
    for x in (3.2, 3.32):
        B.add(tube([(x, ay1 + 0.08, ah + 0.1), (x, ay1 + 0.08, 0.25)], 0.035, "steel", 6))
    B.add(tube([(-2.0, ay1 + 0.07, ah - 0.3), (-2.0, ay1 + 0.07, 0.3)], 0.03, "rust", 6))
    meter_box(B, Bk, -2.5, 1.3, mat="greyw")
    meter_box(B, Rt, ay0 + 3.2, 1.3, mat="greyw")
    B.add(tube([(ax1 + 0.07, ay0 + 0.6, ah - 0.2), (ax1 + 0.07, ay0 + 0.6, 0.3)], 0.03, "rust", 6))
    B.add(tube([(ax1 + 0.07, ay0 + 0.75, ah - 0.2), (ax1 + 0.07, ay0 + 0.75, 0.3)], 0.03, "rust", 6))
    acx = 1.5
    B.add(cbox2((acx - 0.55, ay0 + 1.2, ah), (acx + 0.55, ay0 + 2.2, ah + 0.8), 0.02, "greyw"))
    g2 = box((acx - 0.5, ay0 + 1.19, ah + 0.08), (acx + 0.5, ay0 + 1.195, ah + 0.72), "tex", skip=("+y",))
    plane_uv(g2, "louvre", 0, 2, (acx - 0.5, ah + 0.08), (acx + 0.5, ah + 0.72))
    B.add(g2)
    B.add(xform(cap_lathe([(0.2, 0.0), (0.2, 1.2), (0.3, 1.25), (0.3, 1.45), (0.0, 1.5)], 10, "steel"), T(-3.8, ay0 + 2.0, ah)))
    B.add(xform(cap_lathe([(0.16, 0.0), (0.16, 0.3), (0.28, 0.32), (0.3, 0.4), (0.2, 0.5), (0.0, 0.54)], 10, "steel"),
                T(4.6, ay0 + 2.4, ah)))
    B.feat("back", "ao", a0=-50, a1=50, b=ah, length=0.4, k=0.4)


# ---------------------------------------------------------------- the diner's sign
def disc_y(prof, n, mats, x, y, z):
    """A lathe about the Y axis (its local +Z profile axis turned to face -Y), centred at (x, y, z)."""
    bm = lathe(prof, n, mats, phase=0.0)[0]
    return xform(bm, T(x, y, z) @ R(PI / 2, "X"))


def pipe(B, path, r, region, sides=8):
    """A pipe whose wrapped skin comes from region (u round it, v along it)."""
    bm = tube(path, r, "tex", sides)
    L_ = sum((Vector(b) - Vector(a)).length for a, b in zip(path[:-1], path[1:]))
    lu = L(bm)[3]
    p0 = Vector(path[0])
    d = (Vector(path[-1]) - p0).normalized()
    for f in bm.faces:
        cen = f.calc_center_median()
        for lp in f.loops:
            co = lp.vert.co
            t = (co - p0).dot(d) / max(L_, 1e-4)
            rel = (co - p0) - d * (co - p0).dot(d)
            ang = (math.atan2(rel.y, rel.x if abs(d.z) > 0.5 else rel.z) / (2 * PI)) % 1.0
            lp[lu].uv = reg_uv(region, ang, t)
        us = [lp[lu].uv[0] for lp in f.loops]
        if max(us) - min(us) > 0.5 * (REG[region][2] - REG[region][0]):
            for lp in f.loops:
                if lp[lu].uv[0] < (REG[region][0] + REG[region][2]) / 2:
                    lp[lu].uv = (REG[region][2] - 1e-4, lp[lu].uv[1])
        _ = cen
    B.add(bm)


def swatch_mats(bm, mapping):
    """Faces of the named materials take a swatch tile instead (box-projected at real scale): {mat: (region, size)}."""
    lm = L(bm)[0]
    for mat, (region, size) in mapping.items():
        fs = [f for f in bm.faces if f[lm] == G.MID[mat]]
        if fs:
            box_uv_m(bm, region, size, fs)
            setmat(bm, "tex", fs)
    return bm


SIGN_SW = {"redp": ("sign_red", (3.0, 3.0)), "teal": ("sign_teal", (2.0, 2.0)), "creamp2": ("sign_face", (2.0, 2.0))}
SIGN_TILES = [
    # paint and plaster photographed off the Meshy diner's neighbours: the gas station's red band and cream render,
    # the motel's teal doors (meshy_swatches.py)
    ("sign_face", 384, 384, swatch_fill("cream_plaster", (2.0, 2.0))),
    ("sign_red", 384, 384, swatch_fill("red_paint", (3.0, 3.0))),
    ("sign_teal", 192, 192, swatch_fill("teal_paint", (2.0, 2.0), tint=(0.36, 0.55, 0.52))),
    ("pipe_skin", 128, 512, skin((0.55, 0.55, 0.54), (0.45, 5.0), 52, rust=0.7, chip=0.2, dirt=0.3, scratch=0.1,
                                 streak=0.6, periodic=True)),
]


def m_diner_sign(B):
    """The diner's pole sign after the sheet: a round red sign ringed with bulbs, a teal inner ring and a faded cream
    face, streamlined teal wings either side, a framed board below, on two rusty pipe posts with base plates; the back
    shows the red backs, the rails clamped to the posts."""
    px, py = 0.87, 0.2
    cz, R0 = 4.4, 0.95
    for sx in (-1, 1):
        pipe(B, [(sx * px, py, 0.05), (sx * px, py, 5.15)], 0.065, "pipe_skin")
        B.add(xform(cap_lathe([(0.17, 0.0), (0.17, 0.04), (0.09, 0.06), (0.0, 0.06)], 12, "rust"), T(sx * px, py, 0.0)))
        B.add(xform(cap_lathe([(0.075, 0.0), (0.08, 0.03), (0.0, 0.04)], 8, "rust"), T(sx * px, py, 5.15)))
    # the round sign: red rim, a teal ring, the cream face set in, bulbs round the rim
    prof = [(0.0, -0.13), (R0, -0.13), (R0, 0.11), (0.8, 0.11), (0.8, 0.085), (0.74, 0.085), (0.74, 0.065), (0.0, 0.065)]
    disc = disc_y(prof, 36, ["redp", "redp", "redp", "redp", "teal", "teal", "tex"], 0.0, 0.0, cz)
    face = [f for f in disc.faces if f.normal.y < -0.9 and (f.calc_center_median() - Vector((0, 0, cz))).length < 0.74]
    plane_uv(disc, "sign_face", 0, 2, (-0.74, cz - 0.74), (0.74, cz + 0.74), faces=face)
    B.add(swatch_mats(disc, SIGN_SW))
    for k in range(22):
        a = 2 * PI * (k + 0.5) / 22
        b = sphere(0.05, 8, 4, "bulb")
        B.add(xform(b, T(0.875 * math.cos(a), -0.14, cz + 0.875 * math.sin(a))))
    # the wings: three stacked streamlined bars a side, cream along their tops
    for sx in (-1, 1):
        for k, (zc, tip) in enumerate(((cz + 0.32, 1.85), (cz + 0.12, 1.74), (cz - 0.08, 1.6))):
            x0, x1 = sorted((sx * 0.7, sx * tip))
            B.add(swatch_mats(cbox2((x0, -0.06, zc - 0.08), (x1, 0.12, zc + 0.08), 0.04, "teal"), SIGN_SW))
            B.add(swatch_mats(cbox2((x0, -0.07, zc + 0.05), (x1 - 0.02 * sx if sx > 0 else x1, 0.13, zc + 0.09), 0.015,
                                    "creamp2"), SIGN_SW))
        B.add(swatch_mats(cbox2((min(sx * 0.7, sx * 1.0), -0.07, cz - 0.2), (max(sx * 0.7, sx * 1.0), 0.13, cz + 0.42), 0.03,
                                "redp"), SIGN_SW))
    # the board below
    bw, bh, bz = 2.54, 0.72, 2.9
    out = [(x, z) for x, z in rrect_ring(bw, bh, 0.1, 4)[0][:-1]]
    frame_ = extrude_poly(out, 0.26, "redp")
    xform(frame_, T(0, 0.13, bz) @ R(PI / 2, "X"))
    B.add(swatch_mats(frame_, SIGN_SW))
    inner = [(x, z) for x, z in rrect_ring(bw - 0.18, bh - 0.18, 0.06, 4)[0][:-1]]
    pnl = extrude_poly(inner, 0.02, "tex", side_mat="redp")
    xform(pnl, T(0, -0.13, bz) @ R(PI / 2, "X"))
    plane_uv(pnl, "sign_face", 0, 2, (-bw / 2, bz - bh / 2), (bw / 2, bz + bh / 2),
             faces=[f for f in pnl.faces if f.normal.y < -0.9])
    B.add(swatch_mats(pnl, SIGN_SW))
    # rails and clamps behind
    for z in (cz - 0.5, cz + 0.45, bz - 0.2, bz + 0.2):
        B.add(cbox2((-1.0, 0.13, z - 0.04), (1.0, 0.2, z + 0.04), 0.01, "rust"))
        for sx in (-1, 1):
            B.add(cbox2((sx * px - 0.1, py - 0.09, z - 0.06), (sx * px + 0.1, py + 0.09, z + 0.06), 0.02, "rustd"))


# ---------------------------------------------------------------- specs
SPECS = {
    "gas_pump": Spec("gas_pump", "Gas Pump", "prop", m_gas_pump, (0.85, 0.6, 1.8, 0.0), atlas=1024, maps={},
                     tiles=PUMP_TILES, footprint=(0.8, 0.6)),
    "gas_station": Spec("gas_station", "Gas Station", "building", m_gas_station, (12.2, 6.6, 3.35, 0.0), atlas=2048,
                        maps=wall_maps(-6.4, 6.4, -0.8, 6.8, 4.5), ppm=72, tiles=PUMP_TILES,
                        style={"wall": "render", "age": 0.85, "roof_rust": 0.2}, footprint=(12.2, 7.4)),
    "diner": Spec("diner", "Diner", "building", m_diner, (16.6, 11.4, 4.22, 1.0), atlas=2048,
                  maps=wall_maps(-8.6, 8.6, -2.6, 11.6, 5.9), ppm=56, tiles=DINER_TILES,
                  pal={"wall": (0.86, 0.82, 0.73)}, style={"wall": "render", "age": 0.9, "roof_rust": 0.35},
                  footprint=(16.6, 11.4)),
    "diner_sign": Spec("diner_sign", "Diner Sign", "sign", m_diner_sign, (3.7, 0.45, 5.2, 0.0), atlas=1024, maps={},
                       tiles=SIGN_TILES, footprint=(1.9, 0.4)),
}


# The other groups of models live in their own modules (r66_<group>.py, each with a SPECS dict of its own).
GROUPS = ("r66_motel", "r66_farm", "r66_props", "r66_land", "r66_town", "r66_gear")
for _g in GROUPS:
    if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), _g + ".py")):
        try:
            SPECS.update(importlib.import_module(_g).SPECS)
        except Exception as exc:  # one group being broken mustn't stop the others from building
            print("route66_structures: %s not loaded: %r" % (_g, exc))


def _override(name):
    def run():
        return C.build(SPECS[name])
    return run


import meshy_import as _MI  # noqa: E402

_scripted = {md.name for md in K.REGISTRY.get("route66", [])}
for _name in SPECS:
    if _MI.source("route66", _name):        # a Meshy model of it replaces the part-built one (meshy_import.py)
        continue
    if _name in _scripted:
        K.OVERRIDES[("route66", _name)] = _override(_name)
    else:
        # A model only built from parts (the land's scenery, r66_land.py): it joins the kit itself.
        K.REGISTRY.setdefault("route66", []).append(K.ModelDef(_name, "route66", _override(_name), SPECS[_name].display))


# The trees and shrubs are grown, not built from parts (r66_trees.py): they replace any stand-ins above.
import r66_trees  # noqa: E402,F401

# The rocks are sculpted and baked, not built from parts (r66_rocks.py).
import r66_rocks  # noqa: E402,F401

# The round bale is modelled and textured as straw (r66_bale.py).
import r66_bale  # noqa: E402,F401
