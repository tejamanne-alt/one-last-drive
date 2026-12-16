"""kit_lib: shared helpers for every One Last Drive model script.

Models are built in code with :class:`MeshBuilder`, turned into Blender objects,
and written out with :func:`export_model`, which applies the export contract in
``docs/ASSET_CONTRACT.md``:

* FBX, metres, ``FBX_SCALE_ALL`` + ``bake_space_transform`` so Unity gets 1:1
  scale and no root rotation.
* Models face -Y in Blender (Z up). That arrives in Unity facing +Z.
* Origin on the ground, centred under the model.
* One material, ``OLD_Shared``. Colour lives in the ``Col`` vertex colour
  attribute (sRGB), multiplied by the shared atlas sampled with UV0.
* UV1 (Unity's UV2) holds the part index in X: 0 base, 1 paint, 2 emissive,
  3 glass, 4 skin, 5 cloth.
* A JSON manifest per model, positions in Unity space.

Coordinates in this module are Blender coordinates unless a name says
``unity``. The model's left is +X, its front is -Y, up is +Z.
"""

from __future__ import annotations

import json
import math
import os
import random
from dataclasses import dataclass, field

import bpy
import bmesh
from mathutils import Matrix, Vector

# --------------------------------------------------------------------------
# Paths

TOOLS_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.abspath(os.path.join(TOOLS_DIR, "..", ".."))
RESOURCES_DIR = os.path.join(REPO_ROOT, "Assets", "OneLastDrive", "Resources")
MODELS_DIR = os.path.join(RESOURCES_DIR, "Models")
ATLAS_PATH = os.path.join(RESOURCES_DIR, "Atlases", "shared_atlas.png")
PREVIEWS_DIR = os.path.join(REPO_ROOT, "docs", "previews")

# --------------------------------------------------------------------------
# Parts and atlas cells (see the tables in docs/ASSET_CONTRACT.md)

PART_BASE = 0
PART_PAINT = 1
PART_EMISSIVE = 2
PART_GLASS = 3
PART_SKIN = 4
PART_CLOTH = 5
# 6 is the land and the road (their own shaders). 7 and 8 take detail by world position in ComicLight.cginc's
# OLD_PartDetail, so a wall needs no unwrap or tiling: 7 weathered (OLD_Weathered: a greystone's limestone, as on
# Core's bridges), 8 brick laid course by course and weathered (OLD_Brick).
PART_WEATHERED = 7
PART_BRICK = 8

ATLAS_SIZE = 256
CELL_PX = 32
CELL_INSET_PX = 2

CELLS = {
    "flat": (0, 0),
    "grime": (1, 0),
    "rust": (2, 0),
    "wood": (3, 0),
    "brick": (4, 0),
    "corrugated": (5, 0),
    "window": (6, 0),
    "tread": (7, 0),
    "asphalt": (0, 1),
    "dirt": (1, 1),
    "grass": (2, 1),
    "fabric": (3, 1),
    "stripes": (4, 1),
    "checker": (5, 1),
    "siding": (6, 1),
    "rivets": (7, 1),
}


def cell_rect(cell):
    """UV rectangle (u0, v0, u1, v1) of an atlas cell, inset to avoid bleeding.

    ``cell`` is a name from :data:`CELLS` or a (column, row) pair counted from
    the top-left of the image. UV v runs bottom to top.
    """
    if isinstance(cell, str):
        cell = CELLS[cell]
    col, row = cell
    u0 = (col * CELL_PX + CELL_INSET_PX) / ATLAS_SIZE
    u1 = ((col + 1) * CELL_PX - CELL_INSET_PX) / ATLAS_SIZE
    v1 = 1.0 - (row * CELL_PX + CELL_INSET_PX) / ATLAS_SIZE
    v0 = 1.0 - ((row + 1) * CELL_PX - CELL_INSET_PX) / ATLAS_SIZE
    return u0, v0, u1, v1


# --------------------------------------------------------------------------
# Colour helpers


def hex_rgb(value):
    """'#RRGGBB' -> (r, g, b, 1.0) floats in sRGB."""
    if isinstance(value, (tuple, list)):
        if len(value) == 3:
            return (value[0], value[1], value[2], 1.0)
        return tuple(value)
    s = value.lstrip("#")
    return (int(s[0:2], 16) / 255.0, int(s[2:4], 16) / 255.0, int(s[4:6], 16) / 255.0, 1.0)


def shade(color, factor):
    """Multiply an sRGB colour by ``factor`` (clamped)."""
    c = hex_rgb(color)
    return (min(1.0, c[0] * factor), min(1.0, c[1] * factor), min(1.0, c[2] * factor), c[3])


def mix(a, b, t):
    a = hex_rgb(a)
    b = hex_rgb(b)
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(4))


def rgb_hex(color):
    c = hex_rgb(color)
    return "#%02X%02X%02X" % tuple(int(round(max(0, min(1, x)) * 255)) for x in c[:3])


# A shared postcard palette, so kits stay in one family.
PAL = {
    "white": "#F4F1EA",
    "paint_base": "#F2F2F2",  # vertex colour under recolourable paint
    "cream": "#EFE2C2",
    "chrome": "#D7DCE0",
    "steel": "#8E979E",
    "gunmetal": "#4A5058",
    "black": "#1E1E22",
    "tyre": "#2A2A2E",
    "rubber": "#3A3A40",
    "glass": "#33505E",
    "head_lamp": "#FFF2C4",
    "tail_lamp": "#E0242A",
    "amber": "#F2A23A",
    "brick_red": "#A8432F",
    "barn_red": "#9E2F25",
    "rust": "#9C4A22",
    "rust_orange": "#C25A26",
    "mustard": "#E0A526",
    "teal": "#3E8E8B",
    "turquoise": "#45B5AA",
    "sky": "#6FA8C9",
    "steel_blue": "#41658A",
    "navy": "#24384F",
    "sage": "#8FA07A",
    "olive": "#6B7140",
    "grass": "#7E9A4A",
    "leaf": "#5F8A3A",
    "leaf_dark": "#466B2E",
    "corn": "#C9B04A",
    "wood": "#8A6440",
    "wood_dark": "#5E412A",
    "wood_grey": "#9A8F80",
    "concrete": "#BDB7AC",
    "asphalt": "#4E4E52",
    "sand": "#D9B98A",
    "rock": "#B07A52",
    "rock_dark": "#8A5A3C",
    "pink": "#E88A8A",
    "neon_pink": "#FF5FA2",
    "neon_blue": "#4FD3FF",
    "neon_green": "#7CFF6B",
    "neon_red": "#FF3B30",
    "neon_yellow": "#FFD84A",
    "skin_light": "#F1C9A5",
    "skin_tan": "#D9A27A",
    "skin_brown": "#8D5A3B",
    "skin_dark": "#5C3A26",
    "zombie_base": "#E8DCCB",  # neutral light skin under the zombie tint
    "hair_dark": "#2B211C",
    "hair_brown": "#4A3426",
    "denim": "#3E5C82",
    "denim_dark": "#2E4562",
    "leather": "#5A3A28",
    "leather_dark": "#3A2618",
    "yellow_coat": "#F2C230",
    "red_seat": "#B3302A",
}

# --------------------------------------------------------------------------
# Small vector helpers


def V(*a):
    if len(a) == 1:
        return Vector(a[0])
    return Vector(a)


def newell_normal(points):
    n = Vector((0.0, 0.0, 0.0))
    count = len(points)
    for i in range(count):
        a = points[i]
        b = points[(i + 1) % count]
        n.x += (a.y - b.y) * (a.z + b.z)
        n.y += (a.z - b.z) * (a.x + b.x)
        n.z += (a.x - b.x) * (a.y + b.y)
    if n.length > 1e-12:
        n.normalize()
    return n


def orthonormal_basis(axis):
    """Two unit vectors perpendicular to ``axis`` (and to each other)."""
    a = Vector(axis).normalized()
    helper = Vector((0, 0, 1)) if abs(a.z) < 0.9 else Vector((1, 0, 0))
    u = a.cross(helper).normalized()
    v = a.cross(u).normalized()
    return u, v


# --------------------------------------------------------------------------
# Mesh builder


@dataclass
class Face:
    verts: list
    color: tuple
    part: int
    cell: object
    smooth: bool
    uvs: list | None = None


DEFAULT_ATTRS = dict(color=PAL["white"], part=PART_BASE, cell="flat", smooth=False)


def _attrs(base=None, **over):
    a = dict(DEFAULT_ATTRS)
    if base:
        a.update({k: v for k, v in base.items() if k in DEFAULT_ATTRS})
    a.update({k: v for k, v in over.items() if k in DEFAULT_ATTRS and v is not None})
    return a


