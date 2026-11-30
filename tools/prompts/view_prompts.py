"""Prompts for multi-view images of every One Last Drive asset worth a Meshy model.

    python tools/prompts/view_prompts.py [--site DIR]

Writes docs/art/prompt-sheet-3d.md (ChatGPT prompts) and docs/art/prompt-sheet-3d-gemini.md (the same assets and
file names, worded for Gemini). With --site, also writes DIR/data.json, which build_page.py inlines into the web
version: copy buttons, a ChatGPT/Gemini switch, a checklist, and a tool that cuts a finished 2 by 2 sheet into the
four views Meshy wants.

People and zombies get four images each, one per view: the front first, in the A-pose Meshy's auto-rig needs, then
the left, right and back views, each made with the front view attached so they match it. Everything else gets one
image: the asset drawn four times in a 2 by 2 grid (front, left side, right side, back) at one scale on plain light
grey. Meshy builds the model from the four views (multi-image to 3D); it comes back as art/meshy/<kit>/<name>.glb
(rigged people and zombies as .fbx) for the Blender import to fit to docs/ASSET_CONTRACT.md.

The designs, the keep-scripted list and the Meshy settings come from docs/MESHY_PROMPTS.md; the sizes from the model
manifests in Assets/OneLastDrive/Resources/Models/<kit>/<name>.json, which this script only reads.
"""
import datetime
import html
import json
import pathlib
import re
import sys

import stallion   # same folder: Cal's car, part for part

ROOT = pathlib.Path(__file__).resolve().parents[2]
MODELS = ROOT / "Assets" / "OneLastDrive" / "Resources" / "Models"
DOCS = ROOT / "docs" / "art"
ARGS = sys.argv[1:]
SITE = pathlib.Path(ARGS[ARGS.index("--site") + 1]) if "--site" in ARGS else None

TOOLS = ("chatgpt", "gemini")
APP = {"chatgpt": "ChatGPT", "gemini": "Gemini"}

# ------------------------------------------------------------------ the shared paragraphs
# The game's look: the comic shader draws the ink lines and halftone dots itself, so the images must not.
STYLE = ("Art style: cinematic realism, as a reference for building a 3D model for a serious, story-driven game "
         "set on Route 66 after a zombie outbreak (the game adds its own comic-book shading on top). Photorealistic, "
         "film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and anatomy, real skin "
         "with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and concrete, with dust, dirt "
         "and wear where this prompt describes them. Grounded and serious: not cartoonish, cute, chunky, toy-like or "
         "stylised, no exaggerated proportions, no big eyes and no plastic look. Lit like a clean studio reference "
         "shot: soft, even, neutral light from all around, no cast shadows, no dramatic or coloured light, no strong "
         "highlights or lens effects, so every surface shows only its own colours. No outlines, halftone or comic "
         "effects. Plain flat light-grey background with no floor. No text, letters, numbers, logos, badges, "
         "licence-plate lettering, signatures, borders or watermarks. An original design, not based on any existing "
         "film, game, real person or real product.")
G_STYLE = ("Render it in cinematic realism, as the reference for building a 3D model for a serious, story-driven game "
           "set on Route 66 after a zombie outbreak, which adds its own comic-book shading on top. Give it "
           "photorealistic, film-quality detail, like a high-end film or AAA game asset: true-to-life proportions and "
           "anatomy, real skin with pores and fine wrinkles, real fabric weave, leather, denim, metal, wood and "
           "concrete, with dust, dirt and wear only where this prompt describes them. Keep it grounded and serious, "
           "never cartoonish, cute, chunky, toy-like or stylised, with natural proportions, natural eyes and no "
           "plastic look. Light it like a clean studio reference shot, softly and evenly from all around with neutral "
           "light, so nothing casts a shadow, nothing glares and every surface shows its own colour. The background "
           "is plain flat light grey, with no floor. The image is clean artwork only: free of outlines and comic "
           "effects, of text, letters, numbers, logos, badges and licence-plate lettering, and unsigned and "
           "borderless. It is an original design, not based on any existing film, game, real person or real "
           "product.")

# Vehicles and their bolt-on upgrades are realistic, film-quality models: the game lays its comic-book shading
# over them, so the images carry real proportions and materials but no lighting of their own.
REAL_STYLE = ("Art style: cinematic realism, a photorealistic, film-quality vehicle, as a reference for building a 3D "
              "model for a serious, story-driven game set on Route 66 after a zombie outbreak (the game adds its own "
              "comic-book shading on top). True-to-life proportions and engineering detail, like a high-end film or game vehicle asset: real "
              "panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear where this "
              "prompt describes them. Not chunky, stubby, rounded or toy-like, no oversized wheels and no cartoon "
              "exaggeration. Lit like a clean studio product shot: soft, even, neutral light from all around, no cast "
              "shadows, no dramatic or coloured light, no strong reflections, no lens effects, so the surfaces show "
              "only their own colours. No outlines, halftone or comic effects. Plain flat light-grey background with no "
              "floor. No text, letters, numbers, logos, badges, licence-plate lettering, signatures, borders or "
              "watermarks. An original design, not based on any existing film, game or real vehicle.")
G_REAL_STYLE = ("Render it in cinematic realism, as a photorealistic, film-quality vehicle: the reference for building a "
                "3D model for a serious, story-driven game set on Route 66 after a zombie outbreak, which adds its own "
                "comic-book shading on top. "
                "Give it true-to-life proportions and engineering detail, like a high-end film or game vehicle asset: "
                "real panel gaps and seams, chrome, rubber, glass, painted and bare metal, with rust, dust and wear only "
                "where this prompt describes them. Keep it at real-world scale and shape, never chunky, stubby, rounded "
                "or toy-like, with wheels of a real size. Light it like a clean studio product shot, softly and evenly "
                "from all around with neutral light, so nothing casts a shadow, nothing glares and every surface shows "
                "its own colour. The background is plain flat light grey, with no floor. The image is clean artwork "
                "only: free of outlines and comic effects, of text, letters, numbers, logos, badges and licence-plate "
                "lettering, and unsigned and borderless. It is an original design, not based on any existing film, "
                "game or real vehicle.")
# One vehicle per quarter: image models sometimes join two copies in a side view.
ONE_EACH = ("Each quarter holds exactly one complete vehicle, drawn once: never two vehicles, cabs or halves joined, "
            "overlapped or mirrored together in one view.")
G_ONE_EACH = ("Every quarter holds exactly one complete vehicle, drawn once, never two vehicles, cabs or halves joined, "
              "overlapped or mirrored together.")

ZOMBIE = ("The infected in this game are grim and realistic, like a serious zombie film, but never gory: no blood, "
          "no open wounds, no exposed bones or organs. They are people the virus has turned: sallow, desaturated "
          "grey-green skin, mottled and dry, with dark veins showing faintly at the temples and wrists, sunken cheeks "
          "and dark rings round the eyes, and eyes clouded pale with a faint yellow-green glow (so they read against "
          "any background), in torn, filthy clothes.")
G_ZOMBIE = ("The infected in this game are grim and realistic, like a serious zombie film, kept free of gore: the skin "
            "is whole and unbroken, the torn, filthy clothes are free of blood, and nothing inside the body shows. "
            "They are people the virus has turned, with sallow, desaturated grey-green skin, mottled and dry, dark "
            "veins showing faintly at the temples and wrists, sunken cheeks, dark rings round the eyes, and eyes "
            "clouded pale with a faint yellow-green glow, so they read against any background.")

# ------------------------------------------------------------------ people and zombies: one image per view
PRONOUNS = {"he": dict(he="he", He="He", his="his", His="His", him="him"),
            "she": dict(he="she", He="She", his="her", His="Her", him="her")}
ADULT = ("Realistic adult proportions and anatomy: a natural head and hands, real body weight, and clothing that "
         "folds and creases like real cloth.")

# Relaxed hands read as a real person standing at ease; stiff, flat, outstretched hands read as a mannequin. Meshy's
# auto-rig only needs the arms clear of the body and the fingers apart from each other, not flat.
HANDS = ("{his} hands relaxed and natural, as if hanging at rest: palms turned in towards {his} thighs, the fingers "
         "loosely together and gently curled, the thumb resting easily beside them, each finger still clearly "
         "separate; never stretched flat, fanned out or reaching, and never fists")
POSE = ("{He} faces the viewer squarely and stands in a relaxed, symmetrical A-pose, the pose Meshy's auto-rigging needs: "
        "upright and at ease, {his} weight on both feet, feet flat, toes forward and slightly apart (about hip-width); "
        "{his} arms hanging loosely, angled about 40 degrees down and away from {his} body with the elbows very slightly "
        "bent, so a clear gap of background shows between each arm and {his} sides all the way from armpit to hand; "
        + HANDS + "; {his} shoulders relaxed and {his} head level, looking straight ahead.")
SIDE = ("The same {short}, seen exactly from {his} {side} side: a true 90-degree profile, so we see {his} {side} side "
        "and {he} faces the {side} edge of the image. {He} stands in the same A-pose as in the front view, seen from "
        "the side: upright, feet flat and slightly apart, {his} near arm hanging loosely, angled down and out from the "
        "shoulder, the elbow very slightly bent, its hand relaxed with the palm turned in and the fingers gently curled, and {his} "
        "far arm hidden behind {his} body. Show {his} profile clearly: ")
BACK = ("The same {short}, seen exactly from behind: we look at {his} back, and {he} faces away from us, into the "
        "picture, so {his} face is hidden. {He} stands in the same A-pose as in the front view, seen from behind: "
        "upright, feet flat and slightly apart with the heels towards us, arms hanging loosely, angled about 40 degrees "
        "down and away from {his} body with a clear gap of background between each arm and {his} sides, the hands "
        "relaxed with the palms turned in and the fingers gently curled, just as in the front view.\n\nShow {his} "
        "back clearly: ")
FRAME_C = ("Only {him}: one full-length figure, centred, from the top of {his} head to the soles of {his} feet, filling "
           "about 85% of the image height, clear space all round, nothing cropped. Orthographic, no perspective, seen "
           "straight on at {his} chest height. Even, soft front lighting so the colours read true: no cast shadows, no "
           "strong highlights. Plain flat light-grey background: no floor, no shadow on the ground, no text, labels, "
           "frames or other objects.")
SAME_C = ("The same size and place in the frame as the attached front view: the top of {his} head and the soles of {his} "
          "feet at the same heights, centred, filling about 85% of the image height, clear space all round, nothing "
          "cropped. Orthographic, no perspective, seen straight on at {his} chest height. Even, soft lighting: no cast "
          "shadows, no strong highlights. Plain flat light-grey background: no floor, no shadow on the ground, no "
          "text, labels, frames or other objects.")
FRAME_G = ("Show only {him}: one full-length figure, centred, from the top of {his} head to the soles of {his} feet, "
           "filling about 85 percent of the image height, with clear space all round and nothing cropped. Draw {him} "
           "orthographic and straight on at {his} own chest height, with no perspective. Light {him} evenly and softly "
           "from the front, so the colours read true, with no cast shadows and no strong highlights. A plain, flat "
           "light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other "
           "objects.")
SAME_G = ("Keep {him} the same size and in the same place as in the front view: the top of {his} head and the soles of "
          "{his} feet at the same heights, centred, filling about 85 percent of the image height, with clear space all "
          "round and nothing cropped. Draw {him} orthographic and straight on at {his} own chest height, with no "
          "perspective. Light {him} evenly and softly, with no cast shadows and no strong highlights. A plain, flat "
          "light-grey background, with no floor, no shadow on the ground, and no text, labels, frames or other "
          "objects.")
CHECKS = [
    "{he} stands in a relaxed A-pose, arms hanging loosely about 40 degrees down and out, with a gap of background between "
    "each arm and {his} body in the front and back views, feet flat and slightly apart",
    "each hand relaxed, palm turned in, a thumb and four separate fingers gently curled: not stretched flat, fanned "
    "out or clenched",
    "the same clothes, colours and details in all four, the top of {his} head and the soles of {his} feet at the same "
    "heights",
    "in the left view {he} faces the left edge, in the right view the right edge, and in the back view {his} face is "
    "hidden",
    "no outlines, shadow, floor or text",
]
FIXES = [
    ("Facing the wrong way", "Flip this image left to right and keep everything else the same."),
    ("Arms not in the A-pose", "Put {his} arms in a relaxed A-pose: hanging loosely, angled about 40 degrees down and away from {his} "
                               "body, with a clear gap of background between each arm and {his} sides, the hands "
                               "relaxed with the fingers gently curled. Keep everything else the same."),
    ("Hands stiff or wrong", "Relax {his} hands so they hang naturally at rest: each palm turned in towards {his} "
                             "thigh, a thumb and four separate fingers loosely together and gently curled, not "
                             "stretched flat, fanned out or clenched, and keep everything "
                    "else the same."),
    ("Drifted from the front view", "Make {his} clothes, colours and details exactly as in the front view, and keep "
                                    "everything else the same."),
    ("Wrong size or place", "Make {him} the same size and in the same place in the frame as in the front view, the top "
                            "of {his} head and the soles of {his} feet at the same heights, and keep everything else "
                            "the same."),
    ("Outlines, shadow or floor", "Remove the black outlines, the shadow and the floor, keep the same flat colours, and "
                                  "keep everything else the same."),
]
GORE_FIX = ("Anything gory", "Remove any blood, wounds or bones, so the skin is whole and grey-green, and keep "
                             "everything else the same.")
GORE_CHECK = "nothing gory: whole grey-green skin with no blood, wounds or bones, and pale clouded eyes with a faint yellow-green glow"

