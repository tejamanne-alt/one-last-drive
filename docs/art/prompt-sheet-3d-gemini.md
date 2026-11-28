# One Last Drive — 3D view prompts for Gemini (for Meshy)

The same assets and file names as [the ChatGPT sheet](prompt-sheet-3d.md), worded for Gemini's image model: a stated job for every uploaded image, flowing sentences, and the shape asked for in words. Every prompt describes an asset from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md) in full, for building its 3D model in Meshy from four views. The web version has copy buttons, a ChatGPT/Gemini switch, a checklist, and a tool that cuts a finished sheet into the four views Meshy wants.

## How to use it

1. **Look images first** (the top group, and [look-sheet.md](look-sheet.md)): cinematic Route 66 scenes that set the realistic look. Make L1 first; every asset should match it.
2. Start one Gemini chat per group (people, zombies, vehicles, props and upgrades). If you like, paste the style primer from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md#2-style-primer-paste-once-at-the-start-of-each-chat) first; every prompt here carries the same style rules anyway.
3. **People and zombies:** make the front view first (upload nothing), then the left, right and back views in the same chat, one per message, each time uploading the front view. Save them as `<name>_front.png`, `<name>_left.png`, `<name>_right.png` and `<name>_back.png` in `art/references/`.
4. **Everything else:** paste the prompt (upload nothing, unless its card names a file: Cal's car uploads L1) and save the image as `<name>_views.png` in `art/references/`. Regenerate it if a view is missing, mirrored wrongly (the left side view faces left, the right side view faces right), cropped, or has outlines, shadows, labels or a coloured background.
5. If the shape comes out wrong, reply: *Make this same image in a 3:2 landscape shape* (or the shape shown).
6. Cut each sheet into `<name>_front.png`, `<name>_left.png`, `<name>_right.png` and `<name>_back.png` (the web version does it) and keep them beside it in `art/references/`.
7. In Meshy, **Image to 3D** with several images (multi-image to 3D): give it the four views, each in its slot (front, left, right, back), with the settings under *Meshy settings*. People and zombies are then rigged (**Animate** > **Rig**, Humanoid, with their height).
8. Export GLB with the texture inside (rigged people and zombies: FBX), named after the model (`vance_stallion_gt.glb`, `june.fbx`), and commit it under `art/meshy/<kit>/` (`characters`, `cars`, `route66`, `upgrades`), not under `Assets/`, or upload it in the chat with the images you made it from. Start with one of each (Cal or June, the shambler, the Vance Stallion GT) so the whole path can be checked in the game first.

## Fixing an image

Ask for just the change, in the same chat. If one side view faces the wrong way and the asset is the same on both sides, the cutter's *Flip* box fixes it without a new image. Gemini is good at small edits. A small sparkle mark in a corner is Gemini's watermark: the cutter's *Trim* leaves it out when it sits at the image's outer edge; otherwise crop it before Meshy.

- A side view facing the wrong way: *Using the image you just made, make the top right view face left and the bottom left view face right, flipping whichever of the two is wrong left to right, and keep everything else the same.*
- Views at different sizes: *Using the image you just made, draw all four views at exactly the same scale, standing on the same level, and keep everything else the same.*
- Perspective: *Using the image you just made, redraw the four views flat and orthographic, seen straight on with no perspective, and keep everything else the same.*
- Outlines or dots: *Using the image you just made, remove the black outlines and any halftone dots, keep the same flat colours, and keep everything else the same.*
- Shadows or floor: *Using the image you just made, remove the shadows and the floor, so each view stands on plain light grey, and keep everything else the same.*
- Labels or lettering: *Using the image you just made, remove every label, letter, number, badge and logo, leave any licence plate blank, and keep everything else the same.*

Each person and zombie has its own fixes under its steps.

## Which assets

57 assets: 10 people and zombies with four view prompts each (3 people, 4 zombies, 3 optional story characters), and 47 2 by 2 sheets (17 vehicles, 26 props and buildings, 4 upgrades). Start with the four marked **Start here** (Cal, June, the shambler and the Vance Stallion GT, Cal's car).

Kept scripted, with no sheet (Meshy won't do them better): `fence_segment`, `jersey_barrier`, `street_light`, `telephone_pole`, `route66_shield`, `oil_slick_decal`, `caltrops`, `radio_tower`, `corn_patch`, and the upgrades `armor_plate_l`, `armor_plate_r`, `cage_windows`, `caltrop_dropper`, `nitrous_tanks`, `oil_dropper`, `reinforced_grille`, `smoke_canister`, `turbo_scoop`.

## Meshy settings

From [MESHY_PROMPTS.md](../MESHY_PROMPTS.md#7-meshy-settings): Meshy renames options between versions, so pick the closest one if a name differs.

| | People and zombies | Vehicles | Props, buildings, upgrades |
| --- | --- | --- | --- |
| Mode | Multi-image to 3D: the four views | Multi-image to 3D: the four views | Multi-image to 3D: the four views |
| AI model | **Smart Topology** if offered, else the newest | Same | Same |
| Target polycount | 6,000 | 15,000 (I reduce it to the game's budget) | 1,500 (buildings and landmarks 3,000, pickups 500) |
| Topology | Triangle | Triangle | Triangle |
| Pose | **A-pose** | Off | Off |
| Symmetry | On (off where an outfit is one-sided: noted per character) | Auto | Auto |
| Texture | On, 2048, PBR off | On, 2048, PBR off | On, 1024, PBR off |
| Then | **Animate** > **Rig**, Humanoid, with the height |  |  |
| Export | **FBX** (Mixamo skeleton) | **GLB** | **GLB** |

Check each result in Meshy's viewer before you export: wheels round and separate from the body, no holes, no fused fingers or extra limbs, the back not mirrored from the front.

## People

The hero, June and the Rust Saints rider: four images each, one per view, the front first in an A-pose and the others matched to it. Rigged in Meshy and exported as FBX.

### 1. Cal "Wheels" Navarro · `cal`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

**Start here** · Model: `art/meshy/characters/cal.fbx` · Height 1.80 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`cal_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the jacket open over the white T-shirt, the driving gloves on both hands.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.*
4. Save them as `cal_front.png`, `cal_left.png`, `cal_right.png` and `cal_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.80 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/cal.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `cal_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of the game's hero, a former stunt driver, for building a 3D model: a lean, wiry man of 41, calm and watchful, with an original face of his own that does not resemble any real actor or famous person. Tan skin, short dark hair swept back with grey at the temples, and a five o'clock shadow along his jaw. He wears a worn brown leather jacket hanging open over a plain white T-shirt, a dark leather belt with a small square chrome buckle, dark indigo jeans, scuffed dark brown leather work boots and dark brown leather driving gloves. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.80 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. A calm face with a dry, tired half-smile, the mouth closed.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `cal_left.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same open leather jacket, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his short swept-back hair with the grey at the temple, his ear, the stubbled jaw and the dry half-smile; the open leather jacket hanging from his shoulder, with the white T-shirt showing at the front; the belt with its chrome buckle at the front; the dark indigo jeans; the scuffed work boots; and the driving glove on his near hand.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `cal_right.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same open leather jacket, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his short swept-back hair with the grey at the temple, his ear, the stubbled jaw and the dry half-smile; the open leather jacket hanging from his shoulder, with the white T-shirt showing at the front; the belt with its chrome buckle at the front; the dark indigo jeans; the scuffed work boots; and the driving glove on his near hand.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `cal_back.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same open leather jacket, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his head, the short dark hair swept back and greying at the sides; the plain back of the worn brown leather jacket, with its collar, seams and creases; the belt showing below the jacket's hem; the backs of the dark indigo jeans; the heels of his work boots; and the backs of his gloved hands.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Lean 41-year-old man, tan skin, short dark swept-back hair grey at the temples, stubble. Worn brown leather jacket open over a plain white T-shirt, dark leather belt with a small square chrome buckle, dark indigo jeans, scuffed dark brown leather work boots, dark brown leather driving gloves. No text, no logos.
```

### 2. June Okafor · `june`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Note: Her red sketchbook stays a separate scripted prop (`Prop.Sketchbook`), so it is left out of the images; I re-attach it after import.

**Start here** · Model: `art/meshy/characters/june.fbx` · Height 1.40 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`june_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text; her hands empty (no sketchbook); three wooden toggles and two pockets on the front, the hood bunched behind the neck.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in an A-pose: straight, angled about 45 degrees down and away from her body, with a clear gap of background between each arm and her sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Something in her hands: *Using the image you just made, take everything out of her hands, so they are open and empty, and keep everything else the same.*
4. Save them as `june_front.png`, `june_left.png`, `june_right.png` and `june_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.40 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/june.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig, and re-attach her sketchbook.

#### Front · `june_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of the girl who rides with the hero, for building a 3D model: a brave, curious ten-year-old girl, tall for her age with an older child's face (not a little child), with brown skin, rosy cheeks, bright eyes and a big round puff of dark curly hair on top of her head, held with a yellow hair tie. She wears a bright sunflower-yellow raincoat cut in an A-line that flares out to just above her knees, with three wooden toggle buttons down the front, two patch pockets at the hips and the hood bunched behind her neck; plum-purple leggings; and white sneakers with a red stripe along each side. Realistic proportions for a ten-year-old child: a natural face and hands, slim arms and legs, and a coat and leggings that fold like real cloth. She is about 1.40 m tall.

She faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms straight, angled about 45 degrees down and away from her body, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; her head level, looking straight ahead. Her hands are empty: no sketchbook, bag or anything else in them. A calm, friendly, curious face with the mouth closed.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `june_left.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and her far arm hidden behind her body. Show her profile clearly: her round cheek, small nose and closed mouth; the big round puff of curly hair with the yellow hair tie at its base; the hood bunched at the back of her neck; the raincoat flaring from her shoulders to just above the knee, the toggle buttons along its front edge and the patch pocket on her near hip; the plum-purple leggings; the white sneaker with its red stripe; and her empty near hand.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `june_right.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and her far arm hidden behind her body. Show her profile clearly: her round cheek, small nose and closed mouth; the big round puff of curly hair with the yellow hair tie at its base; the hood bunched at the back of her neck; the raincoat flaring from her shoulders to just above the knee, the toggle buttons along its front edge and the patch pocket on her near hip; the plum-purple leggings; the white sneaker with its red stripe; and her empty near hand.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `june_back.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from her body with a clear gap of background between each arm and her sides, hands open with the fingers together and their backs towards us.

Show her back clearly: the back of her head and the big round puff of curly hair, with the yellow hair tie at its base; the hood bunched behind her neck and resting on her shoulders; the plain back of the yellow raincoat flaring to just above her knees, with a seam down the middle; the plum-purple leggings; the heels of her white sneakers, the red stripes showing along their sides; and the backs of her empty hands.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Ten-year-old girl, brown skin, rosy cheeks, big round puff of dark curly hair with a yellow hair tie. Sunflower-yellow A-line raincoat to the knees with three wooden toggle buttons, two patch pockets, hood bunched behind the neck. Plum-purple leggings, white sneakers with a red stripe. Empty hands. No text, no logos.
```

### 3. Rust Saints rider · `gang_rider`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/gang_rider.fbx` · Height 1.80 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`gang_rider_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the spiked pad on his left shoulder only, in every view (on the right of the picture from the front, on the left from behind); the back patch is two crossed white wrenches with no letters.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Pad on the wrong shoulder: *Using the image you just made, put the spiked steel pad on his left shoulder only (on the right of the picture in the front view), with plain T-shirt sleeve on his right shoulder, and keep everything else the same.* Letters on the patch: *Using the image you just made, make the back patch two crossed white wrenches on rust orange, with no letters, and keep everything else the same.*
4. Save them as `gang_rider_front.png`, `gang_rider_left.png`, `gang_rider_right.png` and `gang_rider_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his spiked pad is on one shoulder only, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.80 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/gang_rider.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `gang_rider_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a road-gang biker from a fictional gang, for building a 3D model: a broad-shouldered man with pale skin, dark stubble on his shaved sides and a short, spiky rust-orange mohawk, aviator goggles pushed up on his forehead, and a rust-orange bandana tied over his nose and mouth. He wears a dark brown leather vest with rust-orange paint smears over a dark grey T-shirt, blue jeans, a black belt and black boots. On his left shoulder only, a riveted steel shoulder pad with three short blunt spikes; his right shoulder is plain T-shirt sleeve. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.80 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. The spiked pad is on his own left shoulder, so in this front view it is on the right-hand side of the picture. His eyes are calm and level above the bandana.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `gang_rider_left.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same biker in the same leather vest, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the mohawk in profile, the goggles on his forehead, the knot of the bandana at the back of his head, the leather vest over the grey T-shirt, the belt, the jeans and the black boots. This is his left side, so the riveted steel pad sits on his near shoulder, its three short blunt spikes in profile.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `gang_rider_right.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same biker in the same leather vest, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the mohawk in profile, the goggles on his forehead, the knot of the bandana at the back of his head, the leather vest over the grey T-shirt, the belt, the jeans and the black boots. This is his right side: his near shoulder is plain T-shirt sleeve, and at most the tips of the spikes on the pad on his far (left) shoulder peep over the top.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `gang_rider_back.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same biker in the same leather vest, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his head with the shaved sides and the short rust-orange mohawk; the knot of the bandana and the strap of the goggles; the back of the dark brown leather vest with a large rust-orange patch in the middle showing two crossed white wrenches, with no lettering; the grey T-shirt sleeves; the belt, the jeans and the heels of his black boots. The spiked pad is on his left shoulder, which from behind is on the left-hand side of the picture.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Broad-shouldered biker, pale skin, short spiky rust-orange mohawk, aviator goggles on the forehead, rust-orange bandana over nose and mouth. Dark brown leather vest with rust-orange smears and a back patch of two crossed white wrenches, dark grey T-shirt, blue jeans, black belt and boots. Spiked steel pad on the left shoulder only. No text.
```

## Zombies

The four zombie types, never gory, made the same way as the people.

### 4. Shambler · `zombie_shambler`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

**Start here** · Model: `art/meshy/characters/zombie_shambler.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_shambler_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_shambler_front.png`, `zombie_shambler_left.png`, `zombie_shambler_right.png` and `zombie_shambler_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_shambler.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_shambler_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of an infected man, a realistic zombie for a serious game, for building a 3D model: an ordinary adult man turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green eyes, a slack jaw showing a few blunt teeth and messy tufts of dark brown hair. He wears a torn, dirty off-white button shirt with a ragged hem, greyish-beige trousers and worn brown shoes. His shoulders are slightly hunched. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.75 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. Even with his hunched shoulders, he holds the A-pose. A blank, dazed stare, the jaw hanging slack.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_shambler_left.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same torn shirt, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the slightly hunched shoulders and the head pushed a little forward, the slack jaw, the tufts of hair, the torn shirt with its ragged hem, the trousers and the worn shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_shambler_right.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same torn shirt, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the slightly hunched shoulders and the head pushed a little forward, the slack jaw, the tufts of hair, the torn shirt with its ragged hem, the trousers and the worn shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_shambler_back.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same torn shirt, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his head with its messy tufts of dark brown hair; the back of the torn, dirty off-white shirt with its ragged hem; the greyish-beige trousers; the heels of his worn brown shoes; and the backs of his grey-green hands.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even light, no baked shadows, no outlines. Adult man, sickly desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow, slack jaw with a few blunt teeth, messy tufts of dark brown hair, slightly hunched. Torn dirty off-white button shirt with a ragged hem, greyish-beige trousers, worn brown shoes. No blood, no wounds.
```

### 5. Runner · `zombie_runner`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_runner.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_runner_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_runner_front.png`, `zombie_runner_left.png`, `zombie_runner_right.png` and `zombie_runner_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_runner.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_runner_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a fast, lean infected man, a realistic zombie for a serious game, for building a 3D model: a wiry, athletic young adult turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green eyes, short dark hair and a wide-open mouth. He wears a torn pale cream tank top with a ragged hem, faded grey-blue running shorts and worn white sneakers; his shins are bare. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.75 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. His mouth gapes wide open.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_runner_left.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same tank top, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the wiry build, the wide-open mouth in profile, the short dark hair, the tank top, the running shorts, the bare shins and the white sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_runner_right.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same tank top, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the wiry build, the wide-open mouth in profile, the short dark hair, the tank top, the running shorts, the bare shins and the white sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_runner_back.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same tank top, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his head with its short dark hair; the back of the torn cream tank top with its ragged hem, and his grey-green shoulders and arms; the grey-blue running shorts; the backs of his bare legs; and the heels of his worn white sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even light, no baked shadows, no outlines. Wiry athletic young man, sickly desaturated grey-green skin, glowing yellow-green eyes, short dark hair, wide-open mouth. Torn pale cream tank top with a ragged hem, faded grey-blue running shorts, bare shins, worn white sneakers. No blood, no wounds.
```

### 6. Bloater · `zombie_bloater`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_bloater.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_bloater_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the belly and back swollen and drum-tight, the blisters glowing lime-green and whole, not burst; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_bloater_front.png`, `zombie_bloater_left.png`, `zombie_bloater_right.png` and `zombie_bloater_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_bloater.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_bloater_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a "bloater", a grotesquely swollen infected man, a realistic zombie for a serious game, for building a 3D model: a heavy-set man swollen grotesquely by the infection: his belly and back are hugely distended and drum-tight, the stretched grey-green skin marbled with dark veins and dotted with about a dozen tight, glowing lime-green blisters. A bald head, the eyes clouded pale with a faint yellow-green glow, heavy arms, thick legs and bare, dirty feet. The rags of torn beige trousers are knotted round his waist. Realistic anatomy taken to a disturbing extreme: a real human body, but the swollen trunk is by far the biggest part of him. He is about 1.75 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. His thin arms angle out far enough to clear the huge round belly, with a gap of background between each arm and the belly. A slack, swollen face with heavy lids, the mouth closed.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_bloater_left.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same bloater zombie, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the hugely swollen belly and back bulging out in front and behind, the blisters over the curve, the bald head, the rags round his waist, and the thick legs and bare feet.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_bloater_right.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same bloater zombie, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the hugely swollen belly and back bulging out in front and behind, the blisters over the curve, the bald head, the rags round his waist, and the thick legs and bare feet.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_bloater_back.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same bloater zombie, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his bald head; the swollen back with its glowing lime-green blisters, as distended as the belly; the rags knotted round his waist; and the backs of his thick legs and his bare heels.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even light, no baked shadows, no outlines. Heavy-set man, belly and back hugely swollen and drum-tight, a dozen glowing lime-green blisters, sallow mottled grey-green skin with dark veins, bald head, pale clouded eyes with a faint yellow-green glow, thick legs, bare feet, torn beige trouser rags at the waist. No blood, no wounds.
```

### 7. Brute · `zombie_brute`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_brute.fbx` · Height 2.60 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_brute_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; far taller and broader than the other zombies would be, with open hands, not fists; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_brute_front.png`, `zombie_brute_left.png`, `zombie_brute_right.png` and `zombie_brute_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **2.60 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_brute.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_brute_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a "brute", a hulking infected giant, a realistic zombie for a serious game, for building a 3D model: a giant, far taller and wider than a normal man, with enormous shoulders, bulging neck muscles, huge forearms and big hands, and a small head with a heavy brow ridge and pale clouded eyes with a faint yellow-green glow. Sickly, desaturated grey-green skin. He wears faded blue-grey work overalls with chrome buttons on the bib over a torn cream work shirt with a ragged hem, and heavy brown work boots. Realistic anatomy on a giant scale: a real human body, about 2.6 m tall, with massive shoulders, arms and hands, a thick neck and heavy legs; the head looks small only beside the shoulders. He is about 2.60 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. His huge arms angle out wide enough to clear his bulky body, with a gap of background between each arm and his sides, and his big hands are open, not fists. A heavy, vacant scowl under the brow ridge, the mouth closed.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_brute_left.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same brute zombie in the same overalls, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the enormous shoulders, the small head pushed forward on the thick neck, the heavy brow ridge, the bib of the overalls with its chrome buttons, the torn shirt sleeve, the huge forearm and open hand, and the heavy work boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_brute_right.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same brute zombie in the same overalls, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: the enormous shoulders, the small head pushed forward on the thick neck, the heavy brow ridge, the bib of the overalls with its chrome buttons, the torn shirt sleeve, the huge forearm and open hand, and the heavy work boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_brute_back.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same brute zombie in the same overalls, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his small head and thick, bulging neck; the broad back of the torn cream work shirt; the crossed straps of the blue-grey overalls over it; the seat and legs of the overalls; and the heels of his heavy brown boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected giant, grim, not gory, true-to-life skin and fabric, even light, no baked shadows, no outlines. Far taller and wider than a man, enormous shoulders, bulging neck, huge forearms, small head with a heavy brow ridge, pale clouded eyes with a faint yellow-green glow, sickly desaturated grey-green skin. Faded blue-grey work overalls with chrome bib buttons, torn cream work shirt with a ragged hem, heavy brown work boots. No blood, no wounds.
```

## Vehicles

The cars, the Rust Saints' raider, tow rig and chopper, the semi and its trailer, and the roadside wreck: one landscape 2 by 2 sheet each, realistic and film-quality (the game adds its comic-book shading on top). Every brand is fictional, so the prompts describe shapes, never real makes or models, and give each its own grille, lights and lines. The wheels spin in the game; I swap them for the game's own after import.

### 8. Vance Stallion GT (Cal's car, a classic muscle coupe) · `vance_stallion_gt`

**Start here** · Save as `vance_stallion_gt_views.png` · 3:2 landscape · Upload: `L1_key_art.png` · Meshy target 15,000 triangles · Model: `art/meshy/cars/vance_stallion_gt.glb`

Note: Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after import, following your images: check that every grille is clear, evenly gridded and the same in all four views before you send them.

```text
Create a 3:2 landscape image.

Use the uploaded key art (L1_key_art.png) as the reference: draw exactly the car in it, the same design, length and proportions and every small detail (each rivet, rust patch, scratch, dent, strap and buckle), from all four sides; where the key art does not show a side, follow this description, and leave out the people and the scene. A model sheet for building a 3D model of an original American fastback muscle coupe of about 1970, from a fictional make: two long doors, a long flat hood, a fastback roof sloping in one smooth line down to a short rear deck, a long triangular rear side window behind each door, and a gentle crease along the top of each front fender. It is about 4.9 m long including its bull bar, 1.9 m wide (2.1 m across the mirrors) and 1.35 m tall to its roof (1.9 m to the top of the cans), on a 2.8 m wheelbase. Seen side-on, the distance between the wheel centres is four tyre-heights, there is about one and a third tyre-heights of car ahead of the front wheel's centre and about one and a half behind the rear wheel's centre, and the roof is two tyre-heights above the road: a long, low car, never stretched and never stubby. Deep cherry-red paint, sun-faded to a matte, chalky finish on the roof, hood and tops of the fenders and deeper red down the sides, covered in fine scratches and small chips showing grey primer. Rust: a ragged band of orange-brown rust along the bottom of both doors and the sills, rust flaking round the edges of all four wheel arches, and rust spots on the lower front corners behind the bumper. A thin film of road dust over everything, heavier low down. No stripes, decals, badges, emblems or lettering anywhere. Cal has armoured it by hand, all in dull dark-grey steel with an orange-brown rust bloom, showing weld beads, bolt heads and scrapes. Its parts, exactly: 1) a black steel tube bull bar, scuffed to bare metal on its edges: two upright tubes at the outer corners of the grille, rising from under the bumper (where they bend back to bolt to the chassis) to just above the grille, joined across the top of the grille by one straight tube, and from the top of each upright a short tube curving back along the top of the fender; 2) four round headlights in one row across the full width of the grille, all four behind one welded steel guard of small square mesh that covers the whole grille; 3) a chrome front bumper, pitted and slightly dented, with a blank, sun-bleached licence plate in its middle; under it, a rusty lower panel with one small amber parking lamp at each end; 4) on the hood, one raised scoop near the back of the hood with one wide rectangular opening at its front, and two flat steel straps running along the hood's two side edges from the windscreen to the nose, each with round rivet heads a hand's width apart; 5) six window grilles, each a square grid of flat dark steel bars (squares about 10 cm, a bar crossing every face behind it) welded at every crossing and set in a frame of flat steel strip with round rivet heads every hand's width all round, fitted inside its window frame a hand's width in front of the closed glass: one over the windscreen (the same square grid, never slats or louvres), one over each door window (its front edge slanted along the windscreen pillar), one over each long triangular rear side window, and one over the fastback rear window; 6) on each door, a chrome pull handle near its rear edge with a small round chrome key lock below it, and a chrome side mirror with a rounded rectangular head on a short stalk at the front corner, below the window; 7) one black steel tube roof rack: a basket of a lower and an upper rail joined by short posts, with rounded corners, on four flat steel feet bolted to the roof's edges with two bolts each, covering most of the roof; 8) on the rack, exactly two yellow pressed-steel diesel jerry cans, scuffed, dented and spotted with rust, each with the raised X pressed into its broad faces, three handles across its top and a black screw cap on a short spout at its top rear corner, standing upright one behind the other along the middle of the rack with their broad faces to the sides, each held by one brown leather strap with a steel buckle running over its top and down both broad faces to the rack; 9) beside the cans on the rack, Cal's luggage, lashed down with the same buckled brown leather straps: on the passenger side of the cans, a rolled olive-drab canvas tent tied in a long bundle (about 0.9 m long and as thick as a man's thigh) by two buckled straps, the ends of two grey tent poles poking out of its front end, lying front to back; on the driver's side of the cans, a weathered tan canvas duffel bag with brown leather handles and end patches (about 0.7 m long), lying front to back. The cans stand taller than both, so all three show from the side; nothing else is on the roof; 10) at the back, a small ducktail lip on the deck, a wide red tail light on each side in a recessed black panel, a pitted chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it; 11) four plain dark-grey steel wheels, each with a small domed chrome centre cap and five wheel nuts, on wide black tyres, worn and dusty. Nothing else is on it: no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no other bags or boxes, no stripes, no badges and no writing. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. What each view shows: the front view shows the bull bar with its uprights at the grille's corners, the one mesh guard over the whole grille with the four round headlights in a row behind it, the chrome bumper with its blank plate and the amber parking lamps below it, the scoop's wide opening, the two riveted straps along the hood's edges, the windscreen grille (a square grid) with the glass behind it, both mirrors, the roof rack, and the front can's narrow side with the rear can hidden behind it, the tent roll's front end with its two pole ends on one side of it and the duffel bag's end on the other. Each side view shows the whole car from bull bar to rear bumper at its true length: the long hood with its strap along the edge and the scoop, the door with its handle, key lock and mirror, the door-window grille and the long triangular rear-window grille in their riveted frames, the windscreen grille at an angle at the front of the cabin, the rust along the bottom of the door and round both arches, the steel wheels with their chrome centre caps, and on the roof rack both cans one behind the other, their broad faces with the pressed X toward us, each under its buckled brown strap, the black spout caps at their rear top corners, with the long tent roll (in the right side view, the passenger side) or the duffel bag (in the left side view, the driver's side) lying low beside them. The back view shows the fastback's rear-window grille, the ducktail lip, the wide tail lights in their black panel, the chrome bumper, the blank plate, the two exhaust tips, and the rear can's narrow side with its black spout cap on top, between the back end of the tent roll and the back end of the duffel bag. Every part and every detail is the same in every view, with the same number of each, and the paint has no stripes in any view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 9. Dominion Brigand (a 1970-style muscle coupe, a find) · `dominion_brigand`

Save as `dominion_brigand_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/dominion_brigand.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970-style American muscle coupe from a fictional make, with no badge, emblem or logo anywhere: a wide, low two-door hardtop, a long flat hood with a raised rectangular scoop standing up through it, a full-width recessed black grille with one round headlight set in each outer end, slim chrome bumpers, a long straight beltline with a gentle kick-up over the rear wheel, a short flat trunk with a full-width red tail-light panel, wide tyres and black steel wheels with chrome trim rings. Deep plum-purple paint with a single black stripe wrapping round the tail, sun-faded and dusty, the chrome pitted, a crack across one corner of the windscreen. It is about 4.9 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The black stripe wraps round the tail: it shows across the back view and along the rear of both side views. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 10. Meridian Kestrel (a 1969-style pony coupe, a find) · `meridian_kestrel`

Save as `meridian_kestrel_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/meridian_kestrel.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1969-style American pony coupe from a fictional make, with no badge, emblem or logo anywhere: a long hood with a raised cowl bulge at its back edge, a short rear deck with a small spoiler lip, a deep-set full-width black mesh grille with round headlights flush at its outer ends and a slim chrome bumper below, wide rear haunches, a sharp crease running back from the front wheel, square tail lights in a black panel, and five-slot steel wheels. Bright orange paint with two black stripes running over the hood and trunk, dusty and stone-chipped. It is about 4.8 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The two black stripes run up the middle of the hood in the front view and down the middle of the trunk in the back view. No fake vents on the sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 11. Coronet Skyliner (a sky-blue 1949 convertible, roof down) · `coronet_skyliner`

Save as `coronet_skyliner_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/coronet_skyliner.glb`

Note: The folding roof is added by script, so the image shows the car open.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original late-1940s American luxury convertible from a fictional make, with no badge, emblem or logo anywhere, its canvas top folded down: a long, rounded body with the front fenders flowing back into the doors, a tall chrome grille of fine vertical bars, round headlights set in the fronts of the fenders, a long chrome spear sweeping down each side, chrome bumpers with bullet-shaped guards, fender skirts over the rear wheels, wide whitewall tyres with chrome hubcaps, and a thin chrome-framed windscreen. Sky-blue paint, ivory leather bench seats front and back, a cream steering wheel with a chrome horn ring. Weathered but cared for. It is about 5.3 m long, 2 m wide and 1.4 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, the same on both sides. The folded top sits under a sky-blue boot behind the rear seat, so from the sides you look into the open cabin: the ivory bench seats and the steering wheel, with nobody in them. No round vents or portholes on the fenders. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside: the open cabin and its seats are empty. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 12. Stratos R9 (the supercar, a rare find) · `stratos_r9`

Save as `stratos_r9_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/stratos_r9.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original modern mid-engine V12 supercar from a fictional make, with no badge, emblem or logo anywhere: very low and very wide, a sharp angular wedge body, a short nose with slim horizontal light blades, a steeply raked windscreen flowing into a low cabin, two scissor doors (closed), huge angular air intakes cut into the flanks behind the doors, a glass engine cover over the V12 behind the cabin, a rear wing lying flat in its slot, four exhaust tips in a black diffuser, and large multi-spoke forged wheels with low tyres. Bright yellow paint with a black lower body and black roof, dusty and scuffed from the road but whole. It is about 4.8 m long, 2 m wide and 1.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Its doors are closed in every view. Its light blades, intakes and diffuser are its own design: no Y-shaped lights and no hexagon patterns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 13. Vance Thoroughbred (the last car, into Santa Monica) · `vance_thoroughbred`

Save as `vance_thoroughbred_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/vance_thoroughbred.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1969-style American fastback pony car from a fictional make, with no badge, emblem or logo anywhere: a long hood with a wide flat black scoop, a steep fastback roof with black slatted louvres over the rear window, a short deck with a small black rear wing, a black chin spoiler, a deep black mesh grille with two round headlights at its outer edges and two round driving lamps inside it, a sculpted indent ahead of each rear wheel, a bold black stripe along each flank at the height of the door handles, wide tyres and five-spoke wheels. Bright metallic-blue paint, clean under a fine layer of desert dust: the best car Cal has ever driven. It is about 4.8 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Its tail has one wide tail light on each side in a black panel, not three vertical lamps. The black flank stripe is the same on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 14. Hoshi Kite (compact, found on the road) · `hoshi_kite`

Save as `hoshi_kite_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/hoshi_kite.glb`

Note: Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after import, following your images: check that every grille is clear, evenly gridded and the same in all four views before you send them.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original compact four-door sedan in the style of an early-1990s Japanese economy car, from a fictional make: a plain black grille, and no badge, emblem or logo anywhere on the car. A low, rounded wedge body with a short sloping hood, small rectangular headlights with amber corner lamps, a short squared-off trunk, black plastic bumpers and plain grey steel wheels. Sun-faded burgundy paint, bleached almost pink on the roof and hood and deeper burgundy down the sides, with rust round the wheel arches and along the sills; the front-left fender is a replacement panel in matte grey primer. A previous owner armoured it by hand, all in dull dark-grey steel showing weld beads, bolt heads and scrapes. Window grilles on all four sides: each is a grid of solid, opaque flat steel bars welded in squares inside a frame of steel angle, bolted to the body round the window opening and standing about two fingers' width off the glass, with the glass intact behind it. One grille covers the windscreen (a wider grid, squares about 15 cm, so the driver can see out), one covers each of the four side windows (squares about 10 cm), and one covers the rear window (squares about 10 cm). Also a welded steel tube push bar bolted across the front bumper, square wire cages over both headlights, a riveted steel plate bolted flat over the hood, riveted steel strips along both sills, and bolted steel guards over the rear wheel-arch lips. A black roof rack carries a red jerry can and a strapped olive canvas tarp roll. A small lip spoiler on the trunk, a dented exhaust, and a blank, sun-bleached licence plate front and back. It is about 4.7 m long, 1.9 m wide and 1.8 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. What each view shows: the front view shows the windscreen grille (the widest grid) across the whole windscreen, the push bar, the two headlight cages and the plate on the hood, with the grey primer fender on the right-hand side of the picture (the car's own left). Each side view shows a grille over both side windows (the front door's and the rear door's), the windscreen grille seen at an angle at the front of the cabin and the rear-window grille at the back, the sill strips and the arch guards; in the left side view the front fender is the grey primer one, and in the right side view it is burgundy like the rest. The back view shows the rear-window grille, the tail lights, the lip spoiler, the dented exhaust and the blank plate. The grilles, push bar and cages are exactly the same in every view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 15. Ridgeback Outlaw 4x4 (pickup) · `ridgeback_outlaw`

