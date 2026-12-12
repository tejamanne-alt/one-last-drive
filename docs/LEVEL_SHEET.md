# Level sheet: nine levels on Route 66

> **Replaced on 30 Nov 2026 by [NINE_LEVELS.md](NINE_LEVELS.md)**, which the owner approved: nine pages, one per
> colour-script frame, on a 48-hour clock. This sheet stays for its places, light and camera words, which the script
> builds on.

These are nine of the GDD's eighteen levels, one for each frame of the colour script (art/references/look/L2). Each is a real Route 66 place, built the way it really looks: its light, plants, roads and buildings. Real places keep their names. Every business, sign and installation in the game is our own design. Levels 2, 5, 6, 10, 12 and 14 to 17 sit between these and are unchanged.

Plan for owner review, 29 Nov 2026 (owner: "Create a sheet for 9 level design with iconic locations in the Route 66 with realistic scenes and cinematic moments"). It follows [GDD.md](GDD.md)'s level list and look; the frames are in [previews/level_sheet/](previews/level_sheet/).

## One trip, one sky

Leave Chicago about 25 September, when the sun sets straight down Adams Street, and reach the Pacific about five weeks later. That keeps the sky and the land true from level to level: gold corn in Illinois, a late-season storm in Oklahoma, the Milky Way's core still in the evening sky in the south-west, a cold clear dawn in Arizona, and the Orionid meteors (around 21 October) for the Level 16 meteor shower in the Mojave.

## The camera words

- **Chase**: the game's camera, behind and above.
- **Low side**: alongside at bumper height.
- **Crane**: rises over the car or comes down to it.
- **Drone**: high up, looking down.
- **Long lens**: far ahead, compressed and flat.
- **Look-back**: turned round to the rear.
- **Slow-mo**: the game's slow motion, as on a PIT or a boss entrance.
- **Panel freeze**: the comic split panel with lettering.
- **Side-on**: a whole level filmed alongside, as the colour script frames the car ([SIDE_ON.md](SIDE_ON.md)).

_This is a design sheet. Nothing in it has been built or run in Unity. Levels 3 and 8 are built, with the roads relaid
with bends and hills on 30 Nov 2026 (so their metres here are the sections', not the corners'); Level 9 is built
side-on as a first pass, without the Dust Kings and their boss, and so is Level 2, which sits between this sheet's
levels ([SIDE_ON.md](SIDE_ON.md))._

## Level 1: Adams Street, Chicago

![Colour-script frame 1](previews/level_sheet/frame1.jpg)

**Illinois · Battle, tutorial.** Out of the burning Loop at sunset, west down the street where Route 66 begins.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Sunset into night, clear, smoke from the fires | Vance Stallion GT, Cal's own | Shamblers in crowds, runners off the elevated railway | 4,600 m |

**Light.** Around 25 September the sun sets due west, straight down Chicago's east-west streets. For ten minutes the canyon of towers goes gold, then the fires take over the light.

**The real place**

- Route 66 begins on Adams Street at Michigan Avenue, facing west, with Grant Park and the lake behind it.
- Adams runs through the Loop under the elevated railway's steel (at Wabash and again at Wells) and past the city's tallest black tower at Wacker Drive.
- It crosses the Chicago River's South Branch on a 1927 bascule bridge, then passes the railway station's colonnade.
- Ogden Avenue then cuts south-west across the grid, out through brick two-flats and bungalows.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-900 | The start sign | Adams at Michigan: learn to steer, brake and ram shamblers at the edge of the park. |
| 900-2,100 | Under the L | The Loop canyon. Runners drop from the platforms; learn the boost. |
| 2,100-2,700 | The river | The bascule bridge, its leaves half raised: learn the jump. |
| 2,700-4,600 | Ogden Avenue | The diagonal out of the grid. Handbrake turns through wrecks, the city burning behind. |

**Cinematic moments**

1. **Begin** (0 m). Low on the start sign as the headlights cross it, then the camera cranes up over the car to show Adams Street running straight into the setting sun, smoke rising between the towers. _Camera: Crane. Postcard title card: Greetings from Illinois._
2. **Runner on the hood** (1,500 m). A runner drops off the L platform onto the hood. _Camera: Panel freeze, THUD. The player shakes it off with a swerve._
3. **The bridge is up** (2,400 m). The bridge's leaves stand half raised, the operator long gone. The car takes the low leaf like a ramp. _Camera: Slow-mo side shot at the top of the jump: the river below, the black tower lit by fire._
4. **Look back** (4,300 m). On the Ogden overpass the camera turns round: the whole skyline burning against the last of the sunset. _Camera: Look-back, 3 s. Colour-script frame 1._

