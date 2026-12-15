"""The owner's reference photographs made fit for the game (owner, 29 Nov 2026: "by using all these from recent commits,
use them effectively in the demo levels"). Plain numpy and Pillow, so both the textures tools and Blender's Python
(tools/blender/r66_trees.py) use it.

Tiles (ground_tiles.py, the barks):
  - seamless(): the photo blended with itself moved half a tile, so its wrapped edges meet;
  - even_light(): its broad light and vignette out, its colour and fine light kept.
Cut-outs (the leaf, twig, corn and grass cards), from the sheets drawn on flat magenta, 2 by 2 or four in a row:
  - cutout(): the magenta keyed out, each part-plant pixel's colour taken from the plant round it and its cover from
    where it lies between that and the magenta (half a grass sheet's plant pixels are part magenta: keyed on
    magenta-ness alone, every seed stem and plume came out pink);
  - quarters() / columns(): the sheet's four pieces, each with its foot (where its stem or base meets the ground);
  - stand(): a piece in a card's cell, at the sheet's own scale, its foot on the cell's bottom middle;
  - cluster(): several sprays fanned from one twig into a cell, at their real size, the back ones in shade;
  - row(): plants standing side by side, as a run of a corn row;
  - tone(): a cut-out's leaves taken to a measured lightness and saturation (a sheet's leaves can be lit brighter and
    yellower than a leaf is).
A model's colour map (r66_trees.py's atlases), saved:
  - finish_atlas(): the clear pixels' colour filled from the leaves round them, and the bark strip made clear.
Images here are float RGBA arrays, colour not premultiplied, 0..1, rows from the top.
"""
import numpy as np
from PIL import Image, ImageFilter


# ------------------------------------------------------------------------------------------------------------- tiles

def blur(a, r):
    """Box blur, twice (near enough a Gaussian), wrapping round: a tile repeats, so its edges are neighbours."""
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
    broad = blur(lum, a.shape[0] // 8)
    return np.clip(a * (lum.mean() / np.maximum(broad, 1e-3))[..., None], 0, 1)


def seam_score(a):
    """How far the wrapped edges jump, against a normal step between neighbouring pixels (1: seamless)."""
    inner = np.abs(np.diff(a, axis=1)).mean()
    return float(np.abs(a[:, 0] - a[:, -1]).mean() / inner), float(np.abs(a[0] - a[-1]).mean() / np.abs(np.diff(a, axis=0)).mean())


def load_rgb(path, size=None):
    img = Image.open(path).convert("RGB")
    if size:
        img = img.resize(size, Image.LANCZOS)
    return np.asarray(img, np.float32) / 255.0


def bark_strip(path, width=256, height=1024, across=2):
    """A tree's bark strip (r66_trees.tubes: the strip's width once round a limb, its height twice round it up the
    limb, mirrored there). The photo, made seamless, `across` times round and twice that up, each copy stretched to
    twice its height so the bark keeps its own proportions on the limb. uint8 RGB."""
    a = even_light(seamless(load_rgb(path)))
    tw, th = width // across, height // (2 * across)
    tile = np.asarray(Image.fromarray((a * 255 + 0.5).astype(np.uint8)).resize((tw, th), Image.LANCZOS))
    return np.tile(tile, (2 * across, across, 1))


# --------------------------------------------------------------------------------------------------------- cut-outs

def _despill(c):
    """No plant here is magenta (min(r, b) above g): whatever is, is the background's light; it comes off r and b."""
    spill = np.maximum(0.0, np.minimum(c[..., 0], c[..., 2]) - c[..., 1])[..., None]
    return np.concatenate([c[..., :1] - spill, c[..., 1:2], c[..., 2:3] - spill], -1)


def _no_pink(c):
    """Pinks and reds pulled to straw and copper. No plant on these sheets is pink (their prompts ask for straw-gold
    seed heads, copper bluestem, brown seed heads); the image tool painted the magenta's cast into them, and under a
    low sun or the moon a verge of it glowed pink. Hues from magenta (300 degrees) round to red (15) go to 28 (straw,
    copper), the most magenta of them a little greyer; every other hue (greens, yellows, browns, the blue chicory)
    stays as it is."""
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    mx, mn = c.max(-1), c.min(-1)
    d = mx - mn
    safe = np.maximum(d, 1e-6)
    h = np.where(mx == r, ((g - b) / safe) % 6, np.where(mx == g, (b - r) / safe + 2, (r - g) / safe + 4)) * 60.0
    h = np.where(h > 180, h - 360, h)                       # -180..180: the pink band is -60..15
    w = np.clip((h + 70) / 15, 0, 1) * np.clip((22 - h) / 7, 0, 1) * np.clip(d / 0.08, 0, 1)
    hn = h + (28 - h) * w
    sat = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0) * (1 - 0.3 * w * np.clip(-h / 60, 0, 1))
    # Back from hue, saturation and value (mx) to RGB.
    hn = hn % 360 / 60.0
    i = np.floor(hn).astype(int) % 6
    f = hn - np.floor(hn)
    p_, q, t = mx * (1 - sat), mx * (1 - sat * f), mx * (1 - sat * (1 - f))
    out = np.stack([np.choose(i, [mx, q, p_, p_, t, mx]), np.choose(i, [t, mx, mx, q, p_, p_]),
                    np.choose(i, [p_, p_, t, mx, mx, q])], -1)
    return np.where((w > 0)[..., None], out, c)


