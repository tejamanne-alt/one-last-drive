"""Cal's car, the Vance Stallion GT, part for part: the one description every prompt that shows it uses.

Image models fill any gap with a guess, so the car drifts between images (one can or three, a cage on each lamp or one
over the grille, straps on the hood or not) unless every prompt names the same parts, the same number of each, in the
same places. look_prompts.py and view_prompts.py both build their wording from PARTS, and docs/MESHY_PROMPTS.md quotes
it; tools/blender/cars.py builds the stand-in model to the same list.
"""

BODY = ("an original late-1960s American muscle coupe from a fictional make: two doors, a long flat hood, a fastback "
        "roof sweeping down to a short rear deck, and a sculpted crease along each flank from the front wheel to the "
        "tail. Plain sun-faded cherry-red paint all over, chipped and dusty, with rust along the bottoms of the doors "
        "and round the wheel arches; no stripes, decals, badges, emblems or lettering anywhere")

# (part, with its count and place). Cal's armour is all dull dark-grey welded steel showing weld beads and bolt heads.
PARTS = [
    "one black steel tube push bar bolted in front of the front bumper: two upright tubes joined by one curved top tube, "
    "with one straight crossbar halfway down",
    "one chrome front bumper with a blank, sun-bleached licence plate",
    "a split black grille with four round headlights, two on each side, all four behind one welded steel grid guard "
    "that covers the whole grille",
    "on the hood, one raised scoop in the middle with two openings at its front, and two riveted steel straps running "
    "from the front of the hood to the windscreen, one on each side of the scoop",
    "six window grilles of solid, opaque flat steel bars welded in a square grid, each fitted inside its window frame "
    "a hand's width in front of the closed glass: one over the windscreen (the biggest squares, so the driver can see "
    "out), one over each door window, one over each small rear quarter window, and one over the fastback rear window",
    "two chrome side mirrors, one on each door",
    "one black steel tube roof rack, a low rectangular rail on four feet over the middle of the roof",
    "on the rack, exactly two yellow steel diesel jerry cans (the standard flat, rectangular kind with three handles "
    "across the top and a spout cap at one corner), standing upright side by side across the rack with their broad "
    "faces to the front, each held by one brown strap over its top; nothing else on the roof",
    "at the back, a small ducktail spoiler on the deck, wide red tail lights in a recessed black panel, one chrome rear "
    "bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it",
    "four wide black tyres on plain five-spoke steel wheels, the rear tyres wider than the front",
]
NOT = ("no spikes, no extra lights, no spare tyre, no extra plates, panels or side armour, no third can, no tarp, no "
       "stripes, no badges and no writing")


def parts_text():
    """The parts as one run of clauses: '1) ...; 2) ...'."""
    return "; ".join(f"{i}) {p}" for i, p in enumerate(PARTS, 1))


DESCRIPTION = (f"{BODY}. Cal has armoured it by hand, all in dull dark-grey welded steel showing weld beads, bolt heads "
               f"and scrapes. Its parts, exactly: {parts_text()}. Nothing else is on it: {NOT}")

# Every look image that shows the car carries this rule.
def same(attached, gemini=False):
    if gemini:
        ref = "matching the uploaded references and this list" if attached else "matching this list"
        return (f"Keep the car the same as in every other image, part for part, {ref} exactly, with the same number "
                f"of each in the same place: {parts_text()}. Add nothing and leave nothing out: {NOT}.")
    ref = "matching the attached references and this list" if attached else "matching this list"
    return (f"The car is the same in every image, part for part, {ref} exactly, with the same number of each in the "
            f"same place: {parts_text()}. Nothing is added and nothing is left out: {NOT}.")


# The parts people check first, for the fix line.
CHECK = ("one push bar, four round headlights behind one guard over the whole grille, one scoop and two riveted straps "
         "on the hood, six window grilles with glass behind them, two side mirrors, one roof rack, and exactly two "
         "yellow diesel cans standing upright side by side on it, each under one brown strap")
FIX = (f"Make the car match the attached references part for part: {CHECK}, plain red paint with no stripes, and "
       f"nothing else added; keep everything else the same.")
