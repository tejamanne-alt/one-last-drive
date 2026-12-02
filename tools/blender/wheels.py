"""Modelled wheels for the Meshy vehicles.

The owner (2 Dec 2026, through the checker's notes) found every car's tyres bad, the two demo cars' included: "tyre
textures, shapes and details". Meshy fuses each tyre into the body, so a wheel cut back out of it was a ragged
polygon with a blurred baked texture, and bits of the arch spun with it. So the cut is thrown away and each wheel is
modelled here instead, sized to the Meshy tyre it replaces: a round tyre with a bulging sidewall, a tread of
staggered blocks between two grooves (or proud lugs on a mud tyre), and a rim in the car's own style. Atlas colours,
so the comic shader shades and inks it like the rest of the car.

A wheel is centred on the origin with its axle along X and its outer face toward +X; ``add_wheel`` mirrors it for a
right-hand wheel. ``well`` closes the arch the cut leaves open with a dark liner.
"""

from __future__ import annotations

import math

from mathutils import Matrix, Vector

import kit_lib as K
from kit_lib import MeshBuilder

TYRE = "#323034"      # dusty rubber: the tread and the sidewall
SIPE = "#151416"      # the cuts between the tread blocks and the grooves
WELL = "#121214"      # the inside of the arch
BACK = "#1A1A1D"      # behind the rim's holes: hub carrier and drum
DISC = "#7C8288"      # brake disc
CHROME = K.PAL["chrome"]

# The rim kinds, each after a rim Meshy painted on one of the cars: the rim's radius as a part of the tyre's, its
# colours (face, lip), a whitewall, and a mud tyre. A car can change any of them (its ``rim`` in meshy_import.py).
RIMS = {
    "slot": dict(rim=0.60, face="#7E868C", lip=CHROME),            # 1960s five-slot steel mag
    "fivespoke": dict(rim=0.60, face="#C9CED2", lip=CHROME),       # 1960s polished five-spoke mag
    "hubcap": dict(rim=0.58, face="#5B7C99", lip=CHROME, white="#EDE8DA"),   # 1940s whitewall, full chrome hubcap
    "spoke": dict(rim=0.72, face="#3A3F46", lip="#C9CED2"),         # modern ten-spoke alloy, low tyre
    "aero": dict(rim=0.68, face="#C9D2D8", lip="#8E979E"),          # EV aero disc
    "beadlock": dict(rim=0.56, face="#26262A", lip="#1E1E22", mud=True),   # off-road beadlock on a mud tyre
    "truck": dict(rim=0.64, face="#C9CED2", lip="#D7DCE0"),         # deep-dish steel with hand holes
    "steel": dict(rim=0.60, face="#222226", lip="#2E2E33"),         # plain black steel, lug nuts, small chrome cap
}


def revolve(b, prof, angles, attr, smooth=True):
    """Revolves a (radius, x) profile about X through the given angles (a closed loop). ``attr(band, seg)`` gives a
    face's attributes, or None to leave a hole. Faces face the profile's left: walking the profile from the tyre's
    inner bead over the tread to its outer bead, that is outward."""
    rings = [[b.vert((x, rr * math.cos(a), rr * math.sin(a))) for a in angles] for rr, x in prof]
    n = len(angles)
    for k in range(len(prof) - 1):
        (r0, x0), (r1, x1) = prof[k], prof[k + 1]
        dr, dx = r1 - r0, x1 - x0
        for s in range(n):
            a = attr(k, s)
            if a is None:
                continue
            t = (s + 1) % n
            mid = (angles[s] + (angles[t] if t else angles[s] + (angles[1] - angles[0]))) / 2
            expect = Vector((-dr, dx * math.cos(mid), dx * math.sin(mid)))
            b.face([rings[k][s], rings[k][t], rings[k + 1][t], rings[k + 1][s]], expect=expect,
                   smooth=smooth, part=K.PART_BASE, **a)


def even(n, turn=0.0):
    return [turn + 2 * math.pi * i / n for i in range(n)]


