# One Last Drive — 3D view prompts for Gemini (for Meshy)

The same assets and file names as [the ChatGPT sheet](prompt-sheet-3d.md), worded for Gemini's image model: a stated job for every uploaded image, flowing sentences, and the shape asked for in words. Every prompt describes an asset from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md) in full, for building its 3D model in Meshy from four views. The web version has copy buttons, a ChatGPT/Gemini switch, a checklist, and a tool that cuts a finished sheet into the four views Meshy wants.

## How to use it

1. **Look images first** (the top group, and [look-sheet.md](look-sheet.md)): cinematic Route 66 scenes that set the realistic look. Make L1 first; every asset should match it.
2. Start one Gemini chat per group (people, zombies, vehicles, props and upgrades). If you like, paste the style primer from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md#2-style-primer-paste-once-at-the-start-of-each-chat) first; every prompt here carries the same style rules anyway.
3. **People and zombies:** make the front view first (upload nothing), then the left, right and back views in the same chat, one per message, each time uploading the front view. Save them as `<name>_front.png`, `<name>_left.png`, `<name>_right.png` and `<name>_back.png` in `art/references/`.
4. **Everything else:** paste the prompt (upload nothing, unless its card names a file: Cal's car uploads L1) and save the image as `<name>_views.png` in `art/references/`. Regenerate it if a view is missing, mirrored wrongly (the left side view faces left, the right side view faces right), cropped, or has outlines, shadows, labels or a coloured background.
5. If the shape comes out wrong, reply: *Make this same image in a 3:2 landscape shape* (or the shape shown).
6. **Trees, plants, crops and rocks:** the rocks, the hay bale and the trees' shapes are view sheets like the props. The rest are photo sheets on magenta: paste the prompt (upload the sheet its card names, if any), check that the background is one flat magenta with sharp edges and no sunlight on the plant, and save it with the name shown in `art/references/nature/`. Commit them or upload them in the chat: I cut them out and build them into the trees, bushes, corn and verges.
7. **Ground (soil, gravel and grass):** the ground tiles are seen straight down and must repeat without a seam: before you save one, check that it has no horizon, no sun or cast shadows, no single thing that stands out, and edges that would meet if it were laid beside itself (regenerate it if not, or ask: *Make the edges continue into each other so it tiles seamlessly, and keep everything else the same*). Save each with the name shown in `art/references/ground/`. The grass tufts are photo sheets on magenta like the grasses above.
8. Cut each sheet into `<name>_front.png`, `<name>_left.png`, `<name>_right.png` and `<name>_back.png` (the web version does it) and keep them beside it in `art/references/`.
9. In Meshy, **Image to 3D** with several images (multi-image to 3D): give it the four views, each in its slot (front, left, right, back), with the settings under *Meshy settings*. People and zombies are then rigged (**Animate** > **Rig**, Humanoid, with their height).
10. Export GLB with the texture inside (rigged people and zombies: FBX), named after the model (`vance_stallion_gt.glb`, `june.fbx`), and commit it under `art/meshy/<kit>/` (`characters`, `cars`, `route66`, `upgrades`), not under `Assets/`, or upload it in the chat with the images you made it from. Start with one of each (Cal or June, the shambler, the Vance Stallion GT) so the whole path can be checked in the game first.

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

101 images: 13 people and zombies with four view prompts each (3 people, 7 zombies, 3 optional story characters), 54 2 by 2 sheets (21 vehicles, 21 props and buildings, 8 trees, plants and rocks, 4 upgrades), and 34 photo sheets of leaves, bark, crops, grasses and the ground. Start with the four marked **Start here** (Cal, June, the shambler and the Vance Stallion GT, Cal's car).

Where they stand: 38 in the game from your Meshy models, 8 built from parts after their sheets, 3 grown in Blender, 12 scripted stand-ins, 33 images made, waiting to be built in, 7 not made yet. Each asset says which below; the prompts of the ones in the game from Meshy describe them as delivered.

Kept scripted, with no sheet (Meshy won't do them better): `fence_segment`, `jersey_barrier`, `street_light`, `telephone_pole`, `route66_shield`, `oil_slick_decal`, `caltrops`, `radio_tower`, `corn_patch`, and the upgrades `armor_plate_l`, `armor_plate_r`, `cage_windows`, `caltrop_dropper`, `nitrous_tanks`, `oil_dropper`, `reinforced_grille`, `smoke_canister`, `turbo_scoop`. Built from parts with no sheet (the towns' and farms' pieces): `grain_bin`, `stave_silo`, `machine_shed`, `yard_light`, `wind_turbine`, `pumpjack`, `store_brick`, `store_buff`, `store_corner`, `store_low`, `house_bungalow`, `house_foursquare`, `church`.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/cal.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

**Start here** · Model: `art/meshy/characters/cal.fbx` · Height 1.80 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`cal_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the jacket open over the white T-shirt, the driving gloves on both hands.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.*
4. Save them as `cal_front.png`, `cal_left.png`, `cal_right.png` and `cal_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.80 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/cal.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `cal_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of the game's hero, a former stunt driver, for building a 3D model: a lean, wiry man of 41, calm and watchful, with an original face of his own that does not resemble any real actor or famous person. Tan skin, short dark hair swept back with grey at the temples, and a five o'clock shadow along his jaw. He wears a worn brown leather jacket hanging open over a plain white T-shirt, a dark leather belt with a small square chrome buckle, dark indigo jeans, scuffed dark brown leather work boots and dark brown leather driving gloves. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.80 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. A calm face with a dry, tired half-smile, the mouth closed.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `cal_left.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same open leather jacket, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his short swept-back hair with the grey at the temple, his ear, the stubbled jaw and the dry half-smile; the open leather jacket hanging from his shoulder, with the white T-shirt showing at the front; the belt with its chrome buckle at the front; the dark indigo jeans; the scuffed work boots; and the driving glove on his near hand.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `cal_right.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same open leather jacket, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his short swept-back hair with the grey at the temple, his ear, the stubbled jaw and the dry half-smile; the open leather jacket hanging from his shoulder, with the white T-shirt showing at the front; the belt with its chrome buckle at the front; the dark indigo jeans; the scuffed work boots; and the driving glove on his near hand.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `cal_back.png`

1:1 square · Upload: `cal_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same open leather jacket, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/june.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Note: Her red sketchbook stays a separate scripted prop (`Prop.Sketchbook`), so it is left out of the images; I re-attach it after import.

**Start here** · Model: `art/meshy/characters/june.fbx` · Height 1.40 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`june_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text; her hands empty (no sketchbook); three wooden toggles and two pockets on the front, the hood bunched behind the neck.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from her body, with a clear gap of background between each arm and her sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax her hands so they hang naturally at rest: each palm turned in towards her thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Something in her hands: *Using the image you just made, take everything out of her hands, so they are open and empty, and keep everything else the same.*
4. Save them as `june_front.png`, `june_left.png`, `june_right.png` and `june_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.40 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/june.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig, and re-attach her sketchbook.

#### Front · `june_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of the girl who rides with the hero, for building a 3D model: a brave, curious ten-year-old girl, tall for her age with an older child's face (not a little child), with brown skin, rosy cheeks, bright eyes and a big round puff of dark curly hair on top of her head, held with a yellow hair tie. She wears a bright sunflower-yellow raincoat cut in an A-line that flares out to just above her knees, with three wooden toggle buttons down the front, two patch pockets at the hips and the hood bunched behind her neck; plum-purple leggings; and white sneakers with a red stripe along each side. Realistic proportions for a ten-year-old child: a natural face and hands, slim arms and legs, and a coat and leggings that fold like real cloth. She is about 1.40 m tall.

She faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms hanging loosely, angled about 40 degrees down and away from her body with the elbows very slightly bent, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands relaxed and natural, as if hanging at rest: palms turned in towards her thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; her shoulders relaxed and her head level, looking straight ahead. Her hands are empty: no sketchbook, bag or anything else in them. A calm, friendly, curious face with the mouth closed.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `june_left.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: her round cheek, small nose and closed mouth; the big round puff of curly hair with the yellow hair tie at its base; the hood bunched at the back of her neck; the raincoat flaring from her shoulders to just above the knee, the toggle buttons along its front edge and the patch pocket on her near hip; the plum-purple leggings; the white sneaker with its red stripe; and her empty near hand.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `june_right.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: her round cheek, small nose and closed mouth; the big round puff of curly hair with the yellow hair tie at its base; the hood bunched at the back of her neck; the raincoat flaring from her shoulders to just above the knee, the toggle buttons along its front edge and the patch pocket on her near hip; the plum-purple leggings; the white sneaker with its red stripe; and her empty near hand.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `june_back.png`

1:1 square · Upload: `june_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this girl, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same girl in the same yellow raincoat, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from her body with a clear gap of background between each arm and her sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/gang_rider.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/gang_rider.fbx` · Height 1.80 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`gang_rider_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the spiked pad on his left shoulder only, in every view (on the right of the picture from the front, on the left from behind); the back patch is two crossed white wrenches with no letters.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Pad on the wrong shoulder: *Using the image you just made, put the spiked steel pad on his left shoulder only (on the right of the picture in the front view), with plain T-shirt sleeve on his right shoulder, and keep everything else the same.* Letters on the patch: *Using the image you just made, make the back patch two crossed white wrenches on rust orange, with no letters, and keep everything else the same.*
4. Save them as `gang_rider_front.png`, `gang_rider_left.png`, `gang_rider_right.png` and `gang_rider_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his spiked pad is on one shoulder only, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.80 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/gang_rider.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `gang_rider_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a road-gang biker from a fictional gang, for building a 3D model: a broad-shouldered man with pale skin, dark stubble on his shaved sides and a short, spiky rust-orange mohawk, aviator goggles pushed up on his forehead, and a rust-orange bandana tied over his nose and mouth. He wears a dark brown leather vest with rust-orange paint smears over a dark grey T-shirt, blue jeans, a black belt and black boots. On his left shoulder only, a riveted steel shoulder pad with three short blunt spikes; his right shoulder is plain T-shirt sleeve. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.80 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. The spiked pad is on his own left shoulder, so in this front view it is on the right-hand side of the picture. His eyes are calm and level above the bandana.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `gang_rider_left.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same biker in the same leather vest, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the mohawk in profile, the goggles on his forehead, the knot of the bandana at the back of his head, the leather vest over the grey T-shirt, the belt, the jeans and the black boots. This is his left side, so the riveted steel pad sits on his near shoulder, its three short blunt spikes in profile.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `gang_rider_right.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same biker in the same leather vest, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the mohawk in profile, the goggles on his forehead, the knot of the bandana at the back of his head, the leather vest over the grey T-shirt, the belt, the jeans and the black boots. This is his right side: his near shoulder is plain T-shirt sleeve, and at most the tips of the spikes on the pad on his far (left) shoulder peep over the top.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `gang_rider_back.png`

1:1 square · Upload: `gang_rider_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this biker, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same biker in the same leather vest, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

The four zombie types and their variants (the waitress, the student and the gas station attendant), never gory, made the same way as the people.

### 4. Shambler · `zombie_shambler`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_shambler.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

**Start here** · Model: `art/meshy/characters/zombie_shambler.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_shambler_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_shambler_front.png`, `zombie_shambler_left.png`, `zombie_shambler_right.png` and `zombie_shambler_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_shambler.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_shambler_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of an infected man, a realistic zombie for a serious game, for building a 3D model: an ordinary adult man turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green eyes, a slack jaw showing a few blunt teeth and messy tufts of dark brown hair. He wears a torn, dirty off-white button shirt with a ragged hem, greyish-beige trousers and worn brown shoes. His shoulders are slightly hunched. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.75 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. Even with his hunched shoulders, he holds the A-pose. A blank, dazed stare, the jaw hanging slack.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_shambler_left.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same torn shirt, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the slightly hunched shoulders and the head pushed a little forward, the slack jaw, the tufts of hair, the torn shirt with its ragged hem, the trousers and the worn shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_shambler_right.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same torn shirt, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the slightly hunched shoulders and the head pushed a little forward, the slack jaw, the tufts of hair, the torn shirt with its ragged hem, the trousers and the worn shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_shambler_back.png`

1:1 square · Upload: `zombie_shambler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same torn shirt, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_runner.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_runner.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_runner_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_runner_front.png`, `zombie_runner_left.png`, `zombie_runner_right.png` and `zombie_runner_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_runner.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_runner_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a fast, lean infected man, a realistic zombie for a serious game, for building a 3D model: a wiry, athletic young adult turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green eyes, short dark hair and a wide-open mouth. He wears a torn pale cream tank top with a ragged hem, faded grey-blue running shorts and worn white sneakers; his shins are bare. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.75 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. His mouth gapes wide open.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_runner_left.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same tank top, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the wiry build, the wide-open mouth in profile, the short dark hair, the tank top, the running shorts, the bare shins and the white sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_runner_right.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same tank top, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the wiry build, the wide-open mouth in profile, the short dark hair, the tank top, the running shorts, the bare shins and the white sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_runner_back.png`

1:1 square · Upload: `zombie_runner_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same tank top, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_bloater.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_bloater.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_bloater_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the belly and back swollen and drum-tight, the blisters glowing lime-green and whole, not burst; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_bloater_front.png`, `zombie_bloater_left.png`, `zombie_bloater_right.png` and `zombie_bloater_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_bloater.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_bloater_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a "bloater", a grotesquely swollen infected man, a realistic zombie for a serious game, for building a 3D model: a heavy-set man swollen grotesquely by the infection: his belly and back are hugely distended and drum-tight, the stretched grey-green skin marbled with dark veins and dotted with about a dozen tight, glowing lime-green blisters. A bald head, the eyes clouded pale with a faint yellow-green glow, heavy arms, thick legs and bare, dirty feet. The rags of torn beige trousers are knotted round his waist. Realistic anatomy taken to a disturbing extreme: a real human body, but the swollen trunk is by far the biggest part of him. He is about 1.75 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. His thin arms angle out far enough to clear the huge round belly, with a gap of background between each arm and the belly. A slack, swollen face with heavy lids, the mouth closed.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_bloater_left.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same bloater zombie, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the hugely swollen belly and back bulging out in front and behind, the blisters over the curve, the bald head, the rags round his waist, and the thick legs and bare feet.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_bloater_right.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same bloater zombie, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the hugely swollen belly and back bulging out in front and behind, the blisters over the curve, the bald head, the rags round his waist, and the thick legs and bare feet.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_bloater_back.png`

1:1 square · Upload: `zombie_bloater_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this bloater zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same bloater zombie, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_brute.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_brute.fbx` · Height 2.60 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_brute_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; far taller and broader than the other zombies would be, with relaxed hands, not fists; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_brute_front.png`, `zombie_brute_left.png`, `zombie_brute_right.png` and `zombie_brute_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **2.60 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_brute.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_brute_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a "brute", a hulking infected giant, a realistic zombie for a serious game, for building a 3D model: a giant, far taller and wider than a normal man, with enormous shoulders, bulging neck muscles, huge forearms and big hands, and a small head with a heavy brow ridge and pale clouded eyes with a faint yellow-green glow. Sickly, desaturated grey-green skin. He wears faded blue-grey work overalls with chrome buttons on the bib over a torn cream work shirt with a ragged hem, and heavy brown work boots. Realistic anatomy on a giant scale: a real human body, about 2.6 m tall, with massive shoulders, arms and hands, a thick neck and heavy legs; the head looks small only beside the shoulders. He is about 2.60 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. His huge arms angle out wide enough to clear his bulky body, with a gap of background between each arm and his sides, and his big hands hang relaxed, the fingers gently curled, not fists. A heavy, vacant scowl under the brow ridge, the mouth closed.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_brute_left.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same brute zombie in the same overalls, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the enormous shoulders, the small head pushed forward on the thick neck, the heavy brow ridge, the bib of the overalls with its chrome buttons, the torn shirt sleeve, the huge forearm and relaxed hand, and the heavy work boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_brute_right.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same brute zombie in the same overalls, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the enormous shoulders, the small head pushed forward on the thick neck, the heavy brow ridge, the bib of the overalls with its chrome buttons, the torn shirt sleeve, the huge forearm and relaxed hand, and the heavy work boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_brute_back.png`

1:1 square · Upload: `zombie_brute_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this brute zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same brute zombie in the same overalls, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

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

### 8. Runner, a young woman · `zombie_student`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_student.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_student.fbx` · Height 1.65 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_student_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text; the backpack on both shoulders and the hood down, in every view; no print or writing on the hoodie; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from her body, with a clear gap of background between each arm and her sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax her hands so they hang naturally at rest: each palm turned in towards her thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_student_front.png`, `zombie_student_left.png`, `zombie_student_right.png` and `zombie_student_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.65 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_student.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_student_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of a fast, lean infected young woman, a realistic zombie for a serious game, for building a 3D model: a slim young woman of about 19 turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green eyes and long dark brown hair in a loose ponytail coming undone, a few strands falling across her face. She wears an oversized faded maroon hoodie with no print, its hood down, torn at one cuff and along the hem; a small faded dark-green backpack on both shoulders; ripped light-blue jeans; and worn grey canvas sneakers. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. She is about 1.65 m tall.

She faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms hanging loosely, angled about 40 degrees down and away from her body with the elbows very slightly bent, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands relaxed and natural, as if hanging at rest: palms turned in towards her thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; her shoulders relaxed and her head level, looking straight ahead. Her mouth hangs half open, the eyes blank.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_student_left.png`

1:1 square · Upload: `zombie_student_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same maroon hoodie, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: the slim build, the head tipped a little forward, the half-open mouth in profile, the ponytail falling down her back, the oversized maroon hoodie with its hood down, the backpack on her back, the ripped jeans and the grey canvas sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_student_right.png`

1:1 square · Upload: `zombie_student_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same maroon hoodie, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: the slim build, the head tipped a little forward, the half-open mouth in profile, the ponytail falling down her back, the oversized maroon hoodie with its hood down, the backpack on her back, the ripped jeans and the grey canvas sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_student_back.png`

1:1 square · Upload: `zombie_student_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same maroon hoodie, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from her body with a clear gap of background between each arm and her sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show her back clearly: the back of her head with the loose dark brown ponytail; the hood of the maroon hoodie lying down between her shoulders; the small dark-green backpack on both shoulders; the backs of the ripped light-blue jeans; and the heels of her grey canvas sneakers.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected young woman, grim, not gory, true-to-life skin and torn fabric, even light, no baked shadows, no outlines. Slim woman of about 19, sickly desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow, long dark brown hair in a loose ponytail coming undone, mouth half open. Oversized faded maroon hoodie with no print, torn at one cuff and the hem, small faded dark-green backpack, ripped light-blue jeans, worn grey canvas sneakers. No blood, no wounds, no text.
```

### 9. Shambler, a woman · `zombie_waitress`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_waitress.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_waitress.fbx` · Height 1.68 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_waitress_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text; the apron's bow at the back, its pocket at the front; the name badge blank, with no writing; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from her body, with a clear gap of background between each arm and her sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax her hands so they hang naturally at rest: each palm turned in towards her thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_waitress_front.png`, `zombie_waitress_left.png`, `zombie_waitress_right.png` and `zombie_waitress_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.68 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_waitress.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_waitress_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of an infected woman, a realistic zombie for a serious game, for building a 3D model: a woman of about 45 turned zombie, a roadside-diner waitress, with sickly, desaturated grey-green skin, glowing yellow-green eyes and greying auburn hair in a bun coming loose, strands hanging by her face. She wears a faded mint-green waitress dress with short sleeves, a white collar and a row of white buttons down the front; a grubby white apron tied at the waist, with a small front pocket; a blank name badge on her chest; beige tights laddered at both knees; and worn white work shoes. Her shoulders are slightly hunched. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. She is about 1.68 m tall.

She faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms hanging loosely, angled about 40 degrees down and away from her body with the elbows very slightly bent, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands relaxed and natural, as if hanging at rest: palms turned in towards her thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; her shoulders relaxed and her head level, looking straight ahead. Even with her hunched shoulders, she holds the A-pose. A slack, vacant stare, the mouth slightly open.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_waitress_left.png`

1:1 square · Upload: `zombie_waitress_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same diner uniform, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: the slightly hunched shoulders and the head pushed a little forward, the loose bun and the stray strands, the slack mouth in profile, the mint dress with its white collar, the apron tied at the waist with its bow at the back, the laddered tights and the white work shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_waitress_right.png`

1:1 square · Upload: `zombie_waitress_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same diner uniform, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: the slightly hunched shoulders and the head pushed a little forward, the loose bun and the stray strands, the slack mouth in profile, the mint dress with its white collar, the apron tied at the waist with its bow at the back, the laddered tights and the white work shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_waitress_back.png`

1:1 square · Upload: `zombie_waitress_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same diner uniform, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from her body with a clear gap of background between each arm and her sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show her back clearly: the back of her head with the loose greying auburn bun; the plain back of the mint dress; the apron's ties knotted in a bow at the small of her back; the beige tights; and the heels of her white work shoes.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected woman, grim, not gory, true-to-life skin and worn fabric, even light, no baked shadows, no outlines. Woman of about 45, sickly desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow, greying auburn hair in a loose bun, slack mouth, slightly hunched. Faded mint-green diner waitress dress with short sleeves, white collar and white buttons, grubby white apron with a front pocket, blank name badge, beige tights laddered at both knees, worn white work shoes. No blood, no wounds, no text.
```

### 10. Shambler, the gas station attendant · `zombie_attendant`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/characters/zombie_attendant.fbx`). The prompt describes it as delivered, for a remake.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey.

Model: `art/meshy/characters/zombie_attendant.fbx` · Height 1.75 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`zombie_attendant_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the fuel nozzle in his right hand, with its short torn hose; the name patch blank, with no writing; nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Anything gory: *Using the image you just made, remove any blood, wounds or bones, so the skin is whole and grey-green, and keep everything else the same.*
4. Save them as `zombie_attendant_front.png`, `zombie_attendant_left.png`, `zombie_attendant_right.png` and `zombie_attendant_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.75 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/zombie_attendant.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `zombie_attendant_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of an infected man, a realistic zombie for a serious game, for building a 3D model: a man of about 40 turned zombie, a roadside gas station attendant, with sickly, desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow and short dark hair under a faded red work cap. He wears a red short-sleeved work shirt with a white stripe across the chest and a blank name patch, torn at the hem and half untucked; faded blue jeans worn through at one knee; a plain leather belt; and scuffed brown work boots. In his right hand he still grips a fuel-pump nozzle trailing a short length of torn black hose. His shoulders sag forward. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.75 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. Even holding the nozzle, he keeps the A-pose: the nozzle hangs from his right hand, pointing down. A slack, vacant stare, the mouth hanging open.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `zombie_attendant_left.png`

1:1 square · Upload: `zombie_attendant_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same gas station uniform, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the sagging shoulders and the head pushed a little forward under the red cap, the slack mouth in profile, the red work shirt with its white stripe, the torn hem, the jeans and the work boots. This is his left side: his empty left hand hangs nearest us.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `zombie_attendant_right.png`

1:1 square · Upload: `zombie_attendant_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same zombie in the same gas station uniform, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: the sagging shoulders and the head pushed a little forward under the red cap, the slack mouth in profile, the red work shirt with its white stripe, the torn hem, the jeans and the work boots. This is his right side: the fuel nozzle and its torn hose hang from his near hand.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `zombie_attendant_back.png`

1:1 square · Upload: `zombie_attendant_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this zombie, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same zombie in the same gas station uniform, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show his back clearly: the back of the red cap and his neck; the plain back of the red work shirt, half untucked; the jeans and belt; and the heels of his work boots.

The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow, so they read against any background.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality infected man, grim, not gory, true-to-life skin and worn fabric, even light, no baked shadows, no outlines. Gas station attendant of about 40, sickly desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow, faded red work cap, red short-sleeved work shirt with a white chest stripe and blank name patch, torn hem, faded jeans, work boots, a fuel nozzle with torn hose in his right hand. No blood, no wounds, no text.
```

## Vehicles

The cars, the Rust Saints' raider, tow rig and chopper, the semi and its trailer, and the roadside wrecks: one landscape 2 by 2 sheet each, realistic and film-quality (the game adds its comic-book shading on top). Every brand is fictional, so the prompts describe shapes, never real makes or models, and give each its own grille, lights and lines. The wheels spin in the game; I swap them for the game's own after import.

### 11. Vance Stallion GT (Cal's car, a classic muscle coupe) · `vance_stallion_gt`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/vance_stallion_gt.glb`). The prompt describes it as delivered, for a remake.

**Start here** · Save as `vance_stallion_gt_views.png` · 3:2 landscape · Upload: `L1_key_art.png` · Meshy target 15,000 triangles · Model: `art/meshy/cars/vance_stallion_gt.glb`

Note: Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after import, following your images: check that every grille is clear, evenly gridded and the same in all four views before you send them. Check the roof too: bare in all four views, with no rack, bags or cans (they ride in the trunk). If anything shows on the roof, send: “Remove the roof rack and everything on it in all four views, leaving the car's roof bare: smooth sun-faded red paint with the same chalky fade and scratches as the rest of the car, with no rack, rails, bags or cans (they ride in the trunk now, out of sight). Keep everything else exactly the same. The windscreen grille is a square grid of crossing bars in every view, never slats.”

```text
Create a 3:2 landscape image.

Use the uploaded key art (L1_key_art.png) as the reference: draw the car in it, the same design, length and proportions and every small detail (each rivet, rust patch, scratch and dent), from all four sides, but follow this description wherever they differ (the roof is bare, with no rack or cans), and leave out the people and the scene. A model sheet for building a 3D model of an original American fastback muscle coupe of about 1968, from a fictional make: two long doors, a long flat hood, a fastback roof sloping in one smooth line down to a short rear deck, a long triangular rear side window behind each door, a shallow scallop pressed into each rear quarter panel ending in a vertical edge just ahead of the rear wheel, and a gentle crease along the top of each front fender. It is about 4.7 m long including its bull bar, 1.85 m wide (2.05 m across the mirrors) and 1.35 m tall, on a 2.75 m wheelbase. Seen side-on, the wheel centres are just under four tyre-heights apart, there is about one and a quarter tyre-heights of car ahead of the front wheel's centre (to the front of the bull bar) and about one and a half behind the rear wheel's centre, the roof is two tyre-heights above the road, and the whole car is about six and a half tyre-heights long: a long, low car, never stretched and never stubby. Deep cherry-red paint, sun-faded to a matte, chalky finish on the roof, hood and tops of the fenders and deeper red down the sides, covered all over in fine scratches, swirls and small chips showing grey primer. Rust: a ragged band of orange-brown rust along the bottom of both doors and the sills, rust flaking round the edges of all four wheel arches, and rust on the lower front and rear panels under the bumpers. A thin film of road dust over everything, heavier low down. No stripes, decals, badges, emblems or lettering anywhere. Cal has armoured it by hand, all in dull dark-grey steel with an orange-brown rust bloom, showing weld beads, bolt heads and scrapes. Its parts, exactly: 1) a black steel tube bull bar: one tube running across just above the grille, its ends curving down round the grille's outer corners to the bumper, so it frames the whole grille, and two upright tubes from that top tube straight down past the bumper to below the front panel, each standing between the two headlights of one pair; 2) four round headlights in chrome rings, two on each side of the grille, all four behind one welded steel guard of small square mesh that fills the whole grille; 3) a full-width chrome front bumper, pitted and slightly dented; under it, a rusty front panel with a blank, sun-bleached licence plate in the middle and one small rectangular amber parking lamp at each end; 4) on the hood, one low raised scoop at its back, just ahead of the windscreen, with two rectangular openings side by side at its front; and two flat steel straps with round rivet heads all along them, running front to back over the hood and down over its front edge, each set in from the hood's edge by about a quarter of a metre, one on each side of the scoop; 5) six window grilles, each a square grid of flat dark steel bars (squares about 10 cm, a bar crossing every face behind it) welded at every crossing and set in a frame of flat steel strip with round rivet heads every hand's width all round, fitted inside its window frame a hand's width in front of the closed glass: one over the whole windscreen, with the two wiper arms below it (the same square grid, never slats or louvres), one over each door window (its front edge slanted along the windscreen pillar), one over each long triangular rear side window, and one over the whole fastback rear window; 6) on each door, a chrome pull handle near its rear edge with a small round chrome key lock below it, and a chrome side mirror with a rounded rectangular head on a short stalk at the door's front top corner, below the window; 7) on each side, a small amber marker lamp low on the front fender just behind the bumper, and a small red marker lamp near the tail; 8) a bare roof: smooth sun-faded red paint with nothing on it, no roof rack, rails, bars, luggage or cans. Everything Cal carries is stowed in the closed trunk, out of sight; 9) at the back, a small ducktail lip across the top of the short trunk lid with a small trunk lock in its middle; two wide rectangular red tail lights in chrome surrounds, one at each side, in a black panel that runs the full width between them; a full-width chrome rear bumper with a few bolt heads; under it, a rusty rear panel with a blank, sun-bleached licence plate in the middle; and two round chrome exhaust tips below, one near each outer end; 10) four plain black steel wheels, each with a small domed chrome centre cap and five wheel nuts, on wide black tyres with a deep tread, worn and dusty. Nothing else is on it: no roof rack and nothing on the roof, no cans, bags or luggage anywhere outside the car, no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no stripes, no badges and no writing. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. What each view shows. The front view: the bull bar framing the whole grille, with its two uprights running down between the headlights of each pair and past the bumper; the one mesh guard filling the grille with the four round headlights behind it; the chrome bumper; the blank plate and the two amber parking lamps on the rusty panel below it; the low scoop with its two openings; the two riveted straps set in from the hood's edges; the windscreen grille (a square grid) with the glass and wiper arms behind it; both mirrors; and the bare red roof above the windscreen grille, with no rack, bags or cans on it. The left side view (the driver's side, the nose to the left): the whole car from bull bar to rear bumper at its true length; the bull bar's tubes curving at the nose; the long hood with the strap ends crossing its front edge; the amber marker lamp low on the front fender; the door with its handle, key lock and mirror; the door-window grille and the long triangular rear-window grille in their riveted frames; the windscreen grille seen at an angle (still a square grid of crossing bars, never slats); the scallop on the rear quarter; the red marker lamp near the tail; the ducktail lip; the rust along the bottom of the door and sill and round both arches; the black steel wheels with their chrome centre caps; and the bare red roof running in one smooth line from the windscreen to the tail, with no rack, bags or cans on it. The right side view (the passenger side, the nose to the right): the same car from its other side, with the same parts, rust and wear, and the bare red roof running in one smooth line from the windscreen to the tail, with no rack, bags or cans on it. The back view: the fastback's rear-window grille, the ducktail lip with the trunk lock, the two wide tail lights in chrome surrounds with the black panel between them, the chrome bumper, the blank plate on the rusty panel below it, the two exhaust tips near the outer ends, and the bare red roof above the rear-window grille, with no rack, bags or cans on it. Every part and every detail is the same in every view, with the same number of each, and the paint has no stripes in any view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 12. Dominion Brigand (a 1970-style muscle coupe, a find) · `dominion_brigand`

**Image made.** Your sheet is in (`art/references/dominion_brigand_views.png`); not in the game yet.

Save as `dominion_brigand_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/dominion_brigand.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970-style American muscle coupe from a fictional make, with no badge, emblem or logo anywhere: a wide, low two-door hardtop, a long flat hood with a raised rectangular scoop standing up through it, a full-width recessed black grille with one round headlight set in each outer end, slim chrome bumpers, a long straight beltline with a gentle kick-up over the rear wheel, a short flat trunk with a full-width red tail-light panel, wide tyres and black steel wheels with chrome trim rings. Deep plum-purple paint with a single black stripe wrapping round the tail, sun-faded and dusty, the chrome pitted, a crack across one corner of the windscreen. It is about 4.9 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The black stripe wraps round the tail: it shows across the back view and along the rear of both side views. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 13. Meridian Kestrel (a 1969-style pony coupe, a find) · `meridian_kestrel`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/meridian_kestrel.glb`). The prompt describes it as delivered, for a remake.

Save as `meridian_kestrel_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/meridian_kestrel.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1969-style American pony coupe from a fictional make, with no badge, emblem or logo anywhere: a long hood with a raised cowl bulge at its back edge, a short rear deck with a small spoiler lip, a deep-set full-width black mesh grille with round headlights flush at its outer ends and a slim chrome bumper below, wide rear haunches, a sharp crease running back from the front wheel, square tail lights in a black panel, and five-slot steel wheels. Bright orange paint with two black stripes running over the hood and trunk, dusty and stone-chipped. It is about 4.7 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The two black stripes run up the middle of the hood in the front view and down the middle of the trunk in the back view. No fake vents on the sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 14. Coronet Skyliner (a sky-blue 1949 convertible, roof down) · `coronet_skyliner`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/coronet_skyliner.glb`). The prompt describes it as delivered, for a remake.

Save as `coronet_skyliner_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/coronet_skyliner.glb`

Note: The folding roof is added by script, so the image shows the car open.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original late-1940s American luxury convertible from a fictional make, with no badge, emblem or logo anywhere, its canvas top folded down: a long, rounded body with the front fenders flowing back into the doors, a tall chrome grille of fine vertical bars, round headlights set in the fronts of the fenders, a long chrome spear sweeping down each side, chrome bumpers with bullet-shaped guards, fender skirts over the rear wheels, wide whitewall tyres with chrome hubcaps, and a thin chrome-framed windscreen. Sky-blue paint, ivory leather bench seats front and back, a cream steering wheel with a chrome horn ring. Weathered but cared for. It is about 5.3 m long, 2 m wide and 1.4 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, the same on both sides. The folded top sits under a sky-blue boot behind the rear seat, so from the sides you look into the open cabin: the ivory bench seats and the steering wheel, with nobody in them. No round vents or portholes on the fenders. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside: the open cabin and its seats are empty. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 15. Stratos R9 (the supercar, a rare find) · `stratos_r9`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/stratos_r9.glb`). The prompt describes it as delivered, for a remake.

