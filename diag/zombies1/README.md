# Zombies at the car: art ca46afe

Linux GL player (llvmpipe), tier 1, 1434x660. Frames are named `L3_<metres>_<burst>_a<orbit degrees>`.

- `crowd_reversing/` and `riders_reversing/`: the commands as given, on art's code. The staged car reverses at about 12 m/s, because Parked sends Brake = 1 and VehicleBody treats brake at low speed as reverse.
- `crowd_held/` and `riders_held/`: the same commands with the branch-only change. Parked holds the handbrake instead, so the car stands still.
- `ram_1600/`: 3:1600 has no horde on the road. `ram_horde/` is 3:720 and 3:260. `ram_close/` is 3:320 and 3:780, every 0.1 s.
- `logs/*.txt`: `[ZombieDiag]` lines give the sim time, the car's position and speed, and the state, distance, place and latch slot of every zombie within 15 m.
- `sheets/`: contact sheets, plus `z1d_crops.jpg` with full-size crops.
