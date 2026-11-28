# One Last Drive — look images for Gemini

Cinematic, realistic Route 66 scenes, made first. They are the reference for every asset prompt (the view sheets in [prompt-sheet-3d.md](prompt-sheet-3d.md)) and for the game's own lighting: the game renders a realistic world and lays its comic-book filter on top. The last one (L11) shows that filter's target on the key art. Each prompt is a shot breakdown (shot, blocking, light, hard rules), so the image model has nothing to guess. The same prompts for the other tool are in [look-sheet.md](look-sheet.md) (ChatGPT).

## How to use it

1. Make **L1** first, in a new chat, attaching nothing. Regenerate it until it is the game you want to see: it sets the look for everything after it.
2. Stay in that chat for the rest and attach what each one lists (L1, and L3 for the scenes with Cal and June).
3. Check each image against its *Blocking* and *Must* lines before keeping it: who is inside the car, which way everyone faces, the grille bars solid across their faces with glass behind them, the car's parts the same as in L1 and L3 (count the cans: two), no badges, nights dark. Ask for just the fix in the same chat if one is off.
4. If ChatGPT says an image may break its rules on violence, send the same prompt once more (the check runs on the finished picture, so a retry often passes). If it is blocked again, send the near-miss fix below, or make that one in Gemini.
5. Save each image with the file name shown, in `art/references/look/` (or upload them in the chat).
6. When you're happy with them, I point every asset prompt at them (L1 for the look, L3 for the heroes, L8 for the infected, L9 for the Rust Saints, L10 for the props) and tune the game's realistic lighting and comic filter to match L1 and L11.

If the shape comes out wrong, reply: *Make this same image in a 16:9 landscape shape.*

## Fixing an image

Ask for just the change, in the same chat:

- A car part different: *Make the car match the attached references part for part: one push bar, four round headlights behind one guard over the whole grille, one scoop and two riveted straps on the hood, six window grilles with glass behind them, two side mirrors, one roof rack, and exactly two yellow diesel cans standing upright side by side on it, each under one brown strap, plain red paint with no stripes, and nothing else added; keep everything else the same.*
- Glass missing behind the grille: *Put clear, closed windscreen glass back a hand's width behind the grille, with a faint reflection of the sky, a soft glint along its top edge and a thin film of dust round its edges, keeping Cal and June clearly visible through it, and keep everything else the same.*
- Grille see-through around the people: *Make the window grilles solid, opaque steel bars running unbroken across the whole window in front of Cal and June, crossing their faces and bodies, so we see them only in the gaps between the bars, and keep everything else the same.*
- Blocked for violence: *Make it a near miss: the car passes the infected with clear ground between them, all of them on their feet and nobody touched, and keep everything else the same.*
- Someone outside the car: *Put June back inside the car, in the front passenger seat with her seatbelt on, facing forward, and keep everything else the same.*
- Facing the wrong way: *Turn the car and the people in it to face forward, as described in the shot, and keep everything else the same.*
- A badge on the car: *Remove the badge from the grille and every emblem on the car, leaving a plain grille, and keep everything else the same.*
- A night that is too bright: *Make it a real moonless night: the land almost black, light only from the stars and the dashboard, every car light off, and keep everything else the same.*
- A face like a real actor: *Give him an original face, unlike any real actor, and keep everything else the same.*
- Something doubled: *Keep exactly one of it (one crane boom, one of each person), and keep everything else the same.*

### L1 · Key art

**Start here** · Save as `L1_key_art.png` · 16:9 landscape · Upload: nothing  
Used for: Sets the look every other image and every asset matches: realism, materials, light and grade, and the designs of the car and the two heroes.

