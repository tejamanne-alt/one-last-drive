using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 4, "Lightning sight": the turnpike from Tulsa toward Oklahoma City, Saturday 16:00, under a supercell
    /// (docs/NINE_LEVELS.md; owner, 30 Nov 2026: "get the best"). The chase camera, pulled back; the storm chasers'
    /// Meridian Kestrel. Chaos throughout.
    /// <list type="bullet">
    /// <item>The bent rule, lightning sight (LevelDef.LightningEvery): the storm turns the afternoon to night, the
    /// headlights reach 40 m and beyond them is black, until lightning lights the plain for a moment. June counts the
    /// seconds from flash to thunder out loud. The bends are learned from the flashes.</item>
    /// <item>The garage (0 - 600): Catoosa, the storm chasers' garage. The dying Stallion is left; the Kestrel waits,
    /// fuelled. Light, quick and nervous.</item>
    /// <item>The dark (600 - 3000): the turnpike's bends in the dark; downed poles in the lanes; a stampede of the dead
    /// running from the storm.</item>
    /// <item>The funnel (3000 - 4200): the tornado crosses the road ahead (LevelDef.Tornadoes), and again behind
    /// its debris. A drone looks straight down as it crosses. June grabs Cal's arm.</item>
    /// <item>The Panel Run (4200 - 4800): the storm passes; side-on as frame 4, a lightning fork on the right.</item>
    /// </list>
    /// </summary>
    public static class Level04Storm
    {
        public const float End = 4800f;
        public const float PanelStart = 4200f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 4,
                Title = "Lightning sight",
                Location = "Tulsa to Oklahoma City",
                StateName = "Oklahoma",
                Chapter = "Act II: Trusting",
                PaletteKey = "storm",
                Type = LevelType.Battle,
                Time = TimeOfDay.Dusk,             // dark as dusk under the storm: the headlights on
                Seed = 404,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Kestrel,
                MinStartFuel = 70f,
                EndMainS = End,
                IntroCaption = "Catoosa, Oklahoma. Saturday, 16:00.",
                JuneFrontSeat = false,
                Wet = true,
                LightningEvery = 7f,
            };

            // ---------------- the road: the garage, the dark turnpike, the funnel's straight, the run into frame 4
            var b = new RoadBuilder("turnpike", Vector2.Zero, 250f, 0f);
            b.Straight(600)                                                        // (600) out of the garage
             .Bend(35f, 60f).Straight(300).Bend(-70f, 65f).Straight(260)           // the dark: bends learned from the flashes
             .Bend(50f, 60f).Straight(320).Bend(-30f, 140f).Straight(220).Bend(45f, 70f)
             .Straight(3000f - 1996.70f)                                           // (3000)
             .Straight(1200)                                                       // (4200) the funnel
             .Bend(-30f, 200f).Straight(End + LevelDef.RunOut - 4304.7f);                       // into frame 4
            b.ElevationAt(0, 0f).ElevationAt(1200, 3f).ElevationAt(2000, -1f).ElevationAt(2800, 2f).ElevationAt(End + LevelDef.RunOut, 0f);
            var main = b.Build();
            main.HalfWidth = 5.6f;
            main.Shoulder = 2f;
            main.BoundsHalfWidth = 18f;
            main.Label = "Turner Turnpike";
            var track = new TrackNetwork { TerrainSeed = 44, ScenicHillHeight = 4f, OffroadBumpiness = 0.12f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 4,
                GridAngleDeg = 0f,
                Relief = 3f,
                FarmChance = 0.3f,
                TreeLines = 0.15f,
                WindFarm = false,
                ButteHeight = 0f,
                // Low rolling ridges on the horizon, dark under the storm, as frame 4's: the plains' caprock mesas stood
                // there as a lit pink cliff all along it (owner, 14 Dec 2026: "Don't miss the details of each asset").
                Breaks = true,
            };

            var k = new LevelKit(def, 4404);

            // ---------------- the garage (0 - 600): Catoosa
            k.Building("chaser_garage", 60, -26f);   // the storm chasers' garage, its masts and weather vanes (2 Dec 2026)
            var stallion = k.Prop(VehicleCatalog.Stallion, 40, -14f, 70f);   // left behind, steaming
            stallion.Kind = ObstacleKind.Wreck;
            k.Prop("oil_drum", 80, -15f, 0f);
            k.Prop("tire_pile", 95, -18f, 0f);
            // The pole line turns off before the Panel Run: frame 4 has open plain behind the car, and the freeze had a
            // pole standing at its back with the wires across the storm (Unity check, 14 Dec 2026).
            k.Poles(20, PanelStart - 120f, 48f, -12f);
            k.Fences(100, End + LevelDef.RunOut, -14f, 0.4f);
            k.Fences(100, End + LevelDef.RunOut, 14f, 0.45f);

            // ---------------- the dark (600 - 3000): what the storm threw down, the stampede
            k.Wrecks(800, 2900, 9, 0.6f, 0.4f);
            // The downed power poles: five of the line's own, snapped at the foot and thrown out over the fence into the
            // field, the top back toward the oncoming car so the chase camera sees the length of it, the line's wires
            // dragged down to its crossarm (PowerLines) and the fence bay it fell across down. Laid along the fence at
            // 75 degrees they were seen end-on, the crossarm and its insulators a dark bench with four heads (preview,
            // 16 Dec 2026; owner, 14 Dec 2026: "Don't miss the details of each asset"). Three quarters of the model's
            // size: 9 m long, as tall as the poles still standing.
            foreach (float near in new[] { 930f, 1480f, 2150f, 2620f, 3720f })
            {
                PropPlacement pole = null;
                foreach (var p in def.Props)
                    if (p.Model == "telephone_pole" && (pole == null || MathX.Abs(p.S - near) < MathX.Abs(pole.S - near))) pole = p;
                def.Props.Remove(pole);
                // The model lies along its x, the stump's foot 4.85 m out at +x, the crossarm at -x.
                const float Lean = -30f, Scale = 0.75f, Foot = 4.85f * Scale, FenceD = -14f;
                float a = Lean * MathX.Deg2Rad, tan = MathX.Sin(a) / MathX.Cos(a);
                k.Prop("power_pole_down", pole.S + Foot * MathX.Sin(a), pole.D - Foot * MathX.Cos(a), Lean, false, Scale);
                float cross = pole.S + (pole.D - FenceD) * tan;
                def.Props.RemoveAll(p => p.Model == "fence_segment" && p.D == FenceD && MathX.Abs(p.S - cross) < 2.5f);
            }
            // What the flashes show out on the plain, 50 to 130 m off: a farm under its windbreak with its windmill, two
            // pumpjacks nodding, a creek's cottonwoods and dead trees across a pasture, a farm left to rot, a grove of post
            // oaks. Between flashes the haze hides them; lit, they stand black against the storm. It was one flat khaki
            // sheet from the fence to the hills (preview, 16 Dec 2026; owner, 14 Dec 2026: "Game should be an artful
            // escape"). Placed by hand, off the kit's draws, none of it colliding; the funnel's straight and frame 4's
            // open plain are left as they were.
            k.Prop("farmhouse", 950, -76f, 90f, false);
            k.Prop("barn", 980, -100f, 0f, false);
            k.Prop("windmill", 928, -96f, 30f, false);
            foreach (var (ts, td) in new[] { (938f, -58f), (962f, -56f) }) k.Prop("tree_cottonwood", ts, td, ts, false, 1.2f);
            for (int i = 0; i < 11; i++)
                k.Prop(i % 5 == 3 ? "tree_dead" : "tree_cottonwood", 915 + i * 9f + (i * 37 % 5 - 2) * 0.8f, -124f - (i % 2) * 6f, i * 71f, false, 0.9f + (i * 29 % 7) * 0.06f);
            k.Prop("pumpjack", 1420, 72f, 30f, false);
            k.Prop("pumpjack", 1535, 108f, 75f, false);
            for (int i = 0; i < 16; i++)
            {
                float f = i / 15f;
                k.Prop(i % 4 == 1 ? "tree_dead" : "tree_cottonwood", 1750 + 250f * f + (i * 41 % 7 - 3) * 1.5f, 50f + 90f * f + 7f * System.MathF.Sin(i * 1.3f), i * 53f, false, 0.85f + (i * 31 % 7) * 0.06f);
            }
            k.Prop("barn", 2350, -82f, 20f, false);
            foreach (float bs in new[] { 2322f, 2333f }) k.Prop("grain_bin", bs, -70f, bs, false);
            foreach (var (ts, td) in new[] { (2338f, -100f), (2366f, -62f), (2378f, -104f) }) k.Prop("tree_dead", ts, td, ts, false, 1.1f);
            for (int i = 0; i < 10; i++)
                k.Prop("tree_cottonwood", 2700 + i * 11f + (i * 43 % 7 - 3) * 1.2f, 60f + (i * 17 % 5) * 9f, i * 67f, false, 0.7f + (i * 23 % 5) * 0.06f);
            k.Horde(ZombieType.Runner, 1150, -24f, 6, 8f, false);
            k.Horde(ZombieType.Shambler, 1650, 2f, 10, 5f);
            k.Horde(ZombieType.Runner, 1900, 26f, 7, 8f, false);
            k.Horde(ZombieType.Shambler, 2450, 2f, 10, 5f);
            k.Horde(ZombieType.Runner, 2800, -24f, 6, 8f, false);
            k.Pickup(PickupKind.Scrap, 1500, 2f, 15f);
            k.Checkpoint(1300, "The turnpike");

            // ---------------- the funnel (3000 - 4200): it crosses ahead, then again behind its debris
            def.Tornadoes.Add(new TornadoDef { TriggerS = 3050f, CrossS = 3400f, FromD = -240f, Speed = 12f, Radius = 26f });
            def.Tornadoes.Add(new TornadoDef { TriggerS = 3650f, CrossS = 3980f, FromD = 240f, Speed = 13f, Radius = 26f });
            def.Shots.Add(new ShotDef { MainS = 3300f, Kind = ShotKind.Drone, Seconds = 4f });
            k.Wrecks(3350, 3500, 5, 0.6f, 0.6f);          // what the first crossing threw down
            k.Wrecks(3900, 4080, 6, 0.6f, 0.6f);
            k.Checkpoint(3000, "The funnel");
            k.Prompt(3100, "It's crossing ahead. {BOOST} through the gap before it reaches the road.", 4f);

            // ---------------- the end: frame 4
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame4",
                Caption = "The Turner Turnpike. Saturday, 17:10",
                Side = 1,
                // Frame 4's camera: low, wide, the storm filling the sky over the plain, the fork on the right.
                Distance = 13f,
                Height = 1.3f,
                HFov = 70f,
                CarX = 0.44f,
                CarLow = 0.2f,
                StartX = 0.3f,
                Who = Speaker.June,
            };

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l4_garage")
                .Say(Speaker.Cal, "She's done. The radiator's cooked.")
                .Say(Speaker.June, "...Bye, car.")
                .Say(Speaker.Cal, "The chasers left us theirs. Keys on the tyre. Get in.");
            k.On(TriggerKind.LevelStart, "l4_garage");

            k.Talk("l4_dark")
                .Say(Speaker.Cal, "I can't see the road.")
                .Say(Speaker.June, "Wait for the lightning. I'll count.");
            k.At(700, "l4_dark");

            k.Talk("l4_funnel")
                .Say(Speaker.June, "CAL.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "Her hand closes on his arm and stays there.", Duration = 3f })
                .Say(Speaker.Cal, "I see it. Hold on.");
            k.At(3120, "l4_funnel");

            k.Talk("l4_end")
                .Say(Speaker.Cal, "It's passing.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "Neither of them mentions her hand.", Duration = 3f });
            k.On(TriggerKind.LevelEnd, "l4_end");
        }
    }
}
