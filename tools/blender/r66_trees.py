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
  - one colour map per model (Resources/Models/route66/<name>_color.png): bark on its left quarter, the clusters on its
    right half, from the owner's photographs (art/references/nature/; 29 Nov 2026: "use them effectively in the demo
    levels"): the bark made seamless and wrapped round the limbs, the sprays of leaves or twigs keyed off their
    magenta and fanned into clusters at their real size (tools/textures/photo_lib.py).
The wood is the model's "Body" (ComicToon, textured faces); the clusters are its "Leaves" (ComicFoliage: alpha cut,
two-sided, light through the leaves). Faces carry UV2 = (0, 1): base part, textured.

A level holds thousands of them (Level 3 over 5,000 cottonwoods), so each comes in three levels of detail, which the
scenery picks by distance, dissolving one into the next across a band (SceneryView: nearer than 14 times the model's
height the whole tree; to 45 times, ".LOD1"; beyond, ".LOD2"; the cheap models skip ".LOD1"):
  - the whole tree ("Body", "Leaves"), its twigs left to the leaf cards;
  - its limbs only and a third of the clusters, each larger ("Body.LOD1", "Leaves.LOD1");
  - three crossed cards carrying a picture of the whole tree, rendered with Cycles ("Leaves.LOD2"), so a far crown
    has the near one's own outline and colour.
The colour map: bark on its left quarter, the far picture beside it, the two clusters on its right half.
"""

from __future__ import annotations

import math
import os
import sys

import bpy
import numpy as np
from PIL import Image, ImageFilter

import kit_lib as K

sys.path.insert(0, os.path.join(K.REPO_ROOT, "tools", "textures"))
import photo_lib as P  # noqa: E402

KIT = "route66"
ATLAS = 1024
NATURE = os.path.join(K.REPO_ROOT, "art", "references", "nature")
GROUND = os.path.join(K.REPO_ROOT, "art", "references", "ground")


# ------------------------------------------------------------------------------------------------------------ photos

_SHEETS = {}


def sheet(name, folder=NATURE, row=False):
    """A cut-out sheet's four pieces, (piece, foot) each: a 2 by 2 sheet's quarters, or a row's plants."""
    if name not in _SHEETS:
        cut = P.cutout(os.path.join(folder, name + ".png"))
        _SHEETS[name] = (P.columns(cut) if row else P.quarters(cut)), cut.shape[0]
    return _SHEETS[name]


