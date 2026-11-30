# How a page works

The game is nine pages of June's sketchbook ([NINE_LEVELS.md](NINE_LEVELS.md), approved by the owner on 30 Nov 2026:
"get the best"). Every page shares the pieces on this page. What's on each page is in its level file under
`Core/Levels/`.

## The Panel Run: every page ends in its frame

A page's last stretch, from `PanelRunDef.StartS` to the end of the road (`LevelDef.EndMainS`), is its **Panel Run**:
- **The wheel steers itself** (`LevelSim.InPanelRun` hands the wheel to `SideSteer`, as on a side-on page). The player
  keeps the pedals, boost and drift, and drives or drifts the car into the picture.
- **The camera eases into the frame** (`Game/PanelRig.cs`). Over 3 s it moves from whatever camera the page has, chase
  or side-on, to the colour-script frame's composition, and holds it:
  - square to the road beside the car, on `Side` (1 the right, -1 the left);
  - `Distance` metres off the car's lane and `Height` up, with `HFov` degrees across the screen;
  - the car's wheels `CarLow` of the screen up from the bottom.

  The car's place across the frame moves from `StartX` to `CarX` by the end of the road, so it drives into its place
  in the picture. The framing is the side-on camera's (`SideRig.Rail`, one method for both).
- **The freeze** (`Game/PanelFreeze.cs`). The moment the car reaches the end of the road, time stops and there's a
  shutter flash.
  - A paper gutter closes round the frame, with an ink border and June's pencil construction lines running past its
    corners.
  - The page's caption sits top left.
  - The panel's line, if it has one, appears in a balloon over the car (page 2: June's first words; `SayInk` is how
    she says it when the page earned Ink).
  - A tap turns the page once the ticks are in. Then come the outro and the next page.

## Camera shots

A page can hold an authored camera for a few seconds as the car passes a marked metre (`LevelDef.Shots`, `ShotDef`;
`DriveSession.UpdateShot`). The camera follows the car through the shot and eases back to the page's own camera,
while the player keeps driving. There are no shots during the Panel Run.

| Shot | Where the camera is |
| --- | --- |
| **Drone** | 24 m up, a little behind and beside the car, looking down on it and what's round it. |
| **Crane** | Rises from low behind the car to 11 m up, looking down the road. |
| **Look-back** | Ahead of the car, looking back at it and what's behind it. |
| **Long lens** | Fixed 70 m up the road from where the shot starts: a 12-degree lens on the car coming. |
| **Low side** | Alongside at bumper height, close and wide. |

## Fuel stops

A page can have a fuel pump (`Overlook` with `Pump`). Stop beside it and the car holds while the tank fills, in about
2.5 s; hold GAS to pull away sooner. A pump is not a scenic stop: no talk, and nobody looks up at the sky. The robot
driver looks for the next pump from 90 m out when the tank is under half and brakes to stop at it. A page whose tank
starts low sets `LevelDef.MaxStartFuel`.

Every stop holds the car on the handbrake. On the brake pedal, a stopped car backs up (`VehicleBody`), and before
30 Nov 2026 a car "held" at a stop crept away backwards.

## The ticks

There are no points on screen while driving. When the panel freezes, three ticks come in June's margin, one by one
(`Core/Pages.cs`, `PageScore`):

| Tick | Earned by |
| --- | --- |
| **Arrived** | Finishing the page. |
| **Ink** | The page's best drift: it slid through a bend's apex, never touched a wall or another car, and lasted at least `LevelDef.InkSeconds` (2.5 s by default; page 2's held hairpin is 3). The dead don't spoil a drift. |
| **Kept** | June came to no harm: no hit taking 5% of the car or more (a brute, a barricade, a crash, a boss's ram). And she was heard at least once: the player answered her, pulled over where she asked (an overlook), or stopped for what she pointed at (a photo). |

The frame freezes as pencil (grey). Each tick earned colours it a third of the way in, so three ticks colour it in full
and fewer leave pencil showing through. The score is kept in `LevelProgress`, so a restart from a checkpoint keeps
what was earned before it.

Tests (`sim/OneLastDrive.Sim.Tests/CoreTests.cs`):
- `APageEndsInItsPanelWithTheWheelTaken`: through a 90° bend with no steering at all.
- `InkTakesALongCleanDriftThroughABend`: a 2.8 s drift counts, and the same drift with a crash in it doesn't.
- `KeptTakesJuneUnhurtAndHeard`.

## Page 2: Silence

`Core/Levels/Level02Pontiac.cs` (the script's page 2):

- **The road** is one loop of 3,980 m. It runs east out of the diner's car park, then down three hairpins to the
  Vermilion, then back west on the far side of the corn. The return leg passes 62 m from the diner, so the Panel Run's
  frame sees the diner and its water tower across the corn. The diner faces that road.
- **The car park** (0 to 740 m) has the dead in the lot. The road swings through the lot round the pump island, where
  a drift clears them, then past the working pump. The tank starts at 18, about 1.3 km of driving, so you have to stop
  and fill it. A drone shot plays over the fight.
- **The silence rule** (`LevelDef.Silent`, `SilenceRule` in `Core/Pages.cs`):
  - No talk, barks, radio or music.
  - The HUD is cut to a fuel needle, which flashes when a pump is in reach with the tank under half.
  - A clean drift of a second or more makes June look up from her sketchbook at Cal. A crash makes her look away out of
    her window.
  - Three clean drifts in a row and she draws something in the top-left corner: the car, a cow, Cal's frown, the water
    tower, the diner's sign. A drawing counts as her being heard, for the Kept tick.
- **Ink** takes a three-second drift: the third hairpin over the river, held.
- **The Panel Run** runs from 3,530 m to the end of the road at 3,980 m.
  - The camera ends 12.5 m from the car's lane, 2 m up, with a 50-degree lens.
  - At the freeze the car sits at 0.45 across the frame, its wheels 0.16 up.
  - The diner is 25 m behind and 62 m beyond the road, and the water tower stands to its right.
  - The panel's caption is "Pontiac, Illinois. Saturday, 06:45". June's first words: "You drive like a grandma."
    With Ink: "...A fast one."
- **Every page's time and place** (`LevelDef.IntroCaption`) shows at the top of the screen for its first six seconds.
- **The light** is the Illinois palette at dawn (`Palette.For("illinois", Dawn)`).
- **The Vermilion** runs north to south past the outside of the third hairpin ([WORLD.md](WORLD.md#the-land-coreLandcs-coreLandMeshcs)).
  Its water is 2.5 m under the hairpin's road and 22 m from the road's middle, so the hairpin hangs over it.
- **Test:** `PlaythroughTests.Page2SilenceIsCompletable`. The robot refuels at the pump, finishes in about 2.3 minutes,
  says nothing, and earns all three ticks (a 4.1 s best drift).

## Seeing it in Unity

`-lookPanel 1` on the look capture (`Game/LookCapture.cs`, [tools/look/README.md](../tools/look/README.md)):
- It drives the robot on from each shot until the page is finished, with a frame every `-lookEvery` seconds through the
  Panel Run.
- Then it freezes into the panel and takes the whole screen as the ticks come in, including the gutter, the balloon and
  the ticks.
- Start the shot a little before the page's Panel Run.
