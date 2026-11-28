# Rendering: the living comic book

One Last Drive renders in Unity's **Built-in Render Pipeline** (forward). No URP or HDRP package is
needed. Everything lives in four shaders and four C# files:

| File | What it does |
| --- | --- |
| `Resources/Shaders/ComicToon.shader` | Every model: cel bands, halftone, hatching, ink hull, part colours |
| `Resources/Shaders/ComicPostFX.shader` | Full-screen print pass on the camera |
| `Resources/Shaders/ComicSky.shader` | Sky dome, stars, constellation lines |
| `Resources/Shaders/ComicUnlit.shader` | Decals, particles, additive glows |
| `Resources/Materials/ComicToon.mat` | Keeps ComicToon's GPU-instancing variants in builds |
| `Scripts/Game/Rendering/ComicMaterials.cs` | Shared materials, per-object colours, global look |
| `Scripts/Game/Rendering/ComicPostFX.cs` | Camera component driving the print pass |
| `Scripts/Game/Rendering/SkyRig.cs` | Sky, sun/moon light, starfield, constellations |
| `Scripts/Game/Rendering/GraphicsTier.cs` | Low/Medium/High tiers and the phone `FramePacer` |

## The look, layer by layer

1. **Colour.** Each vertex colour (authored in sRGB by the Blender scripts, linearised in the shader)
   is multiplied by the greyscale detail in `shared_atlas.png`. UV2.x picks a part:
   0 base, 1 paint (`_PaintColor`), 2 emissive glow, 3 glass, 4 skin (`_SkinColor`), 5 cloth (`_ClothColor`).
   Cars get their paint from `_PaintColor` (and the scripted zombies got their sick green from `_SkinColor`).
   The Meshy models (Cal, June, the Rust Saints rider and their vehicles, the Stallion and the six infected) bring their
   own painted texture instead: faces with UV2.y = 1 read `_BaseMap` (the model's `<name>_color.jpg`, bound per renderer
   by `ComicMaterials` from its `ModelTexture`) through UV0 in place of the atlas. Part tints don't reach those faces;
   `_TextureTint` does (wrecks darken, the boss's weak points redden). Everything after
   this step (bands, dots, hatching, ink, fog) is the same for both.
2. **Cel bands.** Light (sun or moon, with shadows) is cut into three steps: lit, a middle band and
   shadow. Shadows are tinted by the state's `ShadowTint` (blue and violet, like a postcard print).
3. **Ben-Day dots.** The middle band is a 45-degree halftone dot screen in screen space that grows
   denser toward the shadow. Dot size is a fraction of screen height (about 4.5 px at 1080p) times the
   **print scale**, which grows with the screen's density (1 on monitors, about 2 on a 460 ppi phone),
   so the dots stay visible at arm's length. The print scale also widens the ink hull and the ink
   lines, spreads the colour plates further out of register and coarsens the paper grain.
4. **Hatching.** On Medium and High, faces turned well away from the light get diagonal hatching.
5. **Highlights.** Paint and glass get one hard comic highlight. Glass is dark, reflects the sky when it
   faces up, and has a bright rim. A thin rim light separates silhouettes at night.
6. **Ink outline.** An inverted-hull pass pushes back faces out along the normal in screen space, so
   the line stays bold at distance (it thins to about half far away) and fades into fog.
7. **Glow.** Emissive parts (neon, tail lights, zombie eyes, bloater pustules) write 1 into the alpha
   channel. The post pass blurs colour x alpha at quarter resolution and adds it back: a cheap bloom
   that only touches lights.
8. **Print pass** (`ComicPostFX`):
   - ink lines from depth and normals (Roberts cross on `_CameraDepthNormalsTexture`), thinning with
     distance so far fields don't scribble;
   - colour plates out of register: red shifted one way, blue the other, the ink plate a hair off;
   - a light halftone in the deepest shadows so even the night sky reads as print;
   - the state grade (`GradeTint`, `GradeSaturation`);
   - paper tint, static grain and soft fibres;
   - gameplay overlays: `Flash` (impact), `Speed` (radial speed lines while boosting), `Hurt` (a red
     halftone vignette at low integrity) and `Desaturate` (pause and fail screens).
9. **Sky.** A five-band gradient with halftone steps between bands, a flat sun or moon disc with an
   ink ring and halftone halo, horizon haze in the fog colour (so terrain melts into the sky), the
   Milky Way as a band of pale dots, about 1,000 deterministic stars that twinkle, and constellations
   that draw themselves on in chalk.

Fog is computed inside the shaders from `_OLD_FogParams`, not with Unity's fog keywords, so build-time
fog stripping can't remove it.

## Tiers

`GraphicsTier.Apply(tier)` sets Unity's quality settings and tells every enabled `ComicPostFX` and the
`SkyRig`. Mac and Windows always run **High**; phones start from `GraphicsTier.AutoDetect()` and the
`FramePacer` steps down (tier first, then resolution to 85% and 70%) if frames stay over budget for 4 s.

| | Low | Medium | High |
| --- | --- | --- | --- |
| Pixel lights (headlights, neon) | 1 | 2 | 4 |
| Sun shadows | off | hard, 50 m | soft, 80 m, cascades |
| MSAA | off | 2x | 2x phone / 4x desktop |
| Ink hull outline | off (ComicToon drops to its LOD 150 sub-shader) | on | on |
| Hatching | off | on | on |
| Depth-normals ink lines | off | on | on |
| Misregistration | off | on | on |
| Glow | off | 1 blur pass | 2 blur passes |
| Frame rate | phones: 60 cap, no vSync | | desktop: vSync |

## Wiring it up (what the game code does)

1. At boot: `GraphicsTier.Apply(GraphicsTier.AutoDetect())`; on phones also `FramePacer.Ensure(go)`.
2. Create the sky once: `var sky = SkyRig.Create(root)`.
3. Per level: `var look = Palette.For(levelDef)`, then `sky.Configure(look)` (it also calls
   `ComicMaterials.SetGlobalLook`) and `postFX.ApplyLook(look)`.
4. Every frame after moving the camera: `sky.Follow(camera.transform.position)`.
5. Models: `ComicMaterials.ApplyAll(modelRoot, paint, skin, cloth)` or `Apply(renderer, ...)`.
   Damage swaps, wheels and puppet parts keep the same material, so they still instance.
6. Effects: particle renderers use `ComicMaterials.FX` (smoke, dust), `FXAdditive` (sparks, boost
   flame) and meshes like headlight cones use `FXAdditiveFlat`. Ground decals use `Unlit(color)`.
7. Camera: add `ComicPostFX`. It turns off HDR (the glow needs the alpha channel of an LDR target) and
   requests depth-normals on Medium and High. The sky is pinned to the far plane, so it draws at any
   far clip distance; about 1,200 m suits the terrain and fog. Keep the near plane around 0.3 m.
8. The overlook scene: `sky.StarsBoost = 1.5f`, aim the camera at `sky.ConstellationDirection(name)`,
   then `sky.ShowConstellation("Big Dipper")` as June names it. `HideConstellations()` fades them out.
   The Big Dipper's pointer stars really do point at Polaris, which sits 35 degrees up, as it does over
   western Oklahoma.

## Tweaking

- **Ink colour, shadow tint, fog, neon strength:** per state and time of day in `Palette.cs`.
- **Dot size:** `ComicMaterials.BaseHalftoneDensity` (fraction of screen height), times
  `ComicMaterials.PrintScale` (`GraphicsTier.PrintScaleFor(Screen.dpi)`).
- **Print strength:** the composite pass adds vibrance and a gentle mid-tone curve, a fine stipple
  through the shade and pen hatching in the deeper shade, like a printed comic illustration;
  `ComicPostFX.Halftone` scales them, `Grain` the paper.
- **Distance:** ink lines from depth and normals fade out between 35 and 140 m, the ink hull thins
  to 30% by 120 m, and surfaces fade into the state's haze colour (`FogStart`/`FogEnd`, 60 to 800 m
  by day, rising quickly past the start), so far fields read light and hazy, never as a dark band.
