"""Route 66 kit: the round hay bale (hay_bale), modelled and textured as straw.

Owner, 29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks, diners, farm, lighting everything should be
cinematic and realistic." The bale was a smooth drum painted with a cartoon spiral. Now it is a textured model as the
Meshy ones are (``<name>_color``, ``_normal``, ``_surface``): a bale 1.6 m across and 1.5 m wide lying on its side,
barrelled and squashed where it sits, its game mesh laid out so that every texel's place on the bale is known; so its
maps are worked out texel by texel, not painted:

- the round face: straw wound round it in strands, the twine wraps across them, greyed and darkened where the weather
  has sat on top, stained where it sits on the ground;
- the two ends: the rolled layers in a spiral, the straw laid along them, grooves between, a darker core.

The normal map comes from the same straw's relief (strands, layers, twine), so the low sun rakes across it.
"""

from __future__ import annotations

import math
import os

import bpy
import numpy as np
from PIL import Image

import kit_lib as K
import meshy_import as MI

KIT = "route66"
R, HW = 0.8, 0.75                 # radius, half width (the axis along x)
SEG = 40                          # round the bale
PX = 1024                         # the maps: the round face in the bottom half, the two ends side by side above it
# The round face's profile, from the -x end to the +x end: (radius factor, x).
PROFILE = [(0.9, -HW), (0.975, -HW + 0.05), (1.0, -HW + 0.2), (1.02, 0.0), (1.0, HW - 0.2), (0.975, HW - 0.05), (0.9, HW)]
END_RINGS = [0.0, 0.3, 0.6, 0.9]  # the ends' rings, as fractions of R
END_UV = ((0.25, 0.75), (0.75, 0.75))
END_UV_R = 0.24                   # the end disc's radius in uv, for 0.9 R


def _profile_arc():
    pts = [(f * R, x) for f, x in PROFILE]
    s = [0.0]
    for (r0, x0), (r1, x1) in zip(pts, pts[1:]):
        s.append(s[-1] + math.hypot(r1 - r0, x1 - x0))
    return pts, s


def _noise_field(seed, size=256):
    return np.random.default_rng(seed).random((size, size)).astype("f4")


def _vnoise(field, x, y):
    """Value noise of ``field`` (wrapped) at float arrays x, y: 0..1."""
    n = field.shape[0]
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - xi, y - yi
    ux, uy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = field[yi % n, xi % n]
    b = field[yi % n, (xi + 1) % n]
    c = field[(yi + 1) % n, xi % n]
    d = field[(yi + 1) % n, (xi + 1) % n]
    return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy


def _fbm(field, x, y, octaves=4):
    v, amp, tot = 0.0, 0.5, 0.0
    for o in range(octaves):
        v = v + amp * _vnoise(field, x * (2.03 ** o) + o * 17.1, y * (2.03 ** o) + o * 9.3)
        tot += amp
        amp *= 0.5
    return v / tot


def _hex(h):
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (1, 3, 5)], "f4")


def build_mesh():
    """The game mesh (axis along x, on the ground), its uv laid out as the maps are."""
    pts, s = _profile_arc()
    L = s[-1]
    verts, uvs, faces = [], [], []
    # The round face: a ring of SEG + 1 vertices (the seam doubled) at each profile point.
    for j, ((r, x), sj) in enumerate(zip(pts, s)):
        for i in range(SEG + 1):
            th = i / SEG * 2 * math.pi
            verts.append((x, r * math.sin(th), R + r * math.cos(th)))
            uvs.append((i / SEG, 0.5 * sj / L))
    ring = SEG + 1
    for j in range(len(pts) - 1):
        for i in range(SEG):
            a, b = j * ring + i, j * ring + i + 1
            faces.append((a, b, b + ring, a + ring))
    # The ends: discs, a little domed, in their own squares of the map.
    for e, sign in enumerate((-1.0, 1.0)):
        cu, cv = END_UV[e]
        base = len(verts)
        for k, f in enumerate(END_RINGS):
            dome = 0.03 * (1.0 - (f / END_RINGS[-1]) ** 2)
            for i in range(SEG + 1 if f > 0 else 1):
                th = i / SEG * 2 * math.pi
                r = f * R
                verts.append((sign * (HW + dome), r * math.sin(th), R + r * math.cos(th)))
                ru = END_UV_R * f / END_RINGS[-1]
                uvs.append((cu + ru * math.sin(th) * (-sign), cv + ru * math.cos(th)))
        # the centre fan, then the rings
        for i in range(SEG):
            a, b = base + 1 + i, base + 1 + i + 1
            faces.append((base, a, b) if sign < 0 else (base, b, a))
        for k in range(1, len(END_RINGS) - 1):
            r0 = base + 1 + (k - 1) * ring
            r1 = r0 + ring
            for i in range(SEG):
                q = (r0 + i, r1 + i, r1 + i + 1, r0 + i + 1)
                faces.append(q if sign < 0 else q[::-1])
    # Every face turned outward (the bale is convex): wound by hand, some faced in, and the game culls their backs.
    centre = np.array([0.0, 0.0, R])
    oriented = []
    for f in faces:
        p = [np.array(verts[i]) for i in f]
        n = np.cross(p[1] - p[0], p[2] - p[0])
        if np.dot(n, sum(p) / len(p) - centre) < 0:
            f = tuple(reversed(f))
        oriented.append(f)
    faces = oriented
    # Squashed a little where it sits.
    out = []
    for x, y, z in verts:
        if z < 0.12:
            z = 0.12 - (0.12 - z) * 0.4
        out.append((x, y, z))
    # Set down on the ground (the squash lifted it), a little into it.
    lo = min(p[2] for p in out)
    out = [(x, y, z - lo - 0.02) for x, y, z in out]
    return out, uvs, faces


