"""
Draws a frame of a level as the game will, without Unity, through the game's own shaders: the sky (ComicSkyPaint),
the land (ComicGroundPaint), the road (ComicRoadPaint), the scenery and Cal's car (as ComicToon), all lit by
ComicLight with the sun's shadow, in HDR; then the film and the comic print (ComicPrint) with the scene's ink edges,
as ComicPostFX does. Each pass's HLSL wrapper (look/*.hlsl) includes the game's own files, compiled HLSL -> SPIR-V
(glslang) -> GLSL (SPIRV-Cross) and run on Mesa's software OpenGL. Unity's axes throughout; z is mirrored for GL.

    dotnet run --project tools/preview -c Release -- 3 600 out/l3_600            (exports the view; chase, high or farm)
    <blender python> tools/preview/bake_models.py -- out/models <models...>      (the models the view lists, and the car)
    python render_look.py out/l3_600 out/l3_600.png [--film] [--speed 25]

--film draws the film alone (no print), as L1 is to L11. Needs moderngl, numpy, pillow; glslangValidator, spirv-cross.
What it leaves out: the zombies and other cars, particles, headlights' pools, stars' twinkle and the HUD.
"""
import argparse
import hashlib
import json
import math
import os
import subprocess
import sys
import tempfile

import moderngl
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.join(HERE, "..", "..", "Assets", "OneLastDrive", "Resources", "Shaders")
ATLAS = os.path.join(SHADERS, "..", "Atlases", "shared_atlas.png")
GROUND = os.path.join(SHADERS, "..", "Ground")          # the ground photo tiles (tools/textures/ground_tiles.py)
W, H = 2868, 1320          # iPhone 17 Pro Max, held sideways
CACHE = os.path.join(tempfile.gettempdir(), "old_look_cache")

# ComicPostFX's settings (its defaults), and the print's (fit_print.py's, which ComicPostFX's defaults also are).
POST = dict(Exposure=1.25, Contrast=1.06, Bloom=0.55, BloomThreshold=1.1, Vignette=0.28, Grain=0.3, Ink=0.0,
            EdgeNormal=0.55, EdgeDepth=0.12)
sys.path.insert(0, HERE)
from comic_still import DEFAULTS as PRINT_DEFAULTS, lut_path, read_lut  # noqa: E402
PRINT = {k: v for k, v in PRINT_DEFAULTS.items() if k.startswith("_Comic")}
PRINT["_ComicA"] = (0.0,) + tuple(PRINT["_ComicA"][1:])     # off, as ComicPostFX.Comic is now; --print turns it on


def lin(c):
    return [pow(max(0.0, x), 2.2) for x in c[:3]]


def lerp(a, b, t):
    return [x + (y - x) * t for x, y in zip(a, b)]


def frag(name):
    """The GLSL of look/<name>.hlsl, compiled once per change."""
    src = open(os.path.join(HERE, "look", name + ".hlsl")).read()
    deps = "".join(open(os.path.join(SHADERS, f)).read() for f in sorted(os.listdir(SHADERS)) if f.endswith(".cginc"))
    deps += open(os.path.join(HERE, "look", "common.hlsl")).read()
    key = hashlib.sha1((src + deps).encode()).hexdigest()[:16]
    os.makedirs(CACHE, exist_ok=True)
    out = os.path.join(CACHE, f"{name}_{key}.frag")
    if not os.path.exists(out):
        spv = out + ".spv"
        r = subprocess.run(["glslangValidator", "-D", "--hlsl-dx9-compatible", "-S", "frag", "-e", "main", "-V", "-I" + SHADERS,
                            "-I" + os.path.join(HERE, "look"), os.path.join(HERE, "look", name + ".hlsl"), "-o", spv], capture_output=True, text=True)
        if r.returncode:
            sys.exit(r.stdout + r.stderr)
        subprocess.run(["spirv-cross", spv, "--version", "330", "--no-420pack-extension", "--glsl-emit-ubo-as-plain-uniforms", "--output", out],
                       check=True, capture_output=True)
    return open(out).read()


def setu(prog, name, value):
    """Sets a uniform by its HLSL name (SPIRV-Cross puts globals in a struct)."""
    for key in prog:
        if key == name or key.endswith("." + name) or key.endswith("." + name + "[0]") or key == name + "[0]":
            try:
                prog[key].value = value
            except Exception:
                prog[key].write(np.array(value, "f4").tobytes())
            return True
    return False


# ---- vertex shaders (Unity's left hand to GL's right: z mirrored)

VS_GROUND = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_nrm; in vec4 in_mask; in vec2 in_road;
out vec4 i_mask; out vec3 i_wn; out vec3 i_wp; out vec2 i_road;
void main() { i_mask = in_mask; i_wn = in_nrm; i_wp = in_pos; i_road = in_road; gl_Position = mvp * vec4(in_pos.xy, -in_pos.z, 1.0); }
"""

VS_WATER = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_uv;
out vec3 i_uv; out vec3 i_wp;
void main() { i_uv = in_uv; i_wp = in_pos; gl_Position = mvp * vec4(in_pos.xy, -in_pos.z, 1.0); }
"""