```text
Create a 16:9 landscape image.

Key art for the game: the two heroes driving Route 66 through Illinois, the danger closing in. The car is their car, the Vance Stallion GT: an original late-1960s American muscle coupe from a fictional make: two doors, a long flat hood, a fastback roof sweeping down to a short rear deck, and a sculpted crease along each flank from the front wheel to the tail. Plain sun-faded cherry-red paint all over, chipped and dusty, with rust along the bottoms of the doors and round the wheel arches; no stripes, decals, badges, emblems or lettering anywhere. Cal has armoured it by hand in dull dark-grey welded steel, with exactly the parts listed under Must.

The shot: A tracking shot beside the moving car: the camera low at the side of the road, level with the car's door handles and about four metres from its right (passenger) side, on a 40mm anamorphic lens. The car is seen side-on in the middle of the frame, travelling from left to right; the road and the cornfields run behind it.

Who is where: Both heroes are inside the car, in the two front seats, seen behind the solid bars of the welded grille over the passenger door window and through its closed glass, a bar crossing each face. Nearest us in the passenger seat is June, a ten-year-old girl, tall for her age with an older child's face (not a little child), brown skin and a big puff of dark curly hair held with a yellow hair tie, in a sunflower-yellow raincoat to her knees with wooden toggle buttons, plum-purple leggings and white sneakers with a red stripe: her red sketchbook closed on her lap, she turns to look out of the window at the cornfield, wary but steady. Beyond her at the wheel, on the far side of the car, is Cal, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, stubble and a quiet, watchful, weathered face of his own (an original face), in a worn brown leather jacket over a white T-shirt, dark jeans, scuffed work boots and dark leather driving gloves: both hands on the wheel, he glances across at her. Behind the car, in the corn on both sides of the road, a dozen of the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes clouded pale with a faint yellow-green glow, in torn, grimy clothes push out between the stalks toward the road, the nearest some fifteen metres away; none of them touches the car.

The light: Golden hour. The low sun is behind the camera and to its left, so warm light falls across the side of the car and June's face; long shadows of the corn stripe the road; dust thrown up by the rear wheels glows in the light. A faded Route 66 shield on a leaning post and a line of telephone poles stand behind, a grain elevator on the hazy horizon.

Keep to these: Inside a moving car, everyone sits in a seat facing forward with a seatbelt on, the driver's seat on the car's left as in America, and nobody rides on the hood, roof or bumpers or hangs outside the car. Build the windows in three layers, front to back: the grille, the glass, the people. Make the window grilles solid, opaque dark steel that sits in front of the people inside: every bar runs unbroken across the whole window, straight across Cal's and June's faces and bodies and partly hiding them, so we see them only in the square gaps between the bars; the bars are never cut away, faded, blurred or see-through around the people, and nobody's face is in front of the grille. A hand's width behind the bars, put real window glass, closed and intact: the windscreen and every side window are clear glass that reads as glass, with a faint reflection of the sky sliding across it, a soft glint along its top edge, a thin film of road dust round its edges, a small stone chip, and the two wiper blades resting at its base. Keep the reflections faint and the middle of the glass clean, so Cal and June are clearly visible through it, sharp and in focus, and never leave an empty hole where the glass should be. June stays inside the car. The infected are lit, solid people with visible skin and clothes, not black silhouettes. Keep the car the same as in every other image, part for part, matching this list exactly, with the same number of each in the same place: 1) one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, with one straight crossbar halfway down; 2) one chrome front bumper with a blank, sun-bleached licence plate; 3) a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard that covers the whole grille; 4) on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running from the front of the hood to the windscreen, one on each side of the scoop; 5) six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see out), one over each door window, one over each small rear quarter window, and one over the fastback rear window; 6) two chrome side mirrors, one on each door; 7) one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof; 8) on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles across the top and a spout cap at one corner), standing upright side by side across the rack with their broad faces to the front, each held by one brown strap over its top; nothing else on the roof; 9) at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 10) four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front. Add nothing and leave nothing out: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no stripes, no badges and no writing.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L2 · Colour script

Save as `L2_colour_script.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The light and grade for each state along the route: one lighting and grade setup per chapter in the game.

