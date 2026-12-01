"""Look images for One Last Drive: cinematic, realistic Route 66 scenes made first, as the reference every asset
prompt and the game's own lighting match. The game renders a realistic world and lays its comic-book filter on top;
the last prompt (the comic pass) shows that filter's target on the key art.

    python tools/prompts/look_prompts.py

Writes docs/art/look-sheet.md (ChatGPT) and docs/art/look-sheet-gemini.md. view_prompts.py imports records() so the
web page lists these first.

Every prompt is written like a shot breakdown, because image models fill any gap with a guess: the shot (camera
place, height, lens, framing), the blocking (who is where, facing which way, inside or outside the car), the light
(with a real exposure: nights are dark), and the hard rules that went wrong before (June riding on the hood, people
facing backwards, a bright night, real-make badges, doubled parts).
"""
import pathlib

import stallion

ROOT = pathlib.Path(__file__).resolve().parents[2]
DOCS = ROOT / "docs" / "art"
FOLDER = "art/references/look/"

# ------------------------------------------------------------------ shared paragraphs
SETTING = ("Setting: Route 66 eight months after a zombie outbreak, from Illinois to California: cracked two-lane "
           "blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside America "
           "(motels, diners, gas stations, neon signs, water towers, grain elevators, billboards and telephone poles). "
           "Everything is an original design, with no real brand names, logos, trademarks or car makes. The only words "
           "allowed are generic signs (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 highway shield.")
G_SETTING = ("It is set on Route 66 eight months after a zombie outbreak, from Illinois to California: cracked "
             "two-lane blacktop, abandoned small towns, dead cars, overgrown verges, and faded mid-century roadside "
             "America, with its motels, diners, gas stations, neon signs, water towers, grain elevators, billboards "
             "and telephone poles. Everything is an original design, free of real brand names, logos, trademarks and "
             "car makes; the only words on signs are generic ones (MOTEL, DINER, EAT, GAS, GARAGE) and the Route 66 "
             "highway shield.")
RULES = ("Rules: a serious, grounded tone with nothing gory and no injuries shown. The infected look ill and "
         "unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is "
         "struck or knocked down. June is always safe, never in a frightening close-up. Faces are original and do not resemble any real actor or famous person. Every person, "
         "vehicle and part appears exactly once: no doubled figures, limbs, crane booms or wheels. No captions, "
         "subtitles, title text, speech bubbles, watermarks or borders.")
G_RULES = ("Keep the tone serious and grounded, with nothing gory and no injuries shown: the infected look ill and "
           "unsettling, and their clothes are stained only with dirt, grease and dust in browns and greys. Nobody is "
           "struck or knocked down. June is always safe and never shown in a frightening close-up. Every face is original, unlike any real actor or famous person. Every person, "
           "vehicle and part appears exactly once, with no doubled figures, limbs, crane booms or wheels. The image "
           "is clean, free of captions, subtitles, title text, speech bubbles, watermarks and borders.")
IN_CAR = ("Inside a moving car everyone sits in a seat facing forward with a seatbelt on; the driver's seat is on the "
          "car's left (American left-hand drive). Nobody rides on the hood, roof or bumpers or hangs outside the car.")
GRILLE = ("Three layers, front to back: the grille, the glass, the people. The window grilles are solid, opaque "
          "dark steel and sit in front of the people inside: every bar runs unbroken across the whole window, "
          "straight across Cal's and June's faces and bodies, partly hiding them, so we see them only in the square "
          "gaps between the bars. The bars are never cut away, faded, blurred or see-through around the people, and "
          "nobody's face is in front of the grille. A hand's width behind the bars is real window glass, closed and "
          "intact: the windscreen and every side window are clear glass that reads as glass, with a faint "
          "reflection of the sky sliding across it, a soft glint along its top edge, a thin film of "
          "road dust round its edges, a small stone chip, and the two wiper blades resting at its base. The "
          "reflections are faint and the glass is clean in the middle, so Cal and June are clearly visible through "
          "it, sharp and in focus. There is never an empty hole where the glass should be.")
G_GRILLE = ("Build the windows in three layers, front to back: the grille, the glass, the people. Make the window "
            "grilles solid, opaque dark steel that sits in front of the people inside: every bar runs unbroken across "
            "the whole window, straight across Cal's and June's faces and bodies and partly hiding them, so we see "
            "them only in the square gaps between the bars; the bars are never cut away, faded, blurred or "
            "see-through around the people, and nobody's face is in front of the grille. A hand's width behind the "
            "bars, put real window glass, closed and intact: the windscreen and every side window are clear glass "
            "that reads as glass, with a faint reflection of the sky sliding across it, a soft glint "
            "along its top edge, a thin film of road dust round its edges, a small stone chip, and the two wiper "
            "blades resting at its base. Keep the reflections faint and the middle of the glass clean, so Cal and "
            "June are clearly visible through it, sharp and in focus, and never leave an empty hole where the glass "
            "should be.")
