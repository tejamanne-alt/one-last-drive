using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Page 6, "Lights off": the caprock near Adrian, Texas, Saturday 22:15, the night of the new moon (docs/NINE_LEVELS.md;
    /// owner, 30 Nov 2026: "get the best"). Roof down in the Coronet Skyliner, calm throughout: no fail state, a minimal
    /// HUD, the goals optional (photos, fuel caches, the radio, the overlook). It was Level 8, Under the Stars.
    /// <list type="bullet">
    /// <item>The bent rule, lights off (LevelDef.LightsRule): with the headlights off the sky fills with stars and June
    /// names the constellations, one every few seconds of dark driving; each she names stays in her sketchbook. The road
    /// is lit by starlight and the dash: slower and harder to read. Lights back on for the twisty bits.</item>
    /// <item>The barn (0 - 1200): the Coronet, a Ready find in a barn by the road. Roof down.</item>
    /// <item>The plain (1200 - 3440): long straights over the high plain for driving dark, and its landmarks to
    /// photograph.</item>
    /// <item>The caprock (3440 - 4600): the overlook on the escarpment's edge, where Cal teaches June to change gear in
    /// the empty car park and then sleeps an hour while she keeps watch; then the switchbacks down off the caprock.</item>
    /// <item>The Panel Run (4600 - 5200): dark, side-on and wide as in frame 5, the Milky Way rising from the right-hand
    /// horizon over the mesas. The headlights come on by themselves for the frame.</item>
    /// </list>
    /// The road ends heading south-west, so the panel's camera looks south-east, where the night sky's Milky Way stands
    /// from the horizon (NightSky, the night look's SkyTurn): low on the right, up and out of the frame on the left.
    /// </summary>
    public static class Level06Caprock
    {
        public const float End = 5200f;
        public const float PanelStart = 4600f;
        public const float OverlookS = 3440f;

        public static readonly string[] Stations =
        {
            "KRTE 66 Country", "WSOL Midnight Soul", "KSRF Surf Rock", "Late Night with Dusty",
        };

        public static LevelDef Build()
        {
            var def = new LevelDef
            {
                Number = 6,
                Title = "Lights off",
                Location = "The caprock, Adrian, Texas",
                StateName = "Texas",
                Chapter = "Act II: Trusting",
                PaletteKey = "oklahoma_night",     // the night plains look (L7's), new moon and all
                Type = LevelType.Leisure,
                Time = TimeOfDay.Night,
                Seed = 606,
                Music = "radio",
                ForcedVehicle = VehicleCatalog.Coronet,
                JuneFrontSeat = true,
                RoofDown = true,
                MinStartFuel = 60f,
                EndMainS = End,
                IntroCaption = "Adrian, Texas. Saturday, 22:15.",
                LightsRule = true,
                // The moon eased round over the switchbacks, after the long lens at 3,700, from behind the car on the
                // drive north to behind the panel camera for frame 5 (Palette's "caprock_panel"; Unity tour4, 14 Dec 2026).
                LookTo = "caprock_panel", LookToTime = TimeOfDay.Night, LookFromS = 3900f, LookToS = 4400f,
            };
            def.RadioStations.AddRange(Stations);

            // ---------------- the road: the barn, the high plain, the caprock's edge, the switchbacks down, the run west
            var b = new RoadBuilder("route66_caprock", Vector2.Zero, -25f, 40f);   // starting up on the caprock
            b.Straight(400)                                                  // out of the barn's yard
             .Bend(30f, 200f).Straight(300).Bend(-30f, 200f).Straight(500)   // (1200) the plain: long, for driving dark
             .Bend(25f, 250f).Straight(600)
             .Bend(-45f, 180f).Straight(1140)                                // (3400) to the caprock's edge
             .Straight(80)                                                   // the overlook
             .Bend(-150f, 32f).Straight(90).Bend(150f, 30f).Straight(90).Bend(-150f, 32f)   // the switchbacks down
             .Straight(150).Bend(60f, 90f)
             .Straight(End + LevelDef.RunOut - 4149f);                                   // (4149) the run south-west, into frame 5
            b.ElevationAt(0, 40f).ElevationAt(700, 42f).ElevationAt(1300, 47f).ElevationAt(1900, 43f).ElevationAt(2500, 48f)
             .ElevationAt(3100, 44f).ElevationAt(3479, 44f)
             .ElevationAt(3563, 36f).ElevationAt(3653, 29f).ElevationAt(3732, 21f).ElevationAt(3822, 13f).ElevationAt(3905, 6f)
             .ElevationAt(4149, 1f).ElevationAt(End + LevelDef.RunOut, 0f);
            var main = b.Build();
            main.HalfWidth = 4.2f;
            main.Shoulder = 3f;
            main.BoundsHalfWidth = 24f;
            main.Label = "Route 66";
            var track = new TrackNetwork { TerrainSeed = 66, ScenicHillHeight = 6f, OffroadBumpiness = 0.12f };
            track.AddMain(main);
            def.Track = track;
            // The Llano Estacado's eastern edge: wheat, pasture and red soil on the section lines up top, the caprock
            // falling away to the plain below, mesas off on the horizon.
            def.Land = new LandDef
            {
                Style = LandStyle.RedPlains,
                Seed = 6,
                GridAngleDeg = 2f,
                Relief = 6f,
                FarmChance = 0.3f,
                TreeLines = 0.1f,
                WindFarm = true,
                ButteHeight = 50f,
                // Frame 5's two mesas, under the Milky Way: where the panel's camera looks, south-east.
                MesasFrom = 100f, MesasTo = 170f,
                // The caprock's edge (14 Dec 2026): the high plain the road crosses ends at a rim by the overlook, and the
                // escarpment falls 43 m west-south-west to the plain the run ends on, its buttes out on the plain.
                ScarpFrom = 3479f, ScarpTo = 4149f, ScarpFacing = 250f,
            };

            var k = new LevelKit(def, 6606);

            // ---------------- the barn (0 - 1200): where the Coronet waited
            k.Building("barn", 70, -34f);
            k.Prop("windmill", 40, -24f, 25f);
            k.Prop("hay_bale", 95, -22f, 30f, false);
            k.Prop("oil_drum", 60, -20f, 0f);
            k.Poles(30, 3400, 52f, 11f);
            k.Fences(100, 3400, -15f, 0.35f);
            k.Fences(400, 3400, 15.5f, 0.45f);
            k.Trees(0, 3400, -20f, -60f, 16);
            k.Trees(0, 3400, 20f, 60f, 12);
            k.Shields(150, 4600, 900f, 7.2f);
            k.Wrecks(500, 3300, 4, 0.08f, 0.2f);

            // ---------------- the plain (1200 - 3440): its landmarks
            k.Prop("roadside_giant", 1300, 26f, -100f);
            // The Wrench Giant stands on the forecourt of the filling station he advertised, long shut.
            k.Building("gas_station", 1338, 38f);
            k.Prop("wreck_vintage", 1362, 27f, -75f);
            def.Landmarks.Add(new Landmark { Id = "giant", Name = "The Wrench Giant", S = 1300, D = 26f, Height = 9f, Model = "roadside_giant",
                JuneLine = "He looks lonely. Now he's in my book." });
            k.Prop("grain_elevator", 2150, -46f, 0f);
            def.Landmarks.Add(new Landmark { Id = "elevator", Name = "Grain elevator", S = 2150, D = -46f, Height = 30f, Model = "grain_elevator",
                JuneLine = "It's like a castle for corn." });
            k.Prop("radio_tower", 2700, 120f, 0f);
            def.Landmarks.Add(new Landmark { Id = "tower", Name = "Radio tower", S = 2700, D = 120f, Height = 40f, Model = "radio_tower",
                JuneLine = "It's still blinking. Like it's talking to someone." });
            for (int i = 0; i < 5; i++) k.Prop("windmill", 3050 + i * 26f, -28f - i * 9f, 15f * i);
            def.Landmarks.Add(new Landmark { Id = "windmills", Name = "Windmills", S = 3100, D = -45f, Height = 12f, Model = "windmill",
                JuneLine = "Still turning. Nobody told them." });
            k.Pickup(PickupKind.FuelCache, 1650, -30f, 30f, 0, true);
            k.Pickup(PickupKind.Fuel, 2100, 5.5f, 10f);
            k.Pickup(PickupKind.Scrap, 2900, 9f, 15f);
            // A few of the dead, far out in the fields. They don't come for you tonight.
            k.Horde(ZombieType.Shambler, 2100, -45f, 4, 8f, false);
            k.Horde(ZombieType.Shambler, 3300, 55f, 3, 6f, false);

            // ---------------- the caprock (3440 - 4600): the overlook on its edge, the switchbacks down
            k.Prop("overlook_sign", OverlookS - 45f, 8.5f, -10f);
            def.Overlooks.Add(new Overlook { Id = "caprock", Name = "Caprock Overlook", S = OverlookS, D = 13f, Radius = 16f, Conversation = "l6_overlook" });
            // The dead moving far off on the plain below, which June watches while Cal sleeps.
            k.Horde(ZombieType.Shambler, 3700, 70f, 5, 10f, false);
            k.Horde(ZombieType.Shambler, 4400, -80f, 6, 10f, false);
            k.Pickup(PickupKind.FuelCache, 4300, 25f, 30f, 0, true);
            k.Checkpoint(1200, "The plain");
            k.Checkpoint(3400, "The caprock");
            // A crane up to the stars at the overlook is the overlook's own camera (DriveSession); a long lens on the
            // switchbacks from below.
            def.Shots.Add(new ShotDef { MainS = 3700f, Kind = ShotKind.LongLens, Seconds = 4f });

            // ---------------- the end: frame 5
            k.Trees(4150, End + LevelDef.RunOut, -25f, -70f, 6, true);
            def.Panel = new PanelRunDef
            {
                StartS = PanelStart,
                Frame = "frame5",
                Caption = "The caprock, Texas. Saturday, 22:15",
                Side = 1,
                // Frame 5's camera: low (1.3 m), wide (36 degrees of height on the phone's wider screen), the car a little
                // left of the middle with its headlights on the road ahead, the sky above two thirds of the frame.
                Distance = 14f,
                Height = 1.3f,
                HFov = 70f,
                CarX = 0.44f,
                CarLow = 0.17f,
                StartX = 0.3f,
                Who = Speaker.June,
            };

            k.Prompt(40, "Tonight: {LIGHTS} turns the headlights off. The stars come out, and June starts talking.", 7f);
            k.Prompt(600, "{RADIO} changes the station. Hold it to let June pick. {PHOTO} for the landmarks.", 6f);
            k.Prompt(3200, "The caprock's edge ahead. Pull over and stop at the overlook.", 6f);
            k.Prompt(3480, "Switchbacks down. Lights on for these.", 4f);

            Stars(def, k);
            CommonBarks.AddTo(def.Barks);
            Story(def, k);
            k.ClearBends();
            return def;
        }

        /// <summary>June names the constellations, one by one, while the lights are off (LevelDef.StarTalk).</summary>
        private static void Stars(LevelDef def, LevelKit k)
        {
            k.Talk("l6_star_dipper")
             .Act("constellation:Big Dipper", Speaker.June, "That's the Big Dipper. Follow the two end stars up and you find Polaris.")
             .Say(Speaker.June, "Mom said if you can find Polaris, you're never really lost.");
            k.Talk("l6_star_cass")
             .Act("constellation:Cassiopeia", Speaker.June, "That W is Cassiopeia. A queen who bragged too much.")
             .Say(Speaker.Cal, "Sounds like a Rust Saint.");
            k.Talk("l6_star_cygnus")
             .Act("constellation:Cygnus", Speaker.June, "That big cross is Cygnus, the swan. It flies right down the Milky Way.");
            k.Talk("l6_star_lyra")
             .Act("constellation:Lyra", Speaker.June, "And the bright one by it is Vega. In Lyra. It's a harp.");
            k.Talk("l6_star_yours")
             .Ask(Speaker.June, "Your turn. Name one.",
                Conversation.Choice("That one. The Kite.", 3f, "co_s"),
                Conversation.Choice("I don't know any.", 2f, "co_n"),
                Conversation.Choice("The one that matters says Santa Monica.", 1f, "co_m"))
             .Line(new DialogueLine { Id = "co_s", Who = Speaker.June, Text = "You named a constellation after a car?", Next = "co_s2" })
             .Line(new DialogueLine { Id = "co_s2", Who = Speaker.Cal, Text = "Somebody had to. See the tail?", Next = "co_s3", SetFlag = "named_kite", Action = "constellation:Kite" })
             .Line(new DialogueLine { Id = "co_s3", Who = Speaker.June, Text = "...Okay. That's actually a good one.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_n", Who = Speaker.June, Text = "Then I'll teach you all of them. We've got a thousand miles.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_m", Who = Speaker.June, Text = "That's a sign, not a star.", Next = "co_end" })
             .Line(new DialogueLine { Id = "co_end", Who = Speaker.Narrator, Text = "Every star she names stays in her sketchbook.", Duration = 2.5f });
            def.StarTalk.AddRange(new[] { "l6_star_dipper", "l6_star_cass", "l6_star_cygnus", "l6_star_lyra", "l6_star_yours" });
        }

        private static void Story(LevelDef def, LevelKit k)
        {
            k.Talk("l6_intro")
                .Say(Speaker.June, "It was just sitting in the barn. With the key in.")
                .Say(Speaker.Cal, "Somebody's last good idea. Roof's down. Figured you'd want to see.")
                .Say(Speaker.June, "...It's cold.")
                .Say(Speaker.Cal, "Blanket in the back.");
            k.On(TriggerKind.LevelStart, "l6_intro");

            k.Talk("l6_q_family")
                .Ask(Speaker.June, "Do you have a family?",
                    Conversation.Choice("I did.", 3f, "fa_a"),
                    Conversation.Choice("That's not your business.", 0f, "fa_b"),
                    Conversation.Choice("I showed you the photo.", 2f, "fa_c"))
                .Line(new DialogueLine { Id = "fa_a", Who = Speaker.June, Text = "Oh." })
                .Line(new DialogueLine { Who = Speaker.Cal, Text = "Long story. Bad ending." })
                .Line(new DialogueLine { Who = Speaker.June, Text = "Mine too.", Next = "fa_end", SetFlag = "told_family" })
                .Line(new DialogueLine { Id = "fa_b", Who = Speaker.June, Text = "Fine. Sorry I asked.", Next = "fa_end" })
                .Line(new DialogueLine { Id = "fa_c", Who = Speaker.June, Text = "Lily. I remember.", Next = "fa_end" })
                .Line(new DialogueLine { Id = "fa_end", Who = Speaker.Narrator, Text = "The engine hums. The plain goes by.", Duration = 2.5f });
            k.At(900, "l6_q_family");

            k.Talk("l6_q_blood")
                .Ask(Speaker.June, "Dr. Kessler says my blood is special. Does that make me a medicine or a person?",
                    Conversation.Choice("A person. Always a person.", 4f, "bl_a", "june_person"),
                    Conversation.Choice("Both, kid. That's a lot to carry.", 3f, "bl_b"),
                    Conversation.Choice("Right now you're a passenger.", 1f, "bl_c"))
                .Line(new DialogueLine { Id = "bl_a", Who = Speaker.June, Text = "...Okay. Good.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_b", Who = Speaker.June, Text = "It's heavy. Like a backpack full of rocks.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_c", Who = Speaker.June, Text = "That's not an answer.", Next = "bl_end" })
                .Line(new DialogueLine { Id = "bl_end", Who = Speaker.Narrator, Text = "Somewhere a coyote calls. Or something like one.", Duration = 3f });
            k.At(2450, "l6_q_blood");

            // The overlook (docs/NINE_LEVELS.md page 6): the gear lesson in the empty car park, then Cal sleeps for the
            // first time since Pontiac, and June keeps watch under the whole sky. The game's quietest moment.
            var o = k.Talk("l6_overlook");
            o.HoldCar = true;
            o.Interruptible = false;
            o.Say(Speaker.Cal, "Empty car park. Come here. Sit on my knee.")
             .Say(Speaker.June, "I can't drive. I'm ten.")
             .Say(Speaker.Cal, "You're not driving. You're changing gear. Clutch in. Now. Second.")
             .Say(Speaker.June, "It crunched!")
             .Say(Speaker.Cal, "Everybody's first one crunches.")
             .Ask(Speaker.June, "Can I do third?",
                Conversation.Choice("Go on.", 3f, "ge_a"),
                Conversation.Choice("Tomorrow.", 1f, "ge_b"),
                Conversation.Choice("Not a chance.", 0f, "ge_c"))
             .Line(new DialogueLine { Id = "ge_a", Who = Speaker.June, Text = "...It didn't crunch. Cal, it didn't crunch!", Next = "ge_sleep", SetFlag = "june_gears" })
             .Line(new DialogueLine { Id = "ge_b", Who = Speaker.June, Text = "You always say tomorrow.", Next = "ge_sleep" })
             .Line(new DialogueLine { Id = "ge_c", Who = Speaker.June, Text = "Fine. Be like that.", Next = "ge_sleep" })
             .Line(new DialogueLine { Id = "ge_sleep", Who = Speaker.Cal, Text = "Five minutes. Wake me if anything moves." })
             .Line(new DialogueLine { Who = Speaker.Narrator, Text = "It's an hour. June keeps watch. The whole sky, and the dead moving far off on the plain.", Duration = 5f, Action = "look_up" })
             .Line(new DialogueLine { Who = Speaker.Cal, Text = "...How long was I out?" })
             .Line(new DialogueLine { Who = Speaker.June, Text = "Fifty-eight minutes. I counted the stars. I lost count.", Action = "stars_fade" });

            k.Talk("l6_end")
                .Say(Speaker.Cal, "Glenrio's ahead. New Mexico. The clocks go back an hour.")
                .Say(Speaker.June, "We get an hour back?")
                .Say(Speaker.Cal, "We get it back. We don't get to keep it.");
            k.On(TriggerKind.LevelEnd, "l6_end");

            k.Talk("l6_photo_first")
                .Say(Speaker.June, "Can I keep the photos? For my sketchbook?")
                .Say(Speaker.Cal, "They're your photos.");
            k.On(TriggerKind.Photo, "l6_photo_first", "giant");
        }

        /// <summary>The run used when page 6 is played on its own from the level select.</summary>
        public static RunState StandaloneRun()
        {
            var r = new RunState { VehicleId = VehicleCatalog.Coronet, Fuel = 70f, Scrap = 120, Bond = 26f };
            r.OwnedGear.Add("oil_dropper");
            r.SetFlag("standalone");
            return r;
        }
    }
}
