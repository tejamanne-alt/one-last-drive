# Meshy models

The models made in Meshy from the prompt sheets (`docs/art/prompt-sheet-3d.md`), named as the sheets ask. They
are the sources the Blender import fits to the game; nothing here is loaded by Unity directly.
`tools/blender/meshy_import.py` turns each into its game model under `Assets/OneLastDrive/Resources/Models/`
(`python tools/blender/build_all.py --kit characters`, or `--kit cars --only vance_stallion_gt rust_saints_bike
rust_saints_raider rust_saints_towrig`); see "Meshy models" in `docs/ASSET_CONTRACT.md`. The infected's animation files supply their clips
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
| `characters/zombie_bloater.fbx` | Bloater, rigged (66 bones); 1.75 in game | 5,348 | the same |
| `characters/zombie_brute.fbx` | Brute, rigged (66 bones); 2.60 in game | 6,730 | the same |
| `cars/vance_stallion_gt.glb` | Cal's car, textured, not rigged (converted from Meshy's FBX with `tools/blender/meshy_fbx_to_glb.py`) | 29,554 | colour, normal, metallic-roughness at 2048, inside the GLB |
| `cars/rust_saints_bike.glb` | The Rust Saints' chopper, textured, not rigged (converted the same way) | 10,284 | the same |
| `cars/rust_saints_raider.glb` | The Rust Saints' raider car | 6,570 | the same |
| `cars/rust_saints_towrig.glb` | The Rust Saints' tow rig, the Level 3 boss | 13,030 | the same |

Animation clips:

- `cal_animations.fbx`: Walking, Running, Hit_Reaction_1, falling_down, Quick_Step_and_Spin_Dodge, Right_Jab_from_Guard, Right_Upper_Hook_from_Guard, Spartan_Kick, Shot_in_the_Back_and_Fall
- `june_animations.fbx`: Walking, Running, Hit_Reaction_1, Punch_Combo, Spartan_Kick, Shot_in_the_Back_and_Fall
- `gang_rider_animations.fbx`: Walking, Running, Hit_Reaction_1, Right_Jab_from_Guard, Boxing_Guard_Right_Straight_Kick, Double_kick_forward, Spartan_Kick, Shot_in_the_Back_and_Fall
- every `zombie_*_animations.fbx`: Walking, Running, Walk_Slowly_and_Look_Around, Zombie_Scream, Shot_and_Blown_Back, Shot_in_the_Back_and_Fall, plus:
  - shambler: Crouch_Charge_and_Throw, Hit_Reaction_to_Waist, Shot_and_Slow_Fall_Backward
  - waitress: Crouch_Charge_and_Throw, Hit_Reaction_1
  - runner and student: Crouch_Charge_and_Throw, falling_down, Hit_Reaction_to_Waist
  - bloater and brute: Hit_Reaction_1

The Rust Saints' vehicles in the game, a rider at each wheel (chopper, raider, tow rig):

![The Rust Saints' vehicles](../../docs/previews/meshy_gang.png)

Left out: Meshy's rigged export of the car (a car takes no skeleton; its wheels are split off in Blender) and the
loose texture PNGs, which are already inside the model files.
