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

**The prompts for their images** (front, left, right and back, for ChatGPT and for Gemini) are under *New for the
nine pages*, numbers 102 to 125, at the end of [art/prompt-sheet-3d.md](art/prompt-sheet-3d.md) and
[art/prompt-sheet-3d-gemini.md](art/prompt-sheet-3d-gemini.md), and on the Asset View Prompts page
(`tools/prompts/view_prompts.py` writes them all). The ones the colour script paints are drawn from their frame:
attach `art/references/look/L2_colour_script.png` with those. All 24 images are in `art/references/` (30 Nov
2026: `<name>_views.png`, the storm chasers' garage with a second take, `chaser_garage_views_alt.png`); the models
are to come. The effects and land the game draws itself (smoke,
rain, lightning, the tornado, hail, heat shimmer, steam, the skyline, the mountains and cliffs, Los Angeles'
interchanges, the truss, Bishop's roll) need no image.

## Built pages: stand-ins in use

| Page | Needed | Standing in now | Set in |
| --- | --- | --- | --- |
| 2, Silence | A two-storey brick diner with DINER lettered on its roof, as frame 2 paints it | The streamliner `diner`, with the `diner_sign` pole sign (now lettered EAT and DINER) by the road | `Level02Pontiac.cs`: `k.Prop("diner", ...)` |
| 5, Tail-whip | The Dust Kings' bike: a dusty desert dirt-bike, flags on poles | The Rust Saints' chopper, in the Dust Kings' paint colour | `Vehicles.cs`: `KingsBike`, `Model = SaintsBike` |
| 5, Tail-whip | The Dust Kings' buggy: a sand-rail dune buggy, roll cage, big rear tyres | The Rust Saints' raider | `Vehicles.cs`: `KingsBuggy`, `Model = SaintsRaider` |
| 5, Tail-whip | The Dust Kings' road grader: a yellow motor grader, its blade across both lanes, big rear wheels (the weak point) | The Rust Saints' tow-truck war-rig | `Vehicles.cs`: `KingsGrader`, `Model = SaintsTowRig` |
| 5, Tail-whip | A canopy light for the station's "last bulb", flickering on | None yet: the station has no light | `Level05Shamrock.cs`, the station |
| 1, The long way out | Chicago's skyline: the Loop's towers, seen 2 to 3 km off at sunset | Tower silhouettes on the horizon at the city's bearing (`LandDef.SkylineFrom`/`SkylineTo`, `HorizonPlan.Towers`) | `Level01Skyway.cs`: `SkylineFrom = 285f` |
| 1, The long way out | Smoke rising from the city's stacks, and fires burning behind on the South Side | None yet | `Level01Skyway.cs` |
| 1, The long way out | A city bus with words spray-painted on its roof | The words are painted on the road (`LevelKit.Words`) | `Level01Skyway.cs`: `k.Words(...)` |
| 1, The long way out | A jackknifed truck across the ramp | The Halvorsen semi and its trailer | `Level01Skyway.cs`: `halvorsen_titan18` |
| 1, The long way out | The Skyway's toll plaza booths | Jersey barrier rows | `Level01Skyway.cs`: `BarrierRow` |
| 6, Lights off | Nothing new: the barn, the overlook sign and the land's own caprock do it | (none) | |
| 3, The road eats itself | The Chain of Rocks Bridge's steel truss, with its famous bend | Drawn by the game: a Warren truss of steel girders over the deck (`WorldView.BuildBridge`), spans falling (`BuildSpans`) | `Level03ChainOfRocks.cs`: `k.Bridge(..., true, ...)` |
| 3, The road eats itself | The Rust Saints' toll barricade of old school buses | Rusted vans across the road, a junk roadblock as the weak one | `Level03ChainOfRocks.cs`, the toll |
| 3, The road eats itself | Rain on the windshield and the river; a wet road shine | Rain streaks round the camera (`DriveSession.Rain`); no wet shine yet | `DriveSession.cs` |
| 4, Lightning sight | A tornado: the funnel, its debris cloud, and wrecks rolling across the road | A dark, turning, tapering column with dust round its foot (`StormView.Funnel`) | `StormView.cs` |
| 4, Lightning sight | Lightning bolts in the 3D sky | Comic forks drawn over the sky for a quarter-second (`Hud.DrawFork`), and the plain lit by the flash | `Hud.cs`, `StormView.cs` |
| 4, Lightning sight | Downed power lines sagging across the lanes | Wrecks in the lanes | `Level04Storm.cs`: `k.Wrecks(800, 2900, ...)` |
| 4, Lightning sight | The storm chasers' garage at Catoosa, their gear on it | The Route 66 garage | `Level04Storm.cs`: `k.Building("garage", ...)` |
| 4, Lightning sight | Hail cracking the windshield | None yet | |
| 7, Hunted | Adobe buildings and walls: Old Town Albuquerque's lanes, a doorway for frame 7 | The buff and low stores, door to door along the lanes (`Walls`) | `Level07OldTown.cs`: `Walls(...)` |
| 7, Hunted | The Mojave Syndicate's searchlight truck: a black pickup with a lamp on a mast | The Rust Saints' raider, with a lamp and its shaft drawn by the game (`HuntView`) | `Level07OldTown.cs`: the lamps; `HuntView.cs` |
| 7, Hunted | The Syndicate's chase trucks | The Rust Saints' bikes and raiders | `Level07OldTown.cs`: `GangBike`, `GangRaider` |
| 7, Hunted | The locked garage off the plaza, the Stratos under a sheet | The Route 66 garage | `Level07OldTown.cs`: `k.Building("garage", ...)` |
| 7, Hunted | The Sandia Mountains, black against the dawn | A range on the horizon east of Old Town (`LandDef.RangeFrom`, `RangeTo`, `RangeHeight`) | `Level07OldTown.cs`: `def.Land` |
| 8, The watch | Saguaro cacti, frame 8's one above all | Drawn by the game: a ribbed olive column with two arms bent up (`Game/Saguaro.cs`), planted through the desert | `Level08BlackCanyon.cs`: `k.Prop("saguaro", ...)`; `LandDef.Saguaros` (`SceneryPlan.DesertPlants`) |
| 8, The watch | Bishop's Dominion Prelate: a heavy, black, armoured luxury car | The Bulwark M7, painted black | `Vehicles.cs`: `BishopPrelate`, `Model = Bulwark` |
| 8, The watch | The Verde Valley's red cliffs | The land's own red buttes (`ButteHeight = 120`) and red rock boulders | `Level08BlackCanyon.cs`: `def.Land` |
| 8, The watch | Heat shimmer over the road | None yet | |
| 8, The watch | Steam from the Stratos's engine after the ram | The car's own damage smoke | `VehicleView` |
| 9, Hand-off | The Santa Monica Pier's Ferris wheel | Drawn by the game: a white steel wheel on A-frames, sixteen cabins kept level, turning (`Game/FerrisWheel.cs`) | `Level09SantaMonica.cs`: `k.Prop("ferris_wheel", ...)` |
| 9, Hand-off | The pier's roller coaster | None yet | `Level09SantaMonica.cs` |
| 9, Hand-off | The pier's timber deck, railings and arch sign | The game's plain bridge: a concrete deck and parapets on piers | `Level09SantaMonica.cs`: `k.Bridge(...)` |
| 9, Hand-off | The boat waiting at the end of the pier | None yet | `Level09SantaMonica.cs` |
| 9, Hand-off | A dead car dealership in San Bernardino, its lot of cars | The corner store and a lot of parked cars from the game's own | `Level09SantaMonica.cs`: the dealership |
| 9, Hand-off | Palm trees along the boulevard | Street lights | `Level09SantaMonica.cs`: `street_light` |
| 9, Hand-off | Los Angeles: freeway interchanges, the concrete river channel | Town buildings, wrecks, and jersey barriers for the channel's walls | `Level09SantaMonica.cs` |
| 9, Hand-off | Bishop's Prelate rolling over | The boss's spin-out | `Gangs.cs`: `Defeat` |

