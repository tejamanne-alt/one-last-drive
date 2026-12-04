"""Render preview contact sheets of every exported model.

Each model is re-imported from its FBX (so the sheet shows what Unity will
get), given a preview material that mimics the game shader (vertex colour x
atlas, paint/skin/cloth tints from the manifest, emissive and glass parts),
rendered with Cycles on the CPU, and tiled into ``docs/previews/<kit>.png``.

    python tools/blender/render_previews.py              # every kit
    python tools/blender/render_previews.py --kit cars   # one kit
    python tools/blender/render_previews.py --damaged    # cars with damage swaps

Swap meshes (``*.Damaged``, ``Windshield.Cracked``) are hidden unless
``--damaged`` is given, in which case the intact twins are hidden instead.
"""

from __future__ import annotations

import argparse
import glob
import json
import math
import os
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import kit_lib as K  # noqa: E402

TILE_W = 320
TILE_H = 240
LABEL_H = 22
COLS = 5
PAPER = (244, 238, 222)


def _hex_linear(h):
    r, g, b, a = K.hex_rgb(h)

    def lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (lin(r), lin(g), lin(b), 1.0)


def preview_material(manifest, night=False):
    mat = bpy.data.materials.new("Preview_" + manifest["name"])
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    n = nt.nodes
    link = nt.links.new

    out = n.new("ShaderNodeOutputMaterial")
    attr = n.new("ShaderNodeAttribute")
    attr.attribute_type = "GEOMETRY"
    attr.attribute_name = "Col"
    uv0 = n.new("ShaderNodeUVMap")
    uv0.uv_map = "UVMap"
    tex = n.new("ShaderNodeTexImage")
    img = bpy.data.images.load(K.ATLAS_PATH, check_existing=True)
    tex.image = img
    tex.interpolation = "Closest"
    link(uv0.outputs["UV"], tex.inputs["Vector"])
    uvp = n.new("ShaderNodeUVMap")
    uvp.uv_map = "UVPart"
    sep = n.new("ShaderNodeSeparateXYZ")
    link(uvp.outputs["UV"], sep.inputs["Vector"])

    def mask(value):
        m = n.new("ShaderNodeMath")
        m.operation = "COMPARE"
        link(sep.outputs["X"], m.inputs[0])
        m.inputs[1].default_value = value
        m.inputs[2].default_value = 0.25
        return m.outputs[0]

    def mul(a, b):
        m = n.new("ShaderNodeMix")
        m.data_type = "RGBA"
        m.blend_type = "MULTIPLY"
        m.inputs["Factor"].default_value = 1.0
        link(a, m.inputs[6])
        if isinstance(b, tuple):
            m.inputs[7].default_value = b
        else:
            link(b, m.inputs[7])
        return m.outputs[2]

    def tint(col_out, hexcol, mask_out):
        m = n.new("ShaderNodeMix")
        m.data_type = "RGBA"
        m.blend_type = "MULTIPLY"
        link(mask_out, m.inputs["Factor"])
        link(col_out, m.inputs[6])
        m.inputs[7].default_value = _hex_linear(hexcol)
        return m.outputs[2]

    detail = tex.outputs["Color"]
    if manifest.get("texture"):
        # A textured model (Meshy): faces with UVPart.y = 1 read its own colour map, as ComicToon does.
        mtex = n.new("ShaderNodeTexImage")
        tex_path = os.path.join(K.MODELS_DIR, manifest["kit"], manifest["texture"])
        tex_path += ".png" if os.path.exists(tex_path + ".png") else ".jpg"     # .png: leaf cards with alpha (r66_trees)
        mtex.image = bpy.data.images.load(tex_path, check_existing=True)
        link(uv0.outputs["UV"], mtex.inputs["Vector"])
        pick = n.new("ShaderNodeMix")
        pick.data_type = "RGBA"
        link(sep.outputs["Y"], pick.inputs["Factor"])
        link(tex.outputs["Color"], pick.inputs[6])
        link(mtex.outputs["Color"], pick.inputs[7])
        detail = pick.outputs[2]
    base = mul(attr.outputs["Color"], detail)
    base = tint(base, manifest.get("paint", "#FFFFFF"), mask(1))
    base = tint(base, manifest.get("skin", "#FFFFFF"), mask(4))
    base = tint(base, manifest.get("cloth", "#FFFFFF"), mask(5))

    bsdf = n.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.65
    link(base, bsdf.inputs["Base Color"])
    glow = mask(2)
    if manifest.get("texture"):
        # Its surface map (green roughness, blue metal) and normal map on the textured faces, as ComicToon reads them.
        stem = os.path.join(K.MODELS_DIR, manifest["kit"], manifest["texture"][:-len("_color")])
        if os.path.exists(stem + "_surface.jpg"):
            stex = n.new("ShaderNodeTexImage")
            stex.image = bpy.data.images.load(stem + "_surface.jpg", check_existing=True)
            stex.image.colorspace_settings.name = "Non-Color"
            link(uv0.outputs["UV"], stex.inputs["Vector"])
            sc = n.new("ShaderNodeSeparateColor")
            link(stex.outputs["Color"], sc.inputs["Color"])
            for chan, socket, default in (("Green", "Roughness", 0.65), ("Blue", "Metallic", 0.0)):
                mx = n.new("ShaderNodeMix")
                link(sep.outputs["Y"], mx.inputs["Factor"])
                mx.inputs[2].default_value = default
                link(sc.outputs[chan], mx.inputs[3])
                link(mx.outputs[0], bsdf.inputs[socket])
            if manifest.get("lenses"):
                # A vehicle's lamps' lenses, marked in its surface map's red: they glow as ComicToon lights them.
                lens = n.new("ShaderNodeMapRange")
                lens.inputs["From Min"].default_value = 0.1
                link(sc.outputs["Red"], lens.inputs["Value"])
                either = n.new("ShaderNodeMath")
                either.operation = "MAXIMUM"
                link(glow, either.inputs[0])
                link(lens.outputs[0], either.inputs[1])
                glow = either.outputs[0]
        if os.path.exists(stem + "_normal.jpg"):
            ntex = n.new("ShaderNodeTexImage")
            ntex.image = bpy.data.images.load(stem + "_normal.jpg", check_existing=True)
            ntex.image.colorspace_settings.name = "Non-Color"
            link(uv0.outputs["UV"], ntex.inputs["Vector"])
            nm = n.new("ShaderNodeNormalMap")
            nm.uv_map = "UVMap"
            link(ntex.outputs["Color"], nm.inputs["Color"])
            link(sep.outputs["Y"], nm.inputs["Strength"])
            link(nm.outputs["Normal"], bsdf.inputs["Normal"])
    glass = n.new("ShaderNodeBsdfPrincipled")
    glass.inputs["Roughness"].default_value = 0.08
    glass.inputs["Metallic"].default_value = 0.2
    link(mul(base, (0.55, 0.6, 0.65, 1.0)), glass.inputs["Base Color"])
    emit = n.new("ShaderNodeEmission")
    emit.inputs["Strength"].default_value = 2.5
    link(base, emit.inputs["Color"])

    mix_glass = n.new("ShaderNodeMixShader")
    link(mask(3), mix_glass.inputs["Fac"])
    link(bsdf.outputs[0], mix_glass.inputs[1])
    link(glass.outputs[0], mix_glass.inputs[2])
    mix_emit = n.new("ShaderNodeMixShader")
    link(glow, mix_emit.inputs["Fac"])
    link(mix_glass.outputs[0], mix_emit.inputs[1])
    link(emit.outputs[0], mix_emit.inputs[2])
    surface = mix_emit.outputs[0]
    if manifest.get("texture") and tex_path.endswith(".png"):
        # Cut out by the map's alpha at 0.5, as ComicFoliage cuts its cards.
        cut = n.new("ShaderNodeMath")
        cut.operation = "GREATER_THAN"
        link(mtex.outputs["Alpha"], cut.inputs[0])
        cut.inputs[1].default_value = 0.5
        clear = n.new("ShaderNodeBsdfTransparent")
        mix_cut = n.new("ShaderNodeMixShader")
        link(cut.outputs[0], mix_cut.inputs["Fac"])
        link(clear.outputs[0], mix_cut.inputs[1])
        link(surface, mix_cut.inputs[2])
        surface = mix_cut.outputs[0]
    link(surface, out.inputs["Surface"])
    return mat


