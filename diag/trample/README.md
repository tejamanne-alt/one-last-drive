# Trampling (art 986b8ad) and the night camera (625c575)

Art 986b8ad merged, fixed Linux player, GL, tier 1, 1434x660. The sim is held, and the car is moved 0.35 m per frame. Each frame runs DriveSession.Render, so StampPlants presses the footprint as in play.

- Corn: from the road (s=761, d=+3) through the corn wall at s=791 (edge 15.2 m out) to s=797, d=+35.2, about 20 m past the edge. Frames: chase, and a raised side view (12 m off the lane, 9 m up).
- Verge grass: from s=716, d=-2.5 to s=738, d=-11.5. Frames: chase and raised.
- Restart: a fresh session on the same level (the next level start), with the same raised corn view.
- nightcam_L8_900: the standard look capture at L8 900 m.

The trample log shows _OLD_TrampleArea live during the drive, zero after Dispose (the menus), and a new map at the restart.
