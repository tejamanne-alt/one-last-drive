"""
Writes the models the game draws in code (no FBX to bake) in bake_models.py's format, so render_look.py can draw them:
the saguaro (Game/Saguaro.cs). The shapes and colours are ported line for line; keep them in step with the C#.

    python3 tools/preview/drawn_models.py <out dir> [saguaro]
"""
import math
import os
import struct
import sys

import numpy as np


def _tube(v, c, t, path, r0, r1, sides=24, ribs=12):
    """Saguaro.Tube: a ribbed tube along a path, rounded at its end (Unity's axes)."""
    green, groove, crown = (0.44, 0.47, 0.25), (0.29, 0.31, 0.17), (0.58, 0.56, 0.34)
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
            c.append([col[j] + (crown[j] - col[j]) * cr for j in range(3)])
    for ri in range(len(rings) - 1):
        for s in range(sides):
            a = start + ri * (sides + 1) + s
            b = a + sides + 1
            t += [(a, b, a + 1), (a + 1, b, b + 1)]


def saguaro():
    v, c, t = [], [], []
    _tube(v, c, t, [(0, 0, 0), (0, 3, 0), (0, 6.6, 0)], 0.34, 0.3)
    _tube(v, c, t, [(0.1, 2.9, 0), (0.75, 3.0, 0), (1.05, 3.35, 0), (1.12, 4, 0), (1.12, 5.2, 0)], 0.22, 0.2)
    _tube(v, c, t, [(-0.1, 3.8, 0.05), (-0.62, 3.9, 0.18), (-0.86, 4.25, 0.24), (-0.9, 4.9, 0.25), (-0.9, 5.8, 0.25)], 0.2, 0.18)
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


MODELS = {"saguaro": saguaro}

if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name in sys.argv[2:] or MODELS:
        write(out, name, MODELS[name]())