G_IN_CAR = ("Inside a moving car, everyone sits in a seat facing forward with a seatbelt on, the driver's seat on the "
            "car's left as in America, and nobody rides on the hood, roof or bumpers or hangs outside the car.")
# The quality bar is a cinematic cutscene in a AAA story-driven game, described rather than named: naming a studio or
# its games pulls the images toward its copyrighted characters.
STYLE = ("Look: a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still. Photorealistic, "
         "naturalistic rendering with soft global illumination and a real camera exposure. Believable people with "
         "grounded, subtle expressions, as if performance-captured. Real materials with real wear: sun-faded paint, "
         "rust, chrome, cracked asphalt, dry grass, weathered wood and brick, worn leather and denim, skin with pores. "
         "Environmental storytelling in the details: abandoned belongings, faded notices, weeds reclaiming the road. "
         "Shot on a 35mm anamorphic lens with shallow depth of field, gentle film grain and a restrained, natural "
         "colour grade. Intimate and serious: the quiet human moments matter as much as the danger. Never "
         "cartoonish, cute, glossy or stylised.")
G_STYLE = ("Make it look like a cinematic cutscene from a AAA story-driven game, indistinguishable from a film still: "
           "photorealistic, naturalistic rendering with soft global illumination and a real camera exposure; "
           "believable people with grounded, subtle expressions, as if performance-captured; real materials with real "
           "wear, from sun-faded paint, rust and chrome to cracked asphalt, dry grass, weathered wood and brick, worn "
           "leather and denim and skin with pores; and environmental storytelling in the details, such as abandoned "
           "belongings, faded notices and weeds reclaiming the road. Shoot it on a 35mm anamorphic lens with shallow "
           "depth of field, gentle film grain and a restrained, natural colour grade. Keep it intimate and serious, "
           "where the quiet human moments matter as much as the danger, and never cartoonish, cute, glossy or "
           "stylised.")

# ------------------------------------------------------------------ who and what recurs (one wording everywhere)
CAL = ("Cal, a lean, wiry man of 41 with tan skin, short dark hair swept back and grey at the temples, stubble and a "
       "quiet, watchful, weathered face of his own (an original face), in a worn brown leather jacket over a white "
       "T-shirt, dark jeans, scuffed work boots and dark leather driving gloves")
JUNE = ("June, a ten-year-old girl, tall for her age with an older child's face (not a little child), brown skin and a "
        "big puff of dark curly hair held with a yellow hair tie, in a sunflower-yellow raincoat to her knees with "
        "wooden toggle buttons, plum-purple leggings and white sneakers with a red stripe")
# The car itself comes from stallion.py, the one parts list every prompt shares; the scenes that show it list the
# parts under Must, so the lead only names it.
CAR = (f"their car, the Vance Stallion GT: {stallion.BODY}. Cal has armoured it by hand in dull dark-grey welded steel, "
       f"with exactly the parts listed under Must")
INFECTED = ("the infected, people the virus has turned, with sallow, mottled grey-green skin, sunken cheeks and eyes "
            "clouded pale with a faint yellow-green glow, in torn, grimy clothes")
SAINTS = ("the Rust Saints, a road gang in leather vests with a rust-orange back patch of two crossed white wrenches, "
          "rust-orange bandanas over their faces, goggles and spiked shoulder pads, riding choppers and driving rusted "
          "1970s sedans welded into raider cars with window cages and roof spikes")
TOWRIG = ("the Tow-Rig, the gang's war rig: a 1950s heavy tow truck in rust-brown with steel plates welded over the "
          "side windows leaving narrow slits, spikes and a light bar on the roof, two tall exhaust stacks, a heavy "
          "plough-ram on the front, exactly one crane boom with yellow and black hazard stripes and a hook on a steel "
          "cable, one yellow fuel tank exposed on each side, and a big winch drum on its back")
CONVERTIBLE = ("an original sky-blue late-1940s convertible, top down, with no badges: a long rounded body with the "
               "front fenders flowing into the doors, a tall chrome grille of fine vertical bars, a chrome spear down "
               "each side, fender skirts over the rear wheels, whitewall tyres and ivory leather bench seats")


