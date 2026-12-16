"""Route 66 kit: the rocks (rock_large, rock_small, rock_granite), sculpted and baked.

Owner, 29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks, diners, farm, lighting everything should be
cinematic and realistic." The rocks were faceted gems of 80 and 160 triangles. Each is now sculpted in detail as its
reference sheet has it (art/references/rock_large_views.png: a blocky red sandstone boulder, its faces split along
fracture planes, horizontal strata with a pale band, fine grain), then baked onto a light game mesh as a textured
model's three maps, which ComicToon lights as it lights the Meshy models (docs/ASSET_CONTRACT.md, "Meshy models"):

- ``<name>_color.jpg``: the stone's colour (strata, desert varnish over the weathered faces, sand on top, soil at the
  foot), darkened in its cracks and hollows by the sculpt's own ambient occlusion;
- ``<name>_normal.jpg``: the sculpt's chips, grooves and grain, as a tangent-space normal map (+Y up);
- ``<name>_surface.jpg``: rough stone (green), no metal (blue), as glTF packs it.

The sculpt: a convex block cut by fracture planes (a few near the six faces, more at random), its edges softened,
then chipped by fractal noise at three sizes, grooved along its strata and flattened underneath.

rock_granite is an Illinois fieldstone (art/references/rock_granite_views.png; owner, 29 Nov 2026: "use them
effectively in the demo levels"): a glacial erratic the plough turns up and the farmer piles at the field's edge, a
rounded dome of pink and grey granite, weathered in shallow curved sheets rather than split, speckled with black and
white crystals, grey-green lichen on its top, rust run down its sides, soil round its foot. A Meshy model of the
same name (art/meshy/route66/) would replace it, as it does the part-built models.
"""

from __future__ import annotations

import math
import os

import bpy
import numpy as np
from mathutils import Vector, noise
from PIL import Image

import kit_lib as K
import meshy_import as MI

KIT = "route66"


def _srgb_to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def _lin_to_srgb(c):
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


def _fractal(p, scale, octaves=4, seed=0.0):
    """Fractal noise in -1..1 at each point (mathutils' Perlin), offset by ``seed``."""
    off = Vector((seed * 17.3, seed * 7.1, seed * 3.7))
    return np.array([noise.fractal(Vector(q) * scale + off, 0.9, 2.0, octaves, noise_basis="PERLIN_ORIGINAL")
                     for q in p], "f4")


