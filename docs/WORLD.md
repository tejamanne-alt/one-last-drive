# The world off the road

The owner, 29 Nov 2026: "Create and place the assets by referencing the game drive-2099 ... build the world for the
two levels we have built". drive-2099 bakes a whole island; our levels are a 6 km road, so the land is built round
the road instead, by rule, from each level's `LandDef` (Level03Springfield.cs, Level06Caprock.cs and the other pages). Everything
is a pure function of position and the level's seed, so the game, the tests and the previews agree.

## The roads (Core/Track.cs)

The owner, 30 Nov 2026: "The roads are very straight. Instead have some steep corners, uphill, downhill, etc. The
roads should be great for drifting." Each level lays its road with `RoadBuilder`: straights, bends (`Bend(degrees,
radius)`: under about 60 m they want the brakes or a drift) and height keys. The heights join in a smooth curve
that runs on through a key on a climb or a descent and levels off only at a real top or bottom.

- **Level 3:** a left sweep over the first rise and a tight right off it, an S through the corn and a crest to fly,
  the long straight of the truck stop's loop, a switchback up a 19 m hill into Springfield, then long fast bends and
  hills for the war-rig chase. The highest point is 19 m.
- **Page 6** (the caprock): long, gentle bends over the high plain 40 to 48 m up, then three switchbacks down the
  caprock's edge to the plain below.
- **Pages 2 and 5** (side-on, [SIDE_ON.md](SIDE_ON.md)): bends, crests, switchbacks to a river, a draw, and a hairpin
  turning the road back for the panel.

Straight wherever a level lays things square to the road: farms, ramps, detours, towns, landmarks.

The car feels it (`Core/VehicleBody.cs`): hills pull on it, at g times the grade, and it tilts to the slope
(`VehicleBody.Pitch`, which the views pose every car with, eased; it stood level, half in the road on a climb). In
the air it keeps the attitude it took off with. Over a crest whose bend times the
speed squared is more than g (with a little margin), the road falls away faster than gravity can bring the car down,
and the car flies. It lands against the slope under it, so coming down onto a falling road is soft. The robot driver
brakes in time for the tightest bend in braking distance. On phones, leisure drives have a DRIFT button (under PHOTO;
RADIO moved beside pause). In a drift the chase camera swings toward where the car is going, so the slide shows.

The tests `HillsSlowTheClimbAndSpeedTheDescent`, `ASharpCrestThrowsAFastCarButNotASlowOne`,
`PropsLaidPastATightBendAreTakenUp` and `EveryRoadCanBeDriftedThrough` keep them honest.

On tight bends:

- **The other leg.** Scenery laid beside one stretch of road can reach past a bend's centre onto the road's other
  leg. `LevelKit.ClearBends` takes up the level's own props that did. The verges and corn walls test each spot the
  same way (`RoadIndex.Across`: nearer to another stretch than to its own).
- **Streaming.** The road streams in 100 m chunks along the road, and also any chunk within 480 m of the camera, so a
  hairpin's other leg is there however far back along the road it is (`WorldView`).
- **The land between two legs** climbs smoothly from one to the other, and round the inside of a climbing bend,
  instead of stepping where the nearer stretch changes (Level 8's hillsides stood in walls up to 83 degrees in the
  first Unity check). Past the shoulder the land takes the roads' height from `RoadIndex.BlendY`: an 8 m grid, worked out
  at load out to 100 m past the corridor, of every main-road sample within 130 m weighed by one over its distance past
  the shoulder, squared. Right by the road it keeps the road's own height, which the car drives on. The test
  `TheLandNeverStandsInWalls` keeps every level's land under 39 degrees. Props off the shoulders stand on the land as
  drawn (`Track.PropGround`).
- **Wrecks** aren't scattered into bends under 100 m radius (`LevelKit.Wrecks`): the line is narrow there, and a car
  running wide has nowhere to go.
- **A town's ground** belongs to its own stretch of road: a switchback climbing to Springfield was paved over.
- **The fine ground beside the road** (`RoadStrip`) reaches out only as far as its own stretch is the nearest road:
  it stops at a tight bend's centre, and where a switchback's other leg is nearer, at the meeting point found by
  halving. Each strip runs 3 m past that point, so the two overlap with no gap. Half a metre left slivers open where a
  tight S fans its rows out (page 2's pump island, with the return leg 116 m off). It used to run on and lay land over
  the road (`TheRoadsideStripNeverLaysLandOverTheRoad`, `TheRoadsideStripLeavesNoHoleInTheGround`). It draws the land
  as the tiles and props have it.
- **The strip's edge tucks 0.25 m under the shoulder.** Its rows are 4 m apart and the road's 2 m, so on the inside
  of a bend their edges cut the curve differently and part by up to 0.2 m on page 7's 14 m corners. That left a
  hairline of sky between them.
- **The main road's outer edges hang a curtain 0.3 m down** (`RoadSurface.Curtain`), painted as the shoulder. At the
  edge the strip lies 2 to 3 cm under the asphalt, and from a low camera beside the road the sky under the road showed
  through between them as a bright line (page 5's side view). Where the land meets the road the curtain is hidden;
  elsewhere it shows as the asphalt's dark lip. Not on bridges.

## The land (Core/Land.cs, Core/LandMesh.cs)

- **Height.** Inside the drivable corridor the ground is the simulation's own (the road and its verge bumps), so
  the car sits on what is drawn. From the corridor's edge it rises over 90 m into the land's relief: gentle swells
  in Illinois, long swells in Oklahoma with red buttes past a kilometre. The relief rides on the lie of the land
  (`Landscape.Lie`): the road's own climbs and descents carried out into the country round it, weighted by nearness
  out to 320 m, and fading to the road's mean height far off, joined smoothly across its 64 m grid. So a hill the
  road goes over is a hill in the fields too, not an embankment.
- **Fields.** The survey's section-line grid, turned to the level (36 degrees across Route 66 in Illinois, with it
  in Oklahoma): quarter-mile cells cut into one to three strips, each a crop from the style's table (corn, soy,
  stubble, plowed, pasture, fallow; wheat, red dirt, scrub), rows the long way of the strip, a grass margin and an
  ink line round each, gravel section roads with their wheel tracks on every mile line. The crops are October's: the
  red plains' grass (pasture, verges, margins) cured tan and gold, as frames 4 and 6 have it, and the Corn Belt's
  corn ripe tan and its soybeans tawny, as frame 2 and the corn walls have them, not summer's green (LEARNINGS G53).
- **The desert** (`LandStyle.Desert`, since 1 Dec 2026: pages 7 and 8, and page 9 until 14 Dec 2026). The owner's
  recording of page 8 showed
  Arizona planted as Oklahoma, with hay bales, prairie grass and farmhouses: "the look doesn't match with the look art
  references". Open desert has no fields, farms or section roads (`Landscape.Open`).
  - **Ground.** Patches a few hundred metres across, picked by a smooth noise (`Landscape.OpenPatch`, the shader's
    `OLD_OpenPatch` number for number): creosote flats, bare red dirt and pale caliche. The noise is pushed about by
    two finer ones, 75 and 19 m across, so a patch's edge wanders and frays, and the shader blends one ground into the
    next over a few metres, its bushes thinning with it. (Unwarped and picked at a line, they were smooth ovals of flat
    colour from the high camera; LEARNINGS G41.) There are no field edges or gravel roads (`_OLD_LandDetail.w` in the
    shader).
  - **Scrub** (`OLD_Scrub` in `ComicGroundPaint.cginc`). One bush to a cell 2.6 m across (2.1 m on the coast), set
    anywhere in it, 0.6 to 1.7 m round with a ragged edge, olive in the scrub cover's own colour (open country's first
    cover is its scrub). A slow noise thins the bushes to clearings and thickens them to stands, as the cover's mottle
    says. Each bush is a ball of leaves standing on the ground, traced along the view so it hides the ground behind
    it, and along the sun so it casts its shadow (only on ground the sun reaches). Close by, the leaves are clusters,
    darker low down. A bush under eight pixels across fades out, gone at four (the print inks anything that small and
    dark as a solid speck), and from 7 to 20 cm a pixel the bushes hand over to their share of the ground: the
    flatter the view, the more they cover, up to two thirds, as standing bushes hide the ground between them. Seen
    lower than the cells can draw a bush standing (40 degrees up in the desert, 53 on the coast), the bushes are their
    share, and close by, where the ground's photo shows, the scenery's own bushes stand instead; a small one, a few
    dozen pixels across (a pixel 1.5 to 3 cm wide across the view), holds down to about 25 degrees, where its squash
    doesn't show (LEARNINGS G80, G104). Nor are they drawn where a bush would be a hundred pixels across or more (a
    pixel under a centimetre), from any height: that close a painted bush is a smooth ball, and the scenery's own
    bushes stand there (LEARNINGS G121). Otherwise the footprint is taken along the ground's longer axis: along one axis only, a road running with the grid seen side-on measured near at every
    distance, and the scrub drew as streaks. Cleared in towns, on lawns and on bare rock, and on the highway's verge but
    for the desert's, where it thins to about two thirds.
    (It was a value noise cut at its middle, and from the high camera page 8 read as leopard print; LEARNINGS G47.)

    ![Page 8's outcrop at 470 m from 7 m off, the painted bushes lying flat as pads before G104, and after](previews/scrub_pads.jpg)
  - **Stones** (`Verges.Stones`, 15 Dec 2026). Loose cobbles a third of a metre to three-quarters across
    (`rock_cobble`), most within a few metres of the shoulder and fewer out to 25 m, in stony patches tens of metres
    across with barer ground between; none on the panel camera's side of the road past the panel's start, and none in
    town. Drawn to 100 m (less on the lower tiers), about 200 to 400 round the camera, 240 triangles each. Without them
    the floor beside the road was a smooth brown sheet ([LEARNINGS G100](LEARNINGS.md)).
  - **Rock.** The red buttes stand where a noise runs high, held down near the road so none stands within
    `LandDef.ButteFrom` of it (the plains' 700 m; page 8's are 400 m off), and each stands whole wherever it does
    (`Landscape.ButteNoise`). The desert's are mesas as frame 8's: a talus slope, a sheer cliff and a level top, and on
    the highest a second tier the same, laid out in metres from their rims (`Landscape.MesaTiers`), so a top that only
    just rises is a small flat butte, not a cone. Their cliffs are drawn sheer by the canyon's snap (below). Their heights differ by up to 15% either way. Until 15 Dec 2026 their height ramped up
    over the 400 m past `ButteFrom`, and a butte across that band rose as one long smooth bank (LEARNINGS G66).
  - **Canyon** (`LandDef.CanyonFrom`, `CanyonTo`, `CanyonHeight`; page 8's Black Canyon). Along a stretch of the main
    road, red mesas stand either side as frame 8's do (`Landscape.Canyon`): a talus slope from 100 m off the road,
    ribbed with gullies about 30 m apart, a ledge part way up, then the cap rock, a sheer band a third of the height,
    and a level rim. The foot wanders in and out by up to 27 m, buttresses standing forward and bays cut back. At the
    stretch's ends the wall turns the corner as a mesa's end does: the same talus, ledge and cap rock run across the
    road's way, the foot 90 m outside the stretch and the corner rounded over 40 m (`CanyonP`, LEARNINGS G89). They
    fall back to the desert behind them by 310 m. The land's tiles over them are cut finer than their distance asks
    (`Landscape.NearCanyon`: 4 m cells to 320 m, 8 m to 800 m, 16 m to 1.8 km), so the cap rock stays sheer. Even
    4 m cells are coarser than the cap rock's 6 m face set slant to the grid, so on those tiles the land's points next to a step are
    moved onto its foot and rim (`Landscape.SnapToCliff`, called from `LandTiles.Build`) and take the face's own
    normal: the face draws as one flat wall with a clean rim, not a row of teeth. A move is held to a cell; one that
    would fold a square is put back (`LandTiles.Unfold`). Points on a tile's edge move only along it, and these
    tiles hang 12 m skirts. The desert's mesas use the same code ([LEARNINGS G83](LEARNINGS.md)), and their tiles
    are cut as fine (`Landscape.NearMesaCliff`: 8 m cells to 800 m, 16 m to 1.8 km; [G102](LEARNINGS.md)). They
    count as rough country, so nothing is planted on them, and `TheLandNeverStandsInWalls` covers the land within
    100 m of the road, short of them. The Unity check of 1 Dec 2026 found open, flat desert at 2,500 m: "nothing
    closes in". Until 14 Dec 2026 the walls rose as one smooth bank with noise in their height, and read as rounded
    orange humps.
    ![Page 8 from the road at 700 m, before and with the finer cells along the cliffs](previews/mesa_cells.jpg)
  - **Escarpment** (`LandDef.ScarpFrom`, `ScarpTo`, `ScarpFacing`; page 6's caprock, 14 Dec 2026). The high plain
    ends at a line midway between the main road's rim and foot, facing `ScarpFacing`, and the land falls from the
    road's height at the rim to its height at the foot (`Landscape.Scarp`): a level rim, a sheer band of cap rock a
    quarter of the height, steep red slopes ribbed with gullies, a narrow bench, lower slopes and a long foot easing
    into the plain. The line wanders in headlands and bays by up to 175 m. Its face is rough country. The buttes
    stand only on the low plain. Near the road the land follows the road as everywhere else: the land's height grid
    (`Lie`) keeps how open each point is, and only there does the escarpment's own height replace the grid's rounded
    copy of it. Until then the land far from page 6's road rose to the road's mean height, 32 m, and the panel looked
    at a dark red bank where frame 5 has the plain and its mesas.
    The face is wherever the land lies between the two plains (`Landscape.ScarpFace`, from `Lie`), so the banks
    between the switchbacks are face too, not the high plain's farmland (15 Dec 2026). The ground shader paints its
    cap bed, red beds, gullies and grass from `Landscape.Cap` (`_OLD_LandCap`), and junipers stand on it in stands
    (`SceneryPlan.ScarpJunipers`).
  - **Dry washes** (`LandDef.WashSpacing`, `WashAngleDeg`; 16 Dec 2026). Dry stream beds cross the desert floor
    (`Landscape.Wash`, `WashAt`): on page 8 about every 240 m, running 45 degrees across the grid, on page 7 every
    300 m at 10 degrees. Each wanders on its own course with ragged edges, its sand bed 1 to 14 m wide, narrowing and
    widening, and now and then dying out for a few hundred metres. They keep off rock. The ground shader paints them
    (`OLD_Wash`, set by `_OLD_LandWash`): tan sand with long faint gravel bars, a darker low-flow thread down the wider
    beds, and a dusting of sand over the first few metres of each bank. Each bank is cut down to the sand, a quarter of
    a metre at a narrow bed to two thirds at a wide one: the bank between the sand and the sun casts a shadow on the
    sand at its foot, as wide as the sun's slant gives and as dark as the bushes' shadows. The painted scrub is cleared
    from the beds. Painted standing (from above), it grows in every cell for the first three metres or so past each
    bed's edge, mostly big; far off it grows thicker on the banks as their share of the ground. The scenery lines the
    banks (`SceneryPlan.WashBrush`, finding a bed with `Landscape.WashMiddle`). First, a row of bushes in the two metres
    at the sand's edge, one every 4 m of each bank near the road (every 8 m on page 7), gone by 260 m. Then creosote
    half as big again as on the flats, and now and then a small tree (on page 8 mesquite, drawn by the cottonwood kept
    low; on page 7 junipers), spread over a dozen metres, about one plant every 7 m of bank near the road and thinning
    out to 500 m. Nothing stands in a bed. Until then the floor between the mesas was one even sheet of scattered
    bushes (LEARNINGS G132).
    ![Page 8 from the high camera at 1,450 m before (top) and after, and the drone at 2,120 m](previews/washes.jpg)
    ![The drone over page 8's wash at 2,120 m and page 7's at night at 3,150 m, before and after the banks' row and shadow](previews/washes136.jpg)
  - **River channel** (`LandDef.ChannelFrom`, `ChannelTo`, `ChannelTop`; page 9's Los Angeles River, 1,700 to 2,280 m,
    since 14 Dec 2026). The road runs down the river's concrete bed. Wherever the road is below the banks' height
    (`Landscape.ChannelDepth`) the land is a level bed 10 m out past the shoulder, past the drivable corridor, then a
    wall at 1 in 2 up to the banks (`ChannelBed`, `ChannelSlope`). The walls' toe and the deepest rim fall on two of the
    roadside strip's columns, so both are crisp lines. Round the channel the land takes the banks' height, not the
    road's (`BankY`, in the lie and in `BlendY`), so the city stands level round it, and along the rim it is never
    lower than the banks. The road over the bed is the bed's concrete, lanes and shoulders alike, with no lines
    (`RoadSurface`: kind -1). The ground paints the bed, a low-flow stream at the foot of the left wall, the walls and
    the banks (`OLD_PaintChannel` and `ComicChannelPaint.cginc`, set by `_OLD_Channel` and `_OLD_ChannelBank`):
    - the bed is slabs 4.5 by 6 m with sealed joints, and silt in patches and in streaks down the flow;
    - the walls are cast in 6 m panels, with a weep hole in each and a rust stain running down from it, a dark band
      of algae at the foot, and patches where tags were painted out, each a different grey;
    - along the rim there is a coping, then bare dirt, the river path with its yellow centre dashes, and dry weeds
      out to the town.
    Until then the stretch was a town street with sidewalks, shops and two rows of jersey barriers (LEARNINGS G38).
    One of the town's cross streets crosses the channel on a bridge, at 1,985 m (`LevelKit.StreetBridge`; see the
    bridges below). Until 15 Dec 2026 every street on both banks stopped dead at the rim.
  - **Rock paint** (`OLD_PaintRock` in `ComicGroundPaint.cginc`, every butte, mesa and canyon wall): the cliffs are
    buff sandstone in beds 2 to 8 m thick, cream and rust by turns, with desert varnish hanging in dark streaks from
    the beds' tops. Vertical joints split them unevenly, 1 to 14 m apart, each its own width and running down
    through a few beds, and the blocks between are weathered a shade apart (at every 7.5 m, all alike, they drew as
    a board fence's seams, 15 Dec 2026). The talus under them is darker and redder, rilled straight down. Talus,
    ledges and the ground at a wall's foot carry scrub in loose clusters, most bushes small and a few a metre and a
    half across, each its own depth of shade. A streak runs straight down whichever way a wall faces: the detail is
    worked out along x and along z and blended by the face's turn. The joints come from one side only, crossing over
    between 40 and 50 degrees, so a wall at 45 degrees isn't scored with two sets, and only on faces within about 20
    degrees of sheer (on a sloping face turned aside a joint ran slantwise). Every detail fades to its average where
    it would be under a couple of pixels.
  - **No camouflage.** The land's large mottle patches are off in open desert; they drew as camouflage there. The scrub
    is single bushes, not a cut noise, so it averages into an even olive tone with distance and never runs into
    blotches.
  - **Horizon.** Red cliffs in three rings, hazed blue far off, 250 to 320 m high with broken, craggy rims. At 120 to
    160 m they stood as a low flat band in the Unity check. `LandDef.RangeFrom`, `RangeTo` and `RangeHeight` add a
    mountain range behind them between two bearings, lit as slopes, not walls: page 7's Sandias, 1,150 m high on the
    7.6 km ring, east of Old Town (since 15 Dec 2026, LEARNINGS G68):
    - one massif rising from its ends to a ragged crest of summits and saddles at four sizes, not rows of like
      triangles (`HorizonPlan.Range`);
    - low rounded foothills at its foot on a 6 km ring (`HorizonPlan.Foothills`), and no mesa in front of it: the
      cliff rings are cleared between its bearings, 6 degrees each side;
    - faces that fall from the crest, a spur under each summit and a ravine under each saddle, from how the crest runs
      above them (`HorizonPlan.Faces`, in the ring's third UV set), with gullies and lesser spurs down the fall line on
      the high ground only;
    - against the dawn behind it, its faces slate in their own shade and the flanks turned to the left lit pink by
      the sky, as frame 7 has them; haze 0.12, so it stands dark and clear;
    - its colour follows the page's light: the desert at dawn has its own silhouettes (`Palette.Land`), and the
      land's colours move from night to dawn with the look (`WorldView.ShiftLand`).
  ![Pages 7 and 8 in the cloud preview beside frames 7 and 8](previews/desert_pages.jpg)
- **Masks** over the fields: the highway's mown verge (in a town, its frontage: see the towns below; in the desert,
  the bare ground itself, greyed by the road's dust: LEARNINGS G52), farmyard and house lawns, town ground and gravel
  pads, rough country on the buttes and along rivers' banks. Rough country is rock dotted with scrub on the red plains,
  in the desert and on the coast; in the corn belt (pages 1 to 3), where it is only a river's banks and the bluffs'
  woods, it is weeds and rank grass in drifts over bare mud (`Landscape.WildScrub`, `_OLD_LandWild`'s alpha; since
  16 Dec 2026, LEARNINGS G108).
- **Rivers** (`LandDef.Rivers`, `RiverDef`; since 30 Nov 2026, page 2's Vermilion and page 3's Mississippi).
  - The land is carved down to each river's line: a shallow bed under the water, and banks rising from just under the
    water's edge at 0.45 m a metre. They reach as far out as the land's height needs, meeting it in a soft crest.
  - It is only ever lowered. By a road it falls at most half a metre a metre from the road's edge, so a road above a
    river stands on a bluff, not a wall.
  - The banks count as rough country, so no corn, farm or tree line is planted in them (`Landscape.Wild`), and no verge
    grass grows in the water where a bend's verge runs down to it (`Landscape.InWater`).
  - Cottonwoods, a dead one now and then, and scrub line both banks, as Illinois rivers run through the fields in a
    ribbon of trees (`SceneryPlan.RiverTrees`). None stand within 40 m of a road, so the view of the water from the road
    stays open.
  - A river may have wooded bluffs along one bank (`RiverDef.Bluffs`, `BluffSide`, `RiverDef.Bluff`): past a low bench
    by the water 40 to 120 m wide, a face cut by ravines and spurs rises over about 250 m to a rolling crest, and the
    upland behind falls back to the land by 1.4 km out. The bench, face and crest are rough country, not fields, and
    carry woods (`SceneryPlan.BluffWoods`) within the trees' draw reach of the road (1,300 m): thick up the ravines,
    cottonwoods in clumps with a red cedar among them; open glades on the spurs between (`RiverDef.Bluff`'s `ravine`),
    grass with a cedar or a bush here and there; thinner on the bench by the water.
    Page 3's Missouri shore is the first: the river between wooded hills that frame 3 has.
  - `Game/WaterView.cs` draws the water: the river's surface (`RiverDef.Surface`, smoothed along its line) at its
    level, with `ComicWater.shader`. How it is painted is `ComicWaterPaint.cginc`'s, which the look preview draws too
    (`tools/preview/look/water.hlsl`; before 14 Dec 2026 the preview drew no water at all). It mirrors the sky toward
    the horizon over a brown-green body, with ripples running downstream, sun glints, and paler water by the banks.
    The glints fade as the sun is lost in cloud (`_OLD_SunSoft`), so page 3's river under the rain deck has none
    ([G105](LEARNINGS.md)). The ripples are measured in metres, the same size on every river (the Vermilion's, about
    1.9 m across and 1.7 m along), and fade where one would be smaller than a pixel, leaving long soft swells. Laid by
    the river's width, page 3's Mississippi ran them 100 m across and streaked like a ploughed field. The water is
    fogged as the land is.

    ![Page 3's river beside the truss from the drone at 3,100 m, white glints under the rain deck before G105, and after](previews/river_glints.jpg)
  - Tested by `CoreTests.Page2sRiverRunsUnderTheThirdHairpinAndNothingStandsInIt`, the land-slope test and
    `CoreTests.Page3EndsLookingThroughTheTrussOverTheRiver` (the water behind the panel's car, the bluffs past it).
- **Bridges** (`LevelDef.Bridges`, `BridgeDef`, `LevelKit.Bridge`; since 30 Nov 2026, page 1's Skyway over the
  Calumet and page 3's Chain of Rocks over the Mississippi).
  - The road's own profile is the deck, and the car is held to it: the drivable width narrows to the road and shoulder
    (`RoadPath.Narrows`, `BoundsAt`).
  - The land under a bridge lies at its ends' height, or the bridge's own `Ground` for one that climbs high over flats.
    It falls to that from each end at an abutment's slope, carved to any river below, and nothing is held up to the
    deck. The ground strip beside the road meets the land there, not the deck's edge. The land's lie takes the ground
    under a bridge, not its deck.
  - `Core/BridgeFrame.cs` builds the steel and concrete as quads, so the game (`WorldView.BuildBridge`) and the look
    preview draw the same bridge. The owner, 14 Dec 2026: "Don't miss the details of each asset."
    - Every bridge: the deck's sides and underside on two girders, and piers every 36 m with a cap beam, down to the
      ground or the bed.
    - A road bridge (the Skyway): safety-shape concrete barriers poured in 6 m lengths with dark joints, a
      galvanised rail on posts every 3 m, and lamp standards every 48 m on alternate sides.
    - A truss (the Chain of Rocks, colour-script frame 3): an 8 m Warren truss 6.5 m high. Its verticals and diagonals
      are two flats with zigzag lacing between, as riveted bridges of 1929 were built, with gusset plates at every
      joint, a boxed top chord, an I-beam bottom chord gone to rust, overhead struts with knee braces and cross
      bracing, and a pipe railing along each side. The deck runs on 0.7 m past the road's edge, under the bottom
      chord, so no slot opens along the truss's foot onto the ground 9 m below.
    - A street bridge over a channel (`LevelDef.Crossings`, `BridgeFrame.Crossing`; page 9's Los Angeles River, as
      the river's bridges of the 1920s and 30s are). It crosses square to the road, and it is one of the town's cross
      streets (`TownPlan.Lay`): the street's own blacktop runs over the deck from rim to rim, straight between the
      banks' heights at its ends (`TownStreet.DeckA`, `BridgeFrame.Deck`), and on into the town either side. Under it
      a slab on five haunched girders, deepest over the piers and curving up to mid-span, so from the bed its fascia
      reads as an arch, with a proud ring along the soffit. Two pier walls stand along the walls' toes, past the
      drivable corridor, with cap beams and pilasters up the fascia. On the deck, raised walks and a balustrade (a
      plinth, a cap rail, posts about 2.6 m apart and four balusters between), pylons over the piers and at the
      ends, and an iron lamp standard on each pier's pylons. The girders run on into the walls' slopes, as a bridge
      seat does. Over everywhere the car can go it is 4.5 m up or more. It is drawn only: nothing of it is in the
      simulation, and the road under it isn't narrowed. Seen in the preview (chase at 1,900 and 1,960 m, high at
      1,900 m, drone at 1,985 m); not yet seen in Unity. There's no chain-link fence along the rim: its posts and
      mesh would be under a pixel from a few tens of metres, the specks the comic print must not have.
  - Every bridge is drawn weathered, not in clean flat paint (part 7, `ComicLight`'s `OLD_Weathered`, since 16 Dec
    2026): its faces blotched a metre or two across and finer, and down every upright face streaks a hand or two wide
    where the rain runs off, rust-brown on the steel and dark water stains on the concrete and the pier's timber. Far
    off, where a streak would be under three pixels, a face takes their average, so nothing shimmers. LEARNINGS G107.
  - Tested by `CoreTests.ABridgeStandsOverTheRiverAndHoldsTheCarToItsDeck` and
    `CoreTests.Page9CarriesAStreetOverTheChannelClearOfTheCar`.
- **The sea** (page 9's Pacific): a river 6 km wide past the shore (`LandDef.Rivers`), marked `RiverDef.Sea`, so the
  water shader draws it deep blue-green with waves the same size every way, in metres across the world, and no banks
  (`ComicMaterials.Sea`). As a river its ripples ran 3 m one way and 860 m the other, and the sea came out an olive
  mudflat streaked across (Unity check, 2 Dec 2026). Between `LandDef.SeaFrom` and `SeaTo` (bearings, degrees) the
  horizon's rings are left out (`HorizonPlan.Open`), rising back up over 12 degrees either side (`HorizonPlan.For`),
  so the sea runs flat to the sky. Rings sunk to the water's line still stood 20 m over it as a dark wall from the high
  camera (LEARNINGS G43). The coast's land (page 9) has low brown hills on its horizon and its mountains, not the
  desert's red cliffs.
- **Southern California** (`LandStyle.Coast`, page 9, since 14 Dec 2026: "Improve the landscape art for all the
  levels. Game should be an artful escape"). Open like the desert, no fields or farms (`Landscape.Open`), but its own
  ground and plants. Page 9 had stood in the desert's red dirt, and its towns' lots drew orange.
  - **Ground.** Golden dry grass in patches, dark chaparral grown shoulder to shoulder in others and dotted thin
    through the grass,
    a bare brown patch here and there (`Landscape.CropTable`). The shader paints grass blades close by on the coast's
    open land, as on the plains, and no desert pebbles (`_OLD_LandDetail.w` 2, `Landscape.OpenKind`).
  - **Plants.** Chaparral bushes along the road and thinning out, and now and then a live oak, round and spreading,
    6 to 9.5 m tall (`SceneryPlan.OpenTree`); a live oak at the fence line too (`Verges`).
  - **Towns.** Pale concrete and watered green lawns (`Palette.Land`), stucco under red tile (`TownZone.Coastal`).
- **Two great mesas** (`LandDef.MesasFrom`, `MesasTo`): on a red-plains page, two flat-topped mesas 150 and 120 m up
  on a ring 2.6 km out, one a fifth of the way in from each end of the arc (page 6's frame 5).
- **Eroded breaks** (`LandDef.Breaks`, page 5's frame 6): on a red-plains page, low rolling ridges in place of the
  caprock's mesas, 50 to 250 m at 7 km and lower in front (`HorizonPlan.Breaks`). Most of their rise is in ridges a few
  degrees across, as the side camera's 34-degree lens sees them; broad swells alone read as one flat band.
- **A city's skyline** on the horizon (`LandDef.SkylineFrom`, `SkylineTo`): tower silhouettes across a range of
  bearings, in the middle layer of the horizon, so the city stands at that bearing wherever the car is (page 1's
  Chicago's towers).
- **A city's streets** (`LandDef.CityFrom`, `CityTo`; `TownPlan.LayCity`): the city between the road and its skyline,
  on the land's own grid. Blocks are a quarter by a half of a section (100 by 200 m), so the section roads fall on
  its streets. Each block side is one row, picked by neighbourhood (a value noise 800 m across): two- and three-flats
  in red or buff brick (`city_flats`, `city_flats_buff`) or brick bungalows with their garages on the alley
  (`city_bungalows`, `city_bungalows_b`: two orders of houses and garages, each lot's garage its own, a two-car or
  one-car frame garage in white, grey or green siding, a brick one under a flat roof, or a concrete pad; LEARNINGS
  G117), their walls laid course by course in the model shader (part 8, `OLD_Brick`; greystones'
  limestone weathered, part 7; LEARNINGS G112). Six-storey blocks with roof water tanks stand on the corners where
  the half-mile streets cross, and now and then along them (`city_block_tall`). Within 450 m of a river, works with
  sawtooth roofs and brick stacks and tank farms (`city_hall`, `city_tanks`). Street trees, and a park of cottonwoods
  on one block in 25.
  The highway's right of way, between the verge's weeds and the first rows, is grown over in clumps along about a third
  of its length: half scrub, half cottonwoods with a dead one now and then, from 24 m out, off the streets, the lots
  and the bridges (`TownPlan.RightOfWay`; until 15 Dec 2026 it was bare mown ground, 100 m wide where the block sides
  don't fit a bend; over half its length, four pieces in five trees, it cost page 1's drive 15% more render time).
  Not on the coast. The city's
  ground is town ground (`Landscape.CityAt`), which keeps fields, verges and scenery out of it, and the ground shader
  lays the streets on it along the same block lines (`OLD_PaintCity`, on when `_OLD_LandLot.w` is 1): asphalt 9.6 m
  between the curbs, with a dark gutter and square-sawn patches (a trench across, a lane relaid: `OLD_StreetPatch`,
  LEARNINGS G109); a grass parkway, where the street trees stand, and a concrete walk
  in its slabs; asphalt out to the walk on the half-mile streets; an alley down each block's middle; worn grass yards
  round the houses. Where a walk is under a pixel or two it gives way to its mix with the parkway, and far off the
  whole city to its average, so no hairlines are ruled across it. Past CityTo the horizon's near layer is low roofs
  with gaps for the streets (`HorizonPlan.Roofs`), not trees; and no corn is planted along a city page's road.
  Page 1: 30 m to 1.5 km, about 6,850 blocks.
  On the coast (page 9, 30 m to 1.5 km, 15 Dec 2026) the same grid lays Los Angeles: Spanish bungalows in stucco with a
  drive down the side to the garage, their roofs red tile, grey shingle or flat behind a parapet, in two rows that
  order their houses differently (`city_la_bungalows`, `city_la_bungalows_b`); fifties ranch houses under shingle
  gables with their garages to the street, where the neighbourhood noise runs low (`city_la_ranch`); two-storey
  apartments over their carports where it runs high (`city_la_apartments`); a pool in some back yards; and on every
  eighth street a boulevard of one-storey shops behind parapets, with awnings and a pole sign (`city_la_shops`). The
  far version of each house row keeps its garages, drives and pools. The yards are watered lawns, worn only here and
  there ([LEARNINGS G92](LEARNINGS.md)). No works; the parks and the street trees are fan palms, planted a street at a time as
  Los Angeles plants them: they line the boulevards and about one street in three, half a mile at a time, two to a
  house within 600 m of the road and one out to 1.1 km, and stand alone on one lot in seven of the rest, so the palms
  stand over the roofs to the horizon. About 2,000 are in reach at once, most of them in their distant version
  ([LEARNINGS G54](LEARNINGS.md)).
- **The city is painted as a city** (kind 3 in `ComicHorizonPaint.cginc`), in two depths: a denser block of lower
  towers 3 km out, paler in the haze, and downtown 2.4 km out in front (`HorizonPlan.Towers`). Each building stands in
  its own slot (1.2 degrees downtown, 0.8 behind; `Layer.Cell`). Most step back as they rise, once or twice, some
  carry a lantern on top and a quarter a mast, and a few downtown reach 400 m among many lower ones. The shader tells
  the buildings apart by their slot: each is glass or stone, lighter or darker, and most are seen corner-on, one face
  lit by the low sun and one in shade. A few rooms are lit, dim amber, two floors at a time, with a darker band of
  plant floors every 40 to 70 m. City rings are drawn square, each sample's height held to the next (`Horizon.Ring`);
  joined sample to sample, the setbacks sloped and the towers drew as rounded bullets. The horizon is sampled every
  eighth of a degree (`HorizonPlan.Segments`, 2,880). History: drawn as rock walls until 30 Nov 2026, as spikes at
  half-degree samples until 1 Dec, and as one row of flat grey blocks until 14 Dec (the Unity tour).
- **Steel mills** on the horizon (`LandDef.MillsFrom`, `MillsTo`; `HorizonPlan.Mills`): long low halls in blocks,
  blast furnaces over them and stacks 55 to 95 m up, one sample wide. Page 1's Calumet mills stand at 246° to 281°,
  their stacks against the setting sun.
- **A burning city** (`LookPreset.Smoke`: two bearings, how many columns, how dark): columns of smoke rise in the sky
  from behind the skyline, bending downwind and billowing out as they rise, their feet lit orange
  (`OLD_SkySmoke` in `ComicSkyPaint.cginc`). Fires glow along the city's foot in patches (`ComicHorizonPaint.cginc`).
  Page 1 has five columns over 250° to 318°.
- **Mountains** (a range, kind 0 above 60 m): spurs run down from the crest, each lit on the sun's side and shaded on
  the other, with ravines between; they drew as flat grey cut-outs at page 7's dawn in the Unity tour of 14 Dec 2026.
  **Mesa strata** are beds of uneven thickness and contrast that pinch out along the wall; a single sine of 5.7 m
  drew even stripes like scanlines across pages 7's and 8's far mesas.
- **Tiles.** A quadtree of square tiles round the camera, 64 m (4 m cells) near it and coarser out to 2.6 km, with
  skirts; a hole along the highway where the strip beside the road is drawn finely instead (WorldView). The hole
  stops at the road's two ends (`LandTiles.PastEnds`), where the strip stops too. Until 14 Dec 2026 it went on round
  each end in a half-disc 63 m across with no ground in it: the side camera at page 5's start looked into it and saw
  the sky through the land and the cut tiles' skirts as a dark striped wall (owner: "the starting point background
  isn't realistic").
- **The horizon.** Three layers of silhouettes drawn with the sky (`HorizonPlan`): tree lines, woodlots and a
  town's elevator or water tower in Illinois; swells, then buttes and mesas in Oklahoma (flat caprock over cliffs
  and talus). Their rims break back in benches and steep risers, as cap rock does, a little in Oklahoma and boldly
  in the desert (`HorizonPlan.Mesas`' `jag`; LEARNINGS G65). Day fog ends at 2.2 km, night at 1.2 km. Each ring is lit as the land it
  stands for (`ComicHorizon.shader`, `ComicHorizonPaint.cginc`, since 29 Nov 2026; they were flat cut-outs): the
  buttes' talus pale, their walls banded with strata and cut by gullies under a dark caprock, tree lines in lumpy
  crowns lit on top, swells in patchy fields, a range's mountains in spurs and ravines; lit or shaded by the way each
  faces the sun, rimmed when it's behind them, then hazed by distance. A ring that is the plain going on (a tree line, or
  the red plains' low swell at 3 km) is never clearer than the land at its distance, out to the land's 3 km, so under
  page 3's overcast and pages 4 and 5's short haze it fades with the fields and the hills rise out of it (LEARNINGS G93). A ring's colour is its material's
  (`_HorizonColor`), so it changes with the page's light (`Horizon.Recolour`). Each layer of detail (strata, gullies, talus, crowns, windows) fades out as it gets
  finer than about three pixels (`OLD_HKeep`, by `fwidth`). Through the side camera's long lens the strata were
  finer than a pixel and drew as hard stripes across the mesas (14 Dec 2026).

The ground has relief for the light to rake across (since 29 Nov 2026; flat colour under a low sun read as paint):
rows and furrows are ridges as well as colour, the soil has clods and grit close by, grass (pasture, margins, verges,
lawns) has blades and clumps, all fading out by their size on screen; the mottle is gentler, at more sizes. Rows
and furrows wander and rise and fall along their length as a planter leaves them: the whole field's rows bend
together over tens of metres, each pass of twelve a little off the next, each row with its own small wobble, never in
ripples across the field (LEARNINGS G96); dust lies pale on their crests,
and close by the soil has clods and pebbles.

On the steep sides of rough country the rock shows its strata: beds of uneven thickness, 2 to 8 m, a little paler or
darker, graded into each other and dipping along the cliff, faded out where a bed would be under a few pixels. Until
14 Dec 2026 a hard ledge every 3.4 m drew as ruled contour lines across page 8's buttes.

The shader is `ComicGround.shader`, painting from `ComicGroundPaint.cginc` with the same numbers as
`Landscape.FieldAt` (keep the two in step). `tools/shaders/check_ground.sh` compiles its HLSL. If it can't run on a
device, the land falls back to ComicToon with the fields' colours in its vertices.

## The scenery (Core/Scenery.cs)

Farmsteads, all laid out one way (Core/Farmstead.cs), as real ones are (owner, 29 Nov 2026: "Even the farm houses
are just placed randomly"):
- the house faces its road, set back behind a front lawn with a shade tree or two;
- a gravel drive runs from the road past the house into the barnyard, with a gap in the roadside fence where it comes out;
- round the barnyard, square to the road, stand the barn, the machine shed and the grain bins in a row (in Illinois
  often a stave silo), with a yard light and now and then a windmill;
- a windbreak runs along the back and down one side.

They stand on the gravel section roads, every kilometre or so along the highway itself (fewer out west), and where a
level places them by hand (`LevelKit.Farmstead`: Level 3's two). Corn, verge grass and bushes don't grow on their lawns,
drives or yards (`Landscape.Cleared`). A farm is laid only if none of its buildings stands within 25 m of any road,
and none of its yard lights, tanks or trees within 14 m (`Scenery.Lay`). It used to be checked only against the road
it faces, and on page 5, where the road comes back past itself, a barn stood in the other leg (owner, 14 Dec 2026:
"there is house in the middle of the road"; `CoreTests.NoSceneryStandsOnOrBesideARoad`, all nine pages). The scenery
also has hedgerows, woodlots, pole lines, round bales (a few loose rows where the baler dropped them, 30 to 50 m
apart, or a line of them hauled end to end to a field's edge); in Illinois
piles of granite fieldstones at a third of the fields' corners (`rock_granite`); and in Oklahoma a wind farm, pumpjacks,
red sandstone outcrops (a boulder or two with smaller rocks round them, most on the rough ground), and eastern red
cedars (`tree_cedar`), half of every hedgerow's trees and a few standing alone in each pasture. Nothing stands in the
corridor, near a level's own roadside buildings, or in a town; just past it, at the fence line, `Core/Verges.cs` puts
a fieldstone pile every few hundred metres in Illinois and a lone cedar in Oklahoma, so the photographs reach the
roadside. On pages 2 to 6 a post-and-rail ranch fence runs 12 to 16 m out (`LevelKit.Fences`): bays end to end in runs
of a dozen or more, a bay down now and then, a gap where a farm's drive comes out; grass grows along it, and the car and
the gangs' riders go through it (KRAK). It is drawn instanced with the scenery. Until 16 Dec 2026 it stood as one- and
two-bay pieces scattered along the road. Where a level has no farms (`FarmChance` 0: Chicago, Albuquerque, Arizona, Los Angeles) none are laid along
the highway either. Until 1 Dec 2026 the highway's farms ignored it.

In the desert and on the coast (`SceneryPlan.DesertPlants`; chaparral and live oaks on the coast) creosote (`bush`, 1 to 2.5 m tall) grows thick near the road, a bush every
25 m or so, and thins out by 380 m, with now and then a small juniper. Through it stand saguaros (`LandDef.Saguaros`,
page 8), thick near the road and thinning to 1.4 km, or New Mexico's junipers (page 7). The saguaros come in five
kinds (`SceneryPlan.SaguaroKind`): young ones with no arms, one arm, two, old ones with four, and some with an arm
drooping before it turns up, each arm leaving the trunk at its own height and its own way. There are no hedgerows, pole lines or bales. Where the land has dry washes (pages 7 and 8, above), the bushes away from them are 0.6 as thick, and most of the brush lines the washes' banks. The roadside is
bare red dirt with a creosote bush every 7 m or so, bunches of dry grass a few metres apart (`grass_bunch_desert`; until 16 Dec 2026 Oklahoma's patches of sod, which lay beside the road as pale straw mats), and at the fence line a saguaro or a juniper. The plants grow on the rock too (`Land.Rock`: the canyon's talus and ledges, the mesas' tops and gentler sides), half as thick, but not where it is steeper than 31 degrees (`Land.Steep`); until 16 Dec 2026 they kept off it, and page 8's canyon stood on bare orange skirts. Nothing
tall grows on the panel camera's side of the road during the Panel Run. The saguaros are drawn by the game until there is
a model (`Game/Saguaro.cs`), 4.6 to 8.4 m tall, a pale sage green (lit about `#758551`), twelve pleats round it (each a rounded crest and a sharp dark groove), the crests paler where the spines catch the light, the foot grey and corky, its skin matte (part 6, `ComicMaterials.SetMatte`). (Until 15 Dec 2026 it was olive, which the midday sun turned beige, with its ribs as faint lines; until 16 Dec it mirrored the blue sky like the base part, which turned a column slate grey, and its arms' rings turned a quarter at the elbow, winding the ribs into streaks; and until 16 Dec its green, judged on a preview that drew it inside out, was a toy's kelly green with black grooves.) `SceneryView` draws it instanced like the rest: whole near, and from 92 m a plain
eight-sided version whose ribs would be under a pixel.

