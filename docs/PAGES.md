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

## Seeing it in Unity

`-lookPanel 1` on the look capture (`Game/LookCapture.cs`, [tools/look/README.md](../tools/look/README.md)):
- It drives the robot on from each shot until the page is finished, with a frame every `-lookEvery` seconds through the
  Panel Run.
- Then it freezes into the panel and takes the whole screen as the ticks come in, including the gutter, the balloon and
  the ticks.
- Start the shot a little before the page's Panel Run.