# Each character: what the front view shows, then what the side and back views show. Text names his or her own left
# and right; "on the right of the picture" etc. is added where a part is on one side only, so the four views agree.
CHARACTERS = [
    dict(name="cal", group="people", title='Cal "Wheels" Navarro', pron="he", start=True,
         role="the game's hero, a former stunt driver",
         short="man in the same open leather jacket",
         looks="a lean, wiry man of 41, calm and watchful, with an original face of his own that does not resemble any real actor or famous person. Tan skin, short dark hair swept back with grey at the "
               "temples, and a five o'clock shadow along his jaw. He wears a worn brown leather jacket hanging open "
               "over a plain white T-shirt, a dark leather belt with a small square chrome buckle, dark indigo jeans, "
               "scuffed dark brown leather work boots and dark brown leather driving gloves.",
         face="A calm face with a dry, tired half-smile, the mouth closed.",
         side="his short swept-back hair with the grey at the temple, his ear, the stubbled jaw and the dry half-smile; "
              "the open leather jacket hanging from his shoulder, with the white T-shirt showing at the front; the "
              "belt with its chrome buckle at the front; the dark indigo jeans; the scuffed work boots; and the "
              "driving glove on his near hand",
         back="the back of his head, the short dark hair swept back and greying at the sides; the plain back of the "
              "worn brown leather jacket, with its collar, seams and creases; the belt showing below the jacket's hem; "
              "the backs of the dark indigo jeans; the heels of his work boots; and the backs of his gloved hands",
         checks=["the jacket open over the white T-shirt, the driving gloves on both hands"],
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Lean 41-year-old man, tan skin, short dark swept-back hair grey at the temples, stubble. "
               "Worn brown leather jacket open over a plain white T-shirt, dark leather belt with a small square chrome "
               "buckle, dark indigo jeans, scuffed dark brown leather work boots, dark brown leather driving gloves. "
               "No text, no logos."),
    dict(name="june", group="people", title="June Okafor", pron="she", start=True,
         role="the girl who rides with the hero",
         short="girl in the same yellow raincoat",
         looks="a brave, curious ten-year-old girl, tall for her age with an older child's face (not a little child), with brown skin, rosy cheeks, bright eyes and a big round puff of "
               "dark curly hair on top of her head, held with a yellow hair tie. She wears a bright sunflower-yellow "
               "raincoat cut in an A-line that flares out to just above her knees, with three wooden toggle buttons "
               "down the front, two patch pockets at the hips and the hood bunched behind her neck; plum-purple "
               "leggings; and white sneakers with a red stripe along each side.",
         proportions="Realistic proportions for a ten-year-old child: a natural face and hands, slim arms and legs, "
                     "and a coat and leggings that fold like real cloth.",
         pose_extra="Her hands are empty: no sketchbook, bag or anything else in them.",
         face="A calm, friendly, curious face with the mouth closed.",
         side="her round cheek, small nose and closed mouth; the big round puff of curly hair with the yellow hair tie "
              "at its base; the hood bunched at the back of her neck; the raincoat flaring from her shoulders to just "
              "above the knee, the toggle buttons along its front edge and the patch pocket on her near hip; the "
              "plum-purple leggings; the white sneaker with its red stripe; and her empty near hand",
         back="the back of her head and the big round puff of curly hair, with the yellow hair tie at its base; the "
              "hood bunched behind her neck and resting on her shoulders; the plain back of the yellow raincoat "
              "flaring to just above her knees, with a seam down the middle; the plum-purple leggings; the heels of "
              "her white sneakers, the red stripes showing along their sides; and the backs of her empty hands",
         checks=["her hands empty (no sketchbook)", "three wooden toggles and two pockets on the front, the hood bunched "
                                                    "behind the neck"],
         fixes=[("Something in her hands", "Take everything out of her hands, so they are open and empty, and keep "
                                           "everything else the same.")],
         note="Her red sketchbook stays a separate scripted prop (`Prop.Sketchbook`), so it is left out of the images; "
              "I re-attach it after import.",
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Ten-year-old girl, brown skin, rosy cheeks, big round puff of dark curly hair with a yellow "
               "hair tie. Sunflower-yellow A-line raincoat to the knees with three wooden toggle buttons, two patch "
               "pockets, hood bunched behind the neck. Plum-purple leggings, white sneakers with a red stripe. Empty "
               "hands. No text, no logos."),
    dict(name="gang_rider", group="people", title="Rust Saints rider", pron="he",
         role="a road-gang biker from a fictional gang",
         short="biker in the same leather vest",
         looks="a broad-shouldered man with pale skin, dark stubble on his shaved sides and a short, spiky rust-orange "
               "mohawk, aviator goggles pushed up on his forehead, and a rust-orange bandana tied over his nose and "
               "mouth. He wears a dark brown leather vest with rust-orange paint smears over a dark grey T-shirt, blue "
               "jeans, a black belt and black boots. On his left shoulder only, a riveted steel shoulder pad with "
               "three short blunt spikes; his right shoulder is plain T-shirt sleeve.",
         front_extra="The spiked pad is on his own left shoulder, so in this front view it is on the right-hand side "
                     "of the picture.",
         face="His eyes are calm and level above the bandana.",
         side="the mohawk in profile, the goggles on his forehead, the knot of the bandana at the back of his head, "
              "the leather vest over the grey T-shirt, the belt, the jeans and the black boots",
         left="This is his left side, so the riveted steel pad sits on his near shoulder, its three short blunt "
              "spikes in profile.",
         right="This is his right side: his near shoulder is plain T-shirt sleeve, and at most the tips of the spikes "
               "on the pad on his far (left) shoulder peep over the top.",
         back="the back of his head with the shaved sides and the short rust-orange mohawk; the knot of the bandana "
              "and the strap of the goggles; the back of the dark brown leather vest with a large rust-orange patch in "
              "the middle showing two crossed white wrenches, with no lettering; the grey T-shirt sleeves; the belt, "
              "the jeans and the heels of his black boots",
         back_extra="The spiked pad is on his left shoulder, which from behind is on the left-hand side of the picture.",
         checks=["the spiked pad on his left shoulder only, in every view (on the right of the picture from the front, "
                 "on the left from behind)", "the back patch is two crossed white wrenches with no letters"],
         fixes=[("Pad on the wrong shoulder", "Put the spiked steel pad on his left shoulder only (on the right of the "
                                              "picture in the front view), with plain T-shirt sleeve on his right "
                                              "shoulder, and keep everything else the same."),
                ("Letters on the patch", "Make the back patch two crossed white wrenches on rust orange, with no "
                                         "letters, and keep everything else the same.")],
         symmetry="his spiked pad is on one shoulder only",
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Broad-shouldered biker, pale skin, short spiky rust-orange mohawk, aviator goggles on the "
               "forehead, rust-orange bandana over nose and mouth. Dark brown leather vest with rust-orange smears and "
               "a back patch of two crossed white wrenches, dark grey T-shirt, blue jeans, black belt and boots. "
               "Spiked steel pad on the left shoulder only. No text."),
    dict(name="zombie_shambler", group="zombies", title="Shambler", pron="he", zombie=True, start=True,
         role="an infected man, a realistic zombie for a serious game",
         short="zombie in the same torn shirt",
         looks="an ordinary adult man turned zombie, with sickly, desaturated grey-green skin, glowing yellow-green "
               "eyes, a slack jaw showing a few blunt teeth and messy tufts of dark brown hair. He wears a torn, dirty "
               "off-white button shirt with a ragged hem, greyish-beige trousers and worn brown shoes. His shoulders "
               "are slightly hunched.",
         pose_extra="Even with his hunched shoulders, he holds the A-pose.",
         face="A blank, dazed stare, the jaw hanging slack.",
         side="the slightly hunched shoulders and the head pushed a little forward, the slack jaw, the tufts of hair, "
              "the torn shirt with its ragged hem, the trousers and the worn shoes",
         back="the back of his head with its messy tufts of dark brown hair; the back of the torn, dirty off-white "
              "shirt with its ragged hem; the greyish-beige trousers; the heels of his worn brown shoes; and the backs "
              "of his grey-green hands",
         meshy="Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even "
               "light, no baked shadows, no outlines. Adult man, sickly desaturated grey-green skin, pale clouded eyes with a faint yellow-green glow, slack "
               "jaw with a few blunt teeth, messy tufts of dark brown hair, slightly hunched. Torn dirty off-white "
               "button shirt with a ragged hem, greyish-beige trousers, worn brown shoes. No blood, no wounds."),
    dict(name="zombie_runner", group="zombies", title="Runner", pron="he", zombie=True,
         role="a fast, lean infected man, a realistic zombie for a serious game",
         short="zombie in the same tank top",
         looks="a wiry, athletic young adult turned zombie, with sickly, desaturated grey-green skin, glowing "
               "yellow-green eyes, short dark hair and a wide-open mouth. He wears a torn pale cream tank top with a "
               "ragged hem, faded grey-blue running shorts and worn white sneakers; his shins are bare.",
         face="His mouth gapes wide open.",
         side="the wiry build, the wide-open mouth in profile, the short dark hair, the tank top, the running shorts, "
              "the bare shins and the white sneakers",
         back="the back of his head with its short dark hair; the back of the torn cream tank top with its ragged hem, "
              "and his grey-green shoulders and arms; the grey-blue running shorts; the backs of his bare legs; and "
              "the heels of his worn white sneakers",
         meshy="Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even "
               "light, no baked shadows, no outlines. Wiry athletic young man, sickly desaturated grey-green skin, glowing yellow-green "
               "eyes, short dark hair, wide-open mouth. Torn pale cream tank top with a ragged hem, faded grey-blue "
               "running shorts, bare shins, worn white sneakers. No blood, no wounds."),
    dict(name="zombie_bloater", group="zombies", title="Bloater", pron="he", zombie=True,
         role="a \"bloater\", a grotesquely swollen infected man, a realistic zombie for a serious game",
         short="bloater zombie",
         looks="a heavy-set man swollen grotesquely by the infection: his belly and back are hugely distended and "
               "drum-tight, the stretched grey-green skin marbled with dark veins and dotted with about a dozen tight, "
               "glowing lime-green blisters. A bald head, the eyes clouded pale with a faint yellow-green glow, heavy "
               "arms, thick legs and bare, dirty feet. The rags of torn beige trousers are knotted round his waist.",
         proportions="Realistic anatomy taken to a disturbing extreme: a real human body, but the swollen trunk is "
                     "by far the biggest part of him.",
         pose_extra="His thin arms angle out far enough to clear the huge round belly, with a gap of background "
                    "between each arm and the belly.",
         face="A slack, swollen face with heavy lids, the mouth closed.",
         side="the hugely swollen belly and back bulging out in front and behind, the blisters over the curve, the "
              "bald head, the rags round his waist, and the thick legs and bare feet",
         back="the back of his bald head; the swollen back with its glowing lime-green blisters, as distended as the "
              "belly; the rags knotted round his waist; and the backs of his thick legs and his bare heels",
         checks=["the belly and back swollen and drum-tight, the blisters glowing lime-green and whole, not burst"],
         meshy="Photorealistic film-quality infected man, grim, not gory, true-to-life skin and torn fabric, even "
               "light, no baked shadows, no outlines. Heavy-set man, belly and back hugely swollen and drum-tight, a dozen glowing "
               "lime-green blisters, sallow mottled grey-green skin with dark veins, bald head, pale clouded eyes with "
               "a faint yellow-green glow, thick legs, bare feet, torn beige trouser rags at the waist. No blood, no "
               "wounds."),
    dict(name="zombie_brute", group="zombies", title="Brute", pron="he", zombie=True,
         role="a \"brute\", a hulking infected giant, a realistic zombie for a serious game",
         short="brute zombie in the same overalls",
         looks="a giant, far taller and wider than a normal man, with enormous shoulders, bulging neck muscles, huge "
               "forearms and big hands, and a small head with a heavy brow ridge and pale clouded eyes with a faint yellow-green glow. "
               "Sickly, desaturated grey-green skin. He wears faded blue-grey work overalls with chrome buttons on the "
               "bib over a torn cream work shirt with a ragged hem, and heavy brown work boots.",
         proportions="Realistic anatomy on a giant scale: a real human body, about 2.6 m tall, with massive shoulders, "
                     "arms and hands, a thick neck and heavy legs; the head looks small only beside the shoulders.",
         pose_extra="His huge arms angle out wide enough to clear his bulky body, with a gap of background between "
                    "each arm and his sides, and his big hands hang relaxed, the fingers gently curled, not fists.",
         face="A heavy, vacant scowl under the brow ridge, the mouth closed.",
         side="the enormous shoulders, the small head pushed forward on the thick neck, the heavy brow ridge, the bib "
              "of the overalls with its chrome buttons, the torn shirt sleeve, the huge forearm and relaxed hand, and the "
              "heavy work boots",
         back="the back of his small head and thick, bulging neck; the broad back of the torn cream work shirt; the "
              "crossed straps of the blue-grey overalls over it; the seat and legs of the overalls; and the heels of "
              "his heavy brown boots",
         checks=["far taller and broader than the other zombies would be, with relaxed hands, not fists"],
         meshy="Photorealistic film-quality infected giant, grim, not gory, true-to-life skin and fabric, even "
               "light, no baked shadows, no outlines. Far taller and wider than a man, enormous shoulders, bulging neck, huge "
               "forearms, small head with a heavy brow ridge, pale clouded eyes with a faint yellow-green glow, sickly desaturated "
               "grey-green skin. Faded blue-grey work overalls with chrome bib buttons, torn cream work shirt with a "
               "ragged hem, heavy brown work boots. No blood, no wounds."),
    # Optional: named in the story, not modelled yet.
    # Two women among the infected, for variety in the hordes: a runner and a shambler. The runner is a young adult,
    # not a child: the player rams the infected, and image tools refuse infected children anyway.
    dict(name="zombie_student", group="zombies", title="Runner, a young woman", pron="she", zombie=True, height=1.65,
         role="a fast, lean infected young woman, a realistic zombie for a serious game",
         short="zombie in the same maroon hoodie",
         looks="a slim young woman of about 19 turned zombie, with sickly, desaturated grey-green skin, glowing "
               "yellow-green eyes and long dark brown hair in a loose ponytail coming undone, a few strands falling "
               "across her face. She wears an oversized faded maroon hoodie with no print, its hood down, torn at one "
               "cuff and along the hem; a small faded dark-green backpack on both shoulders; ripped light-blue jeans; "
               "and worn grey canvas sneakers.",
         face="Her mouth hangs half open, the eyes blank.",
         side="the slim build, the head tipped a little forward, the half-open mouth in profile, the ponytail falling "
              "down her back, the oversized maroon hoodie with its hood down, the backpack on her back, the ripped "
              "jeans and the grey canvas sneakers",
         back="the back of her head with the loose dark brown ponytail; the hood of the maroon hoodie lying down "
              "between her shoulders; the small dark-green backpack on both shoulders; the backs of the ripped "
              "light-blue jeans; and the heels of her grey canvas sneakers",
         checks=["the backpack on both shoulders and the hood down, in every view", "no print or writing on the hoodie"],
         meshy="Photorealistic film-quality infected young woman, grim, not gory, true-to-life skin and torn fabric, "
               "even light, no baked shadows, no outlines. Slim woman of about 19, sickly desaturated grey-green skin, "
               "pale clouded eyes with a faint yellow-green glow, long dark brown hair in a loose ponytail coming "
               "undone, mouth half open. Oversized faded maroon hoodie with no print, torn at one cuff and the hem, "
               "small faded dark-green backpack, ripped light-blue jeans, worn grey canvas sneakers. No blood, no "
               "wounds, no text."),
    dict(name="zombie_waitress", group="zombies", title="Shambler, a woman", pron="she", zombie=True, height=1.68,
         role="an infected woman, a realistic zombie for a serious game",
         short="zombie in the same diner uniform",
         looks="a woman of about 45 turned zombie, a roadside-diner waitress, with sickly, desaturated grey-green skin, "
               "glowing yellow-green eyes and greying auburn hair in a bun coming loose, strands hanging by her face. "
               "She wears a faded mint-green waitress dress with short sleeves, a white collar and a row of white "
               "buttons down the front; a grubby white apron tied at the waist, with a small front pocket; a blank "
               "name badge on her chest; beige tights laddered at both knees; and worn white work shoes. Her shoulders "
               "are slightly hunched.",
         pose_extra="Even with her hunched shoulders, she holds the A-pose.",
         face="A slack, vacant stare, the mouth slightly open.",
         side="the slightly hunched shoulders and the head pushed a little forward, the loose bun and the stray "
              "strands, the slack mouth in profile, the mint dress with its white collar, the apron tied at the waist "
              "with its bow at the back, the laddered tights and the white work shoes",
         back="the back of her head with the loose greying auburn bun; the plain back of the mint dress; the apron's "
              "ties knotted in a bow at the small of her back; the beige tights; and the heels of her white work shoes",
         checks=["the apron's bow at the back, its pocket at the front", "the name badge blank, with no writing"],
         meshy="Photorealistic film-quality infected woman, grim, not gory, true-to-life skin and worn fabric, even "
               "light, no baked shadows, no outlines. Woman of about 45, sickly desaturated grey-green skin, pale "
               "clouded eyes with a faint yellow-green glow, greying auburn hair in a loose bun, slack mouth, slightly "
               "hunched. Faded mint-green diner waitress dress with short sleeves, white collar and white buttons, "
               "grubby white apron with a front pocket, blank name badge, beige tights laddered at both knees, worn "
               "white work shoes. No blood, no wounds, no text."),
    dict(name="zombie_attendant", group="zombies", title="Shambler, the gas station attendant", pron="he", zombie=True,
         height=1.75, role="an infected man, a realistic zombie for a serious game",
         short="zombie in the same gas station uniform",
         looks="a man of about 40 turned zombie, a roadside gas station attendant, with sickly, desaturated grey-green "
               "skin, pale clouded eyes with a faint yellow-green glow and short dark hair under a faded red work cap. "
               "He wears a red short-sleeved work shirt with a white stripe across the chest and a blank name patch, "
               "torn at the hem and half untucked; faded blue jeans worn through at one knee; a plain leather belt; and "
               "scuffed brown work boots. In his right hand he still grips a fuel-pump nozzle trailing a short length "
               "of torn black hose. His shoulders sag forward.",
         pose_extra="Even holding the nozzle, he keeps the A-pose: the nozzle hangs from his right hand, pointing down.",
         face="A slack, vacant stare, the mouth hanging open.",
         side="the sagging shoulders and the head pushed a little forward under the red cap, the slack mouth in "
              "profile, the red work shirt with its white stripe, the torn hem, the jeans and the work boots",
         left="This is his left side: his empty left hand hangs nearest us.",
         right="This is his right side: the fuel nozzle and its torn hose hang from his near hand.",
         back="the back of the red cap and his neck; the plain back of the red work shirt, half untucked; the jeans and "
              "belt; and the heels of his work boots",
         checks=["the fuel nozzle in his right hand, with its short torn hose", "the name patch blank, with no writing"],
         meshy="Photorealistic film-quality infected man, grim, not gory, true-to-life skin and worn fabric, even "
               "light, no baked shadows, no outlines. Gas station attendant of about 40, sickly desaturated "
               "grey-green skin, pale clouded eyes with a faint yellow-green glow, faded red work cap, red "
               "short-sleeved work shirt with a white chest stripe and blank name patch, torn hem, faded jeans, "
               "work boots, a fuel nozzle with torn hose in his right hand. No blood, no wounds, no text."),
    dict(name="saint_christopher", group="optional", title='"Saint Christopher", Rust Saints leader', pron="he",
         height=1.95, role="the leader of a fictional road gang",
         short="man in the same long duster coat",
         looks="a huge, barrel-chested man in his fifties with a thick grey beard and a bald head, welding goggles on "
               "a strap round his neck, a long rust-brown leather duster coat over oil-stained mechanic's coveralls, "
               "and a heavy steel tow chain worn across his chest like a sash, from his left shoulder down to his "
               "right hip. Big steel-toed boots and thick work gloves.",
         front_extra="In this front view the chain runs from his shoulder on the right-hand side of the picture down "
                     "to his hip on the left.",
         face="A stern, calm face, the mouth closed under the beard.",
         side="his bald head and thick grey beard in profile, the welding goggles hanging at his throat, the long "
              "duster coat falling to his calves over the coveralls, the tow chain, the steel-toed boots and the "
              "gloved near hand",
         left="This is his left side: the tow chain comes over his near shoulder.",
         right="This is his right side: the tow chain wraps round his near hip.",
         back="the back of his bald head and thick neck; the long rust-brown duster coat falling to his calves, with a "
              "vent up the back; the tow chain crossing his back from his left shoulder (on the left of the picture) "
              "down to his right hip (on the right of the picture); the heels of his steel-toed boots; and the backs "
              "of his gloved hands",
         checks=["the tow chain runs from his left shoulder to his right hip, the same way in every view"],
         fixes=[("Chain the wrong way", "Make the tow chain run from his left shoulder down to his right hip (from "
                                        "the right of the picture to the left in the front view), and keep "
                                        "everything else the same.")],
         symmetry="his tow chain crosses his body one way",
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Huge barrel-chested man in his fifties, bald head, thick grey beard, welding goggles round "
               "his neck, long rust-brown leather duster coat over oil-stained mechanic's coveralls, heavy steel tow "
               "chain across the chest from left shoulder to right hip, big steel-toed boots, thick work gloves. No "
               "text."),
    dict(name="dr_kessler", group="optional", title="Dr. Amara Kessler", pron="she", height=1.68,
         role="a virologist in her late forties",
         short="woman in the same white lab coat",
         looks="a tired but steady woman with dark skin and short, grey-streaked natural hair, round glasses, a "
               "rumpled white lab coat hanging open over a teal sweater, grey trousers, sensible black shoes, and a "
               "radio headset resting round her neck. The lab coat has plain pockets and no badge.",
         face="A tired but steady, calm face, the mouth closed.",
         side="her round glasses and short natural hair in profile, the headset round her neck, the rumpled lab coat "
              "hanging open over the teal sweater, the coat's pocket, the grey trousers and the black shoes",
         back="the back of her head with its short, grey-streaked natural hair; the band of the radio headset at the "
              "back of her neck; the plain back of the rumpled white lab coat, with a vent and a half-belt; the grey "
              "trousers; and the heels of her black shoes",
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Woman in her late forties, dark skin, short grey-streaked natural hair, round glasses, "
               "radio headset round her neck, rumpled white lab coat open over a teal sweater, grey trousers, "
               "sensible black shoes. No text, no badges."),
    dict(name="bishop_varga", group="optional", title='"Bishop" Varga', pron="he", height=1.88,
         role="a charismatic desert warlord in his forties",
         short="man in the same long sand-coloured coat",
         looks="a tall, lean man with olive skin, a neat black beard and slicked-back black hair. He wears a long "
               "sand-coloured coat with turquoise stitching over a black shirt, a bandolier of old radio valves and "
               "keys across his chest from his right shoulder down to his left hip, polished tan boots and a "
               "sun-faded red scarf round his neck.",
         front_extra="In this front view the bandolier runs from his shoulder on the left-hand side of the picture "
                     "down to his hip on the right.",
         face="A confident, calm face with a faint smile, the mouth closed.",
         side="his slicked-back hair and neat beard in profile, the faded red scarf, the long sand-coloured coat with "
              "its turquoise stitching falling to his calves, the bandolier, and the polished tan boots",
         left="This is his left side: the bandolier crosses his near hip.",
         right="This is his right side: the bandolier comes over his near shoulder.",
         back="the back of his slicked-back black hair; the knot of the faded red scarf; the long sand-coloured coat "
              "with turquoise stitching along its seams and hem; the bandolier strap crossing his back from his right "
              "shoulder (on the right of the picture) down to his left hip (on the left of the picture); and the "
              "heels of his polished tan boots",
         checks=["the bandolier runs from his right shoulder to his left hip, the same way in every view"],
         fixes=[("Bandolier the wrong way", "Make the bandolier run from his right shoulder down to his left hip "
                                            "(from the left of the picture to the right in the front view), and keep "
                                            "everything else the same.")],
         symmetry="his bandolier crosses his body one way",
         meshy="Photorealistic film-quality character, true-to-life skin, fabric and leather, even light, no baked "
               "shadows, no outlines. Tall lean man in his forties, olive skin, neat black beard, slicked-back black hair, long "
               "sand-coloured coat with turquoise stitching over a black shirt, bandolier of old radio valves and keys "
               "from right shoulder to left hip, sun-faded red scarf, polished tan boots. No text."),
]

