"""The look test: how near the game's own frames come to the owner's look references (art/references/look).

Owner, 29 Nov 2026: "Run a look test against the look art references."

The game's frames and the references are framed differently (L1 is the car side on, close; the game sees it from
behind), so pixel against pixel means nothing. The test compares the look:

- palette: the whole colour distribution of each picture against the other's, wherever things are in the frame
  (sliced Wasserstein distance in CIELAB, in delta E units);
- tone: L* at the 5th, 50th and 95th percentile, and contrast (L*'s spread);
- colour: chroma (how saturated) and warmth (b*, yellow against blue; a*, red against green);
- bands: the sky (top 30%), the horizon (30-55%) and the ground (the rest), each one's mean colour (delta E);
- detail: fine structure at three sizes (the share of a picture's variance its Laplacian holds), game over reference.

The yardstick is how far the references differ from each other for the same place and hour (L1, L10 and L2's
Illinois frame by day; L7 and L2's night frame by night): a game frame as near to them as they are to each other
matches (ratio <= 1), within half again is close (<= 1.5), past that is off. A 100% match is not a meaningful aim:
the references themselves differ by their spread.

    python3 tools/preview/look_test.py --day a.png b.png --night c.png --out <dir>
    python3 tools/preview/look_test.py --frames <folder with manifest.json> --out <dir> [--max-off N]

The frames come from the game itself (tools/look/look_test.sh: the Unity editor or a build, Game/LookCapture.cs, which
writes manifest.json saying which frames are day and which night) or from the cloud preview (render_look.py). It writes
look_test_day.jpg / look_test_night.jpg (each frame beside the references, every measure coloured by its verdict),
look_test.json and summary.md. With --max-off N it exits 1 when more than N measures are off in all, to stop a run.
"""

from __future__ import annotations

import argparse
import itertools
import json
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REFS = os.path.join(HERE, "..", "..", "art", "references", "look")
SIZE = (768, 512)                  # every picture is cut to 3:2 and scaled to this

# L2's colour script is a 3 x 3 grid of frames parted by dark lines (measured off it).
L2_COLS = [(5, 511), (515, 1021), (1026, 1532)]
L2_ROWS = [(4, 338), (343, 678), (683, 1019)]


def l2_frame(n):
    im = Image.open(os.path.join(REFS, "L2_colour_script.png")).convert("RGB")
    r, c = divmod(n - 1, 3)
    (x0, x1), (y0, y1) = L2_COLS[c], L2_ROWS[r]
    return im.crop((x0, y0, x1, y1))


REFERENCES = {
    "day": {"L1 key art": lambda: Image.open(os.path.join(REFS, "L1_key_art.png")),
            "L10 roadside": lambda: Image.open(os.path.join(REFS, "L10_roadside_route66.png")),
            "L2 Illinois": lambda: l2_frame(2)},
    "night": {"L7 under the stars": lambda: Image.open(os.path.join(REFS, "L7_under_the_stars.png")),
              "L2 night": lambda: l2_frame(5)},
}


def fit(im):
    """Cut to 3:2 about the middle and scale to SIZE."""
    im = im.convert("RGB")
    w, h = im.size
    tw = min(w, int(h * 1.5))
    th = min(h, int(w / 1.5))
    x0, y0 = (w - tw) // 2, (h - th) // 2
    return im.crop((x0, y0, x0 + tw, y0 + th)).resize(SIZE, Image.LANCZOS)


