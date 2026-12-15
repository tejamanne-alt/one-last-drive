using System.Collections.Generic;
using OneLastDrive.Core.Levels;

namespace OneLastDrive.Core
{
    public enum PanelMotion { SlideLeft, SlideRight, SlideUp, Zoom, Split, Fade }

    public sealed class Balloon
    {
        public Speaker Who;
        public string Text;
        public bool Shout;
        public bool Radio;           // heard over the radio, not in the room (voiced through it)
    }

    /// <summary>One panel of an animated comic page. The view frames <see cref="Shot"/> with a live camera.</summary>
    public sealed class ComicPanel
    {
        public string Shot;          // a live camera round the car (road_ahead, skyline, car_wide, car_rear, sky_stars), a close-up of the
                                     // people in their seats (cal_driving; june_seat in her page's pose, june_point, june_sketch; two_shot), or drawn:
                                     // sketchbook (the whole road), sketch:N (June's pencil of page N's frame), watch:N@HH:MM (Cal's watch at
                                     // that time, and June's tape under it reading N hours to sunset)
        public string Caption;
        public List<Balloon> Balloons = new List<Balloon>();
        public string Sfx;           // hand-lettered sound effect
        public PanelMotion Motion = PanelMotion.SlideLeft;
        public float X, Y, W, H;     // page layout, 0..1 from the top-left
        public float Hold = 3.2f;    // seconds before the next panel arrives

        public ComicPanel Say(Speaker who, string text, bool shout = false, bool radio = false)
        {
            Balloons.Add(new Balloon { Who = who, Text = text, Shout = shout, Radio = radio });
            return this;
        }
    }

    public sealed class ComicPage
    {
        public string Title;
        public float MinBond = -1f;   // skipped below this Bond (the post-credits page)
        public List<ComicPanel> Panels = new List<ComicPanel>();

        public ComicPanel Panel(string shot, float x, float y, float w, float h, PanelMotion motion, string caption = null, float hold = 3.2f)
        {
            var p = new ComicPanel { Shot = shot, X = x, Y = y, W = w, H = h, Motion = motion, Caption = caption, Hold = hold };
            Panels.Add(p);
            return p;
        }
    }

    /// <summary>
    /// The story's comic pages (GDD, "Cutscene beats"; docs/NINE_LEVELS.md, each page's Story and After the page): the
    /// page before each page of the road, and the one after it that carries the hours between (owner, 15 Dec 2026:
    /// "Complete the whole game, with all sub scenes and voices"). The beats played in the car (Kessler's radio, the
    /// stars, the photograph, "Will we make it?") stay there; these pages don't say them again. June says nothing until
    /// page 2's panel, so she has no balloon before it. Every caption is read by the narrator and every balloon by its
    /// speaker (Voicing).
    /// </summary>
    public static class Cutscenes
    {
        private static readonly Dictionary<string, List<ComicPage>> _all = new Dictionary<string, List<ComicPage>>();

