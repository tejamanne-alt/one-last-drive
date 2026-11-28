# Vertical slice

The GDD's "Scope and next steps" asks for a slice of two contrasting levels, one vehicle switch
with a Salvage Check, and a first pass at the comic look. This is what was built and how it was
checked.

## Flow

Title postcard (with the robot driver cruising Oklahoma behind it) → **Level 3 intro page** →
**Springfield** → outro page → **Mother Road Garage** safe stop → **Level 8 intro page** →
**Under the Stars** → **"The Constellations"** page → end card. Progress saves after each level.
Both levels are also playable on their own from **Choose a Road**.

## The starting car: Hoshi Kite

Cal's own car, and the one every run starts in: a Civic-style compact four-door (fictional brand,
Hoshi Motors) in sun-faded burgundy, deeper on the flanks and bleached on top, with a grey-primer
replacement fender and rust at the arches. The armor is moderate and home-welded: a tube push bar,
a riveted plate over the engine, steel sill plates, arch guards, welded mesh grilles over the glass
on all four sides (windscreen, side windows and rear window) and over the headlights, and a roof rack
carrying a jerry can and a tarp roll.

| | Kite | Stallion (for comparison) |
| --- | --- | --- |
| Armor rating | 0.42 (moderate) | 0.32 |
| Mass | 1,380 kg | 1,550 kg |
| Top speed | about 175 km/h | about 200 km/h |
| 0–100 km/h | 3.7 s | 3.3 s |
| Fuel | 80-unit tank, 10.5 per km | 100-unit tank, 13.5 per km |
| Steering lock | 36° | 34° |
| Upgrade slots | 5 | 6 |

It starts with the oil dropper and no body upgrades: the welded-on armor is the head start.
The engine has its own synthesized voice, a buzzy four-cylinder.

## Level 3: Springfield, Illinois (battle, afternoon)

Main road 6.1 km; the garage is at 5.65 km. Checkpoints at 1.1, 2.4 and 3.5 km.

| Section | What happens |
| --- | --- |
| Cornfield outskirts (0–1.1 km) | Tutorial prompts. Shambler crowds in the road to fill Rush; runners from the corn; a plank ramp over a wreck; a bloater. |
| Dead truck stop (1.1–2.4 km) | Optional detour loop: pumps (two big fuel cans), scrap, a **battery**, a spare tire, a bloater next to a pushable wreck, and a Ridgeback pickup to salvage (needs fuel: siphon yours). Main road: the Rust Saints' first bike wave, then a raider with bikes. |
| Springfield barricade (2.4–3.5 km) | Street lights and motels, a brute in the road, then a junk barricade with two raiders parked at it. Smash it with a boosted ram (about 62,000 kg·m/s: the Kite at 32 m/s with boost) or swing left through the motel lot, where another brute waits. |
| The war-rig (3.5–5.65 km) | Saint Christopher's tow-truck war-rig. Ram its side fuel tanks (left and right) to bring it down; smash the rear winch to stop the hook. It swings the hook at anyone tailing it, drops barrels and shoulders into you. The garage won't open with it on your tail. |

June starts in the back seat (Act I), Bond 12: she calls ambushes but won't spot fuel yet.

## The Mother Road Garage

Repairs per part, the four upgrade trees, fuel at the pump, parts (battery, tire, fuel line), and
the salvage lot: a **Coronet Skyliner that needs a battery** (from the truck stop, or 30 scrap
here), a **Stratos R9 that is dead** (strip it for scrap), and a Ridgeback with a random roll.
Body upgrades carry to a car of the same chassis family (the Kite and the Coronet are both
Medium); gear always comes along.

## Level 8: Under the Stars, western Oklahoma (leisure, night)

6.25 km of plains in the Coronet with the roof down; June in the front seat. No fail state, no
damage, fuel never runs dry. Optional goals:

- **Photographs** (C): the Wrench Giant, a grain elevator, a blinking radio tower, a windmill farm
  and the Blue Sky Motel's sign. June comments on each and keeps them for her sketchbook.
- **Questions**: four conversations with three answers each (family, driving, "medicine or a
  person", fear). Kinder answers raise Bond; none lower it.
- **The radio**: four fictional stations; hold the button to let June pick (she always picks surf).
- **The scenic overlook** at 3.2 km: stop the car and she names the Big Dipper, Cassiopeia, Cygnus
  and Lyra while the sky draws their lines; you get to name one too.
- **Hidden fuel caches** behind a barn and by a water tower (June spots them at Bond 25+).

## Robot playthroughs

`sim/OneLastDrive.Sim.Tests/PlaythroughTests.cs` plays both levels with `AutoDriver`. A recent run:

| Run | Result |
| --- | --- |
| Level 3 with the truck stop detour (Kite) | Complete in 3.1 min; 45 zombies, boss down in 4 hits; car at 53% |
| Level 3, main road only (Kite) | Complete in 3.6 min with no restarts; boss down in 5 hits; car at 49% |
| Level 8 | Complete in 5.7 min; 5 photos; overlook talk; Bond 26 → 83 with the kindest answers |
| Whole slice | L3 → garage (took the Coronet with the truck-stop battery) → L8, all complete |
| Careless driver (floors it, steers only to follow the road) | Wrecked at 0.76 km |

Some balance notes from those runs:

- The Kite does 0–100 km/h in 3.7 s and tops out near 175 km/h; the brakes are deliberately arcade.
- Scrap after Level 3 is about 210–260, enough for three or four upgrades plus repairs. It may be generous.
- The leisure Bond bonus (Coronet, 1.5x) makes Level 8 a big Bond jump. That's by design, since
  leisure drives carry the story, but the thresholds may want tuning once the full route exists.

## Not done yet

- Never opened in the Unity editor (see the README's status note).
- No recorded voice: lines are subtitles in balloons with synthesized voice blips.
- Gamepad trigger axes on macOS and Linux vary by driver; the Input System package would fix that.
- The safe stop's car preview doesn't swap to the newly taken car until the next level loads.