class MeshBuilder:
    """Accumulates vertices and attributed faces, then becomes a Blender mesh.

    Every face carries its own vertex colour, part index, atlas cell and
    smooth flag. UV0 is planar-projected per face into the face's atlas cell.
    Primitives orient their faces outward themselves.
    """

    def __init__(self):
        self.verts: list[Vector] = []
        self.faces: list[Face] = []

    # -- raw ------------------------------------------------------------
    def vert(self, p):
        self.verts.append(Vector(p))
        return len(self.verts) - 1

    def face(self, idx, expect=None, uvs=None, **attrs):
        """Add a face from vertex indices. If ``expect`` (a direction) is given
        the winding is flipped when the face normal points against it."""
        a = _attrs(None, **attrs)
        idx = list(idx)
        if expect is not None:
            n = newell_normal([self.verts[i] for i in idx])
            if n.dot(Vector(expect)) < 0:
                idx.reverse()
                if uvs is not None:
                    uvs = list(reversed(uvs))
        self.faces.append(Face(idx, hex_rgb(a["color"]), int(a["part"]), a["cell"], bool(a["smooth"]), uvs))
        return len(self.faces) - 1

    def poly(self, points, expect=None, **attrs):
        idx = [self.vert(p) for p in points]
        return self.face(idx, expect=expect, **attrs)

    def quad(self, a, b, c, d, expect=None, **attrs):
        return self.poly([a, b, c, d], expect=expect, **attrs)

    def tri(self, a, b, c, expect=None, **attrs):
        return self.poly([a, b, c], expect=expect, **attrs)

    # -- composition ---------------------------------------------------
    def merge(self, other: "MeshBuilder", matrix=None):
        """Append another builder's geometry, optionally transformed.
        Mirroring matrices (negative determinant) keep faces outward."""
        m = Matrix(matrix) if matrix is not None else Matrix.Identity(4)
        if len(m) == 3:
            m = m.to_4x4()
        flip = m.to_3x3().determinant() < 0
        base = len(self.verts)
        for v in other.verts:
            self.verts.append(m @ v)
        for f in other.faces:
            idx = [i + base for i in f.verts]
            uvs = f.uvs
            if flip:
                idx.reverse()
                if uvs is not None:
                    uvs = list(reversed(uvs))
            self.faces.append(Face(idx, f.color, f.part, f.cell, f.smooth, uvs))
        return self

    def copy(self):
        b = MeshBuilder()
        b.merge(self)
        return b

    def transform(self, matrix):
        m = Matrix(matrix)
        if len(m) == 3:
            m = m.to_4x4()
        flip = m.to_3x3().determinant() < 0
        self.verts = [m @ v for v in self.verts]
        if flip:
            for f in self.faces:
                f.verts.reverse()
                if f.uvs is not None:
                    f.uvs.reverse()
        return self

    def translate(self, offset):
        return self.transform(Matrix.Translation(Vector(offset)))

    def deform(self, fn):
        """Move every vertex with ``fn(Vector) -> Vector``."""
        self.verts = [Vector(fn(v.copy())) for v in self.verts]
        return self

    def recolor(self, fn):
        """``fn(face) -> None`` may change face.color/part/cell in place."""
        for f in self.faces:
            fn(f)
        return self

    def bounds(self):
        if not self.verts:
            return Vector((0, 0, 0)), Vector((0, 0, 0))
        lo = Vector((min(v.x for v in self.verts), min(v.y for v in self.verts), min(v.z for v in self.verts)))
        hi = Vector((max(v.x for v in self.verts), max(v.y for v in self.verts), max(v.z for v in self.verts)))
        return lo, hi

    # -- primitives ----------------------------------------------------
    def hexa(self, corners, faces_attrs=None, center=None, **attrs):
        """Eight-corner solid. ``corners[i]`` for i = sx + 2*sy + 4*sz with s
        in {0, 1} meaning (-, +) on x, y, z. Faces orient away from the centre.
        ``faces_attrs`` keys: left(+x) right(-x) back(+y) front(-y) top bottom."""
        c = [Vector(p) for p in corners]
        ctr = Vector(center) if center is not None else sum(c, Vector()) / 8.0
        idx = [self.vert(p) for p in c]
        fa = faces_attrs or {}
        spec = {
            "left": (1, 3, 7, 5),
            "right": (0, 4, 6, 2),
            "back": (2, 6, 7, 3),
            "front": (0, 1, 5, 4),
            "top": (4, 5, 7, 6),
            "bottom": (0, 2, 3, 1),
        }
        out = {}
        for key, q in spec.items():
            if fa.get(key) is False:
                continue
            fattrs = dict(attrs)
            if fa.get(key):
                fattrs.update(fa[key])
            pts = [c[i] for i in q]
            mid = sum(pts, Vector()) / 4.0
            out[key] = self.face([idx[i] for i in q], expect=mid - ctr, **fattrs)
        return out

    def box(self, center, size, faces_attrs=None, taper=None, bevel=0.0, tile=None, **attrs):
        """Axis-aligned box. ``size`` = (x, y, z) full extents.

        ``taper`` = (sx, sy) scales the top face (a truncated pyramid).
        ``bevel`` chamfers every edge (ignored with taper/tile).
        ``tile`` (metres) splits faces into a grid so atlas detail repeats.
        """
        cx, cy, cz = center
        hx, hy, hz = size[0] / 2.0, size[1] / 2.0, size[2] / 2.0
        if bevel > 0 and not taper and not tile:
            return self._bevel_box(Vector(center), (hx, hy, hz), min(bevel, hx * 0.9, hy * 0.9, hz * 0.9), faces_attrs, **attrs)
        if tile:
            return self._tiled_box(Vector(center), (hx, hy, hz), tile, faces_attrs, **attrs)
        tx, ty = taper if taper else (1.0, 1.0)
        corners = []
        for sz in (0, 1):
            for sy in (0, 1):
                for sx in (0, 1):
                    fx = tx if sz else 1.0
                    fy = ty if sz else 1.0
                    corners.append((cx + (sx * 2 - 1) * hx * fx, cy + (sy * 2 - 1) * hy * fy, cz + (sz * 2 - 1) * hz))
        return self.hexa(corners, faces_attrs, center=center, **attrs)

    def box_minmax(self, lo, hi, **kw):
        lo = Vector(lo)
        hi = Vector(hi)
        return self.box((lo + hi) / 2.0, hi - lo, **kw)

    def _tiled_box(self, c, h, tile, faces_attrs, **attrs):
        fa = faces_attrs or {}
        hx, hy, hz = h
        # (key, origin, u axis, v axis, outward)
        specs = [
            ("left", c + Vector((hx, -hy, -hz)), Vector((0, 2 * hy, 0)), Vector((0, 0, 2 * hz)), Vector((1, 0, 0))),
            ("right", c + Vector((-hx, hy, -hz)), Vector((0, -2 * hy, 0)), Vector((0, 0, 2 * hz)), Vector((-1, 0, 0))),
            ("back", c + Vector((hx, hy, -hz)), Vector((-2 * hx, 0, 0)), Vector((0, 0, 2 * hz)), Vector((0, 1, 0))),
            ("front", c + Vector((-hx, -hy, -hz)), Vector((2 * hx, 0, 0)), Vector((0, 0, 2 * hz)), Vector((0, -1, 0))),
            ("top", c + Vector((-hx, -hy, hz)), Vector((2 * hx, 0, 0)), Vector((0, 2 * hy, 0)), Vector((0, 0, 1))),
            ("bottom", c + Vector((-hx, hy, -hz)), Vector((2 * hx, 0, 0)), Vector((0, -2 * hy, 0)), Vector((0, 0, -1))),
        ]
        for key, o, u, v, n in specs:
            if fa.get(key) is False:
                continue
            fattrs = dict(attrs)
            if fa.get(key):
                fattrs.update(fa[key])
            t = fattrs.pop("tile", tile)
            nu = max(1, int(round(u.length / t))) if t else 1
            nv = max(1, int(round(v.length / t))) if t else 1
            self.grid(o, u, v, nu, nv, expect=n, **fattrs)

    def grid(self, origin, u, v, nu, nv, expect=None, **attrs):
        """A planar grid of nu x nv quads; each quad maps the full atlas cell."""
        o = Vector(origin)
        u = Vector(u)
        v = Vector(v)
        for i in range(nu):
            for j in range(nv):
                a = o + u * (i / nu) + v * (j / nv)
                b = o + u * ((i + 1) / nu) + v * (j / nv)
                cc = o + u * ((i + 1) / nu) + v * ((j + 1) / nv)
                d = o + u * (i / nu) + v * ((j + 1) / nv)
                self.quad(a, b, cc, d, expect=expect, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)], **attrs)

    def _bevel_box(self, c, h, b, faces_attrs, **attrs):
        hx, hy, hz = h
        fa = faces_attrs or {}

        def fattr(key):
            d = dict(attrs)
            if fa.get(key):
                d.update(fa[key])
            return d

        # three variants of each corner, pushed out along one axis
        corner = {}
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    corner[(sx, sy, sz, "x")] = self.vert(c + Vector((sx * hx, sy * (hy - b), sz * (hz - b))))
                    corner[(sx, sy, sz, "y")] = self.vert(c + Vector((sx * (hx - b), sy * hy, sz * (hz - b))))
                    corner[(sx, sy, sz, "z")] = self.vert(c + Vector((sx * (hx - b), sy * (hy - b), sz * hz)))

        def F(keys, out, attr_key):
            if fa.get(attr_key) is False:
                return
            self.face([corner[k] for k in keys], expect=out, **fattr(attr_key))

        # main faces
        for s in (-1, 1):
            key = "left" if s > 0 else "right"
            F([(s, -1, -1, "x"), (s, 1, -1, "x"), (s, 1, 1, "x"), (s, -1, 1, "x")], Vector((s, 0, 0)), key)
            key = "back" if s > 0 else "front"
            F([(-1, s, -1, "y"), (1, s, -1, "y"), (1, s, 1, "y"), (-1, s, 1, "y")], Vector((0, s, 0)), key)
            key = "top" if s > 0 else "bottom"
            F([(-1, -1, s, "z"), (1, -1, s, "z"), (1, 1, s, "z"), (-1, 1, s, "z")], Vector((0, 0, s)), key)
        # edge bevels take the attributes of the top/bottom (or side) face
        for sx in (-1, 1):
            for sy in (-1, 1):
                F([(sx, sy, -1, "x"), (sx, sy, 1, "x"), (sx, sy, 1, "y"), (sx, sy, -1, "y")], Vector((sx, sy, 0)), "left" if sx > 0 else "right")
        for sx in (-1, 1):
            for sz in (-1, 1):
                F([(sx, -1, sz, "x"), (sx, 1, sz, "x"), (sx, 1, sz, "z"), (sx, -1, sz, "z")], Vector((sx, 0, sz)), "top" if sz > 0 else "bottom")
        for sy in (-1, 1):
            for sz in (-1, 1):
                F([(-1, sy, sz, "y"), (1, sy, sz, "y"), (1, sy, sz, "z"), (-1, sy, sz, "z")], Vector((0, sy, sz)), "top" if sz > 0 else "bottom")
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    F([(sx, sy, sz, "x"), (sx, sy, sz, "y"), (sx, sy, sz, "z")], Vector((sx, sy, sz)), "top" if sz > 0 else "bottom")

    def beam(self, p0, p1, width, depth=None, up=(0, 0, 1), extend=0.0, **attrs):
        """A square-section bar between two points (struts, rails, strokes)."""
        p0 = Vector(p0)
        p1 = Vector(p1)
        d = p1 - p0
        if d.length < 1e-9:
            return
        dn = d.normalized()
        p0 = p0 - dn * extend
        p1 = p1 + dn * extend
        up = Vector(up)
        if abs(dn.dot(up.normalized())) > 0.98:
            up = Vector((1, 0, 0)) if abs(dn.x) < 0.9 else Vector((0, 1, 0))
        s = dn.cross(up).normalized()
        n = s.cross(dn).normalized()
        depth = width if depth is None else depth
        hw = width / 2.0
        hd = depth / 2.0
        corners = []
        for sz in (0, 1):
            for sy in (0, 1):
                for sx in (0, 1):
                    base = p1 if sy else p0
                    corners.append(base + s * ((sx * 2 - 1) * hw) + n * ((sz * 2 - 1) * hd))
        return self.hexa(corners, center=(p0 + p1) / 2.0, **attrs)

    def frustum(self, p0, p1, r0, r1, segments=12, caps=True, cap_attrs=None, smooth=True, rot=0.0, ry=None, **attrs):
        """Cylinder / cone between two points. ``r0`` at p0, ``r1`` at p1.
        ``ry`` makes the section elliptical (radius on the second axis)."""
        p0 = Vector(p0)
        p1 = Vector(p1)
        axis = p1 - p0
        u, v = orthonormal_basis(axis)
        ring0 = []
        ring1 = []
        k = 1.0 if ry is None else ry
        for i in range(segments):
            a = rot + 2 * math.pi * i / segments
            off = u * math.cos(a) + v * (math.sin(a) * k)
            ring0.append(p0 + off * r0)
            ring1.append(p1 + off * r1)
        i0 = [self.vert(p) for p in ring0]
        i1 = [self.vert(p) for p in ring1]
        ctr = (p0 + p1) / 2.0
        side = dict(attrs)
        side["smooth"] = smooth
        for i in range(segments):
            j = (i + 1) % segments
            pts = [ring0[i], ring0[j], ring1[j], ring1[i]]
            mid = sum(pts, Vector()) / 4.0
            radial = mid - (p0 + axis * ((mid - p0).dot(axis) / max(axis.length_squared, 1e-12)))
            if r0 < 1e-6 and r1 < 1e-6:
                continue
            self.face([i0[i], i0[j], i1[j], i1[i]], expect=radial, **side)
        if caps:
            ca = dict(attrs)
            ca["smooth"] = False
            if cap_attrs:
                ca.update(cap_attrs)
            if r0 > 1e-6:
                self.poly(ring0, expect=-axis, **ca)
            if r1 > 1e-6:
                self.poly(ring1, expect=axis, **ca)

    def cylinder(self, center, radius, length, axis="z", segments=12, **kw):
        a = {"x": Vector((1, 0, 0)), "y": Vector((0, 1, 0)), "z": Vector((0, 0, 1))}.get(axis, None)
        a = Vector(axis).normalized() if a is None else a
        c = Vector(center)
        return self.frustum(c - a * (length / 2.0), c + a * (length / 2.0), radius, radius, segments, **kw)

    def sphere(self, center, radius, segments=10, rings=7, smooth=True, **attrs):
        """UV sphere; ``radius`` may be a number or (rx, ry, rz)."""
        if isinstance(radius, (int, float)):
            radius = (radius, radius, radius)
        c = Vector(center)
        rx, ry, rz = radius
        rows = []
        for r in range(1, rings):
            phi = math.pi * r / rings
            row = []
            for s in range(segments):
                th = 2 * math.pi * s / segments
                row.append(self.vert(c + Vector((rx * math.sin(phi) * math.cos(th), ry * math.sin(phi) * math.sin(th), rz * math.cos(phi)))))
            rows.append(row)
        top = self.vert(c + Vector((0, 0, rz)))
        bot = self.vert(c + Vector((0, 0, -rz)))
        a = dict(attrs)
        a["smooth"] = smooth
        for s in range(segments):
            t = (s + 1) % segments
            p = [self.verts[top], self.verts[rows[0][s]], self.verts[rows[0][t]]]
            self.face([top, rows[0][s], rows[0][t]], expect=sum(p, Vector()) / 3 - c, **a)
            p = [self.verts[bot], self.verts[rows[-1][t]], self.verts[rows[-1][s]]]
            self.face([bot, rows[-1][t], rows[-1][s]], expect=sum(p, Vector()) / 3 - c, **a)
        for r in range(len(rows) - 1):
            for s in range(segments):
                t = (s + 1) % segments
                q = [rows[r][s], rows[r][t], rows[r + 1][t], rows[r + 1][s]]
                p = [self.verts[i] for i in q]
                self.face(q, expect=sum(p, Vector()) / 4 - c, **a)

    def ico(self, center, radius, subdiv=1, jitter=0.0, seed=0, smooth=False, squash=(1, 1, 1), **attrs):
        """Icosphere, optionally lumpy. Good for rocks, foliage, hair puffs."""
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
        rng = random.Random(seed)
        c = Vector(center)
        if isinstance(radius, (int, float)):
            radius = (radius, radius, radius)
        base = len(self.verts)
        for v in bm.verts:
            j = 1.0 + (rng.uniform(-jitter, jitter) if jitter else 0.0)
            p = Vector((v.co.x * radius[0] * squash[0] * j, v.co.y * radius[1] * squash[1] * j, v.co.z * radius[2] * squash[2] * j))
            self.verts.append(c + p)
        a = dict(attrs)
        a["smooth"] = smooth
        for f in bm.faces:
            idx = [base + v.index for v in f.verts]
            p = [self.verts[i] for i in idx]
            self.face(idx, expect=sum(p, Vector()) / len(p) - c, **a)
        bm.free()

    def lathe(self, profile_rz, center=(0, 0, 0), axis="z", segments=12, smooth=True, caps=True, cap_attrs=None, **attrs):
        """Revolve (radius, height) pairs around an axis through ``center``."""
        c = Vector(center)
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 1, 0)), "z": Vector((0, 0, 1))}[axis]
        u, v = orthonormal_basis(ax)
        rings = []
        for r, h in profile_rz:
            ring = []
            for s in range(segments):
                a = 2 * math.pi * s / segments
                ring.append(self.vert(c + ax * h + (u * math.cos(a) + v * math.sin(a)) * r))
            rings.append(ring)
        a = dict(attrs)
        a["smooth"] = smooth
        for k in range(len(rings) - 1):
            for s in range(segments):
                t = (s + 1) % segments
                q = [rings[k][s], rings[k][t], rings[k + 1][t], rings[k + 1][s]]
                p = [self.verts[i] for i in q]
                mid = sum(p, Vector()) / 4
                radial = mid - (c + ax * (mid - c).dot(ax))
                # a flat ring (same height) faces along the axis
                if radial.length < 1e-6:
                    radial = ax
                if abs(profile_rz[k][1] - profile_rz[k + 1][1]) < 1e-6:
                    radial = ax * (1 if profile_rz[k + 1][0] < profile_rz[k][0] else -1) + radial * 0.01
                self.face(q, expect=radial, **a)
        if caps:
            ca = dict(attrs)
            ca["smooth"] = False
            if cap_attrs:
                ca.update(cap_attrs)
            if profile_rz[0][0] > 1e-6:
                self.face(list(rings[0]), expect=-ax, **ca)
            if profile_rz[-1][0] > 1e-6:
                self.face(list(rings[-1]), expect=ax, **ca)

    def extrude_profile(self, profile, half_width, chamfer=0.0, taper=0.0, x_offset=0.0,
                        edge_attrs=None, cap_attrs=None, caps=True, chamfer_attrs=None, **attrs):
        """Extrude a side profile (closed list of (y, z) points) across X.

        This is how car bodies are built: draw the silhouette as seen from the
        side, extrude it to the car's width, and chamfer the long edges so the
        ink line catches them. ``edge_attrs[i]`` styles the strip made by the
        edge from point i to point i+1. ``taper`` narrows the top (tumblehome).
        """
        pts = [Vector((0, p[0], p[1])) for p in profile]
        # make the profile counter-clockwise in (y, z)
        area = 0.0
        for i in range(len(pts)):
            a = pts[i]
            b = pts[(i + 1) % len(pts)]
            area += a.y * b.z - b.y * a.z
        edge_attrs = list(edge_attrs) if edge_attrs else [None] * len(pts)
        while len(edge_attrs) < len(pts):
            edge_attrs.append(None)
        if area < 0:
            pts.reverse()
            # edge i (p_i -> p_i+1) becomes edge n-2-i after reversal
            n = len(pts)
            edge_attrs = [edge_attrs[(n - 2 - i) % n] for i in range(n)]
        n = len(pts)
        zmin = min(p.z for p in pts)
        zmax = max(p.z for p in pts)

        def hw_at(z):
            if taper == 0 or zmax - zmin < 1e-6:
                return half_width
            t = (z - zmin) / (zmax - zmin)
            return half_width * (1.0 - taper * t)

        def edge_normal(i):
            a = pts[i]
            b = pts[(i + 1) % n]
            d = b - a
            nn = Vector((0, d.z, -d.y))
            return nn.normalized() if nn.length > 1e-12 else Vector((0, 0, 1))

        normals = [edge_normal(i) for i in range(n)]

        def offset_pts(dist):
            out = []
            for i in range(n):
                n_prev = normals[i - 1]
                n_next = normals[i]
                m = n_prev + n_next
                if m.length < 1e-9:
                    m = n_next
                m.normalize()
                denom = max(m.dot(n_next), 0.35)
                out.append(pts[i] - m * (dist / denom))
            return out

        c = chamfer
        inner = pts
        outer = offset_pts(c) if c > 0 else pts

        def slice_at(prof, side, inset):
            return [self.vert(Vector((x_offset + side * (hw_at(p.z) - inset), p.y, p.z))) for p in prof]

        slices = []
        if c > 0:
            slices.append((slice_at(outer, 1, 0.0), 1.0))
            slices.append((slice_at(inner, 1, c), 0.5))
            slices.append((slice_at(inner, -1, c), -0.5))
            slices.append((slice_at(outer, -1, 0.0), -1.0))
        else:
            slices.append((slice_at(inner, 1, 0.0), 1.0))
            slices.append((slice_at(inner, -1, 0.0), -1.0))

        for k in range(len(slices) - 1):
            sa, wa = slices[k]
            sb, wb = slices[k + 1]
            xw = (wa + wb) / 2.0  # +1 / 0 / -1 for chamfer+, middle, chamfer-
            for i in range(n):
                j = (i + 1) % n
                if edge_attrs[i] is False:
                    continue
                a = _attrs(attrs, **(edge_attrs[i] or {}))
                if chamfer_attrs and abs(xw) > 0.6:
                    a = _attrs(a, **chamfer_attrs)
                out = normals[i] + Vector((xw * 1.0, 0, 0)) if abs(xw) > 0.6 else normals[i]
                self.face([sa[i], sa[j], sb[j], sb[i]], expect=out, **a)
        if caps:
            ca = _attrs(attrs, **(cap_attrs or {}))
            ca_l = dict(ca)
            ca_r = dict(ca)
            if cap_attrs and "left" in cap_attrs:
                ca_l.update(cap_attrs["left"])
            if cap_attrs and "right" in cap_attrs:
                ca_r.update(cap_attrs["right"])
            self.face(list(slices[0][0]), expect=Vector((1, 0, 0)), **_attrs(ca_l))
            self.face(list(slices[-1][0]), expect=Vector((-1, 0, 0)), **_attrs(ca_r))

    def prism(self, points2d, d0, d1, u=(1, 0, 0), w=(0, 0, 1), origin=(0, 0, 0), cap_attrs=None, side_attrs=None,
              caps=(True, True), **attrs):
        """Extrude a flat outline. Point (a, b) sits at origin + a*u + b*w;
        the prism spans d0..d1 along n = w x u. With the defaults the outline
        is drawn in the XZ plane and extruded along -Y... +Y (n = Z x X = Y).
        Handy for signs, shields, arrows, stars and puddles."""
        o = Vector(origin)
        U = Vector(u)
        W = Vector(w)
        N = W.cross(U).normalized()
        pts = [o + U * a + W * b for a, b in points2d]
        # outline orientation relative to N
        if newell_normal(pts).dot(N) < 0:
            pts.reverse()
        near = [self.vert(p + N * d0) for p in pts]
        far = [self.vert(p + N * d1) for p in pts]
        ca = dict(attrs)
        if cap_attrs:
            ca.update(cap_attrs)
        sa = dict(attrs)
        if side_attrs:
            sa.update(side_attrs)
        sgn = 1.0 if d1 >= d0 else -1.0
        if caps[1]:
            self.face(far, expect=N * sgn, **ca)
        if caps[0]:
            self.face(list(reversed(near)), expect=-N * sgn, **ca)
        n = len(pts)
        ctr = sum(pts, Vector()) / n
        for i in range(n):
            j = (i + 1) % n
            edge = pts[j] - pts[i]
            out = edge.cross(N)  # outline is CCW about N, so this points out
            self.face([near[i], near[j], far[j], far[i]], expect=out, **sa)

    def ribbon(self, path_yz, x0, x1, lift=0.006, **attrs):
        """A thin strip draped along an open (y, z) path, between x0 and x1,
        lifted off the surface along the path normal (stripes, trims)."""
        pts = [Vector((0, p[0], p[1])) for p in path_yz]
        for i in range(len(pts) - 1):
            a = pts[i]
            b = pts[i + 1]
            d = b - a
            nrm = Vector((0, -d.z, d.y)).normalized()  # upward for a path running +y... either way
            if nrm.z < 0:
                nrm = -nrm
            a2 = a + nrm * lift
            b2 = b + nrm * lift
            self.quad((x0, a2.y, a2.z), (x1, a2.y, a2.z), (x1, b2.y, b2.z), (x0, b2.y, b2.z), expect=nrm, **attrs)

    def heightfield_slab(self, u_breaks, v_breaks, w_fn, thickness, attr_fn=None, frame=None, **attrs):
        """A slab whose top is a height field over a (u, v) grid.

        Built in a local frame (u, v, w = height) and mapped to the model with
        ``frame`` (a 4x4 matrix). Used for hoods and door skins so the damaged
        variants can be dented by moving vertices. ``attr_fn(i, j, u, v)`` may
        return per-cell attribute overrides.
        """
        sub = MeshBuilder()
        nu = len(u_breaks)
        nv = len(v_breaks)
        top = [[sub.vert((u_breaks[i], v_breaks[j], w_fn(u_breaks[i], v_breaks[j]))) for j in range(nv)] for i in range(nu)]
        bot = [[sub.vert((u_breaks[i], v_breaks[j], w_fn(u_breaks[i], v_breaks[j]) - thickness)) for j in range(nv)] for i in range(nu)]
        for i in range(nu - 1):
            for j in range(nv - 1):
                a = dict(attrs)
                if attr_fn:
                    o = attr_fn(i, j, (u_breaks[i] + u_breaks[i + 1]) / 2, (v_breaks[j] + v_breaks[j + 1]) / 2)
                    if o:
                        a.update(o)
                sub.face([top[i][j], top[i + 1][j], top[i + 1][j + 1], top[i][j + 1]], expect=(0, 0, 1), **a)
                sub.face([bot[i][j], bot[i][j + 1], bot[i + 1][j + 1], bot[i + 1][j]], expect=(0, 0, -1), **attrs)
        for i in range(nu - 1):
            sub.face([top[i][0], bot[i][0], bot[i + 1][0], top[i + 1][0]], expect=(0, -1, 0), **attrs)
            sub.face([top[i][-1], top[i + 1][-1], bot[i + 1][-1], bot[i][-1]], expect=(0, 1, 0), **attrs)
        for j in range(nv - 1):
            sub.face([top[0][j], top[0][j + 1], bot[0][j + 1], bot[0][j]], expect=(-1, 0, 0), **attrs)
            sub.face([top[-1][j], bot[-1][j], bot[-1][j + 1], top[-1][j + 1]], expect=(1, 0, 0), **attrs)
        self.merge(sub, frame)
        return sub

    def text(self, string, origin, height, right=(1, 0, 0), up=(0, 0, 1), stroke=None, depth=0.03, **attrs):
        """Block letters from straight strokes (see :data:`STROKE_FONT`).

        ``origin`` is the bottom-left of the first letter; letters advance
        along ``right`` and stand along ``up``; depth pushes toward
        ``right x up`` (the reader)."""
        o = Vector(origin)
        r = Vector(right).normalized()
        u = Vector(up).normalized()
        nrm = r.cross(u).normalized()
        s = height / 6.0
        w = stroke if stroke is not None else height * 0.13
        x = 0.0
        for ch in string.upper():
            if ch == " ":
                x += 3.0
                continue
            glyph = STROKE_FONT.get(ch)
            if glyph is None:
                x += 5.0
                continue
            for line in glyph:
                for k in range(len(line) - 1):
                    a = o + r * ((x + line[k][0]) * s) + u * (line[k][1] * s) + nrm * (depth / 2)
                    b = o + r * ((x + line[k + 1][0]) * s) + u * (line[k + 1][1] * s) + nrm * (depth / 2)
                    self.beam(a, b, w, depth, up=nrm, extend=w / 2, **attrs)
            x += 5.0
        return x * s

    # -- output ----------------------------------------------------------
    def to_object(self, name, origin=(0, 0, 0), collection=None):
        """Create a Blender object. ``origin`` (model space) becomes the
        object's location; vertices are stored relative to it."""
        org = Vector(origin)
        mesh = bpy.data.meshes.new(name)
        verts = [tuple(v - org) for v in self.verts]
        faces = [f.verts for f in self.faces]
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        # attributes per polygon / corner
        smooth = [f.smooth for f in self.faces]
        mesh.polygons.foreach_set("use_smooth", smooth)
        uv0 = mesh.uv_layers.new(name="UVMap")
        uv1 = mesh.uv_layers.new(name="UVPart")
        col = mesh.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
        uv0_data = [0.0] * (len(mesh.loops) * 2)
        uv1_data = [0.0] * (len(mesh.loops) * 2)
        col_data = [0.0] * (len(mesh.loops) * 4)
        for poly, f in zip(mesh.polygons, self.faces):
            corners = [self.verts[i] for i in f.verts]
            uvs = f.uvs if f.uvs is not None else planar_uvs(corners)
            u0, v0, u1, v1 = cell_rect(f.cell)
            for k, li in enumerate(poly.loop_indices):
                uu, vv = uvs[k]
                uv0_data[li * 2] = u0 + (u1 - u0) * uu
                uv0_data[li * 2 + 1] = v0 + (v1 - v0) * vv
                uv1_data[li * 2] = float(f.part)
                uv1_data[li * 2 + 1] = 0.0
                col_data[li * 4: li * 4 + 4] = f.color
        uv0.data.foreach_set("uv", uv0_data)
        uv1.data.foreach_set("uv", uv1_data)
        col.data.foreach_set("color_srgb", col_data)
        mesh.color_attributes.active_color = col
        mesh.color_attributes.render_color_index = 0
        uv0.active = True
        uv0.active_render = True
        mesh.validate(clean_customdata=False)
        obj = bpy.data.objects.new(name, mesh)
        obj.location = org
        (collection or bpy.context.scene.collection).objects.link(obj)
        if obj.name != name:
            raise RuntimeError("name clash: wanted %s got %s" % (name, obj.name))
        return obj


