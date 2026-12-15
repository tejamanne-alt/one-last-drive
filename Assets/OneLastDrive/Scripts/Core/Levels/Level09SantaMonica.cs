using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 9, "Hand-off": San Bernardino to the Santa Monica Pier, Sunday 16:45 to 18:29, sunset (docs/NINE_LEVELS.md;
    /// owner, 30 Nov 2026: "get the best"). The Vance Thoroughbred. Chaos, then calm.
    /// <list type="bullet">
    /// <item>The bent rule, hand-off (LevelDef.HandOffS): in the last minute June drives. Bishop's last ram hurts Cal,
    /// and June leans over and holds the wheel. The player's inputs stay the same, but the car moves the way a
    /// ten-year-old steers: gently, a little late, never in a hurry. The drama is in letting go.</item>
    /// <item>The dealership (0 - 600): San Bernardino, the last car, 100 km and 100 minutes to sunset.</item>
    /// <item>The last chase (600 - 3600): Bishop and the Syndicate across Los Angeles: freeway wrecks, the river
    /// channel, the Prelate in the mirror; his last ram (BossDef.RamAt).</item>
    /// <item>The boulevard (3600 - 4400): the last drift onto it, the Prelate rolling behind (BossDef.RollAt). The road
    /// goes quiet; the ocean at the end of it, the sun a hand's width above the water.</item>
    /// <item>Hand-off (4400 - End): June holds the wheel down the ramp and onto the pier, side-on as frame 9, the Ferris
    /// wheel turning and the sun touching the water. No HUD, no enemies. The panel draws itself.</item>
    /// </list>
    /// </summary>
    public static class Level09SantaMonica
    {
        public const float End = 5200f;
        public const float HandOffS = 4400f;
        public const float DriftS = 3560f;
        public const float ShoreS = 4700f;
        public const float PierS = 4520f;   // the pier leaves the bluff top, over the beach and out to sea

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 9,
                Title = "Hand-off",
                Location = "Santa Monica, California",
                StateName = "California",
                Chapter = "Act III: Arriving",
                PaletteKey = "california",
                Type = LevelType.Battle,
                Time = TimeOfDay.GoldenHour,
                Seed = 909,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Thoroughbred,
                MinStartFuel = 90f,          // the last car, a full tank: the page's 5.2 km takes about 70 litres
                EndMainS = End,
                IntroCaption = "San Bernardino, California. Sunday, 16:45.",
                JuneFrontSeat = true,
                HandOffS = HandOffS,
                // The sun goes down as they come to the sea: touching the water by the pier.
                LookTo = "california", LookToTime = TimeOfDay.Dusk, LookFromS = DriftS, LookToS = HandOffS,
                GangBike = VehicleCatalog.SaintsBike, GangRaider = VehicleCatalog.SaintsRaider,
            };

            // ---------------- the road: the dealership, the freeways, the last drift, the boulevard, the ramp, the pier
            var b = new RoadBuilder("last_chase", Vector2.Zero, 245f, 40f);
            b.Straight(600)                                                                // (600) the dealership
             .Bend(-25f, 200f).Straight(350).Bend(60f, 60f).Straight(250).Bend(-45f, 70f)  // the freeways west, an interchange's ramps
             .Straight(300).Bend(-20f, 220f).Straight(400)                                 // the river channel (1800 - 2150)
             .Bend(35f, 60f).Straight(250).Bend(-30f, 60f)
             .Straight(DriftS - 2499.93f)                                                 // (3560)
             .Bend(80f, 32f)                                                              // the last drift
             .Straight(End + 40f - 3604.68f);                                             // the boulevard, the ramp, the pier: heading 300
            b.ElevationAt(1700, 30f).ElevationAt(1820, 23f).ElevationAt(2150, 23f).ElevationAt(2280, 30f)  // the river channel
             .ElevationAt(3500, 24f).ElevationAt(HandOffS, 20f).ElevationAt(PierS, 15f).ElevationAt(ShoreS + 60f, 7f).ElevationAt(End + 40f, 7f);
            var main = b.Build();
            main.HalfWidth = 5.6f;
            main.Shoulder = 1.5f;
            main.BoundsHalfWidth = 14f;
            main.Label = "To the pier";
            var track = new TrackNetwork { TerrainSeed = 99, ScenicHillHeight = 5f };
            track.AddMain(main);
            def.Track = track;
            // Southern California's dry land: golden grass, chaparral and live oaks, no fields (it was Illinois's land, with
            // corn walls, hay bales and cottonwoods along the freeway, until 1 Dec 2026, then the desert's red dirt until
            // 14 Dec 2026). The San Gabriel Mountains to the north on the horizon.
            def.Land = new LandDef
            {
                Style = LandStyle.Coast,
                Seed = 9,
                GridAngleDeg = 0f,
                Relief = 3f,
                FarmChance = 0f,
                TreeLines = 0f,
                // The Pacific, flat to the horizon off the pier: Santa Monica Bay from Palos Verdes (south-south-east) round
                // to Malibu (north-west), so the panel's camera, looking south-south-west, sees open sea (75 degrees either
                // side of the road's heading left red cliffs across the water there; Unity check, 2 Dec 2026).
                SeaFrom = 160f, SeaTo = 330f,
                RangeFrom = 15f, RangeTo = 95f, RangeHeight = 420f,
                // The Los Angeles River: the road down its concrete bed from 1700 to 2280, the city on its banks at the
                // road's height either end (Landscape.ChannelDepth). It was a town street lined with jersey barriers, its
                // sidewalks and shops along the bed (Unity tour4 and the preview, 14 Dec 2026).
                ChannelFrom = 1700f, ChannelTo = 2280f, ChannelTop = 30f,
                // The basin is city to the hills: past the towns along the road, Los Angeles' blocks of bungalows,
                // apartments and boulevard shops under palms (TownPlan.LayCity). From the high camera the town had been
                // 160 m of houses in golden grass (15 Dec 2026).
                CityFrom = 30f, CityTo = 1500f,
            };
            // Stucco under red tile, palms in the yards (TownZone.Coastal; 14 Dec 2026, for the Midwest's brick and clapboard).
            def.Land.Towns.Add(new TownZone { Name = "Los Angeles", S0 = 700f, S1 = 3500f, Depth = 160f, Coastal = true });
            // (Ending at the bluff's edge, where the beach begins: until 14 Dec 2026 its last houses stood out over it.)
            def.Land.Towns.Add(new TownZone { Name = "Santa Monica", S0 = 3620f, S1 = PierS - 20f, Depth = 140f, Downtown = true, Coastal = true });
            // The Pacific: everything past the shore, straight across the road's last heading, and Santa Monica's beach
            // along it, from the foot of the bluff to the water (RiverDef.ShoreRise). The bluff's top is where the pier
            // leaves it, so the pier crosses its face as an abutment would (with the beach's back at the pier's start, the
            // land fell 12 m in a step where the road left the ground for the deck: 14 Dec 2026).
            var shore = main.Sample(ShoreS);
            float bluff = (main.Sample(PierS).Position.Y - RiverDef.BeachRise) / RiverDef.BluffSlope;
            var sea = new RiverDef { Width = 6000f, Level = 0f, Depth = 10f, Banks = ShoreS - PierS - bluff, Sea = true };
            var mid = new Vector2(shore.Position.X, shore.Position.Z) + shore.Tangent * 3000f;
            for (float t = -7000f; t <= 7000f; t += 100f) sea.Points.Add(mid + shore.Right * t);
            def.Land.Rivers.Add(sea);

            var k = new LevelKit(def, 9909);

            // ---------------- the dealership (0 - 600): the last car
            k.Building("dealership", 135f, -30f);   // the dead dealership, its canopy and pole sign (2 Dec 2026)
            for (int i = 0; i < 12; i++)
            {
                string[] lot = { VehicleCatalog.Stallion, VehicleCatalog.Kite, VehicleCatalog.Coronet, VehicleCatalog.Ridgeback };
                var car = k.Prop(lot[i % lot.Length], 60f + (i % 6) * 9f, -14f - (i / 6) * 7f, 90f);
                car.Kind = ObstacleKind.Wreck;
            }
            k.Checkpoint(600, "The freeway");

            // ---------------- the last chase (600 - 3600): the Syndicate, Bishop, the wrecks, the river channel
            k.Wrecks(700, 3400, 22, 0.6f, 0.5f);
            k.Wave(900f, false, 70f, GangRole.Raider, GangRole.Raider).Announce = "Trucks! Behind us!";
            k.Wave(1500f, true, 120f, GangRole.Bike, GangRole.Bike, GangRole.Bike);
            k.Wave(2500f, false, 70f, GangRole.Raider, GangRole.Bike, GangRole.Bike);
            k.Wave(3100f, false, 60f, GangRole.Raider, GangRole.Raider);
            k.Horde(ZombieType.Shambler, 1300, 2f, 10, 5f);
            k.Horde(ZombieType.Runner, 2700, -2f, 6, 6f);
            def.Boss = new BossDef
            {
                VehicleId = VehicleCatalog.BishopPrelate,
                TriggerMainS = 1150f,
                Name = "Bishop",
                Intro = "Dominion Prelate",
                Heavy = true,
                RamAt = DriftS - 90f,        // his last ram, on the run into the drift
                RollAt = DriftS + 40f,       // and over he goes, on the drift itself
                FallWord = "KRA-KOOM!",
            };
            def.Shots.Add(new ShotDef { MainS = 1210f, Kind = ShotKind.LookBack, Seconds = 3.5f });
            // On the inside of the last bend, up over the raider riding beside the car: the car drifting by in front, the
            // Prelate rolling beyond it. (From the outside, 7 m up, the Prelate rolled between the camera and the car and
            // hid it: Unity check of 12 Dec 2026.)
            def.Shots.Add(new ShotDef { MainS = DriftS - 30f, Kind = ShotKind.Trackside, Seconds = 5f, AtS = DriftS + 30f, AtD = -24f, Height = 12f, Fov = 55f, Frame = 14f });
            k.Checkpoint(1780, "The river");
            // A town street over the channel on a bridge, as the river's of the 1920s and 30s are (LevelKit.StreetBridge):
            // the streets on both banks stopped dead at the rim, and 580 m of channel had nothing over it (15 Dec 2026).
            k.StreetBridge(1985f, "Riverside bridge");
            k.Checkpoint(3000, "Santa Monica");
            k.Prompt(DriftS - 140f, "The last bend. {HANDBRAKE} and hold it.", 4f);
            // The last bend's inside, planted as the city plants its corners: short fan palms along the curve, their heads
            // in the shots of the drift (the trackside camera is 12 m up; the tall ones' heads stood out of its frame and
            // left bare poles), and a clump of the taller ones at its heart, their heads against the low sun. It lies
            // between the two towns and was a bare golden lot in the drift's one shot (preview, 15 Dec 2026). Ten metres
            // and more back from the asphalt, so their trunks, slender, don't stand over the road through the bend.
            foreach (var (ps, pd, kind) in new[] { (3548f, 17f, "palm_fan_short"), (3563f, 18f, "palm_fan_short"), (3577f, 18.5f, "palm_fan_short"),
                                                   (3591f, 18f, "palm_fan_short"), (3605f, 17f, "palm_fan_short"),
                                                   (3576f, 25f, "palm_fan"), (3586f, 27.5f, "palm_fan_tall"), (3567f, 28f, "palm_fan") })
            {
                float pick = Noise.Value2D(ps * 0.17f, pd, 24) * 0.5f + 0.5f;
                k.Prop(kind, ps, pd, ps * 9f, false, 0.85f + 0.3f * pick);
            }

            // ---------------- the boulevard (3600 - 4400): quiet, the sea at the end of it
            // Street lights and palms by turns, a palm every 32 m each side: the tall, slender fan palms of the city's
            // boulevards, in three heights (Game/Palm.cs; the owner's Meshy palm of 2 Dec 2026 drew as broken shards).
            for (float s = 3640f; s + 16f < PierS; s += 32f)     // to the bluff's edge (past it they stood on the beach)
            {
                k.Prop("street_light", s, main.HalfWidth + main.Shoulder + 1.5f, 0f, false);
                k.Prop("street_light", s + 16f, -(main.HalfWidth + main.Shoulder + 1.5f), 180f, false);
                k.Prop(SceneryPlan.PalmKind(Noise.Value2D(s * 0.31f, 1f, 9) * 0.5f + 0.5f), s + 16f, main.HalfWidth + main.Shoulder + 2.5f, s * 7f, false);
                k.Prop(SceneryPlan.PalmKind(Noise.Value2D(s * 0.31f, 2f, 9) * 0.5f + 0.5f), s, -(main.HalfWidth + main.Shoulder + 2.5f), s * 11f, false);
            }
            // Palisades Park: a row of tall fan palms along the bluff's top either side of the pier, the city's skyline
            // from the beach and the pier (the bluff stood bare behind the sand: review of 14 Dec 2026). Each stands 5 m
            // back from the edge, found on the land itself, since the edge wanders (RiverDef.BluffWander). Out to 1.4 km,
            // further apart the further off (the side view's long lens sees the bluff 600 m and more along the shore).
            var land = new Landscape(def);
            for (float d = 40f; d < 1400f; d += 15f + d * 0.02f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float dd = side * (d + 5f * Noise.Value2D(d * 0.13f, side, 21)), s = PierS - 80f;
                    for (; s < PierS + 20f; s += 2f)
                    {
                        var here = main.WorldAt(s, dd);
                        var on = main.WorldAt(s + 4f, dd);
                        if (land.Height(on.X, on.Z) < land.Height(here.X, here.Z) - 1.6f) break;   // over 0.4 m a metre: the edge
                    }
                    float pick = Noise.Value2D(d * 0.21f, side * 3f, 22) * 0.5f + 0.5f;
                    k.Prop(pick < 0.2f ? "palm_fan" : "palm_fan_tall", s - 5f, dd, d * 13f + side * 40f, false, 0.9f + 0.25f * pick);
                }
            // Lifeguard towers on the sand, facing the sea, 55 to 75 m up from the water and a couple of hundred metres
            // apart: the beach read as a flat sheet from the pier with nothing on it to give its size (14 Dec 2026).
            foreach (float d in new[] { -660f, -430f, -230f, 42f, 250f, 480f })
                k.Prop("lifeguard_tower", ShoreS - 55f - 20f * (Noise.Value2D(d * 0.07f, 3f, 23) * 0.5f + 0.5f), d, 8f * Noise.Value2D(d, 4f, 23), false);
            k.Checkpoint(3700, "The boulevard");

            // ---------------- hand-off (4400 - End): the ramp down, the pier over the water, the Ferris wheel
            // The pier (the owner's models, 2 Dec 2026): timber sections under the road from the bluff, piles down into the
            // beach and the sea, open on the camera's side (frame 9 has the railing behind the car, not between). Across the
            // water, as frame 9 has it, the pier's wide end platform with the Ferris wheel (rusted: it doesn't turn) and the
            // roller coaster on it, 110 to 150 m off; the boat waits off the end of the road.
            var pier = k.Bridge(PierS, End + 40f, false, "Santa Monica Pier");
            pier.Ground = 3f;   // the beach under it, the sea carved past the shore
            pier.Model = "pier_deck";
            // Its railing of real size on the side away from the panel's camera, behind the car, waist high, so the sea
            // shows over it as in frame 9 (the model's, 3 m tall, hid it: review of 14 Dec 2026).
            pier.RailSide = -1;
            pier.RailOut = 7.7f;
            const float Section = 47.9f;
            k.Sections("pier_deck_open", PierS, End + 40f, Section, 0f, -90f);
            // The end platform ends behind the car, so to the right of it, under the sun, is open sea (frame 9). Its middle
            // row runs on, a pier of its own, level at the platform's height back to the bluff's foot: frame 9 has the
            // amusement pier running off its left edge to the shore, and laid only to the platform it stood alone in the
            // sea through the panel run. Level, not ramped up the bluff with the road's, it stays below the panel camera's
            // eye over the beach, the sand and the sea still seen over it (at the road's height it walled them off; preview,
            // 15 Dec 2026). Its sections are spaced from the platform's, so their joints meet.
            const float Platform = End - 160f;
            float deck = main.Sample(End).Position.Y - 0.05f;
            foreach (float pd in new[] { -112f, -144f }) k.Sections("pier_deck", Platform, End - 10f, Section, pd);
            for (float s = Platform - 10.5f * Section; s < End - 10f + Section * 0.5f; s += Section) k.Prop("pier_deck", s, -128f, 90f, false).Y = deck;
            k.Prop("ferris_wheel", End - 37f, -128f, 90f, false).Y = deck;         // its face along the road, to the camera
            k.Prop("roller_coaster", End - 85f, -136f, 90f, false).Y = deck;
            k.Prop("pier_boat", End + 50f, -18f, 90f, false).Y = -0.9f;            // at the water line (the sea at 0)
            def.Panel = new PanelRunDef
            {
                StartS = HandOffS,
                Frame = "frame9",
                Caption = "Santa Monica Pier. Sunday, 18:29",
                Side = 1,
                // Frame 9's camera: off the pier's north side over the water, looking south-south-west across the car to
                // the Ferris wheel behind it and the sun touching the sea to its right.
                Distance = 16f,
                Height = 3.6f,
                HFov = 58f,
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
            k.Talk("l9_intro")
                .Say(Speaker.June, "A hundred kilometres.")
                .Say(Speaker.Cal, "And a hundred minutes. Sunset's at half past six.");
            k.On(TriggerKind.LevelStart, "l9_intro");

            k.Talk("l9_bishop")
                .Say(Speaker.Bishop, "Doctor Kessler's courier. You should have taken my offer.")
                .Say(Speaker.June, "He's back, Cal.");
            k.On(TriggerKind.BossEntrance, "l9_bishop");

            k.Talk("l9_hurt")
                .Say(Speaker.June, "Cal? CAL!")
                .Say(Speaker.Cal, "...I'm fine. Hold on.");
            k.At(DriftS - 60f, "l9_hurt");

            k.Talk("l9_sea")
                .Say(Speaker.June, "There. The sea.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "The sun, a hand's width above the water.", Duration = 3f });
            k.At(3760, "l9_sea");

            // Hand-off (docs/NINE_LEVELS.md page 9): June takes the wheel.
            var h = k.Talk("l9_handoff");
            h.Interruptible = false;
            h.Say(Speaker.Cal, "June. Take the wheel.")
             .Say(Speaker.June, "I've got it. I've got it.")
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "She steers the way she draws: carefully, a little wide, never in a hurry.", Duration = 4f });
            k.At(HandOffS, "l9_handoff");

            k.Talk("l9_end")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "18:29. The boat is still there.", Duration = 3f })
                .Say(Speaker.June, "We made it.")
                .Say(Speaker.Cal, "You made it.");   // "Years later" is the comic page after it (Cutscenes, l9_outro)
            k.On(TriggerKind.LevelEnd, "l9_end");
        }
    }
}
