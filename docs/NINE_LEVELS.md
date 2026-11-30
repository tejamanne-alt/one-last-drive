# One Last Drive in nine pages

The owner, 30 Nov 2026: "rewrite the script to just nine levels based on the L2 Art Reference. Make sure that these
levels give great gameplay and great user experience and cinematic experience with dynamic camera angles and great
drifting experience. Let's do this in an unconventional way."

This replaces the eighteen-level list in [GDD.md](GDD.md) and the nine-of-eighteen plan in
[LEVEL_SHEET.md](LEVEL_SHEET.md). The game is now nine levels, one for each frame of the colour script
(`art/references/look/L2_colour_script.png`), read left to right, top to bottom. The story, characters, cars and
systems are the GDD's. What changes is the shape of the game and the rules that make it unusual.

_This is a design script. None of it is built yet except where marked **built**._

## The idea: the game is June's sketchbook

June draws the whole trip. The colour script is her sketchbook's last spread: nine panels, Chicago to the Pacific.
Each level is one page, and **you play toward the panel**. The finish line is the moment the car drives into the
picture June is drawing.

Six rules make it unconventional:

1. **Every level ends in its panel.** Each level's last 30 to 40 seconds is a *Panel Run*: the camera slides side-on into
   the frame's exact composition, and the player drives or drifts the car into it. The game freezes into the comic
   panel, June's pencil lines become the frame, and the page turns. How well you arrive is your score for the page
   (see Scoring).
2. **No pure leisure or pure battle levels.** Every page braids calm and chaos, in a different order each time. Three
   pages start in chaos and end in calm, three the other way round, and three put the calm in the middle. The GDD's
   "calm and chaos in rhythm" now happens within a level, not between levels.
3. **The camera grows up with the bond.**
   - Act I (pages 1 to 3): mostly the chase camera. Cal treats June as cargo, so we sit behind him.
   - Act II (pages 4 to 6): more side-on. We see them side by side.
   - Act III (pages 7 to 9): June's point of view takes over the cinematic shots. Her sketch lines appear at the frame
     edges in the big moments, and the last page is filmed the way she draws.
4. **Drifting is the verb.** On side-on stretches the player doesn't steer: DRIFT is how they turn, attack and score.
   On chase stretches a drift fills Rush (built), and a clean drift line through a bend leaves ink on the road that
   June counts. The best drift of each page becomes the panel's motion lines.
5. **One rule bends on every page.** Each level changes one thing the player thinks they know: the lights, the road,
   the clock, who steers. It's never a new system with its own tutorial, only a twist on a built one.
6. **The map is the colour script.** The level select is the 3x3 grid, each panel a grey pencil sketch until you finish
   its page. Then it fills with colour. Finishing the game completes the spread, which is the GDD's last panel.

## The nine pages at a glance

| Page | Frame | Place | Light | Order | Bent rule | Car |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Burning skyline from the expressway | Chicago | Sunset | Chaos then calm | **Contraflow**: you drive west against a frozen tide of cars all facing east | Vance Stallion GT |
| 2 | Diner and water tower behind the corn | Joliet to Pontiac, Illinois | Morning | Calm, chaos, calm | **Silence**: June won't speak; your drifts are the only conversation | Stallion |
| 3 | Rain through the bridge's truss | Chain of Rocks Bridge, Mississippi | Rain at dusk | Calm then chaos | **The road eats itself**: the bridge falls behind you | Stallion |
| 4 | Lightning over the plains | Oklahoma | Storm | Chaos throughout | **Lightning sight**: you see the road only by lightning and headlights | Meridian Kestrel |
| 5 | Milky Way over the mesas | Texas Panhandle caprock | Night | Calm throughout | **Lights off**: the stars only show with the headlights off | Coronet Skyliner |
| 6 | Filling station and windmill | Shamrock to Amarillo, Texas | Midday | Calm then chaos | **Tail-whip**: no steering, so your drifts are your weapon | Kestrel |
| 7 | Adobe walls under the mountains | Santa Fe, New Mexico | Dusk | Calm, chaos, calm | **Hunted**: standing still is the move | Stratos R9 |
| 8 | Saguaro and red rock at sunset | Sonoran detour, Arizona | Sunset | Chaos then calm | **The sun is the clock**: the level ends when the sun goes down | Stratos R9 |
| 9 | The pier and the Ferris wheel at sunset | Santa Monica | Sunset | Chaos then calm | **Hand-off**: in the last minute June holds the wheel | Vance Thoroughbred |

