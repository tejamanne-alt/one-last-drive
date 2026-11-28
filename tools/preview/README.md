# Land preview

There's no Unity in the cloud, so this draws a level's land the way the game will, from the chase camera:

- `LandPreview` (C#) runs the game's own Core code (`Land.cs`, `LandMesh.cs`) and palette (`Game/Palette.cs`, against
  the small stand-ins in `UnityStubs.cs`) and writes the land's tiles, the strip beside the road, the road, the
  horizon's layers and the colours for one spot on a level.
- `render_land.py` draws them on Mesa's software OpenGL with the game's ground shader: `ComicGroundPaint.cginc`, lit
  as `ComicGround.shader` lights it (`preview_ground.hlsl`), compiled HLSL to SPIR-V with glslang and to GLSL with
  SPIRV-Cross. The sky is a plain gradient and the road flat colour; there are no props, shadows or post effects.

```
dotnet run --project tools/preview -c Release -- 3 600 tools/preview/out/l3_600     # level, main-road metres, out
python3 tools/preview/render_land.py tools/preview/out/l3_600 tools/preview/out/l3_600.png
```

It needs `glslangValidator` and `spirv-cross` (apt: glslang-tools, spirv-cross) and Python's `moderngl`, `numpy` and
`pillow`. `tools/shaders/check_ground.sh` compiles the ground shader's HLSL on its own.
