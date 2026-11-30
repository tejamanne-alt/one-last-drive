using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Level 3, Springfield, Illinois. Afternoon battle. First gang, the Rust Saints, try to take the
    /// car at a roadblock; boss is their tow-truck war-rig. Ends at the Mother Road Garage safe stop.
    ///
    /// Sections: cornfield outskirts (tutorial crowds), the dead truck stop detour, the Springfield
    /// barricade with a motel-lot bypass, and the war-rig chase to the garage.
    /// </summary>
    public static class Level03Springfield
    {
        public const float End = 5650f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 3,
                Title = "Springfield",
                Location = "Springfield, Illinois",
                StateName = "Illinois",
                Chapter = "Chapter 1: Illinois",
                PaletteKey = "illinois",
                Type = LevelType.Battle,
                Time = TimeOfDay.Afternoon,
                Seed = 303,
                Music = "battle",
                MinStartFuel = 50f,
                EndMainS = End,
                SafeStopName = "Mother Road Garage",
                IntroCaption = "Springfield, Illinois. Day two out of Chicago.",
                OutroCutscene = "l3_outro",
                JuneFrontSeat = false,
            };

            // ---------------- the road
            // Corners to drift and hills to climb, crest and fly off (owner, 30 Nov 2026: "The roads are very straight.
            // Instead have some steep corners, uphill, downhill, etc. The roads should be great for drifting."). Straight
            // where the level lays things square to the road: the two farms, the plank ramp, the truck stop's loop,
            // Springfield's strip and the motel-lot bypass, the farms in the chase, the garage.
            var b = new RoadBuilder("route66", Vector2.Zero, 0f, 0f);
            b.Straight(270)                                         // the start sign, the first farm
             .Bend(-75f, 85f).Straight(70).Bend(95f, 62f)           // a left sweep over the first rise, a tight right off it
             .Straight(340)                                         // the second farm, the plank ramp
             .Bend(-60f, 52f).Bend(60f, 52f).Straight(135)          // a quick S through the corn, a crest to fly
             .Straight(800)                                         // the truck stop's loop
             .Bend(-90f, 45f).Straight(90).Bend(110f, 38f).Straight(196)   // switchback up the hill into town
             .Straight(920)                                         // Springfield, the barricade, the motel lot
             .Bend(70f, 50f).Straight(339)                          // out of town; the war-rig comes through the billboard
             .Bend(-60f, 110f).Straight(150).Bend(80f, 80f).Straight(343)  // the chase: long fast bends
             .Bend(-100f, 70f).Straight(158).Bend(70f, 90f).Straight(240)
             .Bend(-45f, 120f).Straight(856);                       // the run in to the garage
            b.ElevationAt(150, 1f).ElevationAt(300, 8f).ElevationAt(420, 9f).ElevationAt(530, 2f).ElevationAt(640, 3f)
             .ElevationAt(900, 3f).ElevationAt(960, -1f).ElevationAt(1030, 5f).ElevationAt(1072, 0f).ElevationAt(1150, 1f)
             .ElevationAt(1300, 2f).ElevationAt(1900, 4f).ElevationAt(1960, 4f).ElevationAt(2120, 18f).ElevationAt(2190, 19f)
             .ElevationAt(2340, 8f).ElevationAt(3300, 8f).ElevationAt(3500, 7f).ElevationAt(3700, 6f).ElevationAt(3830, 16f)
             .ElevationAt(3960, 19f).ElevationAt(4080, 10f).ElevationAt(4250, 6f).ElevationAt(4420, 6f).ElevationAt(4545, 15f)
             .ElevationAt(4690, 15f).ElevationAt(4810, 6f).ElevationAt(4880, 12f).ElevationAt(4930, 4f).ElevationAt(5150, 4f)
             .ElevationAt(5400, 9f).ElevationAt(5580, 6f).ElevationAt(6000, 6f);
            var main = b.Build();
            main.HalfWidth = 4.6f;
            main.Shoulder = 2.5f;
            main.BoundsHalfWidth = 18f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 33, ScenicHillHeight = 10f };
            track.AddMain(main);
            def.Track = track;
            // Flat cornbelt on the survey's section lines, Route 66 crossing them on the slant, with Springfield's
            // blocks along Business 66.
            def.Land = new LandDef
            {
                Style = LandStyle.Cornbelt,
                Seed = 3,
                GridAngleDeg = 36f,
                Relief = 3.2f,
                FarmChance = 0.6f,
                TreeLines = 0.4f,
            };
            def.Land.Towns.Add(new TownZone { Name = "Springfield", S0 = 2380f, S1 = 3180f, Depth = 320f, Downtown = true });

            // Detour 1: the dead truck stop (right side, rejoins later). Fuel, scrap, a battery.
            track.AddDetour("truck_stop", "Dead Truck Stop", new[]
            {
                new Vector2(1250, 0), new Vector2(1300, 9), new Vector2(1380, 28), new Vector2(1500, 42),
                new Vector2(1620, 44), new Vector2(1740, 34), new Vector2(1840, 14), new Vector2(1900, 0),
            }, 3.6f, Surface.Asphalt);
            // Detour 2: the motel-lot bypass around the barricade (left side).
            track.AddDetour("motel_lot", "Motel Lot", new[]
            {
                new Vector2(2880, 0), new Vector2(2930, -12), new Vector2(3000, -25), new Vector2(3080, -27),
                new Vector2(3160, -22), new Vector2(3220, -10), new Vector2(3260, 0),
            }, 3.8f, Surface.Shoulder);

            var k = new LevelKit(def, 3303);
            k.Ramp(830f, -2.2f, 7f, 1.35f);   // a plank over a wreck in the left lane
            k.Ramp(2640f, 2.3f, 7f, 1.2f);

            // ---------------- section A: cornfield outskirts (0 - 1100)
            k.Poles(20, 2400, 46f, 9.8f);
            k.Poles(2400, 3500, 40f, -9.8f);
            k.Poles(3500, 5900, 44f, -15.5f);
            k.Fences(40, 1200, -12.5f, 0.3f);
            k.Fences(300, 1200, 12.5f, 0.35f);
            k.Field("corn_patch", 60, 1150, -16f, -46f, 10f, 0.7f);
            k.Field("corn_patch", 200, 1220, 16f, 40f, 10f, 0.6f);
            // Corn stands in walls by the road, as in the owner's key art (L1): planted thick between the patches.
            k.Crop("corn_patch", 60, 1150, -16f, -46f, 6f, 0.9f);
            k.Crop("corn_patch", 200, 1220, 16f, 40f, 6f, 0.9f);
            // The two farms by the road, laid out as real ones are (owner, 29 Nov 2026: "Even the farm houses are just
            // placed randomly"): the house facing the road behind its lawn, the drive to the barnyard, the barn, shed and
            // bins round it, the windbreak behind; the corn taken up off their ground. In the yards, what people left:
            // drums and tyres by the barn, an old car rusting. (All beyond the road's bounds: scenery only.)
            var farmA = k.Farmstead(200, -1);
            k.Prop("oil_drum", farmA.S + 6f, farmA.D - 3f, 10f);
            k.Prop("oil_drum", farmA.S + 7.5f, farmA.D - 3.6f, 40f);
            k.Prop("tire_pile", farmA.S - 8f, farmA.D + 2f, 0f);
            k.Prop("wreck_vintage", farmA.S + 14f, farmA.D + 7f, 35f);
            var farmB = k.Farmstead(740, 1);
            k.Prop("oil_drum", farmB.S - 5f, farmB.D + 2f, 0f);
            k.Prop("wreck_compact", farmB.S + 10f, farmB.D - 6f, 100f);
            k.Prop("water_tower", 830, 60f, 0f);
            k.Trees(0, 1100, -14f, -30f, 18);
            k.Trees(0, 1100, 14f, 30f, 14);
            k.Prop("billboard", 340, 13.5f, -15f);
            k.Prop("route66_shield", 70, 6.8f);
            k.Wrecks(360, 1100, 9, 0.4f, 0.5f);
            k.Prop("wreck_sedan", 600, -2.4f, 35f).Pushable = true;
            k.Junk(400, 1050, 10, 7f);
            k.Prop("wreck_sedan", 838.5f, -2.2f, 90f, false); // the wreck under the plank ramp (scenery)

            k.Horde(ZombieType.Shambler, 300, 0f, 7, 5f);
            k.Horde(ZombieType.Shambler, 390, 1.5f, 9, 6f);
            k.Horde(ZombieType.Shambler, 470, -1f, 11, 7f);
            k.Horde(ZombieType.Runner, 620, 18f, 2, 4f, false);
            k.Horde(ZombieType.Runner, 650, -20f, 2, 4f, false);
            k.Horde(ZombieType.Shambler, 760, 0f, 12, 8f);
            k.Horde(ZombieType.Shambler, 880, 2f, 10, 7f);
            k.Horde(ZombieType.Bloater, 975, -1.5f, 1, 1f);
            k.Horde(ZombieType.Shambler, 1040, 0f, 9, 7f);

            k.Pickup(PickupKind.Fuel, 450, 2.5f, 15f);
            k.Pickup(PickupKind.Scrap, 600, -5.6f, 10f);
            k.Pickup(PickupKind.Scrap, 980, 6.2f, 10f);
            k.Checkpoint(1100, "Cornfield Crossing");

            // ---------------- section B: the dead truck stop (1100 - 2400)
            k.Field("corn_patch", 1950, 2400, -16f, -40f, 10f, 0.6f);
            k.Crop("corn_patch", 1950, 2400, -16f, -40f, 6f, 0.9f);
            k.Trees(1100, 2400, -14f, -34f, 16);
            k.Trees(1900, 2400, 14f, 30f, 8);
            k.Fences(1250, 2400, -12.5f, 0.3f);
            k.Prop("billboard", 1200, 13f, -20f);
            k.Prop("route66_shield", 1230, 6.8f);
            k.Wrecks(1150, 2350, 9, 0.35f, 0.4f);
            k.Junk(1300, 2350, 8, 6f);

            // The truck stop itself, beside the detour loop (main-road coordinates).
            k.Building("gas_station", 1560, 58f);
            k.Prop("gas_pump", 1545, 49.5f, 90f);
            k.Prop("gas_pump", 1560, 49.5f, 90f);
            k.Prop("gas_pump", 1575, 49.5f, 90f);
            k.Building("diner", 1660, 60f);
            k.Prop("diner_sign", 1630, 50f, -90f);
            k.Prop("halvorsen_trailer", 1450, 54f, 70f);
            k.Prop("wreck_sedan", 1500, 47f, 120f).Pushable = true;
            var shove = k.Prop("wreck_sedan", 1612, 38.5f, 10f);
            shove.Pushable = true;  // shove this one into the bloater by the pumps
            k.Prop("tire_pile", 1590, 47f).Pushable = true;
            k.Prop("oil_drum", 1555, 46f).Pushable = true;
            k.Prop("oil_drum", 1556, 45f).Pushable = true;
            // Left in the lot when the stop emptied: a compact by the station, the van round the diner's side.
            k.Prop("wreck_compact", 1472, 62f, 80f);
            k.Prop("wreck_van", 1702, 70f, -95f);
            k.Prop("tire_pile", 1690, 72f, 0f);

            k.Horde(ZombieType.Shambler, 1420, 34f, 8, 7f, true, 0).OnRoad = false;
            k.Horde(ZombieType.Shambler, 1560, 45f, 10, 8f, false);
            k.Horde(ZombieType.Bloater, 1628, 41f, 1, 1f, false);
            k.Horde(ZombieType.Runner, 1700, 52f, 2, 5f, false);
            k.Horde(ZombieType.Shambler, 1780, 28f, 7, 6f, false);
            k.Pickup(PickupKind.Fuel, 1548, 46.5f, 25f);
            k.Pickup(PickupKind.Fuel, 1572, 46.5f, 25f);
            k.Pickup(PickupKind.Scrap, 1500, 42f, 15f);
            k.Pickup(PickupKind.Scrap, 1690, 40f, 15f);
            k.Pickup(PickupKind.Battery, 1650, 47f, 1f);
            k.Pickup(PickupKind.SpareTire, 1460, 40f, 1f);

            // A pickup truck in the lot: the first Salvage Check.
            def.Salvage.Add(new SalvageSpotDef { Id = "ts_ridgeback", VehicleId = VehicleCatalog.Ridgeback, S = 1520, D = 50f, YawDeg = 70f, Forced = SalvageCondition.NeedsFuel });

            // Main road through section B.
            k.Horde(ZombieType.Shambler, 1500, 0f, 10, 7f);
            k.Horde(ZombieType.Shambler, 1820, 1f, 12, 8f);
            k.Horde(ZombieType.Runner, 2050, -22f, 3, 5f, false);
            k.Horde(ZombieType.Shambler, 2200, 0f, 10, 8f);
            k.Pickup(PickupKind.Fuel, 1450, -5.5f, 15f);
            k.Pickup(PickupKind.Scrap, 2000, 5.8f, 10f);

            k.Wave(1650, false, 75f, GangRole.Bike, GangRole.Bike, GangRole.Bike);
            k.Wave(2150, false, 80f, GangRole.Raider, GangRole.Bike, GangRole.Bike);
            k.Checkpoint(2400, "Springfield City Limits");

            // ---------------- section C: Springfield barricade (2400 - 3500)
            for (float s = 2450; s < 3450; s += 34f) k.Prop("street_light", s, 7.8f, 0f);
            k.Building("motel_block", 2560, 32f);
            k.Prop("motel_sign", 2520, 12.5f, -90f);
            k.Building("diner", 2700, -30f);
            k.Prop("diner_sign", 2672, -12.5f, 90f);
            k.Prop("grain_elevator", 2850, 70f, 0f);
            k.Building("garage", 2780, 30f);
            k.Prop("billboard", 2480, -14f, 15f);
            k.Wrecks(2420, 2860, 10, 0.4f, 0.4f);
            k.Junk(2420, 2860, 8, 6f);
            k.Prop("wreck_sedan", 2648.5f, 2.3f, 90f, false);
            // The rest of the strip: a filling station across from the motel, the town's water tower behind it,
            // cars still parked nose-in at the motel and the diner, one waiting at the garage, its drums and tyres.
            k.Building("gas_station", 2600, -32f);
            k.Prop("water_tower", 2470, 52f, 0f);
            k.Prop("wreck_taxi", 2546, 21f, 92f);
            k.Prop("wreck_compact", 2578, 20.5f, 86f);
            k.Prop("wreck_vintage", 2722, -21f, -88f);
            k.Prop("wreck_van", 2780, 21f, 90f);
            k.Prop("oil_drum", 2770, 23.5f, 0f);
            k.Prop("oil_drum", 2771.2f, 24.4f, 30f);
            k.Prop("tire_pile", 2800, 24f, 0f);

            // The barricade: junk wall across the road, barrier wings on both sides, a gap at the motel lot.
            var block = k.Prop("roadblock_junk", 3050, 0f, 0f);
            block.Kind = ObstacleKind.Roadblock;
            block.Breakable = true;
            block.BreakMomentum = 62000f;
            block.Tag = "roadblock";
            k.BarrierRow(3050, 5.5f, 17.5f);
            k.BarrierRow(3050, -11.5f, -5.5f);
            // The motel lot the bypass runs through.
            k.Building("motel_block", 3080, -46f);
            k.Prop("motel_sign", 3010, -16f, 90f);
            k.Prop("wreck_sedan", 2990, -27f, 60f).Pushable = true;
            k.Prop("wreck_sedan", 3120, -30f, -20f).Pushable = true;
            k.Prop("oil_drum", 3040, -21f).Pushable = true;
            k.Prop("tire_pile", 3100, -21f).Pushable = true;

            k.Horde(ZombieType.Shambler, 2520, 0f, 12, 8f);
            k.Horde(ZombieType.Runner, 2600, 20f, 3, 5f, false);
            k.Horde(ZombieType.Brute, 2730, 0.5f, 1, 1f);
            k.Horde(ZombieType.Shambler, 2800, 0f, 10, 8f);
            k.Horde(ZombieType.Shambler, 3060, -26f, 8, 7f, true, 0).OnRoad = false;
            k.Horde(ZombieType.Brute, 3100, -25f, 1, 1f, false);
            k.Horde(ZombieType.Shambler, 3300, 0f, 9, 7f);

            k.Pickup(PickupKind.Fuel, 2750, -5.4f, 15f);
            k.Pickup(PickupKind.Scrap, 2600, 5.6f, 10f);
            k.Pickup(PickupKind.Scrap, 3070, -24f, 15f);
            k.Pickup(PickupKind.Fuel, 3140, -25f, 15f);
            k.Pickup(PickupKind.Scrap, 3350, 5.6f, 10f);

            var parked = k.Wave(2860, true, 160f, GangRole.Raider, GangRole.Raider);
            parked.Announce = "ambush_ahead";
            k.Checkpoint(3500, "Route 66 Bypass");

            // ---------------- section D: the war-rig (3500 - 5650), wide and open for the fight
            k.Field("corn_patch", 3550, 5600, 18f, 44f, 10f, 0.5f);
            k.Field("corn_patch", 3550, 5600, -18f, -44f, 10f, 0.5f);
            k.Crop("corn_patch", 3550, 5600, 18f, 44f, 6f, 0.85f);
            k.Crop("corn_patch", 3550, 5600, -18f, -44f, 6f, 0.85f);
            k.Trees(3500, 5600, -17f, -40f, 16);
            k.Building("farmhouse", 4600, -40f);
            k.Building("barn", 4640, -62f);
            k.Prop("windmill", 4575, -27f, 30f);
            k.Prop("wreck_vintage", 4625, -30f, -40f);
            k.Building("farmhouse", 4300, 42f);
            k.Building("barn", 4345, 62f);
            k.Prop("water_tower", 4120, 56f, 0f);
            k.Prop("tire_pile", 4320, 31f, 0f);
            k.Prop("grain_elevator", 5000, 60f, 0f);
            k.Prop("billboard", 4900, -14f, 12f);
            k.Prop("billboard", 3560, 14f, -10f);
            k.Prop("route66_shield", 3520, 6.8f);
            k.Prop("route66_shield", 4300, 6.8f);
            k.Wrecks(3500, 4600, 4, 0.1f, 0.8f);
            k.Prop("wreck_sedan", 4050, 11f, 60f).Pushable = true;
            k.Horde(ZombieType.Shambler, 3720, 0f, 8, 7f);
            k.Horde(ZombieType.Runner, 3950, 18f, 3, 5f, false);
            k.Horde(ZombieType.Shambler, 4200, 0f, 10, 8f);
            k.Horde(ZombieType.Shambler, 4700, 0f, 9, 8f);
            k.Horde(ZombieType.Runner, 5000, -18f, 3, 5f, false);
            k.Horde(ZombieType.Shambler, 5300, 0f, 9, 8f);
            k.Pickup(PickupKind.Fuel, 4900, 5.4f, 15f);
            k.Pickup(PickupKind.Scrap, 5200, -5.6f, 10f);
            k.Pickup(PickupKind.Fuel, 4100, -5.4f, 15f);
            k.Pickup(PickupKind.Scrap, 3800, 5.6f, 10f);

            def.Boss = new BossDef { TriggerMainS = 3620f, TankHp = 80f, WinchHp = 70f, Name = "The Tow-Rig", Intro = "Saint Christopher's War-Rig" };

            // The safe stop and the gate beyond it.
            k.Building("garage", 5700, 26f);
            k.Building("diner", 5650, 30f);
            k.Prop("diner_sign", 5630, 12f, -90f);
            k.Prop("gas_pump", 5675, 13.5f, 90f);
            // The Mother Road Garage at work: a van up on the apron, drums and tyres by the bay door.
            k.Prop("wreck_van", 5712, 21f, 88f);
            k.Prop("oil_drum", 5690, 20.5f, 0f);
            k.Prop("tire_pile", 5722, 21f, 0f);
            k.Prop("route66_shield", 5620, -12f);
            for (float d = -16f; d <= 16.1f; d += 8f)
            {
                var gate = k.Prop("roadblock_junk", 5920, d, 0f);
                gate.Kind = ObstacleKind.Roadblock;
                gate.Tag = "gate";
            }

            // ---------------- tutorial prompts
            k.Prompt(20, "Hold {ACCEL} to drive. Steer with {STEER}.", 5f);
            k.Prompt(140, "The dead are slow. Ram them to fill RUSH.", 5f);
            k.Prompt(245, "Bend ahead: hold {HANDBRAKE} and steer into it to drift.", 5f);
            k.Prompt(580, "Rush building? Hold {BOOST} on the straight. Swerve hard to shake off runners.", 5f);
            k.Prompt(985, "Keep your foot down over the crest and the car flies.", 4f);
            k.Prompt(1180, "Detour ahead: a riskier road with more fuel and scrap.", 5f);
            k.Prompt(1690, "Rust Saints! Ram them. Clip a car's rear corner to PIT it. {GEAR} drops oil.", 6f);
            k.Prompt(2930, "Barricade! Boost into it to smash through, or swing left through the motel lot.", 6f);
            k.Prompt(3650, "Ram the war-rig's side fuel tanks. Smash the rear winch to stop the hook.", 6f);

            // ---------------- story
            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l3_intro")
                .Say(Speaker.Kessler, "Cal, it's Kessler. You're coming up on Springfield.")
                .Say(Speaker.Kessler, "The Rust Saints run this stretch. They'll want the car.")
                .Say(Speaker.Cal, "Saw their paint on the overpass. Rust and halos.")
                .Say(Speaker.Kessler, "Whatever happens, keep June away from them.")
                .Say(Speaker.June, "I can hear you, you know.")
                .Say(Speaker.Cal, "Good. Then you heard. Stay down.")
                .Say(Speaker.June, "...Whatever.");
            k.On(TriggerKind.LevelStart, "l3_intro");

            k.Talk("l3_first_kill")
                .Ask(Speaker.June, "Did you have to aim for them?",
                    Conversation.Choice("They're not people anymore, kid.", 0f, "fk_a"),
                    Conversation.Choice("I'm not aiming. They're just everywhere.", 2f, "fk_b"),
                    Conversation.Choice("(Say nothing.)", 0f, "fk_c"))
                .Line(new DialogueLine { Id = "fk_a", Who = Speaker.June, Text = "You don't know that.", Next = "fk_end" })
                .Line(new DialogueLine { Id = "fk_b", Who = Speaker.June, Text = "...Okay.", Next = "fk_end" })
                .Line(new DialogueLine { Id = "fk_c", Who = Speaker.June, Text = "Great talk.", Next = "fk_end" })
                .Line(new DialogueLine { Id = "fk_end", Who = Speaker.Cal, Text = "Seatbelt.", Duration = 1.6f });
            k.On(TriggerKind.FirstZombieKill, "l3_first_kill");

            k.Talk("l3_corn")
                .Say(Speaker.June, "Are you even a real driver?")
                .Say(Speaker.Cal, "Stunt driver. Then getaway driver. Then this.")
                .Say(Speaker.June, "This is worse.")
                .Say(Speaker.Cal, "This pays in soup cans.");
            k.At(900, "l3_corn");

            k.Talk("l3_truckstop")
                .Say(Speaker.Cal, "Truck stop. Eyes open for fuel.")
                .Say(Speaker.June, "There are pumps out back. And a pickup truck.", 10f)
                .Say(Speaker.Cal, "A truck's no good with an empty tank. We'd have to siphon ours.");
            k.On(TriggerKind.DetourEntered, "l3_truckstop", "truck_stop");

            k.Talk("l3_salvage_hint")
                .Say(Speaker.Cal, "Let's see what's under the hood.");
            k.On(TriggerKind.Salvage, "l3_salvage_hint", "ts_ridgeback");

            k.Talk("l3_saints")
                .Say(Speaker.Saint, "Afternoon, pilgrim! Tidy little car you've armored there.")
                .Say(Speaker.Saint, "The Saints'll take it off your hands. Blessings on you.")
                .Say(Speaker.Cal, "Hold on to something.")
                .Say(Speaker.June, "To WHAT?");
            k.On(TriggerKind.FirstGang, "l3_saints");

            k.Talk("l3_city")
                .Say(Speaker.Kessler, "Cal... signal's breaking up... barricade on Business 66...")
                .Say(Speaker.Cal, "Copy. We'll find a way around.")
                .Ask(Speaker.June, "Is she going to stop answering?",
                    Conversation.Choice("Radios are old. She'll be back.", 2f),
                    Conversation.Choice("Doesn't matter. I know the road.", 1f),
                    Conversation.Choice("Eyes front, kid.", 0f));
            k.On(TriggerKind.Checkpoint, "l3_city", "Springfield City Limits");

            k.Talk("l3_boss")
                .Say(Speaker.Saint, "Brothers! Saint Christopher's own tow-rig rides today!")
                .Say(Speaker.Saint, "We'll save your soul, pilgrim. And your car.")
                .Say(Speaker.June, "What IS that?")
                .Say(Speaker.Cal, "Trouble with a hook.");
            k.On(TriggerKind.BossEntrance, "l3_boss");

            k.Talk("l3_boss_down")
                .Say(Speaker.June, "You... you actually did it.")
                .Say(Speaker.Cal, "Told you. Real driver.")
                .Say(Speaker.June, "...That was kind of cool.", 15f)
                .Say(Speaker.Cal, "Don't tell anyone.", 15f);
            k.On(TriggerKind.BossDefeated, "l3_boss_down");

            k.Talk("l3_end")
                .Say(Speaker.Cal, "Mother Road Garage. We stop here tonight.")
                .Say(Speaker.June, "Is there food?")
                .Say(Speaker.Cal, "There's a vending machine. Same thing.");
            k.On(TriggerKind.LevelEnd, "l3_end");
        }

        /// <summary>
        /// The run a new player starts the slice with: Cal's own Vance Stallion GT (a classic muscle coupe he
        /// armoured himself, window grilles on all four sides), a little scrap and the oil dropper.
        /// </summary>
        public static RunState FreshRun()
        {
            var r = new RunState
            {
                VehicleId = VehicleCatalog.Stallion,
                Fuel = 60f,
                Scrap = 40,
                Bond = 12f,
            };
            r.OwnedGear.Add("oil_dropper");
            return r;
        }
    }
}