Save as `stratos_r9_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/stratos_r9.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original modern mid-engine V12 supercar from a fictional make, with no badge, emblem or logo anywhere: very low and very wide, a sharp angular wedge body, a short nose with slim horizontal light blades, a steeply raked windscreen flowing into a low cabin, two scissor doors (closed), huge angular air intakes cut into the flanks behind the doors, a glass engine cover over the V12 behind the cabin, a rear wing lying flat in its slot, four exhaust tips in a black diffuser, and large multi-spoke forged wheels with low tyres. Bright yellow paint with a black lower body and black roof, dusty and scuffed from the road but whole. It is about 4.8 m long, 2 m wide and 1.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Its doors are closed in every view. Its light blades, intakes and diffuser are its own design: no Y-shaped lights and no hexagon patterns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 16. Vance Thoroughbred (the last car, into Santa Monica) · `vance_thoroughbred`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/vance_thoroughbred.glb`). The prompt describes it as delivered, for a remake.

Save as `vance_thoroughbred_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/vance_thoroughbred.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1969-style American fastback pony car from a fictional make, with no badge, emblem or logo anywhere: a long hood with a wide flat black scoop, a steep fastback roof with black slatted louvres over the rear window, a short deck with a small black rear wing, a black chin spoiler, a deep black mesh grille with two round headlights at its outer edges and two round driving lamps inside it, a sculpted indent ahead of each rear wheel, a bold black stripe along each flank at the height of the door handles, wide tyres and five-spoke wheels. Bright metallic-blue paint, clean under a fine layer of desert dust: the best car Cal has ever driven. It is about 4.8 m long, 1.9 m wide and 1.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Its tail has one wide tail light on each side in a black panel, not three vertical lamps. The black flank stripe is the same on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 17. Hoshi Kite (compact, found on the road) · `hoshi_kite`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `hoshi_kite_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/hoshi_kite.glb`

Note: Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after import, following your images: check that every grille is clear, evenly gridded and the same in all four views before you send them.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original compact four-door sedan in the style of an early-1990s Japanese economy car, from a fictional make: a plain black grille, and no badge, emblem or logo anywhere on the car. A low, rounded wedge body with a short sloping hood, small rectangular headlights with amber corner lamps, a short squared-off trunk, black plastic bumpers and plain grey steel wheels. Sun-faded burgundy paint, bleached almost pink on the roof and hood and deeper burgundy down the sides, with rust round the wheel arches and along the sills; the front-left fender is a replacement panel in matte grey primer. A previous owner armoured it by hand, all in dull dark-grey steel showing weld beads, bolt heads and scrapes. Window grilles on all four sides: each is a grid of solid, opaque flat steel bars welded in squares inside a frame of steel angle, bolted to the body round the window opening and standing about two fingers' width off the glass, with the glass intact behind it. One grille covers the windscreen (a wider grid, squares about 15 cm, so the driver can see out), one covers each of the four side windows (squares about 10 cm), and one covers the rear window (squares about 10 cm). Also a welded steel tube push bar bolted across the front bumper, square wire cages over both headlights, a riveted steel plate bolted flat over the hood, riveted steel strips along both sills, and bolted steel guards over the rear wheel-arch lips. A black roof rack carries, side by side across it, a red jerry can standing upright on the passenger side and a strapped olive canvas tarp roll lying front to back on the driver's side. A small lip spoiler on the trunk, a dented exhaust, and a blank, sun-bleached licence plate front and back. It is about 4.7 m long, 1.9 m wide and 1.8 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. What each view shows: the front view shows the windscreen grille (the widest grid) across the whole windscreen, the push bar, the two headlight cages and the plate on the hood, with the grey primer fender on the right-hand side of the picture (the car's own left). Each side view shows a grille over both side windows (the front door's and the rear door's), the windscreen grille seen at an angle at the front of the cabin and the rear-window grille at the back, the sill strips and the arch guards; in the left side view the front fender is the grey primer one, and in the right side view it is burgundy like the rest. The back view shows the rear-window grille, the tail lights, the lip spoiler, the dented exhaust and the blank plate. The grilles, push bar and cages are exactly the same in every view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 18. Ridgeback Outlaw 4x4 (pickup) · `ridgeback_outlaw`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/ridgeback_outlaw.glb`). The prompt describes it as delivered, for a remake.

