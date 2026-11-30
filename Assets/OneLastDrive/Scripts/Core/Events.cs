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
