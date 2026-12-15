"""Fit the Meshy models in art/meshy/ to the asset contract (docs/ASSET_CONTRACT.md).

    python tools/blender/build_all.py --kit cars --only vance_stallion_gt     (with the bpy venv)
    python tools/blender/build_all.py --kit characters --only cal june gang_rider

Importing this module registers an override for each model that has a Meshy source: build_all then builds that
model from art/meshy/ instead of from its script, and falls back to the script when the file is missing.

Meshy models keep their own texture. The colour map is saved beside the model as ``<name>_color.jpg`` and the
manifest names it (``"texture"``); every textured face carries UV2 = (0, 1), which tells ComicToon to read that
texture through UV0 instead of the shared atlas. Parts added here (lamp glow, June's sketchbook) use the atlas as
usual, so one material still covers the whole model.

Cars: turned to face -Y, scaled to their length in the catalog, origin centred between the axles on the ground;
each wheel is cut out whole at its hub (found by fitting a circle to its tyre), trued round, and the arch closed behind
it; the hood, doors and front end are cut out with dented copies for the damage swaps, glow discs go over the lamps,
and the attach nodes are placed by casting rays at the body.

Characters: rigged by Meshy with Unity humanoid bone names. Scaled to their height, kept skinned (the game poses the
bones; see CharacterPuppet), and exported with the armature. Meshy exports everyone 1.70 m tall.
"""

from __future__ import annotations

import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh  # noqa: E402
import cv2  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402
import mathutils.geometry  # noqa: E402
from mathutils import Matrix, Quaternion, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import kit_lib as K  # noqa: E402
import repaint as RP  # noqa: E402
from kit_lib import MeshBuilder  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MESHY_DIR = os.path.join(ROOT, "art", "meshy")


def source(kit, name):
    for ext in (".glb", ".fbx"):
        p = os.path.join(MESHY_DIR, kit, name + ext)
        if os.path.exists(p):
            return p
    return None


# ------------------------------------------------------------------ shared steps

def textured(obj):
    """UV0 stays Meshy's; UV2 = (0, 1) marks every face textured; vertex colour white."""
    me = obj.data
    while len(me.uv_layers) > 1:
        me.uv_layers.remove(me.uv_layers[-1])
    me.uv_layers[0].name = "UVMap"
    part = me.uv_layers.new(name="UVPart")
    part.data.foreach_set("uv", [0.0, 1.0] * len(me.loops))
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    col = me.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
    col.data.foreach_set("color", [1.0, 1.0, 1.0, 1.0] * len(me.loops))
    me.color_attributes.active_color = col
    me.materials.clear()
    me.materials.append(K.shared_material())


def save_image(image, path, size, quality=90, data=False, red=None):
    """Writes an image as a JPEG of ``size`` pixels square (colour maps as they are; data maps' values untouched).
    From its pixels as they are now: a copy of an image packed in the glTF reloads it, and wrote the Meshy maps
    unrepainted (repaint.py, 3 Dec 2026). A data map (``data``: normal, surface) keeps its colour at full resolution:
    JPEG's usual halving of it would run the surface map's red, which carries the lamps' lenses, into its roughness and
    metal. ``red`` (0 to 1, any size, rows from the bottom as Blender keeps them) replaces the red channel."""
    w, h = image.size
    buf = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(buf)
    img = bpy.data.images.new(image.name + ".save", w, h, alpha=True)
    img.pixels.foreach_set(buf)
    if img.size[0] != size:
        img.scale(size, size)
    buf = np.empty(size * size * 4, np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    px = buf.reshape(size, size, 4)[:, :, :3]
    if red is not None:
        px[:, :, 0] = np.asarray(Image.fromarray(np.uint8(red * 255)).resize((size, size), Image.BOX)) / 255.0
    Image.fromarray(np.uint8(np.clip(px[::-1] * 255 + 0.5, 0, 255))).save(path, quality=quality,
                                                                         subsampling=0 if data else 2)


def meshy_maps(obj):
    """The Meshy model's maps, as its glTF material wires them: (colour, normal, surface). The surface map is glTF's
    metallic-roughness (green roughness, blue metal). Normal and surface are None where the model has none (the
    colour-only wrecks). Read before the import replaces the model's materials."""
    color = normal = surface = None
    for slot in obj.material_slots:
        m = slot.material
        if m is None or not m.use_nodes:
            continue
        for link in m.node_tree.links:
            n = link.from_node
            if n.type != "TEX_IMAGE":
                continue
            if link.to_socket.name == "Base Color":
                color = n.image
            elif link.to_node.type == "NORMAL_MAP":
                normal = n.image
            elif link.to_node.type in ("SEPARATE_COLOR", "SEPRGB"):
                surface = n.image
    if color is None:
        raise RuntimeError("no base colour texture on %s" % obj.name)
    return color, normal, surface


def save_maps(maps, folder, name, size, lenses=None):
    """Writes <name>_color.jpg, and <name>_normal.jpg and <name>_surface.jpg where the model has them, all ``size``
    square (owner, 29 Nov 2026: "make use of them for great texture": the game kept only the colour until then).
    A vehicle's ``lenses`` (lamps) go in the surface map's red channel, which Meshy leaves unused (the manifest's
    "lenses" says so). A map the model no longer has is removed, so a stale one can't light it."""
    color, normal, surface = maps
    save_image(color, os.path.join(folder, name + "_color.jpg"), size)
    for tag, img, q in (("normal", normal, 95), ("surface", surface, 92)):
        path = os.path.join(folder, name + "_" + tag + ".jpg")
        if img is not None:
            save_image(img, path, size, q, data=True, red=lenses if tag == "surface" else None)
        elif os.path.exists(path):
            os.remove(path)


def decimate(obj, target_tris):
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if tris <= target_tris:
        return tris
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = target_tris / tris
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    while obj.modifiers[0].name != "Decimate":
        bpy.ops.object.modifier_move_up(modifier="Decimate")
    bpy.ops.object.modifier_apply(modifier="Decimate")
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def smooth(obj, angle_deg=40.0):
    if obj.data.has_custom_normals:
        return      # fixed while whole (freeze_normals): left as they are
    obj.data.shade_smooth()
    if hasattr(obj.data, "set_sharp_from_angle"):
        obj.data.set_sharp_from_angle(angle=math.radians(angle_deg))


def freeze_normals(obj):
    """Fixes a body's shading normals as they are while it is whole, before the damage parts (hood, doors, bumper) are
    cut out of it. A cut-out part otherwise works its normals out from its own faces alone, so along the jagged edge of
    each cut the light broke, up to 11 degrees, in a zigzag seam across the door and hood (owner, 2 Dec 2026, of the
    Coronet: "Why do we have those sketch markings on the cars ... Don't use those sketch markings")."""
    me = obj.data
    me.normals_split_custom_set([tuple(n.vector) for n in me.corner_normals])


def thaw_normals(obj):
    """Lets a mesh work its normals out again (a dented copy, a trued wheel: their shape has moved)."""
    if "custom_normal" in obj.data.attributes:
        obj.data.attributes.remove(obj.data.attributes["custom_normal"])


def tri_count(objs):
    return K.triangle_count([o for o in objs if o.type == "MESH"])


# ------------------------------------------------------------------ cars

def maps_pixels(image):
    """A colour map's pixels as a (height, width, 4) array, for reading the colour under a face."""
    buf = np.empty(len(image.pixels), np.float32)
    image.pixels.foreach_get(buf)
    return buf.reshape(image.size[1], image.size[0], 4)


def clean_wheel(wheel, nm, hub, r, lugs=False, caliper=None, color=None, built=False, out=1, body=None):
    """A Meshy wheel cut away whole, made fit to spin: trued into a circle (true_round; not a mud tyre, whose lugs are
    its outline) with the tread Meshy left out under the fender built (fill_tread), and its brake caliper (faces whose
    colour passes ``caliper``, read under each face's middle) split off as ``Caliper.<corner>``, which steers with the
    wheel but does not spin (VehicleView). The owner, 2 Dec 2026:
    the cars should match their reference sheets (art/references/<car>_views.png), the alloys most of all; Meshy built
    its rims from those sheets, so its wheels are kept, and only the cut is cleaned up. A vehicle whose Meshy tyres are
    too coarse to true (``built``) keeps its rim and has its tyre built round instead (build_tyre)."""
    thaw_normals(wheel)
    if not lugs and not built:
        true_round(wheel, hub, r)
    if caliper is not None:
        split_caliper(wheel, nm, hub, caliper, color)
    if built:
        build_tyre(wheel, hub, r, out, color, body)
    else:
        fill_tread(wheel, hub, r, color, lugs)


WHEEL_STEPS, WHEEL_RINGS = 72, 9


def wheel_cells(wheel, hub, r):
    """Where a ray along the axle first meets a wheel, by angle round it (WHEEL_STEPS, 0 toward +Y, a quarter turn up)
    and ring out from the hub (WHEEL_RINGS, to the tyre's radius ``r``): the x it meets at, or None where the wheel is
    open right through."""
    co = [v.co for v in wheel.data.vertices]
    bvh = BVHTree.FromPolygons(co, [p.vertices for p in wheel.data.polygons])
    xs = [c.x for c in co]
    x0, span = max(xs) + 0.1, max(xs) - min(xs) + 0.2
    out = []
    for k in range(WHEEL_RINGS):
        rho = r * (k + 0.5) / WHEEL_RINGS
        row = []
        for a in range(WHEEL_STEPS):
            t = 2 * math.pi * (a + 0.5) / WHEEL_STEPS
            hit = bvh.ray_cast(Vector((x0, hub.y + rho * math.cos(t), hub.z + rho * math.sin(t))), Vector((-1, 0, 0)), span)
            row.append(hit[0].x if hit[0] is not None else None)
        out.append(row)
    return out


def wheel_shown(wheel, hub, r):
    """The share of a wheel's cells (wheel_cells) that are there."""
    cells = wheel_cells(wheel, hub, r)
    return sum(c is not None for row in cells for c in row) / (WHEEL_STEPS * WHEEL_RINGS)


def build_tyre(wheel, hub, r, out, color, body=None, steps=72, rings=20):
    """Builds a wheel's tyre round about Meshy's rim. The Rust Saints' raider and chopper and the freight trailer come
    from Meshy's low-poly models (6.5k, 10k and 3k triangles for the whole vehicle), and the RV's front tyres are
    open over the top where its fenders hid them: their tyres were 11 to 37-sided, lumpy, open over the top, with flaps
    of the arch's liner standing off them, and the chopper's were a slice down the middle, the rest left on its frame
    not turning (Blender check, 14 Dec 2026; the owner, 14 Dec 2026: "the enemy cars tyres are also too bad. Fix them
    for all the vehicles"). No truing makes such a tyre whole, so it is built: Meshy's rim stays, out to where the
    tyre's sidewall stands proud of it (read along the axle from ``out``, the wheel's outer side: the rim's face lies
    set back in the tyre, 2 cm or more), and everything past that goes, the tyre made round in its place at the
    tread's measured width: a sidewall each side swelling a little past the tread, a rounded shoulder, the tread flat
    across, in the rubber's own tone; a pair of them for duals. ``body`` (the chopper's, whose cut is narrower than its fat rear tyre, to leave
    its swing arm): its dark faces round the tread count toward the width, and those the new tyre covers go."""
    me = wheel.data
    co = [v.co for v in me.vertices]

    def ring(c):
        return (c - hub).yz.length
    polys = [list(p.vertices) for p in me.polygons]
    pts = list(co)
    if body is not None:
        # The chopper's tyre is read off its frame too: the faces round the wheel, inside its tyre.
        bv = body.data.vertices
        for p in body.data.polygons:
            if ring(p.center) < 1.03 * r and abs(p.center.x - hub.x) < 0.6 * r:
                polys.append([len(pts) + i for i in range(len(p.vertices))])
                pts += [bv[i].co for i in p.vertices]
    bvh = BVHTree.FromPolygons(pts, polys)
    far = max(out * c.x for c in pts) + 0.1
    depth = []
    for k in range(rings):
        rho = r * (k + 0.5) / rings
        d = sorted(far - out * h[0].x for h in (
            bvh.ray_cast(Vector((out * far, hub.y + rho * math.cos(t), hub.z + rho * math.sin(t))), Vector((-out, 0, 0)), 9.0)
            for t in (2 * math.pi * (a + 0.5) / steps for a in range(steps))) if h[0] is not None)
        depth.append(d[len(d) // 2] if len(d) > steps // 2 else None)
    # The sidewall's crown: the ring standing furthest out between 0.6 and 0.95 of the radius. In from it, the rings
    # within 5% of the radius of it are sidewall too; the first set back further (or open, between spokes) is rim.
    crown = [k for k in range(rings * 3 // 5, rings * 19 // 20) if depth[k] is not None]
    if not crown:
        print("  %s: no sidewall to build a tyre from" % wheel.name)
        return
    top = min(crown, key=lambda k: depth[k])
    k = top
    while k > rings * 9 // 20 and depth[k - 1] is not None and depth[k - 1] < depth[top] + 0.05 * r:
        k -= 1
    r_rim = r * k / rings
    tread = [c.x for c in co if 0.9 * r < ring(c) < 1.03 * r]
    if body is not None:
        bv = body.data.vertices
        tread += [bv[i].co.x for p in body.data.polygons if 0.9 * r < ring(p.center) < 1.03 * r
                  and abs(p.center.x - hub.x) < 0.6 * r and dark(body, p.index, color) for i in p.vertices]
    tread.sort()
    if len(tread) < 20:
        print("  %s: no tread to build a tyre from" % wheel.name)
        return
    x0, x1 = tread[len(tread) // 20], tread[-1 - len(tread) // 20]
    mid, w, h = (x0 + x1) / 2, (x1 - x0) / 2, r - r_rim

    # The rubber's tone: the darker quarter of the tyre faces that go.
    bm = bmesh.new()
    bm.from_mesh(me)
    gone = [f for f in bm.faces if ring(f.calc_center_median()) > r_rim or any(ring(v.co) > 1.02 * r for v in f.verts)]
    tone = [face_color(wheel, f.index, color) for f in gone if rubber(wheel, f.index, color)]
    rgb = [min(0.12, sorted(c[i] for c in tone)[len(tone) // 4]) for i in range(3)] if tone else (0.07, 0.07, 0.075)
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bm.to_mesh(me)
    bm.free()
    if body is not None:
        inside = [p.index for p in body.data.polygons if r_rim < ring(p.center) < 1.02 * r
                  and abs(p.center.x - mid) < 1.05 * w and dark(body, p.index, color)]
        if inside:
            bpy.data.objects.remove(split(body, inside, "Scraps"))

    # Half the section, from the bead (tucked just under the rim's edge) round the shoulder to the tread's middle:
    # (across, out from the hub), across in the tread's half-width from its middle toward ``out``.
    half = [(0.86, r_rim - 0.04 * h), (0.97, r_rim + 0.22 * h)]
    half += [(0.72 + 0.31 * math.cos(a), r_rim + 0.55 * h + 0.45 * h * math.sin(a)) for a in (0, 0.4, 0.8, 1.2, math.pi / 2)]
    half += [(0.3, r)]
    # Wider than a road tyre comes (36 cm) is a pair of duals, the RV's and the trailer's: two tyres with a gap
    # between, an eighth of the pair's width.
    pair = [(mid, w)] if 2 * w <= 0.36 else [(mid + d * 0.53125 * w, 0.46875 * w) for d in (-1, 1)]
    core = r_rim + 0.5 * h
    b = MeshBuilder()

    def spoke(a):
        t = 2 * math.pi * a / steps
        return Vector((0.0, math.cos(t), math.sin(t)))
    for m, hw in pair:
        section = [(m + out * u * hw, q) for u, q in half] + [(m - out * u * hw, q) for u, q in reversed(half)]
        grid = [[b.vert(Vector((x, hub.y, hub.z)) + spoke(a) * q) for x, q in section] for a in range(steps)]
        for a in range(steps):
            for j in range(len(section) - 1):
                quad = [grid[a][j], grid[(a + 1) % steps][j], grid[(a + 1) % steps][j + 1], grid[a][j + 1]]
                c = sum((b.verts[i] for i in quad), Vector()) / 4
                axis = Vector((m, hub.y, hub.z)) + spoke(a + 0.5) * core
                b.face(quad, expect=c - axis, color=K.rgb_hex(rgb), part=K.PART_BASE, smooth=True)
    tyre = b.to_object("Tyre")
    bpy.ops.object.select_all(action="DESELECT")
    tyre.select_set(True)
    wheel.select_set(True)
    bpy.context.view_layer.objects.active = wheel
    bpy.ops.object.join()
    print("  %s: %s built round, %.0f cm wide, rim kept to %.2f of the radius"
          % (wheel.name, "tyre" if len(pair) == 1 else "dual tyres", 200 * w, r_rim / r))


def wheel_from(wheel, hub, r, donor, d_r, side):
    """Rebuilds a wheel Meshy made less than half of from a whole one of the same car on the same side, sized to it.
    The Coronet's rear wheels, behind their fender skirts, were a wedge of the bottom third with no hub (Blender check,
    14 Dec 2026): no turn of it makes a wheel. A 1949 cruiser wears the same whitewalls and hubcaps all round, so each
    takes its front wheel's, scaled to its own tyre's radius and squeezed across to the width it was cut at, so it stays
    inside the skirt. ``donor`` is already placed on its hub (its mesh about its own origin), of radius ``d_r``."""
    xs = [side * v.co.x for v in wheel.data.vertices]
    lo, hi = min(xs), max(xs)
    dx = [side * v.co.x for v in donor.data.vertices]
    d_lo, d_hi = min(dx), max(dx)
    me = donor.data.copy()
    k = r / d_r
    for v in me.vertices:
        u = (side * v.co.x - d_lo) / max(d_hi - d_lo, 1e-6)
        v.co = Vector((side * (lo + u * (hi - lo)), hub.y + v.co.y * k, hub.z + v.co.z * k))
    old = wheel.data
    wheel.data = me
    me.name = wheel.name
    bpy.data.meshes.remove(old)


def give_back(wheel, body, hub, r):
    """Hands back to the body what a wheel's cut took out at the tyre's edge (past 0.75 of its radius) beyond the
    tyre's width (a fifth of it past either side of its tread). The cut reaches well out past the tyre for a hubcap,
    and in past it for the last of the inner sidewall; out at the edge that took the fender's lower lip and bits of
    the chassis. Turning with the wheel, the Coronet's stood as a thin dark arc under its tyre, and truing the tyre
    round (true_round) to its outline pushed the tread in under them (Blender check, 14 Dec 2026; the owner,
    14 Dec 2026: "Still the back tyres of Buick ... are bad"). The Stallion's took up to 29 such faces a wheel."""
    co = [v.co for v in wheel.data.vertices]
    xs = sorted(c.x for c in co if (c - hub).yz.length > 0.92 * r)
    if len(xs) < 20:
        return
    x0, x1 = xs[len(xs) // 20], xs[-1 - len(xs) // 20]
    m = 0.2 * (x1 - x0)
    ids = [p.index for p in wheel.data.polygons
           if (p.center - hub).yz.length > 0.75 * r and not x0 - m <= p.center.x <= x1 + m]
    if not ids:
        return
    stray = split(wheel, ids, "Stray")
    bpy.ops.object.select_all(action="DESELECT")
    stray.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    print("  %s: %d faces past the tyre's width handed back to the body" % (wheel.name, len(ids)))


def split_caliper(wheel, nm, hub, caliper, color):
    """Splits the brake caliper off a wheel as ``Caliper.<corner>``: the faces whose colour passes ``caliper``."""
    me = wheel.data
    uv = me.uv_layers["UVMap"].data
    hgt, wid = color.shape[:2]
    ids = []
    for p in me.polygons:
        u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
        v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
        px = color[min(hgt - 1, int(v % 1.0 * hgt)), min(wid - 1, int(u % 1.0 * wid))]
        if caliper(px[0], px[1], px[2]):
            ids.append(p.index)
    if ids:
        set_origin(split(wheel, ids, "Caliper." + nm.split(".")[1]), hub)


def face_color(obj, face, color):
    p = obj.data.polygons[face]
    uv = obj.data.uv_layers["UVMap"].data
    u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
    v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
    hgt, wid = color.shape[:2]
    return color[min(hgt - 1, int(v % 1.0 * hgt)), min(wid - 1, int(u % 1.0 * wid))][:3]


def dark(obj, face, color):
    """Whether a face's colour could be a tyre's: dark, and not a strong colour (measured on every car's tyres and
    arch lips: rubber reads 0.1 to 0.3 bright, the lips' paint and chrome brighter or coloured)."""
    c = face_color(obj, face, color)
    hi = max(c)
    return hi < 0.36 and not (hi > 0.25 and (hi - min(c)) / hi > 0.35)


def ease_lip(obj, hub, r, x0, x1):
    """Moves the body's vertices inside the tyre's circle (and 2% round it) out to just clear of it, between x0 and x1
    across the car: the lip faces a cut wheel left behind must not cut into the turning tyre."""
    lo, hi = min(x0, x1), max(x0, x1)
    for v in obj.data.vertices:
        if not lo <= v.co.x <= hi:
            continue
        dy, dz = v.co.y - hub.y, v.co.z - hub.z
        q = math.hypot(dy, dz)
        if 0.5 * r < q < 1.02 * r:
            v.co.y = hub.y + dy / q * 1.02 * r
            v.co.z = hub.z + dz / q * 1.02 * r


def rubber(obj, face, color):
    """Whether a face's colour (read under its middle) is a tyre's: dark and grey."""
    r, g, b = face_color(obj, face, color)
    return max(r, g, b) < 0.22 and max(r, g, b) - min(r, g, b) < 0.07


def tyre_faces(obj, sel, near, hub, r, color):
    """The faces a wheel is cut from: ``sel`` (those inside its tyre's cylinder) less the fender's lip hugging the
    tyre, and with the tread standing proud of the cut (dark rubber among ``near``, the faces round it, joined to it
    and facing away from the axle: the arch's dark roof over the tyre faces in at it, and taken with the wheel it
    turned down to the road as a black flap; Unity check, 3 Dec 2026).
    Out at the tyre's edge (past 0.9 of its radius) a face is the tyre's if it is dark (``dark``), or grey and faces
    away from the axle; the lip is painted, or faces in at the tyre. Cut away with the wheel, the lip's triangles left
    a jagged sawtooth over it (the owner, 2 Dec 2026, of every car). The test was once dark alone, and the
    Thoroughbred's lighter grey tread (0.36 to 0.55 bright) stayed on the body, as did the tread Meshy built past the
    cut (its tyres bulge round the top): holes in the turning tyre and still shards of tread under the car, seen
    as jagged black fragments under its rear corners (Unity check, 3 Dec 2026)."""
    me = obj.data
    mid = [Vector((0.0, p.center.y - hub.y, p.center.z - hub.z)) for p in me.polygons]

    def out(i):
        return me.polygons[i].normal.dot(mid[i].normalized()) > 0.3

    def own(i):
        if mid[i].length <= 0.9 * r or dark(obj, i, color):
            return True
        c = face_color(obj, i, color)
        return max(c) - min(c) < 0.15 * max(c) + 0.01 and out(i)

    keep = {i for i in sel if own(i)}
    # Faces meet where they share an edge's two corners (by place: Meshy's mesh is split at its texture's seams).
    corner = [tuple(round(c, 5) for c in v.co) for v in me.vertices]
    edges = {}
    for p in me.polygons:
        for a, b in p.edge_keys:
            edges.setdefault(frozenset((corner[a], corner[b])), []).append(p.index)
    grow = {i for i in near if i not in keep and rubber(obj, i, color) and out(i)}
    front = keep
    while front:
        front = {j for i in front for a, b in me.polygons[i].edge_keys
                 for j in edges[frozenset((corner[a], corner[b]))] if j in grow and j not in keep}
        keep |= front
    # Nor the arch's roof where it lies over the tread inside the cut: a face looking in at the axle with the tyre's
    # own tread just under it (within an eighth of the radius) is a layer of the arch, and stays with it. Taken with
    # the wheel it turned as a dark cap over the tread (the Stratos's covered a third of its rear tyres; Blender
    # check, 3 Dec 2026).
    tread = [i for i in keep if out(i)]
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [me.polygons[i].vertices for i in tread])

    def roof(i):
        d = -mid[i].normalized()
        return (mid[i].length > 0.9 * r and me.polygons[i].normal.dot(d) > 0.3
                and bvh.ray_cast(me.polygons[i].center + d * 0.002, d, 0.12 * r)[0] is not None)
    return sorted(i for i in keep if not roof(i))


def lamps(head, tail, front_y, rear_y, bvh, color, surface, paint, bright=0.45):
    """A vehicle's lamps. ``head`` and ``tail`` are (boxes, drawn): boxes as lamp_mask takes them, drawn as glow does.
    Each kind's lenses are marked in the mask returned (None if none were), which the surface map's red channel takes
    to the game (save_maps), and the empty ``Light.Head`` or ``Light.Tail`` is set at their middle. Where a kind's
    lenses can't be found, or the model has no surface map to carry them, they are drawn over as flat discs and boxes
    instead (glow). ``paint``: the body's paint as repaint measured it (Lab), or None: no lens is the paint's colour.
    The Volta's white paint is as white as a headlamp's lens, and lit with its LED strip, 3 cm below it behind a dark
    rim (Blender check, 4 Dec 2026); its strip is whiter still (0.99 to the paint's 0.82). ``bright``: how bright a
    headlamp's lens is at least (white_lens)."""
    lenses = np.zeros(color.shape[:2], bool)
    heads_lens = lambda c: white_lens(c, bright)
    for name, (boxes, drawn), facing, end_y, test in (("Light.Head", head, -1, front_y, heads_lens),
                                                      ("Light.Tail", tail, 1, rear_y, red_lens)):
        if not drawn:
            continue
        found = np.zeros_like(lenses)
        if paint is not None:
            test = (lambda t: lambda c: t(c) & (np.linalg.norm(RP._lab(c) - paint, axis=-1) >= 8))(test)
        counts = lamp_mask(found, boxes, facing, end_y, bvh, color, test) if surface is not None else [0]
        print("  %s: lens texels per lamp %s" % (name, counts))
        if min(counts) < 40:
            glow(name, drawn, "head" if facing < 0 else "tail")
        else:
            lenses |= found
            K.add_empty(name, tuple(sum((c for c, _, _ in boxes), Vector()) / len(boxes)))
    return finish_mask(lenses) if lenses.any() else None


def lamp_mask(mask, boxes, facing, end_y, bvh, color, test):
    """Marks a vehicle's lamp lenses in ``mask`` (True on a lens; the colour map's size, rows from the bottom as Blender
    keeps them), each grown from its box ((centre, half width, half height) across the car): the texels of the body's,
    hood's or bumper's faces facing out of the front (``facing`` -1) or back (+1) at the lamp's surface whose colour
    passes ``test`` (white_lens, red_lens), those in the box and those joined to them, texel by texel, up to half as far
    again round it. A box as wide as it is high is a round lamp's: its lens grows from the middle three quarters of the
    circle out to the circle and no further. ComicToon lights those texels with their own colour and no others. Returns
    how many texels each box gave.

    Texel by texel: Meshy's big triangles don't follow a lens's painted outline. Lighting whole faces (Light.Head and
    Light.Tail split off the body) lit dark wedges across the raider's lenses and a strip above them, the tow rig's
    rusty and cream bezels, the bike's lens as a ragged blob over half of it, only the middle of the Stratos's LED strip
    and the Titan 18's tail lamps as half-lit triangles under a band of every colour (Unity check, 3 Dec 2026; owner,
    3 Dec 2026: "the raider's, tow rig's and bike's headlamps and the tow rig's tail lamps are still drawn as flat
    lamps"). Before that, flat discs and boxes were drawn over the lamps.

    Grown from the box: a box is measured by eye and a lens's outline is painted, so the box alone cut lenses short
    where they ran past it (the bike's headlamp, 3 cm off its middle; the Stratos's tail bars, which sit just under
    theirs, and its slanting LED strips; the Titan 18's tail lamps) and took in flecks of white on the raider's bezels
    and of rust on its wings, the colour of a lens but not joined to one (Blender checks, 3 Dec 2026).

    Where: within 35 cm of the vehicle's end, or at the lamp's own surface, found by casting at it from outside
    (lamp_depth). The end alone missed every lamp set back behind something standing out further: the raider's
    headlamps sit 42 to 47 cm behind its spiked plough, the tow rig's a metre behind its plough and its tail lamps 56 cm
    in front of its boom's end, the chopper's 70 cm behind its front tyre. The surface alone missed lamps that wrap
    round a corner, the Volta's red ends to its tail-light bar, 16 to 34 cm deeper than the bar (Blender checks,
    3 Dec 2026). Or else the first thing seen looking straight at it from that end (in_view): the Stratos's LED strips
    wrap 43 cm back round its nose's corners, and their outer tips, more than 15 cm deeper than the lamp's middle and
    half a metre from the nose, stayed dark (Unity check, 3 Dec 2026; Blender check, 4 Dec 2026).

    A round lamp keeps to its circle: the corners round the bike's headlamp are its chrome shell, as bright and white
    as the lens, and grown past it the raider's lenses ran out over the pale bezels framing them; grown from the whole
    circle they took the flecks of white on those bezels inside it (Blender checks, 3 Dec 2026)."""
    hgt, wid = mask.shape
    depths = [lamp_depth(bvh, c, hw, hh, facing) for c, hw, hh in boxes]
    found = [[] for _ in boxes]               # per box: (ys, xs, in the box) of the lens-coloured texels round it

    def facing_a_lamp(corners, normal, uv):
        lo, hi = corners.min(0), corners.max(0)
        return normal.y * facing > 0.3 and any(lo[0] <= c.x + 1.5 * hw and hi[0] >= c.x - 1.5 * hw
                                               and lo[2] <= c.z + 1.5 * hh and hi[2] >= c.z - 1.5 * hh
                                               for c, hw, hh in boxes)
    for obj in filter(None, map(bpy.data.objects.get, ("Body", "Bumper.F", "Hood"))):
        for corners, xs, ys, w in texels(obj, wid, hgt, facing_a_lamp):
            p = w @ corners                     # each texel's point on the vehicle
            lens = test(color[ys, xs, :3])
            for (c, hw, hh), d, out in zip(boxes, depths, found):
                dx, dz = p[:, 0] - c.x, p[:, 2] - c.z
                if hw == hh:
                    r = dx * dx + dz * dz
                    inside, near = r <= 0.5625 * hw * hw, r <= hw * hw
                else:
                    inside = (np.abs(dx) <= hw) & (np.abs(dz) <= hh)
                    near = (np.abs(dx) <= 1.5 * hw) & (np.abs(dz) <= 1.5 * hh)
                at = np.abs(p[:, 1] - end_y) < 0.35
                if d is not None:
                    at |= np.abs(p[:, 1] - d) < min(0.15, max(0.05, hw, hh))
                ask = near & lens & ~at
                at[ask] = [in_view(bvh, q, facing) for q in p[ask]]
                keep = near & at & lens
                if keep.any():
                    out.append((ys[keep], xs[keep], inside[keep]))
    counts = []
    for out in found:
        if not out:
            counts.append(0)
            continue
        ys, xs, seed = (np.concatenate(a) for a in zip(*out))
        lit = joined(ys, xs, seed)
        mask[ys[lit], xs[lit]] = True
        counts.append(int(lit.sum()))
    return counts


def joined(ys, xs, seed):
    """Which of the texels (ys, xs) join one marked ``seed`` through texels next to each other, corners too."""
    at = {}
    for i, key in enumerate(zip(ys.tolist(), xs.tolist())):
        at.setdefault(key, []).append(i)
    lit = seed.copy()
    todo = [key for key, ids in at.items() if lit[ids].any()]
    seen = set(todo)
    while todo:
        y, x = todo.pop()
        lit[at[(y, x)]] = True
        for key in ((y + dy, x + dx) for dy in (-1, 0, 1) for dx in (-1, 0, 1)):
            if key in at and key not in seen:
                seen.add(key)
                todo.append(key)
    return lit


def texels(obj, wid, hgt, keep):
    """The texels (centres) of a ``wid`` by ``hgt`` map that each triangle of ``obj`` covers, for the triangles ``keep``
    (corners in world space, normal, corners on the map in texels) takes: (corners, xs, ys, weights), each texel's
    point on the triangle being weights @ corners."""
    me = obj.data
    me.calc_loop_triangles()
    mw = obj.matrix_world
    co = np.array([mw @ v.co for v in me.vertices])
    uv = np.empty(len(me.loops) * 2)
    me.uv_layers["UVMap"].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2) * (wid, hgt) - 0.5
    turn = mw.to_3x3()
    for t in me.loop_triangles:
        corners, a, b, c = co[list(t.vertices)], *uv[list(t.loops)]
        if not keep(corners, (turn @ t.normal).normalized(), (a, b, c)):
            continue
        lo = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)), 0).astype(int)
        hi = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)), (wid - 1, hgt - 1)).astype(int)
        e, f = b - a, c - a
        den = e[0] * f[1] - f[0] * e[1]
        if (hi < lo).any() or abs(den) < 1e-9:
            continue
        xs, ys = (g.ravel() for g in np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)))
        px, py = xs - a[0], ys - a[1]
        wb, wc = (px * f[1] - f[0] * py) / den, (e[0] * py - px * e[1]) / den
        w = np.stack([1.0 - wb - wc, wb, wc], 1)
        on = (w >= -1e-6).all(1)
        if on.any():
            yield corners, xs[on], ys[on], w[on]


