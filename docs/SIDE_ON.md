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

The rig frames the car where it is drawn (`SideRig.Along`, the drawn car's place along and across the road), not where
the simulation's latest step put it. The car is drawn between the last two 60 Hz steps (`DriveSession`), so it moves by
each frame's time; a camera standing at the latest step moves a whole step or none. The owner's recording of
11 Dec 2026 showed what that did: the car jumped about 0.2 m forward and back across the screen whenever a frame ran a
few milliseconds long, and in the drift cue's slow motion (a quarter speed, a step every fourth frame) it crept forward
and snapped back a whole step 15 times a second, in the air off a crest too. The Panel Run's camera (`PanelRig`) does
the same. The drift shot's tilt follows how hard the car is turning and eases from side to side; it used to flip in a
frame whenever the slide changed direction.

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

### The drift cue

The owner asked on 2 Dec 2026 (by way of the checker) for a prompt before each turn: slow motion and a ripple on
DRIFT. A tap stops the slow motion and drifts the car. With no tap in about two seconds, time runs on and the bend
plays without the drift. On 10 Dec 2026, after a playtest where the cue missed curves and the car slid off an S-bend:
"Whenever there is a curve assist the drift. The drifts at multi-continuous curves is not rightly done."

`Core/DriftCue.cs` runs it, and `LevelSim.DriftCue` holds it.

- **Which curves.** Every curve of the main road that turns it 12 degrees or more, up to 400 m wide
  (`RoadBends.Find`): 12 on page 2 and 9 on page 5. (It was only bends tighter than 75 m. The wider ones went uncued
  and were run off the road flat out.)
- **Runs.** Curves less than 50 m apart, like an S-bend's, are one run: one cue, and one tap drifts the lot. (Each
  curve was its own; the second came while the first was still held, went uncued, and the car slid off on it.) Page
  2 has 9 runs, page 5 has 9.
- **When.** Early enough that the wait, the braking down to the run's speed, and a moment to catch the slide all come
  before the turn-in: about 0.85 s of driving, plus 3 m, plus the braking distance.
- **No cue** when the car is under 14 m/s, off the main road, in the Panel Run, at a fuel stop or a hold. With DRIFT
  already down there's no need to ask: the drift is held straight away. A tap after the cue ran out, or with no cue,
  still drifts the run.
- **The wait.** Time runs at a quarter (`DriftCue.Slow`) for up to 2 real seconds (`DriftCue.Wait`), which is
  half a second of the game. `DriveSession` sets `Time.timeScale` from `DriftCue.TimeScale`, so the dead, the dust
  and the camera slow with it. The HUD lights DRIFT and sends rings rippling out from it (`Hud.Ripple`).
- **A tap.** A DRIFT press counts even if it falls between two steps of the sim (`PlayerCommands.Drift`, latched by
  `InputRouter`). It ends the slow motion at once. The drift is held for the player to the run's end
  (`DriftCue.Holding`), and the HUD keeps DRIFT lit while it is.
- **The assist's speed.** While it holds the drift, the throttle eases off and the brake comes on as the car runs over
  what the slide can carry round the run's curves still to come (`DriftCue.DriftSpeed`). A slide turns the car's path
  by at most half its drift grip a second (grip x sin(2 slip) / 2 at the 0.75 rad of slip `SideSteer` allows). So a
  curve of radius r is taken at half the grip times r: about 14 m/s for page 2's 24 m hairpins in the Stallion, and
  38 m/s for page 5's 70 m bends in the Kestrel. At 0.6, the 70 m curves reached the shoulder. The car's handling is
  untouched: the assist only works the pedals, as a player would.
- **Knocked to a crawl.** A ram or a crash that drops the car under half the slide's speed (and under the cue's
  14 m/s) lets the hold go, and the car drives on. Held at a crawl, the handbrake's drag kept it slow and it turned on
  the spot: the RV never got past page 2's S-bend, and the RV and the Bulwark never finished page 5 (lab, 12 Dec 2026).
  DRIFT pressed again holds it again.
- **No tap.** Time runs on and the bend is taken as the wheel takes it, braked or run wide.

