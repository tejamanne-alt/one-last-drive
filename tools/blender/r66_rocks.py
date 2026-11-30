"""Route 66 kit: the rocks (rock_large, rock_small, rock_granite), sculpted and baked.

Owner, 29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks, diners, farm, lighting everything should be
cinematic and realistic." The rocks were faceted gems of 80 and 160 triangles. Each is now sculpted in detail as its
reference sheet has it (art/references/rock_large_views.png: a blocky red sandstone boulder, its faces split along
fracture planes, horizontal strata with a pale band, fine grain), then baked onto a light game mesh as a textured
model's three maps, which ComicToon lights as it lights the Meshy models (docs/ASSET_CONTRACT.md, "Meshy models"):

- ``<name>_color.jpg``: the stone's colour (strata, desert varnish down the steep faces, sand on top, soil at the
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

    # The block: a convex body cut by fracture planes, as sandstone splits: six near its faces, then many smaller
    # ones close to the surface that knock its edges and corners off in flat chips. The edges stay crisp (a tight
    # soft min), as the sheet's are.
    normals, heights = [], []
    for axis in np.eye(3).tolist() + (-np.eye(3)).tolist():
        v = np.array(axis) + rng.normal(0.0, 0.2, 3)
        normals.append(v / np.linalg.norm(v))
        if granite:       # a dome: its sides and top all but round, its foot cut flat high up
            heights.append(rng.uniform(0.95, 1.02) if axis[2] >= 0 else 0.5)
        else:
            heights.append(rng.uniform(0.8, 0.92) if axis[2] >= 0 else 0.62)
    # (Few: many planes at like depths round the block into a bun.)
    for _ in range(12 if granite else 14):
        v = rng.normal(0.0, 1.0, 3)
        v[2] = abs(v[2]) * 0.9 + 0.05                    # the chips are off its top and shoulders
        normals.append(v / np.linalg.norm(v))
        heights.append(rng.uniform(0.97, 1.06) if granite else rng.uniform(0.9, 1.02))
    nrm = np.array(normals, "f4")
    h = np.array(heights, "f4")
    dots = d @ nrm.T
    r_i = np.where(dots > 1e-3, h[None, :] / np.maximum(dots, 1e-3), 1e3)
    rmin = r_i.min(axis=1, keepdims=True)
    k = 0.05 if granite else 0.008                       # granite's planes melt into one rounded dome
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
    # Break faces: the surface split into cells (Voronoi, two sizes), each cell's face set at its own small tilt and
    # depth, with a step between them where the stone broke: the fractured look of the sheet's boulder.
    # (Granite exfoliates in broad, shallow, curved sheets: fewer cells, gentler steps.)
    for cells, depth, tilt in (((18, 0.012, 0.04),) if granite else ((24, 0.022, 0.07), (90, 0.007, 0.05))):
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
        w = np.clip((d2 - d1) / (0.02 * scale) , 0.0, 1.0)          # crisp, but not a tear, at the cells' edges
        disp += a1 * (0.5 + 0.5 * w) + a2 * (0.5 - 0.5 * w)
    warp = _fractal(p, 0.7 / scale, 2, seed + 3) * 0.05 * scale
    spacing = 0.06 * scale
    zb = (p[:, 2] + warp) / spacing
    groove = 1.0 - np.clip(np.abs(zb - np.round(zb)) / 0.18, 0.0, 1.0)
    irregular = np.clip(0.5 + 0.8 * _fractal(p, 2.0 / scale, 2, seed + 4), 0.0, 1.0)
    disp -= groove ** 2 * irregular * 0.007 * scale * (0.0 if granite else 1.0)
    p = p + vn * disp[:, None]
    # Flat underneath where it sits, sunk a little into the ground.
    zcut = p[:, 2].min() + 0.14 * (p[:, 2].max() - p[:, 2].min())
    p[:, 2] = np.maximum(p[:, 2], zcut)
    p[:, 2] -= zcut + 0.04                       # (the kit allows 6 cm below the ground)
    me.vertices.foreach_set("co", p.ravel())
    me.update()
    me.shade_smooth()
    return obj


def stone_colours(obj, seed, granite=False):
    """Each vertex's stone colour (linear), as the sheet paints it, on the sculpt's colour attribute "Col"."""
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
        col = granite_colours(p, vn, seed, height)
        attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
        attr.data.foreach_set("color", np.concatenate([_srgb_to_lin(np.clip(col, 0.0, 1.0)), np.ones((n, 1), "f4")], 1).ravel())
        return
    # Strata: fine layers of red shading into one another along a warped level, and a subtle pale band.
    warp = _fractal(p, 0.6 / scale, 2, seed + 11) * 0.06 * scale
    level = (p[:, 2] + warp) / scale
    layer = np.clip(0.5 + 0.45 * _fractal(np.stack([level * 9.0, level * 0.0, level * 0.0], 1), 1.0, 4, seed + 15)
                    + 0.12 * _fractal(p, 3.0 / scale, 2, seed + 17), 0.0, 1.0)
    deep, red, orange = _hex("#82442D"), _hex("#9C5436"), _hex("#AE6848")
    col = np.where((layer < 0.5)[:, None], deep + (red - deep) * (layer / 0.5)[:, None],
                   red + (orange - red) * ((layer - 0.5) / 0.5)[:, None]).astype("f4")
    band_at = rng.uniform(0.35, 0.6)
    pale = np.exp(-((level - band_at) / 0.035) ** 2) * np.clip(0.6 + 0.6 * _fractal(p, 1.2 / scale, 2, seed + 16), 0.0, 1.0)
    col = col * (1.0 - 0.6 * pale[:, None]) + _hex("#C98A66") * 0.6 * pale[:, None]
    # Mottled, as weathered sandstone is.
    mott = _fractal(p, 2.5 / scale, 3, seed + 12)
    col *= (1.0 + 0.12 * mott)[:, None]
    # Desert varnish: patches of dark brown running down the steep faces.
    q = p * np.array([2.2, 2.2, 0.5], "f4") / scale
    streak = np.clip((_fractal(q, 1.0, 3, seed + 13) - 0.25) * 2.0, 0.0, 1.0) * np.clip(1.0 - np.abs(vn[:, 2]) * 1.4, 0.0, 1.0)
    col = col * (1.0 - 0.35 * streak[:, None]) + _hex("#5A3020") * 0.35 * streak[:, None]
    # Fine sand settled on the top faces; soil splashed up round the foot.
    top = np.clip((vn[:, 2] - 0.55) * 3.0, 0.0, 1.0) * (0.6 + 0.4 * _fractal(p, 6.0 / scale, 2, seed + 14))
    col = col * (1.0 - 0.45 * top[:, None]) + _hex("#C69468") * 0.45 * top[:, None]
    foot = np.clip(1.0 - (p[:, 2] - p[:, 2].min()) / (0.12 * height), 0.0, 1.0)
    col = col * (1.0 - 0.6 * foot[:, None]) + _hex("#6B4631") * 0.6 * foot[:, None]
    col = _srgb_to_lin(np.clip(col, 0.0, 1.0))
    attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
    attr.data.foreach_set("color", np.concatenate([col, np.ones((n, 1), "f4")], 1).ravel())


def granite_colours(p, vn, seed, height):
    """The fieldstone's colours (sRGB) as its sheet has them: pink feldspar and grey in broad patches, grey-green lichen
    on the top, rust run down the sides from the iron in it, soil round the foot. (Its crystals are the bake's.)"""
    s = height
    patch = np.clip(0.68 + 0.7 * _fractal(p, 1.6 / s, 3, seed + 21), 0.0, 1.0)
    col = _hex("#B07E6C") * patch[:, None] + _hex("#857774") * (1.0 - patch)[:, None]
    col *= (1.0 + 0.1 * _fractal(p, 5.0 / s, 2, seed + 22))[:, None]
    top = np.clip((vn[:, 2] - 0.25) * 2.0, 0.0, 1.0)
    lichen = np.clip((_fractal(p, 2.4 / s, 3, seed + 23) + 0.3) * 3.0, 0.0, 1.0) * top
    pale = np.clip(0.5 + 0.8 * _fractal(p, 7.0 / s, 2, seed + 24), 0.0, 1.0)
    lich = _hex("#A3A68A") * pale[:, None] + _hex("#7E836A") * (1.0 - pale)[:, None]
    col = col * (1.0 - 0.85 * lichen[:, None]) + lich * 0.85 * lichen[:, None]
    q = p * np.array([3.0, 3.0, 0.45], "f4") / s
    rust = np.clip((_fractal(q, 1.0, 3, seed + 25) - 0.05) * 3.0, 0.0, 1.0) * np.clip(1.0 - np.abs(vn[:, 2]) * 1.2, 0.0, 1.0)
    col = col * (1.0 - 0.6 * rust[:, None]) + _hex("#A0582A") * 0.6 * rust[:, None]
    foot = np.clip(1.0 - (p[:, 2] - p[:, 2].min()) / (0.22 * height), 0.0, 1.0) ** 0.8
    return col * (1.0 - 0.75 * foot[:, None]) + _hex("#4E3A2C") * 0.75 * foot[:, None]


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
        # Its crystals: black mica and white quartz, a few millimetres each, through the pink and grey.
        cry = nt.nodes.new("ShaderNodeTexNoise")
        cry.inputs["Scale"].default_value = 260.0
        cry.inputs["Detail"].default_value = 1.0
        nt.links.new(coord.outputs["Object"], cry.inputs["Vector"])
        for edge, colour, op in ((0.58, (0.05, 0.045, 0.045, 1.0), "GREATER_THAN"), (0.385, (0.72, 0.68, 0.64, 1.0), "LESS_THAN")):
            cmp = nt.nodes.new("ShaderNodeMath")
            cmp.operation = op
            cmp.inputs[1].default_value = edge
            nt.links.new(cry.outputs["Fac"], cmp.inputs[0])
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.inputs["B"].default_value = colour
            nt.links.new(cmp.outputs["Value"], mix.inputs["Factor"])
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


def build_rock(name, display, size, seed, tris, px, granite=False):
    def build():
        K.reset_scene()
        high = sculpt(size, seed, granite)
        stone_colours(high, seed, granite)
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
        # Whatever the margin left empty: the stone's mean colour, full light, a flat normal.
        empty = (nmap.sum(-1) < 0.05)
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
    "rock_granite": build_rock("rock_granite", "Granite Fieldstone", (1.5, 1.35, 1.35), 23, 1000, 512, granite=True),
}
for _name, _fn in ROCKS.items():
    if MI.source(KIT, _name):          # a Meshy model of it would replace the sculpt
        continue
    K.OVERRIDES[(KIT, _name)] = _fn
# New with the photos: the fieldstone (no scripted stand-in to replace, so it joins the kit).
if not any(md.name == "rock_granite" for md in K.REGISTRY.get(KIT, [])):
    K.REGISTRY.setdefault(KIT, []).append(K.ModelDef("rock_granite", KIT, ROCKS["rock_granite"], "Granite Fieldstone"))
