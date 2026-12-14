"""
Writes the models the game draws in code (no FBX to bake) in bake_models.py's format, so render_look.py can draw them:
the saguaros (Game/Saguaro.cs), all five kinds. The shapes and colours are ported line for line; keep them in step
with the C#.

    python3 tools/preview/drawn_models.py <out dir> [saguaro saguaro_young ...]
"""
import math
import os
import struct
import sys

import numpy as np


def _tube(v, c, t, path, r0, r1, sides=24, ribs=12):
    """Saguaro.Tube: a ribbed tube along a path, rounded at its end (Unity's axes)."""
    green, groove, crown, spines = (0.44, 0.47, 0.25), (0.29, 0.31, 0.17), (0.58, 0.56, 0.34), (0.62, 0.6, 0.42)
    path = [np.array(p, dtype=np.float64) for p in path]
    rings = []
    for i, p in enumerate(path):
        d = (path[i + 1] - p) if i + 1 < len(path) else (p - path[i - 1])
        d = d / np.linalg.norm(d)
        rings.append((p, d, r0 + (r1 - r0) * i / (len(path) - 1), 0.0))
    end = rings[-1]
    for a in (0.45, 0.8, 0.97):
        rings.append((end[0] + end[1] * end[2] * math.sin(a * math.pi * 0.5), end[1], end[2] * math.cos(a * math.pi * 0.5) + 0.01, a))
    start = len(v)
    for at, d, r, cr in rings:
        ref = np.array([0, 0, 1.0]) if abs(d[1]) > 0.9 else np.array([0, 1.0, 0])
        side = np.cross(d, ref)
        side /= np.linalg.norm(side)
        up = np.cross(side, d)
        for s in range(sides + 1):
            ang = s / sides * math.pi * 2
            rib = math.cos(ang * ribs)
            rad = r * (1 + 0.07 * rib)
            v.append(at + (side * math.cos(ang) + up * math.sin(ang)) * rad)
            k = 0.5 + 0.5 * rib
            col = [groove[j] + (green[j] - groove[j]) * k for j in range(3)]
            if ribs > 0:
                sp = min(max(rib - 0.7, 0.0), 1.0) * 0.8
                col = [col[j] + (spines[j] - col[j]) * sp for j in range(3)]
            c.append([col[j] + (crown[j] - col[j]) * cr for j in range(3)])
    for ri in range(len(rings) - 1):
        for s in range(sides):
            a = start + ri * (sides + 1) + s
            b = a + sides + 1
            t += [(a, b, a + 1), (a + 1, b, b + 1)]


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
    _tube(v, c, t, [(0, 0, 0), (0, height * 0.45, 0), (0, height, 0)], 0.34, 0.3)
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


def write(out_dir, name, model):
    v, n, c, t = model
    rows = []
    for tri in t:
        # Unity's winding is clockwise seen from the front; bake_models.py hands over Blender's (counter-clockwise)
        # with x mirrored, which is the same thing, so hand Unity's triangles over as they are.
        for i in tri:
            rows.append((*v[i], *n[i], *c[i], 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0))
    with open(os.path.join(out_dir, name + ".bin"), "wb") as fh:
        fh.write(struct.pack("<i", len(rows)))
        for r in rows:
            fh.write(struct.pack("<16f", *r))
    open(os.path.join(out_dir, name + ".tex"), "w").close()
    print("drew", name, len(t), "tris")


MODELS = {k: (lambda k=k: saguaro(k)) for k in KINDS}

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name in sys.argv[2:] or MODELS:
        write(out, name, MODELS[name]())