# ------------------------------------------------------------------ vehicles, props and upgrades: one 2 by 2 sheet
# (name, kind, title, what it is, anything particular)
VEHICLES = [
    ("hoshi_kite", "car", "Hoshi Kite (compact, found on the road)",
     "an original compact four-door sedan in the style of an early-1990s Japanese economy car, from a fictional make: "
     "a plain black grille, and no badge, emblem or logo anywhere on the car. A low, rounded wedge body with a short "
     "sloping hood, small rectangular headlights with amber corner lamps, a short squared-off trunk, black plastic "
     "bumpers and plain grey steel wheels. Sun-faded burgundy paint, bleached almost pink on the roof and hood and "
     "deeper burgundy down the sides, with rust round the wheel arches and along the sills; the front-left fender is "
     "a replacement panel in matte grey primer. A previous owner armoured it by hand, all in dull dark-grey steel showing weld "
     "beads, bolt heads and scrapes. Window grilles on all four sides: each is a grid of solid, opaque flat steel bars "
     "welded in "
     "squares inside a frame of steel angle, bolted to the body round the window opening and standing about two "
     "fingers' width off the glass, with the glass intact behind it. One grille covers the windscreen (a wider grid, "
     "squares about 15 cm, so the driver can see out), one covers each of the four side windows (squares about "
     "10 cm), and one covers the rear window (squares about 10 cm). Also a welded steel tube push bar bolted across "
     "the front bumper, square wire cages over both headlights, a riveted steel plate bolted flat over the hood, "
     "riveted steel strips along both sills, and bolted steel guards over the rear wheel-arch lips. A black roof rack "
     "carries, side by side across it, a red jerry can standing upright on the passenger side and a strapped olive "
     "canvas tarp roll lying front to back on the driver's side. A small lip spoiler on the trunk, a dented "
     "exhaust, and a blank, sun-bleached licence plate front and back",
     "What each view shows: the front view shows the windscreen grille (the widest grid) across the whole "
     "windscreen, the push bar, the two headlight cages and the plate on the hood, with the grey primer fender on "
     "the right-hand side of the picture (the car's own left). Each side view shows a grille over both side windows "
     "(the front door's and the rear door's), the windscreen grille seen at an angle at the front of the cabin and "
     "the rear-window grille at the back, the sill strips and the arch guards; in the left side view the front "
     "fender is the grey primer one, and in the right side view it is burgundy like the rest. The back view shows "
     "the rear-window grille, the tail lights, the lip spoiler, the dented exhaust and the blank plate. The grilles, "
     "push bar and cages are exactly the same in every view."),
    ("vance_stallion_gt", "car", "Vance Stallion GT (Cal's car, a classic muscle coupe)",
     stallion.DESCRIPTION,
     "What each view shows. The front view: the bull bar framing the whole grille, with its two uprights running down "
     "between the headlights of each pair and past the bumper; the one mesh guard filling the grille with the four "
     "round headlights behind it; the chrome bumper; the blank plate and the two amber parking lamps on the rusty "
     "panel below it; the low scoop with its two openings; the two riveted straps set in from the hood's edges; the "
     "windscreen grille (a square grid) with the glass and wiper arms behind it; both mirrors; and "
     f"{stallion.VIEWS['front']}. The left side view (the driver's side, the nose to the left): the whole car from bull "
     "bar to rear bumper at its true length; the bull bar's tubes curving at the nose; the long hood with the strap "
     "ends crossing its front edge; the amber marker lamp low on the front fender; the door with its handle, key lock "
     "and mirror; the door-window grille and the long triangular rear-window grille in their riveted frames; the "
     "windscreen grille seen at an angle (still a square grid of crossing bars, never slats); the scallop on the rear "
     "quarter; the red marker lamp near the tail; the ducktail lip; the rust along the bottom of the door and sill and "
     "round both arches; the black steel wheels with their chrome centre caps; and "
     f"{stallion.VIEWS['left']}. The right side view (the passenger side, the nose to the right): the same car from its "
     f"other side, with the same parts, rust and wear, and {stallion.VIEWS['right']}. The back view: the fastback's "
     "rear-window grille, the ducktail lip with the trunk lock, the two wide tail lights in chrome surrounds with the "
     "black panel between them, the chrome bumper, the blank plate on the rusty panel below it, the two exhaust tips "
     f"near the outer ends, and {stallion.VIEWS['back']}. Every part and every detail is the same in every view, with "
     "the same number of each, and the paint has no stripes in any view."),
    ("stratos_r9", "car", "Stratos R9 (the supercar, a rare find)",
     "an original modern mid-engine V12 supercar from a fictional make, with no badge, emblem or logo anywhere: very "
     "low and very wide, a sharp angular wedge body, a short nose with slim horizontal light blades, a steeply raked "
     "windscreen flowing into a low cabin, two scissor doors (closed), huge angular air intakes cut into the flanks "
     "behind the doors, a glass engine cover over the V12 behind the cabin, a rear wing lying flat in its slot, four "
     "exhaust tips in a black diffuser, and large multi-spoke forged wheels with low tyres. Bright yellow paint with a "
     "black lower body and black roof, dusty and scuffed from the road but whole",
     "Its doors are closed in every view. Its light blades, intakes and diffuser are its own design: no Y-shaped "
     "lights and no hexagon patterns."),
    ("dominion_brigand", "car", "Dominion Brigand (a 1970-style muscle coupe, a find)",
     "an original 1970-style American muscle coupe from a fictional make, with no badge, emblem or logo anywhere: a "
     "wide, low two-door hardtop, a long flat hood with a raised rectangular scoop standing up through it, a "
     "full-width recessed black grille with one round headlight set in each outer end, slim chrome bumpers, a long "
     "straight beltline with a gentle kick-up over the rear wheel, a short flat trunk with a full-width red "
     "tail-light panel, wide tyres and black steel wheels with chrome trim rings. Deep plum-purple paint with a single "
     "black stripe wrapping round the tail, sun-faded and dusty, the chrome pitted, a crack across one corner of the "
     "windscreen",
     "The black stripe wraps round the tail: it shows across the back view and along the rear of both side views."),
    ("meridian_kestrel", "car", "Meridian Kestrel (a 1969-style pony coupe, a find)",
     "an original 1969-style American pony coupe from a fictional make, with no badge, emblem or logo anywhere: a "
     "long hood with a raised cowl bulge at its back edge, a short rear deck with a small spoiler lip, a deep-set "
     "full-width black mesh grille with round headlights flush at its outer ends and a slim chrome bumper below, wide "
     "rear haunches, a sharp crease running back from the front wheel, square tail lights in a black panel, and "
     "five-slot steel wheels. Bright orange paint with two black stripes running over the hood and trunk, dusty and "
     "stone-chipped",
     "The two black stripes run up the middle of the hood in the front view and down the middle of the trunk in the "
     "back view. No fake vents on the sides."),
    ("vance_thoroughbred", "car", "Vance Thoroughbred (the last car, into Santa Monica)",
     "an original 1969-style American fastback pony car from a fictional make, with no badge, emblem or logo "
     "anywhere: a long hood with a wide flat black scoop, a steep fastback roof with black slatted louvres over the "
     "rear window, a short deck with a small black rear wing, a black chin spoiler, a deep black mesh grille with "
     "two round headlights at its outer edges and two round driving lamps inside it, a sculpted indent ahead of each "
     "rear wheel, a bold black stripe along each flank at the height of the door handles, wide tyres and five-spoke "
     "wheels. Bright metallic-blue paint, clean under a fine layer of desert dust: the best car Cal has ever driven",
     "Its tail has one wide tail light on each side in a black panel, not three vertical lamps. The black flank "
     "stripe is the same on both sides."),
    ("ridgeback_outlaw", "car", "Ridgeback Outlaw 4x4 (pickup)",
     "an original lifted off-road pickup truck: a boxy two-door cab, high suspension, big knobby off-road tyres, a "
     "black steel front bumper with a winch in the middle, a roll bar behind the cab with two round lights facing "
     "forward, and an open bed holding two red jerry cans standing upright side by side across the front of the bed, against the "
     "cab. Faded olive-drab paint with mud splashes along the bottom",
     ""),
    ("bulwark_m7", "car", "Bulwark M7 (armoured truck)",
     "an original armoured security truck: a tall, boxy, slab-sided armoured body with narrow slit windows, riveted "
     "steel plates, a heavy wedge ram bumper on the front, a roof hatch in the middle of the roof, and run-flat tyres "
     "on four big steel wheels. Slate blue-grey paint with scuffed edges",
     ""),
    ("coronet_skyliner", "open", "Coronet Skyliner (a sky-blue 1949 convertible, roof down)",
     "an original late-1940s American luxury convertible from a fictional make, with no badge, emblem or logo "
     "anywhere, its canvas top folded down: a long, rounded body with the front fenders flowing back into the doors, "
     "a tall chrome grille of fine vertical bars, round headlights set in the fronts of the fenders, a long chrome "
     "spear sweeping down each side, chrome bumpers with bullet-shaped guards, fender skirts over the rear wheels, "
     "wide whitewall tyres with chrome hubcaps, and a thin chrome-framed windscreen. Sky-blue paint, ivory leather "
     "bench seats front and back, a cream steering wheel with a chrome horn ring. Weathered but cared for",
     "The folded top sits under a sky-blue boot behind the rear seat, so from the sides you look into the open "
     "cabin: the ivory bench seats and the steering wheel, with nobody in them. No round vents or portholes on the "
     "fenders."),
    ("volta_arc", "car", "Volta Arc (electric car)",
     "an original small electric hatchback from the near future, but believable: a smooth body, a short sloping "
     "grille-less nose with a thin white full-width light bar above a closed lower panel, a raked windscreen, flush "
     "door handles, smooth aero wheel covers, and at the back a near-upright hatch with its own glass above a red "
     "full-width tail-light bar and a black lower diffuser. Pearl-white paint with a pale grey lower trim and a dusty "
     "road film along the bottom",
     "The front and back views look clearly different: the front shows the raked windscreen and the white light bar "
     "over the closed nose; the back shows the hatch glass and the red tail-light bar."),
    ("pioneer_wanderer", "car", "Pioneer Wanderer RV (motorhome)",
     "an original 1970s American motorhome: a boxy cream body with a rounded over-cab bunk, retro brown, orange and "
     "gold stripes along the sides, a side entry door, a rolled-up awning, a ladder up the back wall to a roof rack, "
     "small round headlights and chrome bumpers. Faded and dusty",
     "The entry door and the rolled-up awning are on its right side only, so the left side view shows a plain striped "
     "wall with windows; the ladder climbs the back wall, on the left of the picture in the back view."),
    ("halvorsen_titan18", "car", "Halvorsen Titan 18 (semi tractor)",
     "an original American long-nose semi truck tractor with no trailer: a long hood, a big chrome grille, tall twin "
     "chrome exhaust stacks, a sleeper cab, round chrome fuel tanks under the doors, and a fifth-wheel hitch on the "
     "back. Deep navy blue paint with a thin cream pinstripe. One steering axle at the front and two drive axles at "
     "the back with paired wheels",
     "One exhaust stack stands on each side behind the cab and one fuel tank sits under each door, so both side views "
     "match."),
    ("halvorsen_trailer", "trailer", "Halvorsen trailer (53-foot box)",
     "an original 53-foot box semi trailer on its own, with no truck: a tall plain white box with navy blue lower trim "
     "and corner posts, two rear axles, two landing-gear legs under the front end standing on the ground, and swing "
     "doors at the back. Slightly dusty",
     ""),
    ("rust_saints_raider", "car", "Rust Saints Raider (gang car)",
     "an original 1970s American sedan rebuilt as a road-gang raider car: rust-orange paint patched with grey primer, "
     "welded scrap steel plates on the doors, a steel cage over the side windows, short blunt spikes along the roof "
     "edge, a roof rack carrying two bald tyres lying flat, one on top of the other, in the middle of the roof, a side "
     "exhaust pipe, and a cow-catcher-style ram on the front. A "
     "painted crossed-wrenches symbol in white on the trunk lid, with no lettering. Rusty and dented but not burnt",
     "The side exhaust pipe runs along its left side only. The crossed wrenches are on the trunk lid, so they show in "
     "the back view."),
    ("rust_saints_towrig", "car", "Rust Saints Tow Rig (the Level 3 boss)",
     "an original 1950s heavy tow truck rebuilt as a road-gang war rig: rust-brown paint, a rounded cab with steel "
     "armour plates welded over the side windows leaving narrow slits, short spikes on the roof and a roof light bar, "
     "tall exhaust stacks, big front fenders and a heavy plough-ram on the front. Behind the cab, a wrecker body with "
     "tool boxes and a swinging crane boom with yellow and black hazard stripes, a steel cable and a heavy hook. One "
     "large cylindrical yellow fuel tank exposed on each side of the chassis, and a big winch drum on the rear. Crossed "
     "wrenches painted in white on the armour of both doors, with no lettering. Four big wheels at the corners",
     "The crane boom points back over the wrecker body, with the hook hanging at the rear; the yellow fuel tanks show "
     "in both side views. It is a real working truck: no face, eyes or mouth on the windscreen or grille."),
    ("rust_saints_bike", "bike", "Rust Saints chopper",
     "an original custom chopper motorcycle for a road gang: a long raked front fork, tall ape-hanger handlebars, a "
     "V-twin engine with chrome exhaust pipes, a teardrop fuel tank in rust orange, a low seat with a sissy bar flying "
     "a small blank rust-orange pennant, a fat rear tyre and a crash bar at the front",
     "Its chrome exhaust pipes run along its right side only: they show in the right side view and are mostly hidden "
     "behind the engine in the left side view."),
    ("wreck_sedan", "wreck", "Burnt-out sedan (roadside wreck)",
     "an abandoned, burnt-out family sedan from beside a highway: scorched black, brown and rust-orange paint, the "
     "roof slightly crushed, all the windows gone, bare dark wheel rims with no tyres, sagging on its suspension, and "
     "dented panels",
     ""),
    ("wreck_van", "wreck", "Rusted van (roadside wreck)",
     "an abandoned 1960s-style passenger van left to rust beside a highway: a boxy body with a rounded, flat nose and "
     "round headlamps, a split windscreen with its glass gone, a row of empty side windows, faded pale-blue paint "
     "below and a cream roof, rust blooming in patches and along every seam, a dented roof, sagging on its suspension "
     "on rusty rims",
     ""),
    ("wreck_taxi", "wreck", "Abandoned taxi (roadside wreck)",
     "an abandoned 1980s full-size taxi sedan left on the roadside: a long, square-cut body in faded yellow paint "
     "with a dark stripe along the doors, a rust-brown bonnet and boot lid, a box-shaped light on the roof, dull "
     "chrome bumpers and grille, grimy but whole windows, and flat, dusty tyres",
     ""),
    ("wreck_compact", "wreck", "Rusted compact (roadside wreck)",
     "an abandoned 1960s-style four-door compact left by the road: a small, upright, boxy body with round headlamps "
     "and a slatted grille, chrome bumpers with overriders, off-white paint streaked and blotched with rust running "
     "down from every seam, a rusty roof and bonnet, grimy but whole windows, and rusty steel wheels",
     ""),
    ("wreck_vintage", "wreck", "Tagged 1940s sedan (roadside wreck)",
     "an abandoned late-1940s fastback sedan rusted almost all over: rounded fenders, a split windscreen and all its "
     "glass gone, a chrome grille gone dull, round headlamps, its paint worn back to rust, and old spray-painted "
     "scribbles in blue, white and yellow across the doors, bonnet and boot (abstract shapes, no readable words)",
     ""),
]
PROPS = [
    ("roadside_giant", "statue", "Roadside giant",
     "an original roadside fibreglass statue of a cheerful mechanic, a classic roadside attraction: a big friendly man "
     "in a cap with a huge grin, wearing blue denim bib overalls over a cream short-sleeved work shirt, holding a "
     "giant wrench across his waist with both hands, standing on a short concrete plinth. Sun-faded paint, chipped in "
     "patches. The cap and overalls are plain, with "
     "no badge or name patch",
     ""),
    ("diner", "building", "Chrome diner",
     "a long 1950s chrome roadside diner: a long, low body with rounded corners, wrapped in stainless-steel and red "
     "horizontal bands, a row of big windows along the front and round its curved ends, a glass entrance vestibule "
     "with a rounded roof in the middle of the front, with a short flight of steps and rusty handrails, a rounded, "
     "loaf-shaped stainless roof with a raised red panel along its middle and round mushroom vents, and a plain cream "
     "rendered kitchen block built onto the back, with small windows, doors, pipes and roof vents",
     "There is no sign on the building: its sign is a separate model."),
    ("diner_sign", "sign", "Diner sign",
     "a tall roadside diner sign on two steel poles: a big round board ringed with light bulbs at the top, over a "
     "smaller rectangular panel, painted red, cream and teal, both panels blank (no words)",
     ""),
    ("motel_block", "building", "Motel wing",
     "a one-storey 1950s roadside motel wing: a long row of eight teal room doors, each with a curtained window beside "
     "it and a small lamp over it, under a long flat canopy on thin teal steel posts, a concrete walkway along the "
     "front, cream walls over a coral-pink base band, and round turbine vents and an air-conditioning box on the "
     "roof",
     "The back is a plain wall with a small window for each room; the ends are plain walls."),
    ("motel_sign", "sign", "Motel sign",
     "a tall vertical neon motel sign on two poles: a long upright teal board with a cream panel, a coloured neon-tube "
     "border and a big arrow at the top, the board itself blank (no words)",
     ""),
    ("gas_station", "building", "Gas station",
     "a small 1950s roadside gas station: a boxy white and cream building with a red band round the top, a door, a "
     "window and a garage bay, a round turbine vent and an air-conditioning box on its roof, beside a flat "
     "red-and-white canopy on four posts over a pump island with two vintage pumps, all on a concrete forecourt. The "
     "canopy's edge and the building are blank, with no words",
     "Seen from the front, the canopy and the pump island are on the left and the building on the right, set back a "
     "little."),
    ("gas_pump", "prop", "Gas pump",
     "a single vintage 1950s gas pump: a rounded-top body in faded red and cream, a round glass globe on top, a blank "
     "dial face behind glass, and a black hose and nozzle hanging on its side, on a small concrete base",
     "The hose and nozzle hang on its own left side, so they are on the right of the picture in the front view."),
    ("garage", "building", "Repair garage",
     "a small-town auto repair garage: one long red-brick workshop under a rusty corrugated-metal pitched roof, a "
     "brick chimney at one end and a round turbine vent on the roof, a big roll-up door with a row of small windows, "
     "a side door and a multi-pane window with gooseneck lamps over them, oil drums and an old tyre by the walls, on "
     "an oil-stained concrete apron. No sign lettering anywhere",
     ""),
    ("farmhouse", "building", "Farmhouse",
     "a two-storey Midwestern farmhouse: white clapboard siding, a covered front porch on white posts, a steep grey "
     "roof and a brick chimney",
     "The chimney is at its left end as you face the porch."),
    ("barn", "building", "Red barn",
     "a big red Midwestern barn with a gambrel roof, white trim, large double doors on its front gable end and a "
     "hayloft door above them",
     "The back gable end has the same shape, plainer, with a smaller pair of doors."),
    ("grain_elevator", "round", "Grain elevator",
     "a tall concrete grain elevator: three tall round silos side by side, a corrugated-metal head house on top with "
     "a railed deck and a stair up to it, a roll-up loading door at the base, and a small steel hopper bin on legs "
     "beside it with a pipe up to the head house, in weathered grey concrete with dark streaks",
     ""),
    ("water_tower", "round", "Water tower",
     "a small-town water tower: a round tank with a cone roof on four splayed steel legs with cross-bracing, a ladder "
     "up one leg to a catwalk round the tank, pale blue paint, the tank blank (no town name)",
     ""),
    ("windmill", "windmill", "Farm windmill",
     "a classic American farm windmill: a tall lattice tower of weathered galvanised steel, a small platform at the "
     "top, and a many-bladed metal fan wheel with a tail vane behind it",
     ""),
    ("billboard", "sign", "Billboard",
     "a weathered roadside billboard: a big flat board on wooden posts with a catwalk along the bottom of its face, "
     "the face painted with a faded seaside sunset (a band of sea and a big setting sun), with no words",
     ""),
    ("overlook_sign", "sign", "Scenic overlook sign",
     "a wooden scenic-overlook sign on two posts: a routed brown board with a pale border, blank (no words)",
     ""),
    ("roadblock_junk", "pile", "Junk roadblock",
     "a makeshift road barricade: two tilted concrete barriers, rusty oil drums, stacked old tyres and crossed wooden "
     "planks, piled in a long, low line",
     ""),
    ("tire_pile", "pile", "Tyre pile",
     "a loose pile of six old car tyres, worn and dusty",
     ""),
    ("oil_drum", "round", "Oil drum",
     "a dented, rusty 55-gallon steel oil drum in faded blue, with its ribs and lid rim",
     ""),
    ("pickup_fuel_can", "pickup", "Fuel can (pickup)",
     "a red steel jerry can with its three-handle top and spout cap, slightly scuffed",
     "It is flat: the front and back views show its broad faces, the side views its narrow edges."),
    ("pickup_part_battery", "pickup", "Car battery (pickup)",
     "a heavy car battery: a black case, one red and one black terminal on top, and a carry handle",
     ""),
    ("pickup_scrap", "pile", "Salvage scrap (pickup)",
     "a small heap of salvage scrap: bent steel plates, a gear, a spring, a few bolts and a short pipe",
     ""),
]
# Trees, plants, crops and rocks (docs/art: the "Trees, plants, crops and rocks" group). The view sheets: what Meshy can
# model (rocks, the hay bale), and the trees' shapes for the tree builder (tools/blender/r66_trees.py grows the trees,
# sagebrush and corn; owner, 29 Nov 2026: "Why do we have lollipop trees? I said everything should be realistic").
NATURE = [
    ("tree_cottonwood", "tree", "Cottonwood tree",
     "a big Midwestern cottonwood tree: a thick grey trunk and a broad, rounded canopy of dense, real leaves in "
     "summer green",
     ""),
    ("tree_dead", "tree", "Dead tree",
     "a dead, leafless desert tree with a twisted grey trunk and gnarled bare branches",
     ""),
    ("tree_cedar", "tree", "Eastern red cedar",
     "an eastern red cedar of the western Oklahoma plains: a dense, narrow, cone-shaped evergreen whose crown starts "
     "low, broad at the base and narrowing to a ragged point, of dark green scale-like foliage with a dull bronze-brown "
     "cast, a short, fluted, reddish-brown trunk showing at its foot with bark peeling in long thin strips, and a few "
     "dead grey twigs poking out low down",
     ""),
    ("bush", "plant", "Roadside bush",
     "a round, scrubby roadside bush of small, dense, dusty-green leaves",
     ""),
    ("rock_large", "rock", "Large rock",
     "a big, weathered boulder of the red sandstone of western Oklahoma: rounded, wind-worn edges and shoulders, "
     "horizontal bedding layers in brick-red, rust and pale buff showing as fine bands round its sides, split by two "
     "deep vertical cracks into blocks, its faces pitted and sand-blasted, with pale chalky streaks of gypsum, patches "
     "of crusty orange and grey-green lichen, and red dust settled in its cracks; its flat underside sits down in the "
     "ground",
     "Not faceted: real weathered stone, its edges rounded by wind and rain."),
    ("rock_small", "rock", "Small rock",
     "a weathered chunk of the same red sandstone, broken from a ledge: rough, rounded edges, thin bedding bands in "
     "brick-red and buff, a crack across one face, a few spots of orange and grey-green lichen, and red dust in its "
     "hollows",
     "Not faceted: real weathered stone."),
    ("rock_granite", "rock", "Field boulder",
     "a glacial boulder at the edge of an Illinois cornfield, the kind farmers drag out of their fields: a rounded, "
     "smooth-worn lump of speckled pink-grey granite flecked with black and dark grey, a few rusty iron stains running "
     "down its sides, grey-green lichen on its top, and dark soil caked round its foot",
     ""),
    ("hay_bale", "bale", "Round hay bale",
     "a big round hay bale left in a field after harvest: a fat cylinder of rolled hay, sun-faded gold-brown, its two "
     "round ends showing the spiral of the roll with loose wisps sticking out, its curved side bound by a few strands "
     "of weathered twine, the outer layer bleached grey on top and darker and damp-looking where it rests on the "
     "ground",
     ""),
]

