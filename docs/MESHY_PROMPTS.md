# Image prompts and Meshy settings

How to make reference images in ChatGPT or Gemini, turn them into 3D models in Meshy, and hand
them back so they replace the scripted models. The designs below match the current game (the
scripted models in `tools/blender/` and the previews in `docs/previews/`), so a Meshy model drops
into the same slot.

```
ChatGPT / Gemini image  ->  Meshy (image to 3D, + rig for people)  ->  share the file
   ->  Blender script fits it to the asset contract  ->  Unity
```

You only do the first three steps. The fitting step is mine (see "What happens after you share").

**Everything is realistic now.** The game renders a realistic world (environment, props, vehicles, people and
the infected) and lays its comic-book filter on top. So every image is cinematic and realistic, never cartoonish:
start with the **look images** in [art/look-sheet.md](art/look-sheet.md) (Gemini:
[art/look-sheet-gemini.md](art/look-sheet-gemini.md)), which set the look, then make each asset from the
four-view sheets below. The older stylised designs in sections 3 to 6 are kept for reference only; the sheets and
the look images supersede them.

**Four-view prompt sheets.** Every design below is also written out as full prompts for its front, left,
right and back views, ready for Meshy's multi-image to 3D: [art/prompt-sheet-3d.md](art/prompt-sheet-3d.md)
for ChatGPT and [art/prompt-sheet-3d-gemini.md](art/prompt-sheet-3d-gemini.md) for Gemini (written by
`tools/prompts/view_prompts.py`; `python tools/prompts/build_page.py` builds a web version with copy
buttons, a checklist and a tool that cuts a 2 by 2 sheet into the four views). They use straight front,
side and back views instead of the 3/4 views below, and keep the images in `art/references/`.

## 1. Image settings

| | ChatGPT | Gemini |
| --- | --- | --- |
| Aspect | Square 1:1 for people and props, landscape 3:2 for vehicles | Same |
| Quality | High | Highest available |
| Background | Plain light grey, or **transparent** if offered (ChatGPT can) | Plain light grey |
| File | Download the full-size PNG, not a screenshot | Same |

Rules for every asset image, so Meshy reads it well and the game's filter can do the comic look:

- **One object, whole, centred**, with space around it. Nothing cropped, no ground, no scenery.
- **Cinematic realism, even light.** Real proportions, anatomy and materials (skin, fabric, leather,
  paint, rust, chrome, wood), never cartoonish or toy-like. Soft, even studio light with no cast
  shadows or strong highlights: lighting baked into the picture ends up baked into the texture and
  fights the game's own lighting. (The look images are the exception: they are lit like film stills.)
- **No black outlines, no halftone dots, no comic effects.** The game's filter adds its own ink lines
  and dots; drawn-on ones would be doubled.
- **No text, logos, badges or licence-plate letters.** Every brand is fictional; lettering on signs
  is added in the game.
- **People in an A-pose**: standing straight, feet a little apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled, neutral face. This is what
  Meshy's auto-rig needs. The game poses them itself.

### Getting several views of the same thing

Meshy builds a better model from 2 to 4 views of the same object (multi-image to 3D). Make the
main view first, then in the **same chat** ask for the others with the follow-up prompts below. If a
view comes back changed (different colours, extra parts), regenerate that view only.

- People: **front** (main), **back**, **left side**.
- Vehicles: **3/4 front** (main), **side**, **rear 3/4** (or **front** + **rear**).
- Props: one 3/4 view is usually enough; add a second for buildings.

Follow-up prompts (paste after the main image):

```
Now show exactly the same character from the back, same A-pose, same scale, same clothes and
colours, same lighting and plain light grey background. Change nothing else.
```
```
Now show exactly the same character from the left side (profile), same A-pose, same scale, same
clothes and colours, same lighting and plain light grey background. Change nothing else.
```
```
Now show exactly the same vehicle from the left side, camera level with the wheel hubs,
orthographic, whole vehicle in frame, same colours, wear and parts, same lighting and plain light
grey background. Change nothing else.
```
```
Now show exactly the same vehicle from the rear three-quarter view (behind and to the right,
slightly above), whole vehicle in frame, same colours, wear and parts, same lighting and plain
light grey background. Change nothing else.
```

## 2. Style primer (paste once at the start of each chat)

Start one chat per group (people, zombies, vehicles, props) and paste this first. If later images
drift (outlines appear, lighting gets dramatic), paste it again.

```
For every image in this chat, follow this style:
A reference image for building a 3D model for a serious, story-driven game set on Route 66 after
a zombie outbreak, in cinematic realism: photorealistic, film-quality detail like a high-end film
or AAA game asset, with true-to-life proportions, anatomy and materials (skin with pores, real
fabric, leather, denim, painted and bare metal, rust, chrome, wood) and real wear and dirt.
Grounded and serious: never cartoonish, cute, chunky, toy-like or stylised. Lit like a clean
studio reference shot: soft, even, neutral light from all around, no cast shadows, no strong
highlights, no reflections, no rim light. No black outlines, no ink lines, no halftone dots (the
game adds its own comic filter on top). One subject only, centred, entirely in frame with margin
on all sides, on a plain solid light grey background with no floor and no props. No text, no
letters, no numbers, no logos, no brand badges, no watermark. Original design, not based on any
existing film, game, real person or real product.
Reply only with the image.
```

