using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 5, "Tail-whip": Shamrock, Texas, Saturday 19:20, the last blue light after sunset (docs/NINE_LEVELS.md; owner,
    /// 30 Nov 2026: "get the best"). Side-on, as the colour script's Texas frame: the camera alongside on the right of the
    /// road, the wheel steered for the player (SideSteer), the storm chasers' Meridian Kestrel. Calm, then chaos.
    /// <list type="bullet">
    /// <item>The bent rule, the tail-whip: no steering, so a slide is the weapon. DRIFT beside a Dust King's bike or buggy
    /// and the nose turns away, the tail swings across the lane into it (LevelSim.Whipped); BOOST rams whatever is
    /// ahead.</item>
    /// <item>The flat (0 - 1510): dusk on the plain, the oil field's pumpjacks nodding, the dead in crowds to plough
    /// through. The Kestrel rolls in on fumes.</item>
    /// <item>The convoy (1510 - 3000): the Dust Kings ride out of the dusk on bikes and buggies.</item>
    /// <item>The station (3000 - 3800): the shut filling station of frame 6, a fuel stop under siege. Hold DRIFT by the
    /// pumps and the car circles them, its tail clearing the raiders, while June fills the tank; release to break out
    /// (LevelDef.Donut). A camera overhead.</item>
    /// <item>The grader (3800 - 4600): the Dust Kings' road grader, its blade across both lanes, brought down only by
    /// three tail-whips into its back wheels, round the hairpin and back.</item>
    /// <item>The Panel Run (4600 - 5200): back west to east past the station, side-on as in frame 6: the station behind
    /// the car, the windmill ahead of it, black against the last light.</item>
    /// </list>
    /// The road is a loop: west out of Shamrock, past the station on the left, round a hairpin 870 m on, and back east
    /// 80 m south of the way out, so the station stands between the two roads, across the road from the camera both
    /// times. Nothing tall stands on the camera's side.
    /// </summary>
    public static class Level05Shamrock
    {
        public const float StationS = 3300f;     // on the way out: the station's middle
        public const float Leg = 871f;           // from the station to the hairpin
        public const float End = StationS + 2f * Leg + 143.7f;   // the return leg 18 m past the station (frame 6)
        public const float PanelStart = End - 600f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 5,
                Title = "Tail-whip",
                Location = "Shamrock, Texas",
                StateName = "Texas",
                Chapter = "Act II: Trusting",
                PaletteKey = "texas",
                Type = LevelType.Battle,
                Time = TimeOfDay.Dusk,             // the last blue light, the sun gone at 19:05
                View = ViewStyle.Side,
                Seed = 505,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Kestrel,   // the storm chasers' coupe, from page 4
                MaxStartFuel = 46f,                // about 3.8 km: on fumes by the station
                EndMainS = End,
                IntroCaption = "Shamrock, Texas. Saturday, 19:20.",
                JuneFrontSeat = false,
                GangBike = VehicleCatalog.KingsBike,
                GangRaider = VehicleCatalog.KingsBuggy,
            };

            // ---------------- the road: west, a hairpin, back east (docs/NINE_LEVELS.md page 5)
            var b = new RoadBuilder("route66_shamrock", Vector2.Zero, -90f, 0f);
            b.Straight(280)                                           // out of Shamrock
             .Bend(-40f, 140f).Straight(260)
             .Bend(75f, 55f).Straight(110).Bend(-90f, 48f)            // round a draw
             .Straight(300)                                           // the first crest
             .Bend(55f, 80f).Straight(240)                            // (1510) the convoy
             .Straight(420).Bend(-60f, 70f).Straight(120).Bend(60f, 70f)
             .Straight(380).Bend(30f, 150f).Straight(160).Bend(-30f, 150f)
             .Straight(StationS - 2896f + Leg)                         // past the station to the hairpin
             .Bend(-180f, 40f)                                        // the hairpin, round to the south
             .Straight(Leg + 18f + LevelDef.RunOut);               // back east past the station, into frame 6
            b.ElevationAt(0, 0f).ElevationAt(280, 1f).ElevationAt(700, 2f).ElevationAt(900, -2f).ElevationAt(1000, 0f)
             .ElevationAt(1120, 6f).ElevationAt(1170, -1f).ElevationAt(1300, 0f).ElevationAt(1700, 3f).ElevationAt(1950, -1f)
             .ElevationAt(2200, 2f).ElevationAt(2400, 5f).ElevationAt(2445, -1f).ElevationAt(2600, 0f).ElevationAt(2950, 0f)
             .ElevationAt(End + LevelDef.RunOut, 0f);
            var main = b.Build();
            main.HalfWidth = 4.4f;
            main.Shoulder = 2.6f;
            main.BoundsHalfWidth = 19f;       // room by the station to circle the pumps
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 55, ScenicHillHeight = 6f, OffroadBumpiness = 0.14f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 5,
                GridAngleDeg = 0f,
                Relief = 3f,
                FarmChance = 0.25f,
                TreeLines = 0.06f,
                WindFarm = false,
                ButteHeight = 34f,
                Breaks = true,     // frame 6's low eroded hills on the horizon, not the caprock's mesas (page 6)
                OpenSide = 1,      // the camera's side: the right
            };

            var k = new LevelKit(def, 5505);
            // Everything to look at stands left of the road (d below 0), across it from the camera.

            // ---------------- the flat (0 - 1510)
            // Shamrock's west end, behind the car as the page opens: a garage, a row of brick and buff storefronts and a
            // motel set back behind their paved lots, the water tower over them, not open fields (owner, 14 Dec 2026: "the
            // starting point background isn't realistic"). The side camera's long lens at the start sees about 25 m of
            // the far side, so they stand 20 to 35 m back, low enough to leave the sky over them; the pasture fence starts
            // past town.
            k.Poles(20, 3100, 52f, -12f);
            k.Fences(175, 3100, -13.5f, 0.45f);
            k.Prop("garage", 2, -24f, 90f, false);
            k.Prop("store_low", 20, -32f, 90f, false);
            k.Prop("store_brick", 36, -34f, 90f, false);
            k.Prop("store_buff", 46, -34f, 90f, false);
            k.Prop("store_corner", 62, -36f, 90f, false);
            k.Prop("store_low", 82, -30f, 90f, false);
            k.Prop("store_buff", 110, -32f, 90f, false);
            k.Prop("motel_sign", 122, -12f, 90f, false);
            k.Prop("motel_block", 142, -28f, 90f, false);
            k.Prop("water_tower", 160, -62f, 0f);
            def.Farmyards.Add(new FarmyardDef { Path = 0, S = 30f, D = -24f, Radius = 44f, Lawn = false });
            def.Farmyards.Add(new FarmyardDef { Path = 0, S = 120f, D = -22f, Radius = 40f, Lawn = false });
            k.Prop("route66_shield", 240, -6.8f);
            for (int i = 0; i < 5; i++) k.Prop("pumpjack", 620 + i * 160f, -34f - (i % 2) * 24f, 90f, false);
            k.Trees(850, 1050, -16f, -40f, 5, true);
            // The billboard past the oil field's last pumpjack (1,260 m): at 1,250 m the pumpjack's beam stood against its
            // legs in the chase camera's view, one dark tangle against the sunset (preview, 15 Dec 2026).
            k.Prop("billboard", 1350, -16f, 12f);
            k.Horde(ZombieType.Shambler, 260, 2f, 8, 3.5f);
            k.Horde(ZombieType.Shambler, 470, 2f, 10, 3.5f);
            k.Horde(ZombieType.Shambler, 760, 2f, 9, 3.5f);
            k.Horde(ZombieType.Runner, 980, -22f, 2, 4f, false);
            k.Horde(ZombieType.Shambler, 1240, 2f, 10, 3.5f);
            k.Pickup(PickupKind.Scrap, 1080, 1.8f, 10f);
            k.Checkpoint(1510, "McLean");

            // ---------------- the convoy (1510 - 3000): the Dust Kings ride out of the dusk
            k.Prop("barn", 2050, -70f, 0f);
            k.Prop("windmill", 2090, -38f, 50f);
            // McLean on the skyline as the convoy rides out: its grain elevator, bins and water tower half a kilometre
            // across the wheat, standing a fifth of the side camera's frame against the afterglow; and past the farm, a
            // windmill and a cedar shelterbelt, the panhandle's windbreak. The far side was an empty dark band from the
            // fence to the hills for most of the convoy (preview, 16 Dec 2026; owner, 14 Dec 2026: "Game should be an
            // artful escape"). Placed by hand, not from the kit's draws, which set the layout the robot is tuned to.
            k.Prop("grain_elevator", 1640, -430f, 0f, false);
            foreach (float bs in new[] { 1602f, 1614f, 1626f }) k.Prop("grain_bin", bs, -404f, 0f, false);
            k.Prop("water_tower", 1566, -478f, 0f, false);
            foreach (var (ts, td) in new[] { (1540f, -440f), (1552f, -452f), (1676f, -412f), (1690f, -446f) })
                k.Prop("tree_cottonwood", ts, td, ts * 7f, false, 1.1f);
            k.Prop("windmill", 2770, -52f, 35f, false);
            for (int i = 0; i < 40; i++)
                k.Prop("tree_cedar", 2660 + i * 8f + (i * 37 % 7 - 3) * 0.7f, -310f + (i * 53 % 5 - 2) * 2f, i * 61f, false, 0.8f + (i * 29 % 9) * 0.05f);
            k.Wave(1560, false, 60f, GangRole.Bike, GangRole.Bike).Announce = "Bikes. Behind us.";
            k.Wave(1950, false, 50f, GangRole.Bike, GangRole.Raider);
            k.Wave(2300, true, 90f, GangRole.Raider).Announce = "Buggy ahead!";
            k.Wave(2650, false, 60f, GangRole.Bike, GangRole.Bike, GangRole.Bike);
            k.Horde(ZombieType.Shambler, 1700, 2f, 8, 3.5f);
            k.Horde(ZombieType.Shambler, 2560, 2f, 9, 3.5f);
            k.Pickup(PickupKind.Fuel, 1900, 2.4f, 15f);
            k.Pickup(PickupKind.Scrap, 2400, 2f, 15f);

            // ---------------- the station (3000 - 3800): frame 6's shut filling station, a fuel stop under siege
            // The station faces this road across its forecourt, its own canopy and pumps at its east end; a pump island
            // stands out front, and the car circles it. Its windmill out back, between the two roads.
            k.Building("gas_station", StationS, -24f);
            foreach (float a in new[] { -4f, 0f, 4f }) k.Prop("gas_pump", StationS + a, -9f, 90f, false);
            k.Prop("windmill", StationS - 38f, -40f, 20f);
            k.Prop("wreck_vintage", StationS + 22f, -20f, -70f);
            k.Prop("tire_pile", StationS - 20f, -22f, 0f);
            def.Farmyards.Add(new FarmyardDef { Path = 0, S = StationS, D = -16f, Radius = 26f, Lawn = false });   // the forecourt
            def.Donut = new DonutDef { S = StationS, D = -9f, Radius = 8f, FillPerSecond = 0.1f, Reach = 24f };
            k.Wave(StationS - 40f, false, 45f, GangRole.Bike, GangRole.Bike, GangRole.Bike, GangRole.Bike).Announce = "They're waiting for us at the pumps!";
            k.Horde(ZombieType.Shambler, StationS + 12f, -14f, 6, 5f, false);
            // A camera over the forecourt for the circling: fixed, high, the station behind the car (22 m at the car keeps
            // the forecourt in, as the Unity check of 12 Dec 2026 saw it).
            def.Shots.Add(new ShotDef { MainS = StationS - 30f, Kind = ShotKind.Trackside, Seconds = 9f, AtS = StationS, AtD = 8f, Height = 20f, Fov = 55f, Frame = 22f });
            k.Checkpoint(StationS - 100f, "The station");

            // ---------------- the Dust Kings' barricade (3690 - 3750), on the way out to the grader
            // Where a farm's barn stood in the road until 14 Dec 2026 (owner: "there is house in the middle of the road.
            // Replace it more realistic items to smash through"): what an oil-field gang drags across a highway. Drums off
            // the pumpjacks, a length of pasture fence, a junk barricade, tyres heaped on the shoulders. Each goes at a
            // car's speed, under LevelSim's 10,000 kg m/s, so the side-on wheel drives into them, not round them.
            PropPlacement Smash(string model, float s, float d, float yaw, ObstacleKind kind, float momentum)
            {
                var p = k.Prop(model, s, d, yaw);
                p.Kind = kind;
                p.Breakable = true;
                p.BreakMomentum = momentum;
                return p;
            }
            float[] drumD = { -3.7f, -2.5f, -1.2f, 0.3f, 1.6f, 2.9f, 3.9f };
            for (int i = 0; i < drumD.Length; i++)
                Smash("oil_drum", 3696f + (i % 3) * 4.5f, drumD[i], i * 47f, ObstacleKind.Barrel, 1200f);
            foreach (float d in new[] { -2.1f, 2.1f }) Smash("fence_segment", 3722f, d, 0f, ObstacleKind.Barrier, 2500f);
            Smash("roadblock_junk", 3745f, 0f, 0f, ObstacleKind.Roadblock, 8000f);
            foreach (float d in new[] { -5.8f, 5.8f }) k.Prop("tire_pile", 3745f, d, 0f).Pushable = true;

            // ---------------- the grader (3800 - 4600), round the hairpin and back
            def.Boss = new BossDef
            {
                VehicleId = VehicleCatalog.KingsGrader,
                TriggerMainS = 3800f,
                Name = "The Grader",
                Intro = "Dust Kings road grader",
                Whips = 3,
                FallWord = "KRANG!",
            };
            k.Prompt(3830, "Its back wheels. {HANDBRAKE} beside it and the tail swings into them.", 5f);

            // ---------------- back east, into frame 6 (4300 - End)
            k.Horde(ZombieType.Shambler, 4420, 2f, 8, 3.5f);
            // Coming back east, the side camera looks north over the way out (84 m off) to an empty plain. A prairie church
            // stands there now with its cedars, a draw of cottonwoods and dead trees runs across the pasture, and round
            // bales lie in a cut field before a homestead. All of it stays short of 5,000 m, so frame 6's panel keeps its
            // station and farm alone (preview, 16 Dec 2026; owner, 14 Dec 2026: "Game should be an artful escape").
            k.Prop("church", 4470, -300f, 180f, false);
            foreach (var (cs, cd) in new[] { (4452f, -292f), (4490f, -306f), (4494f, -284f), (4448f, -318f) })
                k.Prop("tree_cedar", cs, cd, cs * 3f, false, 0.9f);
            for (int i = 0; i < 14; i++)
            {
                float ds = 4270 + i * 17f + (i * 41 % 9) * 1.5f, dd = -180f - 26f * System.MathF.Sin(i * 0.7f);
                k.Prop(i % 4 == 2 ? "tree_dead" : "tree_cottonwood", ds, dd, i * 77f, false, 0.85f + (i * 31 % 7) * 0.06f);
            }
            for (int i = 0; i < 9; i++)
                k.Prop("hay_bale", 4620 + i * 23f + (i * 13 % 5) * 3f, -128f - (i * 7 % 4) * 9f, i * 53f, false);
            k.Prop("farmhouse", 4748, -262f, 180f, false);
            foreach (var (hs, hd, hm) in new[] { (4726f, -270f, "tree_dead"), (4770f, -250f, "tree_dead"), (4792f, -276f, "tree_cottonwood") })
                k.Prop(hm, hs, hd, hs * 5f, false);

            // ---------------- the end: frame 6
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame6",
                Caption = "Shamrock, Texas. Saturday, 19:20",
                Side = 1,
                // Frame 6's camera: low (its horizon below the car's roof), the car right of the middle, the station
                // behind it and the windmill ahead. 24 m off with a 44-degree lens, so the station 56 m back of the road
                // stands 1.2 times the car's height, as frame 6's does, and the breaks on the horizon rise with it; 14 m
                // off with a 70-degree lens, the car the same size, they were two thirds as big (review of 14 Dec 2026:
                // "the station is small and the horizon flat").
                Distance = 24f,
                Height = 1.4f,
                HFov = 44f,
                CarX = 0.6f,
                CarLow = 0.2f,
                StartX = 0.4f,
                Who = Speaker.June,
            };

            k.Prompt(20, "Side-on: the car steers itself. {HANDBRAKE} beside a rider and the tail swings into it. {BOOST} rams what's ahead.", 6f);
            k.Prompt(StationS - 60f, "Hold {HANDBRAKE} by the pumps: circle them while June fills the tank. Let go to break out.", 6f);

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l5_intro")
                .Say(Speaker.June, "The sun's gone.")
                .Say(Speaker.Cal, "Ten minutes ago. We're driving on what's left of it.");
            k.On(TriggerKind.LevelStart, "l5_intro");

            k.Talk("l5_kessler")
                .Say(Speaker.Kessler, "Cal. Panhandle's crawling with them. Dust Kings. They ride at dusk.")
                .Say(Speaker.Cal, "It's dusk.")
                .Say(Speaker.June, "They have flags. Who has flags?");
            k.At(1400, "l5_kessler");

            k.Talk("l5_station")
                .Say(Speaker.June, "I've got the nozzle! Keep going round!")
                .Say(Speaker.Cal, "Don't let go of it.");
            k.At(StationS - 8f, "l5_station");

            k.Talk("l5_grader")
                .Say(Speaker.June, "That's a road grader.")
                .Say(Speaker.Cal, "That's a wall with an engine.");
            k.On(TriggerKind.BossEntrance, "l5_grader");

            k.Talk("l5_down")
                .Say(Speaker.June, "You knocked over a road.")
                .Say(Speaker.Cal, "It started it.");
            k.On(TriggerKind.BossDefeated, "l5_down");

            // The Photograph (docs/NINE_LEVELS.md): in the car, after.
            k.Talk("l5_end")
                .Say(Speaker.June, "What's that? On the visor.")
                .Say(Speaker.Cal, "A photo.")
                .Say(Speaker.June, "Who is she?")
                .Say(Speaker.Cal, "My daughter. Lily. She'd be about your age.")
                .Say(Speaker.June, "...She has your frown.");
            k.On(TriggerKind.LevelEnd, "l5_end");
        }
    }
}
