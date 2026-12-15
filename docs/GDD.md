# One Last Drive — Game Design Document

Nov 27, 2026 · @Teja Manne

## Overview

**One Last Drive** is a story-driven vehicular action game: one driver, one stubborn kid, 2,400 miles of zombie-overrun highway, and the only cure for humanity riding in the passenger seat. There are no fist fights. Every threat is met behind the wheel.

**Genre:** narrative driving / vehicular combat with light survival and upgrade systems.

**Target platforms:** iOS, Android, Mac and Windows, built in Unity with models made in Blender (see Tech stack and pipeline).

**Design pillars**

1. **The car is the character's body.** Health, weapons, armor and speed all live in the vehicle. Repair, upgrade or swap it to survive.
2. **The bond is the progression.** The relationship between the driver and the girl unlocks story, abilities and the ending.
3. **Calm and chaos in rhythm.** Peaceful leisure drives alternate with road battles, so each fight lands harder and each sunrise feels earned.
4. **A moving comic book.** A hand-drawn, halftone, mixed-frame-rate look that makes every mile a panel worth framing.
5. **The real Mother Road.** Levels follow Route 66 from Chicago to Santa Monica, with its landmarks, diners and deserts reimagined after the fall.

## Story and characters

**Premise.** Eight months into the outbreak, the Midwest has fallen. A small medical team hiding in Chicago discovers a ten-year-old girl whose blood neutralizes the virus. Every lab in Chicago has burned. Airports are dead, the rail lines are cut and the ports are gone. The last working genetics lab on the continent sits at the end of the road, in Santa Monica. The only way there is Route 66, and the only person who can make that run is the best driver left in the city.

**Three-act structure**

1. **Act I: Leaving the City (Illinois to Missouri).** Strangers forced together. The driver treats the girl as cargo; she treats him as a jailer. The world teaches the basic loop: ram, refuel, repair.
2. **Act II: The Long Middle (Kansas to New Mexico).** Gangs learn what the girl is worth. The pair start trusting each other, and she becomes the navigator, mechanic's helper and spotter. Midpoint twist: a gang leader learns about the cure and starts hunting them to sell it.
3. **Act III: The Desert and the Sea (Arizona to California).** Hardest battles, fewest resources. The driver must choose between the cargo and the kid at least once. The final run ends on the Santa Monica Pier at sunrise.

**Characters** (working names, all changeable)

| Character | Role | Personality | Arc |
| --- | --- | --- | --- |
| **Cal "Wheels" Navarro**, 41 | The driver. Former stunt driver turned getaway driver, now the city's best salvage runner. | Quiet, precise, dry humor, avoids attachment since losing his own family early in the outbreak. | From "I deliver packages" to "I'd drive through hell for her." |
| **June Okafor**, 10 | The girl, carrier of the antidote. | Brave, stubborn, curious, hates being told to stay in the car. Loves the stars and draws in a sketchbook. | From cargo to co-pilot. Learns to trust; teaches Cal to hope again. |
| **Dr. Amara Kessler** | Virologist who found June. Radio voice for most of the trip. | Calm, guilt-ridden, practical. | Her signal fades mid-game, leaving the pair truly alone. |
| **Dr. Ellis Park** | Head of the Santa Monica lab. | Unseen until the end; a voice on a crackling channel. | Represents the hope waiting at the end of the road. |
| **"Bishop" Varga** | Leader of the Mojave Syndicate, the final antagonist. | Charismatic warlord who wants to own the cure and sell salvation. | Hunts them from New Mexico onward. |

**The relationship system.** A hidden **Bond** meter rises through optional moments: stopping at a scenic overlook, answering June's questions, letting her pick the radio station, keeping her safe in battle. Higher Bond unlocks June's co-pilot abilities (spotting fuel, calling out ambushes, quick-fix repairs) and extra cutscene dialogue. It never locks the main story, but it shapes the final scene.

## Core gameplay

Every level runs the same loop: drive, survive the threat, scavenge, then fix and upgrade at a safe stop before the next stretch of road. The car is your health bar, your weapon and your shelter.

&#91;embedded content: core loop · 4 steps per stretch of road\]

Fuel and scrap are the two currencies that tie the loop together: detours earn them, battles drain them, safe stops spend them.

