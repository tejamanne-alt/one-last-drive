"""The ground close to the car, from the owner's photographs (owner, 29 Nov 2026: "added images for all items under
Ground: soil, gravel and grass ... use them effectively in the demo levels").

Each photo (art/references/ground/<name>.png, from the prompt sheet's Ground cards, seen straight down) becomes a game
tile in Assets/OneLastDrive/Resources/Ground/:
  - seamless: the photo blended with itself moved half a tile, so its edges meet whatever the image tool left (they
    came in 1.3 to 2.7 times a normal step apart at the wrap);
  - lit evenly: the photo's broad light and vignette taken out (its own colours kept), so a repeat doesn't show as a
    patch of brighter ground;
  - 1024 x 1024, as <name>_color.jpg, with <name>_normal.jpg beside it (derived_normal.py: the dark gaps between clods,
    stones and blades are the recesses).
Core/GroundPlan.cs says which lies where; the game builds them into texture arrays (Game/Rendering/GroundPhotos.cs) and
the ground and road shaders lay each at its real size near the car (ComicGroundPaint.cginc, ComicRoadPaint.cginc). The
cloud preview reads the same files.

    python3 -I tools/textures/ground_tiles.py          # all the layers the demo levels use
"""
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "blender"))
import derived_normal  # noqa: E402

SRC = os.path.join(ROOT, "art", "references", "ground")
OUT = os.path.join(ROOT, "Assets", "OneLastDrive", "Resources", "Ground")
SIZE = 1024

# The layers GroundPlan.cs names (the game loads them by name).
LAYERS = ["ground_soil_cornrows", "ground_soil_disked", "ground_corn_stubble", "ground_verge_mown", "ground_lawn_farmyard",
          "ground_gravel_county", "ground_shoulder_gravel", "ground_asphalt_old", "ground_town_lot", "ground_red_dirt",
          "ground_red_plowed", "ground_wheat_stubble", "ground_shortgrass"]


def _blur(a, r):
    """Box blur, twice (near enough a Gaussian), wrapping round: the tile repeats, so its edges are neighbours."""
    for _ in range(2):
        for axis in (0, 1):
            c = np.cumsum(np.concatenate([np.take(a, range(-r - 1, 0), axis=axis), a, np.take(a, range(r), axis=axis)],
                                         axis=axis), axis=axis)
            n = a.shape[axis]
            a = (np.take(c, range(2 * r + 1, 2 * r + 1 + n), axis=axis) - np.take(c, range(0, n), axis=axis)) / (2 * r + 1)
    return a


def seamless(a):
    """The tile blended with itself moved half a tile: the moved copy's edges come from the middle of the photo, so they
    meet across the wrap; it takes over near the edges, the photo itself keeps the middle."""
    h, w = a.shape[:2]
    moved = np.roll(np.roll(a, h // 2, axis=0), w // 2, axis=1)
    y = np.minimum(np.arange(h), h - 1 - np.arange(h)) / (h / 2)
    x = np.minimum(np.arange(w), w - 1 - np.arange(w)) / (w / 2)
    d = np.minimum(y[:, None], x[None, :])                          # 0 at an edge, 1 in the middle
    keep = np.clip((d - 0.12) / 0.3, 0, 1)
    keep = keep * keep * (3 - 2 * keep)
    return a * keep[..., None] + moved * (1 - keep[..., None])


def even_light(a):
    """The photo's broad light and vignette out, its colour and fine light kept."""
    lum = a[..., 0] * 0.3 + a[..., 1] * 0.55 + a[..., 2] * 0.15
    broad = _blur(lum, a.shape[0] // 8)
    return np.clip(a * (lum.mean() / np.maximum(broad, 1e-3))[..., None], 0, 1)


def seam_score(a):
    """How far the wrapped edges jump, against a normal step between neighbouring pixels (1: seamless)."""
    inner = np.abs(np.diff(a, axis=1)).mean()
    return float(np.abs(a[:, 0] - a[:, -1]).mean() / inner), float(np.abs(a[0] - a[-1]).mean() / np.abs(np.diff(a, axis=0)).mean())


def build(name):
    img = Image.open(os.path.join(SRC, name + ".png")).convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)
    a = np.asarray(img, np.float32) / 255.0
    before = seam_score(a)
    a = even_light(seamless(a))
    after = seam_score(a)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(OUT, name + "_color.jpg"), quality=90)
    Image.fromarray(derived_normal.normal_from_colour(a, strength=2.5, detail=4), "RGB").save(
        os.path.join(OUT, name + "_normal.jpg"), quality=92)
    print(f"{name:24} seams {before[0]:.1f}/{before[1]:.1f} -> {after[0]:.1f}/{after[1]:.1f}")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for n in (sys.argv[1:] or LAYERS):
        build(n)