**Cal and June.** June rides in the back seat, silent, holding her sketchbook. Dr. Kessler on the radio: "Adams to Ogden. Don't stop for anything." Cal doesn't answer.

**Assets we have:** `store_brick`, `store_corner`, `store_low`, `street_light`, `wreck_taxi`, `wreck_sedan`, `wreck_van`, `jersey_barrier`, `roadblock_junk`, `route66_shield`.

**Assets to make:** High-rise blocks for the Loop and the skyline; Elevated railway: columns, track, a stalled train; Bascule bridge with raised leaves; Our own Begin 66 sign; Smoke columns and fire glow.

**Realism check.** The sun lines up with the street grid only near the equinoxes, so set the date and put the sun due west. The lake is east, behind the start.

**Look test shots:** 1:4300, against colour-script frame 1.
Palette picked from the frame: #5C4E4C #74666B #9793A4 #F6A375 #F9B78E.

## Level 3: Springfield

![Colour-script frame 2](previews/level_sheet/frame2.jpg)

**Illinois · Battle · built.** The first gang, the Rust Saints, wall off the road through corn country. Already built; this is its polish list.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Afternoon, clear, late-summer haze | Vance Stallion GT | Rust Saints raiders and bikes; boss: the tow-truck war-rig. Shamblers, runners, one bloater. | 5,650 m |

**Light.** The sun sits high in the south-west. Corn throws short blue shadows onto the verge, and the distant grain elevators fade into haze.

**The real place**

- Central Illinois is flat to the horizon, farmed on a grid of mile-square sections. Route 66 crosses it on the diagonal beside the railway.
- By late summer the corn stands 2.5 to 3 m tall with its tassels turning gold; soybean fields alternate with it.
- Every town shows itself first as a grain elevator and a water tower, long before its houses.
- South of Springfield a stretch of 1931 red-brick 66 survives. In Springfield, the state capitol's dome stands over the town.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,100 | Cornfield outskirts | Tutorial crowds and the plank ramp. |
| 1,100-2,400 | The dead truck stop | Detour for fuel, scrap and a battery; the first Salvage Check. |
| 2,400-3,500 | The barricade | The Rust Saints' junk wall, with a bypass through the motel lot. |
| 3,500-5,650 | The war-rig | An open chase to the Mother Road Garage. |

**Cinematic moments**

1. **Corn walls** (700 m). The camera drops to bumper height between two walls of corn. Tassels whip past the lens, and a runner bursts out of the rows. _Camera: Low side, then a panel freeze on the leap._
2. **Roadblock** (2,450 m). Rust Saints stand on top of the junk wall. The camera holds a wide shot from the wall as the car brakes, then the motel lot opens on the left. _Camera: Fixed wide shot, 2 s._
3. **The tow rig** (3,600 m). The war-rig bursts through a billboard behind the car, hook swinging. _Camera: The game's boss-entrance slow-mo, with a name panel._
4. **Garage door** (5,500 m). The rig goes down, and the Mother Road Garage's door rolls up in the late light. _Camera: Crane down to the door._

**Cal and June.** June has only just started talking, to insult Cal's driving. Here she makes her first spotter call: "Bike on the left!"

**Assets we have:** `corn_patch`, `verge_grass`, `grass_tuft`, `grain_elevator`, `water_tower`, `diner`, `diner_sign`, `gas_station`, `motel_block`, `motel_sign`, `garage`, `billboard`, `roadside_giant`, `hay_bale`, `rust_saints_towrig`.

**Assets to make:** A red-brick road surface for one stretch of section A; The capitol dome on the skyline, as a horizon card.

**Realism check.** Corn rows run north-south on the section grid while 66 runs on the slant, so the rows should open into long corridors one after another as the car passes.

**Look test shots:** 3:700, 3:1600, 3:4200, against colour-script frame 2.
Palette picked from the frame: #322211 #483818 #795C29 #B2B6BB #D3C5BC.

## Level 4: Chain of Rocks Bridge

![Colour-script frame 3](previews/level_sheet/frame3.jpg)

**Missouri · Battle.** Across the Mississippi on a crumbling 1929 bridge, at dusk in the rain, with the horde coming over behind.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Dusk, steady rain, low cloud | Vance Stallion GT, worn | A horde chasing across the bridge; shamblers and bloaters on the deck; holes in the deck | 3,600 m |

**Light.** Grey-blue under the cloud. Wet steel and asphalt mirror the last orange light in the west, and St. Louis glows sodium-orange on the cloud base to the south.

**The real place**