# Cal's cars in the order he drives them, then everything else.
_ROUTE = ["vance_stallion_gt", "dominion_brigand", "meridian_kestrel", "coronet_skyliner", "stratos_r9",
          "vance_thoroughbred", "hoshi_kite"]
VEHICLES.sort(key=lambda v: _ROUTE.index(v[0]) if v[0] in _ROUTE else len(_ROUTE))

UPGRADES = [
    ("plow_blade", "upgrade", "Plough blade",
     "a welded steel snow-plough blade made to bolt onto the front of a car: a wide, curved blade with bolted brackets "
     "on its back and scraped, dull grey paint",
     "The front view shows the curved face of the blade; the back view its bolted brackets."),
    ("spiked_bumper", "upgrade", "Spiked bumper",
     "a heavy welded steel front bumper bar studded with a row of short, blunt cone spikes, with two mounting brackets "
     "behind it",
     "The spikes point forward, at us in the front view."),
    ("roof_spotlight", "upgrade", "Roof spotlight",
     "a big round roof-mounted spotlight on a swivel bracket and a flat base plate: a black housing, a chrome rim and "
     "a clear lens",
     "The lamp faces forward, its round lens towards us in the front view."),
    ("harpoon_launcher", "upgrade", "Harpoon launcher",
     "a roof-mounted harpoon launcher made from scrap: a steel tube on a swivel mount with a flat base, a barbed "
     "harpoon tip sticking out of the front of the tube, and a cable reel at the back",
     "The barbed tip points forward, at us in the front view; the cable reel is at the back."),
]
# Kept scripted (docs/MESHY_PROMPTS.md section 6): simple geometry, thin, or exact sizes. No sheet for these.
# The nine pages' new models (docs/MODELS_NEEDED.md; owner, 30 Nov 2026: "Continue with whatever we have and use
# placeholders for whatever we require from the new models. Provide the list at the end."). Each stands in the game
# as a placeholder today; its row in MODELS_NEEDED.md says where to swap it in. The ones the colour script paints
# (FRAME_FROM) are drawn from their frame.
PAGES = [
    ("dust_kings_bike", "bike", "Dust Kings dirt bike (page 5, Shamrock)",
     "an original desert dirt bike ridden by a Texas Panhandle road gang: a tall, light off-road motorcycle with long "
     "travel forks, knobbly tyres, a high front mudguard, a small square headlamp with a wire grille, a slim single "
     "cylinder engine, a high exhaust pipe, a flat narrow seat, and two thin whip poles rising from the back of the "
     "seat, each flying a small blank triangular pennant in faded orange. Sun-bleached sand-coloured plastics, "
     "scratched and caked in pale dust, the frame bare grey steel. The bike itself is about 1.2 m tall to its bars; the "
     "pennants fly above it",
     "Its exhaust pipe runs high along its right side only. The two whip poles rise side by side, one each side of "
     "the rear mudguard."),
    ("dust_kings_buggy", "open", "Dust Kings dune buggy (page 5, Shamrock)",
     "an original sand-rail dune buggy for a desert road gang: a bare tubular steel roll cage over two open bucket "
     "seats, no doors, no windows and no roof panels, a short nose with twin round lamps on a bar, a big air-cooled "
     "engine exposed at the back with a tangle of exhaust pipes, narrow front tyres and huge paddle-tread rear tyres, "
     "long-travel suspension arms, a spare wheel strapped flat behind the seats and a jerry can on the side. The tubes "
     "painted faded orange, chipped to bare steel, everything coated in pale dust",
     "The jerry can is strapped to its left side only."),
    ("dust_kings_grader", "car", "Dust Kings road grader (page 5, the boss)",
     "an original road grader taken over by a desert road gang: a long yellow motor grader with a high glazed cab over "
     "the back, a long arched frame reaching forward to a single front axle with two wheels, a wide steel blade slung "
     "under the middle of the frame and angled across, a ripper with teeth behind, and four huge rear wheels on two "
     "tandem axles. The yellow paint faded and chipped, steel plates bolted over the cab glass leaving slits, a bull "
     "skull wired to the front of the frame, and short spikes welded along the blade's top edge",
     "The rear wheels are the weak point in the game: keep all four big, separate and clearly visible in both side "
     "views. It is a real working machine: no face, eyes or mouth anywhere."),
    ("dominion_prelate", "car", "Dominion Prelate, Bishop's car (pages 8 and 9)",
     "an original heavy armoured luxury car for a desert warlord: a long, imposing four-door saloon of the 1960s "
     "school, gloss black paint dulled by desert dust, a tall upright chrome grille between stacked headlamps, a long "
     "bonnet, a formal upright roofline, dark tinted windows with thin armour plates riveted along their lower edges, "
     "a heavy black steel push bar across the front, chrome trim along the flanks, and a turquoise pinstripe the length "
     "of each side. Heavy and planted, low and wide, every panel straight and well kept",
     "It is the warlord's own car: clean and menacing, not rusty or patched like the gang cars."),
    ("syndicate_truck", "car", "Mojave Syndicate chase truck (pages 7 and 9)",
     "an original desert militia pickup truck: a full-size four-door pickup from the 1990s, painted flat black, lifted "
     "on chunky off-road tyres, a heavy steel push bar with a winch on the front, a roll bar behind the cab carrying a "
     "row of four square spotlights, steel mesh over the windscreen's lower half, sand ladders strapped to the sides "
     "of the bed, and a turquoise stripe painted round the cab as the gang's mark. Dusty but well maintained",
     "The sand ladders hang on both sides of the bed."),
    ("syndicate_searchlight_truck", "car", "Mojave Syndicate searchlight truck (page 7, Old Town)",
     "the same desert militia pickup as the Syndicate's chase truck, flat black with a turquoise stripe round the cab, "
     "lifted on off-road tyres, with a big round military searchlight on a telescopic steel mast rising from the "
     "middle of its bed, the lamp about 4.5 m above the ground and pointing forward over the cab, a generator box and "
     "coiled cable in the bed beside the mast, and stabiliser legs folded at the bed's corners",
     "The searchlight faces forward in every view, over the cab."),
    ("syndicate_bike", "bike", "Mojave Syndicate motorcycle (pages 7 and 9)",
     "an original desert militia motorcycle: a big adventure bike painted flat black, a tall windscreen, a crash-bar "
     "cage round the engine, aluminium panniers on both sides, a long seat, knobbly dual-purpose tyres, a twin round "
     "headlamp, and a short blank turquoise pennant on a whip pole at the back",
     "The panniers are on both sides; its exhaust runs along its right side."),
    ("school_bus_wreck", "wreck", "Rusted school bus (page 3, the toll barricade)",
     "an abandoned full-size school bus from the 1970s, turned into part of a road-gang barricade: a long boxy body on "
     "a short bonnet, its yellow paint faded and peeling to rust, a long row of windows with the glass gone and steel "
     "sheets welded over some of them, scrap plates bolted along its lower sides, dented everywhere, sitting low on "
     "flat tyres",
     "No lettering or markings anywhere along its sides."),
    ("city_bus_wreck", "wreck", "Abandoned city bus (page 1, Chicago)",
     "an abandoned 1990s city transit bus left in a jammed expressway: a long flat-sided body with a flat front, big "
     "windscreen and a row of side windows, its white and grey paint grimy with soot, some windows cracked, doors "
     "folded half open, and a flat, plain white roof (the game paints the survivors' words on it)",
     "The roof is one plain, unbroken white surface: show it clearly from the sides as a flat top."),
    ("pier_boat", "boat", "The boat at the end of the pier (page 9)",
     "an original 12 m wooden-hulled fishing and charter boat, ready to leave: a white hull with a dark-green "
     "waterline stripe, a raised bow, a small white wheelhouse forward with windows all round, a short mast with a "
     "boom and rigging, life rings on the wheelhouse sides, coiled ropes on the open aft deck, rubber fenders along "
     "the hull, weathered but cared for",
     "Show the whole hull down to the keel, as if lifted out of the water."),
    ("diner_brick", "building", "The Pontiac diner (page 2, frame 2)",
     "a small abandoned roadside diner from the 1940s: a single storey of painted brick, whitewashed and weathered "
     "cream with rust streaks and patches of bare red brick, a flat roof behind a low parapet, a tall blank sign "
     "board on a steel frame standing on the roof along its front (the game letters it), a row of big front windows "
     "with some panes broken, a glass door under a small flat canopy, a squat brick chimney, and a lower kitchen "
     "wing at the back with a door, a small window and a vent",
     "The rooftop sign board is blank on both faces. The building is the same weathered brick all the way round."),
    ("station_shamrock", "building", "The Shamrock filling station (page 5, frame 6)",
     "a shut roadside filling station from the 1950s: a long flat canopy on four thin steel posts over a raised "
     "concrete island with two old rounded fuel pumps, painted faded red, a single bare light bulb hanging under the "
     "middle of the canopy, a blank sign board standing on top of the canopy, and to one side a small whitewashed "
     "cinderblock office with a door, a wide window and a flat roof. Sun-bleached, peeling and dusty, with the "
     "canopy's underside stained",
     "The canopy and the office stand side by side as one building, the office at the canopy's left end in the front "
     "view."),
    ("toll_booth", "building", "Skyway toll booth (page 1)",
     "an abandoned 1960s expressway toll booth: a narrow concrete island with yellow-striped bumper ends, a small "
     "booth of steel panels and glass on it with a sliding window on each side and a door at one end, a flat roof "
     "with a short overhanging canopy, a lane light on a pole, and a broken striped barrier arm. Grimy, with cracked "
     "glass and peeling paint",
     ""),
    ("power_pole_down", "prop", "Downed power line (page 4, the storm)",
     "a wooden utility pole snapped by a storm and lying almost flat: the long creosoted pole on its side, the broken "
     "stump with its splintered top, the crossarm with its glass insulators still attached at the top end, and loose "
     "black power cables sagging from the crossarm and lying in loops on the ground",
     "It lies along its length: the side views show the whole pole, the front and back views look along it."),
    ("chaser_garage", "building", "The storm chasers' garage (page 4, Catoosa)",
     "a small rural metal workshop used by storm chasers: a corrugated steel building with a big roll-up door and a "
     "side door, a low-pitched roof carrying a weather mast with a spinning anemometer, a wind vane and two whip "
     "antennas, a small satellite dish on the wall, a workbench, tyres and fuel cans by the door, and a faded storm "
     "map board on the wall (no writing)",
     ""),
    ("adobe_house", "building", "Old Town adobe (page 7, frame 7)",
     "an old single-storey adobe building in New Mexico: thick earthen walls rendered in pinkish-tan mud plaster with "
     "soft rounded corners and parapets, the plaster crumbling at the base to show the adobe bricks, round wooden roof "
     "beams (vigas) sticking out of the walls below the parapet, two weathered teal-blue wooden doors, a small "
     "deep-set window with a teal frame, a wooden lintel over each opening, and a canale water spout on the roof",
     ""),
    ("adobe_wall", "building", "Old Town wall with a doorway (page 7)",
     "a stretch of old adobe garden wall in New Mexico: about 2.6 m high, thick and rounded on top, pinkish-tan mud "
     "plaster crumbling to bare adobe bricks in patches, with a deep doorway in the middle holding an old blue wooden "
     "door under a wooden lintel, and a few wooden beam ends set into the wall",
     "The wall is the same on both faces."),
    ("old_town_garage", "building", "The locked garage off the plaza (page 7)",
     "a small old adobe garage on a plaza in New Mexico: pinkish-tan plastered walls, a flat roof with a low parapet "
     "and wooden beam ends, a wide pair of heavy weathered wooden doors, painted teal long ago, held shut with an iron "
     "hasp and padlock, and a small side door",
     ""),
    ("saguaro", "cactus", "Saguaro (page 8, frame 8)",
     "a tall old saguaro cactus of the Sonoran Desert, about 7 m high: a thick, deeply ribbed green column with rows "
     "of short pale spines along every rib, two arms that leave the trunk about a third of the way up, curve out and "
     "turn straight up, its top rounded, its base woody and grey where it meets the ground",
     "One arm on its left and one on its right, at slightly different heights."),
    ("ferris_wheel", "wheel", "Pier Ferris wheel (page 9, frame 9)",
     "a seaside pier's Ferris wheel, about 26 m across: a white steel wheel of two rims joined by cross ties, thin "
     "spokes to a central hub on an axle carried by two white steel A-frame legs, sixteen small gondola cabins with "
     "rounded roofs hanging level from the rim, painted red, yellow and blue in turn, and a short boarding platform at "
     "the bottom",
     ""),
    ("roller_coaster", "prop", "Pier roller coaster (page 9, frame 9)",
     "a compact seaside steel roller coaster that fits on a pier: a twisting white-railed track on a forest of thin "
     "steel columns, a lift hill on one end, a steep drop, a banked turn and a run of small hills, a short station "
     "with a canopy at the bottom, and an empty train of four small cars on the track, painted red",
     "Nobody is riding it."),
    ("pier_deck", "building", "Pier deck section (page 9, frame 9)",
     "a 20 m section of an old seaside pier: a wide timber deck of weathered planks on rows of heavy wooden piles "
     "standing 7 m down to where the water would be, braced with diagonal timbers, a sturdy wooden railing along both "
     "edges, and an old lamp post on each side",
     "It is a straight section with open ends, so sections join end to end."),
    ("dealership", "building", "The dead dealership (page 9, San Bernardino)",
     "an abandoned 1980s car dealership showroom: a wide glass-fronted box with a flat canopy roof sticking out over "
     "the front, the big windows grimy and a few broken, a service bay with a roll-up door at one side, a tall square "
     "sign pylon beside it with blank panels, and an asphalt forecourt edge with low concrete kerbs",
     ""),
    ("palm_tree", "tree", "Mexican fan palm (page 9, the boulevard)",
     "a tall Mexican fan palm of a Southern California boulevard, about 14 m high: a slender, slightly curving grey "
     "trunk, ringed and smooth higher up, with a short brown skirt of dead fronds under a compact round crown of green "
     "fan-shaped leaves",
     ""),
]
# Sizes (width, height, length or depth, metres) for the nine pages' new models, which have no manifest yet.
PAGE_SIZES = {
    "dust_kings_bike": [0.9, 2.6, 2.2], "dust_kings_buggy": [2.0, 1.6, 4.0], "dust_kings_grader": [2.6, 3.4, 8.5],
    "dominion_prelate": [2.2, 1.7, 5.9], "syndicate_truck": [2.1, 2.1, 5.6], "syndicate_searchlight_truck": [2.1, 4.6, 5.6],
    "syndicate_bike": [0.95, 1.5, 2.3], "school_bus_wreck": [2.5, 3.0, 11.0], "city_bus_wreck": [2.6, 3.2, 12.0],
    "pier_boat": [3.6, 6.0, 12.0], "diner_brick": [16.0, 8.0, 11.0], "station_shamrock": [22.0, 6.5, 12.0],
    "toll_booth": [3.0, 4.5, 9.0], "power_pole_down": [3.0, 2.0, 12.0], "chaser_garage": [16.0, 8.0, 14.0],
    "adobe_house": [12.0, 5.5, 9.0], "adobe_wall": [14.0, 3.2, 1.0], "old_town_garage": [9.0, 5.0, 10.0],
    "saguaro": [3.0, 7.5, 2.5], "ferris_wheel": [28.0, 31.0, 10.0], "roller_coaster": [40.0, 18.0, 16.0],
    "pier_deck": [14.0, 9.0, 20.0], "dealership": [26.0, 10.0, 18.0], "palm_tree": [4.0, 14.0, 4.0],
}
# The ones the colour script paints (art/references/look/L2_colour_script.png, 3 by 3): which frame, and what in it.
FRAME_FROM = {
    "diner_brick": (2, "top middle", "diner on the left of the frame, with the sign frame on its roof"),
    "station_shamrock": (6, "middle right", "shut filling station, its canopy on posts and its small office"),
    "adobe_house": (7, "bottom left", "adobe building on the left of the frame, with its blue doors"),
    "saguaro": (8, "bottom middle", "tall saguaro on the left of the frame"),
    "ferris_wheel": (9, "bottom right", "Ferris wheel on the pier"),
    "roller_coaster": (9, "bottom right", "roller coaster on the pier, to the left of the Ferris wheel"),
    "pier_deck": (9, "bottom right", "pier itself, its timber deck, railing and wooden piles"),
}
VEHICLE_KINDS = {"car", "open", "bike", "trailer", "wreck", "boat"}