## 3. People

*Superseded: use the realistic view prompts in [art/prompt-sheet-3d.md](art/prompt-sheet-3d.md).*
Real-world proportions and anatomy, realistic faces, skin and clothing. Front view, relaxed A-pose, full body.

### Cal "Wheels" Navarro (`cal`, 1.80 m)

```
Full-body front view of Cal Navarro, a 41-year-old former stunt driver, lean and wiry, calm and
watchful with a dry, tired half-smile. Tan skin, short dark hair swept back with grey at the
temples, a five o'clock shadow. Worn brown leather jacket hanging open over a plain white T-shirt,
dark leather belt with a small square chrome buckle, dark indigo jeans, scuffed dark brown leather
work boots, dark brown leather driving gloves. Standing in a relaxed A-pose: feet slightly apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled.
Plain light grey background.
```

### June Okafor (`june`, 1.40 m)

```
Full-body front view of June Okafor, a brave, curious 10-year-old girl with brown skin, rosy
cheeks and a big round puff of dark curly hair held with a yellow hair tie. Bright sunflower-yellow
raincoat cut in an A-line that flares to her knees, with three wooden toggle buttons down the front,
two patch pockets, and the hood bunched behind her neck. Plum-purple leggings, white sneakers with
a red stripe. Hands empty. Standing in a relaxed A-pose: feet slightly apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. Plain light grey background.
```

Her red sketchbook stays a separate scripted prop (`Prop.Sketchbook`), so leave it out of the image.

### Rust Saints rider (`gang_rider`, 1.80 m)

```
Full-body front view of a road-gang biker from a fictional gang called the Rust Saints: a
broad-shouldered man with pale skin, dark stubble on shaved sides and a short spiky rust-orange
mohawk, aviator goggles pushed
up on his forehead, and a rust-orange bandana tied over his nose and mouth. Dark brown leather vest over
a dark grey T-shirt, blue jeans, black boots, a black belt. A riveted steel shoulder pad with three
short blunt spikes on his left shoulder only. Rust-orange paint smears on the vest. Standing in a relaxed
A-pose: feet slightly apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. Plain light grey background.
```

For the back view add: `On the back of the vest, a large rust-orange patch showing two crossed
white wrenches, no lettering.`

### Optional, not in the vertical slice yet

These people are named in the story but aren't modelled. Make them only if you want them on screen.

```
Full-body front view of "Saint Christopher", leader of the Rust Saints road gang: a huge, barrel-
chested man in his fifties with a thick grey beard and a bald head, welding goggles on a strap
round his neck, a long rust-brown leather duster coat over oil-stained mechanic's coveralls, a
heavy tow chain worn across his chest like a sash, big steel-toed boots, thick work gloves. relaxed A-pose,
feet slightly apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. Plain light
grey background.
```
```
Full-body front view of Dr. Amara Kessler, a virologist in her late forties, tired but steady, with
dark skin and short grey-streaked natural hair, round glasses, a rumpled white lab coat over a teal
sweater, grey trousers, sensible black shoes, a radio headset round her neck. relaxed A-pose, feet slightly
apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. Plain light grey background.
```
```
Full-body front view of "Bishop" Varga, a charismatic desert warlord in his forties: tall and lean,
olive skin, a neat black beard, slicked-back hair, a long sand-coloured coat with turquoise
stitching over a black shirt, a bandolier of old radio valves and keys, polished tan boots, a
sun-faded red scarf. relaxed A-pose, feet slightly apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. Plain light grey background.
```

## 4. Zombies

*Superseded: use the realistic view prompts in [art/prompt-sheet-3d.md](art/prompt-sheet-3d.md).*
Grim and realistic, like a serious zombie film, but never gory: no blood, no open wounds, no exposed
bones. They share sallow, mottled grey-green skin and pale clouded eyes with a faint yellow-green
glow, so they read against any state's colours.

### Shambler (`zombie_shambler`, 1.75 m)

```
Full-body front view of a cartoon zombie for a stylized game, not gory: an ordinary adult man with
sickly, desaturated grey-green skin, glowing yellow-green eyes, a slack jaw showing a few blunt
teeth, and messy tufts of dark brown hair. A torn, dirty off-white button shirt with a ragged hem,
greyish-beige trousers, worn brown shoes. Slightly hunched shoulders but standing in a relaxed A-pose: feet
apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. No blood, no
wounds. Plain light grey background.
```

### Runner (`zombie_runner`, 1.75 m)

```
Full-body front view of a fast, lean cartoon zombie for a stylized game, not gory: a wiry young
adult with sickly, desaturated grey-green skin, glowing yellow-green eyes, short dark hair and a
wide-open mouth. A torn pale cream tank top with a ragged hem, faded grey-blue running shorts, bare
shins, worn white sneakers. Athletic build. Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. No blood, no wounds. Plain light grey
background.
```

### Bloater (`zombie_bloater`, 1.75 m)

