"""Look images for One Last Drive: cinematic, realistic Route 66 scenes made first, as the reference every asset
prompt and the game's own lighting match. The game renders a realistic world and lays its comic-book filter on top;
the last prompt (the comic pass) shows that filter's target on the key art.

    python tools/prompts/look_prompts.py

Writes docs/art/look-sheet.md (ChatGPT) and docs/art/look-sheet-gemini.md. view_prompts.py imports records() so the
web page lists these first.
"""
import pathlib

ROOT = pathlib.Path(__file__).resolve().parents[2]
DOCS = ROOT / "docs" / "art"
FOLDER = "art/references/look/"

# ------------------------------------------------------------------ shared paragraphs
SETTING = ("The setting is Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane "
           "blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America "
           "(motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles). "
           "Everything is an original design: no real brand names, logos or trademarks, and no real car makes. The "
           "only words allowed are generic signs (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.")
G_SETTING = ("It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked "
             "two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside "
             "America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards "
             "and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and "
             "real car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route "
             "66 highway shield.")
RULES = ("Nothing gory: the infected look grim, but there is no blood, no open wounds and no exposed bones. June is "
         "never hurt or in a frightening close-up. No captions, subtitles, title text, speech bubbles, watermarks or "
         "borders.")
G_RULES = ("Keep it free of gore: the infected look grim, with no blood, open wounds or exposed bones. June is never "
           "hurt or shown in a frightening close-up. The image is clean, free of captions, subtitles, title text, "
           "speech bubbles, watermarks and borders.")
STYLE = ("Art style: cinematic realism, a still from a prestige post-apocalyptic road film. Photorealistic, shot on "
         "35mm film with an anamorphic lens: real proportions, real materials (sun-faded paint, rust, chrome, cracked "
         "asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and real wear, dust "
         "and dirt. Natural, motivated light with atmospheric haze and dust in the air, a rich film colour grade, "
         "deep but open shadows and subtle film grain. Grounded, serious and beautiful: never cartoonish, cute or "
         "stylised. Mood: lonely, tense and hopeful.")
G_STYLE = ("Render it in cinematic realism, as a still from a prestige post-apocalyptic road film: photorealistic, "
           "shot on 35mm film with an anamorphic lens, with real proportions, real materials (sun-faded paint, rust, "
           "chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores) and "
           "real wear, dust and dirt. Use natural, motivated light with atmospheric haze and dust in the air, a rich "
           "film colour grade, deep but open shadows and subtle film grain. Keep it grounded, serious and beautiful, "
           "never cartoonish, cute or stylised, with a lonely, tense and hopeful mood.")

# ------------------------------------------------------------------ who and what recurs (one wording everywhere)
CAL = ("Cal, the driver, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, "
       "stubble and a quiet, watchful face, in a worn brown leather jacket over a white T-shirt, dark jeans, scuffed "
       "work boots and dark leather driving gloves")
JUNE = ("June, a brave, curious ten-year-old girl with brown skin and a big puff of dark curly hair held with a yellow "
        "hair tie, in a sunflower-yellow raincoat to her knees with wooden toggle buttons, plum-purple leggings and "
        "white sneakers with a red stripe")
KITE = ("their car, the Hoshi Kite, a sun-faded burgundy compact four-door sedan in the style of a 1990s Japanese "
        "economy car (an original design), armoured by hand with a welded steel push bar, a riveted plate bolted on "
        "the hood, wire-mesh cages over the headlights, a matte grey primer front-left fender, welded mesh over the "
        "rear windows, rust round the wheel arches, and a roof rack with a red jerry can and a strapped olive tarp "
        "roll")
INFECTED = ("the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes "
            "clouded pale with a faint yellow-green glow, in torn, filthy clothes")
SAINTS = ("the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, "
          "rust-orange bandanas over their faces, goggles, spiked shoulder pads, riding choppers and driving rusted "
          "1970s sedans welded into raider cars with window cages and roof spikes")
TOWRIG = ("the Tow-Rig, the gang's war rig, a 1950s heavy tow truck in rust-brown, steel plates welded over the side "
          "windows leaving narrow slits, spikes and a light bar on the roof, tall exhaust stacks, a heavy plough-ram "
          "on the front, a crane boom with yellow and black hazard stripes and a swinging hook, and a yellow fuel tank "
          "exposed on each side")

