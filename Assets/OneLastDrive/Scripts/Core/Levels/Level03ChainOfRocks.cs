using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 3, "The road eats itself": the Chain of Rocks Bridge over the Mississippi, Saturday 10:00, rain
    /// (docs/NINE_LEVELS.md; owner, 30 Nov 2026: "get the best"). The chase camera on the floodplain, side-on through the
    /// truss on the bridge; the Stallion. Calm, then chaos.
    /// <list type="bullet">
    /// <item>The bent rule, the bridge falls behind you (LevelDef.Collapse): through the Rust Saints' toll, the horde
    /// follows onto the old deck and it falls in, span by span, behind the car. Speed is life; the rain makes the deck
    /// slick (LevelDef.Wet); the bend in the middle is a drift whether you like it or not.</item>
    /// <item>The floodplain (0 - 1600): calm. Rain on a wet road; June drawing.</item>
    /// <item>The toll (1600 - 2400): the Rust Saints' barricade of buses across the road. Ram through the weak one; their
    /// bikes chase onto the bridge.</item>
    /// <item>The bridge (2400 - 4000): through the truss, the collapse behind; the 22-degree bend over the river.</item>
    /// <item>The Panel Run (4000 - 4500): the last span, side-on through the girders as in frame 3, the span behind
    /// dropping away just behind the rear wheels.</item>
    /// </list>
    /// </summary>
    public static class Level03ChainOfRocks
    {
        public const float End = 4500f;
        public const float PanelStart = 4000f;
        public const float BridgeS0 = 2400f, BendS = 3250f;
        // The bridge's far end, at the water's edge (the river's 1,400 m round 3,820): the road runs on off it, down onto
        // the bench and left along it under the bluffs (LevelDef.RunOut), where until 15 Dec 2026 it stopped in the air
        // at End + 40. Straight on, it cut a notch through the bluffs. The bend 40 m past the bridge: the land under a
        // bridge takes its ground unblended, and where the bend began at its end the inside of the bend stood in a step.
        public const float BridgeS1 = End + 50f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 3,
                Title = "The road eats itself",
                Location = "Chain of Rocks Bridge, Missouri",
                StateName = "Missouri",
                Chapter = "Act I: Leaving",
                PaletteKey = "rain",
                Type = LevelType.Battle,
                Time = TimeOfDay.Morning,
                Seed = 303,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Stallion,
                MinStartFuel = 60f,
                EndMainS = End,
                IntroCaption = "Chain of Rocks Bridge. Saturday, 10:00.",
                JuneFrontSeat = false,
                Wet = true,
            };

            // ---------------- the road: the floodplain, the toll, the bridge with its bend
            var b = new RoadBuilder("chain_of_rocks", Vector2.Zero, 270f, 0f);
            b.Straight(300).Bend(-40f, 55f).Straight(150).Bend(75f, 50f).Straight(200).Bend(-35f, 60f).Straight(809.52f)   // (1600) three wet corners
             .Straight(800)                                                       // (2400) the toll, the approach
             .Straight(BendS - 14f - 2400f).Bend(22f, 70f)                         // the bridge, its bend over the river
             .Straight(BridgeS1 + 40f - (BendS - 14f + 26.88f))
             .Bend(-90f, 30f).Straight(End + LevelDef.RunOut - BridgeS1 - 40f - 47.12f);   // off the bridge, left along the bench
            b.ElevationAt(0, 0f).ElevationAt(2250, 0f).ElevationAt(BridgeS0, 8f).ElevationAt(End, 8f).ElevationAt(BridgeS1, 5f)
             .ElevationAt(BridgeS1 + 40f, 2f).ElevationAt(BridgeS1 + 87f, 0f).ElevationAt(End + LevelDef.RunOut, 0f);
            var main = b.Build();
            main.HalfWidth = 4.4f;
            main.Shoulder = 1f;
            main.BoundsHalfWidth = 14f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 33, ScenicHillHeight = 3f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.Cornbelt,
                Seed = 3,
                GridAngleDeg = 0f,
                Relief = 1.5f,
                FarmChance = 0.2f,
                TreeLines = 0.6f,
            };
            // The Mississippi: the bridge runs out over the floodplain and crosses it from 3,100 m, the bend over the water,
            // to land on the far bank at its end, so the Panel Run (4,000 to the end) looks down the river with the far
            // bank's wooded bluffs along it (RiverDef.Bluffs), as frame 3 does. (Until 14 Dec 2026 it was 620 m wide round
            // 3,300 m, and the panel looked across fields: "Analyze each and every level and improve the levels".)
            // Its bluffs 60 m, as the Missouri shore's stand: at 70 their ravine sides stood at 0.86 m a metre, over the 0.8
            // that stands in walls near a road, once the road ran on along the bench under them (15 Dec 2026).
            var river = new RiverDef { Width = 1400f, Level = -3f, Depth = 5f, Banks = 30f, Bluffs = 60f, BluffSide = 1 };
            // Its bends swing the far bank away from the bridge's end on the camera's side, so the panel looks down open
            // water, the bank and its bluffs running off into the rain along its right.
            var c = main.Sample(3820f);
            for (float t = -2600f; t <= 2600f; t += 60f)
                river.Points.Add(new Vector2(c.Position.X, c.Position.Z) + c.Right * t - c.Tangent * (60f * MathX.Sin(t / 700f)));
            def.Land.Rivers.Add(river);

            var k = new LevelKit(def, 3303);

            // ---------------- the floodplain (0 - 1600): calm, wet
            k.Trees(0, 1600, -18f, -70f, 30);
            k.Trees(0, 1600, 18f, 70f, 30);
            k.Poles(20, 2300, 52f, -11f);
            k.Fences(100, 2200, -14f, 0.4f);
            var farm = k.Farmstead(700, 1);
            k.Prop("hay_bale", farm.S + 10f, farm.D + 4f, 30f, false);
            k.Horde(ZombieType.Shambler, 1200, -30f, 4, 8f, false);
            k.Pickup(PickupKind.Scrap, 900, 1.8f, 10f);
            k.Checkpoint(1500, "The floodplain");

            // ---------------- the toll (1600 - 2400): the Rust Saints' barricade of buses
            foreach (float d in new[] { -6.5f, -3.2f, 3.2f, 6.5f })
            {
                var bus = k.Prop("wreck_van", 2000f, d, 90f);
                bus.Kind = ObstacleKind.Wreck;
            }
            var weak = k.Prop("roadblock_junk", 2000f, 0f, 0f);     // the weak one: ram it
            weak.Kind = ObstacleKind.Roadblock;
            weak.Breakable = true;
            weak.BreakMomentum = 52000f;
            weak.Tag = "roadblock";
            // The dead stand 80 to 100 m short of the long lens below, where its 4 degrees take them whole, round the car's
            // way in. At 1,960 m, 36 to 52 m from it, they stood in the frame as big heads and shoulders cut by its foot
            // (Unity lens133, 16 Dec 2026).
            k.Horde(ZombieType.Shambler, 1915, 0f, 8, 5f);
            k.Wave(2040, false, 70f, GangRole.Bike, GangRole.Bike).Announce = "They're coming onto the bridge!";
            k.Wave(2600, false, 60f, GangRole.Bike, GangRole.Raider);
            // The long lens from just behind the barricade, 3 m up over its tops, on the car coming through the dead. On
            // the road past it, it had to rise 15 m to see the car up to the buses and looked down on the road with no
            // sky in the frame (Unity check, 16 Dec 2026). It cuts away before the car is within 31 m (ShotCamera.Over).
            def.Shots.Add(new ShotDef { MainS = 1820f, Kind = ShotKind.LongLens, Seconds = 3.5f, AtS = 2004f, AtD = 1.5f, Height = 3f });
            k.Prompt(1900, "The weak one's in the middle. {BOOST} through it.", 4f);

            // ---------------- the bridge (2400 - End): a truss, falling in behind
            k.Bridge(BridgeS0, BridgeS1, true, "Chain of Rocks").Ground = -1f;
            def.Collapse = new CollapseDef { S0 = BridgeS0, S1 = BridgeS1, TriggerS = 2480f, Span = 40f, Speed = 21f, Lead = 70f };
            k.Horde(ZombieType.Shambler, 2700, 0f, 7, 4f);
            k.Horde(ZombieType.Runner, 3000, 0f, 3, 4f);
            k.Horde(ZombieType.Shambler, 3600, 0f, 8, 4f);
            k.Checkpoint(2380, "The bridge");

            // ---------------- the end: frame 3
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame3",
                Caption = "Chain of Rocks Bridge. Saturday, 10:00",
                Side = 1,
                // Frame 3's camera: on the deck inside the near truss, low, the car in the far lane with the far truss's
                // girders behind it, the river and the wooded far bank through them. (Frame 3 has no near girder before
                // the car. Standing outside the truss, the camera had them sweep across the lens: Unity, 15 Dec 2026.)
                // Its reach: 0.7 m inside the railing (BridgeFrame.Truss, at the road's edge, 5.4 m out).
                Distance = 6.6f,
                Reach = 4.7f,
                Height = 1.6f,
                HFov = 72f,
                CarX = 0.45f,
                CarLow = 0.22f,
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
            k.Talk("l3c_intro")
                .Say(Speaker.Cal, "Rain. Good. Keeps them inside.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "June draws the wipers.", Duration = 2.5f });
            k.On(TriggerKind.LevelStart, "l3c_intro");

            k.Talk("l3c_toll")
                .Say(Speaker.Cal, "A toll. On a bridge nobody's crossed since the fifties.")
                .Say(Speaker.June, "...Do we pay?")
                .Say(Speaker.Cal, "Hold on to something.");
            k.At(1700, "l3c_toll");

            k.Talk("l3c_falls")
                .Say(Speaker.June, "Cal. CAL. The bridge!")
                .Say(Speaker.Cal, "Don't look back. Look at the road.");
            k.At(2520, "l3c_falls");

            k.Talk("l3c_bend")
                .Say(Speaker.Cal, "Bend. Wet. Here we go.");
            k.At(BendS - 120f, "l3c_bend");

            k.Talk("l3c_end")
                .Say(Speaker.June, "You threw your car at a bridge.")
                .Say(Speaker.Cal, "It's still running.")
                .Say(Speaker.June, "...For me?")
                .Say(Speaker.Cal, "For the job.")
                .Line(new DialogueLine { Who = Speaker.Narrator, Text = "She doesn't believe him. She draws the bridge, falling.", Duration = 3.5f });
            k.On(TriggerKind.LevelEnd, "l3c_end");
        }
    }
}