def planar_uvs(corners):
    """Project a face onto its dominant plane and fit it to the unit square."""
    n = newell_normal(corners)
    ax = max(range(3), key=lambda i: abs(n[i]))
    if ax == 0:
        pts = [(p.y, p.z) for p in corners]
    elif ax == 1:
        pts = [(p.x, p.z) for p in corners]
    else:
        pts = [(p.x, p.y) for p in corners]
    us = [p[0] for p in pts]
    vs = [p[1] for p in pts]
    du = max(us) - min(us) or 1.0
    dv = max(vs) - min(vs) or 1.0
    return [((p[0] - min(us)) / du, (p[1] - min(vs)) / dv) for p in pts]


# --------------------------------------------------------------------------
# Stroke font: glyphs on a 4 x 6 grid, each a list of polylines.

_O = [(1, 0), (0, 1), (0, 5), (1, 6), (3, 6), (4, 5), (4, 1), (3, 0), (1, 0)]
_P = [(0, 0), (0, 6), (3, 6), (4, 5), (4, 4), (3, 3), (0, 3)]
STROKE_FONT = {
    "A": [[(0, 0), (0, 4), (2, 6), (4, 4), (4, 0)], [(0, 3), (4, 3)]],
    "B": [[(0, 0), (0, 6), (3, 6), (4, 5), (4, 4), (3, 3), (0, 3)], [(3, 3), (4, 2), (4, 1), (3, 0), (0, 0)]],
    "C": [[(4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0), (3, 0), (4, 1)]],
    "D": [[(0, 0), (0, 6), (2, 6), (4, 4), (4, 2), (2, 0), (0, 0)]],
    "E": [[(4, 6), (0, 6), (0, 0), (4, 0)], [(0, 3), (3, 3)]],
    "F": [[(4, 6), (0, 6), (0, 0)], [(0, 3), (3, 3)]],
    "G": [[(4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0), (3, 0), (4, 1), (4, 3), (2, 3)]],
    "H": [[(0, 0), (0, 6)], [(4, 0), (4, 6)], [(0, 3), (4, 3)]],
    "I": [[(1, 6), (3, 6)], [(2, 6), (2, 0)], [(1, 0), (3, 0)]],
    "J": [[(4, 6), (4, 1), (3, 0), (1, 0), (0, 1)]],
    "K": [[(0, 0), (0, 6)], [(4, 6), (0, 2)], [(1, 3), (4, 0)]],
    "L": [[(0, 6), (0, 0), (4, 0)]],
    "M": [[(0, 0), (0, 6), (2, 3), (4, 6), (4, 0)]],
    "N": [[(0, 0), (0, 6), (4, 0), (4, 6)]],
    "O": [_O],
    "P": [_P],
    "Q": [_O, [(2, 2), (4, 0)]],
    "R": [_P, [(2, 3), (4, 0)]],
    "S": [[(4, 5), (3, 6), (1, 6), (0, 5), (0, 4), (1, 3), (3, 3), (4, 2), (4, 1), (3, 0), (1, 0), (0, 1)]],
    "T": [[(0, 6), (4, 6)], [(2, 6), (2, 0)]],
    "U": [[(0, 6), (0, 1), (1, 0), (3, 0), (4, 1), (4, 6)]],
    "V": [[(0, 6), (2, 0), (4, 6)]],
    "W": [[(0, 6), (1, 0), (2, 3), (3, 0), (4, 6)]],
    "X": [[(0, 0), (4, 6)], [(0, 6), (4, 0)]],
    "Y": [[(0, 6), (2, 3), (4, 6)], [(2, 3), (2, 0)]],
    "Z": [[(0, 6), (4, 6), (0, 0), (4, 0)]],
    "0": [_O],
    "1": [[(1, 5), (2, 6), (2, 0)], [(1, 0), (3, 0)]],
    "2": [[(0, 5), (1, 6), (3, 6), (4, 5), (4, 4), (0, 0), (4, 0)]],
    "3": [[(0, 5), (1, 6), (3, 6), (4, 5), (4, 4), (3, 3), (4, 2), (4, 1), (3, 0), (1, 0), (0, 1)], [(1, 3), (3, 3)]],
    "4": [[(3, 0), (3, 6), (0, 2), (4, 2)]],
    "5": [[(4, 6), (0, 6), (0, 3), (3, 3), (4, 2), (4, 1), (3, 0), (0, 0)]],
    "6": [[(4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0), (3, 0), (4, 1), (4, 2), (3, 3), (0, 3)]],
    "7": [[(0, 6), (4, 6), (1, 0)]],
    "8": [[(1, 3), (0, 4), (0, 5), (1, 6), (3, 6), (4, 5), (4, 4), (3, 3), (1, 3), (0, 2), (0, 1), (1, 0), (3, 0), (4, 1), (4, 2), (3, 3)]],
    "9": [[(0, 1), (1, 0), (3, 0), (4, 1), (4, 5), (3, 6), (1, 6), (0, 5), (0, 4), (1, 3), (4, 3)]],
    "!": [[(2, 6), (2, 2)], [(2, 0.8), (2, 0)]],
    "-": [[(1, 3), (3, 3)]],
    ".": [[(2, 0), (2, 0.6)]],
    "'": [[(2, 6), (2, 4.5)]],
}


