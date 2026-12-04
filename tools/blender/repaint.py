"""
Cleans a Meshy vehicle's maps where the chase camera sees them: the owner, 3 Dec 2026, of the Kestrel on the phone:
"The stripes on the car are of very low quality. Even the car look like having low quality texture." Meshy paints
each car's 2048 map at about 285 texels a metre (the phone shows the car at about 470 pixels a metre behind it), and
paints into it fine scratches, speckle and stripes with wobbling, outlined edges; between its pieces it leaves
smeared filler that bleeds into the pieces' edges in the smaller mips.

Each texel is mapped to the point of the body it colours (texel_map), and then:

- the paint (``paint`` near its configured colour) keeps its dark lines (panel gaps, dirt) but loses most of its fine
  light scratches and grain, in the colour, normal and surface maps alike; so does a second body colour (cfg
  ``panels``) where the chase camera looks down on it;
- stripes (cfg ``stripes``: their colour) are measured on the body (where across it they run, and over which panels)
  and drawn again straight and even, their edges as sharp as a texel allows;
- the filler round every piece is rebuilt from the piece's own edge.

Runs on the decimated body before anything reads its colours (meshy_import).
"""
import cv2
import numpy as np


def _rgb(hexcode):
    h = hexcode.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], np.float32)


def _lab(rgb):
    """CIE Lab of sRGB colours in 0..1 (any shape ending in 3)."""
    a = np.asarray(rgb, np.float32)
    return cv2.cvtColor(a.reshape(-1, 1, 3), cv2.COLOR_RGB2Lab).reshape(a.shape)


def _dist(lab, ref):
    """Colour distance with lightness counted at half: a panel's paint fades and is shaded lighter and darker, but
    keeps its hue."""
    d = lab - ref
    return np.sqrt((0.5 * d[..., 0]) ** 2 + d[..., 1] ** 2 + d[..., 2] ** 2)


def _seg_dist(lab, a, b):
    """Distance (as _dist) from each colour to the nearest mix of colours ``a`` and ``b``."""
    w = np.array([0.5, 1.0, 1.0], np.float32)
    p, a, b = lab * w, a * w, b * w
    ab = b - a
    t = np.clip(((p - a) @ ab) / max(float(ab @ ab), 1e-6), 0.0, 1.0)
    return np.linalg.norm(p - (a + t[..., None] * ab), axis=-1)


def pixels(image):
    """A Blender image's pixels as a top-down float array (rows from v = 1 down), RGBA."""
    w, h = image.size
    buf = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(buf)
    return buf.reshape(h, w, 4)[::-1].copy()


def put(image, arr):
    image.pixels.foreach_set(np.ascontiguousarray(arr[::-1], np.float32).ravel())
    image.update()