```text
Create a 16:9 landscape image.

Use the image I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes. Match it closely, but follow this shot and blocking exactly.

A colour script for the whole journey: nine small film frames in a 3 by 3 grid, read left to right and top to bottom, separated by thin dark gutters.

The shot: Every frame is a wide, simple shot of the same plain red muscle car, with no stripes and its two yellow cans upright on the roof rack, small on the road, from a different place on the route, composed for light and colour.

Who is where: 1: leaving Chicago at dawn, an empty overpass and smoke on the skyline. 2: Illinois cornfields in a golden afternoon. 3: a Missouri river bridge in grey rain. 4: Oklahoma plains under storm-green clouds. 5: Oklahoma at night under the Milky Way. 6: the Texas panhandle at hot, white-gold noon. 7: New Mexico turquoise and adobe at dusk. 8: the Arizona desert in pink and violet at sunset. 9: the Santa Monica pier at sunrise, orange fading to ocean blue.

The light: Each frame has the real exposure of its time of day: the rain frame grey and soft, the night frame dark with the land almost black under the stars, the noon frame bleached and hard.

Keep to these: No words or numbers in the gutters or frames.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L3 · The heroes and their car

**Start here** · Save as `L3_cast.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The faces, build and costumes for Cal and June, and the car, for their view sheets and Meshy models.

```text
Create a 16:9 landscape image.

Use the image I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes. Match it closely, but follow this shot and blocking exactly.

A portrait of the two heroes with their car, parked on the cracked shoulder of Route 66 in open prairie. The car is their car, the Vance Stallion GT: an original late-1960s American muscle coupe from a fictional make: two doors, a long flat hood, a fastback roof sweeping down to a short rear deck, and a sculpted crease along each flank from the front wheel to the tail. Plain sun-faded cherry-red paint all over, chipped and dusty, with rust along the bottoms of the doors and round the wheel arches; no stripes, decals, badges, emblems or lettering anywhere. Cal has armoured it by hand in dull dark-grey welded steel, with exactly the parts listed under Must.

The shot: A medium-wide shot at eye level from about six metres in front of the car, on a 50mm lens. The car faces us, turned slightly to the right of the picture; both people are seen full-length.

Who is where: On the left of the picture, Cal, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, stubble and a quiet, watchful, weathered face of his own (an original face), in a worn brown leather jacket over a white T-shirt, dark jeans, scuffed work boots and dark leather driving gloves leans back against the front fender, arms folded, looking off to the side. On the right of the picture, beside the front bumper, stands June, a ten-year-old girl, tall for her age with an older child's face (not a little child), brown skin and a big puff of dark curly hair held with a yellow hair tie, in a sunflower-yellow raincoat to her knees with wooden toggle buttons, plum-purple leggings and white sneakers with a red stripe, holding her red sketchbook against her chest, her head about level with his chest, looking up at him. Natural and unposed, like a production still; both faces calm and clearly visible.

The light: Late afternoon: the low sun to the right of the picture gives a warm key light on their faces and the car, with soft fill from the sky; a far-off water tower and a lone fence line in the haze behind.

Keep to these: Nothing written on the car, no badge on the grille. Keep the car the same as in every other image, part for part, matching the uploaded references and this list exactly, with the same number of each in the same place: 1) one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, with one straight crossbar halfway down; 2) one chrome front bumper with a blank, sun-bleached licence plate; 3) a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard that covers the whole grille; 4) on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running from the front of the hood to the windscreen, one on each side of the scoop; 5) six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see out), one over each door window, one over each small rear quarter window, and one over the fastback rear window; 6) two chrome side mirrors, one on each door; 7) one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof; 8) on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles across the top and a spout cap at one corner), standing upright side by side across the rack with their broad faces to the front, each held by one brown strap over its top; nothing else on the roof; 9) at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 10) four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front. Add nothing and leave nothing out: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no stripes, no badges and no writing.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L4 · Springfield: the battle

Save as `L4_springfield_battle.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The action look for Level 3: speed, dust, the infected and the Rust Saints in daylight.

If it is blocked twice, send: *Make it a near miss: the car passes the infected with clear ground between them, all of them on their feet and nobody touched, and keep everything else the same.*

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes; and the heroes and their car (L3), for Cal's and June's faces, build and clothes. Match them closely, but follow this shot and blocking exactly.

