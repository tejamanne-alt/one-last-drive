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
the four wheels are cut out at their hubs (found by fitting a circle to each tyre), the hood, doors and front end are
cut out with dented copies for the damage swaps, glow discs go over the lamps, and the attach nodes are placed by
casting rays at the body.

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
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import kit_lib as K  # noqa: E402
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


def save_base_color(image, path, size):
    """Writes the colour map as a JPEG of ``size`` pixels square."""
    img = image.copy()
    if img.size[0] != size:
        img.scale(size, size)
    img.filepath_raw = path
    img.file_format = "JPEG"
    try:
        img.save(filepath=path, quality=90)
    except TypeError:
        img.save()
    bpy.data.images.remove(img)


def base_color_image(obj):
    for slot in obj.material_slots:
        m = slot.material
        if m is None or not m.use_nodes:
            continue
        for link in m.node_tree.links:
            if link.to_socket.name == "Base Color" and link.from_node.type == "TEX_IMAGE":
                return link.from_node.image
    raise RuntimeError("no base colour texture on %s" % obj.name)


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
    obj.data.shade_smooth()
    if hasattr(obj.data, "set_sharp_from_angle"):
        obj.data.set_sharp_from_angle(angle=math.radians(angle_deg))


def tri_count(objs):
    return K.triangle_count([o for o in objs if o.type == "MESH"])


# ------------------------------------------------------------------ cars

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


def dented_copy(obj, name, seed, amount, push=Vector((0, 0, 0)), crumple_axis=None, crumple_at=None, tilt=None):
    """A damaged twin: the same faces pushed in by smooth noise, optionally tipped and shoved."""
    me = obj.data.copy()
    me.name = name
    dup = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(dup)
    dup.location = obj.location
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
    """Lamp glow: discs for headlights, flat bars for tail lights; atlas white, emissive part."""
    b = MeshBuilder()
    for c, size, normal in centres:
        if kind == "head":
            b.cylinder(c, size, 0.006, "y", 16, color="#FFF2C8", part=K.PART_EMISSIVE)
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
    image = base_color_image(body)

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
    decimate(body, 16000)
    textured(body)
    smooth(body)

    pts = [v.co for v in body.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    half_w = max(abs(lo.x), abs(hi.x))
    track_x = 0.0
    tyre_pts = [p for p in pts if p.z < 0.03]
    if tyre_pts:
        track_x = sum(abs(p.x) for p in tyre_pts) / len(tyre_pts)

    # Wheels: everything inside the tyre's cylinder, out past the inner sidewall.
    inner = track_x - 0.17
    wheels = {}
    for nm, sx, yc, r in (("Wheel.FL", 1, yf, rf), ("Wheel.FR", -1, yf, rf), ("Wheel.RL", 1, yr, rr), ("Wheel.RR", -1, yr, rr)):
        hub = Vector((sx * track_x, yc, r))
        ids = faces_where(body, lambda c, n, hub=hub, sx=sx, r=r: sx * c.x > inner and math.hypot(c.y - hub.y, c.z - hub.z) < r * 1.02)
        w = split(body, ids, nm)
        set_origin(w, hub)
        wheels[nm] = (w, hub)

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
    glow("Light.Head", heads, "head")
    tail_z = (0.03 - (-0.2947)) * s
    tails = []
    for sx in (1, -1):
        x = sx * 0.1975 * s
        hit = ray(bvh, (x, rear_y + 1.0, tail_z), (0, -1, 0))
        yy = (hit.y if hit else rear_y - 0.12) + 0.004
        tails.append(((x, yy, tail_z), (0.16 * s, 0.032 * s), None))
    glow("Light.Tail", tails, "tail")

    def top(y):
        h = ray(bvh, (0, y, 4), (0, 0, -1))
        return h.z if h else 1.0

    def face(y_from, z, direction):
        h = ray(bvh, (0, y_from, z), (0, direction, 0))
        return h.y if h else y_from

    grille_y = face(front_y - 1, lamp_z, 1)
    roof_y = ws_base + 1.15
    nodes = {
        "Front": (0, front_y, 0.55),
        "Attach.Ram": (0, front_y + 0.06, 0.45),
        "Attach.Grille": (0, grille_y, lamp_z),
        "Attach.Hood": (0, front_y + 0.75, top(front_y + 0.75)),
        "Attach.Roof": (0, roof_y, top(roof_y)),
        "Attach.ArmorL": (half_w * 0.96, (door_y0 + door_y1) / 2, 0.62),
        "Attach.ArmorR": (-half_w * 0.96, (door_y0 + door_y1) / 2, 0.62),
        "Attach.Rear": (0, rear_y - 0.04, 0.45),
        "Attach.Cabin": (0, roof_y, 1.1),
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
    save_base_color(image, os.path.join(K.MODELS_DIR, "cars", tex + ".jpg"), 2048)
    e = dict(extra)
    e.update({
        "kind": "car", "wheel_radius": round(rf, 3), "wheel_radius_rear": round(rr, 3), "wheelbase": round(yr - yf, 3),
        "track": round(2 * track_x, 3), "wheels": 4, "texture": tex, "source": os.path.relpath(src, ROOT),
    })
    return K.export_model(name, "cars", display_name=display, extra=e, smooth=True)


# ------------------------------------------------------------------ characters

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


def import_character(name, height, display, extra, texture_px=2048, max_tris=None, prop=False, arm_clear=7.0):
    """``arm_clear``: how far out from straight down (degrees) the game hangs the upper arms, so the hands clear the
    body: a few degrees for most, wide for the bloater's belly and the brute's bulk (manifest ``arm_clear``)."""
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
    image = base_color_image(mesh)

    # Scale to height and bake every transform into the data, feet on the ground.
    bpy.context.view_layer.update()
    lo, hi = K.scene_bounds([mesh])
    k = height / (hi.z - lo.z)
    arm.scale = arm.scale * k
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
    save_base_color(image, os.path.join(K.MODELS_DIR, "characters", tex + ".jpg"), texture_px)
    e = dict(extra)
    e.update({"height": round(height, 3), "skinned": True, "arm_clear": arm_clear, "texture": tex,
              "source": os.path.relpath(src, ROOT)})
    return K.export_skinned(name, "characters", display, e, nodes)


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


def zombie(name, height, display, max_tris, arm_clear=7.0):
    """The infected: textures at 1024 and lean meshes, since dozens share the screen."""
    def build():
        return import_character(name, height, display, {"kind": "zombie", "skin": "#FFFFFF", "cloth": "#FFFFFF"},
                                texture_px=1024, max_tris=max_tris, arm_clear=arm_clear)
    return build


OVERRIDES = {
    ("cars", "vance_stallion_gt"): car_stallion,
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
}

for (kit, nm), fn in OVERRIDES.items():
    if not source(kit, nm):
        continue
    K.OVERRIDES[(kit, nm)] = fn
    if not any(md.name == nm for md in K.REGISTRY.get(kit, [])):
        K.REGISTRY.setdefault(kit, []).append(K.ModelDef(nm, kit, fn, "Meshy model"))
