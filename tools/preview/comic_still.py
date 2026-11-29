"""
Prints a still picture through the game's comic filter (OLD_Comic in ComicPrint.cginc), the same HLSL the game runs,
compiled HLSL -> SPIR-V (glslang) -> GLSL (SPIRV-Cross) and run on Mesa's software OpenGL. Its use: the owner's
look references are one picture twice, L1_key_art (the world as it renders) and L11_key_art_comic (the same printed as
a comic, the filter's target), so printing L1 here and laying it beside L11 shows how near the filter is.

    python comic_still.py <in.png> <out.png> [--ref L11.png] [--lut day|night|<file>] [--set ComicA=1,0.9,1,0.0062 ...]

--ref writes the reference beside the result (top: input, result; bottom: reference). The settings default to the
game's (ComicPostFX.cs's); --lut picks the print's colour table (Resources/Looks/print_<name>.bytes, default day);
--set overrides one uniform (x,y,z,w). Needs moderngl, numpy and pillow.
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
LOOKS = os.path.join(HERE, "..", "..", "Assets", "OneLastDrive", "Resources", "Looks")


def read_lut(path):
    """A print LUT file: one byte N, then an N*N x N RGB image (red across each slice, slices by blue, green up)."""
    raw = open(path, "rb").read()
    n = raw[0]
    img = np.frombuffer(raw[1:1 + n * n * n * 3], "u1").reshape(n, n, n, 3)     # [g][b][r]
    return img.transpose(1, 0, 2, 3).astype("f4") / 255.0                         # [b][g][r]


def write_lut(path, lut):
    n = lut.shape[0]
    img = (np.clip(lut, 0, 1) * 255 + 0.5).astype("u1").transpose(1, 0, 2, 3)   # [g][b][r]
    with open(path, "wb") as fh:
        fh.write(bytes([n]) + img.tobytes())


def identity_lut(n=17):
    t = np.linspace(0, 1, n, dtype="f4")
    b, g, r = np.meshgrid(t, t, t, indexing="ij")
    return np.stack([r, g, b], -1)


def lut_path(name):
    return name if os.path.exists(name) else os.path.join(LOOKS, f"print_{name}.bytes")

# The game's print settings (ComicPostFX's defaults, fitted by fit_print.py), print space.
DEFAULTS = {
    "_ComicA": (1.0, 0.5, 1.0, 0.0045),
    "_ComicB": (0.65, 8.0, 2.5, 0.2),
    "_ComicC": (1.5, 0.007, 0.8, 1.0),
    "_ComicE": (0.775, 0.535, 1.5, 0.87),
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


_CTX = None


class Printer:
    """The print, compiled once, for one picture: call it with settings to get the printed picture (uint8, top row first).
    Printers share one GL context (a second standalone context would leave the first one's drawing undefined)."""

    def __init__(self, img):
        global _CTX
        self.w, self.h = img.size
        if _CTX is None:
            _CTX = moderngl.create_standalone_context(backend="egl")
        self.ctx = _CTX
        self.tex = self.ctx.texture((self.w, self.h), 3, np.asarray(img)[::-1].tobytes())
        self.tex.filter = (moderngl.LINEAR, moderngl.LINEAR)
        self.tex.repeat_x = self.tex.repeat_y = False
        self.prog = self.ctx.program(vertex_shader=VERT, fragment_shader=compile_frag())
        self.fbo = self.ctx.simple_framebuffer((self.w, self.h), components=3)
        quad = self.ctx.buffer(np.array([-1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1], "f4").tobytes())
        self.vao = self.ctx.vertex_array(self.prog, [(quad, "2f", "in_xy")])
        self.lut_tex = None

    def set_lut(self, lut):
        n = lut.shape[0]
        data = (np.clip(lut, 0, 1) * 255 + 0.5).astype("u1").transpose(1, 0, 2, 3)   # rows by green; across: blue slices of red
        if self.lut_tex is None or self.lut_tex.size != (n * n, n):
            self.lut_tex = self.ctx.texture((n * n, n), 3, data.tobytes())
            self.lut_tex.filter = (moderngl.LINEAR, moderngl.LINEAR)
            self.lut_tex.repeat_x = self.lut_tex.repeat_y = False
        else:
            self.lut_tex.write(data.tobytes())
        uniform(self.prog, "_PrintLutSize").value = (float(n), 0.0, 0.0, 0.0)

    def __call__(self, values):
        for k, v in values.items():
            u = uniform(self.prog, k)
            if u is not None:
                u.value = tuple(v)
        uniform(self.prog, "_Screen").value = (float(self.w), float(self.h), 0.0, 0.0)
        uniform(self.prog, "_MainTex").value = 0
        uniform(self.prog, "_PrintLut").value = 1
        self.tex.use(0)
        if self.lut_tex is not None:
            self.lut_tex.use(1)
        self.fbo.use()
        self.vao.render()
        return np.frombuffer(self.fbo.read(components=3), "u1").reshape(self.h, self.w, 3)[::-1]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("out")
    ap.add_argument("--ref")
    ap.add_argument("--set", action="append", default=[])
    ap.add_argument("--lut", default="day")
    a = ap.parse_args()
    values = dict(DEFAULTS)
    for s in a.set:
        k, v = s.split("=")
        values["_" + k.lstrip("_")] = tuple(float(x) for x in v.split(","))
    img = Image.open(a.src).convert("RGB")
    w, h = img.size
    pr = Printer(img)
    pr.set_lut(read_lut(lut_path(a.lut)) if os.path.exists(lut_path(a.lut)) else identity_lut())
    out = Image.fromarray(np.ascontiguousarray(pr(values)))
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