- A steel truss bridge about 1.6 km long, opened in 1929, carries 66 over the Mississippi just north of St. Louis.
- Halfway across it bends 22 degrees, so drivers had to steer through a turn in mid-river.
- Two castle-like water-intake towers (1894 and 1915) stand in the river nearby, and the rock ledges that give the bridge its name churn the water white.
- Illinois bottomland and levees on the east bank; wooded bluffs on the Missouri side.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-800 | The levee | Bottomland road along the levee. The horde shows up behind. |
| 800-1,700 | The first spans | A rusted deck with missing plates to jump, and shamblers on the deck. |
| 1,700-1,900 | The bend | The 22-degree turn in mid-river, with a stalled van across one lane. |
| 1,900-2,800 | The falling span | The span behind gives way under the horde. |
| 2,800-3,600 | The bluffs | Off the bridge and into the trees on the Missouri side. |

**Cinematic moments**

1. **Into the steel** (850 m). The diagonal girders strobe past like film frames, rain streaks across the headlights, and the intake towers stand out in the river. _Camera: Low side along the truss._
2. **The bend** (1,800 m). The car drifts through the turn. _Camera: Slow-mo drone shot from above: the river, the horde pouring across the bridge, the headlights sweeping round the bend._
3. **The span falls** (2,600 m). The span behind drops into the river with the horde on it. The deck tilts under the car; boost to make it. _Camera: Look-back, slow-mo, panel freeze KRRANG._
4. **The rain breaks** (3,300 m). For a few seconds the rain thins, and the city's steel arch catches the last light far downriver. _Camera: Long lens, 3 s._

**Cal and June.** June keeps her eyes shut through the bend and counts the girders out loud. Halfway across, Cal starts counting with her.

**Assets we have:** `wreck_van`, `wreck_sedan`, `jersey_barrier`, `tree_cottonwood`, `rock_large`, `rock_small`, `zombie_bloater`.

**Assets to make:** Truss-bridge kit: through-truss spans, piers, a deck with missing plates, a span that falls; The two intake towers; A river with rapids; Rain and wet roads; Wooded Missouri bluffs.

**Realism check.** The bend is the bridge's signature: keep it at 22 degrees and in the middle of the river. The river is wide, brown and fast; keep the far bank hazy in the rain.

**Look test shots:** 4:1800, against colour-script frame 3.
Palette picked from the frame: #343B3F #3F474D #4F565B #5F676D #AEB7C0.

## Level 7: Tulsa to Oklahoma City

![Colour-script frame 4](previews/level_sheet/frame4.jpg)

**Oklahoma · Battle.** Outrun a tornado and a stampede across red-dirt prairie, in a storm chaser's borrowed coupe.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Afternoon under a supercell: green-grey light and hail, then a slot of clear gold sky behind the storm | Meridian Kestrel, from a storm chasers' garage | The tornado, a zombie stampede, flying debris, hail | 5,600 m |

**Light.** The storm's base hangs low and dark, and the light under it turns green-grey. Behind the storm a slot of clear sky lets low gold light back in.

**The real place**

- Between Tulsa and Oklahoma City, 66 rolls over low red-dirt hills and through blackjack-oak woods, the Cross Timbers.
- Near Sapulpa it crosses a 1921 steel truss bridge with a brick deck. At Arcadia stands a round red barn from 1898.
- Wooden power poles follow the road, and oil pumpjacks nod in the pastures.
- A supercell carries a lowered, turning wall cloud under its base. The tornado is often wrapped in rain and hard to see, and transformers flash blue-green as the lines fail.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,200 | The chasers' garage | The switch to the Kestrel while the sky builds in the west. |
| 1,200-2,600 | Rock Creek | The brick-decked truss bridge and the oak woods. The hail starts. |
| 2,600-4,200 | Open prairie | The tornado on the right, the stampede across the road, the lines coming down. |
| 4,200-5,600 | The round barn | Beat the tornado to the crossing, then make the storm cellar. |

**Cinematic moments**

1. **The garage** (900 m). The door goes up on the orange Kestrel under work lights, radar screens still glowing on a generator. _Camera: Reveal panel, slow-mo._
2. **Power flashes** (3,000 m). Transformers pop down the line one after another, blue-green flashes inside the rain, each showing the tornado in silhouette. _Camera: Wide side shot, the car small under the wall cloud._
3. **Across its path** (4,400 m). The car crosses the tornado's track 200 m ahead of it. Sheet metal and a barn door tumble across the road, and the stampede is lifted off its feet. _Camera: Slow-mo through the debris; the sound drops to a low roar._
4. **The clear slot** (5,300 m). The sky opens behind the storm. Gold light floods the wet prairie, and a rainbow stands on the back of the hail curtain. _Camera: Crane up, 3 s._

**Cal and June.** June reads the radar Cal can't and calls the turns: "Left at the barn!" It's her first real job as navigator.

**Assets we have:** `telephone_pole`, `barn`, `farmhouse`, `windmill`, `grain_bin`, `machine_shed`, `pumpjack`, `tree_cottonwood`, `tree_dead`, `hay_bale`, `meridian_kestrel`.

