"""Re-import every exported FBX and check it against the asset contract.

    python tools/blender/verify_exports.py            # all kits
    python tools/blender/verify_exports.py --kit cars

Checks, per model:
* required node names exist (per kit, see REQUIRED below);
* every mesh has exactly two UV layers, the second ("UVPart") holding whole
  part indices 0..5, 7 or 8, a ``Col`` vertex colour layer and the single material
  ``OLD_Shared``;
* the model faces -Y (its Front node, if any, has y < 0) and sits on the
  ground (lowest point ~0, except upgrades which hang off attach points);
* wheels have their origin at the hub (mesh centre = origin, origin height =
  wheel radius);
* the manifest's node positions and size agree with the FBX (Unity space).

Exits non-zero on any failure.
"""

from __future__ import annotations

import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import kit_lib as K  # noqa: E402

CAR_NODES = [
    "Body", "Wheel.FL", "Wheel.FR", "Wheel.RL", "Wheel.RR", "Hood", "Hood.Damaged", "Windshield", "Windshield.Cracked",
    "Door.L", "Door.L.Damaged", "Door.R", "Door.R.Damaged", "Bumper.F", "Bumper.F.Damaged", "Light.Head", "Light.Tail",
    "Front", "Attach.Ram", "Attach.Grille", "Attach.Hood", "Attach.Roof", "Attach.ArmorL", "Attach.ArmorR", "Attach.Rear",
    "Attach.Cabin", "Attach.Windshield", "Attach.Seat.Driver", "Attach.Seat.Passenger", "Attach.Headlight.L", "Attach.Headlight.R", "Attach.Exhaust",
]
CHAR_NODES = ["Torso", "Head", "Arm.L", "Arm.R", "Leg.L", "Leg.R"]
REQUIRED = {
    "rust_saints_bike": [n for n in CAR_NODES if n not in ("Wheel.FR", "Wheel.RR")] + ["Attach.Grip.L", "Attach.Grip.R", "Attach.Peg.L", "Attach.Peg.R"],
    "coronet_skyliner": CAR_NODES + ["Roof"],
    "rust_saints_towrig": CAR_NODES + ["Hook", "WeakPoint.TankL", "WeakPoint.TankR", "WeakPoint.Winch", "Wheel.RL2", "Wheel.RR2"],
    "halvorsen_titan18": CAR_NODES + ["Wheel.RL2", "Wheel.RR2", "Attach.Hitch"],
    "halvorsen_trailer": ["Body", "Wheel.RL", "Wheel.RR", "Wheel.RL2", "Wheel.RR2", "Front", "Attach.Hitch"],
    # Six wheels, the blade and the ripper cut out (owner, 3 Dec 2026: "the heavy vehicle's wheels, attacking parts are
    # not functioning"); no hood, doors, bumper or tail lamps to swap.
    "dust_kings_grader": ["Body", "Front", "Wheel.FL", "Wheel.FR", "Wheel.RL", "Wheel.RR", "Wheel.RL2", "Wheel.RR2",
                          "Blade", "Ripper", "Light.Head", "Attach.Seat.Driver", "Attach.Exhaust"],
    "wreck_sedan": ["Body", "Front"],
    "wreck_van": ["Body", "Front"],
    "wreck_taxi": ["Body", "Front"],
    "wreck_compact": ["Body", "Front"],
    "wreck_vintage": ["Body", "Front"],
    "june": CHAR_NODES + ["Prop.Sketchbook"],
    "windmill": ["Body", "Rotor"],
    "corn_patch": ["Leaves", "Leaves.LOD1", "Leaves.LOD2"],          # all leaf cards, no wood (r66_trees.py)
    "verge_grass": ["Leaves", "Leaves.LOD2"],                         # no middle version: the game never drew it
    "grass_tuft": ["Leaves"],                                          # whole to its 70 m reach (r66_trees.grass_run)
    "prairie_grass": ["Leaves", "Leaves.LOD2"],
    "grass_tuft_prairie": ["Leaves"],
    "grass_bunch_desert": ["Leaves"],
    "tree_cottonwood": ["Body", "Leaves", "Body.LOD1", "Leaves.LOD1", "Leaves.LOD2"],
    "tree_dead": ["Body", "Leaves", "Body.LOD1", "Leaves.LOD1", "Leaves.LOD2"],
    "tree_cedar": ["Body", "Leaves", "Body.LOD1", "Leaves.LOD1", "Leaves.LOD2"],
    "bush": ["Body", "Leaves", "Body.LOD1", "Leaves.LOD1", "Leaves.LOD2"],
}
KIT_DEFAULT = {"cars": CAR_NODES, "characters": CHAR_NODES, "route66": ["Body"], "upgrades": ["Body"]}
# Models fitted from Meshy (manifest "source"): cars have no windscreen swap (its glass is in the texture) and the
# wheels Meshy gave them (the tow rig has four, not six); characters are skinned humanoids, checked by bone instead
# of puppet part.
MESHY_SKIP = ("Windshield", "Windshield.Cracked", "Wheel.RL2", "Wheel.RR2", "Roof")
HUMAN_BONES = ["Hips", "Spine", "Chest", "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm",
               "RightLowerArm", "RightHand", "LeftUpperLeg", "LeftLowerLeg", "RightUpperLeg", "RightLowerLeg"]
