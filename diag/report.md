# Grass, tufts, corn, cedar and rocks missing on iPhone (L3, L8): diagnosis

Branch `diag-grass-capture` (diagnostics only, not for `art`). The branch is art at 0b64e09 (merged in 72452e6), plus:
- `[SceneryDiag]` logging in SceneryView.
- Three DIAG lines in LookCapture.
- `Editor/DiagLinuxBuild.cs`.

## Root cause

`ComicFoliage` (the shader for every part named `Leaves*`) had no material asset. Its material was created only at runtime (`new Material(shader){enableInstancing=true}`). With the project's default "Instancing Variants: Strip Unused" setting (`m_InstancingStripping=0`; GraphicsSettings.asset is untracked), a player build keeps the `INSTANCING_ON` variants only for shaders that a material asset uses with instancing on. So the build dropped ComicFoliage's instancing variants. As a result, every `Graphics.RenderMeshInstanced` call with leaf-card parts drew nothing on device:
- verge_grass, prairie_grass, grass_tuft and grass_tuft_prairie
- corn_patch
- the crowns of tree_cedar and tree_cottonwood

The editor never strips variants, so editor Play mode can't show the bug. Trees that did draw on the phone are the obstacle trees, which are separate GameObjects drawn without instancing. The parent's fix 1f6d224 (`ComicFoliage.mat` with instancing on) solves it.

Shader variants, from the Linux build log ("Full variant space → After built-in stripping"):

| Shader / pass | Unfixed build | Fixed build |
| --- | --- | --- |
| ComicFoliage FORWARD | 16 → 4 | 16 → 8 |
| ComicFoliage FORWARD_ADD | 10 → 5 | kept |
| ComicFoliage SHADOWCASTER | 4 → 2 | kept |
| ComicToon FORWARD (has ComicToon.mat) | 16 → 8 | 16 → 8 |

## What draws

Draw counts per shot: `draw_counts.txt` in each folder.

| Build | Grass and tufts | Corn | Tree crowns (scenery) | Scenery rocks (L8) | Frames |
| --- | --- | --- | --- | --- | --- |
| Editor, tier 0 | yes | yes | yes | yes | `tier0/` |
| Linux player, unfixed, tier 0 | **no** | **no** | **no** (bare trunks) | **no** | `player_unfixed/` |
| Linux player, fixed (ComicFoliage.mat), tier 0 | yes | yes | yes | yes | `player_fixed/` |
| Linux player, fixed, tier 1, default shots | yes | yes | yes | yes | `lookTest_player_tier1/frames/` |

The instance counts sent to RenderMeshInstanced are the same in all builds. Below they are given as lod0/lod1/lod2, then the number within 40 m:

| Shot | Kind | Instances | Within 40 m |
| --- | --- | --- | --- |
| L3_350 | verge_grass | 8/25/270 | 8/11/0 |
| L3_350 | grass_tuft | 17/92/1539 | 17/92/27 |
| L3_350 | corn_patch | 0/16/901 | 0 |
| L3_350 | rock_granite | 4 | 0 |
| L3_900 | verge_grass | 4/37/435 | 4/24/0 |
| L3_900 | grass_tuft | 16/89/685 | 16/89/16 |
| L3_900 | corn_patch | 0/15/937 | 0 |
| L8_940 | prairie_grass | 10/34/632 | 10/19/0 |
| L8_940 | grass_tuft_prairie | 21/245/1469 | 21/245/43 |
| L8_940 | tree_cedar | 1/2/20 | 0 |
| L8_940 | rock_large | 47 | 0 |
| L8_940 | rock_small | 128 | 0 |
| L8_2400 | prairie_grass | 14/50/401 | 14/32/0 |
| L8_2400 | grass_tuft_prairie | 17/288/1423 | 17/288/53 |
| L8_2400 | tree_cedar | 0/4/50 | 0 |

So nothing is culled or left out of the plan: the draws are submitted and produce no pixels.

### Logs

The editor import and run logs show none of the following:
- `Missing model`
- `[OneLastDrive]` warnings
- shader errors or warnings
- texture or FBX import errors

All imports of the seven models complete. The only exception is Unity's own QuickSearch indexer (`ArgumentOutOfRangeException`, editor-only, harmless). The player logs show `supported=True inst=True` for every part's material. Nothing at runtime reports the missing variant.

## Not explained

The scenery rocks (rock_large, rock_small; rock_granite on L3 is out of view) use ComicToon. ComicToon's variant counts are the same in both builds, yet the rocks were missing in the unfixed player and draw in the fixed one. One untested guess is that the failed foliage draws earlier in the same render loop break the GL state. Either way, the fix brings them back.

## Look test

The look test ran on the fixed player at **tier 1**, on the default shots 3:700, 3:1600, 3:4200, 8:900 and 8:2400, at 1434x660. The outputs are in `lookTest_player_tier1/`: summary.md, look_test.json, look_test_day.jpg and look_test_night.jpg.

| Frame | Match | Close | Off | Off measures |
| --- | --- | --- | --- | --- |
| L3_700 | 9 | 0 | 3 | shadows (L* p5), highlights (L* p95), contrast |
| L3_1600 | 8 | 2 | 2 | highlights (L* p95), contrast |
| L3_4200 | 10 | 0 | 2 | highlights (L* p95), contrast |
| L8_900 | 4 | 0 | 8 | palette, shadows, middle, highlights, contrast, red-green, ground band, detail |
| L8_2400 | 4 | 0 | 8 | palette, shadows, middle, highlights, contrast, red-green, ground band, detail |

23 measures were off in all.

## Could not be run

- **No iOS or Metal device test.** All runs used a Linux GL player and the Linux editor in Docker, on Mesa llvmpipe software rendering. The Linux player build strips variants the same way the iOS build does, which is why it reproduces the bug.
- **Tier 2 (High) at any size.** On this 4-core software renderer, tier 2 never finished a frame. The editor ran over 1 h at 2868x1320 and 30 min at 1434x660. The fixed player ran 30 min at 1434x660. All were stuck on the first frame and I killed them. The likely cost is 4 shadow cascades over tens of thousands of alpha-tested grass instances, rendered on the CPU. So the look test was run at tier 1 instead of tier 2.
- The rock question above is not investigated further.
