# One Last Drive — look images for Gemini

Cinematic, realistic Route 66 scenes, made first. They are the reference for every asset prompt (the view sheets in [prompt-sheet-3d.md](prompt-sheet-3d.md)) and for the game's own lighting: the game renders a realistic world and lays its comic-book filter on top. The last one (L11) shows that filter's target on the key art. The same prompts for the other tool are in [look-sheet.md](look-sheet.md) (ChatGPT).

## How to use it

1. Make **L1** first, in a new chat, attaching nothing. Regenerate it until it is the game you want to see: it sets the look for everything after it.
2. Stay in that chat for the rest and attach what each one lists (L1, and L3 for the scenes with Cal and June).
3. Save each image with the file name shown, in `art/references/look/` (or upload them in the chat).
4. When you're happy with them, I point every asset prompt at them (L1 for the look, L3 for the heroes, L8 for the infected, L9 for the Rust Saints, L10 for the props) and tune the game's realistic lighting and comic filter to match L1 and L11.

If the shape comes out wrong, reply: *Make this same image in a 16:9 landscape shape.*

Regenerate an image when words other than the allowed signs appear, when a car looks like a real make, or when anything is gory.

### L1 · Key art

**Start here** · Save as `L1_key_art.png` · 16:9 landscape · Upload: nothing  
Used for: Sets the look every other image and every asset matches: realism, materials, light and grade, and the designs of the car and the two heroes.

```text
Create a 16:9 landscape image.

Key art for the game. A low, wide shot from the roadside at golden hour: their car, the Hoshi Kite, a sun-faded burgundy compact four-door sedan in the style of a 1990s Japanese economy car (an original design), armoured by hand with a welded steel push bar, a riveted plate bolted on the hood, wire-mesh cages over the headlights, a matte grey primer front-left fender, welded mesh over the rear windows, rust round the wheel arches, and a roof rack with a red jerry can and a strapped olive tarp roll, speeds toward us along a cracked two-lane Route 66 through tall late-summer Illinois cornfields, kicking up dust. Through the windscreen we see Cal, the driver, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, stubble and a quiet, watchful face, in a worn brown leather jacket over a white T-shirt, dark jeans, scuffed work boots and dark leather driving gloves, both hands on the wheel, eyes on the road; and beside him June, a brave, curious ten-year-old girl with brown skin and a big puff of dark curly hair held with a yellow hair tie, in a sunflower-yellow raincoat to her knees with wooden toggle buttons, plum-purple leggings and white sneakers with a red stripe, her face turned to the window, a red sketchbook on her lap. In the corn on both sides, dark shapes of the infected stumble toward the road, half hidden by the stalks. A faded Route 66 shield sign on a leaning post, telephone poles marching to the horizon, a grain elevator in the hazy distance, and the low sun flaring through the dust.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L2 · Colour script

Save as `L2_colour_script.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The light and grade for each state along the route: one lighting and grade setup per chapter in the game.

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

A colour script for the whole journey: nine small film frames in a 3 by 3 grid, read left to right and top to bottom, separated by thin dark gutters, each a wide shot of the same burgundy car small on the road. 1: leaving Chicago at dawn, an empty overpass and smoke on the skyline. 2: Illinois cornfields in a golden afternoon. 3: a Missouri river bridge in grey rain. 4: Oklahoma plains under storm-green clouds. 5: Oklahoma at night under the Milky Way. 6: the Texas panhandle at hot, white-gold noon. 7: New Mexico turquoise and adobe at dusk. 8: Arizona desert in pink and violet at sunset. 9: the Santa Monica pier at sunrise, orange fading to ocean blue. Each frame is about light and colour, with a simple composition.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L3 · The heroes and their car

