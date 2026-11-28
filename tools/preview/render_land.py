"""
Draws a level's land from the chase camera with the game's own ground shader, without Unity: the land's tiles and the
road-side strip exported by LandPreview (Core's own geometry), lit by ComicGroundPaint.cginc through
preview_ground.hlsl, compiled HLSL -> SPIR-V (glslang) -> GLSL (SPIRV-Cross) and run on Mesa's software OpenGL.
The sky is a plain gradient and the road flat colour; there are no props, shadows or post effects yet.

    dotnet run --project tools/preview -c Release -- 3 600 out/l3_600
    python render_land.py out/l3_600 out/l3_600.png        (needs moderngl, numpy, pillow; glslangValidator, spirv-cross)
"""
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
HLSL = os.path.join(HERE, "preview_ground.hlsl")
W, H = 1300, 600          # a phone held sideways, about
SS = 2                    # supersampling


def lin(c):
    return [pow(max(0.0, x), 2.2) for x in c[:3]]


def lerp(a, b, t):
    return [x + (y - x) * t for x, y in zip(a, b)]


def compile_ground():
    tmp = tempfile.mkdtemp()
    spv, frag = os.path.join(tmp, "g.spv"), os.path.join(tmp, "g.frag")
    shaders = os.path.join(HERE, "..", "..", "Assets", "OneLastDrive", "Resources", "Shaders")
    r = subprocess.run(["glslangValidator", "-D", "-S", "frag", "-e", "main", "-V", "-I" + shaders, HLSL, "-o", spv], capture_output=True, text=True)
    if r.returncode:
        sys.exit(r.stdout + r.stderr)
    subprocess.run(["spirv-cross", spv, "--version", "330", "--no-420pack-extension", "--output", frag], check=True, capture_output=True)
    return open(frag).read()


VERT_GROUND = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_nrm; in vec4 in_mask;
out vec4 i_mask; out vec3 i_wn; out vec3 i_wp;
void main() {
    i_mask = in_mask; i_wn = in_nrm; i_wp = in_pos;
    gl_Position = mvp * vec4(in_pos.x, in_pos.y, -in_pos.z, 1.0);   // Unity's left hand to GL's right
}
"""

VERT_FLAT = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_col;
out vec3 v_col; out vec3 v_wp;
void main() { v_col = in_col; v_wp = in_pos; gl_Position = mvp * vec4(in_pos.x, in_pos.y, -in_pos.z, 1.0); }
"""

FRAG_FLAT = """
#version 330
uniform vec3 cam; uniform vec3 fogCol; uniform vec3 fogParams; uniform vec3 light;
in vec3 v_col; in vec3 v_wp;
out vec4 o;
void main() {
    float f = clamp((distance(v_wp, cam) - fogParams.x) / max(fogParams.y - fogParams.x, 0.001), 0.0, 1.0);
    float fog = (1.0 - (1.0 - f) * (1.0 - f)) * 0.92 * fogParams.z;
    o = vec4(mix(v_col * light, fogCol, fog), 1.0);
}
"""

VERT_MODEL = """
#version 330
uniform mat4 mvp;
in vec3 in_pos; in vec3 in_nrm; in vec3 in_col; in float in_rotor; in vec3 in_piv;
in vec3 i_at; in vec3 i_turn;          // instance: where it stands; yaw degrees, scale, moving part's phase
out vec3 v_col; out vec3 v_n; out vec3 v_wp;
uniform float spin;                    // 1 for a rotor that spins about its hub (z), 0 for a beam that rocks (x)
void main() {
    vec3 p = in_pos; vec3 n = in_nrm;
    if (in_rotor > 0.5) {
        vec3 q = p - in_piv;
        float a = spin > 0.5 ? i_turn.z * 6.2832 : sin(i_turn.z * 6.2832) * 0.28;
        float c = cos(a), s = sin(a);
        if (spin > 0.5) { q = vec3(c * q.x - s * q.y, s * q.x + c * q.y, q.z); n = vec3(c * n.x - s * n.y, s * n.x + c * n.y, n.z); }
        else { q = vec3(q.x, c * q.y - s * q.z, s * q.y + c * q.z); }
        p = q + in_piv;
    }
    float y = radians(i_turn.x), c = cos(y), s = sin(y);
    // Unity's turn about y: +z toward +x
    vec3 w = vec3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z) * i_turn.y + i_at;
    v_n = vec3(c * n.x + s * n.z, n.y, -s * n.x + c * n.z);
    v_col = in_col; v_wp = w;
    gl_Position = mvp * vec4(w.x, w.y, -w.z, 1.0);
}
"""