def tyre(b, r, w, rb, mud=False, white=None):
    """The tyre: inner bead, bulging sidewall, shoulder, tread, and back. A road tyre's tread is two grooves and three
    ribs, the outer ribs cut into blocks staggered side to side; a mud tyre is a plain carcass under proud lugs."""
    hw, d = w / 2, r - rb
    top = r * (0.955 if mud else 1.0)
    wall = [(rb, 0.80), (rb + 0.15 * d, 0.94), (rb + 0.6 * d, 1.0), (rb + 0.85 * d, 0.96)]
    tread = [(top * 0.975, 0.86), (top, 0.70), (top, 0.34), (top * 0.968, 0.34), (top * 0.968, 0.24), (top, 0.24)]
    prof = ([(q, -x * hw) for q, x in wall] + [(q, -x * hw) for q, x in tread]
            + [(q, x * hw) for q, x in reversed(tread)] + [(q, x * hw) for q, x in reversed(wall)])
    # Bands: 0-3 inner wall, 4-5 left blocks, 6-8 groove, 9 centre rib, 10-12 groove, 13-14 right blocks, 15-18 wall.
    pitches = 16
    sub = [0.0, 0.2, 0.5, 0.7]          # per pitch: left sipe, block, right sipe, block
    angles = [2 * math.pi * (p + f) / pitches for p in range(pitches) for f in sub]

    def attr(k, s):
        q = s % 4
        if k in (6, 7, 8, 10, 11, 12):
            return dict(color=SIPE)
        if not mud and ((k in (4, 5) and q == 0) or (k in (13, 14) and q == 2)):
            return dict(color=SIPE)
        if white and k == 17:           # a wide whitewall, from the rim out to just past halfway up the wall
            return dict(color=white)
        return dict(color=TYRE)
    revolve(b, prof, angles, attr)
    if mud:
        # Lugs: two staggered rows of blocks standing from the carcass to the full radius, wrapping the shoulders.
        n = 20
        for i in range(n):
            for side, off in ((-1, 0.0), (1, 0.5)):
                a = 2 * math.pi * (i + off) / n
                c = Vector((side * hw * 0.5, math.cos(a) * (top + r) / 2, math.sin(a) * (top + r) / 2))
                lug = MeshBuilder()
                lug.box((0, 0, 0), (hw * 0.8, 2 * math.pi * r / n * 0.5, r - top + 0.004), color=TYRE, smooth=False,
                        taper=(0.9, 0.8))
                b.merge(lug, Matrix.Translation(c) @ Matrix.Rotation(a - math.pi / 2, 4, "X"))


def back(b, rb, hw):
    """What shows through the rim's holes: a dark carrier plate and the brake disc."""
    b.lathe([(rb * 0.99, -0.3 * hw), (0.001, -0.3 * hw)], axis="x", segments=32, smooth=False, caps=False, color=BACK)
    b.lathe([(rb * 0.74, 0.0), (rb * 0.36, 0.0)], axis="x", segments=32, smooth=False, caps=False, color=DISC)


def lugs(b, x, ring, count, size, color=CHROME, turn=0.0):
    for a in even(count, turn):
        b.cylinder((x + size * 0.5, ring * math.cos(a), ring * math.sin(a)), size, size, "x", 6, smooth=False, color=color)


def holes(count, widths, turn=0.0, per=12):
    """Angles for a rim face with ``count`` holes, and the test for a hole face: ``widths`` maps a band of the face to
    the part of a pitch its hole spans (narrowing toward the hub makes spokes)."""
    angles = even(count * per, turn)

    def hole(k, s):
        return k in widths and abs((s % per) + 0.5 - per / 2) < widths[k] * per / 2
    return angles, hole


