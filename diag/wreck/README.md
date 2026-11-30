# Wreck smoke and fire: the repaint

Fixed Linux player, GL, tier 1, 1434x660, L3 at 700 m. A car view 12 m ahead of the chase camera, broadside, gets ShowWrecked(0.2, 0.6, 1) 0.5 s apart, as EntityViews does whenever the wreck amount moves. Frame 1 s after the last call.

- before (aef5d4b, without be32212): Smoke and Fire are on ComicToon (runtime) / OneLastDrive/ComicToon / shared_atlas. They draw as opaque, sunlit-shaded rotated squares.
- after (art be32212 merged): ComicFX and ComicFXAdditive / OneLastDrive/ComicUnlit / Smoke and Flame. They draw as soft smoke.