```
Full-body front view of a comical "bloater" cartoon zombie for a stylized game, not gory: a short
figure with a hugely swollen, perfectly round belly and back, like an overinflated balloon, covered
with a dozen glowing lime-green bubbles on the skin. Sickly, desaturated grey-green skin, a small
bald head with glowing yellow-green eyes, thin arms, short sturdy legs, bare feet. Dirty beige rags
tied round the waist with a jagged hem. Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. No blood, no wounds. Plain light grey
background.
```

### Brute (`zombie_brute`, 2.60 m)

```
Full-body front view of a hulking "brute" cartoon zombie for a stylized game, not gory: a giant,
far taller and wider than a normal man, with enormous shoulders and bulging neck muscles, huge
forearms and fists, a small head with a heavy brow ridge and glowing yellow-green eyes. Sickly,
desaturated grey-green skin. Faded blue-grey work overalls with chrome buttons on the bib, a torn
cream work shirt with a ragged hem, heavy brown work boots. Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled about 40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the fingers gently curled. No blood, no wounds. Plain
light grey background.
```

### Runner, a young woman (`zombie_student`, 1.65 m)

```
Full-body front view of a realistic infected young woman for a serious game, not gory: a slim
woman of about 19 with sickly, desaturated grey-green skin, pale clouded eyes with a faint
yellow-green glow, and long dark brown hair in a loose ponytail coming undone, her mouth half open.
An oversized faded maroon hoodie with no print, hood down, torn at one cuff and the hem; a small
faded dark-green backpack on both shoulders; ripped light-blue jeans; worn grey canvas sneakers.
Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled about 40 degrees down and
away from the body, elbows slightly bent, hands relaxed, palms turned in towards the thighs, the
fingers gently curled. No blood, no wounds, no text. Plain light grey background.
```

### Shambler, a woman (`zombie_waitress`, 1.68 m)

```
Full-body front view of a realistic infected woman for a serious game, not gory: a roadside-diner
waitress of about 45 with sickly, desaturated grey-green skin, pale clouded eyes with a faint
yellow-green glow, greying auburn hair in a loose bun, a slack mouth and slightly hunched
shoulders. A faded mint-green waitress dress with short sleeves, a white collar and white buttons,
a grubby white apron with a front pocket, a blank name badge, beige tights laddered at both knees,
worn white work shoes. Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled about
40 degrees down and away from the body, elbows slightly bent, hands relaxed, palms turned in towards
the thighs, the fingers gently curled. No blood, no wounds, no text. Plain light grey background.
```

### Shambler, the gas station attendant (`zombie_attendant`, 1.75 m)

