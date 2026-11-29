"""
The route66 kit's trees and shrubs, grown rather than modelled: a cottonwood, a dead tree and a sagebrush, after their
reference sheets (art/references/tree_cottonwood_views.png, tree_dead_views.png, bush_views.png). They were smooth balls
on a stick (owner, 29 Nov 2026: "Why do we have lollipop trees? I said everything should be realistic right?").

Each is made the way real-time trees are:
  - the wood grows by space colonisation (Runions, Lane and Prusinkiewicz 2007): buds grow toward points scattered
    through the crown's envelope until the crown is filled, so limbs fork and spread as a real tree's do; each limb's
    thickness follows the pipe model (a branch as thick as its twigs together), with the trunk flaring into its roots;
  - the foliage is clusters of leaves (or, on the dead tree, of bare twigs) painted on alpha-cut cards at the twig
    ends, their normals bent out from the crown's middle so the crown lights as one soft mass and the cards' flatness
    never shows;
  - one colour map per model (Resources/Models/route66/<name>_color.png): bark on its left half, the clusters on its
    right, painted here procedurally (no generation service).
The wood is the model's "Body" (ComicToon, textured faces); the clusters are its "Leaves" (ComicFoliage: alpha cut,
two-sided, light through the leaves). Faces carry UV2 = (0, 1): base part, textured.

A level holds thousands of them (Level 3 over 5,000 cottonwoods), so each comes in three levels of detail, which the
scenery picks by distance (SceneryView: nearer than 10 times the model's height the whole tree; to 35 times, ".LOD1";
beyond, ".LOD2"):
  - the whole tree ("Body", "Leaves"), its twigs left to the leaf cards;
  - its limbs only and a third of the clusters, each larger ("Body.LOD1", "Leaves.LOD1");
  - three crossed cards carrying a picture of the whole tree, rendered with Cycles ("Leaves.LOD2"), so a far crown
    has the near one's own outline and colour.
The colour map: bark on its left quarter, the far picture beside it, the two clusters on its right half.
"""

from __future__ import annotations

import math
import os

import bpy
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import kit_lib as K

KIT = "route66"
ATLAS = 1024


# ---------------------------------------------------------------------------------------------------------- painting

def _noise(rng, w, h, cell, wrap_x=True):
    """Smooth value noise, w x h, features about `cell` px, tiling across x."""
    gw, gh = max(2, int(round(w / cell))), max(2, int(math.ceil(h / cell)) + 1)
    g = rng.random((gh, gw + (1 if wrap_x else 0))).astype("f4")
    if wrap_x:
        g[:, -1] = g[:, 0]
    img = Image.fromarray((g * 255).astype("u1")).resize((w + (int(w / gw) if wrap_x else 0), h), Image.BICUBIC)
    a = np.asarray(img, "f4")[:, :w] / 255.0
    return a


def _fbm(rng, w, h, cell, octaves=4):
    a, amp, tot = np.zeros((h, w), "f4"), 1.0, 0.0
    for o in range(octaves):
        a += _noise(rng, w, h, max(2.0, cell / (2 ** o))) * amp
        tot += amp
        amp *= 0.5
    return a / tot


def _blur(a, r):
    img = Image.fromarray(np.clip(a * 255, 0, 255).astype("u1"))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(r)), "f4") / 255.0


