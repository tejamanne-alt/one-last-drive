# Side-on (2.5D) levels

The owner, 30 Nov 2026: "make some levels 2.5D with same controls but without steering. Exactly the same as in the L2
Look art reference. By the way this 2.5D also should have drift-able roads with curves and make the cinematic camera
views when there are curves and when drifting."

A level is side-on when its `LevelDef.View` is `ViewStyle.Side`. The road, the car, the physics and the world are the
same as in every other level; only the camera and the wheel change. Levels 2 and 9 are side-on so far.

## How it looks

The colour script (`art/references/look/L2_colour_script.png`) shows the car side-on, small in the lower middle of a
wide frame, driving left to right with the country and the sky behind it. `Game/SideRig.cs` films three shots and
blends between them:

| Shot | When | Where the camera is |
| --- | --- | --- |
| **Alongside** | On the straights | 21 m off the car's lane, on the right of the road, 2 m above it, with a long lens (36 degrees across the screen, wider with speed). The car's wheels sit 30% up the screen. It stands a little ahead of the car, more so with speed, so the player sees the road coming. |
| **Trackside** | Through a bend (`Core/SideView.cs`, `RoadBends.Find`: tighter than 180 m and turning 25 degrees or more) | It cranes up to a spot on the camera's side of the bend's apex: inside a right bend, outside a left one. It turns to follow the car in, round and out, and zooms to keep the car's size, so the player sees the bend's shape before the car is in it. |
| **Drift** | While the car slides (drifting with more than 10 degrees of slip) | Low and close at the car's front quarter, looking back at it as it slides sideways, the frame tipped a few degrees into the slide. |

`ChaseCamera` takes the pose from the rig. The fixed shots (the overlook), the shake and the foliage's sightline cut
(the corn and grass between the camera and the car dissolve) stay `ChaseCamera`'s.

Nothing tall stands between the camera and the road: `LandDef.OpenSide` names the camera's side, and on that side the
land plants no corn walls, no tall verge grass and no fence-line rocks or cedars. The scenery plan (farms, trees) keeps
60 m clear of it. A side-on level puts its own buildings, poles, corn and landmarks across the road.

## How it plays

The controls are the same, without steering: GAS, BRAKE, BOOST, DRIFT (and PHOTO and RADIO on leisure drives). On a
phone, DRIFT moves under the left thumb, as big as a steering button, and the right thumb keeps the pedals.

`Core/SideView.cs`, `SideSteer`, holds the wheel:

- It keeps to the right-hand lane through the bends.
- It swings for fuel and scrap near the lane, into the thick of a crowd of the dead (the player can't aim), and round
  wrecks, brutes and bloaters.
- It turns no harder than a player's thumb may (`VehicleBody.ThumbSteer`, about 18 m/s² across). A bend taken too fast
  runs wide into the verge and the fence, which scrapes and slows the car.
- With DRIFT held it turns as hard as a drift lets it and holds the nose inside the bend by the slip the bend needs.
  The car slides round on its line and leaves the bend faster than braking would.

Photos: a landmark is in the viewfinder when it is across the road, abreast of the car or a little either way.

On every level, side-on or not, a slide (drifting with the car well across its line) fills the Rush meter as rams
do, and each one starts with a tyre squeal and a "SKRRRT" in the air.

## The levels

| Level | Look | Type | What's on the road |
| --- | --- | --- | --- |
| **2. Silence: Pontiac** (`Levels/Level02Pontiac.cs`, page 2 of [NINE_LEVELS.md](NINE_LEVELS.md)) | L2's Illinois frame: the diner and water tower behind the corn, poles along the far side; Saturday dawn | Battle | The dead in the diner's car park, a nearly dry tank to fill at its pump, the corn road, a crest, three hairpins down to the Vermilion, and back past the diner into its frame. Silent: no talk, radio or music; June answers the driving ([PAGES.md](PAGES.md#page-2-silence)). |
| **9. Shamrock to Amarillo** (`Levels/Level09ShamrockToAmarillo.cs`) | L2's Texas frame: the shut filling station, its pumps and windmill; midday | Battle | Crowds of the dead to plough through, runners, a bloater, a wreck field, two crests to fly, an oil field. Back in the Stallion: the forced switch takes it out of storage as it was left. The Dust Kings' convoy and boss in the design aren't built yet. |

## Checks

`sim/OneLastDrive.Sim.Tests`:

- `SideOnWheelTakesTheBendButNotFlatOut`: flat out runs about 16 m wide; braking holds the lane; a drift holds it and
  leaves the bend at 23 m/s, against 18.8 m/s braking.
- `Level2SideOnLeisureDriveCompletes` and `Level9SideOnBattleIsCompletable`: the robot finishes both levels.
- `EveryRoadCanBeDriftedThrough`: the robot holding the handbrake in every tight bend finishes them all.

To capture frames: the look capture (`Game/LookCapture.cs`) with `-lookBurst` and `-lookEvery` for a run of frames
through a bend. On side-on levels the robot drifts the bends by itself.