        static Cutscenes()
        {
            // Page 1, before: The Find and The Hire (GDD beats 1 and 2), Friday evening, Chicago burning.
            var p = Page("l1_intro", "The Find");
            p.Panel("skyline", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Chicago. Friday, 9 October. Eight months since the outbreak, and the city is burning.", 3.6f);
            p.Panel("june_seat", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "In a quarantine ward on the South Side, Dr. Amara Kessler found a girl whose blood stops the virus.");
            p.Panel("car_wide", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "Every lab in the city has burned. The last one is at the end of Route 66.")
                .Say(Speaker.Kessler, "Her name is June. She's ten.");
            p = Page("l1_intro", "The Hire");
            p.Panel("cal_driving", 0.02f, 0.03f, 0.58f, 0.45f, PanelMotion.SlideRight, "Kessler found the city's best driver in an underground garage.")
                .Say(Speaker.Kessler, "Get her to the coast, Mr. Navarro. There's a boat.").Say(Speaker.Cal, "I don't do kids.");
            p.Panel("june_sketch", 0.63f, 0.03f, 0.35f, 0.45f, PanelMotion.SlideLeft, "Then he saw the kid. She wouldn't leave without her sketchbook.", 3.6f);
            p.Panel("two_shot", 0.02f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideUp).Say(Speaker.Cal, "...Get in the car, kid.");
            p.Panel("car_rear", 0.52f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideUp, "Friday, 18:20. The city was coming apart around them.").Sfx = "VRRRM";

            // Page 1, after (18:40 to 06:30): the night at the Pontiac diner. Cal sleeps; June draws.
            p = Page("l1_outro", "Pontiac");
            p.Panel("car_rear", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "The long way round the city, in the dark. They reached the Pontiac diner after half past ten.", 3.6f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "Cal slept six hours in the front seat. The longest he would sleep all trip.");
            p.Panel("sketch:1", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "June didn't sleep. She drew.", 3.6f);

            // Page 2, before: Saturday dawn at the diner, the tank nearly dry. She still won't speak.
            p = Page("l2_intro", "Silence");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Pontiac, Illinois. Saturday, 06:45. The tank is nearly dry. The diner's pump still works, and the dead are still in its car park.", 4f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.Cal, "Morning.");
            p.Panel("june_seat", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "Not a word.").Say(Speaker.Cal, "Suit yourself.");

            // Page 2, after (06:45 to 10:00): she talks all the way to St. Louis.
            p = Page("l2_outro", "First Words");
            p.Panel("two_shot", 0.02f, 0.03f, 0.96f, 0.45f, PanelMotion.Zoom, "I-55 south. Now she'd started, she didn't stop.")
                .Say(Speaker.June, "And you hold the wheel like it owes you money.").Say(Speaker.Cal, "It does.");
            p.Panel("road_ahead", 0.02f, 0.51f, 0.96f, 0.46f, PanelMotion.SlideUp, "Past St. Louis the rain came in, and the interstate bridges were down.", 3.6f);

            // Page 3, before: the Chain of Rocks, Saturday 10:00, rain.
            p = Page("l3_intro", "The road eats itself");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "The Chain of Rocks Bridge, north of St. Louis. Saturday, 10:00. The old road's bridge over the Mississippi.", 3.8f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.Cal, "One lane, a mile long, and a bend in the middle.");
            p.Panel("june_seat", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.June, "Is it safe?").Say(Speaker.Cal, "It's standing.");

            // Page 3, after (10:45 to 16:00): Missouri on a steaming radiator; Kessler finds them a car.
            p = Page("l3_outro", "Missouri");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "The Stallion limped across Missouri, steaming.", 3.4f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.58f, 0.51f, PanelMotion.SlideRight)
                .Say(Speaker.Kessler, "Cal. Storm chasers' garage at Catoosa, past Tulsa. They left a car for you.", radio: true)
                .Say(Speaker.Cal, "She'll get us there.");
            p.Panel("june_point", 0.63f, 0.46f, 0.35f, 0.51f, PanelMotion.SlideLeft, "Ahead, the sky over Oklahoma was turning green.", 3.6f);

            // Page 4, before: Catoosa, Saturday 16:00, a supercell on the dryline.
            p = Page("l4_intro", "Lightning sight");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Catoosa, Oklahoma. Saturday, 16:00. A supercell on the dryline, and the only road west runs into it.", 3.8f);
            p.Panel("june_point", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.June, "The sky's the wrong colour.");
            p.Panel("cal_driving", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "That's hail. Or worse.");

            // Page 4, after (17:30 to 19:15): west on I-40, racing the sunset.
            p = Page("l4_outro", "After the storm");
            p.Panel("car_rear", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "Oklahoma City was behind them by half past five. West on I-40, racing the sunset.", 3.6f);
            p.Panel("june_sketch", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "Neither of them mentioned it.");
            p.Panel("sketch:4", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "She drew the storm instead, and the lightning on the right.", 3.6f);

            // Page 5, before: Shamrock at last light, the tank on fumes.
            p = Page("l5_intro", "Tail-whip");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Shamrock, Texas. Saturday, 19:20. The tank's on fumes, and the light is going.", 3.6f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.Cal, "There's a station in Shamrock. If it's still standing.");
            p.Panel("june_seat", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.June, "I'll watch the mirrors.");