def stadium(half_length, radius, segments=8):
    """Outline of a rounded rectangle with semicircular ends (x along the
    length), counter-clockwise."""
    pts = []
    for k in range(segments + 1):
        a = -math.pi / 2 + math.pi * k / segments
        pts.append((half_length + radius * math.cos(a), radius * math.sin(a)))
    for k in range(segments + 1):
        a = math.pi / 2 + math.pi * k / segments
        pts.append((-half_length + radius * math.cos(a), radius * math.sin(a)))
    return pts


def text_width(string, height):
    s = height / 6.0
    w = 0.0
    for ch in string.upper():
        w += 3.0 if ch == " " else 5.0
    return max(0.0, (w - 1.0)) * s


# --------------------------------------------------------------------------
# Scene + export


def reset_scene():
    """Start a model from an empty file."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.objects, bpy.data.images):
        for item in list(coll):
            coll.remove(item)


def add_empty(name, location):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "PLAIN_AXES"
    e.empty_display_size = 0.15
    e.location = Vector(location)
    bpy.context.scene.collection.objects.link(e)
    if e.name != name:
        raise RuntimeError("name clash: wanted %s got %s" % (name, e.name))
    return e


def to_unity(p):
    """Blender (x, y, z) -> Unity (x, y, z) for a model facing -Y, Z up."""
    return (-p[0], p[2], -p[1])


def shared_material():
    mat = bpy.data.materials.get("OLD_Shared")
    if mat is None:
        mat = bpy.data.materials.new("OLD_Shared")
        mat.diffuse_color = (1, 1, 1, 1)
    return mat


def _round(v, nd=4):
    return [round(float(x), nd) + 0.0 for x in v]


def dump_json(data):
    """json.dumps with short number lists kept on one line."""
    import re

    text = json.dumps(data, indent=2)
    return re.sub(r"\[\s*(-?[\d.e+-]+(?:,\s*-?[\d.e+-]+)*)\s*\]",
                  lambda m: "[" + ", ".join(x.strip() for x in m.group(1).split(",")) + "]", text)


def scene_bounds(objects):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objects:
        if o.type != "MESH":
            continue
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    return lo, hi


def triangle_count(objects):
    tris = 0
    for o in objects:
        if o.type == "MESH":
            for p in o.data.polygons:
                tris += len(p.vertices) - 2
    return tris


def _body_tree(objs):
    """A BVH of the meshes in ``objs`` as they stand in the scene, and their bounds (None when there are none)."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    for o in objs:
        if o.type != "MESH":
            continue
        tmp = bmesh.new()
        tmp.from_object(o, dg)
        tmp.transform(o.matrix_world)
        me = bpy.data.meshes.new("_tree")
        tmp.to_mesh(me)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        tmp.free()
    if not bm.verts:
        bm.free()
        return None, None, None
    tree = BVHTree.FromBMesh(bm)
    lo = Vector((min(v.co.x for v in bm.verts), min(v.co.y for v in bm.verts), min(v.co.z for v in bm.verts)))
    hi = Vector((max(v.co.x for v in bm.verts), max(v.co.y for v in bm.verts), max(v.co.z for v in bm.verts)))
    bm.free()
    return tree, lo, hi