VS_ROAD = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_col; in vec4 in_road; in vec3 in_nrm;
out vec4 i_road; out vec3 i_col; out vec3 i_wn; out vec3 i_wp;
void main() { i_road = in_road; i_col = pow(in_col, vec3(2.2)); i_wn = in_nrm; i_wp = in_pos; gl_Position = mvp * vec4(in_pos.xy, -in_pos.z, 1.0); }
"""

# An instance's turn: its yaw (degrees), then leant along the road by i_lean.x degrees about the road's right, the road
# running at yaw i_lean.y (WorldView: the road's turn, PropPlacement.PitchDeg, the prop's own turn; page 9's pier).
# i_turn: yaw, size, a moving part's phase, and its height over its size (ScenePiece.Rise: a short patch of grass).
# A corn patch's or a grass run's foot sheared to the slope under it, i_slope the rise per metre along x and z
# (SceneryView, Core's PlantSlope).
TURN = """
in vec3 i_at; in vec4 i_turn; in vec2 i_lean; in vec2 i_slope;
vec3 turn(vec3 p) {
    float y = radians(i_turn.x), c = cos(y), s = sin(y), t = radians(i_lean.x);
    vec3 v = vec3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z);
    vec3 a = vec3(cos(radians(i_lean.y)), 0.0, -sin(radians(i_lean.y)));
    return v * cos(t) + cross(a, v) * sin(t) + a * dot(a, v) * (1.0 - cos(t));
}
vec3 world(vec3 p) { vec3 w = turn(p * vec3(1.0, i_turn.w, 1.0)) * i_turn.y; w.y += dot(i_slope, w.xz); return w + i_at; }
"""

# Models, instanced: each instance's place, turn, size and moving part's phase; rotors spin, beams nod.
VS_MODEL = """
#version 330
uniform mat4 mvp;
uniform float spin;
in vec3 in_pos; in vec3 in_nrm; in vec3 in_col; in vec2 in_uv0; in vec2 in_uv1; in float in_rotor; in vec2 in_piv;
out vec4 i_uvPart; out vec4 i_color; out vec3 i_wn; out vec3 i_wp;
""" + TURN + """
void main() {
    vec3 p = in_pos, n = in_nrm;
    if (in_rotor > 0.5 && in_rotor < 1.5) {
        vec3 piv = vec3(in_piv.x, in_piv.y, p.z);
        vec3 q = p - piv;
        float a = spin > 0.5 ? i_turn.z * 6.2832 : sin(i_turn.z * 6.2832) * 0.28;
        float c = cos(a), s = sin(a);
        if (spin > 0.5) { q = vec3(c * q.x - s * q.y, s * q.x + c * q.y, q.z); n = vec3(c * n.x - s * n.y, s * n.x + c * n.y, n.z); }
        else { q = vec3(q.x, c * q.y - s * q.z, s * q.y + c * q.z); }
        p = q + piv;
    }
    vec3 w = world(p);
    i_wn = turn(normalize(n * vec3(1.0, 1.0 / i_turn.w, 1.0)));
    i_wp = w;
    float part = floor(in_uv1.x + 0.5);
    i_color = vec4(pow(in_col, vec3(2.2)), in_uv1.y);
    i_uvPart = vec4(in_uv0, part, 0.0);
    gl_Position = mvp * vec4(w.xy, -w.z, 1.0);
}
"""

# ComicToon's ink hull: pushed out in screen space, about 1.5 px at 1080 lines, thinning with distance.
VS_HULL = VS_MODEL.replace("void main() {", """uniform vec2 screen; uniform float width;
void mainHull();
void main() { mainHull(); }
void mainHull() {""").replace("    gl_Position = mvp * vec4(w.xy, -w.z, 1.0);\n}", """    vec4 clip = mvp * vec4(w.xy, -w.z, 1.0);
    vec4 cn = mvp * vec4(w.xy + i_wn.xy, -(w.z + i_wn.z), 1.0);
    vec2 dir = cn.xy / cn.w - clip.xy / clip.w;
    float len = length(dir);
    dir = len > 1e-6 ? dir / len : vec2(0.0);
    float px = width * 1.5 * (screen.y / 1080.0) * mix(1.0, 0.3, clamp(clip.w / 120.0, 0.0, 1.0));
    clip.xy += dir * (px * 2.0 / screen) * clip.w;
    gl_Position = clip;
}""")

FS_HULL = """
#version 330
uniform vec3 ink; uniform vec3 fogCol; uniform vec3 cam; uniform vec3 fogParams;
in vec3 i_wp; out vec4 o;
void main() {
    float f = clamp((distance(i_wp, cam) - fogParams.x) / max(fogParams.y - fogParams.x, 0.001), 0.0, 1.0);
    o = vec4(mix(ink, fogCol, (1.0 - (1.0 - f) * (1.0 - f)) * 0.9 * fogParams.z), 1.0);
}
"""

# The scene's depth and normals for the print's edges (Unity's DepthNormals: view normals, depth / far).
FS_DN = """
#version 330
uniform mat3 viewRot; uniform vec3 cam; uniform vec3 camFwd; uniform float far;
in vec3 i_wn; in vec3 i_wp; out vec4 o;
void main() { o = vec4(normalize(viewRot * normalize(vec3(i_wn.xy, -i_wn.z))), dot(i_wp - cam, camFwd) / far); }
"""

VS_DEPTH = """
#version 330
uniform mat4 lightVp;
in vec3 in_pos;
""" + TURN + """
void main() {
    vec3 w = world(in_pos);
    gl_Position = lightVp * vec4(w.xy, -w.z, 1.0);
}
"""
FS_DEPTH = "#version 330\nvoid main() {}\n"

# Leaves in the shadow map and the depth-normal pass: cut out by their alpha, as ComicFoliage's passes are.
VS_DEPTH_LEAF = """
#version 330
uniform mat4 lightVp;
in vec3 in_pos; in vec2 in_uv0; out vec2 v_uv;
""" + TURN + """
void main() {
    vec3 w = world(in_pos);
    v_uv = in_uv0;
    gl_Position = lightVp * vec4(w.xy, -w.z, 1.0);
}
"""
FS_DEPTH_LEAF = "#version 330\nuniform sampler2D tex; in vec2 v_uv; void main() { if (texture(tex, v_uv).a < 0.5) discard; }\n"

# ComicWire: each wire a strip opened in screen space to its width (2.5 cm), at least 1.2 px, fading by coverage.
VS_WIRE = """
#version 330
uniform mat4 mvp; uniform vec2 screen; uniform float p11; uniform vec3 cam; uniform vec3 fogParams;
in vec3 in_pos; in vec3 in_dir; in float in_side;
out float v_cover; out float v_fog; out float v_side;
void main() {
    vec4 clip = mvp * vec4(in_pos.xy, -in_pos.z, 1.0);
    vec4 clip2 = mvp * vec4(in_pos.xy + in_dir.xy, -(in_pos.z + in_dir.z), 1.0);
    vec2 s1 = clip.xy / clip.w * screen, s2 = clip2.xy / clip2.w * screen;
    vec2 d = s2 - s1; d = dot(d, d) > 1e-6 ? normalize(d) : vec2(1.0, 0.0);
    vec2 perp = vec2(-d.y, d.x);
    float px = 0.025 * screen.y * 0.5 * p11 / max(clip.w, 0.01);
    clip.xy += perp * in_side * max(px, 1.2) * clip.w / screen;
    gl_Position = clip;
    v_cover = clamp(px / 1.2, 0.0, 1.0);
    float f = clamp((distance(in_pos, cam) - fogParams.x) / max(fogParams.y - fogParams.x, 0.001), 0.0, 1.0);
    v_fog = (1.0 - (1.0 - f) * (1.0 - f)) * 0.9;
    v_side = in_side;
}
"""
FS_WIRE = """
#version 330
uniform vec3 fogCol; uniform vec3 sun;
in float v_cover; in float v_fog; in float v_side; out vec4 o;
void main() {
    vec3 col = mix(vec3(0.035, 0.03, 0.028) + sun * 0.02, fogCol, v_fog);
    float edge = 1.0 - smoothstep(0.55, 1.0, abs(v_side));
    o = vec4(col, v_cover * mix(0.55, 1.0, edge) * (1.0 - v_fog * 0.6));
}
"""

VS_QUAD = """
#version 330
in vec2 in_xy; out vec2 i_uv;
void main() { i_uv = in_xy * 0.5 + 0.5; gl_Position = vec4(in_xy, 0.0, 1.0); }
"""

VS_SKY = """
#version 330
uniform mat4 invVp;
in vec2 in_xy; out vec3 i_dir;
void main() {
    vec4 p = invVp * vec4(in_xy, 1.0, 1.0);
    vec3 d = p.xyz / p.w;
    i_dir = vec3(d.x, d.y, -d.z);
    gl_Position = vec4(in_xy, 0.99999, 1.0);
}
"""

VS_FLAT = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_col; out vec3 v_col;
void main() { v_col = in_col; gl_Position = mvp * vec4(in_pos.xy, -in_pos.z, 1.0); }
"""
FS_FLAT = "#version 330\nin vec3 v_col; out vec4 o; void main() { o = vec4(v_col, 1.0); }\n"

# The horizon's rings: eye-centred; colour sRGB, linearised here; hz (azimuth 0..1, metres up, the profile's top, its
# slope) for ComicHorizonPaint.
VS_HORIZON = """
#version 330
uniform mat4 mvp;
uniform vec3 eye;
in vec3 in_pos; in vec3 in_col; in vec4 in_hz; in vec4 in_fc;
out vec4 i_hz; out vec3 i_col; out vec3 i_dir; out vec4 i_fc;
void main() {
    i_hz = in_hz; i_fc = in_fc; i_col = pow(in_col, vec3(2.2));
    i_dir = vec3(in_pos.x - eye.x, 0.0, in_pos.z - eye.z);
    gl_Position = mvp * vec4(in_pos.xy, -in_pos.z, 1.0);
}
"""

VS_STARS = """
#version 330
uniform mat4 vp;
in vec3 in_dir; in float in_b; out float v_b; out float v_size;
void main() { v_b = in_b; vec4 p = vp * vec4(in_dir.xy, -in_dir.z, 0.0); gl_Position = vec4(p.xy, p.w * 0.99998, p.w);
              v_size = 7.0 + in_b * 3.0; gl_PointSize = v_size; }
"""
FS_STARS = """
#version 330
uniform float stars; in float v_b; in float v_size; out vec4 o;
// A soft core two pixels across at half its peak at the least, as ComicSky's star quads draw it (no one-pixel specks).
void main() { float r = length(gl_PointCoord - 0.5) * v_size; float sig = max(1.2, 0.11 * v_size);
              o = vec4(vec3(0.85, 0.9, 1.0) * v_b * 3.0 * stars * exp(-r * r / (sig * sig)) * (1.2 / sig), 1.0); }
"""


