# Blender asset pipeline

Every One Last Drive model is built by a Python script in this folder and
exported by `kit_lib.export_model`. Nothing is modelled by hand, so any asset
can be rebuilt or restyled in one run. The rules the exports follow (and the
Unity code relies on) are in [`docs/ASSET_CONTRACT.md`](../../docs/ASSET_CONTRACT.md).

## Setup

Blender **5.2.3 LTS** runs headless as the `bpy` Python module (Python 3.13):

```sh
python3.13 -m venv .venv-blender
.venv-blender/bin/pip install bpy==5.2.3 pillow
```

`numpy` comes with `bpy`. Pillow is only needed for the preview sheets.

## Commands

Run from the repository root with that Python:

```sh
python tools/blender/build_all.py                    # atlas + every model + manifests (~5 s)
python tools/blender/build_all.py --kit cars         # one kit
python tools/blender/build_all.py --kit route66 --only diner garage
python tools/blender/verify_exports.py               # re-import every FBX and check the contract
python tools/blender/render_previews.py              # docs/previews/<kit>.png (~2 min, Cycles CPU)
python tools/blender/render_previews.py --kit cars --damaged   # cars with damage swaps shown
python tools/blender/atlas.py                        # just the shared atlas
```

`--only` skips writing the kit manifest, so finish with a full kit build.

## Files

| File | What it builds |
| --- | --- |
| `kit_lib.py` | `MeshBuilder` (boxes, bevelled boxes, beams, cylinders, spheres, lathes, side-profile extrusions, prisms, height-field slabs, stroke-font text), export, manifests, the shared palette |
| `atlas.py` | `Assets/OneLastDrive/Resources/Atlases/shared_atlas.png` (8 x 8 cells of greyscale detail) |
| `cars.py` | 8 brand vehicles, the Halvorsen trailer, Rust Saints raider + chopper, the boss tow rig, a burnt-out wreck |
| `characters.py` | Cal, June, shambler, runner, bloater, brute, Rust Saints rider (segmented puppets; each is a stand-in once its Meshy model exists, which all of them now do) |
| `meshy_import.py` | Fits the Meshy models in `art/meshy/` to the contract and replaces the scripted stand-ins in `build_all.py`: cars turned, scaled, the Meshy tyres cut away and modelled wheels put at their hubs (`wheels.py`), damage swaps and lamp glow added; the Rust Saints' chopper, raider and tow rig (crane, fuel tanks and winch cut out as their own parts) and the other vehicles (the Titan 18's third axle and hitch, the trailer's kingpin); characters (Cal, June, the rider, the six infected) scaled to height, decimated to budget and kept skinned; the infected also get their Meshy clips baked in as takes. Still textured models (the Wrench Giant; the motel wing, gas station, diner, garage, grain elevator, water tower, windmill, battery and fuel can, which replace their part-built versions; the van and taxi wrecks) are scaled to a real width, length or height with their footing on the origin; the windmill's wheel is cut out as its `Rotor`. An infected whose animation file lacks a clip borrows it from another's (the attendant's hit and fall are the shambler's). Each keeps its own texture (`<name>_color.jpg`) |
| `wheels.py` | The modelled wheels for the Meshy vehicles (owner, 2 Dec 2026: the cut Meshy tyres were ragged and blurred). A round tyre with a bulging sidewall and a tread of staggered blocks between two grooves (proud lugs on a mud tyre; a whitewall on the Coronet), and a rim after the one Meshy painted on each car: five-slot mag, five-spoke mag, whitewall with a chrome hubcap, ten-spoke alloy, aero disc, beadlock, deep-dish truck steel or plain steel. Sized to each Meshy tyre's own circle (`true_tyre` in `meshy_import.py`). `well` closes the arch the cut leaves open with a dark liner cast to fit inside it |
| `route66_structures.py` | The gas station and pump, the diner and its sign, and (from `r66_motel.py`, `r66_farm.py`, `r66_props.py`) the motel wing and sign, garage, billboard, farmhouse, barn, grain elevator, scenic-view sign, oil drum, battery and fuel can pickups, water tower and windmill, modelled from parts after their reference sheets with a weathered atlas each; they replace the `route66_kit.py` stand-ins (the motel wing, gas station, diner, garage, grain elevator, water tower and windmill only while there is no Meshy model of them in `art/meshy/route66/`) |
| `meshy_swatches.py` | Material swatches photographed off the Meshy structures (ray cast square onto each model, its colour map sampled where they land) into `art/meshy/swatches/`, made to tile; `--elevations <dir>` writes each model's flat elevations to pick them from |
| `r66_common.py` | Their shared materials, weathering painters (painted metal, timber, wall maps), UV helpers and the build driver |
| `bk_geo.py`, `bk_parts.py`, `bk_bits.py`, `bk_atlas.py`, `bk_signs.py` | The kick-off buildings kit, ported: mesh pieces with a material per face, walls with openings, windows, doors, roofs, gutters and fixtures, the atlas layout and its weathering maps |
| `meshy_fbx_to_glb.py` | Converts a textured Meshy FBX to the GLB the prompt sheets ask for, textures inside |
| `route66_kit.py` | 35 props: motel, diner, gas station, garage, signs, farm, landmarks, trees, rocks, barriers, pickups, hazards |
| `upgrades_kit.py` | 13 bolt-on parts for the Ram, Armor, Engine and Gear trees |
| `build_all.py` | Runs everything and prints a size/triangle table |
| `verify_exports.py` | Contract checks on the exported FBX files |
| `render_previews.py` | Contact sheets in `docs/previews/` (re-imports the FBX, so they show what Unity gets) |

