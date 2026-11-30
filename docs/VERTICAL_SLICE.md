# Vertical slice

The GDD's "Scope and next steps" asks for a slice of two contrasting levels, one vehicle switch
with a Salvage Check, and a first pass at the comic look. This is what was built and how it was
checked.

## Flow

Title postcard (with the robot driver cruising Oklahoma behind it) → **Page 2, Silence: Pontiac** (side-on) →
**Level 3 intro page** → **Springfield** → outro page → **Mother Road Garage** safe stop → **Silence** (page 2) →
**Tail-whip** (page 5, Shamrock, side-on) → **Lights off** (page 6, the caprock) → **"The Constellations"** page → end card. Progress saves
after each level. Every level is also playable on its own from **Choose a Road**. The side-on levels are in
[SIDE_ON.md](SIDE_ON.md); the roads' bends and hills in [WORLD.md](WORLD.md#the-roads-coretrackcs).

## The starting car: Vance Stallion GT

Cal's own car, and the one every run starts in: a classic late-60s muscle coupe (fictional brand,
Vance Motor Co.) in plain sun-faded cherry red, with no stripes. The
armour is home-welded: steel window grilles on all four sides (windscreen, both side windows and the
fastback rear glass), a tube bull bar, one mesh guard over the grille and its four headlights, and a bare roof. Cal's
rolled tent, duffel bag and two yellow diesel cans ride in the trunk.

| | Stallion | Kite (a find on the road) |
| --- | --- | --- |
| Armour rating | 0.42 (home-welded) | 0.42 |
| Mass | 1,620 kg | 1,380 kg |
| Top speed | about 200 km/h | about 175 km/h |
| 0–100 km/h | 3.3 s | 3.7 s |
| Fuel | 100-unit tank, 13.5 per km | 80-unit tank, 10.5 per km |
| Ram power | 1.15 | 1.0 |
| Upgrade slots | 6 | 5 |

It starts with the oil dropper and no body upgrades: the welded-on armour is the head start.
The engine has its own synthesized voice, a big V8.

`sim/OneLastDrive.Sim.Tests/PlaythroughTests.cs` plays both levels with `AutoDriver`. A recent run:

| Run | Result |
| --- | --- |
| Level 3, main road only (Stallion) | Complete in 3.0 min with no restarts; 45 zombies, boss down in 6 hits; car at 39% |
| Level 3 with the truck stop detour (Stallion) | Wrecked once by the boss's rams near the end, then complete from the checkpoint in 7.6 min in all; 32 zombies, boss down in 6 hits; car at 74% |
| Level 8 | Complete in 5.7 min; 5 photos; overlook talk; Bond 26 → 83 with the kindest answers |
| Whole slice | L3 → garage (took the Coronet with the truck-stop battery) → L8, all complete |
| Careless driver (floors it, steers only to follow the road) | Wrecked at 0.51 km |

Some balance notes from those runs:

- The Stallion does 0–100 km/h in 3.3 s and reaches about 197 km/h after 20 s; the brakes are deliberately arcade.
- The boss fight is harder in the Stallion than it was in the Kite: on the detour run the robot driver lost
  the car once to the Tow-Rig's rams and finished from the checkpoint. Worth a look when tuning the boss.
- Scrap after Level 3 is about 210–260, enough for three or four upgrades plus repairs. It may be generous.
- The leisure Bond bonus (Coronet, 1.5x) makes Level 8 a big Bond jump. That's by design, since
  leisure drives carry the story, but the thresholds may want tuning once the full route exists.

## Not done yet

- Never opened in the Unity editor (see the README's status note).
- No recorded voice: lines are subtitles in balloons with synthesized voice blips.
- Gamepad trigger axes on macOS and Linux vary by driver; the Input System package would fix that.
- The safe stop's car preview doesn't swap to the newly taken car until the next level loads.