# ------------------------------------------------------------------ the look images
# id, file stem, title, attach ids, used for, lead, shot, blocking, light, must (extra hard rules), in_car
LOOKS = [
    dict(id="L1", stem="key_art", title="Key art", attach=[], in_car=True, car=True,
         used="Sets the look every other image and every asset matches: realism, materials, light and grade, and the "
              "designs of the car and the two heroes.",
         lead=f"Key art for the game: the two heroes driving Route 66 through Illinois, the danger closing in. The car "
              f"is {CAR}.",
         shot="A tracking shot beside the moving car: the camera low at the side of the road, level with the car's "
              "door handles and about four metres from its right (passenger) side, on a 40mm anamorphic lens. The car "
              "is seen side-on in the middle of the frame, travelling from left to right, the whole car in the frame "
              "from its bull bar to its rear bumper with a little road showing at each end; the road and the cornfields "
              "run behind it.",
         blocking=f"Both heroes are inside the car, in the two front seats, seen behind the solid bars of the welded "
                  f"grille over the passenger door window and through its closed glass, a bar crossing each face. Nearest us in the passenger seat is {JUNE}: her red sketchbook closed on her lap, she "
                  f"turns to look out of the window at the cornfield, wary but steady. Beyond her at the wheel, on the "
                  f"far side of the car, is {CAL}: both hands on the wheel, he glances across at her. Behind the car, "
                  f"in the corn on both sides of the road, a dozen of {INFECTED} push out between the stalks toward "
                  f"the road, the nearest some fifteen metres away; none of them touches the car.",
         light="Golden hour. The low sun is behind the camera and to its left, so warm light falls across the side of "
               "the car and June's face; long shadows of the corn stripe the road; dust thrown up by the rear wheels "
               "glows in the light. A faded Route 66 shield on a leaning post and a line of telephone poles stand "
               "behind, a grain elevator on the hazy horizon.",
         must="June stays inside the car. The infected are lit, solid people with visible skin and clothes, not black "
              "silhouettes."),
    dict(id="L2", stem="colour_script", title="Colour script", attach=["L1", "CAR"], in_car=False,
         used="The light and grade for each state along the route: one lighting and grade setup per chapter in the "
              "game.",
         lead="A colour script for the whole journey: nine small film frames in a 3 by 3 grid, read left to right and "
              "top to bottom, separated by thin dark gutters.",
         shot="Every frame is a wide, simple shot of the same plain red muscle car, with no stripes and a bare "
              "roof, small on the road, from a different place "
              "on the route, composed for light and colour.",
         blocking="1: leaving Chicago at dawn, an empty overpass and smoke on the skyline. 2: Illinois cornfields in a "
                  "golden afternoon. 3: a Missouri river bridge in grey rain. 4: Oklahoma plains under storm-green "
                  "clouds. 5: Oklahoma at night under the Milky Way. 6: the Texas panhandle at hot, white-gold noon. "
                  "7: New Mexico turquoise and adobe at dusk. 8: the Arizona desert in pink and violet at sunset. 9: "
                  "the Santa Monica pier at sunrise, orange fading to ocean blue.",
         light="Each frame has the real exposure of its time of day: the rain frame grey and soft, the night frame dark "
               "with the land almost black under the stars, the noon frame bleached and hard.",
         must="No words or numbers in the gutters or frames."),
    dict(id="L3", stem="cast", title="The heroes and their car", attach=["L1", "CAR"], in_car=False, car=True,
         used="The faces, build and costumes for Cal and June, and the car, for their view sheets and Meshy models.",
         lead=f"A portrait of the two heroes with their car, parked on the cracked shoulder of Route 66 in open "
              f"prairie. The car is {CAR}.",
         shot="A medium-wide shot at eye level from about six metres in front of the car, on a 50mm lens. The car "
              "faces us, turned slightly to the right of the picture, the whole car in the frame; both people are seen "
              "full-length.",
         blocking=f"On the left of the picture, {CAL} leans back against the front fender, arms folded, looking off to "
                  f"the side. On the right of the picture, beside the front bumper, stands {JUNE}, holding her red "
                  f"sketchbook against her chest, her head about level with his chest, looking up at him. Natural and "
                  f"unposed, like a production still; both faces calm and clearly visible.",
         light="Late afternoon: the low sun to the right of the picture gives a warm key light on their faces and the "
               "car, with soft fill from the sky; a far-off water tower and a lone fence line in the haze behind.",
         must="Nothing written on the car, no badge on the grille."),
    dict(id="L4", stem="springfield_battle", title="Springfield: the battle", attach=["L1", "L3", "CAR"], in_car=True, car=True,
         used="The action look for Level 3: speed, dust, the infected and the Rust Saints in daylight.",
         lead="Afternoon on the outskirts of Springfield, Illinois, a high-speed escape: the heroes' red muscle car "
              "swerves across the forecourt of a dead truck stop in a sweeping arc of dust, slipping past a scattered "
              "group of the infected, with the Rust Saints following through the haze.",
         shot="A low, wide shot from the ground at the edge of the forecourt, about ten metres ahead of the car and to "
              "its right, on a 24mm lens. The car sweeps toward the camera and slightly to the left of the picture, "
              "mid-turn, its nose and passenger side toward us, its rear wheels throwing a fan of dust and gravel.",
         blocking=f"Inside the car, both belted in and facing forward, seen behind the solid bars of the windscreen grille and through the clear windscreen glass, a bar crossing each "
                  f"face: Cal at the "
                  f"wheel on the right of the picture (the car's left side), focused, both hands on the wheel; June in "
                  f"the passenger seat on the left of the picture, holding the grab handle, wide-eyed but steady. On "
                  f"the left of the picture, five of {INFECTED} stand scattered among the old fuel pumps, each one at "
                  f"least five metres from the car, turning to watch it pass. Further back, half-hidden in the dust, "
                  f"{SAINTS}: one raider car and two choppers follow the car's trail, riders leaning low.",
         light="Hazy afternoon sun high and to the left; dust and grit everywhere; a touch of motion blur on the "
               "wheels and the background. A tall MOTEL sign and a roadblock of tyres and barrels behind.",
         must="A near miss: clear ground between the car and every one of the infected, all of them on their feet. "
              "Exactly one raider car and two choppers.",
         blocked="Make it a near miss: the car passes the infected with clear ground between them, all of them on "
                 "their feet and nobody touched, and keep everything else the same."),
    dict(id="L5", stem="the_tow_rig", title="The Tow-Rig", attach=["L1", "L3", "CAR"], in_car=True, car=True,
         used="The boss: its scale, menace and weak points (the side fuel tanks and the rear winch).",
         lead=f"A pursuit on an empty highway: the gang's war rig closes in behind the heroes. It is {TOWRIG}.",
         shot="A very low shot from the road surface about twenty metres ahead of both vehicles, looking back down "
              "the road toward them, on a 35mm lens. Both vehicles drive straight toward the camera.",
         blocking="The red muscle car is in the foreground, a little left of centre, coming at us nose-first. Inside, "
                  "both belted in and facing forward toward us, seen behind the solid bars of the windscreen grille and through the clear windscreen glass, a bar crossing each "
                  "face: Cal at the wheel on the "
                  "right of the picture (the car's left side), eyes on his mirror; June in the passenger seat on the "
                  "left of the picture, holding her seatbelt with both hands. Behind the car and to the right of the "
                  "picture, the Tow-Rig fills the upper half of the frame, also nose-first toward us, about three car "
                  "lengths back, its one crane boom raised with the hook hanging from its cable.",
         light="Late afternoon in a dust storm: the sun a pale disc behind the vehicles, backlighting the dust; sparks "
               "where the plough-ram scrapes the road; the war rig's yellow side tanks catch the low sun.",
         must="Both vehicles and both people face the camera. The Tow-Rig has exactly one crane boom.",
         blocked="Put more road between the two vehicles, with the hook hanging still from the boom, and keep "
                 "everything else the same."),
    dict(id="L6", stem="mother_road_garage", title="Mother Road Garage", attach=["L1", "L3", "CAR"], in_car=False, car=True,
         used="The safe stop: repairs, upgrades and the salvage lot, warm light against blue dusk.",
         lead="A safe stop at dusk: a small-town brick garage with a big painted GARAGE sign and one flickering neon "
              "tube, its roll-up door open on warm work lights.",
         shot="A wide shot at standing height from the edge of the road, about twelve metres from the garage, on a "
              "28mm lens, the open door on the left of the picture and the empty prairie on the right.",
         blocking="The red muscle car sits on jack stands on the apron in front of the open door, nose toward the right "
                  "of the picture, hood up. Cal stands at the front of it, bent over the engine with a trouble light "
                  "in one gloved hand. June sits on an upturned crate by a stack of tyres on the left of the picture, "
                  f"drawing in her sketchbook. To the right, a small salvage lot: {CONVERTIBLE}, abandoned, and a "
                  "lifted olive pickup of no real make.",
         light="Blue dusk: the sky deep blue, the land dark; the only warm light is the tungsten work lights inside the "
               "garage and the trouble light on Cal's face and the engine; the neon tube glows pink-white; real dusk "
               "exposure, so the yard outside the light is dim.",
         must="No badge on any car's grille."),
    dict(id="L7", stem="under_the_stars", title="Under the stars", attach=["L1", "L3"], in_car=False,
         used="The leisure drive at night in Level 8: the stars, the open convertible, the quiet between the two of "
              "them.",
         lead=f"Night at a scenic overlook pull-out in western Oklahoma: Cal and June have stopped to look at the "
              f"stars. Their car tonight is {CONVERTIBLE}.",
         shot="A wide shot from knee height about eight metres off the car's right side, on a 24mm lens, the car "
              "side-on in the lower third of the frame and the sky filling the rest.",
         blocking="The car is parked, nose to the right of the picture. June kneels on the passenger seat, facing the "
                  "open land, one arm raised, pointing at a constellation. Cal sits on the trunk lid behind her, "
                  "leaning back on his hands, looking up where she points. Both faces in profile.",
         light="A moonless night with a real night exposure, like a photograph taken at night: the land is almost "
               "black, and the car is a dark shape picked out only by a faint cool sheen of starlight on its chrome. "
               "The only warm light is the dim glow of the dashboard on their faces. The headlights, tail lights and "
               "every other light are off. The Milky Way arcs across the sky and is the brightest thing in the frame; "
               "a faint orange glow of a distant town lies on the horizon.",
         must="It is dark: no daylight, no blue-hour brightness, no light on the ground except starlight. A plain "
              "wooden overlook sign with no words."),
    dict(id="L8", stem="the_infected", title="The infected", attach=["L1"], in_car=False,
         used="The four infected types, their scale and how they read against a scene.",
         lead=f"The four kinds of {INFECTED}, on a deserted Route 66 main street.",
         shot="A wide shot at chest height from the middle of the road, on a 35mm lens, looking down the street between "
              "abandoned cars and boarded storefronts.",
         blocking="Four infected walk toward the camera, spread across the road, each seen full-length: on the left, a "
                  "shambler (an ordinary man in a torn off-white shirt and trousers, slack-jawed, dragging one foot); "
                  "next, a runner (a wiry young man in a torn tank top and running shorts, breaking into a sprint); "
                  "next, a bloater (a heavy-set man whose belly and back are hugely swollen and tight, with faint lime-green "
                  "patches glowing under the skin); and on the right, a brute (a 2.6-metre giant with massive "
                  "shoulders, in faded blue-grey work overalls over a torn shirt), a head taller than a doorway.",
         light="Overcast dusk: flat, cold, low-contrast light under a heavy grey sky; real dusk exposure; the faint "
               "yellow-green glow of their eyes reads in the gloom.",
         must="Eerie and unsettling, like a serious zombie drama, with nothing gory.",
         blocked="Make them eerie rather than frightening, ill-looking people with clean, unhurt skin, and keep "
                 "everything else the same."),
    dict(id="L9", stem="rust_saints_camp", title="The Rust Saints", attach=["L1"], in_car=False,
         used="The gang: their people, colours, vehicles and the crossed-wrenches mark.",
         lead=f"The camp of {SAINTS}, in a junkyard under a rusting water tower.",
         shot="A wide shot at standing height from the edge of the camp, on a 28mm lens, the water tower on the right "
              "and the road on the far right.",
         blocking=f"In the middle of the camp stands {TOWRIG}, parked. Around it, welded raider cars and choppers in a "
                  "ring, oil-drum fires and blank rust-orange pennants on poles. A dozen gang members stand about; "
                  "the nearest, in the foreground, has a mohawk and goggles pushed up, a bandana over his face and a "
                  "spiked pad on his left shoulder, a big wrench in his hand.",
         light="Late afternoon: a low sun through dust haze behind the water tower, warm rim light on the people and "
               "the metal, the fires glowing orange.",
         must="The heroes' red muscle car is not in this scene. The Tow-Rig has exactly one crane boom."),
    dict(id="L10", stem="roadside_route66", title="Roadside Route 66", attach=["L1"], in_car=False,
         used="The environment kit: buildings, signs, props, the road and the land, for the props' view sheets and the "
              "game's terrain, road and lighting.",
         lead="An environment study with no people: an abandoned roadside strip on Route 66 in Illinois.",
         shot="A wide shot at standing height from the road's edge, on a 28mm lens, the road running away to the "
              "horizon on the right of the picture.",
         blocking="Along the road, left to right: a fibreglass roadside giant of a smiling mechanic holding a huge "
                  "wrench, in the foreground; a one-storey motel with a long canopy and a tall vertical MOTEL sign; a "
                  "small gas station with two vintage pumps under a flat canopy and a GAS sign; a 1950s chrome diner "
                  "with red and stainless bands and a DINER sign. Behind: cornfields, a water tower and a grain "
                  "elevator. Dead cars of no real make along the verges, drifts of dry weeds, telephone poles, and the "
                  "cracked two-lane road with faded yellow lines.",
         light="Golden hour: the low sun on the right, haze and dust in the air, long shadows across the road.",
         must="No people and no infected."),
    dict(id="L11", stem="key_art_comic", title="Comic pass (the game's filter)", attach=["L1"], in_car=False,
         used="The target for the game's comic filter: the same realistic scene, printed as a comic illustration.",
         lead=None, shot=None, blocking=None, light=None, must=None),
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

# ------------------------------------------------------------------ the colour script's frames in their new light
# docs/NINE_LEVELS.md, "Three frames change their light": the trip's two days can't put every frame in its painted
# light, so frames 6, 7 and 8 take the light the road gives them, and frame 2's sun is lower than painted. The owner
# chose to repaint them (1 Dec 2026: "Repaint frames"), keeping the script's times: the painted frame attached, only
# the light changed. The game's page is then matched to the repaint.
# id, frame, file stem, title, page, light (what the hour does), must
REPAINTS = [
    dict(id="R2", frame=2, stem="morning", title="Frame 2 in early morning (page 2)", page=2,
         light="early morning in late September in Illinois, a few minutes after sunrise (06:45). The sun is just above "
               "the horizon behind the camera, low, so warm golden light rakes across the frame: the corn's tassels and "
               "top leaves glow gold while the stalks below them fall into soft brown shade, long shadows of the "
               "telephone poles and the car stretch across the road, and the car's side facing us is lit warm gold. "
               "The sky is a pale, hazy blue-grey with a few thin clouds, cream-white low down by the horizon. A faint "
               "ground mist lies in the low places past the corn, the trees and the water tower are soft in the "
               "morning haze, the diner's sign is unlit, and dew darkens the verge grass.",
         must="The sun is lower than in the painting and the light warmer and more raking; the sky is paler and hazier."),
    dict(id="R6", frame=6, stem="last_light", title="Frame 6 in the last blue light (page 5)", page=5,
         light="the last blue light, fifteen minutes after sunset (19:20). The sun has gone below the horizon on the "
               "left: an ember-orange afterglow lies low along the horizon there, going up through pale gold to a deep "
               "blue overhead. There is no direct sunlight: the land is lit only by the sky, cool, dim and soft, the "
               "dry grass grey-gold, the shadows faint and blue. The station's single bare bulb has just flickered on "
               "under the canopy, a small warm pool of light on the pumps. The windmill is a black silhouette against "
               "the afterglow, the far mesas a dark blue band. The car's headlights are on, two warm beams on the road "
               "ahead of it. The first stars show faintly high up.",
         must="It is dusk, darker than the painting: no sunlit surfaces anywhere, the only warm lights the afterglow, "
              "the bulb and the headlights."),
    dict(id="R7", frame=7, stem="first_light", title="Frame 7 at first light (page 7)", page=7,
         light="first light at dawn, just before sunrise (06:45). The sun is about to rise behind the mountains, so the "
               "Sandia Mountains stand as a dark blue-violet silhouette with a thin bright gold rim along their crest, "
               "their faces in shadow. The sky is a pink and gold dawn, the pink much as painted, deep blue going "
               "violet high up. The adobe walls glow a soft pink from the sky, not lit by the sun, and the shade in the "
               "street is still cool blue. The street lamps are off and the windows dark. The car's headlights are on, "
               "its dark red paint catching the pink. A little cool haze lies over the town in the distance.",
         must="The light comes from behind the mountains (the east), not from the camera's side: the mountains are "
              "backlit and dark, not lit by a setting sun."),
    dict(id="R8", frame=8, stem="late_morning", title="Frame 8 in late-morning glare (page 8)", page=8,
         light="late morning in the Sonoran desert (11:15), hot and clear. The sun is high, out of the frame at the "
               "upper left, in front of the camera, so the car and the saguaro are partly backlit: bright rims of light "
               "along the car's roof and the saguaro's ribs, their sides toward us in soft shade, and short, hard "
               "shadows falling toward the camera. The sky is a deep, clear desert blue overhead, paling to a hazy "
               "white-blue at the horizon, with a few small white clouds. The red rock cliffs are lit hard and bright, "
               "orange-red, with deep shadow in their gullies. Heat shimmer rises over the road and the far desert. "
               "The scrub is dark olive, the dirt between it pale and dusty.",
         must="It is the middle of the day: no sunset colours anywhere, no pink or purple in the sky."),
]
REPAINT = ("{open} from the game's colour script at a different time of day. Keep "
           "everything in it exactly as it is: the composition, the camera and framing, the car (its shape, its dark "
           "red paint and rust, the rack and cans on its roof, its place on the road and its way of travel), the road, "
           "the buildings, plants, poles and mountains, every shape where it is. Change only the light, the sky and "
           "what the hour does to them: {light} {must} Keep the painting's own finish, the same painterly, cinematic "
           "realism as the other eight frames of the colour script, so it sits among them, and its 3:2 landscape "
           "shape. No text other than the signs already in it, and no captions, borders or watermarks.")


CAR_SHEET = "vance_stallion_gt_views.png"   # Cal's car from four sides, made from L1 on the Vehicles list


def file_of(lid):
    if lid == "CAR":
        return CAR_SHEET
    for look in LOOKS:
        if look["id"] == lid:
            return f"{lid}_{look['stem']}.png"
    raise KeyError(lid)


JOBS = {"L1": ("the key art (L1)", "for the look: its realism, materials, light and colour grade, and the designs of "
                                   "the car and the two heroes"),
        "L3": ("the heroes and their car (L3)", "for Cal's and June's faces, build and clothes"),
        "CAR": ("Cal's car from four sides (its view sheet)", "the master reference for the car: every part and small "
                                                              "detail of it, from every side, so it is exactly the same "
                                                              "car")}
LABEL = {"CAR": "car sheet"}


def anchor(attach, gemini):
    if not attach:
        return ""
    if gemini:
        parts = [f"{JOBS[a][0]}, {JOBS[a][1]}" for a in attach]
        return ("Use the " + ("images" if len(attach) > 1 else "image") + " I've uploaded: " + "; and ".join(parts)
                + ". Match " + ("them" if len(attach) > 1 else "it") + " closely, but follow this shot and blocking "
                "exactly." + (" Copy the car exactly from the car sheet, detail for detail and from every side; "
                              "wherever the key art shows the car differently (a roof rack or cans), the car sheet is "
                              "right." if "CAR" in attach else "") + "\n\n")
    names = [f"{LABEL.get(a, a)} ({file_of(a)})" for a in attach]
    named = names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]
    it = "them" if len(attach) > 1 else "it"
    car = (" Copy the car exactly from the car sheet, detail for detail and from every side; wherever L1 shows the car "
           "differently (a roof rack or cans), the car sheet is right." if "CAR" in attach else "")
    return (f"Use the attached {named} as the reference and match {it} closely (the realism, materials, light and colour "
            f"grade, and the designs of the car and the two heroes), but follow this shot and blocking exactly.{car}\n\n")