Save as `ridgeback_outlaw_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/ridgeback_outlaw.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original lifted off-road pickup truck: a boxy two-door cab, high suspension, big knobby off-road tyres, a black steel front bumper with a winch in the middle, a roll bar behind the cab with two round lights facing forward, and an open bed holding two jerry cans. Faded olive-drab paint with mud splashes along the bottom. It is about 5.7 m long, 2.1 m wide and 2 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 16. Bulwark M7 (armoured truck) · `bulwark_m7`

Save as `bulwark_m7_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/bulwark_m7.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original armoured security truck: a tall, boxy, slab-sided armoured body with narrow slit windows, riveted steel plates, a heavy wedge ram bumper on the front, a roof hatch in the middle of the roof, and run-flat tyres on four big steel wheels. Slate blue-grey paint with scuffed edges. It is about 6.7 m long, 2.7 m wide and 2.9 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 17. Volta Arc (electric car) · `volta_arc`

Save as `volta_arc_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/volta_arc.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original small electric hatchback from the near future, but believable: a smooth body, a short sloping grille-less nose with a thin white full-width light bar above a closed lower panel, a raked windscreen, flush door handles, smooth aero wheel covers, and at the back a near-upright hatch with its own glass above a red full-width tail-light bar and a black lower diffuser. Pearl-white paint with a pale grey lower trim and a dusty road film along the bottom. It is about 4.3 m long, 1.9 m wide and 1.4 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The front and back views look clearly different: the front shows the raked windscreen and the white light bar over the closed nose; the back shows the hatch glass and the red tail-light bar. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 18. Pioneer Wanderer RV (motorhome) · `pioneer_wanderer`

Save as `pioneer_wanderer_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/pioneer_wanderer.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970s American motorhome: a boxy cream body with a rounded over-cab bunk, retro brown, orange and gold stripes along the sides, a side entry door, a rolled-up awning, a ladder up the back wall to a roof rack, small round headlights and chrome bumpers. Faded and dusty. It is about 8.9 m long, 2.7 m wide and 3.5 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The entry door and the rolled-up awning are on its right side only, so the left side view shows a plain striped wall with windows; the ladder climbs the back wall, on the left of the picture in the back view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 19. Halvorsen Titan 18 (semi tractor) · `halvorsen_titan18`