def sculpt(size, seed, granite=False):
    """The high-detail rock: an object of about 160,000 vertices, ``size`` (x, y, z) metres, its base on z = 0.
    ``granite``: rounded, as a glacier and the weather leave a granite boulder, and without strata."""
    rng = np.random.default_rng(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=7, radius=1.0)
    obj = bpy.context.active_object
    obj.name = "Sculpt"
    me = obj.data
    n = len(me.vertices)
    d = np.zeros(n * 3, "f4")
    me.vertices.foreach_get("co", d)
    d = d.reshape(-1, 3)
    d /= np.linalg.norm(d, axis=1, keepdims=True)

    def cut(normals, heights):                           # each point's distance out to each plane along its direction
        dots = d @ np.array(normals, "f4").T              # (unit normals)
        return np.where(dots > 1e-3, np.array(heights, "f4")[None, :] / np.maximum(dots, 1e-3), 1e3)

    if granite:
        # A dome, as the ice and the weather leave a granite boulder: round, a few broad flats where its sheets have
        # come away, widest a little above the ground and narrowing steadily to a small worn top, as the sheet's is (its
        # outline an ellipse whose middle stands a seventh of its height up). (Cut by planes alone, as the sandstone is,
        # it was a box with its corners rounded, and from page 1's drone a pile of them read as smooth mauve potatoes;
        # narrowed to its top, an egg; worn flat on top, a marshmallow; 16 Dec 2026.)
        flats = [v / np.linalg.norm(v) for v in [np.array((0.0, 0.0, 1.0)) + rng.normal(0.0, 0.3, 3)]
                 + [rng.normal(0.0, 1.0, 3) * (1.0, 1.0, 0.5) for _ in range(8)]]
        r_i = np.concatenate([np.ones((len(d), 1), "f4"),
                              cut(flats + [(0.0, 0.0, -1.0)], [0.93] + list(rng.uniform(0.8, 0.95, 8)) + [0.35])], axis=1)
        plane_of = np.zeros(len(d), int)
        k = 0.05
    else:
        # The block: a convex body cut by fracture planes, as sandstone splits: six near its faces, then many smaller
        # ones close to the surface that knock its edges and corners off in flat chips. Many, cut deep at depths of
        # their own, so its faces are the sheet's broken facets (14, from 0.9 deep, left it a smooth lump in the game,
        # 15 Dec 2026).
        normals, heights = [], []
        for axis in np.eye(3).tolist() + (-np.eye(3)).tolist():
            v = np.array(axis) + rng.normal(0.0, 0.2, 3)
            normals.append(v / np.linalg.norm(v))
            heights.append(rng.uniform(0.8, 0.92) if axis[2] >= 0 else 0.62)
        for _ in range(24):
            v = rng.normal(0.0, 1.0, 3)
            v[2] = abs(v[2]) * 0.9 + 0.05                # the chips are off its top and shoulders
            normals.append(v / np.linalg.norm(v))
            heights.append(rng.uniform(0.84, 1.0))
        r_i = cut(normals, heights)
        plane_of = np.argmin(r_i, axis=1)                # the plane each point lies on: 0-5 the block's weathered faces
        # Its edges worn round a little: at 0.008 its facets met in sharp creases, and under page 8's sun it read as a
        # crumpled orange tarp (preview, 15 Dec 2026).
        k = 0.02
    rmin = r_i.min(axis=1, keepdims=True)
    r = rmin[:, 0] - k * np.log(np.exp(-(r_i - rmin) / k).sum(axis=1))
    half = np.array(size, "f4") * 0.5
    p = d * r[:, None] * half[None, :]

    # Its detail along the surface's normal: a little lumpiness, rough breaks, fine grit; fine grooves along the
    # strata, where the softer layers have weathered back.
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    vn = np.zeros(n * 3, "f4")
    me.vertices.foreach_get("normal", vn)
    vn = vn.reshape(-1, 3)
    scale = float(min(size))
    ridged = 1.0 - np.abs(_fractal(p, 2.2 / scale, 4, seed + 1))
    disp = (_fractal(p, 0.8 / scale, 3, seed) * 0.02 + (ridged - 0.6) * 0.03
            + _fractal(p, 14.0 / scale, 3, seed + 2) * 0.005) * scale
    if granite:                                          # lopsided, as the sheet's is: a broad swell to one side
        disp += _fractal(p, 0.45 / scale, 2, seed + 3) * 0.07 * scale
    # Break faces: the surface split into cells (Voronoi, two sizes), each cell's face set at its own small tilt and
    # depth, with a step between them where the stone broke: the fractured look of the sheet's boulder.
    # (Granite exfoliates in broad, shallow, curved sheets: fewer cells, gentler steps.)
    # (The sandstone's steps deeper since 15 Dec 2026: at 0.022 and 0.007 its faces lit as smooth planes in the game.
    # Its large cells' edges eased over a wider band since the same day: crisp, with its planes' edges, they met in
    # sharp creases running every way, and by page 8's road it read as a crumpled orange tarp.)
    for cells, depth, tilt, soft in (((18, 0.02, 0.05, 0.03),) if granite else ((24, 0.04, 0.09, 0.05), (90, 0.012, 0.06, 0.02))):
        feat = p[rng.choice(len(p), cells, replace=False)]
        dist = np.linalg.norm(p[:, None, :] - feat[None, :, :], axis=2)
        near = np.argsort(dist, axis=1)[:, :2]
        d1 = dist[np.arange(len(p)), near[:, 0]]
        d2 = dist[np.arange(len(p)), near[:, 1]]
        ofs = rng.uniform(-1.0, 0.25, cells) * depth * scale
        tdir = rng.normal(0.0, 1.0, (cells, 3))
        def facet(c):
            return ofs[c] + np.einsum("ij,ij->i", p - feat[c], tdir[c]) * tilt * 0.5
        a1, a2 = facet(near[:, 0]), facet(near[:, 1])
        w = np.clip((d2 - d1) / (soft * scale), 0.0, 1.0)            # crisp, but not a tear, at the cells' edges
        disp += a1 * (0.5 + 0.5 * w) + a2 * (0.5 - 0.5 * w)
    if not granite:
        # Beds: layers of uneven thickness, most flush and a few soft ones weathered back as ledges that come and go
        # along their length, as the sheet's do. (Fine grooves at one spacing, 17 cm, drew even stripes across its
        # facets like a print on cloth: preview, page 8 at 470 m, 15 Dec 2026. Each bed and each block between the
        # joints weathered back alike was tried the same day: the boulder became a stack of sandbags, then a crate.)
        height = float(p[:, 2].max() - p[:, 2].min())
        lv = p[:, 2] - p[:, 2].min() + _fractal(p, 0.8 / scale, 2, seed + 7) * 0.03 * scale
        cuts = np.concatenate([[-1e3], np.cumsum((0.04 + 0.3 * rng.random(16) ** 2) * height), [1e3]])
        back = -(rng.random(len(cuts) + 1) ** 3) * 0.04 * scale
        bed = np.searchsorted(cuts, lv)                      # 1.. : between cuts[bed - 1] and cuts[bed]
        e = 0.012 * scale
        lo_w = 0.5 + 0.5 * np.clip((lv - cuts[bed - 1]) / e, 0.0, 1.0)
        hi_w = 0.5 + 0.5 * np.clip((cuts[bed] - lv) / e, 0.0, 1.0)
        r = back[bed] * lo_w * hi_w + back[bed - 1] * (1.0 - lo_w) * hi_w + back[bed + 1] * (1.0 - hi_w)
        disp += r * np.clip(0.55 + 0.7 * _fractal(p, 1.6 / scale, 2, seed + 4), 0.0, 1.0)
    # Joints: the sheet's boulder is split top to bottom by a crack or two where it parted along the bedrock's joints,
    # weathered open, the block either side of it a column of its own.
    if not granite:
        for _ in range(int(rng.integers(1, 3))):
            a = rng.uniform(0.0, math.pi)
            jn = np.array([math.cos(a), math.sin(a), 0.0], "f4")
            off = float(rng.uniform(-0.3, 0.3)) * float(np.abs(jn[:2] * half[:2]).sum())
            dist = p @ jn - off + _fractal(p, 1.5 / scale, 3, seed + 5) * 0.04 * scale
            open_ = 0.6 + 0.4 * np.clip(0.5 + _fractal(p, 1.0 / scale, 2, seed + 6), 0.0, 1.0)
            disp -= np.exp(-(dist / (0.016 * scale)) ** 2) * open_ * 0.05 * scale
    p = p + vn * disp[:, None]
    # Flat underneath where it sits, sunk a little into the ground.
    zcut = p[:, 2].min() + 0.14 * (p[:, 2].max() - p[:, 2].min())
    p[:, 2] = np.maximum(p[:, 2], zcut)
    p[:, 2] -= zcut + 0.04                       # (the kit allows 6 cm below the ground)
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    me.shade_smooth()
    fresh = me.attributes.new("Fresh", "FLOAT", "POINT")          # on a chip broken off, not a weathered face
    fresh.data.foreach_set("value", (plane_of >= 6).astype("f4"))
    return obj