Afternoon on the outskirts of Springfield, Illinois, a high-speed escape: the heroes' red muscle car swerves across the forecourt of a dead truck stop in a sweeping arc of dust, slipping past a scattered group of the infected, with the Rust Saints following through the haze.

The shot: A low, wide shot from the ground at the edge of the forecourt, about ten metres ahead of the car and to its right, on a 24mm lens. The car sweeps toward the camera and slightly to the left of the picture, mid-turn, its nose and passenger side toward us, its rear wheels throwing a fan of dust and gravel.

Who is where: Inside the car, both belted in and facing forward, seen behind the solid bars of the windscreen grille and through the clear windscreen glass, a bar crossing each face: Cal at the wheel on the right of the picture (the car's left side), focused, both hands on the wheel; June in the passenger seat on the left of the picture, holding the grab handle, wide-eyed but steady. On the left of the picture, five of the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes clouded pale with a faint yellow-green glow, in torn, grimy clothes stand scattered among the old fuel pumps, each one at least five metres from the car, turning to watch it pass. Further back, half-hidden in the dust, the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, rust-orange bandanas over their faces, goggles and spiked shoulder pads, riding choppers and driving rusted 1970s sedans welded into raider cars with window cages and roof spikes: one raider car and two choppers follow the car's trail, riders leaning low.

The light: Hazy afternoon sun high and to the left; dust and grit everywhere; a touch of motion blur on the wheels and the background. A tall MOTEL sign and a roadblock of tyres and barrels behind.

Keep to these: Inside a moving car, everyone sits in a seat facing forward with a seatbelt on, the driver's seat on the car's left as in America, and nobody rides on the hood, roof or bumpers or hangs outside the car. Build the windows in three layers, front to back: the grille, the glass, the people. Make the window grilles solid, opaque dark steel that sits in front of the people inside: every bar runs unbroken across the whole window, straight across Cal's and June's faces and bodies and partly hiding them, so we see them only in the square gaps between the bars; the bars are never cut away, faded, blurred or see-through around the people, and nobody's face is in front of the grille. A hand's width behind the bars, put real window glass, closed and intact: the windscreen and every side window are clear glass that reads as glass, with a faint reflection of the sky sliding across it, a soft glint along its top edge, a thin film of road dust round its edges, a small stone chip, and the two wiper blades resting at its base. Keep the reflections faint and the middle of the glass clean, so Cal and June are clearly visible through it, sharp and in focus, and never leave an empty hole where the glass should be. A near miss: clear ground between the car and every one of the infected, all of them on their feet. Exactly one raider car and two choppers. Keep the car the same as in every other image, part for part, matching the uploaded references and this list exactly, with the same number of each in the same place: 1) one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, with one straight crossbar halfway down; 2) one chrome front bumper with a blank, sun-bleached licence plate; 3) a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard that covers the whole grille; 4) on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running from the front of the hood to the windscreen, one on each side of the scoop; 5) six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see out), one over each door window, one over each small rear quarter window, and one over the fastback rear window; 6) two chrome side mirrors, one on each door; 7) one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof; 8) on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles across the top and a spout cap at one corner), standing upright side by side across the rack with their broad faces to the front, each held by one brown strap over its top; nothing else on the roof; 9) at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 10) four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front. Add nothing and leave nothing out: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no stripes, no badges and no writing.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L5 · The Tow-Rig

