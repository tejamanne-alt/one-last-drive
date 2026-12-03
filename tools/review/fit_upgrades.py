"""
Renders each vehicle with its upgrades bolted on the way VehicleView bolts them: each at its Attach.* point, the door
armour, the window bars (one frame each side, leant in with the glass) and the windscreen guard scaled from their own
spans to the ones the vehicle's "fit" gives
(kit_lib.upgrade_fit, measured here on the exported model, as the export measures it). For checking how the upgrades
sit on every car without a Unity run (the owner, 3 Dec 2026: "Take care of other props").

    python tools/review/fit_upgrades.py -- <out_dir> [car ...]        (with the bpy venv)

Writes <out_dir>/<car>.jpg: the plough, door armour, cage, windscreen guard, spotlight, scoop and oil dropper from the
front left, the side and the back right; and the spiked bumper, grille guard, harpoon and nitrous from the front left.
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "blender"))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
sys.argv = [sys.argv[0]]

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import kit_lib as K  # noqa: E402
import render_previews as RP  # noqa: E402
from PIL import Image  # noqa: E402

W, H = 640, 400
LOADOUTS = [
    [("plow_blade", "Attach.Ram", None), ("armor_plate_l", "Attach.ArmorL", "armor"),
     ("armor_plate_r", "Attach.ArmorR", "armor"), ("cage_windows", "Attach.Cabin", "cage"),
     ("cage_windshield", "Attach.Windshield", "windshield"), ("roof_spotlight", "Attach.Roof", None),
     ("turbo_scoop", "Attach.Hood", None), ("oil_dropper", "Attach.Rear", None)],
    [("spiked_bumper", "Attach.Ram", None), ("reinforced_grille", "Attach.Grille", None),
     ("harpoon_launcher", "Attach.Roof", None), ("nitrous_tanks", "Attach.Rear", None)],
]
VIEWS = [Vector((0.85, -1.0, 0.45)), Vector((1.0, 0.0, 0.12)), Vector((-0.85, 1.0, 0.5))]


def manifest(kit, name):
    with open(os.path.join(K.MODELS_DIR, kit, name + ".json")) as fh:
        return json.load(fh)


def load(kit, name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(K.MODELS_DIR, kit, name + ".fbx"), axis_forward="-Z", axis_up="Y",
                             use_custom_normals=True)
    objs = [o for o in bpy.data.objects if o not in before]
    mat = RP.preview_material(manifest(kit, name))
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
    return objs


def bolt(model, node, size, offset=(0.0, 0.0, 0.0), lean=0.0, mirror=False):
    """As VehicleView.Bolt and Fit: at the node, unturned, scaled from the model's spans to ``size`` (Unity axes)."""
    at = bpy.data.objects.get(node)
    if at is None or not os.path.exists(os.path.join(K.MODELS_DIR, "upgrades", model + ".fbx")):
        print("  no", node if at is None else model)
        return []
    objs = load("upgrades", model)
    m = manifest("upgrades", model)
    have = m.get("spans") or m["size"]
    s = [1.0, 1.0, 1.0]
    for i in range(3):
        if size and size[i] > 0 and have[i] > 0:
            s[i] = size[i] / have[i]
    root = bpy.data.objects.new("Bolt." + model, None)
    bpy.context.scene.collection.objects.link(root)
    root.location = at.matrix_world.translation + Vector(offset)
    root.rotation_euler = (0.0, math.radians(lean), 0.0)
    root.scale = (-s[0] if mirror else s[0], s[2], s[1])          # Unity (x, y, z) is Blender (x, z, y) in size
    for o in objs:
        if o.parent is None:
            o.parent = root
    return objs


def view(objs, d, out):
    lo, hi = K.scene_bounds([o for o in objs if o.type == "MESH" and not o.hide_render])
    ctr = (lo + hi) / 2
    radius = (hi - lo).length
    cam = bpy.data.objects.get("FitCam")
    if cam is None:
        cam = bpy.data.objects.new("FitCam", bpy.data.cameras.new("FitCam"))
        bpy.context.scene.collection.objects.link(cam)
        cam.data.type = "ORTHO"
    d = d.normalized()
    cam.location = ctr + d * (radius * 3 + 5)
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    bpy.context.view_layer.update()
    inv = cam.matrix_world.inverted()
    pts = [inv @ Vector((x, y, z)) for x in (lo.x, hi.x) for y in (lo.y, hi.y) for z in (lo.z, hi.z)]
    xs, ys = [p.x for p in pts], [p.y for p in pts]
    cam.data.ortho_scale = max(max(xs) - min(xs), (max(ys) - min(ys)) * W / H) * 1.08
    cam.data.shift_x = (max(xs) + min(xs)) / 2 / cam.data.ortho_scale
    cam.data.shift_y = (max(ys) + min(ys)) / 2 / cam.data.ortho_scale
    cam.data.clip_end = radius * 10 + 50
    bpy.context.scene.camera = cam
    bpy.context.scene.render.filepath = out
    bpy.ops.render.render(write_still=True)


def car(name, out_dir):
    tiles = []
    for k, loadout in enumerate(LOADOUTS):
        K.reset_scene()
        objs = load("cars", name)
        for o in objs:
            swap = o.name.endswith((".Damaged", ".Cracked")) or ".LOD" in o.name
            o.hide_render = swap
        fit = K.upgrade_fit(objs) or {}
        if k == 0:
            print(name, json.dumps(fit), flush=True)
        for model, node, key in loadout:
            if model == "cage_windows":     # a frame each side, leant in with the glass (VehicleView.SetUpgrades)
                c = fit.get("cage") or [0.0, 0.0, 0.0]
                if c[2] > 0:
                    for side in (1, -1):    # Blender +X is the car's left
                        objs += bolt(model, node, [0.0, c[1], c[2]], (side * c[0] / 2, 0.0, 0.0),
                                     -side * fit["cage_lean"], side < 0)
                continue
            objs += bolt(model, node, fit.get(key) if key else None)
        RP.setup_render(os.path.join(out_dir, "_t.png"))
        sc = bpy.context.scene
        sc.render.resolution_x, sc.render.resolution_y = W, H
        sc.cycles.samples = 12
        sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
        sun.data.energy = 3.2
        sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
        sc.collection.objects.link(sun)
        bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -0.002))
        bpy.context.active_object.is_shadow_catcher = True
        for i, d in enumerate(VIEWS if k == 0 else VIEWS[:1]):
            png = os.path.join(out_dir, "_%s_%d_%d.png" % (name, k, i))
            view(objs, d, png)
            tiles.append(png)
    sheet = Image.new("RGB", (W * 2, H * 2), (236, 232, 222))
    for i, png in enumerate(tiles):
        im = Image.open(png).convert("RGBA")
        sheet.paste(im, ((i % 2) * W, (i // 2) * H), im)
        os.remove(png)
    sheet.save(os.path.join(out_dir, name + ".jpg"), quality=85)


def main():
    out = os.path.abspath(ARGS[0])
    os.makedirs(out, exist_ok=True)
    names = ARGS[1:] or [m["name"] for m in manifest("cars", "cars_kit")["models"]
                         if any(n.startswith("Wheel.F") for n in manifest("cars", m["name"]).get("nodes", {}))]
    for n in names:
        car(n, out)


main()
