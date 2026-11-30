namespace OneLastDrive.Game.Audio
{
    /// <summary>Every one-shot sound in the game. All of them are synthesized at startup.</summary>
    public enum SfxKind
    {
        ZombieHit, ZombieSplat, BloaterPop, Crash, BigCrash, Scrape, MetalClank, GlassCrack,
        Pickup, Fuel, Scrap, Part, OilSlick, Caltrops, Smoke, Harpoon, BoostStart, Hook, Explosion,
        Barrel, Fence, Landing, Checkpoint, Fail, BondUp, CameraShutter, RadioStatic,
        UiMove, UiConfirm, UiBack, HoodPop, EngineStart, Horn,
        ZombieGroan, ZombieSnarl, PanelBang,
        Skid,
    }

    /// <summary>Score cues. Battle and Boss are layered: drums, guitar and synth score rise with intensity.</summary>
    public enum MusicMode { None, Title, Battle, Boss, Leisure, SafeStop, Cutscene, Ending }

    /// <summary>One engine voice per vehicle class.</summary>
    public enum EngineVoice { Muscle, Race, Truck, Pickup, Armored, Cruiser, Coach, Electric, Bike, Compact }

    public static class AudioNames
    {
        public static readonly string[] Stations =
        {
            "KRTE 66 Country", "WSOL Midnight Soul", "KSRF Surf Rock", "Late Night with Dusty",
        };

        public static EngineVoice VoiceFor(OneLastDrive.Core.VehicleClass c)
        {
            switch (c)
            {
                case OneLastDrive.Core.VehicleClass.Muscle: return EngineVoice.Muscle;
                case OneLastDrive.Core.VehicleClass.Compact: return EngineVoice.Compact;
                case OneLastDrive.Core.VehicleClass.Race: return EngineVoice.Race;
                case OneLastDrive.Core.VehicleClass.Semi: return EngineVoice.Truck;
                case OneLastDrive.Core.VehicleClass.Pickup: return EngineVoice.Pickup;
                case OneLastDrive.Core.VehicleClass.Armored: return EngineVoice.Armored;
                case OneLastDrive.Core.VehicleClass.Cruiser: return EngineVoice.Cruiser;
                case OneLastDrive.Core.VehicleClass.Coach: return EngineVoice.Coach;
                case OneLastDrive.Core.VehicleClass.Electric: return EngineVoice.Electric;
                case OneLastDrive.Core.VehicleClass.GangBike: return EngineVoice.Bike;
                case OneLastDrive.Core.VehicleClass.BossTowRig: return EngineVoice.Truck;
                default: return EngineVoice.Muscle;
            }
        }
    }
}
