using OneLastDrive.Core;

namespace OneLastDrive.Game.Audio
{
    /// <summary>Every one-shot sound in the game. All of them are synthesized at startup.</summary>
    public enum SfxKind
    {
        ZombieHit, ZombieSplat, BloaterPop, Crash, BigCrash, Scrape, MetalClank, GlassCrack,
        Pickup, Fuel, Scrap, Part, OilSlick, Caltrops, Smoke, Harpoon, BoostStart, Hook, Explosion,
        Barrel, Fence, Landing, Checkpoint, Fail, BondUp, CameraShutter, RadioStatic,
        UiMove, UiConfirm, UiBack, HoodPop, Horn,
        ZombieGroan, ZombieSnarl, PanelBang,
        Skid,
    }

    /// <summary>Score cues. Battle and Boss are layered: drums, guitar and synth score rise with intensity.</summary>
    public enum MusicMode { None, Title, Battle, Boss, Leisure, SafeStop, Cutscene, Ending }

    /// <summary>One engine voice per car, each its real engine (owner, 3 Dec 2026): see <see cref="EngineProfile"/>.</summary>
    public enum EngineVoice
    {
        Kite, Stallion, Kestrel, Thoroughbred, Stratos, Titan, Ridgeback, Bulwark, Coronet, Wanderer, Volta,
        Chopper, Raider, Buggy, WarRig, Grader, Prelate,
    }

    public static class AudioNames
    {
        public static readonly string[] Stations =
        {
            "KRTE 66 Country", "WSOL Midnight Soul", "KSRF Surf Rock", "Late Night with Dusty",
        };

        /// <summary>The car's own engine; a car with none of its own borrows its class's.</summary>
        public static EngineVoice VoiceFor(VehicleSpec s)
        {
            switch (s?.Id)
            {
                case VehicleCatalog.Kite: return EngineVoice.Kite;
                case VehicleCatalog.Stallion: return EngineVoice.Stallion;
                case VehicleCatalog.Kestrel: return EngineVoice.Kestrel;
                case VehicleCatalog.Thoroughbred: return EngineVoice.Thoroughbred;
                case VehicleCatalog.Stratos: return EngineVoice.Stratos;
                case VehicleCatalog.Titan: return EngineVoice.Titan;
                case VehicleCatalog.Ridgeback: return EngineVoice.Ridgeback;
                case VehicleCatalog.Bulwark: return EngineVoice.Bulwark;
                case VehicleCatalog.Coronet: return EngineVoice.Coronet;
                case VehicleCatalog.Wanderer: return EngineVoice.Wanderer;
                case VehicleCatalog.Volta: return EngineVoice.Volta;
                case VehicleCatalog.SaintsRaider: return EngineVoice.Raider;
                case VehicleCatalog.KingsBuggy: return EngineVoice.Buggy;
                case VehicleCatalog.SaintsTowRig: return EngineVoice.WarRig;
                case VehicleCatalog.KingsGrader: return EngineVoice.Grader;
                case VehicleCatalog.BishopPrelate: return EngineVoice.Prelate;
            }
            switch (s?.Class)
            {
                case VehicleClass.Compact: return EngineVoice.Kite;
                case VehicleClass.Race: return EngineVoice.Stratos;
                case VehicleClass.Semi: return EngineVoice.Titan;
                case VehicleClass.Pickup: return EngineVoice.Ridgeback;
                case VehicleClass.Armored: return EngineVoice.Bulwark;
                case VehicleClass.Cruiser: return EngineVoice.Coronet;
                case VehicleClass.Coach: return EngineVoice.Wanderer;
                case VehicleClass.Electric: return EngineVoice.Volta;
                case VehicleClass.GangBike: return EngineVoice.Chopper;
                case VehicleClass.GangRaider: return EngineVoice.Raider;
                case VehicleClass.BossTowRig: return EngineVoice.WarRig;
                default: return EngineVoice.Stallion;
            }
        }
    }
}