Los Angeles's palms (page 9, 14 Dec 2026) are Mexican fan palms drawn by the game (`Game/Palm.cs`), as the saguaros
are: a slim trunk ringed with old leaf scars, swelling at the foot and leaning a little, a skirt of dead fronds hanging
under the head, and a head of pleated fans, each frond on its own stalk, the young ones standing up, the old ones
drooping, all matte as the saguaros are (until 16 Dec 2026 the trunks mirrored the sky and stood at dusk as pale lilac poles, like the street lamps'). They come in three kinds (`SceneryPlan.PalmKind`): 12, 19 and 24 m, the short ones with the fullest heads and
skirts. They line the boulevard and stand in the yards; the owner's `palm_tree` model drew as shards at the boulevard's
distance. Each is drawn in three versions: whole to 14 heights (3,280 triangles for the 19 m palm), then with fewer
sides and fingers (1,200) to 45 heights, then distant (244): a four-sided trunk, a one-band skirt and two-fingered fans
without stalks.
`SceneryView` draws it all instanced in 384 m cells, with a reach per kind by tier, each plant fading in and out and
handing over between its versions smoothly (with the level's own trees, bushes and corn). Between versions the leaves
dissolve pixel by pixel, the next version filling the pixels left; at its reach a plant thins by clumps into the haze
instead, as nothing follows it there (LEARNINGS G76). Reach and versions go by how big a plant stands on the screen,
not by metres alone: through a lens k times narrower than the side-on camera's 16 degrees (`ShotCamera.SceneryLens`, at
most 3 times), each stands as if k times nearer, so a trackside camera 90 m off sees the short grass round the car. The
chase and side-on cameras, by which the reaches were judged, are unchanged (LEARNINGS G131). Rotors turn, pumpjacks nod and
the wind farm's lights blink at night. A level's own windmills, turbines and pumpjacks (`WorldView`'s props) move by the
same rule (`SceneryView.MotionOf`, `Turn`): blades spin about their hub, a pumpjack's beam nods 16 degrees about its
bearing. Until 15 Dec 2026 the props spun every moving part like a windmill's, so page 5's pumpjacks rolled their
beams over (LEARNINGS G74). The trees, shrubs and corn are grown models with leaf cards and three
levels of detail (see ASSET_CONTRACT.md, "Trees, shrubs and corn"); they were balls on sticks until 29 Nov 2026, and
carry the owner's photographed leaves, bark and corn plants since.

Two things match the owner's key art (L1, L2, L10), where the game had bare ground and bare poles:

- **The verges' grass** (`Core/Verges.cs`), each state's own, from the owner's photographs: in Illinois brome and
  fescue gone to seed, giant foxtail, Queen Anne's lace and chicory (`verge_grass`) over mown grass grown back and dry
  straw tufts (`grass_tuft`); in Oklahoma little bluestem gone copper, sideoats grama, soapweed yucca and broom
  snakeweed (`prairie_grass`) over buffalo grass and blue grama (`grass_tuft_prairie`). The tall runs stand 1.6 to
  3.2 m apart down both sides of the main road, 0.8 to 3 m past its shoulders, turned up to 35 degrees off it, taller
  and shorter over stretches of tens of metres (a value noise along the road) and breaking where they are thinnest,
  lower toward each break: about 8% of the roadside. Laid every 2.4 m at one height, the one model's tall weeds came
  round on a beat and its single gaps cut it into square-ended blocks, a planted hedge near by and a row of bales far
  off (page 2, 14 Dec 2026). None in a town, on a detour or cross street, or against the level's own props. Under and
  round them, patches of short grass from a metre past the shoulder out to 5 to 15 m (wandering over tens of metres),
  shorter all the way out and thinning over the last part, drawn only within 70 m of the camera: from a car the ground
  beside the road is grass standing up, which no painting on flat ground can show. The short grass grows in drifts
  about a dozen metres across, close set, shorter and thinner to their ragged edges, with mown verge between and only
  now and then a patch. A shorter patch keeps its width and loses only height (`ScenePiece.Rise`), so a drift's edge
  stays one cover; shrunk whole, its patches stood apart as pale tufts on dark feet, a flock of sheep on the verge
  (G131). Strewn evenly, from page 2's crane every patch stood apart as a pale clump, popcorn on the
  verge, and the Corn Belt's verge under it was painted the brown of dirt; it is mown grass now (LEARNINGS G101). Kept
  whole to 11 m and cut off there, it lay beside page 5's road as a bed with straight sides (G111). On a side-on page's
  camera side (pages 2 and 5) the verge is mown 3 m wider and the grass past it kept under the side camera's sight of
  the asphalt's edge, so none comes up over the near lane or the car's wheels (G116). Both draw from their
  own random sequences. The painted ground under and past it takes the light through its blades too, looking toward a
  low sun (`OLD_GrassThrough`, by each crop's `Crops.Stands`; G111).
  ![The verges before and with the short grass](previews/verge_grass.jpg)
  ![Page 2's crane before and with the drifts on a grass verge](previews/verge_drifts.jpg)
  ![Page 2's right verge at 1,200 m before and with patches that keep their width](previews/verge_sheep.jpg)
  ![The trees, corn and verges before and with the owner's photographs](previews/vegetation_photos.jpg)
- **The cornfields** (`Core/Crops.cs`): in L1 and L10 the corn stands in walls taller than a man; the land's own
  fields are painted on the ground, so along both sides of the main road the first cornfield out (to 600 m) is
  planted with `corn_patch` two deep, turned to the field's rows (nothing beyond a field's first rows shows over
  2.7 m corn from a car). None in towns, on rough ground or section roads, or where the level planted its own corn.
  Far off, a patch and a run of grass are three crossed cards with a picture of the whole; their normals point up, as
  their near versions' do. Until 14 Dec 2026 they bent out from each patch's middle, as a tree's crown does, so every
  patch was lit on one side and dark on the other, and a field's edge stood on the horizon as a row of light and dark
  blocks, read in the Unity tour as a wall of hay bales (`tools/blender/r66_trees.py`, `impostor(canopy=True)`).
  Over the corn's crossed cards lies a level card at its tassels with the patch's top as seen from above
  (`canopy_top`), its gaps shaded and closed, its outline the canopy's own: from above, the crossed cards alone stood
  on the fields as rows of tan crosses (page 3, high camera, 15 Dec 2026).
  A corn patch's and a grass run's foot lies on the slope under it (`Core/PlantSlope`, sheared by `SceneryView` and
  the preview): stood level, each 6 m patch's flat foot hung over the ground downhill, and a field's edge on a slope
  stepped like stacked bales (page 2's hairpins, 14 Dec 2026). Sheared, the stalks stay upright.
  ![The corn, the trees and the plowed soil, before and now](previews/vegetation_soil.jpg)
- **The far towns' landmarks** (Illinois): a grain elevator, often with a water tower beside it, a kilometre or more
  off the road, standing in the haze as L1 and L10 have them (the Meshy models). They were cut into the horizon's
  ring, where they came out as sloped green humps.
- **The wires** (`Core/PowerLines.cs`): four on every pole line, the scenery's and the level's own
  (`telephone_pole` props, one line per road and side, with any `power_pole_down` in it: the spans run down to its fallen crossarm), from the crossarms' insulators, each span sagging 2.5% of
  its length; a gap in the line (over 75 m) leaves that span bare. `WireView` meshes them per 384 m cell and
  `ComicWire` draws each at its true width, never thinner than a pixel, fading where it would be.

Props stand on `Track.PropGround`: the road's surface on the road, the simulation's terrain beside it, the land beyond.

![Before and after: the vegetation](previews/vegetation_before_after.jpg)

## The towns (Core/Towns.cs)

Each `TownZone` (`Adobe`: built in adobe, as page 7's Old Town, each house in a walled yard behind it since 15 Dec 2026, LEARNINGS G94; `Coastal`: Los Angeles's stucco under red tile, shops with awnings and palms in the yards, since 14 Dec 2026): a front row facing Route 66 (stores downtown, shops and houses in a small town) wherever the level's
own businesses, detours and cross streets leave room; cross streets every 90 m (or where the level lays them,
`TownZone.Streets`: page 7's lanes leave their mouths open between the walls, LEARNINGS G123) and back streets parallel to the
highway; rows of stores and frame houses on lawns behind, a yard tree here and there, one church, street lights.
Everything is laid only where it is truly as far from the highway as it is meant to be, so at a corner the back
streets bend round its outside and meet inside it, and a row steps by metres along itself; the streets' paving is taken,
so nothing is built on it (LEARNINGS G71). Each building's lot is its footprint, 0.25 m bigger all round, so a downtown's stores stand shoulder to shoulder, 0.5 to
3 m apart, as a Main Street's do (LEARNINGS G26); a small town's shops and houses keep gaps of 4 to 14 m.
Springfield is a downtown 800 m long; Oklahoma's Hollis Bend is a few blocks at the motel.

**The frontage** (since 14 Dec 2026). Where the highway's edge is a town's ground (`Landscape.KerbAt`), its shoulders
are blacktop to a concrete gutter at a curb (`RoadSurface`: kind 2 plus the shoulder's width), not gravel. Past the
curb the ground shader lays the frontage out to the front row, in the road's own metres, which the strip beside the
road and the land's tiles near it carry (`GroundData.Road`, the ground mesh's UV3; `OLD_PaintFrontage`, set by `_OLD_Frontage` from
`Landscape.Frontage`, the page's first town):
- a small town in the Midwest (page 1): the curb, a strip of worn grass 1 m wide, a 1.6 m walk scored every 1.5 m,
  then a house's lawn or a shop's car park, its stalls 2.75 m apart nosing in to the building, a stain under each
  engine;
- the coast (page 9): a 3 m grass strip where the palms and the street lights stand, the walk, then a lawn, or a bed of
  ice plant and the car park;
- adobe (page 7): a brick walk in running bond 2.4 m wide, then packed earth;
- a downtown (Springfield, not played): brick along the curb and the walk in 1.5 m squares out to the shop fronts.
The cross streets run in to the curb, across the walk. It was a bare pale apron of slabs on the land's own grid, at an
angle to the road on page 7, with gravel shoulders between it and the lanes (LEARNINGS G37). The frontage ends
with the town, straight across the verge, where its ground falls below nine tenths: until 15 Dec 2026 plain slabs
faded out with the town's ground over the 80 m past its end, a ghost of pavement over the grass (LEARNINGS G81).
The town's own streets, cross and back (`TownPlan.Streets`), are laid as roads too (`RoadSurface.AddStreet`, a
hand's breadth over the land): blacktop to a 0.45 m concrete gutter pan at each side and a 0.6 m curb top, painted
by the road shader as a town's shoulder is, with the asphalt photo and no lines. They were flat quads of one tone,
pale slabs from the drone (LEARNINGS G40).
**The yards** (since 15 Dec 2026). Each house stands on a lawn (`Landscape.Yards`), and one more lawn lies behind it,
2 to 22 m past its back wall, so the ground between the front row and the row facing the first back street
(`TownPlan.FirstBack`, 96 m out) is all yards; shops, the church and adobe keep their lots' ground. The ground shader
(`OLD_PaintYard`) cuts the lawns into lots 15 to 19 m wide along the road, each its own: watered, gone to straw, now
and then on the coast a bed of gravel. Behind most houses a concrete patio; a fence down each side of a back yard and
one across where the two rows' yards meet, wood in the Midwest and block walls on the coast; on the coast a swimming
pool in a third of the back yards, its deck round it. The front yards stay open to the street. From the high camera a
town's blocks had been the lot's bare dirt (LEARNINGS G42).

Down a river channel (the land, above) there is no curb or frontage. The town stands back on the banks past the path
along the rim (`Landscape.ChannelTownFrom`, from the rim where it is deepest), its cross streets start at the path, and
a cross street marks each end of the channel, where the walks end at a corner and the ramp down begins.

## The models

Built from parts like the rest of the route66 kit: `tools/blender/r66_land.py` (grain bin, stave silo, machine
shed, round hay bale, wind turbine, pumpjack, yard light) and `tools/blender/r66_town.py` (four stores, two houses,
a church, Los Angeles's two stucco houses, stucco shop and two-storey stucco block, and Old Town's four Pueblo
Revival buildings: a shop under its portal, a two-storey block over a terrace, two casitas, and two walled yards; and the workshop behind the
locked garage's Meshy front, `old_town_garage_back`, 9 m deep under parapets lower than the front, so the two read as
one building). The pumpjack's horsehead is a plate whose face is an arc about the beam's bearing, so its bridle (two
wire ropes over the face to a carrier bar, the polished rod under it) leaves it plumb over the well; a crank and a
cast counterweight stand either side of the gearbox, and the pitman arms come down to the cranks' pins. A store's side walls,
seen at every gap and block's end, have their parapet stepping down toward the back, a shop window round the front
corner, a storeroom window, a side door, the upper floors' windows and a downspout (LEARNINGS G27). See [ASSET_CONTRACT.md](ASSET_CONTRACT.md) and `docs/previews/route66.png`.

## Seeing it without Unity

`tools/preview` draws a level's land from the chase camera, from above, or at a farmstead, with the real ground
shader and the scenery, towns and the levels' own props (see its README).
