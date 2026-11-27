namespace OneLastDrive.Core
{
    /// <summary>
    /// June's co-pilot abilities, unlocked by the hidden Bond meter. Bond never locks the story,
    /// it only makes her more useful and the ending warmer.
    /// </summary>
    public static class June
    {
        public const float SpotterBond = 10f;     // calls out ambushes: "Bike on the left!"
        public const float FuelSpotBond = 25f;    // spots fuel and detour signs
        public const float QuickFixBond = 40f;    // one quick-fix repair while driving, per section
        public const float FlareBond = 60f;       // tosses flares to blind pursuers
        public const float MaxBond = 100f;

        public static bool CanSpot(float bond) => bond >= SpotterBond;
        public static bool CanSpotFuel(float bond) => bond >= FuelSpotBond;
        public static bool CanQuickFix(float bond) => bond >= QuickFixBond;
        public static bool CanFlare(float bond) => bond >= FlareBond;

        public static readonly float[] Thresholds = { SpotterBond, FuelSpotBond, QuickFixBond, FlareBond };

        public static string AbilityName(int i)
        {
            switch (i)
            {
                case 0: return "June calls out ambushes";
                case 1: return "June spots fuel and detours";
                case 2: return "June can quick-fix the car while you drive";
                default: return "June tosses flares at pursuers";
            }
        }

        /// <summary>A word for how things stand between them, for the sketchbook journal (never a number).</summary>
        public static string Mood(float bond)
        {
            if (bond < 10f) return "She won't look at you.";
            if (bond < 25f) return "She answers when spoken to.";
            if (bond < 40f) return "She's started asking questions.";
            if (bond < 60f) return "She saves you the window seat.";
            if (bond < 80f) return "She trusts you with the map.";
            return "She draws you in her sketchbook.";
        }
    }
}
