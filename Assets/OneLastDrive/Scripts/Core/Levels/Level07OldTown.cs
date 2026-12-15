using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 7, "Hunted": Albuquerque's Old Town, Sunday 02:30 to 06:45, night to first light (docs/NINE_LEVELS.md; owner,
    /// 30 Nov 2026: "get the best"). The chase camera; the Coronet into the garage, the Stratos R9 out of it. Hidden, then
    /// a chase into first light.
    /// <list type="bullet">
    /// <item>The bent rule, hunted (LevelDef.Searchlights): Bishop's Syndicate holds the city and knows what June is. For
    /// the first time driving fast is wrong. Searchlights sweep the lanes from their trucks; stop in a wall's shadow
    /// with the lights off and the beam passes over. Caught in it, the trucks come.</item>
    /// <item>The lanes (0 - 1800): coast from shadow to shadow; drift the tight adobe corners.</item>
    /// <item>The garage (1800 - 2400): a locked garage off the plaza, and in it the Stratos R9, a Ready find. They hide
    /// in it; Cal sleeps two hours while June watches the door (the stop is forced: Overlook.Forced). Kessler's last
    /// transmission. Out of it in the Stratos (Overlook.SwapTo).</item>
    /// <item>The break (2400 - 3800): found at 06:00. The Stratos's speed against the Syndicate's trucks, out of the old
    /// town as the sky goes pink (LevelDef.LookTo).</item>
    /// <item>The Panel Run (3800 - 4400): through. Frame 7 at first light: the adobe walls, a doorway, the car small
    /// beside it, the Sandias black against the pink.</item>
    /// </list>
    /// </summary>
    public static class Level07OldTown
    {
        public const float End = 4400f;
        public const float PanelStart = 3800f;
        public const float GarageS = 1860f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 7,
                Title = "Hunted",
                Location = "Old Town, Albuquerque",
                StateName = "New Mexico",
                Chapter = "Act III: Arriving",
                PaletteKey = "albuquerque",
                Type = LevelType.Battle,
                Time = TimeOfDay.Night,
                Seed = 707,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Coronet,
                MinStartFuel = 50f,
                EndMainS = End,
                IntroCaption = "Old Town, Albuquerque. Sunday, 02:30.",
                JuneFrontSeat = true,
                LightsRule = true,
                LookTo = "albuquerque", LookToTime = TimeOfDay.Dawn, LookFromS = 2300f, LookToS = 3300f,
                GangBike = VehicleCatalog.SaintsBike, GangRaider = VehicleCatalog.SaintsRaider,
            };

            // ---------------- the road: the old town's lanes, the plaza, the way out
            var b = new RoadBuilder("old_town", Vector2.Zero, 0f, 0f);
            b.Straight(200).Bend(90f, 14f).Straight(160).Bend(-90f, 14f).Straight(220)      // the lanes: right-angle adobe corners
             .Bend(-90f, 14f).Straight(180).Bend(90f, 14f).Straight(240).Bend(90f, 16f)
             .Straight(200).Bend(-90f, 14f).Straight(GarageS + 140f - 1335.08f)            // (2000) past the plaza and the garage
             .Bend(-55f, 45f).Straight(260).Bend(70f, 40f).Straight(240)                   // the break: out of the old town
             .Bend(-60f, 45f).Straight(300).Bend(70f, 50f).Straight(200).Bend(-25f, 90f)   // by its corners, the trucks behind
             .Straight(End + LevelDef.RunOut - 3239.55f);                                              // into frame 7, heading north
            b.ElevationAt(0, 0f).ElevationAt(2400, 0f).ElevationAt(3200, 4f).ElevationAt(End + LevelDef.RunOut, 6f);
            var main = b.Build();
            main.HalfWidth = 3.6f;
            main.Shoulder = 1f;
            main.BoundsHalfWidth = 6f;   // the lane between the walls
            main.Label = "Old Town";
            var track = new TrackNetwork { TerrainSeed = 77, ScenicHillHeight = 4f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.Desert,     // the high desert round Albuquerque: junipers, no fields (1 Dec 2026)
                Seed = 7,
                GridAngleDeg = 0f,
                Relief = 2f,
                FarmChance = 0f,
                TreeLines = 0f,
                ButteHeight = 60f,
                // The Sandia Mountains, 15 to 20 km east of Old Town, 1,700 m over it: black against the dawn (frame 7),
                // as frame 7 paints them, a quarter of its height (at 650 m they stood a twentieth in the Unity check of
                // 1 Dec 2026).
                RangeFrom = 35f, RangeTo = 125f, RangeHeight = 1150f,
            };
            // 160 m deep, as the other towns, for a back street 96 m out (TownPlan.FirstBack): at 110 m there was none, and
            // past the lanes' rows lay empty lots to the desert (preview, 15 Dec 2026).
            def.Land.Towns.Add(new TownZone { Name = "Old Town", S0 = 0f, S1 = 2600f, Depth = 160f, Adobe = true });

            var k = new LevelKit(def, 7707);

            // ---------------- the lanes (0 - 1800): the searchlights and the shadows to hide in
            // A truck stands in a side street off the middle of each lane (the script: "from trucks on the main roads"), its
            // lamp sweeping across the lane and along it; a wall's shadow lies either side of it on the far side, inside
            // the beam's reach: the place to stop. The lane is walled on both sides but for the side streets.
            var lamps = new[] { (302f, 1f), (514f, -1f), (736f, 1f), (968f, -1f), (1213f, 1f), (1450f, -1f), (1640f, 1f) };
            for (int i = 0; i < lamps.Length; i++)
            {
                var (s, side) = lamps[i];
                def.Searchlights.Add(new SearchlightDef { S = s, D = side * 11f, Aim = -side * 90f, Sweep = 60f, Period = 7.5f + i % 3, Range = 60f, Cone = 9f });
                var truck = k.Prop(VehicleCatalog.SaintsRaider, s, side * 12f, side > 0f ? 0f : 180f);   // the Syndicate's searchlight trucks
                truck.Kind = ObstacleKind.Wreck;
                def.Shadows.Add(new Vector3(s - 22f, -side * 2.2f, 5f));
                def.Shadows.Add(new Vector3(s + 22f, -side * 2.2f, 5f));
            }
            Walls(k, def, 0f, 1800f, lamps);
            k.Horde(ZombieType.Shambler, 420, -6f, 4, 4f, false);
            k.Horde(ZombieType.Shambler, 1100, 6f, 4, 4f, false);
            k.Pickup(PickupKind.Scrap, 800, 0f, 10f);
            k.Prompt(60, "They hunt by light. {LIGHTS}, stop in a wall's shadow, and move when the beam has gone.", 7f);
            k.Checkpoint(900, "The lanes");

            // ---------------- the garage (1800 - 2400): the Stratos
            k.Building("old_town_garage", GarageS, -9.5f);   // its big blue double doors (2 Dec 2026)
            // and the workshop behind them, flush with the facade's back: alone, the facade read as a wall standing on an
            // empty lot (preview close-up, 15 Dec 2026)
            k.Building("old_town_garage_back", GarageS, -14.7f);
            def.Overlooks.Add(new Overlook { Id = "garage", Name = "The locked garage", S = GarageS, D = -4f, Radius = 30f, Forced = true,
                                             SwapTo = VehicleCatalog.Stratos, Conversation = "l7_garage", Sky = false });
            k.Checkpoint(GarageS + 60f, "The garage");

            // ---------------- the break (2400 - 3800): found at 06:00, out into first light
            k.Wave(2150f, false, 60f, GangRole.Raider, GangRole.Raider).Announce = "Trucks! Behind us!";
            k.Wave(2700f, true, 120f, GangRole.Raider);
            k.Wave(3100f, false, 70f, GangRole.Raider, GangRole.Bike, GangRole.Bike);
            k.Horde(ZombieType.Runner, 2900, 0f, 4, 5f);

            // ---------------- the end: frame 7, the adobe walls on the far side
            Walls(k, def, 1800f, 2600f, new[] { (GarageS, -1f) });
            // (Adobe houses with yards between, as frame 7: the two-storey fronts stood over the Sandias; 1 Dec 2026.)
            Walls(k, def, PanelStart - 120f, End + 40f, null, 1f, true);
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame7",
                Caption = "Old Town, Albuquerque. Sunday, 06:45",
                Side = -1,
                // Frame 7's camera: on the car's left looking east, past it to the walls on the road's far side and the
                // Sandias black over them against the pink; further off, so the car is small beside a doorway.
                Distance = 18f,
                Height = 1.6f,
                HFov = 60f,
                CarX = 0.6f,
                CarLow = 0.18f,
                StartX = 0.4f,
                Who = Speaker.June,
            };

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        /// <summary>
        /// Lines a stretch of road with Old Town's adobe, fronts 6.5 m off the road's middle, door to door, leaving the
        /// bends clear and a side street at each lamp: the owner's adobe house and blue-doored wall between the kit's
        /// shops under their portals, two-storey blocks over terraces and casitas, each side in its own order.
        /// </summary>
        /// <param name="low">Only adobe houses, a yard's width between them, so the mountains show over and between.</param>
        private static void Walls(LevelKit k, LevelDef def, float from, float to, (float s, float side)[] gaps, float only = 0f, bool low = false)
        {
            var main = def.Track.Main;
            foreach (float side in new[] { -1f, 1f })
            {
                if (only != 0f && side != only) continue;
                int i = side < 0f ? 0 : 5;
                for (float s = from + 8f; s < to;)
                {
                    // (The owner's two models alone, by turns, stood the length of the lanes until the Unity tour of
                    // 14 Dec 2026 found one house repeated for two and a half kilometres.)
                    string model = low ? "adobe_house" : Row[i++ % Row.Length];
                    var size = RowSize[model];
                    float turn = MathX.Abs(MathX.WrapAngle(main.Sample(MathX.Min(s + 26f, main.Length)).Yaw - main.Sample(MathX.Max(s - 26f, 0f)).Yaw));
                    bool street = false;
                    if (gaps != null) foreach (var g in gaps) street |= g.side == side && MathX.Abs(s - g.s) < 16f;
                    if (turn < 0.15f && !street) k.Building(model, s, side * (6.5f + size.Y * 0.5f));
                    s += size.X + (low ? 22f : 1.5f);
                }
            }
        }

        // The lanes' order of buildings, and each one's frontage and depth (its footprint, World.cs).
        private static readonly string[] Row =
        {
            "adobe_house", "adobe_portal", "adobe_wall", "adobe_block", "adobe_casita_rose", "adobe_wall", "adobe_portal",
            "adobe_house", "adobe_wall", "adobe_casita", "adobe_block", "adobe_wall",
        };
        private static readonly System.Collections.Generic.Dictionary<string, Vector2> RowSize = new System.Collections.Generic.Dictionary<string, Vector2>
        {
            { "adobe_house", new Vector2(10.5f, 6.3f) }, { "adobe_wall", new Vector2(10f, 1.2f) },
            { "adobe_portal", new Vector2(17.7f, 14.6f) }, { "adobe_block", new Vector2(14.25f, 13.36f) },
            { "adobe_casita", new Vector2(13.3f, 10.85f) }, { "adobe_casita_rose", new Vector2(12.3f, 9f) },
        };

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l7_intro")
                .Say(Speaker.Cal, "Searchlights. They know we're coming.")
                .Say(Speaker.June, "How do they know?")
                .Say(Speaker.Cal, "Somebody told them what you are.");
            k.On(TriggerKind.LevelStart, "l7_intro");

            k.Talk("l7_spotted")
                .Say(Speaker.June, "They saw us!")
                .Say(Speaker.Cal, "Then we stop hiding.");
            k.On(TriggerKind.FirstGang, "l7_spotted");

            // The garage (docs/NINE_LEVELS.md page 7): the Stratos, Cal's two hours' sleep, Radio Silence.
            var g = k.Talk("l7_garage");
            g.HoldCar = true;
            g.Interruptible = false;
            g.Line(new DialogueLine { Who = Speaker.Narrator, Text = "A locked garage off the plaza. Under a sheet: a Stratos R9. Keys in it. Fuelled.", Duration = 4f })
             .Say(Speaker.June, "Is it... real?")
             .Say(Speaker.Cal, "It's real. Two hours. Wake me if anything moves.")
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "03:40.", Duration = 2f })
             .Line(new DialogueLine { Who = Speaker.Kessler, Text = "Cal... the coast is... Park's boat... don't trust the--" })
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "04:10. The radio goes quiet, and stays quiet.", Duration = 3f })
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "June writes the hours left on a strip of tape under Cal's watch: 14.", Duration = 3.5f })
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "05:50. Cal wakes. He looks at the tape a long time, and makes it 15. The clocks go back again in Arizona.", Duration = 4.5f })
             .Say(Speaker.June, "...Thanks.")
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "06:00. Headlights in the plaza.", Duration = 2.5f })
             .Say(Speaker.Cal, "Get in the fast one.");

            k.Talk("l7_end")
                .Say(Speaker.June, "The sky's pink.")
                .Say(Speaker.Cal, "That means we made it through the night.")
                .Say(Speaker.June, "It means it's Sunday.");
            k.On(TriggerKind.LevelEnd, "l7_end");
        }
    }
}