Acts: **I. Leaving** (pages 1 to 3), **II. Trusting** (pages 4 to 6), **III. Arriving** (pages 7 to 9).

Each page is 6 to 9 minutes on a first run. The whole game is about 70 minutes, with replays for the scoring.

## Scoring a page

There are no points on screen while driving. A page is graded when the panel freezes, with three marks, drawn as
June's ticks in the margin:

- **Arrived**: you reached the panel. Every finish gets it.
- **Ink**: your best drift on the page was long and clean, with no wall hit and the slip held through the bend's apex.
- **Kept**: June wasn't hurt, and you answered her or stopped where she asked at least once.

Three ticks colour the panel in full. Fewer leave pencil showing through. It's a quiet incentive to replay that never
blocks the story. Bond (GDD) still rises through the same moments as before.

## Cars across the nine pages

| Car | Pages | How it changes hands |
| --- | --- | --- |
| Vance Stallion GT | 1 to 3 | Cal's own car. Worn out by the bridge, it's left at the storm chasers' garage. |
| Meridian Kestrel | 4, 6 | Borrowed from the storm chasers (page 4). Fetched again from the barn at dawn for page 6. |
| Coronet Skyliner | 5 | Found in a barn on the caprock. Roof down for the stars, and left behind with June's drawing on the seat. |
| Stratos R9 | 7, 8 | The rare *Ready* find in an adobe garage (page 7), with the slow-motion reveal. Bishop wrecks it at sunset on page 8. |
| Vance Thoroughbred | 9 | A dead dealership in San Bernardino, at the start of page 9. Cal started in a Vance and finishes in one. |

Gangs: the **Rust Saints** hold the bridge toll (page 3), the **Dust Kings** ride the Panhandle (page 6), and Bishop's
**Mojave Syndicate** hunts them from page 7 to the pier.

---

## Page 1: Contraflow (Chicago, sunset)

**Frame 1:** the skyline burning at sunset, seen from the expressway's overpass, with smoke from the stacks.

**The bent rule: contraflow.** Everyone left Chicago the same week, heading east to the airports and the lake. The
outbound lanes west are jammed solid with abandoned cars, every one facing *toward* you. The road is a maze of chrome
and the open lanes zig-zag, so the level teaches driving by its shape:
- weaving teaches steering;
- crowds in the gaps teach ramming;
- the gaps that close teach braking;
- a jammed on-ramp you can only take sideways teaches drifting.

**No tutorial text.** Survivors spray-painted the instructions onto the road and the cars weeks ago: "BRAKE" on a bus
roof, an arrow and "HANDBRAKE" across a ramp, "GO WEST" on a bridge pier. June, in the back, says nothing. Cal reads
them aloud.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-800 | Adams Street | Starts in motion, fires behind. Shamblers in the street. Learn ramming. |
| 800-2,200 | The jam | The expressway's westbound lanes, packed with cars facing you. Weave the gaps; runners jump between car roofs. Learn boost on the first open stretch. |
| 2,200-3,000 | The ramp | A cloverleaf ramp blocked by a jackknifed truck. The only way through is a drift round the inside, painted "HANDBRAKE". Learn the drift. |
| 3,000-4,200 | The overpass | Open road at last, the city behind. The chaos falls away; June looks back. |
| 4,200-4,600 | **Panel Run** | The camera swings side-on and low, the skyline burning to the left, the sun going down. Drive the car into the frame. |

**Camera.**
- Chase for the whole jam.
- A *Crane* over the jammed lanes at 900 m, to show the maze.
- A *Look-back* at 3,600 m: the whole city on fire behind them.
- The Panel Run's side-on view matches frame 1: the car small in the lower left, the towers and smoke filling the
  right.

**Drift moment.** The cloverleaf ramp: a 270-degree drift under the "HANDBRAKE" arrow. Holding it all the way round
earns the page's Ink.

**Story.** It opens on a comic page of The Find and The Hire (GDD cutscene beats 1 and 2). At the panel, June draws her
first page without a word. The player sees the drawing; Cal doesn't.

---

## Page 2: Silence (Joliet to Pontiac, morning) **built side-on**

**Frame 2:** the diner and water tower behind the gold corn, poles on the far side, morning.

**The bent rule: silence.** June won't talk. There's no dialogue, no radio, and the HUD is cut to the fuel needle.
Your driving is the conversation. Every clean drift makes her look up from her sketchbook. Three in a row and she
draws something in the corner of the screen: a doodle of the car, a cow, Cal's frown. If you crash, she looks away.