KEEP_SCRIPTED = ["fence_segment", "jersey_barrier", "street_light", "telephone_pole", "route66_shield",
                 "oil_slick_decal", "caltrops", "radio_tower", "corn_patch"]
# Built from parts in Blender with no sheet: the towns' buildings and the farmsteads' and oil field's pieces
# (r66_town.py, r66_land.py), modelled from their real counterparts.
# Grown in Blender with no sheet of its own: the verges' tall grass (its photo sheet, verge_weeds_illinois, will texture
# it) and their short grass (grass_verge_tufts, in the ground group, will).
GROWN_NO_SHEET = ["verge_grass", "grass_tuft", "prairie_grass", "grass_tuft_prairie"]
PARTS_NO_SHEET = ["grain_bin", "stave_silo", "machine_shed", "yard_light", "wind_turbine", "pumpjack", "store_brick",
                  "store_buff", "store_corner", "store_low", "house_bungalow", "house_foursquare", "church"]
# Wide things get a landscape sheet; everything else is square (docs/MESHY_PROMPTS.md section 1).
WIDE = {"motel_block", "diner", "barn", "billboard", "roadblock_junk", "gas_station", "garage", "plow_blade",
        "spiked_bumper", "diner_brick", "station_shamrock", "chaser_garage", "adobe_house", "adobe_wall",
        "dealership", "roller_coaster", "pier_deck", "old_town_garage"}
NOTES = {
    "coronet_skyliner": "The folding roof is added by script, so the image shows the car open.",
    "vance_stallion_gt": "Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after "
                         "import, following your images: check that every grille is clear, evenly gridded and the same "
                         "in all four views before you send them. Check the roof too: bare in all four views, with no "
                         "rack, bags or cans (they ride in the trunk). If anything shows on the roof, send: "
                         "\u201c" + stallion.SHEET_FIX + "\u201d",
    "hoshi_kite": "Meshy can melt thin grille bars into the glass, so I rebuild the grilles as real bars after import, "
                  "following your images: check that every grille is clear, evenly gridded and the same in all four "
                  "views before you send them.",
    "rust_saints_towrig": "The hook moves in the game and the wheels spin; I split those off after import, so they "
                          "stay part of the one model here.",
    "windmill": "The fan spins in the game; I split it off after import, so it stays part of the one model here.",
    "halvorsen_trailer": "The game hitches it to the Titan 18; the landing legs stand on the ground here so it is "
                         "drawn level.",
    "tree_cottonwood": "Not for Meshy: the tree builder grows the tree and follows this sheet for its shape. Its leaves "
                       "and bark come from the photo sheets below it.",
    "tree_dead": "Not for Meshy: the tree builder grows the tree and follows this sheet for its shape. Its twigs and "
                 "bark come from the photo sheets below it.",
    "tree_cedar": "Not for Meshy: a new tree for the Oklahoma levels, which the tree builder grows to this sheet's "
                  "shape. Its foliage and bark come from the photo sheets below it.",
    "bush": "Not for Meshy: the tree builder grows the bush and follows this sheet for its shape. Its leaves come from "
            "the photo sheet below it.",
    "rock_granite": "New: fieldstone for the Illinois farm edges and fence lines.",
}

GRID = ("Show it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: top left, the "
        "front view; top right, the left side view (seen from its left, so it faces left); bottom left, the right side "
        "view (seen from its right, so it faces right); bottom right, the back view.")
G_GRID = ("Draw it four times in a 2 by 2 grid, at exactly the same scale and standing on the same level: the front "
          "view at top left; the left side view at top right, seen from its left so it faces left; the right side view "
          "at bottom left, seen from its right so it faces right; and the back view at bottom right.")
TURN = ("The four views are one object turned round, so every part keeps its place and its count: its right side is "
        "on the left of the picture in the front view and on the right of the picture in the back view; the left side "
        "view shows its left-side parts, with its right-side parts hidden behind, and the right side view the other way "
        "round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front and back "
        "views and overlap in the side views, the nearer one in front; things set one behind the other sit in a row in "
        "the side views and overlap in the front and back views. Nothing moves, swaps or changes between the views.")
G_TURN = ("Treat the four views as one object turned round, so every part keeps its place and its count: its right side "
          "is on the left of the picture in the front view and on the right of the picture in the back view; the left "
          "side view shows its left-side parts, with its right-side parts hidden behind, and the right side view the "
          "other way round. Things set side by side across its width (cargo, lamps, tanks) sit in a row in the front "
          "and back views and overlap in the side views, the nearer one in front; things set one behind the other sit "
          "in a row in the side views and overlap in the front and back views. Nothing moves, swaps or changes between "
          "the views.")
LOOK = ("Each view is centred in its own quarter with clear space around it, nothing cropped. Orthographic, no "
        "perspective, seen straight on at its own height. Even, flat lighting with no cast shadows. Plain flat "
        "light-grey background everywhere, with no dividing lines, frames, ground plane or labels.")
G_LOOK = ("Centre each view in its own quarter with clear space around it, the whole of it showing. Draw them perfectly "
          "flat and orthographic, like an animation model sheet, seen straight on at their own height and lit evenly "
          "from the front so nothing casts a shadow, on one plain light-grey background. The sheet holds only the four "
          "drawings, unlabeled.")
GUIDE = {
    "car": "The front view looks at its nose head-on and the back view at its tail; the two side views show its whole "
           "length, the nose pointing left in the left side view and right in the right side view, with the same "
           "wheels, panels, wear and add-ons on both sides unless this prompt says a part is on one side only.",
    "open": "The front view looks at its nose head-on and the back view at its tail; the two side views show its whole "
            "length, the nose pointing left in the left side view and right in the right side view, the same on both "
            "sides.",
    "bike": "The front view looks at it head-on, the front wheel and forks in the middle, and the back view from "
            "behind; the two side views show its whole length, the front wheel to the left in the left side view and "
            "to the right in the right side view.",
    "trailer": "The front view looks at its front wall and landing legs, the back view at its swing doors; the two side "
               "views show its whole length, the front end to the left in the left side view and to the right in the "
               "right side view.",
    "wreck": "The front view looks at its nose head-on and the back view at its tail; the two side views show its whole "
             "length, the nose pointing left in the left side view and right in the right side view, burnt and "
             "dented the same way on both sides.",
    "building": "Its sides and back are the same building continued: the same walls, trim, colours and roof all the way "
                "round, plain side and back walls with a door or a few small windows, and the roof's shape seen from "
                "the sides.",
    "sign": "It is a flat sign: the front view shows its blank face; the side views show it edge-on, just its posts "
            "and the thin edge of the board; the back view shows the plain back of the board with its frame and "
            "posts, also blank.",
    "statue": "The same statue, pose and colours in every view: the front view facing us, the back view from behind "
              "(the back of his cap and coveralls and the plinth), and both sides in profile, the giant wrench across "
              "his waist seen end-on, its jaw sticking out on one side and its handle on the other.",
    "round": "It is round, so its four views are much alike; keep every part (ladders, pipes, seams, dents) where it "
             "belongs as it turns.",
    "windmill": "The front view shows the fan wheel facing us as a full circle; the side views show the fan edge-on, "
                "with the tail vane sticking out behind the top of the tower; the back view shows the tail vane "
                "pointing at us in front of the back of the fan.",
    "prop": "Its sides and back are the same object continued, in the same materials and colours.",
    "pile": "It is a loose heap: its sides and back show the same pieces from other angles, piled the same way, not a "
            "new arrangement.",
    "pickup": "It is a single small object on its own: show the whole of it from every side.",
    "tree": "A tree looks much the same from every side: the same trunk, branches and crown, the crown about as deep "
            "as it is wide.",
    "plant": "It looks much the same from every side and is about as deep as it is wide.",
    "rock": "It is one boulder: its sides and back are the same rock continued, weathered all round, about as deep as "
            "it is wide.",
    "bale": "It lies on its curved side: the front and back views show its round, spiral ends; the side views show its "
            "curved side, as wide as the bale, bound by the twine.",
    "boat": "The front view looks at its bow head-on and the back view at its stern; the two side views show its whole "
            "length, the bow pointing left in the left side view and right in the right side view, upright and level.",
    "cactus": "The same saguaro turned round: its arms keep their places, so in the front and back views they reach out "
              "to either side, and in the side views one stands in front of the trunk and the other behind it; ribbed "
              "all round, the same green, about as deep as it is wide.",
    "wheel": "The front view shows the wheel face-on as a full circle, with its spokes and all its cabins; the side "
             "views show it edge-on, a narrow upright band between its two A-frame legs, the cabins hanging below the "
             "rim; the back view shows the back of the same wheel, the same circle. The cabins hang level everywhere "
             "round the wheel.",
    "upgrade": "It is a single car part on its own, not fitted to a car: the front view looks at it from the front of "
               "the car it bolts onto, the back view at it from behind, and the side views show its depth.",
}
# Who is in a vehicle, its wheels and its lettering: (ChatGPT, Gemini).
RULES = {
    "car": ("Nobody is inside: no driver, passengers, heads or figures of any kind; the windows are dark-tinted and any "
            "seats behind them are empty. The wheels are round and clearly separate from the body. No lettering, "
            "badges, logos or emblems anywhere, and the licence plates are blank. An original design with its own "
            "grille, lights and body lines, not a copy of any real make or model.",
            "Nobody is inside, no driver, passengers, heads or figures of any kind: the windows are dark-tinted, with "
            "empty seats behind them. The wheels are round and read clearly as separate parts in their arches. Every "
            "panel is free of lettering, badges, logos and emblems, and the licence plates are plain and blank. It is "
            "an original design with its own grille, lights and body lines, not a copy of any real make or model."),
    "open": ("No people: the open cabin and its seats are empty. The wheels are round and clearly separate from the "
             "body. No lettering, badges, logos or emblems anywhere, and the licence plates are blank. An original "
             "design, not any real make or model.",
             "Nobody is inside: the open cabin and its seats are empty. The wheels are round and read clearly as "
             "separate parts in their arches. Every panel is free of lettering, badges, logos and emblems, and the "
             "licence plates are plain and blank. It is an original design, not any real make or model."),
    "bike": ("No rider. Two round wheels, clearly separate from the frame. No lettering, badges or logos anywhere, and "
             "the pennant is blank. An original design, not any real make or model.",
             "Nobody is riding it. Its two wheels are round and read clearly as separate parts. Every surface is free "
             "of lettering, badges and logos, and the pennant is plain. It is an original design, not any real make "
             "or model."),
    "trailer": ("The wheels are round and clearly separate from the body. No lettering, logos or markings anywhere: "
                "the box sides are plain.",
                "The wheels are round and read clearly as separate parts. The box sides are plain, free of lettering, "
                "logos and markings."),
    "boat": ("Nobody on board. No lettering, name, numbers or registration anywhere on the hull, and no flags. An "
             "original design, not any real boat.",
             "Nobody is aboard. The hull is free of lettering, a name, numbers and registration marks, and it flies no "
             "flags. It is an original design, not any real boat."),
    "wreck": ("No people, no fire and no smoke. The bare wheel rims are round and clearly separate from the body. No "
              "lettering, badges or logos anywhere. An original design, not any real make or model.",
              "It is empty and long cold: nobody inside, no flames and no smoke. The bare wheel rims are round and read "
              "clearly as separate parts. Every panel is free of lettering, badges and logos. It is an original "
              "design, not any real make or model."),
}

GROUPS = [
    ("people", "People", "The hero, June and the Rust Saints rider: four images each, one per view, the front first in "
                         "an A-pose and the others matched to it. Rigged in Meshy and exported as FBX."),
    ("zombies", "Zombies", "The four zombie types and their variants (the waitress, the student and the gas station "
                           "attendant), never gory, made the same way as the people."),
    ("vehicles", "Vehicles", "The cars, the Rust Saints' raider, tow rig and chopper, the semi and its trailer, and the "
                             "roadside wrecks: one landscape 2 by 2 sheet each, realistic and film-quality (the game "
                             "adds its comic-book shading on top). Every brand is fictional, so the prompts describe "
                             "shapes, never real makes or models, and give each its own grille, lights and lines. The "
                             "wheels spin in the game; I swap them for the game's own after import."),
    ("route66", "Props and buildings", "The Route 66 kit: buildings, signs, landmarks, roadside props, pickups, trees "
                                       "and rocks. One 2 by 2 sheet each. The simple, thin or exact-size pieces stay "
                                       "scripted and have no sheet: " + ", ".join(f"`{n}`" for n in KEEP_SCRIPTED)
                                       + "."),
    ("nature", "Trees, plants, crops and rocks", "Two kinds of image. **View sheets** (2 by 2, light grey) for what "
                                                 "Meshy can model, the rocks and the hay bale, and for the trees' "
                                                 "shapes, which the tree builder follows. **Photo sheets** (magenta) "
                                                 "for what Meshy can't model: leaves, twigs, bark, the corn plant and "
                                                 "roadside grasses, which the tree builder cuts out and puts on its "
                                                 "leaf cards and trunks. Photos are lit flat and plain, with no sun: "
                                                 "the game lights them itself."),
    ("ground", "Ground: soil, gravel and grass", "What the car drives past close up, all photographs lit flat with no "
                                                 "sun (the game lights them itself). **Ground tiles**: the ground seen "
                                                 "straight down, seamless, at a known size: the soils, the verges, "
                                                 "lawns and stubble, the gravel and the old asphalt. The game paints "
                                                 "its ground from rules today; these would give it real texture close "
                                                 "to the car, blended over the painted ground, and set its colours. "
                                                 "**Grass tufts** on magenta: the short grasses, cut out and put on "
                                                 "the verges' grass cards. In order down the route: Illinois (Levels 1 "
                                                 "to 3), Oklahoma (7 and 8), then the later levels."),
    ("upgrades", "Upgrades", "The four car upgrades worth trying in Meshy, each shown on its own, not on a car, in "
                             "the same realistic style as the vehicles. The rest stay scripted."),
    ("optional", "Optional: story characters", "Named in the story but not modelled yet. Make them only if you want "
                                               "them on screen; the heights are my suggestion."),
    ("pages", "New for the nine pages", "The models the nine pages need (docs/NINE_LEVELS.md, docs/MODELS_NEEDED.md), "
              "made like the rest: one 2 by 2 sheet each, the vehicles and the boat in the vehicles' realistic style. "
              "Each stands in the game as a placeholder today. Where the colour script paints it (frames 2, 6, 7, 8 and "
              "9), attach `art/references/look/L2_colour_script.png`: the prompt draws it from its frame, so it matches "
              "the look art. Not images, because the game draws them or they are effects: Chicago's skyline and smoke, "
              "the Chain of Rocks truss, rain, lightning, the tornado, hail, heat shimmer, steam, the Sandias and the "
              "red cliffs, Los Angeles' interchanges, and Bishop's car rolling over."),
]
KIT = {"people": "characters", "zombies": "characters", "optional": "characters", "vehicles": "cars",
       "route66": "route66", "upgrades": "upgrades", "nature": "route66", "ground": "route66", "pages": "route66"}
START = {"cal", "june", "zombie_shambler", "vance_stallion_gt"}


# ------------------------------------------------------------------ helpers
MESHY = ROOT / "art" / "meshy"
STATUS = {"meshy": "In the game from Meshy", "parts": "In the game, built from parts", "scripted": "Scripted stand-in",
          "grown": "In the game, grown in Blender", "sculpted": "In the game, sculpted in Blender", "wanted": "Not made yet", "photo": "Image made",
          "used": "In the game"}


def status(kit, name):
    """Where the asset stands, read from the repo: (key, label, sentence)."""
    for ext in (".glb", ".fbx"):
        if (MESHY / kit / (name + ext)).exists():
            return ("meshy", STATUS["meshy"], f"Your Meshy model is in the game (`art/meshy/{kit}/{name}{ext}`). The prompt "
                    "describes it as delivered, for a remake.")
    m = manifest(kit, name)
    if m.get("method") == "grown":
        return ("grown", STATUS["grown"], "In the game, grown in Blender (`tools/blender/r66_trees.py`): its wood by "
                "branching growth, its leaves on cut-out cards. The photo sheets here give it real leaves and bark.")
    if m.get("method") == "sculpted":
        return ("sculpted", STATUS["sculpted"], "In the game, sculpted and baked in Blender after its reference sheet "
                "(`tools/blender/r66_rocks.py`); a Meshy model of it would replace that.")
    if m.get("method") == "parts":
        return ("parts", STATUS["parts"], "In the game, modelled from parts after its reference sheet "
                f"(`art/references/{name}_views.png`); a Meshy model of it would replace that.")
    if m:
        sheet_in = (ROOT / "art" / "references" / f"{name}_views.png").exists()
        return ("scripted", STATUS["scripted"], "In the game as a simple scripted stand-in; a Meshy model would "
                "replace it." + (f" Your sheet for it is in (`art/references/{name}_views.png`)." if sheet_in else ""))
    if (ROOT / "art" / "references" / f"{name}_views.png").exists():
        return ("photo", STATUS["photo"], f"Your sheet is in (`art/references/{name}_views.png`); not in the game yet.")
    if (ROOT / "art" / "references" / f"{name}_front.png").exists():
        return ("photo", STATUS["photo"], f"Your four views are in (`art/references/{name}_front.png`, `_left`, `_right` "
                "and `_back`); not in the game yet.")
    return ("wanted", STATUS["wanted"], "Not in the game yet.")


def manifest(kit, name):
    p = MODELS / kit / f"{name}.json"
    return json.loads(p.read_text()) if p.exists() else {}


def num(v):
    if v >= 10:
        return str(round(v))
    if v >= 1:
        return f"{v:.1f}".rstrip("0").rstrip(".")
    return f"{v:.2f}".rstrip("0").rstrip(".")


# Sizes (width, height, length) for cars whose look has moved past their stand-in model, or that have none yet.
SIZE_OVERRIDE = {
    "dominion_brigand": [1.95, 1.3, 4.9],
    "meridian_kestrel": [1.88, 1.3, 4.72],
    "vance_thoroughbred": [1.85, 1.3, 4.75],
    "coronet_skyliner": [2.03, 1.45, 5.3],
    "stratos_r9": [2.03, 1.14, 4.78],
    "tree_cedar": [4.2, 9.0, 4.0],
    "rock_granite": [1.6, 1.0, 1.4],
}


# Roof heights for cars whose manifest height includes cargo on the roof.
ROOF = {}
# Cars whose description already gives their size and proportions (stallion.SIZE for Cal's car).
SIZED = {"vance_stallion_gt"}