def rim(b, r, w, kind, spec):
    hw = w / 2
    rb = r * spec["rim"]
    face, lip = spec["face"], spec["lip"]
    back(b, rb, hw)
    # The flange the tyre's bead sits on, its outer rim lip, then a dish down to the face.
    if kind == "slot":
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.90 * hw), (rb * 0.95, 0.93 * hw), (rb * 0.86, 0.64 * hw),
                (rb * 0.74, 0.58 * hw), (rb * 0.44, 0.58 * hw), (rb * 0.30, 0.60 * hw)]
        angles, hole = holes(5, {4: 0.36})
        revolve(b, prof, angles, lambda k, s: None if hole(k, s) else dict(color=lip if k < 3 else face))
        b.frustum((0.60 * hw, 0, 0), (0.74 * hw, 0, 0), rb * 0.30, rb * 0.20, 24, smooth=True, color=CHROME)
        lugs(b, 0.60 * hw, rb * 0.36, 5, r * 0.035, turn=math.pi / 5)
    elif kind == "fivespoke":
        # Five broad polished spokes, dark between them, a shallow dish out to the chrome lip.
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.90 * hw), (rb * 0.95, 0.93 * hw), (rb * 0.88, 0.80 * hw),
                (rb * 0.76, 0.80 * hw), (rb * 0.64, 0.79 * hw), (rb * 0.52, 0.77 * hw), (rb * 0.40, 0.75 * hw),
                (rb * 0.28, 0.74 * hw)]
        angles, hole = holes(5, {3: 0.6, 4: 0.56, 5: 0.48, 6: 0.36}, turn=-math.pi / 5, per=20)
        revolve(b, prof, angles, lambda k, s: None if hole(k, s) else dict(color=lip if k < 3 else face))
        b.frustum((0.74 * hw, 0, 0), (0.86 * hw, 0, 0), rb * 0.28, rb * 0.16, 24, smooth=True, color=CHROME)
        lugs(b, 0.74 * hw, rb * 0.2, 5, r * 0.022)
    elif kind == "hubcap":
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.90 * hw), (rb * 0.96, 0.92 * hw), (rb * 0.90, 0.84 * hw),
                (rb * 0.88, 0.90 * hw), (rb * 0.72, 1.00 * hw), (rb * 0.52, 1.05 * hw), (rb * 0.30, 1.10 * hw),
                (rb * 0.16, 1.14 * hw), (rb * 0.08, 1.17 * hw), (0.001, 1.18 * hw)]
        # A chrome dome on a painted rim, a ring pressed into it and a small crest at the middle.
        colours = [lip, lip, face, face, CHROME, CHROME, "#AEB5BC", CHROME, "#8E979E", "#3A3F46"]
        revolve(b, prof, even(48), lambda k, s: dict(color=colours[k]))
    elif kind == "spoke":
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.92 * hw), (rb * 0.95, 0.94 * hw), (rb * 0.90, 0.70 * hw)]
        revolve(b, prof, even(48), lambda k, s: dict(color=lip if k < 2 else face))
        # Five split spokes, concave: from a recessed hub out to the lip.
        b.frustum((0.52 * hw, 0, 0), (0.72 * hw, 0, 0), rb * 0.24, rb * 0.17, 20, smooth=True, color=face)
        for a in even(5):
            for da in (-0.13, 0.13):
                p1 = (0.86 * hw, rb * 0.92 * math.cos(a + da), rb * 0.92 * math.sin(a + da))
                b.beam((0.66 * hw, rb * 0.2 * math.cos(a), rb * 0.2 * math.sin(a)), p1, rb * 0.075, rb * 0.06,
                       up=(1, 0, 0), color=face, smooth=False)
        b.cylinder((0.74 * hw, 0, 0), rb * 0.1, 0.02, "x", 12, smooth=False, color=lip)
        lugs(b, 0.70 * hw, rb * 0.14, 5, r * 0.022, color=lip, turn=math.pi / 5)
    elif kind == "aero":
        # A flush disc with five dark vents sweeping round from the hub, each a smooth curved strip laid on the face.
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.90 * hw), (rb * 0.96, 0.92 * hw), (rb * 0.86, 0.88 * hw),
                (rb * 0.46, 0.86 * hw), (rb * 0.20, 0.86 * hw), (0.001, 0.87 * hw)]
        revolve(b, prof, even(60), lambda k, s: dict(color=lip if k < 2 or k == 5 else face))
        for a0 in even(5):
            edge = []
            for i in range(9):
                t = i / 8
                q, a, w2 = rb * (0.46 + 0.36 * t), a0 + 0.9 * t, 0.16 * (1 - 0.5 * t)
                edge.append([Vector((0.865 * hw + 0.003, q * math.cos(a + d), q * math.sin(a + d))) for d in (-w2, w2)])
            for (p0, p1), (q0, q1) in zip(edge, edge[1:]):
                b.poly([p0, p1, q1, q0], expect=(1, 0, 0), color=BACK, part=K.PART_BASE, smooth=False)
    elif kind == "beadlock":
        prof = [(rb * 1.08, 0.80 * hw), (rb * 1.08, 0.96 * hw), (rb * 0.86, 0.96 * hw), (rb * 0.82, 0.70 * hw),
                (rb * 0.70, 0.62 * hw), (rb * 0.42, 0.62 * hw), (rb * 0.28, 0.66 * hw)]
        angles, hole = holes(6, {4: 0.4})
        revolve(b, prof, angles, lambda k, s: None if hole(k, s) else dict(color=lip if k < 3 else face))
        lugs(b, 0.96 * hw, rb * 0.97, 16, r * 0.024, color="#8E979E")
        b.frustum((0.66 * hw, 0, 0), (0.86 * hw, 0, 0), rb * 0.28, rb * 0.22, 20, smooth=True, color=lip)
        lugs(b, 0.62 * hw, rb * 0.36, 6, r * 0.03, color="#8E979E", turn=math.pi / 6)
    elif kind == "truck":
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.92 * hw), (rb * 0.95, 0.94 * hw), (rb * 0.88, 0.50 * hw),
                (rb * 0.76, 0.42 * hw), (rb * 0.56, 0.42 * hw), (rb * 0.40, 0.44 * hw)]
        angles, hole = holes(8, {4: 0.34})
        revolve(b, prof, angles, lambda k, s: None if hole(k, s) else dict(color=lip if k < 3 else face))
        b.frustum((0.44 * hw, 0, 0), (0.74 * hw, 0, 0), rb * 0.40, rb * 0.24, 24, smooth=True, color=face)
        b.cylinder((0.78 * hw, 0, 0), rb * 0.16, 0.06 * hw, "x", 16, smooth=False, color=CHROME)
        lugs(b, 0.56 * hw, rb * 0.33, 8, r * 0.03)
    else:   # steel
        prof = [(rb * 1.03, 0.80 * hw), (rb * 1.03, 0.90 * hw), (rb * 0.95, 0.92 * hw), (rb * 0.84, 0.60 * hw),
                (rb * 0.70, 0.56 * hw), (rb * 0.56, 0.56 * hw), (rb * 0.30, 0.58 * hw)]
        angles, hole = holes(5, {4: 0.22})
        revolve(b, prof, angles, lambda k, s: None if hole(k, s) else dict(color=lip if k < 3 else face))
        b.frustum((0.56 * hw, 0, 0), (0.70 * hw, 0, 0), rb * 0.20, rb * 0.13, 20, smooth=True, color=CHROME)
        lugs(b, 0.56 * hw, rb * 0.36, 5, r * 0.028, color="#8E979E", turn=math.pi / 5)