Save as `L5_the_tow_rig.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The boss: its scale, menace and weak points (the side fuel tanks and the rear winch).

If it is blocked twice, send: *Put more road between the two vehicles, with the hook hanging still from the boom, and keep everything else the same.*

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes; and the heroes and their car (L3), for Cal's and June's faces, build and clothes. Match them closely, but follow this shot and blocking exactly.

A pursuit on an empty highway: the gang's war rig closes in behind the heroes. It is the Tow-Rig, the gang's war rig: a 1950s heavy tow truck in rust-brown with steel plates welded over the side windows leaving narrow slits, spikes and a light bar on the roof, two tall exhaust stacks, a heavy plough-ram on the front, exactly one crane boom with yellow and black hazard stripes and a hook on a steel cable, one yellow fuel tank exposed on each side, and a big winch drum on its back.

The shot: A very low shot from the road surface about twenty metres ahead of both vehicles, looking back down the road toward them, on a 35mm lens. Both vehicles drive straight toward the camera.

Who is where: The red muscle car is in the foreground, a little left of centre, coming at us nose-first. Inside, both belted in and facing forward toward us, seen behind the solid bars of the windscreen grille and through the clear windscreen glass, a bar crossing each face: Cal at the wheel on the right of the picture (the car's left side), eyes on his mirror; June in the passenger seat on the left of the picture, holding her seatbelt with both hands. Behind the car and to the right of the picture, the Tow-Rig fills the upper half of the frame, also nose-first toward us, about three car lengths back, its one crane boom raised with the hook hanging from its cable.

The light: Late afternoon in a dust storm: the sun a pale disc behind the vehicles, backlighting the dust; sparks where the plough-ram scrapes the road; the war rig's yellow side tanks catch the low sun.

Keep to these: Inside a moving car, everyone sits in a seat facing forward with a seatbelt on, the driver's seat on the car's left as in America, and nobody rides on the hood, roof or bumpers or hangs outside the car. Build the windows in three layers, front to back: the grille, the glass, the people. Make the window grilles solid, opaque dark steel that sits in front of the people inside: every bar runs unbroken across the whole window, straight across Cal's and June's faces and bodies and partly hiding them, so we see them only in the square gaps between the bars; the bars are never cut away, faded, blurred or see-through around the people, and nobody's face is in front of the grille. A hand's width behind the bars, put real window glass, closed and intact: the windscreen and every side window are clear glass that reads as glass, with a faint reflection of the sky sliding across it, a soft glint along its top edge, a thin film of road dust round its edges, a small stone chip, and the two wiper blades resting at its base. Keep the reflections faint and the middle of the glass clean, so Cal and June are clearly visible through it, sharp and in focus, and never leave an empty hole where the glass should be. Both vehicles and both people face the camera. The Tow-Rig has exactly one crane boom. Keep the car the same as in every other image, part for part, matching the uploaded references and this list exactly, with the same number of each in the same place: 1) one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, with one straight crossbar halfway down; 2) one chrome front bumper with a blank, sun-bleached licence plate; 3) a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard that covers the whole grille; 4) on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running from the front of the hood to the windscreen, one on each side of the scoop; 5) six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see out), one over each door window, one over each small rear quarter window, and one over the fastback rear window; 6) two chrome side mirrors, one on each door; 7) one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof; 8) on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles across the top and a spout cap at one corner), standing upright side by side across the rack with their broad faces to the front, each held by one brown strap over its top; nothing else on the roof; 9) at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 10) four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front. Add nothing and leave nothing out: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no stripes, no badges and no writing.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L6 · Mother Road Garage

Save as `L6_mother_road_garage.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The safe stop: repairs, upgrades and the salvage lot, warm light against blue dusk.

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes; and the heroes and their car (L3), for Cal's and June's faces, build and clothes. Match them closely, but follow this shot and blocking exactly.

A safe stop at dusk: a small-town brick garage with a big painted GARAGE sign and one flickering neon tube, its roll-up door open on warm work lights.

The shot: A wide shot at standing height from the edge of the road, about twelve metres from the garage, on a 28mm lens, the open door on the left of the picture and the empty prairie on the right.

Who is where: The red muscle car sits on jack stands on the apron in front of the open door, nose toward the right of the picture, hood up. Cal stands at the front of it, bent over the engine with a trouble light in one gloved hand. June sits on an upturned crate by a stack of tyres on the left of the picture, drawing in her sketchbook. To the right, a small salvage lot: an original sky-blue late-1940s convertible, top down, with no badges: a long rounded body with the front fenders flowing into the doors, a tall chrome grille of fine vertical bars, a chrome spear down each side, fender skirts over the rear wheels, whitewall tyres and ivory leather bench seats, abandoned, and a lifted olive pickup of no real make.

