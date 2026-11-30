# Zombies at the car: art 9ff20b5

Linux GL player (llvmpipe), tier 1, 1434x660. Art's own Parked handbrake; the branch change is dropped.

-lookSettle now reaches the player. The diag runner used to pass a fixed -lookSettle 4 ahead of each shot's own options, and Arg() takes the first match. Each logs/*.txt starts with the `shots at` line, which shows the settle in use.

- `crowd/`: settle 14 (sim 14.03 s at the first frame).
- `riders/`: settle 1.5.
- `ram/`: 3:780 and 3:320 at settle 4, every 0.1 s.
- `ram_settle0.2/`: the same at settle 0.2. The car is still accelerating from rest (2 to 17 m/s) and reaches no zombies.
- `heroes_chase/`: 8:900 and 3:700 in the chase camera.
- `heroes_orbit/`: 8:900 orbited at 3.2 m.
- `sheets/z2_crops.jpg`: full-size crops of the crowd and the riders.