def look_at(eye, at, up=(0, 1, 0)):
    eye, at, up = np.array(eye, "f8"), np.array(at, "f8"), np.array(up, "f8")
    f = at - eye
    f /= np.linalg.norm(f)
    s = np.cross(f, up)
    s /= np.linalg.norm(s)
    u = np.cross(s, f)
    m = np.identity(4)
    m[0, :3], m[1, :3], m[2, :3] = s, u, -f
    m[:3, 3] = -m[:3, :3] @ eye
    return m


def perspective(vfov, aspect, near, far):
    t = 1.0 / math.tan(math.radians(vfov) / 2)
    m = np.zeros((4, 4))
    m[0, 0], m[1, 1] = t / aspect, t
    m[2, 2], m[2, 3] = (far + near) / (near - far), 2 * far * near / (near - far)
    m[3, 2] = -1
    return m


def ortho(hw, hh, near, far):
    m = np.identity(4)
    m[0, 0], m[1, 1], m[2, 2], m[2, 3] = 1 / hw, 1 / hh, -2 / (far - near), -(far + near) / (far - near)
    return m


def gl(p):
    return (p[0], p[1], -p[2])


def chase(car, fwd, width, rear, near_wheel, speed, height=1.9):
    """Where ChaseCamera puts itself behind the car at this speed (Follow, BackFor, Frame), in Unity's axes."""
    aspect = W / H
    k = min(1.0, max(0.0, speed / 55.0))
    hfov = 64.0 + k * 10.0
    vfov = 2 * math.degrees(math.atan(math.tan(math.radians(hfov / 2)) / aspect))
    t = min(1.0, max(0.0, speed / 22.0))
    size = 0.35 + (0.20 - 0.35) * (t * t * (3 - 2 * t))
    up = height + k * 0.3                    # ChaseCamera.Height
    tan_v = math.tan(math.radians(vfov / 2))
    tan_h = tan_v * aspect
    aim = math.atan((2 * 0.17 - 1) * tan_v)

    def size_at(back):
        pitch = math.atan2(-up, max(0.05, back - near_wheel)) - aim
        depth = (back - rear) * math.cos(pitch) + (0.6 - up) * math.sin(pitch)
        return width / (2 * depth * tan_h) if depth > 0.05 else 99.0
    lo, hi = rear + 0.5, rear + 60.0
    for _ in range(18):
        mid = (lo + hi) / 2
        lo, hi = (mid, hi) if size_at(mid) > size else (lo, mid)
    back = (lo + hi) / 2
    car, fwd = np.array(car, "f8"), np.array(fwd, "f8")
    eye = car - fwd * back + np.array([0, up, 0])
    look = car + np.array([0, 1.1, 0]) + fwd * (4 + k * 5)
    # Frame(): pitch so the near wheels' contact sits at FrameAim of the screen height.
    f = look - eye
    f /= np.linalg.norm(f)
    right = np.cross([0, 1, 0], f)
    right /= np.linalg.norm(right)
    upv = np.cross(f, right)
    near = car - fwd * near_wheel
    rel = near - eye
    now = math.atan2(rel @ upv, rel @ f)
    want = math.atan((2 * 0.17 - 1) * tan_v)
    d = want - now                      # pitch down by d raises the point by d
    f2 = f * math.cos(d) - upv * math.sin(d)
    return eye, eye + f2 * 10, vfov


def read_bin(path, cols):
    raw = open(path, "rb").read()
    n = np.frombuffer(raw[:4], "i4")[0]
    return np.frombuffer(raw[4:4 + n * cols * 4], "f4").reshape(-1, cols)


def normals(v, idx):
    tri = idx.reshape(-1, 3)
    a, b, c = v[tri[:, 0]], v[tri[:, 1]], v[tri[:, 2]]
    fn = np.cross(b - a, c - a)
    acc = np.zeros_like(v)
    for k in range(3):
        np.add.at(acc, tri[:, k], fn)
    acc /= np.maximum(np.linalg.norm(acc, axis=1, keepdims=True), 1e-9)
    return acc.astype("f4")


def coverage_mips(a):
    """A cut-out map's mipmaps as Unity's importer makes them with Mip Maps Preserve Coverage at 0.5 (ProjectSetup):
    each level's alpha scaled so as much of it passes the cut as at full size. Left to GL's plain average, a grass
    blade's few texels fade under the cut a few metres off and a tuft stood as its dense base alone, a flat-topped box."""
    levels, cov = [a], float((a[..., 3] >= 0.5).mean())
    raw = a
    while min(raw.shape[:2]) > 1:
        h, w = raw.shape[:2]
        raw = raw[:h // 2 * 2, :w // 2 * 2].reshape(h // 2, 2, w // 2, 2, 4).mean((1, 3))
        lvl = raw.copy()
        al = lvl[..., 3]
        if 0 < cov < 1 and al.max() > 0:
            edge = float(np.quantile(al, 1 - cov))
            if edge > 1e-3:
                lvl[..., 3] = np.clip(al * 0.5 / edge, 0, 1)
        levels.append(lvl)
    return levels


def texture(ctx, path, srgb=True):
    img = Image.open(path).convert("RGBA")
    a = np.asarray(img, "f4")[::-1] / 255.0
    if srgb:
        a[..., :3] = np.power(a[..., :3], 2.2)
    t = ctx.texture(img.size, 4, a.astype("f4").tobytes(), dtype="f4")
    t.build_mipmaps()
    if a[..., 3].min() < 0.5:                       # a cut-out (leaf, corn and grass cards)
        for k, lvl in enumerate(coverage_mips(a)[1:], 1):
            t.write(np.ascontiguousarray(lvl, "f4").tobytes(), level=k)
    t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR)
    t.anisotropy = 8.0
    return t


def ground_photos(ctx, layers):
    """The ground photo tiles as two texture arrays, colour (linear, half float) and relief, as GroundPhotos.Build makes
    them; None if any tile is missing (the ground then stays painted, as in the game)."""
    out = []
    for suffix, srgb in (("_color", True), ("_normal", False)):
        stack = []
        for t in layers:
            path = os.path.join(GROUND, t["name"] + suffix + ".jpg")
            if not os.path.exists(path):
                return None
            a = np.asarray(Image.open(path).convert("RGB"), "f4")[::-1] / 255.0
            stack.append(np.power(a, 2.2) if srgb else a)
        h, w = stack[0].shape[:2]
        data = np.ascontiguousarray(np.stack(stack))
        arr = ctx.texture_array((w, h, len(stack)), 3, data.astype("f2" if srgb else "f4").tobytes(), dtype="f2" if srgb else "f4")
        arr.build_mipmaps()
        arr.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR)
        arr.anisotropy = 4.0
        out.append(arr)
    return out


