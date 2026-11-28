# Ported from the kick-off repository's buildings kit (tools/blender/kit_buildings_signs.py, same author), for the
# route66 structures (route66_structures.py). Changes from the original are noted where they matter.
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from bk_geo import REG, reg_px

LATIN = ['/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf', '/usr/share/fonts/opentype/inter/Inter-ExtraBold.otf',
         '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf']
LATIN_SOFT = ['/usr/share/fonts/opentype/inter/InterDisplay-SemiBold.otf', '/usr/share/fonts/opentype/inter/Inter-SemiBold.otf'] + LATIN

def _font(paths, size):
    for p in paths:
        if os.path.exists(p):
            try:
                return ImageFont.truetype(p, size)
            except OSError:
                continue
    return None


def _c(rgb):
    return tuple(int(round(255 * max(0.0, min(1.0, v)))) for v in rgb)


def text(dr, xy, s, paths, size, fill, anchor='mm', spacing=0):
    """Draw s centred on xy (anchor), shrinking it until it fits; nothing without a font."""
    f = _font(paths, size)
    if f is None: return
    if spacing:
        # letter-spaced: lay the characters out one by one
        widths = [dr.textlength(ch, font=f) for ch in s]
        tot = sum(widths) + spacing * (len(s) - 1)
        x = xy[0] - tot / 2 if anchor[0] == 'm' else xy[0]
        for ch, w in zip(s, widths):
            dr.text((x, xy[1]), ch, font=f, fill=_c(fill), anchor='l' + anchor[1])
            x += w + spacing
        return
    dr.text(xy, s, font=f, fill=_c(fill), anchor=anchor)


def fit(dr, s, paths, size, maxw):
    f = _font(paths, size)
    while f is not None and size > 8 and dr.textlength(s, font=f) > maxw:
        size -= 1; f = _font(paths, size)
    return size


def put_pil(img, name, draw, bg, pad=6, ss=3):
    """Draw a tile with PIL at ss x supersampling (draw(dr, w, h, k) gets the scale k), shrink it
    into the region and repeat its edge pixels into the bleed."""
    if name not in REG: return
    x0, y0, x1, y1 = reg_px(name)
    w, h = x1 - x0, y1 - y0
    im = Image.new('RGB', (w * ss, h * ss), _c(bg))
    dr = ImageDraw.Draw(im)
    draw(dr, w * ss, h * ss, ss)
    im = im.resize((w, h), Image.LANCZOS)
    a = np.asarray(im, np.float32) / 255.0
    H, W = img.shape[:2]
    a = np.pad(a, ((pad, pad), (pad, pad), (0, 0)), mode='edge')
    ya, xa = y0 - pad, x0 - pad
    cy0, cx0 = max(0, -ya), max(0, -xa)
    cy1 = a.shape[0] - max(0, ya + a.shape[0] - H); cx1 = a.shape[1] - max(0, xa + a.shape[1] - W)
    img[ya + cy0:ya + cy1, xa + cx0:xa + cx1] = a[cy0:cy1, cx0:cx1]