def gem(text):
    return text.replace("attached", "uploaded").replace("%", " percent")


def compose(look, gemini):
    head = "Create a 16:9 landscape image.\n\n" if gemini else "Landscape 3:2 image.\n\n"
    if look["lead"] is None:
        return head + (G_COMIC if gemini else COMIC)
    g = gem if gemini else (lambda s: s)
    parts = [anchor(look["attach"], gemini) + g(look["lead"]),
             ("The shot: " if gemini else "Shot: ") + g(look["shot"]),
             ("Who is where: " if gemini else "Blocking: ") + g(look["blocking"]),
             ("The light: " if gemini else "Light: ") + g(look["light"])]
    hard = [look["must"]] if look["must"] else []
    if look["in_car"]:
        hard[:0] = [G_IN_CAR, G_GRILLE] if gemini else [IN_CAR, GRILLE]
    if look.get("car"):
        hard.append(stallion.same(bool(look["attach"]), gemini))
    if hard:
        parts.append(("Keep to these: " if gemini else "Must: ") + " ".join(hard))
    parts += [G_SETTING if gemini else SETTING, G_RULES if gemini else RULES, G_STYLE if gemini else STYLE]
    return head + "\n\n".join(parts)


def repaint_file(r):
    return f"frame{r['frame']}_{r['stem']}.png"