def finish_mask(lenses):
    """The lenses' mask (lamp_mask) made ready for the map: no lone texels (a glint of chrome or a scratch the colour of
    a lens: owner, no single-pixel specks), no pinholes, and grown two texels into the map's gaps between its pieces, so
    a lens cut by a seam doesn't fade to a dark line along it where the map is filtered."""
    def grow(m, r=1):
        out = m.copy()
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                out |= np.roll(m, (dy, dx), (0, 1))
        return out

    def shrink(m, r=1):
        return ~grow(~m, r)
    m = shrink(grow(grow(shrink(lenses))))
    hgt, wid = m.shape
    near, covered = grow(m, 3), np.zeros_like(m)

    def by_a_lens(corners, normal, uv):
        lo = np.maximum(np.floor(np.min(uv, 0)), 0).astype(int)
        hi = np.ceil(np.max(uv, 0)).astype(int)
        return near[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1].any()
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and "UVMap" in obj.data.uv_layers:
            for _, xs, ys, _ in texels(obj, wid, hgt, by_a_lens):
                covered[ys, xs] = True
    return m | (grow(m, 2) & ~covered)


def white_lens(c, bright=0.45):
    """A headlamp's lens (colours, any shape by 3): at least ``bright``, and white, chrome or a warm halogen, not paint.
    Bright alone took the Stratos's yellow paint over its LED strip for lens (Blender check, 3 Dec 2026)."""
    hi, lo = c.max(-1), c.min(-1)
    return (hi > bright) & (hi - lo < 0.45 * hi)


def in_view(bvh, p, facing):
    """Whether the point ``p`` on the vehicle is the first thing seen looking straight along the vehicle at it, from
    the front (``facing`` -1) or the back (+1)."""
    hit = bvh.ray_cast(Vector((p[0], facing * 50.0, p[2])), Vector((0, -facing, 0)), 100.0)[0]
    return hit is not None and abs(hit.y - p[1]) < 0.02


def red_lens(c):
    """A tail lamp's lens: red, strong enough to tell from rust and paint, and no more than 15 degrees of hue toward
    orange or magenta. Red half again its green and blue alone took orange rust on the raider's wings for lens (Blender
    check, 3 Dec 2026)."""
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    span = r - np.minimum(g, b)
    return (r > 0.3) & (span > 0.4 * r) & (np.abs(g - b) < 0.25 * span)


