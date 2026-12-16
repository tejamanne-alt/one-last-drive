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
  - `Distance` metres off the car's lane and `Height` up, with `HFov` degrees across the screen. With a `Reach` it
    stands no further than that from the road's middle, and the wheel holds the car in the far lane
    (`PanelRunDef.Lane`), so the camera stands on the road (page 3: inside the bridge's truss);
  - the car's wheels `CarLow` of the screen up from the bottom.

  The car's place across the frame moves from `StartX` to `CarX` by the end of the road, so it drives into its place
  in the picture. The framing is the side-on camera's (`SideRig.Rail`, one method for both).
- **The freeze** (`Game/PanelFreeze.cs`). The moment the car reaches the end of the road, time stops and there's a
  shutter flash.
  - A paper gutter closes round the frame, with an ink border. No pencil construction lines run past its corners any
    more (owner, 3 Dec 2026: "remove the pencil construction lines from the end-of-page panel").
  - The page's caption sits top left.
  - The panel's line, if it has one, appears in a balloon over the car (page 2: June's first words; `SayInk` is how
    she says it when the page earned Ink).
  - A tap turns the page once the ticks are in. Then come the outro and the next page.

## Camera shots

A page can hold an authored camera for a few seconds as the car passes a marked metre (`LevelDef.Shots`, `ShotDef`),
while the player keeps driving. There are no shots during the Panel Run.
- `Core/ShotCamera.cs` says where each camera stands and looks; `DriveSession.UpdateShot` draws it.
- A shot that follows from behind or above (drone, crane, low side) eases in and back to the page's own camera. One
  ahead of the car or at a fixed spot (look-back, long lens, trackside) cuts in and out: eased, it flew through the car.
- An eased shot blends by where the car sits in each view, not by the point each looks at, so the car slides from its
  place in one view to its place in the other and never leaves the frame on the way (`ChaseCamera.Aim`, `Look`).
- `PlaythroughTests.EveryShotSeesTheCar` drives every page with the robot and checks every frame of every shot: the car
  inside a 16:9 frame and clear of its edges, not behind the land or a prop, and behind other cars for no more than a
  tenth of the shot.

| Shot | Where the camera is |
| --- | --- |
| **Drone** | 24 m up, a little behind and beside the car, looking down on it and what's round it. |
| **Crane** | Rises from 4 m up behind the car to 11.5 m, tilting down with it: the car 10 degrees under the middle of the frame, the road ahead above it. |
| **Look-back** | Ahead of the car, looking back at it and what's behind it. |
| **Long lens** | On the road ahead, as far as the car goes in the shot and 60 m more (at least 100 m): a 12-degree lens on the car coming. Or at a marked spot (`AtS`, `AtD`, `Height`), as page 3's stands just behind the toll's barricade. |
| **Low side** | Low on the right, 4.2 m out and 6.5 m back, looking up the road past the car. |
| **Trackside** | A camera standing at a marked spot by the road (`AtS`, `AtD`, `Height` up, a `Fov` lens at its widest), turning to follow the car past it. |

A long lens or a trackside camera is placed as its shot starts (`ShotCamera.Spot`). It rises until it sees the car over
the land and the props on it from anywhere across the road, out to the verges, that the car will drive in the shot at
its speed. Props are met exactly, and a post or sign under a metre across is let be. A long lens also sees over the
verges' tall grass, 1.4 m of it from 0.5 to 5 m past the shoulders, while the car is on the road: across page 6's
switchbacks the grass hid all of the car but its roof (LEARNINGS G124). It closes in on a far car, showing
at most `ShotDef.Frame` of height at it: 10 m by default, the car about a fifth of the frame's height. Page 2's river
shot and page 5's forecourt show 22 m, to keep the scene round the car; page 9's last bend shows 14 m, to keep the
Prelate rolling beyond the car. A fixed camera's shot is over early once the car is nearer than its widest lens holds
all of it (`ShotCamera.Over`, 31 m for a long lens). A long lens past a wall across the road would have to stand high
to see the car up to it, so it stands just behind the wall instead (LEARNINGS C12). Its frame is only a few degrees tall, so a horde on the
road between it and the car stands far enough from it to be seen whole, not cut off at the chest by the frame's foot
(`PlaythroughTests.LongLensSeesTheDeadWhole`; page 3's toll horde stands at 1,915 m, 80 to 100 m from its lens).
A camera standing by the road (`ShotCamera.Stands`: long lens and trackside) has none of the speed blur, the boost's
blur or the car's shake, which belong to a camera going by with the car (boosting, page 3's lens was ghosted;
LEARNINGS C12).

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

## The spread

