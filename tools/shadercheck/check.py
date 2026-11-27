"""Offline check of the Unity shaders (no Unity needed).

Extracts the CG blocks of each .shader, prepends UnityStub.hlsl (stand-ins for UnityCG, Lighting and
AutoLight that follow Unity's rules for which macros exist in which pass and keyword variant), and
compiles every pass's entry points with glslangValidator's HLSL front end across the keyword
permutations Unity would build.

    sudo apt-get install glslang-tools     # or brew install glslang
    python3 tools/shadercheck/check.py Assets/OneLastDrive/Resources/Shaders/*.shader

It catches syntax, type and missing-macro errors (like using SHADOW_COORDS in a shared block that
the shadow caster also compiles). It can't catch everything Unity's own compiler does, so the
editor's Console is still the final word.
"""
import re, subprocess, sys, itertools, os, tempfile
stub = open(os.path.join(os.path.dirname(__file__), 'UnityStub.hlsl')).read()
def blocks(src):
    inc = re.findall(r'CGINCLUDE(.*?)ENDCG', src, re.S)
    progs = re.findall(r'CGPROGRAM(.*?)ENDCG', src, re.S)
    return ''.join(inc), progs
fails = 0
for path in sys.argv[1:]:
    src = open(path).read()
    inc, progs = blocks(src)
    for pi, prog in enumerate(progs):
        vert = re.search(r'#pragma vertex (\w+)', prog).group(1)
        frag = re.search(r'#pragma fragment (\w+)', prog).group(1)
        kws = [['', 'INSTANCING_ON']]
        # Unity's built-in keyword sets per pass type (ForwardBase always has DIRECTIONAL).
        if 'fwdbase' in prog: kws += [['DIRECTIONAL'], ['', 'SHADOWS_SCREEN'], ['', 'UNITY_NO_SCREENSPACE_SHADOWS']]
        if 'fwdadd' in prog: kws.append(['DIRECTIONAL', 'POINT', 'SPOT'])
        if 'shadowcaster' in prog: kws.append(['SHADOWS_DEPTH', 'SHADOWS_CUBE'])
        for m in re.findall(r'#pragma multi_compile_local __ (\w+)', prog): kws.append(['', m])
        kws.append(['', 'UNITY_COLORSPACE_GAMMA'])
        body = re.sub(r'#pragma.*', '', prog)
        body = re.sub(r'#include\s+"[^"]+"', '', body)
        incb = re.sub(r'#include\s+"[^"]+"', '', inc)
        for combo in itertools.product(*kws):
            defs = ''.join('#define %s 1\n' % k for k in combo if k)
            code = defs + stub + incb + body
            fn = os.path.join(tempfile.gettempdir(), 'old_shadercheck.hlsl')
            open(fn, 'w').write(code)
            for stage, entry in (('vert', vert), ('frag', frag)):
                r = subprocess.run(['glslangValidator', '-D', '--hlsl-dx9-compatible', '-S', stage, '-e', entry, '-V', '-o', '/dev/null', fn], capture_output=True, text=True)
                if r.returncode != 0:
                    fails += 1
                    print('FAIL', os.path.basename(path), 'pass', pi, stage, entry, [k for k in combo if k])
                    print('\n'.join(l for l in r.stdout.splitlines() if 'ERROR' in l)[:2000])
        print('checked', os.path.basename(path), 'pass', pi, vert, frag, 'permutations', len(list(itertools.product(*kws))))
print('FAILURES', fails)
sys.exit(1 if fails else 0)
