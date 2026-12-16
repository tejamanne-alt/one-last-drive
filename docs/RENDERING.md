# Rendering: a film, printed as a comic

One Last Drive renders in Unity's **Built-in Render Pipeline** (forward), in HDR. The target is two of the owner's
look references in `art/references/look` (owner, 29 Nov 2026: "Our aim is for the game to be cinema realistic with a
comic tone", then "I need this exact comicbook vibe" and "I need a 100% match with art look references"):

- **L1_key_art**, the world as it renders: photoreal golden-hour light, warm haze, weathered materials. L2 to L10
  set the same for each place and hour (L2 frame 2 for Illinois, L7 and L2 frame 5 for the Oklahoma night).
- **L11_key_art_comic**, the same picture printed as a comic: the filter's target (docs/art/look-sheet.md, L11).

So the game draws a realistic picture (no dots, bands or hatching in the materials), then prints it.

**No sketch markings (owner, 2 Dec 2026).** Of the Coronet's door: "Why do we have those sketch markings on the cars,
when we are aiming for realistic and cinematic visuals? ... Don't use those sketch markings." The game draws no ink
lines, hatching or speed lines on anything. The models' ink hull is gone (its pass now draws their inside dark), and
the scene's edge ink and the print stay off (below). The
boost's ink speed lines are gone; the boost smears the frame outward instead, as a camera does. The zigzags the owner
saw were the preview renderer's ink (Blender's Freestyle) along the edges of the cars' cut-out damage parts. The
previews draw no ink now either (`tools/blender/render_previews.py`). In the game those edges had a faint seam in the
light, because each cut-out part worked its normals out alone. The car's normals are now fixed while it is whole
(`meshy_import.freeze_normals`), so a door, hood or bumper meets the body with no seam.

![The print tuned on L1 against L11](previews/print_l1_vs_l11.jpg)