FRAG_MODEL = """
#version 330
uniform vec3 cam; uniform vec3 fogCol; uniform vec3 fogParams; uniform vec3 lightDir; uniform vec3 sun; uniform vec3 amb;
in vec3 v_col; in vec3 v_n; in vec3 v_wp;
out vec4 o;
void main() {
    vec3 N = normalize(v_n);
    float l = clamp(dot(N, lightDir), 0.0, 1.0);
    float band = l > 0.5 ? 1.0 : (l > 0.14 ? 0.55 : 0.0);           // the cel bands, without the dots
    vec3 c = v_col * (amb + sun * band);
    float f = clamp((distance(v_wp, cam) - fogParams.x) / max(fogParams.y - fogParams.x, 0.001), 0.0, 1.0);
    float fog = (1.0 - (1.0 - f) * (1.0 - f)) * 0.92 * fogParams.z;
    o = vec4(mix(c, fogCol, fog), 1.0);
}
"""

VERT_SKY = """
#version 330
in vec2 in_xy; out vec2 v_xy;
void main() { v_xy = in_xy; gl_Position = vec4(in_xy, 0.9999, 1.0); }
"""

FRAG_SKY = """
#version 330
uniform mat4 invVp; uniform vec3 top; uniform vec3 horizon; uniform vec3 haze; uniform vec3 below;
in vec2 v_xy; out vec4 o;
void main() {
    vec4 p = invVp * vec4(v_xy, 1.0, 1.0);
    vec3 d = normalize(p.xyz / p.w);
    float el = d.y;
    vec3 c = mix(horizon, top, smoothstep(0.0, 0.55, el));
    c = mix(c, haze, (1.0 - smoothstep(0.0, 0.08, el)) * 0.6);
    if (el < 0.0) c = below;
    o = vec4(c, 1.0);
}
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


def main(src, out):
    view = json.load(open(os.path.join(src, "view.json")))
    lk = view["look"]
    ctx = moderngl.create_standalone_context(backend="egl")
    w, h = W * SS, H * SS
    fbo = ctx.framebuffer(ctx.renderbuffer((w, h), 4, dtype="f1"), ctx.depth_renderbuffer((w, h)))
    fbo.use()
    ctx.viewport = (0, 0, w, h)
    fbo.clear(0.0, 0.0, 0.0, 1.0, depth=1.0)

    gl = lambda p: (p[0], p[1], -p[2])
    vfov = 2 * math.degrees(math.atan(math.tan(math.radians(74 / 2)) / (W / H)))   # the chase camera's 74 degrees across
    proj = perspective(vfov, W / H, 0.3, 2800.0)
    vmat = look_at(gl(view["eye"]), gl(view["at"]))
    vp = proj @ vmat
    mvp = vp.T.astype("f4").tobytes()

    # Sky, then the horizon's layers (far first) at 50 m, scaled to look kilometres off, as Horizon draws them.
    sky = ctx.program(vertex_shader=VERT_SKY, fragment_shader=FRAG_SKY)
    sky["invVp"].write(np.linalg.inv(proj @ np.concatenate([np.concatenate([vmat[:3, :3], np.zeros((3, 1))], 1), [[0, 0, 0, 1]]])).T.astype("f4").tobytes())
    sky["top"].value, sky["horizon"].value = tuple(lin(lk["skyTop"])), tuple(lin(lk["skyHorizon"]))
    sky["haze"].value, sky["below"].value = tuple(lin(lk["fog"])), tuple(lin(lk["skyGround"]))
    quad = ctx.buffer(np.array([-1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1], "f4").tobytes())
    ctx.disable(moderngl.DEPTH_TEST)
    ctx.vertex_array(sky, [(quad, "2f", "in_xy")]).render()

    flat = ctx.program(vertex_shader=VERT_FLAT, fragment_shader=FRAG_FLAT)
    flat["mvp"].write(mvp)
    flat["cam"].value = tuple(view["eye"])
    flat["fogCol"].value = tuple(lin(lk["fog"]))
    flat["fogParams"].value = (lk["fogStart"], lk["fogEnd"], 1.0)
    flat["light"].value = (1.0, 1.0, 1.0)
    eye = view["eye"]
    base = view["baseY"]
    for layer in view["horizon"]:
        k = 50.0 / layer["dist"]
        col = lin(lerp(layer["color"], lk["fog"], layer["haze"]))
        verts = []
        hs = layer["h"]
        n = len(hs) - 1
        cy = eye[1] + (base - eye[1]) * (50.0 / 3500.0)
        for i in range(n):
            for a in (i, i + 1):
                az = a / n * 2 * math.pi
                dx, dz = math.sin(az) * 50, math.cos(az) * 50
                verts.append((eye[0] + dx, cy + hs[a] * k, eye[2] + dz))
                verts.append((eye[0] + dx, cy - 60 * k, eye[2] + dz))
        tri = []
        for i in range(n):
            a, b, c, d = verts[i * 4], verts[i * 4 + 1], verts[i * 4 + 2], verts[i * 4 + 3]
            tri += [a, c, b, b, c, d]
        arr = np.array([list(p) + col for p in tri], "f4")
        flat["fogParams"].value = (1e6, 1e6 + 1, 0.0)   # 50 m out: short of the fog, as in the game
        ctx.vertex_array(flat, [(ctx.buffer(arr.tobytes()), "3f 3f", "in_pos", "in_col")]).render()
    flat["fogParams"].value = (lk["fogStart"], lk["fogEnd"], 1.0)

    ctx.enable(moderngl.DEPTH_TEST)

    # The ground, with the game's shader.
    prog = ctx.program(vertex_shader=VERT_GROUND, fragment_shader=compile_ground())
    prog["mvp"].write(mvp)
    g = [0.0] * 4
    crops = view["crops"]
    up_to, bases, rows = [], [], []
    for i in range(8):
        c = crops[min(i, len(crops) - 1)]
        up_to.append([c["upTo"] if i < len(crops) - 1 else (1.5 if i == len(crops) - 1 else 2.0), 0, 0, 0])
        bases.append(lin(c["base"]) + [c["spacing"]])
        rows.append(lin(c["row"]) + [c["mottle"]])
    sun = [x * lk["sunIntensity"] for x in lin(lk["sun"])]
    sd = lk["sunDir"]
    toward = [-sd[0], -sd[1], -sd[2]]
    amb = lin(lk["ambient"])
    amb_sky = [x * 1.1 for x in lerp(lin(lk["ambient"]), lin(lk["skyTop"]), 0.25)]
    amb_ground = [x * 0.75 for x in lerp(lin(lk["ambient"]), lin(lk["skyGround"]), 0.35)]
    night = view["night"]
    block = []
    block += [view["grid"][0], view["grid"][1], view["grid"][2], float(view["grid"][3])]
    for v in up_to + bases + rows:
        block += v
    block += lin(view["verge"]) + [view["vergeMottle"]]
    block += lin(view["gravel"]) + [view["gravelHalf"]]
    for key in ("margin", "lawn", "lot", "wild"):
        block += lin(view[key]) + [0.0]
    block += [1.0, 0.45 if night else 1.0, 1.0, 0.0]            # _OLD_LandDetail (High tier)
    block += list(view["eye"]) + [0.0]                          # _CamPos
    block += toward + [0.0]                                     # _LightDir
    block += sun + [1.0]                                        # _LightColor
    block += [float(w), float(h), 1.0 / 240.0, 1.0]             # _Screen: size, halftone density, hatch on
    block += lin(lk["ink"]) + [1.0]
    block += lin(lk["shadowTint"]) + [1.0]
    block += amb_sky + [1.0]
    block += amb_ground + [1.0]
    block += lin(lk["fog"]) + [1.0]
    block += [lk["fogStart"], lk["fogEnd"], 1.0, 0.0]
    ubo = ctx.buffer(np.array(block, "f4").tobytes())
    ubo.bind_to_uniform_block(0)
    if "_Global" in prog:
        prog["_Global"].binding = 0

    raw = open(os.path.join(src, "ground.bin"), "rb").read()
    nv, nt = np.frombuffer(raw[:8], "i4")
    verts = np.frombuffer(raw[8:8 + nv * 40], "f4")
    idx = np.frombuffer(raw[8 + nv * 40:8 + nv * 40 + nt * 4], "i4")
    vao = ctx.vertex_array(prog, [(ctx.buffer(verts.tobytes()), "3f 3f 4f", "in_pos", "in_nrm", "in_mask")], ctx.buffer(idx.astype("i4").tobytes()))
    vao.render()

    # The road, flat colour lit by the sun and ambient.
    raw = open(os.path.join(src, "road.bin"), "rb").read()
    nv, nt = np.frombuffer(raw[:8], "i4")
    rv = np.frombuffer(raw[8:8 + nv * 24], "f4").reshape(-1, 6).copy()
    rv[:, 3:6] = np.power(np.clip(rv[:, 3:6], 0, None), 2.2)
    ri = np.frombuffer(raw[8 + nv * 24:8 + nv * 24 + nt * 4], "i4")
    flat["light"].value = tuple(min(4.0, s * max(0.0, toward[1]) + a) for s, a in zip(sun, amb))
    ctx.polygon_offset = (-1, -1)
    ctx.vertex_array(flat, [(ctx.buffer(rv.astype("f4").tobytes()), "3f 3f", "in_pos", "in_col")], ctx.buffer(ri.astype("i4").tobytes())).render()

    # The scenery, instanced: each model's triangles once, an instance per piece.
    scen = os.path.join(src, "scenery.bin")
    models_dir = os.environ.get("PREVIEW_MODELS", os.path.join(HERE, "out", "models"))
    if os.path.exists(scen) and view.get("models"):
        raw = open(scen, "rb").read()
        n = np.frombuffer(raw[:4], "i4")[0]
        inst = np.frombuffer(raw[4:4 + n * 28], "f4").reshape(-1, 7)
        mprog = ctx.program(vertex_shader=VERT_MODEL, fragment_shader=FRAG_MODEL)
        mprog["mvp"].write(mvp)
        mprog["cam"].value = tuple(view["eye"])
        mprog["fogCol"].value = tuple(lin(lk["fog"]))
        mprog["fogParams"].value = (lk["fogStart"], lk["fogEnd"], 1.0)
        mprog["lightDir"].value = tuple(np.array(toward) / np.linalg.norm(toward))
        mprog["sun"].value = tuple(sun)
        mprog["amb"].value = tuple(amb_sky)
        for mi, name in enumerate(view["models"]):
            path = os.path.join(models_dir, name + ".bin")
            if not os.path.exists(path):
                print("  no baked model for", name)
                continue
            mraw = open(path, "rb").read()
            nv = np.frombuffer(mraw[:4], "i4")[0]
            mv = np.frombuffer(mraw[4:4 + nv * 52], "f4").reshape(-1, 13).copy()
            mv[:, 6:9] = np.power(np.clip(mv[:, 6:9], 0, None), 1.0)   # baked from linear pixels already
            sel = inst[inst[:, 0] == mi]
            if len(sel) == 0:
                continue
            ib = np.concatenate([sel[:, 1:4], sel[:, 4:7]], 1).astype("f4")
            mprog["spin"].value = 0.0 if name == "pumpjack" else 1.0
            vao = ctx.vertex_array(mprog, [(ctx.buffer(mv.astype("f4").tobytes()), "3f 3f 3f 1f 3f", "in_pos", "in_nrm", "in_col", "in_rotor", "in_piv"),
                                           (ctx.buffer(ib.tobytes()), "3f 3f/i", "i_at", "i_turn")])
            vao.render(instances=len(sel))

    data = np.frombuffer(fbo.read(components=3, dtype="f1"), "u1").reshape(h, w, 3)[::-1].astype("f4") / 255.0
    img = np.power(np.clip(data, 0, 1), 1 / 2.2)
    Image.fromarray((img * 255).astype("u1")).resize((W, H), Image.LANCZOS).save(out)
    print(out, view["tiles"], "tiles")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