def compose_repaint(r, gemini):
    opening = ("Repaint the frame I've uploaded" if gemini
               else f"Repaint the attached frame (frame{r['frame']}_painted.png)")
    text = REPAINT.format(open=opening, light=r["light"], must=r["must"])
    return gem(text) if gemini else text


def records():
    recs = []
    for look in LOOKS:
        lid = look["id"]
        recs.append(dict(name=f"look_{lid.lower()}", kind="look", group="look", num=lid, title=look["title"],
                         file=file_of(lid), shape="Landscape 3:2", gshape="16:9 landscape",
                         attach=[file_of(a) for a in look["attach"]], used=look["used"], start=lid in START,
                         optional=False, chatgpt=compose(look, False), gemini=compose(look, True),
                         blocked=look.get("blocked", ""), grille=FIX["grille"] if look["in_car"] else "", glass=FIX["glass"] if look["in_car"] else "",
                         carfix=FIX["car"] if look.get("car") else "", luggage=LUGGAGE if lid == "L1" else ""))
    for r in REPAINTS:
        recs.append(dict(name=f"look_{r['id'].lower()}", kind="look", group="look", num=r["id"], title=r["title"],
                         file=repaint_file(r), shape="Landscape 3:2", gshape="3:2 landscape",
                         attach=[f"frames/frame{r['frame']}_painted.png"],
                         used=f"Page {r['page']}'s target frame in the light the trip gives it (docs/NINE_LEVELS.md, \"Three "
                              f"frames change their light\"); the game's page {r['page']} is matched to it.",
                         start=False, optional=False, chatgpt=compose_repaint(r, False), gemini=compose_repaint(r, True),
                         blocked="", grille="", glass="", carfix="", luggage=""))
    return recs