**Start here** · Save as `L3_cast.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The faces, build and costumes for Cal and June, and the car, for their view sheets and Meshy models.

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

A full-length portrait of the two heroes standing by their car at the side of Route 66 in late-afternoon light, seen from the front at their own height: Cal, the driver, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, stubble and a quiet, watchful face, in a worn brown leather jacket over a white T-shirt, dark jeans, scuffed work boots and dark leather driving gloves, leaning against the front fender with his arms folded; and June, a brave, curious ten-year-old girl with brown skin and a big puff of dark curly hair held with a yellow hair tie, in a sunflower-yellow raincoat to her knees with wooden toggle buttons, plum-purple leggings and white sneakers with a red stripe, standing beside him holding her red sketchbook against her chest. Behind them, their car, the Hoshi Kite, a sun-faded burgundy compact four-door sedan in the style of a 1990s Japanese economy car (an original design), armoured by hand with a welded steel push bar, a riveted plate bolted on the hood, wire-mesh cages over the headlights, a matte grey primer front-left fender, welded mesh over the rear windows, rust round the wheel arches, and a roof rack with a red jerry can and a strapped olive tarp roll, seen from its front three-quarter, and beyond it an empty prairie and a far-off water tower. Both faces calm and clearly visible, natural and unposed, like a production still.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L4 · Springfield: the battle

Save as `L4_springfield_battle.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The action look for Level 3: speed, dust, the infected and the Rust Saints in daylight.

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes; and the heroes and their car, for Cal's and June's faces, build and clothes. Match them closely.

Afternoon on the outskirts of Springfield, Illinois. Their car, the Hoshi Kite, a sun-faded burgundy compact four-door sedan in the style of a 1990s Japanese economy car (an original design), armoured by hand with a welded steel push bar, a riveted plate bolted on the hood, wire-mesh cages over the headlights, a matte grey primer front-left fender, welded mesh over the rear windows, rust round the wheel arches, and a roof rack with a red jerry can and a strapped olive tarp roll, smashes through a crowd of the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes clouded pale with a faint yellow-green glow, in torn, filthy clothes in the forecourt of a dead truck stop, bodies tumbling aside off the push bar, dust and debris in the air. Close behind, the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, rust-orange bandanas over their faces, goggles, spiked shoulder pads, riding choppers and driving rusted 1970s sedans welded into raider cars with window cages and roof spikes: a raider car and two choppers chase it, the riders leaning low. A tall MOTEL sign and a roadblock of tyres and barrels in the background. A dynamic low angle from just ahead of the car, with a touch of motion blur on the wheels and the road.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L5 · The Tow-Rig

Save as `L5_the_tow_rig.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The boss: its scale, menace and weak points (the side fuel tanks and the rear winch).

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

On an empty two-lane highway under a dust-hazed sky, the Tow-Rig, the gang's war rig, a 1950s heavy tow truck in rust-brown, steel plates welded over the side windows leaving narrow slits, spikes and a light bar on the roof, tall exhaust stacks, a heavy plough-ram on the front, a crane boom with yellow and black hazard stripes and a swinging hook, and a yellow fuel tank exposed on each side, roars up right behind the small burgundy car, its crane hook swinging toward it. A very low angle from the road surface between the two vehicles, the war rig towering over the frame, its yellow side tanks and the winch drum on its back clearly visible, grit and sparks kicking off the plough-ram.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L6 · Mother Road Garage

Save as `L6_mother_road_garage.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The safe stop: repairs, upgrades and the salvage lot, warm light against blue dusk.

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes; and the heroes and their car, for Cal's and June's faces, build and clothes. Match them closely.

A safe stop at dusk: a small-town brick garage with a hand-painted GARAGE sign and one flickering neon tube, its roll-up door open and warm work lights inside. The burgundy car sits on jack stands with its hood up; Cal works under it with a trouble light, and June sits on a crate nearby, sketching. Scrap piles, stacked tyres, tool chests, and outside a small salvage lot with an abandoned seafoam-mint 1950s convertible and a lifted olive pickup. A deep blue dusk sky over the prairie.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L7 · Under the stars