| File | What it does |
| --- | --- |
| `Resources/Shaders/ComicLight.cginc` | How light falls on everything: soft, realistic, materials that shine as they should |
| `Resources/Shaders/ComicToon.shader` | Every model: colour, parts, light, its inside (back faces, dark) |
| `Resources/Shaders/ComicFoliage.shader`, `ComicLeaf.cginc` | Leaves and corn: alpha-cut cards, both faces, light through the leaves; laid flat where the car has driven over them (`Game/Rendering/Trample.cs`); thinned along the chase camera's line to the car, and a card's lone strands cut once its texels are under a third of a pixel (`ComicLeaf.cginc`, which the preview shares; LEARNINGS G67); seen from above, the shade at a plant's foot and in its crown's heart eased halfway (`OLD_LeafShadeFromAbove`, LEARNINGS G110) |
| `Resources/Shaders/ComicGround.shader`, `ComicGroundPaint.cginc` | The land, painted per pixel from world position; where it is grass standing up (`OLD_PaintGround`'s `blades`, each crop's share from `Crops.Stands`), lit through its blades looking toward a low sun as the leaves are (`OLD_GrassThrough`, LEARNINGS G111) |
| `Resources/Shaders/ComicRoad.shader`, `ComicRoadPaint.cginc` | The road in its own metres: blacktop, repairs, cracks, lines |
| `Resources/Shaders/ComicGroundPhoto.cginc` | The owner's ground photographs laid over the land and road near the car |
| `Resources/Shaders/ComicChannelPaint.cginc` | A concrete river channel's bed and walls (page 9's Los Angeles River), shared by the road and the ground so its slabs run on across both ([WORLD.md](WORLD.md#the-land-corelandcs-corelandmeshcs)) |
| `Scripts/Core/GroundPlan.cs`, `Scripts/Game/Rendering/GroundPhotos.cs` | Which photo lies where; the photos as texture arrays |
| `Resources/Shaders/ComicSky.shader`, `ComicSkyPaint.cginc` | Sky dome (gradient, clouds, sun, moon, Milky Way), stars, constellations |
| `Resources/Shaders/ComicPostFX.shader`, `ComicPrint.cginc` | The film (tone curve, grade) and the comic print |
| `Resources/Shaders/ComicHorizon.shader`, `ComicHorizonPaint.cginc` | The far land's silhouettes, lit as buttes, tree lines, swells and mountains (faces from `HorizonPlan.Faces` in uv2), in the material's colour |
| `Resources/Shaders/ComicWire.shader` | The wires between telephone poles, never thinner than a pixel |
| `Resources/Shaders/ComicOil.shader` | A dropped oil slick: a lit, glossy film over the road, which shows through it except at the pool's heart (`ComicMaterials.UseOil`; [LEARNINGS G46](LEARNINGS.md)) |
| `Resources/Shaders/ComicUnlit.shader` | Decals, particles, additive glows. Particle renderers take it through `ComicMaterials.UseEffect` (material, largest screen size, exactly the vertex data it reads; and every effect always runs, so an empty one is never paused before its first puff). `ComicMaterials.Apply` paints models' meshes only: repainting a wreck once gave the smoke and fire on it ComicToon, and they drew as opaque, sunlit squares (until 30 Nov 2026) |
| `Scripts/Game/Rendering/ComicMaterials.cs` | Shared materials, per-object colours, the look's globals |
| `Resources/Materials/ComicToon.mat`, `ComicFoliage.mat` | The two shaders drawn instanced, as material assets with instancing on: a build keeps a shader's instanced variants only for such an asset (the leaves had none until 29 Nov 2026 and never drew on the phone) |
| `Scripts/Game/Rendering/ComicPostFX.cs` | The camera's film and print, and their settings |
| `Scripts/Game/Rendering/SkyRig.cs` | Sky, sun or moon light (linear intensity), starfield, constellations |
| `Scripts/Game/Palette.cs` | Each state's and hour's colours, measured off the references |

The `.cginc` files are plain HLSL with no Unity includes, so the cloud tools compile them alone
(`tools/shaders`) and draw with them (`tools/preview`).

## The world (as L1)

1. **Colour.** Vertex colour (sRGB, linearised) times the shared atlas, or the model's own colour map on faces with
   UV2.y = 1 (the Meshy models), which also read the model's normal and surface maps (roughness and metal; see
   ASSET_CONTRACT.md, "Meshy models"; on a vehicle whose manifest says `lenses`, the surface map's red marks its
   lamps' lenses, which glow as the emissive part does and mark themselves for bloom). UV2.x is the part: 0 base, 1 paint, 2 emissive, 3 glass, 4 skin, 5 cloth; the land
   and the road light as part 6, rough and matte (with the base's sky reflection the road read magenta-grey). A
   bridge's steel and concrete are part 7 (`OLD_Weathered`): blotched, and streaked down every upright face where
   the rain runs, rust-brown on steel and dark water stains on concrete and timber
   ([WORLD.md](WORLD.md#the-land-corelandcs-corelandmeshcs)'s Bridges; LEARNINGS G107); a greystone's limestone
   is part 7 too. Brick walls are part 8 (`OLD_Brick`): courses, joints and each brick's shade by world position,
   box-filtered to their mean where a course is under three pixels, then weathered at 0.6 (LEARNINGS G112). Both go
   through `OLD_PartDetail`, which ComicToon's two passes and the preview's model shader call.
2. **Light** (`ComicLight.cginc`). The sun falls off across a form as on a real one; the shade is lit by the sky and the
   ground, leaning toward the state's shadow tint; paint and glass reflect the sky (Schlick Fresnel) and carry a GGX
   highlight, cloth and dirt don't. Metal reflects in its own colour, with no diffuse light of its own; a rough
   surface sees the sky blurred toward the ambient light, and below the horizon the road and land, lit by the sun. Lamps and neon shine past white. Light strength is linear
   (`GraphicsSettings.lightsUseLinearIntensity`, set by SkyRig).
3. **The land and the road** are painted per pixel: fields and their rows, verges of dry grass in tufts, the
   blacktop's patches, repairs, tyre tracks, worn lines and its cracks, sealed with tar: down the middle joint and
   the edges in stretches, and across every 8 m or so. In a town the shoulders run to a concrete gutter, and past the
   curb the ground lays out the frontage in the road's own metres: grass strip, walk, lawns and car parks
   (`OLD_PaintFrontage`; [WORLD.md](WORLD.md#the-towns-coretownscs)); the car parks and a city's streets are the road's
   asphalt photo, not the lot's dirt, and a town's own streets are laid as roads (`RoadSurface.AddStreet`) and
   painted as its shoulders are. Behind the houses the yards are laid out lot by lot, with patios, fences and, on the
   coast, pools (`OLD_PaintYard`). Close to the car, the owner's ground photographs
   lie over the paint at their real size (below). After rain (`LevelDef.Wet`, pages 3 and 4; the global `_OLD_Wet`,
   set by `ComicMaterials.SetWet` with each page) the blacktop is darker and glossy, drying unevenly, and mirrors the
   sky toward the horizon; long narrow pools stand in the tyre tracks and along the edges, flat mirrors (from above
   only a little darker than the wet road: water over blacktop shows the road under it); the
   shoulder's gravel is dark with pools in its rut, and the land a fifth darker (`OLD_RoadWet`; 14 Dec 2026, the rain
   pages' road had been drawn dry and matte). Water stands in the fields' low spots too: pools a few metres long down
   the furrows, a sheet in the lowest hollows, puddles along the farm roads' wheel tracks, each a muddy mirror of the
   sky (`OLD_PaintGround`'s `water`, `OLD_GroundWater`). Far off, where the furrows are a few pixels apart, the pools
   give way to their average: finer, they drew as white lines ruled across the field.
4. **The sky**: lilac-grey overhead, rose through the middle, peach at the horizon and orange toward a low sun,
   the land fading into a haze of the fog's colour. Each page has its own clouds (`LookPreset.Clouds`, made with
   `Palette.Deck(kind, cover, darkness, height)`, drawn by `OLD_SkyClouds`), after the colour script: a layer of
   mackerel cloud over Chicago, fair-weather heaps over the corn at dawn and over the Arizona canyon, a low grey
   deck in the rain, a storm's base in great dark lobes with teal light behind and under it, and high wisps over the
   Texas dusk and the Pacific. The cloud layer lies over a round earth, so it thins into the distance instead of
   smearing into streaks; its finest noise fades out where a pixel is too big to hold it. The fair-weather heaps
   are not cut from a noise but drawn as things (`OLD_SkyHeaps`), one at most to a 2.2 km cell, gathered in some
   places and gone in others: each a flat-based dome with a tower rising off-centre and a shoulder at its far edge, lumped round its top, lit on
   the sun's side, and the sun's rim lit when it stands behind (15 Dec 2026). Its sides go grey toward the base,
   shaded by the heap over them. Its flat base is grey and takes no sun, darkest under the thick middle in soft
   blotches, paler toward its scalloped edge when seen from well under it, and an even grey band when seen low
   ([LEARNINGS G84](LEARNINGS.md), [G129](LEARNINGS.md)). The rain deck is lit by the sky alone. The storm is lit by the light
   coming in under it from the horizon: each lobe catches it along its far edge, low in the view, and the big
   masses are dark in their cores (frame 4). The sky is drawn
   after the land and the cars (`SkyRig.SkyQueue`, with the horizon's hills pinned to the far plane), so the
   cloud work is only paid for where the sky shows (14 Dec 2026). Over a burning city (`LookPreset.Smoke`, page 1),
   columns of smoke rise from behind the skyline (`OLD_SkySmoke`; see WORLD.md, "A burning city"). At night, as L7: a
   clear, dark navy sky, a Milky Way, a dense star field, and a moon that lights only the sky right round it. The
   Milky Way (14 Dec 2026, after the Unity tour showed it as a few soft blobs) is a river of star clouds, grainy
   down to a fraction of a degree, its edges wandering. Thin threads of dust cross it in patches, and the Great Rift
   runs dark and ragged just off its middle. It swells and warms toward the galaxy's core in Sagittarius
   (`NightSky.MilkyCore`, 17 degrees from Scorpius along the band). Under the star clouds lies the grain of stars
   too faint to see one by one, cells of 0.1 degree (about 4 pixels on a phone); the clouds never fall below a third
   of the band's light (cut at a threshold they left round dark holes, and the band read as grey smoke; review of
   14 Dec 2026). The band has its own stars, drawn in the dome (`OLD_SkyBandStars`): at most one in each cell of a
   half, a third and a quarter of a degree, crowded where the star clouds are bright and thinned by the dust, two to
   three pixels across, and faded out where a cell is too small to hold a dot that size. Without them it still read
   as smoke rising off the horizon (page 6, preview, 15 Dec 2026), because the star quads fade out over the lowest
   10 degrees and the chase camera sees little more sky than that. The Great Rift is two degrees across and broken
   only here and there; the star clouds beside it are blue-white and the dust is brown. It is blue-white along the arms, gold in the core, and turned
   (`LookPreset.SkyTurn`) to rise across the view ahead of the car as it does in L7 and L2, not behind it; the stars
   and constellations turn with it (`NightSky`, shared with the preview). All of it is 3D noise on the view
   direction (`OLD_SkyFbm3`, each octave turned so no two line up), and it is only worked out within 18 degrees of
   the band.
5. **The palette** (`Palette.cs`) was measured off the references: Illinois' golden afternoon from L1, L2 and L10
   (sky #BBB6C1 to #FCC39E, warm brown shade, peach haze; the fill warmed so the road's shade is brown as L1's,
   not purple); the Oklahoma night from L7 and L2 (a dark navy sky over a dark warm-grey land, a faint grey-blue moon
   at 0.24 and the film at 1.0; the land keeps its own lightness and the moon lights it, as it lights the grass and the
   cars, but has half its colour, as the eye sees little colour by moonlight: page 6's pasture and yards stood a lit
   green under the stars until 14 Dec 2026, where frame 5's land is all but colourless). The grass and leaves on it
   lose the same half (`LookPreset.LeafGrey`, `OLD_LeafAlbedo` in `ComicLeaf.cginc`) but keep their colour in the
   headlights (LEARNINGS G95). The night's light and grade were violet until the look test (below) found them too blue and too magenta.
6. **The camera** is a longer lens from lower down (64 degrees across, 1.9 m up), as a film's car shots are framed.
   (Lowered to 1.5 m at night for more sky, 29 Nov 2026, the car hid the road ahead; it was put back the next day.)

## Matching the key art (29 Nov 2026)

The owner: "Let's work on the comic filter later. Let's focus on the game visuals matching the key art", with L1, L2,
L3, L7 and L10. The game's own frames against them, drawn by the preview (not yet seen in Unity or on the phone):

![The game before and now against L1, L10 and L7](previews/look_keyart_match.jpg)

- **Corn in walls by the road** (L1): Level 3's fields planted thick with `LevelKit.Crop`, which scatters from a random
  sequence of its own so the level's tested layout (wrecks, pickups) doesn't move.
- **Dry, overgrown verges** (L1, L10): runs of tall grass and Queen Anne's lace down both sides of the road
  (`Core/Verges.cs`, the route66 kit's `verge_grass`), none in towns or on other roads.
- **Wires on every pole line** (L1, L2, L10): sagging pole to pole (`Core/PowerLines.cs`, `WireView`, `ComicWire`).
- **A warm, matte road**, a golden-hour sky, the amber haze, and no ink outlines (below).
- **The night** (L7): the sky and moon above.

What still differs is mostly content: L1's grain elevators, diner and zombies in the corn are the levels' own
dressing to add, and the trees and crops will look better from the photo sheets (`tools/prompts`).

## The look test (`tools/look/look_test.sh`, `tools/preview/look_test.py`)

Against the game itself, ad hoc or at set times: `tools/look/look_test.sh` takes the game's own frames (Unity, or a
build, through `Game/LookCapture.cs`) and measures them; `.github/workflows/look-test.yml` runs it by hand, weekly and
when the look changes on `main`. See [tools/look/README.md](../tools/look/README.md).

Owner, 29 Nov 2026: "Run a look test against the look art references." The game's frames and the references are
framed differently, so the test compares the look, not the pixels: the whole palette (the colour distribution's
distance, in delta E), tone (L* at the 5th, 50th and 95th percentile, contrast), colour (chroma, b* warmth, a*), the
sky, horizon and ground bands' colours, and detail at three sizes. The yardstick is how far the references are from
each other for the same place and hour (L1, L10 and L2's Illinois frame by day; L7 and L2's night frame by night):
as near as they are to each other is a **match**, within half again **close**, past that **off**.

First run (29 Nov 2026, three Level 3 frames, two Level 8 frames, the cloud preview's film: no Unity licence was in
the cloud then, so the game's own frames are still to be measured): by day the palette, tone and
bands already matched, but the frames were half again as saturated as the references (chroma 28 against 15 to 21),
too yellow and too red, with the shadows a little lifted. The afternoon's grade saturation came down (1.12 to 0.78)
and its film contrast up (a look's own `Contrast`, 1.075 times the film's 1.06). Now:

| Frame | Match | Close | Off |
| --- | --- | --- | --- |
| Level 3, 700 m (the corn) | 9 | 2 | 1 (the deepest shadows, L* 3.6 off against the references' 1.7) |
| Level 3, 1600 m (the truck stop) | 10 | 2 | 0 |
| Level 3, 4200 m (open road) | 9 | 3 | 0 |
| Level 8, 900 m and 2400 m (night) | 5 | 1 | 6 |

By night the colour and bands matched but the tone was off: the frames' middle L* 4.6 against the references' 10.3.

Second run (owner, 29 Nov 2026: "Run a look test against the key art references and fix all the issues"), the
preview again. What was off, and what changed:

- **The night was too dark, too blue and too magenta** (middle L* 6 against 10, b* -10 against -5, a* 5 against 2,
  chroma 12 against 7): the moonlight, fill, shade and grade were violet, Oklahoma's night dirt purple. They are a
  neutral grey-blue now, the dirt a dark brown-grey as L7's (`Palette.cs`; how bright, from the game's own frames below).
- **The Milky Way ran up behind the car**, out of the chase camera's view, where both references fill their skies
  with it. The whole night sky turns (`LookPreset.SkyTurn`) so it rises across the view ahead. (The camera also sat
  lower at night, 1.5 m, for more sky; the car then hid the road ahead and it went back to 1.9 m.) The band was violet and its clumps, laid on the sky's
  x and z, stood up near the horizon as vertical streaks: it is grey-white with a warm heart now, clumped along its
  own length (`ComicSkyPaint.cginc`). The preview draws the game's river of stars along it too (it drew none).
- **The cottonwoods were pale yellow-olive** (Level 3 at 700 m, b* off): their leaf photos are lit brighter and
  yellower (L* 54, b* 40) than L2's trees (L* 40, b* 14). They are toned to a summer cottonwood's mid green at the
  source (`photo_lib.tone`, `r66_trees.py`). The bush's leaves had the same fall on page 8, khaki to mustard; they are
  toned darker and turned a little green, to frame 8's dark olive creosote (LEARNINGS G86). A sun's glow spread up the sky is kept close to the horizon too.

| Frame | Match | Close | Off |
| --- | --- | --- | --- |
| Level 3, 700 m (the corn) | 9 | 3 | 0 |
| Level 3, 1600 m (the truck stop) | 11 | 1 | 0 |
| Level 3, 4200 m (open road) | 9 | 3 | 0 |
| Level 8, 900 m | 9 | 3 | 0 |
| Level 8, 2400 m | 8 | 3 | 1 (the middle, L* 9.6 against 10.3: the road turns from the Milky Way here) |


The two night references are under 1 L* apart in tone, so a frame a little brighter or darker reads as off; the two
night frames pull opposite ways (900 m has the Milky Way in view, 2400 m little of it). Detail by day is close, not
matched: the references are busier (props, cracks, debris, signs) at the coarser sizes.

**The game's own frames** (30 Nov 2026: a Linux player at Medium, 1434 x 660, in Unity in the cloud; Medium has the
same exposure and grade as High, with one bloom blur and hard shadows) told a different story, and the preview's tune
above was wrong at night. The preview draws no headlights and lights the moonlit land a third as bright as the game:

| | Preview | The game |
| --- | --- | --- |
| Day, measures off of 36 | 0 | 7 (the brightest twentieth L* 69 against 74 to 81, the spread 17 to 18 against 20 to 22) |
| Night, measures off of 24 | 1 | 16 (the middle L* 20 against 10, the land 30 against 10 to 15) |

So the light and the film were tried in the game itself, in two rounds, and set to the nearest (`Palette.cs`):

- **Night**: the moon 0.26, the fill #2A2C32, the film 1.0 (of three tries: middle 11 to 12, the land 15 to 16). At
  that film the Milky Way was a dim haze, so the band's own light went up (`ComicSkyPaint.cginc`), which put the
  brightest twentieth and the contrast on the references. Then the moon 0.24, the fill #2E3036 and a faintly rose
  grade (#F2EDEE) nudged the deepest shade and the red-green their way. **8 measures off of 24** (16 before).
- **Afternoon**: the film 0.90 and contrast 1.2 (1.3 overshot), then the fill dimmed to #8C766A and saturation 0.74
  (#76635A and 0.70 overshot the shadows). **1 off of 36** (7 before), and that one is detail.

Still off in the game: by night the middle, L* 12 to 13 against the references' 10 to 10.6 (the brighter sky holds it
up; the land is 15 to 16), the red-green (a* 1.4 against 2), the deepest shade (L* 2 to 2.6 against 3 to 4) and the
detail; by day the detail at 1600 m. The night references are 0.5 L* apart, so most of these are within 1 to 3 L*.
The Milky Way is still fainter and less defined than L7's and L2's. The preview is for shapes and colours; tone is
measured in the game.

**All of the above was measured while the game sent its global colours unconverted** (the fill three to seven times
too strong; [LEARNINGS G17](LEARNINGS.md)), which is also why the preview "lit the land a third as bright". Once they
were sent right (14 Dec 2026) the game and the preview agreed, and the night fell to a middle of L* 4 with the car a
black shape ([LEARNINGS G20](LEARNINGS.md)). Tuned again in the preview, now a fair stand-in for tone too: the moon
0.36, the fill #5A5E68 and the film 1.2 (middle L* 12.8 and 8.0, the land 13.5; 6 measures off of 24, 11 at the old
values). Still to be measured in the game, whose headlights lift the road. The light from below now includes the sun
thrown back up by the ground, so what faces away from the sun is lit by the ground under it. Page 4's storm is the
fill #6E7472, the sun 0.6 and the film 1.25 against frame 4, and its sun, lost in cloud, makes only broad highlights
(`LookPreset.SunSoft`; [LEARNINGS G21](LEARNINGS.md)).

Run again on the game at 98360c9 (30 Nov 2026, the owner: "Run a look test against the look art references"): the
same 9 measures off of 60. What the measures don't catch, seen in the frames and fixed: the night's far hills were
still the old violet night's indigo and stood along the horizon as a blue strip (now near black, a little cool), and
the road's tar repairs were one flat tone with a knife-sharp edge (now darker over the road's own grain, with a soft
edge and a sealer seam). Still seen: the night verges a mid green where L7's ground is brown-grey.

![The game's day frames (film 0.90, contrast 1.2, fill #8C766A, saturation 0.74) against L1, L10 and L2's Illinois frame](previews/look_test_day.jpg)

![The game's night frames (moon 0.24, fill #2E3036, film 1.0, the brighter Milky Way) against L7 and L2's night frame](previews/look_test_night.jpg)

## The film and the print (as L11)

`ComicPostFX` runs on the camera's HDR image: motion blur at speed, bloom past white, an exposure, ACES's tone curve
and the state's grade, a lens vignette and grain (`OLD_Film`). That is the film, the L1 picture.

**The print is off** (`ComicPostFX.Comic` = 0, since 29 Nov 2026). On the phone it covered the whole frame in
coloured dot noise, cast it red-orange and framed it in a paper border (owner: "The game has become even worse and
[un]viewable. Revert back the comic filter first and let's work on it again"). The game shows the plain film: there is no ink
outline on the models (their old hull pass draws their inside dark instead, `ComicMaterials.InsideFaces`), the scene's
edge ink is off (`ComicPostFX.Ink` 0), and the film grain is down to 0.3. What follows describes the
print as it stands, for working the comic look out again; `tools/preview/render_look.py --print` draws it.

![Left, on the phone with the print on; right, the print off (the preview)](previews/print_off.jpg)

Then `OLD_Comic` prints it, by `ComicPostFX.Comic` (0 the film, 1 the print). Its settings were **fitted** to the
references by `tools/preview/fit_print.py`, which prints L1 and L7 (exposed up, as the night film is), scores each
print against its comic patch by patch (colour as CIELAB delta E, detail at three sizes, ink coverage) and searches:

- **Colour: a fitted colour table** per look (`Resources/Looks/print_day.bytes` from L1 to L11, `print_night.bytes`
  from L7 to its comic; 17 x 17 x 17, `ComicPostFX` loads the look's `PrintLut`). It is the comic's own colour for each
  of the film's colours, fitted through the whole print (dots and ink included): the darks lifted, the highlights
  pressed down so the ink carries the dark, the pale sky rose and violet, the peach clouds salmon and orange. Before
  it, each tone is pulled from the picture round it (`LocalContrast`), so clouds stand off the sky.
- **Dots.** One rough screen at L11's own size (measured: a 4.5 px period on its 1024 lines), the colour printed as
  darker dots on a lighter tint of itself, the dots blue-violet where the colour is pale (the sky) and its own darker
  hue where it's rich (the red door).
- **Ink.** Lines wherever the picture has an edge or a streak (a difference of two blurs of its lightness, XDoG) and
  the scene's own edges from depth and normals; pen hatching where the picture is darker than round it,
  cross-hatching deeper in, solid black at the heart of a shadow. Relative, so the night keeps its shadows apart too.
- **Paper.** Grain, its cream where the print is thin, a thin worn edge with rounded, chipped corners, two creases at
  the corners, and the plates a hair out of register.

The game's beats go over it: the plates jumping out of register on an impact, the frame smearing outward while
boosting (it had ink speed lines until 2 Dec 2026), the hurt vignette, the impact flash, the faded print for pause and fail. The hurt vignette is the frame's edges darkening and
reddening, smooth as a lens's (until 30 Nov 2026 a halftone of ink dots, which on the phone covered the whole frame
in speckle while the engine smoked).

![Level 3 in the preview: the film, then printed](previews/look_level3.jpg)

![Level 3, the car at the phone's own size](previews/look_level3_detail.jpg)

![Level 8 at night, printed](previews/look_level8.jpg)

These are from `tools/preview/render_look.py`, which draws the game's frames through the same shader code without
Unity; nothing here has been seen in Unity or on the phone yet.

**How near the print is** (`fit_print.py`'s score, lower is nearer; 29 Nov 2026):

| | Score | Colour (delta E) | Detail | Ink (%) |
| --- | --- | --- | --- | --- |
| L1 itself against L11 (no print) | 33.2 | 17.1 | 11.4 | 15.8 |
| L1 printed, against L11 | 14.8 | 8.4 | 3.6 | 8.9 |
| L7 printed, against its comic | 13.5 | 6.6 | 3.5 | 11.5 |
| The floor: L11 against itself moved 2% | 8.7 | 5.3 | 1.8 | 5.3 |

The floor is as near as any print of L1 can come: the comics are hand redraws, moved a little from their sources, with
some things drawn in that L1 doesn't have (the dust in puffs, scratches on the door, the corn sharpened). What's left
between the game's frames and the references is mostly the world's own content against L1 (its trees, the corn, the
dust, the road's wear at a distance), not the print.

## Tiers

`GraphicsTier.Apply(tier)` sets Unity's quality settings and tells every enabled `ComicPostFX` and the
`SkyRig`. Mac and Windows always run **High**; phones start from `GraphicsTier.AutoDetect()`: High from about 6 GB of
memory (every iPhone since the 13 Pro), Medium from 3.5 GB, else Low. The settings menu shows what AUTO chose
("AUTO (HIGH)"). A tier chosen by hand is kept, except that saves from before 29 Nov 2026 go back to AUTO once: the
owner's iPhone 17 Pro Max had LOW saved and played both demo levels without shadows. If frames stay over
budget for 4 s, the `FramePacer` steps down, look last:
1. resolution to 85%, then 72% (still sharp at a phone's 460 dpi);
2. the frame rate from 60 to a steady 30;
3. only then the tier.

It used to drop the tier first: on the owner's iPhone 17 Pro Max (29 Nov 2026) the game fell to Low within seconds, with
no shadows, flat ground and no corn. The ground's close detail is on at every tier now; the shader worked it out either
way. The build stamp in the corner shows what the device is drawing at, e.g. `High 85% 58 fps`, so a screenshot says.

| | Low | Medium | High |
| --- | --- | --- | --- |
| Pixel lights (headlights, neon) | 1 | 2 | 4 |
| Sun shadows | off | hard, 50 m | soft, 80 m, cascades |
| MSAA | off | 2x | 2x phone / 4x desktop |
| Inside pass: back faces drawn dark, so an opening into a model shows a dark inside, not the sky (`ComicMaterials.InsideFaces`; it was the ink hull) | off (ComicToon drops to its LOD 150 sub-shader) | on | on |
| The print (off for now: `ComicPostFX.Comic`) | on | on | on |
| The scene's ink edges (off for now: `ComicPostFX.Ink`) | off | on | on |
| Bloom | off | 1 blur pass | 2 blur passes |
| Frame rate | phones: 60 cap, no vSync | | desktop: vSync |

## Wiring it up (what the game code does)

1. At boot: `GraphicsTier.Apply(GraphicsTier.AutoDetect())`; on phones also `FramePacer.Ensure(go)`.
2. Create the sky once: `var sky = SkyRig.Create(root)`.
3. Per level: `var look = Palette.For(levelDef)`, then `sky.Configure(look)` (it also calls
   `ComicMaterials.SetGlobalLook`) and `postFX.ApplyLook(look)`. Every global colour goes through
   `ComicMaterials.SetGlobalLinear` (or `ComicMaterials.Linear` for an array). `Shader.SetGlobalColor` passes a
   colour's sRGB numbers through unconverted (only a material's colours are converted), and the shaders work in
   linear light ([LEARNINGS G17](LEARNINGS.md)).
4. Every frame after moving the camera: `sky.Follow(camera.transform.position)`.
5. Models: `ComicMaterials.ApplyAll(modelRoot, paint, skin, cloth)` or `Apply(renderer, ...)`.
   Damage swaps, wheels and puppet parts keep the same material, so they still instance.
6. Effects: particle renderers use `ComicMaterials.FX` (smoke, dust), `FXAdditive` (sparks, boost
   flame). A light's shaft in the air (page 7's searchlights) uses `FXShaft`, soft at its edges and gone near the lens.
   Ground decals use `Unlit(color)`.
7. Camera: add `ComicPostFX`. It turns on HDR and requests depth-normals on Medium and High. The sky is pinned to the far plane, so it draws at any
   far clip distance; about 1,200 m suits the terrain and fog. Keep the near plane around 0.3 m.
8. The overlook scene: `sky.StarsBoost = 1.5f`, aim the camera at `sky.ConstellationDirection(name)`,
   then `sky.ShowConstellation("Big Dipper")` as June names it. `HideConstellations()` fades them out.
   The Big Dipper's pointer stars really do point at Polaris, which sits 35 degrees up, as it does over
   western Oklahoma.

## Tweaking

- **Colours, light, fog, exposure:** per state and hour in `Palette.cs`.
- **The film:** `ComicPostFX.Exposure`, `Contrast`, `Bloom`, `BloomThreshold`, `Vignette`, `Grain`.
- **The print:** `ComicPostFX.Comic` (0 to 1; off by default), `LocalContrast`, `PrintColour` (the colour table's share), `DotSize`,
  `Dots`, `DotDarkness`, `DotCoolness`, `Lines`, `LineSensitivity`, `Hatching`, `ShadowLevel`, `ShadowStart`, `Paper`,
  `PaperEdge`, `Misregister`, `Creases`. The defaults are `tools/preview/fit_print.py`'s; refit rather than hand-tune
  (it rewrites the colour tables too), and check with `comic_still.py` on L1 against L11.
- **The scene's ink edges:** `ComicPostFX.EdgeNormal` and `EdgeDepth`, `Ink`; they thin past 35 to 140 m.
- **Outline width:** globally `ComicMaterials.OutlineScale`; per object with `ComicMaterials.Apply`'s `outlineWidth`.

## The ground photos (29 Nov 2026)

The owner photographed (with an image tool, from the prompt sheet's Ground cards) every ground the demo levels drive
over: "added images for all items under Ground: soil, gravel and grass ... use them effectively in the demo levels".
They replace the painted clods, pebbles, straw and asphalt chips, which read as noise on the phone.

- **Tiles.** `tools/textures/ground_tiles.py` makes each photo in `art/references/ground/` seamless (blended with
  itself moved half a tile), takes out its broad light and vignette, and writes a 1024 tile and a relief map to
  `Resources/Ground/<name>_color.jpg` and `_normal.jpg`. 13 layers, 10 MB.
- **The plan** (`Core/GroundPlan.cs`) gives each its size on the ground (2 m; the gravels and asphalt 1 m; the corn
  stubble three 0.76 m rows) and the ground it lies on:

  | Ground | Illinois (Level 3) | Oklahoma (Level 8) |
  | --- | --- | --- |
  | Corn, soy | `ground_soil_cornrows` | `ground_soil_cornrows` |
  | Stubble | `ground_corn_stubble` | `ground_wheat_stubble` |
  | Plowed | `ground_soil_disked` | `ground_red_plowed` |
  | Wheat, red dirt | | `ground_wheat_stubble`, `ground_red_dirt` |
  | Pasture, fallow, scrub, verges, field margins | `ground_verge_mown` | `ground_shortgrass` |
  | Farmyard lawns, town lots, gravel roads | `ground_lawn_farmyard`, `ground_town_lot`, `ground_gravel_county` | the same |
  | The highway: asphalt, shoulder | `ground_asphalt_old`, `ground_shoulder_gravel` | the same |

- **In the shaders** (`ComicGroundPhoto.cginc`). The photo's texture multiplies the paint, its own variation about its
  average, at every distance (its mipmaps average it away far off), so the level's palette, grade and night hold.
  Close by (a pixel under 3 cm, fading by 9 cm: the first 10 to 15 m) its own colours show too, as differences from
  its average laid on the paint at the paint's brightness, so the average stays the palette's (its average itself made
  an orange band along page 8's verges: LEARNINGS G77), and its relief bends the normal. Each patch of ground under a
  tile across takes the photo from another place: a smooth noise over the tiles picks one of eight offsets, and one
  take cross-fades into the next, the brighter grains winning, so the repeat never lines up into a grid (LEARNINGS
  G87). Past that, a photo's blotches over a tenth of a metre (stains, grit, tufts) are
  divided out by its 32x32 mip, leaving its grain: they repeat with the tile and from the drone read as a grid of dots.
  A stained photo (`GroundPlan.Tile.Stained`: the town lot's oil) loses half of them close by too; a row photo keeps
  them (14 Dec 2026). Rows in a stubble or plowed photo follow the field's rows. The road's mesh has no
  tangents, so `OLD_RoadBend` finds the road's directions from the screen derivatives.
- **Cost.** One to three photos a pixel (two colour, two relief and two coarse samples each; town ground adds the
  asphalt), sampled with explicit gradients
  (inside a branch the GPU's own are undefined at mask edges). `#pragma target 3.5` (texture arrays) on the ground and
  road. If the device can't copy textures, or a tile is missing, `_OLD_GroundOn` stays 0 and the ground stays painted.
- **Preview.** `render_look.py` draws them as the game does; `--no-photos` draws the ground painted alone.
  Before and after, Level 3 at 350 m and 178 m and Level 8 at 900 m: [ground_photos.jpg](previews/ground_photos.jpg).
- Not yet seen in Unity or on the phone: the import settings (ASTC on iOS), the array copy, and the frame time.

## Import settings

- FBX models: Materials = None, Normals = Import, Generate Lightmap UVs **off** (UV2 is the part index).
  Skinned characters import with Rig = None: the game poses their bones itself.
- Model colour maps (`Resources/Models/<kit>/<name>_color.jpg`): sRGB, mipmaps on, Wrap Clamp, max 2048.
  Cars' maps are trilinear with aniso 8. Cal's five cars' maps also use the high compression quality (ASTC 4x4 on the
  phone). For all 53 car maps that doubled them to 257 MB in the build, so traffic, the gang and wrecks keep the normal
  quality (2 Dec 2026).
- Ground photo tiles (`Resources/Ground/`): sRGB (the `_normal` maps linear), mipmaps, Wrap Repeat, Trilinear,
  aniso 4, max 1024, compressed, not readable (`ProjectSetup`). Every tile must share one size and format.
- `shared_atlas.png`: Wrap Clamp, Filter Bilinear, and ideally mipmaps off (cells are only inset 2 px,
  so low mip levels bleed between cells). `ComicMaterials` forces Clamp at runtime.

## Checking shaders without the editor

`tools/shaders/check_unity_shaders.py` compiles every shader's passes with glslang's HLSL front end against
stand-ins for Unity's include files (`tools/shaders/unity_stubs/`), with the game's own includes; `check_ground.sh`
compiles the ground, road, light and print includes on their own. CI runs both (`.github/workflows/sim.yml`). They catch
syntax and type errors but not Unity-specific compile behaviour, so open the project once and check the Console for
shader errors on your target platforms. The Unity check also fails any variable named after a word Unity's compiler
keeps for its effect syntax (`pass`, `technique`, `texture` and others), which glslang accepts: a local `pass` broke
the land in Unity from G96 to G126 (LEARNINGS G127). (The older `tools/shadercheck` dropped the game's own includes and failed every
shader that uses them; it was retired on 29 Nov 2026.)