Save as `halvorsen_titan18_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/halvorsen_titan18.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original American long-nose semi truck tractor with no trailer: a long hood, a big chrome grille, tall twin chrome exhaust stacks, a sleeper cab, round chrome fuel tanks under the doors, and a fifth-wheel hitch on the back. Deep navy blue paint with a thin cream pinstripe. One steering axle at the front and two drive axles at the back with paired wheels. It is about 7.2 m long, 2.8 m wide and 4.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. One exhaust stack stands on each side behind the cab and one fuel tank sits under each door, so both side views match. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 20. Halvorsen trailer (53-foot box) · `halvorsen_trailer`

Save as `halvorsen_trailer_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/halvorsen_trailer.glb`

Note: The game hitches it to the Titan 18; the landing legs stand on the ground here so it is drawn level.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 53-foot box semi trailer on its own, with no truck: a tall plain white box with navy blue lower trim and corner posts, two rear axles, two landing-gear legs under the front end standing on the ground, and swing doors at the back. Slightly dusty. It is about 14 m long, 2.7 m wide and 4.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its front wall and landing legs, the back view at its swing doors; the two side views show its whole length, the front end to the left in the left side view and to the right in the right side view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

The wheels are round and read clearly as separate parts. The box sides are plain, free of lettering, logos and markings.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 21. Rust Saints Raider (gang car) · `rust_saints_raider`

Save as `rust_saints_raider_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_raider.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970s American sedan rebuilt as a road-gang raider car: rust-orange paint patched with grey primer, welded scrap steel plates on the doors, a steel cage over the side windows, short blunt spikes along the roof edge, a roof rack piled with tyres and junk, a side exhaust pipe, and a cow-catcher-style ram on the front. A painted crossed-wrenches symbol in white on the trunk lid, with no lettering. Rusty and dented but not burnt. It is about 5.4 m long, 2 m wide and 1.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The side exhaust pipe runs along its left side only. The crossed wrenches are on the trunk lid, so they show in the back view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 22. Rust Saints Tow Rig (the Level 3 boss) · `rust_saints_towrig`

