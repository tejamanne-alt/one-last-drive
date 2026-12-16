using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 2, "Silence": Pontiac, Illinois, Saturday 06:45, the first sunrise of the trip (docs/NINE_LEVELS.md; owner,
    /// 30 Nov 2026: "get the best"). Filmed side-on, as the colour script's Illinois frame: the camera alongside on the
    /// right of the road, the wheel steered for the player (SideSteer), DRIFT the one real verb.
    /// <list type="bullet">
    /// <item>The bent rule, silence (SilenceRule): June hasn't said a word in twelve hours. No talk, no radio, no music,
    /// the HUD cut to the fuel needle. Clean drifts make her look up from her sketchbook; three in a row and she draws
    /// in the corner of the screen; a crash and she looks away.</item>
    /// <item>The car park (0 - 300): Cal slept in the diner's lot, and the dead found it in the night. The road swings
    /// through the lot round the pump island (drift it to clear them), past the working pump. The tank starts nearly
    /// dry, so stop and fill it. A drone shot over the fight.</item>
    /// <item>The corn road (740 - 1990): gentle bends to drift, a crest to fly.</item>
    /// <item>The switchbacks (1990 - 2360): three hairpins down the bluff to the Vermilion River, the third hanging over
    /// the water, held three seconds for the Ink tick; a crane shot into the first, a trackside camera inside the third
    /// looking across the car to the water. Then the climb out, and back west on the far side of the corn.</item>
    /// <item>The Panel Run (3898 - 4348): back past the diner from the far side, side-on as in frame 2: the car in front of
    /// the gold corn, the diner and its water tower behind it, the poles along the far side. At the panel June speaks,
    /// to insult Cal's driving (with a grin, if the page earned Ink).</item>
    /// </list>
    /// The road is one loop (east out of the diner's lot, down to the river, back west): the return leg passes 62 m north
    /// of the diner, so frame 2 sees it across the corn. Nothing tall stands on the camera's side.
    /// </summary>
    public static class Level02Pontiac
    {
        // The diner, on the first leg's left (north), where the page starts; the return leg passes 62 m beyond it. The
        // road ends 37 m west of it, where the panel's camera has it 0.13 across the frame and its water tower 0.29, as
        // frame 2 does, with the car at 0.45. (In the Unity check of 30 Nov 2026 the diner stood 270 m from its own pumps
        // and lot, and the page started on an empty road: Cal slept in this lot.)
        public const float DinerS = 60f, DinerD = -55f;
        public const float End = 4348f;
        public const float PanelStart = 3898f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 2,
                Title = "Silence",
                Location = "Pontiac, Illinois",
                StateName = "Illinois",
                Chapter = "Act I: Leaving",
                PaletteKey = "illinois",
                Type = LevelType.Battle,
                Time = TimeOfDay.Dawn,
                View = ViewStyle.Side,
                Seed = 202,
                Music = "none",
                Silent = true,
                MaxStartFuel = 18f,          // the tank's near dry after the night's drive: fill it at the diner
                EndMainS = End,
                InkSeconds = 3f,             // the third hairpin over the river, held three seconds
                IntroCaption = "Pontiac, Illinois. Saturday, 06:45.",
                JuneFrontSeat = false,
            };

            // ---------------- the road: one loop (docs/NINE_LEVELS.md page 2)
            var b = new RoadBuilder("route66_pontiac", Vector2.Zero, 90f, 0f);
            b.Straight(150)                                            // out of the diner's lot
             .Bend(-40f, 26f).Bend(80f, 24f).Bend(-40f, 26f)            // round the pump island and back
             .Straight(520)                                            // past the pump, the diner and its tower
             .Bend(25f, 220f).Straight(260)                            // the corn road
             .Bend(-35f, 170f).Straight(420)                           // the crest
             .Bend(15f, 260f).Straight(300)
             .Bend(-150f, 30f).Straight(70)                            // the switchbacks down to the river
             .Bend(150f, 28f).Straight(70)
             .Bend(-170f, 26f)                                         // the third, over the Vermilion
             .Straight(160).Bend(-15f, 200f).Straight(300)             // the climb out of the valley
             .Bend(-18f, 160f).Straight(40).Bend(18f, 160f)
             .Straight(End + LevelDef.RunOut - 3010f);                // back west past the diner, into frame 2
            b.ElevationAt(0, 0f).ElevationAt(700, 0.5f).ElevationAt(1100, 2f).ElevationAt(1330, 7.5f).ElevationAt(1375, 1.5f)
             .ElevationAt(1700, 2f).ElevationAt(1990, 1.5f)
             .ElevationAt(2066, -2f).ElevationAt(2136, -4f).ElevationAt(2210, -7f).ElevationAt(2280, -9f).ElevationAt(2357, -10.5f)
             .ElevationAt(2520, -6f).ElevationAt(2870, -1f).ElevationAt(3010, 0f).ElevationAt(3400, 0.5f).ElevationAt(End + LevelDef.RunOut, 0f);
            var main = b.Build();
            main.HalfWidth = 4.4f;
            main.Shoulder = 2.4f;
            main.BoundsHalfWidth = 16f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 22, ScenicHillHeight = 6f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.Cornbelt,
                Seed = 2,
                GridAngleDeg = 0f,
                Relief = 2.5f,
                FarmChance = 0.45f,
                TreeLines = 0.3f,
                OpenSide = 1,      // the camera's side: the right, as in L2's Illinois frame
            };
            // The Vermilion, north to south past the outside of the third hairpin, its water 4 m under the road there and
            // its edge 16 m from the road's middle, so the hairpin hangs over it (RiverDef: the land carved to it,
            // WaterView). (Brought in from 22 m and 2.5 m down after the Unity check of 30 Nov 2026: from the road it
            // never showed.)
            var river = new RiverDef { Width = 24f, Level = -14f, Depth = 2.5f, Banks = 12f };
            for (float z = -500f; z <= 700f; z += 50f) river.Points.Add(new Vector2(2047f + 6f * MathX.Sin(z / 90f), z));
            def.Land.Rivers.Add(river);

            var k = new LevelKit(def, 2202);
            // Everything to look at stands left of the road (d below 0), across it from the camera.

            // ---------------- the diner's car park (0 - 300)
            // The lot: cinder and gravel from the diner's back door to the pumps, both sides of the road where it swings
            // round the pump island (the S reaches 11 m north of the straight line).
            void Lot(float ls, float ld, float r) => def.Farmyards.Add(new FarmyardDef { Path = 0, S = ls, D = ld, Radius = r, Lawn = false });
            Lot(15f, -18f, 36f); Lot(70f, -30f, 36f); Lot(140f, -12f, 34f); Lot(205f, -6f, 34f); Lot(265f, -12f, 30f);
            // The diner faces the far road (the return leg, frame 2), its back to this lot; its water tower behind it to the
            // west, and its pole sign at the lot's edge facing this road.
            k.Prop("diner_brick", DinerS, DinerD, -90f);   // frame 2's streamliner, its winged sign on the roof (2 Dec 2026)
            k.Prop("water_tower", DinerS - 12f, -40f, 0f);
            k.Prop("diner_sign", 32f, -10f, 90f);
            // The pump island the road swings round, and the working pump just past it.
            k.Prop("gas_pump", 185f, 9f, 90f);
            k.Prop("gas_pump", 193f, 9.5f, 90f);
            k.Prop("gas_pump", 245f, -7.2f, 90f);
            k.Prop("gas_pump", 253f, -7.2f, 90f);
            def.Overlooks.Add(new Overlook { Id = "diner_pump", S = 249f, D = -3.5f, Radius = 9f, Pump = true, Name = "Fuel pump" });
            k.Prop("wreck_vintage", 285f, -24f, -70f);
            k.Prop("wreck_compact", 115f, -36f, 20f);
            k.Prop("tire_pile", 210f, -30f, 0f);
            // The dead that found the diner in the night: a crowd at its back door, more round the pump island and the
            // working pump. (Spread over the lot, the second Unity check of 30 Nov 2026 never saw more than ten at once.)
            k.Horde(ZombieType.Shambler, 62f, -36f, 12, 3.5f, false);   // (clear of the water tower's legs; bunched at the back door, Unity check of 30 Nov 2026)
            k.Horde(ZombieType.Shambler, 170f, -14f, 10, 6f, false);
            k.Horde(ZombieType.Shambler, 215f, 2f, 7, 5f);
            k.Horde(ZombieType.Shambler, 262f, -15f, 9, 6f, false);
            k.Horde(ZombieType.Runner, 300f, -26f, 2, 4f, false);
            k.Horde(ZombieType.Shambler, 470f, 1f, 6, 5f);
            def.Shots.Add(new ShotDef { MainS = 150f, Kind = ShotKind.Drone, Seconds = 4f });

            // ---------------- the corn road and the switchbacks (740 - 2360)
            k.Poles(20, 1990, 46f, -11f);
            k.Crop("corn_patch", 500, 1950, -15f, -40f, 6f, 0.9f);
            k.Fences(520, 1980, -13.2f, 0.4f);
            var farm = k.Farmstead(1150, -1);
            k.Prop("hay_bale", farm.S + 12f, farm.D - 4f, 30f, false);
            k.Prop("grain_elevator", 1560, -70f, 0f);
            k.Prop("stave_silo", 1600, -52f, 0f, false);
            // What the elevator and silo work for. Coming back west the side camera sees their backs from 160 m: a lone
            // elevator and a lone silo on bare pasture (preview, 16 Dec 2026; owner, 14 Dec 2026: "Don't miss the details
            // of each asset"). The elevator gets its steel bins, scale house, yard light and gravel yard; the silo its
            // dairy barn, end to end with it. Behind the corn from the way out, so its view keeps what it had.
            foreach (float bs in new[] { 1540f, 1551f, 1562f }) k.Prop("grain_bin", bs, -88f, bs, false, 1.1f);
            k.Prop("machine_shed", 1590, -80f, 90f, false);
            k.Prop("yard_light", 1576, -78f, 0f, false);
            Lot(1565f, -80f, 24f);
            k.Prop("barn", 1614, -62f, 0f, false);
            k.Prop("billboard", 900, -16f, 15f);
            // (No trees on the bluff: in the Unity check of 30 Nov 2026 they stood between the hairpins and the river. The
            // river's own cottonwoods line its far bank, SceneryPlan.RiverTrees.)
            k.Horde(ZombieType.Shambler, 1250, -40f, 4, 7f, false);
            k.Horde(ZombieType.Shambler, 2140, 1.5f, 4, 4f);
            k.Pickup(PickupKind.Scrap, 1020, 1.8f, 10f);
            k.Checkpoint(1990, "The bluff");
            // The script's trackside shots: a crane into the first hairpin, and a camera standing inside the third,
            // 12 m in from its apex and 4 m up, turning with the car as it goes round with the river behind it. (The crane
            // starts past the corn, which ends at 1950: from 1975 it rose through the verge grass with the corn's cut
            // ends behind the car, Unity check of 30 Nov 2026.)
            def.Shots.Add(new ShotDef { MainS = 1992f, Kind = ShotKind.Crane, Seconds = 3.5f });
            // Closer, higher and tighter, looking down past the car to the water (it read as a road beside a river from
            // 14 m off and 4 m up behind the verge grass, Unity check of 30 Nov 2026; 11 m keeps the water beyond the car).
            // 22 m at the car as it drives away keeps the water in (Unity check of 12 Dec 2026).
            def.Shots.Add(new ShotDef { MainS = 2272f, Kind = ShotKind.Trackside, Seconds = 5f, AtS = 2318f, AtD = -11f, Height = 6f, Fov = 35f, Frame = 22f });

            // ---------------- back west, into frame 2 (2360 - 4348)
            k.Trees(2400, 2900, -14f, -45f, 12);
            k.Poles(2900, 4388, 46f, -11f);
            // The gold corn between the road and the diner, a little lower than the corn road's (2.3 m), so from the panel's
            // camera the diner's upper half and windows stand over it as frame 2's do (at full height only its roof
            // showed; second Unity check, 30 Nov 2026).
            k.Crop("corn_patch", 3000, 4388, -9f, -48f, 5.3f, 0.95f, 0.8f);   // low enough for the diner's upper half and sign over it
            k.Pickup(PickupKind.Fuel, 3100, 1.8f, 10f);
            k.Checkpoint(3400, "Pontiac");

            // ---------------- the end: frame 2
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame2",
                Caption = "Pontiac, Illinois. Saturday, 06:45",
                Side = 1,
                // Frame 2's camera: just over the corn's height, so the corn's top runs near the middle of the frame (0.45
                // up) with the diner's upper half and the water tower over it, and frame 2's height of view (35 degrees,
                // the car a sixth of the frame tall). A phone is wider than the painting: it shows more at the sides.
                // (At 2 m with a 50-degree lens, the Unity check of 30 Nov 2026 found the corn's top and the horizon at
                // 0.55 to 0.59, the car a quarter of the frame tall; lower, the corn hides the diner. At 2.4 m the
                // corn's top was at 0.48 and only the diner's roof cleared it.)
                Distance = 13f,
                Height = 2.6f,
                HFov = 68f,
                CarX = 0.45f,
                CarLow = 0.18f,
                StartX = 0.3f,
                Who = Speaker.June,
                // First Words, after twelve hours.
                Say = "You drive like a grandma.",
                SayInk = "You drive like a grandma. A fast one.",
            };

            k.ClearBends();
            return def;
        }
    }
}