**Driving.** Arcade-leaning handling with weight: drifting, handbrake turns, boost, jumps over wrecks. Each vehicle class handles differently (race cars grip and fly, trucks are slow but unstoppable).

**Zombies.** Ramming is the main attack. Hits build a **Rush** meter that fills boost. Zombie types escalate along the route:

- **Shamblers:** slow, in crowds; satisfying to plow through, but every body hit costs speed by its weight and they gum up the grille. Stop among them and they close in round the car and beat on it, and the ones that reach it stay at it until you drive off; crawl through them and they grab hold ([ZOMBIES.md](ZOMBIES.md)).
- **Runners:** sprint alongside and leap onto the car, or beat on it if it's stopped; shake them off with swerves.
- **Bloaters:** explode on contact, damaging tires and engine. Steer around or hit them from range with a pushed wreck.
- **Brutes:** huge and too heavy to throw. Any ram, boosted or not, stops the car dead against one; it
  staggers, then comes at the car and pounds on it. Drive away from it, or back off and ram it again: it
  falls where it stands after a few rams (a boost or the ram plate hits harder).
- **Night swarms:** after dark, zombies are faster and travel in packs. Headlights slow them.

Shamblers and runners are men and women alike: a diner waitress shambles with the rest, a student in a maroon hoodie runs with the runners. The infected are all adults.

**Fuel and detours.** Fuel is the clock of the game. The main road rarely has enough. Optional detours (a dead town, a truck stop, a farm, a refinery) offer fuel, scrap and parts at a risk: tighter roads, more zombies, sometimes a gang outpost. June can spot detour signs once Bond is high enough.

**Damage and repair.** The car has five parts: **engine, tires, armor, fuel tank, and windshield/lights**. Damage shows on the model (dented panels, a smoking hood, a cracked windshield) and changes handling. Repairs use **scrap** at safe stops; in emergencies June can do a quick-fix while you drive (one per section).

**Upgrades.** Spent at safe stops (diners, gas stations, garages). Four trees:

- **Ram:** plow blades, spiked bumpers, reinforced grilles.
- **Armor:** cage windows, plating, run-flat tires.
- **Engine:** turbo, nitrous, fuel efficiency.
- **Gear:** roof spotlight, harpoon tether for pulling gang bikes off the road, oil slick and caltrop droppers, smoke screen.

Upgrades bolt onto a vehicle's **chassis class**, so some carry over when you switch cars and some do not.

**Vehicle switching.** Along the route you find abandoned vehicles. Each one is a gamble: walk up, pop the hood, and a quick **Salvage Check** reveals its state (dead battery, empty tank, bad engine, or ready to roll). Some only need a part you carry; others are wrecks. You pick the working ones and leave the rest for scrap. Some story levels force a switch (your car is wrecked, or only a truck can push through a blockade).

**Road battles.** Gangs want your car, your fuel and, later, the girl. Battles are fought at speed:

- **Side-swipes and PIT maneuvers** to spin enemies out.
- **Rams** into rear and side for big damage; heavier vehicles win shoves.
- **Gear** (oil, caltrops, harpoon, smoke) for crowd control.
- **June's calls**: she shouts warnings ("Bike on the left!") and, at high Bond, tosses flares to blind pursuers.
- **Boss vehicles**: armored war-rigs, a monster tow truck, a train-car battering ram, each with weak points to target.

No guns are fired by the hero. The fantasy is pure driving skill.

## Vehicles and brands

All brands are fictional, which avoids licensing costs and lets the art team exaggerate shapes freely. Each brand has a clear silhouette and a role in the roster.