The level select is the colour script (docs/NINE_LEVELS.md: "The menu is the spread. The 3x3 colour script is the
level select, the save file and the trophy case"). It's built into `GameFlow.DrawLevelSelect`.

- **The grid:** each page sits in its frame's place on the colour script. Pages 5 and 6 swap frames: page 5 is frame
  6, Shamrock, and page 6 is frame 5, the caprock.
- **Pencil until it's done:** a page you haven't driven to its end is a pencil sketch of its frame. A finished page is
  coloured by its best ticks: one tick a third of the way, three in full ("fewer leave pencil showing through"). The
  ticks are drawn in red pen in the panel's corner.
- **Choosing a page:** tap a panel, or move with the arrows (up and down a row, left and right a panel) and press
  Enter. BACK returns to the title.
- **The save file:** each page's best ticks are kept in the save (`SaveGame.Ticks`), written when the panel freezes.
- **The trophy case:** under the grid, how many pages are drawn and ticks earned, out of 9 and 27. With everything:
  "The whole road, in colour."
- **The pictures:** `Resources/Pages/colour_script.jpg`, the colour script (`art/references/look/L2_colour_script.png`),
  and `colour_script_pencil.jpg`, the same drawn in pencil on warm paper. `tools/spread/make_pencil.py` makes both;
  run it again when the frames are repainted (`python3 -I tools/spread/make_pencil.py <sheet.png> <colour.jpg>
  <pencil.jpg>`).

## Page 1: The long way out

`Core/Levels/Level01Skyway.cs` (the script's page 1). The chase camera; the Stallion.

- **The road** is 4,600 m. The South Side's streets (0 to 840 m) come first, with two corners to drift. Then the
  jam (840 to 2,270 m), the ramp (2,270 to 2,510 m), an S down to the toll plaza, and the high bridge
  (`LevelKit.Bridge`) from 3,050 m, climbing 24 m over the Calumet River to the end.
- **It starts in motion** (`LevelDef.StartSpeed`, 16 m/s), the dead in the street. Kessler is on the radio: the
  Santa Monica pier, sunset on Sunday, fifty hours. The comic page before it is The Find and The Hire (`l1_intro`).
- **No tutorial text.** The survivors painted their own instructions on the road (`LevelKit.Words`, white road
  paint): "GO WEST", "BRAKE" at the jam, "FLOOR IT" at its first open stretch, "HANDBRAKE" and an arrow at the ramp.
  Cal reads each out; June, in the back, says nothing.
- **The jam:** four lanes of abandoned cars all facing you. A row every 14 m, with a gap that moves a lane at a time
  to weave through, and now and then a second gap. Runners and shamblers are among them. A crane rises over the jam
  at its start.
- **The ramp:** a tight bend round a jackknifed truck, drifted. **The bridge:** open road, the chaos falling away;
  June turns and looks back. A look-back shot at 3,600 m.
- **The Panel Run** runs from 4,100 m to the end of the road at 4,600 m, at the top of the bridge.
  - The road ends heading north-north-east, so the panel's camera, on the car's right, looks west-north-west (295°).
    The sun sets in the west at 0.14 across. The city's towers, the horizon's skyline at 285° to 325° (until Chicago
    has a model; [MODELS_NEEDED.md](MODELS_NEEDED.md)), run from 0.37 to 0.91
    (`CoreTests.Page1EndsOnTheBridgeWithTheSkylineAcrossTheFrame`).
  - The camera ends 13 m from the car's lane, 2.6 m up (over the near parapet), with a 70-degree lens. The car is at
    0.42 across, its wheels 0.2 up. The ground is 25 m below the deck.
- **The light** is a Friday sunset over a burning city (`Palette.For("chicago", GoldenHour)`): a lilac-grey sky going to a
  smoky orange low in the west, the sun 4 degrees up, a warm brown haze for the skyline to stand in.
- **The look, 1 Dec 2026** (the owner's recording beside frame 1): the haze is a lilac grey from 250 m to 6 km, not
  a brown from 80 m that buried the city, and the sky lighter, as frame 1's. The skyline's towers draw as towers, not
  spikes (see WORLD.md, "A city's skyline").
- **The city burning, 14 Dec 2026** (the owner: "an artful escape"): downtown stepped and varied, with masts and lit
  rooms, a lower block behind it, the Calumet's mills and stacks against the sun at 246° to 281°, five columns of
  smoke bending north on the wind, and fires glowing along the city's foot (WORLD.md, "Steel mills", "A burning
  city").
- **The city's streets, 14 Dec 2026:** frame 1 has brick streets from the Skyway out to the towers, where the panel
  showed green fields. Chicago's grid now runs from 50 m off the road to 1.5 km (`LandDef.CityFrom`/`CityTo`,
  `TownPlan.LayCity`): blocks of 100 by 200 m, each side a row of red or buff brick two- and three-flats with
  greystone bays, back porches and chimneys (`city_flats`, `city_flats_buff`), or a row of brick bungalows with
  their garages on the alley, each lot's its own (`city_bungalows`, `city_bungalows_b`), by neighbourhood. Six-storey blocks with water tanks on their roofs
  stand on the corners of the half-mile streets (`city_block_tall`), works with sawtooth roofs and brick stacks and
  tank farms line the Calumet (`city_hall`, `city_tanks`), street trees, and a park now and then. Beyond 1.5 km the
  horizon is low roofs, not trees. No corn grows on a city page. About 6,850 blocks, 0.2 million triangles in view
  at the Medium tier (`CoreTests.Page1sCityFillsTheGroundBetweenTheRoadAndTheTowers`).
  Between the rows the ground was one bare grey plain; it now has the streets the rows face, with their parkways and
  walks, the alleys the garages open on, and worn grass yards (`OLD_PaintCity`; WORLD.md, "A city's streets").
- **The Skyway, 14 Dec 2026:** concrete safety barriers poured in 6 m lengths with dark joints, a galvanised rail on
  top, and lamp standards on alternate sides, where it had a flat salmon slab (WORLD.md, "Bridges").
- **The toll plaza's booths** are the owner's `toll_booth` (2 Dec 2026): two on their islands, the outer lanes closed by jersey barriers.
- **Test:** `PlaythroughTests.Page1TheLongWayOutIsCompletable`: about 2.5 minutes. The robot weaves the whole jam
  almost unmarked. Drifting, it spends 11 s sideways.

## Page 2: Silence

`Core/Levels/Level02Pontiac.cs` (the script's page 2):

- **The road** is one loop of 4,348 m. It runs east out of the diner's car park, then down three hairpins to the
  Vermilion, then back west on the far side of the corn. The return leg passes 62 m from the diner, so the Panel Run's
  frame sees the diner and its water tower across the corn. The diner faces that road.
- **The car park** (0 to 300 m). The page starts in the diner's lot, where Cal slept: cinder and gravel from the
  diner's back door to the pumps, right to the road's edge. Forty of the dead are in it, a crowd at the diner's back door
  and more round the pumps. Its pole sign reads EAT and DINER. The road swings through the lot round the pump
  island, where a drift clears them, then past the working pump. The tank starts at 18, about 1.3 km of driving, so
  you have to stop and fill it. A drone shot plays over the fight. (Until 30 Nov 2026 the diner stood 270 m past its
  own pumps, and the lot didn't reach them. In the second check the lot was paved in slabs like a town's sidewalk,
  and the dead were spread too thin to read as a crowd.)
- **The silence rule** (`LevelDef.Silent`, `SilenceRule` in `Core/Pages.cs`):
  - No talk, barks, radio or music.
  - The HUD is cut to a fuel needle, which flashes when a pump is in reach with the tank under half.
  - A clean drift of a second or more makes June look up from her sketchbook at Cal. A crash makes her look away out of
    her window.
  - Three clean drifts in a row and she draws something in the top-left corner: the car, a cow, Cal's frown, the water
    tower, the diner's sign. A drawing counts as her being heard, for the Kept tick.
- **Ink** takes a three-second drift: the third hairpin over the river, held.
- **The elevator** on the corn road (1,560 m) stands over the corn with its steel bins, scale house and yard light,
  and the stave silo beside it is a dairy barn's. Coming back west the side camera sees them from 160 m as one working
  farm; until 16 Dec 2026 it saw a lone elevator and a lone silo on bare pasture (preview).
- **The switchbacks** have the script's trackside shots: a crane into the first hairpin (from 1,992 m, past the corn),
  and a camera standing inside the third, 12 m in from its apex and 4 m up, turning with the car as it goes round with
  the river behind it.
- **The Panel Run** runs from 3,898 m to the end of the road at 4,348 m.
  - The camera ends 13 m from the car's lane and 2.6 m up, just over the corn, so the corn's top runs near the middle
    of the frame with the diner's upper half and the water tower over it. The corn on the way home is a little lower
    than the corn road's (2.3 m).
  - Its lens is 68 degrees across, frame 2's height of view (35 degrees) on the phone's wider screen, which shows more
    at the sides than the painting does.
  - At the freeze the car sits at 0.45 across the frame, its wheels 0.18 up; the diner is at 0.13 and its water tower
    at 0.29, as in frame 2 (`CoreTests.Page2EndsInFrame2WithTheDinerAndItsTowerBehindTheCar`).
  - In the first Unity check (30 Nov 2026), from 2 m up with a 50-degree lens, the corn's top and the horizon sat at
    0.55 to 0.59 and the car filled a quarter of the frame's height. Lower down, the corn hides the diner. In the second,
    from 2.4 m over full-height corn, the corn's top was at 0.48 and only the diner's roof cleared it.
  - The panel's caption is "Pontiac, Illinois. Saturday, 06:45". June's first words: "You drive like a grandma."
    With Ink: "...A fast one."
- **Every page's time and place** (`LevelDef.IntroCaption`) shows at the top of the screen for its first six seconds.
- **The light** is frame 2's early morning (`Palette.For("illinois", Dawn)`). The sky is a pale, hazy blue-grey, and
  the low sun from the east-north-east is gold on the corn tops and on the side of the car the panel sees. The lilac
  dawn before it came out a third too dark, with no gold in it. In the second check the land matched frame 2's gold,
  and the sky was still cream; it is cooler now.
- **The Vermilion** runs north to south past the outside of the third hairpin ([WORLD.md](WORLD.md#the-land-corelandcs-corelandmeshcs)).
  Its water is 4 m under the hairpin's road, its edge 16 m from the road's middle, so the hairpin hangs over it.
  Cottonwoods line its far bank. At 22 m out and 2.5 m down, the first Unity check never saw it from the road. The trees
  on the bluff are gone too: they stood between the hairpins and the water.
- **The look, 1 Dec 2026** (the owner's recording beside frame 2): the haze runs from 250 m to 6 km, not 60 m to
  1.5 km, which washed the corn and the far trees pale where frame 2 has them dark and crisp.
- **The diner** is the owner's `diner_brick` (2 Dec 2026), frame 2's streamliner with the winged sign on its roof, in place of the old `diner`.
- **Test:** `PlaythroughTests.Page2SilenceIsCompletable`. The robot refuels at the pump, finishes in about 2.5 minutes,
  says nothing, and earns all three ticks (a 4.1 s best drift).

## Page 3: The road eats itself

`Core/Levels/Level03ChainOfRocks.cs` (the script's page 3; the old Level 3, Springfield, is kept for its run state and
tests, not played). The chase camera; the Stallion.

- **The road** is 4,500 m. The floodplain (0 to 1,600 m) has three wet corners to drift. The toll is at 2,000 m,
  with an approach climbing 8 m. Then the Chain of Rocks Bridge (`LevelKit.Bridge`, a truss) runs from 2,400 m to
  4,550 m, 50 m past the end, with its 22-degree bend over the Mississippi at 3,236 m.
- **The Mississippi, 14 Dec 2026:** 1.4 km wide, from 3,120 m to the far bank at 4,530 m, where the bridge lands. The
  approach crosses the floodplain's fields to it. Along the far (Missouri) bank stand wooded bluffs 60 m high
  (`RiverDef.Bluffs`), so the Panel Run looks down the river with the bluffs running off into the rain on its right, as
  frame 3 has it. Before, the river was 620 m wide round 3,300 m, and the panel looked across fields.
- **Past the end, 15 Dec 2026:** the road comes down off the bridge and turns left along the bench under the bluffs, so
  the comic page after the level sees it carry on (LEARNINGS E16).
  ![Page 3's panel in the cloud preview, down the river past the bluffs](previews/page3_river.jpg)
- **Rain** (`LevelDef.Wet`): the road's grip is down a sixth, so drifts start earlier. The view rains: thin grey
  streaks round the camera (`DriveSession.Rain`). Under a narrower lens they fall farther out and over a deeper
  stretch but are no bigger, so a long lens sees as many of the same fine streaks; the fall refills on every cut
  (`FitRain`, LEARNINGS C12). The "rain" light is a low grey sky with no sun to speak of, the far
  bank lost in the rain's haze and the colour drained. The road is wet (14 Dec 2026): dark glossy blacktop shining
  with the grey sky ahead, water standing in the tyre tracks and along the edges, the gravel and land darkened, and
  pools in the floodplain's furrows and hollows (RENDERING.md, "The land and the road").
- **The toll:** the Rust Saints' barricade, four rusted vans across the road for the buses
  ([MODELS_NEEDED.md](MODELS_NEEDED.md)). The weak one in the middle is a junk roadblock (two hazard-striped jersey
  barriers, drums in the gap, planks crossed on posts, pallets behind, stacked tyres; LEARNINGS G70): BOOST through it. Their bikes
  chase onto the bridge. A long lens from just behind the barricade, 3 m up over it, holds on the car coming through
  the dead, and cuts back 75 m short of it.
- **The road eats itself** (`LevelDef.Collapse`, `CollapseDef`, `LevelSim.Collapse`):
  - Once the car is 80 m onto the bridge, the collapse runs along the deck behind it at 21 m/s (75 km/h), starting
    70 m back.
  - Each 40 m span goes down as it passes (`SpanFell`), the first in slow motion. The dead and the gang bikes on a span
    go with it.
  - A car on a fallen span is the page failed: "The bridge went down under you"
    (`PlaythroughTests.TheCollapseCatchesACarThatDawdles`).
  - In the view each span is its own piece, its deck, girders and road, and drops and tips into the river
    (`WorldView.BuildSpans`, `FallSpans`). The piers stay standing.
- **The Panel Run** runs from 4,000 m to the end at 4,500 m. The collapse closes right up behind the car, never
  catching it there, so the last span drops away just behind the rear wheels as the panel freezes, as frame 3 has
  it.
  - The camera stands on the deck inside the near truss, 4.6 m from the road's middle (`Reach` 4.7, 0.7 m inside the
    railing) and 1.6 m up. The wheel holds the car in the far lane, 6.6 m off, with the far truss's girders behind it
    and the river through them, as frame 3 has it (`CoreTests.Page3EndsLookingThroughTheTrussOverTheRiver`). The lens
    is 72 degrees.
  - Until 15 Dec 2026 it stood 2 m outside the near truss. As the car drove, the truss's verticals, diagonals and
    gusset plates swept across the lens and hid up to half the frame (Unity check at c6e03df; LEARNINGS G73).
  - The car is at 0.45 across, its wheels 0.22 up.
- **The truss, 14 Dec 2026** (frame 3's riveted steel): laced verticals and diagonals, gusset plates at every
  joint, overhead struts and bracing, a rusted bottom chord and a pipe railing (WORLD.md, "Bridges").
- **Test:** `PlaythroughTests.Page3TheRoadEatsItselfIsCompletable`: about 2.3 minutes. 52 spans go down, the last
  right behind the car.

## Page 4: Lightning sight

`Core/Levels/Level04Storm.cs` (the script's page 4). The chase camera; the storm chasers' Meridian Kestrel.

- **The road** is 4,800 m of the Turner Turnpike. The storm chasers' garage at Catoosa comes first (0 to 600 m), the
  Stallion left steaming beside it. Then the dark (600 to 3,000 m), six bends, four of them tight enough to drift. Then
  the funnel's straight (3,000 to 4,200 m), and the run into frame 4.
- **Out on the plain** in the dark, 50 to 130 m off where the chase camera sees them coming: a farm under its
  windbreak with its windmill (950 m), two pumpjacks (1,420 and 1,535 m), a creek's cottonwoods and dead trees across
  a pasture (1,750 to 2,000 m), a farm left to rot (2,350 m) and a grove of post oaks (2,700 m). The haze hides them
  between flashes. Until 16 Dec 2026 the plain was one flat sheet from the fence to the hills (preview).
- **Lightning sight** (`LevelDef.LightningEvery`, `LevelSim.Storm`):
  - The "storm" look turns the afternoon to night: a dark green-black sky, the plain dim and close, the haze 260 m
    off, the headlights on, the road wet: dark and glossy, pools in the tyre tracks (the same wet road as page 3's).
  - Every seven seconds or so, a little more or less, lightning lights the plain for a moment (`StormView`, the look
    eased toward `Palette.StormFlash`). The frame stutters like a flash photograph, and a fork is drawn in the sky.
  - The thunder comes one to four seconds after, and June counts it out loud: "One... two... three." That's the
    player's rough timer to the next flash.
- **The funnel** (`LevelDef.Tornadoes`, `TornadoDef`):
  - The tornado crosses the road ahead at 3,400 m when the car comes up to it, at 12 m/s, and again at 3,980 m.
  - Inside it the car is shoved with the wind and round, battered (a hit as it enters the debris, then more the
    nearer the middle), and the dead are taken up
    (`PlaythroughTests.ATornadoShovesAndBattersACarInItsPath`).
  - What the first crossing threw down lies across the road. A drone looks straight down as it crosses. June grabs
    Cal's arm.
  - The funnel is a stand-in until it has an effect of its own: a dark turning column with dust round its foot
    ([MODELS_NEEDED.md](MODELS_NEEDED.md)).
- **The Panel Run** runs from 4,200 m to the end at 4,800 m. The storm is passing: the plain stays a little lit. The
  panel keeps a fork of lightning on the right, as frame 4 has it. The camera is low (1.3 m), 13 m off, with a 70-degree
  lens; the car is at 0.44 across.
- **The look, 1 Dec 2026** (the owner's recording beside frame 4): a slate haze from 60 m to 1.6 km, so the plain
  shows to the horizon under the storm as frame 4's does (it ended at 260 m), and the grade and fill neutral, not
  green, so the grass reads brown.
- **The sky and horizon, 14 Dec 2026** (frame 4): the supercell's base hangs in great dark lobes, each lit along its
  far edge by the light coming in under the storm, with teal light in the breaks and low down
  (`OLD_SkyClouds`). The lobes hang below the base with depth, so from the chase camera the roof is a few huge banded
  shelves, not streaks (LEARNINGS G29). The horizon is low rolling ridges in dark slate (`LandDef.Breaks`, and the storm's own
  silhouettes in `Palette.Land`). The plains' flat-topped mesas stood there before, lit as a dusty pink cliff.
- **Rain shafts, 14 Dec 2026** (frame 4): dark curtains hang from the base to the plain, 6 to 11 degrees up, in front of
  the base's far lobes, the light from beyond showing between them, faintly streaked and leaning with the wind. Before,
  the whole band under the base was one pale even glow. In the panel the rain fills the left, and the gap on the right
  is where the panel's lightning fork stands (`PanelFreeze`).
- **The open plain behind the panel, 14 Dec 2026:** the turnpike's pole line turns off 120 m before the Panel Run.
  In Unity's freeze a telephone pole stood at the car's back with its wires across the storm, where frame 4 has open
  plain and a low fence.
- **The owner's models** (2 Dec 2026): the storm chasers' corrugated garage at Catoosa (`chaser_garage`), and five downed power poles (`power_pole_down`): five of the line's own poles, snapped at the foot and thrown out over the fence into the field, the line's wires dragged down to each one's crossarm, the fence bay it fell across down (G125).
- **Test:** `PlaythroughTests.Page4LightningSightIsCompletable`: about 2.6 minutes, 22 flashes, each with its thunder.

## Page 5: Tail-whip

`Core/Levels/Level05Shamrock.cs` (the script's page 5; it was Level 9, Shamrock to Amarillo):

- **The road** is a loop of 5,200 m. It runs west out of Shamrock, past the station on the left, round a hairpin 870 m
  on, and back east 80 m south of the way out. The station stands between the two roads, across the road from the
  camera both times.
- **The car** is the storm chasers' Meridian Kestrel (`VehicleCatalog.Kestrel`): light, quick off the line, and it lets
  go in a slide sooner than the Stallion. The tank starts at 46 of 70, enough to reach the station on fumes.
- **The tail-whip** (`LevelSim.TailWhip`, `SideSteer.Alongside`). Side-on there's no steering, so a slide is the
  weapon.
  - Pull DRIFT with a gang's bike, buggy or boss alongside, within a car's length of the car's middle and a lane
    over. The car kicks its tail across toward it: the nose swings away and the car slides over.
  - For 0.4 s, whatever the tail's corner reaches is hit once, and the wheel holds the nose away (`LevelSim.WhipSide`).
    A bike goes down; a buggy is knocked spinning and badly hurt; a grader's back wheels take a whip.
  - The tap that answers a drift cue is not a whip, and a held DRIFT doesn't keep pulling the nose away from a rider
    who comes alongside later: both spun the car off its line in a bend (10 Dec 2026). A press in a drifted bend
    still whips.
  - It takes 0.9 s to whip again. BOOST still rams whatever is ahead.
  - Left to the car's own slide, the tail never swept across a lane in the half second the handbrake is held
    (`CoreTests.TheTailWhipTakesDownABikeAlongside`, both sides).
- **The start** (0 to 160 m): Shamrock's west end behind the car, as the side camera sees it: a garage, a row of brick
  and buff storefronts and a motel, set 20 to 35 m back behind their paved lots, with the water tower over them and
  sky above their roofs. Open fields stood there until 14 Dec 2026 (owner: "the starting point background isn't
  realistic"); the pasture fence now starts past town.
- **The horizon** is frame 6's low eroded hills (`LandDef.Breaks`): ridges of 50 to 250 m at 7 km (up to 2 degrees,
  as frame 6's), lower ones in front, not the caprock's flat mesas, which are page 6's. At 35 to 155 m the panel saw a
  flat band (14 Dec 2026).
- **The flat** (0 to 1,510 m): dusk on the plain, the oil field's pumpjacks nodding, the dead in crowds.
- **The convoy** (1,510 to 3,000 m): the Dust Kings ride out of the dusk on bikes and buggies, four waves, one
  of them a buggy waiting ahead. Their own models aren't made yet ([MODELS_NEEDED.md](MODELS_NEEDED.md)).
  Across the wheat, where the side camera looks, McLean stands on the skyline as the convoy rides out: its grain
  elevator, three bins and water tower 400 to 480 m off among cottonwoods. Past the farm a red-cedar shelterbelt,
  the panhandle's windbreak, runs 300 m off from 2,660 to 2,980 m. The far side was an empty dark band until
  16 Dec 2026 (preview); all of it is placed by hand, off the kit's draws, and none of it collides.
- **The station** (3,000 to 3,800 m), a fuel stop under siege (`LevelDef.Donut`, `DonutDef`).
  - Hold DRIFT within 24 m of the pump island in the forecourt and the car circles it, 8 to 9 m out, at a donut's
    pace (10 m/s with GAS), its nose turned in. Meanwhile June fills the tank: a tenth of it a second, about six
    seconds from fumes.
  - Four bikes come at the car as it arrives, and the tail clears them. A camera stands high over the forecourt for it.
  - Release DRIFT to break out. Facing the wrong way, the wheel goes to full lock to turn back onto the road.
  - The circling is held on its circle (`LevelSim.Orbit`), as the drift assist holds a slide. A raw handbrake slide
    at that radius spun out or ran off the forecourt.
- **The barricade** (3,690 to 3,750 m), on the way out to the grader: the Dust Kings' oil drums across the road,
  a broken fence, and their junk roadblock, with tyre piles at each side. The car goes straight through (KRAK) and
  loses 3% of its speed for each thing it hits. A farm's barn stood in the road there until 14 Dec 2026 (owner:
  "there is house in the middle of the road. Replace it more realistic items to smash through"). No farm now stands
  within 25 m of any road, on any page (`CoreTests.NoSceneryStandsOnOrBesideARoad`).
- **The grader** (3,800 m on, round the hairpin; `BossDef.Whips`):
  - The Dust Kings' road grader takes nothing from a ram. It's brought down by three tail-whips into its back wheels,
    and falls with a KRANG.
  - It rides beside the car's tail, where a whip can reach it, and now and then shoulders in with its blade
    (`BossSystem.GraderTools`). The horn sounds and the blade slides out 1 m to the car's side and turns. It strikes
    once (SKRANNG!) if the car is level with the grader's front half. Drop back beside its back wheels, where the
    whips land, and it misses.
  - It never rams while the drift is held round a bend: with no steering, that couldn't be dodged, and it threw the
    car 9 m off the road in the hairpin (14 Dec 2026). It rides beside the tail there instead, where the whips land.
  - Sit behind it and its ripper swings down on its hinge into the road and throws the tarmac back at the car (TOK).
  - Its bar shows a mark for each whip it has to take.
  - If it's still up when the Panel Run starts, it drops back and is left behind: a page always ends in its panel.
- **Back east** (4,250 to 4,950 m): the side camera looks north over the way out, 84 m off, to a prairie church
  among cedars 300 m away, a draw of cottonwoods and dead trees, and round bales in a cut field before a homestead.
  It was an empty plain until 16 Dec 2026 (preview). None of it stands past 5,000 m, so frame 6's panel is as it was.
- **The Panel Run** runs from 4,586 m to the end of the road at 5,186 m (18 m past the station), heading east.
  - The camera ends 24 m from the car's lane, 1.4 m up (frame 6 is low: its horizon is under the car's roof), with a
    44-degree lens, so the station, 56 m back of the road, stands 1.2 times the car's height as frame 6's does. From
    14 m with a 70-degree lens (until 14 Dec 2026) the car was the same size and the station two thirds as big.
  - At the freeze the car is at 0.6 across. The station is behind it at 0.21, and the windmill ahead of it at 0.88,
    black against the last light (`CoreTests.Page5EndsInFrame6WithTheStationBehindAndTheWindmillAhead`).
  - The panel is silent. The Photograph comes after, in the car: Cal's daughter, on the visor.
- **The light** is frame 6 re-lit to the last blue light after sunset (`Palette.For("texas", Dusk)`):
  - a deep blue overhead going to an ember afterglow low in the west;
  - the land lit by the sky, cool and dim;
  - the sun's last warm rim from below the horizon;
  - the headlights on.
- **The grader** is the owner's `dust_kings_grader` (2 Dec 2026), in place of the Rust Saints' tow rig. Its six wheels turn (the front two steer), and its blade and ripper move
  as they attack, throwing up dust (`VehicleView.GraderTools`).
- **Tests:** `CoreTests.TheGradersBladeSwingsOutAtACarLevelWithIt` and `CoreTests.TheGradersRipperHitsACarTailingIt`;
  `PlaythroughTests.Page5TailWhipIsCompletable`. The robot finishes in about 3.4 minutes. It whips five
  riders, fills the tank circling the pumps, and brings the grader down with three whips.

## Page 6: Lights off

`Core/Levels/Level06Caprock.cs` (the script's page 6; it was Level 8, Under the Stars):

- **The road** is 5,200 m on the high plain, 40 to 48 m up. It runs from the barn where the Coronet waited, over the
  plain past its landmarks, to the overlook on the caprock's edge at 3,440 m. Then come three switchbacks down to the
  plain below, and the run south-west into frame 5.
- **The car** is the Coronet Skyliner, roof down. The page is calm throughout: no fail state, the minimal HUD, and the
  goals optional (photos, fuel caches, the radio, the overlook).
- **Lights off** (`LevelDef.LightsRule`, `LevelSim.Lights`):
  - LIGHTS (L on a keyboard; a pill beside RADIO on a phone) switches the headlights.
  - With them off, the sky's stars come up. After six seconds of dark driving, June names the next constellation:
    the Big Dipper and Polaris, Cassiopeia, Cygnus, Lyra, and then she asks Cal to name one (the Kite).
  - Each one she names is kept (`LevelProgress.StarsNamed`) and counts as hearing her, for the Kept tick.
  - Lights back on stops her mid-sentence and puts the constellations' lines away.
  - The road is lit only by the night sky and the dash, so it's slower and harder to read. The page's prompts say to
    turn the lights on for the switchbacks.
  - Not built yet: the radio's beat for the rhythm drifts.
- **Frame 5's two mesas** stand on the horizon where the panel's camera looks (`LandDef.MesasFrom` 100 to
  `MesasTo` 170 degrees). The first Unity check found the horizon a flat ridge there.
- **The caprock, 14 Dec 2026** (the owner: "Analyze each and every level"): the high plain ends at an escarpment
  facing west-south-west (`LandDef.ScarpFrom` 3,479 to `ScarpTo` 4,149 m, `ScarpFacing` 250 degrees; WORLD.md,
  "Escarpment"), and the run ends on the plain 43 m below it. The Unity tour found the panel looking at a dark red
  bank: away from the road the land had risen back to the high plain's height. Now the panel looks over the dark
  plain to the mesas, with the Milky Way rising from the right (RENDERING.md, the night sky).
- **The face, 15 Dec 2026**: the switchbacks come down the face itself, not past green banks: a pale caliche cap
  along the rim, red beds with gullies down them and dry grass between, and junipers in stands (LEARNINGS G72).
- **The night's tone:** the Unity tour of 14 Dec 2026 measured the night land at L* 25 to 32 while the game still sent
  its global colours unconverted. Sent right the same day (LEARNINGS G17), the game and the preview agree, and the
  night was tuned again in the preview (RENDERING.md). By night the grass and leaves lose half their colour, as the land
  does (LEARNINGS G95).
- **The overlook** (stop there to start it): Cal teaches June to change gear in the empty car park. Then he sleeps
  an hour, the first time since Pontiac, and June keeps watch under the whole sky, the dead moving far off on the plain
  below. The overlook's camera drifts up to the sky while they talk.
- **The Panel Run** runs from 4,600 m to the end of the road at 5,200 m, and it's driven dark: the lights go off
  for it.
  - The road ends heading south-west, so the panel's camera, on the car's right, looks south-east. That's where the
    night sky's Milky Way stands from the horizon, low on the right and up out of the frame on the left, as frame 5
    has it (`CoreTests.Page6EndsFacingTheMilkyWayWithNothingInFront`).
  - The camera ends 14 m from the car's lane, 1.3 m up, with a 70-degree lens. The car is at 0.44 across, its wheels
    0.17 up.
  - The headlights come on by themselves for the frame (`PanelFreeze`).
- **Test:** `PlaythroughTests.Page6LightsOffCompletesWithTheStarsAndTheOverlook`. The robot drives dark on the plain
  and into the frame, with the lights on for the switchbacks. June names all five, the robot stops at the overlook, and
  it finishes in about 4.7 minutes, earning Kept.

## Page 7: Hunted

`Core/Levels/Level07OldTown.cs` (the script's page 7):

- **The road** is 4,400 m: Old Town Albuquerque's lanes, walled on both sides with right-angle corners, then the plaza
  and the garage at 1,860 m. The road out of the old town has five fast corners for the chase, and the last straight
  runs north into frame 7.
- **The cars:** the Coronet into the garage, and the Stratos R9 out of it.
- **The light** goes from night to first light: it eases from the night look to the pink dawn (`LevelDef.LookTo`,
  the "albuquerque" palette's Dawn) between 2,300 m and 3,300 m (`DriveSession.ShiftLook`).
- **Hunted** (`LevelDef.Searchlights` and `Shadows`, `LevelSim.Searchlights`):
  - A Syndicate truck stands in a side street off the middle of each of the seven lanes. Its lamp sweeps across the
    lane and along it, 60 m out (`HuntView` draws the shafts and the pools of light; they go red as the alarm rises).
  - A wall's shadow lies either side of each truck, inside the beam's reach. On the road each is a soft shadow the
    beams don't light: dark at the heart, fading at the edge, stretched away from its lamp and lying on the road's
    rise and fall. (Drawn flat in unlit ink until 14 Dec 2026, they stood as black flaps beside the car in Unity.)
  - The alarm rises if the car moves in a beam (a third of a second) or stands in one in the open (two thirds). It also
    rises if the car shows its headlights anywhere in a lamp's reach (under two seconds).
  - Stopped in a shadow with the lights off, the car is never seen.
  - Full, the alarm brings two Syndicate trucks from behind ("They've seen us!"), and it rests for 20 seconds.
- **The garage** is a forced stop (`Overlook.Forced`):
  - Driving within 30 m of it brakes the car. The scene plays out, and the throttle can't cut it short.
  - In it: the Stratos under a sheet, Cal's two hours' sleep, and Kessler's last transmission cut off at 04:10. June
    writes 14 on the tape under Cal's watch, and Cal makes it 15.
  - At 06:00 headlights fill the plaza, and they drive out in the Stratos (`Overlook.SwapTo`, `LevelSim.SwapCar`; the
    view rebuilds the car).
- **The break:** three waves of the Syndicate's trucks (the Rust Saints' raiders stand in) and runners, out of the
  old town as the sky goes pink.
- **The Panel Run** runs from 3,800 m to the end of the road at 4,400 m, with a row of single-storey walls along the
  road's east side, a yard between each, so the Sandias show over and between them (the two-storey fronts hid them).
- **The land** is high desert (`LandStyle.Desert`, since 1 Dec 2026): junipers and scrub, no fields. The Sandias stand
  on the horizon east of Old Town, 1,150 m high on the 7.6 km ring (`LandDef.RangeFrom`, `RangeTo`), about a quarter
  of the panel's height as frame 7 paints them. At 650 m they stood a twentieth of it in the Unity check.
  - Since 15 Dec 2026 they are one ragged massif over low foothills, with no mesa in front of them. Against the dawn
    their faces are slate and their left-hand flanks lit pink by the sky, as frame 7 has them (LEARNINGS G68).
  - The land's colours, ground and horizon, follow the light from night to dawn with the rest of the look
    (`WorldView.ShiftLand`). Kept at the night's, the range stood near black and flat at dawn.
  - Not run in Unity.
- **The garage stop** keeps the chase camera (`Overlook.Sky` false). The camera used to drift up to the sky there, as at
  page 6's stargazing stops, and, the stop being forced, stayed up.
- **The dawn** takes the dawn's moon (none) and print table from halfway through the shift (`Palette.Lerp`). The night's
  moon hung over the dawn panel until 1 Dec 2026. The night's thin wisps clear away by halfway and the dawn's broken
  layer gathers after it (until 15 Dec 2026 the one became the other in a second, LEARNINGS G12). The dawn's haze is
  thinner, from 150 m to 5 km: from 60 m to 1.8 km it washed them out to the sky's pink.
  - The camera is on the car's left, looking east past it to the walls and to the Sandias, black against the dawn
    behind them (`CoreTests.Page7EndsBesideTheAdobeWallsWithNothingInFront`).
  - It ends 18 m from the car's lane, 1.6 m up, with a 60-degree lens, so the car is small beside the walls. The car
    is at 0.6 across, its wheels 0.18 up.
- **Old Town is adobe** (the owner's models, 2 Dec 2026): the lanes lined with adobe houses and walls with blue doors by turns, the panel's houses with yards between, the town behind in adobe (`Towns.cs`, for any desert town), and the locked garage's front with its blue double doors (`old_town_garage`), a workshop running 9 m back behind it
  (`old_town_garage_back`, 15 Dec 2026: alone, the front was a wall on an empty lot).
- **The lanes' corners are built** (`Walls`, 16 Dec 2026): each straight's row runs on along its own line round the
  lanes' right-angle corners, to where it meets the next leg's on the outside, and on the inside until its fronts would
  stand in the other leg's lane. The rows stopped short of every bend, and each corner opened onto a bare lot. The
  break's wider bends are left 20 m clear either side, for the drift (LEARNINGS G122). Not run in Unity.
- **Old Town's side streets** (`Streets`, 16 Dec 2026): one at each searchlight truck, the truck parked across its
  mouth, and between the trucks and the bends as many as make blocks of about 90 m. The walls leave their mouths open
  and the town lays them (`TownZone.Streets`). The trucks stood in a 32 m gap onto a bare lot, and the town's own
  streets ran in under the walls (LEARNINGS G123). Not run in Unity.
- **The town behind the lanes** is 160 m deep, as the other towns are, so a back street runs 96 m out each side with a
  row of adobe houses facing it from both sides, a juniper in one yard in three and now and then a cottonwood. At 110 m
  it had no back street, and the lanes' gaps and the high shots looked out over empty lots (preview, 15 Dec 2026).
  Where the highway turns a corner the back street bends round its outside and meets its other leg inside it
  (LEARNINGS G71). Not run in Unity.
- **Old Town's buildings, 14 Dec 2026.** The Unity tour found the owner's adobe house repeated the length of the
  lanes. Four Pueblo Revival buildings from the kit (`tools/blender/r66_town.py`) now stand between the owner's house
  and wall, each side of the lane in its own order (`Level07OldTown.Row`), and in the town behind:
  - `adobe_portal`: a long shop under a portal of square posts on carved corbels, with a brick floor, a banco, ristras
    and lanterns, a stepped parapet over vigas, and canales.
  - `adobe_block`: two storeys stepped back over a terrace, with a pole ladder up to the top floor.
  - `adobe_casita` and `adobe_casita_rose`: small houses, one with a little portal and a beehive horno in its yard.
  - `adobe_yard` and `adobe_yard_b`: walled yards behind the desert towns' houses, in plain and rose plaster, with a
    timber gate, swept earth and a flagstone path (LEARNINGS G94).
  - Their walls are mud plaster (bk_atlas's `adobe` style): earthy mottling, bleached high, and the foot eroded back
    to the bricks. They have rounded parapets with knobs at the corners, as Old Town's are.
  - The panel's houses with yards between are still the owner's house alone, as frame 7 has them.
  - Not run in Unity.
- **The dawn's sun** is 3 degrees up due east, behind the Sandias' highest part, as frame 7 has it (it stood clear of
  their end, a disc at the panel's edge). In the Unity check of 2 Dec 2026 a Syndicate raider ran the car off the road
  against an adobe house before the panel; the gang now drops away in the Panel Run.
- **Tests:**
  - `PlaythroughTests.Page7HuntedEndsInTheStratosAtFirstLight`: the robot hops shadow to shadow, takes the garage
    stop and finishes in the Stratos in about 4.6 minutes, seen once.
  - `CoreTests.Page7HidingInAShadowLetsTheBeamPassAndTheOpenRoadGetsSeen`: stopped in a swept shadow in the dark,
    the car is never seen. At the same spot with the lights on, it is. Driven through the lanes lit and never stopping,
    it's seen seven times (the test asks for four or more).
- **Not built yet:**
  - June's seat-height shots looking up at the beam, and her sketch lines while hidden.
  - The low side shot for the Stratos reveal.
  - The engine-off silent drift.
  - The wall clock's 03:40, 04:55, 05:50 page. The garage scene tells the hours in its lines.

## Page 8: The watch

`Core/Levels/Level08BlackCanyon.cs` (the script's page 8):

- **The road** is 5,000 m of I-17, two lanes each way:
  - The descent (0 to 2,000 m): 60 m down a long 3% grade past red rock, in three sweeping bends. (The land falls
    away from a road at 0.8 m a metre at most, so the plateau is a modest one.)
  - The canyon (2,000 to 3,600 m): five tighter bends over crests, with saguaros.
  - The Choice (3,600 to 4,400 m): a long straight with a barrier on the right: precast concrete jersey barriers laid
    end to end along the shoulder's edge, each a hair off line (LEARNINGS G70).
  - The Panel Run (4,400 to 5,000 m): the road runs west into frame 8.
- **The car** is the Stratos R9. **The light** is late morning: hard sun high in the south-east, the sky going white
  at the horizon (the "arizona" palette's Morning).
- **The watch** (`LevelDef.Watch`, `LevelSim.ReadTheWatch`): time itself is the enemy, and nothing on the HUD counts
  down.
  - The page has a pace, 29 m/s (104 km/h) on average.
  - At each of the four checkpoints June reads Cal's watch aloud. She gives the story's time (11:15 at the top of the
    grade, noon at the Choice at the page's pace) and says whether they're ahead of it, right on it or behind it.
  - More than 20 s behind the pace, she says they're losing it. A slow run never fails on time (the script: "The game
    clock is the story's, not a countdown the player can lose to").
  - A restart from a checkpoint carries the watch over as it was there.
  - A clean run is about 10 s ahead by the Choice. Held under 72 km/h, the car is losing it by the second
    checkpoint.
- **Bishop's Dominion Prelate** (`BossDef.Heavy`; the Bulwark's model stands in) comes up behind at 700 m:
  - It's fast down a grade (3 m/s more on the 3% descent, up to 8) and backs off over a crest. It sits on the car's tail and shoulders in
    from the side now and then.
  - Rams don't hurt it. The page ends with it gone ahead, not beaten.
- **The Choice** (`LevelDef.Pedal`) is at 3,600 m:
  - The Prelate draws level on the left, door to door, and Bishop makes his offer on the radio.
  - The pedal answers it. Hold the brake and Cal looks at June; she says "Floor it" (her line changes with Bond).
  - Keep the throttle floored and you've already answered. Tapping the choice works too.
  - When the talk ends, the Prelate rams the Stratos into the barrier on the right. The engine drops to 35% and the
    left side is dented, so it limps on, steaming.
  - Then the Prelate goes on ahead to wait at the coast. A Prelate already leaving keeps going through the Panel Run.
- **Shots:** a look-back as Bishop comes up the grade, trackside in the canyon, and low side through the Choice.
- **The Panel Run** runs from 4,400 m to the end of the road at 5,000 m. The road ends heading west.
  - The camera is on the car's right, north of the road, looking south. The car drives the frame's left to right
    toward the cliffs, as in frame 8, and the high sun in front backlights it as frame 8's sunset does. Frame 8's
    saguaro stands beyond the road to the frame's left of the car, half the frame high, its arms along the road. Nothing
    stands between the camera and the car (`CoreTests.Page8EndsSideOnDrivingTowardTheCliffsPastASaguaro`).
  - Until 1 Dec 2026 the camera was south of the road, so the car drove right to left (frame 8 mirrored). A saguaro
    5 m from the lens filled the frame's edge as a dark wall.
  - It ends 14 m from the car's lane, 1.5 m up, with a 70-degree lens.
  - Behind the car, past the scrub, a mesa stands 700 m off across the frame, a second tier on it, as frame 8's do.
    Until 15 Dec 2026 the land there rose as a smooth red bank (LEARNINGS G66).
- **The land** is the Sonoran desert (`LandStyle.Desert`, `LandDef.Saguaros`; see WORLD.md, "The desert"): creosote
  scrub, saguaros, red rock, and red cliffs 400 m off the road. Until 1 Dec 2026 it was Oklahoma's, with hay bales,
  prairie grass and farmhouses. Then the owner's recording showed it under a milky white haze: "the look doesn't
  match with the look art references". The arizona palette's haze is now a thin blue from 500 m to 20 km, not white
  from 200 m. The shade is deeper (ambient #7E8494, not #A9A6A2) and the contrast 1.22. (At 9 km, until 15 Dec
  2026, the plateaus at the canyon's mouth hazed paler than the cliffs on the horizon behind them; LEARNINGS G65.)
- **The canyon** (2,050 to 3,450 m): red mesas 70 m high either side, as frame 8's: a talus slope from 100 m off the
  road, a ledge, then the sheer cap rock and a level rim (`LandDef.CanyonFrom`, `Landscape.Canyon`; WORLD.md,
  "Canyon"). Until 14 Dec 2026 they were smooth orange humps. Each end turns the corner in a cliff; until 15 Dec it
  ran down to the plain as a long smooth ramp (LEARNINGS G89).
- **The Choice's low side shot** is 1.3 m up, behind the rear wheel, looking up the road past both cars. At 0.6 m,
  level with the front wheel, the flank filled half the frame (Unity check, 1 Dec 2026).
- **Bishop's boss bar** says "TOO HEAVY TO RAM: STAY AHEAD OF HIM" (`BossDef.Heavy`). The recording showed the tow
  rig's tank and winch bars under his name.
- **Saguaros** are drawn by the game (`Game/Saguaro.cs`) until there's a model: ribbed sage-green columns in five kinds,
  from a young armless spear to an old one with four arms (frame 8's has two), instanced with the scenery, with a
  plain far version.
- **Tests:**
  - `PlaythroughTests.Page8TheWatchIsReadAtEveryCheckpointAndTheChoiceIsThePedal`: the robot keeps the throttle
    floored, so it has already answered. June reads the watch four times, ahead of it. Then the ram, and Bishop is
    gone. It finishes in about 2.6 minutes.
  - `Page8BrakingAtTheChoiceLooksAtJune`: braking picks the other answer.
  - `Page8ASlowRunIsBehindTheWatchButNeverFails`: held under 20 m/s, June says they're losing it, and the page
    still finishes.
- **Not built yet:**
  - The heat shimmer.
  - June's sketch lines across the Panel Run.
  - The canyon bend where the Prelate overshoots: it can happen, but it isn't scripted.

## Page 9: Hand-off

`Core/Levels/Level09SantaMonica.cs` (the script's page 9):

- **The road** is 5,200 m:
  - The dealership in San Bernardino (0 to 600 m).
  - The last chase across Los Angeles (600 to 3,560 m): freeways with an interchange's ramps, wrecks, and the river
    channel (1,820 to 2,150 m), 7 m down between concrete walls. Ramps lead down to it from a crossing at 1,700 m and
    back up to one at 2,280 m. Its bed, walls and banks are the land's own, with the city standing back on the banks
    ([WORLD.md](WORLD.md#the-land-corelandcs-corelandmeshcs), the river channel). A town street crosses over it at
    1,985 m on a 1930s-style concrete bridge, its haunched span reading as an arch from the bed (`BridgeFrame.Crossing`).
  - The last drift at 3,560 m: an 80-degree bend onto the boulevard. It lies in the 120 m between the two towns, and
    its inside is planted as the city plants a corner: short fan palms along the curve, ten metres and more back from
    the asphalt, and a clump of taller ones at its heart (15 Dec 2026: the drift's trackside shot looked over a bare
    golden lot). The short ones' heads show from the chase camera against the low sun; from the trackside camera,
    12 m up, their trunks and long shadows lie across the grass behind the car.
  - The boulevard (3,600 to 4,400 m), straight to the sea.
  - The pier: it leaves the bluff top at 4,520 m (a bridge over the beach) and runs out over the Pacific to the end.
- **The car** is the Vance Thoroughbred, the last car, with a full tank (the page takes about 70 litres of its 90).
- **The light:** golden hour for the chase. From the drift to the hand-off it eases to the sun touching the water
  (the "california" palette's GoldenHour and Dusk).
- **The land** is dry scrub and small dark trees on open ground (`LandStyle.Desert`, no saguaros) until there is a
  coastal style, with the San Gabriel Mountains north on the horizon (`LandDef.RangeFrom` 15, `RangeTo` 95). Until
  1 Dec 2026 it was Illinois's: corn walls, hay bales and cottonwoods along the Los Angeles freeways.
- **The sea** (`LandDef.Rivers`, `SeaFrom`/`SeaTo`): the Pacific is a river 6 km wide past the shore. The horizon's
  hills sink to the water's line over 150 degrees facing it (`HorizonPlan.For`).
- **Bishop's Prelate** comes up behind at 1,150 m:
  - His last ram is 90 m before the drift, if he's within 30 m (`BossDef.RamAt`). It sets the `cal_hurt` flag and
    June shouts for Cal.
  - The Prelate rolls on the drift itself (`BossDef.RollAt`, "KRA-KOOM!").
  - The Syndicate's trucks and bikes come in four waves, with the Rust Saints' models standing in.
- **Hand-off** (`LevelDef.HandOffS`, `LevelSim.HandOff`) runs from 4,400 m to the end, about a minute:
  - June holds the wheel. The player's inputs stay the same, but the car moves the way a ten-year-old steers: the
    throttle eased in, the steering a little late, 12 m/s at most, with no boost and no handbrake.
  - The HUD goes, leaving only what's said and the pedals (`Hud`). The Panel Run starts with it.
- **The Panel Run** runs from 4,400 m to the end of the road at 5,200 m, down the ramp and onto the pier.
  - The road ends heading 300 degrees. The camera, off the pier's north side over the water, looks south-south-west
    across the car.
  - The Ferris wheel and the roller coaster stand across the water behind the car, on the frame's left, and the sun
    touches the sea to their right (`CoreTests.Page9EndsOnThePierOverTheSeaWithTheWheelBehind`).
  - It ends 16 m from the car's lane, 3.6 m up, with a 58-degree lens, so the sea shows over the railing.
- **The pier** is the owner's models (2 Dec 2026; MODELS_NEEDED.md, "Delivered"):
  - Timber sections 48 m long under the road from the bluff (`LevelKit.Sections`, `BridgeDef.Model`: no concrete deck),
    their piles going down into the beach and the sea. Under the road the section is open on the camera's side
    (`pier_deck_open`), so the car is seen with the railing behind it, as in frame 9, not through it. Down the ramp
    each section leans with the road (`PropPlacement.PitchDeg`).
  - The model's own railing was 3 m tall at the road's scale, so it is cut off the open section, and the game draws a
    waist-high timber railing on the far side with an iron lamp every 24 m (`BridgeFrame.Timber`; LEARNINGS G32).
  - Across the water, 110 to 150 m off, the pier's end platform, three sections wide, with the Ferris wheel (rusted:
    it doesn't turn) and the roller coaster on it, standing at the deck's height (`PropPlacement.Y`). At 16 m off the
    road, where the game's drawn wheel stood, the model filled the frame. Its middle row runs on as a pier of its own
    beside the road's, level at the platform's height, back to the bluff's foot. Frame 9 has it running off the
    picture to the shore, and on its own the platform stood alone in the sea through the panel run (LEARNINGS G99).
  - The fishing boat waits off the end of the road, at the water line.
- **The beach and the bluff** (14 Dec 2026; LEARNINGS G33): Santa Monica's beach runs 160 m from the water to the
  foot of the bluff (`RiverDef.Banks`, `ShoreRise`). It has dry rippled sand, a wrack line, wet sand that mirrors the
  sky, and surf coming in, with six lifeguard towers on the sand (`lifeguard_tower`). From the chase camera the sand
  was one flat mauve sheet (Unity check, 14 Dec 2026), so it now has what a low sun picks out: hummocks a few metres
  across, churned patches, the damp sand below the last tide, two older high-water lines, and a lifeguard truck's ruts
  along the beach (`OLD_PaintSand`, placed in metres from the water). The bluff rises at 0.7, and the
  pier leaves from its top. A row of tall fan palms runs along the top for 1.4 km each side, as Palisades Park has. Nothing stands between the panel camera and the road
  (`LevelDef.ClearPanelView`).
- **San Bernardino's dealership** is the owner's model too.
- **Los Angeles, 14 Dec 2026** ("Improve the landscape art for all the levels. Game should be an artful escape"): the
  towns were the Midwest's brick and clapboard. Now both are `TownZone.Coastal`: white, pink and peach stucco under red
  tile, shops with striped awnings, garden walls, and a palm in the yards. The boulevard's palms are the game's own
  Mexican fan palms (`Game/Palm.cs`; the owner's `palm_tree` drew as shards), three heights mixed along the street.
  The land is Southern California's own (`LandStyle.Coast`, not the desert's red dirt): golden grass, chaparral and
  live oaks out of town, pale concrete and green lawns in it.
  On 15 Dec 2026 the basin became a city out to the hills: from the high camera the town along the road had stood in
  160 m of golden grass. Page 9 now lays Los Angeles's grid as page 1 lays Chicago's (`CityFrom` 30, `CityTo` 1,500;
  [WORLD.md](WORLD.md#the-land-corelandcs-corelandmeshcs), a city's streets): bungalows, apartments over carports and
  boulevards of shops, with fan palms over them, and low roofs on the horizon past it. The horizon is left open over
  the sea (`HorizonPlan.Open`; LEARNINGS G43). The city's ground stops at the bluff (`Land.SeaShore`): it had painted
  its lots and streets over the beach to the water ([LEARNINGS G98](LEARNINGS.md)).
  The pier's sections had a lamp at both ends of each railing, so the lamps stood in pairs at every joint; one end's
  are cut on import now (`meshy_import.py`, `_pier_lamp`), a lamp every 48 m.
- **The end:** "18:29. The boat is still there." With a high Bond, a last line: years later, June drives Cal down the
  coast. Then the closing comic page, "The Pier": June's drawing of the whole road, and the tape under the watch at 0.
- **From the Unity check of 2 Dec 2026:** the pier sections and the coaster had shrunk to nothing (`ModelLibrary`
  judged a model's import by a metre cube when it had no footprint; now by its manifest's size), the sea is the sea
  (`RiverDef.Sea`), the horizon across it is open water and coastal hills, not red cliffs, Los Angeles's towns are not
  adobe (`TownZone.Adobe` is page 7's alone), and the gang drops away in the Panel Run as the boss does: a Syndicate
  raider stood beside the car in the freeze.
- **Test:** `PlaythroughTests.Page9HandOffJuneDrivesOntoThePier`. Bishop's last ram, his roll, then June at the wheel
  for about 64 s. The player's pedal is held to the floor with boost all the way, but once she's eased it down the car
  never goes past 12 m/s.
- **Not built yet:**
  - The last shot pulling back to the whole spread.

## Seeing it in Unity

`-lookPanel 1` on the look capture (`Game/LookCapture.cs`, [tools/look/README.md](../tools/look/README.md)):
- It drives the robot on from each shot until the page is finished, with a frame every `-lookEvery` seconds through the
  Panel Run.
- Then it freezes into the panel and takes it as the ticks come in, gutter, balloon and ticks and all, at the screen's
  size (pass `-screen-width` and `-screen-height` the same as the frames).
- The camera's frame goes into a texture of the capture's size (`-lookSize`), with the scenery queued for it. The
  panel is drawn over it from `OnGUI` in that texture's own pixels (`ComicGui.Canvas`), and the result is read back. It
  never waits for the end of a frame or reads the screen.
- **The freeze owns its frame:** it keeps the camera and the car as they froze and puts them back every frame
  (`PanelFreeze.Hold`). The page 2 check of 30 Nov 2026 found the frozen panel jumping between two camera poses.
- `OnGUI` never runs in batch mode, so the panel's drawing needs a run with a screen (Xvfb, no `-batchmode`; the
  capture keeps running without the window's focus). In batch mode the log says so and keeps the frame alone
  (`_panel<n>_frame.png`).
- **Still frames keep their scenery.** The corn, grass and trees are queued afresh every frame, so the panel's freeze,
  the pause menu, a failed run and the salvage check hold the drive (`DriveSession.Update(0, paused: true)`, which
  calls `WorldView.Hold`). Before 30 Nov 2026 those screens drew the land bare.
- Start the shot a little before the page's Panel Run.
