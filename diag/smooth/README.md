# Trees, bushes and corn popping: before (4d3f0b6 code) and after (art 0a517b7 + ebb873d)

Fixed Linux player, GL (llvmpipe), tier 1. **Before** is the branch at ccfabae, the same game code as 4d3f0b6, plus the same drive capture; **after** is art ebb873d merged (8f4c926). The robot driver drives Level 3 in the real sim (attract), from s=370 to 953 m at about 115 km/h for 18 s. Every frame is saved at 30 fps, at 960x442. The sim is deterministic, so both runs follow the same path frame for frame.

- `drive_before_top_after_bottom.mp4`: both runs, before on top.
- `pops/`: where one run changes suddenly between two frames and the other doesn't. Per 20x20 px tile: the change from frame i to i+1 in one run minus the same change in the other. See `pops_compare.txt`, and the crops (frame i | frame i+1, x4).
- `fade/`: the crossfade bands. The car is placed so the chase camera stands 150, 190, 230 and 630 m from a cottonwood and 60, 75 and 90 m from a bush. Each has the game's frame and a zoomed frame taken from 15 m up.
- `trample_corn_raised_ebb873d.jpg`: the corn lane with ebb873d's longer crushed plants.
- `logs/`: per-frame logs, performance and the crossfade/break logs.