Save as `rust_saints_towrig_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_towrig.glb`

Note: The hook moves in the game and the wheels spin; I split those off after import, so they stay part of the one model here.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1950s heavy tow truck rebuilt as a road-gang war rig: rust-brown paint, a rounded cab with steel armour plates welded over the side windows leaving narrow slits, short spikes on the roof and a roof light bar, tall exhaust stacks, big front fenders and a heavy plough-ram on the front. Behind the cab, a wrecker body with tool boxes and a swinging crane boom with yellow and black hazard stripes, a steel cable and a heavy hook. One large cylindrical yellow fuel tank exposed on each side of the chassis, and a big winch drum on the rear. Crossed wrenches painted in white on the armour of both doors, with no lettering. Four big wheels at the corners. It is about 9.4 m long, 2.9 m wide and 3.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The crane boom points back over the wrecker body, with the hook hanging at the rear; the yellow fuel tanks show in both side views. It is a real working truck: no face, eyes or mouth on the windscreen or grille. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 23. Rust Saints chopper · `rust_saints_bike`

Save as `rust_saints_bike_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_bike.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original custom chopper motorcycle for a road gang: a long raked front fork, tall ape-hanger handlebars, a V-twin engine with chrome exhaust pipes, a teardrop fuel tank in rust orange, a low seat with a sissy bar flying a small blank rust-orange pennant, a fat rear tyre and a crash bar at the front. It is about 2.4 m long, 0.84 m wide and 1.4 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at it head-on, the front wheel and forks in the middle, and the back view from behind; the two side views show its whole length, the front wheel to the left in the left side view and to the right in the right side view. Its chrome exhaust pipes run along its right side only: they show in the right side view and are mostly hidden behind the engine in the left side view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is riding it. Its two wheels are round and read clearly as separate parts. Every surface is free of lettering, badges and logos, and the pennant is plain. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 24. Burnt-out sedan (roadside wreck) · `wreck_sedan`

Save as `wreck_sedan_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_sedan.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned, burnt-out family sedan from beside a highway: scorched black, brown and rust-orange paint, the roof slightly crushed, all the windows gone, bare dark wheel rims with no tyres, sagging on its suspension, and dented panels. It is about 4.6 m long, 1.9 m wide and 1.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