def stone_colours(obj, seed, granite=False, varnish_k=0.6, dull=0.4):
    """Each vertex's stone colour (linear), as the sheet paints it, on the sculpt's colour attribute "Col".
    ``varnish_k``: how dark the desert varnish is over its weathered faces; ``dull``: how far toward a warm grey."""
    me = obj.data
    n = len(me.vertices)
    p = np.zeros(n * 3, "f4")
    me.vertices.foreach_get("co", p)
    p = p.reshape(-1, 3)
    vn = np.zeros(n * 3, "f4")
    me.vertices.foreach_get("normal", vn)
    vn = vn.reshape(-1, 3)
    rng = np.random.default_rng(seed + 100)
    height = p[:, 2].max() - p[:, 2].min()
    scale = height
    if granite:
        col, bare = granite_colours(p, vn, seed, height)
        attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
        attr.data.foreach_set("color", np.concatenate([_srgb_to_lin(np.clip(col, 0.0, 1.0)), np.ones((n, 1), "f4")], 1).ravel())
        me.attributes.new("Bare", "FLOAT", "POINT").data.foreach_set("value", bare.astype("f4"))
        return
    # Strata: layers of red shading into one another along a warped level, finer cross-bedding through them, a pale
    # band and a few pale seams. The sheet's stone runs from a dark brick red in its hollows to a pale pink-buff in its
    # seams (its 10th and 90th centiles #693B27 and #C2906F, 35% saturated): the first sculpt's was one smooth orange,
    # #7C472E to #A26041 at 45%, and under page 8's sun it stood by the road as an orange gem (15 Dec 2026).
    warp = _fractal(p, 0.6 / scale, 2, seed + 11) * 0.06 * scale
    level = (p[:, 2] + warp) / scale
    layer = np.clip(0.5 + 0.45 * _fractal(np.stack([level * 9.0, level * 0.0, level * 0.0], 1), 1.0, 4, seed + 15)
                    + 0.12 * _fractal(p, 3.0 / scale, 2, seed + 17), 0.0, 1.0)
    deep, red, light = _hex("#7A4231"), _hex("#985A42"), _hex("#B07558")
    col = np.where((layer < 0.5)[:, None], deep + (red - deep) * (layer / 0.5)[:, None],
                   red + (light - red) * ((layer - 0.5) / 0.5)[:, None]).astype("f4")
    fine = level * 34.0 + _fractal(p, 1.4 / scale, 2, seed + 18) * 1.5
    col *= (1.0 + 0.07 * np.sin(fine * 2.0 * math.pi) * np.clip(0.4 + _fractal(p, 1.8 / scale, 2, seed + 19), 0.0, 1.0))[:, None]
    pale = np.zeros(len(p), "f4")
    for at, w in [(rng.uniform(0.35, 0.6), 0.035)] + [(rng.uniform(0.1, 0.9), 0.01) for _ in range(3)]:
        pale = np.maximum(pale, np.exp(-((level - at) / w) ** 2))
    pale *= np.clip(0.6 + 0.6 * _fractal(p, 1.2 / scale, 2, seed + 16), 0.0, 1.0)
    col = col * (1.0 - 0.65 * pale[:, None]) + _hex("#CDA088") * 0.65 * pale[:, None]
    # Mottled, as weathered sandstone is.
    mott = _fractal(p, 2.5 / scale, 3, seed + 12)
    col *= (1.0 + 0.12 * mott)[:, None]
    # A chip broken off is fresh stone, lighter and pinker than the weathered faces round it; those carry the varnish.
    fresh = np.zeros(n, "f4")
    if "Fresh" in me.attributes:
        me.attributes["Fresh"].data.foreach_get("value", fresh)
    col = col * (1.0 + 0.12 * fresh)[:, None] * (1.0 - 0.2 * fresh[:, None]) + _hex("#B98068") * 0.2 * fresh[:, None]
    # Desert varnish: a boulder lying out on the desert floor wears a dark brown skin over its weathered faces, in broad
    # patches and in streaks down the steep ones; a chip broken off shows the red stone.
    q = p * np.array([2.2, 2.2, 0.5], "f4") / scale
    streak = np.clip((_fractal(q, 1.0, 3, seed + 13) - 0.1) * 2.5, 0.0, 1.0) * np.clip(1.0 - np.abs(vn[:, 2]) * 1.4, 0.0, 1.0)
    coat = np.clip(0.55 + 1.5 * _fractal(p, 0.8 / scale, 3, seed + 22), 0.0, 1.0)
    varnish = np.maximum(0.75 * coat, streak) * (1.0 - 0.85 * fresh)
    col = col * (1.0 - varnish_k * varnish[:, None]) + _hex("#4A372C") * varnish_k * varnish[:, None]
    # Fine sand settled on the top faces, the ground's own (Palette's desert soil, #60453A, before the fifth off below);
    # lichen on them, rust-orange and grey-green, in spots as the sheet has it.
    up = np.clip((vn[:, 2] - 0.55) * 3.0, 0.0, 1.0)
    top = up * (0.6 + 0.4 * _fractal(p, 6.0 / scale, 2, seed + 14))
    col = col * (1.0 - 0.4 * top[:, None]) + _hex("#785648") * 0.4 * top[:, None]
    spot = np.clip((_fractal(p, 7.0 / scale, 3, seed + 20) - 0.3) * 4.0, 0.0, 1.0) * np.clip((vn[:, 2] - 0.2) * 2.0, 0.0, 1.0)
    hue = np.clip(0.5 + 1.5 * _fractal(p, 2.0 / scale, 2, seed + 21), 0.0, 1.0)[:, None]
    lichen = _hex("#B47A3C") * hue + _hex("#8E8C70") * (1.0 - hue)
    col = col * (1.0 - 0.5 * spot[:, None]) + lichen * 0.5 * spot[:, None]
    foot = np.clip(1.0 - (p[:, 2] - p[:, 2].min()) / (0.12 * height), 0.0, 1.0)
    col = col * (1.0 - 0.6 * foot[:, None]) + _hex("#785648") * 0.6 * foot[:, None]
    # Under the desert's hard sun, as Palette's desert ground is: a fifth darker than the sheet, and two-fifths of the
    # way to a warm grey as light. At the sheet's own lightness the sunlit faces came out at #EC873F beside the ground's
    # #CB7D3D, glowing; at its own colour page 8's grade (saturation 1.12, contrast 1.22) doubled its saturation, and
    # from the high camera the stones stood out of the dusty brown soil as orange candy, #CF6E3B beside #81573A
    # (preview, 15 Dec 2026).
    lum = col @ np.array([0.2126, 0.7152, 0.0722], "f4")
    col += (lum[:, None] * np.array([1.04, 1.0, 0.95], "f4") - col) * dull
    col = _srgb_to_lin(np.clip(col * 0.8, 0.0, 1.0))
    attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
    attr.data.foreach_set("color", np.concatenate([col, np.ones((n, 1), "f4")], 1).ravel())


