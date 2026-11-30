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
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import derived_normal  # noqa: E402
from photo_lib import even_light, load_rgb, seam_score, seamless  # noqa: E402

SRC = os.path.join(ROOT, "art", "references", "ground")
OUT = os.path.join(ROOT, "Assets", "OneLastDrive", "Resources", "Ground")
SIZE = 1024

# The layers GroundPlan.cs names (the game loads them by name).
LAYERS = ["ground_soil_cornrows", "ground_soil_disked", "ground_corn_stubble", "ground_verge_mown", "ground_lawn_farmyard",
          "ground_gravel_county", "ground_shoulder_gravel", "ground_asphalt_old", "ground_town_lot", "ground_red_dirt",
          "ground_red_plowed", "ground_wheat_stubble", "ground_shortgrass"]


def build(name):
    a = load_rgb(os.path.join(SRC, name + ".png"), (SIZE, SIZE))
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
