# Meshy models

The models made in Meshy from the prompt sheets (`docs/art/prompt-sheet-3d.md`), named as the sheets ask. They
are the sources the Blender import fits to the game; nothing here is loaded by Unity directly.
`tools/blender/meshy_import.py` turns each into its game model under `Assets/OneLastDrive/Resources/Models/`
(`python tools/blender/build_all.py --kit characters`, or `--kit cars --only <names>`); see "Meshy models" in `docs/ASSET_CONTRACT.md`. The infected's animation files supply their clips
(slow walk, walk, run, hit, thrown, fall, and the scream a brute gives at the car), baked into their game
models; the heroes and the rider are still posed by code.

![The infected's clips](../../docs/previews/zombie_clips.png)

![The four models](../../docs/previews/meshy_imports.png)

In the game, posed by code as the game poses them (Cal at the wheel; June and the rider standing):

![Posed](../../docs/previews/meshy_posed.png)

The infected, as the game stands them (arms hung `arm_clear` degrees out): shambler, waitress, runner, student,
bloater, brute. In a horde, odd outfit variants of shamblers and runners are the waitress and the student.

![The infected](../../docs/previews/meshy_zombies.png)

| File | What it is | Triangles | Textures |
| --- | --- | --- | --- |
| `characters/cal.fbx` | Cal, rigged (Unity humanoid bones, 66), relaxed A-pose, 1.70 m as exported | 17,374 | colour, normal, roughness, metallic at 2048, inside the FBX |
| `characters/june.fbx` | June, rigged the same way | 5,532 | the same |
| `characters/gang_rider.fbx` | Rust Saints rider, rigged the same way (71 bones: 5 extra for the bandana and goggles) | 5,350 | the same |
| `characters/*_animations.fbx` | The same rigged character with Meshy's animation set (Walking, Running, Hit_Reaction_1 and others; see below) | as above | the same |
| `characters/zombie_shambler.fbx` | Shambler, rigged (66 bones), 1.70 m as exported; the game makes him 1.75 | 4,168 | the same |
| `characters/zombie_waitress.fbx` | Waitress (a shambler), rigged the same way; 1.68 in game | 5,334 | the same |
| `characters/zombie_runner.fbx` | Runner, rigged (70 bones: 4 extra for the hair); 1.75 in game | 3,582 | the same |
| `characters/zombie_student.fbx` | Student (a runner), rigged (66 bones); 1.65 in game | 4,980 | the same |
| `characters/zombie_attendant.fbx` | The gas station attendant (a shambler: red work shirt and cap, a fuel nozzle in his hand), rigged (66 bones); 1.75 in game | 9,993 (3,500 in game) | the same |
| `characters/zombie_bloater.fbx` | Bloater, rigged (66 bones); 1.75 in game | 5,348 | the same |
| `characters/zombie_brute.fbx` | Brute, rigged (66 bones); 2.60 in game | 6,730 | the same |
| `cars/vance_stallion_gt.glb` | Cal's car, textured, not rigged (converted from Meshy's FBX with `tools/blender/meshy_fbx_to_glb.py`) | 29,554 | colour, normal, metallic-roughness at 2048, inside the GLB |
| `cars/rust_saints_bike.glb` | The Rust Saints' chopper, textured, not rigged (converted the same way) | 10,284 | the same |
| `cars/rust_saints_raider.glb` | The Rust Saints' raider car | 6,570 | the same |
| `cars/rust_saints_towrig.glb` | The Rust Saints' tow rig, the Level 3 boss | 13,030 | the same |
| `cars/vance_thoroughbred.glb` | Vance Thoroughbred, Cal's last car (Levels 17 and 18) | 20,250 | the same |
| `route66/toll_booth.glb`, `diner_brick.glb`, `chaser_garage.glb`, `power_pole_down.glb`, `adobe_house.glb`, `adobe_wall.glb`, `old_town_garage.glb`, `dealership.glb`, `palm_tree.glb`, `pier_deck.glb`, `ferris_wheel.glb`, `roller_coaster.glb`, `pier_boat.glb`; `cars/dust_kings_grader.glb` | The nine pages' models (owner, 2 Dec 2026), converted from the textured FBXs in `Assets/OneLastDrive/Models/Meshy/` with `meshy_fbx_to_glb.py`; where each goes is in `docs/MODELS_NEEDED.md`, "Delivered" | 2,094 to 45,041 (palm), fitted to 2,094 to 14,000 | the same |
| `cars/meridian_kestrel.glb` | Meridian Kestrel, the storm-chase car (Level 7) | 23,348 | the same |
| `cars/coronet_skyliner.glb` | Coronet Skyliner, the 1949 convertible (built open, top down) | 24,048 | the same |
| `cars/stratos_r9.glb` | Stratos R9, the supercar | 21,006 | the same |
| `cars/volta_arc.glb` | Volta Arc, the electric hatchback | 4,620 | the same |
| `cars/ridgeback_outlaw.glb` | Ridgeback Outlaw 4x4 pickup | 45,028 | the same |
| `cars/pioneer_wanderer.glb` | Pioneer Wanderer RV | 21,258 | the same |
| `cars/halvorsen_titan18.glb` | Halvorsen Titan 18 semi tractor | 41,506 | the same |
| `cars/halvorsen_trailer.glb` | Halvorsen 53-foot box trailer | 3,174 | the same |
| `cars/wreck_van.glb` | A rusted, glassless van, a wreck beside the burnt-out sedan; 2.0 m tall, 4.1 m long in game | 9,891 (9,000 in game) | the same |
| `cars/wreck_taxi.glb` | An abandoned yellow taxi with its roof sign, another wreck; 2.0 m wide, 4.8 m long in game | 4,780 | the same |
| `cars/wreck_sedan.glb` | The burnt-out sedan, crushed roof and fire-scorched rust (replaces its scripted stand-in); 4.6 m long in game | 17,952 (9,000 in game) | the same |
| `cars/wreck_compact.glb` | A rusting 1960s compact, glass still in; 1.7 m wide, 3.2 m long in game | 10,000 (9,000 in game) | colour only, inside the GLB |
| `cars/wreck_vintage.glb` | A graffiti-tagged 1940s sedan rusted all over; 4.8 m long in game | 3,000 | colour only, inside the GLB |
| `route66/roadside_giant.glb` | The Wrench Giant, Level 8's roadside landmark: a fibreglass mechanic with a giant wrench on his plinth, textured, not rigged (converted the same way); 9 m tall in game | 3,406 | the same |
| `route66/motel_block.glb` | The motel wing: rooms off a covered walkway, roof vents and AC; 24.9 m wide in game | 1,878 | the same |
| `route66/gas_station.glb` | The fuel stop: the office and service bay, the canopy and two pumps; 12.5 m wide | 2,750 | the same |
| `route66/diner.glb` | The stainless diner with its vestibule, steps and the kitchen annex behind; 16.7 m wide | 4,312 | the same |
| `route66/garage.glb` | The brick garage: corrugated roof, roll-up door, door, windows and lamps, drums and a tyre by the door; 6.6 m tall (Meshy made it as one long workshop, not the sheet's stepped false front) | 8,134 | the same |
| `route66/pickup_part_battery.glb` | The car battery pickup: black case, terminal caps, a carry handle; 0.33 m wide | 3,290 (2,000 in game) | the same |
| `route66/pickup_fuel_can.glb` | The fuel can pickup: a red jerry can; 0.5 m tall | 3,324 (2,000 in game) | the same |
| `route66/grain_elevator.glb` | The grain elevator: three concrete silos, the head house, a hopper bin and its leg; 24.2 m tall | 6,028 | the same |
| `route66/water_tower.glb` | The water tower: riveted tank, catwalk, splayed legs and braces, ladder; 17.5 m tall | 6,486 | the same |
| `route66/windmill.glb` | The farm windmill: lattice tower, wheel (cut out as its spinning `Rotor`) and tail vane; 9.5 m tall | 6,234 | the same |

Animation clips:

- `cal_animations.fbx`: Walking, Running, Hit_Reaction_1, falling_down, Quick_Step_and_Spin_Dodge, Right_Jab_from_Guard, Right_Upper_Hook_from_Guard, Spartan_Kick, Shot_in_the_Back_and_Fall
- `june_animations.fbx`: Walking, Running, Hit_Reaction_1, Punch_Combo, Spartan_Kick, Shot_in_the_Back_and_Fall
- `gang_rider_animations.fbx`: Walking, Running, Hit_Reaction_1, Right_Jab_from_Guard, Boxing_Guard_Right_Straight_Kick, Double_kick_forward, Spartan_Kick, Shot_in_the_Back_and_Fall
- every `zombie_*_animations.fbx`: Walking, Running, Walk_Slowly_and_Look_Around, Zombie_Scream, Shot_and_Blown_Back, Shot_in_the_Back_and_Fall, plus:
  - shambler: Crouch_Charge_and_Throw, Hit_Reaction_to_Waist, Shot_and_Slow_Fall_Backward
  - waitress: Crouch_Charge_and_Throw, Hit_Reaction_1
  - runner and student: Crouch_Charge_and_Throw, falling_down, Hit_Reaction_to_Waist
  - bloater and brute: Hit_Reaction_1
- `zombie_attendant_animations.fbx`: Walking, Running, Walk_Slowly_and_Look_Around, Zombie_Scream, Shot_and_Blown_Back only; his hit and fall are baked from the shambler's file (the same rig), and his manifest names them (`clip_borrowed`)

`swatches/` holds material swatches photographed off the roadside models by `tools/blender/meshy_swatches.py`
(red paint, cream render and the pumps' faces from the gas station, teal and coral from the motel, brick from the
garage, blue paint from the water tower). The models built from parts paint with them, so they match these.

Every vehicle at its real-world size, side on, with Cal (1.8 m) for scale:

![At scale](../../docs/previews/vehicle_scale.png)

The other vehicles in the game: the Thoroughbred, Kestrel, Coronet, Stratos and Volta, then the Ridgeback, the
Wanderer and the Titan 18 (the trailer, 13 m long, isn't shown):

![The vehicles](../../docs/previews/meshy_vehicles.png)

The Rust Saints' vehicles in the game, a rider at each wheel (chopper, raider, tow rig):

![The Rust Saints' vehicles](../../docs/previews/meshy_gang.png)

Left out: Meshy's rigged export of the car (a car takes no skeleton) and the loose texture PNGs, which are already
inside the model files.

In the game the cars keep Meshy's own wheels, which Meshy built from the reference sheets
(`art/references/<car>_views.png`). Meshy fuses each tyre into the body, so the import cuts each wheel out whole
at the Meshy tyre's own size (the radius by eye was 5-14% small, which left a ring of tyre standing still). It then
trues the tyre into a circle (Meshy's is lumpy and flat at the bottom) and closes the arch behind it with a dark liner.
The Stratos's yellow brake calipers are split off, so they steer with the wheel but don't spin.
At the tyre's edge, every face that isn't dark rubber is the fender's lip and stays with the body, eased just clear of
the tyre (not on the mud tyres, whose muddy tread is as bright). Cut away with the wheel, the lip had left a jagged
black-and-paint sawtooth over the wheel. The arch liner runs unbroken round the top of each arch, so no gap shows the
sky, and it is sealed round to the body: up to it on the tyre's inboard side, up to the fender's underside wherever
the fender's edge is (it tucks in at the corners), and down behind the tyre to the floor, so no gap shows the car's
insides (from low beside the Kestrel's front wheel, June's yellow top showed in her footwell; 2 Dec 2026). None of it
comes lower than the car's underside beside the wheel, so nothing hangs below a lifted truck or a trailer, and none of
it comes out through the paint (the liner's edge showed through the Coronet's skirts as a dark crack and a curved
line). The lamps are the car's own lamp faces made to
glow with their texture (found by place and colour: a headlamp's bright lens, a tail lamp's red), so each keeps its
lens and reflector. A flat glowing disc or square laid over each lamp hid them. Where none are found (the RV's tail,
the Raider, the tow rig, the chopper), strips and discs are laid on the body's surface instead. The chopper's wheels
are cut as before. Cal's cars keep all their Meshy triangles (they were cut to 12-16k before). A try with modelled
wheels (2 Dec 2026) was dropped: they were clean but didn't look like the references.
