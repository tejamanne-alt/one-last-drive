# One Last Drive

A story-driven vehicular action game: one driver, one stubborn kid, 2,400 miles of zombie-overrun
Route 66, and the only cure for humanity riding in the passenger seat. Every threat is met behind
the wheel. Built in **Unity 6** with every model made by script in **Blender**.

The design is in [docs/GDD.md](docs/GDD.md). The game's plan, approved by the owner on 30 Nov 2026, is
[docs/NINE_LEVELS.md](docs/NINE_LEVELS.md): nine pages of June's sketchbook, one per colour-script frame, on a 48-hour
clock from Chicago to the Santa Monica pier. It's being built a page at a time. This repo holds the **vertical slice**
the GDD asks for: two contrasting levels (now four: two of them side-on), one vehicle switch with a Salvage Check, and
the first pass at the living-comic-book look. Three of the four become pages 2, 5 and 6, and Springfield's gang and
barricade move to page 3.

## What's in the slice

| | |
| --- | --- |
| **The car** | Cal's Vance Stallion GT: a classic late-60s muscle coupe (fictional brand) in plain sun-faded cherry red, armoured by hand with welded window grilles on all four sides and a bare roof, with his tent, duffel bag and two diesel cans in the trunk. Fast and hard-ramming, thirsty on fuel. |
| **Level 3, Springfield** (the old plan's level, kept, not played) | Cornfield outskirts full of shamblers, a dead truck stop detour, the Rust Saints' first attacks, their barricade, a brute, a bloater, and the boss: Saint Christopher's tow-truck war-rig. Its Rust Saints and roadblock now hold page 3's toll. |
| **The safe stop** | Repair the five parts with scrap, buy upgrades from the four trees (Ram, Armor, Engine, Gear), buy fuel and parts, and walk the salvage lot: pop the hood on a Coronet Skyliner, a Stratos R9 and a Ridgeback. |
| **Page 6, Lights off: the caprock** (night) | Roof down in the Coronet, found in a barn near Adrian, Texas. No fail state, minimal HUD. Switch the headlights off and the sky fills with stars, and June names the constellations one by one. Photograph the landmarks, let June pick the radio station, and pull over at the overlook on the caprock's edge, where Cal teaches her to change gear and then sleeps an hour while she keeps watch. Then the switchbacks down, and into the colour script's night frame, driven dark ([docs/PAGES.md](docs/PAGES.md#page-6-lights-off)). |
| **Page 1, The long way out: Chicago** (Friday sunset) | Every road west is jammed, so Cal goes east over the Skyway: from a running start on the South Side, through four lanes of abandoned cars facing you, round a jackknifed truck on the ramp under the survivors' painted "HANDBRAKE", and up over the Calumet on the high bridge into the colour script's first frame, the city burning on the skyline ([docs/PAGES.md](docs/PAGES.md#page-1-the-long-way-out)). |
| **Page 3, The road eats itself: the Chain of Rocks** (Saturday morning, rain) | Calm across the floodplain on a wet road, then the Rust Saints' toll: ram the weak bus. Onto the old truss bridge over the Mississippi, and it falls in behind you span by span, at a steady pace. Dawdle and you go down with it. The bend in the middle is a drift on a wet deck, and the last span drops away behind the rear wheels as the panel freezes ([docs/PAGES.md](docs/PAGES.md#page-3-the-road-eats-itself)). |
| **Page 4, Lightning sight: the turnpike** (Saturday's storm) | In the storm chasers' Kestrel. The supercell turns the afternoon to night: the headlights reach 40 m, and the bends ahead show only when lightning lights the plain, June counting the seconds to the thunder. Then the tornado crosses the road ahead, and again behind its debris; a drone looks straight down. The storm passes into the colour script's fourth frame, its fork of lightning on the right ([docs/PAGES.md](docs/PAGES.md#page-4-lightning-sight)). |
| **Page 2, Silence: Pontiac** (side-on, Saturday dawn) | The first page built to the nine-page plan ([docs/NINE_LEVELS.md](docs/NINE_LEVELS.md)): the dead in the diner's car park and a nearly dry tank to fill at its pump, the corn road, switchbacks down to the Vermilion, and back past the diner into the colour script's Illinois frame. June won't say a word: the HUD is cut to the fuel needle, clean drifts make her look up, three in a row and she draws in the corner. Ends in its panel and three ticks ([docs/PAGES.md](docs/PAGES.md)). |
| **Page 7, Hunted: Old Town Albuquerque** (Sunday before dawn) | The Syndicate's searchlights sweep the adobe lanes: lights off, stop in a wall's shadow and let the beam pass; caught, their trucks come. A forced stop in a locked garage off the plaza: Cal sleeps two hours, Kessler's radio goes quiet for good, June's tape says 15. Out in the Stratos R9 as the sky goes pink, into the colour script's seventh frame ([docs/PAGES.md](docs/PAGES.md#page-7-hunted)). |
| **Page 8, The watch: Black Canyon** (Sunday late morning) | In the Stratos down off the plateau on I-17, against the clock: June reads Cal's watch aloud at every checkpoint, ahead or behind (a slow run never fails on time). Bishop's Prelate comes up the grade behind, fast downhill and clumsy over the crests. At noon he draws level with his offer, and the pedal is the answer. His ram puts the Stratos into the barrier, and it limps on through the saguaros into the colour script's eighth frame ([docs/PAGES.md](docs/PAGES.md#page-8-the-watch)). |
| **Page 9, Hand-off: the pier** (Sunday sunset) | The last car, a Vance Thoroughbred, from a dead dealership in San Bernardino: a hundred kilometres and a hundred minutes to sunset. The last chase across Los Angeles with Bishop in the mirror, his last ram, and his Prelate rolling on the last drift. Then the quiet boulevard to the sea, and June takes the wheel: the car goes the way a ten-year-old steers, gently, never in a hurry, down onto the pier as the sun touches the water, into the colour script's last frame ([docs/PAGES.md](docs/PAGES.md#page-9-hand-off)). |
| **The spread** | The level select is the colour script: each page a pencil sketch of its frame until you've driven it to its end, then coloured by its best ticks. It's the save file and the trophy case too ([docs/PAGES.md](docs/PAGES.md#the-spread)). |
| **Page 5, Tail-whip: Shamrock** (side-on, Saturday last light) | In the storm chasers' Kestrel. No steering, so the tail is the weapon: DRIFT beside a Dust King's bike or buggy and the tail swings across into it. The shut filling station of the colour script's Texas frame is a fuel stop under siege: hold DRIFT and circle the pumps while June fills the tank. Then the Dust Kings' road grader, brought down by three tail-whips into its back wheels, and back past the station into the frame ([docs/PAGES.md](docs/PAGES.md#page-5-tail-whip)). |

Systems: arcade driving with drift, boost and jumps; Rush meter; the five-part damage model that
shows on the car and changes handling; fuel as the clock; detours; zombie types (shambler, runner,
bloater, brute, faster at night and slowed by headlights); gang AI with side-swipes, rams and PIT
maneuvers; oil, caltrops, smoke and the harpoon; a boss with weak points; the hidden Bond meter and
June's unlocks (ambush calls, fuel spotting, quick-fix, flares); dialogue with timed choices that
never stop the car; checkpoints that keep your damage; vehicle switching with chassis-family
upgrade carry-over; save and continue.

## Open it

1. Install **Unity 6.3 LTS** (6000.3.28f1, the version in `ProjectSettings/ProjectVersion.txt`) with the iOS, Android, Mac and/or Windows build
   support you want.
2. Unity Hub, **Add project from disk**, choose this folder. The first import takes a few minutes
   (69 models, fonts, shaders).
3. The project sets itself up on open: it installs the **Input System** package (listed in
   `Packages/manifest.json`), puts `Assets/OneLastDrive/Scenes/Boot.unity` first in the build scene
   list, opens it, and the first time applies the player settings (menu **One Last Drive > Set Up
   Project** runs that again).
4. Press **Play** in the Boot scene (any scene works). The game builds its whole world at runtime,
   so the scene is empty on purpose and the Game view says "No cameras rendering" until you press Play.
5. Commit the `.meta` files Unity generates on first import.

Identity and signing: package name / bundle identifier `com.astradite.onelastdrive` on Android,
iOS, Mac and Windows, company Astradite, product One Last Drive, and iOS **automatic signing** with
Apple team `JYC5MKYDS7`. The game is **landscape only**, either way round, so a phone opens it in
landscape even with its rotation lock on portrait (iPad: full screen, so the same holds). These are
enforced: the editor re-applies them on every load and before every build, and writes them into the
generated Xcode project, Info.plist included (so a Build Profile override or an Xcode project built
with "Append" can't lose them); the game also holds landscape at boot. Change them in
`Assets/OneLastDrive/Scripts/Editor/ProjectSetup.cs`. Version 0.1.0 and the other player defaults
are applied once per checkout (bump `SetupVersion` there to re-apply).

Builds: **One Last Drive > Build > Windows / macOS / Android / iOS**, or in batch mode
`-executeMethod OneLastDrive.EditorTools.Builds.All`.

## Controls

| Action | Keyboard | Gamepad | Phone |
| --- | --- | --- | --- |
| Drive / brake, reverse | W / S | RT / LT | GAS / BRAKE |
| Steer | A / D | left stick | arrows or tilt (Settings) |
| Boost (uses Rush) | Shift | A | BOOST |
| Handbrake drift | Space | B | DRIFT |
| Drop gear / next gear | E / Q | X / Y | GEAR |
| June: quick-fix / flare | F / R | LB / RB | FIX / FLARE |
| Photo (leisure) | C | Back | PHOTO |
| Radio, hold to let June pick | T | | RADIO |
| Answer June | 1 / 2 / 3 | | tap a choice |
| Pause | Esc | Start | II |

On side-on levels (2 and 9) the car steers itself: the same controls without steering, and on a phone DRIFT moves
under the left thumb.

Input goes through the Input System package (keyboard, any gamepad, touch, tilt, and the clicks and
taps on the game's own buttons). The editor setup sets **Active Input Handling** to "Input System
Package (New)" whenever the package is installed and offers to restart Unity once to apply it. If
the package is missing, the game falls back to the old Input Manager and the axes in
`ProjectSettings/InputManager.asset`.

## How it's built

- **Simulation in pure C#** (`Assets/OneLastDrive/Scripts/Core`, no UnityEngine): track, car
  physics, collisions, zombies, gangs, the boss, damage, economy, dialogue, levels. Deterministic
  at a fixed 60 Hz.
- **Unity view layer** (`Scripts/Game`): streamed world, cars, puppets animated on twos, chase
  camera, comic HUD, cutscenes, safe stop, procedural audio, comic rendering.
- **Blender pipeline** (`tools/blender`): every model is a script; `build_all.py` rebuilds all
  69 models, manifests and the shared atlas. See [docs/ASSET_CONTRACT.md](docs/ASSET_CONTRACT.md)
  and the preview sheets in `docs/previews/`. To replace a model with one made in Meshy from an
  AI-generated image, see [docs/MESHY_PROMPTS.md](docs/MESHY_PROMPTS.md); the front, side and back
  view prompts for every asset are in [docs/art/prompt-sheet-3d.md](docs/art/prompt-sheet-3d.md)
  (ChatGPT) and [docs/art/prompt-sheet-3d-gemini.md](docs/art/prompt-sheet-3d-gemini.md) (Gemini).

Before changing anything, read [docs/LEARNINGS.md](docs/LEARNINGS.md): every mistake made so far, why it happened, the fix and the rule it taught.

More in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/WORLD.md](docs/WORLD.md) (the land, scenery and towns off the road),
[docs/RENDERING.md](docs/RENDERING.md),
[docs/AUDIO.md](docs/AUDIO.md), [docs/VERTICAL_SLICE.md](docs/VERTICAL_SLICE.md), [docs/SIDE_ON.md](docs/SIDE_ON.md) (the side-on, 2.5D levels), [docs/ZOMBIES.md](docs/ZOMBIES.md) (how the dead get at the car and what hitting them costs) [docs/NINE_LEVELS.md](docs/NINE_LEVELS.md) (the game in nine pages: the plan being built), [docs/PAGES.md](docs/PAGES.md) (how every page ends in its panel, and its ticks), [docs/STORY.md](docs/STORY.md) (the comic pages before and after every page, all voiced), [docs/MODELS_NEEDED.md](docs/MODELS_NEEDED.md) (the models the pages need, and what stands in for them) and [docs/LEVEL_SHEET.md](docs/LEVEL_SHEET.md) (the places, light and camera words the pages build on).

## Checks that run without Unity

```bash
dotnet test sim/OneLastDrive.Sim.Tests          # unit tests + robot playthroughs of both levels
sim/fetch_unity_refs.sh                         # Unity reference assemblies from NuGet
dotnet build sim/UnityCompileCheck/Game         # runtime scripts compile against UnityEngine
dotnet build sim/UnityCompileCheck/Editor       # editor scripts compile against UnityEditor
python tools/blender/build_all.py               # rebuild models (needs pip install bpy==5.2.3)
python tools/blender/verify_exports.py          # re-import every FBX and check the contract
python3 tools/shaders/check_unity_shaders.py   # every shader's passes against Unity stand-ins (needs glslang)
bash tools/shaders/check_ground.sh             # the ground, road, light and print includes on their own
python3 -I tools/spread/make_pencil.py <sheet.png> <colour.jpg> <pencil.jpg>   # the spread's two pictures (tools/spread/README.md)
python3 -I tools/textures/ground_tiles.py      # the ground photos as game tiles (art/references/ground)
```

The same checks run in GitHub Actions (`.github/workflows/sim.yml`).

## Status

Everything above was written and checked headlessly: the simulation tests and playthroughs pass,
the C# compiles against Unity's reference assemblies, the shaders pass a glslang check of every
pass and keyword combination, and the models re-import against the asset contract. **The project
has not yet been opened in the Unity editor**, so expect a first round of fixes there: shader
compile quirks on specific platforms, import settings, tuning the feel of the camera and handling,
and HUD layout on real phone screens.
