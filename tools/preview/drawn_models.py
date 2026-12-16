"""
Writes the models the game draws in code (no FBX to bake) in bake_models.py's format, so render_look.py can draw them:
the saguaros (Game/Saguaro.cs), all five kinds, and the fan palms (Game/Palm.cs), all three. The shapes and colours are
ported line for line; keep them in step with the C#.

    python3 tools/preview/drawn_models.py <out dir> [saguaro saguaro_young ...]
"""
import math
import os
import struct
import sys

import numpy as np


def _tube(v, c, t, path, r0, r1, sides=48, ribs=12, foot=0.0):
    """Saguaro.Tube: a ribbed tube along a path, rounded at its end (Unity's axes); corky up to `foot` metres."""
    green, groove, crown, spines = GREEN, GROOVE, CROWN, SPINES
    path = [np.array(p, dtype=np.float64) for p in path]
    def length(k):
        d = path[k + 1] - path[k]
        return d / np.linalg.norm(d)
    rings = []
    for i, p in enumerate(path):
        d = length(0) if i == 0 else (length(i - 1) + length(i)) if i + 1 < len(path) else length(i - 1)
        d = d / np.linalg.norm(d)
        rings.append((p, d, r0 + (r1 - r0) * i / (len(path) - 1), 0.0))
    end = rings[-1]
    for a in (0.45, 0.8, 0.97):
        rings.append((end[0] + end[1] * end[2] * math.sin(a * math.pi * 0.5), end[1], end[2] * math.cos(a * math.pi * 0.5) + 0.01, a))
    start = len(v)
    d0 = rings[0][1]
    side = np.cross(d0, np.array([0, 0, 1.0]) if abs(d0[1]) > 0.9 else np.array([0, 1.0, 0]))
    for at, d, r, cr in rings:
        side = side - np.dot(side, d) * d    # the frame carried along, as Saguaro.Tube does
        side /= np.linalg.norm(side)
        up = np.cross(side, d)
        for s in range(sides + 1):
            ang = s / sides * math.pi * 2
            rib = 2 * math.sqrt(abs(math.cos(ang * ribs / 2))) - 1 if ribs > 0 else 0.0
            rad = r * (1 + 0.065 * rib)
            v.append(at + (side * math.cos(ang) + up * math.sin(ang)) * rad)
            k = 0.5 + 0.5 * rib
            col = [groove[j] + (green[j] - groove[j]) * k for j in range(3)]
            if ribs > 0:
                sp = min(max(rib - 0.7, 0.0), 1.0) * 0.8
                col = [col[j] + (spines[j] - col[j]) * sp for j in range(3)]
            if foot > 0:
                ck = min(max(1 - at[1] / foot, 0.0), 1.0) * 0.75
                col = [col[j] + (CORK[j] - col[j]) * ck for j in range(3)]
            c.append([col[j] + (crown[j] - col[j]) * cr for j in range(3)])
    for ri in range(len(rings) - 1):
        for s in range(sides):
            a = start + ri * (sides + 1) + s
            b = a + sides + 1
            t += [(a, b, a + 1), (a + 1, b, b + 1)]


# Saguaro's colours.
GREEN, GROOVE, CROWN, SPINES = (0.37, 0.46, 0.38), (0.22, 0.28, 0.23), (0.52, 0.51, 0.4), (0.54, 0.56, 0.48)
CORK = (0.45, 0.41, 0.36)


# Saguaro.Kinds: trunk height, then each arm (azimuth degrees, height, reach, rise, droop).
KINDS = {
    "saguaro": (6.6, [(0, 2.9, 1.12, 2.3, False), (165, 3.8, 0.95, 2.0, False)]),
    "saguaro_young": (4.6, []),
    "saguaro_one": (6.2, [(40, 3.3, 1.0, 2.1, False)]),
    "saguaro_old": (8.4, [(10, 3.4, 1.2, 2.9, False), (130, 4.1, 1.0, 2.2, False), (235, 3.0, 1.25, 3.3, False),
                          (300, 4.9, 0.85, 1.6, False)]),
    "saguaro_droop": (7.2, [(70, 4.6, 1.05, 0.6, True), (250, 3.6, 1.1, 2.4, False)]),
}