The order is calm, chaos, calm. It's a side-on leisure drive (built: `Level02JolietToPontiac`) with one unwelcome
stop in the middle: the diner's car park is where the dead were sheltering.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,400 | The corn road | Side-on, dawn into morning. Gentle bends to drift; the first crest to fly. June's doodles appear. |
| 1,400-2,200 | The diner | Pull in for fuel. Shamblers in the car park. Drift round the lot to clear the pumps. Calm breaks for a minute. |
| 2,200-3,600 | The switchbacks | Down to the Vermilion River, drifting the hairpins. Trackside crane shots. |
| 3,600-4,200 | **Panel Run** | Back past the diner from the far side. The camera settles side-on as in frame 2, the water tower behind the corn. Drift into the frame. |

**Camera.** Side-on throughout (SideRig, built): alongside on the straights, trackside crane in the bends, low and close
in a drift. The diner's car park is a *Drone* shot for the clearing fight.

**Drift moment.** The switchbacks' third hairpin, a drift you can hold for three seconds over the river.

**Story: First Words.** At the panel, June finally speaks, to insult Cal's driving. If the page earned Ink, she says
it with a grin instead.

---

## Page 3: The road eats itself (Chain of Rocks Bridge, rain at dusk)

**Frame 3:** the car crossing the bridge side-on, the steel truss framing it, rain on the river.

**The bent rule: the bridge falls behind you.** The Chain of Rocks Bridge (1929) is a mile long with a 22-degree bend
in the middle. The Rust Saints charge a toll at the east end. Once you're through, the horde follows onto the old
deck, and it starts to fall in, span by span, behind them. Speed is life, the rain makes the deck slick, and the bend
is a drift whether you like it or not.

The order is calm then chaos. The approach through the floodplain is quiet, in the rain, with the wipers going.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,600 | The floodplain | Calm. Rain, wet road, June asleep in the back. Teaches wet-road handling: drifts start earlier. |
| 1,600-2,400 | The toll | The Rust Saints' barricade of buses. Ram through the weak one; their bikes chase onto the bridge. |
| 2,400-4,000 | The bridge | Side-on through the truss. The deck falls in behind, with the camera keeping the collapse in the left of the frame. The 22-degree bend is the big drift. Bikes and the dead fall with the deck. |
| 4,000-4,500 | **Panel Run** | The last span. Side-on through the girders exactly as frame 3; the span drops away just behind the rear wheels. |

**Camera.**
- Chase on the floodplain.
- A *Long lens* on the toll barricade.
- Side-on through the truss on the bridge, the girders strobing past in the foreground. This is the shot the frame
  is.
- *Slow-mo* when the first span falls.

**Drift moment.** The bridge's bend at speed on a wet deck, with the collapse a second behind.

**Story.** The Stallion limps off the bridge. Cal keeps driving, and June wakes up and sees what he did.

---

## Page 4: Lightning sight (Oklahoma, storm)

**Frame 4:** a black-green supercell over the plains, a fork of lightning, the car small on a wet road.

**The bent rule: lightning sight.** The storm turns afternoon into night. The headlights reach 40 m; everything beyond
is black until lightning lights the whole plain for half a second. In that flash you see the bends ahead, the downed
power lines and the stampede. June counts the seconds between flash and thunder out loud. That's the player's timer to
the next flash. The tornado is the boss. It crosses the road twice, and the second time you drive through its debris
field.

The order is chaos throughout. It's the one page with no breather until the panel.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-600 | The garage | The storm chasers' garage, abandoned. Swap the dying Stallion for the Meridian Kestrel. Light, quick and nervous. |
| 600-3,000 | The dark | Lightning sight. Bends learned from the flashes, power lines down across the road (drift under the sagging ones). A stampede of the dead running from the storm, the same way as you. |
| 3,000-4,200 | The funnel | The tornado crosses ahead. Debris field: wrecks rolling across the road, hail cracking the windshield. Boost through the gap before it closes. |
| 4,200-4,800 | **Panel Run** | The storm passes. The light comes back green. Side-on as in frame 4, the lightning fork on the right of the frame. |

**Camera.**
- Chase, pulled back so the dark has room.
- A *Drone* shot looking straight down at 3,000 m as the funnel crosses the road, the car a red dot beside it.
- The lightning flashes are lit exposures: the game freezes for two frames on each one, like a flash photograph.

