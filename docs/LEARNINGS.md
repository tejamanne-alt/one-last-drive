# Learnings: every mistake, its cause, its fix, and the rule it taught

Read this before changing anything. Each entry is something that went wrong, or had to be fixed, reverted or redone, in building One Last Drive. Every entry gives:
- **What** happened, as it was seen, with the commit;
- **Why** it happened;
- **The fix**, naming the files or types;
- **The rule** to follow from now on;
- **Covers**, when the fix reached only some cars, characters or pages: what it reached and what it didn't, so it can be carried to the rest.

Add a new entry whenever something has to be fixed, reverted or redone, in the same commit as the fix. The rules at the top are the ones broken most often or at the highest cost. The sources are the commits of 27 Nov to 15 Dec 2026 and the Unity checks written up in the docs.

How the game is put together: [ARCHITECTURE.md](ARCHITECTURE.md), [SIDE_ON.md](SIDE_ON.md), [PAGES.md](PAGES.md).

## The rules that matter most

1. **Nothing is done until it has been seen in Unity, and the phone has the last word.** The working session has no Unity. Sim tests, compile checks, Blender renders and the cloud preview are stand-ins: they prove "it builds" and "the mock looks right", never "the game looks right". The checker session runs Unity in the cloud; the owner's phone recordings are the final test. Every commit says what was not run in Unity (A1, A4, F1, G2).
2. **A fix for one car or one page is a fix for all of them.** The owner, 2 Dec 2026, of the wheel arches: "Not just for this car, analyze each and every car and fix them." Rebuild every vehicle the import touches and run every page's tests, with every car. When a fix reaches only some, say which in a *Covers:* line (B5, B8, B9, D4, E4).
3. **Cameras and views follow the car as drawn.** The car is drawn between the last two 60 Hz simulation steps. A camera that stands on the latest step moves in whole steps and shakes the car across the screen. Anything that tips the car as a whole tips its wheels with it (C2, C3, C8).
4. **Nothing may block the view of the road or the car:** not the car itself from a low camera, not corn or grass, not a shot's foreground, not dust, not a barricade, a hill or another car in front of a shot. Every authored shot on every page is tested for it (C4, C6, C7, C10, G11).
5. **Find the cause before you write the fix, and call a guess a guess.** A fix built on a wrong reading stays in the code and misleads the next person (A7, G5).
6. **Check every page against its colour-script frame and the look art, in the game's own frames.** The preview's tone was wrong at night, and pages were built on the wrong land, in the wrong haze, facing the wrong way (A4, E4, E5, E10).
7. **When the style changes, rebuild everything made the old way, and find what an old feature was doing before you turn it off.** Lollipop trees and toy upgrades outlived the move to realistic models; turning off the ink outline took away the dark insides it drew (B13, G6).
8. **Settings live in code and are enforced on every editor load and before every build.** `ProjectSettings/` isn't in git, so a one-time setup lets whichever machine builds decide (A8).
9. **Diagnostic code never runs in the game.** DIAG hooks run only in a look capture (A6).

## A. Process and verification

**A1. Most of the work was never seen in Unity by the session that wrote it (27 Nov to 11 Dec).**
- *What:* almost every commit ends "Not run in Unity". What did run was the sim tests, the compile check against Unity's reference libraries, the shader compiles and Blender renders. One commit claimed 49 tests passing where 48 did (corrected in c3a4008). New zombie sounds were rendered and measured, but "no one has listened to them yet" (316b75c).
- *Why:* the working environment has no Unity. Unity runs only in the separate checker session, on the `diag-grass-capture` branch (a Linux player at Medium, in Docker), and on the owner's iPhone.
- *Fix:* every commit says what was and wasn't run and asks the checker for the exact frames to take; its findings come back as "From the Unity check of ..." commits.
- *Rule:* rule 1. Take counts from the tool's own output, never from memory. Name what is still to be seen in Unity and on the phone.

**A2. The shader checks passed shaders that Unity rejected (903a58e, bac5a2a).**
- *What:* the Metal build failed with "unrecognized identifier 'SHADOW_COORDS'" in `ComicToon`, which the offline check had passed. Later `tools/shadercheck` failed every shader that uses `ComicLight.cginc`.
- *Why:* the offline check treated Unity's shadow macros as always defined, while Unity leaves them out of the shadow-caster and outline passes. Then `tools/shadercheck` dropped the game's own include files.
- *Fix:* those passes get neutral stand-ins; the check follows Unity's rules per pass and reproduced the old failure. `tools/shadercheck` was retired: CI runs `tools/shaders/check_unity_shaders.py` and `check_ground.sh`, which compile each shader with its includes.
- *Rule:* a check is trusted only once it has caught the failure it exists for. Plant one whenever the check changes.

**A3. The CI check failed on every run, unnoticed (bac5a2a).**
- *What:* "Simulation and compile check" had failed on every GitHub run, with 585 errors and no UnityEngine found at all.
- *Why:* Unity's reference libraries unzip with no read permission. The cloud session runs as root, so it never showed; GitHub's runner user was refused every file.
- *Fix:* `fetch_unity_refs.sh` makes them readable.
- *Rule:* look at CI after every push. A check that only passes as root hasn't passed.

**A4. The cloud preview set the night's tone wrong (c20fcf9, b057b8d).**
- *What:* tuned to the cloud preview, the game's night came out twice too bright (16 of 24 look-test measures off), and the day flat (7 of 36 off).
- *Why:* the preview draws no headlights and lights the moonlit land a third as bright as the game.
- *Fix:* the light and the film were tried in the game itself, in two rounds, and set to the nearest (`Palette.cs`): night 8 of 24 off, day 1 of 36.
- *Rule:* rule 6. The preview is for shapes and colours; tone is measured in the game's own frames ([RENDERING.md](RENDERING.md)).

**A5. The look capture hung, or drew at the wrong size, in batch mode (0b64e09, 8c27bce).**
- *What:* the first Unity run of `LookCapture` hung an hour before its first shot. Later the end-of-page panel stills came out at 640x480, or without the panel.
- *Why:* in a batch-mode editor `WaitForEndOfFrame` never resumes and `OnGUI` never runs, and the batch player's screen is 640x480.
- *Fix:* the capture renders the camera into its own picture and waits one frame; the panel is drawn into that picture at the capture's size (`ComicGui.Canvas`), in a run with a screen under Xvfb. In batch mode the log says so and keeps the frame alone.
- *Rule:* in a capture, never wait for the end of a frame or read the screen; anything drawn in `OnGUI` needs a run with a screen.

**A6. Diagnostic hooks ran in the game after a merge (7a52f4b, 2b019a5).**
- *What:* after the checker's branch was merged into `art`, some DIAG hooks ran in the game itself: a load timer's log, a log line on every PHOTO press, a scenery report at each level load. The checker flagged most of them; the scenery report was missed.
- *Why:* the hooks were written for the checker's branch and came over in a merge of 72 commits.
- *Fix:* each runs only in a look capture (`LookCapture.Active`, read once); `-diagLook` is read once, not on every palette fetch; an unused stub is gone.
- *Rule:* rule 9. After merging the checker's branch, search for every DIAG mark and make sure it sits behind `LookCapture.Active`.

**A7. A guess was committed as the cause (eef3d45, be32212; 1f6d224).**
- *What:* the tow rig's fire drew as hard squares on the iPhone. eef3d45 blamed Metal for reading the particles' corner data in the wrong order and changed it. The squares stayed.
- *Why:* the real cause (be32212) was that repainting a wreck gave its smoke and fire particles the car-body material (G5). The Linux test never had a wreck, so it never showed there.
- *Fix:* be32212 fixed the cause and took the wrong claim out of eef3d45's comment; its change stays as harmless. 1f6d224 (G4) is still marked as "the likely cause", not confirmed on a phone.
- *Rule:* rule 5. Reproduce the fault where it shows before fixing it. Write "likely" when it is a guess, and correct the comment when the guess proves wrong.

**A8. Settings applied once per checkout lost to whatever the building machine had (3cbfb50, ae54036, a30e5fa).**
- *What:* the bundle identifier and signing could be overridden by a Build Profile, an Xcode project built with Append, or an unticked box. The game opened in portrait on a phone with its rotation lock on (owner, 29 Nov 2026: "The game should always open in landscape mode when when phone orientation is locked in portrait mode.").
- *Why:* `ProjectSetup` applied these once per checkout, and `ProjectSettings.asset` isn't in git, so the machine that built the app decided.
- *Fix:* `ProjectSetup.EnsureEnforced` re-applies the identity and landscape-only on every editor load and before every build; `XcodeProject` writes the identifier, signing and orientations into every iOS build's Xcode project and Info.plist; `GameBoot` holds landscape at boot.
- *Rule:* rule 8.

## B. Cars and models

**B1. Models lit as if their detail were painted on (4eb2728, 14c75f1).**
- *What:* chrome, rust, rubber and paint all shone alike; brick, siding and shingles read as flat boxes under a low sun. The owner, 29 Nov 2026: "I have provided you model right? make use of them for great texture." and "The grass, soil, and buildings are not good. Their textures are very bad."
- *Why:* the Meshy import kept only each model's colour map and dropped the relief (normal) map and the shine (roughness and metal) map every model carries. The part-built buildings had a colour atlas and no relief map at all.
- *Fix:* `meshy_import` saves `<name>_normal.jpg` and `<name>_surface.jpg`, and `ComicToon` lights by them. `tools/blender/derived_normal.py` makes a relief map from each part-built building's colour map on every rebuild.
- *Rule:* when importing a model, use every map it brings.
- *Covers:* every Meshy building, prop, car and character (62 maps) and the twelve part-built buildings. Not the two wrecks that came with a colour map only, and not the stores' blank stucco side walls, which stay flat until they are remodelled.

**B2. Vehicles at the wrong size (3e66e3b; a55f2fb, 1ba8cf4).**
- *What:* the Titan 18 came out smaller than the RV. Meshy built the van and the taxi stubby.
- *Why:* each was scaled by eye, not to a real counterpart.
- *Fix:* each Meshy vehicle is scaled to its real counterpart's length (Titan 8.6 m, RV 7.4 m, and so on), and its catalog size matches the model so collisions agree. The stubby wrecks are fitted to a real height or width.
- *Rule:* give every model a real-world size from a real counterpart, and keep the catalog in step with the model.
- *Covers:* every Meshy vehicle except the tow rig, kept at 8.5 m: at 8.0 m the boss fight's tuning no longer held.

**B3. Cal and June disappeared inside the Coronet's seats (eb04bbf).**
- *What:* in Level 8's open Coronet, Cal and June didn't show at all.
- *Why:* the seats' hip points were at 0.57 m, but the Meshy cushions are 0.76 m up, so they sank into the seats and the seat backs and folded top hid them.
- *Fix:* the hip points sit on the cushions at 0.85 m. A probe of every car's seat against what is under and over it found the Coronet the only one wrong.
- *Rule:* when one car's seat is wrong, probe every car's.

**B4. Modelled wheels replaced Meshy's and were reverted the same day (fdc5e18, 4a5ea96).**
- *What:* Meshy fuses each tyre into the body, so the cut-out wheels were ragged, with bits of arch spinning with them. fdc5e18 put modelled wheels on every car. The owner, 2 Dec 2026: "the alloy wheels aren't a realistic match; match them with the images we have for the respective cars ... make them as clear and realistic as possible."
- *Why:* Meshy had built every rim from the car's reference sheet, and generic rims lost that. The tyre's radius had also been measured by eye, 5 to 14% small, which left a ring of the old tyre showing.
- *Fix:* `wheels.py` deleted. Meshy's own wheels are cut out whole at the tyre's measured size (`true_tyre`) and made round (`true_round`); the Stratos's brake calipers are split off to steer.
- *Rule:* keep what the reference sheets gave and clean it up; don't swap in generic parts. Measure sizes off the model, never by eye.

**B5. Wheel arches showed sky, the cabin, sawteeth and black flaps (53cee18, 4bdb173, 1ec31d5, 7f9792c, d63932a, 6555744, 9980c2b, a11e743; 2 and 3 Dec).**
- *What:* round after round of Unity checks: a yellow-and-black sawtooth on the Stratos's arch tops; black flaps under the Ridgeback, raider, tow rig, Titan and trailer; sky through the Stratos's rear arch; June's yellow top seen through gaps round the Kestrel's arch; black thorns on the Coronet's skirts; black slabs beside the Thoroughbred's rear quarters; the cabin seen past the back of the tyre.
- *Why:* cutting the wheel out takes some of the arch's lip with it and leaves the arch open. Each fix to the dark liner that closes it (`meshy_import.well()`) followed one car's shape and broke another's.
- *Fix:* the lip rule on every car (a face at the tyre's edge that isn't dark rubber stays with the body); a liner that reaches out only as far as the body does at each angle, sealed to the body, never below the floor, kept inside the paint and inside its neighbours'; each end of the well walled off. All 12 Meshy vehicles were rebuilt each round, with leaks counted by rays cast from low round each wheel.
- *Rule:* rule 2. Render every car's arches from low, before and after; count the leaks; draw the model's insides in a loud colour to find them.
- *Covers:* the 12 Meshy vehicles. Left as they are: a thin crack over the raider's rear arches, and ragged tops on the Titan's and trailer's dual tyres (open frames with no fender). Leaks still counted: Thoroughbred 188, Stratos 83, Ridgeback 35 (in its open chassis), Titan 26, Coronet 8, and 445 px of slivers at the Thoroughbred's arch lip. The lip rule skips the mud tyres (Ridgeback, tow rig). The grader's wheels were cut out later (8bfa6b9). The Hoshi Kite and Bulwark M7 are still scripted models.

**B6. Tyres with holes, still shards and spinning slivers (de7ef3b, 6b7dc01, ec7ffd2; 3 Dec).**
- *What:* jagged black pieces under the Thoroughbred's rear corners; holes in the turning tyres of the Wanderer, Titan and Volta; then a thin black flap turning down to the road; slivers of fender and mud flap spinning with the Ridgeback's and tow rig's wheels.
- *Why:* a face counted as tyre only if it was dark, so lighter grey tread stayed on the body. The next rule grew the wheel into the arch's roof. Under the fenders Meshy built only what showed (the Coronet's and Stratos's front tyres were a U, open on top). Mud tyres took any face whose middle fell inside the cut.
- *Fix:* one helper for both importers, `tyre_faces`: a face that faces away from the axle is tyre however light it is, and only those join the wheel. `fill_tread` lays rubber over the tread Meshy never built (the tyre's own lugs on mud tyres, `copy_lugs`). A mud tyre takes a face only if all its corners are inside the cut.
- *Rule:* try a cut on the lightest and the darkest tyre, and on a mud tyre, before rebuilding every car.
- *Covers:* the Stallion, Thoroughbred, Kestrel, Coronet, Stratos, Volta, Wanderer, Titan, trailer, raider, Ridgeback and tow rig, checked in Blender only. Still open: the Thoroughbred's overlapping tread faces (thin dark cracks, in Meshy's model), a few gaps left on the Stratos (0 to 4%), the trailer's and RV's tread past the shoulder, and the undersides of the mud tyres' shoulder lugs.