def bark(name, across=2):
    return P.bark_strip(os.path.join(NATURE, name + ".png"), ATLAS // 4, ATLAS, across)


def clusters(name, rng, card, n, spray=0.6, grow=1.0, tone=None, **kw):
    """The two cluster pictures (512 px) for a `card`-metre card: n sprays from the sheet (each quarter `spray` metres
    across, as its prompt asked; `grow` scales them, for twigs, which have no size of their own) fanned from a twig;
    `tone` (gain, saturation[, tint]) takes their colour to a leaf's (photo_lib.tone)."""
    pieces, px = sheet(name)
    scale = 512 * spray / card / (px / 2) * grow
    out = [P.cluster(pieces, 512, scale, rng, n, **kw) for _ in range(2)]
    return [P.to_u8(P.tone(c, *tone) if tone else c) for c in out]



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


def impostor(mesh, centre, width, height, uv, canopy=False):
    """The far plant: three crossed upright cards through its middle, each showing the picture of the whole plant.
    A tree's normals bend out from its crown's middle, so it is lit round like a crown. A ``canopy`` (corn, a run of
    grass) stands side by side with its neighbours as one field: its normals point up, as its near version's do. Bent
    out from each patch's middle, every patch was lit on one side and dark on the other, and a field's edge stood on
    the horizon as a row of light and dark blocks (Unity tour, 14 Dec 2026)."""
    u0, v0, u1, v1 = uv
    for k in range(3):
        a = k * math.pi / 3
        d = np.array([math.cos(a), math.sin(a), 0.0])
        idx = []
        for cx, cz, u, v in ((-1, 0, u0, v0), (1, 0, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)):
            q = np.array([0.0, 0.0, 0.0]) + d * cx * width * 0.5 + np.array([0, 0, cz * height])
            bent = np.array([0.0, 0.0, 1.0]) if canopy else q - np.array(centre)
            bent /= np.linalg.norm(bent) + 1e-9
            idx.append(mesh.add(q, bent, (u, v), (1.0, 1.0, 1.0)))
        mesh.f.append(tuple(idx))


def canopy_top(mesh, z, side, uv, down):
    """A canopy's top card: a level square, `side` across, at the height its picture (render_impostor with `down`)
    looked down on. That picture saw the patch's depth foreshortened to sin(down) of its height, so the card takes
    that middle band of it."""
    u0, v0, u1, v1 = uv
    vm, vh = (v0 + v1) * 0.5, (v1 - v0) * 0.5 * math.sin(down)
    mesh.f.append(tuple(mesh.add(np.array([cx * side * 0.5, cy * side * 0.5, z]), np.array([0.0, 0.0, 1.0]), (u, vm + cy * vh),
                                 (1.0, 1.0, 1.0)) for cx, cy, u in ((-1, -1, u0), (1, -1, u1), (1, 1, u1), (-1, 1, u0))))


def render_impostor(atlas, objects, width, height, size=256, at=(ATLAS // 4, 0), down=0.0):
    """Renders the built tree from the front (Cycles, orthographic) into the far picture's place in `atlas`, and returns
    the place's UVs. Flat colour, unshaded (each card's map times its vertex colour, as the game reads them): the
    game lights the far cards itself, so a picture with its own shade in it would be shaded twice and go dark.
    With `down` (radians) the camera instead looks down at that angle onto the plant's top at `height`, `width`
    across: the picture for a canopy's top card (canopy_top)."""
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
    side = width if down else max(width, height)
    cam.data.ortho_scale = side
    aim, look = np.array([0.0, 0.0, height if down else side * 0.5]), np.array([0.0, math.cos(down), -math.sin(down)])
    cam.location = tuple(aim - 60.0 * look)
    cam.rotation_euler = (math.pi / 2 - down, 0, 0)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24
    sc.cycles.use_denoising = True
    # A ray may pass the clear parts of many cards: across the corn's eight rows of crossed cards, or through a crown.
    # At Cycles' default of 8 it stopped there and the pixel came out opaque black: black blobs along the corn's tassels
    # and in every far crown and grass run, seen as dark specks on the far fields (owner, 14 Dec 2026: "Don't miss
    # the details of each asset").
    sc.cycles.transparent_max_bounces = 256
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


def save_atlas(name, atlas, bark=True):
    """Saves the model's colour map, finished (photo_lib.finish_atlas); `bark`: it has paint_atlas's bark strip."""
    out = os.path.join(K.MODELS_DIR, KIT, name + "_color.png")
    Image.fromarray(P.finish_atlas(atlas, ATLAS // 4 if bark else 0), "RGBA").save(out, optimize=True)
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


def _cone(zmin, top, radius, hollow=0.2):
    """Points through a cone standing on its base at zmin, `radius` there, to a point at `top`."""
    def sample(rng, n):
        z = rng.uniform(zmin, top, n)
        rmax = radius * ((top - z) / (top - zmin)) ** 0.85
        a = rng.uniform(0, 2 * math.pi, n)
        r = rmax * np.sqrt(rng.uniform(hollow ** 2, 1.0, n))
        return np.stack([np.cos(a) * r, np.sin(a) * r, z], 1)
    return sample


def _trunk(height, lean, steps):
    return [(lean[0] * (i / steps) ** 1.5 * height, lean[1] * (i / steps) ** 1.5 * height, i / steps * height) for i in range(steps + 1)]


def build_cottonwood():
    """A plains cottonwood, about 13 m: a short thick bole parting into a few great limbs, a broad, broken crown."""
    global COTTONWOOD_ATLAS
    rng = np.random.default_rng(66)
    # The leaves toned down to a summer cottonwood's: the sheet's (L* 54, b* 40) lit pale yellow-olive under the low
    # sun, where L2's Illinois trees are a muted mid green (L* 40, b* 14) (the look test, 29 Nov 2026).
    COTTONWOOD_ATLAS = paint_atlas(rng, bark("tree_cottonwood_bark"),
                                   clusters("tree_cottonwood_leaves", rng, 1.9, 18, tone=(0.6, 0.62), fan=150,
                                            root=(0.5, 0.62), spread=0.16))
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
    DEAD_ATLAS = paint_atlas(rng, bark("tree_dead_bark"),
                             clusters("tree_dead_twigs", rng, 1.5, 6, grow=1.6, fan=70, root=(0.5, 0.86), spread=0.1))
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


def build_cedar():
    """An eastern red cedar, about 8 m (art/references/tree_cedar_views.png): the evergreen that dots western Oklahoma's
    pastures and fence lines, a dense, narrow cone from near the ground to a pointed top on one straight leader, its
    scale-leaved sprays dark green with a bronze cast, its bark fibrous and red-brown in long strips
    (tree_cedar_foliage, tree_cedar_bark)."""
    rng = np.random.default_rng(31)
    atlas = paint_atlas(rng, bark("tree_cedar_bark"),
                        clusters("tree_cedar_foliage", rng, 1.2, 10, fan=120, root=(0.5, 0.7), spread=0.15))
    K.reset_scene()
    top = 8.0
    crown_c, crown_r = (0.0, 0.0, 4.0), (2.1, 2.1, 3.8)
    leader = _trunk(top - 0.6, (0.01, 0.01), 20)
    nodes, parent = colonise(rng, leader, _cone(0.6, top, 2.1), n_points=1100, influence=1.5, kill=0.32, step=0.24,
                             up=-0.08)
    radius, kids = radii(parent, 0.012, 0.2)
    spots = [nodes[i] for i in range(len(nodes)) if radius[i] < 0.05 and nodes[i][2] > 0.6 and (kids[i] == 0 or rng.random() < 0.5)]
    lod_set(rng, nodes, radius, parent, kids, spots, crown_c, crown_r, 1.2, dict(min_r=0.03, flare=0.7, flare_h=0.5),
            dict(ao=0.5, face_out=0.7), atlas, top + 0.6)
    save_atlas("tree_cedar", atlas)
    return K.export_model("tree_cedar", KIT, display_name="Eastern Red Cedar", footprint=(0.5, 0.5), smooth=True,
                          extra={"category": "vegetation", "solid": True, "texture": "tree_cedar_color", "method": "grown"})


def build_sagebrush():
    """A roadside shrub, about 1.2 m high and 1.8 m across: woody stems fanning from the ground, dense dusty-olive leaves
    (bush_leaves: small oval leaves on wiry grey-brown stems)."""
    global SAGE_ATLAS
    rng = np.random.default_rng(7)
    # The leaves toned down and turned a little green, to the dark olive of frame 8's creosote: at the sheet's own khaki
    # (#7A6940, hue 43) page 8's sun and grade lit them to mustard pompoms, (137,95,52) from the high camera at 1500 m
    # (preview, 15 Dec 2026). The cottonwood's leaves had the same fall (above).
    SAGE_ATLAS = paint_atlas(rng, bark("tree_dead_bark", across=1),
                             clusters("bush_leaves", rng, 0.5, 3, grow=0.62, tone=(0.6, 0.62, (0.8, 1.0, 0.9)), fan=45,
                                      root=(0.5, 0.93), spread=0.06))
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
    return K.export_model("bush", KIT, display_name="Roadside Shrub", footprint=(1.6, 1.6), smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": "bush_color", "method": "grown"})


CORN_W, CORN_H = 1.06, 2.83      # the corn card's picture: a run of a row, metres across and up (384 x 1024 px)


def build_corn_patch():
    """A patch of standing corn, 6 m square, as a field is sown: eight rows 0.76 m apart, each of six runs of a row
    (two crossed cards each, carrying a run of five of the owner's photographed plants, 21 cm apart, as one row of a
    field grows them; two runs to choose from, either way round), shaded darker toward the ground where the leaves
    close over. Its middle version is one card a run; its far
    version three crossed cards with a picture of the whole patch, under a level card with its top as seen from above."""
    rng = np.random.default_rng(9)
    # The colour map: two runs of a row (384 x 1024 each) side by side, the patch's far picture to their right.
    atlas = np.zeros((ATLAS, ATLAS, 4), "u1")
    plants, px = sheet("corn_plants", row=True)
    scale = 1024 / CORN_H * 2.6 / px                        # the sheet is 2.6 m tall
    for x0 in (0, 384):
        atlas[0:1024, x0:x0 + 384] = P.to_u8(P.row(plants, 384, 1024, scale, [47, 120, 192, 264, 337], rng))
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
    # From above, the three crossed cards stood on the fields as rows of tan crosses (page 3 from the high camera,
    # 15 Dec 2026). Over them goes a level card at the tassels with the patch's canopy as seen from above, its gaps
    # filled with the shade between the plants, so patches side by side close into one field. The picture takes in a
    # little more than the patch, and the card keeps the canopy's own ragged outline: cut square at the patch's edge,
    # the yawed squares made a field's edge a row of saw teeth.
    top, down, wide = 2.6, math.radians(55), 7.0
    top_uv, _ = render_impostor(atlas, [leaves], wide, top, size=256, at=(768, 256), down=down)
    cell = atlas[256:512, 768:1024]
    a = cell[..., 3].astype("f4")
    soft = lambda m, r: np.asarray(Image.fromarray(m.astype("u1")).filter(ImageFilter.GaussianBlur(r)), "f4") / 255.0
    shut = soft(255.0 * (soft(a, 5) > 0.2), 5) > 0.8                  # the gaps between the plants closed, ~20 cm
    cell[..., :3] = np.clip(P.finish_atlas(cell)[..., :3] * (0.8 + 0.2 * a[..., None] / 255.0), 0, 255)
    cell[..., 3] = np.where(shut, 255, a).astype("u1")
    far = Mesh()
    impostor(far, centre, side, side, uv, canopy=True)
    canopy_top(far, top, wide, top_uv, down)
    to_object(mid, "Leaves.LOD1")
    to_object(far, "Leaves.LOD2")
    save_atlas("corn_patch", atlas, bark=False)
    return K.export_model("corn_patch", KIT, display_name="Corn Patch", footprint=(6.0, 6.0), smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": "corn_patch_color", "method": "grown"})


# The grass's colour map: its four plants, the commonest two in 512 px cells across the top, the other two in 384 px
# cells below, the far picture beside them.
GRASS_CELLS = [((0, 0), 512), ((512, 0), 512), ((0, 512), 384), ((384, 512), 384)]


def grass_run(name, display, seed, plants, weights, clumps, place, card, footprint, far=True):
    """A run of grass: ``clumps`` plants placed by ``place(rng, i)`` -> (x, y), each two crossed cards ``card`` metres
    square (a quarter of its photo sheet), tipped a little out from upright, carrying one of ``plants`` ((sheet, folder, quarter) each, in GRASS_CELLS's
    order) as ``weights`` choose, shaded darker toward the ground. With ``far``, a far version: three crossed cards with
    a picture of it all, every plant whole. No middle version: under a thousand triangles, the game draws the whole run
    to 50 of its heights and then the far one (SceneryView.Kind), so a middle one was never drawn."""
    rng = np.random.default_rng(seed)
    atlas = np.zeros((ATLAS, ATLAS, 4), "u1")
    cells = []
    for (sheet_name, folder, q), ((x0, y0), size) in zip(plants, GRASS_CELLS):
        pieces, px = sheet(sheet_name, folder)
        piece, foot = pieces[q]
        atlas[y0:y0 + size, x0:x0 + size] = P.to_u8(P.stand(piece, foot, size, size / (px / 2)))
        cells.append((x0 / ATLAS + 0.002, 1 - (y0 + size) / ATLAS + 0.002, (x0 + size) / ATLAS - 0.002, 1 - y0 / ATLAS - 0.002))
    K.reset_scene()
    near, mid = Mesh(), Mesh()
    # The cards' normals mostly up, each card leaning its own way a little, as the corn's (build_corn_patch), drawn from
    # a sequence of their own so every plant stands where it stood. Bent out from the run's middle, the plants on its far
    # side from a low sun faced away from it: with page 2's dawn behind them they went near black, and from the drone
    # stood among the lit ones as dark crosses, like crows on the verge (preview, page 2's drone at 150 m, 15 Dec 2026).
    leans = np.random.default_rng(seed + 1).normal(0.0, 0.3, (clumps, 2, 2))
    for i in range(clumps):
        x, y = place(rng, i)
        s = rng.uniform(0.8, 1.15)
        u0, v0, u1, v1 = cells[rng.choice(len(cells), p=np.array(weights) / sum(weights))]
        if rng.random() < 0.5:
            u0, u1 = u1, u0
        yaw = rng.uniform(0, math.pi)
        # Each card's top tipped 16 to 26 degrees along its facing, either way, as a clump's blades fan out from the
        # root: two upright crossed cards showed from the drone as thin crossed lines, a field of asterisks (diag/
        # frontage, 15 Dec 2026; owner, 14 Dec 2026: "Don't miss the details of each asset. It should look amazing.").
        tips = rng.uniform(0.28, 0.45, 2) * rng.choice([-1.0, 1.0], 2)
        for c in range(2):
            a = yaw + c * math.pi / 2
            d = np.array([math.cos(a), math.sin(a), 0.0])
            up = np.array([-d[1] * math.sin(tips[c]), d[0] * math.sin(tips[c]), math.cos(tips[c])])
            bent = np.array([leans[i, c, 0], leans[i, c, 1], 1.0])
            bent /= np.linalg.norm(bent)
            idx = []
            for cx, cz, u, v in ((-1, 0, u0, v0), (1, 0, u1, v0), (1, 1, u1, v1), (-1, 1, u0, v1)):
                q = np.array([x, y, 0.0]) + d * cx * card * 0.5 * s + up * cz * card * s
                shade = 0.7 + 0.3 * cz
                idx.append(near.add(q, bent, (u, v), (shade, shade, shade)))
            near.f.append(tuple(idx))
    leaves = to_object(near, "Leaves")
    # The far picture takes in every plant as it stands: framed to the run's nominal 3.2 m, its end plants were cut off
    # square, and from 75 m on each run stood as a block with flat ends, a step up or down from the next along a slope
    # (Unity batch82, page 2 across the hairpin at 2391 m, 15 Dec 2026).
    # The short tufts have none: drawn only from 50 m to their 70 m reach, its three crossed cards stood from the drone
    # and any camera above the car as pale six-armed stars lying on the verge (preview, pages 2 and 4 from 30 m up,
    # 15 Dec 2026), and whole they cost 50 triangles more a tuft across that 20 m.
    if far:
        v = np.array(near.v)
        wide, tall = 2.0 * np.abs(v[:, 0]).max() + 0.05, v[:, 2].max() + 0.05
        uv, side = render_impostor(atlas, [leaves], wide, tall, size=256, at=(768, 512))
        pic = Mesh()
        impostor(pic, (0.0, 0.0, tall * 0.46), side, side, uv, canopy=True)
        to_object(pic, "Leaves.LOD2")
    save_atlas(name, atlas, bark=False)
    return K.export_model(name, KIT, display_name=display, footprint=footprint, smooth=True,
                          extra={"category": "vegetation", "solid": False, "texture": name + "_color", "method": "grown"})


def _run(rng, i):
    return (-1.3 + i * 0.37 + rng.uniform(-0.12, 0.12), rng.uniform(-0.45, 0.45))


def _patch(rng, i):
    return (rng.uniform(-1.0, 1.0), rng.uniform(-0.8, 0.8))


def _bunch(rng, i):
    a = i * 2.1 + rng.uniform(-0.4, 0.4)
    r = 0.0 if i == 0 else rng.uniform(0.18, 0.3)
    return (r * math.cos(a), r * math.sin(a))


def build_verge_grass():
    """A run of an Illinois verge's overgrown grass and weeds, 3 m along the road and 1.2 m deep: eight plants, mostly
    brome and fescue gone to seed and giant foxtail, now and then Queen Anne's lace or chicory and ragweed
    (verge_weeds_illinois, a quarter 1.4 m tall)."""
    weeds = [("verge_weeds_illinois", NATURE, q) for q in range(4)]
    return grass_run("verge_grass", "Verge Grass", 21, weeds, [0.34, 0.34, 0.16, 0.16], 8, _run, 1.4, (3.0, 1.2))


def build_grass_tuft():
    """The low grass that covers the verge between the tall clumps (owner, 29 Nov 2026: "Each and every tree, plant,
    grass ... should be cinematic and realistic"): seen from a car the ground beside the road is grass standing up,
    which no painting on flat ground can show. A patch 2 m by 1.6 m: fourteen tufts of mown verge grass grown back,
    about half a metre, some gone to dry straw (grass_verge_tufts, grass_dry_tufts, a quarter 0.6 m tall)."""
    tufts = [("grass_verge_tufts", GROUND, 0), ("grass_verge_tufts", GROUND, 1), ("grass_dry_tufts", GROUND, 0),
             ("grass_dry_tufts", GROUND, 3)]
    return grass_run("grass_tuft", "Grass Tuft", 37, tufts, [0.34, 0.34, 0.16, 0.16], 14, _patch, 0.6, (2.0, 1.6),
                     far=False)


def build_prairie_grass():
    """Oklahoma's verge (Level 8; Verges picks it by the land's style): a run of range grass, 3 m by 1.2 m, mostly
    little bluestem gone copper and sideoats grama, here and there a soapweed yucca or a mound of broom snakeweed
    (prairie_grass_oklahoma, a quarter 1.4 m tall)."""
    plants = [("prairie_grass_oklahoma", NATURE, q) for q in range(4)]
    return grass_run("prairie_grass", "Prairie Grass", 23, plants, [0.38, 0.34, 0.1, 0.18], 8, _run, 1.4, (3.0, 1.2))


def build_grass_tuft_prairie():
    """Oklahoma's short grass between the tall clumps: buffalo grass and blue grama, 2 m by 1.6 m
    (grass_shortgrass_tufts, a quarter 0.6 m tall)."""
    tufts = [("grass_shortgrass_tufts", GROUND, q) for q in range(4)]
    return grass_run("grass_tuft_prairie", "Prairie Tuft", 41, tufts, [0.3, 0.3, 0.2, 0.2], 14, _patch, 0.6, (2.0, 1.6),
                     far=False)


def build_grass_bunch_desert():
    """The desert's grass (pages 7 and 8; Verges picks it by the land's style): one bunch of galleta or needlegrass gone
    to straw, with a little blue grama at its foot, about a metre across, alone on the dirt a few metres from the next
    (grass_dry_tufts, grass_shortgrass_tufts, a quarter 0.75 m tall). Oklahoma's shortgrass stood there in drifts, 2 m
    of sod a patch, and lay beside page 8's road as pale straw mats (preview, 16 Dec 2026)."""
    tufts = [("grass_dry_tufts", GROUND, 0), ("grass_dry_tufts", GROUND, 1), ("grass_dry_tufts", GROUND, 3),
             ("grass_shortgrass_tufts", GROUND, 2)]
    return grass_run("grass_bunch_desert", "Desert Bunchgrass", 43, tufts, [0.3, 0.3, 0.25, 0.15], 3, _bunch, 0.75,
                     (0.9, 0.9), far=False)


K.OVERRIDES[(KIT, "tree_cottonwood")] = build_cottonwood
K.OVERRIDES[(KIT, "tree_dead")] = build_dead_tree
K.OVERRIDES[(KIT, "bush")] = build_sagebrush
K.OVERRIDES[(KIT, "corn_patch")] = build_corn_patch
# New with the trees: the verges' grass, tall and short (no scripted stand-ins to replace, so they join the kit).
for _name, _fn, _display in (("verge_grass", build_verge_grass, "Verge Grass"), ("grass_tuft", build_grass_tuft, "Grass Tuft"),
                             ("prairie_grass", build_prairie_grass, "Prairie Grass"),
                             ("grass_tuft_prairie", build_grass_tuft_prairie, "Prairie Tuft"),
                             ("grass_bunch_desert", build_grass_bunch_desert, "Desert Bunchgrass"),
                             ("tree_cedar", build_cedar, "Eastern Red Cedar")):
    if not any(md.name == _name for md in K.REGISTRY.get(KIT, [])):
        K.REGISTRY.setdefault(KIT, []).append(K.ModelDef(_name, KIT, _fn, _display))