def _fill(colour, known, radii=(2, 5, 12, 30, 80)):
    """The colour of the `known` pixels spread to the rest from the nearest of them (a normalised blur, finest first)."""
    out = np.where(known[..., None], colour, 0.0)
    have = known.astype(np.float32)
    for r in radii:
        num = blur(np.where(known[..., None], colour, 0.0), r)
        den = blur(known.astype(np.float32), r)[..., None]
        ok = (den[..., 0] > 0.01) & (have < 0.5)
        out[ok] = (num / np.maximum(den, 1e-6))[ok]
        have[ok] = 1.0
    return out


def cutout(path):
    """The sheet as RGBA, its magenta background clear (a pull, as a compositor keys a screen). Thin stems, seed heads
    and leaf edges are part plant, part magenta: half of a grass sheet's plant pixels are, and the plant's own colour
    can't be read from one. So a pixel is plant for sure where it has no magenta in it (blue under green: every green,
    straw and brown) or is too bright in green to be much magenta (white and pale flowers); every other pixel takes
    its plant's colour from the sure ones round it, and how much of it is plant is where it lies between the
    magenta and that colour (never less than its green says: the magenta has none). Its own colour is then unmixed
    and despilled, and trusted as its plant shows through."""
    c = load_rgb(path)
    corners = np.concatenate([c[:8, :8], c[:8, -8:], c[-8:, :8], c[-8:, -8:]]).reshape(-1, 3)
    m = np.median(corners, 0)
    mag = np.minimum(c[..., 0], c[..., 2]) - c[..., 1]
    full = float(np.minimum(m[0], m[2]) - m[1])
    sure = (mag < -0.02) | (c[..., 1] > 0.7)
    clear = mag > full - 0.1
    plant = _fill(_despill(c), sure)
    d = plant - m
    a = np.sum((c - m) * d, -1) / np.maximum(np.sum(d * d, -1), 1e-4)
    a = np.clip(np.maximum(a, c[..., 1]), 0, 1)
    a = np.where(sure, 1.0, np.where(clear, 0.0, a))
    own = _despill((c - (1 - a[..., None]) * m) / np.maximum(a[..., None], 1e-3))
    t = np.clip((a - 0.5) / 0.4, 0, 1)[..., None]
    f = _no_pink(np.clip(plant + (own - plant) * t * t * (3 - 2 * t), 0, 1))
    return np.concatenate([np.clip(f, 0, 1), a[..., None]], -1)


