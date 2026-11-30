# Fire particles as big hard squares (owner's iPhone, build b057b8d): diagnosis

Branch `diag-grass-capture` at art b057b8d plus diagnostics. The test is `-fxCapture` in LookCapture (branch only):
1. Level 3 runs at 700 m. The sim is held with `Update(0)`, so the car and the camera stay put while the particles run on Unity's clock.
2. `EntityViews.Explode(pos, 2.4)` fires 8 m ahead of the camera. Frames are taken at 0.07, 0.2, 0.4 and 0.7 s.
3. Then `Sim.Damage.Engine = 0.1` (EngineOnFire) and one more frame after 1 s.

## Linux player, OpenGL Core, tier 1, 1434x660 (`linux_gl/`)

**The squares do not reproduce.** The fireball is soft and shaped by the flame texture at every time step: a white-yellow core at 0.07 s, an orange billow at 0.2 s, red-orange at 0.4 s, dark smoke at 0.7 s. The engine fire and smoke draw as soft puffs.

Renderer state as logged (`fx_log.txt`):

```
Fireball renderMode=Billboard alignment=View streams=[Position,Normal,Color,UV] maxParticleSize=0.45
  shader=OneLastDrive/ComicUnlit supported=True instancing=False queue=3001
  mainTex=Flame 128x128 mips=8 fmt=RGBA32 _MainTex_ST=(1,1,0,0) _Radial=0 _NearFade=1.2 _Additive=1
  keywords=[] tsa=False customData=False
Fire (engine) renderMode=Billboard streams=[Position,Normal,Color,UV] maxParticleSize=0.25, the same material
```

## Vulkan (lavapipe): could not run

Unity rejects the CPU Vulkan device: `Forced renderer 21 is not supported, exiting` (`vulkan_attempt.txt`). No non-GL path can be run here, and there is no Metal device.

## ComicUnlit as compiled for Metal (`ComicUnlit_compiled_metal_glcore_vulkan.shader.txt`)

This is the editor's own "Compile and show code" output for Metal, GLCore and Vulkan. The Metal code is correct:
- The vertex inputs are `POSITION0 [[attribute(0)]]`, `COLOR0 [[attribute(1)]]` and `TEXCOORD0 [[attribute(2)]]`, using the data channels Vertex, Color and TexCoord0.
- The interpolators are `user(TEXCOORD0)` (the colour) and `user(TEXCOORD1)` (uv, fog and near fade), with matching names on both stages.
- The fragment shader samples `_MainTex` at `TEXCOORD1.xy` and applies `_Radial` from the same UV, exactly as on GL.

So the shader as written and translated is not the cause. Nothing in the game unloads or destroys the flame texture: there is no `UnloadUnusedAssets`, and the material and texture are cached statics.

## What the symptom points to (not verified)

The squares stay square even with `_Radial=1` and no texture, which was the owner's first playtest, and they carry a colour gradient across each quad. That means that on device the fragment shader gets UVs that don't span 0..1 across the quad, plus a colour that varies per corner. One explanation fits both: on Metal, the per-vertex data of the particle billboards is read with the wrong layout (offsets or stride), so COLOR and TEXCOORD0 take each other's bytes or neighbours' bytes. Positions come first in the buffer, which would explain why the quads themselves are still correct. This is a Unity-side buffer and layout question that can't be seen on GL. An Xcode GPU frame capture of one explosion frame on the iPhone settles it: look at the particle draw's vertex buffer, its vertex descriptor, and the texture bound at slot 0.

Cheap A/B tests for a device build, smallest first:
1. Explicit streams on every particle renderer that uses ComicUnlit:
   `r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ Position, Color, UV })`.
   This drops the unused Normal stream, so the buffer layout matches the shader's three inputs exactly. It changes nothing on GL.
2. A debug toggle in ComicUnlit's frag: `return float4(frac(i.uvFog.xy), 0, 1);`. If the squares show a red-green ramp corner to corner, the UVs are fine and the colour is the problem. A flat colour means the UVs are constant.
3. The same with `return i.color;`.
