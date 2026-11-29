"""
Prints a still picture through the game's comic filter (OLD_Comic in ComicPrint.cginc), the same HLSL the game runs,
compiled HLSL -> SPIR-V (glslang) -> GLSL (SPIRV-Cross) and run on Mesa's software OpenGL. Its use: the owner's
look references are one picture twice, L1_key_art (the world as it renders) and L11_key_art_comic (the same printed as
a comic, the filter's target), so printing L1 here and laying it beside L11 shows how near the filter is.

    python comic_still.py <in.png> <out.png> [--ref L11.png] [--set ComicA=1,1,1.6,0.0026 ...]

--ref writes the reference beside the result (top: input, result; bottom: reference). The settings default to the
game's (ComicPostFX.cs's PrintLook); --set overrides one uniform (x,y,z,w). Needs moderngl, numpy and pillow.
"""
import argparse
import os
import subprocess
import sys
import tempfile

import moderngl
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.join(HERE, "..", "..", "Assets", "OneLastDrive", "Resources", "Shaders")

# The game's print settings (ComicPostFX.PrintLook), print space.
DEFAULTS = {
    "_ComicA": (1.0, 1.0, 1.8, 0.0038),
    "_ComicB": (1.0, 2.2, 1.0, 0.05),
    "_ComicC": (1.0, 0.007, 0.8, 1.0),
    "_InkTone": (0.09, 0.06, 0.06, 1.0),
    "_PaperTone": (0.96, 0.9, 0.78, 1.0),
}

FRAG = """
sampler2D _MainTex;
float4 _Screen;
#define OLD_PRINT_LUMA(uv) OLD_Luma(tex2D(_MainTex, uv).rgb)
#include "ComicPrint.cginc"
struct PSIn { float4 pos : SV_Position; float2 uv : TEXCOORD0; };
float4 main(PSIn i) : SV_Target
{
    float3 c = tex2D(_MainTex, i.uv).rgb;
    float2 pixel = i.uv * _Screen.xy;
    return float4(OLD_Comic(c, i.uv, pixel, 1.0 / _Screen.xy, _Screen.y, _Screen.x / _Screen.y, 0.0), 1.0);
}
"""

VERT = """
#version 330
in vec2 in_xy; out vec2 i_uv;
void main() { i_uv = in_xy * 0.5 + 0.5; gl_Position = vec4(in_xy, 0.0, 1.0); }
"""


def compile_frag():
    tmp = tempfile.mkdtemp()
    src, spv, glsl = (os.path.join(tmp, n) for n in ("still.hlsl", "still.spv", "still.frag"))
    open(src, "w").write(FRAG)
    r = subprocess.run(["glslangValidator", "-D", "--hlsl-dx9-compatible", "-S", "frag", "-e", "main", "-V", "-I" + SHADERS, src, "-o", spv],
                       capture_output=True, text=True)
    if r.returncode:
        sys.exit(r.stdout + r.stderr)
    subprocess.run(["spirv-cross", spv, "--version", "330", "--no-420pack-extension", "--glsl-emit-ubo-as-plain-uniforms", "--output", glsl],
                   check=True, capture_output=True)
    return open(glsl).read()


def uniform(prog, name):
    for key in prog:
        if key == name or key.endswith("." + name):
            return prog[key]
    return None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("out")
    ap.add_argument("--ref")
    ap.add_argument("--set", action="append", default=[])
    a = ap.parse_args()
    values = dict(DEFAULTS)
    for s in a.set:
        k, v = s.split("=")
        values["_" + k.lstrip("_")] = tuple(float(x) for x in v.split(","))

    img = Image.open(a.src).convert("RGB")
    w, h = img.size
    ctx = moderngl.create_standalone_context(backend="egl")
    tex = ctx.texture((w, h), 3, np.asarray(img)[::-1].tobytes())
    tex.filter = (moderngl.LINEAR, moderngl.LINEAR)
    tex.repeat_x = tex.repeat_y = False
    prog = ctx.program(vertex_shader=VERT, fragment_shader=compile_frag())
    for k, v in values.items():
        u = uniform(prog, k)
        if u is not None:
            u.value = v
    uniform(prog, "_Screen").value = (float(w), float(h), 0.0, 0.0)
    tex.use(0)
    fbo = ctx.simple_framebuffer((w, h), components=3)
    fbo.use()
    quad = ctx.buffer(np.array([-1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1], "f4").tobytes())
    ctx.vertex_array(prog, [(quad, "2f", "in_xy")]).render()
    out = Image.frombytes("RGB", (w, h), fbo.read(components=3)).transpose(Image.FLIP_TOP_BOTTOM)
    if a.ref:
        ref = Image.open(a.ref).convert("RGB").resize((w, h))
        sheet = Image.new("RGB", (w * 2, h * 2), "white")
        sheet.paste(img, (0, 0))
        sheet.paste(out, (w, 0))
        sheet.paste(ref, (w, h))
        out = sheet
    out.save(a.out)
    print(a.out)


if __name__ == "__main__":
    main()
