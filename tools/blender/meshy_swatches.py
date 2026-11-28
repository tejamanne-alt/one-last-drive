"""Material swatches cut from the Meshy roadside models' own colour maps, for the models built from parts.

    python tools/blender/meshy_swatches.py                 (with the bpy venv) -> art/meshy/swatches/<name>.jpg
    python tools/blender/meshy_swatches.py -- --elevations <dir>   also write each model's flat elevations there

The Meshy models (the gas station, diner, motel wing, garage, grain elevator, water tower and windmill) carry
weathered paint, plaster, brick, concrete and steel that the part-built models should match. Their texture maps are
unwrapped in pieces, so a swatch is not cut from the map itself: it is "photographed" straight off the model.
Each pixel of an elevation is a ray cast square onto the game model (``Models/route66/<name>.fbx``, in metres) from
one side, and takes the colour map's colour where it lands (no lighting). A swatch is a rectangle of an elevation,
given in metres, made to tile left to right and top to bottom by cross-fading its edges.
"""

from __future__ import annotations

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from PIL import Image  # noqa: E402

import kit_lib as K  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "art", "meshy", "swatches")
PPM = 80          # elevation pixels per metre (the overview elevations)
SW_PPM = 200      # swatch pixels per metre (each cut straight from the model, sampled between texels)

# view: the side the camera looks from; the elevation's u axis runs left to right as seen from there
VIEWS = {"front": (Vector((0, -1, 0)), Vector((1, 0, 0))), "back": (Vector((0, 1, 0)), Vector((-1, 0, 0))),
         "left": (Vector((-1, 0, 0)), Vector((0, -1, 0))), "right": (Vector((1, 0, 0)), Vector((0, 1, 0)))}


def load(name):
    """The game model's triangles (world, metres), their UVs and the colour map as a float array."""
    K.reset_scene()
    bpy.ops.import_scene.fbx(filepath=os.path.join(K.MODELS_DIR, "route66", name + ".fbx"))
    bpy.context.view_layer.update()
    verts, tris, uvs = [], [], []
    for o in bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        me = o.data
        me.calc_loop_triangles()
        M = o.matrix_world
        base = len(verts)
        verts += [M @ v.co for v in me.vertices]
        uvl = me.uv_layers["UVMap"].data
        for t in me.loop_triangles:
            tris.append(tuple(base + i for i in t.vertices))
            uvs.append([tuple(uvl[li].uv) for li in t.loops])
    img = np.asarray(Image.open(os.path.join(K.MODELS_DIR, "route66", name + "_color.jpg")).convert("RGB"),
                     np.float32) / 255.0
    return verts, tris, np.array(uvs, np.float32), img


def elevation(model, view, ppm=PPM, rect=None):
    """The model seen square from one side: (image, (u0, v0) of its lower left corner in metres, ppm); rect
    (u0, v0, u1, v1) limits it to that rectangle."""
    verts, tris, uvs, img = model
    d, U = VIEWS[view]
    V = Vector((0, 0, 1))
    bvh = BVHTree.FromPolygons([tuple(v) for v in verts], tris)
    us = [v.dot(U) for v in verts]
    zs = [v.z for v in verts]
    u0, u1, z0, z1 = (min(us), max(us), min(zs), max(zs)) if rect is None else (rect[0], rect[2], rect[1], rect[3])
    depth = max(abs(v.dot(d)) for v in verts) + 5.0
    W, H = int(math.ceil((u1 - u0) * ppm)), int(math.ceil((z1 - z0) * ppm))
    out = np.full((H, W, 3), np.nan, np.float32)
    th, tw = img.shape[:2]
    for j in range(H):
        z = z1 - (j + 0.5) / ppm
        for i in range(W):
            u = u0 + (i + 0.5) / ppm
            o = U * u + V * z + d * depth
            loc, nrm, fi, dist = bvh.ray_cast(o, -d)
            if fi is None:
                continue
            a, b, c = (verts[k] for k in tris[fi])
            # barycentric weights of the hit
            v0, v1, v2 = b - a, c - a, loc - a
            d00, d01, d11 = v0.dot(v0), v0.dot(v1), v1.dot(v1)
            d20, d21 = v2.dot(v0), v2.dot(v1)
            den = d00 * d11 - d01 * d01
            if abs(den) < 1e-12:
                continue
            wb = (d11 * d20 - d01 * d21) / den
            wc = (d00 * d21 - d01 * d20) / den
            wa = 1 - wb - wc
            uv = uvs[fi][0] * wa + uvs[fi][1] * wb + uvs[fi][2] * wc
            px = min(max(uv[0] * tw - 0.5, 0), tw - 1.001)
            py = min(max((1 - uv[1]) * th - 0.5, 0), th - 1.001)
            x0, y0 = int(px), int(py)
            fx, fy = px - x0, py - y0
            out[j, i] = (img[y0, x0] * (1 - fx) * (1 - fy) + img[y0, x0 + 1] * fx * (1 - fy)
                         + img[y0 + 1, x0] * (1 - fx) * fy + img[y0 + 1, x0 + 1] * fx * fy)
    return out, (u0, z0), ppm