Save as `ridgeback_outlaw_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/ridgeback_outlaw.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original lifted off-road pickup truck: a boxy two-door cab, high suspension, big knobby off-road tyres, a black steel front bumper with a winch in the middle, a roll bar behind the cab with two round lights facing forward, and an open bed holding two red jerry cans standing upright side by side across the front of the bed, against the cab. Faded olive-drab paint with mud splashes along the bottom. It is about 5 m long, 2.1 m wide and 2.3 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 19. Bulwark M7 (armoured truck) · `bulwark_m7`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `bulwark_m7_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/bulwark_m7.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original armoured security truck: a tall, boxy, slab-sided armoured body with narrow slit windows, riveted steel plates, a heavy wedge ram bumper on the front, a roof hatch in the middle of the roof, and run-flat tyres on four big steel wheels. Slate blue-grey paint with scuffed edges. It is about 6.7 m long, 2.7 m wide and 2.9 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 20. Volta Arc (electric car) · `volta_arc`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/volta_arc.glb`). The prompt describes it as delivered, for a remake.

Save as `volta_arc_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/volta_arc.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original small electric hatchback from the near future, but believable: a smooth body, a short sloping grille-less nose with a thin white full-width light bar above a closed lower panel, a raked windscreen, flush door handles, smooth aero wheel covers, and at the back a near-upright hatch with its own glass above a red full-width tail-light bar and a black lower diffuser. Pearl-white paint with a pale grey lower trim and a dusty road film along the bottom. It is about 4.3 m long, 2.1 m wide and 1.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The front and back views look clearly different: the front shows the raked windscreen and the white light bar over the closed nose; the back shows the hatch glass and the red tail-light bar. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 21. Pioneer Wanderer RV (motorhome) · `pioneer_wanderer`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/pioneer_wanderer.glb`). The prompt describes it as delivered, for a remake.

Save as `pioneer_wanderer_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/pioneer_wanderer.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970s American motorhome: a boxy cream body with a rounded over-cab bunk, retro brown, orange and gold stripes along the sides, a side entry door, a rolled-up awning, a ladder up the back wall to a roof rack, small round headlights and chrome bumpers. Faded and dusty. It is about 7.4 m long, 2.5 m wide and 3.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The entry door and the rolled-up awning are on its right side only, so the left side view shows a plain striped wall with windows; the ladder climbs the back wall, on the left of the picture in the back view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 22. Halvorsen Titan 18 (semi tractor) · `halvorsen_titan18`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/halvorsen_titan18.glb`). The prompt describes it as delivered, for a remake.

Save as `halvorsen_titan18_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/halvorsen_titan18.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original American long-nose semi truck tractor with no trailer: a long hood, a big chrome grille, tall twin chrome exhaust stacks, a sleeper cab, round chrome fuel tanks under the doors, and a fifth-wheel hitch on the back. Deep navy blue paint with a thin cream pinstripe. One steering axle at the front and two drive axles at the back with paired wheels. It is about 8.6 m long, 3.2 m wide and 4.1 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. One exhaust stack stands on each side behind the cab and one fuel tank sits under each door, so both side views match. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 23. Halvorsen trailer (53-foot box) · `halvorsen_trailer`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/halvorsen_trailer.glb`). The prompt describes it as delivered, for a remake.

Save as `halvorsen_trailer_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/halvorsen_trailer.glb`

Note: The game hitches it to the Titan 18; the landing legs stand on the ground here so it is drawn level.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 53-foot box semi trailer on its own, with no truck: a tall plain white box with navy blue lower trim and corner posts, two rear axles, two landing-gear legs under the front end standing on the ground, and swing doors at the back. Slightly dusty. It is about 13 m long, 2.6 m wide and 4.2 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its front wall and landing legs, the back view at its swing doors; the two side views show its whole length, the front end to the left in the left side view and to the right in the right side view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

The wheels are round and read clearly as separate parts. The box sides are plain, free of lettering, logos and markings.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 24. Rust Saints Raider (gang car) · `rust_saints_raider`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/rust_saints_raider.glb`). The prompt describes it as delivered, for a remake.

