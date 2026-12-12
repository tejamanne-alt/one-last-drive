"""Every vehicle's lamp lenses as ComicToon glows them, in numbers, from the shipped maps.

Rule B8 of docs/LEARNINGS.md: work a lamp colour rule out on every car's maps at once, in numbers, before sending it
to Unity (tail lights took five tries, each rule tried on one car and broken on another, 3 Dec 2026).

For each vehicle whose manifest says "lenses": true, the lens texels (the surface map's red, as ComicToon reads it)
are split into tail (red) and head (the rest), glowed as ComicToon.OLD_LensGlow does (1.6 times the map, pushed from
grey to a saturation of 0.85 at most), and reported: texel count, mean glow (linear), mean saturation, the share
over 1.0 (bloom, or a flat bar if most of a segmented lens), and for tails the share that glows pale (the salmon
and pink of 3 Dec 2026).

    python3 -I tools/review/lens_glow.py Assets/OneLastDrive/Resources/Models/cars
"""
import glob
import json
import os
import sys

import numpy as np
from PIL import Image


def glow(a):
    """ComicToon.OLD_LensGlow on linear colours, one per row."""
    l = a @ np.array([0.299, 0.587, 0.114])
    hi, lo = a.max(-1), a.min(-1)
    d = (hi - lo) - 0.85 * (hi - l)
    f = np.where(d > 1e-4, 0.85 * l / np.maximum(d, 1e-4), 2.0)
    f = np.clip(f, 1.0, np.maximum(np.minimum(2.0, l / np.maximum(l - lo, 1e-4)), 1.0))
    return (l[:, None] + (a - l[:, None]) * f[:, None]) * 1.6


def linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def load(path, size=None):
    im = Image.open(path).convert("RGB")
    if size is not None and im.size != size:
        im = im.resize(size, Image.NEAREST)
    return np.asarray(im, np.float32) / 255


def main(root):
    for js in sorted(glob.glob(os.path.join(root, "*.json"))):
        m = json.load(open(js))
        if not m.get("lenses"):
            continue
        n = m["name"]
        col = load(os.path.join(root, n + "_color.jpg"))
        sur = load(os.path.join(root, n + "_surface.jpg"), col.shape[1::-1])
        a = linear(col[np.clip((sur[..., 0] - 0.1) * 1.25, 0, 1) > 0.5])
        hi, lo = a.max(-1), a.min(-1)
        sat = (hi - lo) / np.maximum(hi, 1e-4)
        red = (a[:, 0] >= hi - 1e-6) & (sat > 0.35) & (a[:, 1] < 0.75 * a[:, 0])
        out = []
        for name, sel in (("tail", red), ("head", ~red)):
            if not sel.any():
                out.append(name + ": none")
                continue
            g = glow(a[sel])
            gs = (g.max(-1) - g.min(-1)) / np.maximum(g.max(-1), 1e-4)
            line = "%s: %6d texels, glow %s, saturation %.2f, over 1.0 %3.0f%%" % (
                name, sel.sum(), np.round(g.mean(0), 2), gs.mean(), 100 * (g.max(-1) > 1.0).mean())
            if name == "tail":
                line += ", pale %3.0f%%" % (100 * ((gs < 0.45) & (g.max(-1) > 0.3)).mean())
            out.append(line)
        print("%-22s %s" % (n, " | ".join(out)))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/OneLastDrive/Resources/Models/cars")