def tileable(a, blend=0.18):
    """Make an image tile both ways: each edge cross-faded with the band beyond the opposite edge."""
    h, w = a.shape[:2]
    bw, bh = max(2, int(w * blend)), max(2, int(h * blend))
    core = a[:, : w - bw].copy()
    t = np.linspace(0, 1, bw)[None, :, None]
    core[:, :bw] = a[:, w - bw:] * (1 - t) + a[:, :bw] * t
    a = core
    h, w = a.shape[:2]
    core = a[: h - bh].copy()
    t = np.linspace(0, 1, bh)[:, None, None]
    core[:bh] = a[h - bh:] * (1 - t) + a[:bh] * t
    return core


# name: (model, view, (u0, v0, u1, v1) in metres on that elevation, what it is). The rectangles were picked by eye
# on the elevations (--elevations) to hold only the one material. Names ending in _front/_back are whole faces of
# a part (the station's pumps), cut as they are rather than made to tile.
SWATCHES = {
    "red_paint": ("gas_station", "back", (-4.8, 3.2, -0.8, 3.65), "the red band under the coping: red paint, peeling"),
    "cream_plaster": ("gas_station", "back", (-2.0, 0.55, -1.0, 2.85), "the cream rendered wall, flaking"),
    "pump_front": ("gas_station", "front", (-4.64, 0.3, -3.99, 1.88), "a pump's front: cream panel, red frame, dials"),
    "pump_back": ("gas_station", "back", (2.33, 0.3, 2.93, 1.88), "a pump's back"),
    "teal_paint": ("motel_block", "front", (-11.5, 0.4, -11.0, 1.25), "a room door's teal paint"),
    "coral_plaster": ("motel_block", "front", (-7.7, 0.25, -5.95, 1.0), "the coral base band"),
    "brick": ("garage", "front", (3.8, 1.2, 4.6, 3.8), "red brick, running bond"),
    "blue_tank": ("water_tower", "front", (0.22, 13.3, 0.88, 14.1), "the tank's pale blue paint between seams, rust runs"),
}


def save(a, path, quality=92):
    a = np.nan_to_num(a, nan=0.5)
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(path, quality=quality)


def main(argv):
    el_dir = argv[argv.index("--elevations") + 1] if "--elevations" in argv else None
    os.makedirs(OUT, exist_ok=True)
    models = sorted({m for m, _, _, _ in SWATCHES.values()} | ({"gas_station", "diner", "motel_block", "garage",
                                                                "grain_elevator", "water_tower", "windmill"}
                                                               if el_dir else set()))
    for m in models:
        model = load(m)
        if el_dir:
            for v in VIEWS:
                el = elevation(model, v)
                os.makedirs(el_dir, exist_ok=True)
                save(el[0], os.path.join(el_dir, "%s_%s.jpg" % (m, v)))
                print("elevation", m, v, el[0].shape, "origin", tuple(round(x, 2) for x in el[1]))
        for name, (mm, v, rect, _) in SWATCHES.items():
            if mm != m:
                continue
            c = elevation(model, v, SW_PPM, rect)[0]
            whole = name.endswith(("_front", "_back"))
            save(c if whole else tileable(c), os.path.join(OUT, name + ".jpg"))
            print("swatch", name, c.shape)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