Save as `rust_saints_raider_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_raider.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1970s American sedan rebuilt as a road-gang raider car: rust-orange paint patched with grey primer, welded scrap steel plates on the doors, a steel cage over the side windows, short blunt spikes along the roof edge, a roof rack carrying two bald tyres lying flat, one on top of the other, in the middle of the roof, a side exhaust pipe, and a cow-catcher-style ram on the front. A painted crossed-wrenches symbol in white on the trunk lid, with no lettering. Rusty and dented but not burnt. It is about 5.4 m long, 2.1 m wide and 1.9 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The side exhaust pipe runs along its left side only. The crossed wrenches are on the trunk lid, so they show in the back view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 25. Rust Saints Tow Rig (the Level 3 boss) · `rust_saints_towrig`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/rust_saints_towrig.glb`). The prompt describes it as delivered, for a remake.

Save as `rust_saints_towrig_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_towrig.glb`

Note: The hook moves in the game and the wheels spin; I split those off after import, so they stay part of the one model here.

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original 1950s heavy tow truck rebuilt as a road-gang war rig: rust-brown paint, a rounded cab with steel armour plates welded over the side windows leaving narrow slits, short spikes on the roof and a roof light bar, tall exhaust stacks, big front fenders and a heavy plough-ram on the front. Behind the cab, a wrecker body with tool boxes and a swinging crane boom with yellow and black hazard stripes, a steel cable and a heavy hook. One large cylindrical yellow fuel tank exposed on each side of the chassis, and a big winch drum on the rear. Crossed wrenches painted in white on the armour of both doors, with no lettering. Four big wheels at the corners. It is about 8.5 m long, 2.8 m wide and 3.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, with the same wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only. The crane boom points back over the wrecker body, with the hook hanging at the rear; the yellow fuel tanks show in both side views. It is a real working truck: no face, eyes or mouth on the windscreen or grille. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is an original design with its own grille, lights and body lines, not a copy of any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 26. Rust Saints chopper · `rust_saints_bike`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/rust_saints_bike.glb`). The prompt describes it as delivered, for a remake.

Save as `rust_saints_bike_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/rust_saints_bike.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an original custom chopper motorcycle for a road gang: a long raked front fork, tall ape-hanger handlebars, a V-twin engine with chrome exhaust pipes, a teardrop fuel tank in rust orange, a low seat with a sissy bar flying a small blank rust-orange pennant, a fat rear tyre and a crash bar at the front. It is about 2.5 m long, 0.97 m wide and 1.4 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at it head-on, the front wheel and forks in the middle, and the back view from behind; the two side views show its whole length, the front wheel to the left in the left side view and to the right in the right side view. Its chrome exhaust pipes run along its right side only: they show in the right side view and are mostly hidden behind the engine in the left side view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Nobody is riding it. Its two wheels are round and read clearly as separate parts. Every surface is free of lettering, badges and logos, and the pennant is plain. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 27. Burnt-out sedan (roadside wreck) · `wreck_sedan`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/wreck_sedan.glb`). The prompt describes it as delivered, for a remake.

Save as `wreck_sedan_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_sedan.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned, burnt-out family sedan from beside a highway: scorched black, brown and rust-orange paint, the roof slightly crushed, all the windows gone, bare dark wheel rims with no tyres, sagging on its suspension, and dented panels. It is about 4.6 m long, 1.8 m wide and 1.5 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 28. Rusted van (roadside wreck) · `wreck_van`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/wreck_van.glb`). The prompt describes it as delivered, for a remake.

Save as `wreck_van_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_van.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned 1960s-style passenger van left to rust beside a highway: a boxy body with a rounded, flat nose and round headlamps, a split windscreen with its glass gone, a row of empty side windows, faded pale-blue paint below and a cream roof, rust blooming in patches and along every seam, a dented roof, sagging on its suspension on rusty rims. It is about 4.1 m long, 2 m wide and 2 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 29. Abandoned taxi (roadside wreck) · `wreck_taxi`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/wreck_taxi.glb`). The prompt describes it as delivered, for a remake.

Save as `wreck_taxi_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_taxi.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned 1980s full-size taxi sedan left on the roadside: a long, square-cut body in faded yellow paint with a dark stripe along the doors, a rust-brown bonnet and boot lid, a box-shaped light on the roof, dull chrome bumpers and grille, grimy but whole windows, and flat, dusty tyres. It is about 4.8 m long, 2 m wide and 1.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 30. Rusted compact (roadside wreck) · `wreck_compact`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/wreck_compact.glb`). The prompt describes it as delivered, for a remake.

Save as `wreck_compact_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_compact.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned 1960s-style four-door compact left by the road: a small, upright, boxy body with round headlamps and a slatted grille, chrome bumpers with overriders, off-white paint streaked and blotched with rust running down from every seam, a rusty roof and bonnet, grimy but whole windows, and rusty steel wheels. It is about 3.2 m long, 1.7 m wide and 1.5 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 31. Tagged 1940s sedan (roadside wreck) · `wreck_vintage`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/cars/wreck_vintage.glb`). The prompt describes it as delivered, for a remake.

Save as `wreck_vintage_views.png` · 3:2 landscape · Upload: nothing · Meshy target 15,000 triangles · Model: `art/meshy/cars/wreck_vintage.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of an abandoned late-1940s fastback sedan rusted almost all over: rounded fenders, a split windscreen and all its glass gone, a chrome grille gone dull, round headlamps, its paint worn back to rust, and old spray-painted scribbles in blue, white and yellow across the doors, bonnet and boot (abstract shapes, no readable words). It is about 4.8 m long, 1.8 m wide and 1.6 m tall: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, overlapped or mirrored together. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view looks at its nose head-on and the back view at its tail; the two side views show its whole length, the nose pointing left in the left side view and right in the right side view, burnt and dented the same way on both sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original design, not any real make or model.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

## Props and buildings

The Route 66 kit: buildings, signs, landmarks, roadside props, pickups, trees and rocks. One 2 by 2 sheet each. The simple, thin or exact-size pieces stay scripted and have no sheet: `fence_segment`, `jersey_barrier`, `street_light`, `telephone_pole`, `route66_shield`, `oil_slick_decal`, `caltrops`, `radio_tower`, `corn_patch`.

### 32. Roadside giant · `roadside_giant`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/roadside_giant.glb`). The prompt describes it as delivered, for a remake.

Save as `roadside_giant_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/roadside_giant.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of an original roadside fibreglass statue of a cheerful mechanic, a classic roadside attraction: a big friendly man in a cap with a huge grin, wearing blue denim bib overalls over a cream short-sleeved work shirt, holding a giant wrench across his waist with both hands, standing on a short concrete plinth. Sun-faded paint, chipped in patches. The cap and overalls are plain, with no badge or name patch. It is about 4.4 m wide, 9 m tall and 2.2 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The same statue, pose and colours in every view: the front view facing us, the back view from behind (the back of his cap and coveralls and the plinth), and both sides in profile, the giant wrench across his waist seen end-on, its jaw sticking out on one side and its handle on the other. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 33. Chrome diner · `diner`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/diner.glb`). The prompt describes it as delivered, for a remake.

Save as `diner_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/diner.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a long 1950s chrome roadside diner: a long, low body with rounded corners, wrapped in stainless-steel and red horizontal bands, a row of big windows along the front and round its curved ends, a glass entrance vestibule with a rounded roof in the middle of the front, with a short flight of steps and rusty handrails, a rounded, loaf-shaped stainless roof with a raised red panel along its middle and round mushroom vents, and a plain cream rendered kitchen block built onto the back, with small windows, doors, pipes and roof vents. It is about 17 m wide, 5.8 m tall and 14 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. There is no sign on the building: its sign is a separate model. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 34. Diner sign · `diner_sign`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/diner_sign_views.png`); a Meshy model of it would replace that.

Save as `diner_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/diner_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall roadside diner sign on two steel poles: a big round board ringed with light bulbs at the top, over a smaller rectangular panel, painted red, cream and teal, both panels blank (no words). It is about 3.7 m wide, 5.3 m tall and 0.55 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 35. Motel wing · `motel_block`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/motel_block.glb`). The prompt describes it as delivered, for a remake.

Save as `motel_block_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/motel_block.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a one-storey 1950s roadside motel wing: a long row of eight teal room doors, each with a curtained window beside it and a small lamp over it, under a long flat canopy on thin teal steel posts, a concrete walkway along the front, cream walls over a coral-pink base band, and round turbine vents and an air-conditioning box on the roof. It is about 25 m wide, 4.7 m tall and 6.4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The back is a plain wall with a small window for each room; the ends are plain walls. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 36. Motel sign · `motel_sign`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/motel_sign_views.png`); a Meshy model of it would replace that.

Save as `motel_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/motel_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall vertical neon motel sign on two poles: a long upright teal board with a cream panel, a coloured neon-tube border and a big arrow at the top, the board itself blank (no words). It is about 3 m wide, 8.8 m tall and 0.73 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 37. Gas station · `gas_station`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/gas_station.glb`). The prompt describes it as delivered, for a remake.

Save as `gas_station_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/gas_station.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a small 1950s roadside gas station: a boxy white and cream building with a red band round the top, a door, a window and a garage bay, a round turbine vent and an air-conditioning box on its roof, beside a flat red-and-white canopy on four posts over a pump island with two vintage pumps, all on a concrete forecourt. The canopy's edge and the building are blank, with no words. It is about 12 m wide, 4.7 m tall and 5.9 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. Seen from the front, the canopy and the pump island are on the left and the building on the right, set back a little. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 38. Gas pump · `gas_pump`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/gas_pump_views.png`); a Meshy model of it would replace that.

Save as `gas_pump_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/gas_pump.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a single vintage 1950s gas pump: a rounded-top body in faded red and cream, a round glass globe on top, a blank dial face behind glass, and a black hose and nozzle hanging on its side, on a small concrete base. It is about 0.89 m wide, 1.9 m tall and 0.6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same object continued, in the same materials and colours. The hose and nozzle hang on its own left side, so they are on the right of the picture in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 39. Repair garage · `garage`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/garage.glb`). The prompt describes it as delivered, for a remake.

Save as `garage_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/garage.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a small-town auto repair garage: one long red-brick workshop under a rusty corrugated-metal pitched roof, a brick chimney at one end and a round turbine vent on the roof, a big roll-up door with a row of small windows, a side door and a multi-pane window with gooseneck lamps over them, oil drums and an old tyre by the walls, on an oil-stained concrete apron. No sign lettering anywhere. It is about 12 m wide, 6.6 m tall and 6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 40. Farmhouse · `farmhouse`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/farmhouse_views.png`); a Meshy model of it would replace that.