**B7. Lamps drawn as flat discs and boxes over their own lenses (98644f6, 7282600, 8bfa6b9, 7698176, 4eaab9e, 70b6261; 2 to 4 Dec).**
- *What:* the Kestrel's tail lights a flat pale square; a disc hiding a headlamp's lens; flat red boxes on the Wanderer; the raider's, tow rig's and bike's lamps still flat (owner, 3 Dec 2026: "the raider's, tow rig's and bike's headlamps and the tow rig's tail lamps are still drawn as flat lamps"); then dark wedges across lenses, the Stratos's LED strip dark at its tip, and the Titan's chrome frames glowing.
- *Why:* the lamp finder looked only within 35 cm of the car's end; a simplified wall left too few faces to tell a lens by its colour; Meshy's big triangles don't follow a lens's outline.
- *Fix:* the import marks each lens pixel of the map in the shine map's spare red channel (`"lenses": true`), and `ComicToon` lights only those. Lamps are found by casting at the lamp itself (`lamp_depth`, `in_view`); a round lamp keeps to its circle; a lens is never the body's own paint; a car can ask for a brighter lens (`lens_bright`, the Titan's 0.8).
- *Rule:* light a lamp from its own painted lens, pixel by pixel; check every vehicle's front and back.
- *Covers:* every vehicle with lamps. The 14 Meshy vehicles glow from their own lenses; the Hoshi Kite and Bulwark M7 (and the Prelate on the Bulwark's model) are scripted stand-ins with their own lamps; the five wrecks have none lit. Seen in Unity at night, front and back, on all 18 drivable vehicles (12 Dec 2026): every headlamp lit, the Titan's chrome dark, every painted tail lamp red. The grader's back has no lamps painted on it. A lamp with fewer than 40 lens pixels would still get the old flat lamp.

**B8. Tail lights: five tries at the colour (6d43f4e, fdeda15, de7ef3b, 48a91d0, 4086c1e; 3 Dec).**
- *What:* tail lights burned to flat salmon; then the Kestrel's read as pale pink panels (#9B594A); then the Thoroughbred's clipped to one flat bar; then the separators turned as red as the cells and the Kestrel went a dark red that didn't glow.
- *Why:* Meshy paints a lens as it looks by day, often pale. Each rule for deepening it was tried on one car and broke another: doubling the colour clipped strong reds, and taking all the grey out lost the separators.
- *Fix:* a lamp glows at most 1.6 times its map, and each pixel is pushed away from grey only up to a saturation of 0.85, at most twice, and never past its weakest channel; a strong red is left as painted.
- *Rule:* work a colour rule out on every car's maps at once, in numbers, before sending it to Unity, and keep the last approved look as the target.
- *Covers:* every vehicle, in numbers and in Unity (12 Dec 2026). From the shipped maps, no vehicle's tail lens glows pale; the Coronet's (1949, small) and the Kestrel's are the darkest reds, and the Stratos's and Volta's LED strips the most over the top. In Unity at night every one reads as a lit red lamp.

**B9. Car paint maps: low quality, then over-cleaned, then too big (6d43f4e, 57adadf, f3f6c19; 4a5ea96, 53cee18).**
- *What:* the owner, 3 Dec 2026, of the Kestrel on the phone: "The stripes on the car are of very low quality. Even the car look like having low quality texture." The clean-up then blurred the trucks' frames and the tow rig's tread plate, and left pale lines along the Stratos's creases. Separately, high-quality compression on every car's maps doubled them to 257 MB in the build.
- *Why:* on the trucks, the colour measured as paint was really chassis, dirt or rust (49 to 70% of the map). The clean-up averaged Meshy's pale line beside each crease into the paint.
- *Fix:* `tools/blender/repaint.py` cleans the paint and redraws stripes straight. It leaves alone any map whose "paint" covers more than a third, and averages only pixels close to the paint's colour. A wider rule for thin light lines on dark trim was tried and dropped: it wiped the Stallion's window-grille bars. High-quality maps on Cal's five cars only.
- *Rule:* before a clean-up runs on every car, render each before and after; a rule that hurts one car is narrowed, not forced.
- *Covers:* cleaned: Stratos, Stallion, Kestrel, Thoroughbred, Volta, raider, bike. Left as Meshy painted them: Titan, trailer, Coronet, Ridgeback, Wanderer, tow rig, grader. Sharp maps: Cal's five cars only.

**B10. "Sketch markings" on the cars (5490ba8, 28e44fb).**
- *What:* the owner, 2 Dec 2026, of the Coronet's door: "Why do we have those sketch markings on the cars, when we are aiming for realistic and cinematic visuals? ... Don't use those sketch markings."
- *Why:* the zigzags were the preview renderer's ink lines (Blender's Freestyle) along the edges of the cut-out damage parts. In the game the same edges showed a faint seam, because each cut-out part worked out its shading alone.
- *Fix:* previews draw no ink (`render_previews.py`), and all 98 models' preview sheets were redrawn; `meshy_import.freeze_normals` fixes the body's shading while it is whole. The boost's speed lines went too.
- *Rule:* no ink lines, outlines, hatching, dots or speed lines anywhere, in the game or in the pictures the owner sees.

**B11. Upgrades bolted on in the wrong place (3ce45a8, 269574c, 063ba43; 3 Dec).**
- *What:* the Stratos's door armour ran wheel to wheel, its plough a metre off the nose, its spotlight, window cage and scoop inside the body. Then a dashed white line along every armour plate's top, and the Titan's armour a 4 m plank at step height.
- *Why:* the upgrade points were set by hand, or cast down from 50 m on a 20 m ray that never hit, so Roof and Hood fell back to mid-height inside every Meshy car but the Stallion; every car got one-size parts. The line was 200 weld beads, then the angle iron left after them: a lit strip and a shadow a pixel each at play distance.
- *Fix:* `kit_lib.upgrade_fit` measures each body at export and writes the points and a `"fit"` that the game scales the parts to; a truck's armour takes its cab door; the welds and the angle are gone.
- *Rule:* measure attach points off the finished body; never set them by hand.
- *Covers:* Unity checked the Stratos, Kestrel, RV and Titan; the Stratos's and Kestrel's armour top edge after 063ba43 is not yet seen. Box-sided vehicles (RV, Titan, Bulwark) get no window bars, and the RV no windscreen guard. The other cars are checked only in Blender renders (`tools/review/fit_upgrades.py`).

**B12. The grader: imported whole, then shards, stripes and a dark slab (8bfa6b9, ddb2436, c28309f, 08475b6; d13bbb7).**
- *What:* the owner, 3 Dec 2026: "the heavy vehicle's wheels, attacking parts are not functioning". Then dark shards under the drawbar when the blade swung out, a black gap under the grille when the ripper dropped, and a dark striped panel, then a near-black slab, where the blade's cut was closed. Earlier the player's car sat inside the grader when alongside.
- *Why:* it was imported in one piece; the blade's cut split the walls of the circle it hangs from; the ripper moved off its hinge. `ComicToon` worked out the relief map's direction from how the map moves across each screen pixel, and on a plate painted from one map pixel that was only rounding. One flat umber pixel under a 12-degree sun reads as a hole. The grader's collision width wasn't its blade's.
- *Fix:* wheels, blade and ripper cut out as parts; the blade cut level and closed (`level_cut`, `close_level`); the ripper only turns on its hinge; a face whose map hardly moves keeps its plain shading (in `ComicToon`, for every model); the plate wears the frame beam's yellow paint (`top_block`); the width is the blade's 3.6 m.
- *Rule:* a boss's moving parts are cut out at import and checked posed, under the page's own sun.
- *Covers:* the grader only, apart from the `ComicToon` shading fix. The plate under the drawbar keeps its one pixel.

**B13. Stand-ins left from the first kit (54f0f97, 4220018, 46cd21f, 51554b9).**
- *What:* the owner, 29 Nov 2026: "Why do we have lollipop trees? I said everything should be realistic right?" The trees, bush and corn were smooth balls on a stick; the rocks faceted gems of 80 and 160 triangles; the hay bale a smooth drum with a painted spiral; the 13 upgrades, caltrops, oil slick and scrap toy blocks in flat grey and mustard.
- *Why:* the move to realistic models rebuilt the cars and buildings, but nobody listed what else the first kit had made.
- *Fix:* trees grown in Blender (`r66_trees.py`, later from the owner's photos), sculpted rocks (`r66_rocks.py`), a textured bale (`r66_bale.py`), and upgrades built from parts in worn steel (`r66_gear.py`).
- *Rule:* rule 7. When the style changes, list every model by how it was made and rebuild them all in one change.
- *Covers:* still stand-ins: the Hoshi Kite and Bulwark M7 (the owner will supply them, 3 Dec), and the pages' placeholders in `docs/MODELS_NEEDED.md` (the Dust Kings' bikes and buggies and the Syndicate's trucks as the Rust Saints', Bishop's Prelate as the Bulwark's model, saguaros drawn by the game, Chicago as a skyline on the horizon).

**B14. Big models shrank to nothing (d13bbb7).**
- *What:* page 9's pier sections and roller coaster weren't there in Unity.
- *Why:* `ModelLibrary.Sanitize` judged whether an import had gone astray against the model's footprint, a metre cube for a model without one, and shrank anything over 52 m across to 1%.
- *Fix:* it judges by the manifest's size (`ModelLibrary.SizeOf`), which also gives those models their shadows.
- *Rule:* a safety check judges by the model's real size; give every model one in its manifest.

**B15. Tyres Meshy made badly, after every fix to them (14 Dec 2026).**
- *What:* the owner, 14 Dec 2026: "Still the back tyres of Buick are car are bad. Also the enemy cars tyres are also too bad. Fix them for all the vehicles." The Coronet's rear wheels were a wedge behind the fender skirts, with a thin dark arc turning under each tyre. The raider's, chopper's, RV's and trailer's tyres were 11 to 37-sided, lumpy and open over the top, with flaps of the arch's liner standing off them; the chopper's was a slice down the middle.
- *Why:* B5 and B6 cut, trued and patched Meshy's own tyres. That works on a tyre that is nearly whole, not on a low-poly one or on a wheel Meshy hardly made. The wheel cut also reached past the tyre for a hubcap and took the fender's lower lip with it.
- *Fix:* in `tools/blender/meshy_import.py`, `give_back` returns what the cut took past the tyre's width; `wheel_from` makes the Coronet's rears from its fronts; `build_tyre` keeps Meshy's rim and builds the tyre round it (duals when wider than 36 cm), for any car marked `"tyres": "built"`.
- *Rule:* rule 2. Look at every wheel of every vehicle turning, in a Blender render from the side and from behind, before calling a wheel fix done; when the source is too poor to repair, build the part.
- *Covers:* rebuilt: the Coronet, Stallion, Thoroughbred, Ridgeback, Wanderer, raider, chopper and trailer. The others' geometry came out the same and was left as it was. Not run in Unity.

## C. Car motion and cameras

**C1. The chase camera shrank the car with speed (69b845a, 084f892).**
- *What:* on a 2.17:1 phone the car spanned about 6% of the screen's width at 100 km/h; it shrank the faster it went and grew when reversing.
- *Why:* the field of view was set up the screen, so a wide phone shrank the car; the camera trailed a smoothed position, with a pull-back for speed and boost on top.
- *Fix:* the field of view is set across the screen; the camera's distance is worked out each frame to hold the car's width between the two signed-off views (35% stopped, 20% from 80 km/h), measured on the bare model so every car fills the screen the same way.
- *Rule:* frame the car by its size on the screen, not by metres behind it.

**C2. Wheels off the road, then out of the arches in the air (e8be462, 51c72ed, dd4634b, 0a15ea2).**
- *What:* the owner, 2 Dec 2026: "the car seems lifted up in the front ... Even when the drifting is performed the car is being lifted on one side." On hills every car stood level, its front sunk in the road. Then, in the owner's recordings of 10 Dec 2026, the wheels hung half a metre out of the arches at one end on jumps off the high road.
- *Why:* at first the whole model, wheels included, turned about a point under the car to squat and lean, lifting the front wheels 12 cm. e8be462 hung the wheels from the car and left only the body shell on its springs, but the tilt in the air stayed on the shell: in the air only the shell tipped (up to 12 degrees) while the wheels stayed level.
- *Fix:* the sim keeps the road's slope under each car (`VehicleBody.Pitch`), and a car in the air keeps the attitude it left the road with. Only the springs move the shell (squat up to 2.5 degrees, lean up to 3). In the air the whole car, wheels and all, follows its arc (`VehicleView.PoseRaw`, 0a15ea2). A bike's lean stays the whole bike's.
- *Rule:* anything that tips the car as a whole (air, slope) goes on the root with the wheels; only the springs (squat and lean) go on the shell.
- *Covers:* all 18 vehicles in the catalogue, seen in Unity on 12 Dec 2026: tipped 12 degrees nose up and nose down in the air, no wheel moved in its arch (0.000 m).

**C3. The side-on car shook forward and back on screen (d2859cb, c3c5764, 0c8d175).**
- *What:* the owner's recording of 11 Dec 2026: the car jumped about 16 px forward for a frame whenever a frame ran a few milliseconds long, and in the drift cue's slow motion it crept forward 11 px a frame and snapped back 34 px every fourth frame, in the air too. The drift shot's roll flipped side to side in a single frame. (An earlier round, d2859cb: the lead ahead of the car was in metres, putting it 13% from the left edge at speed, and smoothing a pose that follows a car at 30 m/s left the camera metres behind.)
- *Why:* the car is drawn between the last two 60 Hz steps, so it moves by each frame's time. `SideRig` and `PanelRig` stood the camera at the latest step's place, which moves a whole step or none. The roll was 7 degrees times the sign of the car's turning rate, so it flipped whenever the slide changed direction.
- *Fix:* both rigs take the drawn car's place on the road (`SideRig.Along`), and the roll follows how hard the car turns and eases over. Measured in Unity on page 5 with a phone's uneven frame times, the car's largest move in a frame went from 0.047 to 0.0002 of the screen's width on a straight, from 0.039 to 0.005 in slow motion (the sawtooth gone), and from 0.014 to 0.0004 in the air; the roll now changes at most 0.3 degrees a frame, not 4.2.
- *Rule:* rule 3. Cameras, and everything drawn, follow the interpolated drawn state, never the latest simulation step. Frame by the screen, and never smooth a pose that has to keep up with the car.
- *Covers:* the side-on camera (pages 2 and 5) and every page's Panel Run camera. Measured on page 5, and the roll in page 2's S-bend. Everything else that moves: C8.

**C4. The night camera was lowered and the car blocked the road (c7d6545, 625c575).**
- *What:* the owner, 30 Nov 2026: "In the level, under the stars, the road ahead is not visible, the car is blocking the view. It was good before."
- *Why:* to fill a third of the frame with sky as the night references do, c7d6545 lowered the chase camera to 1.5 m at night (`LookPreset.ChaseHeight`).
- *Fix:* the camera is back at its own 1.9 m and the override is gone. The sky turns instead (`LookPreset.SkyTurn`), so the Milky Way rises ahead.
- *Rule:* rule 4. A look fix never moves the play camera; move the sky or the world instead.

**C5. The camera kept a pose from before (d566781, fc0d533).**
- *What:* page 8 came out as a flat orange frame when it followed page 5's siege shot in the same run. The frozen end-of-page panel jumped between two camera poses (the car at 0.22 and 0.45 across).
- *Why:* one chase camera serves every drive, and a shot still running when a page ended was never cleared, so the next page's camera sat at that spot, under the new land. The freeze didn't own its frame, so the camera and the car kept being moved.
- *Fix:* `Snap()` cuts to the chase view with nothing left over (shot, look-back, shake, zoom kick); `PanelFreeze.Hold` puts the camera and the car back every frame.
- *Rule:* anything that lives across drives is reset when a drive starts; a frozen frame holds its own camera.

**C6. Authored shots that hid the road or the car (6fa5e46, 8c27bce, d69d869, 95681e4; fae210c).**
- *What:* page 8's Choice shot, 0.6 m up beside the front wheel, filled half the frame with the car's flank; page 8's panel had a saguaro 5 m from the lens as a dark wall, and was frame 8 mirrored; page 2's crane lost the car in the verge grass; page 7's garage stop swung the camera up to the sky and left it there; the pier's end, 16 m off the road, filled page 9's frame.
- *Why:* shots were placed by numbers without the corn, grass or models they would stand among. A forced stop is never left on the throttle, which is what brings the camera back down.
- *Fix:* the Choice shot 1.3 m up behind the rear wheel; page 8's camera north of the road; the crane starting past the corn; no sky swing at a forced stop (`Overlook.Sky` false); the pier's end 110 to 150 m off. (Lowering page 2's panel camera to 1.5 m, as one check suggested, would have hidden the diner behind the corn: it went up to 2.6 m instead.)
- *Rule:* rule 4. See every shot in Unity among the page's real scenery; a page's end test asserts nothing stands between the camera and the car.
- *Covers:* the shots named on pages 2, 7, 8 and 9. The Unity check of every shot on 12 Dec 2026 found five more that lost the car, and every authored shot is now tested on every page (C10).

**C7. Corn and grass filled the screen (91dfff9, b43ed4c, a9d98cd).**
- *What:* driven off the road into the corn or the tall verge grass, the screen was all leaves and the car was hidden (the owner's iPhone clips, 30 Nov 2026).
- *Why:* the chase camera stood among the leaf cards. The first fix only cleared leaves within 2.5 m of the camera; the cards 3 to 5 m out, between the camera and the car, still filled it. The next left a straight vertical cut through the grass beside the car.
- *Fix:* `ComicFoliage` dissolves leaves near the camera and along the line from the camera to the car (`ChaseCamera` shares the car's place), with a ragged edge. The leaves round the car itself, flattened stalks and shadows stay. The ragged edge was a hash per third of a metre, and it cut the verge in front of page 2's side-on car into square shards; since 14 Dec 2026 it wanders smoothly, and only a camera within 10 to 16 m of the car cuts (G35).
- *Rule:* rule 4. Clear the line from the camera to the car, not just the camera's own spot.

**C8. The dead, the searchlights, the funnels and the chase camera still moved in whole steps (6a9288d).**
- *What:* after C3, a search of every view for things drawn at the latest step found four more: the dead on every page that has them, page 7's searchlight beams, page 4's storm funnels, and the chase camera's ground height and travel direction. Each would step and shake on long frames exactly as the side-on car did.
- *Why:* each view read the simulation's newest values directly. Gangs, the boss and the player's car were already drawn between steps; these were added later and never were.
- *Fix:* `EntityViews` keeps each of the dead's place and heading from the step before (`_zPrev`) and draws them between the two, except after a jump of more than 5 m (a respawn). `HuntView` turns each beam between its last two headings and `StormView` moves each funnel between its last two places, both fed by `BeforeStep` hooks in `DriveSession`. The chase camera takes its ground height from the drawn car and its travel from the blended velocity.
- *Rule:* rule 3. When something new is drawn, give it a `BeforeStep` copy and draw it between steps; search every view for the newest step's values whenever this rule is broken once.
- *Covers:* every view in `Scripts/Game` that draws something the simulation moves. Seen in Unity on all nine pages (12 Dec 2026): the dead drawn at their own pace (0.98 to 1.04 of it on page 7) except in the frame a body is hit, page 7's beams turning about 33 degrees a second with no jumps, page 4's funnels at a steady 12 m/s, and the side-on car steady on pages 2 and 5.

**C9. Shots that flew the camera through the car (12 Dec 2026).**
- *What:* the Unity check of every page on 12 Dec 2026: as page 3's long lens began, the car shot off the screen for a moment (its height on screen jumped by 5.6 screen heights in a frame), and at 80 to 120 km/h it drove right up to the lens before the 3.5 s shot was out.
- *Why:* every authored shot eased in from the chase camera over about 0.8 s, along a straight line from behind the car to the shot's spot. For a spot ahead of the car (the long lens 70 m up the road, the look-back 9 m ahead, the trackside cameras) that line runs through or just past the car, and the view swings round with it. The long lens stood 70 m ahead whatever the speed.
- *Fix:* first (a43bc07), `ChaseCamera.SetShot` cut in, and `ClearShot` cut out, when the shot's camera stood ahead of the car. Page 5's trackside camera then stood behind the car by the end and eased out, sweeping the car across the screen. So a look-back, long lens or trackside shot now always cuts, whichever side of the car its camera ends up (`ShotCamera.Cuts`, passed to `SetShot`); a drone, crane, low side or the overlook eases. The long lens stands as far as the car goes in the shot and 60 m more, at least 100 m, on the road (C10).
- *Rule:* rule 4. A camera move never passes through or past the car: cut instead. Watch every shot's first and last frames, not only its middle.
- *Covers:* every authored shot on every page (14, on pages 1 to 6, 8 and 9) and the overlook. Seen in Unity on a43bc07 (12 Dec 2026): page 3's long lens cuts in with the car steady (7 frames with it off the screen before, none after) and the look-backs cut cleanly both ways. The always-cut rule for page 5 is not yet run in Unity.

**C10. Shots that lost the car: off the frame, behind a barricade, under a hill, behind the convoy (12 Dec 2026).**
- *What:* the Unity check of every shot on a43bc07 (12 Dec 2026):
  - Page 1's crane let the car slide off the bottom of the frame for its last 21 frames.
  - Page 2's crane lost it for 10 frames halfway through the blend from the side-on camera, in the hairpin.
  - Page 3's long lens watched the car through the toll's barricade of buses (0.81 to 0.96 of the car hidden).
  - Page 6's lens saw the car half under a rise, the frame mostly field and sky.
  - Page 9's trackside camera lost it behind the convoy and the Prelate rolling over (a third of it, then all of it).
  - Pages 8 and 9 showed it a few pixels tall, and page 8's low side cut off its tail.
- *Why:*
  - Shots were numbers placed without the props, the land, the traffic or the speed they would meet.
  - The crane aimed at a fixed point 12 m ahead while it rose.
  - The long lens stood along the car's heading, which on a bend is in the hills.
  - A fixed camera's lens never closed in on a far car.
  - A blend between two framings framed the car at each end, not in the middle.
- *Fix:* `Core/ShotCamera.cs` poses every shot; `DriveSession` draws it and the test checks the same maths.
  - The crane tilts down with the car held 10 degrees under the middle of the frame. The low side stands 6.5 m back.
  - A long lens stands on the road ahead. A long lens or trackside camera rises until it sees the car over the land and props from anywhere across the road, out to the verges, that the car will drive in the shot at its speed (`ShotCamera.Spot`). Props are met exactly, and posts under a metre across are let be. It closes in on a far car to show at most `ShotDef.Frame` at it, 10 m by default.
  - An eased shot blends by where the car sits in each view (`ChaseCamera.Aim`, `Look`), not by the point each looks at.
  - Page 9's trackside camera moved to the inside of the last bend, 12 m up.
  - `PlaythroughTests.EveryShotSeesTheCar` drives every page with the robot and checks every frame of every shot: the car inside a 16:9 frame and clear of its edges, not behind the land or a prop, and behind other cars for no more than a tenth of the shot. While the fix was being written it caught both cranes, page 6's lens letting the car come too close to hold it, and page 3's lens planning for one lane while the robot went round the barricade on the verge.
- *Then (the Unity re-run on c8abe76, 12 Dec 2026):* every shot kept the car in frame and in sight, but two things were left.
  - The first fix held the car in the frame by force, turning the view when the car neared an edge, with a margin of the car's reach. Halfway from page 2's side-on camera to the crane, the camera came close and that margin closed the frame to nothing, so the car was yanked to the middle and back: a bounce of a tenth of the screen over 6 frames. The blend by where the car sits replaced it.
  - A 22 m frame at the car still showed it at 0.3 to 1% of the frame on pages 3, 6, 8 and 9. `ShotDef.Frame` is now 10 m by default.
- *And then (on 3be1b29):* an eased shot's last spot was left where it was set while the car drove on, so the first frame of the ease out moved the car at full speed (page 1's crane, 0.046 of the screen). `ChaseCamera.SetShot` keeps an eased shot relative to the car, and the ease out takes the same 0.8 s as the ease in (the overlook had dropped from the stars in 0.45 s).
- *Rule:* rule 4. Test a shot against the page's real props, land and traffic at the speed it will be driven, and check a blend in its middle, not only at its ends. Blend two views by where the subject sits in each, never by their look points, and never clamp a view to its subject with a margin that can close. A view eased out of moves with what it followed.
- *Covers:* all 14 authored shots on the 8 pages that have them. The test checks the car's middle and props as boxes: leaf crowns and a building's overhangs are not in it. Page 3's lens now stands about 15 m up to see over the buses. Seen in Unity on c8abe76: all 14 in frame and in sight. Seen on 3be1b29: page 2's crane blend one smooth slide; the fixed cameras holding the car at 13 to 17% of the frame's height (2.5 to 5 times the share); page 6's overlook rising to the stars and back with no snap (page 6 has no constellation swing to see: June names them on the plain, not at the overlook). Seen on 16f9362: the ease-out kick gone on every eased shot (the first step 0.001 of the screen or less), pages 2's crane and 8's low side easing out in one slide, pages 1's crane and 4's drone in a slow arc as the chase camera follows the car (no step over 0.023, no jolt), and the overlook's return mirroring its rise (21 frames each way).

**C11. The first frame of a page drew the land round the last page's end (15 Dec 2026).**
- *What:* in the checker's story run on beb05cc, page 8's outro panel, shot on the drive's first frame, had only the strip along the road. Past it the horizon showed through, and the scrub on the slope behind floated in the sky. The preview of the same shot had the slope, and Unity's own capture at 4,940 m had it too.
- *Why:* the chase camera outlives the drive (GameFlow keeps one). A new drive or a checkpoint restart built the land round the car, then drew a frame, and only after it put the camera behind the car. That frame's land streamed round where the camera still stood, so the land tiles just built round the car were hidden as out of its reach. In play they came back a frame later.
- *Fix:* `DriveSession.Begin` builds the world round the car, poses the car, puts the camera behind it and only then draws the first frame, for a new drive and a restart alike. On a side-on page the first frame now has the side camera rather than one frame from behind the car.
- *Rule:* place the camera before anything streams or culls from it. Anything that outlives a level holds the last level's state until it is reset.
- *Covers:* every page's first frame and every checkpoint restart. Not yet seen in Unity: page 8's outro, shot at settle 0, should have the slope behind the road.

## D. Driving

**D1. Controls a thumb couldn't work (c61f586, 69b845a).**
- *What:* BOOST never fired on a phone. A held steering button swung the car round at about 240 degrees a second at 100 km/h.
- *Why:* boost needed the throttle too, and one right thumb can't hold GAS and BOOST at once. A held button asked for full lock.
- *Fix:* boost brings its own full throttle. A held button asks for a comfortable turn (18 m/s² sideways, at least 0.5 rad/s), building up from 35% so a tap is a nudge.
- *Rule:* try every control as one thumb on a phone would press it.

**D2. A stopped car held on the brake drove off backwards (9ff20b5, 1be7798).**
- *What:* the look capture's parked car backed away at 12 m/s, and a car "held" at a fuel stop crept away backwards.
- *Why:* the brake pedal reverses a stopped car.
- *Fix:* every stop, and the capture, holds the car on the handbrake.
- *Rule:* to keep a car still, use the handbrake, never the brake.

**D3. The drift cue missed curves, and the S-bend drift ran off the road (fdc5e18, 0a15ea2).**
- *What:* the owner's recordings of 10 Dec 2026 ("Whenever there is a curve assist the drift. The drifts at multi-continuous curves is not rightly done."): gentle curves had no cue and were run off the road flat out; on page 2's opening S-bend the car slid off on the second curve; drifts on page 5 spun the car off. Headless, the car left the road in 3 of page 2's first 4 curves and in 6 places on page 5.
- *Why:*
  - the cue used the camera's bend finder (`RoadBends.Find`), but only for bends tighter than 75 m that turn 25 degrees or more (the camera's own shots take bends tighter than 180 m), so gentle curves weren't cued;
  - each curve of an S-bend was cued on its own: the second came while the first was still held, and went uncued;
  - a tap that answered the cue also fired a tail-whip beside a rider, and the whip turned the nose away for as long as DRIFT was down.
- *Fix:* `DriftCue` finds every curve under 400 m wide that turns the road 12 degrees or more (12 on page 2 and 9 on page 5, up from 6 and 5). Curves less than 50 m apart are one run with one cue, and one tap holds the drift to the run's end. While it holds, the assist eases the pedals to the speed a slide can carry: 0.5 times the drift grip times the radius (`DriftCue.DriftSpeed`; at 0.6 the 70 m curves reached the shoulder). The tap that answers a cue isn't a whip, and a whip turns the nose only for its 0.4 s (`LevelSim.WhipSide`). The handling numbers are untouched.
- *Rule:* a cue or assist is tested on every curve of every page it runs on. `EveryCurveOfASideOnPageIsCuedAndDriftedRoundOnTheRoad` covers every curve of pages 2 and 5: the widest is 4.8 m from the line, with the road's edge at 6.8 m.
- *Covers:* the side-on pages 2 and 5; the chase pages and the Panel Runs have no cue by design. Seen in Unity on 0a15ea2: page 2's S-bend was held as one drift from 126 to 224 m, at most 5.1 m from the line, and page 5's first bend at most 2.5 m. Every car on both pages: D4.

**D4. Held drifts that never let go: a slow car finished nowhere (6a9288d).**
- *What:* the owner, 12 Dec 2026: "fix all the cars and all the levels." The drift cue had been tested with the car each page gives. Run headless with all 11 player cars on both side-on pages, the Wanderer failed page 2, and the Bulwark and Wanderer were still driving page 5 after 600 s. The Stratos, rammed in page 5's last bend, turned on the spot at a crawl.
- *Why:* once a cue was answered, the assist held the handbrake to the run's end whatever the speed. A heavy car, or one knocked down to a crawl, slid in circles instead of driving out.
- *Fix:* `DriftCue.Step` lets go of a held drift when the car is slower than both the cue's own lowest speed (14 m/s) and half the speed the slide is aiming for, unless the player has just tapped. All 11 cars now finish both pages; on page 2 every curve stays on the road (widest 5.4 m, the Bulwark, with the edge at 6.8 m). On page 5 the Kite still reaches 8.5 m when a gang bike pushes it, and the Stratos 7.5 m in the crash itself before it comes back to 2.6 m.
- *Rule:* rule 2. A driving aid is tested with every car, not only the page's own: `EveryCarFinishesASideOnPageWithTheDriftCue` runs all of `VehicleCatalog.PlayerVehicles` through pages 2 and 5, and fails on the old cue.
- *Covers:* every player car on pages 2 and 5, headless. Not run in Unity.

**D5. The grader threw a drifting car off the road (14 Dec 2026).**
- *What:* after page 5's barricade went in, `EveryCurveOfASideOnPageIsCuedAndDriftedRoundOnTheRoad` failed: in the hairpin the car slid 9.1 m out, with the road's edge at 7 m.
- *Why:* the grader's side ram and blade strike could come while the assist held the drift. Side-on there's no steering, so neither could be dodged. The test had passed only because the grader happened to be elsewhere: the barricade cost the car 0.2 s, and the grader caught it in the bend.
- *Fix:* `BossSystem.Undodgeable`: while the drift is held round a bend, a boss doesn't start a ram, one already ramming breaks off, and the blade doesn't strike. It rides beside the tail, where the whips land. The car now stays within 5.7 m.
- *Rule:* on a side-on page, no attack may come at a moment the player can't answer. When a passing test fails after an unrelated change, trace both runs side by side before blaming the change.
- *Covers:* every boss on a side-on page (only page 5's grader today). Not run in Unity.

## E. Levels, roads and world

**E1. The land stood in walls beside the hilly roads (a49443f, 42c59b9, bc43cf2, 0cf9392).**
- *What:* Level 8's hillsides showed as flat slabs with seams, then as ochre walls up to 83 degrees between a switchback's legs. A river's fixed-width bank stood at 1.5 m a metre; page 3's bridge abutment at 0.95.
- *Why:* the land's base height joined in straight lines across its 64 m grid, and past the shoulder it took the nearest stretch of road's height, so it stepped wherever the nearer stretch changed.
- *Fix:* a smooth curve through the grid; the roads' height from a grid worked out at load (`RoadIndex.BlendY`, blending every main-road sample within 130 m); river banks as wide as the drop needs; abutments at least 40 m long and four times the drop. The steepest land off the road went from 1.2 to 8.0 m a metre down to under 0.5.
- *Rule:* every level runs `TheLandNeverStandsInWalls`; a new road, river or bridge is added to it.

**E2. Ground over the road, and gaps of sky under the land (715ebd2, dd4634b, fae210c, a4ae6dc).**
- *What:* on Level 8, land showed across the road, and a sheet of land floated over a band of night sky. Slivers of bare ground showed where page 2's S-bend round the pumps fanned the rows, and a hairline on page 7's tight corners.
- *Why:* the fine strip of ground beside the road reached 84 m out, past a tight bend's centre and over the road; where it stopped for another stretch, it stopped up to 20 m short; strips met edge to edge with no overlap.
- *Fix:* each row of the strip stops where another stretch of road is nearer, at the meeting point found by halving; strips overlap 3 m and tuck 0.25 m under the shoulder. Tests find no strip on the tarmac (39 triangles on Level 8 before) and no bare ground (3,648 points before).
- *Rule:* where two pieces of ground meet, overlap them, and test for both gaps and overlaps on every level.

**E3. Rules that assumed a straight road (a49443f, 0f0c2fe).**
- *What:* when the roads were relaid with hairpins, Level 3's switchback into Springfield was paved as town ground; four wrecks landed in one tight bend and the robot driver wedged there; scenery stood across a bend's inside; the check for verges and corn across a bend made Level 8's planting ten times slower.
- *Why:* rules written for straight roads placed things by the nearest stretch of road or by distance along it, and on a hairpin those aren't the same place.
- *Fix:* a town's ground belongs only to its own stretch of road; no wrecks in bends under 100 m radius; scenery past a bend's centre is taken up; the across-the-bend search looks only 40 m round each spot; road pieces also stream in by distance from the camera.
- *Rule:* when the road's shape changes, check every rule that places things by the road.

**E4. Pages built on the wrong land (6fa5e46, d3effe1, d13bbb7, d69d869).**
- *What:* the owner's recording of page 8, 1 Dec 2026: "the look doesn't match with the look art references". Arizona was planted as Oklahoma, with hay bales and farmhouses. Page 9's Los Angeles freeways were lined with corn walls, 172 hay bales and 2,650 cottonwoods, its towns were built in adobe, its sea was an olive mudflat (a river 6 km wide), and red desert cliffs stood across the Pacific.
- *Why:* only two land styles existed, so each new page fell back to one; the roadside farms ignored a page's farm chance of 0 (and one slipped through when its random number was exactly 0); the adobe town style wasn't kept to page 7; the sea was drawn as a river.
- *Fix:* a third land style, Desert (`Landscape.Open`); no farms where a page has none; `TownZone.Adobe` is page 7's alone; `RiverDef.Sea`; page 9's horizon is coastal hills and mountains.
- *Rule:* each page sets its land, towns, water and horizon on purpose; a chance of 0 must mean never.
- *Covers:* pages 7 and 8 are on Desert; page 9 is on desert without saguaros "until there is a coastal style", which doesn't exist yet.

**E5. Haze that buried each page (6fa5e46, 1be3032, fc0d533).**
- *What:* from the owner's recordings of 1 Dec 2026: a milky white haze from 200 m washed out page 8's cliffs; a brown haze from 80 m buried page 1's city; page 2's corn and far trees came out pale where frame 2 has them dark and crisp; page 4's haze ended the world at 260 m and a green grade turned the grass green. Page 5's last light was a magenta wash.
- *Why:* the haze started close (60 to 200 m) and ended short (1.5 km, or 260 m in the storm), and the grades were tinted.
- *Fix:* a thinner, farther haze per look: pages 1 and 2 from 250 m to 6 km, page 4 slate to 1.6 km with a neutral grade, page 7's dawn 150 m to 5 km, page 8 a thin blue from 500 m to 9 km; page 5's haze blue-grey and its grade neutral.
- *Rule:* rule 6. Set each look's haze against its frame of the colour script.
- *Covers:* pages 1, 2, 4, 5, 7 and 8. The commits don't record a check of the haze on pages 3, 6 and 9.

**E6. Farms placed at random, far from the road (f377a4c).**
- *What:* the owner, 29 Nov 2026: "The buildings are also positioned at very long distances randomly. Even the farm houses are just placed randomly." Level 3's own farms stood inside their cornfields, the barn 20 m behind the house with no yard.
- *Why:* farms stood only on the survey grid's section roads, a mile apart, and Route 66 crosses that grid on the slant, so from the highway they were far off at odd angles.
- *Fix:* one farm layout, as real ones are (`Core/Farmstead.cs`); farms along the highway too, every 750 to 1,300 m in the corn belt; corn, grass and trees kept off lawns, drives and yards (`Landscape.Cleared`).
- *Rule:* lay scenery out as the real thing is laid out, and look at it from the road.

**E7. Horizons that read as cardboard, spikes, or the wrong place (6467ed3, b5c7a15, fc0d533, 1be3032, d69d869, d13bbb7).**
- *What:* Oklahoma's buttes read as cardboard; far "towers" came out as sloped green humps; page 1's Chicago skyline drew as rock walls, small and hazed, then as spikes; page 6's frame had no mesas; page 8's cliffs stood as a low flat band (8% of the panel against the frame's 25%); page 7's Sandias were a twentieth of the panel; red cliffs stood across page 9's sea.
- *Why:* the horizon rings were flat one-colour cut-outs; the city used the mesas' kind; the horizon was sampled every half degree, so a 0.9-degree tower was one or two samples wide.
- *Fix:* rings lit as the land they stand for (`ComicHorizon`); real models for far landmarks; a city kind with its own ring; sampling every eighth of a degree; mesas, ranges and cliffs 250 to 320 m high set per page (`LandDef.MesasFrom`, `RangeFrom`); the sea's arc sinks the hills to the water.
- *Rule:* rule 6. Measure the horizon's share of the panel against the frame.
- *Covers:* page 1 (the skyline, a stand-in until Chicago has a model), page 6 (mesas), page 7 (Sandias), page 8 (cliffs) and page 9 (coast).

**E8. Crushed corn read as a bare clearing (986b8ad, ebb873d, a9d98cd, 4bd3d55).**
- *What:* the owner, 30 Nov 2026: "Upon driving into corn field or grass, they should get crushed and stamped down." Seen from above, the crushed lane read as a clearing with litter, three checks running.
- *Why:* the cards dropped to a seventh of their height and were pushed over by only half of it; the camera's sightline clearing (C7) also took the flattened stalks; and each plant's cards all fell one way, so a corn row's long cards slid along their own face and lay edge-on, a thin strip from any angle.
- *Fix:* cards drop to a fifth and fall their own length, each across its face so it lies face up; flattened plants are left out of the sightline clearing.
- *Rule:* check a fix from the angle the player sees it, and work out which way each card ends up facing.

**E9. Page 8 failed a slow run, against the approved script (b25258e, cd61508).**
- *What:* b25258e built a "too late" fail on page 8: 20 s behind the watch and back to the checkpoint, with a test for it.
- *Why:* the approved script says the opposite: "a slow run never fails on time. The game clock is the story's, not a countdown the player can lose to."
- *Fix:* the watch never fails a run; far behind, June says they're losing it (`Page8ASlowRunIsBehindTheWatchButNeverFails`).
- *Rule:* read the page's script in [NINE_LEVELS.md](NINE_LEVELS.md) again before adding a fail state.

**E10. Pages that didn't match their frame or couldn't finish (fae210c, 8c27bce, d13bbb7, 1be7798).**
- *What:* page 2's diner stood 270 m past its own pumps; its river, 22 m out and 2.5 m down, was never seen from the road; its DINER sign was blank; the dead were too thin to read as a crowd; its sky was cream against the frame's pale blue. A Syndicate raider ran the car into an adobe house on page 7, so the page never finished, and stood beside the car in page 9's freeze. Page 7's dawn sun stood clear of the Sandias. Every page's time-and-place caption (`LevelDef.IntroCaption`) was set but never drawn.
- *Why:* the pages were laid out by numbers and tests before anyone saw them; the Panel Run let the gangs carry on; the kit's tiled paint swatches can't carry words.
- *Fix:* the page starts in the diner's lot; the river 4 m under the hairpin and 16 m out; lettering on models (`ModelLibrary.Letter`); the crowd bunched at the back door; a cooler sky; gangs brake and drop away in the Panel Run, as the boss does; the sun 3 degrees up behind the Sandias; the caption drawn.
- *Rule:* rule 6. Every page's Panel Run ends clean: nothing chasing, nothing in front.
- *Covers:* Unity checks are recorded for pages 1, 2, 5, 6, 7, 8 and 9. Page 3 is in none, and page 4 only in the owner's recording. Left for a later check (fc0d533): page 6's headlights reading dark at the freeze, the Milky Way's angle and contrast, and page 1's bridge height in the panel.

**E11. A barn in the road (14 Dec 2026).**
- *What:* the owner, 14 Dec 2026: "there is house in the middle of the road. Replace it more realistic items to smash through." On page 5 a farm's barn stood across the way out to the grader.
- *Why:* `Scenery.HighwayFarms` checked a farm only against the road it faced. Page 5's road comes back past itself 80 m away, and the farm laid along the return leg was 112 m deep, so its barn stood on the outbound leg.
- *Fix:* `Scenery.Lay` lays a farm only if none of its buildings is within 25 m of any road and none of its yard lights, tanks or trees within 14 m. In the barn's place stands the Dust Kings' barricade: oil drums, a broken fence and their junk roadblock, all smashed through, with tyre piles at the sides.
- *Rule:* check anything placed against every road, not the one it was placed by. `CoreTests.NoSceneryStandsOnOrBesideARoad` checks all nine pages.
- *Covers:* all nine pages, headless. Only page 5 had a building in the road. Not run in Unity.

**E12. A hole in the ground at the road's ends, behind a bare start (14 Dec 2026).**
- *What:* the owner, 14 Dec 2026, with a picture of page 5's start: "the starting point background isn't realistic". Behind the car were sky showing through the land, a dark striped wall, flat striped mesas and open fields.
- *Why:* the land's tiles leave a hole along the road for the fine strip beside it, and the hole went on round each end of the road in a half-disc 63 m across, while the strip stops at the end. The side camera at the start looked straight into it, at the sky and the cut tiles' skirts. Behind that were the caprock's mesas, which are page 6's, not frame 6's low hills.
- *Fix:* `LandTiles.PastEnds` stops the hole at the road's ends. Page 5 has frame 6's eroded breaks on its horizon (`LandDef.Breaks`), and Shamrock's west end behind the start: a garage, storefronts and a motel set back behind their lots, with the water tower.
- *Rule:* rule 6. Look at every page's first frame from its own camera; the preview's `side` view shows what a side-on page's camera sees.
- *Covers:* the hole fix reaches every page (pages 2 and 5 start side-on). The town and the breaks are page 5's. Not run in Unity.

## F. Characters and the dead

**F1. Cal, June and the rider came into Unity as rigid statues (69b845a, dd4634b; a78c6c5).**
- *What:* legs stuck out under the car. They were Cal's: the seated pose moved bones nothing followed, and the feet were 0.62 m under the car's floor. Before that, June's head went through the roof in the back seat (a78c6c5), and the shins hung straight down out of the car (69b845a).
- *Why:* every character model was imported with no rig type, so Unity made them rigid meshes standing in their A-pose. A see-through Blender render (69b845a) had put the feet above the floor, which only proved the pose in Blender.
- *Fix:* every character imports with a legacy rig, as the zombies do; the import rules' version was raised so Unity imports them again.
- *Rule:* rule 1. A pose is checked in Unity, from the chase camera, not only in Blender.
- *Covers:* Cal, June and the gang rider. The re-import was untested when it was committed.

**F2. The infected reacted wrongly when hit (485d8c0).**
- *What:* the owner's screen recording, 29 Nov 2026: "the zombie reactions are not good ... Sometimes these are getting stuck". Thrown bodies flew up standing and walking, and hung in front of the bonnet for a second; riders stood upright on the bonnet and never let go; the slow walk stood still for 3.3 s of every loop while the body slid along; the dead vanished.
- *Why:* Meshy's thrown clip walks backwards for 0.65 s before the blow; bodies were thrown straight ahead, faster than the car; the walk's still part was baked in.
- *Fix:* the bake starts the thrown clip at the blow and keeps only the walk's stepping; bodies go up and off the side they were hit on, at near the car's pace; riders lie along the bonnet or boot at heights from each car's "deck" profile and lose their grip after 5 to 8 s; the dead sink into the road.
- *Rule:* watch every bought clip whole before using it, and trim it to what the game needs.

**F3. The dead didn't attack the car, and made no sound (316b75c).**
- *What:* the owner, 29 Nov 2026, from a phone recording: "The zombies are not attacking the car. They are just moving silently." The car sat at 0 km/h in Springfield while the dead walked past its bumper.
- *Why:* only brutes had an attack; the rest did an invisible trickle of damage on touch. Whether a body was thrown was judged by its own speed, so a sprinting runner threw itself off a parked car. No zombie had a sound.
- *Fix:* any of the dead reaching a car under 4 m/s beat on it (`UpdateAttacking`, shared with the brute); a ram is judged by the car's speed; new synthesised groans, snarls and a fist on a panel; 14 voices at once, up from 10.
- *Rule:* every enemy shows what it does, and is heard doing it.

**F4. The crowd couldn't reach a stopped car, and hitting it cost no speed (ca46afe, 9ff20b5).**
- *What:* the owner, 30 Nov 2026: "The zombies are not attacking the car sometimes. Also the attacks are not realistic. Also the car impact with number of zombies should affect the car speed accordingly." Of twelve from one side, five stood about for good; the ones at the car played a scream; at 180 km/h the car came out of a crowd faster. Then, in Unity: the swing looked like hands up, the second rank swung at the air, riders' arms stuck up off the glass, the fuel attendant's hose stretched across the frame, and bodies flew 6 to 10 m up.
- *Why:* they all walked at the car's middle, and the first few held the rest off; the scream was the only attack clip; the speed lost to a hit was capped and halved.
- *Fix:* places round a slow car, a body's width apart, with a second rank a body back reaching over; blows timed to the swing (`Zombie.AttackPhase`, `PuppetPose.Pound`), hands on the car for half of it; each body takes its share of the car's momentum; elbows that bend; a held item's arm kept low (`"holds"` in the manifest); bodies thrown 1 to 2 m up.
- *Rule:* test a crowd against the car in the sim, then look at it in Unity; a scream isn't an attack.

**F5. Bike riders' hands hung down at the tank (2349695, 3ba5e2f).**
- *What:* the owner, 3 Dec 2026: "the raiders' hands are hanging down instead of putting their hands on the bike handles". Then, in Unity, the elbows stuck out at shoulder height.
- *Why:* the bike had no points for the hands or feet; the riding pose turned the left limbs the wrong way, so the hands met at the tank and the feet inside the engine; the seat point sat 18 cm back on the pillion's rise.
- *Fix:* the bike exports `Attach.Grip.L/R` and `Attach.Peg.L/R` (required by `verify_exports`); `CharacterPuppet.OnBike` bends each arm and leg to its point, elbows down first; the seat point is in the seat's low pocket.
- *Rule:* every vehicle a character rides carries the points its hands and feet go to.
- *Covers:* the Rust Saints' chopper, which also stands in for the Dust Kings' bikes. Any new bike model needs its own grip and peg points.

## G. Rendering, look and phone performance

**G1. The comic print vanished on phones and inked the distance black (9197ccc, c61f586, 487d017).**
- *What:* the halftone dots, ink lines and grain vanished on a 460 ppi phone; the distance was a black band; the road and fields toward the horizon read as one inked edge.
- *Why:* the print was sized in pixels; ink lines began thinning only around 490 m and the haze only at 120 m; the edge test read ground seen at a low angle as an edge; the fade read the far plane from a value that `Graphics.Blit` resets, so it never faded.
- *Fix:* sizes grow with the screen's DPI; ink fades out by 140 m and haze starts at 60 m; the edge test uses a measure that is zero on any flat surface; `ComicPostFX` passes the camera's far plane in.
- *Rule:* size every screen effect for the phone's pixels, and hand a full-screen pass the camera's values yourself.

**G2. The comic print was fitted by a score and the owner had it turned off (0870ea3, 1b8bafb, bc02333).**
- *What:* the owner, 29 Nov 2026, after playing it on the phone: "The game has become even worse and [un]viewable. Revert back the comic filter first and let's work on it again." The print covered every pixel in coloured dot noise, cast the frame red-orange and framed it in a paper border.
- *Why:* the print was fitted to the comic look reference by a score in the cloud preview (14.8, against a floor of 8.7), and went to the owner without being seen at the phone's resolution.
- *Fix:* `ComicPostFX.Comic` defaults to 0: the game shows the clean film. The print's code stays, for working the comic look out again; the film grain is down to 0.3.
- *Rule:* rule 1. A good score isn't a good picture: a look change goes to the owner only after it has been seen in Unity at the phone's resolution.

**G3. The iPhone drew at the Low tier (80c104b, 298b44e).**
- *What:* the owner, 29 Nov 2026, from iPhone screenshots: "The grass, soil, and buildings are not good. Their textures are very bad." There were no shadows, the ground was one flat colour, and there was no corn or verge grass. After the first fix the build stamp read "Low 100% 60 fps" from the first second.
- *Why:* the frame pacer dropped the tier first whenever frames ran over about 18 ms for 4 s, so at the iPhone 17 Pro Max's full resolution it fell from High to Low in seconds. Then a tier saved by an older build held LOW, and auto-detect used the core count and shader level, which read differently on Metal and Vulkan. Low also set the ground's detail to 0, which saved nothing: the shader worked it out either way.
- *Fix:* the pacer gives up resolution (85%, then 72%) and frame rate (60 to 30) before the tier; old saves reset to AUTO once; AUTO picks by memory alone (High from about 6 GB); the settings say what AUTO chose; the stamp shows the tier, scale and fps; the ground's detail is on at every tier.
- *Rule:* the phone keeps its look: cost comes out of pixels and frames first. Show the tier on screen so a screenshot tells you.

**G4. Grass, corn and cedars never drew on the phone (1f6d224).**
- *What:* the verge grass, the corn walls and the cedars were missing on the phone; in the editor they all drew.
- *Why (likely, not confirmed on a phone):* a build keeps a shader's instanced versions only for a material saved with instancing on. `ComicFoliage` was only ever made while the game ran, so the build had none; the editor strips nothing.
- *Fix:* `Resources/Materials/ComicFoliage.mat` with instancing on, its shader tied by a fixed id.
- *Rule:* every shader drawn instanced has a saved material with instancing on, in git. What draws in the editor can still be stripped from a build.

**G5. Smoke and fire drew as dots and hard squares (0f301ec, 91dfff9, eef3d45, be32212).**
- *What:* once the car was badly damaged the whole screen filled with dots; the war rig's blast was a cloud of orange dots and stepped bars; debris flew into the camera; the tow rig's smoke and fire stayed hard squares, shaded like a sunlit surface.
- *Why:* the effect material drew smoke's soft edge as a halftone, and the hurt vignette was a halftone reaching nearly to the middle of the wide phone frame; nothing kept particles off the camera; and repainting a wreck (`ModelLibrary.Paint`, `ComicMaterials.Apply`) gave every renderer under it the car-body material, its smoke and fire included (A7).
- *Fix:* soft smoke and flame textures made in code; particles fade near the camera and are capped in size on screen; a smooth, lens-like hurt vignette; `ComicMaterials.Apply` paints model meshes only.
- *Rule:* a call that paints "everything under this object" names the kinds of renderer it means.

**G6. Sky through every opening once the ink outline went off (1ec31d5).**
- *What:* from low behind the Kestrel's front wheel, sky showed through the top of the wheel well.
- *Why:* with the ink outline off, every model fell back to a simpler version of `ComicToon` that doesn't draw a model's inside. The ink outline had been drawing the inside dark all along, which hid every opening into a Meshy shell.
- *Fix:* the outline's pass now draws the inside in near-black, fogged (`ComicMaterials.InsideFaces`).
- *Rule:* rule 7. Before turning a feature off, find out what else it was doing.
- *Covers:* on at Medium and High; off at Low for the frame time, so the Low tier draws no insides.

**G7. White edges and white bands on plants (541cbaf, 7af3d27).**
- *What:* the far verges stood up as a white band, and leaf, blade and plant edges came out white.
- *Why:* the plant pictures were divided by their see-through amount (alpha) twice; Blender's colour already had it taken out.
- *Fix:* every plant picture keeps Blender's colour as it is; all grown models were rebuilt.
- *Rule:* know how each picture stores its see-through edges, and divide by alpha once at most.

**G8. Patterns that showed their grid or seam (4220018, 6467ed3, 80c104b, 5ad4cd6, c7d6545, 98360c9).**
- *What:* clouds stood up from the horizon as pale streaks; the rocks' baked maps showed black slivers along their seams; the road's stones and the shoulder's gravel were 6 cm squares about 35 px across on the phone; the Milky Way had a straight-edged wedge at one end, then streaks, then a plaid; a tar repair was a hard-edged dark rectangle.
- *Why:* the cloud layer's projection stretched and clamped near the horizon; the bakes' margins were short; one random value per square cell; noise laid on an angle that jumps from 180 to -180 degrees; one flat tone with a knife-sharp edge.
- *Fix:* round stones from a jittered grid, smoothed and fading out under two pixels (`OLD_Stones`); 3D noise on the view direction for the Milky Way (`OLD_SkyNoise3`); bakes filled past their margins; repairs that darken the road and keep its grain.
- *Rule:* check every made-up pattern at the phone's resolution, close up and at the horizon.

**G9. Trees, bushes and corn popped between versions (0a517b7, 0fe9133).**
- *What:* the owner, 30 Nov 2026: "the assets are glitching and re-rendering... Have smooth rendering... I meant the trees, bushes etc".
- *Why:* every plant swapped between its near and far versions outright at fixed distances, and whole 384 m cells appeared at once at their reach; the level's own plants swapped the same way.
- *Fix:* across a band of distances both versions draw and the leaves dissolve one into the other; each plant fades in over the last fifth of its reach; the level's plants are drawn with the scenery. In the checker's drive, frames with a visible change went from 239 of 540 to 39; the band then narrowed from 30% to 20%.
- *Rule:* nothing appears or swaps in a single frame where the player can see it.

**G10. Still frames drew the land bare (8c27bce).**
- *What:* the end-of-page panel, the pause menu, a failed run and the salvage check showed the land with no corn, grass or trees, in the game itself and not only in the capture.
- *Why:* the scenery is queued afresh every frame, and those paused screens didn't queue it.
- *Fix:* a paused `DriveSession.Update` holds the scenery (`WorldView.Hold`).
- *Rule:* check every paused and frozen screen, not only driving.

**G11. The grader's dust never showed, then walled off the road (ddb2436, 56c7e64, a0a24b1, de2cb98).**
- *What:* the grader's blade dust and ripper spoil never showed; then the dust was a faint mid-brown wisp, darker than the sunlit road; then the spoil stood as a 2 m wall behind the claws, over the road the player follows.
- *Why:* an effect starts empty, and an empty one has no size to be seen by, so Unity paused it before its first puff. The dust came off the blade's end, inside the rammed car, and was dropped on the road while the grader drove on at 18 m/s.
- *Fix:* vehicle effects always run; one dust system along the whole blade, moving with the grader; paler, fuller dust; the spoil a quarter lighter.
- *Rule:* rule 4. See an effect in Unity beside what it comes off; it never stands over the road the player needs.
- *Covers:* every effect in the game, from 12 Dec 2026: the always-run setting moved from `VehicleView` into `ComicMaterials.UseEffect`, which sets up every effect (the cars' exhaust, smoke, fire and dust; the blasts, debris and smoke screens in `EntityViews`; the tornado's dust; page 3's rain). Not yet seen in Unity for the blasts and the tornado's dust.

**G12. Values left over from an earlier look (98360c9, d69d869).**
- *What:* a saturated blue strip along the night horizon; a moon hanging over page 7's dawn panel.
- *Why:* the night's far hills were still the indigo of the violet night the look test had taken out; the blend between two looks (`Palette.Lerp`) kept the night's moon and print table to the end of the shift.
- *Fix:* the far hills near black and a little cool; what can't blend switches halfway.
- *Rule:* when a look changes, search for every value that belonged to the old one.
- *Then (15 Dec 2026):* the cloud kind was one of the values switched halfway, and that showed. The checker's Unity dawn drive on page 7 at beb05cc found a full layer of pale streaks appearing in about a second, between 2,783 and 2,816 m, across a sky that had only stars. The night's wisps (cover 0.14) became the dawn's broken layer (0.52) at once, already a third covered. Now, when two looks have different kinds of cloud, the first thins away to clear sky by halfway and the second gathers from it (`Palette.Lerp`; a cover under 0, -1.5, lifts the shader's threshold above the noise's top). Two clouds that can't be blended shouldn't swap in a frame: fade each through nothing. In the preview at 2,500, 2,783, 2,816, 3,000 and 3,200 m, the sky is clear at the switch and the dawn layer forms after it. Not yet seen in Unity: the dawn drive from 2,250 m.

**G13. Ruled lines across the mesas and buttes (14 Dec 2026).**
- *What:* in the owner's picture of page 5's start, the far mesas were striped in hard bands. After the horizon was fixed, the Unity check found thin, hard, evenly spaced dark lines still drawn across every face of page 8's buttes, like contour lines.
- *Why:* two shaders painted rock strata as regular patterns. The horizon's strata, gullies and talus were noise whose finest layers were smaller than a pixel through the side camera's 34-degree lens, and aliased into stripes. Page 8's buttes are terrain, not horizon: `ComicGroundPaint.cginc` drew a hard dark ledge every 3.4 m of height on all steep rough ground, which read as ruled lines from any distance.
- *Fix:* `ComicHorizonPaint.cginc` fades each layer of detail out as it gets finer than about three pixels (`OLD_HKeep`, from `fwidth`), keeping its average. `ComicGroundPaint.cginc` paints the ground's strata as beds of uneven thickness (2 to 8 m) that grade into each other, dip and thin out along the cliff, faded the same way.
- *Rule:* nature has no ruled lines. Any detail painted in a shader is irregular and fades by its size on screen; check it through the narrowest lens that sees it, and look for the same pattern in every shader before calling it fixed.
- *Covers:* every page's horizon and every steep rough slope. Seen in the preview for page 8. Not yet seen in Unity after the ground fix.

**G14. Headlights washed nearby cars white (14 Dec 2026).**
- *What:* in the owner's night video (page 7), raiders ahead were lit cream, and a gang car's lamps behind lit the player's blue Coronet white up to its seats.
- *Why:* each headlight was a round spot that lit everything in its cone alike, and its falloff gave a car 5 m ahead five times the light of the road 20 m on.
- *Fix:* `VehicleView.LowBeam`: a dipped beam as the spot's cookie, cut off just under the lamp's height, strongest just under the cut-off toward the road far ahead, and half a percent above it (the European rules allow 0.4 lux just over the cut-off, and a good lamp is 30 lux or more at its brightest). At 1.5% the boot was clean, but a wall 5.6 m ahead showed a dome above the cut-off at a quarter to a third of the beam's brightness: the screen's gamma shows a little light as a lot. When the Unity check of a963e65 still saw the boot lit, the cookie was turned over (2b8cf79) on a guess about Unity's light matrix, and that made it worse: the beam then lit everything above the lamps, a full round patch on a wall 5.6 m ahead with no cut at all. A test cookie settled it: with only its rows 0-63 on, it lit the lower half of the wall with a level top edge, and a notch in its columns 0-31 fell on the car's left. So row 0 is the foot of the beam and column 0 its left, as first drawn; the beam is back that way up. Turned back (a401fa1), the Unity check found a sharp, level cut-off at the lamps' height, and a gang car behind added only +11 to the Coronet's boot, against +70 before.
- *Rule:* a lamp is shaped like the real one before it is made brighter or dimmer. Settle which way up Unity projects a texture with a test pattern before turning it over, not by reasoning about its matrices.
- *Covers:* every vehicle's headlights. Seen in Unity on 13ad125: on the wall above the cut-off a third of what 1.5% gave; a gang car behind adds +4 to the Coronet's boot and lights its bumper and lower wings; a raider 8 m or 20 m ahead is not washed cream. Its lower body was hidden by the Coronet from the chase camera, so that part is unseen.

**G15. A wall of blocks along page 2's corn (d8d6957).**
- *What:* side-on on page 2, the far cornfields and weed runs stood as a row of light and dark blocks, read at first as hay bales in a wall.
- *Why:* their far cards' normals were bent out from each clump's crown, as a tree's are, so each card was lit as a ball: one half to the sun, the other in shade, a stripe per clump.
- *Fix:* `impostor(..., canopy=True)` in `tools/blender/r66_trees.py`: a field's or a run's cards point their normals straight up, so a field is lit as one surface. Rebuilt corn_patch, verge_grass, grass_tuft, prairie_grass and grass_tuft_prairie.
- *Rule:* a model that stands in for a mass (a field, a hedge, a run of grass) is lit as that mass, not as its parts. When something reads wrong, find which model it is before fixing what it looks like.
- *Covers:* every page's far corn and grass. Seen in the preview for page 2. Not yet seen in Unity.

**G16. White lines ruled across the wet fields (1015507).**
- *What:* the first water in page 3's furrows drew as white hairlines across the far fields, and near by as a zebra crossing.
- *Why:* each furrow's water was a line a third of a furrow wide, kept sharp until a furrow was one pixel apart, and the grey sky in it at a grazing angle is nearly white; unbroken down the furrow, it was ruled.
- *Fix:* `OLD_PaintGround`: the lines give way to their average while the furrows are still a few pixels apart, each line is broken into pools a few metres long, and the pools are muddy and rippled (`OLD_GroundWater`: three-quarters of a mirror, a little rough).
- *Rule:* any repeated thin bright feature fades to its average before it is a pixel or two wide, and nothing natural runs unbroken down a field.
- *Covers:* pages 3 and 4 (the wet pages). Seen in the preview. Not yet seen in Unity.

**G17. The land pale as snow in Unity (14 Dec 2026).**
- *What:* in the Unity tour, the land was far paler than in the preview, and most of all in dim light. Page 6's night land measured L* 30 against the preview's 6. Page 7's pavements were white, page 8's red canyon walls and desert floor were cream, and page 5's evening ground was frosty grey. The road, the cars, the buildings and the far horizon looked right.
- *Why:* `Shader.SetGlobalColor` passes a colour's numbers through unconverted (only a material's colours are converted to linear). So every global colour (the ambient, the shadow tint, the fog, the sky's reflections, the lane lines and the land's own colours) reached the shaders as its sRGB numbers. At night the ambient was seven times too strong, and with the rim of sky light it lit the land more than the moon did. The models, the road and the horizon take their colours from their vertices, which each shader converts itself, so only their light was wrong, not their paint. The checker's land_bright test (52fe7df on diag-grass-capture) showed it: the ground photos, the headlights and the post effects made little or no difference, and turning the ambient off took the night land from L* 30 to 8.
- *Fix:* `ComicMaterials.Linear` and `SetGlobalLinear`: every global colour is linear (rgb, its alpha as given), set by `SetGlobalLook` and `LandPainter.Bind`. The horizon's sun colour, which was sent as gamma so that a conversion that never happened would give linear, is now sent linear. The unused `_OLD_PaperColor` global is gone.
- *Rule:* send every colour a shader reads as a global as linear numbers with `SetGlobalVector`, never with `SetGlobalColor`. When Unity and the preview disagree in brightness, switch the parts off in turn in Unity (sun, ambient, lights, photos, post) and measure, before retuning the art.
- *Covers:* every page and everything lit (ComicGround, ComicRoad, ComicToon, ComicFoliage, ComicWater, ComicHorizon's sun and fog). Seen in Unity (tour4, 14 Dec 2026): page 6's night land L* 14 to 24, page 4's road 10.

**G18. Black blobs in every far plant's picture (14 Dec 2026).**
- *What:* the far corn's top edge had a row of black blocks along its tassels, and the far cottonwood, dead tree, cedar, bush and grass tufts had black blots in their crowns. On the far fields they showed as dark specks.
- *Why:* the far picture is rendered in Cycles through every card of the near model, and the clear parts of a card are a see-through shader. Cycles stops after 8 see-through surfaces by default and returns opaque black. Across the corn's eight rows of crossed cards, or a crown's clusters, a ray passes more than 8.
- *Fix:* `render_impostor` in `tools/blender/r66_trees.py` sets `transparent_max_bounces` to 256. The nine plants were rebuilt, and none of their far pictures has a near-black opaque pixel now.
- *Rule:* after baking a picture through alpha cards, count its opaque near-black pixels. There should be none.
- *Covers:* corn_patch, verge_grass, grass_tuft, prairie_grass, grass_tuft_prairie, bush, tree_cottonwood, tree_dead and tree_cedar. Seen in the preview. Not yet seen in Unity.

**G19. Corn floating over the sky in the preview, and dark blocks in it (14 Dec 2026).**
- *What:* side-on at page 2's Vermilion hairpins (2391 m), the far leg's corn and verge stood in the air with sky under them, and the corn wall was striped with hard dark blocks.
- *Why:* the preview differed from the game in three ways. It built the strip of ground beside the road only along the car's own stretch (220 m behind to 900 m ahead), while `WorldView` also builds every stretch within 480 m of the camera; the land's tiles leave a hole for that strip, so the other leg's ground was missing. Its shadow map is a long column down the sun, so with a low sun the far corn's crossed cards shadowed each other 200 m out, where the game draws no shadows (`GraphicsTier`: 80 m on High, 50 m on Medium). And it changed a plant's version at 10 and 35 heights, the game's numbers before 30 Nov.
- *Fix:* `tools/preview/Program.cs` builds the road chunks `WorldView.Tick` builds; `look/common.hlsl` ends the shadow at 80 m, faded over its last fifth; `render_look.py` picks versions as `SceneryView` does (14 and 45 heights; a model under a thousand triangles whole to 50 heights).
- *Rule:* when the preview shows something the game might not, check the preview against the game's own code first. Each rule the preview copies names the game's code it copies, so it can be checked again when that code changes.
- *Covers:* the preview, every page. Page 2's far leg now stands on its ground, and its corn wall is lit evenly.

**G20. Black undersides, black cars and black nights once the colours were right (14 Dec 2026).**
- *What:* in Unity's tour after G17's fix, everything that faced away from the sun went near black: page 8's shrubs were yellow caps on black balls, the Pontiac's side on page 2's dawn stretch and the Coronet's tail on pages 6 and 7 were black shapes, page 4's wet road was L* 4 against frame 4's 29, page 5's land L* 6 under an L* 52 sky, and page 6's night middle L* 4 against L7's 10.
- *Why:* two things. The light from below (`_OLD_AmbientGround`) was a fixed dim fill that took no account of the sun: sunlit ground throws a great deal of light back up onto what stands on it, and a red canyon floor lights its shrubs and cars red from under. And the night, page 4's storm and page 5's dusk had been tuned in Unity while the fill was sent unconverted, three to seven times too strong; sent right, they were tuned for a light that was no longer there.
- *Fix:* `ComicMaterials.SetGlobalLook` adds the sun thrown back up by the ground (the ground's colour times the sun's, times its strength and height) to the light from below; the preview does the same. The ground's own shade faces up and takes none of it, so the measured looks stand. The night is the moon 0.36, the fill #5A5E68 and the film 1.2; page 4's fill #6E7472, its sun 0.6 and its film 1.25 (preview land L* 31, road 19, car 23, sky 32 against frame 4's 32, 26, 24, 28); page 5's #7A84B4. Each is in `Palette.cs` with what it was measured against.
- *Rule:* after fixing how a value reaches the shaders, list every value that was tuned while it was wrong, and tune each again against its reference. Light from below should come from what is below.
- *Covers:* every lit model and plant on every page; the night (pages 6 and 7), page 4 and page 5. Seen in the preview. In Unity (tour4, 14 Dec 2026) the night land is lit, but the Coronet on page 6 is still L* 2: the moon was in front of it (G28).

**G21. White blots and white bars on the rain pages (14 Dec 2026).**
- *What:* in Unity's tour, the Kestrel's rear window on page 4 carried a white blot, and on pages 3 and 4 raindrops passing the lens stood as thick white bars, some half the screen tall.
- *Why:* the blot was the sun's highlight: glass is so smooth that a small sun makes a pinpoint as bright as the shader allows, but under a storm the sun is lost in cloud and is a broad light, with no pinpoint to give. The bars were drops a metre or two from the lens, drawn with the debris chips' material, which only fades what comes within 0.6 m.
- *Fix:* each look says how far its sun is lost in cloud (`LookPreset.SunSoft`, `_OLD_SunSoft`); the sun's highlight on anything is at least that broad (`ComicLight.cginc`). The storm's is 0.6, the rain's 0.5, a clear sky's 0. Rain has its own material, `ComicMaterials.FXRain`, gone within 2 m of the lens and faint to 7 m.
- *Rule:* a highlight is a picture of the light: a light hidden in cloud makes broad highlights. Anything that falls past the lens fades out before it gets close enough to fill the frame.
- *Covers:* every shiny surface on pages 3 and 4; the rain on both. Seen in the preview (the glints are gone). The rain is not drawn in the preview. Seen in Unity on page 4 (tour4b, 14 Dec 2026): the bars by the lens are gone and the road is L* 10, from 2.8.

**G22. The preview drew the bridges from behind (14 Dec 2026).**
- *What:* in Unity's tour the Chain of Rocks truss on page 3 was near black (L* 1.4); the preview drew it mid grey (L* 31) and so gave no warning. Everything else in the same frame matched within a few L*.
- *Why:* the bridges are two-sided quads in Core's winding, which is Unity's. The preview's GL front face is set for the baked models, which are wound the other way, so it culled the face toward the camera and drew its back twin, whose normal faces away: no sun, the wrong side's fill, and the full rim light. Mirroring z for GL doesn't change a triangle's turn on screen, so the setting that suits one source is wrong for the other. Unity was right: steel of sRGB 0.25 is near black under the rain's fill light.
- *Fix:* the preview turns each bridge triangle before drawing (`render_look.py`), and the steel is repainted to frame 3's blue-grey, sRGB (0.6, 0.63, 0.66) (`BridgeFrame.Steel`).
- *Rule:* when the preview and Unity disagree on one kind of mesh only, suspect how that mesh reaches the preview (its winding, normals or material) before the light. Check a two-sided mesh in the preview from the side that should be lit.
- *Covers:* page 3's truss and rails; page 1's Skyway parapets, which the preview had drawn from behind as well. Seen in the preview (truss L* 3 before the repaint, matching Unity; then mid grey). Seen in Unity (truss check, 14 Dec 2026): the truss is L* 13 in the middle, from 0.6; page 1 is unchanged. The rails, then paler than the truss, now share its paint: seen in Unity (diag/g5, 14 Dec 2026), both railings blue-grey with the truss at 3240 and 3960 m.

**G23. Grass laid over page 5's road (14 Dec 2026).**
- *What:* in Unity's tour, page 5's trackside camera at 1144 m looked down on a road crossed by big grass triangles with straight edges, one under the car, the centre line running under them.
- *Why:* the land's tiles leave a hole along the road, where the strip beside it is drawn, except past the road's ends. Earlier the same day, to close the sky seen through the hole at page 5's start (a963e65), "past an end" became "beyond the end's plane". Page 5's road is a loop that comes back east beside its way out, so the plane of its end took in 62% of the road: there the tiles were drawn whole, and the land showed through the road wherever it rose above it.
- *Fix:* a point is past an end only where that end is the road's nearest stretch and the point lies beyond it (`LandTiles.PastEnds`, from the nearest road sample's `MainS`). The preview gained a `bend` view, SideRig's trackside camera, which showed the fault and its fix.
- *Rule:* a test of "before the start" or "past the end" must ask which stretch of road is nearest, never a plane or a distance alone: roads loop, double back and run beside themselves. Check a change to the land's hole from a camera that looks down on the road.
- *Covers:* page 5 (62% of its road); page 2 had 4 points of 1,098 taken; the other pages none. Seen in the preview. Seen in Unity (diag/g5 on 4a2089d, 14 Dec 2026): at 1144 m the grass across the road is gone and the road is one band of asphalt.

**G24. Grass growing on page 3's bridge (14 Dec 2026).**
- *What:* in Unity's tour, tufts of dry grass stood on the Chain of Rocks deck, between the lane and the railing, where the bridge crosses dry land (page 3 at 3960 m).
- *Why:* the verges are planted the length of the road, a few metres out from the shoulder, and kept off water, towns and props, but not off bridges. Out there the deck is still wider than the road, so the tufts stood on it.
- *Fix:* `Verges.Plan` plants nothing where `Landscape.BridgeAt` finds a bridge. Each piece is still drawn from its random sequence, so the grass past a bridge stays where it was.
- *Rule:* anything planted along the road asks whether that stretch is a bridge, as it asks about water and towns.
- *Covers:* every page's verge grass, tufts, fence-line trees and stones along a bridge (page 3 had 9,588 tufts and 868 tall grasses along its bridge). Seen in the preview. Seen in Unity (diag/g5 on d4682ae, 14 Dec 2026): page 3's deck at 3960 m has no tufts.

**G25. Page 1's road nearly black in the golden hour (14 Dec 2026).**
- *What:* in Unity's tour, page 1's road by the car was L* 0.3 to 1.2 under an L* 67 to 74 sky, at 368, 1012, 2530 and 3312 m. Frame 1's road is 37 and its car 22; the other pages' roads were 3 to 48.
- *Why:* with the sun 4 degrees up and the corn's shadow across the road, the road is lit by the fill alone, and page 1's fill, #7E6E78, had been tuned before the globals went linear (G17). Pages 4 to 7 were retuned for that; page 1 was missed.
- *Fix:* page 1's fill in `Palette` ("chicago") is #CAB0C0, the same lilac 1.6 times as bright. In the preview the near road went from 3 to 15, the road further on from 7 to 26, the car from 17 to 22 and the corn's shade from 15 to 32.
- *Rule:* when a global changes how light is sent, re-measure every page's look, not only the ones that look wrong at the time, and compare each with its colour-script frame.
- *Covers:* page 1. Seen in the preview. Seen in Unity (diag/p1fill on 91da602, 14 Dec 2026): the road just beyond the car 27 to 30 from 7 to 10, beside the car 16 to 22 from 3 to 6, the boot 12 to 20 from 8 to 15, the sky unchanged, the sunlit walls still gold. A fill 1.8 times the old one (#E3C6D8) was tried there too and washed the road, the sidewalks and the shaded walls into one lilac, so #CAB0C0 stays. The road still darkens toward the frame's bottom edge (L* 20 to 4 in Unity, 23 to 10 in the preview): near the lens the asphalt shows only its own colour, where further off it catches the bright sky, as real asphalt does at a low angle.

**G26. Main Street stores standing 14 to 20 m apart (14 Dec 2026).**
- *What:* in Unity's tour, page 1's town showed big bare side walls to the road (368 m). Measured over the towns, no two buildings stood closer than 3 m: downtown stores in Springfield and Santa Monica stood 14 to 20 m apart, where `TownPlan` lays them 0.5 to 3 m apart.
- *Why:* each building's lot was a circle as wide as its longest side plus a metre. An 8 m store 18 m deep kept every neighbour about 19 m off, so the next store in the row failed, the row moved on 6 m and tried again, and the Main Street came out as single stores with gaps.
- *Fix:* a lot in `TownPlan` is the building's footprint, a rectangle 0.25 m bigger all round, and lots are tested side against side. A house's yard tree keeps 1.5 m round its trunk, and the next house is built round it. Downtown stores now stand a median 1.8 to 2.2 m apart, and no two footprints overlap. The towns have more buildings (page 9: 1,038 from 792; Springfield: 544 from 402; page 1: 198 from 171).
- *Rule:* test a footprint by its shape, not a circle round it, wherever things are meant to stand close together.
- *Covers:* every town (pages 1, 7 and 9, and Springfield). Page 1's South Side is not a downtown, so its gaps of 4 to 14 m stay, and the stores' side walls show there and at every block's end (see the store models). Seen in the preview. Seen in Unity (diag/towns on 003ff78, 14 Dec 2026): page 1's brick stores stand together at 368 m, and Santa Monica's blocks stand shoulder to shoulder at 3,800 m.

**G27. Bare side walls on the stores (14 Dec 2026).**
- *What:* in Unity's tour, page 1's stores showed the road side walls of plain brick or render, 16 to 22 m long with nothing on them, the biggest blank shapes in the town.
- *Why:* `store()` in `tools/blender/r66_town.py` built the sides as party walls, as if a neighbour always stood against them. A small town has gaps between its shops, and every block ends at a cross street, so the sides show.
- *Fix:* each side wall has the parapet stepping down toward the back in two steps over the roof's fall, a shop window round the front corner with its kick plate, a high storeroom window, a side door toward the back, the upper floors' windows (built the cheap way, since they are seen from further off), and a downspout with its leader head down the back corner. The six stores built by `store()` were rebuilt: store_brick, store_buff, store_corner, store_low, stucco_shop and stucco_block. Each has about 1.7 to 2 times the triangles it had (store_corner 2,206 to 3,826) and is 0.28 m wider over its downspouts, inside its lot's margin.
- *Rule:* model every face of a building that a gap or a corner can show, and look at the town from the road, not only at the building's front.
- *Covers:* the stores on pages 1 and 9 and in Springfield. The houses, the church and page 7's adobe were not changed. Seen in the preview (page 1 at 368 m). Seen in Unity (diag/towns on 003ff78, 14 Dec 2026): the brick store's side shows its upper windows, storeroom window, side door and downspout; from the chase camera the parapet's steps read only as a slight drop. The six models import with no warnings.

**G28. The Coronet black from behind at night (14 Dec 2026).**
- *What:* in Unity's tour, the Coronet seen by the chase camera on pages 6 and 7 was L* 2, a black shape on lit land, where L7 has its car at 35 to 45 over land at 10. From the side it read well.
- *Why:* the night's moon stood ahead of the car on both pages (37 degrees up, toward +z, the way both roads mostly run), so the camera behind it saw only the unlit tail. One moon fixed in the world can't suit every view of a road that turns: page 6's road runs north for 88% of the page, then back south-west for its panel, where June's camera stands on the car's right.
- *Fix:* the night's moon (`Palette`, `TimeOfDay.Night`) stands behind the car, which lights the tail on four fifths of page 6's road before its panel and of page 7's before its dawn. Page 6 eases the moon round over the switchbacks, 3,900 to 4,400 m, after the long lens at 3,700 m, to stand behind the panel camera (`LookTo = "caprock_panel"`). That is the same easing page 7 uses for its dawn, and the moon is never in the chase camera's or the panel's view while it moves. The preview now eases the look along the page as the game does (`tools/preview/Program.cs`). In the preview the boot's middle went from L* 7 to 9 to 15, and page 6's panel flank from 5 to 16, lit as frame 5 has it.
- *Rule:* place the key light for the views the player sees most (the chase camera behind the car) and for the page's panel, and check both on every stretch of road that turns.
- *Covers:* pages 6 and 7 (page 7's panel is at dawn, lit by its own sun). Seen in the preview (page 6 at 1,144, 4,100 and 4,450 m chase and 4,800 and 5,150 m panel; page 7 at 968 m). Seen in Unity (moon check, 14 Dec 2026): the Coronet's boot went from L* 2 to 22 or 23 at page 6's 1,144 and 2,860 m and page 7's 968 and 2,000 m, with the land and sky unchanged; the panel's flank went from 8 to 15. In the middle of the swing, at 4,100 m, the boot is briefly dark (L* 6) as the moon passes round the car's side, and it is back to 13 by 4,450 m. The moon's disc is never in the chase camera's or the panel's view.

**G29. Page 4's supercell a weave of thin streaks (14 Dec 2026).**
- *What:* page 4's storm sky, from the chase camera, was a busy weave of thin wavy streaks with pale gaps between them, where frame 4 has a heavy roof of a few huge, rounded, dark lobes.
- *Why:* the storm's roof was one flat plane of noise 0.9 km up. The chase camera looks along the plain, 0 to 20 degrees up, where a flat plane is seen nearly edge-on: a lobe 1 km across stood a tenth as tall on screen as it was wide. Its cells were small (2.4 km) and lit sharply along every rim, so each lobe drew a pale line.
- *Fix:* in `ComicSkyPaint.cginc`, the storm's lobes hang below its base, up to half its height, found by stepping up through four planes from the lowest. The fair-weather heaps rose the same way until G79 drew them as domes. The cells are 3.6 km and the rims lit more softly. The other cloud kinds draw exactly as before (page 2's sky unchanged to the pixel).
- *Rule:* a cloud layer seen near the horizon needs depth, not only a pattern on a plane: look at a sky from the camera the player has, not from above.
- *Covers:* page 4 (the chase camera and its panel, where the roof now sweeps across the sky in banded shelves, the "mothership" shape real supercells have). Seen in the preview (page 4 at 1,200 and 2,500 m chase, 3,600 m panel). Seen in Unity (storm check, 14 Dec 2026): broad stacked shelves, darker underneath, and no flicker; page 2's sky unchanged. But some lobes ended in a crisp, smooth, pale oval, like a flying saucer. A lobe was chosen by its big shape alone, and its smaller lumps were added after, so where the ray turned to the plane above, the lobe's lumps were cut off along the big shape's smooth outline. Now a lobe fades out before that outline, over the plane above it, drawn behind (`OLD_CloudLayer`). In the preview the saucers at 2,500 m are gone. Seen in Unity (diag/pier on a765bc4, 14 Dec 2026): the saucer rims are gone at 1,200 and 2,500 m, the lobes fading into the roof behind; the shelves still read, softer; five frames 0.5 s apart hold their shapes.

**G30. Page 3's panel looked across fields, not down the Mississippi (14 Dec 2026).**
- *What:* frame 3 looks through the truss at the car with the river behind it, running away between wooded hills. Page 3's panel looked across flat fields and a few trees, and from the deck the river was a band of streaks like ploughed ground.
- *Why:* the river crossed the road 700 m before the panel, so the panel's camera, looking sideways off the bridge, looked over land. The far bank had nothing on it but the floodplain's fields. The look preview drew no water at all, so neither showed until the Unity tour. The water's ripples were laid by the river's width, 7 across any river, so a 620 m river had ripples 90 m across.
- *Fix:* the river is now 1.4 km wide and runs from 3,120 m to the bridge's far end, its bends swinging away from the camera's side. Rivers can have wooded bluffs along one bank (`RiverDef.Bluffs`, `SceneryPlan.BluffWoods`), and page 3's far bank has them. The water's paint is shared (`ComicWaterPaint.cginc`), and the preview draws the same surface (`RiverDef.Surface`) with it. The ripples are in metres, the same size on every river, and fade below a pixel.
- *Rule:* check a panel against its frame for what stands behind the car, not only how the car is framed; and give the preview everything the game draws before judging a view in it.
- *Covers:* pages 1, 2, 3 and 9 (every river and the sea: the ripples, now the Vermilion's size everywhere; page 2's are unchanged in size). Seen in the preview (page 3 at 3,600, 3,900 and 4,100 m chase and high, 4,500 m panel; page 9's panel). Seen in Unity (diag/river, 14 Dec 2026): the water compiles clean and draws on both sides under page 3's truss, its ripples soft and fading with distance with no streaks; in the panel the wooded bluff stands dark green behind the car (flat fields before); page 2's Vermilion is calmer and less glinting; page 9's sea is unchanged. Through page 3's rain the bluffs are faint from the chase camera, clear in the panel. Frames drew faster there (fewer fields of scenery).

**G31. Page 9's pier rails blotched with dark lenses (14 Dec 2026).**
- *What:* in page 9's panel, the pier railing behind the car, lit from behind by the sunset, drew pale with long dark lens-shaped blots on every rail, like a stretched texture. The Kestrel's door and the Stratos's flank had softer dark smudges of the same kind.
- *Why:* not the texture: lit in Blender with the same colour and normal maps, the rails are clean. A Meshy model's shading normals are smooth, straying 40 to 70 degrees from its faces (page 9's pier: half its corners more than 39), and its normal map is baked to cancel that, in MikkTSpace's frame (the face's uv directions, squared to the shading normal). ComicToon built its frame from screen derivatives by Schueler's method (2013), square to the shading normal alone, so where the normal leaned far from the face the frame leaned and stretched with it, and the map's correction no longer cancelled the lean. A flat normal map took the blots away, which pointed at the map's frame.
- *Fix:* `OLD_NormalFromMap` (`ComicLight.cginc`) builds MikkTSpace's frame per pixel: the face's u direction from the screen derivatives, squared to the shading normal, the bitangent N x T, turned over where the uv is mirrored. Meshes still carry no tangents. The guard for faces whose uv doesn't change stays.
- *Rule:* a normal map is only right in the frame it was baked in. Check a model's lit look against Blender's (which uses MikkTSpace) before blaming its texture.
- *Covers:* every textured model on every page (the Meshy cars, cast, props and the pier; the part-built buildings' derived maps, whose normals lie on their faces, are unchanged). Seen in the preview: page 9's panel (the blots gone, the rails dark against the sunset as Blender draws them), the Stallion from behind on page 4 (its bumper's edge now catches the light), the Kestrel on page 5, the Coronet on page 7 and the Stratos on page 8 (the smudges gone). Seen in Unity (diag/pier on a765bc4, 14 Dec 2026): no dark blots on the Stallion, Kestrel, Coronet or Stratos; the Kestrel's lower door lost a dark mottle; no seams or facets, lamps and chrome still read.

**G32. Page 9's pier out of scale with the road (14 Dec 2026).**
- *What:* in page 9's panel the pier railing behind the car stood twice the car's height, with lamps 10 m tall, and hid the sea that frame 9 has behind it. Under the road, pale plank ends stood up through the tarmac in wedges, and on the ramp down from the bluff the level timber sections stood up to a metre through the sloping road. The fan palms by the ramp read as folded paper stars.
- *Why:* the Meshy pier model is fitted to the road's 16 m width, which made its railing 3 m tall and its lamps 10 m. Its deck height was taken as the middle of the most common 0.25 m band of up-facing faces, but the warped planks rose up to 0.24 m above that. The sections were placed level at the road's height at their middle, and the ramp falls about 2 m over each 48 m section. The palm had 15 to 22 fronds on 1.7 m stalks, each a fan of alternately long and short fingers, standing apart round the crown.
- *Fix:* `meshy_import.py` cuts everything above the open section's deck (`pier_deck_open`), and the deck height is now where 99% of the deck's upward area lies below (the plank tops). `BridgeFrame.Timber` draws the railing at a person's scale on the far side (`BridgeDef.RailSide`, `RailOut`): posts 1.1 m tall every 2.4 m, a cap rail and two boards, and an iron lamp every 24 m. Props can lean along the road (`PropPlacement.PitchDeg`, drawn by `WorldView` and the preview), and `LevelKit.Sections` leans each section from end to end and lowers it where the road sags under that line. The panel camera is closer, higher and narrower (16 m, 3.6 m, 58 degrees), and the end platform starts further back so open sea lies to its right under the sun. The palm has 22 to 30 fronds on 1.1 m stalks, each a blade joined for half its length and split beyond into narrow drooping segments, and a pleated skirt widest under the head.
- *Rule:* measure a bought model against the road and a person before placing it, and set a model's height from its highest surface, not its middle. A level model laid along a road must follow the road's slope.
- *Covers:* page 9's pier and every fan palm (pages 9's boulevard and coastal towns). Any prop can lean now; only the pier sections do. Seen in the preview: page 9's panel at 5,199 m and the side camera from 4,450 to 5,080 m (the ramp's planks are under the road), the chase at 4,000, 4,560, 4,700 and 4,900 m. Seen in Unity (diag/pier on a765bc4, 14 Dec 2026): the pier at road scale, a waist-high three-rail railing behind the car, the sea's sun path between the rails in the freeze, the palms dense fan heads with a brown skirt; render time 7% lower on the same frames.

**G33. Page 9's beach was grass, and a palm stood in front of the panel (14 Dec 2026).**
- *What:* south of the pier, golden grass and cottonwoods ran down to the water's edge, the Pacific met the land in a hard line, and the bluff behind was a smooth, bare 0.45 ramp. At 4,450 m a pale slab filled the left of the Panel Run's frame.
- *Why:* the sea was a river 6 km wide, so its banks were a river's: 12 m of rough ground, then the land. Nothing painted sand, the water had no surf, and nothing stood on the bluff. The slab was a boulevard palm's trunk on the panel camera's side of the road, 9 m from the lens. Moving the beach's back to the pier's start then made a wall: the road holds the land up to its own height until the pier begins, and just past that the land fell 12 m straight to the sand.
- *Fix:* the sea's `Banks` is now its beach. `RiverDef.ShoreRise` rises 1 in 13 from the water, flattens 3 m up (`BeachRise`), then the bluff climbs at 0.7 (`BluffSlope`, under the 0.8 that `CoreTests.TheLandNeverStandsInWalls` allows), its foot wandering 12 m in bays and spurs away from roads. Page 9 puts the bluff's top where the pier leaves it. The ground paints sand on rough ground under 3 m above the sea (`OLD_PaintSand`: ripples, a wrack line, wet sand that mirrors the sky), and the water draws surf (`OLD_Surf`: breakers with trailing foam, a pale foam zone where single breakers would be under two pixels). Scenery and river trees keep off the beach (`Landscape.OnBeach`). A row of tall fan palms stands 5 m back from the bluff's edge for 1.4 km each side, as Palisades Park has. Six lifeguard towers stand on the sand facing the sea (`lifeguard_tower`, built in `route66_kit.py`, 892 triangles), one 42 m from the pier where the chase camera sees it. `LevelDef.ClearPanelView` drops every prop between the road's edge and the panel camera from 40 m before the Panel Run.
- *Rule:* nothing stands between a fixed camera and the road it frames. A coast needs a beach, a surf line and a shoreline profile; a river's bank won't do. A wide, plain stretch of ground needs one thing of known size on it, or it reads as a sheet. Where a road holds the land up, any carve next to it must meet the road's height.
- *Covers:* every page's Panel Run. It also removed page 4's fence on the camera side (14 m out, at the 1.3 m-high lens), page 8's last 80 m of barrier, and page 9's palms and street lights by the ramp. The beach, surf and bluff are page 9's only. Seen in the preview: page 9's side camera at 4,450, 4,560, 4,600 and 4,680 m, the chase at 4,540 m, the high view at 4,620 m, and the panel at 5,199 m. Seen in Unity (diag/beach on 85c160c, 14 Dec 2026): sand where the grass was, rippled from the side camera, three lifeguard towers along it, a soft foam band at the water's edge, no palm in front at 4,450 or 4,540 m, no white specks. From the chase camera the sand at a grazing angle is a plain mauve-beige sheet and the surf hard to see. Fixed in the preview the same day: hummocks a few metres across for the low sun to rake, churned patches, damp sand below the last tide, two older high-water lines and a truck's ruts, placed in metres from the water (the beach's height curves, so lines placed by height bunched up); not yet seen in Unity.

**G34. Page 1's panel looked out over farmland, where frame 1 has a city (14 Dec 2026).**
- *What:* from the top of the Skyway, the panel showed open green fields between the bridge and the skyline, and a wall of corn along the expressway. Frame 1 has brick streets from the bridge to the towers.
- *Why:* page 1's land was the Corn Belt's, with no farms. Only the town strips along the road (the South Side's, 160 m deep) and the horizon's towers said "city"; nothing filled the 0.4 to 3 km in between, and the land's cornfields grew right up to the road.
- *Fix:* `LandDef.CityFrom`/`CityTo` lays a city on the land's own grid (`TownPlan.LayCity`): blocks of a quarter by a half of a section (100 by 200 m), so the section roads fall on its streets, each side a row by neighbourhood (a value noise 800 m across): two- and three-flats in red or buff brick, or bungalows; six-storey blocks with water tanks on the half-mile streets' corners; works and tank farms within 450 m of a river; a park now and then. Six models built in `route66_kit.py`, each under 1,000 triangles whole, so the game draws it whole to 50 heights and then its far version (no gap at the middle distance). `Landscape.CityAt` paints the city's ground as lots and keeps the fields, verges and scenery out; `HorizonPlan.Roofs` puts low roofs, not trees, on the horizon; `Crops` plants no corn on a city page. From above, the ground between the rows was still a bare grey plain, so the ground shader now paints the streets, parkways, walks, alleys and yards on the same block lines (`OLD_PaintCity`), fading the walks to their mix under a pixel or two and the whole to its average far off.
- *Rule:* compare what stands behind the car in the panel with the colour-script frame, band by band: the near ground, the middle ground and the horizon. A city needs its middle ground built, not just its skyline, and the ground between its buildings painted, not left as one colour. One building of a kind on every corner reads as a wall; keep the tall ones to the main streets' crossings.
- *Covers:* page 1 (the only city page). About 6,850 blocks and 2,300 street trees; 0.2 million city triangles in view at the Medium tier. Seen in the preview: the panel at 4,599 m, the chase camera at 300, 1,500 and 3,700 m, and from above. Seen in Unity (Medium tier, 14 Dec 2026, diag/city): the panel's freeze and run have brick flats, water tanks and street trees between the parapet and the towers, with nothing in front of the car. Chase at 1,500 and 2,600 m shows brick rows, porches and tanks that read as buildings, not blocks. 0 exceptions, no missing models. Cost on the cloud's software GPU: 74% more instances drawn (median 4,601) and 26% more render time at the median; not yet timed on a phone. The painted streets cost nothing measurable, but at chase height they're hidden by the verge and the first row, so they haven't been seen in Unity yet. From the drone (diag/frontage, 15 Dec 2026) the strip between the highway and the first streets still carried the Corn Belt's ploughed rows, ruled stripes from above: `Landscape.CropTable` now gives a city on Corn Belt land only mown grass and weedy lots (seen in the preview from the drone at 1,500 m; not yet in Unity).

**G35. Page 2's verge in shards, its field edges in blocks (14 Dec 2026).**
- *What:* the page 2 check found leaf-card shards and hay-bale cut-outs; the Unity tour (tour4) still showed both. Side-on, the grass in front of the car was cut into dark, square-edged pieces. At the hairpins, the far corn stood as rectangles stepped up and down the slope, and the weed runs along the other legs were a planted hedge near by and a row of bales far off.
- *Why:* three causes. The cut that keeps the car in sight through corn (C7) had a ragged edge made of a hash per third of a metre, so it cut cards along square cells, and the side-on camera, 21 m off across short grass, cut a hole in the verge with it that it never needed. The preview didn't copy the cut, so it never showed. Every plant stood level on the ground under its middle, so on a slope a 6 m corn patch's flat foot hung over the ground downhill and its neighbours' feet stepped. And the verge was one model, laid every 2.4 m along the road at one height, so its tall weeds came round on a beat, and each single gap cut it into a square-ended block.
- *Fix:* the cut is in `ComicLeaf.cginc`, shared by `ComicFoliage` and the preview's foliage. Its edge wanders in smooth waves, and it fades out for a camera 10 to 16 m or more from the car. `PlantSlope` shears corn patches and grass runs so their feet lie on the slope, in `SceneryView` and the preview. `Verges` lays the tall runs 1.6 to 3.2 m apart, turned up to 35 degrees, taller and shorter along the road by a value noise, with breaks where it is thinnest and lower runs toward them; the short grass starts a metre past the shoulder, not on the gravel.
- *Rule:* rule 4 and G19: when the preview leaves out something the game does, add it to the preview before judging the look. A random pattern that changes in steps (a hash per cell) draws the cells; anything seen as an edge must change smoothly. A repeated model needs its spacing, turn and size varied by something slower than its own spacing, or it reads as planted.
- *Covers:* every page's corn and verge grass (the side-on pages most); page 5's far row of evenly spaced dark shrubs in tour4, at 3,744 and 4,576 m, was the same verge (its prairie grass) along another leg of the road. The far corn picture's square ends are still there where a field ends. Seen in the preview: page 2 side-on at 348 and 2,391 m, chase at 1,500 m. The darker, flat-bottomed near tufts in the Unity tour, which the preview draws golden, are not explained yet.
- *Seen in Unity* (p2verge, f8ab5fa against 7da5714, 15 Dec 2026): the shards round the side-on car are gone at 348, 957 and 1,652 m, the tufts no longer stand on the gravel shoulder at 1,500 m, and no hole opens in the verge in front of the car. Still there: page 2's far weed runs at 2,391 m kept flat, full-height ends at their gaps, stepping along the slope, and page 5's far row still reads as evenly spaced dark shrubs. The weed runs' gaps were mostly a run left out at random (4% of them), with a full-height run either side: grass verges now break only where the noise says they are thinnest, the runs there falling to 0.3 of their height and coming closer together (`Verges`, 15 Dec 2026; seen in the preview only, which draws the near model at every distance where Unity draws far runs as a picture). Page 5's far row is not yet explained: the prairie grass's far picture may draw too dark and solid.

**G36. The road's cracks drawn as a pen's scribble (14 Dec 2026).**
- *What:* from page 2's and page 4's drone shots, and in the Unity tour's views from above, dark lines wandered over the lanes in big smooth loops, one closing round a patch 10 m across. From the chase camera they ran across the lane in long S-curves.
- *Why:* each crack was where a stretched value noise crossed its middle value. Such a line has no direction of its own: it meanders and closes on itself, which no crack in a road does.
- *Fix:* `ComicRoadPaint.cginc` draws the cracks an old two-lane road has, each as a line with a small jag along it (`OLD_Jag`) and a band of tar sealer: the joint down the middle and cracks along each edge, both in stretches; and cold cracks straight across, about every 8 m, some the whole way and some from one edge part of the way. Each band thins to a pixel and fades by as much when it is finer than one (`OLD_CrackLine`), so far off it doesn't break into specks. The preview gained `drone` and `crane` views, posed by `ShotCamera.Pose`.
- *Rule:* draw a natural feature from how it forms. A crack follows the road's joints and its cold cracks run across it; a noise's contour line follows nothing. Look at the road from above as well as from the chase camera.
- *Covers:* the main road on every page (not the city's streets, `OLD_PaintCity`). Seen in the preview: page 2's drone shot at 150 m and the chase at 1,500 m; from the chase camera the cracks are faint. Not yet seen in Unity.

**G37. A town's frontage was a bare pale apron (14 Dec 2026).**
- *What:* in the Unity tour, page 9's Los Angeles had gravel strips between the lanes and a sidewalk of pale slabs that ran from the shoulder to the buildings, 12 m of it; page 7's ran at an angle to the road on the bends. Nothing told a shop from a house.
- *Why:* the town's ground beside the road was the verge's mask painted as concrete slabs on the land's own grid. The ground knew nothing of the road: not where its edge was, which way it ran, or where the front row stood. The shoulders were the country road's gravel in every town.
- *Fix:* the strip beside the road now carries each point's place in the road's metres (`GroundData.Road`, UV3). `OLD_PaintFrontage` lays a curb, a planted strip, a walk scored across the road, and then a lawn where a house's yard is or a car park with its stall lines, in each town's style (WORLD.md, the towns). Where the edge is town ground (`Landscape.KerbAt`, the same test the shader makes) the shoulders are blacktop to a concrete gutter. Cross streets run in to the curb.
- *Rule:* paint anything that lines a road in the road's own coordinates, not the world's. A town's edge is a sequence of real parts (curb, strip, walk, lot), each with its own width and material, and a lawn or a car park says what stands behind it.
- *Covers:* every town on pages 1, 7 and 9 along the main road (not the back streets or the city's, `OLD_PaintCity`). A page's style comes from its first town, so Santa Monica takes Los Angeles's. Springfield's downtown walk is 16 m wide because its corridor is; it isn't played. Seen in the preview: page 9's chase and high views at 1,144 m, page 7 at 352 m, page 1 at 368 m. Not yet seen in Unity.

**G38. Page 9's river channel was a town street lined with barriers (14 Dec 2026).**
- *What:* the level's comment says "the freeway down in the concrete, walls each side", and the road dips 7 m from 1,820 to 2,150 m for it. In the Unity tour and the preview the stretch was Los Angeles' main street: the curb, the walk, the car parks and the shops ran along it at road level, with two rows of jersey barriers staggered down the shoulders.
- *Why:* the channel existed only as a dip in the road's height. The land round a road takes the road's height, so it dipped with it. The town zone ran from 700 to 3,500 m, so the town was laid along the dip as along any street. The barriers stood in for the walls.
- *Fix:* the land knows the channel (`LandDef.ChannelFrom`, `Landscape.ChannelDepth`). It cuts a level bed and walls at 1 in 2, and it gives the land round the channel the banks' height, so the city doesn't sink. The road there is the bed's concrete. The town stands back past the rim and its path, with no curb or frontage down the channel, and a cross street at each end. The ground and the road paint the bed, the walls and the banks from one shared include (`ComicChannelPaint.cginc`). The barrier rows are gone.
- *Rule:* when a level's words name a place ("the river channel"), build the place: its ground, its walls and what is painted on them. A dip in the road and a row of props only stand in for it. Check that the zones laid over the stretch (towns, verges, frontage) don't contradict it.
- *Covers:* page 9 from 1,700 to 2,280 m. Seen in the preview: chase at 1,690, 1,740 and 1,976 m; crane at 1,690, 1,976 and 2,270 m; high at 1,976 m; drone at 2,060 m; side at 1,990 m. Not yet seen in Unity.

**G39. From the drone, page 3's puddles were ink blots and the town ground a polka-dot carpet (14 Dec 2026).**
- What: a drone survey of pages 2, 3, 7 and 9 showed near-black blobs down page 3's wet lanes, page 9's car parks
  pitted like pumice, and page 7's lots between the adobe a regular lattice of dark spots.
- Why: the puddles were drawn black (the albedo times 0.42 on the already darkened wet road), which only a low eye's
  mirror hid. The car parks' and city streets' blacktop took its tone from the town lot's photo, dirt and all. That
  photo has oil stains a few tenths of a metre across that repeat with its 2 m tile; the drone sees dozens of tiles at
  once, close enough that none of it had faded.
- Fix: puddles only a fifth darker than the wet road round them (still mirrors at a low angle). Town blacktop is the
  road's asphalt photo at the lot's brightness (`OLD_PaintFrontage`, `OLD_PaintCity`). `OLD_GroundPhoto` divides a
  photo's blotches out by its 32x32 mip past arm's reach, and by half close by for a stained photo
  (`GroundPlan.Tile.Stained`).
- Then (15 Dec 2026): page 2's drone shot at 150 m still saw a cluster of oil spots every 2 m over the diner's lot.
  "Past arm's reach" was judged by the pixel's size, and the drone flies low enough that a pixel is 3 cm, so the
  stains were kept by half. A stained photo's stains now also go wherever its tile covers less than about 130 pixels
  square (by its area on screen), whatever the pixel's size. Other photos are unchanged; the chase views of pages 1,
  2, 5 and 9 barely move.
- Rule: judge every ground from the drone and crane as well as the chase camera: repeats, blots and wrong materials
  that a low eye hides show from above. A photo tile's features larger than a tenth of its size will tile visibly.
  Whether a repeat shows depends on how many tiles are in view, not on how fine the pixel is.
- Covers: page 3 drone and chase at 1,500 m; page 7 drone at 1,400 m; page 9 drone and chase at 3,000 m; page 2 chase
  and drone at 1,200 m; page 1 high at 2,600 m; page 2 drone at 150 m. Not yet seen in Unity.

**G40. From the drone, a town's side streets were pale slabs beside a painted highway (15 Dec 2026).**
- What: page 7's drone view showed the cross and back streets between the adobe as flat light-grey strips, without a
  gutter, a curb, a patch or a crack, a different material from the highway they joined.
- Why: they were quads of one tone of their own (WorldView's BuildStreets and the preview's streets.bin), built apart
  from the road and outside its shader, so nothing the road learned reached them.
- Fix: `RoadSurface.AddStreet` lays each street as road: kind 2 plus its half width, as a town's shoulder, so the road
  shader paints blacktop from the middle to a concrete gutter pan and a curb top at each side, with the asphalt photo,
  patches and cracks, and no lines. The game and the preview both build them through it.
- Rule: anything a player reads as road is drawn by the road's own mesh and shader, never by a stand-in of its own.
- Covers: page 7 drone and chase at 1,400 m; page 9 high and drone at 3,000 m. Not yet seen in Unity.

**G41. From the high camera, open country was a map of ovals in flat colours (15 Dec 2026).**
- What: page 9's land past the town was golden grass with smooth-edged ovals of brown chaparral and bare ground in
  it; page 8's red dirt lay on the scrub like spilled paint, its edge a clean curve.
- Why: the ground was picked by cutting one smooth noise, 230 m across, at fixed levels: the cut of a smooth noise is
  a smooth curve, and each ground took over at it all at once.
- Fix: `Landscape.OpenPatch` (and the shader's `OLD_OpenPatch`, the same sum) pushes the noise about by two finer
  ones, 75 and 19 m across, so the edges wander and fray; a push keeps the noise's spread, so each ground's share holds.
  The shader blends each ground into the next over a band either side of its level, bushes and all. The coast's
  chaparral grows thicker than the desert's creosote. Fields keep their sharp edges: a real field's are.
- Rule: a natural boundary is never one contour of one smooth noise. Warp it at finer scales, and let what changes
  across it change over a distance.
- Covers: page 9 high at 3,000 m; page 8 high and chase at 1,500 m. Not yet seen in Unity.

**G42. From the high camera, a town's blocks were bare dirt, then lawn in wiggly blotches (15 Dec 2026).**
- What: on page 9 the houses of Los Angeles stood in a dirt field: each house had a lawn disc 16 m across round it,
  and between the rows was the lot's ground. Once the yards were painted, pale blotches with wavy edges lay in them,
  though the lots are rectangles.
- Why: the ground there is drawn twice. The strip beside the road runs 84 m out past the shoulder, and the land's
  tiles leave a hole for it only to 62 m; between, both lie at the same height and the depth test picks between them
  pixel by pixel, in shapes that follow the relief. Only the strip carried the road's metres, so the yards were
  painted where it won and plain lawn where the tile did. The overlap had been harmless while both painted the same.
- Fix: a lawn behind each house as well as round it (`TownPlan.Build`'s back yard), and the shader's `OLD_PaintYard`
  lays the lots, patios, fences and pools by the road's metres. The land's tiles carry those metres too
  (`LandTiles.RoadPlace`: projected onto the main road at its nearest sample), so where they overlap the strip they
  paint the same.
- Rule: where two meshes overlap, everything the shader reads must agree between them, or the overlap shows as a
  depth fight. When a paint starts to depend on a new vertex value, give it to every mesh that can lie there.
- Covers: page 9 high at 3,000 m; page 1 high at 400 m; page 7 chase at 1,400 m; page 9 chase at 1,500 m. Not yet
  seen in Unity.

**G43. From the high camera, Los Angeles was one town in golden grass, and a flat wall stood on the sea (15 Dec 2026).**
- What: page 9's town along the road was 160 m deep; past it the basin was empty grass to the hills. Once the city
  filled it, a dark band with a flat top lay across the sea's horizon from 3 km up.
- Why: only page 1 laid a city (`TownPlan.LayCity`), with Chicago's brick rows. The horizon's rings sank to 0.5 m over
  the sea's arc but were still drawn there, down to 60 m below the land; seen from above past the 2.8 km far clip, the
  ring stood about 20 m over the water as a wall.
- Fix: three Los Angeles block sides built in Blender (bungalows, apartments over carports, a strip of shops), laid
  by the same grid on the coast with palms for street trees; the horizon gets a layer of low roofs on a city page.
  Over the sea the ring's columns are `HorizonPlan.Open` and the game and the preview leave those faces out.
- Rule: a ring sunk to nothing is not the same as no ring. Where there should be nothing, draw nothing.
- Covers: page 9 high at 3,000 m, chase at 350 and 1,200 m, drone at 1,200 m, crane at 2,600 m; the three models
  from 34 to 40 m. Not yet seen in Unity.

**G44. A whole-kit Blender build rewrote models it had no reason to touch (15 Dec 2026).**
- What: `build_all.py --kit route66`, run in the cloud to list three new models in the kit's manifest, changed every
  model's FBX, many of their textures, the manifest's format, and added normal maps that were never committed.
- Why: the committed models carry later steps (the Meshy swatch retexture, hand fixes) and were built by another
  Blender; a rebuild here does not give them back byte for byte.
- Fix: all of it was put back; the three new models were built with `--only` and their manifest entries added in the
  manifest's own format, then `verify_exports.py --kit route66` (73 models, 0 failed).
- Rule: build only the models you changed (`--only`). Rebuild a whole kit only to change them all, and look at every
  file it changed before you commit it.

**G45. From the drone, the verge grass was a field of asterisks (15 Dec 2026).**
- *What:* in the checker's high shots of page 1 (diag/frontage), every weed and tuft beside the road showed as a small "+" or star.
- *Why:* each plant is two crossed cards standing upright. From straight above, an upright card is a line, so two of them are a cross.
- *Fix:* `r66_trees.grass_run` tips each card's top 16 to 26 degrees along its facing, either way, as a clump's blades fan out from the root. From above, part of each card's face shows, and the plants read as clumps. From the chase camera they look as before, a little fuller. The four grass models (verge_grass, grass_tuft, prairie_grass, grass_tuft_prairie) were rebuilt with `--only`, and their manifest sizes updated in place; `verify_exports.py --kit route66`: 73 models, 0 failed.
- *Rule:* look at a card-built plant from straight above as well as from the side; no card should stand exactly upright.
- *Covers:* every page's verge grass and tufts. Seen in the preview (page 1 from the drone at 1,500 m, page 2 from the chase at 900 m). Not yet seen in Unity.

**G46. From the drone, the oil slick was a black mound with chunks round it (15 Dec 2026).**
- *What:* in the checker's high, crane and drone shots of page 9 (diag/channel on 1ce176d), a flat black shape about 6 m across lay behind the car, with black bits round it, on the channel floor and on the road. It was taken for a mesh with a missing material.
- *Why:* it was the oil slick the test drive dropped. The kit model was drawn opaque and near black (0.018), and reflected little of the sky, so from above nothing showed in it. The print inks anything that much darker than what is round it as solid black, so the whole spread became one flat shape. Seen from above, real oil is nearly black too. What says "oil" is the road showing through where it has spread thin, the darker tide line at its edge, and the sky in it.
- *Fix:* the slick draws with its own shader, `ComicOil`. It is a lit film laid over the road (premultiplied, writing no depth), lit by `ComicLight` as a liquid, with all of the sky in it by Fresnel (seen low, that made it pale: G55). Its surface map's red says how much of the road it hides: 0.93 in the pool at its heart, about 0.6 where it has spread, more along the tide line (`r66_gear._slick`; the kit's build driver now writes a fourth map into red). `ComicMaterials.UseOil` swaps the material when the slick is spawned. Only the oil model was rebuilt (`--only`). The shader check (`tools/shaders/check_unity_shaders.py`) passes; its stand-in AutoLight now defines the neutral shadow macros that Unity's own defines in every ForwardBase pass.
- *Rule:* a liquid is not a dark solid: draw it over what it lies on. Anything far darker than what is round it prints as solid ink, so check dark props from above (G39).
- *Covers:* the oil slick on every page. Checked offline by laying the tile over asphalt and concrete. Not yet seen in Unity.

**G47. From the high camera, page 8's desert was leopard print (15 Dec 2026).**
- *What:* in the checker's Unity shots (batch82, p8_1500_high45), the open desert either side of the road was covered in dark blotches metres across with hard edges, like a leopard's coat.
- *Why:* the scrub was a value noise cut at its middle. Above a share of about half, a cut noise's islands join into a maze, and the cut's hard edge made each blotch a flat shape. The first rewrite, a flat dark disc in every cell, read as polka dots from above, and with a shadow beside it as pits: nothing said the discs stood up. Then three things made ghosts of discs near the road: the ground photo painted over them, their colour came from the blended cover (so in red dirt a bush was the ground's colour), and the verge's paint faded them half out. Last, in the side view, bushes a few pixels across on a butte's foot printed as black specks: the print inks anything that small and darker than round it solid.
- *Fix:* `OLD_Scrub` in `ComicGroundPaint.cginc` draws one bush to a cell, jittered, sized from many small to a few big, thinned by a slow noise into stands and clearings. Each bush is a sphere on the ground, ray-cast along the view (four cells) so it stands up and hides the ground and its own shadow, and along the sun (four more) for its cast shadow. Its colour is `_OLD_CropRow[0]`, the scrub cover's, whatever cover it stands in. It is laid over the finished ground (photo, margin, rock, verge and town), thinned where the verge, town, lawn and rock masks are. A bush under eight pixels across fades out; from 7 to 20 cm a pixel the bushes hand over to their share of the ground (`OLD_ScrubShare`), drawn in a darker olive. `OLD_PaintGround` now takes the directions to the light and the camera (`ComicGround.shader`, the preview's `ground.hlsl`, `check_ground.hlsl`).
- *Rule:* never cut a noise at its middle for scattered things: draw the things, one to a cell. Anything that should stand up must be drawn standing (traced along the view), or from above it reads as a hole or a dot. Take a scattered thing's colour from its own cover, not the blended one, and lay it over everything it stands on. Fade a small dark thing out before it is a few pixels across.
- *Cost:* up to eight bush tests a pixel on open ground close by, none beyond 20 cm a pixel. There is no phone switch for it yet: `_OLD_LandDetail.x` is always 1.
- *Covers:* pages 7, 8 and 9 (open desert and the coast). Seen in the preview: page 8 at 1,500 m from the drone, high, chase and side; page 9 at 400 m from the drone and high; page 7 at 3,000 m from the drone. Not yet seen in Unity.

**G48. Across a hairpin, the far verge grass stood as blocks with flat ends, stepping along the slope (15 Dec 2026).**
- *What:* in the checker's Unity shot of page 2 at 2391 m (batch82, side camera), the verge grass on the road's other leg, about 100 m off, was a row of blocks with square ends, each a step up or down from the next.
- *Why:* from 75 m on, a grass run is drawn as its far picture (three crossed cards). `grass_run` framed that picture to the run's nominal 3.2 m, but its end plants reach 2 m either side of its middle, so the picture cut them off in a straight vertical line at both ends. Each run's picture was a block, and neighbours at slightly different heights on a slope showed as steps.
- *Fix:* `r66_trees.grass_run` frames the far picture to the plants as they stand (their widest reach and their height, measured from the near version), so every plant is whole and each run's ends are ragged grass that runs into the next. The four grass models (verge_grass, prairie_grass, grass_tuft, grass_tuft_prairie) were rebuilt with `--only` and their sizes updated in the kit's manifest; `verify_exports.py --kit route66`: 73 models, 0 failed.
- *Rule:* a far picture must take in the whole model. Frame it from the model's own extent, not from a size typed in.
- *Covers:* every page's verge grass and tufts. Seen in the preview (page 2 from the side at 2,391 m). Not yet seen in Unity.

**G49. From across page 2's hairpin, the corn's foot stood in blocks a row up or down from the next (15 Dec 2026).**
- *What:* in the same batch82 shot (page 2, side, 2391 m), the far cornfield's foot ran in flat blocks, each a step higher or lower than the next, like stacked bales.
- *Why:* two ways of placing corn left its front edge stepped. `LevelKit.Crop` sowed 90 to 95% of its grid at random, edges included, so a missing patch in the first row showed the row 6 m behind it, a block up the slope. `Crops.Plan` found where a field starts in 3 m steps out from the road, so along a field edge slanting away from the road its wall stood still for a few patches and then jumped back a whole step.
- *Fix:* `LevelKit.Crop` sows every patch round a field's edges, with only a fifth of the jitter there, and leaves its gaps to the inside, where nothing shows them. `Crops.Plan` finds a field's start to 10 cm (five halvings of the 3 m step), so the wall's front follows the field's edge. Each still draws from its own random sequence, so nothing outside the corn moves; the sims pass (145).
- *Rule:* a field's edge is straight and full. Leave gaps only where something stands in front of them, and find an edge to its own precision, not to the scan's step.
- *Covers:* every page with corn (pages 2 and 3, and the old Springfield). Seen in the preview (page 2, side, 2391 m; page 3, high, 1200 m). Not yet seen in Unity.

**G50. From the high camera, the far corn stood on the fields as rows of tan crosses (15 Dec 2026).**
- *What:* on page 3 from above (preview, high, 1200 m), every corn wall past 140 m was a lattice of tan X shapes over the ground, and page 2's walls looked the same.
- *Why:* past 50 of its heights a corn patch draws its far version, three crossed upright cards with a picture of the patch from the side. From above an upright card is a line, so each patch was a six-armed star with the ground showing between its arms. This is G45 again, for the corn's far version.
- *Fix:* the corn's far version has a level card at 2.6 m over its crossed cards (`canopy_top` in `tools/blender/r66_trees.py`). Its picture is the near patch rendered looking down at 55 degrees (`render_impostor(down=...)`), which sees the cards' faces where straight down would see only their edges; the card takes the band of it that the patch's depth fills. The gaps between the plants are filled with their own colour at 0.8 and closed to about 20 cm, so patches side by side close into one canopy. The picture takes in 7 m, a little more than the patch, so the card keeps the canopy's ragged outline: cut square at 6.4 m, the yawed squares turned a wall's back edge into saw teeth. `corn_patch` rebuilt with `--only`, manifest size updated to 7 x 6.4 x 7; `verify_exports.py --kit route66`: 73 models, 0 failed.
- *Rule:* a far version is seen from every camera, the drone and crane included. Give a plant that grows as a canopy a top as well as sides, and check its far picture from above as well as from the road.
- *Also:* the preview draws the models `tools/preview/bake_models.py` baked, and nothing rebakes them when a model is rebuilt. Rebake after every Blender build (the grass of G48 had been checked against its old cards until it was rebaked).
- *Covers:* pages 2 and 3, and the old Springfield. Seen in the preview (page 3, high, 1200 m: one canopy, no crosses; page 2, high, 1200 m; page 2, side, 2391 m: the walls' tops a level band, otherwise unchanged). The back edge of a wall along a road that crosses the land's grid still steps a little, as the patches turn to the field's rows. Not yet seen in Unity.

**G51. Page 8's boulders stood by the road as orange gems (15 Dec 2026).**
- *What:* in the preview's chase view of page 8 (1500 m), the big boulder beside the road was a smooth orange block of a few flat faces, its sunlit face #EC873F against the ground's #CB7D3D. From the high camera the boulders and stones were bright orange dots over the desert.
- *Why:* the sculpt (`tools/blender/r66_rocks.py`) did not have the sheet's stone. Its colours ran #7C472E to #A26041 at 45% saturation, one smooth orange, where the sheet's run from a dark brick red to a pale pink-buff (#693B27 to #C2906F, 35%). It was also as light as the sheet, but the desert's sun is hard, so the page's ground had been darkened for it and the rocks had not. Its relief was shallow: 14 chips from 0.9 deep and steps of 2% between its cells lit as smooth planes.
- *Fix:* the sandstone is cut by 24 chips from 0.84 deep, with steps of 4% and 1.2% between its cells and one or two joints splitting it top to bottom. Its colours have finer cross-bedding, pale seams, fresh lighter chips beside varnished weathered faces, and spots of lichen on top, all at the sheet's saturation and a fifth darker than the sheet. `rock_large` and `rock_small` were rebuilt with `--only` and the manifest updated; `verify_exports.py --kit route66`: 73 models, 0 failed. In the preview the sunlit face is #C85C21, beside the cliffs' #9B4012, with cracks and seams showing. From above, the stones looked red-brown, not orange; measured later, they were still orange (G85).
- *Rule:* set a model's lightness for the light it stands in, as the page's ground is set. Measure it against the ground and cliffs round it in the page's own frame, not against its reference sheet on grey.
- *Covers:* pages 4 to 8 (the outcrops on red-rock land, `Scenery.Outcrops`) and page 8's own rocks. Seen in the preview only (page 8, chase and high, 1500 m). Not yet seen in Unity.

**G52. Page 8's road ran between two orange bands (15 Dec 2026).**
- *What:* from the preview's high camera (page 8, 1500 m) the highway's verge was a vivid orange strip either side of the road, (185,106,39) beside the open desert's (142,89,48). Close by, in the chase view, it was an orange-red dirt with no bushes. Frame 8 has dusty grey-brown ground and shrubs to the asphalt's edge.
- *Why:* the ground shader painted every land's verge as mown grass: its straw patches (x1.2 red, x0.72 blue) and the grass detail's dry patches (x1.16, x0.8) both tinted it, and on the desert's red-brown they made orange. The scrub was cleared on the verge, so nothing broke the colour up.
- *Fix:* on the desert's bare ground the verge is that ground itself (`OLD_PaintGround`, `bare`): its colour greyed a third of the way by the road's dust, its photo, stones and relief kept, and the scrub thinned on it to about two thirds rather than cleared. Other lands keep the grass verge. In the preview the verge at the same spot is (154,104,69) beside the open ground's (151,95,53).
- *Rule:* a paint written for one land is written for its ground: before it runs on another land, check what its tints do to that land's colour.
- *Covers:* pages 7 and 8 (the Desert land); pages 7's towns keep their frontage. Seen in the preview only (page 8, chase and high, 1500 m; page 7, chase, 800 m, unchanged). Not yet seen in Unity.

**G53. Pages 2 to 5 grew summer's green crops in October (15 Dec 2026).**
- *What:* in the preview, page 4's fields under the storm were a bright teal-green (hue 88 at 1200 m, chase), and the field behind page 5's road was a flat green-blue. Frames 4 and 6 of the colour script have cured golden prairie on both: hue 26 to 44, a third saturated.
- *Why:* the red plains' pasture, verge and margin colours (`Palette.Land`, `LandStyle.RedPlains`) were a summer green, #8E9E58, though the trip is in October, when the southern plains' grass has cured. Nothing in the docs asked for green.
- *Fix:* pasture #A88A5C (rows #806A44), verge #A08A5A, margin #9A8856. Wheat, red dirt, plough, scrub and the town lawns keep theirs. In the preview, page 4's fields are now hue 52 at 1200 m, golden-olive under the teal storm light as frame 4 has them, and page 5's land at last light is a dusk mauve. Page 6 takes the same colours at half strength under the moon.
- *Rule:* check a land's colours against the date the story sets, not only against the light: a season changes the grass more than the hour.
- *Covers:* pages 4, 5 and 6 (the red plains). Seen in the preview only (page 4, chase, 1200 m; page 5, side, 2000 m). Not yet seen in Unity.
- *Also, the Corn Belt:* its painted corn (#7A8E36) and soy (#6A8838) were July's green too: greener than the corn walls standing on them (#837544 from above), and page 3's grey morning had a bright green field beside the road. Corn is now #8A7A46 (rows #5E5230), soy a tawny #9E8650 (rows #6E5A36); pasture and fallow keep their colours, as Illinois grass greens again in the autumn. Seen in the preview (page 3, chase, 1500 m; page 2, high, 1200 m: a patchwork of tan, brown, gold and yellow-green). Pages 2 and 3 and the old Springfield.

**G54. Page 9's city drew five times the scenery (15 Dec 2026).**
- *What:* in the checker's Unity drive of page 9 (6f62b4e), the scenery handed to the GPU at 1000 m went from about 1,300 pieces to 6,864, and the software renderer's frame time from 855 to 1,161 ms. The checker took it for lost batching.
- *Why:* batching was fine. The city added in 59e46d0 laid about 4,700 block rows and 4,400 palms within 2.6 km of the camera (`scenery.bin` in the preview: 3,114 pieces before, 10,288 after). The block rows are cheap (156 to 504 triangles). The palms were not: a palm went to its far version, 1,200 triangles, at 14 heights and kept it to its reach, 1.8 km. A palm stood on four lots in five, two to a lot near the road.
- *Fix:* the palm has a third, distant version past 45 heights (`Palm.DistantMesh`): a four-sided trunk, a one-band skirt and two-fingered fans with no stalks, 212 to 276 triangles. Past 855 m a crown is a dozen pixels wide. `SceneryView.SetWindows` now ends a far version's wood at the band's middle when wood follows it, not only a picture, so the two aren't drawn over each other. The city plants palms as Los Angeles does, a whole street at a time: they line the boulevards and about a street in three, half a mile at a time, and stand alone on one lot in seven of the rest (`TownPlan.LayCity`). In the preview, page 9 at 1000 m: palms in reach 3,409 to 1,995, scenery in reach 8,411 to 6,997, triangles in view 2.41 M to 1.55 M (1.34 M before the city).
- *Rule:* before laying thousands of anything, count the triangles at the distance most of them stand: the far version is the one that costs.
- *Covers:* page 9 (and any later page with palms). The block rows are still about 3,700 in reach: they are cheap, and the city is made of them. Seen in the preview only. Not yet seen in Unity.

**G55. From a low eye, the oil slick was a pale puddle "like spilled paint" (15 Dec 2026).**
- *What:* in the checker's Unity shots of page 9 (batch85 at 6f62b4e), the oil slick from G46 was dark from above, as meant, but from the chase camera and a low one it was a flat grey-white pool on the asphalt and on the channel's concrete, its flecks white dots round it.
- *Why:* it mirrored all of the sky by Fresnel. Seen low, the oil reflects at a grazing angle, where Fresnel is a half or more, and the sky there is the pale horizon. A real pool on a street mirrors the street at that angle: the houses, trees and cars over it. Only higher up does it see open sky. The game has no picture of the street to mirror, so it mirrored the pale sky instead, evenly across the pool.
- *Fix:* `ComicOil` adds its own mirror instead of `OLD_ShadeSurface`'s. Below about 9 degrees up it sees the street, as what shiny things see below the horizon (`_OLD_SkyBelowC`) at half; the open sky comes in up to about 37 degrees. The sun's glint and the oil's own colour are unchanged. In numbers, for page 9's light: from a low eye the pool goes from about 0.42 (linear red) to 0.06; from the chase camera at 10 m, from 0.21 to 0.04, darker than the lit road (about 0.1); from the crane it is unchanged.
- *Rule:* a mirror with nothing in it but sky is right only where the sky is what it faces. Low down, put the world back in, even as a single colour.
- *Covers:* the oil slick on every page. The dark blob in the channel at 1985 m (checker's crane and drone shots) is the robot's own oil, not a fault: a page played alone starts with `Level06Caprock.StandaloneRun` (`LevelRegistry.StartRun`), which carries the oil dropper, and `AutoDriver` drops oil at a gang car behind it. Shader checks pass. Not yet seen in Unity.

**G56. Page 8's open ground was a near pure orange in Unity (15 Dec 2026).**
- *What:* from the checker's high camera on page 8 at 1500 m (batch85 at 6f62b4e), the open desert measured #915118, about 0.83 saturated, and in the chase view it read orange. Frame 8 and the Sonoran desert have a dusty brown ground under the red rock.
- *Why:* page 8's grade (saturation 1.12, contrast 1.22 in square-root space round 0.45, kept for the red rock and the saguaros) crushes a dark channel. The desert's ground colours have little blue (Scrub #6C523E), and a hard warm sun takes away more, so blue came out near 0 and the ground went orange. The red dirt crop (#784430) came out pure orange, in rings round each pale caliche flat (in open country's patch order, red dirt lies between the scrub and the flats).
- *Fix:* the desert's ground colours (`Palette.Land`, `LandStyle.Desert`) are each moved two-fifths of the way to a warm grey of the same lightness: scrub #665345, fallow #7C6957, verge #6B5648, gravel #857364, margin #665345, lot #8D7B6A, wild rock #60453A. The red dirt moves three-fifths (#634B40), so its rings are a tint, not a stripe. The mesas, the cliffs and the grade are unchanged. In the preview from the high camera at 1500 m, the open ground's median goes from (127,80,48), 0.62 saturated, to (118,81,60), 0.49; the red dirt's most saturated part from (169,61,0) to (110,65,16).
- *Rule:* a strong grade multiplies a palette's saturation, and most of all in its darks. Pick the ground's colours under the page's own grade, and measure them in Unity.
- *Covers:* pages 7 and 8, the Desert land. Page 7 is at night, where little changes. Seen in the preview only (page 8, high and chase, 1500 m). Not yet seen in Unity: the preview grades less hard than Unity (its open ground was (151,95,53) where Unity's was #915118), so the Unity number is the one to check.

**G57. The comic pages' close-ups showed the car's roof, and page 1's burning city was an empty road (15 Dec 2026).**
- *What:* in the checker's Unity run of the comic pages (build 6f62b4e), every `cal_driving` and `two_shot` panel showed no Cal: the red roof and the rear window's grille, a corner of June's coat. June's panels had her against black with a lattice. Page 1's first panel, "the city is burning", was a bare road through empty land, and each page's title sat half off the top of the paper.
- *Why:* three faults. The cars are Meshy shells with their glass painted on (ComicToon has no clip), so no camera outside one sees in, and inside one there is only the shell's dark inside (its INSIDE pass). The `cal_driving` camera was also too high: 1.1 m to Cal's right and 0.9 m ahead of him, it sat over the windscreen and looked back along the roof. Then, the instanced scenery is queued afresh every frame by the drive's `Tick`, and a cutscene stops the drive, so the panel camera drew the land and the road but no city: the same fault as the panel freeze of 30 Nov. And page 1's road starts heading north, while the towers and the smoke stand west-north-west.
- *Fix:* `CutscenePlayer.Shot` draws the people's shots (`cal_driving`, `june_seat`, `june_point`, `june_sketch`, `two_shot`) as close-ups against the page's own sky, a little from below: the people and the sky dome are moved for the moment onto layers 30 and 31 and the camera draws only those, with a steering wheel put in Cal's palms (`CharacterPuppet.Palms`). Every other shot queues the scenery from the panel camera first (`DriveSession.HoldWorld`). A new `skyline` shot looks at the middle of the land's skyline and the look's smoke from 12 m up, wide enough for both; page 1 opens on it. The title has a band of its own above the page and stays up.
- *Rule:* anything that renders a camera by hand must queue the instanced scenery for it. A close-up needs a set: if the model has none (no insides, painted glass), draw the people without it rather than the model's shell. Aim a scene's shot at what its words name.
- *Covers:* all the comic pages. Compiles against Unity's libraries; the sims pass. Not yet seen in Unity.

**G58. Page 8's cap rock drew as a row of teeth (15 Dec 2026).**
- *What:* in the preview's chase and high views of page 8 from 2,300 to 3,100 m, the canyon's cap rock, the sheer band near the top of each wall, was a saw edge of light and dark triangles, and the rim above it was notched. Its face was scored with crossed arcs.
- *Why:* the cap rock rises 23 m over 6 m, and the finest land cell is 4 m, set square to the world, not to the wall. Each square that the step crossed drew part of it, so the grid's own pattern stood in for the cliff. Vertex normals worked out across a step that steep swung from the floor's to the face's and back, which shaded the face in diagonal bands. The rock paint blended joints from its x and z pictures evenly, so a wall at 45 degrees took both sets, crossing.
- *Fix:* on tiles near the canyon, a land point within half a cell of a step's foot or rim is moved onto that edge along the wall's own direction (`Landscape.SnapToCliff`), and every point on a step takes the face's normal. Each move is held to a cell, and a square that a move would fold is put back on the grid (`LandTiles.Unfold`). Squares on those tiles are split along their flatter diagonal. Points on a tile's edge move only along it, and those tiles hang 12 m skirts over the small gap where a 4 m tile meets an 8 m one (the first try left a pale spike at 3,100 m where the two sizes met). At first the edge points used the finest cell's rule at every size; since G83 they use their own tile's, and a point joined to a face by a grid edge steeper than 45 degrees is lit as the face, so no ramp shows where two sizes meet. The rock paint takes its joints from the one picture a face is turned to, and they stand near plumb. `CoreTests.CliffTilesMeetTheirNeighboursWithNothingFolded` checks five stretches of the canyon and two of the mesas: no folds, and every shared edge the same on both tiles.
- *Rule:* a sheer step narrower than the land grid can't be drawn by the grid. Put the grid's points on the step's edges, give the face its own normal, and light any point a steep grid edge joins to the face as the face.
- *Covers:* page 8's canyon (and page 6's escarpment, if its cap rock is ever made sheerer: it does not use this). Seen in the preview at 2,300, 2,600, 2,900 and 3,100 m from the chase, high, side and drone cameras. The sims pass and it compiles against Unity's libraries. Not yet seen in Unity.

**G59. Every house in town drew all its triangles out to 2.2 km (15 Dec 2026).**
- *What:* after G54, the checker's Unity drive of page 9 (9f374ef) still handed the GPU about four times the scenery of cb264d5 at 1000 m (5,255 against 1,300) and drew a frame in 980 ms against 855. In the preview, page 9 at 1000 m had 1.55 M triangles in view, and about 1 M of them were the town's houses and stores.
- *Why:* the part-built buildings (stores, houses, adobes, the farmhouse and barn) had one version only. Each drew its 1,800 to 7,900 triangles to its reach, 2.2 km, and most of a town stands 600 m or more away. A window there is a pixel or two, but each one still had its frame, sill, casing, panes and muntins.
- *Fix:* `r66_common.build` builds each building twice: once whole, and once more with `bk_geo.FAR` on, as `Body.LOD2`, over the same maps. With `FAR` on, a wall is flat and whole and each opening a flush pane of glass; a door is a flat board of its own colour on it; a barn's doors keep their white frames and X braces as flat strips (`r66_farm._x_door_far`); a roof keeps its tile rows but no ridge, barge or fascia; boxes lose their chamfers; any piece thinner than 25 cm (`FAR_MIN`) is left out; and the small fittings (lamps, boxes, gutters, cornices, ladders, ristras) are marked `near_only`. A far version is dropped when it is more than half the whole one (bins, bales). `SceneryView` and `ModelLibrary.AddLods` draw a model with a far version and no middle one whole to 50 of its heights, then the far version: with the old rule, a house would have vanished from 14 to 45 heights. The 17 buildings went from 290 to 7,900 triangles whole to 130 to 970 far off; page 9 at 1000 m from 1.55 M triangles in view to 0.81 M (1.71 M to 0.93 M from the high camera). The far roofs first had one row of tiles, which made them plain red planes from above, so the rows went back: the near and far roofs now look the same at the switch.
- *Rule:* a model seen across a town needs a far version as much as a tree does. Build it from the same parts with the details off, not by hand, so it stays in step with the model. Look at it close up with the far version forced, as well as from the road.
- *Covers:* the 17 part-built buildings on every page with a town or farm. The checker's "drawn" counts pieces, not triangles, so it stays near 5,000 with the city's block rows (cheap, G54); the frame time is the measure. Seen in the preview only (page 9, chase and high, 1000 m; the barn, store and stucco house close up with the far version forced). Not yet seen in Unity.

**G60. Page 6's Milky Way read as grey smoke rising off the trees (15 Dec 2026).**
- *What:* in the preview's chase view of page 6 at 1,500 m, the Milky Way climbed from behind the tree line as a soft grey column, widest at the ground, like smoke from a fire. Its Great Rift showed in one short stretch only.
- *Why:* a long exposure resolves the band into stars, and ours had almost none: the 1,200 star quads along it are spread round the whole sky, and they fade out over the lowest 10 degrees, where the band's glow does not. The chase camera sees little more sky than that. The rift was 0.6 degrees wide, and its on/off noise had cells of about 17 degrees that were on in one stretch out of three. The band was one grey: blue-white arms and brown dust averaged out.
- *Fix:* the dome draws the band's own stars (`OLD_SkyBandStars` in `ComicSkyPaint.cginc`, which the preview compiles too): at most one in each 3D cell of a half, a third and a quarter of a degree, as often as the band is crowded there, held a fifth of a cell inside the cell so each pixel needs only its own. They are drawn at least two to three pixels across, and a cell too small for that fades its stars out. The rift is two degrees across and on most of the way, the arms bluer and the dust browner.
- *Rule:* light that stands for many small things (stars, spray, dust, leaves) needs some of those things drawn in it, or the eye reads it as vapour. Check what fades near the horizon against what doesn't.
- *Covers:* every look with stars (page 6 at full strength; the dawn, dusk and blue-hour looks faintly, as their stars are). Seen in the preview at page 6, 1,500 m chase and the 5,200 m panel. Not yet seen in Unity: check that the dots stay two pixels or more on a phone.

**G61. Page 8's canyon walls were ruled like a board fence and spotted like a leopard (15 Dec 2026).**
- *What:* in the preview's chase view of page 8 at 2,600 m, the cliffs' vertical joints stood every few metres, all alike, as the seams of a fence; on the lower, sloping walls they ran slantwise in long parallel stripes. The talus under them was dotted with dark ovals of one size, about one to every 2.4 m square.
- *Why:* the joints were placed at every 7.5 m along x or z with one width (`OLD_RockFace`). A line of constant x or z runs straight down a sheer face, but across a sloping face turned partly aside it runs at a slant. The scrub was one bush to nearly every cell where the cover was thick, each 0.6 to 1.4 m across and all one shade.
- *Fix:* each 5 m along a wall may hold a joint (seven in ten do), set anywhere in it, each its own width, so they fall 1 to 14 m apart; the blocks between them are weathered a shade apart; and joints are drawn only on faces within about 20 degrees of sheer. The scrub is sparser where the cover is thin, mostly small with a few bushes a metre and a half across, each its own depth of shade, and its far-off average matches its near cover.
- *Rule:* anything natural drawn at one spacing and one size reads as made by hand. Spread it unevenly, vary its size and shade, and draw a feature only on the surfaces where it really shows.
- *Covers:* every butte, mesa and canyon wall (`OLD_PaintRock`). Seen in the preview at page 8, 2,600 m, from the chase and high cameras. Not yet seen in Unity.

**G62. Page 7's garage was a wall on an empty lot, and page 5's pumpjacks had a box for a head (15 Dec 2026).**
- *What:* close-ups of the roadside props in the preview. Old Town's locked garage, the owner's Meshy model, stood as a slab 1.5 m deep with open ground behind it. The pumpjack's horsehead was a yellow box, and its skid floated 8 cm off the ground.
- *Why:* the garage model is only the front: its doors and parapet. It stood alone in the gap left for it in the lane's wall, so its back and sides showed. The pumpjack's builder put a box over its curved plate, and its counterweights, two boxes tipped at the cranks, reached below the skid; the build sets the ground at the lowest point, so it lifted the rest.
- *Fix:* a workshop built from parts (`old_town_garage_back`, `tools/blender/r66_town.py`) stands flush behind the front, in the same plaster, its parapets under the front's top, with a barred window each side, a back door, canales and a swamp cooler. The pumpjack was rebuilt (`m_pumpjack`, `tools/blender/r66_land.py`): the horsehead's face is an arc about the bearing, the bridle's two ropes run over it to a carrier bar and the polished rod, and the cranks carry cast counterweights clear of the ground. 514 triangles (was 266).
- *Rule:* a model that is only a front needs the rest of the building behind it wherever it can be seen from the side. And look at the lowest point of every part: the build stands the whole model on it.
- *Covers:* the garage stop on page 7 and every pumpjack (page 5's oil field and the Oklahoma scenery). Seen in the preview: page 7 at 1,825 m (chase), from beside the garage and from the drone; page 5's pumpjack from the road. Not yet seen in Unity.

**G63. Old Town stopped at its lanes, and a deeper town would have doubled the page's cost (15 Dec 2026).**
- *What:* the preview's high shot of page 7 at 1,000 m showed the two rows along the lanes and nothing behind them: pale empty lots out to the desert, seen also through every gap from the road.
- *Why:* Old Town's zone was 110 m deep. The first back street is 96 m out (`TownPlan.FirstBack`) and is laid only in a zone deeper than 126 m, so page 7 had none, and no rows behind. Made 160 m deep, as the other towns are, the town took the triangles in view from 0.56 M to 1.20 M. Most of the rise was the owner's adobe house, a Meshy model of 3,874 triangles drawn whole to 2.2 km, as its adobe wall (2,094) already was: the part-built buildings' far versions (G59) are built by their own scripts, and Meshy's had none.
- *Fix:* `Level07OldTown` makes the zone 160 m deep. `meshy_import.import_static` takes `far=`: a copy of the body is welded and decimated over the same map and kept inside the body's bounds, as `Body.LOD2`. The house's far version has 1,000 triangles and the wall's 200. At 500 the house's beams turned to spikes, and before the weld its corners cracked open (Meshy's mesh comes in pieces split along the map's seams). Page 7's high shot is now 0.82 M triangles in view, as page 9's is after G59; the old shallow town would be 0.36 M.
- *Rule:* when a zone's depth, a spacing or a reach sets whether a row is laid at all, check the threshold, not only the number. Any model laid many times needs a far version, whoever made it, and its cost should be measured before the page gets more of it.
- *Covers:* page 7's town and every place the adobe house and wall stand. Seen in the preview: page 7 at 1,000 m (high and drone) and 1,825 m (chase), and the house and wall with their far versions forced. Not yet seen in Unity.

**G64. Page 3's wooded bluffs were an orchard on a lawn (15 Dec 2026).**
- *What:* from the preview's high shot past the bridge, the Missouri bluffs' woods were cottonwoods all one distance apart on open grass, the same from the water to the crest.
- *Why:* `BluffWoods` laid one tree in each 24 m cell, jittered within it, at much the same odds everywhere. A jittered grid with one tree per cell is an orchard, however it is jittered.
- *Fix:* the trees per cell now follow the land, as woods do on the bluffs over the Mississippi: about 2 up a ravine, 0.25 on the open glade of a spur between two (`RiverDef.Bluff`'s `ravine`, the same noise that cuts them), and 0.9 on the bench. They stand in clumps round the cell's point, and the clumps thicken and thin over 70 m or so. Red cedars stand among the cottonwoods and take the glades with the scrub. Page 3 has about 10% more trees, but the high shot draws 0.44 M triangles in view, down from 0.61 M, because the glade in front of it is open.
- *Rule:* lay trees and other plants by how the land would grow them, in clumps and gaps at more than one scale, never one to a grid cell.
- *Covers:* page 3's bluffs and any river given `Bluffs`. Seen in the preview: page 3's high shot at 4,600 m, a top-down map of the trees, the panel freeze at 4,500 m and the outro shots at 4,498 m. Not yet seen in Unity.

**G65. The desert's far cliffs wore a row of teeth, and the land in front of them was hazier than they were (15 Dec 2026).**
- *What:* a fresh look at every page in the preview. On page 8 at 3,200 m, the red cliffs across the end of the canyon had a crest of even triangular peaks, and the plateaus at the canyon's mouth in front of them were pale lilac sheets, while the cliffs behind stayed full red. Page 7's mesas at night had a crown of small spikes along their flat tops.
- *Why:* the horizon's rims were roughened with smooth noise at 40 and 140 times the lobes, four times as strong in the desert (`jag`): smooth noise makes round-topped bumps all of a size, so the rim was a row of teeth. The land's haze ran from 500 m to 9 km, so land 2 km off was hazed about 0.3, while the ring of cliffs 2.8 km off has its own haze, 0.16: the nearer ground was hazier than the farther.
- *Fix:* `HorizonPlan.Mesas` breaks the rims into benches at three levels, joined by steep risers, with a slight tilt and a fine grain along them (frame 8's cap rock). Sheer risers closer together drew battlements, so the benches are wide. Page 8's haze runs to 20 km (`Palette`, arizona morning), which hazes the land 2.8 km off about as much as the ring.
- *Rule:* a skyline needs shapes of more than one size, with flat runs between them. Smooth noise alone at one scale is a row of teeth. When two things draw the distance (the land and the horizon rings), check that the farther is never the less hazed.
- *Covers:* every page's mesa rings (page 6's caprock rims change a little; pages 7 and 8's desert rims a lot), and page 8's haze. Seen in the preview: page 8 at 1,000, 2,600 and 3,200 m (chase and high) and its panel at 5,000 m, and page 7 at 2,600 m. Not yet seen in Unity.

**G66. The red buttes near the road were smooth banks, and page 8's panel looked at one (15 Dec 2026).**
- *What:* page 8's panel freeze, beside frame 8. Behind the car, where frame 8 has mesas with cliffs, the land rose as one long smooth red bank and hid everything behind it. From the descent, the nearer buttes were rounded orange humps, and one top that barely rose stood as a cone.
- *Why:* each butte's height was the noise's steps times a ramp, 0 at `ButteFrom` and 1 at 400 m past it. A butte across that band had its top tilted up the whole 400 m, a smooth slope. And the cliffs were laid out in the noise itself: where it barely crossed a rim it rises slowly, so the cliff spread out into a cone.
- *Fix:* the ramp lowers the noise instead (`Landscape.ButteNoise`), so near the road there are no buttes, and wherever one stands it stands whole, level-topped. The desert's are laid out in metres from their rims, the noise over its slope: a talus slope, a sheer cliff, a level top, and a second tier the same. A fine noise breaks their edges, and their heights differ by up to 15%.
- *Rule:* to keep a shape away from something, move where it stands; don't scale its height down, or its top tilts. A cliff made by cutting a noise at a value is only as steep as the noise there: lay it out in metres from the edge.
- *Covers:* every page's buttes (pages 5, 6, 7 and 8); the desert's (7 and 8) change shape. Seen in the preview: page 8 at 1,000 m (chase and high), at 3,200 m and its panel at 5,000 m; pages 5, 6 and 7 look the same. Not yet seen in Unity.

**G67. Far off, the grass's seed heads floated over it as loose dots (15 Dec 2026).**
- *What:* page 8's panel in the preview: over the tufts across the road hung rows of pale dots, the short grass's seed heads with no stalks under them. The far verges on pages 1, 2 and 5 had a few too.
- *Why:* on a card a stalk is a texel or two wide and its seed head several. Mipmapping thins the stalk under the cut a few metres off while the head holds, so the head floats. The importer keeps each mip's coverage (`ProjectSetup`), but that lifts the stalk and the head alike, so the head still outlasts the stalk.
- *Fix:* `OLD_CutAlone` (`ComicLeaf.cginc`, which ComicFoliage and the preview share) cuts what stands alone on a card once its texels are under a third of a pixel: the card's alpha 2.5 mips coarser than the one drawn, over a patch a few pixels across, must be more than a third. A tuft's body, the blades fanning from it, crowns and corn are crowded and stay. The block that binds a model's map also sets its size (`ModelMaps.BindTo`), since a block doesn't.
- *Rule:* on a cut-out card, a thin feature and the blob on its end vanish at different distances. Decide what stands alone at the size it is drawn, not by its alpha alone.
- *Covers:* every leaf and grass card. Seen in the preview: page 8's panel, page 2 at 1,500 m, page 3 at 1,200 m, page 1 at 1,800 m and page 5 at 2,200 m: near grass is the same, far grass loses its loose wisps. Not yet seen in Unity (the phone's GPU compiles the extra sample; nothing else changes).

**G68. Page 7's Sandias were a flat pink sawtooth over a slab of mesas (15 Dec 2026).**
- *What:* page 7's panel freeze beside frame 7 (and the Unity tour of 14 Dec 2026): frame 7's Sandias are a dark slate massif with ragged summits, spurs and ravines, their left flanks lit pink by the dawn, over darker foothills. The game drew rows of like triangles in one flat mauve, and a band of desert mesas stood in front of them as a slab.
- *Why:* four causes. The land's colours were the page's start time's (night: near black) all page long, while the look shifted to dawn. `HorizonPlan.Range` added three clipped sizes of noise, which make rows of like peaks. A ring was lit only by its profile's slope along it, so every face under a peak was one tone. And the sun rises behind the range (the owner's decision), so nothing the eye sees of it was lit.
- *Fix:* the land's colours (ground and horizon) shift with the look (`Palette.Lerp`, `WorldView.ShiftLand`; a ring's colour is now its material's, `Horizon.Recolour`), and the desert at dawn has its own silhouettes. The range is one massif with a ragged crest at four sizes, over foothills on a 6 km ring, with the mesa rings cleared in front of it. Each ring carries how its faces fall (`HorizonPlan.Faces`: the crest's slope smoothed over 60, 220 and 800 m, and its relief), so a summit has a spur under it and a saddle a ravine, with gullies and lesser spurs down the fall line on the high ground. Backlit, its faces are slate and the flanks turned left are lit by the sky's glow.
- *Rule:* when a page's light changes, everything coloured for the light must change with it, the land as well as the sky. A far mountain needs faces, not just an outline: shade it by where its crest runs above each point, not by noise.
- *Covers:* page 7's range and every kind 0 ring over 60 m (page 9's coast range, the Breaks); the swells are as before. Seen in the preview: page 7 at 1,000, 2,600 and 3,200 m and its panel at 4,400 m, looking east from 4,400 m and 1,500 m; pages 5, 6, 8 and 9 the same (page 9's coast range looking north-east). Not yet seen in Unity.

**G69. Page 1's "the city is burning" panel had no towers (15 Dec 2026).**
- *What:* the checker's story run at 9f374ef, page 1's first panel: the smoke rose over low roofs and a water tower, but Chicago's towers didn't show at all.
- *Why:* the horizon's rings are drawn 50 m round an eye (on the far plane) and follow the chase camera each frame of the drive (`WorldView.Tick`). A comic panel's camera draws while the drive is stopped, and `WorldView.Hold` queued the scenery for it but left the rings where they were. From `skyline`'s camera, 12 m over the roofs and about 10 m above the chase camera, the rings sank by atan(10/50), 11 degrees, more than the towers stand, so they were drawn below the near houses. The preview centres the rings on its eye, so it never showed this.
- *Fix:* `WorldView.Hold` centres the rings on the eye it is given, and `DriveSession.HoldWorld` the sky as well. The paused drive calls it with the chase camera every frame, so the rings come back for the next frame.
- *Rule:* anything drawn round an eye (the sky, the horizon's rings) must follow every camera that draws it, not only the main one. A second camera's shots need the same set-up step as the main camera's frame.
- *Covers:* every comic panel shot round the car (`road_ahead`, `skyline`, `car_wide`, `car_rear`, `sky_stars`) on every page; the drive is as before. The preview's `shot skyline` shows the panel as it should be. Not yet seen in Unity.

**G70. Page 8's barrier was a row of pale wooden fins (15 Dec 2026).**
- *What:* the preview's survey of every page, page 8 at 3,700 m: the barrier along the Choice was a row of cream blocks with a grain like planks, 1.2 m apart.
- *Why:* two causes. The model was the first kit's stand-in, a section run through the shared "grime" cell with a red and white band. And the props were placed at yaw 0, which for a prop is its length across the road (`PropCatalog`'s width is across), so each 3 m block stood out from the verge like a fin, 4.2 m from the next. The roadblocks (`BarrierRow`) want them across the road; a barrier along the road wants yaw 90.
- *Fix:* `jersey_barrier` is rebuilt in `r66_props.py` as a precast New Jersey barrier: 3.05 m long, 810 mm high, the real section (a 75 mm curb, a 55-degree slope to 330 mm, a near-upright face to a 150 mm top), a slot through the foot near each end, two rebar lifting loops cast in the top and pin loops at the ends. Its face is painted at its real size: grey concrete mottled by the pour, the arrises chipped, road spray up the foot, tyre smudges on the slope, rain stains and rust run from the loops. Page 8 lays them end to end along the shoulder's edge at yaw 90, each off line by under a degree and 4 cm. The footprint is the model's (3.05 by 0.61 m).
- *Rule:* check a prop's yaw against what its footprint means (yaw 0 is across the road) before laying a row of it. Weather streaks belong to painted metal: on concrete seen along a row, thin vertical runs close up into stripes that read as boarding.
- *Then:* `roadblock_junk` (page 3's weak van gap, page 5's barricade) was the same stand-in's two blocks under an X of flat black timbers. It is rebuilt from the new parts after its reference sheet (`art/references/roadblock_junk_views.png`; `r66_props.m_roadblock_junk`, each part laid in by `_At`): two barriers with a gap, their road faces in faded red and white hazard stripes; three drums in the gap (red and white, blue, red) with a tyre dropped on the middle one; two posts and two planks crossed in an X across the road side; two pallets stood up behind and a loose board leant on them; tyres stacked at the barriers' ends. The road face is the model's +y: Unity's z is Blender's -y, so a face meant for the oncoming car is laid on +y with u reversed (`m_jersey_barrier(road=...)`), and a plank's broad face is turned to face the road (`_plank(face=...)`). 7,352 tris (was 2,156), one instance a page.
- *Covers:* the barrier everywhere: page 8's row, the toll plaza's on page 1, the roadblock wings on the old Springfield page, and the roadblocks on pages 3 and 5. Seen in the preview: page 8 at 3,690 and 3,700 m, page 1 at 2,870 m, the roadblocks from 9 m (`prop roadblock_junk 9`). Not yet seen in Unity.
- *Then (15 Dec 2026):* the checker's Unity run at beb05cc saw page 5's barricade as "a plain white 3-rail wooden fence" that glowed at dusk. The fence was the same first kit's stand-in: six flat boxes in one pale grey (#9A8F80) under the shared wood cell, which the low sun, square on its face, lit near white (240 of 255 in the side camera's frame). `fence_segment` is rebuilt in `r66_props.py` from sawn timber: three posts, each leaning a little its own way, and three rails nailed to their road face, the bottom one a little out of level. Each board is a strip of its own sun-greyed plank tile (`fn_wood`, grain along the board, dark joints, dust at the foot), a third darker than the old grey. Still 72 tris, since it lines the roads of pages 2 to 6 a bay every 4.2 m. (`_board` and `_plank` now take the tile they read.) The drums were there too: `LookCapture` sets the car down at the metres asked and drives it on for its settling seconds (two in that run), so at 3,690 m it had already driven through them. Not yet seen in Unity: the fence along page 2's corn and across page 5's road, lit and backlit.

**G71. Page 7's back streets cut across its corners, and its yard cottonwoods doubled its cost (15 Dec 2026).**
- *What:* the checker's Unity run at c6e03df, page 7 at 900 m (Medium): after the back streets came (G63), the scenery submitted went from 4.0 to 9.5 M triangles, the instances drawn from 774 to 1,422, and the frame took 19% longer. In the high shot at 1,000 m an adobe stood across the edge of a long diagonal back street.
- *Why:* three causes. Two houses in three got a yard tree, 85% of them cottonwoods of 8,700 triangles whole: 196 on the page, and 0.37 M of the 1.66 M triangles round the car (a tally from the preview's export of what `SceneryView` submits, by each model's reach and versions). The rock clusters' stones, a knee-high stone of 900 triangles among them, were drawn to the default 2.2 km. And the back streets and rows were laid at a fixed offset from the highway's centre line, in steps of the highway's metres, but Old Town's highway turns its grid's corners at radii of 14 to 48 m. Round a corner's outside, one 20 m step of the highway is 100 m at 96 m out, so the back street was one long diagonal and the lots spread apart along it; round its inside, the offset line folds back over itself, so streets and lots ran across the corner's block and over each other. Only the lots were checked for overlap, not the streets, and a lot was checked against the cross streets by its first metre, not its middle.
- *Fix:* `TownPlan.Lay` lays every street, lot and street light only where it truly is as far from the highway as it is meant to be (`Landscape.OffRoad`), so inside a corner the two legs' back streets end where they meet; the back street is laid in 20 m links of its own length, so round the outside it is an arc; a row steps by metres along itself; and each street's paving is taken (`Street`), so nothing is built or planted on it. An adobe yard has a tree one time in three, mostly a juniper (`tree_cedar`, 2,256 triangles), as Albuquerque's are, and an adobe town's back-row houses stand 8 to 16 m apart. Rock stones reach 700 m (small) and 1.4 km (large). In the tally round the car at 900 m, Medium: 0.58 M before the back streets, 1.40 M with them, 0.98 M now; 769, 1,275 and 1,051 instances.
- *Rule:* anything laid at an offset from a road must be checked against the road's tightest bend: past the bend's radius the offset folds. Lay by the true distance, and step by the metres along what is being laid. And measure a new row's cost before handing it on, by what it lays (the yard trees), not only by its buildings.
- *Covers:* every town (pages 1, 7 and 9, and the old Springfield), the rock clusters on every page. Pages 1 and 9 lay much what they did (a few lots either way). Seen in the preview: page 7 high at 1,000, 1,310 and 2,320 m, page 9 high at 2,000 m (the channel), page 1 high at 400 m. Not yet seen in Unity.

**G72. Page 6's switchbacks came down between smooth green hills, not the caprock (15 Dec 2026).**
- *What:* in the preview's chase at 3,800 m, halfway down the escarpment at night, the slope beside the road was one smooth pasture-green bank with a dirt track and two poles on it; the caprock (a pale cap at the rim, red slopes cut by gullies, junipers) was nowhere.
- *Why:* the escarpment's face (`Landscape.ScarpFace`, which makes it rough country) was worked out from its own profile (`Scarp`), whose line runs midway between the rim and the foot, 100 m from the switchbacks. Near the road the land follows the road's heights carried out (`Lie`), so the banks the switchbacks cut stood between the two plains while the profile called them high plain: farmland, pasture-painted, with the farm's poles and tracks on it. Once rough, the face was the buttes' red ground, one flat red sheet like a dune, and bare: rough ground keeps the farm's cedars off.
- *Fix:* the face is wherever the land lies between the two plains (`Lie`), within reach of the escarpment's line: out from the road that is the profile, and on the descent the banks between the legs. The ground shader is told the cap bed's top, depth and facing and the low plain's level (`Landscape.Cap`, `_OLD_LandCap`), and `OLD_PaintRock` paints, on page 6 only: the cap bed, caliche near white with darker seams, a shadow under its lip and pale wash below; under it the red beds banded brick, maroon and pale; gullies running down the face the way it looks (x and z streaks ran slantwise across the banks); and dry grass in patches. `SceneryPlan.ScarpJunipers` dots one-seed junipers 2.5 to 4.5 m tall down the face in stands, few on the cap: 907 on the page, 387 round the car at 3,800 m, 0.16 M triangles (Medium), 0.37 M before and 0.54 M now.
- *Rule:* a landform drawn by its own formula must also follow the road where the road is the land's shape. Decide what it is from the land's real height, not from the formula alone. And look at a new landform by daylight as well as by its page's light: at night it hid that the face was a bare red dune.
- *Covers:* page 6 only (no other page has an escarpment; pages 7 and 8's rock paint is unchanged). Seen in the preview: 3,600, 3,800 and 4,000 m chase by night and day, 3,700 m high, and from 4,300 m looking back at the face. Compiled against Unity's libraries; the sims pass. Not yet seen in Unity: check 6:3800 and 6:4000 chase for the pale cap band along the rim, gullies and junipers, and the frame cost at 6:3800 against before.

**G73. Page 3's panel camera stood outside the truss, and its girders swept across the lens (15 Dec 2026).**
- *What:* in Unity's capture of page 3's Panel Run (run0, and the drive at 4,167 m), flat grey gusset plates, verticals and diagonals stood right in front of the camera and hid a third to half of the frame as the car drove.
- *Why:* the frame was set as "just outside the near truss, looking through its girders": 5.8 m off the car's right-hand lane put the camera 2.25 m outside the truss. The camera moves with the car, so each 8 m bay's vertical, diagonal and 1.5 m gusset plates slid past a lens that close. Frame 3 itself has no near girder before the car: its camera is on the deck, the far truss behind the car.
- *Fix:* `PanelRunDef.Reach` caps how far from the road's middle the camera may stand, and with one the wheel holds the car in the far lane (`PanelRunDef.Lane`, used by `SideSteer` through the run). Page 3's camera now stands 4.6 m out, 0.7 m inside the railing, 6.6 m from the car with a 72-degree lens; until the wheel has the car across, the camera comes nearer the car rather than out past the railing (`PanelRig`). The preview's `panel` view places both the same way.
- *Rule:* a camera that travels with the car must not stand within a few metres of a repeating structure it looks through: each member passes the lens in turn. Put the camera on the side of it the frame does, and check the frame while moving, not only frozen (the frozen panel happened to fall between members).
- *Covers:* page 3's Panel Run only (no other page sets a `Reach`; the others keep the right-hand lane and their framing). Seen in the preview at 4,167 and 4,380 m. The sims pass with the test rewritten. Not yet seen in Unity: check 3:4380 run0 and the drive from 4,000 m for no near girders before the car, the far truss behind it, and the car crossing to the far lane in the run's first seconds.

**G74. Page 5's pumpjacks rolled their beams over like windmill blades (15 Dec 2026).**
- *What:* in Unity at page 5's 780 m, the oil field's pumpjack had its horsehead lying as a flat orange board, and at the beam's other end the pitman arms stuck out sideways into the air from an upright plate, instead of running down to the cranks.
- *Why:* the model was right (the preview drew it whole). Page 5's pumpjacks are the level's props, and `WorldView` turned every prop's `Rotor` about its z axis at 70 degrees a second, as a windmill's blades turn. The pumpjack's z runs along its beam, so the beam, head and arms rolled round it. The scenery's pumpjacks (`SceneryView`) nodded properly: the two had separate rules.
- *Fix:* one rule for both (`SceneryView.MotionOf`, `SceneryView.Turn`): blades spin about their hub (z), a pumpjack's beam nods 16 degrees about its bearing (x); anything else with a `Rotor` holds still. `WorldView` keeps each prop's rotor at its rest pose times that turn, with its own phase, so a field of pumpjacks don't nod in step.
- *Rule:* a part that moves moves by one rule wherever the model is drawn. Check a moving model in Unity, where it moves: the preview draws it at rest.
- *Covers:* every prop with a `Rotor`: page 5's pumpjacks, and any windmill or wind turbine a level places as a prop (a turbine's blades now turn at its own 50 degrees a second, not 70). The scenery's are unchanged. Compiled against Unity's libraries. Not yet seen in Unity: check page 5 at 620 to 940 m for the pumpjacks nodding, the horsehead's curved face upright over the well and the pitman arms down to the cranks.

**G75. The night sky's faint stars drew one pixel wide (15 Dec 2026).**
- *What:* Unity's capture of page 6 at 1,500 m showed a few one-pixel specks among the stars, against the rule of no one-pixel specks or white dots.
- *Why:* both kinds of star were sized in the world, not on the screen. A faint star's quad (`SkyRig`) is under six pixels across on the phone, and its core, `(1 - 1.6 r)` squared, is half its peak only 0.18 of the way out: one pixel. The Milky Way's own stars (`OLD_SkyBandStars`) had a sigma of 0.75 px, and their dots were clipped a fifth of a cell from their centre in cells only 5 to 10 px wide.
- *Fix:* the star quads' core is a Gaussian whose sigma is the old core's on a quad big enough, and at least 1.2 px (from `fwidth` of the quad's uv), a little dimmer the more it is widened (`ComicSky.shader`). The band's stars have a sigma of at least 1.2 px, sit in the middle 0.3 of their cell, and fade out in cells too small to hold that (`ComicSkyPaint.cginc`). The preview's stars, its own points, follow the same rule.
- *Rule:* anything drawn as a dot sets its size in pixels as well as in the world, so it never shrinks under two pixels across.
- *Covers:* every night page's stars (pages 6 and 7, and the comic pages' night skies). Seen in the preview at 6:1500: soft dots two pixels across, and the Milky Way still a river of them. Not yet seen in Unity: check 6:1500 at the band and the dark sky beside it for one-pixel dots, and that the sky hasn't lost its stars.

**G76. Far trees stood half dissolved as checkered ghosts (15 Dec 2026).**
- *What:* in Unity's capture of page 2 at 1,500 m (Medium), two cottonwoods seen through the gap in the corn were drawn as a lattice of single pixels, half there and half not.
- *Why:* a plant fades out at its reach by a screen-door dissolve, pixel by pixel, across the last fifth of its reach (`ComicFoliage`, `OLD_LodDither`). That pattern is right where one version hands over to the next, which fills the pixels left. At the reach nothing follows, so a plant in the band shows the lattice itself. The side-on camera runs along the road, and a tree off behind it nears or leaves so slowly that it stays in the band for many seconds.
- *Fix:* where a version is the last (nothing after it), `SceneryView` sends its out-band negative. There the leaves thin by clumps about six pixels across (3D noise, sized from the reach and the lens, so the clumps hold still) and go toward the haze's colour as they thin (`OLD_LodThin`). The shadow pass thins the same way. Hand-overs between versions keep the pixel dissolve.
- *Rule:* a fade with nothing behind it to fill the gaps must leave shapes, not pixels. Dissolve by pixels only where something else fills them in the same frame.
- *Covers:* every planted kind at its reach (trees, bushes, corn, grasses, cacti, palms) on every page. Not checked in the preview, which draws no fades. HLSL not compiled here; the C# compiles. Not yet seen in Unity: check 2:1500 side for the trees through the corn gap (sparser and paler, no pixel lattice) and a chase page's far tree line for no shimmer in the clumps as the camera moves.

**G77. An orange band followed the car along page 8's verges (15 Dec 2026).**
- *What:* in the preview's chase view of page 8 at 1,500 m, the verge beside the road was a red-orange strip about 5 m wide, and past it the desert was the dusty brown the palette asks for. From a low eye looking along the ground, the same change stood as a line across the frame 10 to 20 m out. From the high camera there was no strip: it was the ground near the camera, wherever the camera was.
- *Why:* near the camera (a pixel under 9 cm on the ground) a ground photo's own colour shows, up to its `Pull` (`GroundPlan.Tile`), matched to the paint's brightness but not its hue. The desert's soil is `ground_red_dirt`, a red-orange photo (sRGB 169, 98, 62), under a palette made dusty brown on purpose (the checker had measured page 8's open ground as near pure orange in Unity). So within 20 m the photo's average took the ground back to orange. The same holds for any photo whose average is another colour than its paint.
- *Fix:* close by, the photo's colours come in as differences from its own average, laid on the paint at the paint's brightness (`OLD_GroundPhoto`'s `own`), so a green blade in the straw or a red grain in the grit still shows but the average is the palette's. In the preview the page 8 verge is now the desert's brown; pages 2, 4, 7 and 9 changed by under 0.1 of a level on average (their photos already match their paint).
- *Rule:* a texture laid over a palette should bring its detail, not its average colour, or the palette holds only far from the camera.
- *Covers:* the ground and road shaders on every page (`ComicGroundPhoto.cginc`, shared with the preview). Seen in the preview: 2:1250, 4:2500, 7:1500, 8:1500, 9:2800 chase. HLSL not compiled here. Not yet seen in Unity: check 8:1500 chase for the verge beside the car matching the desert past it.

**G78. From page 2's drone, dark crosses sat among the grass like crows (15 Dec 2026).**
- *What:* in the preview's drone shot of page 2 at 150 m (the story's Drone shot), the tufts beside the road were half pale clumps and half near-black crosses, which read as birds on the verge. Hiding models one by one (`PREVIEW_HIDE`) found them all in `grass_tuft`.
- *Why:* `grass_run` gave each card a normal bent out from the run's middle, a dome over the patch. Page 2's dawn sun is low, so the plants on the run's far side from it had normals facing away and went near black, and from above two dark crossed cards are a cross.
- *Fix:* each card's normal is mostly up with a small lean of its own (as the corn's in `build_corn_patch`), drawn from a sequence of its own so every plant stands where it stood. The four grass models were rebuilt with `--only`; their sizes are unchanged. `verify_exports.py --kit route66`: 74 models, 0 failed.
- *Rule:* don't light a scatter of plants as one dome: under a low sun its far half turns black. Give each card its own normal, mostly up.
- *Covers:* every page's verge grass and tufts. Seen in the preview: page 2's drone at 150 m (the crosses gone, a few half-dark tufts left) and chase at 900 m (the tufts lit more evenly, a little darker at the foot). Not yet seen in Unity: check page 2's Drone shot.

**G79. From pages 2 and 8, the fair-weather cumulus were flat cream smears (15 Dec 2026).**
- *What:* page 8's look-back at 812 m (the preview's new `story 0`), its chase and look-up views at 1,500 m, and page 2's at 900 m: the "heaps" were flat cream shapes with torn edges and holes, a heart and a fish among them, with nothing to say which way was up or where the sun stood. The checker's Unity frame of page 8 at 1,500 m showed the same.
- *Why:* a heap was a warped noise cut at a threshold, raised by stepping up through planes (G29's method). A cut noise makes blobs of any shape, flat-lit, and its holes fall where they fall; it can't make a thing with a base, a top and a lit side. G47 had already found this for scattered things on the ground.
- *Fix:* `OLD_SkyHeaps` in `ComicSkyPaint.cginc` walks the 2.2 km cells the view crosses between the clouds' base and top (eight at most). A cell holds a heap or not, more often where a slow noise gathers them, so there are clusters and clear sky. A heap is two lumps, each a squashed sphere seen from where the view comes closest to its middle: a dome cut flat at the base and a tower rising off its middle. The edge is lumped by a ridged noise on the direction out from the middle, softened by a pixel's width; the side is lit by the sun, the creases darker, the flat base grey and darkest in its middle, and the sun's rim glows when it stands behind. Far off, where a heap is under 12 pixels, they fade into a band of their average colour. The other kinds lost their heaps branches.
- *Tries that failed:* the base taken as a disc on the sky's colour stood under each cloud as a see-through blue plate; the dome's middle raised to 0.7 of its height made bowls and jellyfish; the shading taken at the closest point drew creases as spokes from under the base; every cell filled read as wallpaper. A variable named `half` passed glslang but is a keyword to Unity's HLSL compiler: renamed.
- *Rule:* draw scattered clouds as things, with a flat base and a lit body, as G47 draws scattered things on the ground; don't cut them out of a noise. In HLSL never name a variable `half`, `near` or another type or keyword, even where glslang lets it pass.
- *Covers:* pages 2 and 8 (the only `CloudKind.Heaps`). Seen in the preview: page 8 look-back at 812 m, chase at 1,500 m, looks at bearings 300 and 120 tipped 20°, and the panel at 4,950 m; page 2 chase and crane at 900 m, looks at 60 and 240, and the panel at 4,300 m. `check_unity_shaders.py ComicSky`: ok. Not yet seen in Unity: check page 8's chase at 1,500 m and its LookBack shot at 760 m, page 2's chase at 900 m and its panel, Unity's own compile of the sky shader, and the sky's GPU time on a phone (estimated at about the old path's cost, eight cells at most).

**G80. Round page 8's trackside camera, the painted scrub lay on the ground as green lily pads (15 Dec 2026).**
- *What:* the preview's new `story` view of page 8's Trackside shot (8 m up, at 2,470 m): beside the road lay smooth olive discs a metre or two across with a dark rim, flat on the red dirt like lily pads or moss. Hiding every scenery model (`PREVIEW_HIDE`) left them: they were the ground shader's painted scrub (`OLD_Scrub`, G47).
- *Why:* a painted bush is traced along the view's slant, but only as far as its four cells allow (`OLD_ScrubCell`, 40 degrees up in the desert, 53 on the coast); lower, the slant is cut short and the bush is drawn as if seen from 40, squashed flat. The single bushes were kept down to a pixel stretch of 2.4 (25 degrees up), so between 25 and 40 degrees they lay flat. WORLD.md already said "seen lower than about 40 degrees, the bushes are their share": the code had drifted from it. The drone and the chase never showed it: the drone looks down steeper than 40, the chase lower than 25.
- *Fix:* the hand-over is taken from the same slant the cells allow, not the pixel's stretch: below it the bushes thin out to their share and, close by, to bare ground where the scenery's own bushes stand. A bush a few dozen pixels across (from 1.5 to 3 cm a pixel) holds down to 1.8 times the slant, about 25 degrees in the desert, as before: squashed that small, it doesn't show, and the drone's far edge keeps its stands.
- *Rule:* when a trick holds only within a range (here, how low a bush can be seen standing), take its cut-off from the trick's own limit, not from a stand-in measure set by eye.
- *Covers:* the painted scrub on pages 7, 8 and 9. Seen in the preview: page 8's trackside at 2,470 m (the pads gone), its drone at 2,560 m (unchanged but for a few small bushes at the far edge), high and chase at 1,500 m (unchanged), page 7's drone at 3,000 m and page 9's high and trackside (unchanged), page 9's drone at 400 m (a few big bushes gone at its far edge). `check_ground.sh`: compiles. Not yet seen in Unity: check page 8's Trackside shot.

**G81. Past a town's end, a ghost of pavement lay over the verge (15 Dec 2026).**
- *What:* from page 9's Trackside and drone shots at the last drift (3,560 m), the grass inside the bend was crossed by the faint grid of a pavement's slabs, and the far side was a pale plaza fading into the field. Page 1 past the South Side (820 m), page 7 past Old Town (2,620 m) and page 9 before Los Angeles (670 m) had the same: a pale apron of slabs, 20 m wide, fading into the verge for tens of metres past the frontage.
- *Why:* the highway's verge band was `lerp(verge, pave, town)`, the town's ground share taken as the pavement's. A town's ground fades out over 80 m past its ends (`Land.StripAt`), but its frontage only showed above nine tenths of it; between, the band was plain slabs at the town's share over the grass. Page 9's drift lies in a 120 m gap between two towns, so the share never fell far and the whole corner was half paved.
- *Fix:* `OLD_PaintGround` takes one cut, the frontage's own (`smoothstep(0.86, 0.94, town)`), for the pavement in the band: the frontage, or the verge. The town's lots beyond the band keep their fade.
- *Rule:* built ground (a pavement, a curb, a car park) ends at a line; never fade it by a share meant for land, or it lies on the grass as a ghost.
- *Covers:* every town's ends on pages 1, 3, 7 and 9. Seen in the preview: page 9's drone at 3,560 m and Trackside (the grid gone, grass in the bend), page 9's chase at 670 m (grass up to the frontage, not a pale apron), page 1's chase and drone at 820 to 840 m, page 7's chase and drone at 2,620 to 2,640 m. `check_ground.sh`: compiles. Not yet seen in Unity: check page 9's Trackside shot at the drift and page 1 past 800 m.

**G82. Far bushes stood on page 8's desert as white ticks (15 Dec 2026).**
- *What:* from page 8's high camera at 1,500 m, beside nearly every far bush stood a thin pale upright line a few pixels tall: white dots across the whole plain. Hiding the bush (`PREVIEW_HIDE`) took them away; drawing its middle version everywhere instead of its far one did too.
- *Why:* past 50 of its heights the bush is three crossed cards carrying its picture (`Leaves.LOD2`). On its colour map that picture sits right beside the opaque bark strip (the left quarter). In the small mips a far card is drawn from, the bark's colour and its full alpha are averaged into the picture's left edge, which then passes the leaf cut: each card stood with a pale strip of bark down its side. The cedar, the cottonwood and the dead tree have the same map.
- *Fix:* the bark strip is saved clear, its colour kept (`photo_lib.finish_atlas`, from `r66_trees.save_atlas`): only the wood reads it, and `ComicToon` reads no alpha. The fill for the leaves' clear pixels takes nothing from it either. The four maps were redone from their saved files, so no model was rebuilt.
- *Rule:* on a map shrunk for distance, nothing opaque may lie beside a cut-out's picture that the cut-out doesn't own: give the cut-out clear space, or make the neighbour clear where only an opaque shader reads it.
- *Covers:* every far bush, cedar, cottonwood and dead tree on every page. Seen in the preview: page 8's high camera at 1,500 m (the ticks gone; the far bushes are small olive and brown clumps), page 3's high camera at 1,200 m (the trees as before). Not yet seen in Unity: check page 8's high or drone camera over the plain, and a far tree line on pages 2 and 3.

**G83. Page 8's mesas zigzagged like an accordion and stood in tents (15 Dec 2026).**
- *What:* from page 8's chase camera at 900 m, the mesas either side of the road had faces folded in a zigzag, light and dark, like an accordion, and their upper tier rose to a ridge like a tent's, not a flat top. From the high camera a far mesa's top tier, 3 km off, stood as a pyramid. Page 7's mesas had the same faces at night.
- *Why:* a mesa's cliff rises 26 to 52 m over 5 to 8 m. Its tiles, a kilometre and more off, have 16 to 64 m cells, so each square the rim crossed drew part of the cliff, like the canyon's cap rock before G58, and an upper tier narrower than two cells stood on one vertex. The mesas' tiers were laid out by the noise's value, not in metres, so how wide a cliff was depended on how fast the noise changed there.
- *Fix:* the tiers are laid out in metres in from each rim (`Landscape.MesaTiers`: the noise above the rim over its slope), and `Landscape.SnapToCliff` moves the grid's points onto the mesas' feet and rims as it does the canyon's, at every tile size. A point on a tile's edge moves only along it, by its own tile's cell; the finest cell's rule rounded the tops into tents again. Where a 16 m tile met a 32 m one, a tile's corner, which can't move, made a ramp across the face that was lit as ground and drew a pale streak: a point joined to a face by a grid edge steeper than 45 degrees now takes the face's normal (`LandTiles.Build`, `Lit`). A point standing 12 m over both its neighbours one way across the grid is let down to the higher of them, so a top too narrow for its tile lies flat until finer tiles hold it. Among the mesas the skirts hang a fifth of the mesa's height. The snap first made page 8's preview export at 900 m take 5.5 s, up from 3.6 s: each land vertex asked for the nearest road five or six times (the mesas' noise is held down near the road), and far from the road a search looked through all 441 of its 32 m buckets before giving up. `RoadIndex.Nearest` now rules a far point out first, by its distance to the coarse points less the furthest any road sample lies from one. That is exact: pages 1, 3, 6, 8 and 9 came out byte for byte the same. Page 8's export now takes 2.4 s, and the other pages' 8 to 16% less than before.
- *Rule:* lay a landform out in metres, not by the value of the noise it comes from. Light a point as the cliff it is joined to, not by where the grid happened to put it. Before adding work to every land vertex, time a tile build: a search that finds nothing costs the most.
- *Covers:* every mesa on pages 7 and 8, and page 8's canyon (G58), which now uses the same code. Seen in the preview: page 8's chase at 300, 900, 1,700, 2,300, 2,600 and 3,100 m, high at 900, 2,600 and 3,100 m, side at 2,900 m and drone at 3,100 m (sheer faces, flat beds and tops, no pale spikes in the canyon), and page 7's chase and high at 1,400 m (as before). `CoreTests.CliffTilesMeetTheirNeighboursWithNothingFolded`; the sims pass and it compiles against Unity's libraries. Not yet seen in Unity: check page 8's mesas from the chase camera at 900 m and the high camera, and the canyon at 2,600 and 3,100 m.

**G84. Seen from under it, a fair-weather heap stood on a plate (15 Dec 2026).**
- *What:* looking up at 35 degrees from page 8 at 1,500 m, each heap's flat base was one even lilac grey to a crisp, perfectly smooth ellipse, with the lumps standing round its rim like a crown: a cake on a plate. Where the base met the sides, faint spokes fanned out from a hub. From the chase camera the same base showed as a smooth pale disc under each cloud.
- *Why:* `OLD_HeapLump` shaded the base by how far a point lay from the middle over the outline's radius, and that radius was lumped by the way the view came, not by the point. So the shade changed with the view's angle and fanned out as spokes, and with nothing else on it the base was flat. The outline's lumps were damped almost to nothing at the base, so its edge was a true ellipse.
- *Fix:* the base takes its shade from the point itself, over the heap's own radius: darkest under the thick middle, in soft blotches of smooth noise that also break the dark middle's edge, and paler toward the thin edge. The edge only pales when the view looks up steeply (`smoothstep(0.3, 0.6, rn.y)`). Seen low, the view through the edge runs on into the whole heap, and paled there each base had a saucer's pale lip. `OLD_HeapShade` darkens the base's grey by that shade. The outline's lumps now scallop the base's edge at nearly half their strength. Seen from the side the base is still cut flat, so its line stays straight.
- *Rule:* shade a surface by where the point is, not by a measure taken along the view. Light that comes through a cloud's thin edge only shows where the view crosses the edge alone. Billowed noise draws its creases as thin dark curves, so blotch with smooth noise.
- *Covers:* every fair-weather heap on pages 2 and 8. First tries: billowed blotches drew a dark ring round the middle, and a pale edge at every angle made a saucer from the chase camera. Seen in the preview: page 8 looking up at bearings 90 and 180, tipped 35 degrees, at 1,500 m; its chase at 2,300 and 3,100 m (a flat grey band under each cloud, no spokes); page 2 looking up at 60 and 240, tipped 30 degrees, at 900 m, and its chase there (a slightly darker base, no spokes). `check_unity_shaders.py ComicSky`: ok. Not yet seen in Unity: check page 8's chase at 1,500 m and a look up at a heap overhead, if a shot gives one.

**G85. After G51 the desert's stones were still orange candy from above (15 Dec 2026).**
- *What:* from page 8's high camera at 1,500 m, the boulders and stones were bright orange blobs on the dusty brown desert: their sunlit tops #CF6E3B beside the soil's #81573A. In the chase view there, the boulder by the road was a brighter, more candied orange than the red cliffs it broke from: (202,99,42) against their sunlit (158,94,79).
- *Why:* G51 set the stone's saturation by the reference sheet, but a model and the ground do not render a colour alike. Page 8's soil, #60453A, painted on the boulder (with its normal and surface maps) came out (152,75,40), 74% saturated; on the ground the same soil comes out (134,102,86), 36%, because the ground's photos and dust grey its base colour. Page 8's grade (saturation 1.12, contrast 1.22) widens the rest: the stone's tops, (128,83,62) in its map, were half again as red as the soil in linear light. Two more things lifted them. The sand on their tops was a pale buff (#BF9470), lighter than the darkened ground, and their varnish lay in a few streaks only.
- *Fix:* in `tools/blender/r66_rocks.py`, the stone is treated as `Palette` treats the desert ground. Its colour ends a fifth darker than the sheet and two-fifths of the way to a warm grey of the same lightness. Varnish covers its weathered faces in broad patches as well as the streaks down the steep ones, and the fresh chips stay red. The sand on its tops, and the soil at its foot, are the desert soil's own colour. Lichen spots are at half strength. `rock_large` and `rock_small` were rebuilt with `--only`. Only their colour maps changed: the normal maps differed by bake noise alone and the FBX files only in their timestamps, so both were kept. `verify_exports.py`: 119 models, 0 failed. Their tops now average (102,76,64) in the map. In the preview, page 8's boulder by the road shows sandstone strata in the cliffs' own red-brown, and from above the stones sit in the soil as dusty red-brown rocks.
- *Rule:* match a model's colour to what the ground beside it renders as in the page's own frame, not to the palette's base colour or a sheet on grey. Under a strong grade, give a model the same greying the ground got. To test a colour on a model in the preview, put a flat colour file beside the model's own `_normal` and `_surface` maps. `render_look.py` looks the maps up beside the colour file, so a colour file elsewhere drops them too. The first test here did that and wrongly pointed at the lighting.
- *Covers:* every `rock_large` and `rock_small`: pages 4 to 8 (`Scenery.Outcrops` on red-rock land, and page 8's own rocks). A stronger try (half-way to grey, a quarter darker) took page 7's pre-dawn boulders to black, (18,0,0), and page 4's under the storm to black lumps, so the milder rule was kept: page 7 (37,10,0) to (24,6,7), page 4 (50,31,20) to (34,27,18) beside its grass's (81,76,47), page 5 (77,49,72) to (64,48,72). Seen in the preview only: page 8 high and chase at 1,500 m; pages 4 to 7 looking from 30 m at their nearest outcrops. Not yet seen in Unity: check page 8's high and chase shots at 1,500 m.

**G86. Page 8's creosote stood on the desert as mustard pompoms (15 Dec 2026).**
- *What:* from page 8's high camera at 1,500 m, every bush was a round mustard-yellow blob on the brown desert, its sunlit side (149,108,53). Frame 8's scrub is dark olive. From the chase camera the bushes by the road were golden too.
- *Why:* the bush's leaves are the owner's `bush_leaves` photo, cut out at its own colour, a khaki (median (122,105,64), hue 43, saturation 0.48). That is lit brighter and yellower than a leaf in shade is, as the cottonwood's photo was (RENDERING, "The cottonwoods were pale yellow-olive"), and page 8's warm sun and its grade (saturation 1.12, contrast 1.22) pushed it to mustard. The cottonwood had been toned down at the source; the bush never was.
- *Fix:* the bush's leaves are toned in `r66_trees.build_sagebrush` as the cottonwood's are (light 0.6, colour 0.62), then turned a little green: `photo_lib.tone` takes a tint now, each channel scaled (0.8, 1.0, 0.9) after the tone. Toned alone, they lit as dark brown balls, (112,78,56); with the tint they read as olive. The leaf median is (82,83,62) now, hue 61, saturation 0.25. `bush` was rebuilt with `--only`; only its colour map changed (the FBX differed in its timestamps alone, so the old file was kept). `verify_exports.py`: 119 models, 0 failed.
- *Rule:* a photo cut-out keeps the light and colour the photo was taken in. Tone every one to the plant's own colour in shade before it goes on a model, and look at it under the brightest, warmest page it grows on.
- *Covers:* every bush on every page: roadside props, tree lines, farmsteads and towns, the tall verges on the desert and coast, and the desert's creosote. Seen in the preview: page 8 high at 1,500 m (dark olive clumps with lit olive tops, lit side (112,87,59)), its chase at 1,500 m, and the chase on pages 2 (900 m), 3 (1,500 m) and 5 (600 m), where the few bushes in frame are only a little darker: page 3's lit (57,56,47) to (41,44,40), page 2's (193,145,87) to (149,118,76). Not yet seen in Unity: check page 8's high camera over the plain and a bush by the road on pages 3 and 9.

**G87. From the drone, the road was bubble wrap (15 Dec 2026).**
- *What:* from page 8's drone at 1,500 m the asphalt was covered in an even grid of small dark spots, pale rings and little V-shaped ticks, about 20 pixels apart, like bubble wrap. From the chase camera the same ticks crossed the road in regular rows behind the car (pages 2 and 8).
- *Why:* the ground photos are tiles, the asphalt's 1 m across, and from the drone a tile spans only about 23 pixels. The photo's few dark stains and its one crack repeated with it. Without the photos the grid went; with the tile set to 2 m its spacing doubled. `OLD_GroundPhoto` hid the repeat with a second take of the tile, turned 37 degrees, mixed in by a noise 4.3 m across. Wherever that noise was away from its middle, one take showed alone, and where both showed their blend still repeated every tile. Offsets stepped by the same slow noise only broke the grid up in places: over the 2 m between steps the photo still repeated.
- *Fix:* `OLD_GroundPhoto` makes its own smooth noise over the photo's tiles (`OLD_PhotoNoise`, 1.3 cells a tile). Stepped eight times over its range, it picks one of eight offsets into the photo, so each patch under a tile across is taken from another place. One take cross-fades into the next, the brighter grains lasting longer, as stones lie over each other. A row photo moves only along its rows. The samples are as many as before (two of the colour, two of its coarse mip, two of the relief). The callers' `seed` was only for this, so the parameter went (`ComicGroundPaint`, `ComicRoadPaint`).
- *Rule:* to hide a tile's repeat, change what is taken from it within the tile's own span; mixing in a second fixed take only blends two repeats. Test a ground photo from the drone, where a tile is a few dozen pixels across.
- *Covers:* every ground photo on every page: the road, the shoulders, the verges and fields, the town lots. Seen in the preview: page 8's drone at 1,500 m (no grid; scattered grain and the odd crack), its chase there (the same grain and contrast, the ticks scattered), page 2's chase at 900 m, page 3's drone at 600 m (the rows kept), page 7's drone at 1,400 m (only fine grain changed). `check_unity_shaders.py`: all 11 shaders ok; `check_ground.sh`: ok. Not yet seen in Unity: check page 8's drone and chase at 1,500 m, and page 3's drone over the fields.

**E13. The old plan's comic pages played on the new pages (15 Dec 2026).**
- *What:* page 3, the Chain of Rocks, opened on the old plan's Springfield page ("Two days out of Chicago"), and page 6 closed on the old Level 8's page. Pages 1 to 5, 7 and 8 had no page after them at all.
- *Why:* a page's comic page before it was found by its number (`"l" + n + "_intro"`), the one after it by a field (`LevelDef.OutroCutscene`). When the pages were renumbered for the nine-page plan, the old ids stayed in `Cutscenes`, so a new page 3 found the old Level 3's page, and the field still pointed at the old Level 8's.
- *Fix:* both are found by number (`Cutscenes.For`, with `MinBond` for the post-credits page), the field is gone, the old pages are rewritten, and every page has both ([STORY.md](STORY.md)). `CoreTests.EveryPageHasItsComicPages` checks all nine.
- *Rule:* find a page's parts the same way everywhere, and when pages are renumbered, search for every id made from the old numbers.
- *Covers:* all nine pages, headless. Not seen in Unity.

**E14. A short balloon hid the first word of the one under it, and the tails ran out of the frame (15 Dec 2026).**
- *What:* the checker's story run at 9f374ef, page 3's outro, panel 2: Cal's "She'll get us there." covered "Cal." at the start of the radio's balloon, and the radio's tail was a thin spike from the balloon to the panel's top-right corner and past it. Every other tail pointed down out of the panel's foot, although the speaker was in the shot. In June's close-ups her sketchbook, held edge-on at her side, was a red bar cut by the frame.
- *Why:* the balloons were stacked up from the panel's foot, each raised by its own height times its place, so a short balloon over a tall one came down on it. The first said was the lowest, against reading order. The tails were aimed at fixed points: 20 px under the panel for a speaker, outside its top corner for the radio.
- *Fix:* `CutscenePlayer.Balloons` sizes every balloon first and stacks them by their real heights, the first said highest. Each balloon stands over its speaker's mouth, found from the panel's camera when the shot is taken (`Mouth`), and its tail points at it, 38 px at most. A speaker out of the shot gets a short tail down toward the car, and the radio a short zigzag kept inside the frame. Close-ups show June's sketchbook only when she draws.
- *Rule:* lay out text boxes from their measured sizes, never from one box's size times its index. Point a tail at what speaks, and keep it short and inside the panel.
- *Covers:* every comic page's panels. Compiled; not yet seen in Unity: check l3_outro panel 2 and a two_shot.
- *Then (15 Dec 2026):* in `june_sketch` (l1_intro's "She wouldn't leave without her sketchbook") the book was still a thin red bar down the panel. As modelled it hangs from her right hand with its covers to the side, so a camera in front sees its edge. `CharacterPuppet.LapBook` now holds it open while she draws: its left edge in her left hand, the cover tipped 35 degrees up toward her face, the long side running away from her. The book's axes come from its mesh's bounds, not from the hand bone. Compiled; not yet seen in Unity: check l1_intro page 2's June panel and l4_outro's.

**E15. At night the comic pages' faces were silhouettes, and "A barn near Adrian" showed only stars (15 Dec 2026).**
- *What:* the checker's story run of pages 6 and 7 (at 9f374ef): June's face in l7_intro panel 2 measured L* 2 to 5, and Cal's close-ups and the l7_outro two_shot showed only outlines against the Milky Way. l6_intro's first panel, captioned "A barn near Adrian, Texas", was stars with no barn and no ground.
- *Why:* the night pages' moon stands behind the car, so the chase camera sees the car's tail lit (`Palette`, night). The close-ups look back at the faces from in front, so they saw only the moon's rim and the fill. `sky_stars` looked 59 degrees up, past the horizon.
- *Fix:* `CutscenePlayer.Dash` puts a warm point light 0.6 m in front of the faces and 0.3 m below, as a dashboard glows, lighting the people's layer alone, as strong as the moon would be face on. It fades out as the light reaching the faces from the camera's side, the sun's or moon's plus the fill, rises to 0.5, so it is off by day. `sky_stars` now looks 19 degrees up from 2.2 m over the car, so the horizon sits a fifth up the frame with the barn on it.
- *Rule:* a light set for one camera (here the chase camera's view of the car) can leave every other camera in the dark. Check each shot against where the light comes from, and give close-ups a key of their own. A caption that names a thing needs a shot that shows it.
- *Covers:* the close-ups on every dark page (6, 7 and any dusk or storm panel where the sun is behind the faces), and both `sky_stars` panels. Compiled; not yet seen in Unity: check l7_intro panel 2, l6_outro panels 2 and 3, the l7_outro two_shot and l6_intro panel 1.
- *Then (15 Dec 2026):* Cal's face read (L* 10 to 20) but June's in l7_intro stayed L* 0.4 to 1. The glow is a child of the panel camera, and `Shot` placed it before moving the camera to the shot, so it moved with the camera by however far the last panel's camera stood. June's panel follows `road_ahead` (6 m up, 3 m back), so her glow landed metres from her face. Cal's follows hers, a close-up from about the same place, so his landed near enough. The camera is now posed first. Rule: set a child's world position only after its parent has moved. Compiled; not yet seen in Unity.

**E16. The comic page after each level saw the road stop (15 Dec 2026).**
- *What:* the outros are shot where the page ends. In the preview of their shots at End − 2, the asphalt stopped in the desert on page 7 and in the field on page 4. Page 3's truss deck ended in the air over the trees, and page 1's Skyway was cut off with its lamps.
- *Why:* every road was built to 40 m past End, enough for the play camera, which looks back at the car. The outros look on down the road: `road_ahead` aims 60 m out from 6 m up, and `car_rear` and `car_wide` see past the car to the horizon.
- *Fix:* every page's main road runs on `LevelDef.RunOut` (500 m) past End, its end lying in the haze a few pixels under the horizon, and the fences and trees along it run on too. Page 5's road can't run further: at 600 m its return leg crossed its own outbound road. Page 3's bridge now lands at End + 50, and the road runs 40 m straight off it, then turns left along the bench under the bluffs. Straight on, it cut a notch through them; with the bend at the bridge's end, the land inside the bend stood in a step, because the ground under a bridge isn't blended to the road. The bluffs are 60 m (were 70): along the new road their ravine sides stood at 0.86 m a metre, over the 0.8 that `TheLandNeverStandsInWalls` allows near a road. Page 9 is unchanged, because the boat waits off the pier's end. The preview's `shot` mode poses `road_ahead`, `car_rear` and `car_wide` as `CutscenePlayer` does.
- *Rule:* check every camera from where it really stands, including the ones that only run after the page ends. A road that a shot can see must run out of sight.
- *Covers:* all nine pages' outros, headless, and pages 1–8 in the preview at End − 2. Not yet seen in Unity: check the outros' road_ahead, car_rear and car_wide panels on pages 1, 2, 3, 4, 7 and 8, and page 3's panel freeze, now that the bridge lands 50 m past End.

**E17. Page 3's outro looked at the car through the truss (15 Dec 2026).**
- *What:* page 3 ends on the Chain of Rocks bridge, and its outro's `car_wide` panel ("The Stallion limped across Missouri, steaming.") stood 9 m off the car's right. In the preview at End, the truss's bottom chord and a gusset plate filled the frame's lower half, and the railing ran across the car's doors.
- *Why:* the comic shots round the car were offsets from the car alone (9 m right and 4 m ahead), with no idea of what stands there. The deck's edge is 5.4 m from the road's middle and the car drives the far lane in the Panel Run, 2 m left of the middle, so 9 m out put the camera 1.6 m past the deck's edge, outside the near truss: the same fault as G73's panel camera.
- *Fix:* `ShotCamera.Comic` (Core) poses `car_wide` and `car_rear`, and both `CutscenePlayer.Shot` and the preview's `shot` mode call it. On a bridge the game builds (railing or truss at the road's edge, `BridgeDef.Model` null), the camera stays on the deck, 0.7 m inside the edge as the Panel Run's does, and `car_wide` stands further ahead to keep its 9.85 m from the car. Off bridges, and on page 9's pier (a Meshy model with the sea past it), nothing changes. The preview now also puts the car in the Panel Run's lane for shots after the run starts, as the game does.
- *Rule:* a camera placed as an offset from the car must ask what stands at that offset. A bridge's edge is the one place the game knows there is a wall of steel beside the road.
- *Covers:* `car_wide` and `car_rear` on every page; only page 3's outro changes. Seen in the preview: 3:4500 car_wide (the car on the deck, the far truss and the river behind) and car_rear, 1:4600 car_rear (same as before), 9:5200 car_wide (unchanged). Compiled; not yet seen in Unity: check l3_outro's car_wide panel.
- *Then (15 Dec 2026):* the checker's run of the outro saw "a flat grey box" at the right of the panel, behind the car: the near truss's bottom gusset plate, 1.5 m square and paler than the steel, standing on the deck like a block. The gussets now taper from 1.4 m wide on the chord to 0.6 m up the vertical, in the paint of what they join (the bottom ones in the chord's rust). Seen in the preview at 3:4500 car_wide; not yet seen in Unity.

## H. Audio

**H1. Engines that didn't sound like their cars (a17d322).**
- *What:* the owner, 3 Dec 2026: "make sure each car engine and vroom sound are 100% match in real time relevant cars". The little Kite was louder than the Stallion; pops on a lift ran all the way down a coast; the sound was hard-clipped at the top; every car started with one canned sound.
- *Why:* each car's loudness was set by its raw level, not by how loud it sounds to the ear, and the start was a single canned one-shot.
- *Fix:* each of 17 cars has its real engine, gearbox and firing order (`EngineModel`, `EngineSynth`), loudness set as heard (A-weighted), pops in a short burst after a lift, a soft limiter, and its own starter. `EngineTests` drive every car in the real physics.
- *Rule:* set loudness as the ear hears it, and listen in Unity before calling a sound done: these engines haven't been heard in Unity yet.

**H2. Voiced lines that Whisper heard as other words (15 Dec 2026).**
- *What:* the first check of the 501 voiced clips had 21 over 25 percent word error. June's "Ew." was heard as "you", "Gas can" as "Gaskin", "Eat flare!" as "Neat flare", "Cal started in a Vance" as "in advance", June's "How?" as "Cal", and every time ("14:00") as a number.
- *Why:* three causes. The checker spelt out Whisper's "1400" as a number before reading it as a time. Kokoro blurs a line of a word or two, and at some speeds puts a sound before it. And some words sound like other words ("a Vance").
- *Fix:* the checker reads "1400", "O340" and "12.02" back as times. `check.py --retake` makes a failing clip again at other speeds and keeps the first take heard right, in `takes.tsv`. Lines no take fixed were reworded: "Yuck! That's so gross.", "Wow.", "Gas can, on the left!", "Fine. Be like that.", "Cal's first car was a Vance.", "How do they know?". All 501 now pass, with a mean word error of 0.005.
- *Rule:* hear every generated line back before calling it done, and change the words rather than keep a line a listener could mishear.
- *Covers:* every voiced line, headless. Not heard in Unity.

## I. UI and input

**I1. Input that Unity 6.3 broke, and menu presses that leaked (54c8eeb, f492793, 409d67f).**
- *What:* the old input calls threw errors; Unity's Build button asked to save an Untitled scene; the menu buttons took no input; a tap anywhere picked the highlighted title item; a handbrake press could skip a cutscene panel or pick "back on the road"; Escape could pause and unpause at once; Continue showed before any save.
- *Why:* Unity 6.3 switches to the new Input System, and the game's IMGUI buttons get no input events in that mode; the build's scene list was empty; a tap counted as Enter; menu presses lasted more than a frame and survived screen changes.
- *Fix:* every device read goes through `RawInput`; the editor setup uses the Input System alone and puts `Boot.unity` first in the build list; buttons take this frame's click or tap (`ComicGui.Hit`); menu presses last one frame and clear on every screen change.
- *Rule:* one input source for everything, read once a frame; a press is used by one screen only.

**I2. The HUD drawn in the wrong place on phones (a78c6c5, 9197ccc).**
- *What:* the dash's seven-segment digits came apart on phones, their upright strokes hundreds of pixels off; HUD elements overlapped and sat under the Dynamic Island.
- *Why:* `GUIUtility.RotateAroundPivot` takes its pivot in unscaled screen pixels, so under the HUD's scaling every rotated line drifted; the elements had no zones of their own.
- *Fix:* `ComicGui.Rotate` turns inside the scaling; every element has its own zone inside `Screen.safeArea`.
- *Rule:* check the HUD at the phone's size and shape, not only on a monitor.

**I3. PHOTO never took a photo (2f29a84, b0e46fc; fdc5e18).**
- *What:* in the owner's Level 8 playtest, 0 of 5 photos, though June asked. After the first fix, tapping PHOTO with a landmark in view still took none.
- *Why:* a landmark counted as in view from 170 m, under four seconds at 160 km/h, and the prompt was a small caption with PHOTO dim. Then, found by injecting touches in the checker's Unity player: a tap whose press and release land in the same input update is already up when it is read, so it never counted. GAS and the arrows are held, so they always worked.
- *Fix:* landmarks in view from 260 m; PHOTO blinks while one is; the prompts name the button as it is labelled. `RawInput.Touch` counts a touch that went down this frame even if it has lifted; DRIFT presses are kept until the sim reads them, so a tap between two sim steps counts.
- *Rule:* test every tapped button with a press and release inside one frame, not only held ones.

## J. Reference images and prompts

**J1. Look images went wrong where the prompts left gaps (9daccc4).**
- *What:* June rode on the bonnet; the heroes sat backwards in the car; the night was bright; the Kite wore a real make's badge; the war rig grew a second crane boom; Cal drifted toward a real actor's face.
- *Why:* the prompts didn't say where the camera stood, who sat where facing which way, or how dark the light was.
- *Fix:* each look prompt spells out the shot (camera place, height, lens), the seating, the light with a real exposure, and hard rules: no badges, no doubled parts, original faces, June ten and looking it. Each card has a one-line fix for each failure.
- *Rule:* say everything the picture must show; an image tool fills every gap with its own guess.

**J2. Images refused (0433847, 8b58fcc).**
- *What:* the Springfield look image was blocked for violence. Image tools also refuse infected children.
- *Why:* the prompt had the car shoving the infected aside.
- *Fix:* the action images are near misses with clear ground between, and the tone is described instead of listing gore. The young infected runner is a woman of about 19; all the infected are adults.
- *Rule:* describe the tone, never the gore; the infected are adults.

**J3. Cal's car changed from image to image (d11e2ca, 04387c8, 4505d30, 082e69e, 6f2c2f0, d8d9ec6).**
- *What:* the window grilles were cut away round the heroes' faces; once made solid, the glass behind them went missing; one diesel can or two, a cage on each lamp or one over the grille; the roof load along the roof in the side views and across it from front and back.
- *Why:* each prompt described the car in its own words, and image tools draw whatever a prompt names, even when it says the thing isn't there.
- *Fix:* `tools/prompts/stallion.py` holds the car part by part, with counts and places, and every prompt shares it; each window in three layers (grille, glass, people); a bare roof, described without naming what's stowed; the four-view sheet is the master reference.
- *Rule:* one parts list for each hero object, shared by every prompt; describe the four views as one object turned round.

**J4. Stiff, flat hands in the A-pose (74a681e, dc61979, cf85a61).**
- *What:* the characters' front views came out with stiff, flat, outstretched hands.
- *Why:* the pose asked for hands "open and flat, the fingers straight". The fix reached the view prompts first, then June's Meshy prompt, then the rest, where the wording broke across a line.
- *Fix:* a relaxed A-pose in every prompt: arms about 40 degrees out, elbows slightly bent, palms in, fingers gently curled.
- *Rule:* when a prompt's wording changes, search every prompt for it, allowing for line breaks.

**J5. A word in the prompt shaped the model (387cbc2, 7b70f42, f679e8d).**
- *What:* vehicles came out as chunky vinyl toys; boulders came out low-poly; the semi's side view showed two cabs; figures showed through the glass.
- *Why:* the prompts asked for toy-like shapes and "faceted" boulders, and didn't ask for one whole vehicle in each quarter with nobody inside.
- *Fix:* realistic, film-quality models with true proportions; weathered sandstone; one vehicle per quarter; nobody aboard.
- *Rule:* read every word of a prompt as an instruction the tool will follow.

**J6. Images as they came in (180453b, 2a388b9, 44773d4; f679e8d, 1c466e6).**
- *What:* the image tool painted the magenta background's pink into the grass seed heads; two characters' left views faced right; the barks didn't quite tile. The prompt-sheet generator stopped on models that have no sheet (the town and farm models, then `grass_tuft`).
- *Fix:* cut-outs take each pixel's colour from the solid plant round it and turn pinks back to straw; the left views flipped; the bark edges blended on the trunks; the generator lists models with no sheet and how they are made.
- *Rule:* check every delivered image against its prompt before using it; a generator lists what it can't handle instead of stopping.

## Standing preferences of the owner

Never re-propose what is rejected here.
- **Realistic and cinematic, with a comic tone** (29 Nov 2026: "Each and every tree, plant, grass, mountains, rocks, diners, farm, lighting everything should be cinematic and realistic."; "I need a 100% match with art look references"). Use the owner's models and photos (29 Nov: "I have provided you model right? make use of them for great texture.").
- **No sketch markings** (2 Dec): no ink lines, outlines, hatching, dots or speed lines in the picture. The comic print stays off until it is worked out again (29 Nov: "Revert back the comic filter first and let's work on it again"). No pencil construction lines on the end-of-page panel (3 Dec).
- **Landscape only**, even with the phone's portrait lock on (29 Nov).
- **Nine pages in a 48-hour trip** (30 Nov), approved with its four decisions: "I'm good with all the four decisions. But get the best." Frames the trip can't reach in their painted light are repainted (1 Dec: frames 2, 6, 7 and 8). The game clock is the story's: a slow run never fails on time.
- **Roads for drifting, and some pages side-on** (30 Nov: "The roads should be great for drifting. Also make some levels 2.5D with same controls but without steering."), with the drift assisted on every curve (10 Dec: "Whenever there is a curve assist the drift.").
- **The dead attack the car, are heard, and cost it speed by how many are hit** (29 and 30 Nov). **Corn and grass are crushed** by the car (30 Nov).
- **Every car sounds like its real engine** (3 Dec).
- **Every word is spoken, and every page has its comic pages** (15 Dec: "Complete the whole game, with all sub scenes and voices"), made with local stock voices, never a copied one.
- **Fix every car, not one** (2 Dec: "Not just for this car, analyze each and every car and fix them."; 12 Dec: "fix all the cars and all the levels").
- **Motion is smooth and realistic** (11 Dec: "When the car is in motion, it is juggling to left and right. Even when the car is jumping from the up hill. It should be smooth and realistic."): nothing on screen steps or shakes with the frame rate (C3, C8).
- **Placeholders for missing models** (30 Nov: "use placeholders for whatever we require from the new models"). The owner will supply the Bulwark M7 and Hoshi Kite models (3 Dec).
- **Work on `art`** (30 Nov: "Make sure we have all changes worked in any other branches, in this art branch. And work actively in art branch."), with the Unity session checking the work. The look test is a utility to run on a schedule and by hand (29 Nov).

## How to add an entry

Add an entry to the right section in the same commit as the fix: `**X9. Short title (commit).**`, then *What:* (what went wrong, as seen), *Why:* (the cause), *Fix:* (what changed, naming the files or types) and *Rule:* (what to do from now on). If the fix reached only some cars, characters or pages, end with *Covers:*, naming what it reached and what it didn't. If the fix is partial, or hasn't been seen in Unity, say what is still to do.