Delivered from Meshy (with walk, slow walk, run, thrown and scream; his hit and fall are the shambler's).

```
Full-body front view of a realistic infected man for a serious game, not gory: a roadside gas
station attendant of about 40 with sickly, desaturated grey-green skin, pale clouded eyes with a
faint yellow-green glow and short dark hair under a faded red work cap. A red short-sleeved work
shirt with a white chest stripe and a blank name patch, torn at the hem and half untucked, faded
jeans worn through at one knee, a plain belt, scuffed work boots; a fuel-pump nozzle with a short
torn hose in his right hand. Standing in a relaxed A-pose: feet apart, arms hanging loosely, angled
about 40 degrees down and away from the body, elbows slightly bent. No blood, no wounds, no text.
Plain light grey background.
```

## 5. Vehicles

**Vehicles are now realistic.** Make vehicles and upgrades as realistic, film-quality models with true-to-life proportions and materials (the game adds its comic-book shading on top), using the four-view sheets in [art/prompt-sheet-3d.md](art/prompt-sheet-3d.md) or the web page; they supersede the stylised vehicle prompts below, which are kept for reference. People, zombies and props stay stylised.

Every brand is fictional, so describe shapes, never real makes or models. Main view for all:

`3/4 front view from the front-left, camera slightly above, whole vehicle in frame.`

Every vehicle prompt ends with the same line, already included below: no driver, empty dark-tinted
windows, round separate wheels, no lettering or badges.

### Hoshi Kite (`hoshi_kite`, a compact found on the road, 4.7 m long)

The owner will supply this model (3 Dec 2026); see [MODELS_NEEDED.md](MODELS_NEEDED.md).

```
3/4 front view from the front-left, camera slightly above, of an original compact four-door sedan
in the style of a 1990s Japanese economy car: rounded wedge body, short sloping hood, small
rectangular headlights, a short trunk. Sun-faded burgundy paint, bleached almost pink on the roof
and hood and deeper burgundy down the sides. Survivor modifications, armoured by hand: a welded
steel tube push bar across the nose, a riveted steel plate bolted on the hood, wire-mesh cages over
the headlights, the front-left fender replaced with a matte grey primer panel, rust around the
wheel arches and sills, riveted steel strips along both sills, bolted steel guards over the rear
wheel arches, welded steel mesh grilles over the glass on all four sides (windscreen, side windows and rear window), a
roof rack with a red jerry can and a strapped olive tarp roll, a small lip spoiler, a dented
exhaust, plain steel wheels. A blank, sun-bleached licence plate. No driver, empty dark-tinted
windows, four round separate wheels, no lettering, no logos, no badges. Plain light grey background.
```

### Vance Stallion GT (`vance_stallion_gt`, Cal's car, muscle coupe)

The design is the car's four-view sheet (`art/references/vance_stallion_gt_views.png`), and [tools/prompts/stallion.py](../tools/prompts/stallion.py) describes it part for part: the one list every prompt that shows the car uses, so it is the same car, detail for detail, in every image. Attach the sheet when you make any image of the car.

```
3/4 front view from the front-left, camera slightly above, of an original American fastback muscle
coupe of about 1968, from a fictional make: two long doors, a long flat hood, a fastback roof
sloping in one smooth line down to a short rear deck, a long triangular rear side window behind
each door, a shallow scallop pressed into each rear quarter panel ending in a vertical edge just
ahead of the rear wheel, and a gentle crease along the top of each front fender. It is about 4.7 m
long including its bull bar, 1.85 m wide (2.05 m across the mirrors) and 1.35 m tall, on a 2.75 m
wheelbase. Seen side-on, the wheel centres are just under four tyre-heights apart, there is about
one and a quarter tyre-heights of car ahead of the front wheel's centre (to the front of the bull
bar) and about one and a half behind the rear wheel's centre, the roof is two tyre-heights above
the road, and the whole car is about six and a half tyre-heights long: a long, low car, never
stretched and never stubby. Deep cherry-red paint, sun-faded to a matte, chalky finish on the roof,
hood and tops of the fenders and deeper red down the sides, covered all over in fine scratches,
swirls and small chips showing grey primer. Rust: a ragged band of orange-brown rust along the
bottom of both doors and the sills, rust flaking round the edges of all four wheel arches, and rust
on the lower front and rear panels under the bumpers. A thin film of road dust over everything,
heavier low down. No stripes, decals, badges, emblems or lettering anywhere. Cal has armoured it by
hand, all in dull dark-grey steel with an orange-brown rust bloom, showing weld beads, bolt heads
and scrapes. Its parts, exactly: 1) a black steel tube bull bar: one tube running across just above
the grille, its ends curving down round the grille's outer corners to the bumper, so it frames the
whole grille, and two upright tubes from that top tube straight down past the bumper to below the
front panel, each standing between the two headlights of one pair; 2) four round headlights in
chrome rings, two on each side of the grille, all four behind one welded steel guard of small
square mesh that fills the whole grille; 3) a full-width chrome front bumper, pitted and slightly
dented; under it, a rusty front panel with a blank, sun-bleached licence plate in the middle and
one small rectangular amber parking lamp at each end; 4) on the hood, one low raised scoop at its
back, just ahead of the windscreen, with two rectangular openings side by side at its front; and
two flat steel straps with round rivet heads all along them, running front to back over the hood
and down over its front edge, each set in from the hood's edge by about a quarter of a metre, one
on each side of the scoop; 5) six window grilles, each a square grid of flat dark steel bars
(squares about 10 cm, a bar crossing every face behind it) welded at every crossing and set in a
frame of flat steel strip with round rivet heads every hand's width all round, fitted inside its
window frame a hand's width in front of the closed glass: one over the whole windscreen, with the
two wiper arms below it (the same square grid, never slats or louvres), one over each door window
(its front edge slanted along the windscreen pillar), one over each long triangular rear side
window, and one over the whole fastback rear window; 6) on each door, a chrome pull handle near its
rear edge with a small round chrome key lock below it, and a chrome side mirror with a rounded
rectangular head on a short stalk at the door's front top corner, below the window; 7) on each
side, a small amber marker lamp low on the front fender just behind the bumper, and a small red
marker lamp near the tail; 8) a bare roof: smooth sun-faded red paint with nothing on it, no roof
rack, rails, bars, luggage or cans. Everything Cal carries is stowed in the closed trunk, out of
sight; 9) at the back, a small ducktail lip across the top of the short trunk lid with a small
trunk lock in its middle; two wide rectangular red tail lights in chrome surrounds, one at each
side, in a black panel that runs the full width between them; a full-width chrome rear bumper with
a few bolt heads; under it, a rusty rear panel with a blank, sun-bleached licence plate in the
middle; and two round chrome exhaust tips below, one near each outer end; 10) four plain black
steel wheels, each with a small domed chrome centre cap and five wheel nuts, on wide black tyres
with a deep tread, worn and dusty. Nothing else is on it: no roof rack and nothing on the roof, no
cans, bags or luggage anywhere outside the car, no spikes, no extra lights, no spare tyre, no extra
plates, panels or side armour, no stripes, no badges and no writing. No driver, empty seats behind
the glass, four round separate wheels. Plain light grey background.
```

### Dominion Brigand (`dominion_brigand`, a 1970-style muscle coupe, a find)

```
3/4 front view from the front-left, camera slightly above, of an original 1970-style American
muscle coupe: a wide, low two-door hardtop, a long flat hood with a raised rectangular scoop, a
full-width recessed black grille with one round headlight in each outer end, slim chrome bumpers, a
long straight beltline with a gentle kick-up over the rear wheel, a short flat trunk, wide tyres on
black steel wheels with chrome trim rings. Deep plum-purple paint with a single black stripe
wrapping round the tail, sun-faded and dusty, the chrome pitted. No driver, empty dark-tinted
windows, four round separate wheels, no lettering, no logos, no badges. Plain light grey
background.
```

### Meridian Kestrel (`meridian_kestrel`, a 1969-style pony coupe, a find)

```
3/4 front view from the front-left, camera slightly above, of an original 1969-style American pony
coupe: a long hood with a raised cowl bulge at its back edge, a short rear deck with a small
spoiler lip, a deep-set full-width black mesh grille with round headlights flush at its outer ends,
a slim chrome bumper, wide rear haunches, a sharp crease running back from the front wheel, five-
slot steel wheels. Bright orange paint with two black stripes over the hood and trunk, dusty and
stone-chipped. No fake side vents. No driver, empty dark-tinted windows, four round separate
wheels, no lettering, no logos, no badges. Plain light grey background.
```

### Stratos R9 (`stratos_r9`, the supercar, a rare find)

```
3/4 front view from the front-left, camera slightly above, of an original modern mid-engine V12
supercar: very low and very wide, a sharp angular wedge body, a short nose with slim horizontal
light blades, a steeply raked windscreen, scissor doors closed, huge angular air intakes in the
flanks behind the doors, a glass engine cover, a flat rear wing in its slot, large multi-spoke
forged wheels with low tyres. Bright yellow paint with a black lower body and black roof, dusty but
whole. No Y-shaped lights, no hexagon patterns. No driver, empty dark-tinted windows, four round
separate wheels, no lettering, no logos, no badges. Plain light grey background.
```

### Vance Thoroughbred (`vance_thoroughbred`, the last car, into Santa Monica)

```
3/4 front view from the front-left, camera slightly above, of an original 1969-style American
fastback pony car: a long hood with a wide flat black scoop, a steep fastback roof with black
slatted louvres over the rear window, a short deck with a small black rear wing, a black chin
spoiler, a deep black mesh grille with two round headlights at its outer edges and two round
driving lamps inside it, a sculpted indent ahead of each rear wheel, a bold black stripe along each
flank at door-handle height, wide tyres and five-spoke wheels. Bright metallic-blue paint under a
fine layer of desert dust. One wide tail light each side, not three vertical lamps. No driver,
empty dark-tinted windows, four round separate wheels, no lettering, no logos, no badges. Plain
light grey background.
```

### Ridgeback Outlaw 4x4 (`ridgeback_outlaw`, pickup)

```
3/4 front view from the front-left, camera slightly above, of an original lifted off-road pickup
truck: boxy two-door cab, high suspension, big knobby off-road tyres, a black steel front bumper
with a winch, a roll bar behind the cab with two round lights, an open bed holding two jerry cans.
Faded olive-drab paint with mud splashes along the bottom. No driver, empty dark-tinted windows,
four round separate wheels, no lettering, no logos, no badges. Plain light grey background.
```

### Bulwark M7 (`bulwark_m7`, armoured truck)

The owner will supply this model (3 Dec 2026); see [MODELS_NEEDED.md](MODELS_NEEDED.md).

```
3/4 front view from the front-left, camera slightly above, of an original armoured security truck:
a tall, boxy, slab-sided armoured body, narrow slit windows, riveted steel plates, a heavy wedge
ram bumper on the front, a roof hatch, run-flat tyres on four big steel wheels. Slate blue-grey
paint, scuffed edges. No driver, empty dark-tinted windows, four round separate wheels, no
lettering, no logos, no badges. Plain light grey background.
```

### Coronet Skyliner (`coronet_skyliner`, a sky-blue 1949 convertible, roof down)

```
3/4 front view from the front-left, camera slightly above, of an original late-1940s American
luxury convertible with the canvas top folded down under a sky-blue boot: a long, rounded body with
the front fenders flowing back into the doors, a tall chrome grille of fine vertical bars, round
headlights in the fronts of the fenders, a long chrome spear sweeping down each side, chrome
bumpers with bullet-shaped guards, fender skirts over the rear wheels, wide whitewall tyres with
chrome hubcaps, a thin chrome-framed windscreen. Sky-blue paint, ivory leather bench seats and a
cream steering wheel inside. Weathered but cared for. No round vents or portholes on the fenders,
no tail fins. No people, four round separate wheels, no lettering, no
logos, no badges. Plain light grey background.
```

The folding roof is added by script, so the image shows the car open.

### Volta Arc (`volta_arc`, electric car)

```
3/4 front view from the front-left, camera slightly above, of an original small electric hatchback
from the near future but believable: smooth rounded body, a closed grille-less nose, a thin
full-width light bar across the front, flush door handles, smooth aero wheel covers. Pearl-white
paint with a pale grey lower trim, a dusty road film along the bottom. No driver, empty dark-tinted
windows, four round separate wheels, no lettering, no logos, no badges. Plain light grey
background.
```

### Pioneer Wanderer RV (`pioneer_wanderer`, motorhome)

```
3/4 front view from the front-left, camera slightly above, of an original 1970s American motorhome:
boxy cream body with a rounded over-cab bunk, retro brown, orange and gold stripes along the
sides, a side entry door, a rolled-up awning, a ladder to a roof rack, small round headlights,
chrome bumpers. Faded and dusty. No driver, empty dark-tinted windows, four round separate wheels,
no lettering, no logos, no badges. Plain light grey background.
```

### Halvorsen Titan 18 (`halvorsen_titan18`, semi tractor) and trailer

```
3/4 front view from the front-left, camera slightly above, of an original American long-nose semi
truck tractor with no trailer: a long hood, a big chrome grille, tall twin chrome exhaust stacks, a
sleeper cab, round chrome fuel tanks under the doors, a fifth-wheel hitch on the back. Deep navy
blue paint with a thin cream pinstripe. One steering axle at the front and two drive axles at the
back. No driver, empty dark-tinted windows, round separate wheels, no lettering, no logos, no
badges. Plain light grey background.
```
```
3/4 front view from the front-left, camera slightly above, of an original 53-foot box semi trailer
on its own, with no truck: a tall plain white box with navy blue lower trim and corner posts, two
rear axles, folded landing gear legs at the front, swing doors at the back. Slightly dusty. Round
separate wheels, no lettering, no logos. Plain light grey background.
```

### Rust Saints Raider (`rust_saints_raider`, gang car)

```
3/4 front view from the front-left, camera slightly above, of an original 1970s American sedan
rebuilt as a road-gang raider car: rust-orange paint patched with grey primer, welded scrap steel
plates on the doors, a steel cage over the side windows, short blunt spikes on the roof edge and a
roof rack piled with tyres and junk, a side exhaust pipe, a cow-catcher style ram on the front.
A painted crossed-wrenches symbol on the trunk lid (no lettering). Rusty and dented but not
burnt. No driver, empty dark-tinted windows, four round separate wheels, no lettering, no logos.
Plain light grey background.
```

### Rust Saints Tow Rig (`rust_saints_towrig`, the Level 3 boss)

```
3/4 front view from the front-left, camera slightly above, of an original 1950s heavy tow truck
rebuilt as a road-gang war rig: rust-brown paint, a rounded cab with steel armour plates welded over
the side windows with narrow slits, short spikes on the roof and a roof light bar, tall exhaust
stacks, big front fenders, a heavy plough-ram on the front. Behind the cab, a wrecker body with
tool boxes and a swinging crane boom with yellow and black hazard stripes, a steel cable and a
heavy hook. Two large cylindrical yellow fuel tanks exposed on each side of the chassis, and a big
winch drum on the rear. Crossed wrenches painted on the door armour (no lettering). Four big round
separate wheels at the corners. No driver, no lettering, no logos. Plain light grey background.
```

### Rust Saints chopper (`rust_saints_bike`)

```
Side view from the left, camera level with the hubs, of an original custom chopper motorcycle for
a road gang: a long raked front fork, tall ape-hanger handlebars, a V-twin engine with chrome
exhaust pipes along the right side, a teardrop fuel tank in rust orange, a low seat with a sissy
bar flying a small blank rust-orange pennant, a fat rear tyre, crash bar at the front. No rider,
two round separate wheels, no lettering, no logos. Plain light grey background.
```

### Burnt-out sedan (`wreck_sedan`, roadside wreck)

```
3/4 front view from the front-left, camera slightly above, of an abandoned burnt-out family sedan
by a highway: scorched black, brown and rust-orange paint, the roof slightly crushed, all windows
gone, bare dark wheel rims without tyres, sagging on its suspension, dented panels. No fire, no
smoke, no people, no lettering. Plain light grey background.
```

### Rusted van (`wreck_van`, roadside wreck) and abandoned taxi (`wreck_taxi`)

Both delivered from Meshy, like the burnt-out sedan itself, a rusting 1960s compact (`wreck_compact`) and a
graffiti-tagged 1940s sedan (`wreck_vintage`); the level kit strews all five along the road.

```
3/4 front view from the front-left, camera slightly above, of an abandoned 1960s-style passenger
van left to rust by a highway: a boxy body with a rounded flat nose and round headlamps, a split
windscreen with its glass gone, empty side windows, faded pale-blue paint under a cream roof, rust
in patches and along every seam, sagging on rusty rims. No fire, no smoke, no people, no lettering.
Plain light grey background.
```

```
3/4 front view from the front-left, camera slightly above, of an abandoned 1980s full-size taxi
sedan on the roadside: a long square-cut body in faded yellow with a dark stripe along the doors, a
rust-brown bonnet and boot lid, a box-shaped roof light, dull chrome bumpers and grille, grimy but
whole windows, flat dusty tyres. No people, no lettering. Plain light grey background.
```

## 6. Props and buildings

Keep these **scripted** (they're simple geometry, thin, or need exact sizes; Meshy won't do them
better): `fence_segment`, `jersey_barrier`, `street_light`, `telephone_pole`, `route66_shield`,
`oil_slick_decal`, `caltrops`, `radio_tower`, `corn_patch`, and all the upgrades except the four
listed below.

For the rest, use this template, filling in the subject line from the table. Rows marked "delivered from Meshy" are
in the game from your models and describe them as delivered; the four-view sheets in
[art/prompt-sheet-3d.md](art/prompt-sheet-3d.md) mark every asset the same way.

```
3/4 view from the front-left, camera slightly above, of <SUBJECT>. Whole object in frame, plain
light grey background, no ground, no people, no lettering, no logos.
```

| Model | Size (w x h x d, m) | Subject |
| --- | --- | --- |
| `roadside_giant` | 4.4 x 9 x 2.2 | delivered from Meshy: an original roadside fibreglass statue of a cheerful mechanic: a cap, a huge grin, blue denim bib overalls over a cream short-sleeved shirt, holding a giant wrench across his waist with both hands, standing on a short concrete plinth, sun-faded paint |
| `diner` | 16.7 x 5.8 x 14.2 | delivered from Meshy: a long 1950s chrome roadside diner: rounded ends, stainless-steel and red horizontal bands, big windows all round, a glass entrance vestibule with steps and handrails, a rounded stainless roof with a raised red panel and mushroom vents, a cream kitchen block at the back |
| `diner_sign` | 4 x 7 x 0.5 | a tall roadside diner sign on two poles: a round board ringed with light bulbs over a smaller rectangular panel, red, cream and teal, the panels blank |
| `motel_block` | 24.9 x 4.7 x 6.4 | delivered from Meshy: a one-storey 1950s roadside motel wing: eight teal doors with curtained windows and lamps, a long flat canopy on thin teal posts, a concrete walkway, cream walls over a coral-pink base band, turbine vents and an AC box on the roof |
| `motel_sign` | 3 x 8.4 x 0.6 | a tall vertical neon motel sign on two poles: a long upright board with a coloured border and an arrow at the top, the board blank |
| `gas_station` | 12.5 x 4.7 x 5.9 | delivered from Meshy: a small 1950s roadside gas station: a boxy cream building with a red band, a door, a window and a garage bay, a turbine vent and AC box on the roof, a flat red-and-white canopy over a pump island with two vintage pumps |
| `gas_pump` | 0.85 x 1.8 x 0.55 | a single vintage 1950s gas pump with a rounded top, a round glass globe, a hose and nozzle on the side, faded red and cream paint, the dial face blank |
| `garage` | 11.8 x 6.6 x 6 | delivered from Meshy: a small-town brick repair garage: one long brick workshop under a rusty corrugated pitched roof, a chimney and a turbine vent, a roll-up door with small windows, a door and a multi-pane window under gooseneck lamps, drums and a tyre by the walls |
| `farmhouse` | 10 x 7.5 x 8 | a two-storey Midwestern farmhouse: white clapboard siding, a covered front porch, a steep grey roof, a brick chimney |
| `barn` | 13 x 9 x 17 | a big red Midwestern barn with a gambrel roof, white trim, large double doors and a hayloft door |
| `grain_elevator` | 14.2 x 24.2 x 5.3 | delivered from Meshy: a tall concrete grain elevator: three round silos side by side, a corrugated head house with a railed deck and stair, a loading door, a hopper bin on legs beside it, weathered grey |
| `water_tower` | 7.7 x 17.5 x 7.6 | delivered from Meshy: a small-town water tower: a riveted round tank with a cone roof on four splayed steel legs with cross-bracing, a catwalk and a ladder, pale blue paint with rust, the tank blank |
| `windmill` | 3 x 9.5 x 3.4 | delivered from Meshy: a classic American farm windmill: a lattice steel tower, a many-bladed metal fan wheel and a tail vane on top, weathered galvanised steel |
| `billboard` | 10 x 7 x 0.5 | a weathered roadside billboard on wooden posts with a catwalk: the face painted with a faded seaside sunset (a sea band and a big sun), no words |
| `overlook_sign` | 1.5 x 2 x 0.15 | a wooden scenic-overlook sign on two posts: a routed brown board with a pale border, blank |
| `roadblock_junk` | 8 x 2 x 1.8 | a makeshift road barricade: two tilted concrete barriers, rusty oil drums, stacked tyres and crossed wooden planks |
| `tire_pile` | 1.5 x 1 x 1.4 | a loose pile of six old car tyres |
| `oil_drum` | 0.6 x 0.9 x 0.6 | a dented, rusty 55-gallon steel oil drum, faded blue |
| `pickup_fuel_can` | 0.37 x 0.5 x 0.17 | delivered from Meshy: a red steel jerry can, slightly scuffed |
| `pickup_part_battery` | 0.33 x 0.28 x 0.18 | delivered from Meshy: a chunky car battery: black case, red and black terminals, a carry handle |
| `pickup_scrap` | 0.9 x 0.4 x 0.7 | a small heap of salvage scrap: bent steel plates, a gear, a spring, bolts and a short pipe |
| `tree_cottonwood` | 6.5 x 9.4 x 6 | a big Midwestern cottonwood tree: a thick grey trunk and a broad, rounded canopy of chunky leaf clumps |
| `tree_dead` | 3 x 6 x 2.8 | a dead, leafless desert tree with twisted grey branches |
| `bush` | 1.7 x 1 x 1.3 | a round, scrubby roadside bush with chunky leaf clumps, dusty green |
| `rock_large` | 4.2 x 2.9 x 4 | a big faceted red-sandstone boulder |
| `rock_small` | 1.5 x 0.9 x 1.3 | a small faceted red-sandstone rock |

Upgrades worth trying in Meshy (the rest stay scripted). Show them on their own, not on a car:

| Model | Subject |
| --- | --- |
| `plow_blade` | a welded steel snow-plough blade for the front of a car, curved, with bolted brackets and scraped paint |
| `spiked_bumper` | a heavy welded steel front bumper bar studded with short blunt cone spikes |
| `roof_spotlight` | a big round roof-mounted spotlight on a swivel bracket, black housing, chrome rim |
| `harpoon_launcher` | a roof-mounted harpoon launcher made from scrap: a steel tube on a swivel mount, a barbed harpoon tip, a cable reel |

Wheel spin, the windmill's fan and the boss tow rig's hook move in the game, so I split those parts
off after import; no need to ask for them separately.

## 7. Meshy settings

Meshy renames options between versions. These follow its documentation as of late 2026; if a
name on your screen differs, pick the closest one.

| Setting | People and zombies | Vehicles | Props, buildings, upgrades |
| --- | --- | --- | --- |
| Mode | Multi-image to 3D (front, back, side), or Image to 3D with the front view | Multi-image to 3D (3/4 front, side, rear 3/4) | Image to 3D |
| AI model | **Smart Topology** (`meshy-t2`) if offered, else the newest model (Meshy 7.1 or later; the old Low Poly model retires) | Same | Same |
| Target polycount | 6,000 | 8,000 (boss tow rig and semi 12,000) | 1,500 (buildings 3,000, small pickups 500) |
| Topology | Triangle | Triangle | Triangle |
| Pose | **A-pose** | Off | Off |
| Symmetry | Auto (newer versions ignore it) | Auto | Auto |
| Texture | On | On | On |
| PBR maps | Off (the game only uses the base colour) | Off | Off |
| Texture resolution | 2048 | 2048 | 1024 |
| Remesh | Not needed with Smart Topology; otherwise remesh to the polycount above, triangles | Same | Same |

Check each result in Meshy's viewer before you export: all four wheels round and separate from the
body, no holes, no extra limbs or fingers fused together, the back side not mirrored from the
front. Regenerate if not; it usually takes one or two tries.

### Rigging people and zombies

In Meshy: **Animate**, select the model, **Rig**, character type **Humanoid**, place the joint
markers (chin, wrists, elbows, knees, groin), confirm. Height: Cal 1.80, June 1.40, rider 1.80,
shambler and runner 1.75, bloater 1.75, brute 2.60 metres. No animations are needed: the game
poses the characters itself.

The rig lets me cut each character cleanly into the game's puppet parts (torso, head, arms, legs)
along the bones.

### Export

| | Format | Options |
| --- | --- | --- |
| Rigged people and zombies | **FBX** | Skeleton template: Mixamo (the default), textures embedded or alongside |
| Everything else | **GLB** | Textures embedded (base colour) |

If Meshy offers "origin at the bottom" or "pivot at base", turn it on; if not, I fix it.

## 8. How to share them back

Name each file after its model, the names in backticks above (for example `hoshi_kite.glb`,
`june.fbx`). Send the Meshy export **and** the images you made it from, either:

- attached in this chat, or
- committed to the repo: the model under `art/meshy/<kit>/` (`characters`, `cars`, `route66`,
  `upgrades`) and the images under `art/references/`, on any branch. Not under `Assets/`, so Unity
  doesn't import the raw files.

Start with one of each (Cal or June, one zombie, the Vance Stallion GT, Cal's car) so we can check the whole path in
the game before you make the rest.

## 9. What happens after you share

I'll write a Blender import script when the first files arrive. It fits each Meshy model to
`docs/ASSET_CONTRACT.md`:

- **Scale, facing and origin**: scaled to the size in its manifest (the Stallion stays 4.95 m long),
  turned to face -Y, origin on the ground.
- **Material**: one `OLD_Shared` material. Meshy's colour texture is used as the model's own
  texture in the comic shader, and parts are tagged for the shader by colour (car paint, glass,
  lamps, skin, clothes), so zombies still get their green tint and cars can still be repainted.
- **Polycount**: reduced to the budget if needed (hero cars 2k to 8k triangles, props up to 3k).
- **Cars**: wheels cut out and replaced with the game's wheels (so they spin and share one tyre
  look), the `Attach.*` points placed for upgrades and seats, and the damaged hood, doors, bumper and
  cracked windshield made from the clean ones.
- **People**: cut into `Torso`, `Head`, `Arm.L/R`, `Leg.L/R` along the rig, re-posed to arms down,
  joint origins set, June's sketchbook re-attached.
- **Checks**: the same export check as the scripted models (`verify_exports.py`) and a preview
  render next to the scripted version, so you can pick which one ships. The scripted models stay
  as the fallback.
