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
        # The parapet falls toward the back in two steps over the roof's fall, from its full height over the front to
        # 0.45 m above the roof at the back, as a Main Street store's side wall does.
        deck = H - parapet + 0.15
        Hb, H1 = deck + 0.45, (H + deck + 0.45) / 2
        a, b = round(D * 0.34, 2), round(D * 0.67, 2)
        # The side walls, which a town shows the road at every gap and block's end. (They were bare brick or render
        # 16 to 22 m long until the Unity tour of 14 Dec 2026 saw them from page 1's road.) A shop window round the
        # front corner, a high storeroom window, a side door toward the back, the upper floors' windows, and a
        # downspout down the back corner.
        sides = []
        for wf, sg in ((Rt, 1.0), (Lf, -1.0)):
            def o(t0, t1, v0, v1, sg=sg):     # an opening between t0 and t1 metres back from the front
                return (min(sg * t0, sg * t1), max(sg * t0, sg * t1), v0, v1)
            show, room, sdoor = o(0.9, 3.1, 0.6, 3.2), o(D * 0.55 - 0.8, D * 0.55 + 0.8, 2.2, 3.0), o(D - 4.4, D - 3.3, 0.12, 2.3)
            n = max(2, int(D / 6.0))
            uside = [o(tc - 0.52, tc + 0.52, ground + (f - 1) * upper + 0.95, ground + (f - 1) * upper + 2.7)
                   for f in range(1, floors) for tc in (2.4 + (D - 4.8) * k / (n - 1) for k in range(n))]
            wall(B, wf, min(0.0, sg * D), max(0.0, sg * D), Hb, [show, room, sdoor] + uside)
            sides.append((wf, sg, show, room, sdoor, uside))
        bdoor = (-x1 + 1.0, -x1 + 2.0, 0.12, 2.3)
        bwins = [(-x0 - 2.2, -x0 - 1.0, 1.4, 2.4)] + [(-x0 - 2.2, -x0 - 1.0, ground + (f - 1) * upper + 1.0, ground + (f - 1) * upper + 2.2) for f in range(1, floors)]
        wall(B, Bk, -x1, -x0, Hb, [bdoor] + bwins)
        for wf, sg, show, room, sdoor, uside in sides:
            window(B, wf, *show, cols=1, rows=1, glass="glass1", frame="tw_shop", sill="tw_shop", head=None, depth=0.14,
                   fw=0.07, transom=0.55)
            put(B, wf, fbox((show[0], 0.12, 0.0), (show[1], 0.6, 0.06), 0.01, "tw_shop"))
            window(B, wf, *room, cols=2, rows=1, glass="glass0", frame="frame", sill="trim", head="lintel", depth=0.14, cheap=True)
            for u in uside:
                window(B, wf, *u, cols=2, rows=2, glass="glass0", frame="frame", sill="trim", head="lintel", depth=0.16,
                       cheap=True)
            door(B, wf, *sdoor, depth=0.12, mat="steeld", panels=((1, 1),), casing=False, lining="steeld",
                 name="SideDoorR" if sg > 0 else "SideDoorL")
            # the parapet's two upper steps over the wall, flush with its face
            for t0, t1, top in ((0.0, a, H), (a, b, H1)):
                put(B, wf, box((min(sg * t0, sg * t1), Hb, -0.22), (max(sg * t0, sg * t1), top, 0.0), "wall",
                               skip=("-y", "+y", "-x" if sg > 0 else "+x")))
            # the downspout from its leader head under the back parapet to the ground
            ud = sg * (D - 0.3)
            put(B, wf, cbox2((ud - 0.05, 0.08, 0.03), (ud + 0.05, Hb - 0.42, 0.13), 0.012, "steeld"))
            put(B, wf, cbox2((ud - 0.14, Hb - 0.64, 0.02), (ud + 0.14, Hb - 0.36, 0.22), 0.02, "steeld"))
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
        B.add(box((x0 + 0.2, 0.2, H - parapet + 0.05), (x1 - 0.2, D - 0.2, deck), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
        B.feat("roof", "flat", x0=x0 + 0.2, x1=x1 - 0.2, y0=0.2, y1=D - 0.2)
        # the parapet's inner face and its coping, step by step (each run in the order the plan goes round)
        for path, top in (([(x0, a), (x0, 0.0), (x1, 0.0), (x1, a)], H), ([(x1, a), (x1, b)], H1), ([(x0, b), (x0, a)], H1),
                          ([(x1, b), (x1, D), (x0, D), (x0, b)], Hb)):
            B.add(band(path, [(-0.22, top), (-0.22, deck)], "wall"), shade=0.85)
            coping(B, path, top, mat="concg", inner=0.24, out=0.08, h=0.12, closed=False)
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
            # a stoop to the door, and a low garden wall closing a front court: along the front either side of an
            # opening in line with the door, between two piers, and back to the house's corners, capped in tile, with
            # a paved walk from the opening to the stoop. (The wall stood as two loose stubs on the lawn; from page 9's
            # crane they read as blocks floating beside the street: preview, 16 Dec 2026.)
            B.add(cbox2((door_o[0] - 0.5, -1.4, 0.0), (door_o[1] + 0.5, 0.0, 0.6), 0.02, "tw_step"))
            # Walls chamfered along the top only and plain tile caps: 190 triangles, as the two stubs' 176.
            yf, t = -3.2, 0.3
            ga, gb = door_o[0] - 0.4, door_o[1] + 0.4
            for a, b in ((x0 - 0.2, ga - 0.25), (gb + 0.25, x1 + 0.2)):     # the front, either side of the opening
                B.add(fbox((a, yf, 0.0), (b, yf + t, 0.95), 0.03, "wall"))
                B.add(box((a - 0.04, yf - 0.04, 0.95), (b + 0.04, yf + t + 0.04, 1.05), "roof"))
            for a in (x0 - 0.2, x1 - 0.1):                                   # the sides, back to the house
                B.add(fbox((a, yf + t, 0.0), (a + t, -0.05, 0.95), 0.03, "wall"))
                B.add(box((a - 0.04, yf + t + 0.04, 0.95), (a + t + 0.04, -0.05, 1.05), "roof"))
            for a in (ga - 0.45, gb):                                         # the piers at the opening
                B.add(fbox((a, yf - 0.04, 0.0), (a + 0.45, yf + t + 0.04, 1.25), 0.03, "wall"))
                B.add(box((a - 0.04, yf - 0.04, 1.25), (a + 0.49, yf + t + 0.08, 1.37), "roof"))
            B.add(box((door_o[0] - 0.1, yf, 0.0), (door_o[1] + 0.1, -1.4, 0.04), "tw_step", skip=("-z",)))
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


# ---------------------------------------------------------------- Pueblo Revival (page 7's Old Town)
# Old Town Albuquerque's own: thick plastered adobe walls with soft corners and rounded, stepped parapets; the roof's
# round pine vigas through the wall under them; canales spouting off the roof; small windows set deep with heavy wood
# lintels and turquoise or blue frames; carved doors; a portal of square posts on carved corbels along a shop front,
# a brick floor and a banco under it; red chile ristras, tin lanterns, a beehive horno in a yard, a ladder up to a
# terrace, a swamp cooler on a roof. (The Unity tour of 14 Dec 2026 found one Meshy adobe house repeated down both
# sides of the street for two and a half kilometres.)
PB_MAT = {
    "pb_viga": (0, (0.47, 0.36, 0.26), "white", 0.12),     # peeled pine gone grey-brown in the sun
    "pb_grain": (0, (0.70, 0.56, 0.40), "white", 0.0),     # a viga's sawn end
    "pb_wood": (0, (0.42, 0.30, 0.21), "piece", 0.0),      # posts, corbels, beams, lintels, ladders
    "pb_latilla": (0, (0.66, 0.54, 0.40), "white", 0.0),   # the portal ceiling's peeled sticks
    "pb_chile": (0, (0.58, 0.09, 0.06), "white", 0.25),    # ristras
    "pb_floor": (0, (0.55, 0.38, 0.30), "piece", 0.0),     # the portal's brick floor
    "pb_tin": (0, (0.58, 0.60, 0.60), "piece", 0.0),       # canal linings, the cooler
    "pb_earth": (0, (0.50, 0.40, 0.32), "piece", 0.0),     # a yard's swept earth, darker than the dusty lots
    "pb_flag": (0, (0.62, 0.55, 0.47), "piece", 0.0),      # sandstone flags
}
for _k, _v in PB_MAT.items():
    if _k not in G.MAT:
        G.MAT[_k] = _v
        G.MATS.append(_k)
        G.MID[_k] = len(G.MATS) - 1


def _pb_wall(B, wf, u0, u1, H, tops, openings=(), v0=0.0, vigas=None, patches=0):
    """An adobe wall from v0 to H with its openings, and its parapets over it: (ua, ub, top) slabs of rounded plaster,
    proud of the wall by a few centimetres. vigas: the height of the row of beam ends under the roof. patches: places
    where the plaster has fallen away to the mud bricks."""
    wall(B, wf, u0, u1, H, openings, v0=v0, mode="flat")
    for ua, ub, top in tops:
        put(B, wf, cbox2((ua, H - 0.03, -0.4), (ub, top, 0.03), 0.16, "wall", seg=2))
    if vigas is not None:
        u = u0 + 0.55 + B.rng.random() * 0.2
        while u < u1 - 0.45:
            if not any(o[0] - 0.15 < u < o[1] + 0.15 and o[3] > vigas - 0.2 for o in openings):
                r = 0.1 + 0.025 * B.rng.random()
                out = 0.32 + 0.2 * B.rng.random()
                z = vigas + 0.03 * (B.rng.random() - 0.5)
                t = tube([(u, z, -0.05), (u, z - 0.02, out)], r, "pb_viga", 7)
                setmat(t, "pb_grain", [f for f in t.faces if len(f.verts) > 4])
                put(B, wf, t)
                a, b = wf.ab(u, z - r)
                B.feat(wf.mp, "streak", a0=a - r, a1=a + r, b=b, length=0.5 + 0.4 * B.rng.random(), k=0.7)
            u += 0.78 + 0.16 * B.rng.random()
    for k in range(patches):    # the lower ones larger: the plaster goes first where the rain splashes
        ua = u0 + (u1 - u0) * (0.12 + 0.76 * B.rng.random())
        va = v0 + (0.6 + 0.4 * B.rng.random() if k % 2 == 0 else 1.0 + (H - v0 - 1.8) * B.rng.random())
        if any(o[0] - 0.4 < ua < o[1] + 0.4 and o[2] - 0.4 < va < o[3] + 0.4 for o in openings):
            continue
        a, b = wf.ab(ua, va)
        big = 1.5 if k % 2 == 0 else 1.0
        B.feat(wf.mp, "patch", a=a, b=b, w=(0.4 + 0.4 * B.rng.random()) * big, h=(0.22 + 0.16 * B.rng.random()) * big)


def _pb_window(B, wf, u0, u1, v0, v1, cols=2, rows=3, bars=0):
    """A window set deep in the adobe: a painted frame, a plaster sill, a heavy wood lintel over it."""
    window(B, wf, u0, u1, v0, v1, cols=cols, rows=rows, glass="glass0", frame="accent", sill="wall", head=None,
           depth=0.36, fw=0.07, bars=bars)
    put(B, wf, fbox((u0 - 0.24, v1 + 0.02, -0.03), (u1 + 0.24, v1 + 0.22, 0.05), 0.02, "pb_wood"))


def _pb_door(B, wf, u0, u1, v0, v1, double=False, name="Door", step=True):
    """A carved plank door deep in the wall under its wood lintel, on a worn step."""
    door(B, wf, u0, u1, v0, v1, depth=0.36, mat="accent", panels=((2, 4),) if double else ((1, 3),), casing=False,
         lining="pb_wood", knob="metald", double=double, name=name)
    put(B, wf, fbox((u0 - 0.26, v1 + 0.02, -0.03), (u1 + 0.26, v1 + 0.24, 0.05), 0.02, "pb_wood"))
    if step and v0 > 0.05:
        put(B, wf, fbox((u0 - 0.15, 0.0, -0.2), (u1 + 0.15, v0, 0.32), 0.03, "tw_step"))


@near_only
def _pb_canal(B, wf, u, z, out=0.85):
    """A canal: a wooden trough lined in tin through the parapet, tipped out over the wall to spout the roof's rain;
    the plaster darkened under it where the water runs."""
    tip = -0.1
    for lo, hi in (((u - 0.13, z, -0.2), (u + 0.13, z + 0.05, out)), ((u - 0.15, z, -0.2), (u - 0.11, z + 0.2, out)),
                   ((u + 0.11, z, -0.2), (u + 0.15, z + 0.2, out))):
        bm = box(lo, hi, "pb_wood")
        for v in bm.verts:   # tipped out and down
            v.co.y += tip * max(v.co.z, 0.0) / out
        put(B, wf, bm)
    put(B, wf, box((u - 0.11, z + 0.05, -0.2), (u + 0.11, z + 0.055, out - 0.02), "pb_tin"))
    a, b = wf.ab(u, z)
    B.feat(wf.mp, "streak", a0=a - 0.25, a1=a + 0.25, b=b - 0.05, length=2.2, k=1.3)


def _pb_corners(B, pts, r=0.28):
    """The soft corners of a hand-plastered building: a rounded pier at each (x, y, the parapets' height there), rising
    past the parapets in a rounded knob, as Old Town's corners do."""
    for x, y, z1 in pts:
        z1 += 0.3
        bm = rrect_loft([(0.0, 0.0), (0.02, z1 * 0.5), (0.04, z1 - 0.3), (0.08, z1 - 0.1), (0.15, z1 - 0.02),
                         (0.2, z1)], 2 * r, 2 * r, r * 0.95, "wall", nc=3)
        xform(bm, T(x, y, 0.0))
        B.add(bm)


def _pb_buttress(B, x, y, h, w=0.9, d=1.3):
    """A battered buttress against a corner, sloping in as it rises."""
    bm = rrect_loft([(0.0, 0.0), (0.12, h * 0.55), (0.26, h)], w, d, 0.32, "wall")
    xform(bm, T(x, y, 0.0))
    B.add(bm)


@near_only
def _pb_ristra(B, x, y, z_top, L=0.95, seed=0):
    """A ristra: a string of red chiles hung to dry, lumpy and tapering to its foot."""
    rng = np.random.default_rng(seed)
    prof = [(0.0, -L)]
    for k in range(1, 12):
        t = k / 12
        r = (0.03 + 0.085 * t ** 0.6) * (1.0 + 0.16 * math.sin(k * 2.3 + rng.random() * 3))
        prof.append((r, -L + L * t))
    prof += [(0.05, 0.0), (0.0, 0.05)]
    bm, _ = lathe(prof, 7, "pb_chile", phase=rng.random(), sm=1)
    xform(bm, T(x, y, z_top))
    B.add(bm)
    B.add(tube([(x, y, z_top + 0.05), (x, y, z_top + 0.22)], 0.01, "pb_wood", 4))


@near_only
def _pb_corbel(B, x, y, z, L=1.15, t=0.22, h=0.26):
    """A zapata: the carved corbel on a portal post, along the beam, its ends cut in a rounded scroll."""
    rz = h * 0.6
    scroll = [(0.14 + (L / 2 - 0.14) * math.cos(a), rz + rz * math.sin(a))
              for a in (-PI / 2 + (PI / 2) * k / 6 for k in range(1, 7))]
    pts = [(-0.14, 0.0), (0.14, 0.0)] + scroll + [(L / 2, h), (-L / 2, h)] + [(-px, pz) for px, pz in reversed(scroll)]
    bm = extrude_poly(pts, t, "pb_wood", back=True)
    xform(bm, T(x, y + t / 2, z) @ R(PI / 2, "X"))
    B.add(bm)


def _pb_portal(B, x0, x1, pd, zb, n_posts, roof=0.5, ristras=(), seed=0):
    """A portal along the front (y = 0, out to -pd): square posts on a brick floor, a carved corbel on each, the beam
    along them, the roof's small vigas from the wall to the beam with a latilla ceiling over them, a plastered roof
    edge over the beam."""
    B.add(cbox2((x0 - 0.1, -pd - 0.15, 0.0), (x1 + 0.1, 0.0, 0.16), 0.03, "pb_floor"))
    xs = [x0 + 0.12 + (x1 - x0 - 0.24) * k / (n_posts - 1) for k in range(n_posts)]
    py = -pd + 0.14
    for k, x in enumerate(xs):
        B.add(cbox2((x - 0.1, py - 0.1, 0.16), (x + 0.1, py + 0.1, zb), 0.025, "pb_wood"))
        B.add(cbox2((x - 0.14, py - 0.14, 0.16), (x + 0.14, py + 0.14, 0.3), 0.02, "pb_wood"))    # its plinth
        _pb_corbel(B, x, py, zb, L=0.9 if k in (0, n_posts - 1) else 1.15)
        if k in ristras:
            _pb_ristra(B, x + 0.24, py, zb - 0.08, seed=seed + k)
    zt = zb + 0.26
    B.add(cbox2((x0 - 0.25, py - 0.13, zt), (x1 + 0.25, py + 0.13, zt + 0.26), 0.03, "pb_wood"))     # the beam
    x = x0 + 0.3
    while x < x1 - 0.2:     # the portal's vigas, wall to beam, under the latillas
        B.add(tube([(x, -0.02, zt + 0.12), (x, py + 0.12, zt + 0.12)], 0.075, "pb_viga", 6, caps=False))
        x += 0.62
    B.add(box((x0 - 0.2, py - 0.12, zt + 0.19), (x1 + 0.2, 0.0, zt + 0.24), "pb_latilla", skip=("+z",)))
    B.add(cbox2((x0 - 0.35, py - 0.25, zt + 0.24), (x1 + 0.35, 0.02, zt + 0.24 + roof), 0.09, "wall"))


@near_only
def _pb_horno(B, x, y, face=0.0):
    """A beehive horno on its plinth, its door to <face> (radians from -y)."""
    B.add(cbox2((x - 0.95, y - 0.95, 0.0), (x + 0.95, y + 0.95, 0.55), 0.12, "wall"))
    dome, _ = lathe([(0.82, 0.0), (0.84, 0.25), (0.78, 0.6), (0.62, 0.9), (0.38, 1.1), (0.12, 1.2), (0.0, 1.21)],
                    12, "wall", sm=1)
    xform(dome, T(x, y, 0.55))
    B.add(dome)
    d = extrude_poly([(-0.24, 0.0), (0.24, 0.0), (0.24, 0.22)] +
                     [(0.24 * math.cos(PI * k / 6), 0.22 + 0.2 * math.sin(PI * k / 6)) for k in range(1, 6)] +
                     [(-0.24, 0.22)], 0.06, "dark")
    xform(d, T(x, y, 0.58) @ R(-face, "Z") @ T(0.0, -0.82, 0.0) @ R(PI / 2, "X"))
    B.add(d)
    B.add(tube([(x + 0.25, y + 0.1, 1.55), (x + 0.25, y + 0.1, 1.85)], 0.07, "wall", 6))       # the smoke hole's spout


@near_only
def _pb_ladder(B, base, top, w=0.55, over=0.9):
    """A pole ladder leaning on a wall, its poles standing on past the parapet."""
    bx, by, bz = base
    tx, ty, tz = top
    d = Vector((tx - bx, ty - by, tz - bz))
    L = d.length
    u = d / L
    for s in (-1, 1):
        o = Vector((s * w / 2, 0.0, 0.0))
        B.add(tube([Vector(base) + o, Vector(base) + o + u * (L + over)], 0.05, "pb_wood", 6))
    k = 0.3
    while k < L - 0.1:
        p = Vector(base) + u * k
        B.add(tube([p - Vector((w / 2, 0, 0)), p + Vector((w / 2, 0, 0))], 0.025, "pb_wood", 5))
        k += 0.36


@near_only
def _pb_cooler(B, x, y, z):
    """A swamp cooler on the roof: the evaporative cooler every Albuquerque roof has, its louvred tin box on a stand
    and its duct down through the roof."""
    B.add(box((x - 0.5, y - 0.5, z), (x + 0.5, y + 0.5, z + 0.18), "metald", skip=("-z",)))
    B.add(cbox2((x - 0.48, y - 0.48, z + 0.18), (x + 0.48, y + 0.48, z + 1.0), 0.02, "pb_tin"))
    B.add(cbox2((x - 0.53, y - 0.53, z + 1.0), (x + 0.53, y + 0.53, z + 1.07), 0.02, "pb_tin"))
    for k in range(5):
        zz = z + 0.3 + k * 0.13
        for sx in (-1, 1):
            B.add(box((x + sx * 0.49 - 0.01, y - 0.36, zz), (x + sx * 0.49 + 0.01, y + 0.36, zz + 0.03), "metald"))
    B.add(box((x - 0.2, y + 0.48, z), (x + 0.2, y + 1.3, z + 0.4), "pb_tin"))


def _pb_chimney(B, x, y, z0, h=1.1):
    """A kiva chimney's stack: rounded plaster, smoke-dark at its mouth."""
    bm = rrect_loft([(0.0, 0.0), (0.03, h * 0.7), (0.06, h)], 0.7, 0.6, 0.24, "wall")
    xform(bm, T(x, y, z0))
    B.add(bm)
    B.add(box((x - 0.18, y - 0.13, z0 + h - 0.01), (x + 0.18, y + 0.13, z0 + h + 0.005), "dark", skip=("-z",)))


def _pb_roof(B, x0, x1, y0, y1, z):
    B.add(box((x0, y0, z - 0.1), (x1, y1, z), "roof", skip=("-z", "-x", "+x", "-y", "+y")))
    B.feat("roof", "flat", x0=x0, x1=x1, y0=y0, y1=y1)


def m_adobe_portal(B):
    """A long shop of Old Town under its portal: two doors and four windows behind six posts, ristras on two, a lantern
    by each door, a banco along the wall; the parapet stepped up over the middle, vigas through the front and back,
    canales off the sides, a swamp cooler and a kiva chimney on the roof."""
    W, D, H = 16.0, 11.0, 4.4
    x0, x1 = -W / 2, W / 2
    F, Rt, Bk, Lf = _frames(W, D)
    wins = [(-7.1, -5.5, 0.75, 2.35), (-2.3, 0.1, 0.7, 2.4), (3.6, 5.2, 0.75, 2.35), (6.1, 7.2, 0.95, 2.25)]
    doors = [(-4.4, -3.1, 0.18, 2.5), (1.3, 2.6, 0.18, 2.5)]
    _pb_wall(B, F, x0, x1, H, [(x0 - 0.03, -5.0, H + 0.55), (-5.0, 3.2, H + 0.95), (3.2, x1 + 0.03, H + 0.7)],
             wins + doors, vigas=H - 0.22, patches=2)
    sw = [(3.6, 4.7, 1.0, 2.3), (7.2, 8.3, 1.0, 2.3)]
    _pb_wall(B, Rt, 0.0, D, H, [(0.37, D - 0.37, H + 0.5)], sw, patches=2)
    _pb_wall(B, Lf, -D, 0.0, H, [(-D + 0.37, -0.37, H + 0.5)], [(-b, -a, v0, v1) for a, b, v0, v1 in sw], patches=2)
    bw = [(-6.0, -4.9, 1.0, 2.3), (2.0, 3.1, 1.0, 2.3)]
    bd = (4.6, 5.6, 0.12, 2.3)
    _pb_wall(B, Bk, x0, x1, H, [(x0 - 0.03, 0.0, H + 0.6), (0.0, x1 + 0.03, H + 0.45)], bw + [bd], vigas=H - 0.22, patches=2)
    for o in wins[:3]:
        _pb_window(B, F, *o, cols=3 if o[1] - o[0] > 2 else 2, rows=3)
    _pb_window(B, F, *wins[3], cols=2, rows=2, bars=5)
    for o in doors:
        _pb_door(B, F, *o, double=True)
        lantern(B, F, o[1] + 0.4, 2.2, out=0.16, name="Lamp")
    for o in sw:
        _pb_window(B, Rt, *o)
        _pb_window(B, Lf, -o[1], -o[0], o[2], o[3])
    for o in bw:
        _pb_window(B, Bk, *o, rows=2)
    _pb_door(B, Bk, *bd, name="BackDoor")
    _pb_portal(B, x0 + 0.4, x1 - 0.4, 2.6, 2.95, 6, ristras=(1, 4), seed=3)
    B.add(cbox2((-1.9, -0.45, 0.16), (0.3, 0.02, 0.62), 0.08, "wall"))         # the banco under the middle window
    _pb_corners(B, [(x0, 0.0, H + 0.55), (x1, 0.0, H + 0.7), (x1, D, H + 0.6), (x0, D, H + 0.5)])
    _pb_canal(B, Rt, D * 0.62, H + 0.08)
    _pb_canal(B, Lf, -D * 0.4, H + 0.08)
    _pb_canal(B, Bk, -3.0, H + 0.08)
    _pb_roof(B, x0 + 0.3, x1 - 0.3, 0.3, D - 0.3, H + 0.1)
    _pb_cooler(B, 3.5, D * 0.62, H + 0.1)
    _pb_chimney(B, x0 + 1.2, D - 1.0, H + 0.1)
    pot(B, (-5.0, -0.5, 0.16), r=0.22, h=0.34, plant="grass", seed=5)
    pot(B, (3.2, -0.45, 0.16), r=0.18, h=0.3, plant="bush", seed=6)


def m_adobe_block(B):
    """A two-storey block stepped back over a front terrace (as the pueblos are): the ground floor's door and windows on
    the street, vigas at both floors, the terrace's parapet and its canal, a pole ladder up to the top floor, an upper
    door onto the terrace, a buttress against the front corner, a kiva chimney and a swamp cooler up top."""
    W, D, H1, H2 = 13.0, 12.0, 3.6, 6.8
    x0, x1 = -W / 2, W / 2
    xu, yu = -4.0, 4.6           # the upper storey stands over x > xu, y > yu
    F, Rt, Bk, Lf = _frames(W, D)
    gw = [(-5.6, -4.4, 0.95, 2.35), (1.8, 3.0, 0.95, 2.35), (4.2, 5.4, 0.95, 2.35)]
    gd = (-1.6, -0.1, 0.18, 2.55)
    _pb_wall(B, F, x0, x1, H1, [(x0 - 0.03, -2.2, H1 + 0.7), (-2.2, 1.0, H1 + 1.0), (1.0, x1 + 0.03, H1 + 0.75)],
             gw + [gd], vigas=H1 - 0.22, patches=2)
    for o in gw:
        _pb_window(B, F, *o)
    _pb_door(B, F, *gd, double=True)
    lantern(B, F, gd[0] - 0.35, 2.25, out=0.16)
    _pb_ristra(B, gd[1] + 0.35, -0.3, 2.5, seed=11)
    put(B, F, fbox((gd[1] + 0.25, 2.48, 0.0), (gd[1] + 0.45, 2.56, 0.32), 0.01, "pb_wood"))    # the ristra's peg
    # the upper storey's front over the terrace, its door out onto it and its windows
    F2 = WF((0, yu, 0), (1, 0, 0), "front")
    uw = [(1.0, 2.2, H1 + 0.95, H1 + 2.25), (3.8, 5.0, H1 + 0.95, H1 + 2.25)]
    ud = (-2.6, -1.6, H1 + 0.05, H1 + 2.2)
    _pb_wall(B, F2, xu, x1, H2, [(xu - 0.03, 0.5, H2 + 0.55), (0.5, x1 + 0.03, H2 + 0.8)], uw + [ud], v0=H1,
             vigas=H2 - 0.22, patches=1)
    for o in uw:
        _pb_window(B, F2, *o)
    _pb_door(B, F2, *ud, step=False)
    # the sides: the right wall over both floors, the left over the ground floor, the upper storey's left
    rw = [(2.2, 3.3, 1.0, 2.3), (7.6, 8.7, 1.0, 2.3), (7.6, 8.7, H1 + 0.95, H1 + 2.2)]
    _pb_wall(B, Rt, 0.0, yu, H1, [(0.37, yu + 0.03, H1 + 0.75)], rw[:1])
    _pb_wall(B, Rt, yu, D, H2, [(yu + 0.37, D - 0.37, H2 + 0.55)], rw[1:], patches=2)
    lw = [(-9.0, -7.9, 1.0, 2.3), (-4.0, -2.9, 1.0, 2.3)]
    _pb_wall(B, Lf, -D, 0.0, H1, [(-D + 0.37, -0.37, H1 + 0.6)], lw, patches=2)
    L2 = WF((xu, 0, 0), (0, -1, 0), "left")
    _pb_wall(B, L2, -D, -yu, H2, [(-D + 0.37, -yu - 0.37, H2 + 0.5)], [(-9.6, -8.5, H1 + 0.95, H1 + 2.2)], v0=H1)
    for o in rw:
        _pb_window(B, Rt, *o)
    for o in lw:
        _pb_window(B, Lf, *o)
    _pb_window(B, L2, -9.6, -8.5, H1 + 0.95, H1 + 2.2)
    # the back: low behind the terrace's side, two floors behind the upper storey
    bdoor = (2.6, 3.6, 0.12, 2.3)
    _pb_wall(B, Bk, -x1, -xu, H2, [(-x1 - 0.03, -xu + 0.03, H2 + 0.55)], [bdoor, (-3.0, -1.9, H1 + 0.95, H1 + 2.2)],
             vigas=H2 - 0.22, patches=1)
    _pb_wall(B, Bk, -xu, -x0, H1, [(-xu, -x0 + 0.03, H1 + 0.6)])
    _pb_door(B, Bk, *bdoor, name="BackDoor")
    _pb_window(B, Bk, -3.0, -1.9, H1 + 0.95, H1 + 2.2)
    # the terrace's inner parapet along the upper storey's foot, and the corner piers
    _pb_corners(B, [(x0, 0.0, H1 + 0.7), (x1, 0.0, H1 + 0.75), (x0, D, H1 + 0.6)])
    _pb_corners(B, [(xu, yu, H2 + 0.55), (x1, yu, H2 + 0.8), (xu, D, H2 + 0.55), (x1, D, H2 + 0.55)], r=0.24)
    _pb_buttress(B, x0 + 0.05, 0.4, H1 - 0.3)
    _pb_roof(B, x0 + 0.3, x1 - 0.3, 0.3, yu, H1 + 0.1)
    _pb_roof(B, x0 + 0.3, xu, yu, D - 0.3, H1 + 0.1)
    _pb_roof(B, xu + 0.3, x1 - 0.3, yu + 0.3, D - 0.3, H2 + 0.1)
    _pb_canal(B, F, -5.0, H1 + 0.08)
    _pb_canal(B, Rt, D - 2.0, H2 + 0.08)
    _pb_ladder(B, (3.4, yu - 1.4, H1 + 0.1), (3.4, yu - 0.06, H2 + 0.82), over=0.8)
    _pb_chimney(B, x1 - 1.0, D - 0.9, H2 + 0.1)
    _pb_cooler(B, -1.0, D - 2.4, H2 + 0.1)
    pot(B, (-3.0, yu - 0.6, H1 + 0.1), r=0.2, h=0.32, plant="flowers", seed=12)


def adobe_house(W, D, H, flip=False, horno=True, portal=True):
    """A small adobe house: the door under a little portal on two posts (or a plain lintel), a window each side, a
    stepped parapet, vigas through the front and back, a canal off the side, a buttress against a front corner, the
    kiva chimney's stack, a ristra by the door, and a beehive horno in the side yard."""
    def fn(B):
        s = -1.0 if flip else 1.0
        x0, x1 = -W / 2, W / 2
        F, Rt, Bk, Lf = _frames(W, D)

        def ox(a, b, v0, v1):        # an opening's span, mirrored when flipped
            return (a, b, v0, v1) if not flip else (-b, -a, v0, v1)
        dc = -0.9 * s
        door_o = ox(-1.4, -0.4, 0.18, 2.4)
        fw = [ox(x0 + 0.9, x0 + 2.1, 0.95, 2.3), ox(1.4, 2.6, 0.95, 2.3)]
        if W > 9.5:
            fw.append(ox(x1 - 1.6, x1 - 0.7, 1.1, 2.2))
        hi0, hi1 = (-2.6, 1.2) if not flip else (-1.2, 2.6)
        _pb_wall(B, F, x0, x1, H, [(x0 - 0.03, hi0, H + 0.5), (hi0, hi1, H + 0.8), (hi1, x1 + 0.03, H + 0.42)],
                 fw + [door_o], vigas=H - 0.2, patches=2)
        for o in fw:
            _pb_window(B, F, *o, rows=3 if o[1] - o[0] > 1.0 else 2)
        _pb_door(B, F, *door_o)
        lantern(B, F, door_o[1] + 0.35 if not flip else door_o[0] - 0.35, 2.15, out=0.15)
        if portal:
            _pb_portal(B, dc - 1.3, dc + 1.3, 1.7, 2.6, 2, roof=0.38, ristras=(1,), seed=21)
        else:
            _pb_ristra(B, door_o[0] - 0.3, -0.25, 2.45, seed=22)
        sw = [(D * 0.45, D * 0.45 + 1.1, 1.0, 2.2)]
        _pb_wall(B, Rt, 0.0, D, H, [(0.37, D - 0.37, H + 0.45)], sw, patches=1)
        _pb_wall(B, Lf, -D, 0.0, H, [(-D + 0.37, -0.37, H + 0.45)], [(-b, -a, v0, v1) for a, b, v0, v1 in sw], patches=1)
        for o in sw:
            _pb_window(B, Rt, *o, rows=2)
            _pb_window(B, Lf, -o[1], -o[0], o[2], o[3], rows=2)
        bd = (-1.0, 0.0, 0.12, 2.2)
        _pb_wall(B, Bk, x0, x1, H, [(x0 - 0.03, x1 + 0.03, H + 0.45)], [bd, (1.6, 2.6, 1.0, 2.2)], vigas=H - 0.2)
        _pb_door(B, Bk, *bd, name="BackDoor")
        _pb_window(B, Bk, 1.6, 2.6, 1.0, 2.2, rows=2)
        _pb_corners(B, [(x0, 0.0, H + 0.5), (x1, 0.0, H + 0.45), (x1, D, H + 0.45), (x0, D, H + 0.45)])
        _pb_buttress(B, (x1 - 0.05) * s, 0.45, H - 0.4, w=0.8, d=1.2)
        _pb_canal(B, Lf if not flip else Rt, -D * 0.55 if not flip else D * 0.55, H + 0.08)
        _pb_roof(B, x0 + 0.3, x1 - 0.3, 0.3, D - 0.3, H + 0.1)
        _pb_chimney(B, -(x1 - 1.0) * s, D - 0.9, H + 0.1, h=0.9)
        if horno:
            _pb_horno(B, (x1 + 1.5) * s, D - 1.6, face=-PI / 2 * s)
    return fn


def m_garage_back(B):
    """The workshop behind Old Town's garage front (the owner's Meshy facade, old_town_garage): the facade stood alone,
    a wall 1.5 m deep on an empty lot (preview close-up, 15 Dec 2026). Its walls run back 9 m under parapets lower than
    the facade's top (4.2 m), so from the road it is all one building: a small high window either side, a back door and
    window under vigas, canales off the sides, a swamp cooler and a stovepipe on the roof."""
    W, D, H = 8.5, 9.0, 3.55
    x0, x1 = -W / 2, W / 2
    F, Rt, Bk, Lf = _frames(W, D)
    _pb_wall(B, F, x0, x1, H, [(x0 - 0.03, x1 + 0.03, H + 0.4)])
    sw = [(D * 0.55, D * 0.55 + 1.0, 1.6, 2.5)]
    _pb_wall(B, Rt, 0.0, D, H, [(0.0, D - 0.37, H + 0.4)], sw, patches=2)
    _pb_wall(B, Lf, -D, 0.0, H, [(-D + 0.37, 0.0, H + 0.4)], [(-b, -a, v0, v1) for a, b, v0, v1 in sw], patches=1)
    bd, bw = (1.2, 2.2, 0.12, 2.2), (-2.6, -1.5, 1.0, 2.2)
    _pb_wall(B, Bk, x0, x1, H, [(x0 - 0.03, x1 + 0.03, H + 0.45)], [bd, bw], vigas=H - 0.2, patches=1)
    for o in sw:
        _pb_window(B, Rt, *o, rows=2, bars=3)
        _pb_window(B, Lf, -o[1], -o[0], o[2], o[3], rows=2, bars=3)
    _pb_window(B, Bk, *bw, rows=2)
    _pb_door(B, Bk, *bd, name="BackDoor")
    _pb_corners(B, [(x1, D, H + 0.45), (x0, D, H + 0.45)])
    _pb_canal(B, Rt, D * 0.3, H + 0.08)
    _pb_canal(B, Lf, -D * 0.7, H + 0.08)
    _pb_roof(B, x0 + 0.3, x1 - 0.3, 0.3, D - 0.3, H + 0.1)
    _pb_cooler(B, -1.6, D * 0.6, H + 0.1)
    B.add(tube([(2.4, D - 1.4, H + 0.1), (2.4, D - 1.4, H + 1.3)], 0.09, "metald", 8))


def adobe_yard(flip=False):
    """The walled yard behind an Old Town house, its open side against the house's back wall (y = 0): low plastered
    walls with rounded caps, stepping down from the house toward the back, a plank gate on posts under a little lintel,
    swept earth inside, and flagstones from the back door to the gate. flip: the gate at the other end of the back wall.
    From the high camera the houses stood apart on one bare grey sheet of town ground, like models on a table
    (preview, page 7 at 1,400 m, 15 Dec 2026); walled yards are what Albuquerque's blocks are made of. (A coyote fence
    of sticks drawn as one ragged slab read as cardboard in the model sheet, and a woodpile as a crate: left out.)
    Far: the walls as plain boxes, the gate as a slab, the floor."""
    def fn(B):
        W, D, H, t = 10.4, 11.0, 1.45, 0.34
        x0, x1 = -W / 2, W / 2
        g0, g1 = (1.0, 2.3) if not flip else (-3.5, -2.2)            # the gate's gap in the back
        far = G.FAR

        def run(lo, hi, top):
            """A wall from lo to hi (x, y), its cap rounded, up to top."""
            if far:
                B.add(box((lo[0], lo[1], 0.0), (hi[0], hi[1], top), "wall", skip=("-z",)))
            else:
                B.add(cbox2((lo[0], lo[1], 0.0), (hi[0], hi[1], top), 0.1, "wall"))

        # The sides, stepping down from near the house toward the back; the back wall either side of the gate.
        for xa, xb in ((x0, x0 + t), (x1 - t, x1)):
            run((xa, 0.0), (xb, D * 0.4), H + 0.25)
            run((xa, D * 0.4 - 0.02), (xb, D), H)
        run((x0, D - t), (g0, D), H + (0.12 if flip else 0.0))
        run((g1, D - t), (x1, D), H + (0.0 if flip else 0.12))
        # The gate: two posts, a lintel over the gap, a door of planks in the yard's colour.
        if not far:
            for gx in (g0 - 0.05, g1 + 0.05):
                B.add(cbox2((gx - 0.12, D - 0.3, 0.0), (gx + 0.12, D - 0.04, 2.05), 0.04, "pb_wood"))
            B.add(cbox2((g0 - 0.3, D - 0.3, 1.98), (g1 + 0.3, D - 0.04, 2.16), 0.03, "pb_wood"))
        B.add(box((g0, D - 0.2, 0.05), (g1, D - 0.14, 1.55), "accent", skip=("-z",)))
        # Swept earth, a shade under the lot's.
        B.add(box((x0 + t, 0.0, 0.0), (x1 - t, D - t, 0.04), "pb_earth", skip=("-z", "-x", "+x", "-y", "+y")))
        if not far:
            # Flagstones from the back door to the gate, each its own size and turn (one strip read as a plank).
            a, b = Vector((-0.5, 0.6, 0.0)), Vector(((g0 + g1) / 2, D - 0.9, 0.0))
            n = int((b - a).length / 0.95)
            for k in range(n + 1):
                c = a.lerp(b, k / max(n, 1))
                r, ang = 0.28 + 0.06 * math.sin(k * 2.1 + flip), 0.4 * math.sin(k * 1.7)
                P = [(c.x + r * math.cos(ang + q * PI / 2), c.y + r * math.sin(ang + q * PI / 2), 0.06) for q in range(4)]
                B.add(bm_from(P, [(0, 1, 2, 3)], "pb_flag")[0])
    return fn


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


def _pb_spec(name, display, fn, W, D, H, par, front, wall_col, door_col, side=0.0):
    """An adobe's spec: its walls' maps reach over its parapets (par above H) and out over what stands in front
    (front: the portal's depth) and to the side (side: the horno's yard)."""
    return Spec(name, display, "building", fn, (W, D, H, 0.0), atlas=1024,
                maps=wall_maps(-W / 2 - 0.6 - side, W / 2 + 0.6 + side, -front - 0.4, D + 0.4, H + par + 0.7), ppm=32,
                pal={"wall": wall_col, "trim": (0.84, 0.78, 0.68), "roof": (0.62, 0.55, 0.48), "accent": door_col},
                style={"wall": "adobe", "age": 0.75, "under": (0.80, 0.68, 0.58)},
                footprint=(W + side, D + front), extra={"town": True})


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
    # Old Town's (page 7): earth plasters in tan, rose and ochre; turquoise, cobalt and weathered wood.
    "adobe_portal": _pb_spec("adobe_portal", "Adobe Shop with Portal", m_adobe_portal, 16.0, 11.0, 4.4, 1.35, 2.85,
                             (0.71, 0.52, 0.38), (0.15, 0.45, 0.47)),
    "adobe_block": _pb_spec("adobe_block", "Two-Storey Adobe", m_adobe_block, 13.0, 12.0, 6.8, 1.0, 0.6,
                            (0.67, 0.45, 0.36), (0.17, 0.29, 0.50)),
    "adobe_casita": _pb_spec("adobe_casita", "Adobe Casita", adobe_house(10.0, 8.5, 3.6), 10.0, 8.5, 3.6, 0.8, 2.0,
                             (0.75, 0.57, 0.40), (0.20, 0.50, 0.49), side=2.6),
    "old_town_garage_back": _pb_spec("old_town_garage_back", "Old Town Garage Workshop", m_garage_back, 8.5, 9.0, 3.55, 0.45,
                                     0.0, (0.72, 0.50, 0.38), (0.15, 0.40, 0.45)),
    "adobe_casita_rose": _pb_spec("adobe_casita_rose", "Rose Adobe Casita", adobe_house(9.0, 8.0, 3.4, flip=True, portal=False),
                                  9.0, 8.0, 3.4, 0.8, 0.6, (0.66, 0.43, 0.35), (0.40, 0.27, 0.17), side=2.6),
    # Their walled yards (TownPlan.Build lays one behind each adobe house): tan plaster with a blue gate, and rose
    # plaster with a weathered wood gate at the other end.
    "adobe_yard": _pb_spec("adobe_yard", "Adobe Yard Wall", adobe_yard(), 10.4, 11.0, 1.45, 0.4, 0.0,
                           (0.73, 0.56, 0.41), (0.18, 0.38, 0.52)),
    "adobe_yard_b": _pb_spec("adobe_yard_b", "Rose Adobe Yard Wall", adobe_yard(flip=True), 10.4, 11.0, 1.45, 0.4, 0.0,
                             (0.67, 0.45, 0.37), (0.42, 0.30, 0.20)),
}