def bind_photos(prog, arrays, units=(6, 7)):
    """Points the program's samplers of _OLD_GroundTex and _OLD_GroundNrm (SPIRV-Cross names them after the texture and
    its sampler) at the photo arrays."""
    if arrays is None:
        return
    for key in prog:
        for tex, unit in (("_OLD_GroundTex", units[0]), ("_OLD_GroundNrm", units[1])):
            if tex + "sampler" in key.replace(".", "") or key.endswith(tex):
                prog[key].value = unit
    arrays[0].use(location=units[0])
    arrays[1].use(location=units[1])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("out")
    ap.add_argument("--film", action="store_true", help="the film alone, no print (the game's default now)")
    ap.add_argument("--print", dest="printed", action="store_true", help="with the comic print (off in the game)")
    ap.add_argument("--ink", action="store_true", help="with the ink hull and the scene's edge ink (off in the game)")
    ap.add_argument("--colour-only", action="store_true", help="the Meshy models' colour maps alone, as before 29 Nov 2026")
    ap.add_argument("--speed", type=float, default=25.0, help="the car's speed, m/s, for the camera and motion blur")
    ap.add_argument("--set", action="append", default=[], help="override a print uniform, e.g. ComicA=1,0.5,1,0.0045")
    ap.add_argument("--no-photos", action="store_true", help="the ground painted alone, without the ground photos (as before 29 Nov 2026)")
    a = ap.parse_args()
    if a.ink:
        POST["Ink"] = 1.0
    if a.printed:
        PRINT["_ComicA"] = (1.0,) + tuple(PRINT["_ComicA"][1:])
    for s in a.set:
        k, v = s.split("=")
        PRINT["_" + k.lstrip("_")] = tuple(float(x) for x in v.split(","))

    view = json.load(open(os.path.join(a.src, "view.json")))
    lk = view["look"]
    models_dir = os.environ.get("PREVIEW_MODELS", os.path.join(HERE, "out", "models"))
    ctx = moderngl.create_standalone_context(backend="egl")
    ctx.front_face = "ccw"              # the bake turns Blender into Unity by a reflection, and z is mirrored again here

    def load_model(name):
        p = os.path.join(models_dir, name + ".bin")
        if not os.path.exists(p):
            print("  no baked model for", name)
            return None
        v = read_bin(p, 16)
        texf = os.path.join(models_dir, name + ".tex")
        tp = open(texf).read().strip() if os.path.exists(texf) else ""
        tex = texture(ctx, tp) if tp else None
        # Its normal and surface maps beside the colour map, where it has them (the Meshy models).
        maps = {}
        for tag in ("normal", "surface"):
            mp = tp.replace("_color.", "_" + tag + ".") if tp else ""
            maps[tag] = texture(ctx, mp, srgb=False) if mp and os.path.exists(mp) and not a.colour_only else None
        part, lod = v[:, 13] % 10, np.floor(v[:, 13] / 10)
        lods = []
        for k in range(3):
            wood, leaf = v[(part < 1.5) & (lod == k)], v[(part >= 1.5) & (lod == k)]    # its Leaves draw as ComicFoliage
            lods.append(dict(buf=ctx.buffer(wood.tobytes()) if len(wood) else None, leaf=ctx.buffer(leaf.tobytes()) if len(leaf) else None, tex=tex))
        near = v[lod == 0]
        return dict(v=v, buf=lods[0]["buf"], leaf=lods[0]["leaf"], tex=tex, normal=maps["normal"], surface=maps["surface"],
                    lods=lods if (lod > 0).any() else None,
                    top=float(near[:, 1].max()), width=float(near[:, 0].max() - near[:, 0].min()), rear=float(-near[:, 2].min()),
                    whole_tris=len(near) // 3, has_mid=bool((lod == 1).any()))

    # ---- camera
    car = view["car"]
    carm = load_model(car["model"])
    if view["view"] == "chase" and carm is not None:
        wheelbase = 2.75
        eye, at, vfov = chase(car["pos"], car["fwd"], carm["width"], carm["rear"] - 0.3, wheelbase * 0.5, a.speed)
    else:
        eye, at = np.array(view["eye"]), np.array(view["at"])
        vfov = 2 * math.degrees(math.atan(math.tan(math.radians(view.get("hfov", 64) / 2)) / (W / H)))
    far = 2800.0
    proj = perspective(vfov, W / H, 0.3, far)
    vmat = look_at(gl(eye), gl(at))
    vp = proj @ vmat
    mvp = vp.T.astype("f4").tobytes()
    cam_fwd = np.array(at) - np.array(eye)
    cam_fwd /= np.linalg.norm(cam_fwd)

    # ---- light
    sd = np.array(lk["sunDir"], "f8")
    sd /= np.linalg.norm(sd)
    toward = -sd
    light_col = [x * lk["sunIntensity"] for x in lin(lk["sun"])]       # linear intensity (SkyRig)
    fog = lin(lk["fog"])
    fog_params = (lk["fogStart"], lk["fogEnd"], 1.0)
    night = view["night"]

    # Globals every lit wrapper reads, as ComicMaterials.SetGlobalLook sets them (linear).
    # ComicMaterials scales these in sRGB, then SetGlobalColor linearises them.
    amb_sky = lin([x * 1.1 for x in lerp(lk["ambient"], lk["skyTop"], 0.25)])
    # From below: the fill, and the sun thrown back up by the ground (ComicMaterials.SetGlobalLook).
    bounce = lk["sunIntensity"] * max(0.0, -sd[1])
    amb_ground = [f + g * s * bounce for f, g, s in
                  zip(lin([x * 0.75 for x in lerp(lk["ambient"], lk["skyGround"], 0.35)]), lin(lk["skyGround"]), lin(lk["sun"]))]
    lit_globals = {
        "_OLD_InkColor": tuple(lin(lk["ink"]) + [1.0]), "_OLD_ShadowTint": tuple(lin(lk["shadowTint"]) + [1.0]),
        "_OLD_AmbientSky": tuple(amb_sky + [1.0]), "_OLD_AmbientGround": tuple(amb_ground + [1.0]),
        "_OLD_FogColor": tuple(fog + [1.0]), "_OLD_FogParams": (lk["fogStart"], lk["fogEnd"], 1.0, 0.0),
        "_OLD_SkyTopC": tuple(lin(lk["skyTop"]) + [1.0]), "_OLD_SkyHorizonC": tuple(lin(lerp(lk["skyHorizon"], lk["fog"], 0.5)) + [1.0]),
        "_OLD_SkyBelowC": tuple([x * min(1.0, lk["sunIntensity"]) for x in lin(lerp(lk["asphalt"], lk["skyGround"], 0.5))] + [1.0]), "_OLD_LaneLineC": tuple(lin(lk["laneLine"]) + [1.0]),
        "_OLD_RimStrength": 0.45 if lk["stars"] > 0.5 else 0.18, "_OLD_SunSoft": lk.get("sunSoft", 0.0), "_OLD_LeafGrey": lk.get("leafGrey", 0.0), "_OLD_NeonBoost": max(1.0, lk["neon"]),
        "_OLD_Wet": (1.0 if view.get("wet") else 0.0, 0.0, 0.0, 0.0),
        "_CamPos": tuple(list(eye) + [0.0]), "_LightDir": tuple(list(toward) + [0.0]), "_LightCol": tuple(light_col + [1.0]),
        "_Screen": (float(W), float(H), 0.0, 0.0),
    }
    # The land's own globals, as LandPainter.Bind sets them.
    crops = view["crops"]
    up_to, bases, rows = [], [], []
    for i in range(8):
        c = crops[min(i, len(crops) - 1)]
        up_to.append((c["upTo"] if i < len(crops) - 1 else (1.5 if i == len(crops) - 1 else 2.0), 0.0, 0.0, 0.0))
        bases.append(tuple(lin(c["base"]) + [c["spacing"]]))
        rows.append(tuple(lin(c["row"]) + [c["mottle"]]))
    land_globals = {
        "_OLD_LandGrid": tuple(view["grid"][:3] + [float(view["grid"][3])]),
        "_OLD_LandVerge": tuple(lin(view["verge"]) + [view["vergeMottle"]]), "_OLD_LandGravel": tuple(lin(view["gravel"]) + [view["gravelHalf"]]),
        "_OLD_LandMargin": tuple(lin(view["margin"]) + [1.0]), "_OLD_LandLawn": tuple(lin(view["lawn"]) + [1.0]),
        "_OLD_LandLot": tuple(lin(view["lot"]) + [float(view.get("city", 0))]), "_OLD_LandWild": tuple(lin(view["wild"]) + [float(view.get("wildScrub", 1))]),
        "_OLD_LandSand": tuple(lin(view["sand"]) + [view["seaLevel"]]),
        "_OLD_LandDetail": (1.0, 0.45 if night else 1.0, 1.0, float(view.get("open", 0))),
        "_OLD_Frontage": tuple(float(x) for x in view.get("frontage", [0.0, 0.0, 0.0, 0.0])),
        "_OLD_Channel": tuple(float(x) for x in view.get("channel", [0.0, 0.0, 0.0, 0.0])),
        "_OLD_ChannelBank": tuple(float(x) for x in view.get("channelBank", [0.0, 0.0, 0.0, 0.0])),
        "_OLD_LandCap": tuple(float(x) for x in view.get("cap", [0.0, 0.0, 0.0, 0.0])),
        "_OLD_LandWash": tuple(float(x) for x in view.get("wash", [0.0, 0.0, 0.0, 0.0])),
    }
    # The ground photos, as GroundPhotos.Bind sets them.
    plan = view.get("photos")
    photos = ground_photos(ctx, plan["layers"]) if plan and not a.no_photos else None
    photo_globals = [("_OLD_GroundOn", (1.0 if photos else 0.0, 0.0, 0.0, 0.0))]
    if photos:
        photo_globals += [("_OLD_LandLayers", tuple(float(x) for x in plan["land"])),
                          ("_OLD_RoadLayers", (float(plan["road"][0]), float(plan["road"][1]), 0.0, 0.0))]
    photo_tiles = [(t["size"], t["pull"], float(t["rows"]), float(t.get("stained", 0))) for t in plan["layers"]] if plan else []
    photo_tiles += [(1.0, 0.0, 0.0, 0.0)] * (16 - len(photo_tiles))
    # x the photo under each crop, y how much of it stands up (Crops.Stands; an older export: grass where it has no rows)
    photo_crops = [(float(c.get("photo", -1)), float(c.get("stands", 1.0 if c["spacing"] <= 0.01 else 0.0)), 0.0, 0.0)
                   for c in (crops[min(i, len(crops) - 1)] for i in range(8))]

    def write_array(prog, nm, arr):
        for key in prog:
            if key.endswith(nm) or key.endswith(nm + "[0]"):
                prog[key].write(np.array(arr, "f4").tobytes())

    def bind(prog, extra=()):
        for k, v in lit_globals.items():
            setu(prog, k, v)
        for k, v in extra:
            setu(prog, k, v)
        if "mvp" in prog:
            prog["mvp"].write(mvp)

    # ---- geometry
    raw = open(os.path.join(a.src, "ground.bin"), "rb").read()
    nv, nt = np.frombuffer(raw[:8], "i4")
    gverts = np.frombuffer(raw[8:8 + nv * 48], "f4")       # position, normal, mask, road (GroundData.Road)
    gidx = np.frombuffer(raw[8 + nv * 48:8 + nv * 48 + nt * 4], "i4")
    raw = open(os.path.join(a.src, "road.bin"), "rb").read()
    nv, nt = np.frombuffer(raw[:8], "i4")
    rv = np.frombuffer(raw[8:8 + nv * 40], "f4").reshape(-1, 10)
    ridx = np.frombuffer(raw[8 + nv * 40:8 + nv * 40 + nt * 4], "i4")
    rn = normals(rv[:, :3].astype("f8"), ridx)
    road = np.concatenate([rv, rn], 1).astype("f4")

    inst = read_bin(os.path.join(a.src, "scenery.bin"), 12)
    models = []
    hide = set(filter(None, os.environ.get("PREVIEW_HIDE", "").split(",")))      # models left out, to find one
    for mi, name in enumerate(view["models"]):
        if name in hide:
            continue
        sel = inst[inst[:, 0] == mi]
        m = load_model(name) if len(sel) else None
        if m is None:
            continue
        spin = 0.0 if name == "pumpjack" else 1.0
        placed = sel[:, 1:12].astype("f4")
        if m["lods"] is None:
            m.update(inst=ctx.buffer(placed.tobytes()), n=len(sel), spin=spin)
            models.append(m)
            continue
        # A plant's version by its distance, as SceneryView picks it (High): the whole tree nearer than 14 heights,
        # ".LOD1" to 45, ".LOD2" beyond; one under a thousand triangles whole (grass, corn, the bush) whole to 50
        # heights, then ".LOD2". (10 and 35 for all, as here until 14 Dec 2026, was the game's before 30 Nov.)
        # By how big it stands on the screen: through a lens narrower than the chase's, its distance over the lens's zoom
        # (view.json's "lens", SceneryView.Render).
        d = np.linalg.norm(placed[:, :3] - np.array(eye, "f4"), axis=1) / view.get("lens", 1.0)
        h = max(1.0, m["top"])
        near, mid = (h * 50, h * 50) if m["whole_tris"] <= 1000 or not m["has_mid"] else (h * 14, h * 45)
        pick = np.where(d < near, 0, np.where(d < mid, 1, 2))
        for k in range(3):
            sub = placed[pick == k]
            if len(sub):
                models.append(dict(m["lods"][k], normal=m["normal"], surface=m["surface"], inst=ctx.buffer(sub.tobytes()), n=len(sub), spin=spin))
    # The bridges (Core's BridgeFrame, as WorldView meshes it): flat faces in their vertex colours, weathered, casting
    # shadows.
    bpath = os.path.join(a.src, "bridges.bin")
    bridges = read_bin(bpath, 6) if os.path.exists(bpath) else np.zeros((0, 6), "f4")
    if len(bridges):
        bv = np.zeros((len(bridges), 16), "f4")
        bv[:, :3] = bridges[:, :3]
        bv[:, 3:6] = normals(bridges[:, :3].astype("f8"), np.arange(len(bridges)))
        bv[:, 6:9] = bridges[:, 3:6]
        bv[:, 9:11] = (0.0625, 0.9375)      # the atlas's plain cell (WorldView's CellFlat)
        bv[:, 11] = 7.0                     # their part, weathered (WorldView's PartBridge, ComicLight's OLD_Weathered)
        # Core winds them as Unity does, clockwise seen from the front: the opposite of the baked models this GL front
        # face is set for (mirroring z leaves the picture, and so each triangle's turn on screen, as it was). Each is
        # turned here. Until 14 Dec 2026 the preview kept the back twin of every two-sided quad, its normal facing
        # away, and drew the truss rim-lit grey (L* 31) where Unity drew it near black (1.4) (tour3, page 3 at 3240).
        bv = np.ascontiguousarray(bv.reshape(-1, 3, 16)[:, [0, 2, 1]].reshape(-1, 16))
        models.append(dict(buf=ctx.buffer(bv.tobytes()), tex=None, inst=ctx.buffer(np.array([[0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0]], "f4").tobytes()),
                           n=1, spin=1.0))
    if carm is not None:
        carm["inst"] = ctx.buffer(np.array([[*car["pos"], car["yaw"], 1.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0]], "f4").tobytes())
        carm["n"] = 1
        carm["spin"] = 1.0
        models.append(carm)
    atlas = texture(ctx, ATLAS) if os.path.exists(ATLAS) else None
    white = ctx.texture((1, 1), 3, np.ones(3, "f4").tobytes(), dtype="f4")

    # ---- the sun's shadow map: what's within 70 m of the car, as Unity's cascades cover the near ground
    S = 4096
    shadow = ctx.depth_texture((S, S))
    shadow.compare_func = ""
    shadow.filter = (moderngl.NEAREST, moderngl.NEAREST)
    sfbo = ctx.framebuffer(depth_attachment=shadow)
    centre = np.array(car["pos"], "f8") + cam_fwd * 30.0
    leye = centre - sd * 300.0
    lview = look_at(gl(leye), gl(centre), up=(0, 0, 1) if abs(sd[1]) > 0.95 else (0, 1, 0))
    lproj = ortho(75.0, 75.0, 1.0, 600.0)
    lvp = lproj @ lview
    sfbo.use()
    sfbo.clear(depth=1.0)
    ctx.enable(moderngl.DEPTH_TEST)
    ctx.disable(moderngl.CULL_FACE)
    dprog = ctx.program(vertex_shader=VS_DEPTH, fragment_shader=FS_DEPTH)
    dprog["lightVp"].write(lvp.T.astype("f4").tobytes())
    lprog = ctx.program(vertex_shader=VS_DEPTH_LEAF, fragment_shader=FS_DEPTH_LEAF)
    lprog["lightVp"].write(lvp.T.astype("f4").tobytes())
    lprog["tex"].value = 3
    for m in models:
        if m.get("buf") is not None:
            ctx.vertex_array(dprog, [(m["buf"], "3f 52x", "in_pos"), (m["inst"], "3f 4f 2f 2f/i", "i_at", "i_turn", "i_lean", "i_slope")]).render(instances=m["n"])
        if m.get("leaf") is not None and m.get("tex") is not None:
            m["tex"].use(location=3)
            ctx.vertex_array(lprog, [(m["leaf"], "3f 24x 2f 20x", "in_pos", "in_uv0"), (m["inst"], "3f 4f 2f 2f/i", "i_at", "i_turn", "i_lean", "i_slope")]).render(instances=m["n"])
    # world -> shadow map (x, y, depth in 0..1), as rows for the wrappers
    tomap = np.array([[0.5, 0, 0, 0.5], [0, 0.5, 0, 0.5], [0, 0, 0.5, 0.5], [0, 0, 0, 1]]) @ lvp @ np.diag([1, 1, -1, 1])
    shadow_globals = [("_ShadowRow0", tuple(tomap[0])), ("_ShadowRow1", tuple(tomap[1])), ("_ShadowRow2", tuple(tomap[2])),
                      ("_ShadowTexel", (1.0 / S, 1.0 / S, 0.0, 0.0))]

    # ---- the HDR frame
    color = ctx.texture((W, H), 4, dtype="f2")
    dn = ctx.texture((W, H), 4, dtype="f2")
    depth = ctx.depth_renderbuffer((W, H))
    fbo = ctx.framebuffer([color], depth)
    dnfbo = ctx.framebuffer([dn], depth)
    fbo.use()
    ctx.viewport = (0, 0, W, H)
    fbo.clear(0, 0, 0, 1, depth=1.0)
    quad = ctx.buffer(np.array([-1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1], "f4").tobytes())

    # The sky, as SkyRig sets the dome.
    ctx.disable(moderngl.DEPTH_TEST)
    sky = ctx.program(vertex_shader=VS_SKY, fragment_shader=frag("sky"))
    rot_only = np.identity(4)
    rot_only[:3, :3] = vmat[:3, :3]
    sky["invVp"].write(np.linalg.inv(proj @ rot_only).T.astype("f4").tobytes())
    moon = lk["moon"]
    disc = [0.93, 0.94, 0.98] if moon else lerp([1.0, 0.96, 0.82], lk["sun"], 0.4)
    for k, v in {"_SkyTop": lin(lk["skyTop"]), "_SkyHorizon": lin(lk["skyHorizon"]), "_SkyGround": lin(lk["skyGround"]),
                 "_HazeColor": fog, "_DiscColor": lin(disc)}.items():
        setu(sky, k, tuple(v + [1.0]))
    setu(sky, "_SunDir", tuple(list(toward) + [0.0]))
    setu(sky, "_DiscCos", math.cos(math.radians(2.2 if moon else 1.8)))
    setu(sky, "_MoonMode", 1.0 if moon else 0.0)
    setu(sky, "_Stars", float(lk["stars"]))
    setu(sky, "_MilkyNormal", tuple(lk.get("milkyNormal", [0.42, 0.5, 0.76])) + (0.0,))     # the game's, NightSky.MilkyNormal
    setu(sky, "_MilkyCore", tuple(lk.get("milkyCore", [0.0, 0.3, -0.95])) + (0.0,))         # NightSky.MilkyCore
    setu(sky, "_Clouds", tuple(lk.get("clouds", [0.0, 0.5, 0.3, 3.0])))
    smoke = tuple(lk.get("smoke", [0.0, 0.0, 0.0, 0.0]))
    setu(sky, "_OLD_Smoke", smoke)
    ctx.vertex_array(sky, [(quad, "2f", "in_xy")]).render()
    if lk["stars"] > 0.01:
        rng = np.random.default_rng(66)
        d = rng.normal(size=(2600, 3))
        d /= np.linalg.norm(d, axis=1, keepdims=True)
        d[:, 1] = np.abs(d[:, 1])
        b = rng.random(2600) ** 3
        # And the denser, fainter river along the Milky Way, as SkyRig.BuildMilkyWay lays it (1200 about the band,
        # 0.08 either side): without it the band read as a smudge of cloud.
        mn = np.array(lk.get("milkyNormal", [0.42, 0.5, 0.76]), "f8")
        mn /= np.linalg.norm(mn)
        e1 = np.cross(mn, [0.0, 1.0, 0.0] if abs(mn[1]) < 0.99 else [1.0, 0.0, 0.0])
        e1 /= np.linalg.norm(e1)
        e2 = np.cross(mn, e1)
        t = rng.random(1200) * 2 * np.pi
        rd = np.cos(t)[:, None] * e1 + np.sin(t)[:, None] * e2 + rng.normal(size=(1200, 1)) * 0.08 * mn
        rd /= np.linalg.norm(rd, axis=1, keepdims=True)
        keep = rd[:, 1] > -0.05
        d = np.concatenate([d, rd[keep]])
        b = np.concatenate([b, (rng.random(1200) ** 3 * 0.5 + 0.08)[keep]])
        sp = ctx.program(vertex_shader=VS_STARS, fragment_shader=FS_STARS)
        sp["vp"].write((proj @ rot_only).T.astype("f4").tobytes())
        sp["stars"].value = float(lk["stars"])
        ctx.enable(moderngl.PROGRAM_POINT_SIZE)
        ctx.enable(moderngl.BLEND)
        ctx.blend_func = moderngl.ONE, moderngl.ONE
        ctx.vertex_array(sp, [(ctx.buffer(np.concatenate([d, b[:, None]], 1).astype("f4").tobytes()), "3f 1f", "in_dir", "in_b")]).render(moderngl.POINTS)
        ctx.disable(moderngl.BLEND)

    # The horizon's layers at 50 m, scaled to look kilometres off, as Horizon draws them, lit as ComicHorizon lights
    # them (ComicHorizonPaint.cginc).
    hprog_h = ctx.program(vertex_shader=VS_HORIZON, fragment_shader=frag("horizon"))
    hprog_h["mvp"].write(mvp)
    hprog_h["eye"].value = tuple(float(x) for x in eye)
    sun_col = lin(lk["sun"])
    sun_col = [c / max(max(sun_col), 1e-3) for c in sun_col]
    setu(hprog_h, "_OLD_FogColor", tuple(fog + [1.0]))
    setu(hprog_h, "_OLD_FogParams", (lk["fogStart"], lk["fogEnd"], 1.0, 0.0))   # (a tree line's floor of haze)
    setu(hprog_h, "_OLD_SunTowardC", tuple(list(toward) + [min(1.0, lk["sunIntensity"] / 1.2)]))
    setu(hprog_h, "_OLD_SunColC", tuple(sun_col + [1.0]))
    base = view["baseY"]
    for layer in view["horizon"]:
        k = 50.0 / layer["dist"]
        col = layer["color"]
        hs = layer["h"]
        faces = layer["faces"]
        n = len(hs) - 1
        step = 2 * math.pi / n * layer["dist"]
        cy = eye[1] + (base - eye[1]) * (50.0 / 3500.0)
        ring = []
        hc = [max(h, 0.5) for h in hs]                      # (HorizonPlan.Open, the sea's arc: no ring there)
        for i in range(n):
            if hs[i] < -5000 or (layer.get("kind") != 3 and hs[i + 1] < -5000):
                continue
            for j in (i, i + 1):
                a0 = j / n * 2 * math.pi
                top = hc[i] if layer.get("kind") == 3 else hc[j]   # a city's buildings stand square (Horizon.Ring)
                slope = 0.0 if layer.get("kind") == 3 else (hc[min(n, j + 1)] - hc[max(0, j - 1)]) / (step * (2 if 0 < j < n else 1))
                px, pz = eye[0] + math.sin(a0) * 50, eye[2] + math.cos(a0) * 50
                fc = faces[j]                                       # HorizonPlan.Faces
                ring.append(((px, cy + top * k, pz), (j / n, top, top, slope), fc))
                ring.append(((px, cy - 60 * k, pz), (j / n, -60.0, top, slope), fc))
        tri = []
        for i in range(0, len(ring), 4):
            r0, r1, r2, r3 = ring[i], ring[i + 1], ring[i + 2], ring[i + 3]  # top, foot of one column; top, foot of the next
            tri += [r0, r2, r1, r1, r2, r3]
        arr = np.array([list(p) + col + list(hz) + list(fc) for p, hz, fc in tri], "f4")
        setu(hprog_h, "_HorizonKind", float(layer.get("kind", 0)))
        setu(hprog_h, "_HorizonHaze", float(layer["haze"]))
        setu(hprog_h, "_HorizonDist", float(layer["dist"]))
        setu(hprog_h, "_HorizonCell", float(layer.get("cell", 1.0)))
        setu(hprog_h, "_OLD_Smoke", smoke)
        ctx.vertex_array(hprog_h, [(ctx.buffer(arr.tobytes()), "3f 3f 4f 4f", "in_pos", "in_col", "in_hz", "in_fc")]).render()

    ctx.enable(moderngl.DEPTH_TEST)
    shadow.use(location=1)

    # The land.
    gprog = ctx.program(vertex_shader=VS_GROUND, fragment_shader=frag("ground"))
    bind(gprog, list(land_globals.items()) + shadow_globals)
    bind(gprog, photo_globals)
    for nm, arr in (("_OLD_CropUpTo", up_to), ("_OLD_CropBase", bases), ("_OLD_CropRow", rows), ("_OLD_CropLayer", photo_crops),
                    ("_OLD_GroundTile", photo_tiles)):
        write_array(gprog, nm, arr)
    setu(gprog, "_ShadowMap", 1)
    bind_photos(gprog, photos)
    gbuf, gib = ctx.buffer(gverts.tobytes()), ctx.buffer(gidx.astype("i4").tobytes())
    gvao = ctx.vertex_array(gprog, [(gbuf, "3f 3f 4f 2f", "in_pos", "in_nrm", "in_mask", "in_road")], gib)
    gvao.render()

    # The rivers' water over the land carved for them, as WaterView lays it: ComicWater's colours (Properties'
    # defaults, or ComicMaterials.Sea's), linear as Unity hands a material's colours to its shader.
    wpath = os.path.join(a.src, "water.bin")
    water = read_bin(wpath, 7) if os.path.exists(wpath) else np.zeros((0, 7), "f4")
    if len(water):
        wprog_w = ctx.program(vertex_shader=VS_WATER, fragment_shader=frag("water"))
        bind(wprog_w)
        setu(wprog_w, "_OLD_SunTowardC", tuple(list(toward) + [min(1.0, lk["sunIntensity"] / 1.2)]))
        setu(wprog_w, "_OLD_SunColC", tuple(sun_col + [1.0]))
        for sea, deep, shallow in ((0.0, (0.12, 0.17, 0.13), (0.36, 0.35, 0.26)), (1.0, (0.05, 0.15, 0.2), (0.14, 0.28, 0.3))):
            part = water[water[:, 6] == sea]
            if not len(part):
                continue
            setu(wprog_w, "_Deep", tuple(lin(deep) + [1.0]))
            setu(wprog_w, "_Shallow", tuple(lin(shallow) + [1.0]))
            setu(wprog_w, "_Flow", 0.6)
            setu(wprog_w, "_Sea", sea)
            ctx.vertex_array(wprog_w, [(ctx.buffer(part.tobytes()), "3f 3f 4x", "in_pos", "in_uv")]).render()

    # The road, pulled in front of the land as the game's offset does.
    rprog = ctx.program(vertex_shader=VS_ROAD, fragment_shader=frag("road"))
    bind(rprog, shadow_globals + photo_globals)
    write_array(rprog, "_OLD_GroundTile", photo_tiles)
    setu(rprog, "_ShadowMap", 1)
    bind_photos(rprog, photos)
    rbuf, rib = ctx.buffer(road.tobytes()), ctx.buffer(ridx.astype("i4").tobytes())
    ctx.polygon_offset = (-1, -1)
    rvao = ctx.vertex_array(rprog, [(rbuf, "3f 3f 4f 3f", "in_pos", "in_col", "in_road", "in_nrm")], rib)
    rvao.render()
    ctx.polygon_offset = (0, 0)

    # The models.
    mprog = ctx.program(vertex_shader=VS_MODEL, fragment_shader=frag("model"))
    bind(mprog, shadow_globals)
    setu(mprog, "_ShadowMap", 1)
    setu(mprog, "_MainTex", 2)
    setu(mprog, "_BaseMap", 3)
    setu(mprog, "_NormalMap", 4)
    setu(mprog, "_SurfaceMap", 5)
    flat = ctx.texture((1, 1), 3, np.array([0.5, 0.5, 1.0], "f4").tobytes(), dtype="f4")
    (atlas or white).use(location=2)

    def model_vao(prog, m, key="buf"):
        return ctx.vertex_array(prog, [(m[key], "3f 3f 3f 2f 2f 1f 2f", "in_pos", "in_nrm", "in_col", "in_uv0", "in_uv1", "in_rotor", "in_piv"),
                                       (m["inst"], "3f 4f 2f 2f/i", "i_at", "i_turn", "i_lean", "i_slope")])

    ctx.enable(moderngl.CULL_FACE)
    for m in models:
        if m.get("buf") is None:
            continue
        (m["tex"] or white).use(location=3)
        (m.get("normal") or flat).use(location=4)
        (m.get("surface") or white).use(location=5)
        setu(mprog, "_SurfaceOn", 1.0 if m.get("surface") is not None else 0.0)
        mprog["spin"].value = m["spin"]
        model_vao(mprog, m).render(instances=m["n"])

    # The leaves (ComicFoliage): both faces, cut out.
    fprog = ctx.program(vertex_shader=VS_MODEL, fragment_shader=frag("foliage"))
    # The car the camera looks at, 0.8 m up, as ChaseCamera.ShareFocus sets it: the leaves on the line to it are cut.
    bind(fprog, shadow_globals + [("_OLD_ViewFocus", (car["pos"][0], car["pos"][1] + 0.8, car["pos"][2], 1.0))])
    setu(fprog, "_ShadowMap", 1)
    setu(fprog, "_BaseMap", 3)
    setu(fprog, "_Cutoff", 0.5)
    ctx.disable(moderngl.CULL_FACE)
    for m in models:
        if m.get("leaf") is None or m.get("tex") is None:
            continue
        m["tex"].use(location=3)
        w, h = m["tex"].size
        setu(fprog, "_BaseMap_TexelSize", (1.0 / w, 1.0 / h, float(w), float(h)))
        fprog["spin"].value = m["spin"]
        model_vao(fprog, m, "leaf").render(instances=m["n"])
    ctx.enable(moderngl.CULL_FACE)

    # The ink hull (ComicToon's OUTLINE pass), on the models.
    hprog = ctx.program(vertex_shader=VS_HULL, fragment_shader=FS_HULL)
    hprog["mvp"].write(mvp)
    hprog["screen"].value = (float(W), float(H))
    hprog["width"].value = 1.0
    hprog["ink"].value = tuple(lin(lk["ink"]))
    hprog["fogCol"].value = tuple(fog)
    hprog["cam"].value = tuple(eye)
    hprog["fogParams"].value = fog_params
    ctx.cull_face = "front"
    ctx.polygon_offset = (1, 1)
    for m in models:
        if m.get("buf") is None or not a.ink:      # the hull is off in the game (InkOutlines)
            continue
        hprog["spin"].value = m["spin"]
        model_vao(hprog, m).render(instances=m["n"])
    ctx.cull_face = "back"
    ctx.polygon_offset = (0, 0)

    # The wires (ComicWire), blended over everything drawn so far.
    wpath = os.path.join(a.src, "wires.bin")
    if os.path.exists(wpath):
        raw = open(wpath, "rb").read()
        nw, npts = np.frombuffer(raw[:8], "i4")
        pts = np.frombuffer(raw[8:8 + nw * npts * 12], "f4").reshape(nw, npts, 3)
        if nw:
            d = np.gradient(pts, axis=1)
            d /= np.maximum(np.linalg.norm(d, axis=2, keepdims=True), 1e-6)
            verts, idx = [], []
            for wi in range(nw):
                for k in range(npts):
                    for side in (-1.0, 1.0):
                        verts.append([*pts[wi, k], *d[wi, k], side])
                    if k:
                        b = (wi * npts + k) * 2
                        idx += [b - 2, b - 1, b + 1, b - 2, b + 1, b]
            wprog = ctx.program(vertex_shader=VS_WIRE, fragment_shader=FS_WIRE)
            wprog["mvp"].write(mvp)
            wprog["screen"].value = (float(W), float(H))
            wprog["p11"].value = float(proj[1, 1])
            wprog["cam"].value = tuple(eye)
            wprog["fogParams"].value = fog_params
            wprog["fogCol"].value = tuple(fog)
            wprog["sun"].value = tuple(light_col)
            ctx.disable(moderngl.CULL_FACE)
            ctx.enable(moderngl.BLEND)
            ctx.blend_func = moderngl.SRC_ALPHA, moderngl.ONE_MINUS_SRC_ALPHA
            ctx.depth_mask = False
            ctx.vertex_array(wprog, [(ctx.buffer(np.array(verts, "f4").tobytes()), "3f 3f 1f", "in_pos", "in_dir", "in_side")],
                             ctx.buffer(np.array(idx, "i4").tobytes())).render()
            ctx.depth_mask = True
            ctx.disable(moderngl.BLEND)

    # ---- depth and normals, for the print's edges
    dnfbo.use()
    dnfbo.clear(0.0, 0.0, 1.0, 1.0, depth=1.0)
    view_rot = vmat[:3, :3].T.astype("f4").tobytes()
    for vs, layout, buf, ib, names in ((VS_GROUND, "3f 3f 4f 8x", gbuf, gib, ("in_pos", "in_nrm", "in_mask")),
                                       (VS_ROAD, "3f 3f 4f 3f", rbuf, rib, ("in_pos", "in_col", "in_road", "in_nrm"))):
        p = ctx.program(vertex_shader=vs, fragment_shader=FS_DN)
        p["mvp"].write(mvp)
        p["viewRot"].write(view_rot)
        p["cam"].value, p["camFwd"].value, p["far"].value = tuple(eye), tuple(cam_fwd), far
        ctx.vertex_array(p, [(buf, layout, *names)], ib).render()
    if len(water):
        # (The water as ComicWater's RenderType puts it in Unity's depth-normals: flat, facing up.)
        p = ctx.program(vertex_shader=VS_GROUND, fragment_shader=FS_DN)
        p["mvp"].write(mvp)
        p["viewRot"].write(view_rot)
        p["cam"].value, p["camFwd"].value, p["far"].value = tuple(eye), tuple(cam_fwd), far
        wn = np.zeros((len(water), 10), "f4")
        wn[:, :3] = water[:, :3]
        wn[:, 4] = 1.0
        ctx.vertex_array(p, [(ctx.buffer(wn.tobytes()), "3f 3f 4f", "in_pos", "in_nrm", "in_mask")]).render()
    p = ctx.program(vertex_shader=VS_MODEL, fragment_shader=FS_DN)
    p["mvp"].write(mvp)
    p["viewRot"].write(view_rot)
    p["cam"].value, p["camFwd"].value, p["far"].value = tuple(eye), tuple(cam_fwd), far
    for m in models:
        if m.get("buf") is None:
            continue
        p["spin"].value = m["spin"]
        model_vao(p, m).render(instances=m["n"])
    ctx.disable(moderngl.CULL_FACE)
    # Leaves stay out of it, as ComicFoliage's RenderType keeps them out of Unity's depth-normals pass.

    # ---- bloom, as ComicPostFX: what's past the threshold (soft knee), a quarter size, blurred twice (High tier)
    hdr = np.frombuffer(fbo.read(components=3, dtype="f4"), "f4").reshape(H, W, 3)
    q = hdr[:H // 4 * 4, :W // 4 * 4].reshape(H // 4, 4, W // 4, 4, 3).mean((1, 3))
    thr = POST["BloomThreshold"]
    br = q.max(2, keepdims=True)
    knee = thr * 0.5
    soft = np.clip(br - thr + knee, 0, 2 * knee) ** 2 / (4 * knee + 1e-4)
    glow = np.minimum(q * np.maximum(soft, br - thr) / np.maximum(br, 1e-4), 24.0)

    def blur(img, sigma):
        r = int(sigma * 3)
        k = np.exp(-np.arange(-r, r + 1) ** 2 / (2 * sigma * sigma))
        k /= k.sum()
        for ax in (0, 1):
            img = np.apply_along_axis(lambda x: np.convolve(x, k, mode="same"), ax, img)
        return img
    glow = blur(blur(glow, 1.5), 3.5).astype("f4")
    glow_tex = ctx.texture((glow.shape[1], glow.shape[0]), 3, np.ascontiguousarray(glow).tobytes(), dtype="f4")
    glow_tex.filter = (moderngl.LINEAR, moderngl.LINEAR)

    # ---- the film and the print
    out = ctx.texture((W, H), 4, dtype="f4")
    ofbo = ctx.framebuffer([out])
    ofbo.use()
    post = ctx.program(vertex_shader=VS_QUAD, fragment_shader=frag("post"))
    color.filter = (moderngl.LINEAR, moderngl.LINEAR)
    color.repeat_x = color.repeat_y = False
    dn.filter = (moderngl.NEAREST, moderngl.NEAREST)
    color.use(location=0)
    glow_tex.use(location=1)
    dn.use(location=2)
    setu(post, "_MainTex", 0)
    setu(post, "_GlowTex", 1)
    setu(post, "_DepthNormal", 2)
    setu(post, "_MainTex_TexelSize", (1.0 / W, 1.0 / H, float(W), float(H)))
    setu(post, "_Screen", (float(W), float(H), 0.0, 0.0))
    setu(post, "_Motion", min(1.0, max(0.0, (a.speed - 12.5) / 40.0)))
    setu(post, "_InkAmt", POST["Ink"])
    setu(post, "_EdgeNormal", POST["EdgeNormal"])
    setu(post, "_EdgeDepth", POST["EdgeDepth"])
    setu(post, "_CamFar", far)
    sat = lk["saturation"] if lk["saturation"] > 0.01 else 1.0
    setu(post, "_FilmA", (POST["Exposure"] * (lk["exposure"] or 1.0), POST["Contrast"] * (lk.get("contrast") or 1.0), sat, POST["Grain"]))
    setu(post, "_FilmB", (POST["Vignette"], POST["Bloom"], 0.35, 0.0))

    def tone(c):
        l = 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]
        t = [x / l for x in c[:3]] if l > 0.001 else [1, 1, 1]
        return lerp([1, 1, 1], t, 0.6)
    # ComicPostFX.Tone works on the sRGB colour and SetColor linearises the result.
    setu(post, "_ShadowTone", tuple(lin(tone(lk["shadowTint"])) + [1.0]))
    setu(post, "_LightTone", tuple(lin(tone(lk["sun"])) + [1.0]))
    setu(post, "_GradeTint", tuple(lin(lk["grade"]) + [1.0]))
    comic = dict(PRINT)
    if a.film:
        comic["_ComicA"] = (0.0,) + tuple(comic["_ComicA"][1:])
    for k, v in comic.items():
        setu(post, k, v)
    # The look's print colour table, as ComicPostFX loads it.
    lut = read_lut(lut_path("night" if night else "day"))
    n = lut.shape[0]
    lut_tex = ctx.texture((n * n, n), 3, (np.clip(lut, 0, 1) * 255 + 0.5).astype("u1").transpose(1, 0, 2, 3).tobytes())
    lut_tex.filter = (moderngl.LINEAR, moderngl.LINEAR)
    lut_tex.repeat_x = lut_tex.repeat_y = False
    lut_tex.use(location=3)
    setu(post, "_PrintLut", 3)
    setu(post, "_PrintLutSize", (float(n), 0.0, 0.0, 0.0))
    setu(post, "_InkTone", tuple(lk["ink"][:3]) + (1.0,))
    setu(post, "_PaperTone", tuple(lk["paper"][:3]) + (1.0,))
    ctx.disable(moderngl.DEPTH_TEST)
    ctx.vertex_array(post, [(quad, "2f", "in_xy")]).render()
    img = np.frombuffer(ofbo.read(components=3, dtype="f4"), "f4").reshape(H, W, 3)[::-1]
    img = np.power(np.clip(img, 0, 1), 1 / 2.2)
    Image.fromarray((img * 255 + 0.5).astype("u1")).save(a.out)
    print(a.out, view["tiles"], "tiles,", len(models), "models")


if __name__ == "__main__":
    main()