def straw_maps(seed=5):
    """The colour (sRGB 0..1), normal (0..1) and surface (glTF packing) maps, PX square, top row first."""
    pts, s = _profile_arc()
    L = s[-1]
    rs = np.array([p[0] for p in pts]); xs = np.array([p[1] for p in pts]); ss = np.array(s)
    v, u = np.mgrid[0:PX, 0:PX].astype("f4")
    u = (u + 0.5) / PX
    v = (v + 0.5) / PX                  # v up: row 0 is v = 0 here (flipped at the end)
    f1, f2, f3 = _noise_field(seed), _noise_field(seed + 1), _noise_field(seed + 2)
    straw, pale, deep = _hex("#C8A45A"), _hex("#DEC27E"), _hex("#9A7A3E")
    grey, soil = _hex("#8D8572"), _hex("#5E4A34")
    col = np.zeros((PX, PX, 3), "f4")
    h = np.zeros((PX, PX), "f4")
    mpp_u = np.zeros((PX, PX), "f4") + 1e-3   # metres per texel along u and v
    mpp_v = np.zeros((PX, PX), "f4") + 1e-3

    # ---- the round face (v < 0.5)
    side = v < 0.5
    sv = v / 0.5 * L                           # metres along the profile from the -x end
    th = u * 2 * math.pi
    rad = np.interp(sv, ss, rs)
    circ = 2 * math.pi * rad
    arc = u * circ                              # metres round
    fib = _fbm(f1, arc / 0.18, sv / 0.0035, 3)          # strands wound round: long round, thin across
    lumps = _fbm(f2, arc / 0.25, sv / 0.2, 3)
    c_side = deep + (pale - deep) * np.clip(fib * 1.25 - 0.1, 0, 1)[..., None]
    c_side = c_side * (0.9 + 0.2 * lumps)[..., None]
    twine_s = np.abs(((sv + 0.02 * np.sin(arc * 3.0)) / 0.115) % 1.0 - 0.5) * 0.115
    twine = np.exp(-(twine_s / 0.0022) ** 2) * (np.abs(np.interp(sv, ss, xs)) < HW - 0.1)
    c_side = c_side * (1 - 0.6 * twine[..., None]) + _hex("#E8E2CC") * 0.6 * twine[..., None]
    top = np.clip(np.cos(th), 0, 1) ** 1.6                       # where the weather sits
    weather = top * (0.22 + 0.18 * _fbm(f3, arc / 1.2, sv / 1.0, 3))
    c_side = c_side * (1 - weather[..., None]) + grey * weather[..., None]
    ground = np.clip(-np.cos(th) - 0.75, 0, 1) * 4.0                 # where it sits
    c_side = c_side * (1 - 0.5 * ground[..., None]) + soil * 0.5 * ground[..., None]
    h_side = (fib - 0.5) * 0.004 + (lumps - 0.5) * 0.012 - twine * 0.003
    col[side] = c_side[side]
    h[side] = h_side[side]
    mpp_u[side] = (circ / PX)[side]
    mpp_v[side] = L / (0.5 * PX)

    # ---- the ends (v >= 0.5): the rolled layers in a spiral
    for e in range(2):
        cu, cv = END_UV[e]
        du, dv = u - cu, v - cv
        rho = np.sqrt(du * du + dv * dv) / END_UV_R * END_RINGS[-1] * R      # metres from the centre
        phi = np.arctan2(du, dv)
        inside = (v >= 0.5) & ((u < 0.5) if e == 0 else (u >= 0.5))
        # (Uneven: a press rolls the layers loose and tight, and their edges are ragged with straw.)
        layer = rho / 0.034 - phi / (2 * math.pi) + 2.2 * _fbm(f2, rho / 0.22 + e * 31.0, phi * 1.6, 3) \
            + 0.35 * _fbm(f3, rho * phi / 0.05 + e * 11.0, rho / 0.02, 2)
        groove = np.clip(1 - np.abs(layer % 1.0 - 0.5) * 2 * 1.4, 0, 1) ** 2
        groove *= 0.35 + 0.65 * _fbm(f3, rho / 0.1 + e * 5.0, phi * 3.0, 2)
        lay = _fbm(f1, rho * phi / 0.08 + e * 57.0, rho / 0.004, 3)            # straw laid along the layers
        tufts = np.clip((_fbm(f2, rho * phi / 0.03 + e * 3.0, rho / 0.03, 2) - 0.62) * 4.0, 0, 1)  # straw sticking out
        c_end = deep + (pale - deep) * np.clip(lay * 1.2 - 0.05, 0, 1)[..., None]
        c_end = c_end * (1 - 0.35 * groove[..., None]) * (1 + 0.18 * tufts[..., None])
        core = np.clip(1 - rho / 0.14, 0, 1)
        c_end = c_end * (1 - 0.35 * core[..., None])
        wtop = np.clip(np.cos(phi), 0, 1) * np.clip(rho / (0.9 * R), 0, 1) ** 2 * 0.35
        c_end = c_end * (1 - wtop[..., None]) + grey * wtop[..., None]
        h_end = -groove * 0.006 + (lay - 0.5) * 0.003 + tufts * 0.004
        col[inside] = c_end[inside]
        h[inside] = h_end[inside]
        mpp_u[inside] = END_RINGS[-1] * R / (END_UV_R * PX)
        mpp_v[inside] = END_RINGS[-1] * R / (END_UV_R * PX)

    # The relief as a tangent-space normal map (+u, +v, out), and its hollows a little darker in the colour.
    dh_dv, dh_du = np.gradient(h)
    nx, ny = -dh_du / mpp_u, -dh_dv / mpp_v
    n = np.stack([nx, ny, np.ones_like(nx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    cavity = np.clip(-h / 0.008, 0, 1)
    col *= (1 - 0.25 * cavity)[..., None]
    rough = np.clip(0.82 + 0.12 * cavity + 0.04 * (_vnoise(f3, u * 300, v * 300) - 0.5), 0, 1)
    surface = np.stack([np.ones_like(rough), rough, np.zeros_like(rough)], -1)
    flip = lambda a: a[::-1]
    return flip(np.clip(col, 0, 1)), flip(n * 0.5 + 0.5), flip(surface)


def save(arr, path, q):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype("u1"), "RGB").save(path, quality=q)


def build_hay_bale():
    K.reset_scene()
    verts, uvs, faces = build_mesh()
    me = bpy.data.meshes.new("Body")
    me.from_pydata(verts, [], faces)
    me.update()
    uv = me.uv_layers.new(name="UVMap")
    li = np.zeros(len(me.loops), int)
    me.loops.foreach_get("vertex_index", li)
    uv.data.foreach_set("uv", np.array(uvs, "f4")[li].ravel())
    obj = bpy.data.objects.new("Body", me)
    bpy.context.scene.collection.objects.link(obj)
    MI.textured(obj)
    MI.smooth(obj, 50.0)
    col, nrm, surf = straw_maps()
    folder = os.path.join(K.MODELS_DIR, KIT)
    save(col, os.path.join(folder, "hay_bale_color.jpg"), 90)
    save(nrm, os.path.join(folder, "hay_bale_normal.jpg"), 95)
    save(surf, os.path.join(folder, "hay_bale_surface.jpg"), 92)
    return K.export_model("hay_bale", KIT, display_name="Round Hay Bale", footprint=(1.5, 1.6), smooth=True,
                          extra={"category": "farm", "solid": True, "texture": "hay_bale_color", "method": "modelled"})


if not MI.source(KIT, "hay_bale"):
    K.OVERRIDES[(KIT, "hay_bale")] = build_hay_bale