**Assets to make:** Supercell sky: wall cloud, hail curtain, green light; The tornado: a turning funnel with debris; A round barn; Brick-decked truss bridge (the Level 4 kit); Blackjack-oak woods; The storm chasers' garage.

**Realism check.** Tornadoes here usually travel from south-west to north-east, so send the funnel across the road, not along it. Don't end under a highway overpass: sheltering there is a known deadly myth. End at a storm cellar.

**Look test shots:** 7:3000, against colour-script frame 4.
Palette picked from the frame: #243135 #3C3221 #2E3C41 #37494D #5A4A36.

## Level 8: Under the Stars

![Colour-script frame 5](previews/level_sheet/frame5.jpg)

**Oklahoma · Leisure · built.** Roof down on the high plains, no city light for 50 km, and June naming the stars.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Night, clear, no moon | Coronet Skyliner, roof down, found in a barn | None. No fail state; fuel caches, photos and the radio | 6,250 m |

**Light.** Starlight and headlights only, with the Milky Way bright enough to show its dark lanes. On the ridges, wind-farm warning lights blink red, all at once.

**The real place**

- Western Oklahoma: red soil, wheat stubble and mixed-grass prairie, with red buttes and gypsum-capped mesas on the horizon.
- Near Hydro, a 1933 bridge of 38 low pony trusses, about 1.2 km long, carries 66 over the South Canadian River.
- Small two-storey filling stations, with the family's flat upstairs, sit alone at crossroads.
- Wind farms line the ridges, their red warning lights flashing in step.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,600 | Barn and windmill | The Coronet, and the first fuel cache at 1,600 m. |
| 1,600-3,200 | The plains | The grain elevator at 2,400 m, then the overlook at 3,215 m. |
| 3,200-4,600 | The pony bridge | Added on 29 Nov 2026, still to build: the river crossing. |
| 4,600-6,250 | Wind farm and motel | The windmill row, then the motel and diner signs at the end. |

**Cinematic moments**

1. **Roof down** (0 m). The barn doors swing open on the sky-blue Coronet, and Cal folds the roof down. _Camera: Crane from the hayloft as the car rolls out under the stars._
2. **The overlook** (3,215 m). The constellations talk, already scripted (l8_constellations). _Camera: Still wide shot: two figures on the hood, the Milky Way overhead._
3. **Thirty-eight trusses** (3,900 m). The road swings south-west onto the bridge, and the Milky Way's core stands straight ahead over the river while the trusses tick past low on both sides. _Camera: Low rear three-quarter; the radio fades out. This puts the core in the chase camera's view, which the night look test lacks today._
4. **Red lights** (5,000 m). Every turbine's red light along the ridge blinks at once. June counts them. _Camera: Long lens across the plain._

**Cal and June.** Their first real conversation. June teaches Cal the star names; later, in an empty station lot, he teaches her to shift gears (GDD cutscene 4).

**Assets we have:** `barn`, `farmhouse`, `windmill`, `wind_turbine`, `grain_elevator`, `water_tower`, `overlook_sign`, `motel_sign`, `diner_sign`, `telephone_pole`, `rock_large`, `coronet_skyliner`.

**Assets to make:** Pony-truss bridge (the Level 4 kit); The river under starlight; Turbine lights that blink in step.

**Realism check.** A late-September sky at 35 degrees north, mid-evening: the Milky Way's core low in the south-west, Antares red and setting in the west-south-west, the Summer Triangle (Vega, Deneb, Altair) overhead, the Big Dipper low in the north-west. Keep the moon out of the sky.

**Look test shots:** 8:900, 8:2400, then 8:3900 once the bridge exists, against colour-script frame 5.
Palette picked from the frame: #0D0E13 #0D1423 #141D2F #1C283C #28334A.

## Level 9: Shamrock to Amarillo

![Colour-script frame 6](previews/level_sheet/frame6.jpg)

**Texas · Battle.** The Dust Kings' convoy rides out of the heat haze on some of the flattest land in North America.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Midday, cloudless, hot and windy | Meridian Kestrel, fetched from the Level 8 barn at dawn: light and quick, so this fight is about dodging and PITs | The Dust Kings convoy and outriders; boss duel in the buried-car field | 6,000 m |

**Light.** The sun stands about 55 degrees up at noon, so shadows sit short and hard under the cars. The sky pales almost to white at the horizon, and heat shimmers on every straight.

**The real place**