def _foot(piece):
    """Where a piece meets the ground: the middle of its lowest rows, (x, y) in pixels."""
    a = piece[..., 3]
    rows = np.nonzero(a.max(1) > 0.5)[0]
    bottom = rows[-1]
    band = a[max(0, bottom - max(3, len(rows) // 25)):bottom + 1]
    xs = np.nonzero(band.max(0) > 0.5)[0]
    return float(np.average(np.arange(band.shape[1]), weights=band.sum(0) + 1e-6)) if len(xs) else piece.shape[1] / 2, float(bottom)


def quarters(sheet):
    """The four pieces of a 2 by 2 sheet: (piece, foot), top left, top right, bottom left, bottom right."""
    h, w = sheet.shape[:2]
    out = []
    for y0, x0 in ((0, 0), (0, w // 2), (h // 2, 0), (h // 2, w // 2)):
        p = sheet[y0:y0 + h // 2, x0:x0 + w // 2].copy()
        out.append((p, _foot(p)))
    return out


def columns(sheet, n=4):
    """The pieces of a sheet of n plants standing in a row, split down the emptiest column near each boundary."""
    h, w = sheet.shape[:2]
    cover = sheet[..., 3].sum(0)
    cuts = [0]
    for k in range(1, n):
        lo, hi = int(w * (k - 0.25) / n), int(w * (k + 0.25) / n)
        cuts.append(lo + int(np.argmin(cover[lo:hi])))
    cuts.append(w)
    out = []
    for x0, x1 in zip(cuts[:-1], cuts[1:]):
        p = sheet[:, x0:x1].copy()
        out.append((p, _foot(p)))
    return out


def _premul(p):
    return Image.fromarray((np.concatenate([p[..., :3] * p[..., 3:], p[..., 3:]], -1) * 255 + 0.5).astype(np.uint8), "RGBA")


def _over(dst, src, x, y, shade=1.0):
    """Lays premultiplied `src` (a PIL image) over float RGBA `dst` (premultiplied) with its top left at (x, y)."""
    s = np.asarray(src, np.float32) / 255.0
    h, w = s.shape[:2]
    H, W = dst.shape[:2]
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0:
        return
    s = s[y0 - y:y1 - y, x0 - x:x1 - x]
    s = np.concatenate([s[..., :3] * shade, s[..., 3:]], -1)
    d = dst[y0:y1, x0:x1]
    dst[y0:y1, x0:x1] = s + d * (1 - s[..., 3:])


def _unpremul(d):
    a = d[..., 3:]
    return np.concatenate([np.where(a > 1e-4, d[..., :3] / np.maximum(a, 1e-4), 0), a], -1)


def stand(piece, foot, size, scale):
    """The piece in a size x size cell, scaled by `scale` (cell pixels per sheet pixel) or less, so all of it stays
    inside (a tuft clipped by its card's side stood as a box), its foot on the bottom middle. Returns float RGBA (not
    premultiplied)."""
    cols = np.nonzero(piece[..., 3].max(0) > 0.5)[0]
    rows = np.nonzero(piece[..., 3].max(1) > 0.5)[0]
    if len(cols):
        half = max(foot[0] - cols[0], cols[-1] - foot[0]) + 2
        scale = min(scale, (size / 2 - 2) / half, (size - 3) / (foot[1] - rows[0] + 2))
    img = _premul(piece)
    w, h = img.size
    img = img.resize((max(1, round(w * scale)), max(1, round(h * scale))), Image.LANCZOS)
    cell = np.zeros((size, size, 4), np.float32)
    _over(cell, img, round(size / 2 - foot[0] * scale), round(size - 1 - foot[1] * scale))
    return _unpremul(cell)


def cluster(pieces, size, scale, rng, n, fan=60.0, root=(0.5, 0.78), spread=0.12):
    """n sprays (from `pieces`, each (piece, foot)) fanned from a twig at `root` (fractions of the cell) into a size x
    size cell, each scaled by about `scale` and turned up to `fan` degrees either way; drawn back to front, the back
    ones shaded as a cluster's inside is. Returns float RGBA (not premultiplied)."""
    cell = np.zeros((size, size, 4), np.float32)
    angles = np.sort(rng.uniform(-fan, fan, n))
    order = rng.permutation(n)
    for k, i in enumerate(order):
        piece, foot = pieces[rng.integers(len(pieces))]
        img = _premul(piece)
        if rng.random() < 0.5:
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
            foot = (piece.shape[1] - 1 - foot[0], foot[1])
        s = scale * rng.uniform(0.8, 1.15)
        w, h = img.size
        img = img.resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
        fx, fy = foot[0] * s, foot[1] * s
        # Turn about the foot: pad so the foot is the image's middle, then rotate there.
        r = int(np.ceil(np.hypot(max(fx, img.size[0] - fx), max(fy, img.size[1] - fy)))) + 2
        pad = Image.new("RGBA", (2 * r, 2 * r))
        pad.paste(img, (round(r - fx), round(r - fy)))
        pad = pad.rotate(-float(angles[i]), resample=Image.BICUBIC)
        ax = size * (root[0] + rng.uniform(-spread, spread))
        ay = size * (root[1] + rng.uniform(-spread, spread) * 0.6)
        shade = 0.68 + 0.32 * (k + 1) / n
        # Kept inside the cell: a spray cut by the cell's edge shows as a straight line on the card.
        x, y = round(ax - r), round(ay - r)
        box = pad.getbbox()
        if box:
            x = min(max(x, -box[0]), size - box[2]) if box[2] - box[0] <= size else (size - box[0] - box[2]) // 2
            y = min(max(y, -box[1]), size - box[3]) if box[3] - box[1] <= size else (size - box[1] - box[3]) // 2
        _over(cell, pad, x, y, shade)
    return _unpremul(cell)


def row(pieces, width, height, scale, xs, rng):
    """Plants standing in a row seen from the side (a corn row's run): one at each x (pixels), its foot on the
    bottom edge, from `pieces` in turn (shuffled), either way round, a little taller or shorter; those drawn first
    stand behind, a little in the others' shade. Returns float RGBA (not premultiplied)."""
    cell = np.zeros((height, width, 4), np.float32)
    order = list(rng.permutation(len(pieces)))
    for k, x in enumerate(rng.permutation(xs)):
        piece, foot = pieces[order[k % len(order)]]
        img = _premul(piece)
        fx = foot[0]
        if rng.random() < 0.5:
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
            fx = piece.shape[1] - 1 - fx
        s = scale * rng.uniform(0.93, 1.05)
        w, h = img.size
        img = img.resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
        _over(cell, img, round(x - fx * s), round(height - 1 - foot[1] * s), 0.84 + 0.16 * (k + 1) / len(xs))
    return _unpremul(cell)


def _lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def _srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def tone(rgba, gain, sat, tint=(1.0, 1.0, 1.0)):
    """The cut-out's colour with its light scaled by `gain` and its colour's strength by `sat` about its own grey, in
    linear light (so a leaf's shading keeps its proportions), then each channel by `tint` (to turn a hue). Its clear
    pixels' colour goes the same way, so the mips stay in step."""
    lin = _lin(rgba[..., :3])
    y = (lin @ np.array([0.2126, 0.7152, 0.0722], np.float32))[..., None]
    out = (y + (lin - y) * sat) * gain * np.asarray(tint, np.float32)
    return np.concatenate([_srgb(out), rgba[..., 3:]], -1).astype(np.float32)


def to_u8(rgba):
    return (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)


# ------------------------------------------------------------------------------------------------------------ atlases

def finish_atlas(atlas, bark=0):
    """A tree's colour map (8-bit RGBA, rows from the top) made ready to save. `bark`: how many columns on its left are
    the bark strip.
      - The clear pixels' colour is filled from the leaves round them (alpha untouched). Left black, the clear pixels
        darken every leaf's edge as the map is filtered and shrunk for distance (its mipmaps), and a far crown or field
        goes dark; filled, the leaves keep their own colour to the last mip.
      - The bark strip is made clear (its colour kept): only the wood reads it, and ComicToon reads no alpha. Opaque,
        it bled into the far picture beside it in the small mips, where its left edge stood as a pale upright line:
        every far bush on page 8's desert was a white tick from the high camera (preview, 15 Dec 2026; owner: "No
        single-pixel specks or white dots"). The fill takes nothing from it, for the same reason."""
    rgb = atlas[..., :3].astype("f4")
    a = atlas[..., 3:4].astype("f4") / 255.0
    a[:, :bark] = 0.0

    def soften(x, r):
        # 8 bits a channel is enough for a fill (PIL blurs bytes, not floats).
        chans = [np.asarray(Image.fromarray(np.clip(x[..., c], 0, 255).astype("u1")).filter(ImageFilter.GaussianBlur(r)), "f4")
                 for c in range(x.shape[2])]
        return np.stack(chans, -1)
    fill = None
    for r in (48, 16, 6, 2):
        num, den = soften(rgb * a, r), soften(a * 255.0, r) / 255.0
        est = num / np.maximum(den, 1e-4)
        ok = den > 0.02
        fill = est if fill is None else np.where(ok, est, fill)
    clear = a[..., 0] < 0.5
    clear[:, :bark] = False
    out = atlas.copy()
    out[..., :3][clear] = np.clip(fill[clear], 0, 255).astype("u1")
    out[:, :bark, 3] = 0
    return out