Save as `L7_under_the_stars.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The leisure drive at night in Level 8: the stars, the open convertible, the quiet between the two of them.

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes; and the heroes and their car, for Cal's and June's faces, build and clothes. Match them closely.

Night in western Oklahoma: an original seafoam-mint 1950s convertible with chrome trim and tail fins, top down, parked at a scenic overlook pull-out. June stands on the passenger seat pointing up at the Milky Way; Cal leans on the front fender, looking up with her. A sky full of stars over the dark plains, the faint lights of a far town, a wooden overlook sign, a soft glow from the dashboard, the headlights off. Calm and wondrous, no danger in sight.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L8 · The infected

Save as `L8_the_infected.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The four infected types, their scale and how they read against a scene.

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

Overcast dusk on a deserted Route 66 main street, among abandoned cars and storefronts with blank signs: the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes clouded pale with a faint yellow-green glow, in torn, filthy clothes. Four of them walk toward us, spread across the road: a shambler (an ordinary man in a torn off-white shirt and trousers, slack-jawed); a runner (a wiry young man in a torn tank top and running shorts, breaking into a sprint); a bloater (a heavy-set man whose belly and back are grotesquely swollen and drum-tight, dotted with glowing lime-green blisters); and a brute (a 2.6-metre giant with massive shoulders, in faded blue-grey work overalls over a torn shirt). Grim and menacing, like a serious zombie film, but not gory.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L9 · The Rust Saints

Save as `L9_rust_saints_camp.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The gang: their people, colours, vehicles and the crossed-wrenches mark.

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

Late afternoon at a junkyard camp under a rusting water tower: the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, rust-orange bandanas over their faces, goggles, spiked shoulder pads, riding choppers and driving rusted 1970s sedans welded into raider cars with window cages and roof spikes. Welded raider cars and choppers parked in a ring, oil-drum fires, blank rust-orange pennants on poles, a dozen gang members in the scene (one in the foreground with a mohawk and goggles pushed up, a bandana over his face, a spiked pad on his left shoulder), and in the middle of it all the Tow-Rig, the gang's war rig, a 1950s heavy tow truck in rust-brown, steel plates welded over the side windows leaving narrow slits, spikes and a light bar on the roof, tall exhaust stacks, a heavy plough-ram on the front, a crane boom with yellow and black hazard stripes and a swinging hook, and a yellow fuel tank exposed on each side.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L10 · Roadside Route 66

**Start here** · Save as `L10_roadside_route66.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The environment kit: buildings, signs, props, the road and the land, for the props' view sheets and the game's terrain, road and lighting.

```text
Create a 16:9 landscape image.

Use the image I've uploaded, the key art, for the look: its realism, materials, light, colour grade and the designs of the car and the two heroes. Match it closely.

An environment study with no people: an abandoned roadside strip in Illinois at golden hour. A 1950s chrome diner with red and stainless bands, a one-storey motel with a long canopy and a tall vertical neon sign, a small gas station with two vintage pumps under a flat canopy, a fibreglass roadside giant of a smiling mechanic holding a huge wrench, a water tower and a grain elevator behind, telephone poles, a few dead cars and drifts of dry weeds, and the cracked two-lane road with faded yellow lines running into the distance.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.
```

### L11 · Comic pass (the game's filter)

Save as `L11_key_art_comic.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The target for the game's comic filter: the same realistic scene, printed as a comic illustration.

```text
Create a 16:9 landscape image.

Redraw the key art I've uploaded as a printed comic-book illustration, keeping the exact composition, people, car, light and colours. Give it clean, confident black ink outlines, fine pen hatching and cross-hatching in the shadows, Ben-Day halftone dot screens in the sky and the mid-tones, rich, saturated colour in the warm sunset palette, a slight colour-plate misregistration and a paper texture, like a detailed graphic-novel splash page. Keep the realism underneath, so the proportions, materials and detail stay true, and leave it free of speech bubbles, captions and text.
```