| Brand | Class | Signature vehicle | Strengths | Weaknesses |
| --- | --- | --- | --- | --- |
| **Hoshi Motors** | Compact | Hoshi Kite: a Civic-style compact four-door in washed-out burgundy, armored by a previous owner | Thrifty, nimble, better armored than it looks | Light for ramming; brutes and big rigs shove it around |
| **Vance Motor Co.** | Muscle car | Vance Stallion GT (the starting car, Cal's own): a classic late-60s muscle coupe in plain sun-faded cherry red (no stripes), armored by hand with welded window grilles on all four sides and a bare roof, with his tent, duffel bag and two diesel cans in the trunk. Also the **Vance Thoroughbred**, a Mustang Boss-style 1969 fastback in bright blue with black louvres and stripes: the last car, into Santa Monica | Balanced speed and ramming, many upgrade slots | Thirsty on fuel |
| **Dominion** | Muscle car | Dominion Brigand: a Challenger-style 1970 wide-body hardtop in deep plum purple with a black tail stripe | Heaviest ram of the muscle cars, big V8 shove | Wide and slow to turn |
| **Meridian** | Pony car | Meridian Kestrel: a Camaro-style 1969 coupe in bright orange with black stripes | Quick off the line, nimble | Light armor |
| **Stratos Racing** | Supercar | Stratos R9: an Aventador-style mid-engine V12 wedge in bright yellow with scissor doors, a rare find | Top speed, best handling | Low armor, bottoms out on rough roads, crowds stop it cold |
| **Halvorsen Freight** | Semi truck | Halvorsen Titan 18 | Plows anything, huge fuel tank | Slow, wide turns, can't take narrow detours |
| **Ridgeback** | Pickup / off-road | Ridgeback Outlaw 4x4 | Off-road detours, bed storage for extra fuel | Average at everything on asphalt |
| **Bulwark Defense** | Armored truck | Bulwark M7 | Near-indestructible, beats brutes | Slowest vehicle, rarely runs when found |
| **Coronet** | Vintage cruiser | Coronet Skyliner: a Buick Super-style 1949 convertible in sky blue with ivory seats and whitewalls | Best for leisure drives, open roof for the stars, Bond bonus | Fragile in combat |
| **Pioneer Coach** | School bus / RV | Pioneer Wanderer RV | Mobile safe stop: repair on the move | Clumsy, a giant target |
| **Volta** | Electric car | Volta Arc | Silent at night, no fuel needed | Needs charging stations that mostly don't work |

**Cal's cars along the route.** These are the switches the story is built round, in order. The rest of the roster turns up as optional finds.

| Car | Where Cal finds it | Why it matters |
| --- | --- | --- |
| Vance Stallion GT | His own car, from Chicago | Home-welded armor; it carries them through Illinois |
| Dominion Brigand | Level 6, the Galena garage (the first switch choice, against a Ridgeback pickup) | The Stallion is worn out by the bridge and the Ozarks |
| Meridian Kestrel | Level 7, a storm-chasers' garage outside Tulsa | A light, quick car to outrun the tornado |
| Coronet Skyliner | Level 8, a barn on the plains | Roof down under the stars; the leisure Bond bonus |
| Stratos R9 | Level 11, a locked motel garage in Tucumcari | The rare *Ready* find, with the slow-motion reveal panel |
| Vance Thoroughbred | End of Level 17, a dead dealership in San Bernardino | The last car. Cal started in a Vance and finishes in one |

The Halvorsen semi (Level 14) is a forced switch for one level, and Cal goes back to the car he stored. Between those finds Cal also goes back for a car he left: after the night in the Coronet he fetches the Kestrel from the barn for Level 9, and the Coronet stays behind.

**Bishop's car.** Bishop drives the **Dominion Prelate**, a black, armoured 1970s four-door: heavy, fast downhill and clumsy over crests. It is his car for the last chase in Level 18 (see [LEVEL_SHEET.md](LEVEL_SHEET.md), Decisions).

**How switching plays.** Each find rolls a condition: *Ready*, *Needs a part* (battery, tire, fuel line), *Needs fuel*, or *Dead*. A rare *Ready* find of a top-tier vehicle is a big moment, with its own slow-motion reveal panel. Your current car can be left behind or, at certain garages, stored for a later chapter.

**Fun fringe vehicles** for one-off levels: an ice cream truck with a speaker that lures zombies away, a fire engine with a ladder ram, a tow truck with a hook for ripping armor off gang cars, and a crop duster runway sequence where you race a plane that never takes off.

## Level list: Chicago to Santa Monica

> **Replaced on 30 Nov 2026 by [NINE_LEVELS.md](NINE_LEVELS.md)** (owner approved): nine pages on a 48-hour clock, one
> per colour-script frame. The story, characters, cars and systems here still hold.

Eighteen levels across eight states, in six chapters. Roughly one in three is a leisure drive, placed right after the hardest fights so the player always gets a breather. Each chapter ends with a boss battle.

| # | Location | Type | Time of day | Key moments |
| --- | --- | --- | --- | --- |
|  | **Chapter 1: Illinois** |  |  |  |
| 1 | Chicago, Adams Street start sign | Battle (tutorial) | Sunset into night | Escape the burning city with June in the back seat. Learn ramming, boost, handbrake. |
| 2 | Joliet to Pontiac | Leisure | Dawn | First sunrise out of the city. June refuses to talk. Teaches fuel detours with a quiet farm stop. |
| 3 | Springfield | Battle | Afternoon | First gang, the **Rust Saints**, try to take the car at a roadblock. Boss: a tow-truck war-rig. |
|  | **Chapter 2: Missouri and Kansas** |  |  |  |
| 4 | Chain of Rocks Bridge, St. Louis | Battle | Dusk | Cross the Mississippi on a crumbling bridge while a horde pours across behind you. |
| 5 | Ozark hills, Devil's Elbow | Leisure | Morning | Winding forest roads, river mist. June starts drawing in her sketchbook. |
| 6 | Galena, Kansas | Battle / detour | Night | A dead mining town hides a garage. First vehicle-switch choice: the Dominion Brigand muscle coupe or a Ridgeback pickup. |
|  | **Chapter 3: Oklahoma** |  |  |  |
| 7 | Tulsa to Oklahoma City | Battle | Afternoon | Storm chase: outrun a tornado and a zombie stampede together, in a Meridian Kestrel found in a storm-chasers' garage. |
| 8 | Western Oklahoma plains | Leisure | Night | **Under the stars.** Roof down in the sky-blue Coronet convertible, found in a barn. June names constellations. First real conversation. |
|  | **Chapter 4: Texas and New Mexico** |  |  |  |
| 9 | Shamrock to Amarillo | Battle | Midday | The **Dust Kings** convoy attack. Boss duel through a field of half-buried art-installation cars. |
| 10 | Texas Panhandle | Leisure | Evening | Golden-hour drive past grain elevators. Cal tells June about his family. |
| 11 | Tucumcari and Santa Rosa | Battle / detour | Night | Neon motel strip. Hunt fuel through a motel maze while night swarms hunt you. A yellow Stratos R9 waits in a locked motel garage. |
| 12 | Albuquerque | Battle | Morning | Midpoint twist: Bishop's **Mojave Syndicate** learns about the cure. Dr. Kessler's radio goes silent. |
|  | **Chapter 5: Arizona** |  |  |  |
| 13 | Gallup to Petrified Forest and Painted Desert | Leisure | Dawn | Pastel desert, total silence. June asks if they'll make it. Bond peak scene. |
| 14 | Winslow to Flagstaff | Battle | Afternoon | Pine-forest chase up the mountain. Forced switch into a Halvorsen semi to break a log barricade. |
| 15 | Oatman and the Sitgreaves Pass | Battle | Night | Hairpin turns with no guardrails, the Syndicate on your tail. Wild burros on the road. |
|  | **Chapter 6: California** |  |  |  |
| 16 | Mojave Desert, Amboy | Leisure | Night to dawn | Longest, loneliest drive. A meteor shower. June sleeps; the player drives in silence. |
| 17 | Barstow to San Bernardino | Battle | Afternoon | Full-scale war on the freeway. Boss: Bishop's armored train-car battering ram. Afterwards, in a dead dealership, Cal finds the Vance Thoroughbred. |
| 18 | Highway 78 to the Santa Monica Pier | Battle into finale | Afternoon to sunrise | The Syndicate holds the passes into LA, so Cal takes the long way in the Thoroughbred: west on Highway 78 across the Colorado Desert, through the River of Hills dips and the Texas Dip near Borrego Springs, for Bishop's last chase in his Dominion Prelate. Then up the coast at night, rejoining Route 66 at its 1936 end (Lincoln and Olympic) and finishing at the end of the pier at sunrise. The owner chose this on 29 Nov 2026; the design is in [LEVEL_SHEET.md](LEVEL_SHEET.md). |

**Leisure drive design.** No fail state, minimal HUD. The goals are optional: photograph landmarks with June's camera, find hidden fuel caches, pick radio stations, and trigger conversation stops at overlooks. These levels carry most of the story and Bond. A landmark can be photographed from 260 m out, within 60 degrees of straight ahead; while one is, viewfinder corners frame the screen, a caption names it and the PHOTO button blinks lit (the owner's first playtest took no photos: the window was 170 m, under four seconds at 160 km/h, and the button stayed dim).

