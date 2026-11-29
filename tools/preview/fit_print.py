"""
Fits the comic print to the owner's look references (art/references/look), each source beside its comic:
  day:   L1_key_art              -> L11_key_art_comic
  night: L7_under_the_stars      -> L7_under_the_stars_comic   (L7 exposed up first, as the game's night film is)
It fits two things in turn:
  - each look's colour table (LUT): print, compare with the comic smoothed over its dots and lines, and move each of
    the table's colours by the gap the colours near it show; so the print's colour comes to be the comic's;
  - the print's other settings (local contrast, dots, lines, hatching, shadow, paper), shared by both looks, walked up
    and down while the score falls.
The score adds three gaps, each an average over 24 px patches away from the card's edge: colour (CIELAB delta E of
the patches' means), texture (the lightness's detail inside a patch at three sizes, fine 1-2 px, middle 2-5 px and
coarse 5-12 px, so big dots can't pass for fine ones and lines) and ink (the share of a patch that's near-black, in
percent): colour + texture + ink * 0.3. Three settings aren't fitted but set from L11 itself, because the score can't
see them (they are in small shapes the hand redraw moved): the dot screen's size (L11's period is 4.4 to 4.9 px on its
1024 lines, 0.0045 of the screen's height), the dots' blue-violet in the pale sky (coolness 1.5) and the clouds
standing off their sky (local contrast 0.5). 0 would be the same picture; the comics were
redrawn by hand in places (the dust, the door's scratches), so it won't reach 0.

    python fit_print.py      writes Resources/Looks/print_day.bytes and print_night.bytes, prints the scores and the
                             settings for ComicPostFX and comic_still.py's DEFAULTS
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comic_still import DEFAULTS, LOOKS, Printer, identity_lut, write_lut  # noqa: E402

REFS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "art", "references", "look")
P = 24
N = 17


def lab(rgb):
    c = rgb.astype("f4") / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    xyz = c @ np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]]).T
    xyz /= np.array([0.9505, 1.0, 1.089])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def inner(a):
    h, w = a.shape[:2]
    my, mx = int(h * 0.05), int(w * 0.05)
    return a[my:h - my, mx:w - mx]


def blur(a, r):
    img = Image.fromarray(np.clip(a * 2.55, 0, 255).astype("u1"))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(r)), "f4") / 2.55


def stats(rgb):
    L = inner(lab(rgb))
    hh, ww = L.shape[0] // P, L.shape[1] // P
    l0 = L[..., 0]
    g1, g2, g3 = blur(l0, 1.0), blur(l0, 2.5), blur(l0, 6.0)
    bands = np.stack([np.abs(l0 - g1), np.abs(g1 - g2), np.abs(g2 - g3)], -1)
    t = L[:hh * P, :ww * P].reshape(hh, P, ww, P, 3)
    b = bands[:hh * P, :ww * P].reshape(hh, P, ww, P, 3)
    return t.mean((1, 3)), b.mean((1, 3)), (t[..., 0] < 22).mean((1, 3)) * 100


def gap(a, b):
    ma, sa, ia = a
    mb, sb, ib = b
    return float(np.linalg.norm(ma - mb, axis=-1).mean()), float(np.abs(sa - sb).sum(-1).mean()), float(np.abs(ia - ib).mean())


def score(parts):
    return sum(c + t + 0.3 * i for c, t, i in parts) / len(parts)


def smooth(img, r=6):
    return np.asarray(Image.fromarray(img).filter(ImageFilter.GaussianBlur(r)), "f4") / 255.0


class Look:
    def __init__(self, name, src, ref):
        self.name = name
        self.src = src
        self.ref = np.asarray(Image.open(os.path.join(REFS, ref)).convert("RGB").resize(src.size, Image.LANCZOS))
        self.ref_stats = stats(self.ref)
        self.ref_smooth = inner(smooth(self.ref))
        self.src_smooth = inner(smooth(np.asarray(src)))
        self.printer = Printer(src)
        self.lut = identity_lut(N)

    def run(self, v):
        self.printer.set_lut(self.lut)
        return self.printer(v)

    def fit_lut(self, v, rounds):
        """Moves each table colour by the gap (comic minus print, both smoothed) the source colours near it show."""
        src = self.src_smooth[::3, ::3].reshape(-1, 3) * (N - 1)
        i0 = np.floor(src).astype(int).clip(0, N - 2)
        f = src - i0
        for _ in range(rounds):
            out = inner(smooth(self.run(v)))
            res = (self.ref_smooth - out)[::3, ::3].reshape(-1, 3)
            num = np.zeros((N, N, N, 3), "f8")
            den = np.zeros((N, N, N), "f8")
            for db in (0, 1):
                for dg in (0, 1):
                    for dr in (0, 1):
                        w = (f[:, 2] if db else 1 - f[:, 2]) * (f[:, 1] if dg else 1 - f[:, 1]) * (f[:, 0] if dr else 1 - f[:, 0])
                        idx = (i0[:, 2] + db, i0[:, 1] + dg, i0[:, 0] + dr)
                        np.add.at(num, idx, res * w[:, None])
                        np.add.at(den, idx, w)
            step = num / np.maximum(den, 1e-6)[..., None] * (den / (den + 2.0))[..., None]
            # Smooth the change over neighbouring colours, so colours the pictures lack follow their neighbours.
            for ax in range(3):
                step = (np.roll(step, 1, ax) + 2 * step + np.roll(step, -1, ax)) / 4
            self.lut = np.clip(self.lut + 0.9 * step, 0, 1).astype("f4")

    def gap(self, v):
        return gap(stats(self.run(v)), self.ref_stats)


def night_source():
    a = np.asarray(Image.open(os.path.join(REFS, "L7_under_the_stars.png")).convert("RGB")).astype("f4") / 255
    lin = a ** 2.2 * 3.2
    lin = lin / (1 + lin * 0.15)
    return Image.fromarray((np.clip(lin ** (1 / 2.2), 0, 1) * 255).astype("u1"))


def main():
    looks = [Look("day", Image.open(os.path.join(REFS, "L1_key_art.png")).convert("RGB"), "L11_key_art_comic.png"),
             Look("night", night_source(), "L7_under_the_stars_comic.png")]
    v = {k: list(x) for k, x in DEFAULTS.items()}

    def total():
        parts = [lk.gap(v) for lk in looks]
        return score(parts), parts

    s0, p0 = total()
    print("start", round(s0, 3), [tuple(round(x, 2) for x in p) for p in p0])
    v["_ComicA"][1], v["_ComicA"][3], v["_ComicE"][2] = 0.5, 0.0045, 1.5
    knobs = [("_ComicB", 0, 0.2, 0.0, 2.0),
             ("_ComicB", 1, 0.8, 0.4, 8.0), ("_ComicB", 2, 0.25, 0.0, 2.5), ("_ComicB", 3, 0.02, 0.0, 0.2),
             ("_ComicE", 0, 0.1, 0.0, 1.0), ("_ComicE", 1, 0.06, 0.3, 1.0),
             ("_ComicE", 3, 0.04, 0.5, 1.0), ("_ComicC", 0, 0.15, 0.0, 1.5)]
    steps = [k[2] for k in knobs]
    for cycle in range(3):
        for lk in looks:
            lk.fit_lut(v, 6 if cycle == 0 else 3)
        best, parts = total()
        print("cycle", cycle, "colour tables fitted:", round(best, 3))
        for i, (name, idx, _, lo, hi) in enumerate(knobs):
            for sign in (1, -1):
                while True:
                    old = v[name][idx]
                    new = min(hi, max(lo, old + sign * steps[i]))
                    if new == old:
                        break
                    v[name][idx] = new
                    s, _ = total()
                    if s < best - 1e-4:
                        best = s
                    else:
                        v[name][idx] = old
                        break
        steps = [s * 0.5 for s in steps]
        print("cycle", cycle, "settings walked:", round(best, 3))
    for lk in looks:
        lk.fit_lut(v, 3)
    best, parts = total()
    print("best", round(best, 3), [tuple(round(x, 2) for x in p) for p in parts])
    os.makedirs(LOOKS, exist_ok=True)
    for lk in looks:
        write_lut(os.path.join(LOOKS, f"print_{lk.name}.bytes"), lk.lut)
        Image.fromarray(np.ascontiguousarray(lk.run(v))).save(os.path.join(os.environ.get("FIT_OUT", "."), f"fit_{lk.name}.png"))
    for k in sorted(v):
        print(f'    "{k}": ({", ".join(f"{x:.4g}" for x in v[k])}),')


if __name__ == "__main__":
    main()
