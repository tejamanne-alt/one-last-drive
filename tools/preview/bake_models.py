"""
Bakes models into small files the look preview (render_look.py) draws as ComicToon draws them: each corner's position,
normal, vertex colour (sRGB, as the FBX stores it and the shader linearises it), UV0 (the atlas or the model's own
colour map), UV2 (x the part, y 1 on faces that read the model's own map), and which part it's on (1 the Rotor, with
its pivot; 2 the Leaves, drawn as ComicFoliage), plus 10 for a tree's ".LOD1" parts and 20 for its ".LOD2". Unity's axes.
Run with Blender's Python:

    <blender python> tools/preview/bake_models.py -- <out dir> <model>...

Writes <model>.bin (int count, then 16 floats a corner) and <model>.tex (the colour map's path, or empty).
"""
import os
import struct
import sys

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS = os.path.join(ROOT, "Assets", "OneLastDrive", "Resources", "Models")


def bake(name, kit, out_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, kit, name + ".fbx"))
    out = []
    for ob in bpy.context.scene.objects:
        if ob.type != "MESH":
            continue
        rotor = 1.0 if ob.name.startswith("Rotor") else (2.0 if ob.name.startswith("Leaves") else 0.0)
        rotor += 10.0 if ob.name.endswith(".LOD1") else (20.0 if ob.name.endswith(".LOD2") else 0.0)
        me = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        me.calc_loop_triangles()
        mw = ob.matrix_world
        m3 = mw.to_3x3()
        piv = mw.translation
        col = me.color_attributes[0] if me.color_attributes else None
        uv0 = me.uv_layers[0] if len(me.uv_layers) > 0 else None
        uv1 = me.uv_layers[1] if len(me.uv_layers) > 1 else None
        for tri in me.loop_triangles:
            for li in tri.loops:
                vi = me.loops[li].vertex_index
                p = mw @ me.vertices[vi].co
                n = (m3 @ (me.corner_normals[li].vector if hasattr(me, "corner_normals") else me.loops[li].normal)).normalized()
                c = (1.0, 1.0, 1.0)
                if col is not None:
                    d = col.data[li] if col.domain == "CORNER" else col.data[vi]
                    cc = d.color_srgb if hasattr(d, "color_srgb") else d.color
                    c = (cc[0], cc[1], cc[2])
                a = uv0.data[li].uv if uv0 is not None else (0.0, 0.0)
                b = uv1.data[li].uv if uv1 is not None else (0.0, 0.0)
                # Unity's axes: (x, y, z)_unity = (-bx, bz, -by)
                out.append((-p.x, p.z, -p.y, -n.x, n.z, -n.y, c[0], c[1], c[2], a[0], a[1], b[0], b[1], rotor, -piv.x, piv.z))
        ob.to_mesh_clear()
    with open(os.path.join(out_dir, name + ".bin"), "wb") as fh:
        fh.write(struct.pack("<i", len(out)))
        for row in out:
            fh.write(struct.pack("<16f", *row))
    tex = next((t for t in (os.path.join(MODELS, kit, name + "_color" + e) for e in (".png", ".jpg")) if os.path.exists(t)), "")
    with open(os.path.join(out_dir, name + ".tex"), "w") as fh:
        fh.write(tex)
    print("baked", name, len(out) // 3, "tris")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    out_dir = args[0]
    os.makedirs(out_dir, exist_ok=True)
    for n in args[1:]:
        kit = next((k for k in ("route66", "cars", "upgrades", "characters") if os.path.exists(os.path.join(MODELS, k, n + ".fbx"))), None)
        if kit is None:
            print("no model", n)
            continue
        bake(n, kit, out_dir)
