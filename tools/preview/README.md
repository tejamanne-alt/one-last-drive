# Look preview

There's no Unity in the cloud, so these draw the game's frames, and test its comic print, through the game's own
shader code, compiled HLSL to SPIR-V with glslang and to GLSL with SPIRV-Cross, on Mesa's software OpenGL.

- `LandPreview` (C#, `Program.cs`) runs the game's Core code (land, scenery, towns, the road's `RoadSurface`) and its
  palette (`Game/Palette.cs`, against the stand-ins in `UnityStubs.cs`) and writes one view of a level: the ground, the
  road, the streets, the bridges (`Core/BridgeFrame.cs`), the scenery and props, Cal's car in its lane, the horizon's layers and the look.
- `bake_models.py` (Blender's Python) bakes the models a view lists into small files: positions, normals, vertex
  colours, both UV sets and the moving parts, in Unity's axes. `drawn_models.py` writes the ones the game draws in
  code (the saguaros and the fan palms) in the same format, the palm's three versions tagged as LODs so
  `render_look.py` draws each at the distance the game does. The game winds them as Unity does, so each triangle is
  turned for the preview's front face, as the bridges are (LEARNINGS G128).
- Any page, 1 to 9 (0: the old Springfield), at a main-road distance. The views: `chase` (the default), `high`, `farm`,
  `tree`, `near <model>`, `prop <model> [metres back]`, and `panel`: the Panel Run's camera as `SideRig.Rail` places it, the car where
  the frame has it, at the frame's lens (render at the page's end to compare with its colour-script frame); and
  `side`: a side-on page's camera as `SideRig.Rail` places it while driving (21 m out, its standing lens), for the
  background behind the car; and `bend`: a side-on page's trackside camera through the bend round that spot, as
  SideRig stands it, looking down on the car and the road (how page 5's land over its road was found); and `drone`
  and `crane`: those shots' cameras as `ShotCamera.Pose` places them (the crane half way up), to judge the land and
  the road from above; and `shot <road_ahead|car_rear|car_wide|skyline>`: a comic page's shot as `CutscenePlayer` poses it (`ShotCamera.Comic` for the two round the car)
  round the car, at its lens (at End − 2, the page after the road; docs/STORY.md); and `story <i> [k]`: the page's own
  shot `i` (its `Def.Shots`) a share `k` (0.5) of the way through, the car at the metres given (a fixed camera, the
  long lens or trackside, is placed as the shot starts at its own metre with the car at 30 m/s); and
  `look <bearing> [pitch]`: the horizon at that bearing (degrees clockwise from north) from 30 m over the car, for a
  far ring the road never faces, tipped up by the pitch in degrees to judge the clouds.
  `PREVIEW_TIME=Dawn` draws it at another hour (a page that shifts its look, as page 7 to dawn).
  `PREVIEW_EYE=ex,ey,ez,ax,ay,az[,hfov]` stands the camera at a point and looks at another (a Unity capture's logged camera).
- `render_look.py` draws the view as the game does, at the phone's resolution (2868 x 1320): the sky
  (`ComicSkyPaint.cginc`), the land (`ComicGroundPaint.cginc`), the road (`ComicRoadPaint.cginc`) and the models (as
  `ComicToon` draws them, with its ink hull), lit by `ComicLight.cginc` with the sun's shadow (to 80 m, as the game's High tier), in HDR; then the film and
  the comic print (`ComicPrint.cginc`) with the scene's ink edges, as `ComicPostFX` does. The print is off,
  as it is in the game; `--print` turns it on. The camera sits where `ChaseCamera` puts it at `--speed` (m/s). The HLSL in `look/` wraps the game's files.
- `fit_print.py` fits the print to the references: the colour tables (`Resources/Looks/print_*.bytes`) and the settings
  `ComicPostFX` and `comic_still.py` default to (see docs/RENDERING.md for how it scores).
- `comic_still.py` prints any picture through the game's comic print. The owner's look references are one picture
  twice, `L1_key_art` (the world) and `L11_key_art_comic` (the target print), so printing L1 and laying it beside L11
  shows how near the print is (`--ref`).

```
dotnet run --project tools/preview -c Release -- 8 1000 tools/preview/out/p8_1000        # page, main-road metres, out
dotnet run --project tools/preview -c Release -- 8 5000 tools/preview/out/p8_panel panel  # the page's last frame
python3 tools/preview/drawn_models.py tools/preview/out/models saguaro palm_fan palm_fan_tall palm_fan_short
<blender python> tools/preview/bake_models.py -- tools/preview/out/models vance_stallion_gt <the view's "models">
python3 tools/preview/render_look.py tools/preview/out/l3_700 tools/preview/out/l3_700.png
python3 tools/preview/comic_still.py art/references/look/L1_key_art.png out.png --ref art/references/look/L11_key_art_comic.png
python3 tools/preview/look_test.py --day <Level 3 frames> --night <Level 8 frames> --out <dir>
```

Nothing rebakes a model when Blender rebuilds it: run `bake_models.py` for it again, or the preview draws its old
mesh under its new colour map ([LEARNINGS G50](../../docs/LEARNINGS.md)).

`look_test.py` is the look test: how near the game's frames come to the look references (palette, tone, colour,
sky, horizon and ground bands, detail), against how near the references come to each other (docs/RENDERING.md). To run it
on the game's own frames, ad hoc or at set times: [tools/look](../look/README.md).

It needs `glslangValidator` and `spirv-cross` (apt: glslang-tools, spirv-cross) and Python's `moderngl`, `numpy` and
`pillow`. What it leaves out: the zombies and other cars, particles, the headlights' pools, the HUD; its stars stand in
for SkyRig's. Results and how the look was tuned: [docs/RENDERING.md](../../docs/RENDERING.md).
