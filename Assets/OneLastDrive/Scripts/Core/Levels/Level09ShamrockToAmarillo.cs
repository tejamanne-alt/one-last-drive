using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Level 9, Shamrock to Amarillo, the Texas Panhandle. Midday battle, filmed side-on (owner, 30 Nov 2026: "make some
    /// levels 2.5D with same controls but without steering. Exactly the same as in the L2 Look art reference"): the
    /// camera alongside on the right of the road, as the colour script's Texas frame has it, the Stallion going left to
    /// right past the shut filling station and its windmill, the plains white-gold behind. The wheel steers itself
    /// (SideSteer) and swings round the wrecks; the player rams the dead, drifts the bends, flies the crests and boosts the
    /// straights ("this 2.5D also should have drift-able roads with curves"). The Dust Kings' convoy and their boss, in
    /// the game design for this level, aren't built yet: the road is the dead's for now. Nothing tall stands on the
    /// camera's side of the road.
    /// </summary>
    public static class Level09ShamrockToAmarillo
    {
        public const float End = 4300f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 9,
                Title = "Shamrock to Amarillo",
                Location = "Shamrock to Amarillo, Texas",
                StateName = "Texas",
                Chapter = "Chapter 4: Texas",
                PaletteKey = "texas",
                Type = LevelType.Battle,
                Time = TimeOfDay.Morning,          // the sun high and hard, near noon
                View = ViewStyle.Side,
                Seed = 909,
                Music = "battle",
                ForcedVehicle = VehicleCatalog.Stallion,   // back in the Stallion: the Coronet's soft top won't take a fight
                MinStartFuel = 55f,
                EndMainS = End,
                IntroCaption = "The Texas Panhandle. Flat to the edge of the world, and the dead on it.",
                JuneFrontSeat = false,
            };

            // ---------------- the road: tight bends round the draws, crests to fly, long straights to boost
            var b = new RoadBuilder("route66_tx", Vector2.Zero, 0f, 0f);
            b.Straight(300)                                         // out of Shamrock
             .Bend(-45f, 110f).Straight(380)                        // the filling station and its windmill
             .Bend(75f, 55f).Straight(110).Bend(-90f, 48f)          // round a draw
             .Straight(320)                                         // the first crest
             .Bend(60f, 80f).Straight(250)
             .Bend(-100f, 40f).Straight(140).Bend(95f, 45f)         // a hairpin pair through a dip
             .Straight(360)                                         // the wrecks
             .Bend(-50f, 120f).Straight(300).Bend(70f, 60f)
             .Straight(400)                                         // the oil field
             .Bend(-80f, 70f).Straight(260)                         // the big crest
             .Bend(40f, 150f).Straight(800);                        // the run to Amarillo
            b.ElevationAt(300, 1f).ElevationAt(480, 2f).ElevationAt(780, 2f).ElevationAt(900, -2f).ElevationAt(1000, 0f)
             .ElevationAt(1120, 6f).ElevationAt(1170, -1f).ElevationAt(1300, 0f).ElevationAt(1500, 4f).ElevationAt(1700, -3f)
             .ElevationAt(1900, 2f).ElevationAt(2100, 5f).ElevationAt(2320, 3f).ElevationAt(2500, -2f).ElevationAt(2700, 3f)
             .ElevationAt(2850, 2f).ElevationAt(3200, 2f)
             // The big crest: up 10 m and over, the road dropping 8 m in the next 35 and falling on, so a car at speed
             // flies (about 1.4 s and 3 m over the road at 33 m/s) and comes down onto the falling road (the Unity
             // check of 30 Nov 2026 found the first shape only lifted a wheel).
             .ElevationAt(3385, 12f).ElevationAt(3420, 4f).ElevationAt(3470, -2f).ElevationAt(3600, -4f)
             .ElevationAt(3800, 0f).ElevationAt(4000, 2f).ElevationAt(4500, 2f);
            var main = b.Build();
            main.HalfWidth = 4.4f;
            main.Shoulder = 2.6f;
            main.BoundsHalfWidth = 17f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 99, ScenicHillHeight = 6f, OffroadBumpiness = 0.14f };
            track.AddMain(main);
            def.Track = track;
            // High plains: wheat, pasture and red dirt on the section grid, the caprock breaks far off, a wind farm.
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 9,
                GridAngleDeg = 0f,
                Relief = 4f,
                FarmChance = 0.3f,
                TreeLines = 0.08f,
                WindFarm = true,
                ButteHeight = 34f,
                OpenSide = 1,      // the camera's side: the right, as in L2's Texas frame
            };

            var k = new LevelKit(def, 9909);
            // Everything to look at stands across the road (d below 0), behind the car.

            // (The crowds on the road stand in the car's lane, packed close: side-on the player can't aim, so the road brings
            // them to the bumper.)

            // ---------------- Shamrock and the filling station (0 - 1350)
            k.Poles(20, 4500, 52f, -12f);
            k.Fences(60, 4500, -13.5f, 0.45f);
            k.Prop("store_low", 60, -18f, 90f, false);
            k.Prop("store_buff", 110, -18f, 90f, false);
            k.Prop("water_tower", 160, -62f, 0f);
            k.Prop("route66_shield", 240, -6.8f);
            // L2's Texas frame: the shut station and its pumps, the windmill out back.
            k.Building("gas_station", 600, -32f);
            k.Prop("gas_pump", 585, -21f, 90f);
            k.Prop("gas_pump", 600, -21f, 90f);
            k.Prop("gas_pump", 615, -21f, 90f);
            k.Prop("windmill", 700, -46f, 20f);
            k.Prop("wreck_vintage", 640, -24f, -70f);
            k.Prop("tire_pile", 560, -26f, 0f);
            k.Trees(850, 1050, -16f, -40f, 6, true);
            k.Prop("billboard", 1250, -16f, 12f);

            k.Horde(ZombieType.Shambler, 260, 2f, 8, 3.5f);
            k.Horde(ZombieType.Shambler, 430, 2f, 10, 3.5f);
            k.Horde(ZombieType.Shambler, 600, -12f, 8, 6f, false);
            k.Horde(ZombieType.Shambler, 760, 2f, 9, 3.5f);
            k.Horde(ZombieType.Runner, 980, -22f, 2, 4f, false);
            k.Horde(ZombieType.Shambler, 1240, 2f, 10, 3.5f);
            k.Pickup(PickupKind.Fuel, 700, 2.2f, 15f);
            k.Pickup(PickupKind.Scrap, 1080, 1.8f, 10f);
            k.Checkpoint(1350, "McLean");

            // ---------------- the plains: the draw, the wrecks (1350 - 2800)
            k.Trees(1650, 1800, -15f, -38f, 5, true);
            k.Wrecks(1980, 2320, 7, 0.5f, 0.3f);
            k.Prop("wreck_van", 2150, -18f, 30f);
            k.Prop("barn", 2450, -70f, 0f);
            k.Prop("windmill", 2480, -38f, 50f);
            k.Horde(ZombieType.Shambler, 1500, 2f, 10, 3.5f);
            k.Horde(ZombieType.Runner, 1750, -20f, 3, 5f, false);
            k.Horde(ZombieType.Shambler, 2050, 2f, 11, 3.5f);
            k.Horde(ZombieType.Runner, 2250, -22f, 2, 4f, false);
            k.Horde(ZombieType.Bloater, 2620, 1.5f, 1, 1f);
            k.Horde(ZombieType.Shambler, 2700, 2f, 9, 3.5f);
            k.Pickup(PickupKind.Fuel, 1900, 2.4f, 15f);
            k.Pickup(PickupKind.Scrap, 2400, 2f, 15f);
            k.Checkpoint(2800, "Groom");

            // ---------------- the oil field and the run to Amarillo (2800 - 4300)
            for (int i = 0; i < 4; i++) k.Prop("pumpjack", 2880 + i * 85f, -36f - (i % 2) * 22f, 90f, false);
            k.Prop("grain_elevator", 3150, -72f, 0f);
            k.Prop("water_tower", 4150, -58f, 0f);
            k.Prop("billboard", 3700, -15f, 10f);
            k.Prop("route66_shield", 3950, -6.8f);
            k.Horde(ZombieType.Shambler, 2980, 2f, 10, 3.5f);
            k.Horde(ZombieType.Runner, 3250, -18f, 3, 5f, false);
            k.Horde(ZombieType.Shambler, 3650, 2f, 12, 3.5f);
            k.Horde(ZombieType.Shambler, 3900, 2f, 12, 3.5f);
            k.Horde(ZombieType.Shambler, 4120, 2f, 10, 3.5f);
            k.Pickup(PickupKind.Fuel, 3100, 2.2f, 15f);
            k.Pickup(PickupKind.Scrap, 3800, 2f, 10f);

            // ---------------- how side-on plays
            k.Prompt(20, "Side-on road: the car steers itself. Ram the dead, {HANDBRAKE} the bends, {BOOST} the straights.", 6f);
            k.Prompt(1060, "Crest ahead. Keep your foot down and the car flies.", 4f);
            k.Prompt(3300, "Big crest. Fly it.", 3f);

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l9_intro")
                .Say(Speaker.June, "It's so flat. You can see the whole world.")
                .Say(Speaker.Cal, "And the whole world can see us.");
            k.On(TriggerKind.LevelStart, "l9_intro");

            k.Talk("l9_station")
                .Say(Speaker.June, "That gas station looks like a castle.")
                .Say(Speaker.Cal, "They built them like that, once. So you'd stop.");
            k.At(500, "l9_station");

            k.Talk("l9_kessler")
                .Say(Speaker.Kessler, "Cal. You're in Texas?")
                .Say(Speaker.Cal, "Panhandle. Amarillo by dark.")
                .Say(Speaker.Kessler, "Something's moving out there. Convoys. Keep off the main roads after Amarillo.")
                .Say(Speaker.June, "This IS the main road.");
            k.At(1500, "l9_kessler");

            k.Talk("l9_wind")
                .Ask(Speaker.June, "Why are there so many windmills?",
                    Conversation.Choice("Cattle need water. The wind pumps it up.", 2f, "wi_a"),
                    Conversation.Choice("So the wind has something to do.", 3f, "wi_b"))
                .Line(new DialogueLine { Id = "wi_a", Who = Speaker.June, Text = "So they're still working. For nobody.", Next = "wi_end" })
                .Line(new DialogueLine { Id = "wi_b", Who = Speaker.June, Text = "That's not a real answer. ...I like it though.", Next = "wi_end" })
                .Line(new DialogueLine { Id = "wi_end", Who = Speaker.Narrator, Text = "The blades turn. Nobody drinks.", Duration = 2.5f });
            k.At(2450, "l9_wind");

            k.Talk("l9_end")
                .Say(Speaker.Cal, "Amarillo. We'll hole up and fill the tanks.")
                .Say(Speaker.June, "You drove that like you were angry at the road.")
                .Say(Speaker.Cal, "The road started it.");
            k.On(TriggerKind.LevelEnd, "l9_end");
        }
    }
}
