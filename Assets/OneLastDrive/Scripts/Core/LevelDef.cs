using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    public enum LevelType { Battle, Leisure }
    public enum TimeOfDay { Dawn, Morning, Afternoon, GoldenHour, Dusk, Night }
    public enum ZombieType { Shambler, Runner, Bloater, Brute }
    public enum PickupKind { Fuel, Scrap, Battery, SpareTire, FuelLine, FuelCache }
    public enum ObstacleKind { Wreck, Barrier, Roadblock, Pole, Building, Barrel, Rock, Tree, Sign, Pump }

    /// <summary>A model placed beside (or on) the road, in main-road (s, d) coordinates.</summary>
    public sealed class PropPlacement
    {
        public string Model;
        public int Path;            // 0 = main road, otherwise a detour index
        public float S, D;
        public float YawDeg;        // relative to the road direction; 0 = facing along travel
        public float Scale = 1f;
        public bool Collides;
        public ObstacleKind Kind = ObstacleKind.Building;
        public bool Pushable;
        public bool Breakable;
        public float BreakMomentum;  // kg*m/s needed to smash through (roadblocks)
        public string Tag;           // for scripted lookups ("roadblock", "safe_stop")
        public string Text;          // words painted on the road ("words": LevelKit.Words)
        /// <summary>Stands at this height, not on the ground (NaN): a pier's deck and what stands on it, a boat on the
        /// water (page 9). Off the road the ground under a pier is the sea bed.</summary>
        public float Y = float.NaN;
        /// <summary>Leans along the road by this many degrees, nose down, about the road's own right (page 9's pier
        /// sections down the ramp from the bluff, level ones standing up to a metre through the road: 14 Dec 2026).</summary>
        public float PitchDeg;
    }

    public sealed class ZombieGroup
    {
        public ZombieType Type;
        public int Path;
        public float S, D, Radius = 6f;
        public int Count = 6;
        public bool OnRoad = true;   // stand in the road rather than the fields
    }

    public enum GangRole { Bike, Raider }

    public sealed class GangWave
    {
        public float TriggerMainS;
        public List<GangRole> Units = new List<GangRole>();
        public bool FromAhead;       // parked at a roadblock ahead rather than chasing from behind
        public float SpawnGap = 70f; // metres behind (or ahead of) the player
        public string Announce;      // June's ambush call when it spawns
    }

    public sealed class BossDef
    {
        public string VehicleId = VehicleCatalog.SaintsTowRig;
        public float TriggerMainS;
        public float TankHp = 100f, WinchHp = 80f;
        public string Name = "The Tow-Rig";
        public string Intro = "Rust Saints war-rig";
        // A boss brought down only by tail-whips into its back wheels, this many (page 5's grader; 0: the tow-rig's
        // tanks and winch), and the word its fall makes.
        public int Whips;
        public string FallWord = "KA-BLAM!";
        // Bishop's Prelate (pages 8 and 9): heavy, so fast down a grade and clumsy over a crest, and armoured, so a ram
        // doesn't hurt it. It leaves ahead after the Choice's ram (page 8, PedalChoiceDef), or rolls over on the last
        // drift at RollAt metres (page 9; 0: never).
        public bool Heavy;
        public float RollAt;
        public float RamAt;              // page 9: his last ram, when the car passes this metre with him close (0: none)
    }

    /// <summary>
    /// The Choice (docs/NINE_LEVELS.md page 8): at S, Bishop pulls alongside and makes his offer on the radio, and the
    /// Conversation's choice is answered with the pedal: the brake is choice 0 (Cal looks at June), the throttle held to
    /// the floor choice 1 (already answered). When the talk ends, his Prelate rams the car into the barrier on the
    /// right, and is gone ahead.
    /// </summary>
    public sealed class PedalChoiceDef
    {
        public float S;
        public string Conversation;
    }

    /// <summary>
    /// A bridge on the main road (pages 1 and 3: the Skyway over the Calumet, the Chain of Rocks over the Mississippi),
    /// from S0 to S1. The road's own profile is the deck; the land under it lies at the bridge ends' height, carved to
    /// any river below, with nothing held up to the deck. Its piers stand every PierEvery metres; a truss bridge has its
    /// steel girders over the deck, a plain one concrete parapets (LevelKit.Bridge).
    /// </summary>
    public sealed class BridgeDef
    {
        public float S0, S1;
        public float Deck = 1.4f;        // the deck's depth under the road, metres
        public float PierEvery = 36f;
        public bool Truss;
        public string Name;
        public float Ground = float.NaN; // the ground under it, if not its ends' height (a bridge climbing high over flats)
        /// <summary>Its own model, laid section by section under the road (LevelKit.Sections; page 9's timber pier), in
        /// place of the concrete deck, parapets and piers the game draws.</summary>
        public string Model;
        /// <summary>A model bridge's timber railing and lamps (BridgeFrame.Timber), along its left edge (-1) or its right
        /// (1), RailOut metres from the road's middle; 0 none. Page 9's pier model, fitted wide enough to carry the road,
        /// stood its own railing 3 m tall (review of 14 Dec 2026), so the road's sections are its deck alone.</summary>
        public int RailSide;
        public float RailOut;
    }

    /// <summary>
    /// A town's cross street carried over the main road on a bridge at S, square to it (LevelKit.StreetBridge): the
    /// street's blacktop over the deck (TownPlan, RoadSurface.AddStreet), Half either side of its middle as the town's
    /// streets are, a raised walk Walk wide each side, and under it the bridge BridgeFrame.Crossing builds, its piers out
    /// of the drivable corridor. Page 9's Los Angeles River, where every street on both banks stopped dead at the rim
    /// (15 Dec 2026).
    /// </summary>
    public sealed class CrossingDef
    {
        public float S;
        public float Half = 4f;
        public float Walk = 1.8f;
        public string Name;
    }

    /// <summary>
    /// A bridge that falls in behind the car, span by span (docs/NINE_LEVELS.md page 3, "The road eats itself"): from
    /// when the car passes TriggerS the collapse runs along the main road from S0 toward S1 at Speed m/s, starting Lead
    /// metres behind the car, each Span metres of deck going down as it passes. On a fallen span the car goes with it.
    /// In the Panel Run it closes right up behind the car, which is never caught there.
    /// </summary>
    public sealed class CollapseDef
    {
        public float S0, S1, TriggerS;
        public float Span = 40f, Speed = 21f, Lead = 80f;
    }

    /// <summary>
    /// A tornado crossing the road (docs/NINE_LEVELS.md page 4): when the car passes TriggerS, a funnel Radius metres
    /// across starts across the main road at CrossS, from FromD metres off it to the other side, at Speed m/s. Inside
    /// it the car is shoved, lifted and battered, and the dead are taken up.
    /// </summary>
    public sealed class TornadoDef
    {
        public float TriggerS, CrossS;
        public float FromD = -220f, Speed = 11f, Radius = 24f;
    }

    /// <summary>
    /// A fuel stop under siege (docs/NINE_LEVELS.md, page 5): hold DRIFT by the pumps and the car circles them, its tail
    /// clearing the raiders, while June fills the tank. Release to break out. Main-road metres and metres off the road's
    /// middle for the pumps, and how far round them the car circles.
    /// </summary>
    public sealed class DonutDef
    {
        public float S, D;
        public float Radius = 8f;
        public float FillPerSecond = 0.1f;   // of the tank, while circling
        public float Reach = 22f;           // how near the pumps DRIFT starts the circling
    }

    public sealed class PickupDef
    {
        public PickupKind Kind;
        public int Path;
        public float S, D;
        public float Amount;
        public bool Hidden;          // fuel caches off the road: June can spot them
    }

    public sealed class CheckpointDef
    {
        public float MainS;
        public string Name;
    }

    public sealed class Landmark
    {
        public string Id;
        public string Name;
        public int Path;
        public float S, D;
        public float Height = 8f;
        public string JuneLine;      // what she says when the photo is taken
        public string Model;         // usually also placed as a prop
    }

    public sealed class Overlook
    {
        public string Id;
        public float S, D;
        public float Radius = 16f;
        public string Conversation;
        public string Name;
        /// <summary>A fuel pump, not a view: stopped here the car holds while the tank fills (no talk, no looking up at the sky).</summary>
        public bool Pump;
        /// <summary>The car is brought to a stop here whatever the player does (page 7: they hide in the garage).</summary>
        public bool Forced;
        /// <summary>When the stop is over, the car is this one (page 7: the Stratos found in the locked garage).</summary>
        public string SwapTo;
        /// <summary>
        /// While they talk the camera drifts up to the sky (the stargazing stops of the night pages). Not at a hiding place:
        /// page 7's garage stop, a forced one, held the camera on the sky in the Unity check of 1 Dec 2026.
        /// </summary>
        public bool Sky = true;
    }

    /// <summary>
    /// A searchlight sweeping the lanes from a truck (docs/NINE_LEVELS.md page 7, "Hunted"): where it stands (main-road
    /// metres, metres off the road), the middle of its sweep (degrees from the road's way), how far either side it swings
    /// and in how many seconds, how far it reaches and how wide its beam is (half-angle, degrees).
    /// </summary>
    /// <summary>
    /// The watch (docs/NINE_LEVELS.md page 8): the pace, m/s, the page is to be driven at. At each checkpoint June reads
    /// Cal's watch aloud (the story's clock, StartMin minutes past midnight at the start and SpanMin minutes later at
    /// the page's pace by its end), and says whether they're ahead or behind, and more than Slack seconds behind, that
    /// they're losing it. Nothing on the HUD counts down, and a slow run never fails on time (the script: "The game
    /// clock is the story's, not a countdown the player can lose to").
    /// </summary>
    public sealed class WatchDef
    {
        public float Pace, Slack = 25f;
        public int StartMin, SpanMin;
    }

    public sealed class SearchlightDef
    {
        public float S, D, Aim, Sweep = 50f, Period = 9f, Range = 75f, Cone = 9f;
    }

    public sealed class SalvageSpotDef
    {
        public string Id;
        public string VehicleId;
        public int Path;
        public float S, D;
        public float YawDeg = 20f;
        public SalvageCondition? Forced; // story finds can fix the roll
        public PartKind NeededPart = PartKind.Battery;
    }

    public enum TriggerKind
    {
        Distance, LevelStart, FirstZombieKill, FirstGang, BossEntrance, BossDefeated, Checkpoint, LevelEnd,
        LowFuel, HeavyDamage, Photo, RadioPick, Overlook, DetourEntered, Salvage, Timer,
    }

    /// <summary>Starts a conversation (or a single bark) when something happens on the road.</summary>
    public sealed class ScriptTrigger
    {
        public TriggerKind Kind;
        public float MainS;          // for Distance
        public float Seconds;        // for Timer
        public string Key;           // landmark id, detour id...
        public string Conversation;
        public float MinBond = -1f;
        public float MaxBond = 999f;
    }

    public sealed class PromptDef
    {
        public float MainS;
        public string Text;          // uses {ACCEL} {BOOST} {HANDBRAKE} {GEAR} tokens the view maps to glyphs
        public float Duration = 5f;
        public string Id;
    }

    /// <summary>Ground a level's own farm lays round it (LevelKit.Farmstead): lawn, or gravel and cinders.</summary>
    public struct FarmyardDef
    {
        public int Path;
        public float S, D, Radius;
        public bool Lawn;
    }

    /// <summary>One level: the road, what is on it, and the story beats.</summary>
    public sealed class LevelDef
    {
        public int Number;
        public string Title;
        public string Location;
        public string StateName;
        public string Chapter;
        public string PaletteKey;    // view colour key per state
        public LevelType Type;
        public TimeOfDay Time;
        public int Seed = 1;
        public string Music = "battle";

        public TrackNetwork Track;
        public LandDef Land;                 // the country off the road, to the horizon (Land.cs)
        public List<PropPlacement> Props = new List<PropPlacement>();
        public List<FarmyardDef> Farmyards = new List<FarmyardDef>();
        public List<ZombieGroup> Zombies = new List<ZombieGroup>();
        public List<GangWave> Gangs = new List<GangWave>();
        public BossDef Boss;
        public string GangBike = VehicleCatalog.SaintsBike, GangRaider = VehicleCatalog.SaintsRaider;   // whose gang
        public DonutDef Donut;
        // Lights off (page 6): the player switches the headlights, and with them off June names the constellations,
        // these conversations in order, one every few seconds of dark driving.
        public float StartSpeed;   // the page starts in motion, at this many m/s (page 1)
        public bool Wet;           // rain: the road's grip down a sixth, drifts start earlier (page 3); the view rains
        // Lightning sight (page 4): the storm's dark broken by lightning every LightningEvery seconds or so (the view
        // lights the plain for a flash), thunder after it, June counting the seconds between.
        public float LightningEvery;
        public List<TornadoDef> Tornadoes = new List<TornadoDef>();
        // Hunted (page 7): searchlights sweeping the lanes, and the shadows of walls to hide in (x main-road metres, y off
        // the road, z radius). Caught in a beam and not hidden, the alarm rises; full, the Syndicate's trucks come.
        public List<SearchlightDef> Searchlights = new List<SearchlightDef>();
        public WatchDef Watch;                     // page 8: time itself is the enemy
        public PedalChoiceDef Pedal;               // page 8: the Choice, answered with the pedal
        public float HandOffS;                     // page 9: from here June holds the wheel (0: never)
        public List<Vector3> Shadows = new List<Vector3>();
        // The light changing along the road (page 7's first light): from LookFromS to LookToS the view eases from the
        // page's own look to this one.
        public string LookTo;
        public TimeOfDay LookToTime;
        public float LookFromS, LookToS;
        public CollapseDef Collapse;
        public bool LightsRule;
        public List<string> StarTalk = new List<string>();
        public List<BridgeDef> Bridges = new List<BridgeDef>();
        public List<CrossingDef> Crossings = new List<CrossingDef>();
        public List<PickupDef> Pickups = new List<PickupDef>();
        public List<CheckpointDef> Checkpoints = new List<CheckpointDef>();
        public List<Landmark> Landmarks = new List<Landmark>();
        public List<Overlook> Overlooks = new List<Overlook>();
        public List<SalvageSpotDef> Salvage = new List<SalvageSpotDef>();
        public List<ScriptTrigger> Triggers = new List<ScriptTrigger>();
        public List<PromptDef> Prompts = new List<PromptDef>();
        public Dictionary<string, Conversation> Conversations = new Dictionary<string, Conversation>();
        public BarkBank Barks = new BarkBank();

        /// <summary>Filmed from behind and steered by the player, or side-on with the wheel steered for them (SideView.cs).</summary>
        public ViewStyle View = ViewStyle.Chase;
        public bool SideOn => View == ViewStyle.Side;

        public string ForcedVehicle;         // the level is driven in this car (Coronet under the stars)
        public bool JuneFrontSeat;
        public bool RoofDown;
        public float MinStartFuel = 50f;
        public float EndMainS;               // reaching this distance completes the level
        /// <summary>
        /// How far the main road runs on past EndMainS. The outros are drawn where the page ends, looking on down the road
        /// (CutscenePlayer's road_ahead, 60 m out from 6 m up, and car_rear): at 40 m the asphalt stopped in the land in
        /// frame and page 3's bridge in the air (preview of the outros at End, 15 Dec 2026). At 500 m its end lies a few
        /// pixels under the horizon, in the haze; page 5's return leg would cross its own road at 540 m. Page 9 alone
        /// ends where its pier does (docs/LEARNINGS.md E16).
        /// </summary>
        public const float RunOut = 500f;
        /// <summary>The page's last stretch, into its colour-script frame (Pages.cs); null: no Panel Run.</summary>
        public PanelRunDef Panel;
        /// <summary>How long the page's best drift has to be, seconds, for the Ink tick (Pages.cs).</summary>
        public float InkSeconds = 2.5f;
        /// <summary>
        /// The page's bent rule of silence (page 2, docs/NINE_LEVELS.md): no talk, no radio, no music, the HUD cut to
        /// the fuel needle; June answers the driving instead (SilenceRule).
        /// </summary>
        public bool Silent;
        /// <summary>The tank holds at most this when the page starts (its fuel reason: page 2 starts nearly dry).</summary>
        public float MaxStartFuel = 9999f;
        /// <summary>Authored camera shots held for a few seconds at marked metres (Pages.cs, ShotDef).</summary>
        public List<ShotDef> Shots = new List<ShotDef>();
        public string SafeStopName;
        public string IntroCaption;
        public List<string> RadioStations = new List<string>();

        public bool IsLeisure => Type == LevelType.Leisure;

        public float ZombieSpeedMul => Time == TimeOfDay.Night ? 1.35f : (Time == TimeOfDay.Dusk || Time == TimeOfDay.GoldenHour ? 1.1f : 1f);
        public float ZombieCountMul => Time == TimeOfDay.Dawn ? 0.7f : (Time == TimeOfDay.Night ? 1.2f : 1f);
        public bool HeadlightsOn => Time == TimeOfDay.Night || Time == TimeOfDay.Dusk;

        public Vector3 WorldAt(int path, float s, float d, float lift = 0f) => Track.Paths[path].WorldAt(s, d, lift);

        /// <summary>
        /// Takes out the props standing between the Panel Run's camera and the road, from just before the run to the
        /// end: off the road on the camera's side, nearer the road than the camera (owner's rule: nothing may block the
        /// view of the road). On the road itself they stay. (Page 9's boulevard palms stood 9 m from the camera, a trunk
        /// across the whole frame: 14 Dec 2026.) LevelRegistry.Build calls it on every page.
        /// </summary>
        public void ClearPanelView()
        {
            if (Panel == null) return;
            var main = Track.Main;
            float edge = main.HalfWidth + main.Shoulder;
            Props.RemoveAll(p => p.Path == 0 && p.S > Panel.StartS - 40f && System.Math.Sign(p.D) == Panel.Side
                                 && System.Math.Abs(p.D) > edge && System.Math.Abs(p.D) < edge + Panel.Distance);
        }
    }
}
