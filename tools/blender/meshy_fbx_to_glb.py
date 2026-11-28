"""Convert a Meshy textured FBX to a GLB with its textures inside, unchanged otherwise.

    python tools/blender/meshy_fbx_to_glb.py -- <in.fbx> <out.glb>   (with the bpy venv)
"""
import sys, bpy
src, dst = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
for m in bpy.data.materials:
    if not m.use_nodes:
        continue
    links = [(l.from_node.type, getattr(l.from_node, "image", None) and l.from_node.image.name, l.to_socket.name)
             for l in m.node_tree.links]
    print("material", m.name, links)
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_image_format="AUTO", export_materials="EXPORT",
                          export_texcoords=True, export_normals=True, export_apply=True)
print("wrote", dst)
