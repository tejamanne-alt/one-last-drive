"""Generate the shared 256 x 256 detail atlas (8 x 8 cells of 32 px).

Every model multiplies its vertex colours by this texture (UV0), so the cells
are greyscale detail: grime, rust, wood grain, brick, and so on. The cell
layout is the table in docs/ASSET_CONTRACT.md and ``kit_lib.CELLS``.

Deterministic: the same seed always writes the same bytes.

    python tools/blender/atlas.py
"""

from __future__ import annotations

import os
import struct
import sys
import zlib

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit_lib import ATLAS_PATH, ATLAS_SIZE, CELL_PX  # noqa: E402

C = CELL_PX


def _noise(rng, scale=1.0):
    return rng.random((C, C)) * scale


def _blur(a, k=1):
    out = a.copy()
    for _ in range(k):
        out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) + np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5.0
    return out


def cell_flat(rng):
    return np.full((C, C), 1.0)


def cell_grime(rng):
    y = np.linspace(0, 1, C)[:, None]  # 0 top .. 1 bottom
    g = (1.0 - 0.32 * y ** 1.6) * np.ones((C, C))
    blot = _blur(rng.random((C, C)), 3)
    g -= 0.10 * (blot > 0.55) * y
    return np.clip(g + (_noise(rng, 0.05) - 0.025), 0, 1) * np.ones((C, C))