**Drift moment.** A drift under a sagging power line, lit by a strike at its apex.

**Story.** June grabs Cal's arm during the funnel. Neither of them mentions it.

---

## Page 5: Lights off (Texas Panhandle caprock, night) **built as Level 8**

**Frame 5:** the Milky Way over the mesas, the car side-on with its headlights on.

**The bent rule: lights off.** It's a leisure drive with no fail state. With the headlights off, the sky fills with
stars and June starts naming constellations. That's the Bond scene (GDD beat 4). The road is lit only by starlight and
the dash. Slower, harder to read, but every star June names stays drawn in her sketchbook. Turn the lights back on
when the road gets twisty. It's the player's choice: see the road, or see the sky.

The order is calm throughout. The radio plays when June picks a station, and drifts on the beat of the song earn Ink
(a gentle rhythm game; missing the beat costs nothing).

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,200 | The barn | The Coronet Skyliner in a barn: a *Ready* find with the roof down. Leave the Kestrel. |
| 1,200-3,400 | The plains | Long straights for lights-off driving. Constellations; landmarks to photograph. |
| 3,400-4,600 | The caprock | Switchbacks down the escarpment, lights on or off. The overlook stop: Cal teaches June to change gear in the empty car park. |
| 4,600-5,200 | **Panel Run** | Lights off. The camera goes side-on and wide as in frame 5, the Milky Way rising over the mesas. The headlights come on by themselves for the frame. |

**Camera.**
- Chase, lower than usual so the sky fills the frame (built: the night camera at 1.9 m).
- A *Crane* up to the stars at the overlook.
- The Panel Run side-on, a wide lens, the car small at the bottom of the frame.

**Drift moment.** The caprock's second switchback, lights off, on the beat.

**Story: The Constellations.** June names the stars; Cal can't name one. She teaches him three.

---

## Page 6: Tail-whip (Shamrock to Amarillo, midday) **built side-on**

**Frame 6:** the shut filling station, its pumps and windmill, heat haze, the car side-on.

**The bent rule: tail-whip.** The level is side-on, so there's no steering. The Dust Kings ride alongside on bikes and
buggies, in the near and far lanes. Your only attack is the drift: a slide swings the car's tail across the lane and
into whatever is beside it. Boost rams whatever is ahead. Timing replaces aiming.