def setup_render(path):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 14
    sc.cycles.use_denoising = True
    try:
        sc.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception:
        pass
    sc.cycles.max_bounces = 3
    sc.render.resolution_x = TILE_W
    sc.render.resolution_y = TILE_H
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.filepath = path
    sc.view_settings.view_transform = "Standard"
    # No ink: the game draws none (owner, 2 Dec 2026: "Don't use those sketch markings"), so neither do its previews.
    sc.render.use_freestyle = False
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.78, 0.8, 0.85, 1)
    bg.inputs["Strength"].default_value = 0.75
    sc.world = world


def frame_camera(objs):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o.type != "MESH" or o.hide_render:
            continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    ctr = (lo + hi) / 2
    # front-left three-quarter view: the model faces -Y, its left is +X
    d = Vector((0.85, -1.0, 0.55)).normalized()
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    radius = (hi - lo).length
    cam.location = ctr + d * (radius * 3 + 5)
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    bpy.context.view_layer.update()
    inv = cam.matrix_world.inverted()
    xs = []
    ys = []
    for x in (lo.x, hi.x):
        for y in (lo.y, hi.y):
            for z in (lo.z, hi.z):
                p = inv @ Vector((x, y, z))
                xs.append(p.x)
                ys.append(p.y)
    w = max(xs) - min(xs)
    h = max(ys) - min(ys)
    aspect = TILE_W / TILE_H
    if aspect >= 1.0:
        cam_data.ortho_scale = max(w, h * aspect) * 1.12
    else:
        cam_data.ortho_scale = max(h, w / aspect) * 1.12
    cam_data.shift_x = ((max(xs) + min(xs)) / 2) / cam_data.ortho_scale
    cam_data.shift_y = ((max(ys) + min(ys)) / 2) / cam_data.ortho_scale
    cam_data.clip_end = radius * 10 + 50
    bpy.context.scene.camera = cam
    # sun from the front-left, plus a soft fill
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3.2
    sun.angle = math.radians(8)
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    bpy.context.scene.collection.objects.link(so)
    # shadow catcher ground, 2 mm under the model: a flat decal (the oil slick) lies at 0 and the game lifts it, so a
    # ground at 0 would fight it, triangle by triangle
    bpy.ops.mesh.primitive_plane_add(size=max(radius * 6, 4), location=(ctr.x, ctr.y, min(0.0, lo.z) - 0.002))
    ground = bpy.context.active_object
    ground.is_shadow_catcher = True
    return cam