            // Page 5, after (19:45 to 22:15): past Amarillo on the rims.
            p = Page("l5_outro", "The Photograph");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "Past Amarillo, the Kestrel ran on its rims.", 3.4f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "He put the photo back in the visor. He didn't hide it this time.", 3.6f);
            p.Panel("sketch:5", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "June drew the station. In the corner, a girl with a frown.", 3.6f);

            // Page 6, before: the barn near Adrian, and the only thing in it that runs.
            p = Page("l6_intro", "Lights off");
            p.Panel("sky_stars", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "A barn near Adrian, Texas. Saturday, 22:15. The Kestrel's tyres are shredded. In the barn, the only thing that runs.", 4f);
            p.Panel("car_wide", 0.02f, 0.46f, 0.58f, 0.51f, PanelMotion.SlideRight, "A 1949 convertible, older than anyone left alive to drive it.");
            p.Panel("june_seat", 0.63f, 0.46f, 0.35f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.June, "The roof comes OFF?", true);

            // Page 6, after (23:15 to 02:30 MDT): The Constellations; Kessler's signal breaking up.
            p = Page("l6_outro", "The Constellations");
            p.Panel("sky_stars", 0.02f, 0.03f, 0.6f, 0.4f, PanelMotion.Fade, "She taught him the names of the stars. He taught her to change gear.", 3.8f);
            p.Panel("june_point", 0.65f, 0.03f, 0.33f, 0.4f, PanelMotion.SlideLeft).Say(Speaker.June, "That's Vega. Your turn.");
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight)
                .Say(Speaker.Kessler, "Cal... Bishop's people... they know what she is... Albuquerque...", radio: true);
            p.Panel("sketch:6", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "From June's sketchbook: the whole sky, and the car under it.", 3.8f);

            // Page 7, before: Old Town Albuquerque, the Syndicate's searchlights in the lanes.
            p = Page("l7_intro", "Hunted");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Old Town, Albuquerque. Sunday, 02:30. Searchlights in every lane.", 3.6f);
            p.Panel("june_seat", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.June, "They're looking for me.");
            p.Panel("cal_driving", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Lights off. We go wall to wall.");

            // Page 7, after (06:45 MDT to 11:00 MST): I-40 west at dawn in a supercar; the tape says 15.
            p = Page("l7_outro", "Radio Silence");
            p.Panel("car_rear", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "I-40 west at dawn, in a car built to be looked at.", 3.4f);
            p.Panel("watch:15@06:45", 0.02f, 0.46f, 0.35f, 0.51f, PanelMotion.SlideRight, "No more Kessler. Just the tape.", 3.4f);
            p.Panel("two_shot", 0.4f, 0.46f, 0.58f, 0.51f, PanelMotion.SlideLeft, "Past Flagstaff the Syndicate held the interstate. Cal turned south.")
                .Say(Speaker.June, "Does a supercar have cup holders?").Say(Speaker.Cal, "Not this one.");

            // Page 8, before: I-17 down off the plateau, seven hours to the pier.
            p = Page("l8_intro", "The watch");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "I-17, down off the plateau. Sunday, 11:15. The Syndicate holds I-40, so it's south, into the desert.", 3.8f);
            p.Panel("watch:7@11:15", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "Cal's watch, and June's tape under it.", 3.4f);
            p.Panel("cal_driving", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Hold on to something. It's downhill from here.");

            // Page 8, after (12:00 to 16:45 PDT): Phoenix, I-10 across the desert, the old road through Blythe.
            p = Page("l8_outro", "The desert");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "Phoenix by two. Then I-10 west, six hundred kilometres of desert.", 3.4f);
            p.Panel("cal_driving", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "Bishop's people held the Colorado River bridge. Cal took the old road through Blythe.")
                .Say(Speaker.Cal, "Hold on. Nobody's driven this road in a year.");
            p.Panel("sketch:8", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "June drew the saguaros, and the long scrape down the car's side.", 3.6f);

            // Page 9, before: the dealership in San Bernardino, the last car.
            p = Page("l9_intro", "Hand-off");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "San Bernardino. Sunday, 16:45. The Stratos's engine dies for good in front of a dead dealership.", 3.8f);
            p.Panel("car_wide", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "On the lot: a Vance Thoroughbred. Cal's first car was a Vance.").Say(Speaker.Cal, "Then I'll finish in one.");
            p.Panel("watch:2@16:45", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "June crosses out the 7 and writes 2.", 3.4f);

            // The end (docs/NINE_LEVELS.md, "The Pier"): the boat's crew, June's drawing of the whole road, the tape at 0.
            p = Page("l9_outro", "The Pier");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "At the end of the pier, Dr. Ellis Park's crew had kept the boat.", 3.6f)
                .Say(Speaker.Park, "June Okafor? We've been waiting a long time for you.", radio: true);
            p.Panel("two_shot", 0.02f, 0.46f, 0.38f, 0.51f, PanelMotion.SlideRight).Say(Speaker.June, "Are you coming?").Say(Speaker.Cal, "Somebody has to drive you home after.");
            p.Panel("sketchbook", 0.43f, 0.46f, 0.55f, 0.51f, PanelMotion.SlideLeft, "June's last drawing: the whole road, Chicago to the sea. In the corner, the watch, and its strip of tape: 0.", 4.4f);

            // High Bond: the post-credits page (GDD: "June, older, drives Cal down the coast").
            p = Page("l9_outro", "Years later", 75f);
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.45f, PanelMotion.Fade, "Years later, June drives Cal down the coast.", 3.6f);
            p.Panel("cal_driving", 0.02f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideRight).Say(Speaker.Cal, "You drive like a grandma.");   // her first words (page 2)
            p.Panel("car_rear", 0.52f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideLeft, "She grins. \"A fast one.\"", 3.6f);
        }

        private static ComicPage Page(string id, string title, float minBond = -1f)
        {
            var page = new ComicPage { Title = title, MinBond = minBond };
            if (!_all.TryGetValue(id, out var list)) _all[id] = list = new List<ComicPage>();
            list.Add(page);
            return page;
        }

        public static List<ComicPage> Get(string id) => id != null && _all.TryGetValue(id, out var l) ? l : null;

        /// <summary>The pages of a cutscene this run gets to see (the post-credits page wants Bond), or null for none.</summary>
        public static List<ComicPage> For(string id, float bond)
        {
            var all = Get(id);
            if (all == null) return null;
            var seen = all.FindAll(p => bond >= p.MinBond);
            return seen.Count > 0 ? seen : null;
        }

        /// <summary>Every cutscene by its id (tools/voices dumps their captions and balloons to be voiced).</summary>
        public static IEnumerable<KeyValuePair<string, List<ComicPage>>> All => _all;
    }

    /// <summary>A garage, diner or gas station between stretches of road: repair, upgrade, refuel, salvage.</summary>
    public sealed class SafeStop
    {
        public string Name;
        public string Blurb;
        public List<SalvageFind> Lot = new List<SalvageFind>();
        public int BatteryPrice = 30, TirePrice = 20, FuelLinePrice = 15;
        public int FuelPricePerTen = 6;   // scrap per 10 fuel at the pump
        public bool HasPump = true;

        public bool BuyPart(RunState run, PartKind k)
        {
            int price = k == PartKind.Battery ? BatteryPrice : (k == PartKind.Tire ? TirePrice : FuelLinePrice);
            if (run.Scrap < price) return false;
            run.Scrap -= price;
            run.AddPart(k, 1);
            return true;
        }

        public bool BuyFuel(RunState run)
        {
            if (!HasPump || run.Scrap < FuelPricePerTen || run.Fuel >= run.Spec.FuelCapacity - 0.5f) return false;
            run.Scrap -= FuelPricePerTen;
            run.Fuel = MathX.Min(run.Spec.FuelCapacity, run.Fuel + 10f);
            return true;
        }

        public void PopHood(SalvageFind f) { if (f != null) f.Checked = true; }
    }

    /// <summary>The levels in the build, and how the vertical slice strings them together.</summary>
    public static class LevelRegistry
    {
        /// <summary>
        /// The levels built so far, in the order a run plays them. The pages of docs/NINE_LEVELS.md are numbered by the
        /// road: 1 (the Skyway), 2 (Pontiac), 3 (the Chain of Rocks), 4 (the storm), 5 (Shamrock), 6 (the caprock), 7
        /// (Albuquerque), 8 (Black Canyon) and 9 (the pier). The old plan's
        /// Level 3, Springfield, is kept for its run state and tests (Level03Springfield), not played.
        /// </summary>
        public static readonly int[] Slice = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };

        public static LevelDef Build(int number)
        {
            LevelDef def;
            switch (number)
            {
                case 1: def = Level01Skyway.Build(); break;
                case 2: def = Level02Pontiac.Build(); break;
                case 3: def = Level03ChainOfRocks.Build(); break;
                case 6: def = Level06Caprock.Build(); break;
                case 4: def = Level04Storm.Build(); break;
                case 5: def = Level05Shamrock.Build(); break;
                case 7: def = Level07OldTown.Build(); break;
                case 8: def = Level08BlackCanyon.Build(); break;
                case 9: def = Level09SantaMonica.Build(); break;
                default: return null;
            }
            def.ClearPanelView();
            return def;
        }

        public static string Name(int number)
        {
            switch (number)
            {
                case 1: return "The long way out";
                case 2: return "Silence";
                case 3: return "The road eats itself";
                case 6: return "Lights off";
                case 4: return "Lightning sight";
                case 5: return "Tail-whip";
                case 7: return "Hunted";
                case 8: return "The watch";
                case 9: return "Hand-off";
                default: return "Level " + number;
            }
        }

        /// <summary>One line for the level select: what kind of drive, and when.</summary>
        public static string Blurb(int number)
        {
            switch (number)
            {
                case 1: return "Chicago, Friday sunset: the wrong way out, over the Skyway";
                case 2: return "Pontiac, Saturday dawn: side-on, not a word";
                case 3: return "Chain of Rocks, Saturday morning rain: the bridge falls behind you";
                case 6: return "The caprock, Saturday night: lights off for the stars";
                case 4: return "The turnpike, Saturday's storm: the road only by lightning";
                case 5: return "Shamrock, Saturday last light: side-on, the tail's your weapon";
                case 7: return "Old Town Albuquerque, Sunday before dawn: hide from the searchlights";
                case 8: return "Black Canyon, Sunday late morning: against the watch, Bishop on your tail";
                case 9: return "Santa Monica, Sunday sunset: the last chase, and June takes the wheel";
                default: return "";
            }
        }

        /// <summary>A run to start a page on its own: pages 6 and 7 start from the caprock's (the Coronet, the bond grown).</summary>
        public static RunState StartRun(int number) => number >= 6 ? Level06Caprock.StandaloneRun() : Level03Springfield.FreshRun();

        /// <summary>The safe stop reached at the end of a level, if any.</summary>
        public static SafeStop SafeStopAfter(int number, RunState run)
        {
            if (number != 3) return null;
            var stop = new SafeStop
            {
                Name = "Mother Road Garage",
                Blurb = "A cinderblock garage with the doors still rolling. Someone left the coffee pot on a timer.",
            };
            var rng = new Rng(3003);
            stop.Lot.Add(SalvageFind.Roll("mrg_coronet", VehicleCatalog.Coronet, rng, SalvageCondition.NeedsPart, PartKind.Battery));
            stop.Lot.Add(SalvageFind.Roll("mrg_stratos", VehicleCatalog.Stratos, rng, SalvageCondition.Dead, PartKind.Battery));
            if (run.VehicleId != VehicleCatalog.Ridgeback)
                stop.Lot.Add(SalvageFind.Roll("mrg_ridgeback", VehicleCatalog.Ridgeback, rng, null, PartKind.Tire));
            return stop;
        }
    }
}
