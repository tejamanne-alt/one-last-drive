using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Level 2, Joliet to Pontiac, Illinois. Dawn leisure drive, the first sunrise out of the city; June won't talk yet.
    /// Filmed side-on (owner, 30 Nov 2026: "make some levels 2.5D with same controls but without steering. Exactly the
    /// same as in the L2 Look art reference"): the camera alongside on the right of the road, as the colour script's
    /// Illinois frame has it, the car going left to right in front of the corn, the diner, the water tower and the
    /// telephone poles. The wheel steers itself (SideSteer); the player has the pedals, DRIFT, PHOTO and the radio. The
    /// road bends and climbs for drifting and crests to fly ("this 2.5D also should have drift-able roads with curves"),
    /// down switchbacks to the Vermilion River and into Pontiac. Nothing tall stands on the camera's side of the road.
    /// </summary>
    public static class Level02JolietToPontiac
    {
        public const float End = 3700f;

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 2,
                Title = "Joliet to Pontiac",
                Location = "Joliet to Pontiac, Illinois",
                StateName = "Illinois",
                Chapter = "Chapter 1: Illinois",
                PaletteKey = "illinois",
                Type = LevelType.Leisure,
                Time = TimeOfDay.Dawn,
                View = ViewStyle.Side,
                Seed = 202,
                Music = "radio",
                MinStartFuel = 60f,
                EndMainS = End,
                IntroCaption = "Joliet to Pontiac. The first sunrise out of the city.",
                JuneFrontSeat = false,
            };
            def.RadioStations.AddRange(Level08UnderTheStars.Stations);

            // ---------------- the road: bends to drift, a crest to fly, switchbacks down to the river
            var b = new RoadBuilder("route66_il", Vector2.Zero, 0f, 0f);
            b.Straight(260)                                        // out of Joliet
             .Bend(-50f, 90f).Straight(420)                         // the diner and the water tower
             .Bend(80f, 55f).Straight(90).Bend(-80f, 55f)           // a tight S through the corn
             .Straight(300)                                         // the crest
             .Bend(-110f, 45f).Straight(160).Bend(70f, 70f)
             .Straight(260)                                         // the farm
             .Bend(45f, 140f).Straight(350)                         // the grain elevator
             .Bend(-120f, 32f).Straight(80).Bend(130f, 30f)         // switchbacks down to the Vermilion
             .Straight(160).Bend(-40f, 100f).Straight(200)          // over the river and up
             .Bend(55f, 80f).Straight(800);                         // into Pontiac
            b.ElevationAt(250, 1f).ElevationAt(420, 4f).ElevationAt(560, 3f).ElevationAt(760, 3f).ElevationAt(900, 0f)
             .ElevationAt(1000, 2f).ElevationAt(1120, 9f).ElevationAt(1170, 2f).ElevationAt(1300, 1f).ElevationAt(1450, 6f)
             .ElevationAt(1550, 4f).ElevationAt(1880, 4f).ElevationAt(2000, 7f).ElevationAt(2360, 6f).ElevationAt(2500, 0f)
             .ElevationAt(2650, -6f).ElevationAt(2760, -6f).ElevationAt(2950, 2f).ElevationAt(3100, 4f).ElevationAt(3900, 4f);
            var main = b.Build();
            main.HalfWidth = 4.4f;
            main.Shoulder = 2.4f;
            main.BoundsHalfWidth = 16f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 22, ScenicHillHeight = 8f };
            track.AddMain(main);
            def.Track = track;
            def.Land = new LandDef
            {
                Style = LandStyle.Cornbelt,
                Seed = 2,
                GridAngleDeg = 30f,
                Relief = 3f,
                FarmChance = 0.55f,
                TreeLines = 0.35f,
                OpenSide = 1,      // the camera's side: the right, as in L2's Illinois frame
            };

            var k = new LevelKit(def, 2202);
            // Everything to look at stands across the road (d below 0), behind the car.
            // The telephone line along the far side, the corn standing behind it, cottonwoods in the draws.
            k.Poles(20, 3800, 46f, -11f);
            k.Crop("corn_patch", 60, 1300, -15f, -38f, 6f, 0.9f);
            k.Crop("corn_patch", 1900, 2400, -15f, -36f, 6f, 0.85f);
            k.Fences(300, 2400, -13.2f, 0.4f);
            k.Trees(1300, 1700, -17f, -40f, 8);
            k.Trees(2400, 2900, -15f, -45f, 14);
            k.Shields(120, 3600, 700f, -6.8f);

            // The diner and its water tower: L2's Illinois frame.
            k.Building("diner", 640, -34f);
            k.Prop("diner_sign", 612, -13.5f, 90f);
            k.Prop("water_tower", 720, -58f, 0f);
            k.Prop("wreck_vintage", 668, -21f, -80f);
            k.Prop("gas_pump", 600, -24f, 90f);
            k.Prop("billboard", 1480, -16f, 15f);

            // The quiet farm stop.
            var farm = k.Farmstead(1760, -1);
            k.Prop("hay_bale", farm.S + 12f, farm.D - 4f, 30f, false);
            k.Prop("wreck_compact", farm.S - 9f, farm.D + 3f, 60f);

            // Pontiac's grain elevator, and the town at the end of the road.
            k.Prop("grain_elevator", 2240, -62f, 0f);
            k.Prop("stave_silo", 2280, -48f, 0f, false);
            // (Store fronts facing the road; set dressing, as the town plan's are.)
            string[] stores = { "store_corner", "store_brick", "store_buff", "store_low", "store_brick" };
            for (int i = 0; i < stores.Length; i++) k.Prop(stores[i], 3330 + i * 47.5f, -17f, 90f, false);
            k.Building("garage", 3590, -22f);
            for (float s = 3310; s < 3650; s += 40f) k.Prop("street_light", s, -7.6f, 0f);
            k.Prop("wreck_taxi", 3440, -9.5f, 2f);
            k.Prop("wreck_sedan", 3555, -10f, -4f);

            // Landmarks to photograph (across the road, abreast of the car).
            def.Landmarks.Add(new Landmark { Id = "diner", Name = "Roadside diner", S = 640, D = -34f, Height = 7f, Model = "diner",
                JuneLine = "..." });
            def.Landmarks.Add(new Landmark { Id = "water_tower", Name = "Water tower", S = 720, D = -58f, Height = 30f, Model = "water_tower" });
            def.Landmarks.Add(new Landmark { Id = "elevator", Name = "Pontiac grain elevator", S = 2240, D = -62f, Height = 30f, Model = "grain_elevator",
                JuneLine = "...It's tall." });
            def.Landmarks.Add(new Landmark { Id = "main_street", Name = "Pontiac main street", S = 3420, D = -17f, Height = 8f, Model = "store_buff" });

            // Fuel and scrap in the lane: the wheel swings for them.
            k.Pickup(PickupKind.Fuel, 520, 2.2f, 10f);
            k.Pickup(PickupKind.Scrap, 1250, 1.8f, 10f);
            k.Pickup(PickupKind.Fuel, 2100, 2.4f, 10f);
            k.Pickup(PickupKind.Scrap, 2950, 2f, 15f);

            // A few of the dead out in the corn, far side. At dawn they're slow and far off.
            k.Horde(ZombieType.Shambler, 980, -42f, 3, 6f, false);
            k.Horde(ZombieType.Shambler, 2150, -50f, 4, 7f, false);
            k.Horde(ZombieType.Shambler, 3000, -40f, 3, 6f, false);

            // ---------------- how side-on plays
            k.Prompt(20, "Side-on road: the car steers itself. Hold {ACCEL} to drive.", 5f);
            k.Prompt(220, "Bend ahead: hold {HANDBRAKE} through it to drift. Too fast without it and you run wide.", 6f);
            k.Prompt(540, "Landmarks across the road: {PHOTO} takes a picture for June.", 5f);
            k.Prompt(1060, "Crest ahead. Keep your foot down and the car flies.", 4f);
            k.Prompt(2330, "Switchbacks down to the river: brake, or drift them.", 5f);

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l2_intro")
                .Say(Speaker.Cal, "Sun's coming up. First one out of the city.")
                .Say(Speaker.Narrator, "June doesn't answer. She watches the corn.", -1f, 999f)
                .Say(Speaker.Cal, "Suit yourself.");
            k.On(TriggerKind.LevelStart, "l2_intro");

            k.Talk("l2_kessler")
                .Say(Speaker.Kessler, "Cal, it's Kessler. You're through Joliet?")
                .Say(Speaker.Cal, "Through it. Heading for Pontiac.")
                .Say(Speaker.Kessler, "Keep her talking if you can. It helps. Kids shut down.")
                .Say(Speaker.Cal, "She's not shut down. She's just not talking to me.");
            k.At(900, "l2_kessler");

            k.Talk("l2_food")
                .Ask(Speaker.Cal, "You hungry? There'll be something in Pontiac.",
                    Conversation.Choice("(Wait for her.)", 2f, "fo_a"),
                    Conversation.Choice("Fine. Starve.", 0f, "fo_b"))
                .Line(new DialogueLine { Id = "fo_a", Who = Speaker.Narrator, Text = "She nods. Once.", Next = "fo_end" })
                .Line(new DialogueLine { Id = "fo_b", Who = Speaker.Narrator, Text = "She turns to the window.", Next = "fo_end" })
                .Line(new DialogueLine { Id = "fo_end", Who = Speaker.Cal, Text = "...Okay.", Duration = 1.4f });
            k.At(1850, "l2_food");

            k.Talk("l2_river")
                .Say(Speaker.Cal, "The Vermilion. Hold on.")
                .Say(Speaker.June, "...I'm holding.", 14f);
            k.At(2380, "l2_river");

            k.Talk("l2_photo")
                .Say(Speaker.Narrator, "She takes the camera without a word. Later it's in her sketchbook.");
            k.On(TriggerKind.Photo, "l2_photo", "diner");

            k.Talk("l2_end")
                .Say(Speaker.Cal, "Pontiac. We'll find you something to eat.")
                .Say(Speaker.June, "...Pancakes.")
                .Say(Speaker.Cal, "She speaks.");
            k.On(TriggerKind.LevelEnd, "l2_end");
        }
    }
}