- The Texas Panhandle sits on the Llano Estacado: wheat and cotton, cattle feedlots, pumpjacks, windmills over stock tanks, long rows of wind turbines.
- Shamrock has a 1936 art-deco filling station and cafe with tiled towers.
- At Groom a water tower stands deliberately leaning. West of Amarillo a row of old cars stands buried nose-down in a field, sprayed with decades of paint.
- On hot straight roads a mirage pool lies on the asphalt ahead and moves away as you drive; dust devils spin over ploughed fields.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,200 | Shamrock | The deco station (fuel and repair) and the dead strip. |
| 1,200-3,000 | The open Panhandle | The convoy comes out of the mirage; a running fight with outriders. |
| 3,000-4,200 | Groom | The leaning tower, and feedlot pens full of the dead. |
| 4,200-6,000 | The buried cars | The boss duel among the cars, with Amarillo's elevators ahead. |

**Cinematic moments**

1. **Out of the mirage** (1,800 m). The mirage pool wobbles, and the convoy's silhouettes stretch up out of it, upside-down reflections first. _Camera: Long lens down the road, compressed and shimmering. Name panel: THE DUST KINGS._
2. **The tower falls** (3,600 m). A Dust Kings ram truck clips the leaning tower's last good leg. It falls across the road and bursts, water sheets across the asphalt, and the convoy aquaplanes. _Camera: Look-back, slow-mo._
3. **The duel** (5,200 m). Circling among the buried cars until the boss is PITted into one. _Camera: Drone, straight down: the painted tails in a row like headstones._
4. **June's mark** (5,800 m). After the fight, June sprays her own mark on a tail. _Camera: Close on the spray can, then the whole row._

**Cal and June.** June spots the outriders by their dust: "Dust at two o'clock!" Afterwards she leaves her mark on the buried cars.

**Assets we have:** `gas_station`, `gas_pump`, `windmill`, `wind_turbine`, `pumpjack`, `water_tower`, `grain_elevator`, `tire_pile`, `oil_drum`, `wreck_vintage`, `wreck_sedan`, `billboard`, `fence_segment`.

**Assets to make:** An art-deco tower station of our own design; Buried-car field: 12 old cars of our own brands, at our own angle and spacing; Feedlot pens; Dust Kings vehicles and riders; Heat shimmer and a mirage on the road; Dust devils.

**Realism check.** Keep the buried cars our own (our brands, count and layout), not a copy of the real installation. No trees except a cottonwood at a stock tank: the land is open to the horizon.

**Look test shots:** 9:1800, against colour-script frame 6.
Palette picked from the frame: #3F2A1E #896748 #AE845D #93A4BC #A4B1C4.

## Level 11: Tucumcari and Santa Rosa

![Colour-script frame 7](previews/level_sheet/frame7.jpg)

**New Mexico · Battle, detour.** A mile of neon motor courts wakes up at dusk, and every swarm for miles comes to the light.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Dusk into night, clear and dry | The Kestrel, then the Stratos R9 (the rare Ready find) | Night swarms: faster, in packs, slowed by headlights | 6,000 m |

**Light.** Pink afterglow over the mesa, then neon. Red-orange signs are true neon; blues and greens are argon in coated tubes. That mix is what makes a real strip look right.

**The real place**

- Tucumcari sits under Tucumcari Mountain, a flat-topped mesa, with a long strip of 1930s-50s motor courts on old 66.
- The courts are Pueblo Revival: earth-coloured stucco, rounded parapets, roof beams (vigas) poking through the walls, a garage beside each room, tall neon signs.
- West toward Santa Rosa lies open mesa country: juniper, grass and red cliffs.
- Santa Rosa's Blue Hole is a natural spring about 24 m deep, clear and cold all year.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,500 | The strip at dusk | The neon wakes and the swarm turns. |
| 1,500-3,200 | The motel maze | A detour through courtyards and garages for fuel. |
| 3,200-3,800 | The locked garage | The Stratos. |
| 3,800-6,000 | Mesa night | The run west to Santa Rosa, ending at the Blue Hole. |

**Cinematic moments**

1. **Neon wakes** (400 m). A survivor's generator coughs on. The signs light one after another down the strip toward the camera, buzzing and flickering, and every head in the swarm turns. _Camera: Fixed shot down the strip, then back to the chase._
2. **The Ready find** (3,500 m). The garage door rolls up on the yellow Stratos R9 under one bulb, and the Salvage Check comes up Ready. _Camera: The game's slow-motion reveal panel._
3. **Lights out** (4,600 m). Cal kills the headlights and coasts past a pack in the dark, the dash glow on their faces. _Camera: In-car shot, 3 s, sound down to the tyres._
4. **The Blue Hole** (5,900 m). The Stratos stops at the spring, and its headlights light the water turquoise all the way to the bottom. _Camera: Crane down over the water._

**Cal and June.** June wants to swim in the Blue Hole. Cal says no. She puts one foot in anyway.

