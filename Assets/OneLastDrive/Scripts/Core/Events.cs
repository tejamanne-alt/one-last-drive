using System.Numerics;

namespace OneLastDrive.Core
{
    public enum SimEventType
    {
        ZombieHit, ZombieKilled, ZombieLatched, ZombieShaken, BloaterExploded, BruteStopped, BruteSmashed,
        CarImpact, WallScrape, Landed, Airborne,
        GangSpawned, GangHit, GangWrecked, Pit, Harpooned,
        BossEntrance, BossTelegraph, BossHooked, BossWeakPointHit, BossWeakPointDestroyed, BossDefeated, BarrelDropped,
        ObstacleBroken, PickupCollected, PickupSpotted,
        GearUsed, GearEmpty, BoostStart, RushFull,
        PartDamaged, PartCritical, FuelLow, FuelEmpty, QuickFix, Flare,
        Checkpoint, SectionStart, Prompt, Line, Choices, ChoiceMade, ConversationEnd,
        PhotoTaken, LandmarkInView, OverlookAvailable, OverlookStop, RadioChanged,
        SalvageAvailable, ComicMoment, BondUp, LevelComplete, LevelFailed,
        BruteSlam, ZombieBlow, DriftStart,
        JuneLook,     // a silent page (SilenceRule): Index 1 she looks up from her sketchbook at a clean drift, -1 she looks away from a crash
        JuneDoodle,   // a silent page: three clean drifts in a row and she draws something in the corner; Index which drawing
        Refuelled,    // the tank filled at a pump stop
        LightsSwitched,   // the headlights switched by the player (LevelDef.LightsRule); Index 1 off, 0 on
        SpanFell,         // a span of a collapsing bridge went down (LevelDef.Collapse); Index which, from 0
        Lightning,        // a flash (LevelDef.LightningEvery); Value the seconds to its thunder; Index which
        Thunder,          // its thunder
        Spotted,          // a searchlight found the car (LevelDef.Searchlights); the Syndicate's trucks are coming
        CarSwapped,       // the car changed mid-page (Overlook.SwapTo); Text the new car's id
    }

    /// <summary>
    /// Something the view should show or play: a ram, a pickup, a line of dialogue. The simulation
    /// appends these each tick and the view drains them.
    /// </summary>
    public struct SimEvent
    {
        public SimEventType Type;
        public Vector3 Position;
        public float Value;     // strength: impact speed, amount, damage
        public int Index;       // entity index, part enum, choice count...
        public string Text;     // line text, prompt, sound-effect word

        public SimEvent(SimEventType type, Vector3 pos, float value = 0f, int index = 0, string text = null)
        {
            Type = type; Position = pos; Value = value; Index = index; Text = text;
        }

        public override string ToString() => Type + (Text != null ? " \"" + Text + "\"" : "") + " v=" + Value.ToString("0.##");
    }

    /// <summary>Big moments that freeze into a split comic panel with hand-lettered sound effects.</summary>
    public enum ComicMoment { BossEntrance, PerfectPit, VehicleReveal, BigRam, BossDefeated, Barricade, Photo }
}
