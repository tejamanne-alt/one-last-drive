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
    }

    /// <summary>One panel of an animated comic page. The view frames <see cref="Shot"/> with a live camera.</summary>
    public sealed class ComicPanel
    {
        public string Shot;          // camera setup: road_ahead, cal_driving, june_seat, car_wide, sky_stars, garage_wide, lot_gearshift, sketchbook...
        public string Caption;
        public List<Balloon> Balloons = new List<Balloon>();
        public string Sfx;           // hand-lettered sound effect
        public PanelMotion Motion = PanelMotion.SlideLeft;
        public float X, Y, W, H;     // page layout, 0..1 from the top-left
        public float Hold = 3.2f;    // seconds before the next panel arrives

        public ComicPanel Say(Speaker who, string text, bool shout = false) { Balloons.Add(new Balloon { Who = who, Text = text, Shout = shout }); return this; }
    }

    public sealed class ComicPage
    {
        public string Title;
        public List<ComicPanel> Panels = new List<ComicPanel>();

        public ComicPanel Panel(string shot, float x, float y, float w, float h, PanelMotion motion, string caption = null, float hold = 3.2f)
        {
            var p = new ComicPanel { Shot = shot, X = x, Y = y, W = w, H = h, Motion = motion, Caption = caption, Hold = hold };
            Panels.Add(p);
            return p;
        }
    }

    /// <summary>The cutscenes of the vertical slice: short animated comic pages (30 to 90 seconds).</summary>
    public static class Cutscenes
    {
        private static readonly Dictionary<string, List<ComicPage>> _all = new Dictionary<string, List<ComicPage>>();

        static Cutscenes()
        {
            var p = Page("l3_intro", "Springfield, Illinois");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.36f, PanelMotion.Zoom, "Two days out of Chicago. The Stallion still smells like smoke.");
            p.Panel("june_seat", 0.02f, 0.42f, 0.46f, 0.3f, PanelMotion.SlideRight).Say(Speaker.June, "Are we there yet?");
            p.Panel("cal_driving", 0.52f, 0.42f, 0.46f, 0.3f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Twenty-three hundred miles to go.");
            p.Panel("car_wide", 0.02f, 0.75f, 0.96f, 0.22f, PanelMotion.SlideUp, "Then the radio crackled.").Sfx = "KSSHHH";

            // Page 1 (docs/NINE_LEVELS.md): The Find and The Hire, Friday evening, Chicago burning.
            p = Page("l1_intro", "The long way out");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.36f, PanelMotion.Zoom, "Chicago. Friday, 17:40. The city is burning, and every road west is jammed solid.");
            p.Panel("june_seat", 0.02f, 0.42f, 0.46f, 0.3f, PanelMotion.SlideRight, "The Find: a girl in a clinic basement, and a doctor's note.").Say(Speaker.June, "...");
            p.Panel("cal_driving", 0.52f, 0.42f, 0.46f, 0.3f, PanelMotion.SlideLeft, "The Hire.").Say(Speaker.Kessler, "Santa Monica pier. Sunset Sunday. Fifty hours.");
            p.Panel("car_wide", 0.02f, 0.75f, 0.96f, 0.22f, PanelMotion.SlideUp, "So he went the wrong way: east, over the Skyway.").Sfx = "VRRRM";

            p = Page("l3_outro", "The Mother Road Garage");
            p.Panel("garage_wide", 0.02f, 0.03f, 0.96f, 0.45f, PanelMotion.Zoom, "The Mother Road Garage. Doors still roll. Lights still hum.");
            p.Panel("june_seat", 0.02f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideRight).Say(Speaker.June, "Is there food?");
            p.Panel("cal_driving", 0.52f, 0.51f, 0.46f, 0.46f, PanelMotion.SlideLeft).Say(Speaker.Cal, "There's a vending machine. Same thing.");

            p = Page("l6_intro", "Lights off");
            p.Panel("sky_stars", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "A barn near Adrian, Texas. The Kestrel's tyres are shredded. In the barn, the only thing that runs.", 3.6f);
            p.Panel("car_wide", 0.02f, 0.46f, 0.58f, 0.51f, PanelMotion.SlideRight).Say(Speaker.June, "The roof comes OFF?", true);
            p.Panel("cal_driving", 0.63f, 0.46f, 0.35f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Bought her for the stars. Long time ago.");

            // Page 7 (docs/NINE_LEVELS.md): Old Town Albuquerque before dawn, the Syndicate's searchlights in the lanes.
            p = Page("l7_intro", "Hunted");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "Old Town, Albuquerque. Sunday, 02:30. Searchlights in every lane.", 3.6f);
            p.Panel("june_seat", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight).Say(Speaker.June, "They're looking for me.");
            p.Panel("cal_driving", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Lights off. We go wall to wall.");

            // Page 8 (docs/NINE_LEVELS.md): down off the plateau onto I-17, seven hours to the pier.
            p = Page("l8_intro", "The watch");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "I-17, down off the plateau. Sunday, 11:15. The Syndicate holds I-40, so it's south, into the desert.", 3.8f);
            p.Panel("june_seat", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "The tape under the watch says 7.").Say(Speaker.June, "Seven hours.");
            p.Panel("cal_driving", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft).Say(Speaker.Cal, "Then we don't brake.");

            // Page 9 (docs/NINE_LEVELS.md): the dealership in San Bernardino, the last car.
            p = Page("l9_intro", "Hand-off");
            p.Panel("road_ahead", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Zoom, "San Bernardino. Sunday, 16:45. The Stratos's engine dies for good in front of a dead dealership.", 3.8f);
            p.Panel("car_wide", 0.02f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideRight, "On the lot: a Vance Thoroughbred. Cal started in a Vance.").Say(Speaker.Cal, "Then I'll finish in one.");
            p.Panel("june_seat", 0.52f, 0.46f, 0.46f, 0.51f, PanelMotion.SlideLeft, "100 km. 100 minutes to sunset.").Say(Speaker.June, "The tape says 2.");

            // The end (docs/NINE_LEVELS.md, "The Pier"): the boat, and June's drawing of the whole route.
            p = Page("l9_outro", "The Pier");
            p.Panel("car_wide", 0.02f, 0.03f, 0.96f, 0.4f, PanelMotion.Fade, "18:29. The boat is still there.", 3.6f);
            p.Panel("sketchbook", 0.02f, 0.46f, 0.6f, 0.51f, PanelMotion.SlideRight, "June's last drawing: the whole road, Chicago to the sea.", 4f);
            p.Panel("june_seat", 0.65f, 0.46f, 0.33f, 0.51f, PanelMotion.SlideLeft, "In the corner, the watch, and its strip of tape: 0.", 4f);

            p = Page("l8_outro", "The Constellations");
            p.Panel("sky_stars", 0.02f, 0.03f, 0.6f, 0.36f, PanelMotion.Fade, "She taught him the names of the stars.", 3.4f);
            p.Panel("june_seat", 0.65f, 0.03f, 0.33f, 0.36f, PanelMotion.SlideLeft).Say(Speaker.June, "That's Vega. Your turn.");
            p.Panel("lot_gearshift", 0.02f, 0.42f, 0.96f, 0.3f, PanelMotion.Split, "He taught her to shift gears in an empty lot outside Elk City.", 3.8f)
                .Say(Speaker.Cal, "Clutch in. Easy. Now second.").Say(Speaker.June, "I'M DRIVING!", true);
            p.Panel("sketchbook", 0.02f, 0.75f, 0.96f, 0.22f, PanelMotion.SlideUp, "From June's sketchbook.", 4f);
        }

        private static ComicPage Page(string id, string title)
        {
            var page = new ComicPage { Title = title };
            if (!_all.TryGetValue(id, out var list)) _all[id] = list = new List<ComicPage>();
            list.Add(page);
            return page;
        }

        public static List<ComicPage> Get(string id) => id != null && _all.TryGetValue(id, out var l) ? l : null;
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