Save as `farmhouse_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/farmhouse.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a two-storey Midwestern farmhouse: white clapboard siding, a covered front porch on white posts, a steep grey roof and a brick chimney. It is about 9.6 m wide, 9.3 m tall and 10 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The chimney is at its left end as you face the porch. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 41. Red barn · `barn`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/barn_views.png`); a Meshy model of it would replace that.

Save as `barn_views.png` · 3:2 landscape · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/barn.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a big red Midwestern barn with a gambrel roof, white trim, large double doors on its front gable end and a hayloft door above them. It is about 14 m wide, 12 m tall and 20 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. Its sides and back are the same building continued: the same walls, trim, colours and roof all the way round, plain side and back walls with a door or a few small windows, and the roof's shape seen from the sides. The back gable end has the same shape, plainer, with a smaller pair of doors. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 42. Grain elevator · `grain_elevator`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/grain_elevator.glb`). The prompt describes it as delivered, for a remake.

Save as `grain_elevator_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/grain_elevator.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a tall concrete grain elevator: three tall round silos side by side, a corrugated-metal head house on top with a railed deck and a stair up to it, a roll-up loading door at the base, and a small steel hopper bin on legs beside it with a pipe up to the head house, in weathered grey concrete with dark streaks. It is about 14 m wide, 24 m tall and 5.3 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 43. Water tower · `water_tower`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/water_tower.glb`). The prompt describes it as delivered, for a remake.

Save as `water_tower_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/water_tower.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a small-town water tower: a round tank with a cone roof on four splayed steel legs with cross-bracing, a ladder up one leg to a catwalk round the tank, pale blue paint, the tank blank (no town name). It is about 7.7 m wide, 18 m tall and 7.6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 44. Farm windmill · `windmill`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/windmill.glb`). The prompt describes it as delivered, for a remake.

Save as `windmill_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/windmill.glb`

Note: The fan spins in the game; I split it off after import, so it stays part of the one model here.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a classic American farm windmill: a tall lattice tower of weathered galvanised steel, a small platform at the top, and a many-bladed metal fan wheel with a tail vane behind it. It is about 3 m wide, 9.5 m tall and 3.4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. The front view shows the fan wheel facing us as a full circle; the side views show the fan edge-on, with the tail vane sticking out behind the top of the tower; the back view shows the tail vane pointing at us in front of the back of the fan. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 45. Billboard · `billboard`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/billboard_views.png`); a Meshy model of it would replace that.

Save as `billboard_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/billboard.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a weathered roadside billboard: a big flat board on wooden posts with a catwalk along the bottom of its face, the face painted with a faded seaside sunset (a band of sea and a big setting sun), with no words. It is about 10 m wide, 6.9 m tall and 1.5 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 46. Scenic overlook sign · `overlook_sign`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/overlook_sign_views.png`); a Meshy model of it would replace that.

Save as `overlook_sign_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/overlook_sign.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a wooden scenic-overlook sign on two posts: a routed brown board with a pale border, blank (no words). It is about 1.5 m wide, 1.8 m tall and 0.26 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts and the thin edge of the board; the back view shows the plain back of the board with its frame and posts, also blank. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 47. Junk roadblock · `roadblock_junk`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `roadblock_junk_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/roadblock_junk.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a makeshift road barricade: two tilted concrete barriers, rusty oil drums, stacked old tyres and crossed wooden planks, piled in a long, low line. It is about 8.2 m wide, 2 m tall and 1.8 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 48. Tyre pile · `tire_pile`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `tire_pile_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/tire_pile.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a loose pile of six old car tyres, worn and dusty. It is about 1.5 m wide, 0.98 m tall and 1.4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 49. Oil drum · `oil_drum`

**In the game, built from parts.** In the game, modelled from parts after its reference sheet (`art/references/oil_drum_views.png`); a Meshy model of it would replace that.

Save as `oil_drum_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/oil_drum.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a dented, rusty 55-gallon steel oil drum in faded blue, with its ribs and lid rim. It is about 62 cm wide, 98 cm tall and 62 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it belongs as it turns. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 50. Fuel can (pickup) · `pickup_fuel_can`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/pickup_fuel_can.glb`). The prompt describes it as delivered, for a remake.

Save as `pickup_fuel_can_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_fuel_can.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a red steel jerry can with its three-handle top and spout cap, slightly scuffed. It is about 37 cm wide, 50 cm tall and 17 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single small object on its own: show the whole of it from every side. It is flat: the front and back views show its broad faces, the side views its narrow edges. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 51. Car battery (pickup) · `pickup_part_battery`

**In the game from Meshy.** Your Meshy model is in the game (`art/meshy/route66/pickup_part_battery.glb`). The prompt describes it as delivered, for a remake.

Save as `pickup_part_battery_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_part_battery.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a heavy car battery: a black case, one red and one black terminal on top, and a carry handle. It is about 33 cm wide, 28 cm tall and 18 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single small object on its own: show the whole of it from every side. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 52. Salvage scrap (pickup) · `pickup_scrap`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `pickup_scrap_views.png` · 1:1 square · Upload: nothing · Meshy target 500 triangles · Model: `art/meshy/route66/pickup_scrap.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a small heap of salvage scrap: bent steel plates, a gear, a spring, a few bolts and a short pipe. It is about 88 cm wide, 41 cm tall and 72 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a new arrangement. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

## Trees, plants, crops and rocks

Two kinds of image. **View sheets** (2 by 2, light grey) for what Meshy can model, the rocks and the hay bale, and for the trees' shapes, which the tree builder follows. **Photo sheets** (magenta) for what Meshy can't model: leaves, twigs, bark, the corn plant and roadside grasses, which the tree builder cuts out and puts on its leaf cards and trunks. Photos are lit flat and plain, with no sun: the game lights them itself.

### 53. Cottonwood tree · `tree_cottonwood`

**In the game, grown in Blender.** In the game, grown in Blender (`tools/blender/r66_trees.py`): its wood by branching growth, its leaves on cut-out cards. The photo sheets here give it real leaves and bark.

Save as `tree_cottonwood_views.png` · 1:1 square · Upload: nothing · For the tree builder's shape, not Meshy

Note: Not for Meshy: the tree builder grows the tree and follows this sheet for its shape. Its leaves and bark come from the photo sheets below it.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big Midwestern cottonwood tree: a thick grey trunk and a broad, rounded canopy of dense, real leaves in summer green. It is about 16 m wide, 15 m tall and 15 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 54. Cottonwood leaves · `tree_cottonwood_leaves`

**Image made.** `art/references/nature/tree_cottonwood_leaves.png` is in the repo.

Save as `art/references/nature/tree_cottonwood_leaves.png` · 1:1 square · Upload: `tree_cottonwood_views.png` · Used for: The cottonwood's leaf cards, near and middle distance.

```text
Create a 1:1 square image.

Use the uploaded sheet (tree_cottonwood_views.png) as the reference for the kind and colour of the leaves, and match them. A cut-out reference photograph of sprays of plains cottonwood leaves (Populus deltoides) in late summer, cut from the tips of the branches. Each is a short, pale grey-brown twig with 20 to 35 leaves on long, flattened stalks, so the leaves hang and turn every way: some face-on, some edge-on, some showing their paler undersides. The leaves are broad and triangular, 8 to 12 cm long, with a straight base, a long tapering point and coarse, rounded teeth along their edges; glossy mid-green above, paler and duller beneath; a few yellowing, a few with brown spots, nibbled edges or a torn tip, some filmed with road dust. Arrange four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm across in life. Each grows up from the bottom middle of its quarter, the cut end of its stem at the bottom, and spreads out and up to fill most of its quarter, with clear background all round it, touching neither another spray nor the edge. The four are the same plant, each shaped differently, seen straight on from the front, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 55. Cottonwood bark · `tree_cottonwood_bark`

**Image made.** `art/references/nature/tree_cottonwood_bark.png` is in the repo.

Save as `art/references/nature/tree_cottonwood_bark.png` · 1:1 square · Upload: nothing · Used for: The cottonwood's trunk and limbs.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bark of an old plains cottonwood's trunk, about 60 cm across: thick, deeply furrowed bark whose ridges run straight up and down the whole image, flat-topped, ash-grey to pale grey-brown, broken into long blocks by short cross-cracks, and parted by deep, dark brown-black furrows that wander and join in a loose net; a few patches of pale grey-green lichen on the ridges and dust down in the furrows. Let it fill the whole square edge to edge, seen straight on as a flat surface, as if the trunk were unrolled, with no perspective, curve, background or vignette, and lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 56. Dead tree · `tree_dead`

**In the game, grown in Blender.** In the game, grown in Blender (`tools/blender/r66_trees.py`): its wood by branching growth, its leaves on cut-out cards. The photo sheets here give it real leaves and bark.

Save as `tree_dead_views.png` · 1:1 square · Upload: nothing · For the tree builder's shape, not Meshy

Note: Not for Meshy: the tree builder grows the tree and follows this sheet for its shape. Its twigs and bark come from the photo sheets below it.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a dead, leafless desert tree with a twisted grey trunk and gnarled bare branches. It is about 9.5 m wide, 10 m tall and 8.6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 57. Dead tree twigs · `tree_dead_twigs`

**Image made.** `art/references/nature/tree_dead_twigs.png` is in the repo.

Save as `art/references/nature/tree_dead_twigs.png` · 1:1 square · Upload: `tree_dead_views.png` · Used for: The dead tree's crown of bare twigs.

```text
Create a 1:1 square image.

Use the uploaded sheet (tree_dead_views.png) as the reference for the kind and colour of the leaves, and match them. A cut-out reference photograph of sprays of the bare outer twigs of a tree that died years ago, as broken from the ends of its branches: each a crooked grey stem forking again and again into thinner and thinner twigs, the last ones as fine as a pencil lead; sun-bleached silver-grey, darker grey-brown where a little bark still clings, some tips snapped off short; no leaves, buds or moss at all. Arrange four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm across in life. Each grows up from the bottom middle of its quarter, the cut end of its stem at the bottom, and spreads out and up to fill most of its quarter, with clear background all round it, touching neither another spray nor the edge. The four are the same plant, each shaped differently, seen straight on from the front, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 58. Dead tree wood and bark · `tree_dead_bark`

**Image made.** `art/references/nature/tree_dead_bark.png` is in the repo.

Save as `art/references/nature/tree_dead_bark.png` · 1:1 square · Upload: nothing · Used for: The dead tree's trunk and limbs.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the trunk of a tree dead for years, about 60 cm across: most of its bark fallen away and the bare wood beneath bleached silver-grey by the sun, its grain running up and down the image with a slight twist, split by long, deep cracks along the grain; a few remaining patches of thick, dark grey-brown furrowed bark, peeling at their edges; small knots, beetle holes and a few spots of orange and grey lichen. Let it fill the whole square edge to edge, seen straight on as a flat surface, as if the trunk were unrolled, with no perspective, curve, background or vignette, and lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 59. Eastern red cedar · `tree_cedar`

**Image made.** Your sheet is in (`art/references/tree_cedar_views.png`); not in the game yet.

Save as `tree_cedar_views.png` · 1:1 square · Upload: nothing · For the tree builder's shape, not Meshy

Note: Not for Meshy: a new tree for the Oklahoma levels, which the tree builder grows to this sheet's shape. Its foliage and bark come from the photo sheets below it.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of an eastern red cedar of the western Oklahoma plains: a dense, narrow, cone-shaped evergreen whose crown starts low, broad at the base and narrowing to a ragged point, of dark green scale-like foliage with a dull bronze-brown cast, a short, fluted, reddish-brown trunk showing at its foot with bark peeling in long thin strips, and a few dead grey twigs poking out low down. It is about 4.2 m wide, 9 m tall and 4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 60. Cedar foliage · `tree_cedar_foliage`

**Image made.** `art/references/nature/tree_cedar_foliage.png` is in the repo.

Save as `art/references/nature/tree_cedar_foliage.png` · 1:1 square · Upload: `tree_cedar_views.png` · Used for: The cedar's foliage cards (a new tree for the Oklahoma levels).

```text
Create a 1:1 square image.

Use the uploaded sheet (tree_cedar_views.png) as the reference for the kind and colour of the leaves, and match them. A cut-out reference photograph of sprays of eastern red cedar foliage (Juniperus virginiana), cut from the branch tips: each a woody brown stem dividing into dense, slightly flattened fans of tiny overlapping scale leaves, like braided green cords, dark green with a dull bronze-brown cast on the older parts, and a few clusters of small round, waxy, blue-grey berries. Arrange four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm across in life. Each grows up from the bottom middle of its quarter, the cut end of its stem at the bottom, and spreads out and up to fill most of its quarter, with clear background all round it, touching neither another spray nor the edge. The four are the same plant, each shaped differently, seen straight on from the front, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 61. Cedar bark · `tree_cedar_bark`

**Image made.** `art/references/nature/tree_cedar_bark.png` is in the repo.

Save as `art/references/nature/tree_cedar_bark.png` · 1:1 square · Upload: nothing · Used for: The cedar's trunk.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bark of an eastern red cedar's trunk, about 40 cm across: thin, fibrous bark, reddish-brown to weathered grey, peeling in long, narrow, stringy strips that run straight up and down the image, over the trunk's shallow lengthwise flutes, with fresher red-brown showing where strips have come away. Let it fill the whole square edge to edge, seen straight on as a flat surface, as if the trunk were unrolled, with no perspective, curve, background or vignette, and lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 62. Roadside bush · `bush`