- **Outline width:** globally `ComicMaterials.OutlineScale`; per object with the `outlineWidth`
  argument of `ComicMaterials.Apply` (cars 1.2, props 1, distant scenery 0.8 look good).
- **Ink lines:** `ComicPostFX.EdgeNormal` and `EdgeDepth` thresholds, `Ink` strength.
- **Print feel:** `Misregistration`, `Grain`, `Halftone` on `ComicPostFX`.
- **Band thresholds** (0.14 and 0.5) live in `fragBase` in `ComicToon.shader`.

## Import settings

- FBX models: Materials = None, Normals = Import, Generate Lightmap UVs **off** (UV2 is the part index).
  Skinned characters import with Rig = None: the game poses their bones itself.
- Model colour maps (`Resources/Models/<kit>/<name>_color.jpg`): sRGB, mipmaps on, Wrap Clamp, max 2048.
- `shared_atlas.png`: Wrap Clamp, Filter Bilinear, and ideally mipmaps off (cells are only inset 2 px,
  so low mip levels bleed between cells). `ComicMaterials` forces Clamp at runtime.

## Checking shaders without the editor

The shaders were checked outside Unity by compiling every pass and keyword permutation with
glslang's HLSL front end against a stub of the Unity include files (instancing on and off, screen-space
shadows, directional/point/spot add lights, the post keywords). That catches syntax and type errors
but not Unity-specific compile behaviour, so open the project once and check the Console for shader
errors on your target platforms.