def size_sentence(kit, name):
    if name in SIZED:
        return ""
    size = SIZE_OVERRIDE.get(name) or PAGE_SIZES.get(name) or manifest(kit, name).get("size")
    assert size, f"no size in the manifest for {kit}/{name}"
    w, h, d = size
    if kit == "cars" and name in ROOF:
        return (f"It is about {num(d)} m long, {num(w)} m wide, {num(ROOF[name])} m tall to its roof and {num(h)} m to "
                f"the top of what it carries on the roof: keep those proportions.")
    if kit == "cars":
        return f"It is about {num(d)} m long, {num(w)} m wide and {num(h)} m tall: keep those proportions."
    if max(size) < 1:
        w, h, d = (round(v * 100) for v in size)
        return f"It is about {w} cm wide, {h} cm tall and {d} cm deep: keep those proportions."
    return f"It is about {num(w)} m wide, {num(h)} m tall and {num(d)} m deep: keep those proportions."


def gem(text):
    """ChatGPT wording to Gemini's: uploads, not attachments, and words for symbols."""
    return text.replace("attached", "uploaded").replace("%", " percent")


def lower_first(s):
    return s[0].lower() + s[1:]


def gem_fix(text):
    return "Using the image you just made, " + lower_first(text.replace("this image", "it"))


def md_html(s):
    """The few Markdown marks the steps use, as HTML for the page (author-written text only)."""
    s = html.escape(s, quote=False)
    s = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", s)
    s = re.sub(r"`([^`]+)`", r"<code>\1</code>", s)
    s = re.sub(r"\*\*([^*]+)\*\*", r"<b>\1</b>", s)
    return re.sub(r"\*([^*]+)\*", r"<i>\1</i>", s)


def polycount(group, name):
    if group in ("people", "zombies", "optional"):
        return 6000
    if group == "vehicles":
        return 15000   # realistic shapes need the detail; I reduce them to the game's budget after import
    if group == "nature":
        return 3000 if name in ("rock_large", "rock_granite") else 1500
    if group == "pages":
        return 3000 if name in WIDE or name in ("ferris_wheel", "toll_booth") else 1500
    if group == "route66":
        cat = manifest("route66", name).get("category")
        return {"building": 3000, "landmark": 3000, "pickup": 500}.get(cat, 1500)
    return 1500


# ------------------------------------------------------------------ the character prompts
def character(c):
    p = PRONOUNS[c["pron"]]
    f = lambda s: s.format(**p)  # noqa: E731
    n = c["name"]
    height = c.get("height") or manifest("characters", n).get("height")
    assert height, n
    files = {v: f"{n}_{v}.png" for v in ("front", "left", "right", "back")}
    zombie = c.get("zombie", False)
    face = c.get("face", "")
    pose = " ".join(x for x in (f(POSE), c.get("pose_extra", ""), c.get("front_extra", ""), face) if x)
    proportions = c.get("proportions", ADULT)
    rule_c = f"\n\n{ZOMBIE}" if zombie else ""
    rule_g = f"\n\n{G_ZOMBIE}" if zombie else ""
    tall = f"{p['He']} is about {height:.2f} m tall."
    views = []
    # Front: nothing attached; the prompt describes the character.
    front_c = (f"Square 1:1 image.\n\nFull-length front view, for 3D modelling, of {c['role']}: {c['looks']} "
               f"{proportions} {tall}\n\n{pose}{rule_c}\n\n{f(FRAME_C)}\n\n{STYLE}")
    front_g = (f"Create a 1:1 square image.\n\nA full-length front view of {c['role']}, for building a 3D model: "
               f"{c['looks']} {proportions} {tall}\n\n{pose}{rule_g}\n\n{f(FRAME_G)}\n\n{G_STYLE}")
    views.append(dict(view="front", file=files["front"], attach=[], chatgpt=front_c, gemini=front_g))
    for v in ("left", "right", "back"):
        if v == "back":
            body = f(BACK.replace("{short}", c["short"])) + c["back"] + "."
            if c.get("back_extra"):
                body += " " + c["back_extra"]
            title = "Back view"
            what = "hair, clothes, colours and every detail, seen here from behind"
        else:
            body = f(SIDE.replace("{short}", c["short"]).replace("{side}", v)) + c["side"] + "."
            if c.get(v):
                body += " " + c[v]
            title = f"{v.capitalize()} side view"
            what = "face, hair, clothes, colours and every detail"
        lead_c = (f"{title}, for 3D modelling, of the same {c['short'].split(' in the same')[0]} as in the attached "
                  f"front view ({files['front']}), for {p['his']} exact size, position in the frame, proportions, "
                  f"{what}. Match it exactly.")
        lead_g = (f"Use the image I've uploaded: the front view of this {c['short'].split(' in the same')[0]}, for "
                  f"{p['his']} exact size, position in the frame, proportions, {what}. Match it exactly.")
        cg = (f"Square 1:1 image.\n\n{lead_c}\n\n{body}{rule_c}\n\n{f(SAME_C)}\n\n{STYLE}")
        gg = (f"Create a 1:1 square image.\n\n{lead_g}\n\n{gem(body)}{rule_g}\n\n{f(SAME_G)}\n\n{G_STYLE}")
        views.append(dict(view=v, file=files[v], attach=[files["front"]], chatgpt=cg, gemini=gg))

    checks = [f(x) for x in CHECKS] + c.get("checks", []) + ([GORE_CHECK] if zombie else [])
    fixes = [(label, f(text)) for label, text in FIXES] + c.get("fixes", []) + ([GORE_FIX] if zombie else [])
    fixes = [dict(label=label, chatgpt=text, gemini=gem_fix(text)) for label, text in fixes]
    sym = c.get("symmetry")
    symmetry = ("Turn **symmetry on**: it keeps the two sides, hands and feet matching." if not sym else
                f"Leave **symmetry off** (or Auto): {sym}, and symmetry would copy it to both sides.")
    model = f"art/meshy/characters/{n}.fbx"
    poly = polycount(c["group"], n)
    after = ("I then fit it to the game (its size, facing and the comic shader's skin and cloth parts) and cut it into "
             "its puppet parts along the rig" + (", and re-attach her sketchbook." if n == "june" else "."))
    steps = {}
    for t in TOOLS:
        att = "attaching" if t == "chatgpt" else "uploading"
        fx = " ".join(f"{x['label']}: *{x[t]}*" for x in fixes)
        steps[t] = [
            f"Make the front view first, in a {APP[t]} chat for this group, {att} nothing: the prompt describes "
            f"{p['him']}. In the same chat, make the left, right and back views, one per message, {att} the front view "
            f"you made (`{files['front']}`): it fixes {p['his']} scale, pose, colours and details for the others.",
            "Check each image: " + "; ".join(checks) + ".",
            "Fix a view by asking for just the change, in the same chat. " + fx,
            f"Save them as `{files['front']}`, `{files['left']}`, `{files['right']}` and `{files['back']}` in "
            "`art/references/`.",
            f"In Meshy, **Image to 3D** with several images (multi-image to 3D): upload the four as front, left, right "
            f"and back. {symmetry} Choose **Smart Topology** if it is offered, otherwise the newest model; texture "
            f"**on** at 2048 with PBR maps off; pose **A-pose**; triangle topology with a target of about "
            f"**{poly:,}** triangles (or **Remesh** to that after). Paste the **Meshy texture prompt** below where "
            "Meshy takes a texture prompt.",
            "Check the model in Meshy's viewer before going on: relaxed hands with a separate thumb and four separate "
            "fingers, none fused "
            "into a block, no extra limbs, no holes, and the back not a mirror of the front. Regenerate if not (one or "
            "two tries is normal), or run **Retexture** with the texture prompt if only the colours are off.",
            f"**Animate** > **Rig**: select the model, character type **Humanoid**, place the joint markers (chin, "
            f"wrists, elbows, knees, groin), set the height to **{height:.2f} m** and confirm. No animations are "
            f"needed: the game poses {p['him']} itself.",
            f"Export as **FBX** (skeleton template Mixamo, the default; textures embedded or alongside) and save it as "
            f"`{model}` with the four images in `art/references/` (or upload them all in the chat). {after}",
        ]
    intro = (f"Four images, one per view, given to Meshy as front, left, right and back. The front comes first, in the "
             f"A-pose Meshy's auto-rig needs; the other three are made with it attached, so {p['his']} scale, pose and "
             f"details match. All four share one square frame and scale (head and feet at the same heights), "
             f"orthographic, evenly lit with no shadows, on plain light grey.")
    if c["group"] == "optional":
        intro += f" No model of {p['him']} is in the game yet; {height:.2f} m is my suggested height."
    assert len(c["meshy"]) <= 600, (n, len(c["meshy"]))
    return dict(name=n, kind="character", group=c["group"], title=c["title"], start=n in START,
                optional=c["group"] == "optional", height=round(height, 2), model=model, polycount=poly, him=p["him"],
                symmetry="on" if not sym else "off", intro=intro, note=c.get("note", ""), views=views,
                checks=checks, fixes=fixes, steps=steps, meshy=c["meshy"])


# ------------------------------------------------------------------ the 2 by 2 sheets
# Sheets made from a look image: the file to attach and the lead that points at it.
SHEET_FROM = {
    "vance_stallion_gt": ("L1_key_art.png",
                          "Use the attached key art (L1_key_art.png) as the reference: draw the car in it, the same "
                          "design, length and proportions and every small detail (each rivet, rust patch, scratch and "
                          "dent), from all four sides, but follow this description wherever they differ (the roof is "
                          "bare, with no rack or cans), and leave out the people and the scene. "),
}


def frame_lead(name):
    """The colour script as the reference for a model it paints (FRAME_FROM): the file, and the prompt's lead."""
    n, where, thing = FRAME_FROM[name]
    return ("L2_colour_script.png",
            f"Use the attached colour script (L2_colour_script.png), a 3 by 3 grid of film frames, as the reference. "
            f"Its {where} frame (frame {n}) shows the {thing}: draw that, with the same design, materials, colours, "
            "proportions and wear, from all four sides, but follow this description wherever they differ, and leave out "
            "the car, the road, the sky and the rest of the scene. ")


def sheet(group, name, kind, title, what, extra):
    vehicle = group == "vehicles" or (group == "pages" and kind in VEHICLE_KINDS)
    kit = "cars" if vehicle else KIT[group]
    landscape = vehicle or name in WIDE
    shape, gshape = ("Landscape 3:2", "3:2 landscape") if landscape else ("Square 1:1", "1:1 square")
    size = size_sentence(kit, name)
    guide = GUIDE[kind] + (" " + extra if extra else "")
    rule_c, rule_g = RULES.get(kind, ("", ""))
    real = vehicle or group == "upgrades"
    style, g_style = (REAL_STYLE, G_REAL_STYLE) if real else (STYLE, G_STYLE)
    one, g_one = (" " + ONE_EACH, " " + G_ONE_EACH) if vehicle else ("", "")
    src, lead = SHEET_FROM.get(name) or (frame_lead(name) if name in FRAME_FROM else (None, ""))
    chatgpt = (f"{shape} image.\n\n{lead}Model sheet for 3D modelling of {what}. {size + " " if size else ""}{GRID}{one} {TURN} {guide} {LOOK}"
               + (f"\n\n{rule_c}" if rule_c else "") + f"\n\n{style}")
    gemini = (f"Create a {gshape} image.\n\n{gem(lead)}A model sheet for building a 3D model of {what}. {size + " " if size else ""}{G_GRID}{g_one} "
              f"{G_TURN} {gem(guide)} {G_LOOK}" + (f"\n\n{rule_g}" if rule_g else "") + f"\n\n{g_style}")
    texres = 2048 if vehicle else 1024
    return dict(name=name, kind="sheet", group=group, title=title, start=name in START, optional=False,
                file=f"{name}_views.png", shape=shape, gshape=gshape, chatgpt=chatgpt, gemini=gemini,
                model=f"art/meshy/{kit}/{name}.glb", polycount=polycount("vehicles" if vehicle else group, name), texres=texres,
                note=NOTES.get(name, ""), attach=[src] if src else [], cuts=[f"{name}_{v}.png" for v in ("front", "left", "right", "back")])


# ------------------------------------------------------------------ photo sheets (trees, plants, crops)
# Cut-outs for the tree builder (tools/blender/r66_trees.py): it keys out the magenta and puts each spray, plant or
# clump on a leaf card, and wraps the bark round the trunks. So: real photographs, not paintings; flat, even light
# with no sun (the game lights them itself, and a baked-in sun would light them twice and from the wrong side); one
# flat background colour nothing in a plant shares; sharp edges. Saved in art/references/nature/.
NATURE_DIR = "art/references/nature/"

PHOTO_STYLE = ("Style: a real photograph, like a botanical reference photo or a photogrammetry scan for a film's "
               "visual effects: true-to-life colour, texture and detail, every leaf and twig its own, with the wear of "
               "late summer by a dusty country road. Lit by soft, even, overcast daylight from all around, so each part "
               "shows its own colour with only the soft shade the parts cast on each other: no direct sun, no hard "
               "highlights, no colour cast, no vignette, no depth-of-field blur (all of it sharp). Not an illustration "
               "or painting, not stylised, no outlines, halftone or comic effects. No text, labels, rulers, signatures, "
               "borders or watermarks.")
G_PHOTO_STYLE = ("Make it a real photograph, like a botanical reference photo or a photogrammetry scan for a film's "
                 "visual effects, with true-to-life colour, texture and detail, every leaf and twig its own and worn by "
                 "late summer beside a dusty country road. Light it with soft, even, overcast daylight from all around, "
                 "so each part shows its own colour with only the soft shade the parts cast on each other, and keep it "
                 "free of direct sun, hard highlights, colour casts, vignetting and blur: all of it is sharp. It is a "
                 "photograph, never an illustration, painting or stylised drawing, and it carries no outlines, comic "
                 "effects, text, labels, rulers, signatures, borders or watermarks.")
CUTOUT = ("The background is one flat, solid, pure magenta (#FF00FF) everywhere: no gradient, texture, floor, pot or "
          "shadow on it, and no magenta tint on the plant; every leaf, stem and twig has a clean, sharp edge against "
          "it, with clear magenta in the gaps between the leaves.")
G_CUTOUT = ("Set it on one flat, solid, pure magenta background (#FF00FF) that fills everything around the plant, "
            "plain with no gradient, texture, floor, pot or shadow, and keep any magenta tint off the plant itself; "
            "every leaf, stem and twig has a clean, sharp edge against it, with clear magenta showing in the gaps "
            "between the leaves.")
TILE = ("It fills the whole square edge to edge, seen straight on at a flat surface (the trunk unrolled), with no "
        "perspective, curve, background or vignette, evenly lit so no part of the square is darker than another. It is "
        "seamless: the left edge continues into the right edge and the top into the bottom, with no seam, and nothing "
        "in it stands out enough to show when it repeats.")
G_TILE = ("Let it fill the whole square edge to edge, seen straight on as a flat surface, as if the trunk were "
          "unrolled, with no perspective, curve, background or vignette, and lit evenly so no part of the square is "
          "darker than another. Make it seamless, so the left edge continues into the right and the top into the "
          "bottom with no seam, and let nothing in it stand out enough to show when it repeats.")
SPRAYS = ("Four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale (each quarter is about "
          "60 cm across in life): each grows up from the bottom middle of its quarter, the cut end of its stem at the "
          "bottom, and spreads out and up to fill most of its quarter, with clear background all round it, touching "
          "neither another spray nor the edge. The four are the same plant, shaped differently. Seen straight on from "
          "the front, flat, with no perspective.")
G_SPRAYS = ("Arrange four separate sprays in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter "
            "being about 60 cm across in life. Each grows up from the bottom middle of its quarter, the cut end of its "
            "stem at the bottom, and spreads out and up to fill most of its quarter, with clear background all round "
            "it, touching neither another spray nor the edge. The four are the same plant, each shaped differently, "
            "seen straight on from the front, flat and without perspective.")
CLUMPS = ("Four separate plants in a 2 by 2 grid, one in each quarter, all at the same scale (each quarter is about "
          "1.4 m tall in life): each stands on the bottom edge of its quarter, its base cut off clean at the soil "
          "line with no soil showing, reaching up to fill most of its quarter, with clear background all round it, "
          "touching neither another plant nor the edge. Seen straight on from the side at their own height, flat, with "
          "no perspective.")
G_CLUMPS = ("Arrange four separate plants in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter "
            "being about 1.4 m tall in life. Each stands on the bottom edge of its quarter, its base cut off clean at "
            "the soil line with no soil showing, reaching up to fill most of its quarter, with clear background all "
            "round it, touching neither another plant nor the edge. Show them straight on from the side at their own "
            "height, flat and without perspective.")
ROW = ("Four whole plants standing side by side in a row, evenly spaced, each in its own quarter-width column of the "
       "square, all at the same scale (the square is about 2.6 m tall in life): each stands on the bottom edge, its "
       "stalk cut off clean at the soil line with no soil showing, the tallest reaching nearly to the top edge, with "
       "clear background all round each one, touching neither its neighbour nor the edge. Seen straight on from the "
       "side at mid-height, flat, with no perspective. The four differ a little in height and in how their leaves "
       "fall, as four plants in one field do.")
G_ROW = ("Stand four whole plants side by side in a row, evenly spaced, each in its own quarter-width column of the "
         "square and all at the same scale, the square being about 2.6 m tall in life. Each stands on the bottom edge, "
         "its stalk cut off clean at the soil line with no soil showing, the tallest reaching nearly to the top edge, "
         "with clear background all round each one, touching neither its neighbour nor the edge. Show them straight on "
         "from the side at mid-height, flat and without perspective, differing a little in height and in how their "
         "leaves fall, as four plants in one field do.")
TUFTS = ("Four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale (each quarter is about 60 cm "
         "tall in life): each grows up from the bottom middle of its quarter, its base cut off clean at the soil line "
         "with no soil showing, its blades spreading up and out to fill most of its quarter, with clear background all "
         "round it, touching neither another tuft nor the edge. Seen straight on from the side at their own height, "
         "flat, with no perspective. The four are the same grass, each shaped differently.")
G_TUFTS = ("Arrange four separate tufts in a 2 by 2 grid, one in each quarter, all at the same scale, each quarter being "
           "about 60 cm tall in life. Each grows up from the bottom middle of its quarter, its base cut off clean at "
           "the soil line with no soil showing, its blades spreading up and out to fill most of its quarter, with clear "
           "background all round it, touching neither another tuft nor the edge. Show them straight on from the side "
           "at their own height, flat and without perspective: the same grass, each tuft shaped differently.")
# The ground seen straight down (the game samples it by its position in the world, so the size must be known and the
# edges must meet).
GROUND = ("Seen from straight above, looking straight down at level ground, as a photogrammetry scan of the ground: the "
          "square is about 2 m across in life unless the description gives another size. It fills the whole square "
          "edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the photographer's "
          "shadow, evenly lit so no part of the square is darker than another. It is seamless: the left edge continues "
          "into the right edge and the top into the bottom, with no seam, and nothing in it stands out enough to show "
          "when it repeats (no single big stone, plant, patch or stain).")
G_GROUND = ("Show it from straight above, looking straight down at level ground, as a photogrammetry scan of the ground, "
            "the square being about 2 m across in life unless the description gives another size. Let it fill the "
            "whole square edge to edge, with no horizon, sky, perspective, vignette, feet, tools, tyre marks or the "
            "photographer's shadow, lit evenly so no part of the square is darker than another. Make it seamless, so "
            "the left edge continues into the right and the top into the bottom with no seam, and let nothing in it "
            "stand out enough to show when it repeats: no single big stone, plant, patch or stain.")
LAYOUT = {"sprays": (SPRAYS, G_SPRAYS), "clumps": (CLUMPS, G_CLUMPS), "row": (ROW, G_ROW), "tile": (TILE, G_TILE),
          "tufts": (TUFTS, G_TUFTS), "ground": (GROUND, G_GROUND)}

