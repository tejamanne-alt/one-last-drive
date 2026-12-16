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

## Delivered

The owner's Meshy models of 2 Dec 2026 ("Added these models in art branch under Assets/OneLastDrive/Models/Meshy"),
fitted by `tools/blender/meshy_import.py` (sources in `art/meshy/`, see its README) and in their pages:

| Page | Model | Where |
| --- | --- | --- |
| 1 | `toll_booth`: the Skyway's toll booth on its island, its boom | Two at the toll plaza, the outer lanes closed by barriers (`Level01Skyway.cs`) |
| 2 | `diner_brick`: frame 2's streamliner, its winged sign on the roof | In place of the `diner` (`Level02Pontiac.cs`) |
| 4 | `chaser_garage`: the storm chasers' corrugated garage, masts and vanes | Catoosa, in place of the Route 66 garage (`Level04Storm.cs`) |
| 4 | `power_pole_down`: a fallen pole and its wires | Five of the line's own poles, snapped and thrown over the fence, at three quarters size (`Level04Storm.cs`) |
| 5 | `dust_kings_grader`: the Dust Kings' road grader | The boss's own model (`Vehicles.cs`, `KingsGrader`); its six wheels, blade and ripper cut out so they move |
| 7 | `adobe_house`, `adobe_wall`: Old Town's adobe | The lanes, by turns (`Walls`), the panel's houses with yards between, and the desert's towns (`Towns.cs`) |
| 7 | `old_town_garage`: the locked garage's front, its blue double doors | The garage stop (`Level07OldTown.cs`), with the workshop built from parts behind it (`old_town_garage_back`, `tools/blender/r66_town.py`) |
| 9 | `dealership`: the dead dealership, canopy and pole sign | San Bernardino (`Level09SantaMonica.cs`) |
| 9 | `palm_tree` | Kept but not placed: at the boulevard's distance it drew as shards. Since 14 Dec 2026 the game draws its own fan palms (`Game/Palm.cs`) |
| 9 | `pier_deck`, `pier_deck_open`: the timber pier, piles and lamps | Under the road from the bluff (`LevelKit.Sections`; the open variant has the camera side's railing cut away), and the end platform |
| 9 | `ferris_wheel`, `roller_coaster` | On the end platform across the water, as frame 9 has them; the wheel, rusted, doesn't turn |
| 9 | `pier_boat`: the fishing boat | Off the end of the road, at the water line |

Still to come from the reference images: the filling station (`station_shamrock`), the Dust Kings' bike and buggy,
the city and school bus wrecks, the Syndicate's trucks and the searchlight truck, Bishop's Prelate, the saguaro.

## The owner's own models to come

The owner, 3 Dec 2026: "I will provide models for Bulwark M7 and Hoshi Kite later." Until then the two keep the
models built by script in `tools/blender/cars.py` (`build_hoshi_kite`, `build_bulwark_m7`), and nobody rebuilds or
restyles them: when the owner's Meshy models come, `tools/blender/meshy_import.py` fits them like the other cars
([art/meshy/README.md](../art/meshy/README.md)).

| Model | What it is | Where it's used |
| --- | --- | --- |
| `hoshi_kite` | The Hoshi Kite, Cal's compact found on the road | `Vehicles.cs`; its prompt is in [MESHY_PROMPTS.md](MESHY_PROMPTS.md) |
| `bulwark_m7` | The Bulwark M7 armoured truck (page 8: Bishop's Prelate, painted black) | `Vehicles.cs`; its prompt is in [MESHY_PROMPTS.md](MESHY_PROMPTS.md) |

## Built pages: stand-ins in use

| Page | Needed | Standing in now | Set in |
| --- | --- | --- | --- |
| 5, Tail-whip | The Dust Kings' bike: a dusty desert dirt-bike, flags on poles | The Rust Saints' chopper, in the Dust Kings' paint colour | `Vehicles.cs`: `KingsBike`, `Model = SaintsBike` |
| 5, Tail-whip | The Dust Kings' buggy: a sand-rail dune buggy, roll cage, big rear tyres | The Rust Saints' raider | `Vehicles.cs`: `KingsBuggy`, `Model = SaintsRaider` |
| 5, Tail-whip | A canopy light for the station's "last bulb", flickering on | None yet: the station has no light | `Level05Shamrock.cs`, the station |
| 1, The long way out | Chicago's skyline: the Loop's towers, seen 2 to 3 km off at sunset | Tower silhouettes on the horizon at the city's bearing (`LandDef.SkylineFrom`/`SkylineTo`, `HorizonPlan.Towers`) | `Level01Skyway.cs`: `SkylineFrom = 285f` |
| 1, The long way out | Smoke rising from the city's stacks, and fires burning behind on the South Side | Smoke columns in the sky and fires along the skyline's foot (`LookPreset.Smoke`, `OLD_SkySmoke`); the mills on the horizon (`LandDef.MillsFrom`) | `Palette.cs` (`chicago`), `Level01Skyway.cs` |
| 1, The long way out | The South Side's streets between the Skyway and the towers | Built in Blender (14 Dec 2026): `city_flats`, `city_flats_buff`, `city_bungalows`, `city_bungalows_b`, `city_block_tall`, `city_hall`, `city_tanks` (`route66_kit.py`), laid on the city's grid by `TownPlan.LayCity` | `Level01Skyway.cs`: `CityFrom = 30f, CityTo = 1500f` |
| 9, Hand-off | Los Angeles's streets out to the hills | Built in Blender (15 Dec 2026): `city_la_bungalows`, `city_la_bungalows_b`, `city_la_ranch`, `city_la_apartments`, `city_la_shops` (`route66_kit.py`), laid on the city's grid by `TownPlan.LayCity` with fan palms | `Level09SantaMonica.cs`: `CityFrom = 30f, CityTo = 1500f` |
| 1, The long way out | A city bus with words spray-painted on its roof | The words are painted on the road (`LevelKit.Words`) | `Level01Skyway.cs`: `k.Words(...)` |
| 1, The long way out | A jackknifed truck across the ramp | The Halvorsen semi and its trailer | `Level01Skyway.cs`: `halvorsen_titan18` |
| 6, Lights off | Nothing new: the barn, the overlook sign and the land's own caprock do it | (none) | |
| 3, The road eats itself | The Chain of Rocks Bridge's steel truss, with its famous bend | Drawn by the game: a laced Warren truss with gussets, bracing and railings over the deck (`Core/BridgeFrame.cs`), spans falling (`BuildSpans`) | `Level03ChainOfRocks.cs`: `k.Bridge(..., true, ...)` |
| 3, The road eats itself | The Rust Saints' toll barricade of old school buses | Rusted vans across the road, a junk roadblock as the weak one | `Level03ChainOfRocks.cs`, the toll |
| 3, The road eats itself | Rain on the windshield and the river; a wet road shine | Rain streaks round the camera (`DriveSession.Rain`); no wet shine yet | `DriveSession.cs` |
| 4, Lightning sight | A tornado: the funnel, its debris cloud, and wrecks rolling across the road | A dark, turning, tapering column with dust round its foot (`StormView.Funnel`) | `StormView.cs` |
| 4, Lightning sight | Lightning bolts in the 3D sky | Comic forks drawn over the sky for a quarter-second (`Hud.DrawFork`), and the plain lit by the flash | `Hud.cs`, `StormView.cs` |
| 4, Lightning sight | Hail cracking the windshield | None yet | |
| 7, Hunted | The Mojave Syndicate's searchlight truck: a black pickup with a lamp on a mast | The Rust Saints' raider, with a lamp and its shaft drawn by the game (`HuntView`) | `Level07OldTown.cs`: the lamps; `HuntView.cs` |
| 7, Hunted | The Syndicate's chase trucks | The Rust Saints' bikes and raiders | `Level07OldTown.cs`: `GangBike`, `GangRaider` |
| 7, Hunted | The Sandia Mountains, black against the dawn | A range on the horizon east of Old Town (`LandDef.RangeFrom`, `RangeTo`, `RangeHeight`) | `Level07OldTown.cs`: `def.Land` |
| 8, The watch | Saguaro cacti, frame 8's one above all | Drawn by the game: ribbed sage-green columns in five kinds, none to four arms (`Game/Saguaro.cs`), planted through the desert | `Level08BlackCanyon.cs`: `k.Prop("saguaro", ...)`; `LandDef.Saguaros` (`SceneryPlan.DesertPlants`) |
| 8, The watch | Bishop's Dominion Prelate: a heavy, black, armoured luxury car | The Bulwark M7, painted black | `Vehicles.cs`: `BishopPrelate`, `Model = Bulwark` |
| 8, The watch | The Verde Valley's red cliffs | The land's own red buttes (`ButteHeight = 120`) and red rock boulders | `Level08BlackCanyon.cs`: `def.Land` |
| 8, The watch | Heat shimmer over the road | None yet | |
| 8, The watch | Steam from the Stratos's engine after the ram | The car's own damage smoke | `VehicleView` |
| 9, Hand-off | Los Angeles: freeway interchanges, the concrete river channel | Town buildings and wrecks; the channel is the land's own: bed, walls and banks painted in concrete (`LandDef.ChannelFrom`); a street bridge over it drawn by the game (`BridgeFrame.Crossing`); a chain-link fence along the rim needs a model | `Level09SantaMonica.cs` |
| 9, Hand-off | Bishop's Prelate rolling over | The boss's spin-out | `Gangs.cs`: `Defeat` |