**Assets we have:** `motel_block`, `motel_sign`, `gas_station`, `gas_pump`, `garage`, `street_light`, `store_low`, `wreck_sedan`, `stratos_r9`, `rock_large`, `rock_small`.

**Assets to make:** Pueblo Revival motor-court kit with garages and vigas; A neon sign set that lights in sequence and flickers; Mesa backdrop with Tucumcari Mountain; Juniper; The Blue Hole: rock basin and clear water.

**Realism check.** Every sign's name and shape is our own. Stucco is flat, warm earth tones, not cartoon orange. Neon stays as small sources with a soft halo, with no blown-out bloom over the road.

**Look test shots:** 11:400, against colour-script frame 7.
Palette picked from the frame: #2C2013 #45352D #5B4442 #60697F #915A43.

## Level 13: The Painted Desert

![Colour-script frame 8](previews/level_sheet/frame8.jpg)

**Arizona · Leisure.** Dawn on the old road through the Painted Desert, in silence, and June's hardest question.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Dawn, clear, cold, still | Stratos R9, taken slowly: it scrapes on the old road | None. No fail state; photos and the overlook | 6,200 m |

**Light.** The sun rises behind the car. Ahead, the Earth's blue-grey shadow lies on the western horizon with the pink band of the Belt of Venus above it. When the sun clears the ridge, light rakes the badlands and their bands jump to colour.

**The real place**

- The Painted Desert's badlands are banded clay hills, red, maroon, lavender, grey and white, under flat mesas.
- In Petrified Forest, fallen logs lie in the open, turned to quartz in reds, yellows and purples.
- The old Route 66 crosses the park. The asphalt is gone; a line of weathered telephone poles and a rusted 1930s car shell mark where it ran.
- A busy freight railway runs beside the road, and a Pueblo Revival inn stands on the rim.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,500 | Gallup's cliffs | Red sandstone cliffs, and a stopped freight train a mile long beside the road. |
| 1,500-3,200 | The rim | The inn, the overlook and the photo goals. |
| 3,200-4,800 | The poles | Off the asphalt onto the old road, along the line of poles past the rusted car shell. |
| 4,800-6,200 | Blue Mesa | Petrified logs, banded hills, the full sunrise. |

**Cinematic moments**

1. **The long train** (900 m). The camera tracks along a stopped freight train, car after car sliding past, until the gap at a crossing opens on the desert lit pink. _Camera: Low side._
2. **Will we make it?** (2,400 m). At the overlook June asks. No music, only wind (GDD cutscene 7). _Camera: Still wide shot: the two of them on the hood, the Belt of Venus behind._
3. **Following the poles** (3,400 m). The sun clears the ridge behind them. The car's shadow and the poles' shadows run 100 m ahead, and light sweeps across the badlands band by band. _Camera: Low rear shot, in real time, 20 s._
4. **The old car** (4,200 m). June photographs the rusted car shell, and the photo becomes a page in her sketchbook. _Camera: June's camera frame, then the sketch._
5. **Engine off** (5,200 m). On the long grade down to Blue Mesa, Cal switches the V12 off and they coast in silence, with only the tyres on grit and the wind. _Camera: In-car, the sound down to the wind, 15 s._

**Cal and June.** The Bond peak. June asks if they'll make it, and Cal's answer depends on the Bond so far.

**Assets we have:** `telephone_pole`, `wreck_vintage`, `overlook_sign`, `rock_large`, `rock_small`, `tree_dead`.

**Assets to make:** Banded badland hills (ground colour banded by height); Petrified logs; A Pueblo Revival inn; Freight train: locomotives and a mile of cars; Saltbush, rabbitbrush, yucca and juniper; The Belt of Venus and the Earth's shadow in the dawn sky.

**Realism check.** The saguaro in colour-script frame 8 is left out: saguaros grow only in the Sonoran Desert, far south of Route 66, and nothing here grows taller than a juniper.

**Look test shots:** 13:3400, against colour-script frame 8.
Palette picked from the frame: #483122 #603F2C #875239 #8B6883 #F9936D.

## Level 18: Highway 78 to the Pier

![Colour-script frame 9](previews/level_sheet/frame9.jpg)

**California · Battle into finale.** Bishop's last chase, on the desert road that rises and falls like a river of hills, then up the coast at night to the end of the pier at sunrise.

| Time and weather | Car | Threat | Length |
| --- | --- | --- | --- |
| Late afternoon in the desert, driving into the low sun; a night page over the mountains; sunrise at the pier | Vance Thoroughbred, the last car (our Mustang-style fastback) | Bishop in his Dominion Prelate with the Mojave Syndicate's chase cars and outriders; a Bulwark at the dunes; a few dead in Santa Monica's gridlock | 8,600 m |