## Props and buildings

The Route 66 kit: buildings, signs, landmarks, roadside props, pickups, trees and rocks. One 2 by 2 sheet each. The simple, thin or exact-size pieces stay scripted and have no sheet: `fence_segment`, `jersey_barrier`, `street_light`, `telephone_pole`, `route66_shield`, `oil_slick_decal`, `caltrops`, `radio_tower`, `corn_patch`.

### 25. Roadside giant · `roadside_giant`

Save as `roadside_giant_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/roadside_giant.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of an original roadside fibreglass statue of a cheerful mechanic, a classic roadside attraction: a big friendly man in a cap with a huge grin, wearing sky-blue coveralls, holding a giant wrench across his waist with both hands, standing on a short concrete plinth. Sun-faded paint, a little chipped. The cap and coveralls are plain, with no badge or name patch. It is about 3.1 m wide, 9 m tall and 2.1 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. The same statue, pose and colours in every view: the front view facing us, the back view from behind (the back of his cap and coveralls and the plinth), and both sides in profile, the giant wrench across his waist seen end-on, its jaw sticking out on one side and its handle on the other. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 26. Chrome diner · `diner`

Save as `diner_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/diner.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a long 1950s chrome roadside diner: a long, low body with rounded corners, wrapped in stainless-steel and red horizontal bands, a row of big windows along the front, a glass entrance vestibule in the middle of the front with a short flight of steps, a flat roof with a low parapet and a few round roof vents, and a smaller white kitchen block built onto the back. It is about 17 m wide, 5 m tall and 8.8 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. There is no sign on the building: its sign is a separate model. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 27. Diner sign · `diner_sign`