The order is calm then chaos. The first kilometre is the frame itself, quiet and hot, and then the Dust Kings ride out
of the haze.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-1,500 | The flat | Midday calm: heat shimmer, an oil field, the dead in crowds to plough through (built: `Level09ShamrockToAmarillo`, Stallion; the script's car is the Kestrel). |
| 1,500-3,000 | The convoy | The Dust Kings attack. Tail-whip the bikes alongside; boost-ram the buggy ahead; drift the bends to shake the ones on your roof. |
| 3,000-3,800 | The station | The pit stop under siege. June fills the tank while the player does donuts round the pumps, holding DRIFT so the car circles and the tail clears the raiders. Release to break out. |
| 3,800-4,600 | The grader | Boss: the Dust Kings' road grader, its blade across both lanes. Drift-whip its rear wheels three times to topple it. |
| 4,600-5,200 | **Panel Run** | Back past the station side-on as in frame 6, the windmill turning on the right. |

**Camera.**
- Side-on throughout (built).
- A *Drone* shot for the donut defence, the car circling the pumps.
- *Slow-mo* and a *Panel freeze* ("KRANG") when the grader topples.

**Drift moment.** The donuts round the pumps, the only time the game asks you to drift in circles.

**Story: The Photograph.** That night, at the station, Cal shows June the photo of his daughter.

---

## Page 7: Hunted (Santa Fe, New Mexico, dusk)

**Frame 7:** adobe walls glowing pink at dusk, the mountains blue behind, the car small beside a doorway.

**The bent rule: hunted.** It's the midpoint twist: Dr. Kessler's radio goes silent, and Bishop's Mojave Syndicate
knows what June is. For the first time, driving fast is wrong. The Syndicate's searchlights sweep the adobe lanes from
trucks on the ridge. Stop in the shadow of a wall, lights and engine off, and they pass. Move when the beam has gone.
In a driving game the hardest skill on this page is standing still.

The order is calm, chaos, calm. The garage find comes first, then the hunt, then the escape over the mesa as the sky
goes dark.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-900 | The garage | A *Ready* find: the Stratos R9, with the slow-motion reveal panel (GDD). |
| 900-2,800 | The lanes | Hunted. Narrow adobe lanes, searchlights sweeping. Coast from shadow to shadow; drift round tight corners silently (engine off coasts, handbrake drifts make no sound). |
| 2,800-4,200 | The break | Spotted. The Stratos's speed against the Syndicate's trucks, out of town and up the mesa road. |
| 4,200-4,800 | **Panel Run** | Over the ridge and gone. The camera finds frame 7 below: the adobe walls, the doorway, the car small beside it, as June will draw it. |

**Camera.** June's point of view starts here:
- In the hunted section, the cinematic shots are from her seat, looking up through the windshield at the beam.
- Her sketch lines frame the edges of the screen when the car is hidden.
- *Low side* for the Stratos reveal.

**Drift moment.** A silent drift round a right-angle adobe corner, engine off, the searchlight sweeping the wall
behind.

**Story: Radio Silence.** Kessler's last transmission, cut off mid-sentence. They are on their own.

---

## Page 8: The sun is the clock (Sonoran detour, Arizona, sunset)

**Frame 8:** a saguaro in the foreground, red rock behind, the sky pink and violet, the car side-on.

**Why here.** Saguaros don't grow on Route 66; they live 150 km south of it. The Syndicate holds Interstate 40 and the
passes, so Cal takes US 60 south-west through Wickenburg into the Sonoran Desert. A comic page at the start draws the
detour on June's map, the same honest trick as the old Level 18.

**The bent rule: the sun is the clock.** The page plays across a real sunset in about eight minutes. Fuel is no longer
the clock; light is. When the sun touches the horizon the Syndicate's night convoy is released, and you want to be in
the canyons before it is. Bishop himself chases you in his Dominion Prelate, heavy and fast downhill, clumsy over
crests.

The order is chaos then calm. The chase comes first. At sundown, the choice.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-2,000 | The wash | Bishop's chase on sandy desert roads between saguaros. The Prelate rams; the Stratos dodges. |
| 2,000-3,600 | The canyon | Red-rock switchbacks. Drift the hairpins and use the crests (the Prelate wallows over them). |
| 3,600-4,400 | **The Choice** | At sundown Bishop pulls alongside and makes his offer on the radio: hand over June, and Cal goes free. The choice is the pedal. Brake and Cal looks at June; she says "Floor it" (her line changes with Bond). Floor it and you've already answered. There's no wrong choice, only how it feels. The Prelate rams the Stratos off the road. |
| 4,400-5,000 | **Panel Run** | Dusk. The Stratos limps on, steaming. Side-on as in frame 8: the saguaro in the foreground, the last pink in the sky. |

**Camera.**
- Chase in the wash, with a *Look-back* at the Prelate.
- *Trackside* cranes in the canyon (SideRig's bend shot on a chase level).
- *Low side* during the Choice, June's face in the window between the two cars.
- June's sketch lines across the whole Panel Run.

**Drift moment.** The canyon's hairpin where the Prelate overshoots and the Stratos doesn't.

**Story: Will we make it?** After the panel, by the steaming car, June asks. Cal doesn't answer; he gets out the
tools.

---

## Page 9: Hand-off (Santa Monica, sunset)

**Frame 9:** the pier and its Ferris wheel and roller coaster at sunset, the sun on the water, the car side-on on the
coast road.

**The pier at sunset.** On 29 Nov the pier was set at sunrise. This script puts it at sunset, as frame 9 paints it,
because the whole game now plays toward its frames. See Decisions.

**The bent rule: hand-off.** In the last minute, June drives. Bishop's last ram hurts Cal, and June leans over and holds
the wheel. The player's inputs stay the same, but the car moves the way a ten-year-old steers: gently, a little wide,
never in a hurry. The drama is in letting go.

The order is chaos then calm.

| Metres | Section | What happens |
| --- | --- | --- |
| 0-600 | The dealership | San Bernardino, morning, a comic page. The Vance Thoroughbred, the last car. |
| 600-3,600 | The last chase | Bishop and the Syndicate down to the coast: freeway wrecks, the river channel, the Prelate in the mirror. Every system at once: drifts, rams, June's flares. |
| 3,600-4,400 | The boulevard | Bishop's Prelate rolls on the last drift. The road goes quiet. The ocean appears at the end of the boulevard. |
| 4,400-5,200 | **Hand-off** | June holds the wheel down the ramp and onto the pier, side-on, as in frame 9, the Ferris wheel turning and the sun on the water. No HUD, no enemies. The panel draws itself as you go. |

**Camera.** All June's:
- The chase is filmed in her framing, with tilted panels and sketch lines.
- The pier is one long side-on shot that slowly becomes the sketchbook page.
- The last shot pulls back from the page to the whole spread: all nine panels, coloured by how you played them.

**Drift moment.** The last drift: the Thoroughbred onto the boulevard, Bishop's car tumbling past behind.

**Story: The Pier.** The lab team waits at the end of the pier. The last panel is June's drawing of the whole route.
High Bond: the post-credits scene of June, older, driving Cal down the coast.

---

## The camera on every page

The built pieces carry most of it: `ChaseCamera`, `SideRig` (alongside, trackside crane, drift), the slow motion and the
panel freeze. Three new pieces, used on every page:

1. **Panel Run camera.** It eases from whatever shot is live to the page's frame composition over 3 s, and holds it.
   The composition is authored per page: the car's place on the screen, the horizon height and the field of view. Built
   on SideRig's alongside shot.
2. **Shot triggers.** An authored camera held for 2 to 4 s at a marked metre (crane, drone, look-back, long lens), easing
   back to the chase, with the player still driving. Already listed as needed in LEVEL_SHEET.md.
3. **June's frame.** From page 7 on: pencil lines drawn over the frame's edges in cinematic shots, and the
   seat-height camera from the passenger side.

## How it feels to play

- **Short pages.** 6 to 9 minutes each, two checkpoints a page. A failed run restarts at the last checkpoint with the
  car's damage kept (GDD).
- **One idea per page.** The bent rule is introduced by the world (paint on the road, June's counting, the searchlights),
  never by a text box.
- **Phones first.** Side-on pages use the built one-thumb layout (DRIFT under the left thumb). Chase pages keep steering.
  A drift assist (on by default) holds the slip for the player; turning it off is what earns Ink easily.
- **Always a reason to replay.** Each panel's three ticks, its photos, and the doodles June drew on page 2.
- **The menu is the spread.** The 3x3 colour script is the level select, the save file and the trophy case.

## From the current game to nine pages

| Now | In the nine pages |
| --- | --- |
| Level 2, Joliet to Pontiac (built, side-on) | Page 2, unchanged in place; add the silence rule, the diner fight and the Panel Run. |
| Level 3, Springfield (built) | Its corn-country battle and the Rust Saints' roadblock move to page 3's approach and toll. |
| Level 8, Under the Stars (built) | Page 5, moved to the Panhandle caprock; add lights-off and the rhythm drifts. |
| Level 9, Shamrock to Amarillo (built, side-on) | Page 6; add the Dust Kings, the donut defence and the grader boss. Switch the car to the Kestrel. |
| Levels 1, 4, 7 | Pages 1, 3 and 4, from LEVEL_SHEET.md's designs with the new rules. |
| Levels 11, 13, 17, 18 | Folded into pages 7 to 9. |
| Levels 5, 6, 10, 12, 14, 15, 16 | Cut. Their best beats move: the Galena car switch into the cars table, the Albuquerque twist into page 7, the semi truck and Oatman's burros dropped. |

**New work this needs.**
- The Panel Run camera.
- Shot triggers.
- Three bent rules that touch systems:
  - lightning sight (a lighting pass over the night look);
  - lights off (stars that depend on the headlights);
  - hunted (searchlights and a stealth check).
- The page grading.
- The spread as a menu.

The bridge kit, rain and the storm are already listed in LEVEL_SHEET.md, along with Bishop's Prelate.

## Decisions

Made for the best gameplay and the most cinematic experience, following the owner's brief; each can be reversed.

1. **Nine pages, three acts of three.** The bond arc fits: strangers, partners, family.
2. **The pier at sunset, not sunrise.** Frame 9 is a sunset, and every page now ends in its frame. This reverses the 29
   Nov decision.
3. **Saguaros, honestly.** Page 8 is a detour south of Route 66 through the Sonoran Desert, drawn as such on June's
   map. This reverses "no saguaros".
4. **Frame 5 moves to the Texas caprock.** It's mesa country, and it keeps the Oklahoma storm and the Texas station
   apart in the route.
5. **No separate leisure levels.** Leisure beats live inside pages, and pages 2 and 5 are the calm ones.
6. **The Choice is a pedal.** No dialogue menu: the player answers with the brake or the throttle.