**Light.** Westbound in the late afternoon, the sun is low and ahead. Every crest is backlit and every dip falls into shade, so the pursuers drop out of sight and into shadow at once. Heat shimmer turns the far crests to water, and the Texas Dip comes at sunset. Next morning at the pier the sun rises behind the car, and the sea glows pink and gold under the lifting fog.

**The real place**

- Highway 78, the Ben Hulse Highway, crosses the Colorado Desert between Blythe on the Colorado River and Brawley. Long stretches follow the ground over every wash: the run of dips the film crew called the River of Hills.
- Near Glamis it crosses the Algodones Dunes, the largest dune field in California, and sand drifts onto the asphalt.
- Just south of 78, Borrego Springs Road drops through San Felipe Wash in Anza-Borrego Desert State Park, in a dip so deep that locals call it the Texas Dip.
- The land is creosote flats and ocotillo, with palo verde and smoke trees along the washes and bare mountains all round. West of Borrego, 78 climbs over the mountains at Julian and ends at the sea at Oceanside.
- Route 66 officially ended in 1936 at Lincoln and Olympic Boulevards in Santa Monica, about a mile from the 1909 pier with its carousel building, Ferris wheel and roller coaster.

**The run**

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,200 | Palo Verde | Green alfalfa fields by the Colorado River and the town's last pump. Dust on the road behind: the Syndicate has found them. |
| 1,200-3,200 | The River of Hills | Highway 78's dips, one after another, played as a rhythm: boost down each slope, ease off at each crest, land straight. The pursuers vanish into each dip and come back. |
| 3,200-4,200 | Glamis dunes | The road crosses the dunes. Drifts of sand on the asphalt grab the wheels, and a Syndicate Bulwark blocks the road, so the way round is over the sand. |
| 4,200-6,400 | The Texas Dip | Borrego Springs Road north from 78, across the badlands, to San Felipe Wash and the big dip. Bishop's last run. |
| comic page | Night page | Comic page, not driven: over the mountains at Julian, down to the sea where 78 ends at Oceanside, north up the coast in the dark. |
| 6,400-7,300 | Lincoln Boulevard | North at first light to Olympic Boulevard, where Route 66 ended in 1936, then west for the last mile. |
| 7,300-8,000 | Ocean Avenue | The palm bluff, then down the ramp under the neon arch. |
| 8,000-8,600 | The pier | To the end of the road. |

**Cinematic moments**

1. **The river of hills** (1,500 m). From a crest far ahead, the road rises and falls to the horizon like waves. The Thoroughbred appears and vanishes crest by crest, with dust plumes behind it. _Camera: Long lens, held 4 s, shimmering._
2. **Only the sound** (2,400 m). The pursuers drop out of sight in the dips behind. The music cuts out, and their engines rise behind a crest before they appear. _Camera: Chase, music out. While hidden, the pursuers show only as sound and dust._
3. **Weightless** (2,900 m). The Thoroughbred goes light over a crest, half a second in the air, and June's sketchbook floats off the seat. _Camera: In-car slow-mo._
4. **The Texas Dip** (5,900 m). The road falls steeply into San Felipe Wash. Bishop's Prelate, heavier and faster downhill, lands in the soft sand at the bottom and digs in to the axles, while the Thoroughbred skims across and climbs out into the setting sun. _Camera: From the far rim, long lens, the whole dip in frame. Slow-mo, then a panel freeze._
5. **Under the arch** (7,600 m). Through the pier's neon arch and off the top of the ramp. _Camera: Slow-mo jump, panel freeze VRRRM._
6. **The long shadow** (8,100 m). The sun clears the hills behind them, and the Thoroughbred's shadow runs down the deck ahead of it to the end. _Camera: Low rear shot._
7. **End of the road** (8,580 m). The car stops at the rail where the lab team waits. The final panel is June's sketchbook page of the whole route (GDD cutscene 9). _Camera: Crane up and out over the sea._

**Cal and June.** While the mirror is empty in the dips, June watches out of the back window and calls the pursuers: "One hill back!" She hears the sea before she sees it, at night, where 78 ends at Oceanside. At sunrise, at the end of the pier, she gives Cal the page with the whole route on it, Highway 78 drawn in at the bottom as a wiggle of hills.

**Assets we have:** `vance_thoroughbred`, `bulwark_m7`, `wreck_sedan`, `wreck_compact`, `wreck_van`, `rock_large`, `rock_small`, `tree_dead`, `telephone_pole`, `street_light`, `jersey_barrier`, `route66_shield`.