MANIFEST_KEYS = {"name", "kit", "display_name", "size", "nodes", "triangles"}
CAR_KEYS = {"brand", "paint", "wheel_radius", "wheelbase", "track", "wheels"}


def check_model(kit, name):
    errors = []
    fbx = os.path.join(K.MODELS_DIR, kit, name + ".fbx")
    with open(os.path.join(K.MODELS_DIR, kit, name + ".json")) as fh:
        man = json.load(fh)
    K.reset_scene()
    bpy.ops.import_scene.fbx(filepath=fbx, axis_forward="-Z", axis_up="Y")
    bpy.context.view_layer.update()
    objs = {o.name: o for o in bpy.context.scene.objects}
    skinned = bool(man.get("skinned"))
    textured = "texture" in man
    arm = next((o for o in objs.values() if o.type == "ARMATURE"), None)
    bones = {}
    if arm is not None:
        bones = {b.name: arm.matrix_world @ b.head_local for b in arm.data.bones}

    if skinned:
        required = [n for n in REQUIRED.get(name, []) if n not in CHAR_NODES]
        if arm is None:
            errors.append("skinned model has no armature")
        for b in HUMAN_BONES:
            if b not in bones:
                errors.append("missing bone %s" % b)
    elif "source" in man and kit == "cars":
        required = [n for n in REQUIRED.get(name, CAR_NODES) if n not in MESHY_SKIP]
    else:
        required = REQUIRED.get(name, KIT_DEFAULT[kit])
    for n in required:
        if n not in objs:
            errors.append("missing node %s" % n)
    # The colour map: a .jpg, or a .png where the model needs its alpha (the trees' and corn's leaf cards, r66_trees.py).
    if textured and not any(os.path.exists(os.path.join(K.MODELS_DIR, kit, man["texture"] + e)) for e in (".jpg", ".png")):
        errors.append("texture %s.jpg or .png not beside the model" % man["texture"])
    # Animated models (the infected): every clip the manifest lists goes out as a take ("Armature|<clip>").
    takes = {act.name.split("|")[-1] for act in bpy.data.actions}
    for clip in man.get("clips", {}):
        if clip not in takes:
            errors.append("clip %s missing from the FBX (takes: %s)" % (clip, sorted(takes)))

    missing = MANIFEST_KEYS - set(man)
    if kit == "cars" and man.get("kind") not in ("wreck", "trailer") and "Wheel.FL" in required:
        missing |= CAR_KEYS - set(man)
    if kit == "characters" and "height" not in man:
        missing.add("height")
    if kit == "route66" and "footprint" not in man:
        missing.add("footprint")
    if "Attach.Windshield" in required:    # placed with the upgrades' fit (kit_lib.upgrade_fit)
        missing |= {"fit"} - set(man)
    if missing:
        errors.append("manifest missing %s" % sorted(missing))

    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs.values():
        if o.type != "MESH":
            continue
        me = o.data
        uvs = [uv.name for uv in me.uv_layers]
        if len(uvs) != 2 or uvs[1] != "UVPart":
            errors.append("%s: uv layers %s" % (o.name, uvs))
        else:
            vals = set()
            data = me.uv_layers[1].data
            ys = (0.0, 1.0) if textured else (0.0,)   # UVPart.y = 1 marks a textured face
            for d in data:
                vals.add(round(d.uv[0], 3))
                if min(abs(d.uv[1] - y) for y in ys) > 1e-4:
                    errors.append("%s: UVPart.y %s" % (o.name, "not 0 or 1" if textured else "not 0"))
                    break
            bad = [v for v in vals if v not in (0.0, 1.0, 2.0, 3.0, 4.0, 5.0, 7.0, 8.0)]
            if bad:
                errors.append("%s: part indices %s" % (o.name, sorted(vals)))
        if not me.color_attributes:
            errors.append("%s: no vertex colours" % o.name)
        mats = [m.name for m in me.materials if m]
        if mats != ["OLD_Shared"]:
            errors.append("%s: materials %s" % (o.name, mats))
        for v in me.vertices:
            w = o.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))

    if kit != "upgrades" and abs(lo.z) > 0.06:
        errors.append("not on the ground: min z = %.3f" % lo.z)
    front = objs.get("Front")
    if front is not None and front.matrix_world.translation.y >= 0:
        errors.append("Front marker is not at -Y")
    size_b = hi - lo
    size_u = [size_b.x, size_b.z, size_b.y]
    if any(abs(a - b) > 0.01 for a, b in zip(size_u, man["size"])):
        errors.append("size %s != manifest %s" % ([round(x, 3) for x in size_u], man["size"]))

    for n, pos in man["nodes"].items():
        o = objs.get(n)
        if o is None and n in bones:
            u = K.to_unity(bones[n])
        elif o is None:
            errors.append("manifest node %s not in FBX" % n)
            continue
        else:
            u = K.to_unity(o.matrix_world.translation)
        if any(abs(a - b) > 0.002 for a, b in zip(u, pos)):
            errors.append("node %s at %s, manifest says %s" % (n, [round(x, 3) for x in u], pos))

    for n, o in objs.items():
        if not n.startswith("Wheel.") or o.type != "MESH":
            continue
        ws = [o.matrix_world @ v.co for v in o.data.vertices]
        c = (Vector((min(w.x for w in ws), min(w.y for w in ws), min(w.z for w in ws))) +
             Vector((max(w.x for w in ws), max(w.y for w in ws), max(w.z for w in ws)))) / 2
        org = o.matrix_world.translation
        r = man.get("wheel_radius") if n.startswith("Wheel.F") else man.get("wheel_radius_rear", man.get("wheel_radius"))
        if "source" in man and r:
            # A Meshy wheel can't always be cut out whole (a fender over its top, a swing arm across its front): its
            # bottom must touch the ground and at least one of its front and back edges sit a radius from the hub.
            y0, y1 = min(w.y for w in ws), max(w.y for w in ws)
            edge = min(abs(org.y - y0 - r), abs(y1 - org.y - r))
            if min(w.z for w in ws) > 0.03 + 0.06 * r or edge > 0.02 + 0.06 * r:
                errors.append("%s hub %s does not fit its tyre (edges %.3f..%.3f, radius %.3f)" % (
                    n, tuple(round(x, 3) for x in org), y0, y1, r))
        elif abs(c.y - org.y) > 0.02 or abs(c.z - org.z) > 0.02:
            errors.append("%s origin %s is not at the hub %s" % (n, tuple(round(x, 3) for x in org), tuple(round(x, 3) for x in c)))
        if r and abs(org.z - r) > 0.03:
            errors.append("%s hub height %.3f != radius %.3f" % (n, org.z, r))
    return errors, man


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--kit", action="append")
    args = ap.parse_args(argv)
    kits = args.kit or ["cars", "characters", "route66", "upgrades"]
    failed = 0
    count = 0
    for kit in kits:
        with open(os.path.join(K.MODELS_DIR, kit, kit + "_kit.json")) as fh:
            names = [m["name"] for m in json.load(fh)["models"]]
        for name in names:
            errs, man = check_model(kit, name)
            count += 1
            if errs:
                failed += 1
                print("FAIL %s/%s" % (kit, name))
                for e in errs:
                    print("     " + e)
            else:
                print("ok   %s/%s" % (kit, name))
    print("\n%d models checked, %d failed" % (count, failed))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
