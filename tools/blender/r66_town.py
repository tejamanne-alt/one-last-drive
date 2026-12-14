"""
The towns' buildings (route66 kit), for the blocks laid along the levels' towns (Core/Towns.cs): Main Street stores
in brick and render with their shop fronts, sign bands, awnings, upper-floor windows and cornices; frame houses with
porches; a white frame church with its steeple. Parametric (one builder per kind), so a town's variety is its
variants. Built from parts like the rest of the kit (r66_common), lighter than the roadside businesses since they
stand behind them.
"""

from __future__ import annotations

import math

import bk_geo as G
import r66_common as C
from r66_common import *  # noqa: F401,F403

PI = math.pi

TOWN_MAT = {
    "tw_shop": (0, (0.24, 0.32, 0.27), "piece", 0.0),     # shop-front woodwork (overridden per store by its palette)
    "tw_sign": (0, (0.80, 0.70, 0.44), "piece", 0.0),
    "tw_dark": (0, (0.20, 0.19, 0.19), "piece", 0.0),
    "tw_white": (0, (0.90, 0.89, 0.86), "piece", 0.0),
    "tw_step": (0, (0.70, 0.68, 0.64), "grime", 0.0),
    "tw_chim": (0, (0.56, 0.30, 0.22), "grime", 0.0),
}
for _k, _v in TOWN_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1


def _frames(W, D):
    x0, x1 = -W / 2, W / 2
    return (WF((0, 0, 0), (1, 0, 0), "front"), WF((x1, 0, 0), (0, 1, 0), "right"), WF((0, D, 0), (-1, 0, 0), "back"),
            WF((x0, 0, 0), (0, -1, 0), "left"))