**Battle level design.** Linear stretches with branching detours, two or three set pieces, and a boss or chase finale. Failing restarts at the last checkpoint with the car's damage state saved.

## Day/night cycle and cutscenes

Time of day is authored per level, not simulated in real time, so every leisure drive gets its perfect light. Within longer levels the sky shifts by section (dusk into night, night into dawn).

| Time | Mood | Gameplay effect |
| --- | --- | --- |
| Dawn | Hope, quiet | Fewer zombies; good for scavenging |
| Morning / afternoon | Clear, energetic | Standard threat; best visibility |
| Golden hour / dusk | Warm, reflective | Rising threat; most dialogue triggers |
| Night | Tense or magical | Faster zombie packs, headlights matter, stars visible on leisure drives |

**Cutscene beats.** Cutscenes are short (30 to 90 seconds) and staged as animated comic pages, with panels that slide, split and zoom. Key beats:

1. **The Find** (opening): doctors discover June in a quarantine ward; her blood clears an infected sample.
2. **The Hire**: Dr. Kessler finds Cal in an underground garage. He says no, then sees June stubbornly refusing to leave without her sketchbook.
3. **First Words** (after level 2): June finally speaks, to insult Cal's driving.
4. **The Constellations** (level 8): she teaches him star names; he teaches her to shift gears in an empty lot.
5. **The Photograph** (level 10): Cal shows June a photo of his daughter.
6. **Radio Silence** (level 12): Kessler's last transmission. They are on their own.
7. **"Will we make it?"** (level 13): the emotional midpoint of the bond.
8. **The Choice** (level 17): Bishop offers to let Cal go if he hands over June. Cal floors it.
9. **The Pier** (ending): at sunrise, the lab team meets them at the end of the pier. The final panel is a page from June's sketchbook: the whole route, drawn by her.