**Assets to make:** The dips, built from the real road's elevation profile (public USGS survey data), not by eye; Desert plants: creosote, ocotillo, palo verde, smoke tree, brittlebush; The Algodones Dunes, with sand drifting over the road; Bishop's car, the Dominion Prelate: a black, armoured 1970s four-door of our own design, heavy, fast downhill and clumsy over crests; Syndicate chase cars and outriders; Sound for hidden pursuers: engines heard over a crest before they're seen; A chase camera that keeps the car in frame over crests; Night page: Julian's pines, Oceanside where 78 ends; Fan palms, the pier kit, Ferris wheel, roller coaster and carousel building, a neon arch with our lettering, the ocean, marine fog.

**Realism check.** These roads aren't on Route 66: they lie about 200 km south of it. The level gets there honestly: an opening comic page, drawn as June's map. With the Syndicate holding the passes into Los Angeles, Dr. Park sends them the long way: east on the 10 overnight to Blythe, then west on 78, which runs to the sea. Like every level, it compresses: about 250 km of desert become 6.4 km, keeping the dips, the dunes and the Texas Dip. The chase is ours: our cars, people, shots and ending on the real roads, not a copy of the film's scenes. Colour-script frame 9's sun on the water is a sunset; at sunrise it's behind you.

**Look test shots:** 18:1500, 18:5900 (against frame 6 until the desert has its own), 18:8100, against colour-script frame 9.
Palette picked from the frame: #52433F #976950 #9FADC1 #DDBEA6 #FBB075.

## What these need that the game doesn't have yet

- **Shot triggers (every level).** The game has the chase camera and slow motion. The other shots need a trigger that holds an authored camera for 2 to 4 s and goes back to the chase, with the player still steering: eased from a shot behind or above the car, cut from a look-back, a long lens or a trackside camera.
- **Bridge kit (Levels 4, 7, 8).** Through-truss and pony-truss spans, piers, grid and brick decks, and a span that can fall.
- **Water (Levels 4, 11, 18).** A river with rapids, a clear spring and the ocean with surf.
- **Weather and sky (Levels 4, 7, 9, 13, 18).** Rain and wet roads, a supercell with hail and a tornado, heat mirage and dust devils, the Belt of Venus at dawn, and marine fog.
- **Adobe and neon (Levels 11, 13, 18).** Pueblo Revival courts and an inn, and neon signs that flicker and light in sequence.
- **City (Levels 1, 18).** High-rises, the elevated railway, a bascule bridge, palms and boulevards.
- **The dips and the desert (Level 18).** The road's real elevation profile, desert plants, dunes, sound for pursuers hidden in the dips, and a camera that holds the car over crests.
- **Trains (Levels 1, 13).** A stalled elevated train, and a freight train a mile long.
- **New gang vehicles (Levels 9, 18).** The Dust Kings' vehicles and riders; the Syndicate's chase cars and Bishop's Dominion Prelate.

## Decisions

Made for the best gameplay and the most cinematic experience (owner, 29 Nov 2026: "Take the best decision for a great gameplay and cinematic user experience").

1. **Level 1 opens at sunset and reaches night at the river.** The tutorial teaches in good light, the escape plays in the dark, and the sun straight down Adams Street is the opening shot.
2. **Level 18 keeps Level 17 as it is and opens on a comic page of the night run east to Blythe, drawn as June's map.** The level starts in the action, and the last chase gets the best road. The day runs from afternoon to sunrise, so the climax comes at sunset and the ending at dawn.
3. **Bishop drives his own car, the Dominion Prelate (a new model).** The Bulwark M7 is too slow to chase anyone. A heavy, fast car that wallows over crests makes the dips a fair duel, which the lighter Thoroughbred wins on handling. The Bulwark blocks the road in the dunes instead.
4. **Level 9 is driven in the Kestrel, fetched from the Level 8 barn at dawn; the Coronet stays in the barn.** A light car makes the convoy fight about dodging and PITs, which plays differently from Springfield's rams. Leaving the Coronet behind is a small goodbye for June.
5. **Level 13 is driven in the Stratos, slowly, with the engine switched off on the long grade.** The GDD asks for total silence, and the V12 falling quiet is that moment.
6. **The pony bridge goes into Level 8.** It's the level's best shot, and it puts the Milky Way in front of the camera, which the night look test lacks.
7. **The calendar runs from about 25 September in Chicago to late October at the pier.** The sun, stars, crops and weather stay true from level to level.
8. **No saguaros. Level 18's pier stays at sunrise. The desert act is measured against frame 6 until it has a frame of its own.** Saguaros don't grow on Route 66. At sunrise the sun is behind the car, and its long shadow runs down the pier. Frame 6 has the nearest desert light.

## Where it is

The sheet is published as a page for reading on a phone, with the frames beside each level: https://claude.ai/artifact/DZLAqZV3okuPdKdZJtJ8w5 (private to the owner). Change the content here first.
