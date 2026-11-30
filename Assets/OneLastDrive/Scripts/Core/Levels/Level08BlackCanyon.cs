using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 8, "The watch": I-17 down off the plateau into Black Canyon, Arizona, Sunday 11:15, late morning
    /// (docs/NINE_LEVELS.md; owner, 30 Nov 2026: "get the best"). The chase camera; the Stratos R9. Chaos, then calm.
    /// <list type="bullet">
    /// <item>The bent rule, the watch (LevelDef.Watch): the first page where time itself is the enemy. June reads Cal's
    /// watch aloud at every checkpoint, ahead or behind, and far behind that they're losing it. Every metre off the line
    /// costs seconds, and a drift on the right line is quicker than braking. A slow run never fails on time.</item>
    /// <item>The descent (0 - 2000): down the long grade past the red cliffs, Bishop's Prelate coming up behind, fast
    /// downhill (BossDef.Heavy).</item>
    /// <item>The canyon (2000 - 3600): bends and saguaros, and crests the Prelate wallows over.</item>
    /// <item>The Choice (3600 - 4400): at noon Bishop pulls alongside and makes his offer on the radio. The pedal is the
    /// answer (LevelDef.Pedal). Then the Prelate rams the Stratos into the barrier, and is gone ahead to the coast.</item>
    /// <item>The Panel Run (4400 - 5000): the Stratos limps on, steaming, through the saguaros, side-on as frame 8.</item>
    /// </list>
    /// </summary>
    public static class Level08BlackCanyon
    {
        public const float End = 5000f;
        public const float PanelStart = 4400f;
        public const float ChoiceS = 3600f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 8,
                Title = "The watch",
                Location = "Black Canyon, Arizona",
                StateName = "Arizona",
                Chapter = "Act III: Arriving",
                PaletteKey = "arizona",
                Type = LevelType.Battle,
                Time = TimeOfDay.Morning,
                Seed = 808,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Stratos,
                MinStartFuel = 70f,
                EndMainS = End,
                IntroCaption = "I-17, Black Canyon, Arizona. Sunday, 11:15.",
                JuneFrontSeat = true,
                // The watch: 11:15 at the top of the grade, noon at the Choice at the page's pace, 29 m/s (104 km/h) on
                // average. A clean run with the Prelate on its tail is about 10 s ahead of it by the Choice; 20 s behind
                // at a checkpoint, June says they're losing it. It never fails a run (docs/NINE_LEVELS.md).
                Watch = new WatchDef { Pace = 29f, Slack = 20f, StartMin = 11 * 60 + 15, SpanMin = 62 },
                Pedal = new PedalChoiceDef { S = ChoiceS, Conversation = "l8_choice" },
            };

            // ---------------- the road: down off the plateau, through the canyon, the Choice's straight, frame 8
            var b = new RoadBuilder("i17", Vector2.Zero, 345f, 90f);    // starting 90 m up, on the plateau's edge
            b.Straight(260).Bend(-30f, 180f).Straight(300).Bend(45f, 160f).Straight(280).Bend(-50f, 150f)   // the descent
             .Straight(2000f - 1190.81f)                                                                   // (2000)
             .Bend(70f, 70f).Straight(110).Bend(-85f, 60f).Straight(140).Bend(75f, 65f).Straight(120)        // the canyon
             .Bend(-60f, 70f).Straight(150).Bend(-40f, 90f)
             .Straight(3600f - 2915.75f)                                                                   // (3600)
             .Straight(End + 40f - 3600f);                                                                 // the Choice, frame 8: heading west
            // The grade: 60 m down the descent (3%), then the canyon's crests (the Prelate lifts over them), then level.
            // (The land falls away from a road at 0.8 m a metre at most, so the plateau is a modest one.)
            b.ElevationAt(2000, 30f).ElevationAt(2250, 37f).ElevationAt(2450, 24f).ElevationAt(2700, 33f)
             .ElevationAt(2950, 20f).ElevationAt(3200, 28f).ElevationAt(3420, 16f).ElevationAt(3600, 14f).ElevationAt(End + 40f, 10f);
            var main = b.Build();
            main.HalfWidth = 5.6f;      // the interstate, two lanes each way
            main.Shoulder = 2f;
            main.BoundsHalfWidth = 16f;
            main.Label = "I-17";
            var track = new TrackNetwork { TerrainSeed = 88, ScenicHillHeight = 8f, OffroadBumpiness = 0.15f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 8,
                GridAngleDeg = 0f,
                Relief = 6f,
                FarmChance = 0f,
                TreeLines = 0f,
                ButteHeight = 120f,        // the Verde Valley's red cliffs standing in
            };

            var k = new LevelKit(def, 8808);

            // ---------------- the descent (0 - 2000): Bishop comes up behind on the long grade
            Rocks(k, 100, 2000, 14f, 60f, 26);
            Rocks(k, 100, 2000, -14f, -60f, 26);
            def.Boss = new BossDef
            {
                VehicleId = VehicleCatalog.BishopPrelate,
                TriggerMainS = 700f,
                Name = "Bishop",
                Intro = "Dominion Prelate",
                Heavy = true,
                FallWord = "KRA-KOOM!",
            };
            def.Shots.Add(new ShotDef { MainS = 760f, Kind = ShotKind.LookBack, Seconds = 3.5f });
            k.Checkpoint(1000, "The grade");

            // ---------------- the canyon (2000 - 3600): bends, crests, saguaros
            Saguaros(k, 1800f, 5040f);
            Rocks(k, 2000, 3600, 16f, 50f, 22);
            Rocks(k, 2000, 3600, -16f, -50f, 22);
            k.Horde(ZombieType.Shambler, 2380, 1f, 6, 5f);
            k.Horde(ZombieType.Runner, 3050, -2f, 4, 6f);
            def.Shots.Add(new ShotDef { MainS = 2470f, Kind = ShotKind.Trackside, Seconds = 6f, AtS = 2540f, AtD = 22f, Height = 9f, Fov = 50f });
            k.Checkpoint(2000, "Black Canyon");
            k.Checkpoint(3000, "The crests");
            k.Prompt(2060, "Drift the bends on the line. Braking costs seconds.", 4f);

            // ---------------- the Choice (3600 - 4400): the barrier on the right, Bishop alongside on the left
            for (float s = 3560f; s < PanelStart + 40f; s += 4.2f) k.Prop("jersey_barrier", s, main.HalfWidth + main.Shoulder + 0.7f, 0f);
            def.Shots.Add(new ShotDef { MainS = ChoiceS + 40f, Kind = ShotKind.LowSide, Seconds = 5f });
            k.Checkpoint(3560, "Noon");

            // ---------------- the end: frame 8
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame8",
                Caption = "Black Canyon, Arizona. Sunday, 12:15",
                Side = -1,
                // Frame 8's camera: on the car's left, south of the road, looking north past a saguaro in the
                // foreground to the car and the red rock behind it, the sun high behind the camera.
                Distance = 14f,
                Height = 1.5f,
                HFov = 70f,
                CarX = 0.44f,
                CarLow = 0.2f,
                StartX = 0.3f,
                Who = Speaker.June,
            };
            // The foreground saguaro: 5 m in front of the camera, to the frame's right of the car.
            k.Prop("saguaro", End - 2.5f, -9f, 20f, false, 1.15f);

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        /// <summary>Red rock boulders scattered between two offsets from the road (a negative pair: the left).</summary>
        private static void Rocks(LevelKit k, float from, float to, float dNear, float dFar, int count)
        {
            var rng = new Rng((int)(from * 7f + dNear * 13f));
            for (int i = 0; i < count; i++)
                k.Prop(rng.Chance(0.35f) ? "rock_large" : "rock_small", rng.Range(from, to), rng.Range(dNear, dFar), rng.Range(0f, 360f), false, rng.Range(0.8f, 1.6f));
        }

        /// <summary>
        /// Saguaros along the canyon: drawn by the game until there's a model (docs/MODELS_NEEDED.md). They stand back
        /// off the interstate's shoulders, thicker into the panel.
        /// </summary>
        private static void Saguaros(LevelKit k, float from, float to)
        {
            var rng = new Rng(818);
            for (float s = from; s < to; s += rng.Range(14f, 30f))
            {
                float side = rng.Chance(0.5f) ? 1f : -1f;
                k.Prop("saguaro", s, side * rng.Range(12f, 55f), rng.Range(0f, 360f), false, rng.Range(0.8f, 1.25f));
            }
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l8_intro")
                .Say(Speaker.June, "Seven hours.")
                .Say(Speaker.Cal, "And seven hundred kilometres. Read me the watch at every mile marker.");
            k.On(TriggerKind.LevelStart, "l8_intro");

            k.Talk("l8_bishop")
                .Say(Speaker.June, "That car. It's been behind us since Flagstaff.")
                .Say(Speaker.Cal, "Bishop. He drives himself, when it matters.");
            k.On(TriggerKind.BossEntrance, "l8_bishop");

            // The Choice (docs/NINE_LEVELS.md page 8): the offer, answered with the pedal.
            var c = k.Talk("l8_choice");
            c.Interruptible = false;
            c.Line(new DialogueLine { Who = Speaker.Narrator, Text = "Noon. The Prelate draws level, door to door.", Duration = 2.5f })
             .Say(Speaker.Bishop, "Driver. You've driven well. Give me the girl, and you drive home.")
             .Ask(Speaker.Bishop, "Brake, and we'll talk. Or don't.",
                  Conversation.Choice("BRAKE: look at June", 2f, "looks", "looked_at_june"),
                  Conversation.Choice("FLOOR IT", 4f, "floored", "floored_it"));
            c.Line(new DialogueLine { Id = "looks", Who = Speaker.Narrator, Text = "Cal looks at June.", Duration = 2.5f })
             .Say(Speaker.June, "...Floor it.", -1f, 40f)
             .Say(Speaker.June, "Floor it, Cal. FLOOR IT.", 40f)
             .Line(new DialogueLine { Who = Speaker.Bishop, Text = "So be it.", Next = "end" });
            c.Line(new DialogueLine { Id = "floored", Who = Speaker.Bishop, Text = "You've already answered. So be it." })
             .Line(new DialogueLine { Id = "end", Who = Speaker.Narrator, Text = "The Prelate swings in.", Duration = 1.5f });

            k.Talk("l8_end")
                .Say(Speaker.June, "Will we make it?")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "Cal checks the watch, then the tape.", Duration = 2.5f })
                .Say(Speaker.Cal, "Six and a half hours.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "He doesn't answer her question. He gets out the tools.", Duration = 3.5f });
            k.On(TriggerKind.LevelEnd, "l8_end");
        }
    }
}