HOW = [
    "Make **L1** first, in a new chat, attaching nothing. Regenerate it until it is the game you want to see: it "
    "sets the look for everything after it.",
    "Then make **Cal's car sheet** before anything else: the Vance Stallion GT card on the Vehicles list, attaching "
    "L1. It draws the car from all four sides with every detail of L1's car, and every later image with the car "
    "attaches it (`" + "vance_stallion_gt_views.png" + "`), so the car stays the same down to the rivets, rust and "
    "buckles.",
    "Stay in that chat for the rest and attach what each one lists (L1, L3 for the scenes with Cal and June, and the "
    "car sheet for the scenes with the car).",
    "Check each image against its *Blocking* and *Must* lines before keeping it: who is inside the car, which way "
    "everyone faces, the grille bars solid across their faces with glass behind them, the car's parts the same as "
    "in L1 and L3 (a bare roof: no rack, bags or cans), no badges, nights dark. Ask for just the fix in the same chat if one is off.",
    "If ChatGPT says an image may break its rules on violence, send the same prompt once more (the check runs on "
    "the finished picture, so a retry often passes). If it is blocked again, send the near-miss fix below, or make "
    "that one in Gemini.",
    "Save each image with the file name shown, in `" + FOLDER + "` (or upload them in the chat).",
    "The repaints (**R2, R6, R7, R8**) each attach their painted frame from `" + FOLDER + "frames/` and change only "
    "the light. Make each in a new chat. If the car, a building or the framing moves, ask for just the light again, "
    "keeping everything else the same.",
    "When you're happy with them, I point every asset prompt at them (L1 for the look, L3 for the heroes, L8 for the "
    "infected, L9 for the Rust Saints, L10 for the props) and tune the game's realistic lighting and comic filter "
    "to match L1 and L11.",
]
# Adding the luggage to a key art made before the car carried any: send in the same chat with L1 attached.
LUGGAGE = ("Make the car exactly the car in the attached car sheet (vance_stallion_gt_views.png), detail for detail, "
           "and keep everything else exactly the same, including the grilles, the people and the scene: take the roof "
           "rack and everything on it off, leaving the roof bare, smooth sun-faded red paint; and match the sheet's "
           "bull bar framing the grille with two uprights between the headlights of each pair, the low scoop with two "
           "openings, the two riveted straps set in from the hood's edges, the scallop on the rear quarter, the side "
           "marker lamps, the black steel wheels with chrome centre caps, and the rust and scratches.")

