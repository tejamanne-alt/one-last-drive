"""Cal's car, the Vance Stallion GT, part for part and detail for detail: the one description every prompt that shows
it uses.

Image models fill any gap with a guess, so the car drifts between images (a rack or cargo on the roof or not, a
cage on each lamp or one over the grille, straps on the hood or not, the car longer or shorter) unless every prompt names
the same parts, the same number of each, in the same places, down to the rivets, rust and buckles. The design is the
car in the key art (L1_key_art.png), with its grilles corrected; every prompt that shows the car attaches that image
and, once it exists, the car's four-view sheet (vance_stallion_gt_views.png), and lists the details below.
look_prompts.py and view_prompts.py both build their wording from here, docs/MESHY_PROMPTS.md quotes it, and
tools/blender/cars.py builds the stand-in model to the same list.
"""

BODY = ("an original American fastback muscle coupe of about 1970, from a fictional make: two long doors, a long flat "
        "hood, a fastback roof sloping in one smooth line down to a short rear deck, a long triangular rear side window "
        "behind each door, and a gentle crease along the top of each front fender")

SIZE = ("It is about 4.9 m long including its bull bar, 1.9 m wide (2.1 m across the mirrors) and 1.35 m tall to its "
        "roof, on a 2.8 m wheelbase. Seen side-on, the distance between the wheel "
        "centres is four tyre-heights, there is about one and a third tyre-heights of car ahead of the front wheel's "
        "centre and about one and a half behind the rear wheel's centre, and the roof is two tyre-heights above the "
        "road: a long, low car, never stretched and never stubby")

PAINT = ("Deep cherry-red paint, sun-faded to a matte, chalky finish on the roof, hood and tops of the fenders and "
         "deeper red down the sides, covered in fine scratches and small chips showing grey primer. Rust: a ragged band "
         "of orange-brown rust along the bottom of both doors and the sills, rust flaking round the edges of all four "
         "wheel arches, and rust spots on the lower front corners behind the bumper. A thin film of road dust over "
         "everything, heavier low down. No stripes, decals, badges, emblems or lettering anywhere")

# Cal's armour is all dull dark-grey steel with an orange-brown rust bloom, showing weld beads, bolt heads and scrapes.
PARTS = [
    "a black steel tube bull bar, scuffed to bare metal on its edges: two upright tubes at the outer corners of the "
    "grille, rising from under the bumper (where they bend back to bolt to the chassis) to just above the grille, joined "
    "across the top of the grille by one straight tube, and from the top of each upright a short tube curving back "
    "along the top of the fender",
    "four round headlights in one row across the full width of the grille, all four behind one welded steel guard of "
    "small square mesh that covers the whole grille",
    "a chrome front bumper, pitted and slightly dented, with a blank, sun-bleached licence plate in its middle; under it, "
    "a rusty lower panel with one small amber parking lamp at each end",
    "on the hood, one raised scoop near the back of the hood with one wide rectangular opening at its front, and two "
    "flat steel straps running along the hood's two side edges from the windscreen to the nose, each with round rivet "
    "heads a hand's width apart",
    "six window grilles, each a square grid of flat dark steel bars (squares about 10 cm, a bar crossing every face "
    "behind it) welded at every crossing and set in a frame of flat steel strip with round rivet heads every hand's "
    "width all round, fitted inside its window frame a hand's width in front of the closed glass: one over the "
    "windscreen (the same square grid, never slats or louvres), one over each door window (its front edge slanted along "
    "the windscreen pillar), one over each long triangular rear side window, and one over the fastback rear window",
    "on each door, a chrome pull handle near its rear edge with a small round chrome key lock below it, and a chrome "
    "side mirror with a rounded rectangular head on a short stalk at the front corner, below the window",
    "a bare roof: smooth sun-faded red paint with nothing on it, no roof rack, rails, bars, luggage or cans. "
    "Everything Cal carries is stowed in the closed trunk, out of sight",
    "at the back, a small ducktail lip on the deck, a wide red tail light on each side in a recessed black panel, a "
    "pitted chrome rear bumper with a blank, sun-bleached licence plate, and two chrome exhaust tips under it",
    "four plain dark-grey steel wheels, each with a small domed chrome centre cap and five wheel nuts, on wide black "
    "tyres, worn and dusty",
]
NOT = ("no roof rack and nothing on the roof, no cans, bags or luggage anywhere outside the car, no spikes, no extra lights, no spare tyre, no "
       "extra plates, panels or side armour, no stripes, no badges and no writing")


