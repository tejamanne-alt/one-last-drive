# Asset contract: Blender to Unity

Every model in One Last Drive is built by a Python script in `tools/blender/` and
exported with `kit_lib.export_model`. Nothing is modelled by hand, so any asset can
be rebuilt or restyled in one run. The exceptions are the models made in Meshy from the
prompt sheets (`art/meshy/`): `meshy_import.py` fits them to this contract in the same run
(see "Meshy models" below). This file is the contract between those scripts
and the Unity code that loads the models. If you change one side, change the other.

## Toolchain

- Blender **5.2.3 LTS**, run headless as the `bpy` Python module
  (`pip install bpy==5.2.3`, Python 3.13).
- `python tools/blender/build_all.py` rebuilds every model, manifest and the atlas.
- `python tools/blender/render_previews.py` renders the preview sheets in
  `docs/previews/`.

## Where files go

| Output | Path |
| --- | --- |
| Models | `Assets/OneLastDrive/Resources/Models/<kit>/<name>.fbx` |
| Per-model manifest | `Assets/OneLastDrive/Resources/Models/<kit>/<name>.json` |
| Per-kit manifest | `Assets/OneLastDrive/Resources/Models/<kit>/<kit>_kit.json` |
| Shared atlas | `Assets/OneLastDrive/Resources/Atlases/shared_atlas.png` |

Kits: `cars`, `characters`, `route66`, `upgrades`.

Unity loads a model with `Resources.Load<GameObject>("Models/<kit>/<name>")` and its
manifest with `Resources.Load<TextAsset>("Models/<kit>/<name>")`.

## Geometry rules

- Units are metres. Export with `apply_scale_options='FBX_SCALE_ALL'`,
  `bake_space_transform=True`, `axis_forward='-Z'`, `axis_up='Y'`, so a model
  arrives in Unity at 1:1 scale with no root rotation.
- In Blender every model **faces -Y** with Z up. That arrives in Unity facing +Z.
- The **origin is on the ground**, centred under the model (for cars: centred
  between the axles, at road level).
- Low poly and chunky: a hero car is 2k to 8k triangles, a prop 100 to 3k.
  Flat shading on hard surfaces; bevels only where they catch an ink line.

## Material rule

One material per model, named `OLD_Shared`. Colour comes from **vertex colours**
(colour attribute `Col`, exported as sRGB) multiplied by the shared atlas sampled
with **UV0**. Unity ignores the imported material and applies
`OneLastDrive/ComicToon`.

**UV2.x is the part index**, read by the shader to recolour or light a part.
UV2.y is 0, except on a textured model's faces, where it is 1 (see "Meshy models").

| UV2.x | Part | Shader behaviour |
| --- | --- | --- |
| 0 | Base | Vertex colour times atlas, as is |
| 1 | Paint | Multiplied by `_PaintColor` (vertex colour should be near white) |
| 2 | Emissive | Neon, lamps, tail lights: `_EmissionColor` times vertex colour, unlit, brighter at night (a lamp with its own map, a Meshy car's lens, whether a part or a texel marked in the surface map's red, at most 1.6 times its map, so the lens's detail shows, and its colour pushed away from grey only as far as a saturation of 0.85, at most twice, so a dull red lens glows red and a strong red one stays as painted and keeps its segments) |
| 3 | Glass | Dark tinted, glossy rim, slightly see-through look (still opaque) |
| 4 | Skin | Multiplied by `_SkinColor` (zombies get sick green) |
| 5 | Cloth | Multiplied by `_ClothColor` (outfit variety) |
| 6 | Land, road | Set by the land and road shaders, and by the game on the plants it draws, the saguaros and palms (`ComicMaterials.SetMatte`), not by models: rough and matte, with none of the base's sky mirror |
| 7 | Weathered | Set by the game on Core's bridges (`WorldView.PartBridge`), and by models on stone (`PART_WEATHERED`: a Chicago greystone's limestone): blotched and streaked where the rain runs, rust on steel and water stains on concrete and stone (`OLD_Weathered`) |
| 8 | Brick | `PART_BRICK`: brick laid course by course by world position, so a wall needs no unwrap or tiling: modular courses of 6.8 cm, bricks 20.5 cm with 9 mm joints, half a brick on each course, a course of headers every sixth, each brick its own shade; weathered at 0.6 of part 7 (`OLD_Brick`). The joints fade to their mean where a course is under three pixels. Chicago's walls (`route66_kit._laid`) |

### Shared atlas

`shared_atlas.png` is 256 x 256, a grid of 8 x 8 cells of 32 px. Cells hold
greyscale detail (multiplied by vertex colour). UVs for a face sit inside one cell,
inset by 2 px to avoid bleeding. Cell (column, row) from the top-left:

| Cell | Detail |
| --- | --- |
| (0,0) | Flat white (default) |
| (1,0) | Soft grime gradient (darker at the bottom) |
| (2,0) | Rust and scratch noise |
| (3,0) | Wood grain |
| (4,0) | Brick |
| (5,0) | Corrugated metal ridges |
| (6,0) | Window grid (four panes) |
| (7,0) | Tyre tread |
| (0,1) | Asphalt speckle |
| (1,1) | Dirt / sand speckle |
| (2,1) | Grass streaks |
| (3,1) | Fabric weave |
| (4,1) | Racing stripes (two white bands) |
| (5,1) | Checker (signs, flags) |
| (6,1) | Horizontal siding |
| (7,1) | Rivets / plating |

Other cells are reserved and should be flat white.

## Named nodes

Unity finds parts by **object name**. Names use dots; keep them exactly.

### Cars (`kit: cars`)

