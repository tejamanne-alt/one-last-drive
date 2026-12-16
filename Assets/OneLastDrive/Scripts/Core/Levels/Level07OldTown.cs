using System.Collections.Generic;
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
                // Arroyos running west off the Sandias across the road north (Albuquerque's, as the Tijeras).
                WashSpacing = 300f, WashAngleDeg = 10f,
            };
            // 160 m deep, as the other towns, for a back street 96 m out (TownPlan.FirstBack): at 110 m there was none, and
            // past the lanes' rows lay empty lots to the desert (preview, 15 Dec 2026).
            // The town's side streets are the level's: one at each searchlight truck (where it stands, and its side).
            var lamps = new[] { (302f, 1f), (514f, -1f), (736f, 1f), (968f, -1f), (1213f, 1f), (1450f, -1f), (1640f, 1f) };
            var streets = Streets(main, 0f, 2600f, lamps);
            def.Land.Towns.Add(new TownZone { Name = "Old Town", S0 = 0f, S1 = 2600f, Depth = 160f, Adobe = true, Streets = streets });

            var k = new LevelKit(def, 7707);

            // ---------------- the lanes (0 - 1800): the searchlights and the shadows to hide in
            // A truck stands across a side street's mouth off the middle of each lane (the script: "from trucks on the main
            // roads"), its lamp sweeping across the lane and along it; a wall's shadow lies either side of it on the far
            // side, inside the beam's reach: the place to stop. The lane is walled on both sides but for the side streets.
            var placed = new List<Footprint>();
            for (int i = 0; i < lamps.Length; i++)
            {
                var (s, side) = lamps[i];
                def.Searchlights.Add(new SearchlightDef { S = s, D = side * 11f, Aim = -side * 90f, Sweep = 60f, Period = 7.5f + i % 3, Range = 60f, Cone = 9f });
                var truck = k.Prop(VehicleCatalog.SaintsRaider, s, side * 12f, side > 0f ? 0f : 180f);   // the Syndicate's searchlight trucks
                truck.Kind = ObstacleKind.Wreck;
                def.Shadows.Add(new Vector3(s - 22f, -side * 2.2f, 5f));
                def.Shadows.Add(new Vector3(s + 22f, -side * 2.2f, 5f));
            }
            Walls(k, def, placed, 0f, 1800f, streets, null);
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
            Walls(k, def, placed, 1800f, 2600f, streets, new[] { (GarageS, -1f) });
            // (Adobe houses with yards between, as frame 7: the two-storey fronts stood over the Sandias; 1 Dec 2026.)
            Walls(k, def, placed, PanelStart - 120f, End + 40f, null, null, 1f, true);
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
        /// Lines a stretch of road with Old Town's adobe, fronts 6.5 m off the road's middle, door to door, and a side
        /// street at each lamp: the owner's adobe house and blue-doored wall between the kit's shops under their portals,
        /// two-storey blocks over terraces and casitas, each side in its own order. Each straight's rows run along its own
        /// line round the lanes' corners, as a town's do: on a corner's outside on to the corner, where the next leg's
        /// row begins; on its inside until a front would stand in the next leg's lane. Short of a wider bend, a drift's,
        /// they stop 20 m off, leaving the slide room. A row's buildings are spread evenly from end to end. (They stopped
        /// 26 m short of every bend, and each of the lanes' corners opened onto a bare lot 70 m across; preview, page 7 at
        /// 205 m, 16 Dec 2026.)
        /// </summary>
        /// <param name="placed">The fronts already laid, by an earlier stretch: none is laid over another.</param>
        /// <param name="low">Only adobe houses, a yard's width between them, so the mountains show over and between.</param>
        private static void Walls(LevelKit k, LevelDef def, List<Footprint> placed, float from, float to, List<float> streets,
                                  (float s, float side)[] gaps, float only = 0f, bool low = false)
        {
            const float Face = 6.5f, Room = 20f, Mouth = 6f;   // a side street 8 m wide, and a metre either side
            var main = def.Track.Main;
            float clear = main.BoundsHalfWidth + 0.25f;
            int hint = -1;
            float Off(Vector2 p) => main.Project(p, ref hint, out _, out float d) ? MathX.Abs(d) : float.MaxValue;
            Vector2 At(float s) { var w = main.WorldAt(s, 0f); return new Vector2(w.X, w.Z); }

            // Whether the lane turns a corner between s0 and s1 (a radius under 25 m): the bot slid into the fronts on the
            // outside of the break's 40 to 50 m bends, losing a sixth of its time sideways (sim, 16 Dec 2026).
            bool Sharp(float s0, float s1)
            {
                for (float s = s0; s < s1; s += 0.5f) if (MathX.Abs(main.Sample(s).Curvature) > 0.04f) return true;
                return false;
            }
            var runs = Runs(main, from, to);
            foreach (float side in new[] { -1f, 1f })
            {
                if (only != 0f && side != only) continue;
                int i = side < 0f ? 0 : 5;
                for (int r = 0; r < runs.Count; r++)
                {
                    var (a, b) = runs[r];
                    var f = main.Sample((a + b) * 0.5f);
                    Vector2 o = At(a), u = f.Tangent, right = f.Right, face = o + right * (side * Face);
                    // Where this row's face line meets the next (or last) leg's: the corner a bend between them turns.
                    float Corner(int other, bool ahead)
                    {
                        var g = main.Sample((runs[other].a + runs[other].b) * 0.5f);
                        Vector2 q = At(ahead ? runs[other].a : runs[other].b) + g.Right * (side * Face);
                        float c = MathX.Cross(u, g.Tangent);
                        return MathX.Abs(c) < 1e-3f ? (ahead ? b - a : 0f) : MathX.Cross(q - face, g.Tangent) / c;
                    }
                    Footprint At2(float t, string m) =>
                        new Footprint(face + u * (t + RowSize[m].X * 0.5f) + right * (side * RowSize[m].Y * 0.5f), u, RowSize[m].X * 0.5f, RowSize[m].Y * 0.5f);
                    // A lane's corner the rows turn; a wider bend is a drift's, and they stop short of it.
                    bool lastBend = r > 0 && a - runs[r - 1].b < 80f, nextBend = r + 1 < runs.Count && runs[r + 1].a - b < 80f;
                    float t0 = lastBend ? (Sharp(runs[r - 1].b, a) ? Corner(r - 1, false) : Room) : a < 1f ? 8f : 0f;
                    float t1 = nextBend ? (Sharp(b, runs[r + 1].a) ? Corner(r + 1, true) : b - a - Room) : b - a;
                    // Inside a corner the faces meet in the lane: the row ends while its front is clear of it, and
                    // begins past the last leg's corner building.
                    while (t1 > b - a && Off(face + u * t1) < clear) t1 -= 0.25f;
                    while (t0 < 0f && Off(face + u * t0) < clear) t0 += 0.25f;
                    // The side streets' mouths across the row (TownZone.Streets), and a gap on its own side (the garage's).
                    var cuts = new List<(float a, float b)>();
                    if (streets != null) foreach (float c in streets) if (c > a && c < b) cuts.Add((c - a - Mouth, c - a + Mouth));
                    if (gaps != null) foreach (var g in gaps) if (g.side == side && g.s > a && g.s < b) cuts.Add((g.s - a - 16f, g.s - a + 16f));
                    cuts.Sort();
                    cuts.Add((t1, t1));
                    foreach (var (ca, cb) in cuts)
                    {
                        Lay(t0, MathX.Min(ca, t1));
                        t0 = MathX.Max(t0, cb);
                    }

                    // A row from t0 to t1: its models in its order, as many as fit, the spare length shared between them.
                    void Lay(float x0, float x1)
                    {
                        string first = low ? "adobe_house" : Row[i % Row.Length];
                        while (x0 < x1 && placed.Exists(p => p.Overlaps(At2(x0, first)))) x0 += 0.5f;
                        var models = new List<string>();
                        float used = 0f, gap = low ? 22f : 1.5f;
                        for (int j = i; ; j++)
                        {
                            string m = low ? "adobe_house" : Row[j % Row.Length];
                            float w = RowSize[m].X;
                            if (used + w + (models.Count > 0 ? gap : 0f) > x1 - x0) break;
                            used += w + (models.Count > 0 ? gap : 0f);
                            models.Add(m);
                        }
                        i += models.Count;
                        if (!low && models.Count > 1) gap += (x1 - x0 - used) / (models.Count - 1);
                        float t = x0;
                        foreach (string m in models)
                        {
                            var size = RowSize[m];
                            var fp = At2(t, m);
                            t += size.X + gap;
                            if (placed.Exists(p => p.Overlaps(fp)) || Off(face + u * (t - gap - size.X)) < clear || Off(face + u * (t - gap)) < clear) continue;
                            placed.Add(fp);
                            // Facing the road, as LevelKit.Building turns one, but square to its own leg.
                            main.Project(fp.C, ref hint, out float sc, out float dc);
                            float yaw = (MathX.YawOf(u) - main.Sample(sc).Yaw) * MathX.Rad2Deg + (side > 0f ? -90f : 90f);
                            k.Prop(m, sc, dc, MathX.WrapAngle(yaw * MathX.Deg2Rad) * MathX.Rad2Deg, true);
                        }
                    }
                }
            }
        }

        /// <summary>The lane's straights between from and to: where it doesn't bend, and longer than 4 m.</summary>
        private static List<(float a, float b)> Runs(RoadPath main, float from, float to)
        {
            var runs = new List<(float a, float b)>();
            for (float s = from; s < to;)
            {
                while (s < to && MathX.Abs(main.Sample(s).Curvature) > 0.002f) s += 0.5f;
                float a = s;
                while (s < to && MathX.Abs(main.Sample(s).Curvature) <= 0.002f) s += 0.5f;
                if (s - a > 4f) runs.Add((a, s));
            }
            return runs;
        }

        /// <summary>
        /// Old Town's side streets, both sides of the lane: one at each truck, and between the trucks and the bends as
        /// many as make blocks of about 90 m. The lanes' walls leave their mouths open and the town lays them
        /// (TownZone.Streets). The trucks stood in a 32 m gap onto a bare lot, and the town's own streets, laid every 90 m
        /// or so without regard to the walls, ran in under them (preview, page 7 at 1,220 m and from above, 16 Dec 2026).
        /// </summary>
        private static List<float> Streets(RoadPath main, float from, float to, (float s, float side)[] lamps)
        {
            var streets = new List<float>();
            foreach (var (a, b) in Runs(main, from, to))
            {
                var ends = new List<float> { a };
                foreach (var (s, _) in lamps) if (s > a && s < b) { ends.Add(s); streets.Add(s); }
                ends.Add(b);
                for (int j = 0; j + 1 < ends.Count; j++)
                {
                    int n = (int)((ends[j + 1] - ends[j]) / 90f + 0.5f);
                    for (int q = 1; q < n; q++) streets.Add(ends[j] + (ends[j + 1] - ends[j]) * q / n);
                }
            }
            streets.Sort();
            return streets;
        }

        /// <summary>A building's footprint on the ground: its middle, its frontage's direction and half sizes.</summary>
        private readonly struct Footprint
        {
            private readonly Vector2 _c, _u;
            private readonly float _hw, _hd;
            public Footprint(Vector2 c, Vector2 u, float hw, float hd) { _c = c; _u = u; _hw = hw; _hd = hd; }
            public Vector2 C => _c;
            private float Reach(Vector2 axis) => _hw * MathX.Abs(Vector2.Dot(_u, axis)) + _hd * MathX.Abs(MathX.Cross(_u, axis));
            /// <summary>Whether two footprints overlap (more than a few centimetres): none of their sides parts them.</summary>
            public bool Overlaps(in Footprint o)
            {
                foreach (var axis in new[] { _u, new Vector2(-_u.Y, _u.X), o._u, new Vector2(-o._u.Y, o._u.X) })
                    if (MathX.Abs(Vector2.Dot(o._c - _c, axis)) >= Reach(axis) + o.Reach(axis) - 0.05f) return false;
                return true;
            }
        }

        // The lanes' order of buildings, and each one's frontage and depth (its footprint, World.cs).
        private static readonly string[] Row =
        {
            "adobe_house", "adobe_portal", "adobe_wall", "adobe_block", "adobe_casita_rose", "adobe_wall", "adobe_portal",
            "adobe_house", "adobe_wall", "adobe_casita", "adobe_block", "adobe_wall",
        };
        private static readonly Dictionary<string, Vector2> RowSize = new Dictionary<string, Vector2>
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