GROUND_STYLE = ("Style: a real photograph, like a photogrammetry scan of the ground for a film's visual effects: "
                "true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. Lit "
                "by soft, even, overcast daylight from all around, so each thing shows its own colour, with only the "
                "soft shade down in the gaps between stones, clods and blades: no direct sun, no cast shadows, no hard "
                "highlights, no wet shine unless described, no colour cast, no vignette, no depth-of-field blur (all of "
                "it sharp). Not an illustration or painting, not stylised, no outlines, halftone or comic effects. No "
                "text, labels, rulers, coins or other things for scale, signatures, borders or watermarks; no litter, "
                "cans, bottles, plastic or footprints.")
G_GROUND_STYLE = ("Make it a real photograph, like a photogrammetry scan of the ground for a film's visual effects, with "
                  "true-to-life colour, texture and detail at real scale, every stone, crumb, blade and leaf its own. "
                  "Light it with soft, even, overcast daylight from all around, so each thing shows its own colour, "
                  "with only the soft shade down in the gaps between stones, clods and blades, and keep it free of "
                  "direct sun, cast shadows, hard highlights, wet shine unless described, colour casts, vignetting and "
                  "blur: all of it is sharp. It is a photograph, never an illustration, painting or stylised drawing, "
                  "and it carries no outlines, comic effects, text, labels, rulers, coins or other things for scale, "
                  "signatures, borders or watermarks, and no litter, cans, bottles, plastic or footprints.")

# (name, file, title, layout, after (sheet it belongs with), what, attach (a sheet the photo matches), used for)
PHOTOS = [
    ("tree_cottonwood_leaves", "tree_cottonwood_leaves.png", "Cottonwood leaves", "sprays", "tree_cottonwood",
     "sprays of plains cottonwood leaves (Populus deltoides) in late summer, cut from the tips of the branches. Each is "
     "a short, pale grey-brown twig with 20 to 35 leaves on long, flattened stalks, so the leaves hang and turn every "
     "way: some face-on, some edge-on, some showing their paler undersides. The leaves are broad and triangular, 8 to "
     "12 cm long, with a straight base, a long tapering point and coarse, rounded teeth along their edges; glossy "
     "mid-green above, paler and duller beneath; a few yellowing, a few with brown spots, nibbled edges or a torn tip, "
     "some filmed with road dust",
     "tree_cottonwood_views.png", "The cottonwood's leaf cards, near and middle distance."),
    ("tree_cottonwood_bark", "tree_cottonwood_bark.png", "Cottonwood bark", "tile", "tree_cottonwood",
     "the bark of an old plains cottonwood's trunk, about 60 cm across: thick, deeply furrowed bark whose ridges run "
     "straight up and down the whole image, flat-topped, ash-grey to pale grey-brown, broken into long blocks by short "
     "cross-cracks, and parted by deep, dark brown-black furrows that wander and join in a loose net; a few patches of "
     "pale grey-green lichen on the ridges and dust down in the furrows",
     "", "The cottonwood's trunk and limbs."),
    ("tree_dead_twigs", "tree_dead_twigs.png", "Dead tree twigs", "sprays", "tree_dead",
     "sprays of the bare outer twigs of a tree that died years ago, as broken from the ends of its branches: each a "
     "crooked grey stem forking again and again into thinner and thinner twigs, the last ones as fine as a pencil "
     "lead; sun-bleached silver-grey, darker grey-brown where a little bark still clings, some tips snapped off short; "
     "no leaves, buds or moss at all",
     "tree_dead_views.png", "The dead tree's crown of bare twigs."),
    ("tree_dead_bark", "tree_dead_bark.png", "Dead tree wood and bark", "tile", "tree_dead",
     "the trunk of a tree dead for years, about 60 cm across: most of its bark fallen away and the bare wood beneath "
     "bleached silver-grey by the sun, its grain running up and down the image with a slight twist, split by long, "
     "deep cracks along the grain; a few remaining patches of thick, dark grey-brown furrowed bark, peeling at their "
     "edges; small knots, beetle holes and a few spots of orange and grey lichen",
     "", "The dead tree's trunk and limbs."),
    ("tree_cedar_foliage", "tree_cedar_foliage.png", "Cedar foliage", "sprays", "tree_cedar",
     "sprays of eastern red cedar foliage (Juniperus virginiana), cut from the branch tips: each a woody brown stem "
     "dividing into dense, slightly flattened fans of tiny overlapping scale leaves, like braided green cords, dark "
     "green with a dull bronze-brown cast on the older parts, and a few clusters of small round, waxy, blue-grey "
     "berries",
     "tree_cedar_views.png", "The cedar's foliage cards (a new tree for the Oklahoma levels)."),
    ("tree_cedar_bark", "tree_cedar_bark.png", "Cedar bark", "tile", "tree_cedar",
     "the bark of an eastern red cedar's trunk, about 40 cm across: thin, fibrous bark, reddish-brown to weathered "
     "grey, peeling in long, narrow, stringy strips that run straight up and down the image, over the trunk's shallow "
     "lengthwise flutes, with fresher red-brown showing where strips have come away",
     "", "The cedar's trunk."),
    ("bush_leaves", "bush_leaves.png", "Bush leaves", "sprays", "bush",
     "sprays cut from a dense roadside shrub, matching the attached sheet: small oval leaves 2 to 4 cm long, crowded "
     "on thin, wiry, grey-brown stems, dusty olive-green with paler grey-green undersides; some leaves yellowing, a "
     "coat of road dust on the upper ones",
     "bush_views.png", "The bush's leaf cards."),
    ("corn_plants", "corn_plants.png", "Corn plants", "row", "",
     "four whole field corn plants (maize) from an Illinois field in August, late summer. Each is a single stalk about "
     "2.4 m tall, pale green and jointed every 20 cm, with a few brace roots at its foot; 12 to 14 long, ribbon-like "
     "leaves, 70 to 90 cm long and 8 to 10 cm wide with a pale midrib, growing from alternate sides of the joints and "
     "arching out and down; the lowest three or four dried to straw-brown and hanging, the others green going yellow "
     "at their tips; one ear about halfway up, wrapped in green husks with a tuft of brown silk at its tip; and a tan, "
     "branched tassel at the top",
     "", "The corn patches' plant cards (each patch is 42 plants)."),
    ("verge_weeds_illinois", "verge_weeds_illinois.png", "Roadside grasses and weeds (Illinois)", "clumps", "",
     "the plants of an overgrown Illinois roadside verge in late summer, one in each quarter: top left, a clump of "
     "tall roadside grass gone to seed (smooth brome and tall fescue), waist high, green at its base and straw-gold "
     "above, with nodding seed heads; top right, a clump of giant foxtail with arching, bristly, golden seed heads; "
     "bottom left, Queen Anne's lace, wiry stems about 1 m tall holding flat, lacy white flower heads, a few curled "
     "into brown, dried \"bird's nests\"; bottom right, chicory, stiff and nearly leafless stems with sky-blue flowers "
     "along them, beside a scruffy green ragweed",
     "", "Illinois's verges (verge_grass), as L1's overgrown verges."),
    ("prairie_grass_oklahoma", "prairie_grass_oklahoma.png", "Prairie grasses (Oklahoma)", "clumps", "",
     "the plants of the western Oklahoma range in late summer, one in each quarter: top left, a bunch of little "
     "bluestem, fine upright blades and stems turning from blue-green to copper and rust-red, with fluffy white seed "
     "tufts; top right, sideoats grama, wiry tan stems with small seed spikes hanging all along one side; bottom left, "
     "a soapweed yucca, a round rosette of stiff, narrow, sword-like blue-green leaves with curly white threads along "
     "their edges and one tall, dry flower stalk of brown seed pods; bottom right, broom snakeweed, a low, rounded, "
     "twiggy mound of thin green-yellow stems with a few tiny yellow flowers, over short, curly, grey-green buffalo "
     "grass",
     "", "Oklahoma's verges (prairie_grass)."),
]


# The ground close up (owner, 29 Nov 2026: "update prompt sheet for different types of soil and grass"), in order down
# the route, as the trip's calendar has it (late September in Illinois to late October at the Pacific; docs/LEVEL_SHEET.md).
# Saved in art/references/ground/. (name, title, layout, what, used for)
GROUND_DIR = "art/references/ground/"
GROUND_PHOTOS = [
    # ---- Illinois (Levels 1 to 3): the corn belt
    ("ground_soil_cornrows", "Soil between the corn rows (Illinois)", "ground",
     "the bare soil between two rows of field corn in central Illinois in late September, seen straight down between "
     "the plants (no stalks in the square): dark brown-black prairie loam, dry and crusted on top, broken into crumbs "
     "and small clods 1 to 5 cm across with a few hairline cracks between them, pale grey-brown dust on their tops; "
     "dead corn leaves lying flat on it, straw-brown, curled and torn, a few fallen bits of tassel and silk, tiny "
     "green weed seedlings, and a few small pale pebbles of glacial gravel",
     "New: the soil under the corn walls and in the cornfields close by (Level 3)."),
    ("ground_soil_disked", "Disked field (Illinois)", "ground",
     "a freshly disked Illinois field in early autumn: loose, dark brown-black soil turned into rough clods 2 to 10 cm "
     "across with finer crumbs between them, the clods' tops dried a paler grey-brown, the gaps between them darker "
     "and slightly moist; bits of chopped corn stalk, husk and leaf worked in, straw-tan and grey; a few small stones",
     "New: the ploughed fields beside the road (Level 3's plowed crop)."),
    ("ground_corn_stubble", "Harvested cornfield (Illinois)", "ground",
     "a harvested Illinois cornfield in October: exactly three rows of cut corn stalk stubs running straight across the "
     "square from left to right, evenly spaced, each stub 10 to 20 cm tall, seen from above as pale tan, splintered "
     "rings; between and over them a thick tangle of chopped stalks, husks, cobs and dry leaves in straw-tan, "
     "bleached grey and pale gold, with dark soil showing through in places",
     "New: the stubble fields (Level 3's stubble crop; the harvest has begun)."),
    ("ground_verge_mown", "Mown highway verge (Illinois)", "ground",
     "the mown grass verge of an Illinois highway in late September: a dense mat of short roadside grass cut 10 cm high "
     "a few weeks ago and grown back a little, tall fescue and smooth brome blades in mixed green, olive and straw-gold, "
     "many dry and bleached, with cut stems and old clippings lying flat among them; patches of white clover and "
     "broadleaf plantain, a few dandelion rosettes, a sprig of foxtail lying over, and here and there a small bare "
     "patch of grey-brown soil and pale road dust",
     "New: the highway's verges close by, under the grass tufts (Levels 1 to 3)."),
    ("ground_lawn_farmyard", "Farmyard lawn (Illinois)", "ground",
     "the lawn in front of an Illinois farmhouse in late September: Kentucky bluegrass mown 6 cm high, mostly green, "
     "with straw-yellow patches where the summer burned it, white clover and creeping charlie through it, and a few "
     "fallen cottonwood leaves, yellow and brown, lying on it",
     "New: the farms' lawns (Farmstead)."),
    ("ground_gravel_county", "County gravel road (Illinois)", "ground",
     "a county gravel road in Illinois, about 1 m across: crushed pale grey and off-white limestone, stones 1 to 3 cm "
     "packed into fine pale grit and dust, a few loose stones on top, faint darker grey where it is packed hardest; "
     "evenly spread, with no ruts, edges or grass in the square",
     "New: the section roads and the farms' drives."),
    ("ground_shoulder_gravel", "Highway shoulder (Illinois)", "ground",
     "the gravel shoulder of an old two-lane highway, about 1 m across: compacted dark grey crushed stone 1 to 4 cm, "
     "black crumbs of broken asphalt from the road's edge, tan grit and dust packed between, a few dry weed stems and "
     "grass blades lying flat",
     "New: the road's shoulders close by (drawn from rules today: round stones in grit)."),
    ("ground_asphalt_old", "Old two-lane blacktop", "ground",
     "the asphalt of a two-lane highway laid decades ago, about 1 m across: grey to dark grey, the black binder worn "
     "off its top so the stone of the mix shows, small grey, tan and black chips 0.5 to 1.5 cm set close together; a "
     "few fine hairline cracks, a soft darker patch of newer sealing tar and a faint oil stain; no paint or lines",
     "New: the road surface close to the car, under its painted lanes, cracks and patches."),
    ("ground_town_lot", "Town lot cinders (Illinois)", "ground",
     "the bare ground of a small-town lot behind a filling station: packed black and rust-brown cinders and grey "
     "gravel, fine dust over it, two or three old dark oil stains soaked in, and a few weeds (plantain, crabgrass) "
     "growing up through it",
     "New: the towns' lots and back yards (Springfield)."),
    # ---- Oklahoma (Levels 7 and 8): the red plains
    ("ground_red_dirt", "Red dirt (Oklahoma)", "ground",
     "the bare red dirt at the edge of a western Oklahoma field in early October: fine brick-red to rust-orange silty "
     "soil, dry and powdery, a thin crust broken into small plates by hairline cracks, low wind ripples of loose red "
     "dust in places, small chips of red sandstone and a few white flakes of gypsum, and dry grass stems lying flat",
     "New: Oklahoma's red-dirt fields and bare verges (Level 8)."),
    ("ground_red_plowed", "Ploughed red field (Oklahoma)", "ground",
     "a ploughed field in western Oklahoma: exactly four low furrows of red-brown soil running straight across the "
     "square from left to right, evenly spaced, rough clods 2 to 8 cm, rust-red with darker brick-red in the shade "
     "between them, pale dusty tops, a few small red sandstone chips and old wheat straw worked in",
     "New: Oklahoma's ploughed fields (Level 8's plowed crop)."),
    ("ground_wheat_stubble", "Wheat stubble (Oklahoma)", "ground",
     "a winter wheat field in western Oklahoma months after harvest: exactly ten rows of stubble running straight "
     "across the square from left to right, evenly spaced, each stalk cut 15 to 20 cm high and seen from above as "
     "pale gold, sun-bleached stubs; loose straw lying between the rows and red soil showing beneath, with a few green "
     "volunteer wheat shoots",
     "New: Oklahoma's stubble fields (Level 8)."),
    ("ground_shortgrass", "Shortgrass range (Oklahoma)", "ground",
     "the mixed-grass range of western Oklahoma in early October, seen straight down: low mats of short, curly, "
     "grey-green buffalo grass and blue grama gone part straw-brown, a few sideoats grama stems lying over, small "
     "patches of bare red soil between the mats, and a dry cow pie or two flattened and grey",
     "New: Oklahoma's pastures and grassy verges (Levels 7 and 8)."),
    # ---- the later levels
    ("ground_ozark_forest", "Ozark forest floor (Missouri)", "ground",
     "the floor of an Ozark oak and hickory wood in October: a layer of fallen oak leaves in brown, tan and rust, some "
     "still red, a few hickory nut husks and acorns, small grey chert stones, and red-brown clay showing between "
     "the leaves",
     "Later: Level 5, the Ozarks' verges and woods."),
    ("ground_caliche", "Caliche and grama (Texas Panhandle)", "ground",
     "the dry ground of the Texas Panhandle beside the road: pale, chalky tan caliche soil, hard and dusty, with white "
     "crumbs of lime, small pebbles, and low tufts of blue grama and buffalo grass gone straw-brown",
     "Later: Levels 9 and 10, the Panhandle."),
    ("ground_mesa_soil", "Mesa country (New Mexico)", "ground",
     "the dry soil of the mesa country round Tucumcari: red-orange sandy soil with scattered pale sandstone and dark "
     "basalt pebbles, a thin dark crust of desert moss in patches, and small tufts of blue grama and dry snakeweed "
     "stems",
     "Later: Level 11, Tucumcari and Santa Rosa."),
    ("ground_badlands_clay", "Badlands clay (Arizona)", "ground",
     "the bare clay of the Painted Desert's badlands, about 1 m across: swelling bentonite clay dried into a puffy, "
     "cracked \"popcorn\" crust of little rounded lumps, a soft pale lavender-grey, with fine dust between the lumps "
     "and a few small chips of red and white petrified wood",
     "Later: Level 13, the Painted Desert (its hills' bands are coloured in the game)."),
    ("ground_desert_pavement", "Desert pavement (California)", "ground",
     "a desert pavement in the Colorado Desert: pebbles 1 to 4 cm packed tightly side by side, varnished dark brown to "
     "black on top, a few paler pink and grey ones among them, set in pale tan silt that shows between them",
     "Later: Level 18, Highway 78's flats."),
    ("ground_wash_sand", "Dry wash sand (California)", "ground",
     "the bed of a dry desert wash in Anza-Borrego: coarse, loose tan and grey granite sand with small rounded pebbles "
     "and a few cobbles, swept into faint ripples by the last flash flood, with fine pale silt in the hollows",
     "Later: Level 18, the Texas Dip's sand in San Felipe Wash."),
    ("ground_dune_sand", "Dune sand (California)", "ground",
     "the fine, clean sand of the Algodones Dunes, pale honey-gold, combed by the wind into small, even ripples a few "
     "centimetres apart running across the square from left to right",
     "Later: Level 18, the Glamis dunes and the drifts on the road."),
    # ---- grass tufts, cut out
    ("grass_verge_tufts", "Short verge grass (Illinois)", "tufts",
     "the short grass of a mown Illinois highway verge in late September, grown back 20 to 40 cm since its last "
     "mowing: fine blades, green at their base and turning olive and straw-gold above, a few stems with small nodding "
     "seed heads, and dry, bent, bleached blades among the green",
     "The verge's short grass (grass_tuft), close to the car."),
    ("grass_dry_tufts", "Dry straw grass (Illinois and Texas)", "tufts",
     "the dead, dry grass of a roadside in a dry autumn: whole tufts gone straw, bleached pale gold and tan with grey "
     "tips, stiff and brittle, some blades broken and lying over, a few empty seed heads",
     "The dry patches of the verges (grass_tuft), mixed in with the green tufts."),
    ("grass_shortgrass_tufts", "Buffalo grass and blue grama (Oklahoma)", "tufts",
     "tufts of the shortgrass prairie of western Oklahoma in early October: low, curly, grey-green buffalo grass 10 to "
     "15 cm high, and blue grama with fine thin stems about 30 cm tall each carrying one curved, eyelash-shaped seed "
     "head, the blades going straw-brown at their tips",
     "Oklahoma's short grass close by (grass_tuft_prairie)."),
    ("grass_desert_bunch", "Desert bunchgrass (Arizona and California)", "tufts",
     "bunchgrasses of the desert Southwest in October: big galleta, a dense clump of stiff, woody, grey-green to "
     "straw-coloured stems 50 to 70 cm tall, and desert needlegrass, a tuft of fine, wiry blades with long silvery "
     "awns, both dry and pale after the summer",
     "Later: Levels 13 to 18, the desert verges."),
]