| Node | Kind | Notes |
| --- | --- | --- |
| `Body` | mesh | Everything that never moves or swaps |
| `Wheel.FL`, `Wheel.FR`, `Wheel.RL`, `Wheel.RR` | mesh | Origin at the hub; the wheel rolls about its local X axis. Left is Blender +X |
| `Hood`, `Hood.Damaged` | mesh | Damaged version is dented and buckled; game shows one or the other |
| `Windshield`, `Windshield.Cracked` | mesh | Glass part (UV2.x = 3); cracked version has white crack lines in vertex colour |
| `Door.L`, `Door.L.Damaged`, `Door.R`, `Door.R.Damaged` | mesh | Side panels |
| `Bumper.F`, `Bumper.F.Damaged` | mesh | Front bumper/grille |
| `Light.Head`, `Light.Tail` | empty or mesh | The lamps' middle. An empty where the lenses glow from the surface map ("Meshy models", lamps); a mesh of the emissive part (UV2.x = 2) where they are drawn |
| `Roof` | mesh | Only on cars whose roof can come off (Coronet). Game hides it for roof-down |
| `Front` | empty | Front-most point of the car, at bumper height |
| `Attach.Ram` | empty | The nose's furthest point on the centre line, 33 to 90 cm up (plough, spiked bumper) \* |
| `Attach.Grille` | empty | Grille centre |
| `Attach.Hood` | empty | The bonnet's top at its middle (turbo scoop, smoke from a damaged engine) \* |
| `Attach.Roof` | empty | The roof's top at its middle (spotlight, harpoon) \* |
| `Attach.ArmorL`, `Attach.ArmorR` | empty | Each side's outer face, midway between the wheel arches, over the band where the side is widest (door armour) \* |
| `Attach.Rear` | empty | The tail's furthest point on the centre line, at bumper height (oil, caltrops, smoke droppers, nitrous) \* |
| `Attach.Windshield` | empty | The windscreen's foot on the centre line, where the bonnet ends (the cage's windscreen guard) \* |
| `Attach.Cabin` | empty | The side windows' sill at the front of the bars, on the centre line (cage windows) \* |
| `Attach.Seat.Driver`, `Attach.Seat.Passenger` | empty | Hip point of a seated character (driver on the left) |
| `Attach.Headlight.L`, `Attach.Headlight.R` | empty | Where the game puts spot lights |
| `Attach.Exhaust` | empty | Exhaust tip |

\* Measured off the finished body at export (`kit_lib.upgrade_fit`), for every vehicle with front and rear wheels:
set by hand, they stood the Stratos's plough a metre off its nose and buried its spotlight, cage and scoop in the body
(Unity check, 3 Dec 2026). The same measuring writes the manifest's `"fit"` (see Manifests).

Gang and boss vehicles follow the same rules. The boss tow rig also has:

| Node | Kind | Notes |
| --- | --- | --- |
| `Hook` | mesh | Crane arm and hook, origin at the arm's pivot on the bed; swings about local X |
| `WeakPoint.TankL`, `WeakPoint.TankR` | mesh | Exposed fuel tanks on each side, the targets for side rams |
| `WeakPoint.Winch` | mesh | Rear winch drum |

The boss grader (`dust_kings_grader`) has these in place of the crane, tanks and winch:

| Node | Kind | Notes |
| --- | --- | --- |
| `Blade` | mesh | The blade and the circle it hangs from, cut off level where the circle meets the drawbar (both cuts closed with a flat plate), origin at the circle; slides across along X and turns about Y |
| `Ripper` | mesh | The claws and their links at the back, origin at the links' hinge on the frame; swings down about X (only turns, so it stays on its hinge) |

The gang chopper (`rust_saints_bike`) has one wheel at each end (`Wheel.FL`, `Wheel.RL`) and these for its rider:

| Node | Kind | Notes |
| --- | --- | --- |
| `Attach.Grip.L`, `Attach.Grip.R` | empty | The middle of each handlebar grip, where the rider's hands close |
| `Attach.Peg.L`, `Attach.Peg.R` | empty | Each forward foot peg, where the balls of the rider's feet rest |

