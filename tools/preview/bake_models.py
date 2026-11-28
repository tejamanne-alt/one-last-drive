"""
Bakes the models the land's scenery uses into small files the land preview can draw (render_land.py): each model's
triangles with a colour per corner (its vertex colour times its colour map, sampled at the corner), its Rotor part
marked. Run with Blender's Python:  <blender python> tools/preview/bake_models.py -- <out dir> <model>...
"""
import os
import struct
import sys

import bpy
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS = os.path.join(ROOT, "Assets", "OneLastDrive", "Resources", "Models")


def image_pixels(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], np.float32).reshape(h, w, 4)[:, :, :3]
    return px, w, h


def bake(name, kit, out_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, kit, name + ".fbx"))
    tex = None
    for cand in (os.path.join(MODELS, kit, name + "_color.jpg"), os.path.join(MODELS, "..", "Atlases", "shared_atlas.png")):
        if os.path.exists(cand):
            tex = image_pixels(cand)
            break
    out = []
    for ob in bpy.context.scene.objects:
        if ob.type != "MESH":
            continue
        rotor = 1.0 if ob.name.startswith("Rotor") else 0.0
        me = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        me.calc_loop_triangles()
        mw = ob.matrix_world
        piv = ob.matrix_world.translation
        col = me.color_attributes[0] if me.color_attributes else None
        uv = me.uv_layers[0] if me.uv_layers else None
        for tri in me.loop_triangles:
            for li in tri.loops:
                v = me.vertices[me.loops[li].vertex_index]
                p = mw @ v.co
                n = (mw.to_3x3() @ tri.normal).normalized() if tri.use_smooth is False else (mw.to_3x3() @ v.normal).normalized()
                c = (1.0, 1.0, 1.0)
                if col is not None:
                    cc = col.data[li].color if col.domain == "CORNER" else col.data[me.loops[li].vertex_index].color
                    c = (cc[0], cc[1], cc[2])
                if tex is not None and uv is not None:
                    px, w, h = tex
                    u, vv = uv.data[li].uv
                    x = min(w - 1, max(0, int(u % 1.0 * w)))
                    y = min(h - 1, max(0, int(vv % 1.0 * h)))
                    t = px[y, x]
                    c = (c[0] * t[0], c[1] * t[1], c[2] * t[2])
                # Unity's axes: (x, y, z)_unity = (-bx, bz, -by)
                out.append((-p.x, p.z, -p.y, -n.x, n.z, -n.y, c[0], c[1], c[2], rotor, -piv.x, piv.z, -piv.y))
        ob.to_mesh_clear() if hasattr(ob, "to_mesh_clear") else None
    with open(os.path.join(out_dir, name + ".bin"), "wb") as fh:
        fh.write(struct.pack("<i", len(out)))
        for row in out:
            fh.write(struct.pack("<13f", *row))
    print("baked", name, len(out) // 3, "tris")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    out_dir = args[0]
    os.makedirs(out_dir, exist_ok=True)
    for n in args[1:]:
        kit = next((k for k in ("route66", "cars", "upgrades") if os.path.exists(os.path.join(MODELS, k, n + ".fbx"))), None)
        if kit is None:
            print("no model", n)
            continue
        bake(n, kit, out_dir)