**In the game, grown in Blender.** In the game, grown in Blender (`tools/blender/r66_trees.py`): its wood by branching growth, its leaves on cut-out cards. The photo sheets here give it real leaves and bark.

Save as `bush_views.png` · 1:1 square · Upload: nothing · For the tree builder's shape, not Meshy

Note: Not for Meshy: the tree builder grows the bush and follows this sheet for its shape. Its leaves come from the photo sheet below it.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a round, scrubby roadside bush of small, dense, dusty-green leaves. It is about 3 m wide, 2.9 m tall and 2.7 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It looks much the same from every side and is about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 63. Bush leaves · `bush_leaves`

**Image made.** `art/references/nature/bush_leaves.png` is in the repo.

Save as `art/references/nature/bush_leaves.png` · 1:1 square · Upload: `bush_views.png` · Used for: The bush's leaf cards.

```text
Create a 1:1 square image.

Use the uploaded sheet (bush_views.png) as the reference for the kind and colour of the leaves, and match them. A cut-out reference photograph of sprays cut from a dense roadside shrub, matching the attached sheet: small oval leaves 2 to 4 cm long, crowded on thin, wiry, grey-brown stems, dusty olive-green with paler grey-green undersides; some leaves yellowing, a coat of road dust on the upper ones. Arrange four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm across in life. Each grows up from the bottom middle of its quarter, the cut end of its stem at the bottom, and spreads out and up to fill most of its quarter, with clear background all round it, touching neither another spray nor the edge. The four are the same plant, each shaped differently, seen straight on from the front, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 64. Corn plants · `corn_plants`

**Image made.** `art/references/nature/corn_plants.png` is in the repo.

Save as `art/references/nature/corn_plants.png` · 1:1 square · Upload: nothing · Used for: The corn patches' plant cards (each patch is 42 plants).

```text
Create a 1:1 square image.

A cut-out reference photograph of four whole field corn plants (maize) from an Illinois field in August, late summer. Each is a single stalk about 2.4 m tall, pale green and jointed every 20 cm, with a few brace roots at its foot; 12 to 14 long, ribbon-like leaves, 70 to 90 cm long and 8 to 10 cm wide with a pale midrib, growing from alternate sides of the joints and arching out and down; the lowest three or four dried to straw-brown and hanging, the others green going yellow at their tips; one ear about halfway up, wrapped in green husks with a tuft of brown silk at its tip; and a tan, branched tassel at the top. Stand four whole plants side by side in a row, evenly spaced, each in its own quarter-width column of the square and all at the same scale, the square being about 2.6 m tall in life. Each stands on the bottom edge, its stalk cut off clean at the soil line with no soil showing, the tallest reaching nearly to the top edge, with clear background all round each one, touching neither its neighbour nor the edge. Show them straight on from the side at mid-height, flat and without perspective, differing a little in height and in how their leaves fall, as four plants in one field do. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 65. Roadside grasses and weeds (Illinois) · `verge_weeds_illinois`

**Image made.** `art/references/nature/verge_weeds_illinois.png` is in the repo.

Save as `art/references/nature/verge_weeds_illinois.png` · 1:1 square · Upload: nothing · Used for: New: verges, fence lines and field edges, as L1's overgrown verges (I'd add them to the scenery).

```text
Create a 1:1 square image.

A cut-out reference photograph of the plants of an overgrown Illinois roadside verge in late summer, one in each quarter: top left, a clump of tall roadside grass gone to seed (smooth brome and tall fescue), waist high, green at its base and straw-gold above, with nodding seed heads; top right, a clump of giant foxtail with arching, bristly, golden seed heads; bottom left, Queen Anne's lace, wiry stems about 1 m tall holding flat, lacy white flower heads, a few curled into brown, dried "bird's nests"; bottom right, chicory, stiff and nearly leafless stems with sky-blue flowers along them, beside a scruffy green ragweed. Arrange four separate plants in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 1.4 m tall in life. Each stands on the bottom edge of its quarter, its base cut off clean at the soil line with no soil showing, reaching up to fill most of its quarter, with clear background all round it, touching neither another plant nor the edge. Show them straight on from the side at their own height, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 66. Prairie grasses (Oklahoma) · `prairie_grass_oklahoma`

**Image made.** `art/references/nature/prairie_grass_oklahoma.png` is in the repo.

Save as `art/references/nature/prairie_grass_oklahoma.png` · 1:1 square · Upload: nothing · Used for: New: verges and open range on the Oklahoma levels (I'd add them to the scenery).

```text
Create a 1:1 square image.

A cut-out reference photograph of the plants of the western Oklahoma range in late summer, one in each quarter: top left, a bunch of little bluestem, fine upright blades and stems turning from blue-green to copper and rust-red, with fluffy white seed tufts; top right, sideoats grama, wiry tan stems with small seed spikes hanging all along one side; bottom left, a soapweed yucca, a round rosette of stiff, narrow, sword-like blue-green leaves with curly white threads along their edges and one tall, dry flower stalk of brown seed pods; bottom right, broom snakeweed, a low, rounded, twiggy mound of thin green-yellow stems with a few tiny yellow flowers, over short, curly, grey-green buffalo grass. Arrange four separate plants in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 1.4 m tall in life. Each stands on the bottom edge of its quarter, its base cut off clean at the soil line with no soil showing, reaching up to fill most of its quarter, with clear background all round it, touching neither another plant nor the edge. Show them straight on from the side at their own height, flat and without perspective. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 67. Large rock · `rock_large`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `rock_large_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/rock_large.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big, weathered boulder of the red sandstone of western Oklahoma: rounded, wind-worn edges and shoulders, horizontal bedding layers in brick-red, rust and pale buff showing as fine bands round its sides, split by two deep vertical cracks into blocks, its faces pitted and sand-blasted, with pale chalky streaks of gypsum, patches of crusty orange and grey-green lichen, and red dust settled in its cracks; its flat underside sits down in the ground. It is about 4.1 m wide, 2.4 m tall and 4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is one boulder: its sides and back are the same rock continued, weathered all round, about as deep as it is wide. Not faceted: real weathered stone, its edges rounded by wind and rain. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 68. Small rock · `rock_small`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `rock_small_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/rock_small.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a weathered chunk of the same red sandstone, broken from a ledge: rough, rounded edges, thin bedding bands in brick-red and buff, a crack across one face, a few spots of orange and grey-green lichen, and red dust in its hollows. It is about 1.6 m wide, 0.91 m tall and 1.2 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is one boulder: its sides and back are the same rock continued, weathered all round, about as deep as it is wide. Not faceted: real weathered stone. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 69. Field boulder · `rock_granite`

**Image made.** Your sheet is in (`art/references/rock_granite_views.png`); not in the game yet.

Save as `rock_granite_views.png` · 1:1 square · Upload: nothing · Meshy target 3,000 triangles · Model: `art/meshy/route66/rock_granite.glb`

Note: New: fieldstone for the Illinois farm edges and fence lines.

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a glacial boulder at the edge of an Illinois cornfield, the kind farmers drag out of their fields: a rounded, smooth-worn lump of speckled pink-grey granite flecked with black and dark grey, a few rusty iron stains running down its sides, grey-green lichen on its top, and dark soil caked round its foot. It is about 1.6 m wide, 1 m tall and 1.4 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is one boulder: its sides and back are the same rock continued, weathered all round, about as deep as it is wide. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

### 70. Round hay bale · `hay_bale`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `hay_bale_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/route66/hay_bale.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big round hay bale left in a field after harvest: a fat cylinder of rolled hay, sun-faded gold-brown, its two round ends showing the spiral of the roll with loose wisps sticking out, its curved side bound by a few strands of weathered twine, the outer layer bleached grey on top and darker and damp-looking where it rests on the ground. It is about 1.6 m wide, 1.6 m tall and 1.6 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It lies on its curved side: the front and back views show its round, spiral ends; the side views show its curved side, as wide as the bale, bound by the twine. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

## Ground: soil, gravel and grass

What the car drives past close up, all photographs lit flat with no sun (the game lights them itself). **Ground tiles**: the ground seen straight down, seamless, at a known size: the soils, the verges, lawns and stubble, the gravel and the old asphalt. The game paints its ground from rules today; these would give it real texture close to the car, blended over the painted ground, and set its colours. **Grass tufts** on magenta: the short grasses, cut out and put on the verges' grass cards. In order down the route: Illinois (Levels 1 to 3), Oklahoma (7 and 8), then the later levels.

### 71. Soil between the corn rows (Illinois) · `ground_soil_cornrows`

**Image made.** `art/references/ground/ground_soil_cornrows.png` is in the repo.

Save as `art/references/ground/ground_soil_cornrows.png` · 1:1 square · Upload: nothing · Used for: New: the soil under the corn walls and in the cornfields close by (Level 3).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bare soil between two rows of field corn in central Illinois in late September, seen straight down between the plants (no stalks in the square): dark brown-black prairie loam, dry and crusted on top, broken into crumbs and small clods 1 to 5 cm across with a few hairline cracks between them, pale grey-brown dust on their tops; dead corn leaves lying flat on it, straw-brown, curled and torn, a few fallen bits of tassel and silk, tiny green weed seedlings, and a few small pale pebbles of glacial gravel. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 72. Disked field (Illinois) · `ground_soil_disked`

**Image made.** `art/references/ground/ground_soil_disked.png` is in the repo.