def to_lab(im):
    a = np.asarray(im, "f4") / 255.0
    lin = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]], "f4")
    xyz = lin @ m.T / np.array([0.95047, 1.0, 1.08883], "f4")
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    L = 116 * f[..., 1] - 16
    return np.stack([L, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def measure(im):
    lab = to_lab(im)
    L, A, B = lab[..., 0], lab[..., 1], lab[..., 2]
    h = L.shape[0]
    bands = {"sky": lab[: int(h * 0.3)], "horizon": lab[int(h * 0.3): int(h * 0.55)], "ground": lab[int(h * 0.55):]}
    detail = []
    g = L.copy()
    for _ in range(3):
        lap = np.abs(4 * g[1:-1, 1:-1] - g[:-2, 1:-1] - g[2:, 1:-1] - g[1:-1, :-2] - g[1:-1, 2:])
        detail.append(float(lap.mean() / (g.std() + 1e-6)))
        g = g[: g.shape[0] // 2 * 2, : g.shape[1] // 2 * 2].reshape(g.shape[0] // 2, 2, g.shape[1] // 2, 2).mean((1, 3))
    return {
        "lab": lab.reshape(-1, 3),
        "p5": float(np.percentile(L, 5)), "p50": float(np.percentile(L, 50)), "p95": float(np.percentile(L, 95)),
        "contrast": float(L.std()), "chroma": float(np.hypot(A, B).mean()), "warmth": float(B.mean()), "red": float(A.mean()),
        "bands": {k: v.reshape(-1, 3).mean(0) for k, v in bands.items()},
        "detail": detail,
    }


_DIRS = None


def palette_distance(a, b, n=64, samples=40000, seed=7):
    """Sliced Wasserstein distance between two pictures' CIELAB colours: delta E, roughly."""
    global _DIRS
    rng = np.random.default_rng(seed)
    if _DIRS is None:
        d = rng.normal(size=(n, 3))
        _DIRS = d / np.linalg.norm(d, axis=1, keepdims=True)
    pa = a[rng.choice(len(a), samples)] @ _DIRS.T
    pb = b[rng.choice(len(b), samples)] @ _DIRS.T
    return float(np.abs(np.sort(pa, 0) - np.sort(pb, 0)).mean())


def differences(x, y):
    """Each measure's difference between two pictures (all >= 0; delta E or L* units, detail as a log ratio)."""
    return {
        "palette": palette_distance(x["lab"], y["lab"]),
        "shadows (L* p5)": abs(x["p5"] - y["p5"]), "middle (L* p50)": abs(x["p50"] - y["p50"]),
        "highlights (L* p95)": abs(x["p95"] - y["p95"]), "contrast": abs(x["contrast"] - y["contrast"]),
        "saturation": abs(x["chroma"] - y["chroma"]), "warmth (b*)": abs(x["warmth"] - y["warmth"]),
        "red-green (a*)": abs(x["red"] - y["red"]),
        "sky band": float(np.linalg.norm(x["bands"]["sky"] - y["bands"]["sky"])),
        "horizon band": float(np.linalg.norm(x["bands"]["horizon"] - y["bands"]["horizon"])),
        "ground band": float(np.linalg.norm(x["bands"]["ground"] - y["bands"]["ground"])),
        "detail": float(np.mean([abs(np.log(max(a, 1e-6) / max(b, 1e-6))) for a, b in zip(x["detail"], y["detail"])])),
    }


def verdict(r):
    return "match" if r <= 1.0 else ("close" if r <= 1.5 else "off")


def run(group, frames):
    refs = {k: fit(f()) for k, f in REFERENCES[group].items()}
    rm = {k: measure(v) for k, v in refs.items()}
    pairs = list(itertools.combinations(rm, 2))
    spread = {}
    for a, b in pairs:
        for k, v in differences(rm[a], rm[b]).items():
            spread.setdefault(k, []).append(v)
    spread = {k: float(np.mean(v)) for k, v in spread.items()}
    results = []
    for path in frames:
        im = fit(Image.open(path))
        gm = measure(im)
        per = {}
        for k, v in rm.items():
            for m, d in differences(gm, v).items():
                per.setdefault(m, []).append(d)
        rows = []
        for m, ds in per.items():
            mean = float(np.mean(ds))
            ratio = mean / max(spread[m], 1e-6)
            rows.append({"measure": m, "game": mean, "references": spread[m], "ratio": ratio, "verdict": verdict(ratio)})
        sign = {"middle (L* p50)": gm["p50"] - np.mean([v["p50"] for v in rm.values()]),
                "contrast": gm["contrast"] - np.mean([v["contrast"] for v in rm.values()]),
                "saturation": gm["chroma"] - np.mean([v["chroma"] for v in rm.values()]),
                "warmth (b*)": gm["warmth"] - np.mean([v["warmth"] for v in rm.values()]),
                "red-green (a*)": gm["red"] - np.mean([v["red"] for v in rm.values()]),
                "detail": float(np.mean([np.log(g / max(r, 1e-6)) for v in rm.values() for g, r in zip(gm["detail"], v["detail"])]))}
        results.append({"frame": os.path.basename(path), "image": im, "rows": rows, "direction": sign})
    return refs, results


def sheet(group, refs, results, out):
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 15)
    fb = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 16)
    tw, th = 384, 256
    cols = 1 + len(refs)
    rowh = th + 160
    W, H = tw * cols + 20, rowh * len(results) + 10
    o = Image.new("RGB", (W, H), (24, 24, 26))
    d = ImageDraw.Draw(o)
    colours = {"match": (120, 200, 120), "close": (230, 190, 90), "off": (230, 110, 100)}
    for i, r in enumerate(results):
        y = i * rowh + 10
        o.paste(r["image"].resize((tw, th)), (10, y))
        d.text((14, y + 4), "Game: " + r["frame"], font=fb, fill=(255, 255, 255))
        for j, (name, im) in enumerate(refs.items()):
            o.paste(im.resize((tw, th)), (10 + tw * (j + 1), y))
            d.text((14 + tw * (j + 1), y + 4), name, font=fb, fill=(255, 255, 255))
        ty = y + th + 8
        for k, row in enumerate(r["rows"]):
            cx = 14 + (k % 3) * (W // 3)
            cy = ty + (k // 3) * 22
            d.text((cx, cy), "%-20s %5.1f vs %5.1f  x%.2f  %s" % (row["measure"], row["game"], row["references"], row["ratio"], row["verdict"]),
                   font=f, fill=colours[row["verdict"]])
        counts = {v: sum(1 for row in r["rows"] if row["verdict"] == v) for v in ("match", "close", "off")}
        d.text((14, ty + 5 * 22), "%d match, %d close, %d off (game's distance to the references against theirs to each other)" %
               (counts["match"], counts["close"], counts["off"]), font=fb, fill=(235, 235, 235))
    o.save(os.path.join(out, "look_test_%s.jpg" % group), quality=86)


def summary(report, source):
    """The report in plain words, for a person or a CI run's page."""
    lines = ["# Look test", "", "Source: %s. Each measure is the game frame's distance from the look references against the "
             "references' distance from each other: as near is a match, within half again close, past that off." % source, ""]
    total_off = 0
    for group, frames in report.items():
        lines += ["## %s" % ("Day (L1, L10, L2's Illinois frame)" if group == "day" else "Night (L7, L2's night frame)"), "",
                  "| Frame | Match | Close | Off | Off measures |", "| --- | --- | --- | --- | --- |"]
        for f in frames:
            c = {v: [r["measure"] for r in f["rows"] if r["verdict"] == v] for v in ("match", "close", "off")}
            total_off += len(c["off"])
            lines.append("| %s | %d | %d | %d | %s |" % (f["frame"], len(c["match"]), len(c["close"]), len(c["off"]), ", ".join(c["off"]) or "none"))
        lines.append("")
    lines += ["%d measures off in all." % total_off, ""]
    return "\n".join(lines), total_off


def frames_from(folder):
    """Day and night frames from a capture folder's manifest.json (Game/LookCapture.cs writes it)."""
    with open(os.path.join(folder, "manifest.json")) as fh:
        shots = json.load(fh)
    day = [os.path.join(folder, s["path"]) for s in shots if s.get("group") == "day"]
    night = [os.path.join(folder, s["path"]) for s in shots if s.get("group") == "night"]
    return day, night


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--day", nargs="*", default=[])
    ap.add_argument("--night", nargs="*", default=[])
    ap.add_argument("--frames", help="a capture folder with manifest.json (the game's own frames)")
    ap.add_argument("--source", default="", help="what took the frames, for the summary")
    ap.add_argument("--max-off", type=int, default=-1, help="exit 1 when more measures than this are off (-1: never)")
    ap.add_argument("--out", required=True)
    a = ap.parse_args()
    if a.frames:
        d, n = frames_from(a.frames)
        a.day, a.night = a.day + d, a.night + n
    if not a.day and not a.night:
        raise SystemExit("no frames to test")
    os.makedirs(a.out, exist_ok=True)
    report = {}
    for group, frames in (("day", a.day), ("night", a.night)):
        if not frames:
            continue
        refs, results = run(group, frames)
        sheet(group, refs, results, a.out)
        report[group] = [{"frame": r["frame"], "rows": r["rows"], "direction": r["direction"]} for r in results]
        for r in results:
            print("\n%s: %s" % (group, r["frame"]))
            for row in r["rows"]:
                print("  %-20s game %6.2f  references %6.2f  x%.2f  %s" % (row["measure"], row["game"], row["references"], row["ratio"], row["verdict"]))
            print("  direction (game minus references): " + ", ".join("%s %+.2f" % (k, v) for k, v in r["direction"].items()))
    with open(os.path.join(a.out, "look_test.json"), "w") as fh:
        json.dump(report, fh, indent=1)
    text, off = summary(report, a.source or ("frames in " + a.frames if a.frames else "given frames"))
    with open(os.path.join(a.out, "summary.md"), "w") as fh:
        fh.write(text)
    print("\n" + text)
    if a.max_off >= 0 and off > a.max_off:
        print("look test: %d measures off, more than the %d allowed" % (off, a.max_off))
        raise SystemExit(1)


if __name__ == "__main__":
    main()