The light: Blue dusk: the sky deep blue, the land dark; the only warm light is the tungsten work lights inside the garage and the trouble light on Cal's face and the engine; the neon tube glows pink-white; real dusk exposure, so the yard outside the light is dim.

Keep to these: No badge on any car's grille. Keep the car the same as in every other image, part for part, matching the uploaded references and this list exactly, with the same number of each in the same place: 1) one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, with one straight crossbar halfway down; 2) one chrome front bumper with a blank, sun-bleached licence plate; 3) a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard that covers the whole grille; 4) on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running from the front of the hood to the windscreen, one on each side of the scoop; 5) six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see out), one over each door window, one over each small rear quarter window, and one over the fastback rear window; 6) two chrome side mirrors, one on each door; 7) one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof; 8) on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles across the top and a spout cap at one corner), standing upright side by side across the rack with their broad faces to the front, each held by one brown strap over its top; nothing else on the roof; 9) at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 10) four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front. Add nothing and leave nothing out: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no stripes, no badges and no writing.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L7 · Under the stars

Save as `L7_under_the_stars.png` · 16:9 landscape · Upload: `L1_key_art.png`, `L3_cast.png`  
Used for: The leisure drive at night in Level 8: the stars, the open convertible, the quiet between the two of them.

```text
Create a 16:9 landscape image.

Use the images I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes; and the heroes and their car (L3), for Cal's and June's faces, build and clothes. Match them closely, but follow this shot and blocking exactly.

Night at a scenic overlook pull-out in western Oklahoma: Cal and June have stopped to look at the stars. Their car tonight is an original sky-blue late-1940s convertible, top down, with no badges: a long rounded body with the front fenders flowing into the doors, a tall chrome grille of fine vertical bars, a chrome spear down each side, fender skirts over the rear wheels, whitewall tyres and ivory leather bench seats.

The shot: A wide shot from knee height about eight metres off the car's right side, on a 24mm lens, the car side-on in the lower third of the frame and the sky filling the rest.

Who is where: The car is parked, nose to the right of the picture. June kneels on the passenger seat, facing the open land, one arm raised, pointing at a constellation. Cal sits on the trunk lid behind her, leaning back on his hands, looking up where she points. Both faces in profile.

The light: A moonless night with a real night exposure, like a photograph taken at night: the land is almost black, and the car is a dark shape picked out only by a faint cool sheen of starlight on its chrome. The only warm light is the dim glow of the dashboard on their faces. The headlights, tail lights and every other light are off. The Milky Way arcs across the sky and is the brightest thing in the frame; a faint orange glow of a distant town lies on the horizon.

Keep to these: It is dark: no daylight, no blue-hour brightness, no light on the ground except starlight. A plain wooden overlook sign with no words.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L8 · The infected

Save as `L8_the_infected.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The four infected types, their scale and how they read against a scene.

If it is blocked twice, send: *Make them eerie rather than frightening, ill-looking people with clean, unhurt skin, and keep everything else the same.*

```text
Create a 16:9 landscape image.

Use the image I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes. Match it closely, but follow this shot and blocking exactly.

The four kinds of the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes clouded pale with a faint yellow-green glow, in torn, grimy clothes, on a deserted Route 66 main street.

The shot: A wide shot at chest height from the middle of the road, on a 35mm lens, looking down the street between abandoned cars and boarded storefronts.

Who is where: Four infected walk toward the camera, spread across the road, each seen full-length: on the left, a shambler (an ordinary man in a torn off-white shirt and trousers, slack-jawed, dragging one foot); next, a runner (a wiry young man in a torn tank top and running shorts, breaking into a sprint); next, a bloater (a heavy-set man whose belly and back are hugely swollen and tight, with faint lime-green patches glowing under the skin); and on the right, a brute (a 2.6-metre giant with massive shoulders, in faded blue-grey work overalls over a torn shirt), a head taller than a doorway.

The light: Overcast dusk: flat, cold, low-contrast light under a heavy grey sky; real dusk exposure; the faint yellow-green glow of their eyes reads in the gloom.

Keep to these: Eerie and unsettling, like a serious zombie drama, with nothing gory.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L9 · The Rust Saints

Save as `L9_rust_saints_camp.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The gang: their people, colours, vehicles and the crossed-wrenches mark.