def lamp_depth(bvh, c, hw, hh, facing):
    """Where a lamp's face lies along the vehicle: the middle of five casts in from outside, at its centre and halfway
    to each edge (one ray could pass a lamp's rim, or meet a plough's top bar or a bumper before it). None if all
    miss."""
    ys = []
    for dx, dz in ((0, 0), (hw / 2, 0), (-hw / 2, 0), (0, hh / 2), (0, -hh / 2)):
        hit = bvh.ray_cast(Vector((c.x + dx, facing * 50.0, c.z + dz)), Vector((0, -facing, 0)), 100.0)[0]
        if hit is not None:
            ys.append(hit.y)
    return sorted(ys)[len(ys) // 2] if ys else None


def close_arches(body, made):
    """Closes each arch a cut wheel leaves open (``made``: hub, radius, width, side) with a dark liner (well) joined
    into the body, so nothing shows through to the car's insides or the far side."""
    bpy.context.view_layer.update()
    bvh = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    liners = MeshBuilder()
    for hub, r, w, side in made:
        well(liners, bvh, hub, r, w, side)
    if liners.faces:
        lin = liners.to_object("Wells")
        bpy.ops.object.select_all(action="DESELECT")
        lin.select_set(True)
        body.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.join()


WELL = "#121214"      # the inside of an arch


def well(b, bvh, hub, r, w, side):
    """The arch over a wheel, closed, so nothing shows through to the car's insides, the far side or the sky: a liner
    just inside the arch the cut left open, sealed round to the body. Found by casting from the hub every 5 degrees
    round the top, from level with the hub ahead of the wheel to level behind it. The liner grows out from the top
    while the arch is near (within 1.6 tyre radii, and no step out of a smooth curve), bridging a short gap (a hole in
    the arch top showed the sky above the Stratos's rear wheel); where the arch ends, it ends. Following each cast to
    whatever it met, it hung out under trucks and lifted arches as black flaps (2 Dec 2026).

    None of it comes lower than the floor: under the hub, or, ahead of the hub and behind it, the car's underside just
    past the wheel on that side where that is higher. Under the lifted Ridgeback the seal's walls hung in the open
    below the body, and under the trailer the liner ran on along the axle frame to hub height, as black slabs
    (2 Dec 2026)."""
    hub = Vector(hub)
    x_in = hub.x - side * (w / 2 + 0.03)
    x_out = hub.x + side * (w / 2 - 0.01)
    # Out under the fender to its edge: a fender standing wider than the tyre showed the sky through the gap between
    # the two, seen from low behind the wheel (the Kestrel's, 2 Dec 2026). Out a centimetre at a time while the
    # fender is still overhead, so it never reaches out past the car's side.
    for _ in range(15):
        x = x_out + side * 0.01
        if bvh.ray_cast(Vector((x, hub.y, hub.z)), Vector((0, 0, 1)), r * 1.6)[0] is None:
            break
        x_out = x
    z0 = hub.z - r * 0.2

    def underside(y):
        """The bottom of the car over the tyre's line at y, from the ground up (nothing overhead: open, so no floor)."""
        h = bvh.ray_cast(Vector((hub.x, y, hub.z - r)), Vector((0, 0, 1)), r * 3)
        return h[0].z if h[0] is not None else hub.z + r * 2

    ahead, behind = (max(z0, underside(hub.y + s * r * 1.4)) for s in (-1, 1))

    def floor(y):
        return ahead if y < hub.y else behind

    dirs = [Vector((0, -math.cos(math.radians(i * 5)), math.sin(math.radians(i * 5)))) for i in range(37)]
    q = []
    for d in dirs:
        hits = [bvh.ray_cast(Vector((x, hub.y, hub.z)), d, r * 1.6)
                for x in (x_in, hub.x, hub.x + side * (w / 2 - 0.01), x_out)]
        dist = [h[3] for h in hits if h[0] is not None]
        q.append(max(min(dist) - 0.012, r * 1.04) if dist else None)

    def above(i):
        p = hub + dirs[i] * q[i]
        return p.z >= floor(p.y)

    near = [i for i, v in enumerate(q) if v is not None and abs(i - 18) <= 6 and above(i)]
    if not near:
        return
    top = min(near, key=lambda i: abs(i - 18))

    def walk(i, step):
        """Out from i while a hit up to 4 casts on is close to this one, above the floor; the casts between, missed or
        through a hole to something further (one through the Kestrel's front fender ended its liner a third of the
        way down the back of the arch; 2 Dec 2026), are bridged."""
        while True:
            for gap in (1, 2, 3, 4):
                j = i + step * gap
                if not 0 <= j <= 36:
                    return i
                if q[j] is not None and abs(q[j] - q[i]) <= 0.15 * r * gap and above(j):
                    for k in range(1, gap):
                        q[i + step * k] = q[i] + (q[j] - q[i]) * k / gap
                    i = j
                    break
            else:
                return i
    i0, i1 = walk(top, -1), walk(top, 1)
    if i0 == i1:
        return
    run = list(range(i0, i1 + 1))
    qs = [min(q[j] for j in (i - 1, i, i + 1) if i0 <= j <= i1) for i in run]    # inside the nearest, no facets
    pts = [(dirs[i], v) for i, v in zip(run, qs)]
    # Its outboard edge at x_out, or just inside the body's skin where that comes nearer: the Coronet's skirts curve
    # in over the front of the wheel, and the liner's edge showed through them as a dark crack (Unity check,
    # 2 Dec 2026).
    x_face = hub.x + side * (w / 2 - 0.01)
    edge = []
    for d, qq in pts:
        h = bvh.ray_cast(Vector((x_face, hub.y, hub.z)) + d * qq, Vector((side, 0, 0)), abs(x_out - x_face))
        edge.append(x_out if h[0] is None else x_face + side * max(0.0, h[3] - 0.005))
    # And at each angle only as far out as the arch it lines is there: the outermost x where a cast along d meets the
    # body (not within the tyre's radius, where only the hub's own parts are), a cast missed through a hole bridged by
    # its neighbours. Below the flare behind the Thoroughbred's rear wheel the body is narrower than the flare, and
    # the liner's end stood out past it in the open; ComicToon draws a back face dark, so it showed as black slabs
    # beside the rear quarters and the front wheels (Unity check, 3 Dec 2026).
    x_tyre = hub.x - side * w / 2

    def reach(d):
        for j in range(round(abs(x_out - x_tyre) / 0.005) + 1):
            x = x_out - side * 0.005 * j
            h = bvh.ray_cast(Vector((x, hub.y, hub.z)), d, r * 1.6)
            if h[0] is not None and h[3] > r * 0.9:
                return x
        return x_tyre
    far = [reach(d) for d, _ in pts]
    far = [max(far[max(0, k - 1):k + 2], key=lambda x: side * x) for k in range(len(far))]
    edge = [min(e, f, key=lambda x: side * x) for e, f in zip(edge, far)]
    # Inside its neighbours' too: from one pulled in to one at x_out, the face between cut out through the paint as a
    # black thorn by the whitewall at the foot of the Coronet's front arches (Unity check, 2 Dec 2026).
    edge = [min(edge[max(0, k - 1):k + 2], key=lambda x: side * x) for k in range(len(edge))]
    for (d0, q0), (d1, q1), e0, e1 in zip(pts, pts[1:], edge, edge[1:]):
        p = [Vector((x, hub.y, hub.z)) + d * qq for x, d, qq in ((x_in, d0, q0), (e0, d0, q0), (e1, d1, q1),
                                                                   (x_in, d1, q1))]
        b.poly(p, expect=-(d0 + d1), color=WELL, part=K.PART_BASE, smooth=False)
    # Sealed round the liner (from low beside the Kestrel's front wheel, June's yellow top showed in her footwell,
    # through gaps above the liner, behind the tyre and between the liner and the fender lip; Unity check,
    # 2 Dec 2026):
    # - inboard, one wall at x_in: up from the liner to the body (into a hollow shell, out to 1.6 radii where the car
    #   is overhead), and down to the floor;
    # - outboard, from the liner up to the fender's edge, 1.35 radii at most, at the outermost x where the fender is
    #   there to meet (on the Coronet's rounded fender a strip at x_out lay on the paint above the arch);
    # - and the inboard wall on a little past the liner's ends while the body is overhead.
    o_in, inboard = Vector((x_in, hub.y, hub.z)), Vector((-side, 0, 0))
    wall = [o_in + d * qq for d, qq in pts]
    roof, xs, ts = [], [], []
    for (d, qq), e in zip(pts, edge):
        # From just outside the liner, past the thin lip ease_lip leaves at 1.02 radii, to the body beyond it.
        h = bvh.ray_cast(o_in + d * (qq + 0.005), d, max(0.0, r * 1.6 - qq))
        far = o_in + d * r * 1.6
        open_far = far.z < floor(far.y) or bvh.ray_cast(far, Vector((0, 0, 1)), 3.0)[0] is None
        roof.append(o_in + d * (qq + 0.005 + h[3]) if h[0] is not None else o_in + d * qq if open_far else far)
        # Outboard, at the outermost x where the fender is there to meet, from the liner's edge in to the tyre's face:
        # where the fender tucks in at the top-rear corner of the Kestrel's front arch, a strip at the edge met nothing,
        # and June's foot showed through the gap between the liner and the fender's edge just inboard (Unity check,
        # 2 Dec 2026).
        # Only where it meets the fender's underside face on, and not where it would lie on the outside of the body
        # (the car's side close inboard of it, halfway out or at its end): on the Coronet's rounded fender it met the
        # side's paint from behind and lay on it, as black thorns out of the arch.
        xs.append(None)
        ts.append(qq)
        for j in range(round(max(0.0, side * (e - x_face)) / 0.0025) + 1):    # fine steps: 1 cm ones shaded as stripes
            o = Vector((e - side * 0.0025 * j, hub.y, hub.z))
            h = bvh.ray_cast(o + d * (qq + 0.005), d, max(0.0, r * 1.35 - qq))
            if h[0] is None or h[1].dot(d) >= 0:
                continue
            t = qq + 0.005 + h[3]
            if all(bvh.ray_cast(o + d * u, inboard, 0.12)[0] is None for u in ((qq + t) / 2, t - 0.01)):
                xs[-1], ts[-1] = o.x, t
                break
    # Where it stops, it ends in its last column's plane: closed back out to the liner's edge, the end was a slanted
    # sliver that caught the light inside the Thoroughbred's rear arch.
    xs = [x if x is not None else next((xs[j] for j in (k - 1, k + 1) if 0 <= j < len(xs) and xs[j] is not None), e)
          for k, (x, e) in enumerate(zip(xs, edge))]
    lip = [Vector((x, hub.y, hub.z)) + d * qq for x, (d, qq) in zip(xs, pts)]
    rim = [Vector((x, hub.y, hub.z)) + d * t for x, t, (d, _) in zip(xs, ts, pts)]

    def seal(p, expect):
        if ((p[2] - p[0]).cross(p[3] - p[1])).length > 2e-5:    # not a sliver where the two edges meet
            b.poly(p, expect=expect, color=WELL, part=K.PART_BASE, smooth=False)

    def down(p):
        return Vector((x_in, p.y, min(floor(p.y), p.z)))

    for k in range(len(wall) - 1):
        seal([wall[k], wall[k + 1], roof[k + 1], roof[k]], (side, 0, 0))
        seal([wall[k], down(wall[k]), down(wall[k + 1]), wall[k + 1]], (side, 0, 0))
        seal([lip[k], lip[k + 1], rim[k + 1], rim[k]], (side, 0, 0))
    for k, out in ((0, -1), (-1, 1)):
        end, y = wall[k], wall[k].y + out * r * 0.3
        if bvh.ray_cast(Vector((x_in, y, z0)), Vector((0, 0, 1)), r * 2)[0] is None:
            continue
        high = Vector((x_in, end.y, max(end.z, roof[k].z)))
        past = Vector((x_in, y, high.z))
        seal([down(high), high, past, down(past)], (side, 0, 0))
    # And each end of the well closed, as a real wheel well is: a wall across it from the inboard wall out to the body's
    # skin, from the floor up to the body overhead, at the liner's end or just past the reach of the steered tyre's
    # corner. Behind the Thoroughbred's front wheel the inboard wall stopped with the liner 40 cm behind the hub, the
    # sill's skin began at 45, and a look in past the back of the tyre, from low ahead of the car, went on between the
    # two into the cabin, onto June's yellow top (Unity check, 3 Dec 2026).
    for k, s in ((0, -1), (-1, 1)):
        y = hub.y + s * max(abs(wall[k].y - hub.y), math.hypot(r, w / 2) + 0.01)
        if bvh.ray_cast(Vector((hub.x, y, z0)), Vector((0, 0, 1)), r * 2)[0] is None:
            continue                                     # no fender over that end: the arch is open there
        lo = floor(y)
        h = bvh.ray_cast(Vector((hub.x, y, max(lo, hub.z) + 0.01)), Vector((0, 0, 1)), r * 1.6)
        hi = h[0].z if h[0] is not None else hub.z + r * 1.04
        if hi - lo < 0.02:
            continue
        rows = []
        for j in range(7):
            z = lo + (hi - lo) * j / 6
            # Out to the skin just past the end of the opening, stopping short of it, and never past the liner's own
            # edge there (cast past the war-rig's open frame, a cap stood out 4 cm beside it).
            h = bvh.ray_cast(Vector((x_in, y + s * 0.02, z)), Vector((side, 0, 0)), 0.6)
            x = min(h[0].x - side * 0.004 if h[0] is not None else x_out, edge[k], key=lambda v: side * v)
            rows.append((Vector((x_in, y, z)), Vector((x, y, z))))
        for (a0, a1), (b0, b1) in zip(rows, rows[1:]):
            seal([a0, a1, b1, b0], (0, -s, 0))


def true_round(wheel, hub, r, rim=0.6, bins=120):
    """Trues a cut Meshy wheel up into a circle of radius ``r`` about ``hub`` (axle along X). Meshy's tyre outline is
    lumpy and flat at the bottom; each vertex outside the rim (``rim`` of the radius) is moved out or in along its
    spoke so that, at every angle, the tyre's outermost point lands on the circle, the sidewall keeping its shape
    between. The rim and its texture are left as they are."""
    me = wheel.data
    r0 = r * rim
    polar = []
    outer = [r0] * bins
    for v in me.vertices:
        dy, dz = v.co.y - hub.y, v.co.z - hub.z
        rho, th = math.hypot(dy, dz), math.atan2(dz, dy)
        f = (th + math.pi) / (2 * math.pi) * bins
        polar.append((rho, th, f))
        outer[int(f) % bins] = max(outer[int(f) % bins], rho)
    # A bin with no tread vertices takes its neighbours' outline, then the outline is eased round.
    for _ in range(3):
        outer = [max(outer[i], 0.5 * (outer[i - 1] + outer[(i + 1) % bins])) for i in range(bins)]
    outer = [max(o, r * 0.85) for o in outer]
    for v, (rho, th, f) in zip(me.vertices, polar):
        if rho <= r0:
            continue
        i = int(f - 0.5) % bins
        k = (f - 0.5) % 1.0
        edge = outer[i] * (1 - k) + outer[(i + 1) % bins] * k
        new = r0 + (rho - r0) * (r - r0) / max(edge - r0, 1e-6)
        v.co.y = hub.y + new * math.cos(th)
        v.co.z = hub.z + new * math.sin(th)
    me.update()


def fill_tread(wheel, hub, r, color, lugs=False, steps=90, lanes=8):
    """Builds the tread Meshy left out. Where a fender hid the top of a tyre, Meshy made only what showed: the
    Coronet's and Stratos's front tyres were a U, open over the top, and the Thoroughbred's had no top to the inboard
    half of their tread. Spun, the open part turned into view, a hole onto the inside of the far sidewall (Blender
    check, 3 Dec 2026). Cast out from inside the tread every 4 degrees in eight lanes across it: wherever no tyre is
    met, a band of rubber (the tyre's own darker tone) is laid at that lane's tread radius, a cell further each way,
    just under the ragged edge of the tread that is there. A mud tyre takes its own lugs instead (copy_lugs)."""
    me = wheel.data
    co = [v.co for v in me.vertices]
    xs = sorted(v.x for v in co if math.hypot(v.y - hub.y, v.z - hub.z) > 0.92 * r)
    if len(xs) < 50:
        return
    x0, x1 = xs[len(xs) // 50], xs[-1 - len(xs) // 50]
    bvh = BVHTree.FromPolygons(co, [p.vertices for p in me.polygons])

    def spoke(a):
        t = 2 * math.pi * a / steps
        return Vector((0.0, math.cos(t), math.sin(t)))

    def lane(k):
        return x0 + (x1 - x0) * k / lanes
    hit = [[bvh.ray_cast(Vector((lane(k + 0.5), hub.y, hub.z)) + spoke(a + 0.5) * 0.85 * r, spoke(a + 0.5), 0.3 * r)[3]
            for a in range(steps)] for k in range(lanes)]
    # The lanes the tread crosses, out from the middle: each met at least 0.6 as often as the one inside it, at the
    # tread's radius (0.92 of the tyre's or more). Past the shoulder only the sidewall's bulge is met, part way round,
    # and a band filling the rest stood out round the tyre as a ring (the Coronet's and the RV's, Blender check,
    # 3 Dec 2026).
    count = [sum(d is not None for d in h) for h in hit]
    radius = {}
    for run in (range(lanes // 2, lanes), range(lanes // 2 - 1, -1, -1)):
        last = None
        for k in run:
            ds = sorted(d for d in hit[k] if d is not None)
            rk = 0.85 * r + ds[len(ds) // 2] if ds else 0.0
            if len(ds) < 0.15 * steps or rk < 0.92 * r or (last is not None and len(ds) < 0.6 * count[last]):
                break
            radius[k], last = 0.99 * rk, k
    holes = {(a % steps, k) for k in radius for a0 in range(steps) if hit[k][a0] is None for a in (a0 - 1, a0, a0 + 1)}
    if not holes or lugs and copy_lugs(wheel, hub, holes, hit, steps, lambda x: int((x - x0) / (x1 - x0) * lanes)):
        return
    edge = {k: radius.get(k - 1, radius[k]) * 0.5 + radius[k] * 0.5 for k in radius}
    edge.update({k + 1: radius.get(k + 1, radius[k]) * 0.5 + radius[k] * 0.5 for k in radius})
    rgb = (0.07, 0.07, 0.075)
    if color is not None:
        tread = [face_color(wheel, p.index, color) for p in me.polygons
                 if (p.center - hub).yz.length > 0.92 * r and rubber(wheel, p.index, color)]
        if tread:
            rgb = [sorted(c[i] for c in tread)[len(tread) // 4] for i in range(3)]
    b = MeshBuilder()
    for a, k in holes:
        p = [Vector((lane(kk), hub.y, hub.z)) + spoke(aa) * edge[kk]
             for aa, kk in ((a, k), (a + 1, k), (a + 1, k + 1), (a, k + 1))]
        b.poly(p, expect=spoke(a + 0.5), color=K.rgb_hex(rgb), part=K.PART_BASE, smooth=True)
    patch = b.to_object("Tread")
    bpy.ops.object.select_all(action="DESELECT")
    patch.select_set(True)
    wheel.select_set(True)
    bpy.context.view_layer.objects.active = wheel
    bpy.ops.object.join()


def copy_lugs(wheel, hub, holes, hit, steps, lane_of):
    """Fills a mud tyre's holes with its own lugs: the tread faces of the stretch that lines up best with the hole's
    edges (the depths cast round them match, so the lugs run on across the join), turned round into it. The tow rig's
    front tyres had a hole over the top where the fender hid them, and a band of plain rubber there would read as a
    bald patch among the lugs (Blender check, 3 Dec 2026). False when no stretch of whole tread is free to copy."""
    span = {a for a, _ in holes}
    ring = {(a + d) % steps for a in span for d in range(-5, 6)} - span
    lanes = {k for _, k in holes}
    best = None
    for j in range(1, steps):
        if any(hit[k][(a + j) % steps] is None for a, k in holes):
            continue
        pairs = [(hit[k][a], hit[k][(a + j) % steps]) for a in ring for k in lanes]
        pairs = [(p, q) for p, q in pairs if p is not None and q is not None]
        err = sum((p - q) ** 2 for p, q in pairs) / max(1, len(pairs))
        if best is None or err < best[0]:
            best = (err, j)
    if best is None:
        return False
    j = best[1]
    bm = bmesh.new()
    bm.from_mesh(wheel.data)

    def cell(f):
        c = f.calc_center_median() - hub
        return int((math.atan2(c.z, c.y) % (2 * math.pi)) / (2 * math.pi) * steps) % steps, lane_of(c.x + hub.x)
    r_tread = max((v.co - hub).yz.length for v in bm.verts)
    # A step wider each way than the hole, so the copy overlaps the ragged edge round it (a thin seam showed).
    wide = {((a + d) % steps, k) for a, k in holes for d in (-1, 0, 1)}
    pick = [f for f in bm.faces if (f.calc_center_median() - hub).yz.length > 0.8 * r_tread
            and ((cell(f)[0] - j) % steps, cell(f)[1]) in wide]
    dup = bmesh.ops.duplicate(bm, geom=pick)
    bmesh.ops.rotate(bm, verts=[g for g in dup["geom"] if isinstance(g, bmesh.types.BMVert)], cent=hub,
                     matrix=Matrix.Rotation(-2 * math.pi * j / steps, 3, "X"))
    bm.to_mesh(wheel.data)
    bm.free()
    return True


def fit_wheel(points, hub_x, side, ground):
    """Fits a circle to the tyre's outer sidewall near ``hub_x`` (Meshy space, length along X)."""
    best = None
    slab = [p for p in points if side * p.y > 0.29 * SPAN and abs(p.x - hub_x) < 0.2 * SPAN and p.z < ground + 0.33 * SPAN]
    for i in range(50):
        r = (0.08 + i * 0.002) * SPAN
        for j in range(11):
            cx = hub_x + (-0.02 + j * 0.004) * SPAN
            cz = ground + r
            n = sum(1 for p in slab if abs(math.hypot(p.x - cx, p.z - cz) - r) < 0.004 * SPAN)
            if best is None or n > best[0]:
                best = (n, r, cx)
    return best[1], best[2]


SPAN = 1.0  # Meshy's car is about 1.9 units long; the fit's distances scale with it


def faces_where(obj, test):
    me = obj.data
    out = []
    for p in me.polygons:
        if test(p.center, p.normal):
            out.append(p.index)
    return out


def split(obj, face_ids, name):
    """Moves the faces into a new object ``name`` (same mesh data layers)."""
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.selected_objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    me = obj.data
    sel = set(face_ids)
    for p in me.polygons:
        p.select = p.index in sel
    for e in me.edges:
        e.select = False
    for v in me.vertices:
        v.select = False
    for p in me.polygons:
        if p.select:
            for vi in p.vertices:
                me.vertices[vi].select = True
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_mode(type="FACE")
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    new = [o for o in bpy.context.selected_objects if o != obj][0]
    new.name = name
    new.data.name = name
    return new


def set_origin(obj, origin):
    obj.data.transform(Matrix.Translation(-Vector(origin)))
    obj.location = Vector(origin)


def level_cut(obj, z, zone):
    """Cuts the faces ``zone`` takes (a face test, as faces_where's) along the level ``z``, so a part split off below
    it comes away along a straight line, not along its triangles' edges. The grader's blade, cut by face middles out
    of the circle it hangs from, left the circle's walls under the drawbar as a crown of dark shards when it swung out
    (Unity check, 3 Dec 2026)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    faces = [f for f in bm.faces if zone(f.calc_center_median(), f.normal)]
    edges = list({e for f in faces for e in f.edges})
    verts = list({v for f in faces for v in f.verts})
    bmesh.ops.bisect_plane(bm, geom=verts + edges + faces, plane_co=(0, 0, z), plane_no=(0, 0, 1))
    bm.to_mesh(obj.data)
    bm.free()


def top_block(obj, color, near, side=41):
    """The square of the map (``color``, rows from the bottom as Blender keeps them) ``side`` texels across, laid only
    on faces of ``obj`` facing up within half a metre of ``near``, two texels in from their edges so nothing else
    bleeds in, whose colours vary least: the cleanest paint there. Stretched over a plate, a block with a rust patch
    in it showed the patch as a blur a foot across (the grader's, Blender check, 4 Dec 2026). Returns its first
    column and row (from the top, as texel_map counts them) and its side, in texels."""
    hgt, wid = color.shape[:2]
    P, N, _, cov = RP.texel_map(obj, wid, hgt)
    d = cv2.distanceTransform((cov & (N[..., 2] > 0.9)).astype(np.uint8), cv2.DIST_C, 3)
    lum = np.ascontiguousarray(color[::-1, :, :3] @ np.float32([0.299, 0.587, 0.114]))
    mean = cv2.blur(lum, (side, side))
    spread = cv2.blur(lum * lum, (side, side)) - mean * mean
    spread[(d < side // 2 + 3) | (np.linalg.norm(P - np.float32(near), axis=-1) > 0.5)] = np.inf
    r, c = np.unravel_index(np.argmin(spread), spread.shape)
    assert np.isfinite(spread[r, c]), "no top %d texels square near %s" % (side, tuple(near))
    return c - side // 2, r - side // 2, side


def close_level(obj, z, up, color, skin=None):
    """Closes what a level cut leaves open in ``obj`` along ``z`` with one flat plate over the cut's outline (its
    convex hull), facing up (the part below the cut) or down (the body above), so nothing shows through to the inside
    (which ComicToon draws near black). Meshy's walls are open sheets, so the cut leaves open chains, not loops to fill
    (the grader's circle: 12 chains; Blender check, 4 Dec 2026). Returns the plate's corner count.

    The plate is laid over ``skin``, a square of the map (top_block: column, row, side), from above, so it wears that
    painted steel with its grain and bumps; or, without one, the middle shade of the walls it meets, on one texel, where
    ComicToon's normal map has no frame and leaves it flat (ComicLight's OLD_NormalFromMap). The grader's blade, slid
    out from under the drawbar, showed its plate on one texel as a flat umber panel, darker than the beam above it and
    nearly black in page 5's dusk, where a top takes a fifth of the low sun a side does: it read as a hole, not steel
    (Unity check, 4 Dec 2026)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    rim = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - z) < 1e-4 for v in e.verts)]
    pts = list({v.co.to_2d().freeze() for e in rim for v in e.verts})
    hull = [pts[i] for i in mathutils.geometry.convex_hull_2d(pts)] if len(pts) > 2 else []
    if hull:
        uv = bm.loops.layers.uv["UVMap"]
        hgt, wid = color.shape[:2]
        if skin is None:
            wall = [lp[uv].uv.copy() for e in rim for f in e.link_faces for lp in f.loops]
            mid = sorted(wall, key=lambda t: color[min(hgt - 1, int(t.y % 1.0 * hgt)),
                                                   min(wid - 1, int(t.x % 1.0 * wid))][:3].sum())[len(wall) // 2]
            at = lambda co: mid
        else:
            c0, r0, side = skin
            x0, y0 = min(p.x for p in hull), min(p.y for p in hull)
            k = (side - 1) / max(max(p.x for p in hull) - x0, max(p.y for p in hull) - y0)    # texels a metre
            at = lambda co: ((c0 + 0.5 + (co.x - x0) * k) / wid, 1.0 - (r0 + 0.5 + (co.y - y0) * k) / hgt)
        vs = [bm.verts.new((p.x, p.y, z)) for p in hull]
        cap = bm.faces.new(vs)
        cap.normal_update()
        if (cap.normal.z > 0) != up:
            cap.normal_flip()
        part, col = bm.loops.layers.uv["UVPart"], bm.loops.layers.color["Col"]
        for f in bmesh.ops.triangulate(bm, faces=[cap])["faces"]:
            f.smooth = False
            for lp in f.loops:      # textured, as every face is (textured())
                lp[uv].uv, lp[part].uv, lp[col] = at(lp.vert.co), (0.0, 1.0), (1.0, 1.0, 1.0, 1.0)
    bm.to_mesh(obj.data)
    bm.free()
    return len(hull)


def dented_copy(obj, name, seed, amount, push=Vector((0, 0, 0)), crumple_axis=None, crumple_at=None, tilt=None):
    """A damaged twin: the same faces pushed in by smooth noise, optionally tipped and shoved."""
    me = obj.data.copy()
    me.name = name
    dup = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(dup)
    dup.location = obj.location
    thaw_normals(dup)
    rng = random.Random(seed)
    bumps = [(Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))), rng.uniform(0.18, 0.4),
              rng.uniform(0.5, 1.0)) for _ in range(7)]
    lo = Vector([min(v.co[i] for v in me.vertices) for i in range(3)])
    hi = Vector([max(v.co[i] for v in me.vertices) for i in range(3)])
    ctr, half = (lo + hi) / 2, (hi - lo) / 2
    for v in me.vertices:
        rel = Vector([(v.co[i] - ctr[i]) / max(half[i], 1e-4) for i in range(3)])
        d = 0.0
        for c, r, w in bumps:
            dist = (rel - c).length
            if dist < r * 2.5:
                d += w * math.exp(-(dist / r) ** 2)
        n = v.normal
        v.co -= n * (d * amount)
        v.co += push
        if crumple_axis is not None:
            t = max(0.0, 1.0 - abs(v.co[crumple_axis] - crumple_at) / 0.35)
            v.co.z += 0.05 * t * t
    if tilt is not None:
        axis, angle, pivot = tilt
        me.transform(Matrix.Translation(pivot) @ Matrix.Rotation(angle, 4, axis) @ Matrix.Translation(-pivot))
    return dup


def ray(bvh, origin, direction):
    hit = bvh.ray_cast(Vector(origin), Vector(direction).normalized(), 20.0)
    return hit[0]


def glow(builder_name, centres, kind):
    """
    Lamp glow: discs for round headlights, flat bars for tail lights and for light-bar headlights ("headbar", a
    size pair); atlas white, emissive part. Each entry is (centre, size, kind override or None).
    """
    b = MeshBuilder()
    for c, size, k in centres:
        if k == "strip":       # a strip on the body (corners, outward normal)
            b.poly(c, expect=size, color="#FFF2C8" if kind == "head" else "#FF3020", part=K.PART_EMISSIVE)
            continue
        k = k or kind
        if k == "head":
            b.cylinder(c, size, 0.006, "y", 16, color="#FFF2C8", part=K.PART_EMISSIVE)
        elif k == "headbar":
            b.box(c, (size[0], 0.008, size[1]), color="#FFF2C8", part=K.PART_EMISSIVE)
        else:
            b.box(c, (size[0], 0.008, size[1]), color="#FF3020", part=K.PART_EMISSIVE)
    return b.to_object(builder_name, origin=(0, 0, 0))


def import_car(name, length, display, extra):
    src = source("cars", name)
    K.reset_scene()
    bpy.ops.import_scene.gltf(filepath=src)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH":
            bpy.data.objects.remove(o)
    if len(meshes) > 1:
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.join()
    body = meshes[0]
    body.data.transform(body.matrix_world)
    body.matrix_world = Matrix.Identity(4)
    image = meshy_maps(body)

    # Meshy space: length along X, front at -X (the long low hood), Z up.
    pts = [v.co.copy() for v in body.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    global SPAN
    SPAN = (hi.x - lo.x) / 1.903
    tops = sorted(pts, key=lambda p: p.x)
    front_top = max(p.z for p in tops[: len(tops) // 6])
    rear_top = max(p.z for p in tops[-len(tops) // 6:])
    flip = front_top > rear_top + 0.05 * (hi.z - lo.z)   # the hood is the lower end; turn round if it is at +X
    if flip:
        body.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
        pts = [v.co.copy() for v in body.data.vertices]
        lo = Vector([min(p[i] for p in pts) for i in range(3)])
        hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ground = lo.z
    low = [p for p in pts if p.z < ground + 0.015 * (hi.z - lo.z)]
    fx = sum(p.x for p in low if p.x < 0) / max(1, sum(1 for p in low if p.x < 0))
    rx = sum(p.x for p in low if p.x > 0) / max(1, sum(1 for p in low if p.x > 0))
    fits = [fit_wheel(pts, hx, s, ground) for hx in (fx, rx) for s in (1, -1)]
    r_front = (fits[0][0] + fits[1][0]) / 2
    r_rear = (fits[2][0] + fits[3][0]) / 2
    hub_f = (fits[0][1] + fits[1][1]) / 2
    hub_r = (fits[2][1] + fits[3][1]) / 2

    # To the contract: front to -Y (Meshy -X -> -Y), scale to length, origin between the axles on the ground.
    s = length / (hi.x - lo.x)
    mid = (hub_f + hub_r) / 2
    M = Matrix.Scale(s, 4) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Translation((-mid, 0, -ground))
    body.data.transform(M)
    body.name = body.data.name = "Body"
    rf, rr = r_front * s, r_rear * s
    yf, yr = (hub_f - mid) * s, (hub_r - mid) * s
    decimate(body, 40000)       # all Meshy gave it (30k): the owner found it rough at 16k (2 Dec 2026)
    textured(body)
    smooth(body)
    freeze_normals(body)
    color = maps_pixels(image[0])       # Meshy's own colours, read before the repaint: the tyre and lamp tests were
    note, paint = RP.repaint(body, image, extra["paint"])               # measured on them
    print("  repaint:", note)

    pts = [v.co for v in body.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    half_w = max(abs(lo.x), abs(hi.x))
    track_x = 0.0
    tyre_pts = [p for p in pts if p.z < 0.03]
    if tyre_pts:
        track_x = sum(abs(p.x) for p in tyre_pts) / len(tyre_pts)

    # Wheels: everything inside the tyre's cylinder, out past the inner sidewall, comes away whole, trued round
    # (clean_wheel); the arches are closed behind them.
    inner = track_x - 0.17
    made = []
    for nm, sx, yc, r in (("Wheel.FL", 1, yf, rf), ("Wheel.FR", -1, yf, rf), ("Wheel.RL", 1, yr, rr), ("Wheel.RR", -1, yr, rr)):
        hub = Vector((sx * track_x, yc, r))
        ids = faces_where(body, lambda c, n, hub=hub, sx=sx, r=r: sx * c.x > inner and math.hypot(c.y - hub.y, c.z - hub.z) < r * 1.02)
        # Less the fender's lip at the tyre's edge, with the tread standing proud of the cut (tyre_faces).
        near = faces_where(body, lambda c, n, hub=hub, sx=sx, r=r: sx * c.x > inner and math.hypot(c.y - hub.y, c.z - hub.z) < r * 1.15)
        ids = tyre_faces(body, ids, near, hub, r, color)
        w = split(body, ids, nm)
        give_back(w, body, hub, r)
        ease_lip(body, hub, r, sx * inner, sx * (inner + 0.6))
        outer = max(sx * v.co.x for v in w.data.vertices)
        clean_wheel(w, nm, hub, r, color=color)
        set_origin(w, hub)
        made.append((hub, r, min(max(2 * (outer - track_x), 0.2), 0.36), sx))
    close_arches(body, made)

    # Damage swaps. Contract-space landmarks measured on this body.
    bvh_body = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    front_y, rear_y = lo.y, hi.y
    ws_base = front_y + 0.335 * (hi.y - lo.y)       # where the hood meets the windscreen (measured on the sheet car)
    hood_top = ray(bvh_body, (0, front_y + 0.6, 3), (0, 0, -1))
    hood_ids = faces_where(body, lambda c, n: front_y + 0.12 < c.y < ws_base - 0.02 and n.z > 0.55
                           and abs(c.x) < half_w * 0.86 and c.z > (hood_top.z - 0.2 if hood_top else 0.8))
    hood = split(body, hood_ids, "Hood")
    bumper_ids = faces_where(body, lambda c, n: c.y < front_y + 0.32 and c.z < (hood_top.z if hood_top else 1.0) - 0.05)
    bumper = split(body, bumper_ids, "Bumper.F")
    door_y0, door_y1 = ws_base + 0.13, ws_base + 1.39
    doors = {}
    for nm, sx in (("Door.L", 1), ("Door.R", -1)):
        ids = faces_where(body, lambda c, n, sx=sx: sx * c.x > half_w * 0.82 and sx * n.x > 0.55
                          and door_y0 < c.y < door_y1 and 0.33 < c.z < 0.97)
        doors[nm] = split(body, ids, nm)
    dented_copy(hood, "Hood.Damaged", 11, 0.07, crumple_axis=1, crumple_at=front_y + 0.45)
    dented_copy(bumper, "Bumper.F.Damaged", 12, 0.035, push=Vector((0, 0.07, -0.02)),
                tilt=(Vector((1, 0, 0)), math.radians(-5), Vector((0, front_y + 0.3, 0.3))))
    dented_copy(doors["Door.L"], "Door.L.Damaged", 13, 0.08, push=Vector((-0.02, 0, 0)))
    dented_copy(doors["Door.R"], "Door.R.Damaged", 14, 0.08, push=Vector((0.02, 0, 0)))

    # Lamp glow and attach nodes, found by casting at the whole car.
    bpy.context.view_layer.update()
    whole = [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.endswith(".Damaged")]
    bm = bmesh.new()
    for o in whole:
        tmp = bmesh.new()
        tmp.from_mesh(o.data)
        tmp.transform(o.matrix_world)
        me = bpy.data.meshes.new("tmp")
        tmp.to_mesh(me)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        tmp.free()
    bvh = BVHTree.FromBMesh(bm)
    # Lamp and exhaust spots measured on this Meshy car (its Meshy space: ground at z -0.2947, 1.903 long).
    lamp_z = (-0.005 - (-0.2947)) * s
    heads = []
    for lx in (0.095, 0.205):
        for sx in (1, -1):
            x = sx * lx * s
            hit = ray(bvh, (x, front_y - 1.0, lamp_z), (0, 1, 0))
            yy = (hit.y if hit else front_y + 0.12) - 0.004
            heads.append(((x, yy, lamp_z), 0.034 * s, None))
    tail_z = (0.03 - (-0.2947)) * s
    tails = []
    for sx in (1, -1):
        x = sx * 0.1975 * s
        hit = ray(bvh, (x, rear_y + 1.0, tail_z), (0, -1, 0))
        yy = (hit.y if hit else rear_y - 0.12) + 0.004
        tails.append(((x, yy, tail_z), (0.16 * s, 0.032 * s), None))
    lenses = lamps(([(Vector(c), r_ * 1.15, r_ * 1.15) for c, r_, _ in heads], heads),
                   ([(Vector(c), w_ * 0.6, h_ * 0.75) for c, (w_, h_), _ in tails], tails), front_y, rear_y, bvh, color,
                   image[2], paint)

    def face(y_from, z, direction):
        h = ray(bvh, (0, y_from, z), (0, direction, 0))
        return h.y if h else y_from

    grille_y = face(front_y - 1, lamp_z, 1)
    # the upgrades' points (Ram, Hood, Roof, ArmorL/R, Rear, Cabin, Windshield) are measured at export
    # (kit_lib.upgrade_fit)
    nodes = {
        "Front": (0, front_y, 0.55),
        "Attach.Grille": (0, grille_y, lamp_z),
        # Hip points: high enough that a seated character's feet (shins angled into the footwell) stay above the
        # floor, low enough that Cal's head clears the roof.
        "Attach.Seat.Driver": (0.38, ws_base + 1.0, 0.60),
        "Attach.Seat.Passenger": (-0.38, ws_base + 1.0, 0.60),
        "Attach.Headlight.L": (0.205 * s, grille_y - 0.03, lamp_z),
        "Attach.Headlight.R": (-0.205 * s, grille_y - 0.03, lamp_z),
        "Attach.Exhaust": (0.17 * s, rear_y - 0.02, (-0.135 + 0.2947) * s),
    }
    for nm, p in nodes.items():
        K.add_empty(nm, p)
    bm.free()

    for o in bpy.context.scene.objects:
        if o.type == "MESH" and o.name not in ("Light.Head", "Light.Tail"):
            smooth(o)
    tex = name + "_color"
    save_maps(image, os.path.join(K.MODELS_DIR, "cars"), name, 2048, lenses)
    e = dict(extra)
    e.update({
        "kind": "car", "wheel_radius": round(rf, 3), "wheel_radius_rear": round(rr, 3), "wheelbase": round(yr - yf, 3),
        "track": round(2 * track_x, 3), "wheels": 4, "texture": tex, "lenses": lenses is not None,
        "source": os.path.relpath(src, ROOT),
    })
    return K.export_model(name, "cars", display_name=display, extra=e, smooth=True)


# ------------------------------------------------------------------ the Rust Saints' vehicles

def fit_circle(points, hub_x, band, ground, r_guess):
    """
    Places the tyre near ``hub_x`` (Meshy space), among the points within the lateral ``band`` (|y| range). The radius
    and hub were measured by eye on a gridded render (fitting circles to Meshy's tyres latches onto rims, fenders and
    swing arms); the hub is nudged to the middle of the contact patch when that is close by, and sits its radius
    above the tyre's lowest point. Returns (radius, hub x, hub z).
    """
    lo_y, hi_y = band
    near = [p for p in points if lo_y <= abs(p.y) <= hi_y and abs(p.x - hub_x) < r_guess * 0.6]
    bottom = min(p.z for p in near)
    patch = [p.x for p in near if p.z < bottom + 0.03 * r_guess]
    cx = (min(patch) + max(patch)) / 2 if patch else hub_x
    if abs(cx - hub_x) > 0.1 * r_guess:
        cx = hub_x
    return r_guess, cx, bottom + r_guess


def true_tyre(points, cx, band, ground, r):
    """The Meshy tyre's own circle, standing on the ground: the radius and hub (x) the most tyre points lie on, from
    0.95 to 1.15 of the measured radius (a rim is smaller, an arch bigger). The radius by eye fits the contact patch;
    Meshy's tread stands up to a tenth of it further out round the top, and a cut at that radius left a ring of tyre
    standing still round the wheel."""
    near = [(p.x, p.z) for p in points if band[0] <= abs(p.y) <= band[1] + 0.02 and abs(p.x - cx) < 1.3 * r
            and p.z > ground + 0.3 * r]
    best = (0, r, cx)
    for i in range(41):
        rr = r * (0.95 + 0.005 * i)
        for j in range(-6, 7):
            x = cx + j * 0.01 * r
            n = sum(1 for px, pz in near if abs(math.hypot(px - x, pz - ground - rr) - rr) < 0.02 * rr)
            best = max(best, (n, rr, x))
    return best[1], best[2]


def import_vehicle(name, length, display, extra, cfg):
    """
    A vehicle from Meshy. Same steps as ``import_car`` (turned to face -Y, scaled to ``length``, origin between the
    axles on the ground, wheels cut at their hubs, damage swaps, lamp glow, attach nodes), but every landmark comes
    from ``cfg``, measured on the model in Meshy space (length along X, front at -X, Z up; Y across, +Y being the
    vehicle's right). Optional in ``cfg``: ``origin`` "centre" (midway along the length, for long overhangs: trucks,
    the RV, the trailer), ``parts`` cut out on their own (the tow rig's crane, tanks and winch), no ``hood`` /
    ``bumper`` / ``door`` (the trailer has none), ``head_bars`` for light-bar headlights, ``extra_nodes``
    (a hitch), and ``repaint`` False to leave its maps as Meshy painted them (the grader). A vehicle with no front
    wheels (the trailer) gets a wheelbase of 0.
    """
    src = source("cars", name)
    K.reset_scene()
    bpy.ops.import_scene.gltf(filepath=src)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH":
            bpy.data.objects.remove(o)
    if len(meshes) > 1:
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.join()
    body = meshes[0]
    body.data.transform(body.matrix_world)
    body.matrix_world = Matrix.Identity(4)
    image = meshy_maps(body)

    pts = [v.co.copy() for v in body.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ground = lo.z
    fits = {}
    for nm, hub_x, band, r_guess in cfg["wheels"]:
        fits[nm] = fit_circle(pts, hub_x, band, ground, r_guess)
        if band[0] > 0.0:           # a car's wheel (not the chopper's): the tyre's own circle, for the clean cut
            rr, cx = true_tyre(pts, fits[nm][1], band, ground, r_guess)
            fits[nm] = (rr, cx, ground + rr)
    # Both wheels of an axle share one hub height and radius; the hub sits its radius above the ground.
    front = [f for n, f in fits.items() if n.startswith("Wheel.F")]
    rear = [f for n, f in fits.items() if n.startswith("Wheel.R")]
    r_rear = sum(f[0] for f in rear) / len(rear)
    r_front = sum(f[0] for f in front) / len(front) if front else r_rear

    s = length / (hi.x - lo.x)
    if cfg.get("origin") == "centre" or not front:
        mid = (lo.x + hi.x) / 2
    else:
        mid = (sum(f[1] for f in front) / len(front) + sum(f[1] for f in rear) / len(rear)) / 2

    def C(x, y, z):
        """Meshy space to the contract's (Blender, -Y forward, +X the vehicle's left)."""
        return Vector((-y * s, (x - mid) * s, (z - ground) * s))

    def meshy(c):
        return Vector((c.y / s + mid, -c.x / s, c.z / s + ground))

    def where(test):
        """Faces whose centre (and normal) pass ``test`` in Meshy space."""
        return lambda c, n: test(meshy(c), Vector((n.y, -n.x, n.z)))

    M = Matrix.Scale(s, 4) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Translation((-mid, 0, -ground))
    body.data.transform(M)
    body.name = body.data.name = "Body"
    decimate(body, cfg["tris"])
    textured(body)
    smooth(body)
    freeze_normals(body)
    color = maps_pixels(image[0])       # Meshy's own colours (as import_car)
    paint = None
    if cfg.get("repaint", True):
        note, paint = RP.repaint(body, image, extra["paint"], cfg.get("stripes"), cfg.get("panels"))
        print("  repaint:", note)

    # Wheels: the tyre, rim and hub inside the tyre's radius, within its lateral band (so a fork, a sissy bar or an
    # exhaust passing the wheel stays put). A car's wheel comes away whole (clean_wheel) and is trued round; the arch
    # it leaves is closed (close_arches). The chopper's are cut as before.
    track = 0.0
    hubs = {}
    made = []
    scraps = []
    whole = {}      # the wheels done: name -> (object, radius, side, share there); wheel_from takes from these
    for nm, hub_x, band, r_guess in cfg["wheels"]:
        r, cx, _ = fits[nm]
        side = 0 if band[0] <= 0.0 else (1 if nm.endswith("L") or nm.endswith("L2") else -1)
        hub = C(cx, 0, ground + r)
        lat = (band[0] + band[1]) / 2 * s
        hub.x = side * lat
        track = max(track, 2 * lat if side else 0.0)
        cut = cfg.get("wheel_cut", 1.03 if side else 0.99)
        # A car's wheel comes away whole: the cut reaches a little past the tyre's band inboard for the last of it, and
        # well out past it for a hubcap or hub nut standing proud (the Coronet's, the Titan's). A fender skirt hangs
        # just outside a skirted wheel (the Coronet's rear), so there the cut stays close.
        lo_y, hi_y = (band[0] - 0.012, band[1] + (0.008 if nm in cfg.get("skirted", ()) else 0.05)) if side else band
        # Tandem axles: a wheel keeps to its own side of the gap to the next axle along.
        reach = min([abs(cx - f[1]) / 2 for o, f in fits.items() if o != nm and abs(f[1] - cx) > 0.01] + [r * 2])
        sel = faces_where(body, where(lambda m, n, cx=cx, r=r, side=side, reach=reach, lo_y=lo_y, hi_y=hi_y:
                                      lo_y <= abs(m.y) <= hi_y and (side == 0 or -side * m.y > 0)
                                      and abs(m.x - cx) < reach
                                      and math.hypot(m.x - cx, m.z - (ground + r)) < r * cut))
        lips = side and not cfg.get("lugs")
        if side and not lips:
            # A mud tyre takes a face only if all of it lies inside the cut. Long slivers of fender and mud flap whose
            # middles fell inside came away whole and stood out past the tread, spinning with it (the Ridgeback's front
            # wheels, the tow rig's rears; Blender check, 3 Dec 2026).
            h0, r0, vs = C(cx, 0, ground + r), r * s * cut, body.data.vertices
            sel = [i for i in sel if all((vs[j].co - h0).yz.length < r0 for j in body.data.polygons[i].vertices)]
        if lips:
            # The fender's lip hugging the tyre stays with the body, eased out just clear of it, and the tread standing
            # proud of the cut comes away with the wheel (tyre_faces). Not on a mud tyre, whose muddy tread is as bright.
            h0, r0 = C(cx, 0, ground + r), r * s
            near = faces_where(body, where(lambda m, n, cx=cx, r=r, side=side, reach=reach, lo_y=lo_y, hi_y=hi_y:
                                           lo_y <= abs(m.y) <= hi_y and -side * m.y > 0 and abs(m.x - cx) < reach
                                           and math.hypot(m.x - cx, m.z - (ground + r)) < r * 1.15))
            sel = tyre_faces(body, sel, near, h0, r0, color)
        w = split(body, sel, nm)
        if side:
            give_back(w, body, hub, r * s)
        if lips:
            ease_lip(body, h0, r0, side * lo_y * s, side * hi_y * s)
        # Centre the hub between the wheel's front and back edges when both came away whole (a swing arm or an
        # exhaust in the way leaves one edge short, and the measured hub stands).
        ys = [v.co.y for v in w.data.vertices]
        rm = r * s
        if ys and 0.97 * rm < hub.y - min(ys) < 1.08 * rm and 0.97 * rm < max(ys) - hub.y < 1.08 * rm:
            hub.y = (min(ys) + max(ys)) / 2
        hubs[nm] = hub.copy()
        built = cfg.get("tyres") == "built"
        if not side and built:
            clean_wheel(w, nm, hub, rm, color=color, built=True, body=body)
        if side:
            clean_wheel(w, nm, hub, rm, lugs=cfg.get("lugs", False), caliper=cfg.get("caliper"), color=color,
                        built=built, out=side)
            share = wheel_shown(w, hub, rm)
            if share < 0.5:
                d = max((o for o in whole.values() if o[2] == side and o[3] > 0.9), key=lambda o: o[3], default=None)
                if d is not None:
                    wheel_from(w, hub, rm, d[0], d[1], side)
                    print("  %s: %d%% there, rebuilt from %s (%d%%)" % (nm, share * 100, d[0].name, wheel_shown(w, hub, rm) * 100))
            whole[nm] = (w, rm, side, share)
            made.append((hub.copy(), rm, (band[1] - band[0]) * s * 1.04, side))
            # Scraps of tyre Meshy fused into the arch's lip just outside the cut: dark rubber faces left standing
            # in a jagged line over the wheel. They go, and the arch's dark liner shows clean behind.
            scraps.append(lambda m, n, cx=cx, r=r, side=side, lo_y=lo_y, hi_y=hi_y, cut=cut:
                          lo_y <= abs(m.y) <= hi_y and -side * m.y > 0
                          and r * cut <= math.hypot(m.x - cx, m.z - (ground + r)) < r * 1.15)
        set_origin(w, hub)
    scraps = [i for i in faces_where(body, where(lambda m, n: any(t(m, n) for t in scraps))) if rubber(body, i, color)]
    if scraps:
        bpy.data.objects.remove(split(body, scraps, "Scraps"))

    close_arches(body, made)

    # Moving and damageable parts (the tow rig's crane, tanks and winch; the grader's blade and ripper). A part that
    # grows out of the body (the grader's blade, out of its drawbar) is given a level and the faces where it joins:
    # it comes away cut straight along that level, and the openings on both sides are closed; the part's plate wears
    # the body's top nearest the point given with the level.
    for nm, test, pivot, *level in cfg.get("parts", []):
        if level:
            z = C(0, 0, level[0][0]).z
            level_cut(body, z, where(level[0][1]))
        part = split(body, faces_where(body, where(test)), nm)
        if level:
            skin = top_block(body, color, C(*level[0][2]))
            print("  %s: cut level, closed with plates of %d and %d corners; the first on %d texels square at (%d, %d)"
                  % (nm, close_level(part, z, True, color, skin), close_level(body, z, False, color), skin[2], *skin[:2]))
        set_origin(part, C(*pivot))

    # Damage swaps (dents scaled to a car's size: a truck's are no deeper than a car's).
    front_y = C(lo.x, 0, 0).y
    dent = min(length, 5.0) / 4.8
    if "hood" in cfg:
        hood = split(body, faces_where(body, where(cfg["hood"])), "Hood")
        bumper = split(body, faces_where(body, where(cfg["bumper"])), "Bumper.F")
        doors = {nm: split(body, faces_where(body, where(lambda m, n, sx=sx: cfg["door"](m, n) and -sx * m.y > 0)), nm)
                 for nm, sx in (("Door.L", 1), ("Door.R", -1))}
        dented_copy(hood, "Hood.Damaged", 21, 0.05 * dent)
        dented_copy(bumper, "Bumper.F.Damaged", 22, 0.03 * dent, push=Vector((0, 0.05, -0.02)),
                    tilt=(Vector((1, 0, 0)), math.radians(-5), Vector((0, front_y + 0.3, 0.3))))
        dented_copy(doors["Door.L"], "Door.L.Damaged", 23, 0.06 * dent, push=Vector((-0.02, 0, 0)))
        dented_copy(doors["Door.R"], "Door.R.Damaged", 24, 0.06 * dent, push=Vector((0.02, 0, 0)))

    # Lamp glow, found by casting at the whole vehicle from in front and behind.
    bpy.context.view_layer.update()
    bm = bmesh.new()
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.endswith(".Damaged")]:
        tmp = bmesh.new()
        tmp.from_mesh(o.data)
        tmp.transform(o.matrix_world)
        me = bpy.data.meshes.new("tmp")
        tmp.to_mesh(me)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        tmp.free()
    bvh = BVHTree.FromBMesh(bm)
    rear_y = C(hi.x, 0, 0).y

    def face_y(c, direction):
        start = Vector((c.x, front_y - 1.0 if direction > 0 else rear_y + 1.0, c.z))
        h = ray(bvh, start, (0, direction, 0))
        return h.y if h else c.y

    heads = []
    for (y, z, rad) in cfg.get("head", []):
        c = C(0, y, z)
        heads.append(((c.x, face_y(c, 1) - 0.004, c.z), rad * s, "head"))
    def bar(y, z, w, h, direction, out):
        """A light bar as a strip laid on the body's surface, found by casting at it every 4 cm across: one flat bar
        across a nose or tail that curves back stuck out past it at the ends as a white sliver, and short flat lengths
        as a comb of them (the Stratos's, 2 Dec 2026)."""
        c = C(0, y, z)
        n = max(1, round(w * s / 0.04))
        hits = []
        for k in range(n + 1):
            start = Vector((c.x + (k / n - 0.5) * w * s, front_y - 1.0 if direction > 0 else rear_y + 1.0, c.z))
            hit = bvh.ray_cast(start, Vector((0, direction, 0)), 20.0)
            if hit[0] is not None:
                nrm = hit[1] if hit[1].y * direction < 0 else -hit[1]       # out of the body, toward the cast
                hits.append((hit[0] + nrm * 0.004, nrm))
        up = Vector((0, 0, h * s / 2))
        for (p0, n0), (p1, n1) in zip(hits, hits[1:]):
            if (p1 - p0).length < 2.5 * w * s / n:                            # not across a gap or round a corner
                out.append(([p0 - up, p1 - up, p1 + up, p0 + up], n0 + n1, "strip"))
    for (y, z, w, h) in cfg.get("head_bars", []):
        bar(y, z, w, h, 1, heads)
    tails = []
    for (y, z, w, h) in cfg.get("tail", []):
        bar(y, z, w, h, -1, tails)
    # The lamps' own lenses glow, texel by texel (see lamp_mask); the discs and strips above only where none are found.
    lenses = lamps(([(C(0, y, z), rad * s * 1.15, rad * s * 1.15) for y, z, rad in cfg.get("head", [])]
                    + [(C(0, y, z), w * s * 0.6, h * s * 0.9) for y, z, w, h in cfg.get("head_bars", [])], heads),
                   ([(C(0, y, z), w * s * 0.6, h * s * 0.75) for y, z, w, h in cfg.get("tail", [])], tails),
                   front_y, rear_y, bvh, color, image[2], paint, cfg.get("lens_bright", 0.45))

    # the upgrades' points (Ram, Hood, Roof, ArmorL/R, Rear, Cabin, Windshield) are measured at export
    # (kit_lib.upgrade_fit): set here by hand, Roof and Hood were cast down from 50 m on a 20 m ray and fell back
    # inside the body (Unity check, 3 Dec 2026)
    n = cfg.get("nodes")
    nodes = {"Front": (0, front_y, C(0, 0, cfg.get("front_z", (lo.z + hi.z) / 2)).z)}
    for nm, p in cfg.get("extra_nodes", {}).items():
        nodes[nm] = tuple(C(*p))
    lamp = None
    if n:
        # The first headlamp; or the middle of the first light bar, which may be measured as several lengths on its
        # side (the Stratos's slanting strips).
        bars = cfg.get("head", [])[:1] or [b for b in cfg["head_bars"] if b[0] * cfg["head_bars"][0][0] > 0]
        lamp = C(0, sum(b[0] for b in bars) / len(bars), sum(b[1] for b in bars) / len(bars))
    grille = C(lo.x, 0, n["grille_z"]) if n else None
    nodes.update({} if not n else {
        "Front": (0, front_y, C(0, 0, n["front_z"]).z),
        "Attach.Grille": (0, face_y(grille, 1), grille.z),
        "Attach.Seat.Driver": tuple(C(*n["seat"])),
        "Attach.Seat.Passenger": tuple(C(*n["seat2"])),
        "Attach.Headlight.L": (abs(lamp.x), face_y(lamp, 1) - 0.03, lamp.z),
        "Attach.Headlight.R": (-abs(lamp.x), face_y(lamp, 1) - 0.03, lamp.z),
        "Attach.Exhaust": tuple(C(*n["exhaust"])),
    })
    for nm, p in nodes.items():
        K.add_empty(nm, p)
    bm.free()

    for o in bpy.context.scene.objects:
        if o.type == "MESH" and o.name not in ("Light.Head", "Light.Tail"):
            smooth(o)
    tex = name + "_color"
    save_maps(image, os.path.join(K.MODELS_DIR, "cars"), name, cfg.get("texture_px", 2048), lenses)
    e = dict(extra)
    e.update({
        "wheel_radius": round(r_front * s, 3), "wheel_radius_rear": round(r_rear * s, 3),
        "wheelbase": round(sum(h.y for n, h in hubs.items() if n.startswith("Wheel.R")) / len(rear)
                           - sum(h.y for n, h in hubs.items() if n.startswith("Wheel.F")) / len(front), 3) if front else 0.0,
        "track": round(track, 3), "wheels": len(cfg["wheels"]),
        "texture": tex, "lenses": lenses is not None, "source": os.path.relpath(src, ROOT),
    })
    return K.export_model(name, "cars", display_name=display, extra=e, smooth=True)


def _box(x0, x1, z0, z1, y0=0.0, y1=9.0):
    """A Meshy-space box test on a face centre: x and z ranges, |y| range."""
    return lambda m, n: x0 <= m.x <= x1 and z0 <= m.z <= z1 and y0 <= abs(m.y) <= y1


# Landmarks measured on each model in Meshy space (ortho views with a coordinate grid).
BIKE = {
    "tris": 7000, "texture_px": 1024, "wheel_cut": 0.97, "tyres": "built",
    "wheels": [("Wheel.FL", -0.683, (0.0, 0.05), 0.262), ("Wheel.RL", 0.572, (0.0, 0.06), 0.231)],
    # The fuel tank stands in for the hood, the front crash bars for the bumper, the engine's side covers for doors.
    "hood": lambda m, n: _box(-0.26, 0.11, 0.02, 0.24, 0.0, 0.10)(m, n) and n.z > 0.2,
    "bumper": _box(-0.36, -0.10, -0.36, -0.04, 0.10, 0.30),
    "door": lambda m, n: _box(-0.15, 0.25, -0.40, 0.0, 0.06, 0.20)(m, n) and abs(n.y) > 0.5,
    # The headlamp's whole dome is its lens, 15 cm across with its middle 2 cm below the bucket's (Blender check,
    # 3 Dec 2026; it was measured as 9 cm, which cut the lens short once a round lamp kept to its circle).
    "head": [(0.0, 0.213, 0.05)],
    "tail": [(0.0, -0.02, 0.08, 0.035)],
    # The rider's hips in the seat's low pocket, its seat on the cushion (they sat 18 cm back on the rise to the pillion,
    # sunk 20 cm into it: Blender check, 3 Dec 2026).
    "nodes": {"front_z": -0.25, "grille_z": 0.226, "seat": (0.285, 0.0, 0.15), "seat2": (0.62, 0.0, 0.12),
              "exhaust": (0.66, 0.15, -0.27)},
    # Where the rider's hands and feet go (owner, 3 Dec 2026: "the raiders' hands are hanging down instead of putting
    # their hands on the bike handles"; measured in Blender): the middle of each rubber grip on the ape-hanger bars, and
    # each forward foot peg ahead of the engine.
    "extra_nodes": {"Attach.Grip.L": (0.015, -0.31, 0.395), "Attach.Grip.R": (0.015, 0.31, 0.395),
                    "Attach.Peg.L": (-0.23, -0.22, -0.26), "Attach.Peg.R": (-0.23, 0.22, -0.26)},
}
RAIDER = {
    "tris": 7000, "tyres": "built",
    "wheels": [("Wheel.FL", -0.529, (0.22, 0.36), 0.127), ("Wheel.FR", -0.529, (0.22, 0.36), 0.127),
               ("Wheel.RL", 0.493, (0.22, 0.36), 0.127), ("Wheel.RR", 0.493, (0.22, 0.36), 0.127)],
    "hood": lambda m, n: _box(-0.85, -0.32, -0.03, 0.12, 0.0, 0.33)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.80, -0.34, -0.03),
    "door": lambda m, n: _box(-0.29, 0.41, -0.23, 0.03, 0.30, 0.40)(m, n) and abs(n.y) > 0.55,
    "head": [(0.20, -0.078, 0.029), (-0.20, -0.078, 0.029), (0.265, -0.078, 0.029), (-0.265, -0.078, 0.029)],
    "tail": [(0.22, -0.066, 0.175, 0.022), (-0.22, -0.066, 0.175, 0.022)],
    "nodes": {"front_z": -0.12, "grille_z": -0.08, "seat": (-0.11, -0.15, -0.10),
              "seat2": (-0.11, 0.15, -0.10), "exhaust": (0.93, -0.2, -0.24)},
}
TOWRIG = {
    "tris": 14000, "wheel_cut": 1.06, "lugs": True,
    "wheels": [("Wheel.FL", -0.541, (0.18, 0.32), 0.144), ("Wheel.FR", -0.541, (0.18, 0.32), 0.144),
               ("Wheel.RL", 0.59, (0.18, 0.32), 0.144), ("Wheel.RR", 0.59, (0.18, 0.32), 0.144)],
    # The crane (boom, cable and hook) swings about its foot behind the winch; one yellow fuel tank under each door;
    # the big winch drum behind the cab.
    "parts": [
        ("Hook", _box(0.33, 1.0, 0.02, 0.5, 0.0, 0.07), (0.36, 0.0, 0.05)),
        ("WeakPoint.TankL", lambda m, n: _box(-0.31, 0.05, -0.33, -0.16, 0.14, 0.33)(m, n) and m.y < 0, (-0.13, -0.24, -0.245)),
        ("WeakPoint.TankR", lambda m, n: _box(-0.31, 0.05, -0.33, -0.16, 0.14, 0.33)(m, n) and m.y > 0, (-0.13, 0.24, -0.245)),
        ("WeakPoint.Winch", _box(0.17, 0.31, 0.01, 0.16, 0.0, 0.26), (0.24, 0.0, 0.085)),
    ],
    "hood": lambda m, n: _box(-0.85, -0.36, -0.02, 0.15, 0.0, 0.30)(m, n) and n.z > 0.5,
    "bumper": _box(-0.96, -0.78, -0.41, -0.05),
    "door": lambda m, n: _box(-0.30, -0.06, -0.15, 0.20, 0.15, 0.30)(m, n) and abs(n.y) > 0.6,
    "head": [(0.20, -0.111, 0.043), (-0.193, -0.111, 0.043)],
    "tail": [(0.226, -0.13, 0.09, 0.03), (-0.226, -0.13, 0.09, 0.03)],
    "nodes": {"front_z": -0.2, "grille_z": -0.05, "seat": (-0.18, -0.10, 0.02), "seat2": (-0.18, 0.10, 0.02),
              "exhaust": (0.035, -0.222, 0.41)},
}


# Cal's later cars and the other vehicles on the road, each at its real-world length (the registrations below): the
# Kestrel a 1969 pony coupe's 4.72 m, the Coronet a 1949 cruiser's 5.3 m, the Stratos a modern supercar's 4.78 m, the
# Volta a compact EV's 4.26 m, the Ridgeback a lifted short-bed 4x4's 5.0 m, the Wanderer a 24-foot motorhome's
# 7.4 m, the Titan a long-nose sleeper tractor's 8.6 m (4.1 m to its stacks), and the trailer 13 m, where its
# Meshy proportions give a real trailer's 4.2 m height. The Rust Saints: chopper 2.5 m, a 1970s sedan 5.4 m, and the boss, a
# 1950s heavy wrecker built up with a plough and armour, 8.5 m with its boom (the length its fight is tuned to). Wheels found by contact patch and tyre profile; lamps, hood,
# doors and seats measured on gridded renders. Seats are hip points (Meshy space): a car's at 0.6 m, a pickup's
# and an RV's higher, a semi's at 1.75 m; the driver on the left (Meshy -Y).
# Each keeps Meshy's own wheels, cut out whole and trued round (clean_wheel): Meshy built them from the reference
# sheets, and the owner wants the cars to match those (2 Dec 2026). Cal's cars keep every triangle Meshy gave them
# (20-30k), the big trucks most of theirs: the owner found the cars rough at 12-14k. ``lugs``: a mud tyre, left as
# Meshy shaped it; ``caliper``: the colour of a brake caliper to split off so it does not spin; ``skirted``: wheels
# behind a fender skirt; ``tyres`` "built": Meshy's rims kept and the tyres built round about them (build_tyre), where
# Meshy's are too coarse or too open to true (the raider, the chopper, the RV and the trailer).
def _car_wheels(fx, rx, band_f, band_r, rf, rr):
    return [("Wheel.FL", fx, band_f, rf), ("Wheel.FR", fx, band_f, rf), ("Wheel.RL", rx, band_r, rr), ("Wheel.RR", rx, band_r, rr)]


THOROUGHBRED = {
    "tris": 40000,
    "wheels": _car_wheels(-0.599, 0.525, (0.244, 0.351), (0.257, 0.371), 0.142, 0.136),
    "hood": lambda m, n: _box(-0.88, -0.27, 0.05, 0.2, 0.0, 0.33)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.86, -0.28, 0.05),
    "door": lambda m, n: _box(-0.18, 0.20, -0.16, 0.13, 0.31, 0.40)(m, n) and abs(n.y) > 0.55,
    "head": [(0.243, -0.013, 0.041), (-0.243, -0.013, 0.041), (0.12, -0.013, 0.033), (-0.12, -0.013, 0.033)],
    "tail": [(0.21, 0.03, 0.18, 0.035), (-0.21, 0.03, 0.18, 0.035)],
    "nodes": {"front_z": -0.05, "grille_z": -0.01, "seat": (0.08, -0.152, -0.04),
              "seat2": (0.08, 0.152, -0.04), "exhaust": (0.93, -0.19, -0.12)},
}
KESTREL = {
    "tris": 40000, "stripes": "#1D1D1D",       # twin black stripes, nose to tail (repaint draws them again)
    "wheels": _car_wheels(-0.590, 0.551, (0.271, 0.385), (0.27, 0.388), 0.143, 0.144),
    "hood": lambda m, n: _box(-0.88, -0.25, 0.04, 0.2, 0.0, 0.36)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.86, -0.3, 0.04),
    "door": lambda m, n: _box(-0.16, 0.22, -0.18, 0.12, 0.33, 0.42)(m, n) and abs(n.y) > 0.55,
    "head": [(0.291, -0.008, 0.041), (-0.293, -0.008, 0.041)],
    "tail": [(0.268, 0.031, 0.1, 0.06), (-0.268, 0.031, 0.1, 0.06)],
    "nodes": {"front_z": -0.06, "grille_z": -0.01, "seat": (0.08, -0.152, -0.056),
              "seat2": (0.08, 0.152, -0.056), "exhaust": (0.93, -0.23, -0.13)},
}
CORONET = {
    "tris": 40000, "skirted": ("Wheel.RL", "Wheel.RR"),
    "wheels": _car_wheels(-0.640, 0.523, (0.247, 0.332), (0.248, 0.326), 0.141, 0.137),
    "hood": lambda m, n: _box(-0.88, -0.32, 0.05, 0.22, 0.0, 0.34)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.88, -0.3, 0.06),
    "door": lambda m, n: _box(-0.12, 0.18, -0.2, 0.12, 0.30, 0.40)(m, n) and abs(n.y) > 0.55,
    "head": [(0.25, 0.012, 0.041), (-0.248, 0.012, 0.041)],
    "tail": [(0.264, -0.029, 0.03, 0.07), (-0.266, -0.029, 0.03, 0.07)],
    # An open convertible as built (no top to cut out as "Roof"). Its bench cushions are modelled, 0.76 m up, so the
    # hip points sit on them (0.85 m), not inside them: down at 0.57 m the cushions, the seat backs and the folded top
    # hid Cal and June entirely.
    "nodes": {"front_z": -0.08, "grille_z": -0.03, "seat": (-0.02, -0.13, 0.0),
              "seat2": (-0.02, 0.13, 0.0), "exhaust": (0.9, -0.2, -0.24)},
}
STRATOS = {
    "tris": 40000, "panels": "#1A1A1A",     # its black carbon roof and engine cover, cleaned as the paint is (repaint)
    "caliper": lambda r, g, b: r > 0.5 and g > 0.38 and b < 0.3 and r - b > 0.35,   # yellow
    "wheels": _car_wheels(-0.504, 0.601, (0.261, 0.393), (0.259, 0.398), 0.14, 0.135),
    "hood": lambda m, n: _box(-0.85, -0.38, -0.05, 0.2, 0.0, 0.36)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.82, -0.24, -0.02),
    "door": lambda m, n: _box(-0.30, 0.12, -0.12, 0.12, 0.34, 0.45)(m, n) and abs(n.y) > 0.55,
    # Each LED strip slants 7.5 cm down from its outer tip to its inner end over 50 cm, so it's measured as two
    # lengths: one box along it all cut its inner end off below (Blender check, 4 Dec 2026).
    "head_bars": [(0.319, -0.016, 0.1, 0.013), (0.219, -0.033, 0.1, 0.013),
                  (-0.319, -0.016, 0.1, 0.013), (-0.219, -0.033, 0.1, 0.013)],
    "tail": [(0.24, 0.087, 0.19, 0.014), (-0.247, 0.087, 0.19, 0.014)],
    "nodes": {"front_z": -0.1, "grille_z": -0.05, "seat": (-0.05, -0.15, -0.128),
              "seat2": (-0.05, 0.15, -0.128), "exhaust": (0.93, -0.17, -0.11)},   # a supercar's low seat: hips 0.25 m up
}
VOLTA = {
    "tris": 12000,
    "wheels": _car_wheels(-0.595, 0.607, (0.309, 0.413), (0.289, 0.411), 0.144, 0.142),
    "hood": lambda m, n: _box(-0.88, -0.42, 0.0, 0.2, 0.0, 0.4)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.86, -0.36, 0.0),
    "door": lambda m, n: _box(-0.30, 0.45, -0.22, 0.15, 0.36, 0.48)(m, n) and abs(n.y) > 0.55,
    # The LED strip in the black bar across the nose: its ends were measured 4 cm high, on the white paint above the
    # bar, which is as white as the strip and lit with it (Blender check, 4 Dec 2026).
    "head_bars": [(0.25, 0.003, 0.2, 0.012), (0.0, -0.004, 0.3, 0.012), (-0.25, 0.003, 0.2, 0.012)],
    "tail": [(0.0, 0.108, 0.68, 0.018)],
    "nodes": {"front_z": -0.12, "grille_z": -0.1, "seat": (-0.08, -0.17, -0.093),
              "seat2": (-0.08, 0.17, -0.093), "exhaust": (0.92, 0.0, -0.25)},
}
RIDGEBACK = {
    "tris": 30000, "wheel_cut": 1.06, "lugs": True,   # mud tyres: the tread blocks stand proud of the measured radius
    # Radius to the tread tips (the median tyre profile falls between the blocks and set the hubs 5 cm low).
    "wheels": _car_wheels(-0.596, 0.512, (0.24, 0.40), (0.24, 0.40), 0.175, 0.173),
    "hood": lambda m, n: _box(-0.88, -0.42, 0.05, 0.25, 0.0, 0.36)(m, n) and n.z > 0.55,
    "bumper": _box(-0.96, -0.86, -0.3, 0.05),
    "door": lambda m, n: _box(-0.36, -0.02, -0.12, 0.2, 0.30, 0.40)(m, n) and abs(n.y) > 0.55,
    "head": [(0.254, 0.028, 0.036), (-0.257, 0.028, 0.036)],
    "tail": [(0.308, 0.035, 0.05, 0.09), (-0.315, 0.035, 0.05, 0.09)],
    "nodes": {"front_z": -0.05, "grille_z": 0.03, "seat": (-0.12, -0.145, -0.11),
              "seat2": (-0.12, 0.145, -0.11), "exhaust": (0.9, -0.25, -0.2)},
}
WANDERER = {
    "tris": 20000, "origin": "centre", "tyres": "built",
    "wheels": _car_wheels(-0.723, 0.297, (0.179, 0.253), (0.131, 0.27), 0.116, 0.115),
    "hood": lambda m, n: _box(-0.96, -0.84, -0.12, 0.05, 0.0, 0.26)(m, n) and n.z > 0.45,
    "bumper": _box(-0.97, -0.9, -0.4, -0.15),
    "door": lambda m, n: _box(-0.80, -0.62, -0.2, 0.15, 0.24, 0.33)(m, n) and abs(n.y) > 0.55,
    "head": [(0.171, -0.167, 0.028), (-0.171, -0.167, 0.028)],
    "tail": [(0.226, -0.119, 0.035, 0.04), (-0.233, -0.119, 0.035, 0.04)],
    "nodes": {"front_z": -0.2, "grille_z": -0.17, "seat": (-0.68, -0.11, -0.146),
              "seat2": (-0.68, 0.11, -0.146), "exhaust": (0.9, -0.2, -0.33)},
}
TITAN = {
    "tris": 24000, "origin": "centre",
    "wheels": _car_wheels(-0.762, 0.465, (0.207, 0.289), (0.141, 0.302), 0.13, 0.129)
              + [("Wheel.RL2", 0.755, (0.141, 0.302), 0.124), ("Wheel.RR2", 0.755, (0.141, 0.302), 0.124)],
    "hood": lambda m, n: _box(-0.93, -0.52, -0.1, 0.1, 0.0, 0.3)(m, n) and n.z > 0.5,
    "bumper": _box(-0.97, -0.9, -0.46, -0.25),
    "door": lambda m, n: _box(-0.46, -0.30, -0.25, 0.15, 0.22, 0.32)(m, n) and abs(n.y) > 0.55,
    # Its headlamps are square twin lamps, 54 by 21 cm a side, their middle 6 cm below where four round ones were
    # measured (Blender check, 3 Dec 2026): as circles they lost their corners once a round lamp kept to its circle.
    "head_bars": [(0.20, -0.188, 0.093, 0.022), (-0.20, -0.188, 0.093, 0.022)],
    # Its lenses are white (0.8 and up); the chrome frames round them are cream (0.5 to 0.8), and glowed with them
    # (Unity check, 3 Dec 2026; Blender check, 4 Dec 2026).
    "lens_bright": 0.8,
    "tail": [(0.212, -0.224, 0.09, 0.025), (-0.218, -0.224, 0.09, 0.025)],
    "extra_nodes": {"Attach.Hitch": (0.61, 0.0, -0.12)},   # the fifth wheel, between the rear axles
    "nodes": {"front_z": -0.25, "grille_z": -0.1, "seat": (-0.40, -0.146, 0.004),
              "seat2": (-0.40, 0.146, 0.004), "exhaust": (-0.33, -0.27, 0.46)},
}
# Page 5's boss, the Dust Kings' road grader (Meshy built it nose to -X, as the others): a front axle under the
# gooseneck and a tandem behind the cab, all on lugged tyres; its blade (two moldboards crossed under the circle) and
# the ripper on its tail are cut out on their own, to swing (owner, 3 Dec 2026: "the heavy vehicle's wheels,
# attacking parts are not functioning"). It was one still mesh, its wheels not cut out.
GRADER = {
    "tris": 14000, "origin": "centre", "wheel_cut": 1.06, "lugs": True,
    "repaint": False,       # its weathered yellow left as Meshy painted it, as it was
    "wheels": [("Wheel.FL", -0.822, (0.115, 0.22), 0.13), ("Wheel.FR", -0.822, (0.115, 0.22), 0.13),
               ("Wheel.RL", 0.265, (0.157, 0.29), 0.14), ("Wheel.RR", 0.265, (0.157, 0.29), 0.14),
               ("Wheel.RL2", 0.555, (0.157, 0.29), 0.14), ("Wheel.RR2", 0.555, (0.157, 0.29), 0.14)],
    # The blade: the two moldboards and their teeth between the axles, and under the drawbar (|y| < 0.148, behind
    # x -0.447) the circle they hang from, cut off level at z -0.189, the neck where the circle meets the drawbar (the
    # drawbar's narrowest section; Blender check, 4 Dec 2026). Cut by face middles at the moldboards' tops, the
    # circle's walls were split between the two, and when the blade swung out they stood under the drawbar as dark
    # shards (Unity check, 3 Dec 2026). It turns about the middle of its circle; the plate over its cut wears the
    # yellow top of the frame beam above it (Unity check, 4 Dec 2026). The ripper: the beam, tines and links behind
    # the counterweight, hinged at the frame's lower pin (the ladder above it stays).
    "parts": [
        ("Blade", lambda m, n: -0.64 <= m.x <= 0.005 and m.z < (
            ((-0.189 if m.x >= -0.447 else -0.205) if abs(m.y) < 0.148 else -0.165)),
         (-0.18, 0.0, -0.22),
         (-0.189, lambda m, n: abs(m.y) < 0.148 and -0.447 <= m.x <= 0.005, (-0.269, 0.0, 0.061))),
        ("Ripper", lambda m, n: (m.x > 0.725 and m.z < -0.105) or (m.x > 0.80 and m.z < 0.0), (0.735, 0.0, -0.15)),
    ],
    # the four caged work lamps on the cab's roof, and the two small ones under its brim
    "head": [(0.109, 0.34, 0.026), (0.037, 0.34, 0.026), (-0.035, 0.34, 0.026), (-0.111, 0.34, 0.026),
             (0.073, 0.28, 0.012), (-0.075, 0.28, 0.012)],
    "nodes": {"front_z": 0.0, "grille_z": -0.03, "seat": (0.17, 0.0, 0.06), "seat2": (0.17, 0.06, 0.06),
              "exhaust": (0.505, 0.0, 0.31)},
}
TRAILER = {
    "tris": 6000, "origin": "centre", "texture_px": 1024, "tyres": "built",
    "wheels": [("Wheel.RL", 0.565, (0.077, 0.186), 0.085), ("Wheel.RR", 0.565, (0.077, 0.186), 0.085),
               ("Wheel.RL2", 0.736, (0.077, 0.186), 0.086), ("Wheel.RR2", 0.736, (0.077, 0.186), 0.086)],
    "tail": [(0.14, -0.119, 0.065, 0.02), (-0.142, -0.119, 0.065, 0.02)],
    "front_z": 0.0,
    "extra_nodes": {"Attach.Hitch": (-0.85, 0.0, -0.135)},   # the kingpin under the front
}


def vehicle(name, length, display, extra, cfg):
    def build():
        return import_vehicle(name, length, display, extra, cfg)
    return build


def gang_bike():
    return import_vehicle("rust_saints_bike", 2.5, "Rust Saints Chopper",
                       {"kind": "gang", "brand": "Rust Saints", "paint": "#C25A26"}, BIKE)


def gang_raider():
    return import_vehicle("rust_saints_raider", 5.4, "Rust Saints Raider",
                       {"kind": "gang", "brand": "Rust Saints", "paint": "#B4532A"}, RAIDER)


def gang_towrig():
    return import_vehicle("rust_saints_towrig", 8.5, "Rust Saints Tow Rig",
                       {"kind": "boss", "brand": "Rust Saints", "paint": "#7A3B1E", "hook_pivot_axis": "x",
                        "weak_points": ["WeakPoint.TankL", "WeakPoint.TankR", "WeakPoint.Winch"]}, TOWRIG)


# ------------------------------------------------------------------ characters

# The infected's clips: the game's name for each, the Meshy actions that can supply it (first found), whether to pin
# it in place (the falls travel metres; the game moves the body itself), whether to turn it to face forward
# (Hit_Reaction_1 stands half turned away; the brute's fall starts side on), and how to trim it:
#  - "steps": only the stepping, cut where the pose comes round again so it loops clean. Meshy's slow walk stands still
#    for its first 2.2 s and its last second, and a shambler sliding along in that stretch looked stuck (owner,
#    29 Nov 2026: "Sometimes these are getting stuck").
#  - "blow": from the moment of the blow. Meshy's blown-back walks backwards for 0.7 s first, so a body the car had just
#    thrown flew up standing and walking.
ZOMBIE_CLIPS = [
    ("WalkSlow", ["Walk_Slowly_and_Look_Around"], False, False, "steps"),
    ("Walk", ["Walking"], False, False, None),
    ("Run", ["Running"], False, False, None),
    ("Hit", ["Hit_Reaction_to_Waist", "Hit_Reaction_1"], False, True, None),
    ("Thrown", ["Shot_and_Blown_Back"], True, False, "blow"),
    ("Fall", ["Shot_in_the_Back_and_Fall", "falling_down"], True, True, None),
    ("Attack", ["Zombie_Scream"], False, False, None),
]
CLIP_FPS = 15   # keys per second in the game's clips (the game steps them at 12, "on twos")


def channelbag(action):
    from bpy_extras import anim_utils
    return anim_utils.action_get_channelbag_for_slot(action, action.slots[0])


def _keys(action, path, index):
    for fc in channelbag(action).fcurves:
        if fc.data_path == path and fc.array_index == index:
            return fc
    return None


def _hips_yaw(arm, action, fwd_local, start_only=False):
    """Mean facing of the hips over a clip (or its first sixth), degrees (0: facing -Y, the way the model stands)."""
    ad = arm.animation_data
    ad.action = action
    ad.action_slot = action.slots[0]
    f0, f1 = int(action.frame_range[0]), int(action.frame_range[1])
    if start_only:
        f1 = f0 + max(1, (f1 - f0) // 6)
    sx = sy = 0.0
    for f in range(f0, f1 + 1, max(1, (f1 - f0) // 24)):
        bpy.context.scene.frame_set(f)
        v = arm.pose.bones["Hips"].matrix.to_3x3() @ fwd_local
        a = math.atan2(v.x, -v.y)
        sx += math.cos(a)
        sy += math.sin(a)
    return math.degrees(math.atan2(sy, sx))


def _turn_hips(action, quat):
    """Turns the whole clip about the vertical: every Hips rotation and offset key, in the bone's own frame."""
    rot = [_keys(action, 'pose.bones["Hips"].rotation_quaternion', i) for i in range(4)]
    if all(rot):
        for j in range(len(rot[0].keyframe_points)):
            q = quat @ Quaternion([rot[i].keyframe_points[j].co.y for i in range(4)])
            for i in range(4):
                rot[i].keyframe_points[j].co.y = q[i]
    loc = [_keys(action, 'pose.bones["Hips"].location', i) for i in range(3)]
    if all(loc):
        for j in range(len(loc[0].keyframe_points)):
            v = quat @ Vector([loc[i].keyframe_points[j].co.y for i in range(3)])
            for i in range(3):
                loc[i].keyframe_points[j].co.y = v[i]
    for fc in channelbag(action).fcurves:
        fc.update()


def _pin_hips(action, rest):
    """
    Keeps a clip in place: the hips keep their rise and fall but not their travel across the ground. Hips offsets
    are keyed in the bone's own frame, which needn't line up with the ground, so each key goes to the armature's
    frame (Z up), loses its across-the-ground part (back to the first key's), and comes back.
    """
    loc = [_keys(action, 'pose.bones["Hips"].location', i) for i in range(3)]
    if not all(loc):
        return
    inv = rest.inverted()
    first = rest @ Vector([loc[i].keyframe_points[0].co.y for i in range(3)])
    for j in range(len(loc[0].keyframe_points)):
        v = rest @ Vector([loc[i].keyframe_points[j].co.y for i in range(3)])
        v.x, v.y = first.x, first.y
        w = inv @ v
        for i in range(3):
            kp = loc[i].keyframe_points[j]
            kp.co.y = kp.handle_left.y = kp.handle_right.y = w[i]
    for fc in loc:
        fc.update()


def _track(arm, action, bones):
    """World positions of ``bones`` at every frame of ``action`` on ``arm``: {frame: [Vector...]}."""
    ad = arm.animation_data
    ad.action = action
    ad.action_slot = action.slots[0]
    f0, f1 = int(action.frame_range[0]), int(action.frame_range[1])
    out = {}
    for f in range(f0, f1 + 1):
        bpy.context.scene.frame_set(f)
        out[f] = [arm.matrix_world @ arm.pose.bones[b].head for b in bones]
    return out


def _pose_gap(arm, action, fa, fb):
    """How far apart two frames' poses are: the summed angle between every bone's rotation keys, radians."""
    gap = 0.0
    for fc_w in channelbag(action).fcurves:
        if not fc_w.data_path.endswith("rotation_quaternion") or fc_w.array_index != 0:
            continue
        q = [_keys(action, fc_w.data_path, i) for i in range(4)]
        if not all(q):
            continue
        qa = Quaternion([c.evaluate(fa) for c in q]).normalized()
        qb = Quaternion([c.evaluate(fb) for c in q]).normalized()
        gap += qa.rotation_difference(qb).angle
    return gap


def _trim(action, fa, fb):
    """Keeps frames fa..fb of a clip, moved to start where it started."""
    start = action.frame_range[0]
    for fc in channelbag(action).fcurves:
        va, vb = fc.evaluate(fa), fc.evaluate(fb)
        for kp in list(fc.keyframe_points)[::-1]:
            if kp.co.x < fa - 1e-3 or kp.co.x > fb + 1e-3:
                fc.keyframe_points.remove(kp)
        fc.keyframe_points.insert(fa, va)
        fc.keyframe_points.insert(fb, vb)
        for kp in fc.keyframe_points:
            kp.co.x += start - fa
            kp.handle_left.x += start - fa
            kp.handle_right.x += start - fa
        fc.update()


def _trim_clip(arm, action, mode, fps):
    """The trims in ZOMBIE_CLIPS: "steps" keeps the stepping and loops it where the pose comes round; "blow" starts at
    the moment the hips are thrown (faster than 3 m/s across the ground). Returns (start, end) seconds kept, or None."""
    f0, f1 = int(action.frame_range[0]), int(action.frame_range[1])
    if mode == "steps":
        tr = _track(arm, action, ["LeftFoot", "RightFoot"])
        moving = [f for f in range(f0 + 1, f1 + 1)
                  if ((tr[f][0] - tr[f - 1][0]).length + (tr[f][1] - tr[f - 1][1]).length) * fps > 0.15]
        if len(moving) < fps:
            return None
        fa, last = moving[0], moving[-1]
        # The end: the frame in the last two seconds of stepping whose pose is nearest the start's.
        cands = range(max(fa + int(fps), last - int(2 * fps)), last + 1)
        fb = min(cands, key=lambda f: _pose_gap(arm, action, fa, f))
        _trim(action, fa, fb)
        return round((fa - f0) / fps, 2), round((fb - f0) / fps, 2)
    if mode == "blow":
        tr = _track(arm, action, ["Hips"])
        for f in range(f0 + 1, f1 + 1):
            d = tr[f][0] - tr[f - 1][0]
            if math.hypot(d.x, d.y) * fps > 3.0:
                fa = max(f0, f - int(round(0.1 * fps)))
                _trim(action, fa, f1)
                return round((fa - f0) / fps, 2), round((f1 - f0) / fps, 2)
    return None


def bake_clips(arm, src, scale, clips, ref_walk=None):
    """
    Brings Meshy's animation clips onto ``arm`` (the game model's armature, scaled and with its transforms applied)
    as actions named for the game. Meshy exports the animations as the same rig (same bones, same rest pose), so the
    rotation keys carry over as they are; offset keys are scaled with the model. Returns {name: seconds}.
    ``ref_walk``: the model's own Walk, when these clips are borrowed from another of the infected (same rig), so the
    ones that must face the way the walk does are turned to it.
    """
    objs_before, acts_before = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=src, use_anim=True, ignore_leaf_bones=False)
    fps = bpy.context.scene.render.fps / bpy.context.scene.render.fps_base
    new_objs = [o for o in bpy.data.objects if o not in objs_before]
    src_arm = next(o for o in new_objs if o.type == "ARMATURE")
    k = scale / src_arm.scale.x
    imported = {}
    for a in bpy.data.actions:
        if a not in acts_before:
            parts = a.name.split("|")
            imported[parts[1] if len(parts) >= 3 else parts[-1]] = a
    for o in new_objs:
        bpy.data.objects.remove(o, do_unlink=True)

    rest = arm.data.bones["Hips"].matrix_local.to_3x3()
    up_local = (rest.inverted() @ Vector((0, 0, 1))).normalized()
    fwd_local = (rest.inverted() @ Vector((0, -1, 0))).normalized()
    arm.animation_data_create()
    made, lengths = [], {}
    walk_yaw = _hips_yaw(arm, ref_walk, fwd_local) if ref_walk is not None else None
    for game, candidates, in_place, face, trim in clips:
        src_act = next((imported[c] for c in candidates if c in imported), None)
        if src_act is None:
            print("  no clip for", game)
            continue
        act = src_act.copy()
        act.name = game
        act.use_fake_user = True
        for fc in channelbag(act).fcurves:
            if fc.data_path.endswith(".location"):
                for kp in fc.keyframe_points:
                    kp.co.y *= k
                    kp.handle_left.y *= k
                    kp.handle_right.y *= k
            fc.update()
        if trim:
            kept = _trim_clip(arm, act, trim, fps)
            print("  trimmed", game, "to", kept)
        if in_place:
            _pin_hips(act, rest)
        if game == "Walk":
            walk_yaw = _hips_yaw(arm, act, fwd_local)
        if face and walk_yaw is not None:
            # Turn it to start facing the way the walk faces (a fall turns as it goes, so judge by its start).
            off = _hips_yaw(arm, act, fwd_local, True) - walk_yaw
            off = (off + 180.0) % 360.0 - 180.0
            if abs(off) > 20.0:
                turn = Quaternion(up_local, math.radians(-off))
                _turn_hips(act, turn)
                if abs(((_hips_yaw(arm, act, fwd_local, True) - walk_yaw) + 180.0) % 360.0 - 180.0) > abs(off):
                    _turn_hips(act, Quaternion(up_local, math.radians(2 * off)))
        lengths[game] = round((act.frame_range[1] - act.frame_range[0]) / fps, 3)
        made.append(act)
    for a in imported.values():
        bpy.data.actions.remove(a)
    if ref_walk is None:
        arm.animation_data.action = made[0]
        arm.animation_data.action_slot = made[0].slots[0]
    bpy.context.scene.render.fps = int(round(fps))
    bpy.context.scene.render.fps_base = 1.0
    return lengths


HUMAN_BONES = ["Hips", "Spine", "Chest", "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm",
               "RightLowerArm", "RightHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg",
               "RightFoot"]


def sketchbook(arm, hand_bone):
    """June's red sketchbook, held at her right hand and riding on the hand bone."""
    b = MeshBuilder()
    b.box((0, 0, 0), (0.03, 0.22, 0.28), color="#B3302A", bevel=0.006)
    b.box((0.0, 0.004, 0.0), (0.034, 0.2, 0.265), color=K.PAL["cream"])
    b.box((0.0, 0.0, 0.0), (0.036, 0.22, 0.02), color="#B3302A")
    b.box((-0.018, 0.0, 0.06), (0.004, 0.08, 0.08), color=K.PAL["mustard"])
    bone = arm.data.bones[hand_bone]
    hand = arm.matrix_world @ bone.head_local
    obj = b.to_object("Prop.Sketchbook", origin=(0, 0, 0))
    obj.location = hand + Vector((-0.04, -0.02, -0.1))
    bpy.context.view_layer.update()
    mw = obj.matrix_world.copy()
    obj.parent = arm
    obj.parent_type = "BONE"
    obj.parent_bone = hand_bone
    bpy.context.view_layer.update()
    obj.matrix_world = mw
    return obj


def import_character(name, height, display, extra, texture_px=2048, max_tris=None, prop=False, arm_clear=7.0, clips=None,
                     borrow=None):
    """``arm_clear``: how far out from straight down (degrees) the game hangs the upper arms, so the hands clear the
    body: a few degrees for most, wide for the bloater's belly and the brute's bulk (manifest ``arm_clear``).
    ``borrow``: another of the infected whose clips fill the ones this model's own animation file lacks (the same
    Meshy rig); the manifest names it (``clip_borrowed``)."""
    src = source("characters", name)
    K.reset_scene()
    bpy.ops.import_scene.fbx(filepath=src, use_anim=False, ignore_leaf_bones=False)
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
    for o in list(bpy.context.scene.objects):
        if o not in (arm, mesh):
            bpy.data.objects.remove(o)
    arm.animation_data_clear()
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    image = meshy_maps(mesh)

    # Scale to height and bake every transform into the data, feet on the ground.
    bpy.context.view_layer.update()
    lo, hi = K.scene_bounds([mesh])
    k = height / (hi.z - lo.z)
    arm.scale = arm.scale * k
    scale = arm.scale.x
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.view_layer.update()
    lo, hi = K.scene_bounds([mesh])
    for o in (arm,):
        o.location.z -= lo.z
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)

    if max_tris:
        decimate(mesh, max_tris)
    mesh.name = mesh.data.name = "Body"
    textured(mesh)
    smooth(mesh, 60.0)
    arm.name = "Armature"
    nodes = {}
    W = arm.matrix_world
    for b in HUMAN_BONES:
        if b in arm.data.bones:
            nodes[b] = K._round(K.to_unity(W @ arm.data.bones[b].head_local))
    if prop:
        sk = sketchbook(arm, "RightHand")
        nodes["Prop.Sketchbook"] = K._round(K.to_unity(sk.matrix_world.translation))
    tex = name + "_color"
    save_maps(image, os.path.join(K.MODELS_DIR, "characters"), name, texture_px)
    e = dict(extra)
    e.update({"height": round(height, 3), "skinned": True, "arm_clear": arm_clear, "texture": tex,
              "source": os.path.relpath(src, ROOT)})
    anims = source("characters", name + "_animations") if clips else None
    if anims:
        e["clips"] = bake_clips(arm, anims, scale, clips)
        e["clip_source"] = os.path.relpath(anims, ROOT)
        missing = [c for c in clips if c[0] not in e["clips"]]
        if borrow and missing:
            other = source("characters", borrow + "_animations")
            e["clips"].update(bake_clips(arm, other, scale, missing, ref_walk=bpy.data.actions.get("Walk")))
            e["clip_borrowed"] = {"from": os.path.relpath(other, ROOT), "clips": [c[0] for c in missing]}
    return K.export_skinned(name, "characters", display, e, nodes, clip_fps=CLIP_FPS if anims else None)


# ------------------------------------------------------------------ static props

def import_static(name, display, category, fit, max_tris, texture_px=2048, extra=None, rotor=None, kit="route66",
                  turn=0.0, front=False, deck=False, src_name=None, cut=None, far=0):
    """A textured Meshy model that stands still (a building, a tower, a statue): one mesh scaled so its ``fit``
    ("width", metres) or ("height", metres) is right, its base on the ground and its footing (the lowest tenth of it)
    centred on the origin, facing -Y as Meshy builds it, decimated to ``max_tris``; its colour map is saved beside
    it and the footprint is the footing's.

    ``rotor``: a part that turns (the windmill's wheel), as test(centre, normal) on each face in Meshy's own units
    (before scaling): those faces become ``Rotor``, its origin at their middle, turning about its local Y axis.
    ``kit``: where the source is (``art/meshy/<kit>/``) and the model goes; ``turn``: degrees about Z to bring its
    front to -Y (a vehicle Meshy built nose to -X takes 90); ``fit`` may also be ("length", metres) along Y once
    turned; ``front``: add the ``Front`` marker the cars kit's wrecks carry, at the nose, half a metre up; ``deck``: the
    origin at the top of its deck (the height where most of its upward faces lie, above its lowest fifth), not its base,
    so a pier section laid under a road has its deck at the road and its piles going down (page 9's pier);
    ``src_name``: another model's source (a variant of it); ``cut``: faces to leave out, as test(centre, normal) in
    Meshy's own units, like ``rotor``; ``far``: the triangles of a far version, "Body.LOD2", the body decimated over the
    same map, drawn past 50 of its heights as the part-built buildings' are (SceneryView, ModelLibrary.AddLods): for a
    model laid many times down a town (page 7's adobe house and wall drew whole to 2.2 km, 0.27 M triangles in view
    once Old Town had its back streets; 15 Dec 2026)."""
    def build():
        src = source(kit, src_name or name)
        K.reset_scene()
        bpy.ops.import_scene.gltf(filepath=src)
        meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
        image = meshy_maps(meshes[0])
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        if len(meshes) > 1:
            bpy.ops.object.join()
        mesh = bpy.context.view_layer.objects.active
        for o in list(bpy.context.scene.objects):
            if o is not mesh:
                bpy.data.objects.remove(o)
        mesh.parent = None
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if cut:
            gone = faces_where(mesh, cut)
            bm = bmesh.new()
            bm.from_mesh(mesh.data)
            bm.faces.ensure_lookup_table()
            bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context="FACES")
            bm.to_mesh(mesh.data)
            bm.free()
            print(name, "cut", len(gone), "faces")
        wheel = faces_where(mesh, rotor) if rotor else []
        if turn:
            mesh.data.transform(Matrix.Rotation(math.radians(turn), 4, "Z"))
        lo, hi = K.scene_bounds([mesh])
        axis, metres = fit
        k = metres / {"width": hi.x - lo.x, "length": hi.y - lo.y, "height": hi.z - lo.z}[axis]
        mesh.data.transform(Matrix.Scale(k, 4))
        lo, hi = K.scene_bounds([mesh])
        foot = [v.co for v in mesh.data.vertices if v.co.z < lo.z + 0.1 * (hi.z - lo.z)]
        fx0, fx1 = min(p.x for p in foot), max(p.x for p in foot)
        fy0, fy1 = min(p.y for p in foot), max(p.y for p in foot)
        mesh.data.transform(Matrix.Translation((-(fx0 + fx1) / 2, -(fy0 + fy1) / 2, -lo.z)))
        if deck:
            top = deck_height(mesh)
            mesh.data.transform(Matrix.Translation((0.0, 0.0, -top)))
            print(name, "deck at", round(top, 2), "m over its base")
        decimate(mesh, max_tris) if not wheel else None    # (decimating would renumber the wheel's faces)
        mesh.name = mesh.data.name = "Body"
        textured(mesh)
        smooth(mesh, 50.0)
        if far:
            lod = mesh.copy()
            lod.data = mesh.data.copy()
            bpy.context.scene.collection.objects.link(lod)
            # welded first: Meshy's mesh comes in pieces split along its map's seams, and each piece collapsed on its
            # own opened cracks down the house's corners (the map stays: it is kept per corner, not per vertex)
            bm = bmesh.new()
            bm.from_mesh(lod.data)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.002)
            bm.to_mesh(lod.data)
            bm.free()
            print(name, "far version", decimate(lod, far), "triangles")
            # within the body's bounds: collapsing edges pushed the house's far roof 17 cm higher than its own
            lo, hi = K.scene_bounds([mesh])
            for v in lod.data.vertices:
                v.co = Vector([min(max(v.co[i], lo[i]), hi[i]) for i in range(3)])
            lod.name = lod.data.name = "Body.LOD2"
        if wheel:
            rot = split(mesh, wheel, "Rotor")
            vs = [v.co for v in rot.data.vertices]
            hub = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, sum(v.y for v in vs) / len(vs),
                          (min(v.z for v in vs) + max(v.z for v in vs)) / 2))
            set_origin(rot, hub)
        if front:
            lo, hi = K.scene_bounds([mesh])
            K.add_empty("Front", (0.0, lo.y, 0.5))
        tex = name + "_color"
        save_maps(image, os.path.join(K.MODELS_DIR, kit), name, texture_px)
        e = {"category": category, "solid": True, "texture": tex, "source": os.path.relpath(src, ROOT)}
        e.update(extra or {})
        return K.export_model(name, kit, display_name=display,
                              footprint=(round(fx1 - fx0, 2), round(fy1 - fy0, 2)), extra=e, smooth=True)
    return build


