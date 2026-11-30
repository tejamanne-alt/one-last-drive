# Page 2, first build (art 1be7798; river at bc43cf2 and d4db418)

Linux GL player (llvmpipe), tier 1, 1434x660. sheets/F2_reference.jpg is frame 2 of art/references/look/L2_colour_script.png.

- `panel_run/`: -lookShots 2:3420 -lookPanel 1 -lookEvery 1 -lookSettle 2. The panel's own screens are missing: in batch mode they are skipped, and a run with a screen (Xvfb, no -batchmode) hung after the level loaded, with no frames in 20 minutes.
- `carpark/`: 2:20, 12 frames, every 1 s.
- `hairpins/`: 2:1960, drift on.
- `river_drift/`, `river_plain/`: 2:2200, on the river build.
- `river_orbit_30m/`, `river_orbit_60m/`: the camera orbits above the car at 2:2300 and 2:2330, to find the water.
- `logs/water.txt`: -diagWater, the River mesh bounds against the car.
