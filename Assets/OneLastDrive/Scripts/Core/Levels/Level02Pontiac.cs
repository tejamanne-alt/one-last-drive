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
    /// <item>The car park (0 - 740): the dead found the diner in the night. The road swings through the lot round the
    /// pump island (drift it to clear them), past the working pump. The tank starts nearly dry, so stop and fill it.
    /// A drone shot over the fight.</item>
    /// <item>The corn road (740 - 1990): gentle bends to drift, a crest to fly.</item>
    /// <item>The switchbacks (1990 - 2360): three hairpins down the bluff to the Vermilion River, the third hanging over
    /// the water, held three seconds for the Ink tick. Then the climb out, and back west on the far side of the corn.</item>
    /// <item>The Panel Run (3530 - 3980): back past the diner from the far side, side-on as in frame 2: the car in front of
    /// the gold corn, the diner and its water tower behind it, the poles along the far side. At the panel June speaks,
    /// to insult Cal's driving (with a grin, if the page earned Ink).</item>
    /// </list>
    /// The road is one loop (east out of Pontiac, down to the river, back west): the return leg passes 62 m north of the
    /// diner, so frame 2 sees it across the corn. Nothing tall stands on the camera's side.
    /// </summary>
    public static class Level02Pontiac
    {
        public const float End = 3980f;
        public const float PanelStart = 3530f;
        public const float DinerS = 420f, DinerD = -55f;   // on the first leg; the return leg passes 62 m beyond it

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
            b.Straight(150)                                            // into the diner's lot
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
             .Straight(1010);                                          // back west past the diner, into frame 2
            b.ElevationAt(0, 0f).ElevationAt(700, 0.5f).ElevationAt(1100, 2f).ElevationAt(1330, 7.5f).ElevationAt(1375, 1.5f)
             .ElevationAt(1700, 2f).ElevationAt(1990, 1.5f)
             .ElevationAt(2066, -2f).ElevationAt(2136, -4f).ElevationAt(2210, -7f).ElevationAt(2280, -9f).ElevationAt(2357, -10.5f)
             .ElevationAt(2520, -6f).ElevationAt(2870, -1f).ElevationAt(3010, 0f).ElevationAt(3400, 0.5f).ElevationAt(4020, 0f);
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
            // The Vermilion, north to south past the outside of the third hairpin, its water 2 m under the road there and
            // 22 m from the road's middle, so the hairpin hangs over it (RiverDef: the land carved to it, WaterView).
            var river = new RiverDef { Width = 24f, Level = -12.5f, Depth = 2.5f, Banks = 12f };
            for (float z = -500f; z <= 700f; z += 50f) river.Points.Add(new Vector2(2053f + 6f * MathX.Sin(z / 90f), z));
            def.Land.Rivers.Add(river);

            var k = new LevelKit(def, 2202);
            // Everything to look at stands left of the road (d below 0), across it from the camera.

            // ---------------- the diner's car park (0 - 740)
            // The lot: gravel between the road and the diner.
            def.Farmyards.Add(new FarmyardDef { Path = 0, S = 300f, D = -26f, Radius = 46f, Lawn = false });
            // The diner faces the far road (the return leg, frame 2), its back to this lot; its water tower beside it.
            k.Prop("diner", DinerS, DinerD, -90f);
            k.Prop("water_tower", DinerS - 2f, -12f, 0f);
            k.Prop("diner_sign", 330f, -8f, 90f);
            // The pump island the road swings round, and the working pump just past it.
            k.Prop("gas_pump", 185f, 9f, 90f);
            k.Prop("gas_pump", 193f, 9.5f, 90f);
            k.Prop("gas_pump", 245f, -7.2f, 90f);
            k.Prop("gas_pump", 253f, -7.2f, 90f);
            def.Overlooks.Add(new Overlook { Id = "diner_pump", S = 249f, D = -3.5f, Radius = 9f, Pump = true, Name = "Fuel pump" });
            k.Prop("wreck_vintage", 290f, -24f, -70f);
            k.Prop("wreck_compact", 360f, -34f, 20f);
            k.Prop("tire_pile", 210f, -30f, 0f);
            // The dead that found the diner in the night.
            k.Horde(ZombieType.Shambler, 165f, -16f, 9, 9f, false);
            k.Horde(ZombieType.Shambler, 215f, 2f, 7, 5f);
            k.Horde(ZombieType.Shambler, 300f, -20f, 9, 12f, false);
            k.Horde(ZombieType.Runner, 360f, -30f, 2, 4f, false);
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
            k.Prop("billboard", 900, -16f, 15f);
            k.Trees(1960, 2420, -14f, -40f, 16);   // cottonwoods on the bluff down to the river
            k.Horde(ZombieType.Shambler, 1250, -40f, 4, 7f, false);
            k.Horde(ZombieType.Shambler, 2140, 1.5f, 4, 4f);
            k.Pickup(PickupKind.Scrap, 1020, 1.8f, 10f);
            k.Checkpoint(1990, "The bluff");

            // ---------------- back west, into frame 2 (2360 - 3980)
            k.Trees(2400, 2900, -14f, -45f, 12);
            k.Poles(2900, 4020, 46f, -11f);
            k.Crop("corn_patch", 3000, 4020, -9f, -48f, 6f, 0.95f);   // the gold corn between the road and the diner
            k.Pickup(PickupKind.Fuel, 3100, 1.8f, 10f);
            k.Checkpoint(3200, "Pontiac");

            // ---------------- the end: frame 2
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame2",
                Caption = "Pontiac, Illinois. Saturday, 06:45",
                Side = 1,
                Distance = 12.5f,
                Height = 2.0f,
                HFov = 50f,
                CarX = 0.45f,
                CarLow = 0.16f,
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
