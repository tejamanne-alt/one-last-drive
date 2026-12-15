using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 1, "The long way out": Chicago, Friday 18:20, sunset, the city burning (docs/NINE_LEVELS.md; owner, 30 Nov
    /// 2026: "get the best"). Chase camera; the Stallion. Chaos, then calm.
    /// <list type="bullet">
    /// <item>The bent rule, the long way out: every road west is jammed, so Cal goes the wrong way, east over the Skyway,
    /// against a frozen tide of cars all facing him. No tutorial text: the survivors painted their own instructions on
    /// the road, and Cal reads them out (LevelKit.Words).</item>
    /// <item>The South Side (0 - 840): it starts in motion, the dead in the street. Kessler on the radio.</item>
    /// <item>The jam (840 - 2270): the Skyway's approach, four lanes packed with abandoned cars facing the car, a gap
    /// that moves from row to row to weave through, runners among them. The first open stretch is for BOOST.</item>
    /// <item>The ramp (2270 - 2510): a tight bend round a jackknifed truck, drifted under the painted "HANDBRAKE".</item>
    /// <item>The high bridge (3050 - 4600): open road climbing 24 m over the Calumet River on the bridge. The chaos falls
    /// away; June looks back.</item>
    /// <item>The Panel Run (4100 - 4600): at the top of the bridge the camera swings side-on: the skyline burning
    /// across the frame, the sun going down to its left, as frame 1 has it.</item>
    /// </list>
    /// The road ends heading north-north-east, so the panel's camera, on the car's right, looks west-north-west: the
    /// sun setting in the west at the frame's left, the city's towers (the horizon's skyline, LandDef.Skyline, until
    /// Chicago has a model; docs/MODELS_NEEDED.md) across the middle and right.
    /// </summary>
    public static class Level01Skyway
    {
        public const float End = 4600f;
        public const float PanelStart = 4100f;
        public const float BridgeS0 = 3050f, BridgeTop = 4150f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 1,
                Title = "The long way out",
                Location = "Chicago, Illinois",
                StateName = "Illinois",
                Chapter = "Act I: Leaving",
                PaletteKey = "chicago",
                Type = LevelType.Battle,
                Time = TimeOfDay.GoldenHour,
                Seed = 101,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Stallion,
                StartSpeed = 16f,            // it starts in motion, the fires behind
                MinStartFuel = 80f,
                EndMainS = End,
                IntroCaption = "Chicago. Friday, 18:20.",
                JuneFrontSeat = false,
            };

            // ---------------- the road: the South Side, the jam, the ramp, the bridge
            var b = new RoadBuilder("skyway", Vector2.Zero, 15f, 0f);
            b.Straight(300).Bend(40f, 50f).Straight(200).Bend(-30f, 55f).Straight(275)     // (840) the South Side: two corners to drift
             .Straight(500).Bend(25f, 300f).Straight(400).Bend(-15f, 300f).Straight(321)   // (2270) the jam
             .Bend(-70f, 45f).Straight(120).Bend(60f, 60f)                                  // (2510) the ramp round the truck
             .Straight(140).Bend(-35f, 60f).Straight(60).Bend(35f, 60f)                     // (2783) an S down to the toll plaza
             .Straight(End + LevelDef.RunOut - 2783f);                                                  // the toll plaza, the high bridge
            b.ElevationAt(0, 0f).ElevationAt(800, 0f).ElevationAt(1200, 3f).ElevationAt(2270, 3f).ElevationAt(2600, 2f)
             .ElevationAt(BridgeS0, 2f).ElevationAt(3600, 14f).ElevationAt(BridgeTop, 24f).ElevationAt(End + LevelDef.RunOut, 24f);
            var main = b.Build();
            main.HalfWidth = 7.4f;            // four lanes each way
            main.Shoulder = 1.6f;
            main.BoundsHalfWidth = 12f;
            main.Label = "Skyway";
            var track = new TrackNetwork { TerrainSeed = 11, ScenicHillHeight = 2f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.Cornbelt,
                Seed = 1,
                GridAngleDeg = 0f,
                Relief = 1f,
                FarmChance = 0f,
                TreeLines = 0.15f,
                SkylineFrom = 285f, SkylineTo = 325f,   // the Loop's towers, west-north-west of the bridge's top
                // The South Side and the East Side on Chicago's grid from the highway out to 1.5 km, the works and tank
                // farms along the Calumet, as frame 1 has the city under the towers (it was farmland until 14 Dec 2026).
                CityFrom = 30f, CityTo = 1500f,         // the first rows 50 m out, behind the verge's weeds
                MillsFrom = 246f, MillsTo = 281f,       // the mills by the lake, their stacks against the sun
            };
            def.Land.Towns.Add(new TownZone { Name = "South Side", S0 = 0f, S1 = 800f, Depth = 160f });
            // The Calumet River, under the high bridge.
            var river = new RiverDef { Width = 90f, Level = -4f, Depth = 4f, Banks = 14f };
            var c = main.Sample(3700f);
            for (float t = -1600f; t <= 1600f; t += 50f)
                river.Points.Add(new Vector2(c.Position.X, c.Position.Z) + c.Right * t + c.Tangent * (40f * MathX.Sin(t / 400f)));
            def.Land.Rivers.Add(river);

            var k = new LevelKit(def, 1101);

            // ---------------- the South Side (0 - 840): the dead in the street
            k.Horde(ZombieType.Shambler, 120, 2f, 6, 4f);
            k.Horde(ZombieType.Shambler, 330, -3f, 8, 5f);
            k.Horde(ZombieType.Runner, 520, 4f, 3, 4f);
            k.Horde(ZombieType.Shambler, 700, 0f, 9, 5f);
            k.Wrecks(60, 780, 8, 0.4f, 0.5f);
            k.Prop("street_light", 40, 10.5f, -90f);
            for (float s = 60f; s < 800f; s += 45f) k.Prop("street_light", s, s % 90f < 45f ? 10.5f : -10.5f, s % 90f < 45f ? -90f : 90f);
            k.Words(260, 0f, "GO WEST", 3f);

            // ---------------- the jam (840 - 2270): four lanes of cars facing you, a gap moving row to row
            string[] cars = { "wreck_sedan", "wreck_compact", "wreck_van", "wreck_taxi", "hoshi_kite", "wreck_sedan", "volta_arc", "wreck_vintage" };
            float[] lanes = { -5.5f, -1.85f, 1.85f, 5.5f };
            var rng = new Rng(1201);
            int gap = 2, row = 0;
            for (float s = 900f; s < 2200f; s += 14f, row++)
            {
                if (s > 1520f && s < 1760f) continue;           // the first open stretch: boost
                gap = MathX.Clamp(gap + (rng.Chance(0.5f) ? 1 : -1), 0, 3);
                for (int l = 0; l < 4; l++)
                {
                    if (l == gap || (row % 3 == 0 && l == (gap + 2) % 4)) continue;   // the way through, and now and then a second
                    var p = k.Prop(cars[(row * 4 + l) % cars.Length], s + rng.Range(-2f, 2f), lanes[l] + rng.Range(-0.4f, 0.4f), 180f + rng.Range(-12f, 12f));
                    p.Kind = ObstacleKind.Wreck;
                    p.Pushable = rng.Chance(0.3f);
                }
            }
            k.Words(880, 0f, "BRAKE", 3f);
            k.Words(1540, 0f, "FLOOR IT", 3f);
            k.Horde(ZombieType.Runner, 1050, 0f, 3, 6f);
            k.Horde(ZombieType.Shambler, 1300, 0f, 8, 6f);
            k.Horde(ZombieType.Runner, 1900, 0f, 4, 6f);
            k.Horde(ZombieType.Shambler, 2100, 0f, 8, 6f);
            k.Pickup(PickupKind.Scrap, 1640, 0f, 15f);
            k.Checkpoint(1520, "The jam");
            def.Shots.Add(new ShotDef { MainS = 905f, Kind = ShotKind.Crane, Seconds = 3.5f });

            // ---------------- the ramp (2270 - 2510): round the jackknifed truck, under the painted "HANDBRAKE"
            var cab = k.Prop("halvorsen_titan18", 2300, 4.2f, 60f);
            cab.Kind = ObstacleKind.Wreck;
            var trailer = k.Prop("halvorsen_trailer", 2290, 2f, 100f);
            trailer.Kind = ObstacleKind.Wreck;
            k.Words(2240, -3f, "HANDBRAKE", 3f);
            k.Words(2225, -3f, "<<<", 3f);
            k.Horde(ZombieType.Shambler, 2420, 0f, 6, 4f);

            // ---------------- the toll plaza and the high bridge (2510 - End)
            // The plaza's booths on their islands, lengthwise to the lanes, and jersey barriers closing the outer lanes
            // between them and the parapets (the owner's toll_booth model, 2 Dec 2026).
            k.Prop("toll_booth", 2900f, -6.2f, 90f);
            k.Prop("toll_booth", 2900f, 6.2f, -90f);
            k.BarrierRow(2900f, -9f, -9f);
            k.BarrierRow(2900f, 9f, 9f);
            k.Bridge(BridgeS0, End + LevelDef.RunOut, false, "Skyway").Ground = -1f;
            k.Checkpoint(3000, "The Skyway");
            def.Shots.Add(new ShotDef { MainS = 3600f, Kind = ShotKind.LookBack, Seconds = 3.5f });

            // ---------------- the end: frame 1
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame1",
                Caption = "Chicago. Friday, 18:20",
                Side = 1,
                // Frame 1's camera: over the near parapet (2.6 m up), a wide lens, the car left of the middle and the
                // skyline across the frame behind it.
                Distance = 13f,
                Height = 2.6f,
                HFov = 70f,
                CarX = 0.42f,
                CarLow = 0.2f,
                StartX = 0.3f,
                Who = Speaker.June,
            };

            // June hasn't said a word since they found her, and won't until page 2's panel: now that every line is heard
            // in its voice, her battle barks would break that (owner, 15 Dec 2026: "with all sub scenes and voices").
            CommonBarks.AddTo(def.Barks);
            def.Barks.Without(Speaker.June);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l1_kessler")
                .Say(Speaker.Kessler, "Cal. Do you have her?")
                .Say(Speaker.Cal, "She's in the back. She hasn't said a word.")
                .Say(Speaker.Kessler, "Santa Monica pier. Dr. Park's boat waits until sunset on Sunday. Fifty hours, Cal.")
                .Say(Speaker.Cal, "West is jammed solid.")
                .Say(Speaker.Kessler, "Then go east first.");
            k.On(TriggerKind.LevelStart, "l1_kessler");

            // Cal reads the survivors' paint out loud (June, in the back, says nothing).
            k.Talk("l1_go_west").Say(Speaker.Cal, "\"Go west.\" Working on it.");
            k.At(240, "l1_go_west");
            k.Talk("l1_brake").Say(Speaker.Cal, "\"Brake.\" Somebody's been here before.");
            k.At(860, "l1_brake");
            k.Talk("l1_floor").Say(Speaker.Cal, "\"Floor it.\" Now you're talking.");
            k.At(1525, "l1_floor");
            k.Talk("l1_handbrake").Say(Speaker.Cal, "\"Handbrake.\" Hold on, kid.");
            k.At(2215, "l1_handbrake");

            k.Talk("l1_bridge")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "The chaos falls away behind them. June turns in her seat and looks back.", Duration = 3.5f })
                .Say(Speaker.Cal, "Don't. It doesn't help.");
            k.At(3300, "l1_bridge");

            k.Talk("l1_end")
                .Say(Speaker.Cal, "Indiana. Then west on I-80, and south at Joliet.")
                .Say(Speaker.Cal, "You hungry?")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "She doesn't answer. She opens a sketchbook and starts to draw.", Duration = 3.5f });
            k.On(TriggerKind.LevelEnd, "l1_end");
        }
    }
}