def texel_map(obj, w, h):
    """For each texel of a ``w`` x ``h`` map: the body point it colours (P), its face's normal (N), the body's size
    of one texel there in metres (S), and whether any face covers it (cov); in the object's space (the contract's:
    +X the car's left, +Y back, Z up)."""
    me = obj.data
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    loops = np.empty(n * 3, np.int32)
    me.loop_triangles.foreach_get("loops", loops)
    verts = np.empty(n * 3, np.int32)
    me.loop_triangles.foreach_get("vertices", verts)
    poly = np.empty(n, np.int32)
    me.loop_triangles.foreach_get("polygon_index", poly)
    uv = np.empty(len(me.loops) * 2, np.float32)
    me.uv_layers["UVMap"].data.foreach_get("uv", uv)
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    fn = np.empty(len(me.polygons) * 3, np.float32)
    me.polygons.foreach_get("normal", fn)
    uv, co, fn = uv.reshape(-1, 2), co.reshape(-1, 3), fn.reshape(-1, 3)
    T = uv[loops].reshape(n, 3, 2)
    px = np.stack([T[..., 0] * w - 0.5, (1.0 - T[..., 1]) * h - 0.5], -1)       # texel centres at whole numbers
    ids = np.full((h, w), -1, np.int32)
    fixed = np.round(px * 256).astype(np.int32)
    for i in range(n):
        cv2.fillConvexPoly(ids, fixed[i], (int(i),), cv2.LINE_8, 8)
    rr, cc = np.nonzero(ids >= 0)
    t = ids[rr, cc]
    a, b, c = px[t, 0], px[t, 1], px[t, 2]
    q = np.stack([cc, rr], -1).astype(np.float32)
    v0, v1, v2 = b - a, c - a, q - a
    den = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]
    den = np.where(np.abs(den) < 1e-12, 1e-12, den)
    l1 = (v2[:, 0] * v1[:, 1] - v1[:, 0] * v2[:, 1]) / den
    l2 = (v0[:, 0] * v2[:, 1] - v2[:, 0] * v0[:, 1]) / den
    bary = np.clip(np.stack([1.0 - l1 - l2, l1, l2], -1), 0.0, 1.0)
    bary /= bary.sum(-1, keepdims=True)
    V = co[verts.reshape(n, 3)[t]]
    P = np.zeros((h, w, 3), np.float32)
    P[rr, cc] = (bary[..., None] * V).sum(1)
    N = np.zeros((h, w, 3), np.float32)
    N[rr, cc] = fn[poly[t]]
    area3 = np.linalg.norm(np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0]), axis=-1)
    S = np.zeros((h, w), np.float32)
    S[rr, cc] = np.sqrt(area3 / np.maximum(np.abs(den), 1e-9))
    return P, N, S, ids >= 0


def _blur_in(img, mask, sigma):
    """Gaussian average of ``img`` over the texels in ``mask`` only (nothing outside it bleeds in)."""
    m = mask.astype(np.float32)
    num = cv2.GaussianBlur(img * (m[..., None] if img.ndim == 3 else m), (0, 0), sigma)
    den = cv2.GaussianBlur(m, (0, 0), sigma)
    den = np.maximum(den, 1e-6)
    return num / (den[..., None] if img.ndim == 3 else den)