High Bond adds a post-credits scene: June, older, drives Cal down the coast.

The comic pages as built for the nine pages, every one voiced, are in [STORY.md](STORY.md).

## Art direction and audio

The look is a **living comic book**: 3D worlds rendered to feel hand-printed, in the spirit of recent stylized animated films, but with its own identity drawn from mid-century Route 66 travel postcards and roadside signage. No characters, logos or designs from existing franchises are used.

**Visual language**

- **Cinema realistic** (owner, 29 Nov 2026, and 2 Dec 2026: "Don't use those sketch markings ... make them so realistic and cinematic"). Light and lens like a film: soft shading, glossy paint and glass that reflect the sky, HDR with a filmic tone curve, bloom, a colour grade, grain and motion blur. The picture has no ink lines, outlines, hatching, dots or speed lines. The comic is in the telling: pages, panels, lettering and the colour plates jumping out of register on an impact. See [RENDERING.md](RENDERING.md).
- **Full frame rate.** Characters, cars, camera and road all move every frame.
- **Comic panels in gameplay.** Big moments (a vehicle reveal, a boss entrance, a perfect PIT) freeze briefly into a split-panel shot with hand-lettered sound effects like "KRUNCH" and "VRRRM."
- **Palette per state.** Each state gets a color key drawn from vintage travel postcards: Illinois brick red and steel blue, Oklahoma storm green, Texas gold, New Mexico turquoise and adobe, Arizona pink and violet, California orange-to-ocean blue. Zombies always read in a sickly desaturated green so they pop against any palette.
- **Postcard title cards.** Each chapter opens on an original illustrated "Greetings from..." postcard of the state.
- **Signage as storytelling.** Route 66 shields, motel neon and diner signs, weathered and spray-painted with survivor messages.

**UI.** Hand-drawn HUD that lives on the car: the fuel gauge is the real dashboard needle, damage shows as panels on a mini comic sketch of the car, and June's sketchbook is the map and journal.

**Audio.**

- **Leisure drives:** a diegetic car radio with fictional stations (country, soul, surf rock, late-night talk) and long ambient stretches with only the engine and wind.
- **Battles:** driving percussion and distorted guitar layered with a synth score, intensity rising with threat.
- **Voice:** full voice for Cal, June and the radio cast. June's lines change with Bond level.
- **Sound design:** each brand gets a distinct engine voice; zombie impacts are punchy but not gory.

## Tech stack and pipeline

