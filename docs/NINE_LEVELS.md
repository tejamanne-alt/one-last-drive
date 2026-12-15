# One Last Drive in nine pages, in 48 hours

The owner, 30 Nov 2026: "rewrite the script to just nine levels based on the L2 Art Reference. Make sure that these
levels give great gameplay and great user experience and cinematic experience with dynamic camera angles and great
drifting experience. Let's do this in an unconventional way." And: "it will be a complete 2 full day (48hr) trip. Use
this to blend the story in a realistic way."

This replaces the eighteen-level list in [GDD.md](GDD.md) and the nine-of-eighteen plan in
[LEVEL_SHEET.md](LEVEL_SHEET.md). The game is nine levels, one for each frame of the colour script
(`art/references/look/L2_colour_script.png`), and the whole trip takes two days. The story, characters, cars and
systems are the GDD's. What changes is the shape of the game, its clock, and the rules that make it unusual.

_The models the pages need, and what stands in for them until they're made: [MODELS_NEEDED.md](MODELS_NEEDED.md)._

_This is the game's plan. The owner approved it on 30 Nov 2026, with the four decisions below that change their
earlier choices: "I'm good with all the four decisions. But get the best." This session builds it a page at a time,
and the Unity session checks each page. Nothing is built yet except where marked **built**._