def render_model(fbx, manifest, out_png, damaged=False):
    K.reset_scene()
    bpy.ops.import_scene.fbx(filepath=fbx, axis_forward="-Z", axis_up="Y", use_custom_normals=True)
    objs = [o for o in bpy.context.scene.objects]
    mat = preview_material(manifest)
    names = {o.name for o in objs}
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
            swap = o.name.endswith(".Damaged") or o.name.endswith(".Cracked") or ".LOD" in o.name
            twin = (o.name + ".Damaged") in names or (o.name + ".Cracked") in names
            o.hide_render = (swap and not damaged) or (twin and damaged)
            if o.name == "Roof" and damaged:
                o.hide_render = True
    setup_render(out_png)
    frame_camera(objs)
    bpy.ops.render.render(write_still=True)


def contact_sheet(kit, tiles, out_path):
    from PIL import Image, ImageDraw, ImageFont

    rows = (len(tiles) + COLS - 1) // COLS
    sheet = Image.new("RGB", (COLS * TILE_W, rows * (TILE_H + LABEL_H) + 30), PAPER)
    draw = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 13)
        title = ImageFont.truetype("DejaVuSans-Bold.ttf", 16)
    except Exception:
        font = ImageFont.load_default()
        title = font
    draw.text((8, 6), "One Last Drive  -  %s kit  (%d models)" % (kit, len(tiles)), fill=(40, 30, 25), font=title)
    for i, (png, label) in enumerate(tiles):
        r, c = divmod(i, COLS)
        x = c * TILE_W
        y = 30 + r * (TILE_H + LABEL_H)
        im = Image.open(png).convert("RGBA")
        sheet.paste(im, (x, y), im)
        draw.rectangle([x, y, x + TILE_W - 1, y + TILE_H + LABEL_H - 1], outline=(200, 190, 170))
        draw.text((x + 6, y + TILE_H + 3), label, fill=(40, 30, 25), font=font)
    sheet = sheet.quantize(colors=160, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    sheet.save(out_path, optimize=True)
    print("sheet ->", os.path.relpath(out_path), "%.0f KB" % (os.path.getsize(out_path) / 1024))


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--kit", action="append")
    ap.add_argument("--only", nargs="*")
    ap.add_argument("--damaged", action="store_true", help="cars only: show the damage swaps")
    ap.add_argument("--out", help="override output png (single kit)")
    args = ap.parse_args(argv)
    kits = args.kit or ["cars", "characters", "route66", "upgrades"]
    tmp = tempfile.mkdtemp(prefix="old_previews_")
    for kit in kits:
        kit_json = os.path.join(K.MODELS_DIR, kit, kit + "_kit.json")
        if os.path.exists(kit_json) and not args.only:
            with open(kit_json) as fh:
                names = [m["name"] for m in json.load(fh)["models"]]
        else:
            names = sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(K.MODELS_DIR, kit, "*.fbx")))
        if args.only:
            names = [n for n in names if n in args.only]
        tiles = []
        for name in names:
            fbx = os.path.join(K.MODELS_DIR, kit, name + ".fbx")
            with open(os.path.join(K.MODELS_DIR, kit, name + ".json")) as fh:
                manifest = json.load(fh)
            png = os.path.join(tmp, "%s_%s.png" % (kit, name))
            render_model(fbx, manifest, png, damaged=args.damaged)
            tiles.append((png, "%s  (%d tris)" % (name, manifest["triangles"])))
            print("  rendered", name)
        suffix = "_damaged" if args.damaged else ""
        out = args.out or os.path.join(K.PREVIEWS_DIR, kit + suffix + ".png")
        contact_sheet(kit + (" damaged" if args.damaged else ""), tiles, out)


if __name__ == "__main__":
    main()
