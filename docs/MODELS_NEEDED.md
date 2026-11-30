# Models the pages still need

The owner, 30 Nov 2026: "Continue with whatever we have and use placeholders for whatever we require from the new
models. Provide the list at the end."

The nine pages ([NINE_LEVELS.md](NINE_LEVELS.md)) are built with the models the game already has. Where a page calls
for something new, a model we have stands in for it, and it's listed here. Each row gives:
- the page;
- what it needs;
- what stands in for it now;
- where the stand-in is set, so swapping in the real model is a one-line change.

Models come from Meshy or the part-built kit, which are online services and need the owner's go-ahead
([ASSET_CONTRACT.md](ASSET_CONTRACT.md), [MESHY_PROMPTS.md](MESHY_PROMPTS.md)).

## Built pages: stand-ins in use

| Page | Needed | Standing in now | Set in |
| --- | --- | --- | --- |
| 2, Silence | A two-storey brick diner with DINER lettered on its roof, as frame 2 paints it | The streamliner `diner`, with the `diner_sign` pole sign (now lettered EAT and DINER) by the road | `Level02Pontiac.cs`: `k.Prop("diner", ...)` |
| 5, Tail-whip | The Dust Kings' bike: a dusty desert dirt-bike, flags on poles | The Rust Saints' chopper, in the Dust Kings' paint colour | `Vehicles.cs`: `KingsBike`, `Model = SaintsBike` |
| 5, Tail-whip | The Dust Kings' buggy: a sand-rail dune buggy, roll cage, big rear tyres | The Rust Saints' raider | `Vehicles.cs`: `KingsBuggy`, `Model = SaintsRaider` |
| 5, Tail-whip | The Dust Kings' road grader: a yellow motor grader, its blade across both lanes, big rear wheels (the weak point) | The Rust Saints' tow-truck war-rig | `Vehicles.cs`: `KingsGrader`, `Model = SaintsTowRig` |
| 5, Tail-whip | A canopy light for the station's "last bulb", flickering on | None yet: the station has no light | `Level05Shamrock.cs`, the station |

## Pages still to build: what they'll need

From the script in [NINE_LEVELS.md](NINE_LEVELS.md). Each will get a stand-in from what we have when its page is
built, and move to the table above.

| Page | Needed | Likely stand-in |
| --- | --- | --- |
| 1, The long way out | Chicago's skyline as a far silhouette with smoke; the Skyway's high bridge and toll plaza; a jackknifed truck; painted words on bus roofs and ramps ("BRAKE", "HANDBRAKE", "GO WEST") | The horizon's silhouettes; jersey barriers and wrecks; the Halvorsen semi and trailer |
| 3, The road eats itself | The Chain of Rocks Bridge: a steel truss bridge with its 22-degree bend, spans that fall; the Rust Saints' toll barricade of buses | Road over the river with the river kit; the built roadblock and wrecks |
| 4, Lightning sight | The storm chasers' garage at Catoosa; sagging power lines; a tornado funnel and the debris it throws | The garage; telephone poles; particles |
| 6, Lights off | The Adrian barn where the Coronet waits; the caprock's overlook | The barn; the overlook sign |
| 7, Hunted | Adobe buildings and walls in Old Town Albuquerque, the Sandia Mountains behind; the Syndicate's searchlight trucks; a locked garage | The brick and buff stores; the raider with a light |
| 8, The watch | Saguaro cacti; the Verde Valley's red cliffs; Bishop's Dominion Prelate, a heavy armoured luxury car | Dead trees and red rocks; the Bulwark M7 |
| 9, Hand-off | The Santa Monica Pier with its Ferris wheel and roller coaster; the boat at the end of it; a dealership's lot in San Bernardino | The radio tower and water tower; a wreck |