```text
Create a 16:9 landscape image.

Use the image I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes. Match it closely, but follow this shot and blocking exactly.

The camp of the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, rust-orange bandanas over their faces, goggles and spiked shoulder pads, riding choppers and driving rusted 1970s sedans welded into raider cars with window cages and roof spikes, in a junkyard under a rusting water tower.

The shot: A wide shot at standing height from the edge of the camp, on a 28mm lens, the water tower on the right and the road on the far right.

Who is where: In the middle of the camp stands the Tow-Rig, the gang's war rig: a 1950s heavy tow truck in rust-brown with steel plates welded over the side windows leaving narrow slits, spikes and a light bar on the roof, two tall exhaust stacks, a heavy plough-ram on the front, exactly one crane boom with yellow and black hazard stripes and a hook on a steel cable, one yellow fuel tank exposed on each side, and a big winch drum on its back, parked. Around it, welded raider cars and choppers in a ring, oil-drum fires and blank rust-orange pennants on poles. A dozen gang members stand about; the nearest, in the foreground, has a mohawk and goggles pushed up, a bandana over his face and a spiked pad on his left shoulder, a big wrench in his hand.

The light: Late afternoon: a low sun through dust haze behind the water tower, warm rim light on the people and the metal, the fires glowing orange.

Keep to these: The heroes' red muscle car is not in this scene. The Tow-Rig has exactly one crane boom.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L10 · Roadside Route 66

**Start here** · Save as `L10_roadside_route66.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The environment kit: buildings, signs, props, the road and the land, for the props' view sheets and the game's terrain, road and lighting.

```text
Create a 16:9 landscape image.

Use the image I've uploaded: the key art (L1), for the look: its realism, materials, light and colour grade, and the designs of the car and the two heroes. Match it closely, but follow this shot and blocking exactly.

An environment study with no people: an abandoned roadside strip on Route 66 in Illinois.

The shot: A wide shot at standing height from the road's edge, on a 28mm lens, the road running away to the horizon on the right of the picture.

Who is where: Along the road, left to right: a fibreglass roadside giant of a smiling mechanic holding a huge wrench, in the foreground; a one-storey motel with a long canopy and a tall vertical MOTEL sign; a small gas station with two vintage pumps under a flat canopy and a GAS sign; a 1950s chrome diner with red and stainless bands and a DINER sign. Behind: cornfields, a water tower and a grain elevator. Dead cars of no real make along the verges, drifts of dry weeds, telephone poles, and the cracked two-lane road with faded yellow lines.

The light: Golden hour: the low sun on the right, haze and dust in the air, long shadows across the road.

Keep to these: No people and no infected.

It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.

Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.

Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; believable people with grounded, subtle expressions, as if performance-captured; real materials with real wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or stylised.
```

### L11 · Comic pass (the game's filter)

Save as `L11_key_art_comic.png` · 16:9 landscape · Upload: `L1_key_art.png`  
Used for: The target for the game's comic filter: the same realistic scene, printed as a comic illustration.

```text
Create a 16:9 landscape image.

Redraw the key art I've uploaded as a printed comic-book illustration, keeping the exact composition, people, car, light and colours. Give it clean, confident black ink outlines, fine pen hatching and cross-hatching in the shadows, Ben-Day halftone dot screens in the sky and the mid-tones, rich, saturated colour in the warm sunset palette, a slight colour-plate misregistration and a paper texture, like a detailed graphic-novel splash page. Keep the realism underneath, so the proportions, materials and detail stay true, and leave it free of speech bubbles, captions and text.
```