One Last Drive is built in **Unity 6** with every model made in **Blender**, following the pipeline already proven in the [Kick Off repo](https://github.com/tejamanne-alt/kick-off). One Last Drive lives in its own new repo; Kick Off is a reference to copy patterns from, not a base to fork. It ships on **iOS, Android, Mac and Windows** from one project.

**Repo:** [tejamanne-alt/one-last-drive](https://github.com/tejamanne-alt/one-last-drive)

**What we take from Kick Off**

| Area | How Kick Off does it | What One Last Drive does with it |
| --- | --- | --- |
| Blender setup | Blender 5.2.3 LTS run headless as the `bpy` Python module; every model is built by a script, not by hand ([tools/blender/README.md](https://github.com/tejamanne-alt/kick-off/blob/main/tools/blender/README.md)) | Same setup. One script per vehicle brand, kit and character, so any model can be rebuilt or restyled in one run |
| Export contract | `kit_lib.export_model`: FBX, front faces -Y, origin on the ground, one material of vertex colours times a shared atlas, recolourable parts in UV2.x, `Attach.*` empties for attachment points, a JSON manifest per kit | Same contract for every One Last Drive asset |
| Cars | `car.py`: one Body mesh, four wheels (`Wheel.FL/FR/RL/RR`, origin at the hub), a `Front` marker, paint as UV2 part 1 so the game can repaint it, a JSON with paint and wheel radius | Starting point for all nine fictional brands. Add new `Attach.*` points for upgrades (ram, roof light, armor plates, harpoon) and swap-in damaged panels for dents, a smoking hood and a cracked windshield |
| Characters | Kids built by script or from a supplied rigged model (`meshy_rigged.py`), drawn with `ToonCharacter.shader` and an ink-hull outline | June uses the primary-school kid pipeline; Cal uses the adult build (`kid.py --adult`) or a supplied rigged model. Zombies and gang members reuse the adult body with new outfits |
| Environment kits | Kits for buildings, street, terrain, plants (California fan palm and date palm included) and barriers, each with its own atlas | New Route 66 kits in the same shape: motels, diners, gas stations, neon signs, desert terrain and rock, grain elevators, wrecked cars |
| Comic look | `PostFX.shader` already has a comic halftone filter: cel bands, a 45-degree dot screen, hatching, an ink line from depth and normals, colour plates out of register, paper grain. `ComicLettering.shader` draws sound-effect lettering | The base of the "living comic book" style. New work: characters animated on twos, per-state colour grades, comic-panel freeze frames |
| Performance | Three graphics tiers (Low, Medium, High) and a frame-pacing governor, 60 fps on a mid-range reference phone ([docs/PERFORMANCE.md](https://github.com/tejamanne-alt/kick-off/blob/main/docs/PERFORMANCE.md)) | Same tiers on phones; Mac and Windows always run High |

**What is new for One Last Drive**

- **3D driving.** Kick Off is a side-scroller; One Last Drive needs arcade vehicle physics, a chase camera and road sections that stream in along a long route.
- **Desktop builds.** Mac and Windows targets, with keyboard and gamepad controls alongside touch (steer buttons or tilt) on phones.
- **Combat systems.** Ramming damage, the five-part car damage model, gang AI chases and boss vehicles.
- **Night lighting.** Headlights, neon and starfields, which Kick Off's clear-daylight look never needed.

## Scope and next steps

The fastest way to test the idea is a **vertical slice** of two contrasting levels: one battle and one leisure drive. If those two feel right, the rest of the game is mostly more of the same systems.

**Proposed prototype (a Unity build for one phone and one desktop)**

- Level 3 (Springfield battle): ramming zombies, fuel pickups, one gang chase, repair at a safe stop.
- Level 8 (Under the stars): a calm night drive with June's dialogue and a starfield sky.
- One vehicle switch with a Salvage Check.
- A first pass at the halftone, ink-line, on-twos visual style.

**Open questions**

- [ ] Camera: third-person chase cam (recommended) or a stylized top-down / isometric view, which is cheaper to build?
- [ ] Team size: is this a solo or small-team project?
- [ ] Character names: keep Cal, June, Kessler and Bishop, or rename?
- [ ] Rating: how graphic should zombie impacts be (stylized comic bursts vs. realistic gore)?
- [ ] Should a player be able to fail the escort permanently (June captured), or is every failure a checkpoint restart?
- [ ] Multiple endings tied to Bond, or one ending with small variations?