Save as `art/references/ground/ground_soil_disked.png` · 1:1 square · Upload: nothing · Used for: New: the ploughed fields beside the road (Level 3's plowed crop).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a freshly disked Illinois field in early autumn: loose, dark brown-black soil turned into rough clods 2 to 10 cm across with finer crumbs between them, the clods' tops dried a paler grey-brown, the gaps between them darker and slightly moist; bits of chopped corn stalk, husk and leaf worked in, straw-tan and grey; a few small stones. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 73. Harvested cornfield (Illinois) · `ground_corn_stubble`

**Image made.** `art/references/ground/ground_corn_stubble.png` is in the repo.

Save as `art/references/ground/ground_corn_stubble.png` · 1:1 square · Upload: nothing · Used for: New: the stubble fields (Level 3's stubble crop; the harvest has begun).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a harvested Illinois cornfield in October: exactly three rows of cut corn stalk stubs running straight across the square from left to right, evenly spaced, each stub 10 to 20 cm tall, seen from above as pale tan, splintered rings; between and over them a thick tangle of chopped stalks, husks, cobs and dry leaves in straw-tan, bleached grey and pale gold, with dark soil showing through in places. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 74. Mown highway verge (Illinois) · `ground_verge_mown`

**Image made.** `art/references/ground/ground_verge_mown.png` is in the repo.

Save as `art/references/ground/ground_verge_mown.png` · 1:1 square · Upload: nothing · Used for: New: the highway's verges close by, under the grass tufts (Levels 1 to 3).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the mown grass verge of an Illinois highway in late September: a dense mat of short roadside grass cut 10 cm high a few weeks ago and grown back a little, tall fescue and smooth brome blades in mixed green, olive and straw-gold, many dry and bleached, with cut stems and old clippings lying flat among them; patches of white clover and broadleaf plantain, a few dandelion rosettes, a sprig of foxtail lying over, and here and there a small bare patch of grey-brown soil and pale road dust. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 75. Farmyard lawn (Illinois) · `ground_lawn_farmyard`

**Image made.** `art/references/ground/ground_lawn_farmyard.png` is in the repo.

Save as `art/references/ground/ground_lawn_farmyard.png` · 1:1 square · Upload: nothing · Used for: New: the farms' lawns (Farmstead).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the lawn in front of an Illinois farmhouse in late September: Kentucky bluegrass mown 6 cm high, mostly green, with straw-yellow patches where the summer burned it, white clover and creeping charlie through it, and a few fallen cottonwood leaves, yellow and brown, lying on it. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 76. County gravel road (Illinois) · `ground_gravel_county`

**Image made.** `art/references/ground/ground_gravel_county.png` is in the repo.

Save as `art/references/ground/ground_gravel_county.png` · 1:1 square · Upload: nothing · Used for: New: the section roads and the farms' drives.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a county gravel road in Illinois, about 1 m across: crushed pale grey and off-white limestone, stones 1 to 3 cm packed into fine pale grit and dust, a few loose stones on top, faint darker grey where it is packed hardest; evenly spread, with no ruts, edges or grass in the square. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 77. Highway shoulder (Illinois) · `ground_shoulder_gravel`

**Image made.** `art/references/ground/ground_shoulder_gravel.png` is in the repo.

Save as `art/references/ground/ground_shoulder_gravel.png` · 1:1 square · Upload: nothing · Used for: New: the road's shoulders close by (drawn from rules today: round stones in grit).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the gravel shoulder of an old two-lane highway, about 1 m across: compacted dark grey crushed stone 1 to 4 cm, black crumbs of broken asphalt from the road's edge, tan grit and dust packed between, a few dry weed stems and grass blades lying flat. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 78. Old two-lane blacktop · `ground_asphalt_old`

**Image made.** `art/references/ground/ground_asphalt_old.png` is in the repo.

Save as `art/references/ground/ground_asphalt_old.png` · 1:1 square · Upload: nothing · Used for: New: the road surface close to the car, under its painted lanes, cracks and patches.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the asphalt of a two-lane highway laid decades ago, about 1 m across: grey to dark grey, the black binder worn off its top so the stone of the mix shows, small grey, tan and black chips 0.5 to 1.5 cm set close together; a few fine hairline cracks, a soft darker patch of newer sealing tar and a faint oil stain; no paint or lines. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 79. Town lot cinders (Illinois) · `ground_town_lot`

**Image made.** `art/references/ground/ground_town_lot.png` is in the repo.

Save as `art/references/ground/ground_town_lot.png` · 1:1 square · Upload: nothing · Used for: New: the towns' lots and back yards (Springfield).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bare ground of a small-town lot behind a filling station: packed black and rust-brown cinders and grey gravel, fine dust over it, two or three old dark oil stains soaked in, and a few weeds (plantain, crabgrass) growing up through it. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 80. Red dirt (Oklahoma) · `ground_red_dirt`

**Image made.** `art/references/ground/ground_red_dirt.png` is in the repo.

Save as `art/references/ground/ground_red_dirt.png` · 1:1 square · Upload: nothing · Used for: New: Oklahoma's red-dirt fields and bare verges (Level 8).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bare red dirt at the edge of a western Oklahoma field in early October: fine brick-red to rust-orange silty soil, dry and powdery, a thin crust broken into small plates by hairline cracks, low wind ripples of loose red dust in places, small chips of red sandstone and a few white flakes of gypsum, and dry grass stems lying flat. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 81. Ploughed red field (Oklahoma) · `ground_red_plowed`

**Image made.** `art/references/ground/ground_red_plowed.png` is in the repo.

Save as `art/references/ground/ground_red_plowed.png` · 1:1 square · Upload: nothing · Used for: New: Oklahoma's ploughed fields (Level 8's plowed crop).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a ploughed field in western Oklahoma: exactly four low furrows of red-brown soil running straight across the square from left to right, evenly spaced, rough clods 2 to 8 cm, rust-red with darker brick-red in the shade between them, pale dusty tops, a few small red sandstone chips and old wheat straw worked in. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 82. Wheat stubble (Oklahoma) · `ground_wheat_stubble`

**Image made.** `art/references/ground/ground_wheat_stubble.png` is in the repo.

Save as `art/references/ground/ground_wheat_stubble.png` · 1:1 square · Upload: nothing · Used for: New: Oklahoma's stubble fields (Level 8).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a winter wheat field in western Oklahoma months after harvest: exactly ten rows of stubble running straight across the square from left to right, evenly spaced, each stalk cut 15 to 20 cm high and seen from above as pale gold, sun-bleached stubs; loose straw lying between the rows and red soil showing beneath, with a few green volunteer wheat shoots. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 83. Shortgrass range (Oklahoma) · `ground_shortgrass`

**Image made.** `art/references/ground/ground_shortgrass.png` is in the repo.

Save as `art/references/ground/ground_shortgrass.png` · 1:1 square · Upload: nothing · Used for: New: Oklahoma's pastures and grassy verges (Levels 7 and 8).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the mixed-grass range of western Oklahoma in early October, seen straight down: low mats of short, curly, grey-green buffalo grass and blue grama gone part straw-brown, a few sideoats grama stems lying over, small patches of bare red soil between the mats, and a dry cow pie or two flattened and grey. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 84. Ozark forest floor (Missouri) · `ground_ozark_forest`

**Not made yet.** Save it as `art/references/ground/ground_ozark_forest.png`.

Save as `art/references/ground/ground_ozark_forest.png` · 1:1 square · Upload: nothing · Used for: Later: Level 5, the Ozarks' verges and woods.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the floor of an Ozark oak and hickory wood in October: a layer of fallen oak leaves in brown, tan and rust, some still red, a few hickory nut husks and acorns, small grey chert stones, and red-brown clay showing between the leaves. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 85. Caliche and grama (Texas Panhandle) · `ground_caliche`

**Not made yet.** Save it as `art/references/ground/ground_caliche.png`.

Save as `art/references/ground/ground_caliche.png` · 1:1 square · Upload: nothing · Used for: Later: Levels 9 and 10, the Panhandle.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the dry ground of the Texas Panhandle beside the road: pale, chalky tan caliche soil, hard and dusty, with white crumbs of lime, small pebbles, and low tufts of blue grama and buffalo grass gone straw-brown. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 86. Mesa country (New Mexico) · `ground_mesa_soil`

**Not made yet.** Save it as `art/references/ground/ground_mesa_soil.png`.

Save as `art/references/ground/ground_mesa_soil.png` · 1:1 square · Upload: nothing · Used for: Later: Level 11, Tucumcari and Santa Rosa.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the dry soil of the mesa country round Tucumcari: red-orange sandy soil with scattered pale sandstone and dark basalt pebbles, a thin dark crust of desert moss in patches, and small tufts of blue grama and dry snakeweed stems. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 87. Badlands clay (Arizona) · `ground_badlands_clay`

**Image made.** `art/references/ground/ground_badlands_clay.png` is in the repo.

Save as `art/references/ground/ground_badlands_clay.png` · 1:1 square · Upload: nothing · Used for: Later: Level 13, the Painted Desert (its hills' bands are coloured in the game).

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bare clay of the Painted Desert's badlands, about 1 m across: swelling bentonite clay dried into a puffy, cracked "popcorn" crust of little rounded lumps, a soft pale lavender-grey, with fine dust between the lumps and a few small chips of red and white petrified wood. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 88. Desert pavement (California) · `ground_desert_pavement`

**Image made.** `art/references/ground/ground_desert_pavement.png` is in the repo.

Save as `art/references/ground/ground_desert_pavement.png` · 1:1 square · Upload: nothing · Used for: Later: Level 18, Highway 78's flats.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of a desert pavement in the Colorado Desert: pebbles 1 to 4 cm packed tightly side by side, varnished dark brown to black on top, a few paler pink and grey ones among them, set in pale tan silt that shows between them. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 89. Dry wash sand (California) · `ground_wash_sand`

**Image made.** `art/references/ground/ground_wash_sand.png` is in the repo.

Save as `art/references/ground/ground_wash_sand.png` · 1:1 square · Upload: nothing · Used for: Later: Level 18, the Texas Dip's sand in San Felipe Wash.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the bed of a dry desert wash in Anza-Borrego: coarse, loose tan and grey granite sand with small rounded pebbles and a few cobbles, swept into faint ripples by the last flash flood, with fine pale silt in the hollows. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 90. Dune sand (California) · `ground_dune_sand`

**Image made.** `art/references/ground/ground_dune_sand.png` is in the repo.

Save as `art/references/ground/ground_dune_sand.png` · 1:1 square · Upload: nothing · Used for: Later: Level 18, the Glamis dunes and the drifts on the road.

```text
Create a 1:1 square image.

A seamless, tileable texture photograph of the fine, clean sand of the Algodones Dunes, pale honey-gold, combed by the wind into small, even ripples a few centimetres apart running across the square from left to right. Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, the square being about 2 m across in life unless the description gives another size. Let it fill the whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so the left edge continues into the right and the top into the bottom with no seam, and let nothing in it stand out enough to show when it repeats: no single big stone, plant, patch or stain.

Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, with only the soft shade down in the gaps between stones, clods and blades, and keep it free of direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.
```

### 91. Short verge grass (Illinois) · `grass_verge_tufts`

**Image made.** `art/references/ground/grass_verge_tufts.png` is in the repo.

Save as `art/references/ground/grass_verge_tufts.png` · 1:1 square · Upload: nothing · Used for: New: the verge's short grass (grass_tuft), close to the car, in place of its grown blades.

```text
Create a 1:1 square image.

A cut-out reference photograph of the short grass of a mown Illinois highway verge in late September, grown back 20 to 40 cm since its last mowing: fine blades, green at their base and turning olive and straw-gold above, a few stems with small nodding seed heads, and dry, bent, bleached blades among the green. Arrange four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm tall in life. Each grows up from the bottom middle of its quarter, its base cut off clean at the soil line with no soil showing, its blades spreading up and out to fill most of its quarter, with clear background all round it, touching neither another tuft nor the edge. Show them straight on from the side at their own height, flat and without perspective: the same grass, each tuft shaped differently. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 92. Dry straw grass (Illinois and Texas) · `grass_dry_tufts`

**Image made.** `art/references/ground/grass_dry_tufts.png` is in the repo.

Save as `art/references/ground/grass_dry_tufts.png` · 1:1 square · Upload: nothing · Used for: New: the dry patches of the verges (L10's dry roadsides), mixed in with the green tufts.

```text
Create a 1:1 square image.

A cut-out reference photograph of the dead, dry grass of a roadside in a dry autumn: whole tufts gone straw, bleached pale gold and tan with grey tips, stiff and brittle, some blades broken and lying over, a few empty seed heads. Arrange four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm tall in life. Each grows up from the bottom middle of its quarter, its base cut off clean at the soil line with no soil showing, its blades spreading up and out to fill most of its quarter, with clear background all round it, touching neither another tuft nor the edge. Show them straight on from the side at their own height, flat and without perspective: the same grass, each tuft shaped differently. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 93. Buffalo grass and blue grama (Oklahoma) · `grass_shortgrass_tufts`

**Image made.** `art/references/ground/grass_shortgrass_tufts.png` is in the repo.

Save as `art/references/ground/grass_shortgrass_tufts.png` · 1:1 square · Upload: nothing · Used for: New: Oklahoma's verges close by (Levels 7 and 8).

```text
Create a 1:1 square image.

A cut-out reference photograph of tufts of the shortgrass prairie of western Oklahoma in early October: low, curly, grey-green buffalo grass 10 to 15 cm high, and blue grama with fine thin stems about 30 cm tall each carrying one curved, eyelash-shaped seed head, the blades going straw-brown at their tips. Arrange four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm tall in life. Each grows up from the bottom middle of its quarter, its base cut off clean at the soil line with no soil showing, its blades spreading up and out to fill most of its quarter, with clear background all round it, touching neither another tuft nor the edge. Show them straight on from the side at their own height, flat and without perspective: the same grass, each tuft shaped differently. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

### 94. Desert bunchgrass (Arizona and California) · `grass_desert_bunch`

**Not made yet.** Save it as `art/references/ground/grass_desert_bunch.png`.

Save as `art/references/ground/grass_desert_bunch.png` · 1:1 square · Upload: nothing · Used for: Later: Levels 13 to 18, the desert verges.

```text
Create a 1:1 square image.

A cut-out reference photograph of bunchgrasses of the desert Southwest in October: big galleta, a dense clump of stiff, woody, grey-green to straw-coloured stems 50 to 70 cm tall, and desert needlegrass, a tuft of fine, wiry blades with long silvery awns, both dry and pale after the summer. Arrange four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being about 60 cm tall in life. Each grows up from the bottom middle of its quarter, its base cut off clean at the soil line with no soil showing, its blades spreading up and out to fill most of its quarter, with clear background all round it, touching neither another tuft nor the edge. Show them straight on from the side at their own height, flat and without perspective: the same grass, each tuft shaped differently. Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps between the leaves.

Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, so each part shows its own colour with only the soft shade the parts cast on each other, and keep it free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic effects, text, labels, rulers, signatures, borders or watermarks.
```

## Upgrades

The four car upgrades worth trying in Meshy, each shown on its own, not on a car, in the same realistic style as the vehicles. The rest stay scripted.

### 95. Plough blade · `plow_blade`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `plow_blade_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/plow_blade.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a welded steel snow-plough blade made to bolt onto the front of a car: a wide, curved blade with bolted brackets on its back and scraped, dull grey paint. It is about 2.2 m wide, 0.76 m tall and 0.86 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The front view shows the curved face of the blade; the back view its bolted brackets. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 96. Spiked bumper · `spiked_bumper`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `spiked_bumper_views.png` · 3:2 landscape · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/spiked_bumper.glb`

```text
Create a 3:2 landscape image.

A model sheet for building a 3D model of a heavy welded steel front bumper bar studded with a row of short, blunt cone spikes, with two mounting brackets behind it. It is about 2 m wide, 0.28 m tall and 0.5 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The spikes point forward, at us in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 97. Roof spotlight · `roof_spotlight`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `roof_spotlight_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/roof_spotlight.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a big round roof-mounted spotlight on a swivel bracket and a flat base plate: a black housing, a chrome rim and a clear lens. It is about 50 cm wide, 42 cm tall and 40 cm deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The lamp faces forward, its round lens towards us in the front view. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

### 98. Harpoon launcher · `harpoon_launcher`

**Scripted stand-in.** In the game as a simple scripted stand-in; a Meshy model would replace it.

Save as `harpoon_launcher_views.png` · 1:1 square · Upload: nothing · Meshy target 1,500 triangles · Model: `art/meshy/upgrades/harpoon_launcher.glb`

```text
Create a 1:1 square image.

A model sheet for building a 3D model of a roof-mounted harpoon launcher made from scrap: a steel tube on a swivel mount with a flat base, a barbed harpoon tip sticking out of the front of the tube, and a cable reel at the back. It is about 0.36 m wide, 0.29 m tall and 1.1 m deep: keep those proportions. Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front view at top left; the left side view at top right, seen from its left so it faces left; the right side view at bottom left, seen from its right so it faces right; and the back view at bottom right. Treat the four views as one object turned round, so every part keeps its place and its count: its right side is on the left of the picture in the front view and on the right of the picture in the back view; the left side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views. It is a single car part on its own, not fitted to a car: the front view looks at it from the front of the car it bolts onto, the back view at it from behind, and the side views show its depth. The barbed tip points forward, at us in the front view; the cable reel is at the back. Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four drawings, unlabeled.

Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game or real vehicle.
```

## Optional: story characters

Named in the story but not modelled yet. Make them only if you want them on screen; the heights are my suggestion.

### 99. "Saint Christopher", Rust Saints leader · `saint_christopher`

**Not made yet.** Not in the game yet.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of him is in the game yet; 1.95 m is my suggested height.

**Optional** · Model: `art/meshy/characters/saint_christopher.fbx` · Height 1.95 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`saint_christopher_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the tow chain runs from his left shoulder to his right hip, the same way in every view.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Chain the wrong way: *Using the image you just made, make the tow chain run from his left shoulder down to his right hip (from the right of the picture to the left in the front view), and keep everything else the same.*
4. Save them as `saint_christopher_front.png`, `saint_christopher_left.png`, `saint_christopher_right.png` and `saint_christopher_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his tow chain crosses his body one way, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.95 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/saint_christopher.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `saint_christopher_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of the leader of a fictional road gang, for building a 3D model: a huge, barrel-chested man in his fifties with a thick grey beard and a bald head, welding goggles on a strap round his neck, a long rust-brown leather duster coat over oil-stained mechanic's coveralls, and a heavy steel tow chain worn across his chest like a sash, from his left shoulder down to his right hip. Big steel-toed boots and thick work gloves. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.95 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. In this front view the chain runs from his shoulder on the right-hand side of the picture down to his hip on the left. A stern, calm face, the mouth closed under the beard.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `saint_christopher_left.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long duster coat, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his bald head and thick grey beard in profile, the welding goggles hanging at his throat, the long duster coat falling to his calves over the coveralls, the tow chain, the steel-toed boots and the gloved near hand. This is his left side: the tow chain comes over his near shoulder.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `saint_christopher_right.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long duster coat, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his bald head and thick grey beard in profile, the welding goggles hanging at his throat, the long duster coat falling to his calves over the coveralls, the tow chain, the steel-toed boots and the gloved near hand. This is his right side: the tow chain wraps round his near hip.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `saint_christopher_back.png`

1:1 square · Upload: `saint_christopher_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same long duster coat, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show his back clearly: the back of his bald head and thick neck; the long rust-brown duster coat falling to his calves, with a vent up the back; the tow chain crossing his back from his left shoulder (on the left of the picture) down to his right hip (on the right of the picture); the heels of his steel-toed boots; and the backs of his gloved hands.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Huge barrel-chested man in his fifties, bald head, thick grey beard, welding goggles round his neck, long rust-brown leather duster coat over oil-stained mechanic's coveralls, heavy steel tow chain across the chest from left shoulder to right hip, big steel-toed boots, thick work gloves. No text.
```

### 100. Dr. Amara Kessler · `dr_kessler`

**Not made yet.** Not in the game yet.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so her scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of her is in the game yet; 1.68 m is my suggested height.

**Optional** · Model: `art/meshy/characters/dr_kessler.fbx` · Height 1.68 m · Meshy target 6,000 triangles · Symmetry on

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes her. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`dr_kessler_front.png`): it fixes her scale, pose, colours and details for the others.
2. Check each image: she stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and her body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of her head and the soles of her feet at the same heights; in the left view she faces the left edge, in the right view the right edge, and in the back view her face is hidden; no outlines, shadow, floor or text.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put her arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from her body, with a clear gap of background between each arm and her sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax her hands so they hang naturally at rest: each palm turned in towards her thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make her clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make her the same size and in the same place in the frame as in the front view, the top of her head and the soles of her feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.*
4. Save them as `dr_kessler_front.png`, `dr_kessler_left.png`, `dr_kessler_right.png` and `dr_kessler_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Turn **symmetry on**: it keeps the two sides, hands and feet matching. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.68 m** and confirm. No animations are needed: the game poses her itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/dr_kessler.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `dr_kessler_front.png`

1:1 square · Upload: nothing (the prompt describes her)

```text
Create a 1:1 square image.

A full-length front view of a virologist in her late forties, for building a 3D model: a tired but steady woman with dark skin and short, grey-streaked natural hair, round glasses, a rumpled white lab coat hanging open over a teal sweater, grey trousers, sensible black shoes, and a radio headset resting round her neck. The lab coat has plain pockets and no badge. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. She is about 1.68 m tall.

She faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, her weight on both feet, feet flat, toes forward and slightly apart (about hip-width); her arms hanging loosely, angled about 40 degrees down and away from her body with the elbows very slightly bent, so a clear gap of background shows between each arm and her sides all the way from armpit to hand; her hands relaxed and natural, as if hanging at rest: palms turned in towards her thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; her shoulders relaxed and her head level, looking straight ahead. A tired but steady, calm face, the mouth closed.

Show only her: one full-length figure, centred, from the top of her head to the soles of her feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `dr_kessler_left.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same woman in the same white lab coat, seen exactly from her left side: a true 90-degree profile, so we see her left side and she faces the left edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: her round glasses and short natural hair in profile, the headset round her neck, the rumpled lab coat hanging open over the teal sweater, the coat's pocket, the grey trousers and the black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `dr_kessler_right.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same woman in the same white lab coat, seen exactly from her right side: a true 90-degree profile, so we see her right side and she faces the right edge of the image. She stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, her near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and her far arm hidden behind her body. Show her profile clearly: her round glasses and short natural hair in profile, the headset round her neck, the rumpled lab coat hanging open over the teal sweater, the coat's pocket, the grey trousers and the black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `dr_kessler_back.png`

1:1 square · Upload: `dr_kessler_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this woman, for her exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same woman in the same white lab coat, seen exactly from behind: we look at her back, and she faces away from us, into the picture, so her face is hidden. She stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from her body with a clear gap of background between each arm and her sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show her back clearly: the back of her head with its short, grey-streaked natural hair; the band of the radio headset at the back of her neck; the plain back of the rumpled white lab coat, with a vent and a half-belt; the grey trousers; and the heels of her black shoes.

Keep her the same size and in the same place as in the front view: the top of her head and the soles of her feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw her orthographic and straight on at her own chest height, with no perspective. Light her evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Woman in her late forties, dark skin, short grey-streaked natural hair, round glasses, radio headset round her neck, rumpled white lab coat open over a teal sweater, grey trousers, sensible black shoes. No text, no badges.
```

### 101. "Bishop" Varga · `bishop_varga`

**Not made yet.** Not in the game yet.

Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the A-pose Meshy's auto-rig needs; the other three are made with it attached, so his scale, pose and details match. All four share one square frame and scale (head and feet at the same heights), orthographic, evenly lit with no shadows, on plain light grey. No model of him is in the game yet; 1.88 m is my suggested height.

**Optional** · Model: `art/meshy/characters/bishop_varga.fbx` · Height 1.88 m · Meshy target 6,000 triangles · Symmetry off

1. Make the front view first, in a Gemini chat for this group, uploading nothing: the prompt describes him. In the same chat, make the left, right and back views, one per message, uploading the front view you made (`bishop_varga_front.png`): it fixes his scale, pose, colours and details for the others.
2. Check each image: he stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between each arm and his body in the front and back views, feet flat and slightly apart; each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned out or clenched; the same clothes, colours and details in all four, the top of his head and the soles of his feet at the same heights; in the left view he faces the left edge, in the right view the right edge, and in the back view his face is hidden; no outlines, shadow, floor or text; the bandolier runs from his right shoulder to his left hip, the same way in every view.
3. Fix a view by asking for just the change, in the same chat. Facing the wrong way: *Using the image you just made, flip it left to right and keep everything else the same.* Arms not in the A-pose: *Using the image you just made, put his arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from his body, with a clear gap of background between each arm and his sides, the hands relaxed with the fingers gently curled. Keep everything else the same.* Hands stiff or wrong: *Using the image you just made, relax his hands so they hang naturally at rest: each palm turned in towards his thigh, a thumb and four separate fingers loosely together and gently curled, not stretched flat, fanned out or clenched, and keep everything else the same.* Drifted from the front view: *Using the image you just made, make his clothes, colours and details exactly as in the front view, and keep everything else the same.* Wrong size or place: *Using the image you just made, make him the same size and in the same place in the frame as in the front view, the top of his head and the soles of his feet at the same heights, and keep everything else the same.* Outlines, shadow or floor: *Using the image you just made, remove the black outlines, the shadow and the floor, keep the same flat colours, and keep everything else the same.* Bandolier the wrong way: *Using the image you just made, make the bandolier run from his right shoulder down to his left hip (from the left of the picture to the right in the front view), and keep everything else the same.*
4. Save them as `bishop_varga_front.png`, `bishop_varga_left.png`, `bishop_varga_right.png` and `bishop_varga_back.png` in `art/references/`.
5. In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right and back. Leave **symmetry off** (or Auto): his bandolier crosses his body one way, and symmetry would copy it to both sides. Choose **Smart Topology** if it is offered, otherwise the newest model; texture **on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about **6,000** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where Meshy takes a texture prompt.
6. Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate fingers, none fused into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.
7. **Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, wrists, elbows, knees, groin), set the height to **1.88 m** and confirm. No animations are needed: the game poses him itself.
8. Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as `art/meshy/characters/bishop_varga.fbx` with the four images in `art/references/` (or upload them all in the chat). I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into its puppet parts along the rig.