# ---------------------------------------------------------------- Main Street stores
def store(W, D, floors, ground=4.3, upper=3.4, parapet=1.1, door_at=0.3, awning_cols=None, ups=None, bands=True):
    """A Main Street store: the shop front (glass in a painted frame on a kick plate, a recessed door with its
    transom) between brick piers, a sign band over it, a striped awning if given, a row of windows to each upper floor
    with sills and lintels, a cornice under the parapet's coping, a flat roof behind it with a hatch and a vent, party
    walls on the sides and a back door and windows on the alley."""
    def fn(B):
        H = ground + (floors - 1) * upper + parapet
        x0, x1 = -W / 2, W / 2
        F, Rt, Bk, Lf = _frames(W, D)
        pier = 0.5
        dw = 1.15
        dc = x0 + pier + dw / 2 + 0.3 + (W - 2 * pier - dw - 0.6) * door_at
        door_o = (dc - dw / 2, dc + dw / 2, 0.12, 2.8)
        shop = []
        if door_o[0] - (x0 + pier) > 1.0:
            shop.append((x0 + pier, door_o[0] - 0.22, 0.6, 3.2))
        if (x1 - pier) - door_o[1] > 1.0:
            shop.append((door_o[1] + 0.22, x1 - pier, 0.6, 3.2))
        n = ups or max(2, int(W / 2.6))
        uwin = []
        for f in range(1, floors):
            z0 = ground + (f - 1) * upper + 0.95
            for k in range(n):
                cx = x0 + W * (k + 0.5) / n
                uwin.append((cx - 0.52, cx + 0.52, z0, z0 + 1.75))
        # the shop front's frame and the sign band in paint, the rest brick
        zones = [(x0 + pier, x1 - pier, 0.0, 3.32, "tw_shop"), (x0 + pier, x1 - pier, 3.32, 4.05, "tw_sign")]
        wall(B, F, x0, x1, H, [door_o] + shop + uwin, zones=zones)
        wall(B, Rt, 0, D, H, [])
        wall(B, Lf, -D, 0, H, [])
        bdoor = (-x1 + 1.0, -x1 + 2.0, 0.12, 2.3)
        bwins = [(-x0 - 2.2, -x0 - 1.0, 1.4, 2.4)] + [(-x0 - 2.2, -x0 - 1.0, ground + (f - 1) * upper + 1.0, ground + (f - 1) * upper + 2.2) for f in range(1, floors)]
        wall(B, Bk, -x1, -x0, H, [bdoor] + bwins)
        for o in shop:
            window(B, F, *o, cols=max(1, int((o[1] - o[0]) / 1.4)), rows=1, glass="glass1", frame="tw_shop", sill="tw_shop",
                   head=None, depth=0.14, fw=0.07, transom=0.55)
            put(B, F, fbox((o[0], 0.12, 0.0), (o[1], 0.6, 0.06), 0.01, "tw_shop"))
        door(B, F, *door_o, depth=0.5, mat="tw_shop", glass=0.62, panels=((1, 1),), casing=False, lining="tw_shop", name="Door")
        put(B, F, fbox((door_o[0], 2.8, -0.1), (door_o[1], 3.2, 0.0), 0.01, "glass"))
        for o in uwin:
            window(B, F, *o, cols=2, rows=2, glass="glass0", frame="frame", sill="trim", head="lintel", depth=0.16)
        window(B, Bk, *bwins[0], cols=2, rows=1, glass="glass0", frame="frame", sill="trim", head="lintel", depth=0.14)
        for o in bwins[1:]:
            window(B, Bk, *o, cols=2, rows=2, glass="glass0", frame="frame", sill="trim", head="lintel", depth=0.14)
        door(B, Bk, *bdoor, depth=0.12, mat="steeld", panels=((1, 1),), casing=False, lining="steeld", name="BackDoor")
        # the sign band's board and cap, the cornice and the coping, the piers' caps
        put(B, F, fbox((x0 + pier, 3.36, 0.0), (x1 - pier, 4.0, 0.06), 0.01, "tw_sign"))
        put(B, F, fbox((x0 + 0.2, 4.0, 0.0), (x1 - 0.2, 4.14, 0.16), 0.02, "trim"))
        for k in range(1, floors):
            put(B, F, fbox((x0, ground + (k - 1) * upper - 0.06, 0.0), (x1, ground + (k - 1) * upper + 0.06, 0.05), 0.01, "trim"))
        cornice(B, [(x1, 0.0), (x0, 0.0)], H - parapet + 0.25, mat="trim")
        path = [(x0, 0.0), (x1, 0.0), (x1, D), (x0, D)]
        B.add(box((x0 + 0.2, 0.2, H - parapet + 0.05), (x1 - 0.2, D - 0.2, H - parapet + 0.15), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
        B.feat("roof", "flat", x0=x0 + 0.2, x1=x1 - 0.2, y0=0.2, y1=D - 0.2)
        B.add(band(path, [(-0.22, H), (-0.22, H - parapet + 0.15)], "wall", closed=True), shade=0.85)
        coping(B, path, H, mat="concg", inner=0.24, out=0.08, h=0.12)
        B.add(cbox2((x0 + 1.4, D * 0.6, H - parapet + 0.15), (x0 + 2.4, D * 0.6 + 1.0, H - parapet + 0.75), 0.02, "greyw"))
        B.add(xform(cap_lathe([(0.14, 0.0), (0.14, 0.5), (0.0, 0.5)], 10, "steel"), T(x1 - 1.6, D * 0.45, H - parapet + 0.15)))
        if awning_cols:
            awning(B, F, x0 + pier + 0.1, x1 - pier - 0.1, 3.32, 1.4, 0.7, max(4, int(W / 1.0)), mat_a=awning_cols[0], mat_b=awning_cols[1])
        B.add(cbox2((x0 - 0.05, -0.05, -0.02), (x1 + 0.05, D + 0.05, 0.12), 0.02, "concg"))
    return fn


# ---------------------------------------------------------------- frame houses
def house(W, D, stories, porch=True, rise=2.6, door_left=False, stucco=False):
    """A frame house: clapboard walls on a block foundation, windows to every floor with shutters' trim, the front
    door under a porch on posts with its rail and steps, a gable roof running across the front, and a brick chimney.
    stucco: a Spanish revival house of the Pacific coast instead (page 9's Los Angeles): smooth stucco walls with no
    corner boards, windows set deep in them, a low red-tiled roof, a stuccoed chimney, a stoop and a low garden wall
    in place of the porch. (Los Angeles was built of the Midwest's brick stores and clapboard houses until the Unity
    tour of 14 Dec 2026.)"""
    def fn(B):
        E = 0.55 + stories * 2.85
        x0, x1 = -W / 2, W / 2
        F, Rt, Bk, Lf = _frames(W, D)
        dx = x0 + 1.6 if door_left else -0.5
        door_o = (dx, dx + 1.0, 0.62, 2.72)
        fw = []
        for st in range(stories):
            z0 = 0.62 + st * 2.85 + 0.85
            xs = [x for x in (x0 + 1.1, -1.2 if not door_left else 0.6, x1 - 2.2) if not (st == 0 and door_o[0] - 1.1 < x < door_o[1])]
            for x in xs:
                fw.append((x, x + 1.1, z0, z0 + 1.45))
        sw = [(D * 0.25, D * 0.25 + 1.0, 0.62 + st * 2.85 + 0.85, 0.62 + st * 2.85 + 2.3) for st in range(stories)]
        sw += [(D * 0.62, D * 0.62 + 1.0, 0.62 + st * 2.85 + 0.85, 0.62 + st * 2.85 + 2.3) for st in range(stories)]
        gable_r = [(0.0, E), (D / 2, E + rise), (D, E)]
        gable_l = [(-D, E), (-D / 2, E + rise), (0.0, E)]
        mode = "flat" if stucco else "lap"
        wall(B, F, x0, x1, E, [door_o] + fw, v0=0.55, mode=mode)
        wall(B, Rt, 0, D, gable_r, sw, v0=0.55, mode=mode)
        wall(B, Lf, -D, 0, gable_l, [(-b, -a, v0, v1) for a, b, v0, v1 in sw], v0=0.55, mode=mode)
        wall(B, Bk, x0, x1, E, [(x0 + 1.3, x0 + 2.4, 1.45, 2.9), (1.0, 1.9, 0.62, 2.7)], v0=0.55, mode=mode)
        for wf, a, b in ((F, x0, x1), (Rt, 0, D), (Bk, x0, x1), (Lf, -D, 0)):
            put(B, wf, fbox((a, 0.0, 0.0), (b, 0.55, 0.06), 0.01, "concg"))
        wk = dict(cols=2, rows=2, glass="glass0", frame="trim", sill="trim", head=None, casing=(0.1, 0.05), depth=0.1, fw=0.06)
        if stucco:   # set deep in the thick wall, no casing, dark wood frames
            wk = dict(cols=2, rows=3, glass="glass0", frame="accent", sill="wall", head=None, casing=None, depth=0.24, fw=0.05)
        for o in fw:
            window(B, F, *o, **wk)
        for o in sw:
            window(B, Rt, *o, **wk)
            window(B, Lf, -o[1], -o[0], o[2], o[3], **wk)
        window(B, Bk, x0 + 1.3, x0 + 2.4, 1.45, 2.9, **wk)
        door(B, F, *door_o, depth=0.12, mat="accent", glass=0.3, panels=((2, 3),), casing=True, lining="trim", name="Door")
        door(B, Bk, 1.0, 1.9, 0.62, 2.7, depth=0.1, mat="trim", panels=((1, 1),), casing=True, lining="trim", name="BackDoor")
        if not stucco:
            for x, y in ((x0, 0.0), (x1, 0.0), (x1, D), (x0, D)):
                corner_board(B, x, y, 0.55, E, s=0.08, mat="trim")
        pitched(B, "x", -0.4, D + 0.4, x0 - 0.35, x1 + 0.35, E, rise)
        ch = cbox2((x1 - 1.6, D * 0.55, E - 1.0), (x1 - 0.9, D * 0.55 + 0.7, E + rise + 0.6), 0.01, "wall" if stucco else "tw_chim")
        B.add(ch)
        if stucco:
            # a stoop to the door and a low garden wall along the front, capped in tile
            B.add(cbox2((door_o[0] - 0.5, -1.4, 0.0), (door_o[1] + 0.5, 0.0, 0.6), 0.02, "tw_step"))
            for a, b in ((x0 - 0.2, door_o[0] - 1.2), (door_o[1] + 1.2, x1 + 0.2)):
                if b - a < 1.5:
                    continue
                B.add(cbox2((a, -3.2, 0.0), (b, -2.9, 0.95), 0.03, "wall"))
                B.add(cbox2((a - 0.04, -3.24, 0.95), (b + 0.04, -2.86, 1.05), 0.01, "roof"))
        elif porch:
            pd = 2.3
            px0, px1 = (x0 + 0.3, x1 - 0.3) if stories == 1 else (door_o[0] - 1.6, door_o[1] + 1.6)
            B.add(cbox2((px0, -pd, 0.0), (px1, 0.0, 0.55), 0.02, "tw_step"))
            B.add(cbox2((door_o[0] - 0.2, -pd - 0.9, 0.0), (door_o[1] + 0.2, -pd, 0.28), 0.02, "tw_step"))
            for x in (px0 + 0.15, px1 - 0.15) + ((((px0 + px1) / 2),) if px1 - px0 > 6 else ()):
                post(B, x, -pd + 0.15, 0.55, 2.95, 0.08, "tw_white")
            B.add(box((px0, -pd, 2.95), (px1, 0.0, 3.1), "tw_white"))
            shed(B, px0 - 0.15, px1 + 0.15, -pd - 0.3, 0.0, 3.1, 3.45, feat=False)
            for a, b in ((px0 + 0.2, door_o[0] - 0.2), (door_o[1] + 0.2, px1 - 0.2)):
                if b - a > 0.5:
                    B.add(box((a, -pd + 0.12, 1.4), (b, -pd + 0.2, 1.48), "tw_white"))
                    for xb in [a + 0.15 * k for k in range(int((b - a) / 0.15) + 1)]:
                        B.add(box((xb - 0.02, -pd + 0.14, 0.55), (xb + 0.02, -pd + 0.18, 1.4), "tw_white"))
    return fn


# ---------------------------------------------------------------- the church
CH = {"W": 9.0, "D": 18.0, "E": 6.0, "rise": 4.6, "tw": 3.6, "tz": 13.5, "spire": 9.0}


def m_church(B):
    """A white frame church: the nave's clapboard walls with tall pointed windows down each side, a steep gable roof,
    the square tower on the front with its double doors, a belfry with louvres, and the spire."""
    W, D, E, rise, tw, tz, sp = CH["W"], CH["D"], CH["E"], CH["rise"], CH["tw"], CH["tz"], CH["spire"]
    x0, x1 = -W / 2, W / 2
    F, Rt, Bk, Lf = _frames(W, D)
    wins = [(D * k / 5 + 0.9, D * k / 5 + 1.9, 1.6, 4.9) for k in range(1, 5)]
    wall(B, Rt, 0, D, [(0.0, E), (D, E)], wins, v0=0.5, mode="lap")
    wall(B, Lf, -D, 0, [(-D, E), (0.0, E)], [(-b, -a, v0, v1) for a, b, v0, v1 in wins], v0=0.5, mode="lap")
    gable = [(x0, E), (0.0, E + rise), (x1, E)]
    wall(B, F, x0, x1, gable, [(-0.9, 0.9, 3.6, 5.6)], v0=0.5, mode="lap")
    wall(B, Bk, x0, x1, [(-x1, E), (0.0, E + rise), (-x0, E)], [(-0.7, 0.7, 2.4, 4.6)], v0=0.5, mode="lap")
    wk = dict(cols=2, rows=4, glass="glass2", frame="trim", sill="trim", head="key", depth=0.12, fw=0.07)
    for a, b, v0, v1 in wins:
        window(B, Rt, a, b, v0, v1, **wk)
        window(B, Lf, -b, -a, v0, v1, **wk)
    window(B, F, -0.9, 0.9, 3.6, 5.6, cols=3, rows=3, glass="glass2", frame="trim", sill="trim", head="key", depth=0.12)
    window(B, Bk, -0.7, 0.7, 2.4, 4.6, cols=2, rows=3, glass="glass2", frame="trim", sill="trim", head="key", depth=0.12)
    for wf, a, b in ((F, x0, x1), (Rt, 0, D), (Bk, x0, x1), (Lf, -D, 0)):
        put(B, wf, fbox((a, 0.0, 0.0), (b, 0.5, 0.06), 0.01, "concg"))
    for x, y in ((x0, 0.0), (x1, 0.0), (x1, D), (x0, D)):
        corner_board(B, x, y, 0.5, E, s=0.09, mat="trim")
    pitched(B, "y", x0 - 0.3, x1 + 0.3, -0.3, D + 0.3, E, rise)
    # the tower: a square base on the front, open belfry above the roof, the spire
    T0 = WF((0, -tw, 0), (1, 0, 0), "front")
    TR = WF((tw / 2, -tw, 0), (0, 1, 0), "right")
    TL = WF((-tw / 2, 0, 0), (0, -1, 0), "left")
    door_o = (-0.9, 0.9, 0.5, 3.4)
    wall(B, T0, -tw / 2, tw / 2, tz, [door_o, (-0.5, 0.5, 5.0, 6.8), (-0.75, 0.75, tz - 3.4, tz - 0.9)], v0=0.5, mode="lap")
    wall(B, TR, 0, tw, tz, [(1.05, 2.55, tz - 3.4, tz - 0.9)], v0=0.5, mode="lap")
    wall(B, TL, -tw, 0, tz, [(-2.55, -1.05, tz - 3.4, tz - 0.9)], v0=0.5, mode="lap")
    door(B, T0, *door_o, depth=0.16, mat="accent", panels=((2, 4),), casing=True, lining="trim", name="Door")
    window(B, T0, -0.5, 0.5, 5.0, 6.8, cols=1, rows=3, glass="glass2", frame="trim", sill="trim", head="key", depth=0.12)
    for wf, a in ((T0, 0.0), (TR, 1.8), (TL, -1.8)):
        for k in range(6):
            z = tz - 3.3 + k * 0.42
            put(B, wf, fbox((a - 0.72, z, -0.12), (a + 0.72, z + 0.1, 0.0), 0.005, "tw_dark"))
    for x, y in ((-tw / 2, -tw), (tw / 2, -tw), (tw / 2, 0.0), (-tw / 2, 0.0)):
        corner_board(B, x, y, 0.5, tz, s=0.1, mat="trim")
    cornice(B, [(tw / 2, -tw), (-tw / 2, -tw)], tz, mat="trim")
    B.add(cbox2((-tw / 2 - 0.15, -tw - 0.15, tz), (tw / 2 + 0.15, 0.15, tz + 0.3), 0.02, "trim"))
    spire = cap_lathe([(tw * 0.62, 0.0), (tw * 0.6, 0.4), (0.18, sp), (0.0, sp + 0.1)], 4, "roof", phase=0.5)
    B.add(xform(spire, T(0, -tw / 2, tz + 0.3)))
    B.add(tube([(0, -tw / 2, tz + 0.3 + sp), (0, -tw / 2, tz + 0.3 + sp + 1.3)], 0.04, "trim", 5))
    B.add(box((-0.32, -tw / 2 - 0.03, tz + sp + 1.0), (0.32, -tw / 2 + 0.03, tz + sp + 1.08), "trim"))
    B.add(cbox2((-1.6, -tw - 1.4, 0.0), (1.6, -tw, 0.3), 0.02, "tw_step"))
    B.add(cbox2((-1.2, -tw - 2.0, 0.0), (1.2, -tw - 1.4, 0.15), 0.02, "tw_step"))


# ---------------------------------------------------------------- specs
def _recolour(spec, shop_col, sign_col):
    """The store's own shop-front and sign colours: the builder runs with tw_shop and tw_sign set to them."""
    fn = spec.fn

    def run(B):
        keep = (G.MAT["tw_shop"], G.MAT["tw_sign"])
        G.MAT["tw_shop"] = (0, shop_col, "piece", 0.0)
        G.MAT["tw_sign"] = (0, sign_col, "piece", 0.0)
        try:
            return fn(B)
        finally:
            G.MAT["tw_shop"], G.MAT["tw_sign"] = keep
    spec.fn = run
    return spec


def _house_spec(name, display, W, D, stories, wall_col, door_col, roof_col, porch=True, door_left=False, stucco=False):
    E = 0.55 + stories * 2.85
    rise = 1.5 if stucco else 2.6
    return Spec(name, display, "building", house(W, D, stories, porch=porch, rise=rise, door_left=door_left, stucco=stucco),
                (W, D, E, rise), atlas=1024,
                maps=wall_maps(-W / 2 - 0.5, W / 2 + 0.5, -3.4 if stucco else -2.8, D + 0.5, E + 2.9), ppm=36 if stories == 1 else 26,
                pal={"wall": wall_col, "trim": (0.90, 0.89, 0.86), "roof": roof_col, "accent": door_col,
                     "soffit": (0.86, 0.85, 0.81)},
                style={"wall": "stucco" if stucco else "siding", "age": 0.45 if stucco else 0.6,
                       "under": (0.80, 0.74, 0.66) if stucco else (0.74, 0.70, 0.62)},
                footprint=(W, D + (3.3 if stucco else 2.3)), extra={"town": True})


# The Pacific coast's own (page 9's Los Angeles and Santa Monica): stucco in white, peach and pink under red clay tile;
# shops with flat roofs behind parapets and canvas awnings.
CLAY = (0.66, 0.31, 0.20)


SPECS = {
    "store_brick": _recolour(Spec("store_brick", "Brick Store", "building", store(8.0, 18.0, 2, door_at=0.2, awning_cols=("redp", "creamp2")),
                                  (8.0, 18.0, 8.8, 0.0), atlas=1024, maps=wall_maps(-4.4, 4.4, -0.4, 18.4, 9.1), ppm=36,
                                  pal={"wall": (0.60, 0.30, 0.21), "trim": (0.86, 0.84, 0.78), "roof": (0.36, 0.35, 0.34)},
                                  style={"wall": "brick", "age": 0.65, "under": (0.70, 0.62, 0.52)}, footprint=(8.0, 18.0),
                                  extra={"town": True}),
                             (0.20, 0.33, 0.27), (0.84, 0.74, 0.46)),
    "store_buff": _recolour(Spec("store_buff", "Buff Brick Store", "building", store(10.0, 20.0, 2, door_at=0.5),
                                 (10.0, 20.0, 8.8, 0.0), atlas=1024, maps=wall_maps(-5.4, 5.4, -0.4, 20.4, 9.1), ppm=26,
                                 pal={"wall": (0.78, 0.66, 0.48), "trim": (0.88, 0.86, 0.80), "roof": (0.36, 0.35, 0.34)},
                                 style={"wall": "brick", "age": 0.6, "under": (0.72, 0.64, 0.54)}, footprint=(10.0, 20.0),
                                 extra={"town": True}),
                            (0.42, 0.16, 0.14), (0.88, 0.84, 0.72)),
    "store_corner": _recolour(Spec("store_corner", "Corner Block", "building", store(12.0, 22.0, 3, door_at=0.1, awning_cols=("tealg", "creamp2"), ups=4),
                                   (12.0, 22.0, 12.2, 0.0), atlas=2048, maps=wall_maps(-6.4, 6.4, -0.4, 22.4, 12.5), ppm=30,
                                   pal={"wall": (0.82, 0.78, 0.68), "trim": (0.90, 0.88, 0.82), "roof": (0.36, 0.35, 0.34)},
                                   style={"wall": "render", "age": 0.6, "under": (0.74, 0.68, 0.58)}, footprint=(12.0, 22.0),
                                   extra={"town": True}),
                              (0.18, 0.20, 0.24), (0.74, 0.62, 0.30)),
    "store_low": _recolour(Spec("store_low", "One-Storey Shop", "building", store(14.0, 16.0, 1, door_at=0.5, awning_cols=("slate", "creamp2")),
                                (14.0, 16.0, 5.4, 0.0), atlas=1024, maps=wall_maps(-7.4, 7.4, -0.4, 16.4, 5.7), ppm=28,
                                pal={"wall": (0.88, 0.80, 0.58), "trim": (0.90, 0.88, 0.82), "roof": (0.36, 0.35, 0.34)},
                                style={"wall": "stucco", "age": 0.7, "under": (0.76, 0.70, 0.58)}, footprint=(14.0, 16.0),
                                extra={"town": True}),
                           (0.30, 0.38, 0.52), (0.92, 0.88, 0.80)),
    "house_bungalow": _house_spec("house_bungalow", "Bungalow", 9.0, 11.0, 1, (0.60, 0.70, 0.74), (0.62, 0.17, 0.14), (0.34, 0.33, 0.32)),
    "house_foursquare": _house_spec("house_foursquare", "Foursquare House", 9.0, 9.5, 2, (0.86, 0.80, 0.56), (0.24, 0.32, 0.26), (0.40, 0.36, 0.33),
                                    door_left=True),
    "stucco_house": _house_spec("stucco_house", "Stucco House", 10.0, 11.0, 1, (0.93, 0.91, 0.86), (0.36, 0.22, 0.14), CLAY,
                                stucco=True),
    "stucco_house_peach": _house_spec("stucco_house_peach", "Peach Stucco House", 9.0, 10.0, 1, (0.92, 0.76, 0.62), (0.20, 0.34, 0.36),
                                      CLAY, stucco=True, door_left=True),
    "stucco_shop": _recolour(Spec("stucco_shop", "Stucco Shop", "building", store(12.0, 16.0, 1, door_at=0.35, awning_cols=("tealg", "creamp2")),
                                  (12.0, 16.0, 5.4, 0.0), atlas=1024, maps=wall_maps(-6.4, 6.4, -0.4, 16.4, 5.7), ppm=28,
                                  pal={"wall": (0.90, 0.70, 0.66), "trim": (0.94, 0.92, 0.88), "roof": (0.36, 0.35, 0.34)},
                                  style={"wall": "stucco", "age": 0.45, "under": (0.82, 0.74, 0.68)}, footprint=(12.0, 16.0),
                                  extra={"town": True}),
                             (0.16, 0.36, 0.38), (0.96, 0.94, 0.90)),
    "stucco_block": _recolour(Spec("stucco_block", "Stucco Block", "building", store(10.0, 18.0, 2, door_at=0.6, awning_cols=("redp", "creamp2")),
                                   (10.0, 18.0, 8.8, 0.0), atlas=1024, maps=wall_maps(-5.4, 5.4, -0.4, 18.4, 9.1), ppm=30,
                                   pal={"wall": (0.94, 0.92, 0.87), "trim": (0.86, 0.80, 0.70), "roof": (0.36, 0.35, 0.34)},
                                   style={"wall": "stucco", "age": 0.45, "under": (0.82, 0.78, 0.72)}, footprint=(10.0, 18.0),
                                   extra={"town": True}),
                              (0.30, 0.16, 0.12), (0.70, 0.30, 0.20)),
    "church": Spec("church", "Church", "landmark", m_church, (CH["W"], CH["D"] + CH["tw"], CH["E"], CH["rise"]), atlas=2048,
                   maps=wall_maps(-5.0, 5.0, -CH["tw"] - 2.2, CH["D"] + 0.5, CH["tz"] + CH["spire"] + 1.5), ppm=24,
                   pal={"wall": (0.92, 0.91, 0.88), "trim": (0.94, 0.93, 0.90), "roof": (0.30, 0.30, 0.31), "accent": (0.50, 0.18, 0.16)},
                   style={"wall": "siding", "age": 0.5, "under": (0.78, 0.74, 0.68)}, footprint=(CH["W"], CH["D"] + CH["tw"]),
                   extra={"town": True}),
}