def build(r, w, kind, **over):
    spec = dict(RIMS[kind], **over)
    b = MeshBuilder()
    tyre(b, r, w, r * spec["rim"], mud=spec.get("mud", False), white=spec.get("white"))
    rim(b, r, w, kind, spec)
    return b


def add_wheel(name, hub, r, w, rim, side):
    """A wheel object at ``hub`` (contract space), ``side`` +1 for the car's left (outer face +X), -1 for its right.
    ``rim`` is a kind from RIMS, or (kind, changes)."""
    kind, over = (rim, {}) if isinstance(rim, str) else rim
    m = Matrix.Translation(Vector(hub))
    if side < 0:
        m = m @ Matrix.Diagonal((-1, 1, 1, 1))
    out = MeshBuilder()
    out.merge(build(r, w, kind, **over), m)
    return out.to_object(name, origin=hub)


def well(b, bvh, hub, r, w, side):
    """The arch over a wheel, closed: a liner just inside the arch the cut left open (found by casting from the hub),
    and a back wall on the wheel's inboard side, so nothing shows through to the car's insides or the far side."""
    hub = Vector(hub)
    x_in = hub.x - side * (w / 2 + 0.03)
    x_out = hub.x + side * (w / 2 - 0.01)
    arc = []
    for i in range(37):
        a = math.radians(i * 5)                # from level with the hub ahead of the wheel, over the top, to behind it
        d = Vector((0, -math.cos(a), math.sin(a)))
        hits = [bvh.ray_cast(Vector((x, hub.y, hub.z)), d, r * 1.3) for x in (x_in, hub.x, x_out)]
        dist = [h[3] for h in hits if h[0] is not None]
        arc.append((d, max(min(dist) - 0.012, r * 1.04) if dist else None))
    # The arch is the run of hits round the top. Where a cast leaves the arch (it misses, or jumps on to a bumper or
    # an exhaust further off) the liner stops, so it never hangs out under the body.
    top = 18
    if arc[top][1] is None:
        return

    def joined(i, j):
        return arc[j][1] is not None and abs(arc[j][1] - arc[i][1]) < 0.12 * r
    i0 = top
    while i0 > 0 and joined(i0, i0 - 1):
        i0 -= 1
    i1 = top
    while i1 < len(arc) - 1 and joined(i1, i1 + 1):
        i1 += 1
    run = arc[i0:i1 + 1]
    for (d0, q0), (d1, q1) in zip(run, run[1:]):
        p = [Vector((x, hub.y, hub.z)) + d * q for x, d, q in ((x_in, d0, q0), (x_out, d0, q0), (x_out, d1, q1),
                                                                (x_in, d1, q1))]
        b.poly(p, expect=-(d0 + d1), color=WELL, part=K.PART_BASE, smooth=False)
    wall = [Vector((x_in, hub.y, hub.z)) + d * q for d, q in run]
    c = Vector((x_in, hub.y, hub.z - r * 0.2))
    for p0, p1 in zip(wall, wall[1:]):
        b.poly([c, p0, p1], expect=(side, 0, 0), color=WELL, part=K.PART_BASE, smooth=False)