def deck_height(obj, bin_m=0.25):
    """The height of the top of a model's deck: found as the level with the most upward-facing area, above the lowest
    fifth of it, then the height its planks' tops reach (all but the highest 1% of that area). (The level's middle
    alone left page 9's warped planks up to 0.19 m above the origin, and laid under the road they stood through it
    in pale wedges: review of 14 Dec 2026.)"""
    lo, hi = K.scene_bounds([obj])
    floor = lo.z + 0.2 * (hi.z - lo.z)
    up = [f for f in obj.data.polygons if f.normal.z > 0.9 and f.center.z > floor]
    bins = {}
    for f in up:
        k = round(f.center.z / bin_m)
        bins[k] = bins.get(k, 0.0) + f.area
    if not bins:
        return 0.0
    level = max(bins, key=bins.get) * bin_m
    tops = sorted((max(obj.data.vertices[i].co.z for i in f.vertices), f.area) for f in up if abs(f.center.z - level) < bin_m * 1.5)
    total, run = sum(a for _, a in tops), 0.0
    for z, a in tops:
        run += a
        if run >= 0.99 * total:
            return z
    return level


# ------------------------------------------------------------------ registration

def car_stallion():
    return import_car("vance_stallion_gt", 4.7, "Vance Stallion GT", {"brand": "Vance Motor Co.", "paint": "#8C1C13"})


