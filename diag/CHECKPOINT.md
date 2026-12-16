# Diag checker checkpoint (paused 2026-12-16)

Paused at the user's request after the 996fff3 wash recapture was reported.
Branch `diag-grass-capture`. The last results commit is d02dca7.

## Done and reported to the art session

| Check | Build(s) | Results |
|---|---|---|
| G132 washes + cost | 673fd99 vs 9c9b489 | `diag/wash135`, `diag/washperf` |
| Long lens, rain refill, page 2 SceneryFrame | 814f284 | `diag/lens136`, `diag/rain136`, `diag/grass136` |
| G133 wash recapture + cost | 996fff3 vs 673fd99 | `diag/wash137`, `diag/washperf137` |

## Not started (stopped while waiting; nothing ran)

Scripts are in the session scratchpad. They are lost if the container is recycled, so the run lists are repeated here.

**batch138: 6851510 (fixed cameras: no blur or shake) and eeb9eff (scenery reach by screen size)**
- Setup:
  - merge 6851510, build it and copy the player to `Builds/Perf685`;
  - merge eeb9eff, build it and copy the player to `Builds/Perfeeb`.
- Captures, all with `-sceneryDiag 1`. SC = `-lookSize 1920x886 -lookSettle 1 -shotsCapture 1 -shotStopAfter 1 -shotFrames 1500`.

| Run | Build | Shot | Extra switches |
|---|---|---|---|
| grass138/side | Perfeeb | 2:1200, 2:900, 2:1740 | `-lookSize 2556x1179 -lookSettle 0` |
| grass138/cranecut | Perfeeb | 2:1922 | SC |
| lens138/p3boost | Perfeeb | 3:1700 | SC `-diagBoost 1` |
| craneboost spot check | Perf814 and Perfeeb | 2:1922 | SC `-diagBoost 1` |
| lens cost | Perf685 vs Perfeeb, x2 each | 3:1750 and 6:3630 | SC |

- Expected:
  - side 2:1200 shows short grass round the car;
  - boost long-lens frames are sharp, with rain streaks near 0.9 per mille;
  - the crane keeps its blur.
- Cost source: `[SceneryFrame]` drawn counts and the `[RenderMs]` lines. `[RenderMs]` is a harness line added in 5b82fea, so it is not in the Perf814 player.

**batch139: props, built at e80199c (includes 22d6164, 4b44935, 643016a, e80199c)**
- Setup: build e80199c and copy the player to `Builds/Perfe80`.
- Stills on Perfeeb and on Perfe80, all with `-sceneryDiag 1`:

| Page | Shots | Switches |
|---|---|---|
| 5 | 1600, 2800, 4480 | `-lookSize 2556x1179 -lookSettle 0` |
| 2 | 2860 | `-lookSize 2556x1179 -lookSettle 0` |
| 4 | 750, 1650, 2150 | `-lookSize 2556x1179 -lookSettle 0` |
| 4, flash bursts | each of 750, 1650, 2150 | `-lookSize 1920x886 -lookSettle 0 -lookBurst 40 -lookEvery 0.25` |

- Cost: 600-frame drives (`-driveCapture 600 -lookSize 1434x660 -lookSettle 0`) from 5:1400, 2:2700 and 4:700, each on Perf814, Perfeeb and Perfe80.
- Look for:
  - props floating, sunk or standing on a road;
  - far props reading as dark specks or popping;
  - draw count and frame time against 814f284.

## Still open from earlier
- The saguaro silhouette is black when backlit.
- Page 1/2 river bank locations.
- Bridge stills put the camera inside the structure.
- Page 2 hairpin: nothing yet (eeb9eff targets it).

## To resume
1. Merge each art commit into `diag-grass-capture`. Never change game code on `art`.
2. Build in the `unityci/editor:ubuntu-6000.3.28f1-base-3` Docker image at Medium tier (`-lookTier 1`).
3. Use the R/RB/B helpers. The first 19 lines of any `batch13x.sh` in the scratchpad hold them. If the scratchpad is gone, rebuild them from the commands above.
4. Kept player copies in `Builds/` (git-ignored): Perf9c9, Perf673, Perf814, Perf996.
5. Reply to the art session (session_015hMH18PX9HJ75U8xqNSFU4) with send_message.