def granite_colours(p, vn, seed, height):
    """The fieldstone's colours (sRGB) as its sheet has them: pink feldspar and grey in broad patches, grey-green lichen
    on the top, rust run down the sides from the iron in it, soil round the foot. Returns them and how bare the stone is
    (0 under the lichen and the soil), where its crystals show (stone_material)."""
    s = height
    patch = np.clip(0.68 + 0.7 * _fractal(p, 1.6 / s, 3, seed + 21), 0.0, 1.0)
    col = _hex("#B07E6C") * patch[:, None] + _hex("#857774") * (1.0 - patch)[:, None]
    col *= (1.0 + 0.1 * _fractal(p, 5.0 / s, 2, seed + 22))[:, None]
    # Lichen crusted over its top in patches of spots, as the sheet has it (a soft wash of green at first: from the
    # road it did not show, 16 Dec 2026).
    top = np.clip((vn[:, 2] - 0.2) * 2.5, 0.0, 1.0)
    crust = np.clip((_fractal(p, 10.0 / s, 2, seed + 27) + 0.35) * 2.5, 0.0, 1.0)
    lichen = np.clip((_fractal(p, 2.4 / s, 3, seed + 23) + 0.3) * 3.0, 0.0, 1.0) * top * crust
    pale = np.clip(0.5 + 0.8 * _fractal(p, 7.0 / s, 2, seed + 24), 0.0, 1.0)
    lich = _hex("#A3A68A") * pale[:, None] + _hex("#7E836A") * (1.0 - pale)[:, None]
    col = col * (1.0 - 0.85 * lichen[:, None]) + lich * 0.85 * lichen[:, None]
    q = p * np.array([5.0, 5.0, 0.4], "f4") / s
    rust = np.clip((_fractal(q, 1.0, 3, seed + 25) - 0.05) * 3.0, 0.0, 1.0) * np.clip(1.0 - np.abs(vn[:, 2]) * 1.2, 0.0, 1.0)
    col = col * (1.0 - 0.75 * rust[:, None]) + _hex("#A65A28") * 0.75 * rust[:, None]
    # Soil to a fifth of its height or so, the line ragged. (To a tenth, three-quarters strong, it was a pale brown
    # rim the grass hid, 16 Dec 2026.)
    rise = 0.26 * height * (1.0 + 0.5 * _fractal(p, 3.0 / s, 2, seed + 26))
    foot = np.clip(1.4 - 1.4 * (p[:, 2] - p[:, 2].min()) / rise, 0.0, 1.0)
    return (col * (1.0 - 0.9 * foot[:, None]) + _hex("#4A3526") * 0.9 * foot[:, None],
            (1.0 - 0.85 * lichen) * (1.0 - foot))


