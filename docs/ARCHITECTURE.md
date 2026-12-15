# Architecture

One Last Drive is split into a **simulation** that knows nothing about Unity and a **view** that
draws it. The simulation runs the same in the editor, on phones, on desktops and in headless tests,
which is how the levels are proven completable without opening Unity.

```
Assets/OneLastDrive/
  Scripts/Core/      OneLastDrive.Core   (noEngineReferences: pure C#, System.Numerics)
  Scripts/Game/      OneLastDrive.Game   (MonoBehaviours, rendering, audio, UI)
    Rendering/       comic materials, post effect, sky, graphics tiers
    Audio/           procedural synth: engines, music, radio, SFX, voices
  Scripts/Editor/    OneLastDrive.Editor (project setup, FBX import rules, build menu)
  Resources/
    Models/          Blender-built FBX + JSON manifests (tools/blender, docs/ASSET_CONTRACT.md)
    Atlases/         shared_atlas.png
    Shaders/         ComicToon, ComicPostFX, ComicSky, ComicUnlit
    Fonts/           Bangers + Comic Neue (SIL OFL)
sim/
  OneLastDrive.Sim.Tests/   xUnit: unit tests + robot playthroughs of the levels
  UnityCompileCheck/        compile Game and Editor scripts against Unity reference DLLs
tools/
  blender/          model build scripts (Blender 5.2.3 as the bpy module)
  sim/plot_trace.py top-down plot of a playthrough trace
```

## The simulation (Core)