Outputs land in `Assets/OneLastDrive/Resources/Models/<kit>/` as `<name>.fbx`,
`<name>.json` and `<kit>_kit.json`.

## How a model is made

```python
@model("route66")                       # registers build_<name> for its kit
def build_oil_drum():
    b = MeshBuilder()                   # Blender coords: front is -Y, left is +X, up is +Z
    b.cylinder((0, 0, 0.45), 0.3, 0.9, "z", 12, color=PAL["steel_blue"], cell="rust")
    b.to_object("Body")                 # one Blender object per named node
    return K.export_model("oil_drum", "route66", display_name="Oil Drum",
                          extra={"category": "prop", "solid": True})
```

Every face carries:

- `color`: sRGB vertex colour (hex string or tuple), written to the `Col` attribute;
- `part`: written to UV2.x (`PART_BASE` 0, `PART_PAINT` 1, `PART_EMISSIVE` 2,
  `PART_GLASS` 3, `PART_SKIN` 4, `PART_CLOTH` 5);
- `cell`: the atlas cell UV0 maps into (`"flat"`, `"rust"`, `"brick"`, ...);
- `smooth`: smooth or flat shading.

To add a model: write a `build_<name>` function in the right kit file, decorate
it with `@model(KIT)`, name the meshes and empties exactly as the contract says,
then run `build_all.py --kit <kit>` and `verify_exports.py --kit <kit>`, and
look at the preview sheet.

Cars come out of `cars.build_car(cfg)`: you draw the side profile of the lower
body (with `outline(...)`, which cuts the wheel arches) and of the cabin, give
rectangles for the hood, doors, windshield, bumper and lights, and it builds
every node in the contract, including the dented `*.Damaged` and
`Windshield.Cracked` swaps and all `Attach.*` empties.

## Notes for the Unity side

- **Swap meshes are all present and active.** `Hood.Damaged`, `Door.*.Damaged`,
  `Bumper.F.Damaged` and `Windshield.Cracked` sit in the same place as their
  intact twins; the game must disable whichever it is not showing. The same
  goes for the Coronet's `Roof`.
- **Crack lines** on `Windshield.Cracked` are part 0 (plain white) so the glass
  shader doesn't tint them; the glass behind them is part 3.
- **Extra wheels.** Multi-axle vehicles (`halvorsen_titan18`,
  `rust_saints_towrig`, `halvorsen_trailer`) add `Wheel.RL2` / `Wheel.RR2`,
  listed in the manifest's `extra_wheels`; spin them like `Wheel.RL/RR`.
  `wheelbase` is measured to the middle of the rear axle group.
- **Bike.** `rust_saints_bike` has two wheels, `Wheel.FL` (front) and `Wheel.RL`
  (rear), and `"wheels": 2`. Its swap meshes map onto bike parts: `Hood` is the
  fuel tank, `Windshield` the fairing screen, `Door.L/R` the saddlebags and
  `Bumper.F` the front fender with crash bar.
- **Boss.** `rust_saints_towrig` adds `Hook` (origin at the boom pivot; swing it
  about local X), `WeakPoint.TankL`, `WeakPoint.TankR` and `WeakPoint.Winch`
  (origins at their centres), listed under `weak_points` in the manifest.
- **Trailer.** `halvorsen_trailer` has `"kind": "trailer"` and an
  `Attach.Hitch` (kingpin) that meets the tractor's `Attach.Hitch` (fifth wheel).
- **Tints.** Cars list their default `paint`. Characters list `skin` and
  `cloth` tints: white for Cal, June and the gang rider (their real colours are
  in the vertex colours), sick green `#8FA876` skin for zombies, whose clothes
  are pale so a random `_ClothColor` gives variety.
- **Manifest extras.** Props carry `category` and `solid` (false for things you
  drive through: corn, bushes, fences, pickups, the oil slick, caltrops); pickups
  carry `pickup` (`fuel`, `scrap`, `part_battery`). Upgrades carry `attach` and
  `tree`. Characters carry `kind` (`human`, `zombie`, `gang`) and `height`.
- **Single-mesh models** (most props and upgrades) export one object named
  `Body`; Unity collapses a lone child into the prefab root, so look renderers up
  with `GetComponentsInChildren<Renderer>()` rather than by path.
- Recommended FBX import settings: Materials = None (the game applies
  `OneLastDrive/ComicToon`), Normals = Import, Generate Lightmap UVs off (UV2 is
  the part index), Read/Write off, Animation off.
- FBX files embed a creation timestamp, so rebuilds are not byte-identical even
  when nothing changed.