def saguaro(kind="saguaro"):
    height, arms = KINDS[kind]
    v, c, t = [], [], []
    _tube(v, c, t, [(0, 0, 0), (0, height * 0.12, 0), (0, height * 0.45, 0), (0, height, 0)], 0.34, 0.3, foot=height * 0.12)
    for az, at, reach, rise, droop in arms:
        d = np.array([math.cos(math.radians(az)), 0.0, math.sin(math.radians(az))])

        def P(o, y):
            return tuple(d * o + np.array([0.0, at + y, 0.0]))
        path = ([P(0.1, 0), P(0.55, -0.35), P(0.9, -0.75), P(reach, -0.7), P(reach * 1.04, -0.2), P(reach * 1.04, rise)]
                if droop else [P(0.1, 0), P(reach * 0.67, 0.1), P(reach * 0.94, 0.45), P(reach, 1.1), P(reach, rise)])
        _tube(v, c, t, path, 0.22, 0.19)
    # Unity's Saguaro.Spawn sinks it 0.2 m; RecalculateNormals averages the faces round each vertex.
    v = np.array(v) - np.array([0, 0.2, 0])
    n = np.zeros_like(v)
    for a, b, d in t:
        fn = np.cross(v[b] - v[a], v[d] - v[a])
        n[a] += fn; n[b] += fn; n[d] += fn
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    return v, n, np.array(c), t


PALMS = {"palm_fan": (19.0, 0.7, 26, 2.2), "palm_fan_tall": (24.0, 1.4, 22, 1.6), "palm_fan_short": (12.0, 0.3, 30, 3.2)}


def _hash(a, b):
    x = math.sin(a * 12.9898 + b * 78.233) * 43758.5453
    return x - math.floor(x)


def _strip(t, start, rings, sides):
    for r in range(rings):
        for s in range(sides):
            a = start + r * (sides + 1) + s
            b = a + sides + 1
            t += [(a, b, a + 1), (a + 1, b, b + 1)]


# Palm.Detail: each version (near, far, distant): the trunk's sides and rings, the skirt's sides and bands, a fan's
# fingers, stalks.
PALM_DETAIL = [(10, 40, 24, 4, 20, True), (6, 8, 8, 4, 8, True), (4, 3, 6, 1, 2, False)]


