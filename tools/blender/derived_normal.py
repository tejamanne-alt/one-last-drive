"""Relief for the part-built buildings, from their own colour maps (owner, 29 Nov 2026: "The grass, soil, and buildings
are not good. Their textures are very bad").

The route66 kit paints each building's walls, roofs and trim into one colour atlas (r66_common.build) but gave them no
normal map, so brick, siding, shingles and window frames shaded as if painted on glass, and under a low sun a store
front read as a flat box. In those maps the dark lines are the recesses (mortar, the shadow under a board, the gap
round a window), so the luminance's fine detail is a fair height: high-passed (the broad tone and the dirt streaks
left out), its slope is the normal. Written beside the colour map as <name>_normal.jpg, tangent space, +Y up (as the
Meshy models' maps), which ComicToon and the cloud preview already read.

    python3 -I tools/blender/derived_normal.py <colour map> [...]       # writes <name>_normal.jpg beside each
r66_common.build calls normal_from_colour on each atlas it writes, so a rebuild keeps them in step.
"""
import os
import sys

import numpy as np
from PIL import Image


def _box(a, r, axis):
    """A running mean of width 2r+1 along an axis, edges clamped."""
    pad = [(0, 0)] * a.ndim
    pad[axis] = (r + 1, r)
    c = np.cumsum(np.pad(a, pad, mode="edge"), axis=axis)
    n = a.shape[axis]
    hi = np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=axis)
    lo = np.take(c, np.arange(0, n), axis=axis)
    return (hi - lo) / (2 * r + 1)


def _blur(a, r):
    for _ in range(2):          # two box passes: near enough a Gaussian
        a = _box(_box(a, r, 0), r, 1)
    return a


def normal_from_colour(rgb, strength=3.0, detail=3, smooth=1):
    """rgb: float HxWx3 in 0..1. Returns the normal map as uint8 HxWx3. detail: the high-pass radius in pixels (relief
    only from features up to about that size: mortar, board edges, frames); strength: how deep they read."""
    lum = rgb[..., 0] * 0.3 + rgb[..., 1] * 0.55 + rgb[..., 2] * 0.15
    h = lum - _blur(lum, detail)
    h = _blur(h, smooth) if smooth > 0 else h
    h = np.clip(h, -0.25, 0.25)
    gy, gx = np.gradient(h)                 # per pixel, down the rows and across the columns
    # u runs with the columns and v up the image (against the rows): dh/du = gx, dh/dv = -gy.
    n = np.stack([-strength * gx, strength * gy, np.ones_like(h)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return (np.clip(n * 0.5 + 0.5, 0, 1) * 255 + 0.5).astype(np.uint8)


def write_for(colour_path):
    rgb = np.asarray(Image.open(colour_path).convert("RGB"), np.float32) / 255.0
    out = colour_path.replace("_color.", "_normal.").rsplit(".", 1)[0] + ".jpg"
    Image.fromarray(normal_from_colour(rgb), "RGB").save(out, quality=92)
    return out


if __name__ == "__main__":
    for p in sys.argv[1:]:
        print(write_for(p))