# ------------------------------------------------------------------ the look images
# (id, name, title, landscape?, attach ids, used for, what the image shows)
LOOKS = [
    ("L1", "key_art", "Key art", [],
     "Sets the look every other image and every asset matches: realism, materials, light and grade, and the designs "
     "of the car and the two heroes.",
     f"Key art for the game. A low, wide shot from the roadside at golden hour: {KITE}, speeds toward us along a "
     "cracked two-lane Route 66 through tall late-summer Illinois cornfields, kicking up dust. Through the windscreen "
     f"we see {CAL}, both hands on the wheel, eyes on the road; and beside him {JUNE}, her face turned to the window, a "
     "red sketchbook on her lap. In the corn on both sides, dark shapes of the infected stumble toward the road, half "
     "hidden by the stalks. A faded Route 66 shield sign on a leaning post, telephone poles marching to the horizon, a "
     "grain elevator in the hazy distance, and the low sun flaring through the dust."),
    ("L2", "colour_script", "Colour script", ["L1"],
     "The light and grade for each state along the route: one lighting and grade setup per chapter in the game.",
     "A colour script for the whole journey: nine small film frames in a 3 by 3 grid, read left to right and top to "
     "bottom, separated by thin dark gutters, each a wide shot of the same burgundy car small on the road. 1: leaving "
     "Chicago at dawn, an empty overpass and smoke on the skyline. 2: Illinois cornfields in a golden afternoon. 3: a "
     "Missouri river bridge in grey rain. 4: Oklahoma plains under storm-green clouds. 5: Oklahoma at night under the "
     "Milky Way. 6: the Texas panhandle at hot, white-gold noon. 7: New Mexico turquoise and adobe at dusk. 8: Arizona "
     "desert in pink and violet at sunset. 9: the Santa Monica pier at sunrise, orange fading to ocean blue. Each "
     "frame is about light and colour, with a simple composition."),
    ("L3", "cast", "The heroes and their car", ["L1"],
     "The faces, build and costumes for Cal and June, and the car, for their view sheets and Meshy models.",
     f"A full-length portrait of the two heroes standing by their car at the side of Route 66 in late-afternoon "
     f"light, seen from the front at their own height: {CAL}, leaning against the front fender with his arms folded; "
     f"and {JUNE}, standing beside him holding her red sketchbook against her chest. Behind them, {KITE}, seen from "
     "its front three-quarter, and beyond it an empty prairie and a far-off water tower. Both faces calm and clearly "
     "visible, natural and unposed, like a production still."),
    ("L4", "springfield_battle", "Springfield: the battle", ["L1", "L3"],
     "The action look for Level 3: speed, dust, the infected and the Rust Saints in daylight.",
     f"Afternoon on the outskirts of Springfield, Illinois. {KITE[0].upper() + KITE[1:]}, smashes through a crowd of "
     f"{INFECTED} in the forecourt of a dead truck stop, bodies tumbling aside off the push bar, dust and debris in "
     f"the air. Close behind, {SAINTS}: a raider car and two choppers chase it, the riders leaning low. A tall MOTEL "
     "sign and a roadblock of tyres and barrels in the background. A dynamic low angle from just ahead of the car, "
     "with a touch of motion blur on the wheels and the road."),
    ("L5", "the_tow_rig", "The Tow-Rig", ["L1"],
     "The boss: its scale, menace and weak points (the side fuel tanks and the rear winch).",
     f"On an empty two-lane highway under a dust-hazed sky, {TOWRIG}, roars up right behind the small burgundy car, "
     "its crane hook swinging toward it. A very low angle from the road surface between the two vehicles, the war rig "
     "towering over the frame, its yellow side tanks and the winch drum on its back clearly visible, grit and sparks "
     "kicking off the plough-ram."),
    ("L6", "mother_road_garage", "Mother Road Garage", ["L1", "L3"],
     "The safe stop: repairs, upgrades and the salvage lot, warm light against blue dusk.",
     "A safe stop at dusk: a small-town brick garage with a hand-painted GARAGE sign and one flickering neon tube, its "
     "roll-up door open and warm work lights inside. The burgundy car sits on jack stands with its hood up; Cal works "
     "under it with a trouble light, and June sits on a crate nearby, sketching. Scrap piles, stacked tyres, tool "
     "chests, and outside a small salvage lot with an abandoned seafoam-mint 1950s convertible and a lifted olive "
     "pickup. A deep blue dusk sky over the prairie."),
    ("L7", "under_the_stars", "Under the stars", ["L1", "L3"],
     "The leisure drive at night in Level 8: the stars, the open convertible, the quiet between the two of them.",
     "Night in western Oklahoma: an original seafoam-mint 1950s convertible with chrome trim and tail fins, top down, "
     "parked at a scenic overlook pull-out. June stands on the passenger seat pointing up at the Milky Way; Cal leans "
     "on the front fender, looking up with her. A sky full of stars over the dark plains, the faint lights of a far "
     "town, a wooden overlook sign, a soft glow from the dashboard, the headlights off. Calm and wondrous, no danger "
     "in sight."),
    ("L8", "the_infected", "The infected", ["L1"],
     "The four infected types, their scale and how they read against a scene.",
     f"Overcast dusk on a deserted Route 66 main street, among abandoned cars and storefronts with blank signs: "
     f"{INFECTED}. Four of them walk toward us, spread across the road: a shambler (an ordinary man in a torn "
     "off-white shirt and trousers, slack-jawed); a runner (a wiry young man in a torn tank top and running shorts, "
     "breaking into a sprint); a bloater (a heavy-set man whose belly and back are grotesquely swollen and drum-tight, "
     "dotted with glowing lime-green blisters); and a brute (a 2.6-metre giant with massive shoulders, in faded "
     "blue-grey work overalls over a torn shirt). Grim and menacing, like a serious zombie film, but not gory."),
    ("L9", "rust_saints_camp", "The Rust Saints", ["L1"],
     "The gang: their people, colours, vehicles and the crossed-wrenches mark.",
     f"Late afternoon at a junkyard camp under a rusting water tower: {SAINTS}. Welded raider cars and choppers parked "
     "in a ring, oil-drum fires, blank rust-orange pennants on poles, a dozen gang members in the scene (one in the "
     "foreground with a mohawk and goggles pushed up, a bandana over his face, a spiked pad on his left shoulder), and "
     f"in the middle of it all {TOWRIG}."),
    ("L10", "roadside_route66", "Roadside Route 66", ["L1"],
     "The environment kit: buildings, signs, props, the road and the land, for the props' view sheets and the game's "
     "terrain, road and lighting.",
     "An environment study with no people: an abandoned roadside strip in Illinois at golden hour. A 1950s chrome "
     "diner with red and stainless bands, a one-storey motel with a long canopy and a tall vertical neon sign, a small "
     "gas station with two vintage pumps under a flat canopy, a fibreglass roadside giant of a smiling mechanic "
     "holding a huge wrench, a water tower and a grain elevator behind, telephone poles, a few dead cars and drifts of "
     "dry weeds, and the cracked two-lane road with faded yellow lines running into the distance."),
    ("L11", "key_art_comic", "Comic pass (the game's filter)", ["L1"],
     "The target for the game's comic filter: the same realistic scene, printed as a comic illustration.",
     None),
]
COMIC = ("Redraw the attached key art (L1) as a printed comic-book illustration, keeping the exact composition, "
         "people, car, light and colours: clean, confident black ink outlines; fine pen hatching and cross-hatching in "
         "the shadows; Ben-Day halftone dot screens in the sky and the mid-tones; rich, saturated colour with the warm "
         "sunset palette; a slight colour-plate misregistration and a paper texture, like a detailed graphic-novel "
         "splash page. Keep the realism underneath: the proportions, materials and detail stay true. No speech "
         "bubbles, captions or text.")
