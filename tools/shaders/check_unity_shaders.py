"""
Compiles the game's Unity shaders with glslang, since the cloud has no Unity: each pass's vertex and fragment entry,
with the CGINCLUDE block and the pass's own code, against stand-ins for Unity's includes (unity_stubs/). It catches
syntax and type errors; it can't catch what only Unity's compiler or the device would (keywords' variants, a
platform's limits), so a shader that passes here can still fail in Unity, and is then marked unsupported.

    python3 tools/shaders/check_unity_shaders.py [shader names]
"""
import os
import re
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.join(HERE, "..", "..", "Assets", "OneLastDrive", "Resources", "Shaders")


def blocks(text, tag):
    return re.findall(tag + r"(.*?)ENDCG", text, re.S)


def check(path):
    text = open(path).read()
    common = "\n".join(blocks(text, r"CGINCLUDE"))
    ok = True
    seen = set()
    for prog in blocks(text, r"CGPROGRAM"):
        defines = re.findall(r"#pragma\s+multi_compile(?:_local)?\s+__\s+(\w+)", prog)
        for stage, kw in (("vert", "vertex"), ("frag", "fragment")):
            m = re.search(r"#pragma\s+%s\s+(\w+)" % kw, prog)
            if not m:
                continue
            entry = m.group(1)
            for variant in ([[]] + [[d] for d in defines] + ([defines] if len(defines) > 1 else [])):
                key = (stage, entry, tuple(variant))
                if key in seen:
                    continue
                seen.add(key)
                src = "".join("#define %s 1\n" % d for d in variant) + common + "\n" + re.sub(r"#pragma[^\n]*", "", prog)
                with tempfile.NamedTemporaryFile("w", suffix=".hlsl", dir=SHADERS, delete=False) as fh:
                    fh.write(src)
                    tmp = fh.name
                try:
                    r = subprocess.run(["glslangValidator", "-D", "--hlsl-dx9-compatible", "-S", stage, "-e", entry, "-V",
                                        "-I" + os.path.join(HERE, "unity_stubs"), "-I" + SHADERS, tmp, "-o", os.devnull],
                                       capture_output=True, text=True)
                finally:
                    os.remove(tmp)
                if r.returncode:
                    ok = False
                    print("FAIL %s %s %s %s\n%s" % (os.path.basename(path), stage, entry, variant,
                                                    "\n".join(l for l in r.stdout.splitlines() if "ERROR" in l)[:2000]))
    print(("ok   " if ok else "FAIL ") + os.path.basename(path))
    return ok


if __name__ == "__main__":
    names = sys.argv[1:] or sorted(f for f in os.listdir(SHADERS) if f.endswith(".shader"))
    good = all([check(os.path.join(SHADERS, n if n.endswith(".shader") else n + ".shader")) for n in names])
    sys.exit(0 if good else 1)