def cell_rust(rng):
    base = 0.93 + _noise(rng, 0.07)
    spots = _blur(rng.random((C, C)), 2)
    base -= 0.28 * (spots > 0.62)
    base -= 0.12 * ((spots > 0.56) & (spots <= 0.62))
    # a few scratches
    for _ in range(4):
        r = rng.integers(0, C)
        c0 = rng.integers(0, C // 2)
        length = rng.integers(8, C - 4)
        for k in range(length):
            rr = (r + k // 4) % C
            cc = (c0 + k) % C
            base[rr, cc] = 1.0
    return np.clip(base, 0, 1)


def cell_wood(rng):
    yy, xx = np.mgrid[0:C, 0:C]
    wave = np.sin((yy + 2.0 * np.sin(xx / 5.0)) * 0.9) * 0.5 + 0.5
    g = 0.80 + 0.15 * wave + _noise(rng, 0.05)
    g[(yy % 11) == 0] -= 0.18  # plank seams
    return np.clip(g, 0, 1)


def cell_brick(rng):
    g = np.full((C, C), 0.97)  # mortar
    bh = 6
    bw = 12
    for row in range(0, C, bh):
        off = (row // bh % 2) * (bw // 2)
        for col in range(-bw, C, bw):
            shade_v = 0.72 + rng.random() * 0.12
            r0 = row + 1
            r1 = min(C, row + bh)
            c0 = max(0, col + off + 1)
            c1 = min(C, col + off + bw)
            if c1 > c0:
                g[r0:r1, c0:c1] = shade_v
    return np.clip(g + (_noise(rng, 0.04) - 0.02), 0, 1)


def cell_corrugated(rng):
    xx = np.arange(C)[None, :]
    g = 0.78 + 0.22 * (0.5 + 0.5 * np.cos(xx * 2 * np.pi / 6.0))
    return np.clip(g * np.ones((C, 1)) + (_noise(rng, 0.03) - 0.015), 0, 1)


def cell_window(rng):
    g = np.full((C, C), 0.42)  # panes
    yy, xx = np.mgrid[0:C, 0:C]
    frame = (xx < 3) | (xx >= C - 3) | (yy < 3) | (yy >= C - 3) | (abs(xx - C / 2 + 0.5) < 1.6) | (abs(yy - C / 2 + 0.5) < 1.6)
    g[frame] = 1.0
    # a highlight streak on each pane
    g[((xx - yy) % 16 == 5) & ~frame] = 0.62
    return g


def cell_tread(rng):
    yy, xx = np.mgrid[0:C, 0:C]
    chevron = ((yy + np.abs(xx - C / 2) * 0.8) % 8) < 3.2
    g = np.where(chevron, 0.55, 1.0)
    g[:, :2] = 0.85
    g[:, -2:] = 0.85
    return g


def cell_asphalt(rng):
    g = 0.86 + _noise(rng, 0.14)
    g[rng.random((C, C)) > 0.93] = 1.0
    g[rng.random((C, C)) > 0.95] = 0.7
    return np.clip(g, 0, 1)


def cell_dirt(rng):
    g = 0.84 + 0.12 * _blur(rng.random((C, C)), 1)
    g[rng.random((C, C)) > 0.94] = 0.68
    return np.clip(g, 0, 1)


def cell_grass(rng):
    g = np.full((C, C), 0.9)
    for _ in range(46):
        x = rng.integers(0, C)
        y0 = rng.integers(0, C)
        length = rng.integers(4, 12)
        v = 0.66 + rng.random() * 0.2
        for k in range(length):
            g[(y0 + k) % C, (x + k // 5) % C] = v
    return np.clip(g, 0, 1)


def cell_fabric(rng):
    yy, xx = np.mgrid[0:C, 0:C]
    weave = ((xx // 2 + yy // 2) % 2) * 0.08
    return np.clip(0.9 + weave + (_noise(rng, 0.03) - 0.015), 0, 1)


def cell_stripes(rng):
    xx = np.arange(C)[None, :] * np.ones((C, 1))
    g = np.full((C, C), 0.62)
    g[(xx >= 7) & (xx < 13)] = 1.0
    g[(xx >= 19) & (xx < 25)] = 1.0
    return g


def cell_checker(rng):
    yy, xx = np.mgrid[0:C, 0:C]
    return np.where(((xx // 8) + (yy // 8)) % 2 == 0, 1.0, 0.25)


def cell_siding(rng):
    yy = np.arange(C)[:, None] * np.ones((1, C))
    g = 0.95 - 0.10 * ((yy % 6) / 5.0)
    g[(yy % 6) == 5] = 0.70
    return np.clip(g + (_noise(rng, 0.03) - 0.015), 0, 1)


def cell_rivets(rng):
    yy, xx = np.mgrid[0:C, 0:C]
    g = np.full((C, C), 0.92) + (_noise(rng, 0.04) - 0.02)
    seam = (xx % 16 == 0) | (yy % 16 == 0)
    g[seam] = 0.62
    for cy in range(4, C, 8):
        for cx in range(4, C, 8):
            d = (xx - cx) ** 2 + (yy - cy) ** 2
            g[d <= 2] = 0.66
            g[(d <= 2) & (yy < cy)] = 1.0
    return np.clip(g, 0, 1)


LAYOUT = {
    (0, 0): cell_flat,
    (1, 0): cell_grime,
    (2, 0): cell_rust,
    (3, 0): cell_wood,
    (4, 0): cell_brick,
    (5, 0): cell_corrugated,
    (6, 0): cell_window,
    (7, 0): cell_tread,
    (0, 1): cell_asphalt,
    (1, 1): cell_dirt,
    (2, 1): cell_grass,
    (3, 1): cell_fabric,
    (4, 1): cell_stripes,
    (5, 1): cell_checker,
    (6, 1): cell_siding,
    (7, 1): cell_rivets,
}


def build_atlas(seed=66):
    img = np.ones((ATLAS_SIZE, ATLAS_SIZE), dtype=np.float64)
    for (col, row), fn in LAYOUT.items():
        rng = np.random.default_rng(seed + col * 17 + row * 131)
        img[row * C:(row + 1) * C, col * C:(col + 1) * C] = np.clip(fn(rng), 0, 1)
    return img


def write_png(path, grey):
    """Write an RGB PNG (8 bit) without any image library."""
    h, w = grey.shape
    rgb = np.repeat((np.clip(grey, 0, 1) * 255 + 0.5).astype(np.uint8)[:, :, None], 3, axis=2)
    raw = b"".join(b"\x00" + rgb[y].tobytes() for y in range(h))

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9))
    png += chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as fh:
        fh.write(png)


def main():
    write_png(ATLAS_PATH, build_atlas())
    print("atlas ->", os.path.relpath(ATLAS_PATH))


if __name__ == "__main__":
    main()