Its `Attach.Seat.Driver` is the rider's hips in the seat's low pocket, high enough that it sits on the cushion. The game
bends the rider's arms and legs to these points and leans it forward only if the grips are out of reach
(`CharacterPuppet.OnBike`). Before 3 Dec 2026 the rider sat on the rise to the pillion, sunk into it, its hands down at
the tank and its feet inside the engine (owner, 3 Dec 2026: "the raiders' hands are hanging down instead of putting
their hands on the bike handles").

### Characters (`kit: characters`)

Characters are **segmented puppets**, not skinned meshes, so the game can pose them
procedurally. Each part is its own mesh, parented
directly to the root, with its origin at its joint:

| Node | Joint |
| --- | --- |
| `Torso` | Hip centre (pelvis and chest are one piece) |
| `Head` | Base of the neck |
| `Arm.L`, `Arm.R` | Shoulder |
| `Leg.L`, `Leg.R` | Hip socket |
| `Prop.*` | Optional props (June's `Prop.Sketchbook`, origin at her right hand) |

Rest pose: standing, arms hanging straight down, legs straight. Skin uses
UV2.x = 4, clothes 5, everything else 0. Big readable shapes: an oversized head
and hands, comic proportions.

### Props (`kit: route66`) and upgrades (`kit: upgrades`)

A single mesh (or a few) per model. Moving sub-parts get their own named meshes
(for example `Rotor` on the windmill). Upgrades have their origin at the attach
point they bolt onto and face forward like the car.

The door armour (`armor_plate_l`, `_r`), the window bars (`cage_windows`, the left side's frame) and the windscreen
guard (`cage_windshield`) are built for one car and fitted to each: their manifests add `"spans"` (width, height,
length; 0 for a span not fitted), and `VehicleView.SetUpgrades` scales each from its spans to the car's `"fit"`. It
puts a bar frame over each side window, the right one mirrored, both leaning in with the glass.
`tools/review/fit_upgrades.py` renders every car with them bolted on the same way, to check them without Unity.

![The plough, door armour, window bars, windscreen guard, spotlight, scoop and oil dropper fitted to the Stratos, Kestrel, Stallion, Kite, Ridgeback and Titan](previews/upgrades_fitted.jpg)

The upgrades, the caltrops, the oil slick and the scrap pickup are built from parts in worn, rusted steel
(`tools/blender/r66_gear.py`, 3 Dec 2026), like the part-built route66 props: each has its own maps beside it,
`<name>_color.jpg`, `<name>_normal.jpg` and `<name>_surface.jpg` (green roughness, blue metal), which `ModelLibrary`
loads for any kit. The oil slick lies flat at height 0 and the game lifts it 3 cm onto the road
(`EntityViews.RenderHazards`); its whole spread is about 3 m, as the game scales it (radius / 1.5).

![Before and after: the upgrades, caltrops, oil slick and scrap](previews/gear_before_after.jpg)

### Trees, shrubs and corn (grown, `tools/blender/r66_trees.py`)

`tree_cottonwood`, `tree_dead`, `tree_cedar` (an eastern red cedar, Oklahoma's: a narrow cone on one leader),
`bush` (a roadside shrub), `corn_patch`, `verge_grass` (a 3 m run of an Illinois
verge's grass and weeds, eight plants) and `grass_tuft` (a 2 m patch of the short grass between them, fourteen tufts
about half a metre high), Oklahoma's `prairie_grass` and `grass_tuft_prairie` (the same, of its range grasses), and
the desert's `grass_bunch_desert` (one bunch of straw-dry bunchgrass, three tufts about 0.8 m high, 12 triangles),
are grown, not built from parts: the trees' wood by space colonisation, sized by the pipe model, their foliage as
alpha-cut cards. Their leaves, twigs, bark, corn plants and grasses are the owner's photographs (29 Nov 2026,
`art/references/nature/` and the ground group's tufts): keyed off their magenta, the part-magenta edges pulled to the
plant's own colour and the image tool's pink cast taken back to straw and copper, the sprays fanned into clusters at
their real size, the barks made seamless (`tools/textures/photo_lib.py`); the cottonwood's leaves toned to a summer
cottonwood's mid green (the look test found them pale yellow-olive under the low sun), and the bush's to a
creosote's dark olive (page 8's sun lit them as mustard pompoms; [LEARNINGS G86](LEARNINGS.md)). The rules they add:

- **Parts.** `Body` is the wood (ComicToon, textured). `Leaves` are the cards (ComicFoliage: alpha cut at 0.5,
  rising to all cut within 0.6 m of the camera and along the line from the camera to the car (1.6 m either side,
  up to the car's tail; `ChaseCamera` shares the car's place as `_OLD_ViewFocus`), so the corn and tall grass the
  car drives through never hide it or fill the screen; shadows keep every leaf; and where the car has driven off the
  road, laid down flat, each plant its own way, and they stay down (`Game/Rendering/Trample.cs`: a 128 m map of the
  ground it crushed, half a metre a cell, following the car),
  both faces, light through the leaves; `ComicMaterials.For` picks it for any part named `Leaves...`, a copy of
  `Resources/Materials/ComicFoliage.mat` so a build keeps its instanced variants). The corn is all `Leaves`.
- **Levels of detail.** `Body.LOD1` and `Leaves.LOD1` hold the limbs and a third of the clusters, larger;
  `Leaves.LOD2` is three crossed cards with a picture of the whole model, rendered in Cycles through as many
  see-through cards as a ray meets (at Cycles' default of 8 they came out as black blobs; [LEARNINGS G18](LEARNINGS.md)). `SceneryView` picks by distance (the
  whole model nearer than 14 of its heights, LOD1 to 45, LOD2 beyond; models under a thousand triangles whole,
  the grass, corn and bush, skip LOD1 and stay whole to 50 heights, so the grass runs are built without one). The
  short tufts (`grass_tuft`, `grass_tuft_prairie`, `grass_bunch_desert`) have no LOD2 either: drawn only to 70 m, they stay whole to it
  ([LEARNINGS G97](LEARNINGS.md)). Nothing swaps outright: across a band 20%
  of the distance wide both versions draw and `ComicFoliage` dissolves the leaves of one into the other, pixel for
  pixel, shadows too; at its reach each plant fades out over the last fifth. The wood (`ComicToon`) changes at a
  band's middle, or stays to its far end where only the picture follows (until 30 Nov 2026 every swap was outright,
  a bush's at 15 and 52 m, and the owner saw the trees and bushes "glitching and re-rendering"). The level's own
  plants (its `Props`) are drawn with the scenery too, a knocked-down tree hidden there; a model spawned on its own
  still gets a `LODGroup` (`ModelLibrary.AddLods`).
- **The corn** (`corn_patch`) is sown as a field is: eight rows 0.76 m apart, each card a rendered run of a row,
  four or five plants 2.4 to 2.8 m tall with broad leaves (the lowest yellowed), ears and golden tassels. (One plant
  a card, about one a square metre, left it see-through until 29 Nov 2026; a field has about seven.) Its cards'
  normals lean up, each its own way, so patches side by side light alike. Its `Leaves.LOD2` adds a level card at
  2.6 m, 7 m across, with the patch rendered looking down at 55 degrees (`render_impostor(down=...)`,
  `canopy_top`): its gaps filled with the leaves' colour at 0.8 and closed, its edge the canopy's ragged outline, so
  from above a field is one canopy, not crossed cards ([LEARNINGS G50](LEARNINGS.md)).
- **Bark** is a braided network of dark furrows between long pale plates (until 29 Nov 2026, black diamonds).
- **The colour map** is `<name>_color.png` (1024 px, with alpha). Its pictures keep Blender's unpremultiplied colour
  (a second division by alpha whitened every leaf's and blade's edge until 29 Nov 2026). Its clear pixels carry the leaves' own colour,
  so mipmaps don't darken the edges, and the importer keeps each mip's alpha coverage. The bark strip is clear,
  its colour kept: only the wood reads it, and opaque it bled into the far picture beside it in the small mips, a
  pale line down each far card ([LEARNINGS G82](LEARNINGS.md); `photo_lib.finish_atlas`). The manifest names it
  (`"texture"`), and every face carries UV2 = (0, 1).
- **The far picture** (`LOD2`) is rendered flat (map times vertex colour, unshaded) with its colour left as Blender
  writes it, unpremultiplied. Until 29 Nov 2026 it was divided by alpha a second time, which turned the part-clear
  pixels white: thin grass far off stood along the verges as a white band.

### Rocks (sculpted and baked, `tools/blender/r66_rocks.py`)

`rock_granite` is an Illinois fieldstone (`art/references/rock_granite_views.png`), 1,000 triangles: a lopsided dome
with no strata, a sphere worn into a few broad flats and cut a third of the way down, so it is widest a little above
the ground and narrows steadily to a small worn top; pink and grey, lichen crusted in spots over its top, rust run down
its sides, soil a fifth of the way up to a ragged line, and black and white crystals in its bake only where the stone
is bare, half seen. It was a box with its corners rounded, the crystals speckled over its soil and lichen alike, and a
bake that missed parts of it left black holes and pale patches, until 16 Dec 2026 ([G106](LEARNINGS.md)). `rock_large` and `rock_small` are red sandstone, as `art/references/rock_large_views.png` has them. Each is sculpted
at about 160,000 vertices (a block split by 30 fracture planes cut deep and worn round where they meet, its faces
broken into cells set at tilts with an eased step between them, beds of uneven thickness with a few soft ones weathered
back as ledges, one or two joints splitting it top to bottom, fine grit), coloured
(strata with finer cross-bedding through them, a pale band and pale seams, the chips' fresh stone lighter and pinker
than the weathered faces, desert varnish over those in patches and streaks, sand in the soil's colour and spots of
rust-orange and grey-green lichen on top, soil at the foot; a fifth darker than the sheet and two-fifths of the way to a
warm grey, as the desert's ground is, for its hard sun and page 8's grade) and baked onto a game mesh of 2,400 or 900
triangles as a textured model's three maps (`_color` darkened by the sculpt's own ambient occlusion, `_normal`,
`_surface`; the texels no island uses filled with the stone's mean colour, a flat normal and full light), lit by
ComicToon as the Meshy models are. They were faceted gems of 80 and 160 triangles until 29 Nov
2026, smooth orange lumps until 15 Dec 2026 ([LEARNINGS G51 and G85](LEARNINGS.md)), and crumpled tarps with even
stripes until later that day ([G103](LEARNINGS.md)); the first picture below is of the 29 Nov sculpt. A Meshy model of
any of them would replace its sculpt.

`rock_cobble` is the desert's loose stone, laid by the hundred beside pages 7's and 8's roads (`Verges.Stones`): the
same sandstone sculpt half a metre across, 240 triangles and 256-pixel maps, its varnish darker (`varnish_k` 0.95)
and its colour duller (`dull` 0.7, seven-tenths of the way to the warm grey) than the boulders', so it lies on the dusty
brown floor as a varnished stone and not an orange bead ([LEARNINGS G100](LEARNINGS.md)). Drawn only within 100 m of
the camera (`Verges.NearReach`).

![The sheet, the large rock and the small one](previews/rocks.jpg)

![Page 8 at 470 m, the large rock before and after G103 (top two), and its four sides in Blender before and after](previews/rock_beds.jpg)

![The fieldstone's sheet, its four sides in Blender before and after G106, and pages 2 and 3 from 9 m off and page 1's drone, before and after](previews/fieldstone.jpg)

### The round hay bale (`tools/blender/r66_bale.py`)

`hay_bale` is a textured model of about 900 triangles, a bale 1.6 m across lying on its side, barrelled and squashed
where it sits. Its mesh is laid out so that every texel's place on the bale is known, and its three maps are worked
out texel by texel: straw wound round its face with twine across it, greyed on top by the weather and stained where it
sits; on its ends the rolled layers in a ragged spiral, straw sticking out; the relief of both in the normal map. It
was a smooth drum with a painted spiral until 29 Nov 2026.

![The bale in a field at golden hour, backlit](previews/hay_bale.jpg)

## Props and buildings modelled from parts

The roadside props and buildings with a reference sheet (`art/references/<name>_views.png`) are modelled from
parts in Blender, the way the kick-off project builds its streets (`tools/blender/route66_structures.py` and its
group modules `r66_motel.py`, `r66_farm.py`, `r66_props.py`; the kit code `bk_*.py` is ported from kick-off): the
gas station and its pumps, the diner and its sign, the motel wing and its sign, the garage, the billboard, the
farmhouse, barn and grain elevator, the scenic-view sign, the oil drum, the car battery and fuel can pickups, the
water tower and the windmill.

- **Real geometry.** Walls have their openings cut, with recessed windows (frames, mullions, sills) and doors
  (linings, panels, glass), trims, bands, copings, roofs (shingled and corrugated slopes, flat roofs, the diner's
  loaf roof), rails, posts, pipes, ladders, lamps and roof plant, each sized after the sheet.
- **Colour.** Every face's material puts its base colour in the vertex colours; the model's own atlas
  (`<name>_color.jpg`, named in the manifest's `"texture"`) multiplies it: weathering maps projected onto each wall
  (peeling paint, rust runs, dirt at the base, streaks under sills), wear scaled to each small part, and
  absolute-colour tiles where the vertex colour is white (glass with the room behind it, painted-metal skins, timber,
  sign faces). All faces have UV2.y = 1, so ComicToon reads that atlas; UV2.x is 0, 2 for lamps and bulbs (they
  glow) and 3 for glass.
- **Meshy first.** The motel wing, gas station, diner, garage, grain elevator, water tower, windmill, car battery and fuel
  can now come from Meshy
  models of the same sheets (see "Meshy models"); their part-built versions stay in the scripts and build again if
  the Meshy source (`art/meshy/route66/<name>.glb`) is removed. The other eight are built from parts.
- **Materials from the Meshy models.** `tools/blender/meshy_swatches.py` photographs material swatches straight off
  the Meshy structures (`art/meshy/swatches/`: the gas station's red paint, cream render and its pumps' faces, the
  motel's teal and coral, the garage's brick, the water tower's blue paint), and the part-built props paint with
  them at their real scale: the gas pump wears the station pumps' own faces, the diner and motel signs the same red,
  cream and teal, the oil drum the tower's paint in its own blue, the farmhouse chimney the garage's brick, so the
  two kinds of model sit together.
- **Manifest.** `"source"` names the sheet and `"method": "parts"`; the windmill's wheel is its own `Rotor`,
  spinning about its axle. Sizes follow the sheets' proportions at a realistic scale, and the collision footprints
  in `World.cs` follow the models.
- **Lettering.** The swatches are tiled, so they can't carry words. A sign's words are in its manifest instead, as
  `"lettering"`: each has `text`, `at` (its middle in model space, metres, just in front of the face), `size` (a
  line's height, metres) and `color`. The game sets them in the comic's lettering (Bangers) facing the way the model
  faces (`ModelLibrary.Letter`). The diner sign reads EAT in its round face and DINER on the board under it. It
  stood blank until 30 Nov 2026.

`docs/previews/route66_vs_sheets.jpg` sets each model (from Meshy or from parts) beside its sheet's front view; `docs/previews/route66.png` is
the whole kit in the game's shading.

## Meshy models

Cal, June, the Rust Saints rider, the Vance Stallion GT and Cal's later cars (the Coronet Skyliner, Stratos
R9, Volta Arc, Ridgeback Outlaw, Pioneer Wanderer, Halvorsen Titan 18 and its trailer, and two with no level
yet: the Meridian Kestrel and the Vance Thoroughbred), the Rust Saints' chopper, raider and tow rig, and the
seven infected (shambler, runner, bloater, brute, the two women: the waitress, a shambler, and the
student, a runner, and the gas station attendant, a shambler whose hit and fall clips are the shambler's), the Wrench
Giant (`roadside_giant`, a statue), seven roadside structures (the motel wing, gas station, diner, garage, grain
elevator, water tower and windmill, made in Meshy from their reference sheets), the car battery and fuel can pickups,
and the roadside wrecks (the burnt-out sedan `wreck_sedan`, `wreck_van`, a rusted van, `wreck_taxi`, an abandoned
taxi, `wreck_compact`, a rusting compact, and `wreck_vintage`, a graffiti-tagged 1940s sedan; the level kit strews
them in turn) come from Meshy. The still ones are each one textured mesh scaled to a real width,
length or height, the footing on the origin; the windmill's wheel is cut out as its `Rotor`, and the wrecks carry the
cars kit's `Front` marker. They all come from Meshy
(`art/meshy/`) and replace their scripted stand-ins. They follow the rules above, with these differences:

- **Their own texture.** The colour map is saved beside the model as `<name>_color.jpg` (2048 px;
  the rider and the infected 1024) and named in the manifest (`"texture"`). Their faces have UV2 = (0, 1): UV0 is
  Meshy's own unwrap into that map, the vertex colour is white, and ComicToon reads the map instead
  of the atlas. Parts added in Blender (lamp glow, June's sketchbook) use the atlas as usual. Paint,
  skin and cloth tints don't reach textured faces; `_TextureTint` does (a wrecked gang car darkens, the
  tow rig's weak points redden as they take damage).
- **Their normal and surface maps** (since 29 Nov 2026; owner: "make use of them for great texture"). Beside the
  colour map, at its size: `<name>_normal.jpg`, Meshy's tangent-space normal map (+Y up, as glTF writes it), and
  `<name>_surface.jpg`, its metallic-roughness map as glTF packs it (green roughness, blue metal; on a vehicle
  whose manifest says `"lenses": true`, red marks its lamps' lenses, see the lamps below). Both are data,
  imported linear. ComicToon bends a textured face's normal by the first, in the frame the map was baked in
  (MikkTSpace: the face's uv directions squared to the smooth shading normal, which on a Meshy model strays 40 to 70
  degrees from the face and which the map cancels; found from screen derivatives, so the meshes carry no tangents; a
  face whose uv doesn't change across it, as a plate closing a cut, keeps its own normal; see LEARNINGS G31), and
  lights it by the second, so seams, rivets, brick and tread show, and chrome, bare
  steel, paint, rust and rubber each shine as they should. `wreck_compact` and `wreck_vintage` came with colour only.
  The part-built buildings (stores, houses, farmhouse, barn, church, sheds, bins, silo) have a `_normal.jpg` derived
  from their own colour map (`tools/blender/derived_normal.py`, written by `r66_common.build` on every rebuild). The
  colour map's dark lines are the recesses (mortar, board edges, shingle rows, window gaps), so they shade under a
  low sun instead of reading as paint (owner, 29 Nov 2026: "Their textures are very bad").
- **Far versions of the part-built buildings** (since 15 Dec 2026). Every model of the `building` and `farm`
  categories gets a `Body.LOD2`, built by the same script with `bk_geo.FAR` on: flat walls with flush glass for the
  windows and flush boards for the doors, roofs with their tile rows but no ridge or barges, nothing thinner than
  25 cm, no small fittings. It is drawn past 50 of the model's heights (`SceneryView`, `ModelLibrary.AddLods`), the
  whole model nearer, and it uses the same maps. A far version more than half the size of the whole one is dropped.
  [LEARNINGS G59](LEARNINGS.md). A Meshy model laid down a town gets one too (`import_static(..., far=)`,
  `tools/blender/meshy_import.py`): its body welded and decimated over the same map, kept inside the body's bounds.
  Page 7's adobe house has 1,000 triangles far (3,874 whole) and its adobe wall 200 (2,094) ([LEARNINGS G63](LEARNINGS.md)).
- **Cleaned paint and redrawn stripes** (since 3 Dec 2026; owner, of the Kestrel on the phone: "The stripes on the
  car are of very low quality. Even the car look like having low quality texture"). Meshy paints each car's map at
  about 285 texels a metre, close to what the phone shows behind the car, so its flaws show: fine scratches, speckle,
  stripes with wobbling, outlined edges, and smeared filler between the map's pieces. `tools/blender/repaint.py`
  cleans the vehicles (not the wrecks) on import. It finds which point of the body each texel colours, then:
  - On the paint (the commonest colour near the configured one), dark lines such as panel gaps and dirt stay, and
    light scratches and grain drop to a quarter, in all three maps. Meshy paints each crease as a dark hairline
    with a pale one beside it, so the smooth paint under the detail is averaged only over texels close to the
    paint's colour, and light detail keeps a quarter of its brightness only, in the paint's own hue. Before that, a
    pale line ran beside every crease on the Stratos's yellow deck.
  - A second body colour (the config's `panels`, now only the Stratos's black carbon roof and engine cover) is
    cleaned the same way where the chase camera looks down on it. Its pale panel outlines were the brightest lines
    on the car seen from behind. Its tyres, grilles and lenses are not touched.
  - Light dots of a few texels on dark grey trim (the Kestrel's tail panel) are removed.
  - Stripes (the config's `stripes`, now only the Kestrel's) are measured on the body: where across it they run,
    and over which panels. They are drawn again straight and even, as flat paint with no relief, over the paint
    beside them. Faces turned to the side (the bonnet scoop's) and chrome or lenses at a stripe's end keep their
    paint.
  - The filler round every piece is rebuilt from the piece's own edge.
  - A map where the colour found covers more than a third of the map is left as Meshy painted it, because there it
    is not the paint alone. The Titan, its trailer, the Coronet, the Ridgeback, the Wanderer and the tow rig (49 to
    70%) share their colour with grey trim, chassis, dirt or rust, and cleaning it blurred those to mud. The cars
    cleaned are the Stallion, Kestrel, Thoroughbred, Stratos and Volta (15 to 21%), and the raider and the bike.

  The wheel and lamp cuts read Meshy's own colours, from before the repaint, so the cars' shapes don't change.
- **Lamps from their own lenses** (since 4 Dec 2026; owner, 3 Dec 2026: "the raider's, tow rig's and bike's
  headlamps and the tow rig's tail lamps are still drawn as flat lamps"). A lamp glows texel by texel, with its own
  lens's outline, segments and detail. The import marks each lens texel in the surface map's red channel, which
  glTF leaves unused, and sets `"lenses": true` in the manifest. ComicToon reads that red only on such models
  (`_LensesOn`), since Meshy's own maps carry red near 1 and the upgrades' carry 0. A marked texel shows the lens's
  colour deepened as a lit lens is (see the parts table: up to 1.6 times its map), and the alpha it writes marks
  it for bloom. `Light.Head` and `Light.Tail` are then empties at the lamps' middle (`meshy_import.lamps`,
  `lamp_mask`).
  - **Measured on every car at once:** `tools/review/lens_glow.py` glows every vehicle's lens texels as ComicToon
    does and prints, for its tail and head lamps, the mean glow, how saturated it is, how much is over the top and
    how much of a tail glows pale. Run it before sending any change to the lens colour to Unity (12 Dec 2026: no
    tail glows pale; the Coronet's and Kestrel's are the darkest reds).
  - **Why texels and not faces:** Meshy's big triangles don't follow a lens's painted outline. Lighting whole faces
    lit dark wedges across the raider's lenses, the tow rig's rusty and cream bezels, half of the bike's lens and
    only the middle of the Stratos's LED strip (Unity check, 3 Dec 2026).
  - **Where:** the body's, hood's and bumper's texels facing out, within 35 cm of the vehicle's end or at the
    lamp's own surface, found by casting at it from outside. Lamps set back behind something standing out further
    are found this way: the raider's behind its spiked plough, the tow rig's heads behind its plough and its tails
    inside its boom, the chopper's behind its front tyre, the grader's on its cab roof. Or else the first thing seen
    looking straight at the lamp from that end: the Stratos's LED strips wrap 43 cm back round its nose's corners,
    and their outer tips stayed dark until 4 Dec 2026.
  - **The box:** each lamp's box comes from the config's `head` (round lamps), `head_bars` and `tail`, measured on
    the model. A lens grows from the texels in its box to those joined to them, up to half as far again round it,
    so a lens painted past its box is lit whole (the Titan's tail lamps) and a fleck of lens colour on a bezel, not
    joined to the lens, is not. A bar that slants is measured as several lengths: the Stratos's LED strips drop
    7.5 cm over 50 cm, and one box cut their inner ends off (until 4 Dec 2026). The headlights hang at the middle of
    the first bar's lengths (`Attach.Headlight.L` and `.R`). A round lamp grows from the middle three
    quarters of its circle out to the circle and no further. Grown past it, the raider's lenses ran out over the
    pale bezels framing them.
  - **Colour:** a headlamp's lens is bright and white, chrome or a warm halogen, not coloured paint (the Stratos's
    yellow paint over its LED strip lit until 3 Dec 2026). A config's `lens_bright` raises how bright (0.45 by
    default): the Titan 18's lenses are white (0.8 and up) and the chrome frames round them cream, and the frames
    glowed with them until 4 Dec 2026. A tail lamp's is red, strong and of a red's hue, so rust
    and orange paint stay unlit. No lens is the body's own paint as the repaint measured it: the Volta's white
    paint is as white as a lens, and the Stallion's dark red as its tail lamps' edges, and both lit with them
    until 4 Dec 2026.
  - **The mask** loses lone texels and pinholes and is grown two texels into the map's gaps between pieces, so a
    lens cut by a seam doesn't fade to a dark line. The normal and surface maps are written at full colour
    resolution (JPEG 4:4:4), so the mask in red doesn't bleed into roughness and metal.
  - Every vehicle with lamps is done this way: the Stallion, Kestrel, Thoroughbred, Coronet, Stratos, Volta,
    Ridgeback, Wanderer, Titan 18 and its trailer, the grader, and the Rust Saints' raider, tow rig and chopper. A
    kind of lamp where fewer than 40 texels show in a box, or a model with no surface map, still gets the old flat
    lamp: discs and strips laid on the lamps (`glow`), as the mesh `Light.Head` or `Light.Tail`.
- **Real-world sizes.** Each vehicle is scaled to its real counterpart's length, and its catalog size
  (`VehicleSpec` width, length, height and wheelbase) matches the model: the Stratos 4.78 m, the
  Volta 4.26 m, the Kestrel 4.72 m, the Stallion 4.7 m, the Thoroughbred 4.75 m, the Coronet 5.3 m,
  the Ridgeback 5.0 m (lifted, 2.3 m tall), the raider 5.4 m, the chopper 2.5 m, the Wanderer RV 7.4 m
  (3.1 m tall), the Titan 18 8.6 m (4.1 m to its stacks) and its trailer 13 m (4.2 m tall). The Rust
  Saints' tow rig stays 8.5 m, the size its boss fight is tuned to.
- **Smooth shading**, with edges sharper than 40 degrees (60 on people) kept hard.
- **Budgets.** The car is about 18,000 triangles (Meshy's 29,554 decimated to 16,000, plus the
  damage swaps and lamps); the later cars 13,000 to 15,000 (the Volta 5,400, the trailer 3,200, its map at
  1024); the chopper and the raider about 8,000, the tow rig about 12,500 (the chopper's colour map at 1024); Cal 10,000, June and the rider about 5,500; the infected 3,500 (the
  bloater 4,000, the brute 4,500), since dozens share the screen.
- **Cars** have every node in the table above except `Windshield` and `Windshield.Cracked` (the
  glass and its grille are in the texture). The hood, doors and front end are cut out of the body,
  and their `.Damaged` twins are the same faces dented by smooth noise. The chopper has two wheels
  (`Wheel.FL`, `Wheel.RL`); its fuel tank is its `Hood`, its crash bars its `Bumper.F` and its engine
  covers its doors. The tow rig has four wheels, not six, and its crane (`Hook`, pivoting at the
  boom's foot), fuel tanks (`WeakPoint.TankL`, `WeakPoint.TankR`) and winch drum (`WeakPoint.Winch`)
  are cut out of the body. The grader has six wheels (`Wheel.RL2`, `Wheel.RR2` the rearmost) and its blade
  and ripper cut out (`Blade`, `Ripper`); its weathered yellow is left as Meshy painted it. A part that grows out of
  the body is cut off at a level (`level_cut`): the blade's circle is cut straight across at the drawbar's narrowest
  section, not by face middles, which left its walls under the drawbar as dark shards when the blade swung out
  (Unity check, 3 Dec 2026). Meshy's walls are open sheets, so each side of the cut is closed with one flat plate over
  the cut's outline (`close_level`). The blade's plate, which shows when the blade slides out, is laid over the
  cleanest square of the yellow top of the frame beam above it (`top_block`), so it wears the same painted steel;
  until 4 Dec 2026 it sat on one dark texel of the walls' shade and read as a hole in page 5's dusk. The body's
  plate, facing down under the drawbar, keeps that one texel, where the normal map doesn't bend it (it drew as a
  dark striped panel until 4 Dec 2026). The Titan 18 has three axles (`Wheel.RL2`, `Wheel.RR2` the rearmost) and its
  fifth wheel as `Attach.Hitch`; the trailer has its two rear axles, its kingpin as `Attach.Hitch` and no
  hood, doors or headlights. Long vehicles (the Titan, the RV, the trailer) have their origin midway along
  their length rather than between the axles. The Coronet was built open, so it has no `Roof` to fold.
  A wheel can't always come away whole (a fender over its top, a swing arm
  across its front); what stays behind is round, so it doesn't show while the wheel turns.
  A car's wheel is cut at its tyre's circle, less the fender's lip hugging it (painted, or facing in at the tyre),
  and with the tread Meshy built past that circle (dark rubber joined to it and facing out): since 3 Dec 2026 a grey
  tread that faces out is the tyre's however light it is. Before, a test for dark rubber alone left the Thoroughbred's
  lighter tread on the body, as still shards, with holes in the turning tyre (seen in Unity as jagged black pieces
  under its corners); the RV, the Titan, the Volta and the trailer had the same holes, fewer. The arch's dark roof,
  facing in at the tyre, stays with the body: taken with the wheel it turned down to the road as a black flap.
  Where Meshy built no tread at all (under a fender it made only what showed: the Coronet's and the Stratos's front
  tyres were a U, open over the top), the cut wheel gets a band of rubber in the tyre's own tone over the gap, at
  the tread's radius and only across the tread, so no hole turns into view as the wheel spins.
  Since 14 Dec 2026 (owner: "Still the back tyres of Buick ... are bad. Also the enemy cars tyres are also too bad.
  Fix them for all the vehicles"):
  - What the cut takes at the tyre's edge beyond the tyre's own width (a fender's lower lip, bits of chassis) goes
    back to the body (`give_back`). Turning with the wheel, it drew as a dark arc under the Coronet's tyres; the
    Stallion's took up to 29 such faces a wheel.
  - A wheel Meshy made less than half of (the Coronet's rears, a wedge behind the skirts with no hub) is its front
    wheel on the same side, scaled to its tyre and squeezed to the width it was cut at, so it stays inside the skirt
    (`wheel_from`).
  - Where Meshy's tyres are too coarse or too open to true (the raider, the chopper, the RV and the trailer: 11 to
    37-sided, open over the top, with liner flaps), Meshy's rim stays and the tyre is built round it at the tread's
    measured width: sidewalls, rounded shoulders and a flat tread, in the rubber's tone (`build_tyre`, the car's
    `"tyres": "built"`). Wider than 36 cm it is a pair of duals.
- **Characters are skinned humanoids**, not puppets: one mesh, `Body`, on an armature with Meshy's
  Unity humanoid bone names (`Hips`, `Spine`, `Chest`, `Neck`, `Head`, `LeftUpperArm`,
  `LeftLowerArm`, `LeftHand`, `LeftUpperLeg`, `LeftLowerLeg`, `LeftFoot`, `LeftToes`, and the `Right` ones; the toe
  joint is the ball of the foot, which a bike's rider rests on its peg).
  Rest pose is Meshy's relaxed A-pose, facing -Y, feet on the ground. The game turns the bones with
  the same poses it gives the puppets (`CharacterPuppet`). Unity imports every character with a legacy rig
  (`OneLastDriveImport`), so the skin follows those bones; with no rig, Cal, June and the rider came in as
  rigid meshes standing in their rest pose, and seated in the car their legs hung through its floor (found
  30 Nov 2026, when the side-on camera looked under the car). June's `Prop.Sketchbook` rides on her
  `RightHand` bone. Their manifests list the main joints under `nodes` and add `"skinned": true`
  and `"arm_clear"`: how far out from straight down, in degrees, the game hangs the upper arms so
  the hands clear the body (7; the bloater 30, the brute 36). One holding something modelled into its hand adds
  `"holds"`, the hand (`"right"` for the attendant's fuel nozzle): the game keeps that arm low, so the hose isn't
  stretched across the frame. Heights: Cal and the rider 1.80, June
  1.40, the shambler, runner and bloater 1.75, the waitress 1.68, the student 1.65, the brute 2.60.
- **The infected carry clips** from their `*_animations.fbx`: `WalkSlow` (Walk_Slowly_and_Look_Around),
  `Walk`, `Run`, `Hit` (Hit_Reaction_to_Waist or Hit_Reaction_1, turned to face forward), `Thrown`
  (Shot_and_Blown_Back) and `Fall` (Shot_in_the_Back_and_Fall), both pinned in place since the game
  moves the body, and `Attack` (Zombie_Scream; baked, but the game poses the blows at the car in code instead, [ZOMBIES.md](ZOMBIES.md)). Each goes out as an FBX take, `Armature|<clip>`, keyed
  15 times a second; Unity imports them as legacy animation and `CharacterPuppet` plays them by name,
  every frame. The manifest lists them with their length in seconds (`"clips"`) and adds
  `"clip_source"`. Two are trimmed at the bake (`ZOMBIE_CLIPS` in `meshy_import.py`): `WalkSlow` keeps only
  its stepping (Meshy's stands still for its first 2.2 s and last second, and a shambler sliding along in
  that stretch looked stuck), cut where the pose comes round so it loops clean, and `Thrown` starts at the
  blow (Meshy's walks backwards for 0.65 s first, so a thrown body flew up standing).
- Every one adds `"source"`, the file in `art/meshy/` it came from.

## Manifests

All positions and sizes in manifests are in **Unity space** (x right, y up,
z forward), metres. Convert from Blender with `(x, y, z)_unity = (-bx, bz, -by)`.

Per model (`<name>.json`):

```json
{
  "name": "vance_stallion_gt",
  "kit": "cars",
  "display_name": "Vance Stallion GT",
  "size": [1.9, 1.3, 4.7],
  "nodes": { "Attach.Ram": [0.0, 0.55, 2.35], "Front": [0.0, 0.6, 2.36] },
  "triangles": 5120,

  "brand": "Vance Motor Co.",
  "paint": "#8C1C13",
  "wheel_radius": 0.36,
  "wheelbase": 2.8,
  "track": 1.6
}
```

`size` is the bounding box (width, height, length). `nodes` lists the origin of
every named node. The last block is for cars only. Every vehicle also has a `"deck"`: the top of its
body every `step` (0.1) metres from `z0` forward, the first surface met looking straight down, along
the centre line (`mid`) and at `side_x` either side (`side`, the lower of the two). The infected that
get on lie along it and hang off its sides (`EntityViews.RiderPose`). The game can't measure a model
itself, since meshes import unreadable. `kit_lib.deck_profile` writes it on export, and
`tools/blender/car_decks.py` adds it to a car exported before it existed. Every vehicle with front and rear wheels
also has a `"fit"`: the size (width, height, length) the door armour (`armor`), each side's window bars (`cage`: the
two frames' distance apart, their height up the glass and their length) and the windscreen guard (`windshield`) take
on it (zeros where there is nothing for it to go on: no side glass to bar on an open car, the chopper or a box-sided RV
or truck, whose glass doesn't roll in; no guard on the chopper or the RV, whose windscreen is under its bunk), and how far the side glass leans in (`cage_lean`, degrees), all measured
off the body by `kit_lib.upgrade_fit` with its `Attach.*` points. Characters add `"height"` (and the Meshy ones
`"skinned"`, `"arm_clear"`, `"texture"` and `"source"`).
Props add `"footprint": [width, length]` for collision.

Per kit (`<kit>_kit.json`): `{ "kit": "route66", "models": [ { "name": ..., "size": ..., "footprint": ... } ] }`.
