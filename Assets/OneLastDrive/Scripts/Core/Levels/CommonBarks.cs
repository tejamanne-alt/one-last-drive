namespace OneLastDrive.Core.Levels
{
    /// <summary>
    /// Barks every battle level shares. June's lines get warmer as Bond grows: at low Bond she is
    /// flat and sullen, later she is the spotter who saves your life.
    /// </summary>
    public static class CommonBarks
    {
        public static void AddTo(BarkBank b)
        {
            b.Add("zombie_on_car", Speaker.June, "There's one ON the car!")
             .Add("zombie_on_car", Speaker.Cal, "Hitchhiker. Hold on.")
             .Add("zombie_on_car", Speaker.June, "Swerve! Shake it off!", 20f)
             .Add("zombie_on_car", Speaker.June, "It's looking at me through the window!", -1f, 30f);

            b.Add("brute_stopped", Speaker.Cal, "Big one. Back up and hit it with a boost.")
             .Add("brute_stopped", Speaker.June, "That one is HUGE!")
             .Add("brute_stopped", Speaker.June, "Back up! Back up!", 20f);

            b.Add("bloater_hit", Speaker.June, "Yuck! That's so gross.")
             .Add("bloater_hit", Speaker.Cal, "Note to self: not the swollen ones.")
             .Add("bloater_hit", Speaker.June, "I told you not the fat one!", 15f);

            b.Add("gang_wrecked", Speaker.Cal, "One less Saint.")
             .Add("gang_wrecked", Speaker.Cal, "Scrap's scrap.")
             .Add("gang_wrecked", Speaker.June, "Got him!", 20f)
             .Add("gang_wrecked", Speaker.June, "...Is he okay?", -1f, 20f);

            b.Add("pit", Speaker.Cal, "Textbook.")
             .Add("pit", Speaker.June, "Wow.")
             .Add("pit", Speaker.June, "Do that again!", 25f);

            b.Add("heavy_damage", Speaker.June, "Is the car supposed to sound like that?")
             .Add("heavy_damage", Speaker.Cal, "She's hurting. Need a garage soon.")
             .Add("heavy_damage", Speaker.June, "There's smoke! Cal, there's smoke!", 20f);

            b.Add("low_fuel", Speaker.Cal, "Fuel's getting low.")
             .Add("low_fuel", Speaker.June, "Needle's almost on E. I'll look for cans.", 25f);
            b.Add("out_of_fuel", Speaker.Cal, "Running on fumes...")
             .Add("out_of_fuel", Speaker.June, "Why are we slowing down?");

            b.Add("ambush_low_bond", Speaker.June, "...There's someone behind us.")
             .Add("ambush_low_bond", Speaker.June, "Cars. Whatever.");
            b.Add("bikes_behind", Speaker.June, "Bikes! Coming up behind!")
             .Add("bikes_behind", Speaker.June, "Motorcycles! Bike on the left!")
             .Add("bikes_behind", Speaker.June, "Bikes on both sides, Cal!", 25f);
            b.Add("raiders_behind", Speaker.June, "Car behind us! It's got spikes!")
             .Add("raiders_behind", Speaker.June, "Spiky car! Right behind us!");
            b.Add("ambush_ahead", Speaker.June, "People at the barricade!")
             .Add("ambush_ahead", Speaker.Cal, "Roadblock. Saints.");

            b.Add("brute_ahead", Speaker.June, "Big one ahead!")
             .Add("brute_ahead", Speaker.June, "That one's huge! Go fast or go around!", 25f);
            b.Add("bloater_ahead", Speaker.June, "Don't hit the fat one!")
             .Add("bloater_ahead", Speaker.June, "Swollen one on the road! Push a car into it!", 30f);

            b.Add("fuel_left", Speaker.June, "Gas can, on the left!")
             .Add("fuel_left", Speaker.June, "Fuel! Left side!");
            b.Add("fuel_right", Speaker.June, "Gas can, on the right!")
             .Add("fuel_right", Speaker.June, "Fuel! Right side!");
            b.Add("detour", Speaker.June, "There's a sign. That way could have fuel.")
             .Add("detour", Speaker.June, "Detour sign! Riskier, but I bet there's gas.");

            b.Add("quickfix", Speaker.June, "Hold it steady, I can reach the wires!")
             .Add("quickfix", Speaker.June, "Fixed it! I think. Don't hit anything.");
            b.Add("flare", Speaker.June, "Eat flare!")
             .Add("flare", Speaker.June, "Close your eyes, bad guys!");

            b.Add("found_battery", Speaker.Cal, "A battery. Could wake up a dead car.");
            b.Add("found_cache", Speaker.June, "Jackpot! Somebody hid gas here.");
            b.Add("radio_pick", Speaker.June, "Surf rock. Obviously.")
             .Add("radio_pick", Speaker.June, "This one. The guitars sound like waves.");

            b.Add("boss_hook", Speaker.June, "The hook! It's swinging the hook!")
             .Add("boss_hook", Speaker.Cal, "Don't tailgate the tow truck.");
            b.Add("boss_barrels", Speaker.June, "Barrels!")
             .Add("boss_barrels", Speaker.Cal, "Watch the barrels.");
            b.Add("boss_ram", Speaker.June, "It's coming at us!")
             .Add("boss_ram", Speaker.Cal, "Here it comes. Brace.");
            b.Add("boss_blade", Speaker.June, "The blade! Drop back by its wheels!")
             .Add("boss_blade", Speaker.Cal, "Blade's coming out. Ease off.");
            b.Add("boss_ripper", Speaker.June, "It's tearing up the road at us!")
             .Add("boss_ripper", Speaker.Cal, "Don't sit behind the claws.");
            b.Add("boss_hooked", Speaker.June, "We're hooked! Do something!")
             .Add("boss_hooked", Speaker.Cal, "Hang on!");
            b.Add("boss_tank_down", Speaker.Cal, "One tank down.")
             .Add("boss_tank_down", Speaker.June, "Now the other side!", 10f);
            b.Add("boss_winch_down", Speaker.Cal, "No more hook.")
             .Add("boss_winch_down", Speaker.June, "You broke its hook arm!", 15f);
        }
    }
}
