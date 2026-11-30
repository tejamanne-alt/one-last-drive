using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Level 8, Western Oklahoma plains. Night leisure drive, "Under the stars". Roof down in the
    /// Coronet convertible, June names constellations, first real conversation. No fail state and a
    /// minimal HUD: the goals are optional (photos, hidden fuel caches, the radio, the overlook).
    /// </summary>
    public static class Level08UnderTheStars
    {
        public const float End = 6250f;

        public static readonly string[] Stations =
        {
            "KRTE 66 Country", "WSOL Midnight Soul", "KSRF Surf Rock", "Late Night with Dusty",
        };

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 8,
                Title = "Under the Stars",
                Location = "Western Oklahoma",
                StateName = "Oklahoma",
                Chapter = "Chapter 3: Oklahoma",
                PaletteKey = "oklahoma_night",
                Type = LevelType.Leisure,
                Time = TimeOfDay.Night,
                Seed = 808,
                Music = "radio",
                ForcedVehicle = VehicleCatalog.Coronet,
                JuneFrontSeat = true,
                RoofDown = true,
                MinStartFuel = 60f,
                EndMainS = End,
                IntroCaption = "Western Oklahoma. No cities left to drown out the sky.",
                OutroCutscene = "l8_outro",
            };
            def.RadioStations.AddRange(Stations);

            // Corners to drift and hills to climb (owner, 30 Nov 2026: "The roads are very straight. Instead have some
            // steep corners, uphill, downhill, etc. The roads should be great for drifting."): sweeping bends over the
            // swells, switchbacks up a rise to the overlook on its flat top, a crest to float over on the way down.
            // Straight where the level lays things square to the road: the Wrench Giant's station, the two farms, the
            // grain elevator, the overlook, the windmills and Hollis Bend.
            var b = new RoadBuilder("route66_ok", Vector2.Zero, 0f, 0f);
            b.Straight(300).Bend(40f, 180f).Straight(120).Bend(-55f, 120f).Straight(160)          // out over the first swell
             .Straight(180)                                                                     // the Wrench Giant
             .Bend(-70f, 80f).Straight(120).Bend(80f, 65f).Straight(212)
             .Straight(140)                                                                     // the first farm
             .Bend(65f, 90f).Straight(150).Bend(-90f, 55f).Straight(342)
             .Straight(220)                                                                     // the grain elevator
             .Bend(-120f, 30f).Straight(100).Bend(150f, 28f).Straight(110).Bend(-90f, 40f).Straight(77)   // up the switchbacks
             .Straight(180)                                                                     // the overlook on the top
             .Bend(75f, 70f).Straight(200).Bend(-110f, 45f).Straight(150).Bend(60f, 100f).Straight(248)   // down off the rise
             .Straight(140)                                                                     // the second farm
             .Bend(-60f, 80f).Straight(120).Bend(55f, 90f).Straight(140)
             .Straight(150)                                                                     // the windmills
             .Bend(-40f, 150f).Straight(335)
             .Straight(1160);                                                                   // Hollis Bend, and on
            b.ElevationAt(300, 1f).ElevationAt(430, 6f).ElevationAt(520, 1f).ElevationAt(700, 3f).ElevationAt(1000, 3f)
             .ElevationAt(1100, 9f).ElevationAt(1200, 12f).ElevationAt(1290, 5f).ElevationAt(1400, 3f).ElevationAt(1660, 3f)
             .ElevationAt(1800, 9f).ElevationAt(1900, 4f).ElevationAt(2050, 10f).ElevationAt(2200, 4f).ElevationAt(2560, 4f)
             .ElevationAt(2700, 14f).ElevationAt(2850, 24f).ElevationAt(3000, 32f).ElevationAt(3120, 36f).ElevationAt(3300, 36f)
             .ElevationAt(3450, 28f).ElevationAt(3600, 18f).ElevationAt(3750, 12f).ElevationAt(3900, 10f).ElevationAt(4000, 14f)
             .ElevationAt(4060, 6f).ElevationAt(4200, 8f).ElevationAt(4380, 6f).ElevationAt(4520, 6f).ElevationAt(4650, 12f)
             .ElevationAt(4760, 6f).ElevationAt(4950, 4f).ElevationAt(5100, 4f).ElevationAt(5300, 9f).ElevationAt(5540, 3f)
             .ElevationAt(6400, 2f);
            var main = b.Build();
            main.HalfWidth = 4.2f;
            main.Shoulder = 3f;
            main.BoundsHalfWidth = 24f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 88, ScenicHillHeight = 6f, OffroadBumpiness = 0.12f };
            track.AddMain(main);
            def.Track = track;
            // Western Oklahoma: red soil, wheat and pasture on the section lines (Route 66 runs with the grid out
            // here), long swells, red buttes off toward Texas and a wind farm's red lights on the high ground.
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 8,
                GridAngleDeg = 2f,
                Relief = 7f,
                FarmChance = 0.35f,
                TreeLines = 0.12f,
                WindFarm = true,
                ButteHeight = 46f,
            };
            def.Land.Towns.Add(new TownZone { Name = "Hollis Bend", S0 = 5560f, S1 = 5860f, Depth = 180f });

            var k = new LevelKit(def, 8808);

            // Long lonely plains: poles, fences, the odd farm, a few dark trees.
            k.Poles(30, 6300, 52f, 11f);
            k.Fences(100, 6300, -15f, 0.35f);
            k.Fences(400, 6300, 15.5f, 0.45f);
            k.Field("corn_patch", 2600, 3000, -18f, -40f, 10f, 0.45f);
            k.Trees(0, 6300, -20f, -60f, 26);
            k.Trees(0, 6300, 20f, 60f, 22);
            k.Shields(150, 6300, 900f, 7.2f);
            k.Building("farmhouse", 1580, -42f);
            k.Building("barn", 1620, -60f);
            k.Prop("windmill", 1555, -30f, 25f);
            k.Prop("wreck_compact", 1600, -29f, 70f);
            k.Prop("oil_drum", 1612, -48f, 0f);
            k.Building("farmhouse", 4450, 48f);
            k.Prop("water_tower", 4420, 34f, 0f);
            k.Building("barn", 4490, 62f);
            k.Prop("wreck_vintage", 4472, 30f, 110f);
            k.Prop("billboard", 700, 15f, -12f);
            k.Prop("billboard", 3900, -16f, 10f);
            k.Wrecks(500, 6000, 6, 0.08f, 0.2f);

            // Landmarks to photograph.
            k.Prop("roadside_giant", 900, 26f, -100f);
            // The Wrench Giant stands on the forecourt of the filling station he advertised, long shut.
            k.Building("gas_station", 938, 38f);
            k.Prop("wreck_vintage", 962, 27f, -75f);
            def.Landmarks.Add(new Landmark { Id = "giant", Name = "The Wrench Giant", S = 900, D = 26f, Height = 9f, Model = "roadside_giant",
                JuneLine = "He looks lonely. Now he's in my book." });
            k.Prop("grain_elevator", 2400, -46f, 0f);
            def.Landmarks.Add(new Landmark { Id = "elevator", Name = "Grain elevator", S = 2400, D = -46f, Height = 30f, Model = "grain_elevator",
                JuneLine = "It's like a castle for corn." });
            k.Prop("radio_tower", 3800, 120f, 0f);
            def.Landmarks.Add(new Landmark { Id = "tower", Name = "Radio tower", S = 3800, D = 120f, Height = 40f, Model = "radio_tower",
                JuneLine = "It's still blinking. Like it's talking to someone." });
            for (int i = 0; i < 5; i++) k.Prop("windmill", 4980 + i * 26f, -28f - i * 9f, 15f * i);
            def.Landmarks.Add(new Landmark { Id = "windmills", Name = "Windmills", S = 5030, D = -45f, Height = 12f, Model = "windmill",
                JuneLine = "Still turning. Nobody told them." });
            k.Building("motel_block", 5700, 40f);
            k.Prop("motel_sign", 5660, 13.5f, -90f);
            // A motel-and-diner stop: the diner next door, its sign out by the road, cars left in the lot.
            k.Building("diner", 5760, 40f);
            k.Prop("diner_sign", 5738, 26f, -90f);
            k.Prop("wreck_taxi", 5690, 30f, 88f);
            k.Prop("wreck_van", 5722, 30.5f, 92f);
            def.Landmarks.Add(new Landmark { Id = "motel", Name = "Blue Sky Motel", S = 5660, D = 13.5f, Height = 8f, Model = "motel_sign",
                JuneLine = "The sign still works! Somebody's keeping the lights on." });

            // The overlook on the rise.
            k.Prop("overlook_sign", 3170, 8.5f, -10f);
            def.Overlooks.Add(new Overlook { Id = "plains_vista", Name = "Scenic Overlook", S = 3215, D = 13f, Radius = 16f, Conversation = "l8_constellations" });

            // Hidden fuel caches off the road (June spots them if Bond is high enough).
            k.Pickup(PickupKind.FuelCache, 1600, -30f, 30f, 0, true);
            k.Pickup(PickupKind.FuelCache, 4400, 25f, 30f, 0, true);
            k.Pickup(PickupKind.Fuel, 2100, 5.5f, 10f);
            k.Pickup(PickupKind.Scrap, 3300, 9f, 15f);
            k.Pickup(PickupKind.Scrap, 5100, -8f, 15f);

            // A few of the dead, far out in the fields. They don't come for you tonight.
            k.Horde(ZombieType.Shambler, 2100, -45f, 4, 8f, false);
            k.Horde(ZombieType.Shambler, 4700, 55f, 3, 6f, false);
            k.Horde(ZombieType.Shambler, 5800, -60f, 5, 8f, false);

            k.Prompt(40, "No rush tonight. Take photos of landmarks with {PHOTO}.", 6f);
            k.Prompt(500, "{RADIO} changes the station. Hold it to let June pick.", 6f);
            k.Prompt(2950, "Scenic overlook ahead. Pull over and stop to talk.", 6f);

            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l8_intro")
                .Say(Speaker.Cal, "Roof's down. Figured you'd want to see.")
                .Say(Speaker.June, "...It's cold.")
                .Say(Speaker.Cal, "Blanket in the back.")
                .Say(Speaker.June, "...Thanks.");
            k.On(TriggerKind.LevelStart, "l8_intro");

            k.Talk("l8_q_family")
                .Ask(Speaker.June, "Do you have a family?",
                    Conversation.Choice("I did.", 3f, "fa_a"),
                    Conversation.Choice("That's not your business.", 0f, "fa_b"),
                    Conversation.Choice("Ask me again in Texas.", 2f, "fa_c"))
                .Line(new DialogueLine { Id = "fa_a", Who = Speaker.June, Text = "Oh." })
                .Line(new DialogueLine { Who = Speaker.Cal, Text = "Long story. Bad ending." })
                .Line(new DialogueLine { Who = Speaker.June, Text = "Mine too.", Next = "fa_end", SetFlag = "told_family" })
                .Line(new DialogueLine { Id = "fa_b", Who = Speaker.June, Text = "Fine. Sorry I asked.", Next = "fa_end" })
                .Line(new DialogueLine { Id = "fa_c", Who = Speaker.June, Text = "I'm writing that down. Texas.", Next = "fa_end", SetFlag = "promised_texas" })
                .Line(new DialogueLine { Id = "fa_end", Who = Speaker.Narrator, Text = "The engine hums. The fields go by.", Duration = 2.5f });
            k.At(600, "l8_q_family");

            k.Talk("l8_q_driver")
                .Ask(Speaker.June, "Why do you drive like that? Like the car is part of you.",
                    Conversation.Choice("Because it is. Cars never lied to me.", 3f, "dr_a"),
                    Conversation.Choice("Practice.", 1f, "dr_b"),
                    Conversation.Choice("Stunt school. Lots of broken bones.", 2f, "dr_c"))
                .Line(new DialogueLine { Id = "dr_a", Who = Speaker.June, Text = "People lie to you?", Next = "dr_a2" })
                .Line(new DialogueLine { Id = "dr_a2", Who = Speaker.Cal, Text = "Everybody lies a little, kid.", Next = "dr_end" })
                .Line(new DialogueLine { Id = "dr_b", Who = Speaker.June, Text = "That's what my piano teacher said. I quit piano.", Next = "dr_end" })
                .Line(new DialogueLine { Id = "dr_c", Who = Speaker.June, Text = "Show me a scar.", Next = "dr_c2" })
                .Line(new DialogueLine { Id = "dr_c2", Who = Speaker.Cal, Text = "Later. When you've earned one.", Next = "dr_end" })
                .Line(new DialogueLine { Id = "dr_end", Who = Speaker.June, Text = "Hmph.", Duration = 1.5f });
            k.At(1900, "l8_q_driver");

            k.Talk("l8_q_blood")
                .Ask(Speaker.June, "Dr. Kessler says my blood is special. Does that make me a medicine or a person?",
                    Conversation.Choice("A person. Always a person.", 4f, "bl_a", "june_person"),
                    Conversation.Choice("Both, kid. That's a lot to carry.", 3f, "bl_b"),
                    Conversation.Choice("Right now you're a passenger.", 1f, "bl_c"))
                .Line(new DialogueLine { Id = "bl_a", Who = Speaker.June, Text = "...Okay. Good.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_b", Who = Speaker.June, Text = "It's heavy. Like a backpack full of rocks.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_c", Who = Speaker.June, Text = "That's not an answer.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_end", Who = Speaker.Narrator, Text = "Somewhere a coyote calls. Or something like one.", Duration = 3f });
            k.At(2650, "l8_q_blood");

            // The big one: pull over at the overlook and look up.
            var c = k.Talk("l8_constellations");
            c.HoldCar = true;
            c.Interruptible = false;
            c.Act("look_up", Speaker.June, "Look up. No, really look.")
             .Say(Speaker.Cal, "Lot of stars.")
             .Act("constellation:Big Dipper", Speaker.June, "That's the Big Dipper. Follow the two end stars up and you find Polaris. The North Star.")
             .Say(Speaker.June, "Mom said if you can find Polaris, you're never really lost.")
             .Ask(Speaker.June, "...",
                Conversation.Choice("Your mom sounds smart.", 3f, "co_a"),
                Conversation.Choice("Where's your mom now?", 2f, "co_b"),
                Conversation.Choice("We're going west, not north.", 1f, "co_c"))
             .Line(new DialogueLine { Id = "co_a", Who = Speaker.June, Text = "She was. She was a nurse.", Next = "co_cass" })
             .Line(new DialogueLine { Id = "co_b", Who = Speaker.June, Text = "Same place as everyone's.", Next = "co_cass" })
             .Line(new DialogueLine { Id = "co_c", Who = Speaker.June, Text = "You're impossible.", Next = "co_cass" })
             .Line(new DialogueLine { Id = "co_cass", Who = Speaker.June, Text = "That W is Cassiopeia. A queen who bragged too much.", Action = "constellation:Cassiopeia" })
             .Say(Speaker.Cal, "Sounds like a Rust Saint.")
             .Act("constellation:Cygnus", Speaker.June, "That big cross is Cygnus, the swan. It flies right down the Milky Way.")
             .Act("constellation:Lyra", Speaker.June, "And the bright one by it is Vega. In Lyra. It's a harp.")
             .Ask(Speaker.June, "Your turn. Name one.",
                Conversation.Choice("That one. The Kite.", 3f, "co_s"),
                Conversation.Choice("I don't know any.", 2f, "co_n"),
                Conversation.Choice("The one that matters says Santa Monica.", 1f, "co_m"))
             .Line(new DialogueLine { Id = "co_s", Who = Speaker.June, Text = "You named a constellation after your car?", Next = "co_s2" })
             .Line(new DialogueLine { Id = "co_s2", Who = Speaker.Cal, Text = "Somebody had to. See the tail?", Next = "co_s3", SetFlag = "named_kite", Action = "constellation:Kite" })
             .Line(new DialogueLine { Id = "co_s3", Who = Speaker.June, Text = "...Okay. That's actually a good one.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_n", Who = Speaker.June, Text = "Then I'll teach you all of them. We've got fifteen hundred miles.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_m", Who = Speaker.June, Text = "That's a sign, not a star.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_end", Who = Speaker.June, Text = "Cal? ...Thanks for stopping.", MinBond = 30f })
             .Line(new DialogueLine { Who = Speaker.Cal, Text = "Anytime, kid.", MinBond = 30f })
             .Line(new DialogueLine { Who = Speaker.Cal, Text = "Five minutes. Then we roll.", MaxBond = 29.9f })
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "It was the first real conversation.", Duration = 3f, Action = "stars_fade" });

            k.Talk("l8_radio_hint")
                .Ask(Speaker.June, "Can I pick the station?",
                    Conversation.Choice("Go ahead.", 2f, "ra_a", "june_radio"),
                    Conversation.Choice("Driver picks the music.", 0f, "ra_b"))
                .Line(new DialogueLine { Id = "ra_a", Who = Speaker.June, Text = "Hold the radio button. I'll show you good music.", Next = "ra_end" })
                .Line(new DialogueLine { Id = "ra_b", Who = Speaker.June, Text = "That's a dumb rule.", Next = "ra_end" })
                .Line(new DialogueLine { Id = "ra_end", Who = Speaker.Cal, Text = "Hm.", Duration = 1.2f });
            k.At(4000, "l8_radio_hint");

            k.Talk("l8_q_scared")
                .Ask(Speaker.June, "Are you scared? Of them?",
                    Conversation.Choice("Every mile.", 3f, "sc_a"),
                    Conversation.Choice("Nope.", 1f, "sc_b"),
                    Conversation.Choice("I'm scared of running out of gas.", 2f, "sc_c"))
                .Line(new DialogueLine { Id = "sc_a", Who = Speaker.June, Text = "Me too. ...It's better, saying it out loud.", Next = "sc_end" })
                .Line(new DialogueLine { Id = "sc_b", Who = Speaker.June, Text = "Liar.", Next = "sc_end" })
                .Line(new DialogueLine { Id = "sc_c", Who = Speaker.June, Text = "That's not what I meant and you know it.", Next = "sc_end" })
                .Line(new DialogueLine { Id = "sc_end", Who = Speaker.Narrator, Text = "Her head drops onto the window. Asleep.", Duration = 3f, MinBond = 35f });
            k.At(5200, "l8_q_scared");

            k.Talk("l8_photo_first")
                .Say(Speaker.June, "Can I keep the photos? For my sketchbook?")
                .Say(Speaker.Cal, "They're your photos.");
            k.On(TriggerKind.Photo, "l8_photo_first", "giant");

            k.Talk("l8_end")
                .Say(Speaker.Cal, "Get some sleep. I'll wake you at the Texas line.")
                .Say(Speaker.June, "Cal?")
                .Say(Speaker.Cal, "Yeah?")
                .Say(Speaker.June, "The Big Dipper's still there.");
            k.On(TriggerKind.LevelEnd, "l8_end");
        }

        /// <summary>The run used when Level 8 is played on its own from the level select.</summary>
        public static RunState StandaloneRun()
        {
            var r = new RunState { VehicleId = VehicleCatalog.Coronet, Fuel = 70f, Scrap = 120, Bond = 26f };
            r.OwnedGear.Add("oil_dropper");
            r.SetFlag("standalone");
            return r;
        }
    }
}