def paint_bark(rng, w, h, light, dark, furrows=11, braid=1.0, crack=0.5, peel=0.0, lichen=0.12):
    """Bark from a height field, as bark maps are baked: ridges with flat tops running up the trunk, parted by deep
    furrows that wander and braid; the ridges cracked across; then the colour (grey on the ridges, dark in the
    furrows) shaded by the bark's own crevices. Tiles across (round the trunk).
    Two families of near-vertical furrows meander and braid; the bark stands up wherever it is clear of both, so the
    furrows run as one continuous dark network between long pale plates, as an old cottonwood's do. (Until 29 Nov
    2026 the ridge was the higher of the two waves, so only where both dipped went dark: isolated black diamonds on
    pale bark, like a snake's skin.)"""
    x = np.arange(w, dtype="f4")[None, :] / w

    def tall(cell, k):
        # Noise stretched k times up the trunk (made at h / k, scaled up): the furrows wander slowly as they climb.
        small = _fbm(rng, w, max(8, h // k), cell)
        return np.asarray(Image.fromarray(small.astype("f4"), mode="F").resize((w, h), Image.BICUBIC), "f4")

    warp1 = (tall(70, 4) - 0.5) * 1.8 * braid + (tall(22, 3) - 0.5) * 0.4 * braid
    warp2 = (tall(70, 4) - 0.5) * 1.8 * braid + (tall(22, 3) - 0.5) * 0.4 * braid
    p1 = x * furrows + warp1
    p2 = x * (furrows + 2) - warp2 + 0.37
    d1, d2 = np.abs(p1 - np.round(p1)), np.abs(p2 - np.round(p2))      # 0 in a furrow, 0.5 mid-plate

    def plate(dd):
        t = np.clip((dd - 0.018) / (0.11 - 0.018), 0, 1)
        return t * t * (3 - 2 * t)

    hgt = np.minimum(plate(d1), plate(d2))                                 # flat-topped plates, narrow deep furrows
    hgt *= 0.78 + 0.22 * _fbm(rng, w, h, 25)
    hgt *= 0.9 + 0.1 * tall(6, 6)                                          # the plates' own fibre, up the trunk
    # Cracks across the ridges: short dark breaks.
    cr = _fbm(rng, w, h, 6) * 0.6 + _fbm(rng, w, h, 14) * 0.4
    cracks = np.clip((np.abs(np.sin(np.arange(h, dtype="f4")[:, None] / h * 2 * math.pi * 22 + cr * 5)) - 0.965) * 25, 0, 1)
    cracks *= np.clip((_fbm(rng, w, h, 50) - 0.45) * 4, 0, 1)            # here and there, not in rows
    hgt = np.clip(hgt - cracks * crack * 0.6 * hgt, 0, 1)
    cavity = hgt - _blur(hgt, 6)
    ao = np.clip(0.7 + 1.2 * cavity + 0.3 * hgt, 0.6, 1.08)
    light, dark = np.array(light, "f4"), np.array(dark, "f4")
    col = dark + (light - dark) * hgt[..., None]
    col *= (0.88 + 0.24 * _fbm(rng, w, h, 160))[..., None]                 # broad colour wander
    col *= (0.92 + 0.16 * rng.random((h, w)).astype("f4"))[..., None]      # the grain
    if peel > 0:
        pm = np.clip((_fbm(rng, w, h, 70) - 0.55) * 4, 0, 1) * peel
        col = col * (1 - pm[..., None]) + np.array([196, 190, 178], "f4") * (0.8 + 0.2 * hgt[..., None]) * pm[..., None]
    if lichen > 0:
        lm = np.clip((_fbm(rng, w, h, 30) - 0.6) * 5, 0, 1) * (hgt > 0.6) * lichen * 4
        col = col * (1 - lm[..., None] * 0.5) + np.array([150, 158, 120], "f4") * lm[..., None] * 0.5
    col *= ao[..., None]
    return np.clip(col, 0, 255).astype("u1")


def _leaf_shape(kind, length):
    """A leaf's outline as points (x along the leaf from its stalk, y across), `length` px long."""
    pts = []
    n = 14
    for i in range(n + 1):
        t = i / n
        if kind == "cottonwood":
            # Deltoid: broad, flat-based, tapering to a long point.
            wdt = (math.sin(min(1.0, t * 1.6) * math.pi * 0.5) ** 0.7) * (1.0 - t) ** 0.85 * 0.62
        else:
            # Sage: narrow and blunt.
            wdt = math.sin(t * math.pi) ** 0.8 * 0.22
        pts.append((t * length, wdt * length))
    upper = pts
    lower = [(x, -y) for x, y in reversed(pts)]
    return upper + lower


def _leaf_mesh(kind, length, fold, curl):
    """A leaf as geometry: its outline (as _leaf_shape), folded along the midrib and curled along its length.
    Returns vertices (x along the leaf, y across, z up from the blade) and triangles, and each vertex's place
    (0 at the midrib, 1 at the edge)."""
    outline = _leaf_shape(kind, length)
    half = outline[:len(outline) // 2]
    verts, edge = [], []
    rows = []
    for (x, yw) in half:
        row = []
        for k in range(5):
            t = -1 + k * 0.5
            y = yw * t
            z = abs(y) * fold + (x / length) ** 2 * curl * length
            row.append(len(verts))
            verts.append((x, y, z))
            edge.append(abs(t))
        rows.append(row)
    tris = []
    for a, b in zip(rows[:-1], rows[1:]):
        for k in range(4):
            tris.append((a[k], a[k + 1], b[k + 1]))
            tris.append((a[k], b[k + 1], b[k]))
    return verts, tris, edge


def render_cluster(rng, kind, colours, size=512, n_leaves=140, leaf_len=0.075, spread=0.42, twig=(0.30, 0.24, 0.18), samples=24):
    """A spray of leaves (or, for "twigs", bare forking twigs) modelled in 3D and rendered from the front with Cycles
    under an even sky: RGBA, colour times the shade the leaves throw on each other. Card textures are made so, so the
    runtime light lands on leaves that already have depth."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    verts, faces, cols = [], [], []

    def add(vs, fs, cs):
        b = len(verts)
        verts.extend(vs)
        faces.extend(tuple(i + b for i in f) for f in fs)
        cols.extend(cs)

    def tube(p, q, r0, r1, col, sides=5):
        p, q = np.array(p), np.array(q)
        t = q - p
        t /= np.linalg.norm(t) + 1e-9
        a = np.cross(t, [0, 1.0, 0]) if abs(t[1]) < 0.9 else np.cross(t, [1.0, 0, 0])
        a /= np.linalg.norm(a)
        bb = np.cross(t, a)
        vs, fs = [], []
        for c, r in ((p, r0), (q, r1)):
            for k in range(sides):
                ang = k / sides * 2 * math.pi
                vs.append(tuple(c + (math.cos(ang) * a + math.sin(ang) * bb) * r))
        for k in range(sides):
            k2 = (k + 1) % sides
            fs.append((k, k2, sides + k2, sides + k))
        add(vs, fs, [col] * len(vs))

    # The twig: a main stem up the card, side shoots off it; points along them carry the leaves.
    spots = []

    def shoot(p, d, length, r, depth):
        steps = 6
        pts = [np.array(p, "f8")]
        dd = np.array(d, "f8")
        for i in range(steps):
            dd = dd + rng.normal(0, 0.18, 3) * np.array([1, 0.3, 1])
            dd /= np.linalg.norm(dd)
            pts.append(pts[-1] + dd * length / steps)
        for i in range(steps):
            rr0 = r * (1 - i / steps * 0.7)
            tube(pts[i], pts[i + 1], rr0, rr0 * 0.88, twig)
            spots.append((pts[i + 1], dd.copy()))
        if depth > 0:
            for i in range(1, steps, 2 if kind != "twigs" else 1):
                side = np.cross(dd, [0, 1.0, 0])
                side = side / (np.linalg.norm(side) + 1e-9) * (1 if (i // 2) % 2 else -1)
                nd = dd * 0.45 + side * 0.9 + rng.normal(0, 0.15, 3) * np.array([1, 0.3, 1])
                shoot(pts[i], nd / np.linalg.norm(nd), length * rng.uniform(0.38, 0.6), r * 0.6, depth - 1)

    shoot((0, 0, -spread * 1.0), (rng.uniform(-0.15, 0.15), 0, 1), spread * 1.9, 0.011 if kind != "sage" else 0.006,
          3 if kind == "twigs" else 2)
    if kind != "twigs":
        for i in range(n_leaves):
            p, d = spots[rng.integers(len(spots))]
            ln = leaf_len * rng.uniform(0.75, 1.2)
            lv, lt, le = _leaf_mesh("sage" if kind == "sage" else "cottonwood", ln, rng.uniform(0.08, 0.3), rng.uniform(-0.25, 0.15))
            # Turn it: its length out from the twig, its face mostly toward the camera (-y), with some tilt.
            out = np.cross(d, [0, 1.0, 0])
            out = out / (np.linalg.norm(out) + 1e-9) * rng.choice([-1, 1]) + d * rng.uniform(-0.2, 0.9)
            out = out / np.linalg.norm(out)
            face = np.array([0, -1.0, 0]) + rng.normal(0, 0.55, 3)
            face -= out * np.dot(face, out)
            face /= np.linalg.norm(face) + 1e-9
            across = np.cross(face, out)
            stalk = p + out * ln * 0.25
            tube(p, stalk, 0.0025, 0.0018, twig, 3)
            base = np.array(colours[rng.integers(len(colours))], "f4") / 255 * rng.uniform(0.85, 1.12)
            vs = [tuple(stalk + out * x + across * y + face * z) for x, y, z in lv]
            cs = [tuple(np.clip(base * (1.08 - 0.22 * e) * (0.9 + 0.1 * rng.random()), 0, 1)) for e in le]
            add(vs, lt, cs)
    me = bpy.data.meshes.new("cluster")
    me.from_pydata(verts, [], faces)
    me.update()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    lin = np.power(np.clip(np.array(cols, "f4"), 0, 1), 2.2)            # the colours are sRGB; the attribute is linear
    ca.data.foreach_set("color", np.concatenate([lin, np.ones((len(cols), 1), "f4")], 1).ravel())
    ob = bpy.data.objects.new("cluster", me)
    sc.collection.objects.link(ob)
    mat = bpy.data.materials.new("leaf")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 180.0
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 0.18
    nt.links.new(attr.outputs["Color"], mix.inputs["A"])
    nt.links.new(noise.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.6
    ob.data.materials.append(mat)
    # An even, white sky: what's rendered is the colour times how much sky each point sees.
    w = bpy.data.worlds.new("sky")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = spread * 2.0
    cam.location = (0, -3.0, 0)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    path = os.path.join(bpy.app.tempdir or "/tmp", "old_cluster_%d.png" % rng.integers(1 << 30))
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = np.asarray(Image.open(path).convert("RGBA")).copy()
    os.remove(path)
    # (Blender writes the PNG's colour unpremultiplied: leaf edges carry their own colour, no halo. Dividing by alpha
    # again, as this did until 29 Nov 2026, whitened every part-clear edge.)
    return img


def paint_atlas(rng, bark, clusters):
    """The model's colour map: bark on the left quarter (256 x 1024), the far picture's place beside it (filled by
    render_impostor), two clusters on the right half (512 x 512 each)."""
    a = np.zeros((ATLAS, ATLAS, 4), "u1")
    a[:, :ATLAS // 4, :3] = bark
    a[:, :ATLAS // 4, 3] = 255
    a[:ATLAS // 2, ATLAS // 2:] = clusters[0]
    a[ATLAS // 2:, ATLAS // 2:] = clusters[1]
    return a


# ------------------------------------------------------------------------------------------------------------ growing

def colonise(rng, start, envelope, n_points, influence, kill, step, up=0.0, gravity=0.0, iters=400):
    """Grows a branching skeleton from the chain `start` (points, each the parent of the next) toward points scattered
    in `envelope(rng, n)`. Returns node positions (N x 3) and each node's parent (-1 for the root)."""
    pts = envelope(rng, n_points)
    nodes = [np.array(p, "f8") for p in start]
    parent = [-1] + list(range(len(start) - 1))
    for _ in range(iters):
        if len(pts) == 0:
            break
        N = np.array(nodes)
        d = np.linalg.norm(pts[:, None, :] - N[None, :, :], axis=2)
        near = d.argmin(1)
        dmin = d[np.arange(len(pts)), near]
        m = dmin < influence
        if not m.any():
            break
        dirs = np.zeros_like(N)
        v = pts[m] - N[near[m]]
        v /= np.linalg.norm(v, axis=1, keepdims=True) + 1e-9
        np.add.at(dirs, near[m], v)
        grow = np.unique(near[m])
        added = []
        for i in grow:
            g = dirs[i] / (np.linalg.norm(dirs[i]) + 1e-9)
            g = g + np.array([0, 0, up - gravity]) + rng.normal(0, 0.12, 3)
            g /= np.linalg.norm(g) + 1e-9
            q = N[i] + g * step
            nodes.append(q)
            parent.append(int(i))
            added.append(q)
        A = np.array(added)
        dk = np.linalg.norm(pts[:, None, :] - A[None, :, :], axis=2).min(1)
        pts = pts[dk > kill]
    return np.array(nodes), np.array(parent)


def radii(parent, tip, root):
    """Each branch as thick as the twigs it carries (the pipe model), r = tip * twigs^g, with g chosen so the trunk comes
    out `root` thick: a grown skeleton has far fewer twigs than a real tree, so the plain model would make it spindly."""
    n = len(parent)
    tips = np.zeros(n)
    kids = np.zeros(n, int)
    for i in range(n - 1, 0, -1):
        if kids[i] == 0:
            tips[i] = 1
        tips[parent[i]] += tips[i]
        kids[parent[i]] += 1
    tips = np.maximum(tips, 1)
    g = math.log(root / tip) / math.log(max(tips[0], 2))
    return tip * tips ** g, kids


def chains(parent, radius):
    """Splits the tree into chains: each node's thickest child carries its chain on; the others start new ones (each
    chain begins at the node it leaves from)."""
    n = len(parent)
    children = [[] for _ in range(n)]
    for i in range(1, n):
        children[parent[i]].append(i)
    out, stack = [], [[0]]
    while stack:
        ch = stack.pop()
        while True:
            kids = sorted(children[ch[-1]], key=lambda c: -radius[c])
            if not kids:
                break
            for k in kids[1:]:
                stack.append([ch[-1], k])
            ch.append(kids[0])
        out.append(ch)
    return out


# ---------------------------------------------------------------------------------------------------------- meshing

class Mesh:
    def __init__(self):
        self.v, self.n, self.uv, self.col, self.f = [], [], [], [], []

    def add(self, p, n, uv, col):
        self.v.append(tuple(p))
        self.n.append(tuple(n))
        self.uv.append(tuple(uv))
        self.col.append(tuple(col))
        return len(self.v) - 1


def tubes(mesh, nodes, radius, parent, min_r, flare=0.0, flare_h=0.8, knots=0.08, rng=None, u_half=(0.004, 0.246),
          max_sides=10, thin_step=2):
    """The wood: a tube along each chain, rings at its nodes (every `thin_step`th on the thinner limbs), bark mapped
    round it (u) and up it (v, mirrored so the map never needs to repeat)."""
    for ch in chains(parent, radius):
        if radius[ch[min(1, len(ch) - 1)]] < min_r or len(ch) < 2:
            continue
        if radius[ch[0]] < 0.12 and thin_step > 1 and len(ch) > 2:
            ch = ch[::thin_step] if (len(ch) - 1) % thin_step == 0 else ch[::thin_step] + [ch[-1]]
        pts = nodes[ch]
        rs = radius[ch].copy()
        if flare > 0:
            z = pts[:, 2]
            rs *= 1.0 + flare * np.clip(1.0 - z / flare_h, 0, 1) ** 2
        r0 = rs.max()
        sides = min(max_sides, 10 if r0 > 0.2 else (7 if r0 > 0.08 else (5 if r0 > 0.035 else 4)))
        # frames by parallel transport
        t = np.gradient(pts, axis=0)
        t /= np.linalg.norm(t, axis=1, keepdims=True) + 1e-9
        ref = np.array([1.0, 0, 0]) if abs(t[0][0]) < 0.9 else np.array([0, 1.0, 0])
        nrm = np.cross(t[0], ref)
        nrm /= np.linalg.norm(nrm)
        rings, vacc = [], 0.0
        for i, (p, r) in enumerate(zip(pts, rs)):
            if i > 0:
                nrm = nrm - t[i] * np.dot(nrm, t[i])
                nrm /= np.linalg.norm(nrm) + 1e-9
                vacc += np.linalg.norm(pts[i] - pts[i - 1]) / (4 * math.pi * max(r, 0.01))
            bnm = np.cross(t[i], nrm)
            vv = 1.0 - abs(1.0 - (vacc % 2.0))
            ring = []
            for k in range(sides + 1):
                a = k / sides * 2 * math.pi
                d = math.cos(a) * nrm + math.sin(a) * bnm
                rr = r
                if rng is not None and r > 0.12:
                    rr *= 1.0 + knots * math.sin(a * 5 + i * 0.7) * (1.0 if p[2] < flare_h else 0.4)
                u = u_half[0] + (u_half[1] - u_half[0]) * (k / sides)
                ring.append(mesh.add(p + d * rr, d, (u, vv), (1.0, 1.0, 1.0)))
            rings.append(ring)
        for a, b in zip(rings[:-1], rings[1:]):
            for k in range(sides):
                mesh.f.append((a[k], a[k + 1], b[k + 1], b[k]))


def cards(mesh, rng, spots, centre, crown, size, uv_cells, ao=0.45, tint=0.1, face_out=0.6, lift=0.0):
    """Cluster cards: one at each spot, turned mostly outward, normals bent out from the crown's middle."""
    for p in spots:
        out = p - centre
        out /= np.linalg.norm(out) + 1e-9
        nrm = out * face_out + rng.normal(0, 1, 3) * 0.8
        nrm /= np.linalg.norm(nrm) + 1e-9
        upv = np.array([0, 0, 1.0]) - nrm * nrm[2]
        if np.linalg.norm(upv) < 0.1:
            upv = np.array([1.0, 0, 0])
        upv /= np.linalg.norm(upv)
        a = rng.uniform(-0.8, 0.8)
        rt = np.cross(upv, nrm)
        upv, rt = upv * math.cos(a) + rt * math.sin(a), rt * math.cos(a) - upv * math.sin(a)
        s = size * rng.uniform(0.75, 1.25)
        c = p + out * s * 0.15 + upv * (s * lift)
        depth = np.clip(np.linalg.norm((p - centre) / crown), 0, 1)
        shade = ao + (1 - ao) * depth
        tv = rng.uniform(1 - tint, 1 + tint)
        col = (shade * tv, shade * (1 + (tv - 1) * 0.6), shade)
        u0, v0, u1, v1 = uv_cells[rng.integers(len(uv_cells))]
        if rng.random() < 0.5:
            u0, u1 = u1, u0
        corners = [(-1, -1, u0, v0), (1, -1, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)]
        idx = []
        for cx, cy, u, v in corners:
            q = c + rt * cx * s * 0.5 + upv * cy * s * 0.5
            bent = (q - centre) / (np.linalg.norm(q - centre) + 1e-9) * 0.75 + nrm * 0.25
            bent /= np.linalg.norm(bent) + 1e-9
            idx.append(mesh.add(q, bent, (u, v), col))
        mesh.f.append(tuple(idx))


def to_object(mesh, name):
    if not mesh.f:
        return None
    me = bpy.data.meshes.new(name)
    # Nothing below the ground (a root ring tilted with its trunk, a low leaf card): the kit's models stand on it.
    me.from_pydata([(x, y, max(z, 0.0)) for x, y, z in mesh.v], [], mesh.f)
    me.update()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    uv0 = me.uv_layers.new(name="UVMap")
    uv1 = me.uv_layers.new(name="UVPart")
    col = me.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
    li = np.zeros(len(me.loops), int)
    me.loops.foreach_get("vertex_index", li)
    uv = np.array(mesh.uv, "f4")[li]
    uv0.data.foreach_set("uv", uv.ravel())
    part = np.tile(np.array([0.0, 1.0], "f4"), (len(li), 1))         # base part, textured: reads the model's own map
    uv1.data.foreach_set("uv", part.ravel())
    c = np.concatenate([np.array(mesh.col, "f4")[li], np.ones((len(li), 1), "f4")], 1)
    col.data.foreach_set("color_srgb", np.clip(c, 0, 1).ravel())
    me.color_attributes.active_color = col
    me.color_attributes.render_color_index = 0
    uv0.active = True
    uv0.active_render = True
    me.normals_split_custom_set([tuple(mesh.n[i]) for i in li])
    me.validate(clean_customdata=False)
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def impostor(mesh, centre, width, height, uv):
    """The far tree: three crossed upright cards through its middle, each showing the picture of the whole tree."""
    u0, v0, u1, v1 = uv
    for k in range(3):
        a = k * math.pi / 3
        d = np.array([math.cos(a), math.sin(a), 0.0])
        idx = []
        for cx, cz, u, v in ((-1, 0, u0, v0), (1, 0, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)):
            q = np.array([0.0, 0.0, 0.0]) + d * cx * width * 0.5 + np.array([0, 0, cz * height])
            bent = q - np.array(centre)
            bent /= np.linalg.norm(bent) + 1e-9
            idx.append(mesh.add(q, bent, (u, v), (1.0, 1.0, 1.0)))
        mesh.f.append(tuple(idx))


def render_impostor(atlas, objects, width, height, size=256, at=(ATLAS // 4, 0)):
    """Renders the built tree from the front (Cycles, orthographic) into the far picture's place in `atlas`, and returns
    the place's UVs. Flat colour, unshaded (each card's map times its vertex colour, as the game reads them): the
    game lights the far cards itself, so a picture with its own shade in it would be shaded twice and go dark."""
    sc = bpy.context.scene
    tmp = os.path.join(bpy.app.tempdir or "/tmp", "old_tree_atlas.png")
    Image.fromarray(atlas, "RGBA").save(tmp)
    img = bpy.data.images.load(tmp)
    mat = bpy.data.materials.new("tree")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    nt.nodes.remove(bsdf)
    out = nt.nodes["Material Output"]
    emit = nt.nodes.new("ShaderNodeEmission")
    clear = nt.nodes.new("ShaderNodeBsdfTransparent")
    cut = nt.nodes.new("ShaderNodeMixShader")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    vc = nt.nodes.new("ShaderNodeVertexColor")
    vc.layer_name = "Col"
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs["Factor"].default_value = 1.0
    nt.links.new(tex.outputs["Color"], mul.inputs["A"])
    nt.links.new(vc.outputs["Color"], mul.inputs["B"])
    nt.links.new(mul.outputs["Result"], emit.inputs["Color"])
    nt.links.new(tex.outputs["Alpha"], cut.inputs["Fac"])
    nt.links.new(clear.outputs["BSDF"], cut.inputs[1])
    nt.links.new(emit.outputs["Emission"], cut.inputs[2])
    nt.links.new(cut.outputs["Shader"], out.inputs["Surface"])
    for o in objects:
        o.data.materials.clear()
        o.data.materials.append(mat)
    w = bpy.data.worlds.new("sky")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    cam = bpy.data.objects.new("ImpostorCam", bpy.data.cameras.new("ImpostorCam"))
    sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    side = max(width, height)
    cam.data.ortho_scale = side
    cam.location = (0, -60.0, side * 0.5)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x = sc.render.resolution_y = size * 2
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    out = os.path.join(bpy.app.tempdir or "/tmp", "old_tree_impostor.png")
    sc.render.filepath = out
    bpy.ops.render.render(write_still=True)
    # Blender writes the PNG's colour unpremultiplied and PIL keeps it so through the resize: dividing by alpha
    # again (as this did until 29 Nov 2026) blew every part-clear pixel toward white, and a far run of thin grass,
    # nearly all part-clear, stood along the verges as a white band.
    pic = Image.open(out).convert("RGBA").resize((size, size), Image.LANCZOS)
    arr = np.asarray(pic).copy()
    x0, y0 = at
    atlas[y0:y0 + size, x0:x0 + size] = arr
    bpy.data.objects.remove(cam)
    for path in (tmp, out):
        os.remove(path)
    # The square the picture covers: side x side metres, centred over the trunk, from the ground up.
    return (x0 / ATLAS + 0.002, 1.0 - (y0 + size) / ATLAS + 0.002, (x0 + size) / ATLAS - 0.002, 1.0 - y0 / ATLAS - 0.002), side


def lod_set(rng, nodes, radius, parent, kids, spots, crown_c, crown_r, card, wood_kw, card_kw, atlas, height):
    """Builds the three levels of detail and renders the far picture into `atlas`."""
    near_wood, near_leaves = Mesh(), Mesh()
    tubes(near_wood, nodes, radius, parent, rng=rng, **wood_kw)
    cards(near_leaves, rng, spots, np.array(crown_c), np.array(crown_r), card, [RIGHT_TOP, RIGHT_BOTTOM], **card_kw)
    mid_wood, mid_leaves = Mesh(), Mesh()
    kw = dict(wood_kw)
    kw.update(min_r=max(kw.get("min_r", 0.03) * 2.5, float(radius[0]) * 0.25), max_sides=6, thin_step=3)
    tubes(mid_wood, nodes, radius, parent, rng=rng, **kw)
    cards(mid_leaves, rng, spots[::3], np.array(crown_c), np.array(crown_r), card * 1.7, [RIGHT_TOP, RIGHT_BOTTOM], **card_kw)
    body = to_object(near_wood, "Body")
    leaves = to_object(near_leaves, "Leaves")
    uv, side = render_impostor(atlas, [o for o in (body, leaves) if o is not None], 2 * max(crown_r[0], crown_r[1]) + 1.0, height)
    far = Mesh()
    impostor(far, crown_c, side, side, uv)
    to_object(mid_wood, "Body.LOD1")
    to_object(mid_leaves, "Leaves.LOD1")
    to_object(far, "Leaves.LOD2")


def bleed(atlas):
    """Fills the colour of the map's clear pixels from the leaves round them (alpha untouched). Left black, the clear
    pixels darken every leaf's edge as the map is filtered and shrunk for distance (its mipmaps), and a far crown or
    field goes dark; filled, the leaves keep their own colour to the last mip."""
    rgb = atlas[..., :3].astype("f4")
    a = atlas[..., 3:4].astype("f4") / 255.0
    def blur(x, r):
        # 8 bits a channel is enough for a fill (PIL blurs bytes, not floats).
        chans = [np.asarray(Image.fromarray(np.clip(x[..., c], 0, 255).astype("u1")).filter(ImageFilter.GaussianBlur(r)), "f4")
                 for c in range(x.shape[2])]
        return np.stack(chans, -1)
    fill = None
    for r in (48, 16, 6, 2):
        num, den = blur(rgb * a, r), blur(a * 255.0, r) / 255.0
        est = num / np.maximum(den, 1e-4)
        ok = den > 0.02
        fill = est if fill is None else np.where(ok, est, fill)
    clear = a[..., 0] < 0.5
    out = atlas.copy()
    out[..., :3][clear] = np.clip(fill[clear], 0, 255).astype("u1")
    return out


def save_atlas(name, atlas):
    out = os.path.join(K.MODELS_DIR, KIT, name + "_color.png")
    Image.fromarray(bleed(atlas), "RGBA").save(out, optimize=True)
    return out


RIGHT_TOP = (0.504, 0.504, 0.996, 0.996)
RIGHT_BOTTOM = (0.504, 0.004, 0.996, 0.496)


# ------------------------------------------------------------------------------------------------------------- models

def _ellipsoid(centre, radii, zmin, hollow=0.0):
    def sample(rng, n):
        out = []
        while len(out) < n:
            p = rng.uniform(-1, 1, 3)
            r = np.linalg.norm(p)
            if r > 1 or r < hollow:
                continue
            q = np.array(centre) + p * np.array(radii)
            if q[2] >= zmin:
                out.append(q)
        return np.array(out)
    return sample


def _trunk(height, lean, steps):
    return [(lean[0] * (i / steps) ** 1.5 * height, lean[1] * (i / steps) ** 1.5 * height, i / steps * height) for i in range(steps + 1)]


def build_cottonwood():
    """A plains cottonwood, about 13 m: a short thick bole parting into a few great limbs, a broad, broken crown."""
    global COTTONWOOD_ATLAS
    rng = np.random.default_rng(66)
    # Late-summer cottonwood leaves: glossy mid greens, a few yellowing (L1's tree lines).
    greens = [(100, 138, 52), (116, 152, 56), (86, 120, 44), (134, 160, 62), (104, 130, 48), (150, 160, 66), (168, 164, 72)]
    COTTONWOOD_ATLAS = paint_atlas(rng, paint_bark(rng, 256, 1024, (150, 141, 126), (92, 82, 70), furrows=7),
                                   [render_cluster(rng, "cottonwood", greens, n_leaves=280, leaf_len=0.085) for _ in range(2)])
    K.reset_scene()
    crown_c, crown_r = (0.0, 0.0, 8.2), (6.0, 5.6, 4.6)
    nodes, parent = colonise(rng, _trunk(3.0, (0.05, 0.02), 8), _ellipsoid(crown_c, crown_r, 3.6, hollow=0.25),
                             n_points=1500, influence=3.0, kill=0.7, step=0.36, up=0.15)
    radius, kids = radii(parent, 0.018, 0.48)
    spots = [nodes[i] for i in range(len(nodes)) if radius[i] < 0.06 and nodes[i][2] > 3.8 and (kids[i] == 0 or rng.random() < 0.45)]
    lod_set(rng, nodes, radius, parent, kids, spots, crown_c, crown_r, 1.9, dict(min_r=0.045, flare=0.9, flare_h=0.9),
            dict(ao=0.62), COTTONWOOD_ATLAS, float(nodes[:, 2].max()) + 1.2)
    save_atlas("tree_cottonwood", COTTONWOOD_ATLAS)
    return K.export_model("tree_cottonwood", KIT, display_name="Cottonwood", footprint=(1.0, 1.0), smooth=True,
                          extra={"category": "vegetation", "solid": True, "texture": "tree_cottonwood_color", "method": "grown"})


def build_dead_tree():
    """A dead tree, about 8 m: a twisted, bleached trunk forking into crooked limbs and a crown of bare twigs."""
    global DEAD_ATLAS
    rng = np.random.default_rng(13)
    DEAD_ATLAS = paint_atlas(rng, paint_bark(rng, 256, 1024, (190, 182, 168), (88, 80, 72), furrows=7, braid=1.6, crack=0.8,
                                             peel=0.5, lichen=0.05),
                             [render_cluster(rng, "twigs", [], twig=(0.46, 0.42, 0.37)) for _ in range(2)])
    K.reset_scene()
    crown_c, crown_r = (0.3, 0.0, 5.6), (3.4, 3.0, 2.8)
    trunk = [(0.35 * math.sin(i * 0.5) * (i / 7), 0.25 * math.cos(i * 0.6) * (i / 7), i * 0.42) for i in range(8)]
    nodes, parent = colonise(rng, trunk, _ellipsoid(crown_c, crown_r, 3.2, hollow=0.15),
                             n_points=700, influence=2.4, kill=0.55, step=0.32, up=0.05)
    radius, kids = radii(parent, 0.016, 0.34)
    spots = [nodes[i] for i in range(len(nodes)) if radius[i] < 0.05 and nodes[i][2] > 3.0 and (kids[i] == 0 or rng.random() < 0.3)]
    lod_set(rng, nodes, radius, parent, kids, spots, crown_c, crown_r, 1.5, dict(min_r=0.03, flare=1.0, flare_h=0.8, knots=0.16),
            dict(ao=0.8, tint=0.05, face_out=0.3, lift=0.25), DEAD_ATLAS, float(nodes[:, 2].max()) + 0.8)
    save_atlas("tree_dead", DEAD_ATLAS)
    return K.export_model("tree_dead", KIT, display_name="Dead Tree", footprint=(0.6, 0.6), smooth=True,
                          extra={"category": "vegetation", "solid": True, "texture": "tree_dead_color", "method": "grown"})


def build_sagebrush():
    """A sagebrush, about 1.2 m high and 1.8 m across: woody stems fanning from the ground, dense olive foliage."""
    global SAGE_ATLAS
    rng = np.random.default_rng(7)
    sage = [(128, 138, 86), (142, 150, 96), (112, 124, 76), (156, 160, 106), (120, 134, 82)]
    SAGE_ATLAS = paint_atlas(rng, paint_bark(rng, 256, 1024, (124, 106, 88), (56, 46, 38), furrows=18, lichen=0.0),
                             [render_cluster(rng, "sage", sage, n_leaves=220, leaf_len=0.045, spread=0.3, twig=(0.36, 0.3, 0.24))
                              for _ in range(2)])
    K.reset_scene()
    crown_c, crown_r = (0.0, 0.0, 0.75), (0.95, 0.9, 0.55)
    start = [(0.0, 0.0, 0.0), (0.0, 0.0, 0.12)]
    nodes, parent = colonise(rng, start, _ellipsoid(crown_c, crown_r, 0.15),
                             n_points=320, influence=0.7, kill=0.15, step=0.1, up=0.2)
    radius, kids = radii(parent, 0.005, 0.05)
    spots = [nodes[i] for i in range(len(nodes)) if nodes[i][2] > 0.25 and (kids[i] == 0 or rng.random() < 0.5)]
    lod_set(rng, nodes, radius, parent, kids, spots, crown_c, crown_r, 0.5, dict(min_r=0.012), dict(ao=0.66), SAGE_ATLAS,
            float(nodes[:, 2].max()) + 0.3)
    save_atlas("bush", SAGE_ATLAS)
    return K.export_model("bush", KIT, display_name="Sagebrush", footprint=(1.6, 1.6), smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": "bush_color", "method": "grown"})


CORN_W, CORN_H = 1.06, 2.83      # the corn card's picture: a run of a row, metres across and up (384 x 1024 px)


def render_corn(rng, size=(384, 1024), samples=24):
    """A run of a late-summer corn row, modelled in 3D and rendered from the side (Cycles, the even white sky): four
    or five plants 2.4 to 2.8 m tall, about 20 cm apart, as a field is sown (one plant a card, as until 29 Nov 2026,
    left a field see-through: L1's corn is a wall of leaves). Each a jointed stalk, broad blades arching out and down
    from it (the lowest yellowed and browning), an ear or two in its husk with its silk, and a golden tassel. RGBA,
    CORN_W across by CORN_H up, the row's foot along the bottom."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts, faces, cols = [], [], []

    def add(vs, fs, cs):
        b = len(verts)
        verts.extend(vs)
        faces.extend(tuple(i + b for i in f) for f in fs)
        cols.extend(cs)

    def tube(p, q, r0, r1, col, sides=6):
        p, q = np.array(p, "f8"), np.array(q, "f8")
        t = q - p
        t /= np.linalg.norm(t) + 1e-9
        a = np.cross(t, [0, 1.0, 0]) if abs(t[1]) < 0.9 else np.cross(t, [1.0, 0, 0])
        a /= np.linalg.norm(a)
        bb = np.cross(t, a)
        vs, fs = [], []
        for c, r in ((p, r0), (q, r1)):
            for k in range(sides):
                ang = k / sides * 2 * math.pi
                vs.append(tuple(c + (math.cos(ang) * a + math.sin(ang) * bb) * r))
        for k in range(sides):
            k2 = (k + 1) % sides
            fs.append((k, k2, sides + k2, sides + k))
        add(vs, fs, [col] * len(vs))

    # Late-summer corn as L1 and L10 light it: olive-green blades going gold, the lowest yellowed and browning.
    green = np.array([0.46, 0.52, 0.18])
    yellow, brown = np.array([0.74, 0.64, 0.30]), np.array([0.56, 0.42, 0.24])

    def plant(base, height):
        joints = np.linspace(0, height - 0.32, 13)
        lean = rng.normal(0, 0.035, 2)
        def at(z):
            return base + np.array([lean[0] * z, lean[1] * z * 0.3, z])
        for z0, z1 in zip(joints[:-1], joints[1:]):
            tube(at(z0), at(z1), 0.017 - z0 * 0.004, 0.016 - z1 * 0.004, tuple(green * 0.92), 6)
        side = rng.choice([-1, 1])
        for i, z in enumerate(joints[1:-1]):
            side = -side
            yaw = side * math.pi / 2 + rng.normal(0, 0.55)
            hz = z / height
            length = (0.8 + 0.4 * math.sin(min(1.0, hz * 1.5) * math.pi)) * rng.uniform(0.85, 1.12)
            width = 0.095 * rng.uniform(0.85, 1.15)
            rise = rng.uniform(0.5, 1.0)
            droop = rng.uniform(1.0, 1.7)
            if hz < 0.22 and rng.random() < 0.8:
                col = brown if rng.random() < 0.4 else yellow
            elif hz < 0.4 and rng.random() < 0.3:
                col = yellow * rng.uniform(0.9, 1.05)
            else:
                col = green * rng.uniform(0.85, 1.12) * (1 + 0.18 * hz) + np.array([0.06, 0.04, 0.0]) * hz
            n = 14
            rows = []
            for k in range(n + 1):
                t = k / n
                out = t * length
                up = rise * out - droop * out * out
                ang = yaw + 0.3 * t * side
                c = at(z) + np.array([math.cos(ang) * out, math.sin(ang) * out * 0.4, up])
                dirn = np.array([-math.sin(ang), math.cos(ang) * 0.4, 0.3 * math.sin(t * 3)])
                dirn /= np.linalg.norm(dirn)
                w = width * (1 - t) ** 0.6 * (0.6 + 0.4 * min(1.0, t * 5))
                wav = 0.007 * math.sin(t * 38 + i)
                rows.append([tuple(c - dirn * w * 0.5), tuple(c + np.array([0, 0, 0.005 + wav])), tuple(c + dirn * w * 0.5)])
            vs, fs, cs = [], [], []
            for k, r in enumerate(rows):
                for j, q in enumerate(r):
                    vs.append(q)
                    cs.append(tuple(np.clip(col * (1.12 if j == 1 else 0.94) * (1.05 - 0.12 * k / n), 0, 1)))
            for k in range(n):
                for j in range(2):
                    a0, a1 = k * 3 + j, (k + 1) * 3 + j
                    fs.append((a0, a0 + 1, a1 + 1, a1))
            add(vs, fs, cs)
        # The ear (sometimes two), in its husk, with its silk going brown.
        for e in range(1 if rng.random() < 0.7 else 2):
            ez = height * rng.uniform(0.4, 0.5) - e * 0.25
            sgn = 1 if rng.random() < 0.5 else -1
            ed = np.array([0.07 * sgn, rng.uniform(-0.04, 0.04), 0.2])
            e0 = at(ez)
            tube(e0, e0 + ed, 0.034, 0.022, (0.54, 0.56, 0.26), 7)
            tube(e0 + ed, e0 + ed * 1.28, 0.012, 0.002, (0.52, 0.34, 0.2), 4)
        # The tassel: a spike and its drooping golden branches.
        top = at(height - 0.32)
        gold = np.array([0.80, 0.68, 0.38])
        tube(top, top + np.array([0, 0, 0.34]), 0.006, 0.003, tuple(gold * 0.9), 4)
        for k in range(11):
            a = k / 11 * 2 * math.pi + rng.normal(0, 0.25)
            p0 = top + np.array([0, 0, 0.08 + k * 0.018])
            reach = rng.uniform(0.12, 0.2)
            tube(p0, p0 + np.array([math.cos(a) * reach, math.sin(a) * reach * 0.4, 0.05 - rng.uniform(0, 0.14)]), 0.0035, 0.0015,
                 tuple(np.clip(gold * rng.uniform(0.9, 1.08), 0, 1)), 3)

    count = int(rng.integers(4, 6))
    xs = np.linspace(-CORN_W * 0.38, CORN_W * 0.38, count) + rng.uniform(-0.05, 0.05, count)
    for x in xs:
        plant(np.array([x, rng.uniform(-0.07, 0.07), 0.0]), rng.uniform(2.4, 2.8))
    return render_vcol(verts, faces, cols, CORN_H, CORN_H / 2, size, samples)


def render_vcol(verts, faces, cols, ortho, cam_z, size, samples=24, roughness=0.55):
    """Renders a mesh coloured by its vertex colours (sRGB) from the front, orthographic, `ortho` metres high, the
    camera at height `cam_z`, under an even white sky (Cycles): RGBA, un-premultiplied so its edges carry no halo."""
    sc = bpy.context.scene
    me = bpy.data.meshes.new("plant")
    me.from_pydata(verts, [], faces)
    me.update()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    lin = np.power(np.clip(np.array(cols, "f4"), 0, 1), 2.2)
    ca.data.foreach_set("color", np.concatenate([lin, np.ones((len(cols), 1), "f4")], 1).ravel())
    ob = bpy.data.objects.new("plant", me)
    sc.collection.objects.link(ob)
    mat = bpy.data.materials.new("plant")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    vc = nt.nodes.new("ShaderNodeVertexColor")
    vc.layer_name = "Col"
    nt.links.new(vc.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = roughness
    ob.data.materials.append(mat)
    w = bpy.data.worlds.new("sky")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = ortho
    cam.location = (0, -5.0, cam_z)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    path = os.path.join(bpy.app.tempdir or "/tmp", "old_plant_%d.png" % np.random.randint(1 << 30))
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = np.asarray(Image.open(path).convert("RGBA")).copy()
    os.remove(path)
    return img          # (unpremultiplied as Blender writes it: no second division by alpha, see render_cluster)


def build_corn_patch():
    """A patch of standing corn, 6 m square, as a field is sown: eight rows 0.76 m apart, each of six runs of a row
    (two crossed cards each, carrying a rendered run of four or five plants; two runs to choose from, either way
    round), shaded darker toward the ground where the leaves close over. Its middle version is one card a run; its far
    version three crossed cards with a picture of the whole patch."""
    rng = np.random.default_rng(9)
    # The colour map: two runs of a row (384 x 1024 each) side by side, the patch's far picture to their right.
    atlas = np.zeros((ATLAS, ATLAS, 4), "u1")
    atlas[0:1024, 0:384] = render_corn(rng)
    atlas[0:1024, 384:768] = render_corn(rng)
    K.reset_scene()
    cells = [(0.002, 0.002, 0.373, 0.998), (0.377, 0.002, 0.748, 0.998)]
    near, mid = Mesh(), Mesh()
    centre = np.array([0.0, 0.0, 1.3])
    for i in range(8):
        y = -2.66 + i * 0.76 + rng.uniform(-0.05, 0.05)
        for j in range(6):
            x = -2.65 + j * CORN_W + rng.uniform(-0.12, 0.12)
            s = rng.uniform(0.94, 1.06)
            for mesh, crosses in ((near, 2), (mid, 1)):
                yaw = rng.normal(0, 0.12) + (0.0 if (mesh is near or (i + j) % 2 == 0) else math.pi / 2)
                for c in range(crosses):
                    u0, v0, u1, v1 = cells[rng.integers(2)]
                    if rng.random() < 0.5:
                        u0, u1 = u1, u0
                    a = yaw + c * (math.pi / 2 + rng.normal(0, 0.2))
                    d = np.array([math.cos(a), math.sin(a), 0.0])
                    # Mostly up, as a canopy faces, each card leaning its own way a little: patches lie side by side in
                    # a field, and normals bent out from each patch's middle lit neighbours oppositely at their seam.
                    lean = rng.normal(0.0, 0.35, 2)
                    bent = np.array([lean[0], lean[1], 1.0])
                    bent /= np.linalg.norm(bent)
                    idx = []
                    for cx, cz, u, v in ((-1, 0, u0, v0), (1, 0, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)):
                        q = np.array([x, y, 0.0]) + d * cx * CORN_W * 0.5 * s + np.array([0, 0, cz * CORN_H * s])
                        shade = 0.6 + 0.4 * cz ** 0.7
                        idx.append(mesh.add(q, bent, (u, v), (shade, shade, shade)))
                    mesh.f.append(tuple(idx))
    leaves = to_object(near, "Leaves")
    uv, side = render_impostor(atlas, [leaves], 6.4, 2.9, size=256, at=(768, 0))
    far = Mesh()
    impostor(far, centre, side, side, uv)
    to_object(mid, "Leaves.LOD1")
    to_object(far, "Leaves.LOD2")
    save_atlas("corn_patch", atlas)
    return K.export_model("corn_patch", KIT, display_name="Corn Patch", footprint=(6.0, 6.0), smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": "corn_patch_color", "method": "grown"})


def render_grass(rng, flowers, size=(512, 512), samples=24, short=False):
    """A clump of the dry, overgrown grass along the verges in L1 and L10, modelled in 3D and rendered from the side:
    blades arching out from the root, green at the base and straw at the tips, many of them dried through; seed
    stalks standing above them with foxtail spikes and drooping brome heads; with `flowers`, a few Queen Anne's lace
    umbels. RGBA, 1.2 m square, the clump's root at the bottom middle. ``short``: the low, dense grass that covers
    the verge between the tall clumps (grass_tuft): more, shorter blades, greener, a few short seed stalks, in a
    0.6 m square."""
    span = 0.5 if short else 1.0
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts, faces, cols = [], [], []

    def ribbon(points, widths, colours, side):
        b = len(verts)
        for p, w, c in zip(points, widths, colours):
            verts.extend([tuple(p - side * w * 0.5), tuple(p + side * w * 0.5)])
            cols.extend([c, c])
        for k in range(len(points) - 1):
            i = b + 2 * k
            faces.append((i, i + 1, i + 3, i + 2))

    base_g, dry, straw = np.array([0.40, 0.45, 0.20]), np.array([0.72, 0.62, 0.38]), np.array([0.84, 0.74, 0.50])
    for n in range(170 if short else 110):
        a = rng.uniform(0, 2 * math.pi)
        out = np.array([math.cos(a), math.sin(a) * 0.35, 0.0])
        root = out * rng.uniform(0, 0.08) * span
        length = rng.uniform(0.3, 0.75) * span
        lean = rng.uniform(0.2, 0.9)
        dried = rng.random() < (0.4 if short else 0.55)
        pts, ws, cs = [], [], []
        for k in range(9):
            t = k / 8
            pts.append(root + out * lean * length * t * t + np.array([0, 0, length * (t - 0.35 * lean * t * t)]))
            ws.append((0.007 * (1 - t) ** 0.7 + 0.0008) * (0.8 if short else 1.0))
            c = (dry if dried else base_g * (1 - t) + straw * t) * rng.uniform(0.85, 1.12)
            cs.append(tuple(np.clip(c * (0.75 + 0.25 * t), 0, 1)))
        side = np.array([-out[1], out[0], 0.0]) / (np.linalg.norm(out[:2]) + 1e-6)
        side = side + np.array([1.0, 0, 0]) * 0.6
        side /= np.linalg.norm(side)
        ribbon(np.array(pts), ws, cs, side)
    for n in range(6 if short else 22):
        a = rng.uniform(0, 2 * math.pi)
        top = np.array([math.cos(a) * rng.uniform(0.05, 0.3), math.sin(a) * 0.1, rng.uniform(0.6, 1.05)]) * span
        pts = [top * (k / 8) + np.array([0, 0, 0]) * 0 for k in range(9)]
        pts = [np.array([top[0] * (k / 8) ** 1.6, top[1] * (k / 8), top[2] * k / 8]) for k in range(9)]
        c = tuple(np.clip(dry * rng.uniform(0.9, 1.1), 0, 1))
        ribbon(np.array(pts), [0.003] * 9, [c] * 9, np.array([1.0, 0, 0]))
        kind = rng.random()
        if flowers and kind < 0.25:
            # Queen Anne's lace: a flat white umbel.
            for f in range(28):
                r, t = rng.uniform(0, 0.05), rng.uniform(0, 2 * math.pi)
                q = top + np.array([math.cos(t) * r, math.sin(t) * r * 0.4, rng.uniform(-0.006, 0.006)])
                ribbon(np.array([q, q + np.array([0, 0, 0.012])]), [0.012, 0.01], [(0.93, 0.92, 0.86)] * 2, np.array([1.0, 0, 0]))
        elif kind < 0.65:
            # A foxtail spike, nodding.
            d = np.array([rng.uniform(-0.6, 0.6), 0.0, 1.0])
            d /= np.linalg.norm(d)
            spike = [top + d * 0.09 * k / 6 for k in range(7)]
            ribbon(np.array(spike), [0.016, 0.02, 0.02, 0.019, 0.017, 0.013, 0.006], [tuple(np.clip(straw * 0.95, 0, 1))] * 7, np.array([1.0, 0, 0]))
        else:
            # A brome head: a few spikelets drooping off the stalk's tip.
            for k in range(6):
                t = rng.uniform(-1, 1)
                q = [top + np.array([t * 0.02 * j, 0, -0.025 * j * j]) for j in range(4)]
                ribbon(np.array(q), [0.008, 0.007, 0.006, 0.003], [tuple(np.clip(straw * 0.9, 0, 1))] * 4, np.array([1.0, 0, 0]))
    return render_vcol(verts, faces, cols, 1.2 * span, 0.6 * span, size, samples, roughness=0.7)


def grass_run(name, display, seed, short, clumps, place, card, impostor_wh, footprint):
    """A run of grass: ``clumps`` clumps placed by ``place(rng, i)`` -> (x, y), each two crossed cards ``card``
    metres high (half as wide either side) carrying a rendered clump (two to choose from), shaded darker toward the
    ground. Its middle version is one card a clump; its far version three crossed cards with a picture of it all."""
    rng = np.random.default_rng(seed)
    atlas = np.zeros((ATLAS, ATLAS, 4), "u1")
    atlas[0:512, 0:512] = render_grass(rng, False, short=short)
    atlas[0:512, 512:1024] = render_grass(rng, not short, short=short)
    K.reset_scene()
    cells = [(0.002, 0.502, 0.498, 0.998), (0.502, 0.502, 0.998, 0.998)]
    near, mid = Mesh(), Mesh()
    for i in range(clumps):
        x, y = place(rng, i)
        s = rng.uniform(0.75, 1.15)
        for mesh, crosses in ((near, 2), (mid, 1)):
            yaw = rng.uniform(0, math.pi)
            u0, v0, u1, v1 = cells[rng.integers(2)]
            if rng.random() < 0.5:
                u0, u1 = u1, u0
            for c in range(crosses):
                a = yaw + c * math.pi / 2
                d = np.array([math.cos(a), math.sin(a), 0.0])
                idx = []
                for cx, cz, u, v in ((-1, 0, u0, v0), (1, 0, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)):
                    q = np.array([x, y, 0.0]) + d * cx * card * 0.5 * s + np.array([0, 0, cz * card * s])
                    out = np.array([q[0], q[1], 0.0])
                    bent = out / (np.linalg.norm(out) + 1e-9) * 0.45 + np.array([0, 0, 0.9])
                    bent /= np.linalg.norm(bent)
                    shade = 0.7 + 0.3 * cz
                    idx.append(mesh.add(q, bent, (u, v), (shade, shade, shade)))
                mesh.f.append(tuple(idx))
    leaves = to_object(near, "Leaves")
    uv, side = render_impostor(atlas, [leaves], impostor_wh[0], impostor_wh[1], size=256, at=(0, 512))
    far = Mesh()
    impostor(far, (0.0, 0.0, impostor_wh[1] * 0.46), side, side, uv)
    to_object(mid, "Leaves.LOD1")
    to_object(far, "Leaves.LOD2")
    save_atlas(name, atlas)
    return K.export_model(name, KIT, display_name=display, footprint=footprint, smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": name + "_color", "method": "grown"})


def build_verge_grass():
    """A run of the verge's dry, overgrown grass, 3 m along the road and 1.2 m deep: eight clumps, one of the two
    clumps with Queen Anne's lace."""
    return grass_run("verge_grass", "Verge Grass", 21, False, 8,
                     lambda rng, i: (-1.3 + i * 0.37 + rng.uniform(-0.12, 0.12), rng.uniform(-0.45, 0.45)),
                     1.2, (3.2, 1.3), (3.0, 1.2))


def build_grass_tuft():
    """The low grass that covers the verge between the tall clumps (owner, 29 Nov 2026: "Each and every tree, plant,
    grass ... should be cinematic and realistic"): seen from a car the ground beside the road is grass standing up,
    which no painting on flat ground can show. A patch 2 m by 1.6 m: fourteen short clumps, about half a metre."""
    return grass_run("grass_tuft", "Grass Tuft", 37, True, 14,
                     lambda rng, i: (rng.uniform(-1.0, 1.0), rng.uniform(-0.8, 0.8)),
                     0.55, (2.4, 0.7), (2.0, 1.6))


K.OVERRIDES[(KIT, "tree_cottonwood")] = build_cottonwood
K.OVERRIDES[(KIT, "tree_dead")] = build_dead_tree
K.OVERRIDES[(KIT, "bush")] = build_sagebrush
K.OVERRIDES[(KIT, "corn_patch")] = build_corn_patch
# New with the trees: the verges' grass, tall and short (no scripted stand-ins to replace, so they join the kit).
for _name, _fn, _display in (("verge_grass", build_verge_grass, "Verge Grass"), ("grass_tuft", build_grass_tuft, "Grass Tuft")):
    if not any(md.name == _name for md in K.REGISTRY.get(KIT, [])):
        K.REGISTRY.setdefault(KIT, []).append(K.ModelDef(_name, KIT, _fn, _display))