def stone_material(seed, granite=False):
    """The sculpt's material for the bake: its vertex colours, with fine grain in colour and in bump."""
    m = bpy.data.materials.new("Stone")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "Col"
    coord = nt.nodes.new("ShaderNodeTexCoord")
    grain = nt.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 90.0
    grain.inputs["Detail"].default_value = 6.0
    nt.links.new(coord.outputs["Object"], grain.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeMapRange")
    ramp.inputs["From Min"].default_value = 0.3
    ramp.inputs["From Max"].default_value = 0.7
    ramp.inputs["To Min"].default_value = 0.86
    ramp.inputs["To Max"].default_value = 1.1
    nt.links.new(grain.outputs["Fac"], ramp.inputs["Value"])
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs["Factor"].default_value = 1.0
    nt.links.new(attr.outputs["Color"], mul.inputs["A"])
    nt.links.new(ramp.outputs["Result"], mul.inputs["B"])
    base = mul.outputs["Result"]
    if granite:
        # Its crystals: black mica and white quartz, a few millimetres each, through the pink and grey, where the stone
        # is bare, half seen. (Over the lichen and the soil too, a tenth white and a sixth black at full strength, they
        # turned the foot's dark soil a pale grey and the whole stone salt and pepper, its quartz a white texel apiece,
        # as big as a pixel by the road, 16 Dec 2026.)
        bare = nt.nodes.new("ShaderNodeAttribute")
        bare.attribute_name = "Bare"
        cry = nt.nodes.new("ShaderNodeTexNoise")
        cry.inputs["Scale"].default_value = 260.0
        cry.inputs["Detail"].default_value = 1.0
        nt.links.new(coord.outputs["Object"], cry.inputs["Vector"])
        for edge, colour, op, seen in ((0.58, (0.05, 0.045, 0.045, 1.0), "GREATER_THAN", 0.6),
                                       (0.385, (0.72, 0.68, 0.64, 1.0), "LESS_THAN", 0.4)):
            cmp = nt.nodes.new("ShaderNodeMath")
            cmp.operation = op
            cmp.inputs[1].default_value = edge
            nt.links.new(cry.outputs["Fac"], cmp.inputs[0])
            on = nt.nodes.new("ShaderNodeMath")              # the crystal, where the stone is bare, so far seen
            on.operation = "MULTIPLY_ADD"
            nt.links.new(bare.outputs["Fac"], on.inputs[0])
            on.inputs[1].default_value = seen
            on.inputs[2].default_value = 0.0
            fac = nt.nodes.new("ShaderNodeMath")
            fac.operation = "MULTIPLY"
            nt.links.new(cmp.outputs["Value"], fac.inputs[0])
            nt.links.new(on.outputs["Value"], fac.inputs[1])
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.inputs["B"].default_value = colour
            nt.links.new(fac.outputs["Value"], mix.inputs["Factor"])
            nt.links.new(base, mix.inputs["A"])
            base = mix.outputs["Result"]
    nt.links.new(base, bsdf.inputs["Base Color"])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.35
    bump.inputs["Distance"].default_value = 0.004
    grit = nt.nodes.new("ShaderNodeTexNoise")
    grit.inputs["Scale"].default_value = 160.0
    grit.inputs["Detail"].default_value = 8.0
    nt.links.new(coord.outputs["Object"], grit.inputs["Vector"])
    nt.links.new(grit.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def bake_image(name, px, data):
    img = bpy.data.images.new(name, px, px, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color" if data else "Linear Rec.709"
    return img


def bake(high, low, px, ext):
    """Bakes the sculpt onto the game mesh: (colour linear RGB, ambient occlusion, tangent normal 0..1), each px^2."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    # A wide margin, its edges extended: the empty texels between the unwrap's islands bled in at a distance (as the
    # map's mips shrink) and a black normal there faces backwards, so the seams showed as black slivers.
    sc.render.bake.margin = 24
    if hasattr(sc.render.bake, "margin_type"):
        sc.render.bake.margin_type = "EXTEND"
    sc.render.bake.use_selected_to_active = True
    sc.render.bake.cage_extrusion = ext
    sc.render.bake.max_ray_distance = ext * 3.0
    mat = bpy.data.materials.new("Target")
    mat.use_nodes = True
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    low.data.materials.clear()
    low.data.materials.append(mat)
    mat.node_tree.nodes.active = node
    bpy.ops.object.select_all(action="DESELECT")
    high.select_set(True)
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    out = {}
    for kind, data, samples in (("DIFFUSE", False, 4), ("AO", True, 48), ("NORMAL", True, 4)):
        img = bake_image("bake_" + kind, px, data)
        node.image = img
        sc.cycles.samples = samples
        if kind == "DIFFUSE":
            bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"})
        elif kind == "NORMAL":
            sc.render.bake.normal_space = "TANGENT"
            bpy.ops.object.bake(type="NORMAL")
        else:
            bpy.ops.object.bake(type="AO")
        a = np.array(img.pixels[:], "f4").reshape(px, px, 4)[::-1, :, :3]     # top row first, as an image file
        out[kind] = a
        bpy.data.images.remove(img)
    return out["DIFFUSE"], out["AO"][..., 0], out["NORMAL"]


def save_jpeg(arr01, path, quality=92):
    Image.fromarray((np.clip(arr01, 0.0, 1.0) * 255.0 + 0.5).astype("u1"), "RGB").save(path, quality=quality)


def build_rock(name, display, size, seed, tris, px, granite=False, varnish_k=0.6, dull=0.4):
    def build():
        K.reset_scene()
        high = sculpt(size, seed, granite)
        stone_colours(high, seed, granite, varnish_k, dull)
        high.data.materials.append(stone_material(seed, granite))
        # The game mesh: the sculpt decimated, smooth, unwrapped for the bake.
        low = high.copy()
        low.data = high.data.copy()
        low.name = "Body"
        bpy.context.scene.collection.objects.link(low)
        low.modifiers.clear()
        MI.decimate(low, tris)
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = low
        low.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.012)
        bpy.ops.object.mode_set(mode="OBJECT")
        while len(low.data.uv_layers) > 1:
            low.data.uv_layers.remove(low.data.uv_layers[1])
        colour, ao, nmap = bake(high, low, px, 0.06 * min(size))
        # Whatever the margin left empty (no ray landed there, so its colour is nothing at all): the stone's mean colour,
        # full light, a flat normal. (Told at first by a black normal, which Blender's normal bake never leaves, it found
        # none, and a tenth to a sixth of each rock's colour map stayed black, to bleed into its seams far off,
        # 16 Dec 2026.)
        empty = colour.max(-1) <= 0.0
        colour[empty] = colour[~empty].mean(0)
        ao[empty] = 1.0
        nmap[empty] = (0.5, 0.5, 1.0)
        # The stone's colour, darker in its cracks and hollows (the game has no shadow of its own there).
        occl = 0.35 + 0.65 * np.clip(ao, 0.0, 1.0) ** 1.4
        lit = colour * occl[..., None]
        folder = os.path.join(K.MODELS_DIR, KIT)
        save_jpeg(_lin_to_srgb(lit), os.path.join(folder, name + "_color.jpg"), 90)
        save_jpeg(nmap, os.path.join(folder, name + "_normal.jpg"), 95)
        rough = np.clip(0.78 + 0.18 * (1.0 - ao), 0.0, 1.0)
        surface = np.stack([np.ones_like(rough), rough, np.zeros_like(rough)], -1)
        save_jpeg(surface, os.path.join(folder, name + "_surface.jpg"), 92)
        bpy.data.objects.remove(high)
        # As a textured model: UV0 the bake's, UV2 = (0, 1), vertex colour white.
        low.data.uv_layers[0].name = "UVMap"
        MI.textured(low)
        MI.smooth(low, 60.0)
        lo, hi = K.scene_bounds([low])
        return K.export_model(name, KIT, display_name=display, footprint=(round(hi.x - lo.x, 2), round(hi.y - lo.y, 2)),
                              extra={"category": "rock", "solid": True, "texture": name + "_color", "method": "sculpted"},
                              smooth=True)
    return build


ROCKS = {
    "rock_large": build_rock("rock_large", "Large Rock", (4.2, 3.8, 2.9), 7, 2400, 1024),
    "rock_small": build_rock("rock_small", "Small Rock", (1.5, 1.3, 1.0), 11, 900, 512),
    # (Its sphere 1.75 m tall, cut a third of the way down: a stone about a metre high, as before its dome.)
    "rock_granite": build_rock("rock_granite", "Granite Fieldstone", (1.5, 1.35, 1.75), 23, 1000, 512, granite=True),
    # A cobble of the desert floor, laid by the hundred beside page 8's road (Verges.Stones): the small rock's sandstone at
    # a third of its size and a quarter of its triangles, its weathered faces darker with varnish, as stones lying out
    # on the desert are, and duller. The small rock scaled down stood out of the dusty brown floor as orange beads, and
    # at the small rock's colours this one still did, #85513A beside the floor's #7E5E4F (preview, 15 Dec 2026).
    "rock_cobble": build_rock("rock_cobble", "Desert Cobble", (0.55, 0.46, 0.3), 41, 240, 256, varnish_k=0.95, dull=0.7),
}
for _name, _fn in ROCKS.items():
    if MI.source(KIT, _name):          # a Meshy model of it would replace the sculpt
        continue
    K.OVERRIDES[(KIT, _name)] = _fn
# New with the photos: the fieldstone, and the desert cobble (no scripted stand-ins to replace, so they join the kit).
for _name, _display in (("rock_granite", "Granite Fieldstone"), ("rock_cobble", "Desert Cobble")):
    if not any(md.name == _name for md in K.REGISTRY.get(KIT, [])):
        K.REGISTRY.setdefault(KIT, []).append(K.ModelDef(_name, KIT, ROCKS[_name], _display))