| File | What it owns |
| --- | --- |
| `Track.cs` | Roads as dense centreline polylines. `RoadBuilder` lays the main road with turtle steps (straight, curve, meander, elevation keys). Detours are authored in the main road's (s, d) frame. `TrackNetwork` answers "where am I" (`Locate`), ground height (including jump ramps), terrain height for scenery, and the drivable corridor. |
| `BridgeFrame.cs` | A bridge's steel and concrete as quads (deck, piers, barriers and lamps, or a laced truss; or a street bridge over a channel), built from the road so the game and the look preview draw the same bridge ([WORLD.md](WORLD.md)). |
| `VehicleBody.cs` | Arcade car physics: a bicycle model with weight, grip that breaks into a handbrake drift, boost, hills that pull on the car, airtime off ramps and crests, and landings. Integrated by the simulation, not Unity physics. |
| `Pages.cs` | A page's end and score ([PAGES.md](PAGES.md)): `PanelRunDef` (the last stretch into the colour-script frame), `PageScore` (drifts for Ink, June hurt or heard for Kept), `PageGrade` (the three ticks). |
| `ShotCamera.cs` | Where each authored shot's camera stands and looks ([PAGES.md](PAGES.md#camera-shots)): which shots cut, a long lens's or trackside camera's spot raised to see the car over the land and props, and its zoom. |
| `SideView.cs` | Side-on (2.5D) levels ([SIDE_ON.md](SIDE_ON.md)): `ViewStyle`, `SideSteer` (the wheel steered for the player), `RoadBends` (the bends the camera swings for). |
| `DriftCue.cs` | The slow-motion drift cue and assist before every curve of a side-on level ([SIDE_ON.md](SIDE_ON.md#the-drift-cue)): curves close together as one run, when it waits, how slow time runs, and the drift held to the run's end after a tap, at a speed the slide can carry. |
| `Collision2D.cs` | Oriented boxes and circles on the ground plane, SAT contacts and impulse resolution with spin. |
| `Vehicles.cs` | The nine fictional brands (the run starts in the Vance Stallion GT, Cal's own car) plus the Rust Saints' bike, raider and war-rig, with handling and survival numbers. |
| `Damage.cs` | The five parts (engine, tires, armor, fuel tank, windshield/lights), hit zones, armor soak, and what damage does to handling. |
| `Upgrades.cs` | The four upgrade trees and the chassis-family carry-over rule. |
| `Zombies.cs` | Shamblers, runners (latch on, shake them off), bloaters (burst; push a wreck into them), brutes (stop small cars dead), night speed, headlight slowdown; places round a slow car, blows timed for the view, the speed each body hit costs ([ZOMBIES.md](ZOMBIES.md)). |
| `Gangs.cs` | Rust Saints AI (approach, flank, side-swipe, ram, brake-check, retreat) and the boss war-rig with its hook, barrels, side rams and weak points. |
| `LevelSim.cs` | One level being played: fixed 60 Hz `Tick`, collisions between everything, fuel, Rush, gear, June's abilities, photos, overlooks, radio, salvage, checkpoints, fail and finish. Emits `SimEvent`s. |
| `Dialogue.cs` | Conversations with timed choices that never stop the car (Cal says the answer picked), and Bond-tiered barks. |
| `Voicing.cs` | The voiced lines: a clip's name from its speaker and words, the clips' lengths, and which choices are said ([AUDIO.md](AUDIO.md#voiced-lines)). |
| `Salvage.cs` | The Salvage Check: Ready, Needs a part, Needs fuel, Dead. |
| `RunState.cs` | Everything that carries between levels (car, damage, fuel, scrap, parts, upgrades, Bond, flags). JsonUtility-friendly. |
| `Story.cs` | The comic pages before and after every page ([STORY.md](STORY.md)), safe stops, the level registry. |
| `Levels/` | Page 1 The long way out: the Skyway (`Level01Skyway`), page 3 The road eats itself: the Chain of Rocks (`Level03ChainOfRocks`), page 4 Lightning sight (`Level04Storm`), page 2 Silence: Pontiac (side-on, `Level02Pontiac`), page 5 Tail-whip: Shamrock (side-on, `Level05Shamrock`), page 6 Lights off: the caprock (`Level06Caprock`), page 7 Hunted: Old Town Albuquerque (`Level07OldTown`), page 8 The watch: Black Canyon (`Level08BlackCanyon`), page 9 Hand-off: the pier (`Level09SantaMonica`) and Level 3 Springfield, authored in code, plus shared barks. |
| `AutoDriver.cs` | A robot driver for the tests and the title screen's attract mode. |

The simulation is deterministic for a given seed and input stream (there is a test for it), so a
bug report can be a recorded input stream.

## The view (Game)

`GameBoot` runs after the first scene loads (any scene, even an empty one) and creates `GameFlow`,
which owns the camera, post effect, sky, input, audio and the current `DriveSession`.

A `DriveSession` steps the simulation at a fixed 60 Hz from `Update`, interpolates the player's car
between the last two steps, and turns `SimEvent`s into sound, camera shake, print flashes, debris
and HUD lettering. Everything that moves is drawn between the last two steps: the cars (`VehicleView.Pose`),
the dead (`EntityViews`), page 7's searchlights (`HuntView`) and page 4's funnels (`StormView`), each snapshotting
its state before a step. Cameras follow the car as drawn, never the latest step's state: that moves in whole steps,
so a camera on it shook the car across the screen, and a thing drawn at it stutters, most of all in slow motion
([SIDE_ON.md](SIDE_ON.md)). Views:

- `WorldView` streams 100 m chunks of road, terrain, props, ramps and detour signs around the
  player (one chunk per frame), and moves or hides props the simulation pushed or broke.
- `VehicleView` shows a car: wheels (and brake calipers, `Caliper.FL`..., which steer but don't spin), visual suspension (the shell alone squats and leans, at most 2.5 and 3 degrees; the
  wheels hang from the car, so they stay on the road; in the air the whole car, wheels too, tips up to 12 degrees with
  its arc, so the wheels stay in their arches), swap-in damaged panels, smoke and fire,
  headlights, bolted-on upgrades, and the people inside (`CharacterPuppet`).
- `CharacterPuppet` poses the segmented Blender characters procedurally and plays the Meshy
  characters' clips, every frame. A bike's rider closes its hands on the grips and rests its feet on the pegs, each
  limb bent to its point by two-bone IK (`OnBike`).
- `EntityViews` pools zombie puppets and shows gangs, the boss, pickups and hazards.
- `ChaseCamera` (on side-on levels it takes its pose from `SideRig`; on every page's Panel Run it eases into `PanelRig`; the page freezes into `PanelFreeze`, [PAGES.md](PAGES.md); one camera serves every drive, and each new drive's `Snap()` clears any shot, shake or zoom kick left by the last; `DriveSession.Begin` snaps it behind the car before the first frame streams the world from it, LEARNINGS C11), `Hud` (IMGUI with generated textures, see `ComicGui`), `InputRouter`,
  `CutscenePlayer` (comic pages built from live 3D shots and drawn panels, every word voiced), `SafeStopScreen`.

## Adding a level

1. Add `Levels/LevelNNName.cs` with a `Build()` returning a `LevelDef`: lay the road with
   `RoadBuilder` (bends and hills to drift and fly, straight where things stand square to it), add detours with
   `TrackNetwork.AddDetour`, dress it with `LevelKit` (props, hordes, pickups, gang waves, prompts, checkpoints),
   write conversations and triggers, and call `LevelKit.ClearBends()` last. For a side-on level set
   `View = ViewStyle.Side` and `LandDef.OpenSide`, and put everything to look at across the road ([SIDE_ON.md](SIDE_ON.md)).
2. Register it in `LevelRegistry` (with its name and blurb), add its comic pages `l{n}_intro` and `l{n}_outro` in
   `Cutscenes` ([STORY.md](STORY.md)), and voice its lines ([tools/voices](../tools/voices/README.md)).
3. Add a playthrough test in `PlaythroughTests.cs`. If the robot can't finish it, a player
   will struggle too.
