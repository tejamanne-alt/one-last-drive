# The story's comic pages

The owner asked on 15 Dec 2026: "Complete the whole game, with all sub scenes and voices". The sub scenes are the
comic pages between the pages of the road. They follow the story's beats in [GDD.md](GDD.md) ("Cutscene beats") and
each page's Story and After the page in [NINE_LEVELS.md](NINE_LEVELS.md). Every word on them is spoken
([AUDIO.md](AUDIO.md#voiced-lines)).

## How they play

`GameFlow` plays a page's comic pages in this order:

1. The page before the road (`l{n}_intro`).
2. The page is driven, and it ends in its panel ([PAGES.md](PAGES.md)).
3. The page after the road (`l{n}_outro`), which carries the hours between this page and the next.
4. The safe stop, if there is one, then the next page's `l{n+1}_intro`.

A run with a Bond under a page's `MinBond` doesn't see that page (`Cutscenes.For`). Only the post-credits page has one.

`Game/CutscenePlayer.cs` plays the pages:
- **The page.** Panels slide, zoom or fade onto a paper page, under the page's title in a band above it. Each live
  panel is a 3D shot of the level's stage, made through the comic post effect. The shots round the car are:
  - `road_ahead`: the road ahead of the car;
  - `skyline`: the city across the frame from over the roofs, its towers and its smoke (page 1's "the city is
    burning"), at the bearings of the land's skyline and the look's smoke;
  - `car_wide`: the car from the side;
  - `car_rear`: the car from behind, the road running on ahead (these two are posed by `ShotCamera.Comic`, which
    keeps them on a bridge's deck inside its railing or truss: LEARNINGS E17);
  - `sky_stars`: the night sky over the land ahead, the horizon a fifth up the frame and what stands on it (page 6's
    barn) black against the stars.

  The sky and the horizon's rings are centred on the panel's camera while it draws (`DriveSession.HoldWorld`), as
  they are on the chase camera while driving. Until 15 Dec 2026 they stayed round the chase camera, so from
  `skyline`'s 12 m the rings sank 11 degrees and Chicago's towers stood below the houses (LEARNINGS G69).

  The page after the road is shot where the page ends, so every road runs on 500 m past its end
  (`LevelDef.RunOut`) and the shots see it carry on to the horizon (LEARNINGS E16). The preview poses these three
  shots with `shot <road_ahead|car_rear|car_wide>` ([tools/preview](../tools/preview/README.md)).
- **The close-ups.** `cal_driving`, `june_seat` (in her page's pose), `june_point`, `june_sketch` (drawing, her
  sketchbook out) and `two_shot` show the people in their seats, a little from below, against the page's own sky,
  with no car round them and Cal's hands on a wheel. The cars are Meshy shells with their glass painted on, so no
  camera outside one sees in, and inside one there is only its dark shell. The first close-ups looked at the car's
  roof and its rear window's grille, and at June against the black inside of the shell (the checker's comic run of
  15 Dec 2026). The panel camera draws only the people and the sky, each moved for the moment onto a layer of its
  own (30 and 31), and the drive's scenery is queued from the camera for every other shot, since it is drawn afresh
  each frame and the drive is stopped (without it the panels had bare land: no city on page 1).
  When the page's light doesn't reach the faces (at night the moon stands behind the car), a warm glow from the
  dashboard lights them from in front and below, the people alone (`CutscenePlayer.Dash`): on pages 6 and 7 the
  faces were silhouettes against the Milky Way.
- **Drawn panels.** Some panels are drawn, not filmed:
  - `sketch:N`: June's pencil of page N's frame, taken from the colour script's pencil sheet, on a sketchbook leaf set
    a little crooked;
  - `watch:N@HH:MM`: Cal's watch with its hands at that time, and June's strip of tape under it reading N, the hours
    left to sunset on Sunday;
  - `sketchbook`: her last drawing of the whole road, Chicago to the sea, with the watch and its tape at 0 in the
    corner.
- **The voices.** Each panel slides in, then its caption is read by the narrator and its balloons are said by their
  speakers, one after another. Each balloon appears as it's said, so the words are never read ahead of the voice. A
  panel holds until its last word, or for its `Hold` time if that is longer. A tap moves on and cuts the voice.
- **Balloons.** A panel's balloons stand in the order they're said, the first highest, each spaced by its own height so
  none covers another: at the foot of a close-up of Cal or June, at the head of a shot of the car. Each stands over its
  speaker where the shot shows them, and its tail is short (38 px at most) and points at their mouth, found from the
  panel's camera; a speaker out of the shot gets a short tail down toward the car (`CutscenePlayer.Balloons`). June holds her
  sketchbook only in `june_sketch`, open in her hands with the cover tipped up to her (`CharacterPuppet.LapBook`).
- **Radio.** A voice heard over the radio (`Say(..., radio: true)`) has a pale-blue balloon with a short ink zigzag up
  and out toward the panel's nearer side, and its clip is made through the radio.

## The rules the pages keep

- **Nothing is said twice.** The beats played in the car stay there: Kessler's call on the Skyway, the photograph,
  the stars, "Will we make it?", "18:29. The boat is still there." The comic pages fill the hours between them.
- **June is silent until page 2's panel.** Her first words are "You drive like a grandma." at the end of page 2, so
  she has no balloon on the pages before it. A test checks this (`EveryPageHasItsComicPages`).
- **The last page answers the first words.** On the post-credits page, years later, Cal says June's first words back
  to her.

## The pages

| Id | Title | Where and when | What happens |
| --- | --- | --- | --- |
| `l1_intro` | The Find | Chicago, Friday 9 October | The city burning. Kessler finds the girl whose blood stops the virus: "Her name is June. She's ten." |
| `l1_intro` | The Hire | An underground garage | Kessler hires the city's best driver. "I don't do kids." Then he sees the kid and her sketchbook: "...Get in the car, kid." VRRRM. |
| `l1_outro` | Pontiac | Friday night | The long way round the city. Cal sleeps six hours at the Pontiac diner; June draws (`sketch:1`). |
| `l2_intro` | Silence | Pontiac, Saturday 06:45 | The tank nearly dry, the dead in the car park. "Morning." Not a word back. "Suit yourself." |
| `l2_outro` | First Words | I-55 south | Now she's started, she doesn't stop: "And you hold the wheel like it owes you money." "It does." Then the rain. |
| `l3_intro` | The road eats itself | The Chain of Rocks, Saturday 10:00 | "One lane, a mile long, and a bend in the middle." "Is it safe?" "It's standing." |
| `l3_outro` | Missouri | Saturday, 10:45 to 16:00 | The Stallion limps across Missouri. Kessler on the radio: the storm chasers left a car at Catoosa. The sky over Oklahoma turns green. |
| `l4_intro` | Lightning sight | Catoosa, Saturday 16:00 | A supercell on the dryline. "The sky's the wrong colour." "That's hail. Or worse." |
| `l4_outro` | After the storm | I-40 west | Racing the sunset. Neither mentions her hand on his arm; she draws the storm instead (`sketch:4`). |
| `l5_intro` | Tail-whip | Shamrock, Saturday 19:20 | On fumes in the last light. "There's a station in Shamrock. If it's still standing." "I'll watch the mirrors." |
| `l5_outro` | The Photograph | Past Amarillo | The Kestrel on its rims. Cal puts the photo back in the visor and doesn't hide it. June draws the station, a girl with a frown in the corner (`sketch:5`). |
| `l6_intro` | Lights off | A barn near Adrian, 22:15 | The only thing in it that runs: a 1949 convertible. "The roof comes OFF?" |
| `l6_outro` | The Constellations | Into New Mexico | The names of the stars and the gears. Kessler breaking up: "Bishop's people... they know what she is... Albuquerque..." (`sketch:6`). |
| `l7_intro` | Hunted | Old Town, Sunday 02:30 | Searchlights in every lane. "They're looking for me." "Lights off. We go wall to wall." |
| `l7_outro` | Radio Silence | I-40 west at dawn | No more Kessler, just the tape: 15 (`watch:15@06:45`). The Syndicate holds the interstate past Flagstaff, so Cal turns south. "Does a supercar have cup holders?" "Not this one." |
| `l8_intro` | The watch | I-17, Sunday 11:15 | Down off the plateau into the desert. The tape says 7 (`watch:7@11:15`). "Hold on to something. It's downhill from here." |
| `l8_outro` | The desert | Phoenix to Blythe | I-10 west. Bishop's people hold the Colorado River bridge, so it's the old road through Blythe (`sketch:8`). |
| `l9_intro` | Hand-off | San Bernardino, 16:45 | The Stratos dies at a dead dealership. On the lot, a Vance Thoroughbred: "Then I'll finish in one." June makes the tape 2 (`watch:2@16:45`). |
| `l9_outro` | The Pier | The end of the pier | Dr. Park's crew kept the boat: "June Okafor? We've been waiting a long time for you." "Are you coming?" "Somebody has to drive you home after." June's last drawing, the tape at 0 (`sketchbook`). |
| `l9_outro` | Years later | Bond 75 and up | June, grown, drives Cal down the coast. "You drive like a grandma." She grins: "A fast one." |

## Changing a page

1. Edit `Cutscenes` in `Core/Story.cs`. A panel is
   `p.Panel(shot, x, y, w, h, motion, caption, hold)`, and its balloons are `.Say(who, text, shout, radio)`.
2. Voice the new words: `dotnet run --project tools/voices/script -c Release -- tools/voices/lines.tsv`, then
   `voices.py` and `check.py --retake` ([tools/voices/README.md](../tools/voices/README.md)). A line without a clip still
   plays, as the speaker's old syllable blips, so a missing clip is heard, never silent.
3. Run the sims: `EveryPageHasItsComicPages` checks that every page has both its comic pages and that June stays
   silent before page 2's panel.

## Not yet seen in Unity

The comic pages and the voices were written and checked in the cloud, and the checker's Unity run of pages 1 and 2
(build 6f62b4e) found the layout, timing and clips right. It also found the close-ups showing no Cal, page 1's
burning city as an empty road, and each title half off the page; those fixes (the close-ups, `skyline`, the scenery
queued for the panel camera, the title band) are not yet seen in Unity.