FIXES = [
    ("A car part different", stallion.FIX),
    ("Glass missing behind the grille", "Put clear, closed windscreen glass back a hand's width behind the grille, "
                                        "with a faint reflection of the sky, a soft glint along its top edge and a "
                                        "thin film of dust round its edges, keeping Cal and June clearly visible "
                                        "through it, and keep everything else the same."),
    ("Grille see-through around the people", "Make the window grilles solid, opaque steel bars running unbroken "
                                             "across the whole window in front of Cal and June, crossing their faces "
                                             "and bodies, so we see them only in the gaps between the bars, and keep "
                                             "everything else the same."),
    ("Blocked for violence", "Make it a near miss: the car passes the infected with clear ground between them, all of "
                             "them on their feet and nobody touched, and keep everything else the same."),
    ("Someone outside the car", "Put June back inside the car, in the front passenger seat with her seatbelt on, "
                                "facing forward, and keep everything else the same."),
    ("Facing the wrong way", "Turn the car and the people in it to face forward, as described in the shot, and keep "
                             "everything else the same."),
    ("A badge on the car", "Remove the badge from the grille and every emblem on the car, leaving a plain grille, and "
                           "keep everything else the same."),
    ("A night that is too bright", "Make it a real moonless night: the land almost black, light only from the stars "
                                   "and the dashboard, every car light off, and keep everything else the same."),
    ("A face like a real actor", "Give him an original face, unlike any real actor, and keep everything else the "
                                 "same."),
    ("Something doubled", "Keep exactly one of it (one crane boom, one of each person), and keep everything else the "
                          "same."),
]