G_COMIC = ("Redraw the key art I've uploaded as a printed comic-book illustration, keeping the exact composition, "
           "people, car, light and colours. Give it clean, confident black ink outlines, fine pen hatching and "
           "cross-hatching in the shadows, Ben-Day halftone dot screens in the sky and the mid-tones, rich, saturated "
           "colour in the warm sunset palette, a slight colour-plate misregistration and a paper texture, like a "
           "detailed graphic-novel splash page. Keep the realism underneath, so the proportions, materials and detail "
           "stay true, and leave it free of speech bubbles, captions and text.")
START = {"L1", "L3", "L10"}


def file_of(lid):
    for i, name, *_ in LOOKS:
        if i == lid:
            return f"{i}_{name}.png"
    raise KeyError(lid)


def anchor(attach, gemini):
    if not attach:
        return ""
    files = [file_of(a) for a in attach]
    if gemini:
        jobs = {"L1": "the key art, for the look: its realism, materials, light, colour grade and the designs of the "
                      "car and the two heroes",
                "L3": "the heroes and their car, for Cal's and June's faces, build and clothes"}
        return ("Use the images I've uploaded: " + "; and ".join(jobs[a] for a in attach) + ". Match them closely.\n\n"
                if len(attach) > 1 else "Use the image I've uploaded, " + jobs[attach[0]] + ". Match it closely.\n\n")
    named = " and ".join(f"{a} ({f})" for a, f in zip(attach, files))
    return (f"Use the attached {named} as the reference and match it closely: the same realism, materials, light and "
            "colour grade, and the same designs for the car and the two heroes.\n\n")