The four decisions the owner approved:
1. **Nine levels.** This replaces the eighteen. Six levels are dropped and five are folded into the last three pages
   ([From the current game to nine pages](#from-the-current-game-to-nine-pages)).
2. **Repainting frames 6, 7 and 8** in the light the 48-hour clock gives them, with an image service.
3. **The car swaps.** The Kestrel on the Shamrock page, and the Coronet on the caprock.
4. **The pier at sunset.** This reverses the 29 Nov sunrise decision.

## Why 48 hours

Dr. Park's team at the Santa Monica lab can't hold the coast for long. Their boat will wait at the end of the pier
until **sunset on Sunday**, and then it leaves, with or without June. Dr. Kessler gets the message to Cal on Friday
evening, as Chicago burns. It's 3,500 km to the pier, and there are 50 hours left.

That deadline is the game's spine. It's why Cal barely sleeps, why every stop costs something, and why the last page
is a race to the sun on the water.

## The clock

Friday 9 to Sunday 11 October 2026. The new moon falls on Saturday 10 October, so the night on the plains is dark
enough for the Milky Way. The old 25 September date had a full moon the next night, which would have washed the stars
out.

Distances follow the interstates that replaced Route 66 (I-55, I-44, I-40, I-17, I-10). The roads are empty, so Cal
cruises at 120 to 140 km/h wherever the road is clear. Each page compresses its stretch into about 5 km of play, as
before.

| Page | Frame | Where | When (local) | Hours in | km from Chicago | Light |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | Chicago, the Skyway | Fri 18:20 CDT | 0 | 0 | Sunset, as painted |
| 2 | 2 | Pontiac, Illinois | Sat 06:45 CDT | 12.5 | 200 | Morning, as painted (lower sun) |
| 3 | 3 | Chain of Rocks Bridge | Sat 10:00 CDT | 15.5 | 500 | Rain, as painted |
| 4 | 4 | Tulsa to Oklahoma City | Sat 16:00 CDT | 21.5 | 1,130 | Storm, as painted |
| 5 | 6 | Shamrock, Texas | Sat 19:20 CDT | 25 | 1,525 | **Last light** (painted midday) |
| 6 | 5 | The caprock, Adrian, Texas | Sat 22:15 CDT | 28 | 1,755 | Night and stars, as painted |
| 7 | 7 | Albuquerque, Old Town | Sun 02:30 to 06:45 MDT | 33.5 to 37.5 | 2,135 | **First light** (painted dusk) |
| 8 | 8 | Black Canyon, Arizona | Sun 11:15 MST | 42 | 2,785 | **Late morning** (painted sunset) |
| 9 | 9 | Santa Monica Pier | Sun 18:25 PDT | 50 | 3,485 | Sunset, as painted |

- **Time zones.** Central to Mountain at the New Mexico line (Glenrio). Arizona keeps Mountain Standard Time, the same
  as California's Pacific Daylight Time in October.
- **The watch.** Cal never resets his watch from Chicago time. The trip is two days by the sun, sunset to sunset, and 50
  hours by his watch, because they chase the sun two time zones west.
- **Sleep.** Cal sleeps about six hours at the Pontiac diner on Friday night, one hour on the caprock while June keeps
  watch, and two hours hidden in Albuquerque. That's nine hours in fifty. June sleeps in the car between pages.
- **Fuel.** The Stallion drinks about 16 L per 100 km. Its 70-litre tank and two jerry cans run out every 450 to 500 km,
  so every page has a fuel reason: the diner, the storm chasers' garage, the Shamrock station, Albuquerque, Flagstaff
  and San Bernardino.
- **Weather.** One autumn storm system:
  - Saturday morning: rain along the warm front in Missouri.
  - Saturday afternoon: supercells on the dryline in central Oklahoma (October's second, smaller severe-weather season).
  - Behind the storm: clear, dry air over the Panhandle, which is exactly what the stars need.
  - Sunday: clear and hot in Arizona (32 °C in Phoenix), and the coast's marine layer burns off by afternoon.

### Three frames change their light

Two days can't put every frame in its painted light. To keep all nine as painted, the trip would take four days, with
two of them spent waiting for the right sunset. So three pages take the light the road really gives them:

- **Frame 6, the Texas station:** in the last blue light, not at midday. The Dust Kings ride out of the dusk.
- **Frame 7, the adobe:** at first light, not dusk. The pink is the same; the sun comes up behind the Sandia
  Mountains.
- **Frame 8, the saguaros:** in late-morning glare, not at sunset. The red rock is the Verde Valley's and the saguaros
  are Black Canyon's: the page brings them 60 km closer together.

These three frames need repainting in their new light to stay the page targets. Frames 1 to 4, 5 and 9 keep theirs.

The owner chose to repaint them (1 Dec 2026), with frame 2 at its lower morning sun too. The prompts are R2, R6, R7
and R8 in [docs/art/look-sheet.md](art/look-sheet.md) and on the Asset View Prompts page. Each attaches its painted
frame (`art/references/look/frames/frameN_painted.png`, cut from the colour script) and changes only the light. The
repaints are saved beside the look images (`frame2_morning.png`, `frame6_last_light.png`, `frame7_first_light.png`,
`frame8_late_morning.png`). Then pages 2, 5, 7 and 8 are matched to them.

### Pages 5 and 6 swap

The Shamrock station (frame 6) is east of the caprock's mesas (frame 5), so the road meets it first. June draws page 6
before page 5. On the spread, the fifth square fills after the sixth: an honest wrinkle in the order. Level numbers
follow the road.

## The idea: the game is June's sketchbook

_How a page ends, its camera and its ticks are built and described in [PAGES.md](PAGES.md)._

June draws the whole trip. The colour script is her sketchbook's last spread: nine panels in fifty hours. Each level
is one page, and **you play toward the panel**. The finish line is the moment the car drives into the picture June is
drawing.

Six rules make it unconventional:

1. **Every level ends in its panel.** The last 30 to 40 seconds is a *Panel Run*: the camera slides side-on into the
   frame's composition, and the player drives or drifts the car into it. The game freezes into the comic panel, June's
   pencil lines become the frame, and the page turns. How well you arrive is your score for the page.
2. **No pure leisure or pure battle levels.** Every page braids calm and chaos in its own order. The GDD's "calm and
   chaos in rhythm" now happens within a level.
3. **The camera grows up with the bond.**
   - Act I (pages 1 to 3): mostly the chase camera. Cal treats June as cargo, so we sit behind him.
   - Act II (pages 4 to 6): more side-on. We see them side by side.
   - Act III (pages 7 to 9): June's point of view takes over the cinematic shots, with her sketch lines at the frame
     edges.
4. **Drifting is the verb.**
   - On side-on stretches the player doesn't steer: DRIFT is how they turn, attack and score.
   - On chase stretches, a drift fills Rush (built).
   - Each page's best drift becomes the panel's motion lines.
5. **One rule bends on every page.** Each level changes one thing the player thinks they know: the lights, the road,
   the clock, who steers. It's never a new system, always a twist on a built one.
6. **The map is the colour script.** The level select is the 3x3 grid, each panel a pencil sketch until its page is
   done.

**The clock on the dash.** Cal's watch sits on the dashboard all game, set to Chicago time. From page 7 on, June
writes the hours left to sunset on Sunday on a strip of tape under it. Nothing in the HUD counts down; the world does.
The sun moves, the light changes, and the pages are in the order the light allows.

## The nine pages at a glance

| Page | Frame | Place and time | Order | Bent rule | Car | Story beat |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | Chicago, Fri sunset | Chaos then calm | **The long way out**: west is blocked; leave east over the Skyway, against a frozen tide of cars | Stallion | The Find, The Hire, the 50-hour deadline |
| 2 | 2 | Pontiac, Sat dawn | Calm, chaos, calm | **Silence**: June won't speak; your drifts are the only conversation | Stallion | First Words, after twelve hours of silence |
| 3 | 3 | Chain of Rocks, Sat late morning, rain | Calm then chaos | **The road eats itself**: the bridge falls behind you | Stallion | June sees what Cal does for her |
| 4 | 4 | Tulsa to OKC, Sat afternoon storm | Chaos throughout | **Lightning sight**: you see the road only by lightning | Kestrel | June grabs his arm |
| 5 | 6 | Shamrock, Sat last light | Calm then chaos | **Tail-whip**: no steering; your drifts are your weapon | Kestrel | The Photograph |
| 6 | 5 | The caprock, Sat night | Calm throughout | **Lights off**: the stars show only with the headlights off | Coronet | The Constellations; June keeps watch while Cal sleeps |
| 7 | 7 | Albuquerque, Sun before dawn | Hidden, then a chase into first light | **Hunted**: standing still is the move | Stratos R9 | Radio Silence |
| 8 | 8 | Black Canyon, Sun late morning | Chaos then calm | **The watch**: the first page where time itself is the enemy | Stratos R9 | The Choice; "Will we make it?" |
| 9 | 9 | Santa Monica, Sun sunset | Chaos then calm | **Hand-off**: in the last minute June holds the wheel | Thoroughbred | The Pier |

Acts: **I. Friday night and Saturday morning: leaving** (pages 1 to 3). **II. Saturday: trusting** (pages 4 to 6).
**III. Sunday: arriving** (pages 7 to 9).

Each page takes 6 to 9 minutes on a first run. The whole game is about 70 minutes, with replays for the scoring.

## Scoring a page

There are no points on screen while driving. When the panel freezes, the page is graded with three ticks in June's
margin:

- **Arrived**: every finish gets it.
- **Ink**: the page's best drift was long and clean, with no wall hit and the slip held through the apex.
- **Kept**: June wasn't hurt, and you answered her or stopped where she asked at least once.

Three ticks colour the panel in full; fewer leave pencil showing through. It never blocks the story. Bond (GDD) still
rises through the same moments.

## Cars across the two days

| Car | Pages | How it changes hands |
| --- | --- | --- |
| Vance Stallion GT | 1 to 3 | Cal's own car. Off the bridge it's limping. It's left at the storm chasers' garage outside Tulsa, Saturday 16:00. |
| Meridian Kestrel | 4, 5 | The storm chasers' coupe, fuelled and waiting. The Dust Kings shred its tyres at Shamrock. |
| Coronet Skyliner | 6 | A barn near Adrian, Saturday night. The only car within reach that runs: slow, roof down, perfect for the stars. |
| Stratos R9 | 7, 8 | A locked garage in Albuquerque's Old Town where they hide before dawn: the rare *Ready* find. Bishop wrecks it on I-10 on Sunday afternoon. |
| Vance Thoroughbred | 9 | A dead dealership in San Bernardino, Sunday 16:45. Cal started in a Vance and finishes in one. |

Gangs: the **Rust Saints** hold the bridge (Saturday morning), the **Dust Kings** ride the Panhandle at dusk, and
Bishop's **Mojave Syndicate** holds New Mexico, Arizona and the passes into Los Angeles on Sunday.

---

## Page 1: The long way out (Chicago, Friday 18:20 CDT, sunset) **built** (`Level01Skyway`; what's in it: [PAGES.md](PAGES.md#page-1-the-long-way-out))

**Frame 1:** the skyline burning at sunset, seen from an elevated highway, the sun low to the left of the towers,
smoke from the stacks.

**Where the frame really is.** From the Chicago Skyway's high bridge over the Calumet River, south-east of the Loop,
the towers stand to the north-west and the sun sets due west, just to their left. That's frame 1.

**The bent rule: the long way out.** Every road west is jammed solid, the evacuation frozen in place. So Cal goes the
wrong way: east over the Skyway into Indiana, then loops west on I-80 to pick up the old road south of Joliet. The
Skyway's westbound lanes are packed with abandoned cars all facing you. The road is a maze of chrome, and its shape
teaches the game:
- weaving teaches steering;
- crowds in the gaps teach ramming;
- the closing gaps teach braking;
- a jammed ramp you can only take sideways teaches drifting.

**No tutorial text.** Survivors spray-painted their own instructions weeks ago: "BRAKE" on a bus roof, an arrow and
"HANDBRAKE" across a ramp, "GO WEST" on a pier. June, in the back, says nothing. Cal reads them aloud.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-800 | The South Side | Starts in motion, fires behind. Shamblers in the street. Learn ramming. Kessler on the radio: "Sunset Sunday. Fifty hours." |
| 800-2,200 | The jam | The Skyway's approach, packed with cars facing you. Weave the gaps; runners jump between roofs. Learn boost on the first open stretch. |
| 2,200-3,000 | The ramp | The toll plaza's ramp blocked by a jackknifed truck. A drift round the inside, under the painted "HANDBRAKE". |
| 3,000-4,200 | The high bridge | Open road, climbing over the Calumet River. The chaos falls away; June looks back. |
| 4,200-4,600 | **Panel Run** | At the top of the bridge the camera swings side-on and low: the skyline burning to the left of the frame, the sun going down beside it. |

**Camera.**
- Chase through the jam.
- A *Crane* over the jammed lanes at 900 m.
- A *Look-back* at 3,600 m.
- The Panel Run matches frame 1.

**Drift moment.** The toll-plaza ramp: a 270-degree drift under the painted arrow.

**Story.** It opens on a comic page of The Find and The Hire (GDD beats 1 and 2; every comic page is in
[STORY.md](STORY.md)), and Kessler's deadline. At the
panel, June draws her first page without a word.

**After the page (off screen, 18:40 to 06:30).** Indiana, I-80 west, I-55 south. They reach the Pontiac diner after
22:30. Cal sleeps for the only time in the trip that's longer than an hour. June doesn't. She draws.

---

## Page 2: Silence (Pontiac, Illinois, Saturday 06:45 CDT, morning) **built** (`Level02Pontiac`; what's in it: [PAGES.md](PAGES.md#page-2-silence))

**Frame 2:** the diner and water tower behind the gold corn, poles on the far side. In this script it's early morning,
the sun lower than painted.

**The bent rule: silence.** June hasn't said a word in twelve hours. There's no dialogue, no radio, and the HUD is cut
to the fuel needle. Your driving is the conversation. Clean drifts make her look up from her sketchbook. Three in a row
and she draws a doodle in the corner of the screen: the car, a cow, Cal's frown. If you crash, she looks away.

The order is calm, chaos, calm. It's a side-on drive (built: `Level02Pontiac`) with one unwelcome wake-up call.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-900 | The car park | Dawn. The dead found the diner in the night. Drift round the lot to clear the pumps, then fill the tank. |
| 900-2,400 | The corn road | Side-on, sun rising. Gentle bends to drift; a crest to fly. June's doodles appear. |
| 2,400-3,600 | The switchbacks | Down to the Vermilion River, drifting the hairpins. Trackside crane shots. |
| 3,600-4,200 | **Panel Run** | Back past the diner from the far side, side-on as in frame 2, the water tower behind the corn. |

**Camera.** Side-on throughout (SideRig, built). A *Drone* shot over the car park fight, a *Crane* into the first
hairpin, and a *Trackside* camera inside the third, looking across the car to the river.

**Drift moment.** The third hairpin over the river, held for three seconds.

**Story: First Words.** At the panel, June finally speaks, to insult Cal's driving. If the page earned Ink, she says
it with a grin.

---

## Page 3: The road eats itself (Chain of Rocks Bridge, Saturday 10:00 CDT, rain) **built** (`Level03ChainOfRocks`; what's in it: [PAGES.md](PAGES.md#page-3-the-road-eats-itself))

**Frame 3:** the car crossing the bridge side-on, the steel truss framing it, rain on the river.

**The bent rule: the bridge falls behind you.** The Chain of Rocks Bridge (1929) is a mile long with a 22-degree bend
in the middle. The Rust Saints charge a toll at the Illinois end. Once you're through, the horde follows onto the old
deck, and it falls in, span by span, behind them. Speed is life, the rain makes the deck slick, and the bend is a drift
whether you like it or not.

The order is calm then chaos. The approach through the floodplain is quiet: rain, wipers, June drawing.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,600 | The floodplain | Calm. Rain on a wet road; drifts start earlier. |
| 1,600-2,400 | The toll | The Rust Saints' barricade of buses (Springfield's built roadblock and gang). Ram through the weak one; their bikes chase onto the bridge. |
| 2,400-4,000 | The bridge | Side-on through the truss, the collapse in the left of the frame. The 22-degree bend is the big drift. |
| 4,000-4,500 | **Panel Run** | The last span, side-on from the deck with the far truss's girders behind the car, as in frame 3; it drops away just behind the rear wheels. |

**Camera.**
- Chase on the floodplain.
- A *Long lens* on the barricade.
- Side-on through the truss, the girders strobing past.
- *Slow-mo* when the first span falls.

**Drift moment.** The bend at speed on a wet deck, the collapse a second behind.

**Story.** The Stallion limps into Missouri. June has watched Cal throw his own car at a bridge for her.

**After the page (10:45 to 16:00).** I-44 across Missouri and into Oklahoma, 630 km. Fuel runs low and the radiator is
steaming. Kessler: the storm chasers' garage at Catoosa has a car.

---

## Page 4: Lightning sight (Tulsa to Oklahoma City, Saturday 16:00 CDT, storm) **built** (`Level04Storm`; what's in it: [PAGES.md](PAGES.md#page-4-lightning-sight))

**Frame 4:** a black-green supercell over the plains, a fork of lightning, the car small on a wet road.

**The bent rule: lightning sight.** The storm turns late afternoon into night. The headlights reach 40 m; beyond them
is black, until lightning lights the plain for half a second. In that flash you see the bends ahead, the downed power
lines and the stampede. June counts the seconds between flash and thunder out loud: the player's timer to the next
flash. The tornado is the boss. It crosses the road twice, and the second time you drive through its debris.

The order is chaos throughout.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-600 | The garage | Catoosa. Leave the dying Stallion; take the storm chasers' Meridian Kestrel. Light, quick and nervous. |
| 600-3,000 | The dark | Lightning sight on the turnpike. Bends learned from the flashes; drift under the sagging power lines; a stampede of the dead running from the storm. |
| 3,000-4,200 | The funnel | The tornado crosses ahead. Wrecks rolling across the road, hail cracking the windshield. Boost through the gap. |
| 4,200-4,800 | **Panel Run** | The storm passes. Side-on as in frame 4, the lightning fork on the right. |

**Camera.**
- Chase, pulled back.
- A *Drone* shot looking straight down as the funnel crosses the road.
- Each lightning flash freezes the frame for two frames, like a flash photograph.

**Drift moment.** Under a sagging power line, lit by a strike at the apex.

**Story.** June grabs Cal's arm in the funnel. Neither of them mentions it.

**After the page (17:30 to 19:15).** Oklahoma City is behind them by 17:30. West on I-40, 225 km, racing the sunset.

---

## Page 5: Tail-whip (Shamrock, Texas, Saturday 19:20 CDT, last light) **built** (`Level05Shamrock`; what's in it: [PAGES.md](PAGES.md#page-5-tail-whip))

**Frame 6:** the shut filling station, its pumps and windmill, the car side-on. In this script it's re-lit to the last
blue light after sunset (19:05). The station's last bulb flickers on.

**The bent rule: tail-whip.** The level is side-on, so there's no steering. The Dust Kings ride alongside on bikes and
buggies, in the near and far lanes. Your only attack is the drift: a slide swings the car's tail across the lane and
into whatever is beside it. Boost rams whatever is ahead. Timing replaces aiming.

The order is calm then chaos. The Kestrel rolls in on fumes in the last of the light, and the Dust Kings ride out of
the dusk.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,500 | The flat | Dusk on the plain, an oil field's pumpjacks nodding, the dead in crowds to plough through (built: `Level09ShamrockToAmarillo`). |
| 1,500-3,000 | The convoy | The Dust Kings attack. Tail-whip the bikes alongside; boost-ram the buggy ahead. |
| 3,000-3,800 | The station | The pit stop under siege. June fills the tank while you circle the pumps holding DRIFT, the tail clearing the raiders. Release to break out. |
| 3,800-4,600 | The grader | Boss: the Dust Kings' road grader, its blade across both lanes. Whip its rear wheels three times to topple it. |
| 4,600-5,200 | **Panel Run** | Back past the station side-on as in frame 6, the windmill a black shape against the last light. |

**Camera.**
- Side-on throughout (built).
- A *Drone* shot for the donut defence.
- *Slow-mo* and a *Panel freeze* ("KRANG") as the grader topples.

**Drift moment.** The donuts round the pumps.

**Story: The Photograph.** In the car, after, Cal shows June the photo of his daughter.

**After the page (19:45 to 22:15).** The Kestrel's tyres are shredded. Past Amarillo there's a barn near Adrian, and in
it the only thing that runs: a 1949 convertible.

---

## Page 6: Lights off (the caprock, Adrian, Texas, Saturday 22:15 CDT, night) **built** (`Level06Caprock`; what's in it: [PAGES.md](PAGES.md#page-6-lights-off))

**Frame 5:** the Milky Way over the mesas, the car side-on with its headlights on.

**Why tonight.**
- The new moon is the same night, so there's no moonlight at all.
- The storm has cleared the air behind it.
- Adrian sits at the far western edge of Central time, so at 22:15 by the clock the sky is barely two hours past
  dark.
- The Milky Way stands up out of the south-west over the caprock's mesas.

**The bent rule: lights off.** No fail state. With the headlights off, the sky fills with stars and June starts
naming constellations. The road is lit only by starlight and the dash: slower and harder to read, but every star June
names stays drawn in her sketchbook. Lights back on for the twisty bits. The player chooses: see the road, or see the
sky. When June picks a station on the radio, drifts on the beat earn Ink. Missing the beat costs nothing.

The order is calm throughout.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,200 | The barn | The Coronet Skyliner, a *Ready* find. Roof down. |
| 1,200-3,400 | The plain | Long straights for lights-off driving. Constellations; landmarks to photograph. |
| 3,400-4,600 | The caprock | Switchbacks down the escarpment. The overlook stop: Cal teaches June to change gear in the empty car park. |
| 4,600-5,200 | **Panel Run** | Lights off. Side-on and wide as in frame 5, the Milky Way over the mesas. The headlights come on by themselves for the frame. |

**Camera.**
- Chase, low (the built night camera at 1.9 m).
- A *Crane* to the stars at the overlook.
- The Panel Run side-on and wide.

**Drift moment.** The caprock's second switchback, lights off, on the beat.

**Story: The Constellations.** June names the stars. Then Cal falls asleep at the overlook for an hour, the first time
since Pontiac, and June keeps watch. The player sees one still panel of her, awake under the whole sky, the dead
moving far off on the plain. It's the game's quietest moment.

**After the page (23:15 to 02:30 MDT).** Cal wakes on his own. Into New Mexico at Glenrio; the clocks go back an hour.
Kessler's signal is breaking up. Albuquerque at 02:30, and the Syndicate's searchlights on the Rio Grande bridge.

---

## Page 7: Hunted (Albuquerque, Old Town, Sunday 02:30 to 06:45 MDT, to first light) **built** (`Level07OldTown`; what's in it: [PAGES.md](PAGES.md#page-7-hunted))

**Frame 7:** adobe walls glowing pink, mountains behind, the car small beside a doorway. In this script it's re-lit to
first light: the Sandia Mountains black against a pink dawn.

**The bent rule: hunted.** Bishop's Mojave Syndicate holds the city and now knows what June is (the midpoint twist).
For the first time, driving fast is wrong. Searchlights sweep the adobe lanes from trucks on the main roads. Stop in
the shadow of a wall, lights and engine off, and they pass. Move when the beam has gone. In a driving game the hardest
skill on this page is standing still.

The order is hidden, then a chase into first light. The night is for hiding, and the dawn is for running.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,800 | The lanes | Hunted. Coast from shadow to shadow; drift round tight corners silently (engine off, handbrake only). |
| 1,800-2,400 | The garage | A locked garage off the plaza. Inside, the Stratos R9: the rare *Ready* find, with the slow-motion reveal. They hide in it, and Cal sleeps two hours while June watches the door. (The page cuts this to a comic page with a clock on the wall: 03:40, 04:55, 05:50.) |
| 2,400-3,800 | The break | Found at 06:00. The Stratos's speed against the Syndicate's trucks, out of the old town as the sky goes pink. |
| 3,800-4,400 | **Panel Run** | They're through. The camera finds frame 7 at first light: the adobe walls, the doorway, the car small beside it. |

**Camera.** June's point of view starts here:
- In the hunted section, the shots are from her seat, looking up through the windshield at the beam.
- Her sketch lines frame the screen while the car is hidden.
- *Low side* for the Stratos reveal.

**Drift moment.** A silent drift round a right-angle adobe corner, the beam sweeping the wall behind.

**Story: Radio Silence.** At 04:10, Kessler's last transmission is cut off mid-sentence. They're on their own. June
writes the hours left on a strip of tape under Cal's watch: "14". It's wrong: she forgot the clocks go back again in Arizona. Cal
corrects it to "15" and leaves it there.

**After the page (06:45 MDT to 11:00 MST).** I-40 west at dawn, 520 km to Flagstaff by 10:00 Arizona time. The
Syndicate holds I-40 beyond Flagstaff, so Cal turns south on I-17, down off the plateau into the desert.

---

## Page 8: The watch (Black Canyon, Arizona, Sunday 11:15 MST, late morning) **built** (`Level08BlackCanyon`; what's in it: [PAGES.md](PAGES.md#page-8-the-watch))

**Frame 8:** a saguaro in the foreground, red rock behind, the car side-on. In this script it's re-lit to late
morning: hard sun, a white sky at the horizon, heat shimmer.

**The real place.** I-17 drops 1,500 m from the pines at Flagstaff to the Sonoran Desert. It passes the Verde Valley's
red cliffs, and the first saguaros stand at Black Canyon City. The page brings the two 60 km closer. Saguaros don't
grow on Route 66, but they grow on the road Cal is forced onto.

**The bent rule: the watch.** It's the first page where time itself is the enemy. Seven hours and 700 km to the pier.
The Stratos is fast, but every metre off the racing line costs seconds, and June reads the watch aloud at every
checkpoint. Drifting a bend on the right line is quicker than braking for it, so the page teaches the fastest way to
drive. Bishop himself comes up the canyon in his Dominion Prelate: heavy, fast downhill, clumsy over crests.

The order is chaos then calm. The chase first, then the Choice, then the heat and the quiet.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-2,000 | The descent | Down off the plateau past the red cliffs. Bishop's Prelate comes up behind on the long grade. |
| 2,000-3,600 | The canyon | Black Canyon's bends and saguaros. Drift the curves and use the crests (the Prelate wallows over them). |
| 3,600-4,400 | **The Choice** | At noon Bishop pulls alongside and makes his offer on the radio: hand over June, and Cal is free. The choice is the pedal. Brake and Cal looks at June; she says "Floor it" (her line changes with Bond). Floor it and you've already answered. The Prelate rams the Stratos into the barrier and is gone ahead to wait at the coast. |
| 4,400-5,000 | **Panel Run** | The Stratos limps on, steaming, through the saguaros, side-on as in frame 8. |

**Camera.**
- Chase down the grade, with a *Look-back* at the Prelate.
- *Trackside* cranes in the canyon (SideRig's bend shot on a chase level).
- *Low side* through the Choice, June's face in the window between the two cars.
- June's sketch lines across the Panel Run.

**Drift moment.** The canyon bend where the Prelate overshoots and the Stratos doesn't.

**Story: Will we make it?** By the steaming car, June asks. Cal checks the watch, then the tape: "Six and a half hours." He
doesn't answer her question; he gets out the tools.

**After the page (12:00 to 16:45 PDT).** Phoenix, then I-10 west, 600 km across the desert. The Syndicate's blockade
at the Colorado River is cut round on the old road through Blythe. At San Bernardino the Stratos's engine dies for
good, in front of a dead dealership.

---

## Page 9: Hand-off (Santa Monica, Sunday 18:25 PDT, sunset) **built** (`Level09SantaMonica`; what's in it: [PAGES.md](PAGES.md#page-9-hand-off))

**Frame 9:** the pier, its Ferris wheel and roller coaster at sunset, the sun on the water, the car side-on.

**The real place, the real sun.** On 11 October the sun sets at about 18:30 Pacific time, over the water to the
south-west of the pier, exactly as frame 9 paints it. The boat waits at the end of the pier.

**The bent rule: hand-off.** In the last minute, June drives. Bishop's last ram hurts Cal, and June leans over and
holds the wheel. The player's inputs stay the same, but the car moves the way a ten-year-old steers: gently, a little
wide, never in a hurry. She learned to change gear on the caprock last night. The drama is in letting go.

The order is chaos then calm.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-600 | The dealership | San Bernardino, 16:45: a comic page. The Vance Thoroughbred, the last car. 100 km and 100 minutes to sunset. |
| 600-3,600 | The last chase | Bishop and the Syndicate across Los Angeles: freeway wrecks, the river channel, the Prelate in the mirror. Every system at once: drifts, rams, June's flares. |
| 3,600-4,400 | The boulevard | Bishop's Prelate rolls on the last drift. The road goes quiet. The ocean appears at the end of the boulevard, the sun a hand's width above it. |
| 4,400-5,200 | **Hand-off** | June holds the wheel down the ramp and onto the pier, side-on as in frame 9, the Ferris wheel turning and the sun touching the water. No HUD, no enemies. The panel draws itself as you go. |

**Camera.** All June's:
- The chase in her framing: tilted panels and sketch lines.
- The pier is one long side-on shot that becomes the sketchbook page.
- The last shot pulls back to the whole spread: nine panels, coloured by how you played them.

**Drift moment.** The last drift: the Thoroughbred onto the boulevard, Bishop's car tumbling past behind.

**Story: The Pier.** 18:29. The boat is still there. The last panel is June's drawing of the whole route, with the
watch and its strip of tape drawn in the corner: "0". High Bond adds the post-credits scene of June, older, driving
Cal down the coast.

---

## The camera on every page

The built pieces carry most of it: `ChaseCamera`, `SideRig` (alongside, trackside crane, drift), slow motion and the
panel freeze. Three new pieces, used on every page:

1. **Panel Run camera.** It eases from the live shot to the page's frame composition over 3 s and holds it. The
   composition (the car's place on the screen, the horizon height, the field of view) is authored per page, and built
   on SideRig's alongside shot.
2. **Shot triggers.** An authored camera held for 2 to 4 s at a marked metre (crane, drone, look-back, long lens),
   while the player keeps driving. A shot behind or above the car eases in and back to the chase; a look-back, long
   lens or trackside camera cuts in and out, so the camera never flies through the car. A test checks every shot on
   every page for the car in frame and in sight ([PAGES.md](PAGES.md#camera-shots)).
3. **June's frame.** From page 7 on: pencil lines over the frame edges in cinematic shots, and a seat-height camera
   from the passenger side.

## How it feels to play

- **Short pages.** 6 to 9 minutes each, two checkpoints a page. A failed run restarts at the last checkpoint with the
  car's damage kept.
- **One idea per page,** introduced by the world (paint on the road, June's counting, the searchlights, the watch),
  never by a text box.
- **Phones first.** Side-on pages use the built one-thumb layout. Chase pages keep steering. A drift assist (on by
  default) holds the slip; turning it off makes Ink easier to earn.
- **The time is real but kind.** The sun, the watch and the clocks follow the 50 hours exactly, but a slow run never
  fails on time. The game clock is the story's, not a countdown the player can lose to.
- **The menu is the spread.** The 3x3 colour script is the level select, the save file and the trophy case.
  **Built** ([PAGES.md](PAGES.md#the-spread)).

## From the current game to nine pages

| Now | In the nine pages |
| --- | --- |
| Level 2, Joliet to Pontiac (built, side-on) | Page 2. Move to dawn; add the car-park wake-up, the silence rule and the Panel Run. |
| Level 3, Springfield (built) | Its Rust Saints and roadblock move to page 3's toll. |
| Level 8, Under the Stars (built) | Page 6, **built** (`Level06Caprock`): on the caprock near Adrian, with lights-off and June's watch. The rhythm drifts aren't built yet. |
| Level 9, Shamrock to Amarillo (built, side-on) | Page 5, **built** (`Level05Shamrock`): re-lit to dusk, with the Dust Kings, the donut defence and the grader, in the Kestrel. |
| Levels 1, 4, 7 | Pages 1, 3 and 4, from LEVEL_SHEET.md, with page 1 moved to the Skyway. |
| Levels 11, 12, 13, 17, 18 | Folded into pages 7 to 9 (Albuquerque's twist, the Stratos, Bishop's chase, the pier). |
| Levels 5, 6, 10, 14, 15, 16 | Cut. Galena's car switch becomes the storm chasers' garage; the semi truck, Oatman and the Mojave night are dropped. |

**New work this needs.**
- The Panel Run camera and shot triggers.
- The bent rules that touch systems:
  - lightning sight (a lighting pass over the night look);
  - lights off (stars that depend on the headlights);
  - hunted (searchlights and a stealth check);
  - the watch on the dash.
- Page grading, and the spread as a menu.
- Frames 6, 7 and 8 repainted in their new light.
- Time-of-day presets for dawn (pages 2 and 7), last light (page 5) and late-morning desert (page 8).

The bridge kit, rain and the storm are already listed in LEVEL_SHEET.md, along with Bishop's Prelate.

## Decisions

Made for the best gameplay and the most cinematic experience within a realistic 48 hours. Each can be reversed.

1. **Friday 9 to Sunday 11 October 2026.** The new moon on 10 October gives page 6 a dark sky; 25 September had a
   full moon on the 26th.
2. **Sunset to sunset.** Chicago at Friday sunset to the pier at Sunday sunset: two days by the sun, 50 hours by
   Cal's watch.
3. **A deadline gives the 48 hours a reason.** Dr. Park's boat waits until Sunday sunset.
4. **Three frames are re-lit rather than the trip stretched.** Frame 6 at last light, frame 7 at first light, frame 8
   in late morning. Keeping all nine as painted takes four days.
5. **Pages 5 and 6 swap frames to follow the road.** The station comes before the mesas.
6. **Chicago from the Skyway.** It's the one place on the way out where the sun sets beside the skyline, as frame 1
   paints it, and it gives page 1 its bent rule.
7. **Albuquerque, not Santa Fe.** It's on the 1937 road and on the way; Santa Fe would cost two hours the clock
   doesn't have.
8. **The pier at sunset,** as frame 9 paints it. This reverses the 29 Nov sunrise decision.
9. **Saguaros, honestly.** I-17 is the detour the Syndicate forces, and it's where the saguaros are.
10. **No separate leisure levels.** Pages 2 and 6 are the calm ones.
11. **The Choice is a pedal.** The player answers with the brake or the throttle.