Save as `diner_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/diner_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall roadside diner sign on two steel poles: a big round board ringed with light bulbs at the top, over a smaller rectangular panel, painted red, cream and teal, both panels blank (no words). It is about 3.7 m wide, 7 m tall and 0.51 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 28. Motel wing · `motel_block`

Save as `motel_block_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/motel_block.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a one-storey 1950s roadside motel wing: a long row of eight room doors, each with a window beside it, under a long flat canopy on thin steel posts, a concrete walkway along the front, and pastel salmon and cream walls. It is about 25 m wide, 4.9 m tall and 9.8 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The back is a plain wall with a small window for each room; the ends are plain walls. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 29. Motel sign · `motel_sign`

Save as `motel_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/motel_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall vertical neon motel sign on two poles: a long upright teal board with a cream panel, a coloured neon-tube border and a big arrow at the top, the board itself blank (no words). It is about 3 m wide, 8.4 m tall and 0.58 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 30. Gas station · `gas_station`

Save as `gas_station_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/gas_station.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a small 1950s roadside gas station: a boxy white and cream building with a red band round the top, a door, a window and a garage bay, beside a flat red-and-white canopy on four posts over a pump island with two vintage pumps, all on a concrete forecourt. The canopy's edge and the building are blank, with no words. It is about 12 m wide, 5 m tall and 8.2 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. Seen from the front, the canopy and the pump island are on the left and the building on the right, set back a little. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 31. Gas pump · `gas_pump`

Save as `gas_pump_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/gas_pump.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a single vintage 1950s gas pump: a rounded-top body in faded red and cream, a round glass globe on top, a blank dial face behind glass, and a black hose and nozzle hanging on its side, on a small concrete base. It is about 0.85 m wide, 1.8 m tall and 0.55 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same object continued, in the same materials and colours. The hose and nozzle hang on its own left side, so they are on the right of the picture in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 32. Repair garage · `garage`

Save as `garage_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/garage.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a small-town auto repair garage: brick walls, a stepped false front above the entrance, a big roll-up door, an oil-stained concrete apron in front, and an old tyre leaning by the door. The false front is blank, with no sign lettering. It is about 10 m wide, 6 m tall and 12 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 33. Farmhouse · `farmhouse`