def photo(name, file, title, layout, after, what, attach, used, group="nature"):
    lay, g_lay = LAYOUT[layout]
    path = (GROUND_DIR if group == "ground" else NATURE_DIR) + file
    style, g_style = (GROUND_STYLE, G_GROUND_STYLE) if layout == "ground" else (PHOTO_STYLE, G_PHOTO_STYLE)
    lead_c = f"Use the attached sheet ({attach}) for the kind and colour of the leaves, and match them. " if attach else ""
    lead_g = (f"Use the uploaded sheet ({attach}) as the reference for the kind and colour of the leaves, and match "
              f"them. ") if attach else ""
    if layout in ("tile", "ground"):
        chatgpt = f"Square 1:1 image.\n\n{lead_c}A seamless, tileable texture photograph of {what}. {lay}\n\n{style}"
        gemini = (f"Create a 1:1 square image.\n\n{lead_g}A seamless, tileable texture photograph of {what}. {g_lay}"
                  f"\n\n{g_style}")
    else:
        chatgpt = (f"Square 1:1 image.\n\n{lead_c}A cut-out reference photograph of {what}. {lay} {CUTOUT}"
                   f"\n\n{style}")
        gemini = (f"Create a 1:1 square image.\n\n{lead_g}A cut-out reference photograph of {what}. {g_lay} {G_CUTOUT}"
                  f"\n\n{g_style}")
    made = (ROOT / path).exists()
    where = in_game(name) if made else ""
    return dict(name=name, kind="photo", group=group, title=title, start=False, optional=False, file=path,
                shape="Square 1:1", gshape="1:1 square", chatgpt=chatgpt, gemini=gemini, attach=[attach] if attach else [],
                used=used, after=after, note="",
                status="used" if where else ("photo" if made else "wanted"),
                statusLabel=STATUS["used" if where else ("photo" if made else "wanted")],
                statusText=(f"`{path}` is in the game: {where}." if where else
                            f"`{path}` is in the repo, not in the game yet." if made else f"Save it as `{path}`."))


def in_game(name):
    """Where a photo is used, read from the repo: a ground tile the shaders lay (tools/textures/ground_tiles.py), or a
    sheet the tree builder cuts onto its cards and bark (tools/blender/r66_trees.py); "" if neither."""
    if (ROOT / "Assets/OneLastDrive/Resources/Ground" / (name + "_color.jpg")).exists():
        return f"a ground tile (`Resources/Ground/{name}_color.jpg`), laid by the ground and road shaders near the car"
    if f'"{name}"' in (ROOT / "tools/blender/r66_trees.py").read_text():
        return "cut onto the models' cards and bark by `tools/blender/r66_trees.py`"
    return ""


# The trees' sheets are shapes for the tree builder, not for Meshy.
NOT_MESHY = {"tree_cottonwood", "tree_dead", "tree_cedar", "bush"}


def nature_records():
    """The nature group: each view sheet followed by its photo sheets, then the corn and grasses, then the rocks."""
    sheets = {n[0]: sheet("nature", *n) for n in NATURE}
    for name, r in sheets.items():
        r["meshy"] = name not in NOT_MESHY
    photos = [photo(*p) for p in PHOTOS]
    out = []
    for n in NATURE:
        out.append(sheets[n[0]])
        out += [p for p in photos if p["after"] == n[0]]
        if n[0] == "bush":
            out += [p for p in photos if not p["after"]]
    return out


def records():
    recs = [character(c) for c in CHARACTERS]
    recs += [sheet("vehicles", *v) for v in VEHICLES]
    recs += [sheet("route66", *v) for v in PROPS]
    recs += [sheet("upgrades", *v) for v in UPGRADES]
    recs += nature_records()
    recs += [sheet("pages", *v) for v in PAGES]
    recs += [photo(n, n + ".png", t, lay, "", what, "", used, "ground") for n, t, lay, what, used in GROUND_PHOTOS]
    # Every model in the game has a sheet or is kept scripted (or is an upgrade that stays scripted).
    have = {r["name"] for r in recs} | set(PARTS_NO_SHEET) | set(GROWN_NO_SHEET)
    for kit in ("characters", "cars", "route66"):
        for p in sorted((MODELS / kit).glob("*.json")):
            if p.stem.endswith("_kit"):
                continue
            assert p.stem in have or p.stem in KEEP_SCRIPTED, f"no prompt written for {kit}/{p.stem}"
    for name in KEEP_SCRIPTED:
        assert name not in have, name
    for r in recs:
        if r["kind"] == "photo":
            continue      # its status is its image's (photo())
        kit = r["model"].split("/")[2]
        r["status"], r["statusLabel"], r["statusText"] = status(kit, r["name"])
    order = {g[0]: i for i, g in enumerate(GROUPS)}
    recs.sort(key=lambda r: order[r["group"]])   # stable: the lists' own order within a group
    for i, r in enumerate(recs, 1):
        r["num"] = i
    return recs


def scripted_upgrades():
    return sorted(p.stem for p in (MODELS / "upgrades").glob("*.json")
                  if not p.stem.endswith("_kit") and p.stem not in {u[0] for u in UPGRADES})


def primer():
    """The style primer, as written in docs/MESHY_PROMPTS.md section 2."""
    text = (ROOT / "docs" / "MESHY_PROMPTS.md").read_text()
    m = re.search(r"## 2\. Style primer.*?\n```\n(.*?)\n```", text, re.S)
    assert m, "style primer not found in docs/MESHY_PROMPTS.md"
    return m.group(1).replace("\n", " ").replace("  ", " ")


# ------------------------------------------------------------------ how to use it, per tool
def howto(t):
    app = APP[t]
    att = "attach" if t == "chatgpt" else "upload"
    steps = [
        "**Look images first** (the top group, and [look-sheet.md](look-sheet.md)): cinematic Route 66 scenes that "
        "set the realistic look. Make L1 first; every asset should match it.",
        f"Start one {app} chat per group (people, zombies, vehicles, props and upgrades). If you like, paste the style "
        "primer from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md#2-style-primer-paste-once-at-the-start-of-each-chat) first; "
        "every prompt here carries the same style rules anyway.",
        f"**People and zombies:** make the front view first ({att} nothing), then the left, right and back views in the "
        f"same chat, one per message, each time {att}ing the front view. Save them as `<name>_front.png`, "
        "`<name>_left.png`, `<name>_right.png` and `<name>_back.png` in `art/references/`.",
        f"**Everything else:** paste the prompt ({att} nothing, unless its card names a file: Cal's car {att}s L1) and save the image as `<name>_views.png` in "
        "`art/references/`. Regenerate it if a view is missing, mirrored wrongly (the left side view faces left, the "
        "right side view faces right), cropped, or has outlines, shadows, labels or a coloured background.",
    ]
    if t == "gemini":
        steps.append("If the shape comes out wrong, reply: *Make this same image in a 3:2 landscape shape* (or the "
                     "shape shown).")
    steps.append(f"**Trees, plants, crops and rocks:** the rocks, the hay bale and the trees' shapes are view sheets "
                 f"like the props. The rest are photo sheets on magenta: paste the prompt ({att} the sheet its card "
                 "names, if any), check that the background is one flat magenta with sharp edges and no sunlight on "
                 "the plant, and save it with the name shown in `art/references/nature/`. Commit them or upload them "
                 "in the chat: I cut them out and build them into the trees, bushes, corn and verges.")
    steps.append("**Ground (soil, gravel and grass):** the ground tiles are seen straight down and must repeat without a "
                 "seam: before you save one, check that it has no horizon, no sun or cast shadows, no single thing that "
                 "stands out, and edges that would meet if it were laid beside itself (regenerate it if not, or ask: "
                 "*Make the edges continue into each other so it tiles seamlessly, and keep everything else the same*). "
                 "Save each with the name shown in `art/references/ground/`. The grass tufts are photo sheets on magenta "
                 "like the grasses above.")
    steps += [
        "Cut each sheet into `<name>_front.png`, `<name>_left.png`, `<name>_right.png` and `<name>_back.png` (the web "
        "version does it) and keep them beside it in `art/references/`.",
        "In Meshy, **Image to 3D** with several images (multi-image to 3D): give it the four views, each in its slot "
        "(front, left, right, back), with the settings under *Meshy settings*. People and zombies are then rigged "
        "(**Animate** > **Rig**, Humanoid, with their height).",
        "Export GLB with the texture inside (rigged people and zombies: FBX), named after the model (`vance_stallion_gt.glb`, "
        "`june.fbx`), and commit it under `art/meshy/<kit>/` (`characters`, `cars`, `route66`, `upgrades`), not under "
        "`Assets/`, or upload it in the chat with the images you made it from. Start with one of each (Cal or June, "
        "the shambler, the Vance Stallion GT) so the whole path can be checked in the game first.",
    ]
    return steps


SHEET_FIXES = [
    ("A side view facing the wrong way", "Make the top right view face left and the bottom left view face right, "
                                         "flipping whichever of the two is wrong left to right, and keep everything "
                                         "else the same."),
    ("Views at different sizes", "Draw all four views at exactly the same scale, standing on the same level, and keep "
                                 "everything else the same."),
    ("Perspective", "Redraw the four views flat and orthographic, seen straight on with no perspective, and keep "
                    "everything else the same."),
    ("Outlines or dots", "Remove the black outlines and any halftone dots, keep the same flat colours, and keep "
                         "everything else the same."),
    ("Shadows or floor", "Remove the shadows and the floor, so each view stands on plain light grey, and keep "
                         "everything else the same."),
    ("Labels or lettering", "Remove every label, letter, number, badge and logo, leave any licence plate blank, and "
                            "keep everything else the same."),
]


def fix_note(t):
    base = ("Ask for just the change, in the same chat. If one side view faces the wrong way and the asset is the same "
            "on both sides, the cutter's *Flip* box fixes it without a new image.")
    if t == "gemini":
        base += (" Gemini is good at small edits. A small sparkle mark in a corner is Gemini's watermark: the cutter's "
                 "*Trim* leaves it out when it sits at the image's outer edge; otherwise crop it before Meshy.")
    return base


MESHY_ROWS = [
    ("Mode", "Multi-image to 3D: the four views", "Multi-image to 3D: the four views",
     "Multi-image to 3D: the four views"),
    ("AI model", "**Smart Topology** if offered, else the newest", "Same", "Same"),
    ("Target polycount", "6,000", "15,000 (I reduce it to the game's budget)", "1,500 (buildings and landmarks 3,000, pickups 500)"),
    ("Topology", "Triangle", "Triangle", "Triangle"),
    ("Pose", "**A-pose**", "Off", "Off"),
    ("Symmetry", "On (off where an outfit is one-sided: noted per character)", "Auto", "Auto"),
    ("Texture", "On, 2048, PBR off", "On, 2048, PBR off", "On, 1024, PBR off"),
    ("Then", "**Animate** > **Rig**, Humanoid, with the height", "", ""),
    ("Export", "**FBX** (Mixamo skeleton)", "**GLB**", "**GLB**"),
]


# ------------------------------------------------------------------ the sheets in Markdown
def markdown(recs, t):
    g = t == "gemini"
    key = "gemini" if g else "chatgpt"
    att = "Upload" if g else "Attach"
    other = ("[the ChatGPT sheet](prompt-sheet-3d.md)" if g else "[prompt-sheet-3d-gemini.md](prompt-sheet-3d-gemini.md)")
    title = "One Last Drive — 3D view prompts for Gemini (for Meshy)" if g else "One Last Drive — 3D view prompts (for Meshy)"
    lines = [f"# {title}", ""]
    if g:
        lines += ["The same assets and file names as " + other + ", worded for Gemini's image model: a stated job for "
                  "every uploaded image, flowing sentences, and the shape asked for in words. Every prompt describes "
                  "an asset from [MESHY_PROMPTS.md](../MESHY_PROMPTS.md) in full, for building its 3D model in Meshy "
                  "from four views. The web version has copy buttons, a ChatGPT/Gemini switch, a checklist, and a tool "
                  "that cuts a finished sheet into the four views Meshy wants.", ""]
    else:
        lines += ["Images of every asset from four sides (front, left side, right side, back), for building its 3D "
                  "model in Meshy (multi-image to 3D). People and zombies get one image per view, the front first in "
                  "an A-pose; everything else gets one image with the asset drawn four times in a 2 by 2 grid. The "
                  "designs are the ones in [MESHY_PROMPTS.md](../MESHY_PROMPTS.md), written out in full. Gemini "
                  "versions of the same prompts, with the same file names, are in " + other + ". The web version has "
                  "copy buttons, a ChatGPT/Gemini switch, a checklist, and a tool that cuts a finished sheet into the "
                  "four views Meshy wants (`python tools/prompts/build_page.py`).", ""]
    lines += ["## How to use it", ""]
    lines += [f"{i}. {s}" for i, s in enumerate(howto(t), 1)] + [""]
    lines += ["## Fixing an image", "", fix_note(t), ""]
    lines += [f"- {label}: *{gem_fix(text) if g else text}*" for label, text in SHEET_FIXES] + [""]
    lines += ["Each person and zombie has its own fixes under its steps.", ""]
    count = {gr[0]: sum(1 for r in recs if r["group"] == gr[0]) for gr in GROUPS}
    sheets = sum(1 for r in recs if r["kind"] == "sheet")
    chars = sum(1 for r in recs if r["kind"] == "character")
    lines += ["## Which assets", "",
              f"{len(recs)} images: {chars} people and zombies with four view prompts each ({count['people']} people, "
              f"{count['zombies']} zombies, {count['optional']} optional story characters), {sheets} 2 by 2 "
              f"sheets ({count['pages']} new for the nine pages, {count['vehicles']} vehicles, {count['route66']} props and buildings, "
              f"{sum(1 for r in recs if r['group'] == 'nature' and r['kind'] == 'sheet')} trees, plants and rocks, "
              f"{count['upgrades']} upgrades), and {sum(1 for r in recs if r['kind'] == 'photo')} photo sheets of "
              "leaves, bark, crops, grasses and the ground. Start with the four marked **Start here** (Cal, June, the shambler and the Vance Stallion GT, Cal's car).", "",
              "Where they stand: " + ", ".join(f"{sum(1 for r in recs if r['status'] == k)} {w}" for k, w in (
                  ("meshy", "in the game from your Meshy models"), ("parts", "built from parts after their sheets"),
                  ("grown", "grown in Blender"), ("sculpted", "sculpted in Blender"), ("scripted", "scripted stand-ins"),
                  ("used", "photos in the game"), ("photo", "images made, waiting to be built in"),
                  ("wanted", "not made yet"))) + ". Each asset says which below; "
              "the prompts of the ones in the game from Meshy describe them as delivered.", "",
              "Kept scripted, with no sheet (Meshy won't do them better): " + ", ".join(f"`{n}`" for n in KEEP_SCRIPTED)
              + ", and the upgrades " + ", ".join(f"`{n}`" for n in scripted_upgrades()) + ". Built from parts with "
              "no sheet (the towns' and farms' pieces): " + ", ".join(f"`{n}`" for n in PARTS_NO_SHEET) + ".", ""]
    lines += ["## Meshy settings", "",
              "From [MESHY_PROMPTS.md](../MESHY_PROMPTS.md#7-meshy-settings): Meshy renames options between versions, "
              "so pick the closest one if a name differs.", "",
              "| | People and zombies | Vehicles | Props, buildings, upgrades |", "| --- | --- | --- | --- |"]
    lines += [f"| {a} | {b} | {c} | {d} |" for a, b, c, d in MESHY_ROWS] + [""]
    lines += ["Check each result in Meshy's viewer before you export: wheels round and separate from the body, no "
              "holes, no fused fingers or extra limbs, the back not mirrored from the front.", ""]
    for gkey, gtitle, blurb in GROUPS:
        lines += [f"## {gtitle}", "", blurb, ""]
        for r in [r for r in recs if r["group"] == gkey]:
            lines += [f"### {r['num']}. {r['title']} · `{r['name']}`", "", f"**{r['statusLabel']}.** {r['statusText']}", ""]
            flag = "**Start here** · " if r["start"] else ("**Optional** · " if r["optional"] else "")
            if r["kind"] == "character":
                lines += [r["intro"], ""]
                if r["note"]:
                    lines += [f"Note: {r['note']}", ""]
                lines += [f"{flag}Model: `{r['model']}` · Height {r['height']:.2f} m · Meshy target "
                          f"{r['polycount']:,} triangles · Symmetry {r['symmetry']}", ""]
                lines += [f"{i}. {s}" for i, s in enumerate(r["steps"][key], 1)] + [""]
                for v in r["views"]:
                    files = ", ".join(f"`{a}`" for a in v["attach"]) or f"nothing (the prompt describes {r['him']})"
                    shape = "1:1 square" if g else "Square 1:1"
                    lines += [f"#### {v['view'].capitalize()} · `{v['file']}`", "",
                              f"{shape} · {att}: {files}", "", "```text", v[key], "```", ""]
                lines += ["#### Meshy texture prompt", "",
                          "For Meshy's texture prompt in Image to 3D, or for Retexture on the finished model:", "",
                          "```text", r["meshy"], "```", ""]
                continue
            shape = r["gshape"] if g else r["shape"]
            files = ", ".join(f"`{a}`" for a in r["attach"]) or "nothing"
            if r["kind"] == "photo":
                lines += [f"Save as `{r['file']}` · {shape} · {att}: {files} · Used for: {r['used']}", "",
                          "```text", r[key], "```", ""]
                continue
            if r.get("meshy", True):
                lines += [f"{flag}Save as `{r['file']}` · {shape} · {att}: {files} · Meshy target {r['polycount']:,} "
                          f"triangles · Model: `{r['model']}`", ""]
            else:
                lines += [f"{flag}Save as `{r['file']}` · {shape} · {att}: {files} · For the tree builder's shape, not Meshy", ""]
            if r["note"]:
                lines += [f"Note: {r['note']}", ""]
            lines += ["```text", r[key], "```", ""]
    return "\n".join(lines)


def site_data(recs):
    import look_prompts   # same folder: the look images come first on the page
    looks = look_prompts.records()
    for r in recs:
        if r["kind"] == "character":
            steps = r.pop("steps")
            r["stepsHtml"] = {t: [md_html(s) for s in steps[t]] for t in TOOLS}
            r["noteHtml"] = md_html(r["note"]) if r["note"] else ""
        if "statusText" in r:
            r["statusHtml"] = md_html(r["statusText"])
    return {
        "groups": [{"key": "look", "title": "Look images: make these first",
                    "blurb": md_html("Cinematic, realistic Route 66 scenes that set the look for everything: the "
                                     "assets below match them, and the game's lighting and comic filter are tuned "
                                     "to L1 and L11. Make L1 first.")}]
                  + [{"key": k, "title": t, "blurb": md_html(b)} for k, t, b in GROUPS],
        "assets": looks + recs,
        "howto": {t: [md_html(s) for s in howto(t)] for t in TOOLS},
        "fixNote": {t: md_html(fix_note(t)) for t in TOOLS},
        "fixes": {t: [{"label": label, "text": gem_fix(text) if t == "gemini" else text} for label, text in SHEET_FIXES]
                  for t in TOOLS},
        "primer": primer(),
        "meshy": [[md_html(c) for c in row] for row in MESHY_ROWS],
        "scripted": KEEP_SCRIPTED + scripted_upgrades(),
        "generated": datetime.date.today().isoformat(),
    }


def main():
    recs = records()
    DOCS.mkdir(parents=True, exist_ok=True)
    for t, fname in (("chatgpt", "prompt-sheet-3d.md"), ("gemini", "prompt-sheet-3d-gemini.md")):
        (DOCS / fname).write_text(markdown(recs, t) + "\n")
    views = sum(len(r["views"]) for r in recs if r["kind"] == "character")
    sheets = sum(1 for r in recs if r["kind"] == "sheet")
    print(f"{len(recs)} assets: {views} view prompts and {sheets} sheet prompts, each for ChatGPT and Gemini -> "
          f"{DOCS / 'prompt-sheet-3d.md'}, {DOCS / 'prompt-sheet-3d-gemini.md'}")
    if SITE:
        SITE.mkdir(parents=True, exist_ok=True)
        (SITE / "data.json").write_text(json.dumps(site_data(recs), ensure_ascii=False))
        print("site data written to", SITE / "data.json")


if __name__ == "__main__":
    main()
