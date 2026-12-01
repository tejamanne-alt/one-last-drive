"""The spread's two pictures (docs/PAGES.md, "The spread"): the colour script as it is, and the same drawn in pencil on
warm paper (a colour-dodge sketch: the grey over a blurred inverse, then graphite on the paper's tone)."""
import sys
import numpy as np
from PIL import Image, ImageFilter

src, out_colour, out_pencil = sys.argv[1], sys.argv[2], sys.argv[3]
img = Image.open(src).convert("RGB")
img.save(out_colour, quality=90)
grey = np.asarray(img.convert("L"), dtype=np.float32)
blur = np.asarray(Image.fromarray(255 - grey.astype(np.uint8)).filter(ImageFilter.GaussianBlur(9)), dtype=np.float32)
sketch = np.clip(grey * 255.0 / np.maximum(1.0, 255.0 - blur), 0, 255) / 255.0
# Deepen the lines a little and keep some of the tone underneath, so a night panel isn't left blank.
sketch = np.clip(sketch ** 2.2 * 0.8 + (grey / 255.0) * 0.2, 0, 1)
paper = np.array([0.95, 0.91, 0.82]); graphite = np.array([0.24, 0.24, 0.27])
rgb = graphite[None, None, :] + (paper - graphite)[None, None, :] * sketch[..., None]
Image.fromarray((rgb * 255).astype(np.uint8)).save(out_pencil, quality=88)
print("pencil", out_pencil, img.size)