def parts_text():
    """The parts as one run of clauses: '1) ...; 2) ...'."""
    return "; ".join(f"{i}) {p}" for i, p in enumerate(PARTS, 1))


DESCRIPTION = (f"{BODY}. {SIZE}. {PAINT}. Cal has armoured it by hand, all in dull dark-grey steel with an "
               f"orange-brown rust bloom, showing weld beads, bolt heads and scrapes. Its parts, exactly: {parts_text()}. "
               f"Nothing else is on it: {NOT}")


# Cal's tent, duffel bag and two yellow diesel cans ride in the trunk. The prompts don't name them, because an image
# model tends to draw whatever a prompt names.
# The roof from each side: bare in every view and every shot, because image models like to add a rack and cargo.
VIEWS = {
    "front": "the bare red roof above the windscreen grille, with no rack, bags or cans on it",
    "back": "the bare red roof above the rear-window grille, with no rack, bags or cans on it",
    "left": "the bare red roof running in one smooth line from the windscreen to the tail, with no rack, bags or cans "
            "on it",
    "right": "the bare red roof running in one smooth line from the windscreen to the tail, with no rack, bags or cans "
             "on it",
}
SEEN = ("From every side the roof is bare: no rack, bags or cans, because everything Cal carries is in the trunk")


# Every look image that shows the car carries this rule.
def same(attached, gemini=False):
    if gemini:
        ref = ("copying it from the uploaded references detail for detail, down to every rivet, rust patch, scratch, "
               "dent, strap and buckle") if attached else "built exactly to this description"
        return (f"Keep the car the same as in every other image, {ref}, with the same length and proportions: "
                f"{SIZE}. {PAINT}. Its parts, with the same number of each in the same place: {parts_text()}. Add "
                f"nothing and leave nothing out: {NOT}. {SEEN}. Nothing about it is redesigned.")
    ref = ("copied from the attached references detail for detail, down to every rivet, rust patch, scratch, dent, "
           "strap and buckle") if attached else "built exactly to this description"
    return (f"The car is the same in every image, {ref}, with the same length and proportions: {SIZE}. {PAINT}. Its "
            f"parts, with the same number of each in the same place: {parts_text()}. Nothing is added and nothing is "
            f"left out: {NOT}. {SEEN}. Nothing about it is redesigned.")


# The parts people check first, for the fix line.
CHECK = ("its length and proportions, one bull bar, four headlights in a row behind one mesh guard, one scoop and two "
         "riveted straps along the hood's edges, six square-grid window grilles in riveted frames with glass behind "
         "them, one chrome mirror and one handle on each door, a bare roof with no rack, bags or cans (they are in "
         "the trunk), the steel "
         "wheels with chrome centre caps, and the same rust along the door bottoms and wheel arches")
FIX = (f"Make the car match the attached references detail for detail: {CHECK}, plain red paint with no stripes, and "
       f"nothing else added; keep everything else the same.")

# For a car sheet whose roof load moved between the views: keep the front view, fix the other three to match it.
SHEET_FIX = ("Remove the roof rack and everything on it in all four views, leaving the car's roof bare: smooth "
             "sun-faded red paint with the same chalky fade and scratches as the rest of the car, with no rack, rails, "
             "bags or cans (they ride in the trunk now, out of sight). Keep everything else exactly the same. The "
             "windscreen grille is a square grid of crossing bars in every view, never slats.")