Save as `farmhouse_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/farmhouse.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a two-storey Midwestern farmhouse: white clapboard siding, a covered front porch on white posts, a steep grey roof and a brick chimney. It is about 9.8 m wide, 7.5 m tall and 7.7 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The chimney is at its left end as you face the porch. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 34. Red barn · `barn`

Save as `barn_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/barn.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a big red Midwestern barn with a gambrel roof, white trim, large double doors on its front gable end and a hayloft door above them. It is about 13 m wide, 9.4 m tall and 17 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The back gable end has the same shape, plainer, with a smaller pair of doors. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 35. Grain elevator · `grain_elevator`

Save as `grain_elevator_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/grain_elevator.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall concrete grain elevator: a cluster of round silos with a taller head house on top, in weathered grey concrete with streaks. It is about 8.5 m wide, 30 m tall and 8.1 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 36. Water tower · `water_tower`

Save as `water_tower_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/water_tower.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a small-town water tower: a round tank with a cone roof on four splayed steel legs with cross-bracing, a ladder up one leg to a catwalk round the tank, pale blue paint, the tank blank (no town name). It is about 6.6 m wide, 18 m tall and 6.6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 37. Farm windmill · `windmill`

Save as `windmill_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/windmill.glb`

Note: The fan spins in the game; I split it off after import, so it stays part of the one model here.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a classic American farm windmill: a tall lattice tower of weathered galvanised steel, a small platform at the top, and a many-bladed metal fan wheel with a tail vane behind it. It is about 3 m wide, 13 m tall and 3 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. The front view shows the fan wheel facing us as a full circle; the side views show the fan edge-on, with the tail vane sticking out behind the top of the tower; the back view shows the tail vane pointing at us in front of the back of the fan. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 38. Billboard · `billboard`

Save as `billboard_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/billboard.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a weathered roadside billboard: a big flat board on wooden posts with a catwalk along the bottom of its face, the face painted with a faded seaside sunset (a band of sea and a big setting sun), with no words. It is about 10 m wide, 7 m tall and 0.5 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 39. Scenic overlook sign · `overlook_sign`

Save as `overlook_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/overlook_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a wooden scenic-overlook sign on two posts: a routed brown board with a pale border, blank (no words). It is about 1.5 m wide, 2 m tall and 0.15 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 40. Junk roadblock · `roadblock_junk`

Save as `roadblock_junk_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/roadblock_junk.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a makeshift road barricade: two tilted concrete barriers, rusty oil drums, stacked old tyres and crossed wooden planks, piled in a long, low line. It is about 8.2 m wide, 2 m tall and 1.8 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 41. Tyre pile · `tire_pile`

Save as `tire_pile_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/tire_pile.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a loose pile of six old car tyres, worn and dusty. It is about 1.5 m wide, 0.98 m tall and 1.4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 42. Oil drum · `oil_drum`

Save as `oil_drum_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/oil_drum.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a dented, rusty 55-gallon steel oil drum in faded blue, with its ribs and lid rim. It is about 62 cm wide, 92 cm tall and 62 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 43. Fuel can (pickup) · `pickup_fuel_can`

Save as `pickup_fuel_can_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_fuel_can.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a red steel jerry can with its three-handle top and spout cap, slightly scuffed. It is about 39 cm wide, 45 cm tall and 22 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single small object on its own: show the whole of it from every side. It is flat: the front and back views show its broad faces, the side views its narrow edges. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 44. Car battery (pickup) · `pickup_part_battery`

Save as `pickup_part_battery_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_part_battery.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a heavy car battery: a black case, one red and one black terminal on top, and a carry handle. It is about 35 cm wide, 26 cm tall and 20 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single small object on its own: show the whole of it from every side. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 45. Salvage scrap (pickup) · `pickup_scrap`

Save as `pickup_scrap_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_scrap.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a small heap of salvage scrap: bent steel plates, a gear, a spring, a few bolts and a short pipe. It is about 88 cm wide, 41 cm tall and 72 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 46. Cottonwood tree · `tree_cottonwood`

Save as `tree_cottonwood_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/tree_cottonwood.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big Midwestern cottonwood tree: a thick grey trunk and a broad, rounded canopy of dense, real leaves in summer green. It is about 6.5 m wide, 9.4 m tall and 5.9 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 47. Dead tree · `tree_dead`

Save as `tree_dead_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/tree_dead.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a dead, leafless desert tree with a twisted grey trunk and gnarled bare branches. It is about 3 m wide, 6 m tall and 2.8 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 48. Roadside bush · `bush`

Save as `bush_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/bush.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a round, scrubby roadside bush of small, dense, dusty-green leaves. It is about 1.7 m wide, 0.97 m tall and 1.3 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It looks much the same from every side and is about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 49. Large rock · `rock_large`

Save as `rock_large_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/rock_large.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big, faceted red-sandstone boulder with faint layered bands. It is about 4.2 m wide, 2.9 m tall and 4.1 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is one boulder: its sides and back are the same rock continued, faceted all round, about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 50. Small rock · `rock_small`

Save as `rock_small_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/rock_small.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a small, faceted red-sandstone rock. It is about 1.5 m wide, 0.93 m tall and 1.3 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is one boulder: its sides and back are the same rock continued, faceted all round, about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

## Upgrades

The four car upgrades worth trying in Meshy, each shown on its own, not on a car, in the same realistic style as the vehicles. The rest stay scripted.

### 51. Plough blade · `plow_blade`

Save as `plow_blade_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/plow_blade.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a welded steel snow-plough blade made to bolt onto the front of a car: a wide, curved blade with bolted brackets on its back and scraped, dull grey paint. It is about 2.2 m wide, 0.76 m tall and 0.86 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The front view shows the curved face of the blade; the back view its bolted brackets. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 52. Spiked bumper · `spiked_bumper`

Save as `spiked_bumper_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/spiked_bumper.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a heavy welded steel front bumper bar studded with a row of short, blunt cone spikes, with two mounting brackets behind it. It is about 2 m wide, 0.28 m tall and 0.5 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The spikes point forward, at us in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 53. Roof spotlight · `roof_spotlight`

Save as `roof_spotlight_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/roof_spotlight.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big round roof-mounted spotlight on a swivel bracket and a flat base plate: a black housing, a chrome rim and a clear lens. It is about 50 cm wide, 42 cm tall and 40 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The lamp faces forward, its round lens towards us in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 54. Harpoon launcher · `harpoon_launcher`