def palm(kind="palm_fan", lod=0):
    """Palm.Build, line for line."""
    bark, scar = np.array((0.47, 0.42, 0.36)), np.array((0.36, 0.32, 0.28))
    skirt_c, skirt_d = np.array((0.56, 0.45, 0.31)), np.array((0.4, 0.31, 0.21))
    frond, young, stalk = np.array((0.33, 0.43, 0.2)), np.array((0.45, 0.54, 0.27)), np.array((0.5, 0.48, 0.3))
    H, lean, fronds, skirt = PALMS[kind]
    sides, rings, sk, bands, fingers, stalks = PALM_DETAIL[lod]
    v, c, t = [], [], []

    def axis(y):
        return np.array((lean * (y / H) ** 2, y, 0.0))

    start = len(v)
    for i in range(rings + 1):
        y = H * i / rings
        col = bark + (scar - bark) * (0.0 if i % 2 == 0 else 0.7)
        r = 0.2 + 0.28 * math.exp(-y / 0.7)
        for s in range(sides + 1):
            a = s / sides * math.pi * 2
            v.append(axis(y) + np.array((math.cos(a), 0.0, math.sin(a))) * r)
            c.append(col)
    _strip(t, start, rings, sides)
    top = axis(H)
    start = len(v)
    for i in range(bands + 1):
        f = 1 - i / bands
        for s in range(sk + 1):
            j = s % sk
            a = j / sk * math.pi * 2
            rag = 0.7 * _hash(j, 3) if i == 0 else 0.0
            r = (1.05 + (0.62 - 1.05) * f) * (1.0 if j % 2 == 0 else 0.86) + 0.1 * _hash(j, i)
            v.append(top + np.array((math.cos(a) * r, -0.25 - f * skirt - rag, math.sin(a) * r)))
            c.append(skirt_c + (skirt_d - skirt_c) * (f * 0.6 + (0.0 if j % 2 == 0 else 0.25) + 0.15 * _hash(j, i + 7)))
    _strip(t, start, bands, sk)
    up = np.array((0.0, 1.0, 0.0))
    for k in range(fronds):
        az = math.radians(k * 137.5)
        age = (k + 0.5) / fronds
        tilt = math.radians(55 + (-58 - 55) * age)
        d = np.array((math.cos(az) * math.cos(tilt), math.sin(tilt), math.sin(az) * math.cos(tilt)))
        hand = top + d * 1.1
        # the stalk
        if stalks:
            s_ = np.cross(d, up if abs(d[1]) <= 0.9 else np.array((0.0, 0.0, 1.0)))
            s_ = s_ / np.linalg.norm(s_) * 0.045
            u_ = np.cross(s_ / 0.045, d) * 0.045
            start = len(v)
            for p in (top, hand):
                for o in (s_ + u_, -s_ + u_, -s_ - u_, s_ - u_, s_ + u_):
                    v.append(p + o)
                    c.append(stalk)
            _strip(t, start, 1, 4)
        # the fan
        col = young + (frond - young) * age
        side = np.cross(d, up)
        side = side / np.linalg.norm(side)
        face = np.cross(side, d)
        face = face / np.linalg.norm(face)
        segs = fingers
        ln = 1.15 * (0.9 + 0.2 * _hash(k, 5))

        def at(deg, r, lift):
            a = math.radians(deg)
            return hand + (d * math.cos(a) + side * math.sin(a)) * r + face * lift - up * (0.22 * r * r + 0.2 * r * abs(math.sin(a)))
        for pass_ in range(2):
            start = len(v)
            v.append(hand.copy())
            c.append(col * 0.8)
            for i in range(segs + 1):
                v.append(at(-110 + 220 * i / segs, ln * 0.5, 0.05 if i % 2 == 0 else -0.05))
                c.append(col * (1.06 if i % 2 == 0 else 0.86))
            for i in range(segs):
                r = ln * (0.92 + 0.16 * _hash(i, k))
                v.append(at(-110 + 220 * (i + 0.5) / segs, r, 0.0) - up * 0.15 * r)
                c.append(col * 0.95)
            for i in range(segs):
                a_, b_, tip = start + 1 + i, start + 2 + i, start + 2 + segs + i
                t += [(start, a_, b_), (a_, tip, b_)] if pass_ == 0 else [(start, b_, a_), (a_, b_, tip)]
    v = np.array(v) - np.array([0, 0.3, 0])
    n = np.zeros_like(v)
    for a, b, d in t:
        fn = np.cross(v[b] - v[a], v[d] - v[a])
        n[a] += fn; n[b] += fn; n[d] += fn
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    return v, n, np.clip(np.array(c), 0, 1), t


def write(out_dir, name, model):
    """One model, or its versions (whole, ".LOD1", ".LOD2") tagged as bake_models.py tags them (lod * 10), so
    render_look.py picks them by distance as SceneryView does; all matte (part 6), as ComicMaterials.SetMatte."""
    versions = model if isinstance(model, list) else [model]
    rows = []
    for lod, (v, n, c, t) in enumerate(versions):
        for tri in t:
            # Saguaro.cs and Palm.cs wind them as Unity does, clockwise seen from the front: the opposite of the baked
            # models render_look.py's GL front face is set for, as Core's bridges are, so each is turned here. Handed
            # over as they were (until 16 Dec 2026, on the claim that the two windings agree), the preview culled every
            # trunk's near side and drew the inside of its far one, facing away: a saguaro near black whichever way the
            # sun stood (page 8 at 3,640 m, 15-35 of 255 with the sun behind the camera).
            for i in (tri[0], tri[2], tri[1]):
                rows.append((*v[i], *n[i], *c[i], 0.0, 0.0, 6.0, 0.0, lod * 10.0, 0.0, 0.0))
    with open(os.path.join(out_dir, name + ".bin"), "wb") as fh:
        fh.write(struct.pack("<i", len(rows)))
        for r in rows:
            fh.write(struct.pack("<16f", *r))
    open(os.path.join(out_dir, name + ".tex"), "w").close()
    print("drew", name, " / ".join(str(len(x[3])) for x in versions), "tris")


MODELS = {k: (lambda k=k: saguaro(k)) for k in KINDS}
MODELS.update({k: (lambda k=k: [palm(k, lod) for lod in range(3)]) for k in PALMS})

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name in sys.argv[2:] or MODELS:
        write(out, name, MODELS[name]())