FIX = {"car": FIXES[0][1], "glass": FIXES[1][1], "grille": FIXES[2][1]}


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
             "target on the key art. Each prompt is a shot breakdown (shot, blocking, light, hard rules), so the image "
             f"model has nothing to guess. The same prompts for the other tool are in {other}.", "",
             "## How to use it", ""]
    lines += [f"{i}. {s}" for i, s in enumerate(HOW, 1)] + [""]
    if g:
        lines += ["If the shape comes out wrong, reply: *Make this same image in a 16:9 landscape shape.*", ""]
    lines += ["## Fixing an image", "", "Ask for just the change, in the same chat:", ""]
    lines += [f"- {label}: *{text}*" for label, text in FIXES] + [""]
    for r in records():
        flag = "**Start here** · " if r["start"] else ""
        files = ", ".join(f"`{a}`" for a in r["attach"]) or "nothing"
        shape = r["gshape"] if g else r["shape"]
        lines += [f"### {r['num']} · {r['title']}", "",
                  f"{flag}Save as `{r['file']}` · {shape} · {att}: {files}  ",
                  f"Used for: {r['used']}", ""]
        if r["luggage"]:
            lines += [f"Car not exactly like the car sheet? Send with this image and the car sheet attached: "
                      f"*{r['luggage']}*", ""]
        if r["blocked"]:
            lines += [f"If it is blocked twice, send: *{r['blocked']}*", ""]
        lines += ["```text", r[key], "```", ""]
    return "\n".join(lines)


def main():
    DOCS.mkdir(parents=True, exist_ok=True)
    for t, fname in (("chatgpt", "look-sheet.md"), ("gemini", "look-sheet-gemini.md")):
        (DOCS / fname).write_text(markdown(t) + "\n")
    print(f"{len(LOOKS)} look images and {len(REPAINTS)} frame repaints, each for ChatGPT and Gemini -> {DOCS / 'look-sheet.md'}, "
          f"{DOCS / 'look-sheet-gemini.md'}")


if __name__ == "__main__":
    main()