Save as `harpoon_launcher_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/harpoon_launcher.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a roof-mounted harpoon launcher made from scrap: a steel tube on a swivel mount with a flat base, a barbed harpoon tip sticking out of the front of the tube, and a cable reel at the back. It is about 0.36 m wide, 0.29 m tall and 1.1 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The barbed tip points forward, at us in the front view; the cable reel is at the back. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

## Optional: story characters

Named in the story but not modelled yet. Make them only if you want them on screen; the heights are my suggestion.

### 55. "Saint Christopher", Rust Saints leader · `saint_christopher`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of him is in the game yet; 1.95 m is my suggested height.

**Optional** · Model: `art/meshy/characters/saint_christopher.fbx` · Height 1.95 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`saint_christopher_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the tow chain runs from his left shoulder to his right hip, the same way in every view.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Chain the wrong way: *Using the image you just made, make the tow chain run from his left shoulder down to his right hip (from the right of the picture to the left in the front view), and keep everything else the same.*
4. Save them as `saint_christopher_front.png`, `saint_christopher_left.png`, `saint_christopher_right.png` and `saint_christopher_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his tow chain crosses his body one way, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.95 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/saint_christopher.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `saint_christopher_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of the leader of a fictional road gang, for building a 3D model: a huge, barrel-chested man in his fifties with a thick grey beard and a bald head, welding goggles on a strap round his neck, a long rust-brown leather duster coat over oil-stained mechanic's coveralls, and a heavy steel tow chain worn across his chest like a sash, from his left shoulder down to his right hip. Big steel-toed boots and thick work gloves. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.95 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. In this front view the chain runs from his shoulder on the right-hand side of the picture down to his hip on the left. A stern, calm face, the mouth closed under the beard.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `saint_christopher_left.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long duster coat, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his bald head and thick grey beard in profile, the welding goggles hanging at his throat, the long duster coat falling to his calves over the coveralls, the tow chain, the steel-toed boots and the gloved near hand. This is his left side: the tow chain comes over his near shoulder.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `saint_christopher_right.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long duster coat, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his bald head and thick grey beard in profile, the welding goggles hanging at his throat, the long duster coat falling to his calves over the coveralls, the tow chain, the steel-toed boots and the gloved near hand. This is his right side: the tow chain wraps round his near hip.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `saint_christopher_back.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same long duster coat, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his bald head and thick neck; the long rust-brown duster coat falling to his calves, with a vent up the back; the tow chain crossing his back from his left shoulder (on the left of the picture) down to his right hip (on the right of the picture); the heels of his steel-toed boots; and the backs of his gloved hands.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Huge barrel-chested man in his fifties, bald head, thick grey beard, welding goggles round his neck, long rust-brown leather duster coat over oil-stained mechanic's coveralls, heavy steel tow chain across the chest from left shoulder to right hip, big steel-toed boots, thick work gloves. No text.
```

### 56. Dr. Amara Kessler · `dr_kessler`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of her is in the game yet; 1.68 m is my suggested height.

**Optional** · Model: `art/meshy/characters/dr_kessler.fbx` · Height 1.68 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`dr_kessler_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in an A-pose: straight, angled about 45 degrees down and away from her body, with a clear gap of background between each arm and her sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.*
4. Save them as `dr_kessler_front.png`, `dr_kessler_left.png`, `dr_kessler_right.png` and `dr_kessler_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.68 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/dr_kessler.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `dr_kessler_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of a virologist in her late forties, for building a 3D model: a tired but steady woman with dark skin and short, grey-streaked natural hair, round glasses, a rumpled white lab coat hanging open over a teal sweater, grey trousers, sensible black shoes, and a radio headset resting round her neck. The lab coat has plain pockets and no badge. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. She is about 1.68 m tall.

She faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms straight, angled about 45 degrees down and away from her body, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; her head level, looking straight ahead. A tired but steady, calm face, the mouth closed.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `dr_kessler_left.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same woman in the same white lab coat, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and her far arm hidden behind her body. Show her profile clearly: her round glasses and short natural hair in profile, the headset round her neck, the rumpled lab coat hanging open over the teal sweater, the coat's pocket, the grey trousers and the black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `dr_kessler_right.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same woman in the same white lab coat, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and her far arm hidden behind her body. Show her profile clearly: her round glasses and short natural hair in profile, the headset round her neck, the rumpled lab coat hanging open over the teal sweater, the coat's pocket, the grey trousers and the black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `dr_kessler_back.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same woman in the same white lab coat, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from her body with a clear gap of background between each arm and her sides, hands open with the fingers together and their backs towards us.

Show her back clearly: the back of her head with its short, grey-streaked natural hair; the band of the radio headset at the back of her neck; the plain back of the rumpled white lab coat, with a vent and a half-belt; the grey trousers; and the heels of her black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Woman in her late forties, dark skin, short grey-streaked natural hair, round glasses, radio headset round her neck, rumpled white lab coat open over a teal sweater, grey trousers, sensible black shoes. No text, no badges.
```

### 57. "Bishop" Varga · `bishop_varga`

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of him is in the game yet; 1.88 m is my suggested height.

**Optional** · Model: `art/meshy/characters/bishop_varga.fbx` · Height 1.88 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`bishop_varga_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in the A-pose, arms straight and about 45 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand open, a thumb and four fingers held together; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the bandolier runs from his right shoulder to his left hip, the same way in every view.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in an A-pose: straight, angled about 45 degrees down and away from his body, with a clear gap of background between each arm and his sides, hands open with the fingers held together. Keep everything else the same.* Hands wrong: *Using the image you just made, give each hand a thumb and four separate fingers, open and held together, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Bandolier the wrong way: *Using the image you just made, make the bandolier run from his right shoulder down to his left hip (from the left of the picture to the right in the front view), and keep everything else the same.*
4. Save them as `bishop_varga_front.png`, `bishop_varga_left.png`, `bishop_varga_right.png` and `bishop_varga_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his bandolier crosses his body one way, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: open hands with a separate thumb, no fingers fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.88 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/bishop_varga.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `bishop_varga_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a charismatic desert warlord in his forties, for building a 3D model: a tall, lean man with olive skin, a neat black beard and slicked-back black hair. He wears a long sand-coloured coat with turquoise stitching over a black shirt, a bandolier of old radio valves and keys across his chest from his right shoulder down to his left hip, polished tan boots and a sun-faded red scarf round his neck. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.88 m tall.

He faces the viewer squarely and stands in a symmetrical A-pose, the pose Meshy's auto-rigging needs: upright, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms straight, angled about 45 degrees down and away from his body, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands open and flat, the fingers straight and held together, thumbs relaxed, palms facing down and in; his head level, looking straight ahead. In this front view the bandolier runs from his shoulder on the left-hand side of the picture down to his hip on the right. A confident, calm face with a faint smile, the mouth closed.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `bishop_varga_left.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his slicked-back hair and neat beard in profile, the faded red scarf, the long sand-coloured coat with its turquoise stitching falling to his calves, the bandolier, and the polished tan boots. This is his left side: the bandolier crosses his near hip.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `bishop_varga_right.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm straight and angled down and out from the shoulder with its hand open and the fingers together, and his far arm hidden behind his body. Show his profile clearly: his slicked-back hair and neat beard in profile, the faded red scarf, the long sand-coloured coat with its turquoise stitching falling to his calves, the bandolier, and the polished tan boots. This is his right side: the bandolier comes over his near shoulder.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `bishop_varga_back.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms straight and angled about 45 degrees down and away from his body with a clear gap of background between each arm and his sides, hands open with the fingers together and their backs towards us.

Show his back clearly: the back of his slicked-back black hair; the knot of the faded red scarf; the long sand-coloured coat with turquoise stitching along its seams and hem; the bandolier strap crossing his back from his right shoulder (on the right of the picture) down to his left hip (on the left of the picture); and the heels of his polished tan boots.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Tall lean man in his forties, olive skin, neat black beard, slicked-back black hair, long sand-coloured coat with turquoise stitching over a black shirt, bandolier of old radio valves and keys from right shoulder to left hip, sun-faded red scarf, polished tan boots. No text.
```