def records():
    recs = []
    for lid, name, title, attach, used, body in LOOKS:
        if body is None:
            chatgpt = "Landscape 3:2 image.\n\n" + COMIC
            gemini = "Create a 16:9 landscape image.\n\n" + G_COMIC
        else:
            chatgpt = (f"Landscape 3:2 image.\n\n{anchor(attach, False)}{body}\n\n{SETTING}\n\n{RULES}\n\n{STYLE}")
            gbody = body.replace("attached", "uploaded").replace("%", " percent")
            gemini = (f"Create a 16:9 landscape image.\n\n{anchor(attach, True)}{gbody}\n\n{G_SETTING}\n\n{G_RULES}"
                      f"\n\n{G_STYLE}")
        recs.append(dict(name=f"look_{lid.lower()}", kind="look", group="look", num=lid, title=title,
                         file=f"{lid}_{name}.png", shape="Landscape 3:2", gshape="16:9 landscape",
                         attach=[file_of(a) for a in attach], used=used, start=lid in START, optional=False,
                         chatgpt=chatgpt, gemini=gemini))
    return recs


HOW = [
    "Make **L1** first, in a new chat, attaching nothing. Regenerate it until it is the game you want to see: it "
    "sets the look for everything after it.",
    "Stay in that chat for the rest and attach what each one lists (L1, and L3 for the scenes with Cal and June).",
    "Save each image with the file name shown, in `" + FOLDER + "` (or upload them in the chat).",
    "When you're happy with them, I point every asset prompt at them (L1 for the look, L3 for the heroes, L8 for the "
    "infected, L9 for the Rust Saints, L10 for the props) and tune the game's realistic lighting and comic filter "
    "to match L1 and L11.",
]


def markdown(t):
    g = t == "gemini"
    key = "gemini" if g else "chatgpt"
    att = "Upload" if g else "Attach"
    title = "One Last Drive — look images for Gemini" if g else "One Last Drive — look images"
    other = "[look-sheet.md](look-sheet.md) (ChatGPT)" if g else "[look-sheet-gemini.md](look-sheet-gemini.md)"
    lines = [f"# {title}", "",
             "Cinematic, realistic Route 66 scenes, made first. They are the reference for every asset prompt "
             "(the view sheets in [prompt-sheet-3d.md](prompt-sheet-3d.md)) and for the game's own lighting: the game "
             "renders a realistic world and lays its comic-book filter on top. The last one (L11) shows that filter's "
             f"target on the key art. The same prompts for the other tool are in {other}.", "",
             "## How to use it", ""]
    lines += [f"{i}. {s}" for i, s in enumerate(HOW, 1)] + [""]
    if g:
        lines += ["If the shape comes out wrong, reply: *Make this same image in a 16:9 landscape shape.*", ""]
    lines += ["Regenerate an image when words other than the allowed signs appear, when a car looks like a real make, "
              "or when anything is gory.", ""]
    for r in records():
        flag = "**Start here** · " if r["start"] else ""
        files = ", ".join(f"`{a}`" for a in r["attach"]) or "nothing"
        shape = r["gshape"] if g else r["shape"]
        lines += [f"### {r['num']} · {r['title']}", "",
                  f"{flag}Save as `{r['file']}` · {shape} · {att}: {files}  ",
                  f"Used for: {r['used']}", "", "```text", r[key], "```", ""]
    return "\n".join(lines)


def main():
    DOCS.mkdir(parents=True, exist_ok=True)
    for t, fname in (("chatgpt", "look-sheet.md"), ("gemini", "look-sheet-gemini.md")):
        (DOCS / fname).write_text(markdown(t) + "\n")
    print(f"{len(LOOKS)} look images, each for ChatGPT and Gemini -> {DOCS / 'look-sheet.md'}, "
          f"{DOCS / 'look-sheet-gemini.md'}")


if __name__ == "__main__":
    main()