def fill(img, mask):
    """Fills the texels outside ``mask`` from those in it (pull-push: averaged down a pyramid till every texel has a
    neighbour, then back up), so a piece's edge colour runs on into the filler round it."""
    levels = []
    cur, m = img.astype(np.float32), mask.astype(np.float32)
    while True:
        levels.append((cur, m))
        if min(cur.shape[:2]) <= 1 or m.min() > 0:
            break
        wsum = cv2.resize(m, (cur.shape[1] // 2, cur.shape[0] // 2), interpolation=cv2.INTER_AREA)
        csum = cv2.resize(cur * m[..., None], (cur.shape[1] // 2, cur.shape[0] // 2), interpolation=cv2.INTER_AREA)
        cur = csum / np.maximum(wsum, 1e-6)[..., None]
        m = (wsum > 0).astype(np.float32)
    out = levels[-1][0]
    for cur, m in reversed(levels[:-1]):
        up = cv2.resize(out, (cur.shape[1], cur.shape[0]), interpolation=cv2.INTER_LINEAR)
        out = np.where(m[..., None] > 0, cur, up)
    return out


def _stripes(P, N, cov, med_lab, paint_lab, stripe_lab, half_w):
    """The stripes as they run over the body: their bands across it ((centre, half width) in metres) and, for each
    texel, whether it lies on a stripe's run (the panels the stripes cross). Measured where the car faces up, forward
    or back: across it, every 5 mm, the share of stripe colour against paint; a band is where stripe wins, at least
    3 cm wide, mirrored to be the same both sides. Along it, every 2 cm of length and height, whether the bands are
    mostly stripe. Only the body's outside counts (_exposed): the dark cabin under the roof and the
    underside ran the Kestrel's first measure the car's whole width."""
    top = _exposed(P, N, cov)
    is_s = top & (_dist(med_lab, stripe_lab) < 18)
    is_p = top & (_dist(med_lab, paint_lab) < 20)
    up = N[..., 2] > 0.5                    # across the car, measured on the bonnet, roof and boot lid
    edges = np.arange(-half_w, half_w + 0.005, 0.005)
    xs, xp = P[..., 0][is_s & up], P[..., 0][is_p & up]
    hs, _ = np.histogram(xs, edges)
    hp, _ = np.histogram(xp, edges)
    hs = np.convolve(hs, np.ones(3), "same")
    hp = np.convolve(hp, np.ones(3), "same")
    frac = hs / np.maximum(hs + hp, 1)
    frac = (frac + frac[::-1]) / 2          # the same both sides
    mids = (edges[:-1] + edges[1:]) / 2
    on = frac > 0.5
    bands, i = [], 0
    while i < len(on):
        if not on[i]:
            i += 1
            continue
        j = i
        while j + 1 < len(on) and on[j + 1]:
            j += 1
        x0 = mids[i] - 0.0025 if i == 0 else mids[i - 1] + (0.5 - frac[i - 1]) / (frac[i] - frac[i - 1]) * 0.005
        x1 = mids[j] + 0.0025 if j == len(on) - 1 else mids[j] + (frac[j] - 0.5) / (frac[j] - frac[j + 1]) * 0.005
        if x1 - x0 >= 0.03:
            bands.append(((x0 + x1) / 2, (x1 - x0) / 2))
        i = j + 1
    if not bands:
        return [], np.zeros(cov.shape, bool)
    x = P[..., 0]
    core = np.zeros(cov.shape, bool)
    inside = np.zeros(cov.shape, bool)
    edge = np.full(cov.shape, np.inf, np.float32)
    for c, hw in bands:
        d = np.abs(x - c)
        inside |= d < hw
        core |= d < hw - min(0.02, hw / 2)
        edge = np.minimum(edge, np.abs(d - hw))
    lo = min(c - hw for c, hw in bands) - 0.15
    hi = max(c + hw for c, hw in bands) + 0.15
    # both measured 2 cm clear of the stripes' edges, where Meshy painted their outlines
    flank = top & ~inside & (edge > 0.02) & (x > lo) & (x < hi)
    core &= top
    # Along the body, in cells of 2 cm of length (Y) and height (Z): a stripe runs where the bands' cores are mostly
    # stripe colour and the paint either side of them is mostly paint (the black rear glass between the Kestrel's
    # stripes is as dark as they are, but has no paint beside it). A cell with too few of either takes its neighbours'
    # vote: the bonnet's crown drops the stripes' outer edges into cells of their own, which held only the old
    # outlines, failed, and left them in a dashed line (Blender check, 3 Dec 2026).
    gy, gz, shape = _cells(P, cov)
    def share(sel, of):
        num = np.zeros(shape, np.float32)
        den = np.zeros(shape, np.float32)
        np.add.at(num, (gy[sel], gz[sel]), 1)
        np.add.at(den, (gy[of], gz[of]), 1)
        ok = den >= 3
        v = np.where(ok, num / np.maximum(den, 1), 0).astype(np.float32)
        return np.where(ok, v, _blur_in(v, ok, 1.5))
    vote = (share(core & is_s, core) > 0.5) & (share(flank & is_p, flank) > 0.5)
    return bands, cov & vote[gy, gz]


ABOVE, FRONT, BACK = (2, 1.0, 0, 1), (1, 1.0, 0, 2), (1, -1.0, 0, 2)


def _exposed(P, N, cov, size=0.02, depth=0.03, views=(ABOVE, FRONT, BACK)):
    """Texels on the body's outside seen from above, the front or the back (``views``): facing that way and within
    3 cm of the topmost (frontmost, rearmost) surface over their 2 cm cell."""
    out = np.zeros(cov.shape, bool)
    for axis, sign, a, b in views:
        ga = ((P[..., a] - P[..., a][cov].min()) / size).astype(np.int32)
        gb = ((P[..., b] - P[..., b][cov].min()) / size).astype(np.int32)
        ga, gb = np.where(cov, ga, 0), np.where(cov, gb, 0)
        far = np.full((int(ga.max()) + 1, int(gb.max()) + 1), -np.inf, np.float32)
        np.maximum.at(far, (ga[cov], gb[cov]), sign * P[..., axis][cov])
        out |= cov & (sign * N[..., axis] > 0.5) & (sign * P[..., axis] >= far[ga, gb] - depth)
    return out


def _beside(img, sel, gy, gz, shape):
    """For every texel, the average of ``img`` over the ``sel`` texels in its 2 cm cell (_cells); a cell with none
    takes the nearest cells'."""
    acc = np.zeros(shape + (img.shape[-1],), np.float32)
    cnt = np.zeros(shape, np.float32)
    for k in range(img.shape[-1]):
        np.add.at(acc[..., k], (gy[sel], gz[sel]), img[..., k][sel])
    np.add.at(cnt, (gy[sel], gz[sel]), 1)
    return fill(acc / np.maximum(cnt, 1)[..., None], cnt > 0)[gy, gz]


def _cells(P, cov, size=0.02):
    """Each texel's cell of ``size`` metres in the body's length (Y) and height (Z), and the grid's shape."""
    y0, z0 = P[..., 1][cov].min(), P[..., 2][cov].min()
    gy = np.clip(((P[..., 1] - y0) / size).astype(np.int32), 0, None)
    gz = np.clip(((P[..., 2] - z0) / size).astype(np.int32), 0, None)
    gy, gz = np.where(cov, gy, 0), np.where(cov, gz, 0)
    return gy, gz, (int(gy.max()) + 1, int(gz.max()) + 1)


def _measured(med_lab, outside, hexcode):
    """The colour Meshy painted for ``hexcode``: the median of the outside texels near it, or None if few are."""
    near = outside & (_dist(med_lab, _lab(_rgb(hexcode))) < 35)
    return np.median(med_lab[near], axis=0) if near.sum() >= 0.03 * outside.sum() else None


def _clean(A, R, ref_lab):
    """The paint over ``R`` (Lab ``ref_lab``) cleaned: a smooth base plus its detail, dark lines kept and light marks
    cut. Returns the colour, the base and how much of the detail each texel kept (for the normal and surface maps).

    Meshy paints each crease as a pair of hairlines, a dark one and a light one beside it. Averaged in, the light one
    tinted the base along the crease, and its colour kept a quarter of its detail: a pale line ran beside every crease
    on the Stratos's yellow deck and round its black engine cover (Blender check, 3 Dec 2026). So the base is averaged
    over the texels nearest the paint's own colour, and light detail keeps a quarter of its brightness only, in the
    paint's own hue and never more than a quarter of the paint's brightness: on black, a light line is all but gone."""
    lum = lambda x: x @ np.array([0.299, 0.587, 0.114], np.float32)
    C = _blur_in(A, R / (1 + (_dist(_lab(np.clip(A, 0, 1)), ref_lab) / 8) ** 4), 2.5)
    D = A - C
    t = np.clip((-lum(D) - 0.05) / 0.07, 0.0, 1.0)
    s = (t * t * (3 - 2 * t))[..., None]
    light = np.clip(0.25 * lum(D)[..., None] / np.maximum(lum(C)[..., None], 0.05), -0.25, 0.25)
    return C * (1 + (1 - s) * light) + 0.9 * s * D, C, 0.25 + 0.65 * s[..., 0]


def repaint(obj, maps, paint, stripes=None, panels=None):
    """Cleans the colour, normal and surface maps (``maps``: Blender images, the last two may be None) of ``obj``
    in place. ``paint``: the body colour as configured (hex); the one measured on the body near it is used.
    ``stripes``: the stripes' colour (hex), or None for a car without them. ``panels``: a second body colour (hex)
    cleaned as the paint is where the chase camera looks down on it (the Stratos's black roof and engine cover), or
    None. Returns what it did, for the log, and the paint as measured (Lab; None where the map was left as it is),
    which a lamp's lens is told from (meshy_import.lamps)."""
    color, normal, surface = maps
    w, h = color.size
    P, N, S, cov = texel_map(obj, w, h)
    A = pixels(color)[..., :3]
    med = cv2.medianBlur((np.clip(A, 0, 1) * 255).astype(np.uint8), 5).astype(np.float32) / 255.0
    med_lab = _lab(med)
    # The paint as Meshy painted it: the commonest colour near the configured one, on the outside of the body
    outside = cov & (N[..., 2] > -0.3)
    paint_lab = _measured(med_lab, outside, paint)
    if paint_lab is None:
        return "paint %s not found on the body: left as it is" % paint, None
    R = cov & (_dist(med_lab, paint_lab) < 20)
    # A body's paint covers a fifth of its map (the Kestrel 18%, the Stallion 21%). Where the colour found covers
    # half, it is not the paint alone: the Titan's dark grey chassis and tyres, the Ridgeback's dirt, the Coronet's
    # grey trim, the tow rig's rust. Cleaning that blurred the trucks' frames and the tow rig's tread plate to mud
    # (Blender check, 3 Dec 2026), so such a map is left as Meshy painted it.
    if R.mean() > 0.35:
        return "paint %s measured as %.0f%% of the map: not the paint alone, left as it is" % (paint, 100 * R.mean()), None

    # Paint: a smooth base plus its detail; dark lines kept, light marks and grain cut (_clean)
    lum = lambda x: x @ np.array([0.299, 0.587, 0.114], np.float32)
    clean, C, keep = _clean(A, R, paint_lab)
    out = np.where(R[..., None], clean, A)
    share, note = R.mean(), ""
    if panels:      # the second body colour, where seen from above (its tyres, grilles and lenses stay)
        panel_lab = _measured(med_lab, outside, panels)
        if panel_lab is not None:
            R2 = cov & ~R & _exposed(P, N, cov, views=(ABOVE,)) & (_dist(med_lab, panel_lab) < 20)
            clean2, _, keep2 = _clean(A, R2, panel_lab)
            out = np.where(R2[..., None], clean2, out)
            keep = np.where(R2, keep2, keep)
            note = "; panels %.0f%% of the map" % (100.0 * R2.mean())
            R = R | R2
    # Light dots of a few texels on the dark grey trim (the Kestrel's black tail panel, which the chase camera always
    # sees, was dusted with them): each takes the texels round it. Lines (chrome) and coloured lenses stay.
    ml = med_lab
    spot = cov & ~R & (lum(A) - lum(med) > 0.1) & (ml[..., 0] < 55) & (np.hypot(ml[..., 1], ml[..., 2]) < 12)
    _, lab, stats, _ = cv2.connectedComponentsWithStats(spot.astype(np.uint8), connectivity=8)
    small = stats[:, cv2.CC_STAT_AREA] <= 6
    small[0] = False
    dots = small[lab]
    out[dots] = med[dots]
    maps_out = {"color": out}
    for tag, img in (("normal", normal), ("surface", surface)):
        if img is None:
            continue
        M = pixels(img)
        base = _blur_in(M[..., :3], R, 2.5)
        M[..., :3] = np.where(R[..., None], base + keep[..., None] * (M[..., :3] - base), M[..., :3])
        mm = cv2.medianBlur((np.clip(M[..., :3], 0, 1) * 255).astype(np.uint8), 5).astype(np.float32) / 255.0
        M[..., :3][dots] = mm[dots]
        maps_out[tag] = M
    hexcode = lambda rgb: "#%02X%02X%02X" % tuple(int(v * 255) for v in np.clip(rgb, 0, 1).ravel())
    paint_rgb = cv2.cvtColor(paint_lab.reshape(1, 1, 3).astype(np.float32), cv2.COLOR_Lab2RGB)
    note = "%d dots off the trim; paint %s, %.0f%% of the map" % (int(small.sum()), hexcode(paint_rgb),
                                                                  100.0 * share) + note

    if stripes:
        stripe_lab = _lab(_rgb(stripes))
        half_w = float(np.abs(P[..., 0][cov]).max())
        bands, run = _stripes(P, N, cov, med_lab, paint_lab, stripe_lab, half_w)
        if bands:
            x = P[..., 0]
            near_band = np.zeros(cov.shape, bool)
            cover = np.zeros(cov.shape, np.float32)
            fw = np.clip(S, 0.0005, 0.008)
            for c, hw in bands:
                d = np.abs(x - c)
                near_band |= d < hw + 0.035
                cover = np.maximum(cover, np.clip((hw - d) / fw + 0.5, 0.0, 1.0))
            for (c0, w0), (c1, w1) in zip(bands, bands[1:]):     # a gap between two stripes, whole: the 1 cm down
                if (c1 - w1) - (c0 + w0) < 0.12:                  # the middle of the Kestrel's was left dashed
                    near_band |= (x > c0 + w0) & (x < c1 - w1)
            # Redrawn out to 3.5 cm past each edge: the old outlines' grooves just past 2.5 cm caught the light in a
            # dashed white line along the Kestrel's bonnet stripe. Only faces turned up, forward or back (the bonnet
            # scoop's side keeps its vent), and only texels the colour of the paint, the stripe or a mix of the two
            # (chrome trim or a lens where a stripe ends stays).
            zone = run & near_band & (np.abs(N[..., 0]) < 0.7) & (_seg_dist(med_lab, paint_lab, stripe_lab) < 25)
            gy, gz, shape = _cells(P, cov)
            pc = R & ~zone
            core = zone & (cover > 0.99) & (_dist(med_lab, stripe_lab) < 18)
            s_rgb = np.median(med[core], axis=0) if core.any() else _rgb(stripes)
            # under the old stripes: the clean paint of the same 2 cm of length and height, from beside them
            base = _beside(C, pc, gy, gz, shape)
            maps_out["color"] = np.where(zone[..., None], base + cover[..., None] * (s_rgb - base), maps_out["color"])
            if "surface" in maps_out:      # the paint's shine beside, the stripe's own on it
                M = maps_out["surface"]
                sb = _beside(M[..., :3], pc, gy, gz, shape)
                ss = np.median(M[..., :3][core], axis=0) if core.any() else sb.mean((0, 1))
                M[..., :3] = np.where(zone[..., None], sb + cover[..., None] * (ss - sb), M[..., :3])
            if "normal" in maps_out:       # flat: a painted stripe has no relief of its own
                M = maps_out["normal"]
                M[..., :3] = np.where(zone[..., None], np.array([0.5, 0.5, 1.0], np.float32), M[..., :3])
            note += "; stripes %s at %s" % (hexcode(s_rgb), ", ".join("%+.3f +- %.3f m" % b for b in bands))
        else:
            note += "; no stripes found"

    # The filler round every piece: from the piece's own edge
    for tag, img in (("color", color), ("normal", normal), ("surface", surface)):
        if img is None:
            continue
        arr = maps_out.get(tag)
        if arr is None:
            arr = pixels(img)
        rgba = arr if arr.shape[-1] == 4 else np.concatenate([arr, np.ones(arr.shape[:2] + (1,), np.float32)], -1)
        rgba[..., :3] = fill(np.clip(rgba[..., :3], 0.0, 1.0), cov)
        rgba[..., 3] = 1.0
        put(img, rgba)
    return note, paint_lab
