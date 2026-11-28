# Meshy models

The models made in Meshy from the prompt sheets (`docs/art/prompt-sheet-3d.md`), named as the sheets ask. They
are the sources the Blender import fits to the game; nothing here is loaded by Unity directly.
`tools/blender/meshy_import.py` turns each into its game model under `Assets/OneLastDrive/Resources/Models/`
(`python tools/blender/build_all.py --kit characters --only cal june gang_rider`, or `--kit cars --only
vance_stallion_gt`); see "Meshy models" in `docs/ASSET_CONTRACT.md`. The animation files aren't used yet: the
game poses the characters by code.

![The four models](../../docs/previews/meshy_imports.png)

In the game, posed by code as the game poses them (Cal at the wheel; June and the rider standing):

![Posed](../../docs/previews/meshy_posed.png)

| File | What it is | Triangles | Textures |
| --- | --- | --- | --- |
| `characters/cal.fbx` | Cal, rigged (Unity humanoid bones, 66), relaxed A-pose, 1.70 m as exported | 17,374 | colour, normal, roughness, metallic at 2048, inside the FBX |
| `characters/june.fbx` | June, rigged the same way | 5,532 | the same |
| `characters/gang_rider.fbx` | Rust Saints rider, rigged the same way (71 bones: 5 extra for the bandana and goggles) | 5,350 | the same |
| `characters/*_animations.fbx` | The same rigged character with Meshy's animation set (Walking, Running, Hit_Reaction_1 and others; see below) | as above | the same |
| `cars/vance_stallion_gt.glb` | Cal's car, textured, not rigged (converted from Meshy's FBX with `tools/blender/meshy_fbx_to_glb.py`) | 29,554 | colour, normal, metallic-roughness at 2048, inside the GLB |

Animation clips:

- `cal_animations.fbx`: Walking, Running, Hit_Reaction_1, falling_down, Quick_Step_and_Spin_Dodge, Right_Jab_from_Guard, Right_Upper_Hook_from_Guard, Spartan_Kick, Shot_in_the_Back_and_Fall
- `june_animations.fbx`: Walking, Running, Hit_Reaction_1, Punch_Combo, Spartan_Kick, Shot_in_the_Back_and_Fall
- `gang_rider_animations.fbx`: Walking, Running, Hit_Reaction_1, Right_Jab_from_Guard, Boxing_Guard_Right_Straight_Kick, Double_kick_forward, Spartan_Kick, Shot_in_the_Back_and_Fall

Left out: Meshy's rigged export of the car (a car takes no skeleton; its wheels are split off in Blender) and the
loose texture PNGs, which are already inside the model files.