The chase pages and the Panel Run have no cue.

Photos: a landmark is in the viewfinder when it is across the road, abreast of the car or a little either way.

On every level, side-on or not, a slide (drifting with the car well across its line) fills the Rush meter as rams
do, and each one starts with a tyre squeal and a "SKRRRT" in the air.

## The levels

| Level | Look | Type | What's on the road |
| --- | --- | --- | --- |
| **2. Silence: Pontiac** (`Levels/Level02Pontiac.cs`, page 2 of [NINE_LEVELS.md](NINE_LEVELS.md)) | L2's Illinois frame: the diner and water tower behind the corn, poles along the far side; Saturday dawn | Battle | The dead in the diner's car park, a nearly dry tank to fill at its pump, the corn road, a crest, three hairpins down to the Vermilion, and back past the diner into its frame. Silent: no talk, radio or music; June answers the driving ([PAGES.md](PAGES.md#page-2-silence)). |
| **Page 5, Tail-whip** (`Levels/Level05Shamrock.cs`, was Level 9) | L2's Texas frame: the shut filling station, its pumps and windmill, at the last light | Battle | The tail-whip, the fuel stop under siege and the Dust Kings' grader ([PAGES.md](PAGES.md#page-5-tail-whip)). In the Kestrel. |

## Checks

`sim/OneLastDrive.Sim.Tests`:

- `SideOnWheelTakesTheBendButNotFlatOut`: flat out runs about 16 m wide; braking holds the lane; a drift holds it and
  leaves the bend at 23 m/s, against 18.8 m/s braking.
- `Level2SideOnLeisureDriveCompletes` and `Level9SideOnBattleIsCompletable`: the robot finishes both levels.
- `EveryRoadCanBeDriftedThrough`: the robot holding the handbrake in every tight bend finishes them all.
- `ASideOnBendWaitsInSlowMotionForDriftThenGoesOnWithoutIt`: the cue comes before the bend and waits half a second of
  game time (2 s real) at a quarter speed, and an untapped bend has no slide.
- `ATapOnTheDriftCueDriftsTheCarRound`: a tap ends the wait at once, and the car slides round the bend.
- `TheDriftCueIsOnlyOnSideOnPages`: none on a chase page or its Panel Run; pages 2 and 5 have bends cued.
- `EveryCurveOfASideOnPageIsCuedAndDriftedRoundOnTheRoad` (pages 2 and 5): with the gas held and a tap on each cue,
  every run is cued once and every curve is drifted with the car on the road. The widest is 4.8 m from the line, in
  page 2's S-bend, against the road's edge at 6.8 m. Page 2's S-bend takes one cue.
- `EveryCarFinishesASideOnPageWithTheDriftCue` (pages 2 and 5): all eleven cars a player can drive, tapping each cue,
  finish both pages, and on page 2 every curve stays on the road (the widest is 4.9 m, in the Kestrel). Page 5 always
  gives the Kestrel; there a light car like the Kite can still be pushed wide by a gang's bike, which isn't the drift.

The camera's steadiness (Unity check, 11 Dec 2026, `c3c5764` against `0a15ea2`): page 5, gas held, with a phone's
uneven frame times (1/60 s, ±1 ms, a 22 ms frame and then an 11 ms one every 13th). The car's place across the
screen, as a share of its width:

| Stretch | Before, largest move in a frame | After |
| --- | --- | --- |
| A straight at 150–189 km/h | 0.047 | 0.0002 |
| The drift cue's slow motion | 0.039 (a sawtooth every 4th frame) | 0.005, a smooth pan as the bend shot comes in |
| In the air off the crest at 2,400 m | 0.014 | 0.0004 |

The camera now moves 0.999 to 1.008 times the car's travel every frame, where before it moved no step or two. The drift
shot's tilt in page 2's S-bend now changes at most 0.3 degrees in a frame, where before it was 4.2.

To capture frames: the look capture (`Game/LookCapture.cs`) with `-lookBurst` and `-lookEvery` for a run of frames
through a bend. On side-on levels the robot drifts the bends by itself.