def char_cal():
    return import_character("cal", 1.80, "Cal \"Wheels\" Navarro", {"kind": "human", "skin": "#FFFFFF", "cloth": "#FFFFFF"},
                            max_tris=10000)


def char_june():
    return import_character("june", 1.40, "June Okafor", {"kind": "human", "skin": "#FFFFFF", "cloth": "#FFFFFF"}, prop=True)


def char_rider():
    return import_character("gang_rider", 1.80, "Rust Saints Rider", {"kind": "human", "skin": "#FFFFFF", "cloth": "#FFFFFF"},
                            texture_px=1024)


def zombie(name, height, display, max_tris, arm_clear=7.0, borrow=None, holds=None):
    """The infected: textures at 1024 and lean meshes, since dozens share the screen. ``holds``: the hand ("left" or
    "right") holding something modelled in it, which the game keeps low (manifest ``holds``)."""
    def build():
        extra = {"kind": "zombie", "skin": "#FFFFFF", "cloth": "#FFFFFF"}
        if holds:
            extra["holds"] = holds
        return import_character(name, height, display, extra,
                                texture_px=1024, max_tris=max_tris, arm_clear=arm_clear, clips=ZOMBIE_CLIPS,
                                borrow=borrow)
    return build


def _pier_lamp(c):
    """The pier section's lamp posts at its +X end, above the railing (Meshy's units: the posts stand at x 0.83 to 0.91,
    0.19 to 0.29 out from the middle; the railing's top is at 0.17)."""
    return c.x > 0.82 and c.z > 0.18 and 0.17 < abs(c.y) < 0.3