ARCH_CLEAR = 0.1   # past a wheel's radius: the arch's lip and the air round the tyre


def upgrade_fit(objs):
    """
    Where a vehicle's bolt-on upgrades go and the size they take there, measured off its body (Blender metres: -Y
    forward, +X its left, Z up, the ground at 0). Places the upgrades' Attach.* empties and returns the manifest's
    "fit": the size the door armour, the window cage and the windscreen guard take on this vehicle, Unity axes
    (x across, y up, z along; 0 keeps the model's own). VehicleView scales each from the spans in its own manifest to
    it; zeros where the vehicle has nothing for it to go on (the guard and the bars are left off).

    - ``Attach.ArmorL``/``R``: on each side, midway between the wheel arches, over the band where the side stands at
      its widest (the sill to the shoulder); the plate fills that band and the gap between the arches.
    - ``Attach.Windshield``: the windscreen's foot on the centre line; the guard reaches up the glass to where it
      levels off, as wide as the pillars (none over an RV's windscreen, which is under the bunk over its cab).
    - ``Attach.Cabin``: the side windows' sill (where the side has rolled in from its widest) at the front of the
      bars; the bars over each side window run back as far as the glass keeps its width, sill to the roof's edge,
      leaning in with the glass ("cage": sill to sill, sill to head up the glass, length; "cage_lean": degrees).
      None on a box-sided RV or truck, whose glass doesn't roll in.
    - ``Attach.Roof``, ``Attach.Hood``: the first surface met looking down on the roof's middle and on the bonnet.
    - ``Attach.Ram``, ``Attach.Rear``: the nose's and the tail's furthest point at bumper height.

    Points set by hand and one size on every car ran the Stratos's plates from wheel to wheel, stood its plough a
    metre off the nose and buried its spotlight, cage and scoop inside the body (Unity check, 3 Dec 2026). A vehicle
    without front and rear wheels (the trailer, the wrecks) gets none.
    """
    wheels = [o for o in objs if o.type == "MESH" and o.name.startswith("Wheel.")]
    front = [o for o in wheels if o.name.startswith("Wheel.F")]
    rear = [o for o in wheels if o.name.startswith("Wheel.R")]
    if not front or not rear:
        return None
    body = [o for o in objs if o.type == "MESH" and not o.name.startswith(("Wheel.", "Caliper.", "Light.", "Hook", "WeakPoint."))
            and not o.name.endswith((".Damaged", ".Cracked")) and ".LOD" not in o.name]
    tree, lo, hi = _body_tree(body)
    if tree is None:
        return None

    def radius(o):
        zs = [(o.matrix_world @ Vector(c)).z for c in o.bound_box]
        return (max(zs) - min(zs)) / 2

    def steps(a, b, d):
        return [a + i * d for i in range(max(1, int((b - a) / d) + 1))]

    def cast(origin, direction):
        return tree.ray_cast(Vector(origin), Vector(direction), 100.0)[0]

    def down(x, y):
        h = cast((x, y, hi.z + 1.0), (0, 0, -1))
        return h.z if h else None

    def side(y, z):                     # the body's half width at (y, z): the further out of its two sides
        far = hi.x - lo.x + 1.0
        ws = [abs(h.x) for h in (cast((s * far, y, z), (-s, 0, 0)) for s in (1, -1)) if h]
        return max(ws) if ws else None

    def face(z, d):                     # the centre line's furthest point forward (d 1) or back (d -1) at height z
        h = cast((0.0, lo.y - 1.0 if d > 0 else hi.y + 1.0, z), (0, d, 0))
        return h.y if h else None

    nodes, fit = {}, {}
    # The doors: the gap between the arches (a truck's cab door is a quarter of it, the sleeper and tanks the rest, so
    # there just the door), and the band of the door's height where the side stands within 8 cm of its widest (above
    # it the side tumbles in to the glass), not counting a step or tank standing out 15 cm below it: on the Titan the
    # plate ran 4 m along at its step's height, standing off over the tank (Unity check, 3 Dec 2026).
    y0 = max(o.matrix_world.translation.y for o in front) + max(radius(o) for o in front) + ARCH_CLEAR
    y1 = min(o.matrix_world.translation.y for o in rear) - max(radius(o) for o in rear) - ARCH_CLEAR
    door = next((o for o in objs if o.type == "MESH" and o.name == "Door.L"), None)
    d_lo, d_hi = scene_bounds([door]) if door is not None else (Vector((0, y0, 0.05)), Vector((0, y1, hi.z)))
    dy0, dy1 = max(d_lo.y, y0), min(d_hi.y, y1)
    if 0.6 <= dy1 - dy0 < 0.35 * (y1 - y0):
        y0, y1 = dy0, dy1
    ym = (y0 + y1) / 2
    prof = [(z, side(ym, z)) for z in steps(d_lo.z, d_hi.z, 0.01)]
    prof = [(z, w) for z, w in prof if w]
    med = sorted(w for _, w in prof)[len(prof) // 2]
    prof = [(z, w) for z, w in prof if w <= med + 0.15]
    k = max(range(len(prof)), key=lambda i: prof[i][1])
    a = b = k
    while a > 0 and prof[a - 1][1] >= prof[k][1] - 0.08:
        a -= 1
    while b + 1 < len(prof) and prof[b + 1][1] >= prof[k][1] - 0.08:
        b += 1
    sill, belt = prof[a][0], prof[b][0]
    # the window's sill: where the side has rolled in 10 cm from its widest, above the shoulder
    glass = next((z for z in steps(belt, hi.z, 0.01) if (side(ym, z) or 0.0) < prof[k][1] - 0.1), belt)
    z0, z1 = sill + 0.02, min(belt - 0.02, sill + 0.72)
    if z1 - z0 < 0.25:
        z0, z1 = (sill + belt) / 2 - 0.125, (sill + belt) / 2 + 0.125
    span = y1 - y0
    xs = [side(y, z) for y in steps(y0 + 0.1 * span, y1 - 0.1 * span, 0.8 * span / 6)
          for z in steps(z0, z1, (z1 - z0) / 4)]
    xp = max(x for x in xs if x)
    nodes["Attach.ArmorL"] = (xp, ym, (z0 + z1) / 2)
    nodes["Attach.ArmorR"] = (-xp, ym, (z0 + z1) / 2)
    fit["armor"] = [0.0, z1 - z0, span]

    # The greenhouse, from the windscreen's foot (where the bonnet ends; a truck's bonnet runs on under its upright
    # glass, an RV's under the bunk over its cab, so there it's where the bonnet comes out from under them, looking
    # down) back along the centre line, at most 3 m (a truck's bed or trailer is no cabin), its top smoothed over 20 cm
    # (no aerials, lamps or crane posts): the roof is the run round its highest point within 6 cm of it, if it runs
    # 30 cm (an open car has none, and no cage). The windscreen climbs from its foot until it levels off (rising under
    # 1.5 cm in 10 cm: a truck's sleeper behind its cab rises higher than the cab's roof), as wide as the pillars beside
    # it halfway along (met low down: the glass curves down to them, so a level cast higher up passes over it).
    hood = next((o for o in objs if o.type == "MESH" and o.name == "Hood"), None)
    if hood is not None:
        h_lo, h_hi = scene_bounds([hood])
        y_ws = h_hi.y
        z_ws = down(0.0, y_ws + 0.02) or h_hi.z
        if z_ws > h_hi.z + 0.15:
            y_ws, z_ws = next(((y, z) for y, z in ((y_ws - 0.02 * i, down(0.0, y_ws - 0.02 * i)) for i in range(1, 50))
                               if z is not None and z <= h_hi.z + 0.05), (y_ws, z_ws))
        ys = steps(y_ws, min(hi.y, y_ws + 3.0), 0.02)
        raw = [down(0.0, y) or 0.0 for y in ys]
        tops = [sorted(raw[max(0, i - 5):i + 6])[len(raw[max(0, i - 5):i + 6]) // 2] for i in range(len(raw))]
        k = max(range(len(ys)), key=lambda i: tops[i])
        a, b = k, k
        while a > 0 and tops[a - 1] >= tops[k] - 0.06:
            a -= 1
        while b + 1 < len(ys) and tops[b + 1] >= tops[k] - 0.06:
            b += 1
        y_head, y_back, roof_z = ys[a], ys[b], tops[k]
        roofed = y_back - y_head >= 0.3
        if not roofed:                  # an open car: the windscreen's frame is its top, within 80 cm of its foot
            a = max(range(min(len(ys), 40)), key=lambda i: raw[i])
            y_head = y_back = ys[a]
        y_roof = (y_head + y_back) / 2
        w = next((i for i in range(5, min(a, len(ys) - 5)) if tops[i + 5] - tops[i] < 0.015), a) if roofed else a
        z_head = raw[w]
        if ys[w] - y_ws < 0.5 * (z_head - z_ws):    # upright (a truck's): a level cast runs along the glass, so the cab
            x = side(ys[w] + 0.1, (z_ws + z_head) / 2) or 0.0       # behind it gives the width
        else:
            x = side((ys[0] + ys[w]) / 2, max(belt + 0.05, z_ws + 0.2 * (z_head - z_ws))) or 0.0
        nodes["Attach.Windshield"] = (0.0, y_ws, z_ws)
        fit["windshield"] = [2 * x, z_head + 0.02 - z_ws, ys[w] - y_ws]
        # no windscreen is over a metre tall: an RV's sits under the bunk over its cab, and looking down, the bunk's
        # front is what's measured (1.5 m), so it gets no guard
        if not (x > 0.0 and 0.05 < z_head - z_ws < 1.0):
            fit["windshield"] = [0.0, 0.0, 0.0]
        # the side windows' bars: a frame each side from the sill up the glass to the roof's edge, leaning in with it,
        # measured where the sill was found (a mid-engined car's haunches rise wider behind it), and as long as the
        # glass stays that wide at the top (the cabin narrows to the windscreen and the back light, and a straight rail
        # past that stood off in the air)
        z_edge = (down(0.0, ym) or roof_z) - 0.06
        wc, wr = side(ym, glass + 0.01), side(ym, z_edge)
        y_c0 = y_c1 = y_head
        if roofed and wc and wr:
            yc = steps(y_head, y_back, 0.02)
            ok = [(side(y, z_edge) or 0.0) >= wr - 0.03 for y in yc]
            a = b = min(range(len(yc)), key=lambda j: abs(yc[j] - ym))
            while a > 0 and ok[a - 1]:
                a -= 1
            while b + 1 < len(yc) and ok[b + 1]:
                b += 1
            y_c0, y_c1 = (yc[a], yc[b]) if ok[a] else (y_head, y_head)
        nodes["Attach.Cabin"] = (0.0, y_c0, glass)
        fit["cage"], fit["cage_lean"] = [0.0, 0.0, 0.0], 0.0
        # a side window is 20 to 80 cm of glass, upright or leaning in; anything else (a box-sided RV's or truck's side,
        # where the widest point is a step or a tank and the glass doesn't roll in) gets no bars
        lean = math.degrees(math.atan2((wc or 0.0) - (wr or 0.0), z_edge - glass))
        tall = math.hypot((wc or 0.0) - (wr or 0.0), z_edge - glass)
        if y_c1 - y_c0 >= 0.3 and 0.2 <= tall <= 0.8 and -5.0 <= lean <= 45.0:
            fit["cage"], fit["cage_lean"] = [2 * (wc + 0.02), tall, y_c1 - y_c0], round(lean, 1)
        y_hood = (h_lo.y + y_ws) / 2         # the bonnet seen from above (an RV's runs on under its bunk)
    else:                               # no bonnet (the chopper): the top's highest point stands for the cabin
        ys = steps(lo.y, hi.y, 0.02)
        tops = [down(0.0, y) or 0.0 for y in ys]
        k = max(range(len(ys)), key=lambda i: tops[i])
        y_roof = ys[k]
        nodes["Attach.Windshield"] = nodes["Attach.Cabin"] = (0.0, y_roof, tops[k])
        fit["windshield"], fit["cage"], fit["cage_lean"] = [0.0, 0.0, 0.0], [0.0, 0.0, 0.0], 0.0
        y_hood = min(o.matrix_world.translation.y for o in front)
    nodes["Attach.Roof"] = (0.0, y_roof, down(0.0, y_roof) or hi.z)
    nodes["Attach.Hood"] = (0.0, y_hood, down(0.0, y_hood) or belt)

    # The bumpers: the nose's and tail's furthest points between 33 cm up (a plough's foot then clears the road) and
    # bumper height.
    band = steps(0.33, max(0.45, min(0.9, 0.4 * hi.z)), 0.02)
    nose = [(face(z, 1), z) for z in band]
    tail = [(face(z, -1), z) for z in band]
    y, z = min((y, z) for y, z in nose if y is not None)
    nodes["Attach.Ram"] = (0.0, y, z)
    y, z = max((y, z) for y, z in tail if y is not None)
    nodes["Attach.Rear"] = (0.0, y, z)

    for name, p in nodes.items():
        e = bpy.data.objects.get(name)
        if e is None:
            add_empty(name, p)
        else:
            e.location = Vector(p)
    return {k: _round(v, 3) if isinstance(v, list) else v for k, v in fit.items()}


def deck_profile(objs, step=0.1):
    """
    The top of a vehicle along its length, for whatever rides on it (the infected that leap on lie across the bonnet
    and the boot, and hang off the doors): the height of the first surface met looking straight down, every ``step``
    metres from the back to the front, along the centre line ("mid") and at ``side_x`` either side, the window line's
    reach ("side", the lower of the two). Unity metres: z forward, y up, x across (``to_unity``).
    The game can't measure the model itself (meshes import unreadable), so it reads this from the manifest.
    """
    tree, lo, hi = _body_tree(objs)
    if tree is None:
        return None
    top = hi.z + 1.0

    def down(bx, by):
        hit = tree.ray_cast(Vector((bx, by, top)), Vector((0, 0, -1)), top - lo.z + 1.0)
        return 0.0 if hit[0] is None else hit[0].z - lo.z

    side_x = round(max(hi.x, -lo.x) * 0.72, 2)
    # Unity z = -Blender y: walk Blender y from the front (lo.y) to the back, written back to front in Unity z.
    z0 = math.floor(-hi.y / step) * step
    n = int(math.ceil((-lo.y - z0) / step)) + 1
    mid, side = [], []
    for i in range(n):
        by = -(z0 + i * step)
        mid.append(round(down(0.0, by), 2))
        side.append(round(min(down(side_x, by), down(-side_x, by)), 2))
    return {"z0": round(z0, 2), "step": step, "side_x": side_x, "mid": mid, "side": side}


def export_model(name, kit, display_name=None, extra=None, footprint=None, out_dir=None, smooth=False):
    """Write ``<kit>/<name>.fbx`` and ``<name>.json`` from the current scene.

    ``extra`` adds kit-specific manifest keys (cars: brand, paint, ...).
    ``footprint`` (props) defaults to the bounding box width and length.
    Returns the manifest dict.
    """
    out_dir = out_dir or os.path.join(MODELS_DIR, kit)
    os.makedirs(out_dir, exist_ok=True)
    bpy.context.view_layer.update()  # new objects have no matrix_world until this
    fit = upgrade_fit(list(bpy.context.scene.objects)) if kit == "cars" else None
    if fit:
        bpy.context.view_layer.update()     # its Attach.* empties
    objs = list(bpy.context.scene.objects)
    mat = shared_material()
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
            # triangulate on export so Unity never guesses at concave n-gons
            if not any(m.type == "TRIANGULATE" for m in o.modifiers):
                mod = o.modifiers.new("Triangulate", "TRIANGULATE")
                mod.quad_method = "BEAUTY"
                mod.ngon_method = "BEAUTY"
                mod.keep_custom_normals = o.data.has_custom_normals   # a car's fixed normals (meshy_import)
    lo, hi = scene_bounds(objs)
    size_b = hi - lo
    size_unity = [size_b.x, size_b.z, size_b.y]
    nodes = {}
    for o in sorted(objs, key=lambda x: x.name):
        nodes[o.name] = _round(to_unity(o.matrix_world.translation))

    # triangle count after triangulation (n-gon -> n-2 triangles)
    tris = triangle_count(objs)

    manifest = {
        "name": name,
        "kit": kit,
        "display_name": display_name or name.replace("_", " ").title(),
        "size": _round(size_unity, 3),
        "nodes": nodes,
        "triangles": tris,
    }
    if footprint is not None or kit in ("route66",):
        fp = footprint if footprint is not None else (size_unity[0], size_unity[2])
        manifest["footprint"] = _round(fp, 3)
    if extra:
        manifest.update(extra)
    if kit == "cars":
        deck = deck_profile(objs)
        if deck:
            manifest["deck"] = deck
        if fit:
            manifest["fit"] = fit

    path = os.path.join(out_dir, name + ".fbx")
    for o in bpy.context.scene.objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"MESH", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE" if smooth else "OFF",
        use_tspace=False,
        colors_type="SRGB",
        prioritize_active_color=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="STRIP",
        embed_textures=False,
        use_custom_props=False,
        global_scale=1.0,
    )
    with open(os.path.join(out_dir, name + ".json"), "w") as fh:
        fh.write(dump_json(manifest) + "\n")
    return manifest


def export_skinned(name, kit, display_name, extra, nodes, out_dir=None, clip_fps=None):
    """Write ``<kit>/<name>.fbx`` and ``<name>.json`` for a skinned model (an armature with its meshes).

    With ``clip_fps``, every action on the armature goes out as its own take (named ``Armature|<action>``),
    keyed ``clip_fps`` times a second.

    The armature goes out as is (no baked space transform, which breaks skinning): Unity's FBX import turns
    it upright, and the game poses the bones relative to their rest pose, so it never relies on their axes.
    ``nodes`` are the joints the manifest lists (Unity space).
    """
    out_dir = out_dir or os.path.join(MODELS_DIR, kit)
    os.makedirs(out_dir, exist_ok=True)
    bpy.context.view_layer.update()
    objs = list(bpy.context.scene.objects)
    mat = shared_material()
    for o in objs:
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(mat)
            if not any(m.type == "TRIANGULATE" for m in o.modifiers):
                mod = o.modifiers.new("Triangulate", "TRIANGULATE")
                mod.quad_method = "BEAUTY"
                mod.ngon_method = "BEAUTY"
                mod.keep_custom_normals = True
    lo, hi = scene_bounds(objs)
    size_b = hi - lo
    manifest = {
        "name": name,
        "kit": kit,
        "display_name": display_name or name.replace("_", " ").title(),
        "size": _round([size_b.x, size_b.z, size_b.y], 3),
        "nodes": nodes,
        "triangles": triangle_count(objs),
    }
    manifest.update(extra or {})
    path = os.path.join(out_dir, name + ".fbx")
    for o in bpy.context.scene.objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
        colors_type="SRGB",
        prioritize_active_color=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=False,
        armature_nodetype="NULL",
        bake_anim=bool(clip_fps),
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=bool(clip_fps),
        bake_anim_force_startend_keying=True,
        bake_anim_step=(bpy.context.scene.render.fps / clip_fps) if clip_fps else 1.0,
        bake_anim_simplify_factor=1.0,
        path_mode="STRIP",
        embed_textures=False,
        use_custom_props=False,
        global_scale=1.0,
    )
    with open(os.path.join(out_dir, name + ".json"), "w") as fh:
        fh.write(dump_json(manifest) + "\n")
    return manifest


def write_kit_manifest(kit, manifests, out_dir=None):
    out_dir = out_dir or os.path.join(MODELS_DIR, kit)
    models = []
    for m in manifests:
        entry = {"name": m["name"], "display_name": m.get("display_name"), "size": m["size"]}
        if "footprint" in m:
            entry["footprint"] = m["footprint"]
        for k in ("category", "kind", "attach", "brand", "height", "texture"):
            if k in m:
                entry[k] = m[k]
        models.append(entry)
    data = {"kit": kit, "models": models}
    with open(os.path.join(out_dir, kit + "_kit.json"), "w") as fh:
        fh.write(dump_json(data) + "\n")
    return data


# --------------------------------------------------------------------------
# Model registry: each kit script registers builder functions here.


@dataclass
class ModelDef:
    name: str
    kit: str
    build: object
    description: str = ""


REGISTRY: dict[str, list] = {}
# (kit, name) -> build function that replaces the scripted one (meshy_import.py registers the Meshy models here).
OVERRIDES: dict = {}


def model(kit, name=None, description=""):
    """Decorator: ``@model('route66')`` registers a build function whose
    name (minus a ``build_`` prefix) is the model name."""

    def wrap(fn):
        n = name or fn.__name__.replace("build_", "")
        REGISTRY.setdefault(kit, []).append(ModelDef(n, kit, fn, description))
        return fn

    return wrap


def build_kit(kit, only=None, verbose=True):
    manifests = []
    for md in REGISTRY.get(kit, []):
        if only and md.name not in only:
            continue
        reset_scene()
        m = OVERRIDES.get((kit, md.name), md.build)()
        manifests.append(m)
        if verbose:
            print("  %-22s %6d tris  size %s" % (m["name"], m["triangles"], m["size"]))
    if not only:
        write_kit_manifest(kit, manifests)
    return manifests