#### Front · `bishop_varga_front.png`

1:1 square · Upload: nothing (the prompt describes him)

```text
Create a 1:1 square image.

A full-length front view of a charismatic desert warlord in his forties, for building a 3D model: a tall, lean man with olive skin, a neat black beard and slicked-back black hair. He wears a long sand-coloured coat with turquoise stitching over a black shirt, a bandolier of old radio valves and keys across his chest from his right shoulder down to his left hip, polished tan boots and a sun-faded red scarf round his neck. Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that folds and creases like real cloth. He is about 1.88 m tall.

He faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: upright and at ease, his weight on both feet, feet flat, toes forward and slightly apart (about hip-width); his arms hanging loosely, angled about 40 degrees down and away from his body with the elbows very slightly bent, so a clear gap of background shows between each arm and his sides all the way from armpit to hand; his hands relaxed and natural, as if hanging at rest: palms turned in towards his thighs, the fingers loosely together and gently curled, the thumb resting easily beside them, each finger still clearly separate; never stretched flat, fanned out or reaching, and never fists; his shoulders relaxed and his head level, looking straight ahead. In this front view the bandolier runs from his shoulder on the left-hand side of the picture down to his hip on the right. A confident, calm face with a faint smile, the mouth closed.

Show only him: one full-length figure, centred, from the top of his head to the soles of his feet, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Left · `bishop_varga_left.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from his left side: a true 90-degree profile, so we see his left side and he faces the left edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his slicked-back hair and neat beard in profile, the faded red scarf, the long sand-coloured coat with its turquoise stitching falling to his calves, the bandolier, and the polished tan boots. This is his left side: the bandolier crosses his near hip.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Right · `bishop_varga_right.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, face, hair, clothes, colours and every detail. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from his right side: a true 90-degree profile, so we see his right side and he faces the right edge of the image. He stands in the same A-pose as in the front view, seen from the side: upright, feet flat and slightly apart, his near arm hanging loosely, angled down and out from the shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and his far arm hidden behind his body. Show his profile clearly: his slicked-back hair and neat beard in profile, the faded red scarf, the long sand-coloured coat with its turquoise stitching falling to his calves, the bandolier, and the polished tan boots. This is his right side: the bandolier comes over his near shoulder.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Back · `bishop_varga_back.png`

1:1 square · Upload: `bishop_varga_front.png`

```text
Create a 1:1 square image.

Use the image I've uploaded: the front view of this man, for his exact size, position in the frame, proportions, hair, clothes, colours and every detail, seen here from behind. Match it exactly.

The same man in the same long sand-coloured coat, seen exactly from behind: we look at his back, and he faces away from us, into the picture, so his face is hidden. He stands in the same A-pose as in the front view, seen from behind: upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees down and away from his body with a clear gap of background between each arm and his sides, the hands relaxed with the palms turned in and the fingers gently curled, just as in the front view.

Show his back clearly: the back of his slicked-back black hair; the knot of the faded red scarf; the long sand-coloured coat with turquoise stitching along its seams and hem; the bandolier strap crossing his back from his right shoulder (on the right of the picture) down to his left hip (on the left of the picture); and the heels of his polished tan boots.

Keep him the same size and in the same place as in the front view: the top of his head and the soles of his feet at the same heights, centred, filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw him orthographic and straight on at his own chest height, with no perspective. Light him evenly and softly, with no cast shadows and no strong highlights. A plain, flat light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other objects.

Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and borderless. It is an original design, not based on any existing film, game, real person or real product.
```

#### Meshy texture prompt

For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:

```text
Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked shadows, no outlines. Tall lean man in his forties, olive skin, neat black beard, slicked-back black hair, long sand-coloured coat with turquoise stitching over a black shirt, bandolier of old radio valves and keys from right shoulder to left hip, sun-faded red scarf, polished tan boots. No text.
```