OVERRIDES = {
    ("cars", "vance_stallion_gt"): car_stallion,
    ("cars", "rust_saints_bike"): gang_bike,
    ("cars", "rust_saints_raider"): gang_raider,
    ("cars", "rust_saints_towrig"): gang_towrig,
    ("cars", "vance_thoroughbred"): vehicle("vance_thoroughbred", 4.75, "Vance Thoroughbred",
                                            {"kind": "car", "brand": "Vance Motor Co.", "paint": "#2F6DB5"}, THOROUGHBRED),
    ("cars", "meridian_kestrel"): vehicle("meridian_kestrel", 4.72, "Meridian Kestrel",
                                          {"kind": "car", "brand": "Meridian", "paint": "#E8641E"}, KESTREL),
    ("cars", "coronet_skyliner"): vehicle("coronet_skyliner", 5.3, "Coronet Skyliner",
                                          {"kind": "car", "brand": "Coronet", "paint": "#7FC8C0", "roof_removable": True}, CORONET),
    ("cars", "stratos_r9"): vehicle("stratos_r9", 4.78, "Stratos R9",
                                    {"kind": "car", "brand": "Stratos Racing", "paint": "#F2B705"}, STRATOS),
    ("cars", "volta_arc"): vehicle("volta_arc", 4.26, "Volta Arc",
                                   {"kind": "car", "brand": "Volta", "paint": "#DDE6EA", "electric": True}, VOLTA),
    ("cars", "ridgeback_outlaw"): vehicle("ridgeback_outlaw", 5.0, "Ridgeback Outlaw 4x4",
                                          {"kind": "car", "brand": "Ridgeback", "paint": "#6B7140"}, RIDGEBACK),
    ("cars", "pioneer_wanderer"): vehicle("pioneer_wanderer", 7.4, "Pioneer Wanderer RV",
                                          {"kind": "car", "brand": "Pioneer Coach", "paint": "#E9DFC4",
                                           "mobile_safe_stop": True}, WANDERER),
    ("cars", "halvorsen_titan18"): vehicle("halvorsen_titan18", 8.6, "Halvorsen Titan 18",
                                           {"kind": "car", "brand": "Halvorsen Freight", "paint": "#1E3F66", "tow_hitch": True,
                                            "extra_wheels": ["Wheel.RL2", "Wheel.RR2"]}, TITAN),
    ("cars", "halvorsen_trailer"): vehicle("halvorsen_trailer", 13.0, "Halvorsen Freight Trailer",
                                           {"kind": "trailer", "brand": "Halvorsen Freight", "paint": "#1E3F66",
                                            "extra_wheels": ["Wheel.RL2", "Wheel.RR2"]}, TRAILER),
    ("characters", "cal"): char_cal,
    ("characters", "june"): char_june,
    ("characters", "gang_rider"): char_rider,
    ("characters", "zombie_shambler"): zombie("zombie_shambler", 1.75, "Shambler", 3500),
    ("characters", "zombie_runner"): zombie("zombie_runner", 1.75, "Runner", 3500),
    ("characters", "zombie_bloater"): zombie("zombie_bloater", 1.75, "Bloater", 4000, arm_clear=30.0),
    ("characters", "zombie_brute"): zombie("zombie_brute", 2.60, "Brute", 4500, arm_clear=36.0),
    # Women among the infected: a shambler and a runner (new models with no scripted stand-in).
    ("characters", "zombie_waitress"): zombie("zombie_waitress", 1.68, "Shambler (waitress)", 3500),
    ("characters", "zombie_student"): zombie("zombie_student", 1.65, "Runner (student)", 3500),
    # The gas station attendant (a shambler); Meshy gave him only his walks and run, so his hit, thrown, fall and
    # attack are the shambler's (the same rig).
    # His fuel nozzle is in his right hand: raised, its hose stretched across the frame (Unity check, 30 Nov 2026).
    ("characters", "zombie_attendant"): zombie("zombie_attendant", 1.75, "Shambler (attendant)", 3500,
                                               borrow="zombie_shambler", holds="right"),
    # Abandoned vehicles beside the burnt-out sedan (Meshy built them nose to -X, and stubby: the van is fitted to a
    # van's height and the taxi to a sedan's width, so neither comes out too wide)
    ("cars", "wreck_van"): import_static("wreck_van", "Rusted Van", "wreck", ("height", 2.0), 9000, kit="cars", turn=90.0,
                                         front=True, texture_px=2048, extra={"kind": "wreck", "paint": "#7FA3C4"}),
    ("cars", "wreck_taxi"): import_static("wreck_taxi", "Abandoned Taxi", "wreck", ("width", 2.0), 9000, kit="cars",
                                          turn=90.0, front=True, texture_px=2048, extra={"kind": "wreck", "paint": "#D9B65A"}),
    # The burnt-out sedan itself (replacing its scripted stand-in), a rusting compact and a graffiti-tagged 1940s sedan
    ("cars", "wreck_sedan"): import_static("wreck_sedan", "Burnt-out Sedan", "wreck", ("length", 4.6), 9000, kit="cars",
                                           turn=90.0, front=True, texture_px=2048, extra={"kind": "wreck", "paint": "#3A2E28"}),
    ("cars", "wreck_compact"): import_static("wreck_compact", "Rusted Compact", "wreck", ("width", 1.7), 9000, kit="cars",
                                             front=True, texture_px=2048, extra={"kind": "wreck", "paint": "#C9C2B2"}),
    ("cars", "wreck_vintage"): import_static("wreck_vintage", "Tagged 1940s Sedan", "wreck", ("length", 4.8), 9000,
                                             kit="cars", front=True, texture_px=2048,
                                             extra={"kind": "wreck", "paint": "#8A5A3A"}),
    # The roadside structures Meshy made from their reference sheets (each replaces its part-built model in
    # route66_structures.py; sizes are the part-built models' and the sheets' at a real scale).
    ("route66", "roadside_giant"): import_static("roadside_giant", "Roadside Giant", "landmark", ("height", 9.0), 6000),
    ("route66", "motel_block"): import_static("motel_block", "Motel Block", "building", ("width", 24.9), 12000),
    ("route66", "garage"): import_static("garage", "Garage", "building", ("height", 6.6), 12000),
    # The pickups: a car battery and a jerry can
    ("route66", "pickup_part_battery"): import_static("pickup_part_battery", "Car Battery", "pickup", ("width", 0.33), 2000,
                                                      texture_px=1024, extra={"solid": False, "pickup": "part_battery"}),
    ("route66", "pickup_fuel_can"): import_static("pickup_fuel_can", "Fuel Can", "pickup", ("height", 0.5), 2000,
                                                  texture_px=1024, extra={"solid": False, "pickup": "fuel"}),
    ("route66", "gas_station"): import_static("gas_station", "Gas Station", "building", ("width", 12.5), 12000),
    ("route66", "diner"): import_static("diner", "Diner", "building", ("width", 16.7), 12000),
    ("route66", "grain_elevator"): import_static("grain_elevator", "Grain Elevator", "landmark", ("height", 24.2), 12000),
    ("route66", "water_tower"): import_static("water_tower", "Water Tower", "landmark", ("height", 17.5), 12000),
    # The nine pages' models (owner, 2 Dec 2026: "Added these models ... under Assets/OneLastDrive/Models/Meshy"), each
    # named as its reference sheet (art/references/<name>_views.png) and sized as the real thing.
    # Page 1: the Skyway's toll booth, its island, canopy and boom.
    ("route66", "toll_booth"): import_static("toll_booth", "Toll Booth", "building", ("height", 3.6), 6000, texture_px=1024),
    # Page 2: frame 2's diner, the streamliner with the winged sign on its roof.
    ("route66", "diner_brick"): import_static("diner_brick", "Roadside Diner", "building", ("width", 17.0), 12000),
    # Page 4: the downed power pole across the lanes, and the storm chasers' garage at Catoosa.
    ("route66", "power_pole_down"): import_static("power_pole_down", "Downed Power Pole", "obstacle", ("width", 12.0), 4000,
                                                  texture_px=1024),
    ("route66", "chaser_garage"): import_static("chaser_garage", "Storm Chasers' Garage", "building", ("width", 10.0), 12000),
    # Page 7: Old Town's adobe: a house with two doors, a wall with a blue door, and the locked garage (a front).
    ("route66", "adobe_house"): import_static("adobe_house", "Adobe House", "building", ("width", 10.5), 8000,
                                              far=1000),
    ("route66", "adobe_wall"): import_static("adobe_wall", "Adobe Wall", "building", ("width", 10.0), 6000,
                                             far=200),
    ("route66", "old_town_garage"): import_static("old_town_garage", "Old Town Garage", "building", ("width", 9.0), 6000),
    # Page 9: the dead dealership in San Bernardino, a palm, the pier's deck (laid under the road), Ferris wheel and
    # roller coaster, and the boat at the end of it. The wheel stands still: rusted, it doesn't turn.
    ("route66", "dealership"): import_static("dealership", "Car Dealership", "building", ("width", 26.0), 12000),
    ("route66", "palm_tree"): import_static("palm_tree", "Palm Tree", "tree", ("height", 16.0), 8000, texture_px=1024),
    # The section has a lamp post at both ends of each railing, so laid end to end they stood in pairs at every joint
    # (preview of 14 Dec 2026): the +X end's lamps are cut above the railing's top (0.17), one lamp every 48 m.
    ("route66", "pier_deck"): import_static("pier_deck", "Pier Section", "structure", ("length", 16.0), 9000, deck=True,
                                            cut=lambda c, n: _pier_lamp(c)),
    # The same section with nothing above its deck (the deck is at 0.045), laid under page 9's road. Fitted 16 m wide to
    # carry the road, Meshy's railing stood 3 m tall on posts 0.8 m square and its lamps 10 m, so from the panel's camera
    # the railing hid the sea frame 9 has over it (review of 14 Dec 2026); the road's pier has a railing and lamps of
    # real size instead (BridgeFrame.Timber).
    ("route66", "pier_deck_open"): import_static("pier_deck_open", "Pier Section (deck only)", "structure", ("length", 16.0),
                                                 9000, deck=True, src_name="pier_deck",
                                                 cut=lambda c, n: c.z > 0.055),
    ("route66", "ferris_wheel"): import_static("ferris_wheel", "Ferris Wheel", "landmark", ("height", 27.0), 14000),
    ("route66", "roller_coaster"): import_static("roller_coaster", "Roller Coaster", "landmark", ("width", 48.0), 14000),
    ("route66", "pier_boat"): import_static("pier_boat", "Fishing Boat", "landmark", ("width", 14.0), 8000),
    # Page 5's boss: the Dust Kings' road grader (GRADER).
    ("cars", "dust_kings_grader"): vehicle("dust_kings_grader", 8.5, "Dust Kings Grader",
                                           {"kind": "boss", "brand": "Dust Kings", "paint": "#FFFFFF"}, GRADER),
    # the windmill's wheel: the front slab of its head (Meshy units: y < -0.185 above the platform)
    ("route66", "windmill"): import_static("windmill", "Farm Windmill", "landmark", ("height", 9.5), 12000,
                                           rotor=lambda c, n: c.y < -0.185 and c.z > 0.36),
}

# Variants built from another model's source.
SOURCES = {"pier_deck_open": "pier_deck"}

for (kit, nm), fn in OVERRIDES.items():
    if not source(kit, SOURCES.get(nm, nm)):
        continue
    K.OVERRIDES[(kit, nm)] = fn
    if not any(md.name == nm for md in K.REGISTRY.get(kit, [])):
        K.REGISTRY.setdefault(kit, []).append(K.ModelDef(nm, kit, fn, "Meshy model"))
