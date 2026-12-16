using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    public enum LevelOutcome { Running, Complete, Failed }

    /// <summary>Everything the player can press this tick.</summary>
    public struct PlayerCommands
    {
        public DriveInput Drive;
        public bool UseGear, CycleGear, QuickFix, Flare, Photo, RadioNext, AskJuneRadio, SkipLine, Lights;
        public bool Drift;   // DRIFT pressed since the last step (a tap held only between two steps still counts: DriftCue)
        public int Choice; // -1 = none

        public static PlayerCommands None => new PlayerCommands { Choice = -1 };
    }

    /// <summary>What has already happened in this level, so a checkpoint restart does not replay it.</summary>
    public sealed class LevelProgress
    {
        public HashSet<int> CollectedPickups = new HashSet<int>();
        public HashSet<int> FiredTriggers = new HashSet<int>();
        public HashSet<int> FiredWaves = new HashSet<int>();
        public HashSet<int> FiredPrompts = new HashSet<int>();
        public HashSet<int> BrokenProps = new HashSet<int>();
        public HashSet<string> UsedOverlooks = new HashSet<string>();
        public HashSet<string> Called = new HashSet<string>();
        public List<SalvageFind> Finds;
        public bool BossDefeated;
        public int CheckpointIndex = -1;
        // The page's score so far (PageScore): kept through a restart from a checkpoint.
        public float BestDrift;
        public bool JuneHurt, JuneHeard;
        public int Doodles;   // a silent page: drawings June has made in the corner (SilenceRule)
        public int StarsNamed;   // a lights-off page: constellations June has named (LevelDef.StarTalk)
        public float WatchAt;    // the watch (page 8): the page's time when the last checkpoint was taken

        public LevelProgress Clone()
        {
            var p = new LevelProgress
            {
                CollectedPickups = new HashSet<int>(CollectedPickups),
                FiredTriggers = new HashSet<int>(FiredTriggers),
                FiredWaves = new HashSet<int>(FiredWaves),
                FiredPrompts = new HashSet<int>(FiredPrompts),
                BrokenProps = new HashSet<int>(BrokenProps),
                UsedOverlooks = new HashSet<string>(UsedOverlooks),
                Called = new HashSet<string>(Called),
                BossDefeated = BossDefeated,
                CheckpointIndex = CheckpointIndex,
                BestDrift = BestDrift,
                JuneHurt = JuneHurt,
                JuneHeard = JuneHeard,
                Doodles = Doodles,
                StarsNamed = StarsNamed,
                WatchAt = WatchAt,
            };
            if (Finds != null)
            {
                p.Finds = new List<SalvageFind>();
                foreach (var f in Finds) p.Finds.Add(f.Clone());
            }
            return p;
        }
    }

    /// <summary>
    /// One stretch of road being driven: the car, the dead, the gangs, fuel, scrap, June and the
    /// story beats. Pure C#, fixed timestep, deterministic for a given seed and input stream. The
    /// Unity side only renders it and feeds it input.
    /// </summary>
    public sealed class LevelSim
    {
        public const float FixedDt = 1f / 60f;

        public readonly LevelDef Def;
        public readonly TrackNetwork Track;
        public RunState Run;
        public VehicleBody Player;
        public VehicleMods Mods;
        public readonly ZombieSystem Zombies;
        public readonly GangSystem Gangs;
        public readonly BossSystem BossSys;
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly DialogueRunner Dialogue = new DialogueRunner();
        public readonly List<SimEvent> Events = new List<SimEvent>(64);
        public LevelProgress Progress;

        private readonly SideSteer _sideSteer = new SideSteer();
        private bool _driftWas;

        /// <summary>The slow-motion drift cue before each tight bend of a side-on page (DriftCue).</summary>
        public readonly DriftCue DriftCue;
        private bool _sliding;
        private float _whipWindow, _whipCooldown, _whipSide;
        private readonly HashSet<int> _whipped = new HashSet<int>();
        /// <summary>The car is in a slide: drifting, well across its line (a drift for Ink, Rush and the tail-whip).</summary>
        public bool Sliding => _sliding;
        /// <summary>Hunted (page 7): how near the searchlights are to raising the alarm, 0..1; each beam's world yaw (radians).</summary>
        public float Alarm { get; private set; }
        public readonly List<float> BeamYaw = new List<float>();
        private float _spottedCool;
        private float _watchSince, _pedalHold, _juneThrottle, _juneSteer;
        private bool _rammed;
        private int _pedal;          // the Choice: 0 to come, 1 Bishop talking, 2 answered and rammed
        private bool _forceStop;
        private Overlook _holding;
        /// <summary>Where each tornado's funnel is (LevelDef.Tornadoes), xz; NaN before it starts or after it's gone.</summary>
        public readonly List<Vector2> Funnels = new List<Vector2>();
        private readonly List<float> _funnelT = new List<float>();
        private float _nextFlash = 4f, _thunderAt = -1f;
        private int _flashes;
        /// <summary>A collapsing bridge's front (LevelDef.Collapse): main-road metres behind which the deck is down; -1 before.</summary>
        public float CollapseFront { get; private set; } = -1f;
        private int _spansDown;
        /// <summary>The headlights switched off by the player, on a page whose rule it is (LevelDef.LightsRule).</summary>
        public bool LightsOff { get; private set; }
        private float _darkTime;
        /// <summary>Circling a fuel stop under siege (LevelDef.Donut), June filling the tank.</summary>
        public bool Circling { get; private set; }
        /// <summary>The page's score as it's driven (Pages.cs), and its grade once it's finished.</summary>
        public readonly PageScore Score;
        public PageGrade Grade;
        /// <summary>
        /// On the page's last stretch, the Panel Run (Pages.cs): the camera eases into the page's colour-script frame and
        /// the wheel steers itself, as on a side-on page.
        /// </summary>
        public bool InPanelRun => Def.Panel != null && Outcome == LevelOutcome.Running && Player.Loc.Path == 0 && Player.Loc.MainS >= Def.Panel.StartS;
        /// <summary>The side of the road a side-on level's camera stands on: 1 right (as the L2 frames), -1 left.</summary>
        public int CameraSide => Def.Land != null && Def.Land.OpenSide != 0 ? Def.Land.OpenSide : 1;

        public float Time;
        public float Rush;
        public float Gum;
        public LevelOutcome Outcome = LevelOutcome.Running;
        public string FailReason;
        public float PlayerDecel;
        public bool ShakeAllLatched;
        public float HeadlightRange = 38f;
        public float HeadlightHalfAngle = 22f * MathX.Deg2Rad;
        public bool OutOfFuel;
        private float _stalledTime;

        public GearKind SelectedGear;
        public readonly Dictionary<GearKind, int> GearCharges = new Dictionary<GearKind, int>();
        public readonly Dictionary<GearKind, int> GearMax = new Dictionary<GearKind, int>();
        public float HarpoonCooldown;
        public bool QuickFixAvailable = true;
        public int FlaresLeft = 2;

        public float SectionDamage;
        public int Section;
        public string SectionName = "";
        public RunState CheckpointRun;
        public LevelProgress CheckpointProgress;
        public float CheckpointS;
        public string CheckpointName = "Start";

        public Landmark LandmarkInView;
        public Overlook NearOverlook;
        public bool HoldingAtOverlook;
        private bool _holdPump;
        /// <summary>Stopped at a fuel pump (Overlook.Pump), the tank filling.</summary>
        public bool AtPump => HoldingAtOverlook && _holdPump;
        /// <summary>Stopped at a view, looking up at the sky together (Overlook.Sky; not a pump).</summary>
        public bool Stargazing => HoldingAtOverlook && !_holdPump && _holding != null && _holding.Sky;
        private float _leaveOverlookTimer;
        public int RadioIndex = -1;
        public SalvageFind NearbyFind;
        public string GateMessage;

        private readonly List<Obstacle> _static = new List<Obstacle>();
        private readonly List<Obstacle> _dynamic = new List<Obstacle>();
        private readonly List<Obstacle> _nearBuf = new List<Obstacle>(32);
        private readonly Dictionary<ComicMoment, float> _momentCooldown = new Dictionary<ComicMoment, float>();
        private readonly HashSet<int> _calledZombies = new HashSet<int>();
        private bool _started;
        private bool _fuelWarned;
        private bool _firstKill;
        private bool _firstGang;
        private int _obstacleIds;
        private readonly Rng _rng;
        private bool _gatePrompted;

        public BossUnit Boss => BossSys.Boss;
        public VehicleSpec Spec => Player.Spec;
        public CarDamage Damage => Run.Damage;
        public float Progress01 => MathX.Clamp01(Player.Loc.MainS / MathX.Max(1f, Def.EndMainS));

        public LevelSim(LevelDef def, RunState run, float startMainS = 0f, LevelProgress progress = null)
        {
            Def = def;
            Track = def.Track;
            Run = run;
            Progress = progress ?? new LevelProgress();
            Score = new PageScore(def.Track);
            DriftCue = new DriftCue(def.Track.Main);
            if (def.Silent) new SilenceRule(this);
            _rng = new Rng(def.Seed);

            if (def.ForcedVehicle != null && run.VehicleId != def.ForcedVehicle)
            {
                // Back into the car left in storage, as it was left (the Stallion after the Coronet), else a new one.
                int kept = run.Stored.FindIndex(v => v.VehicleId == def.ForcedVehicle);
                var back = kept >= 0 ? run.Stored[kept] : null;
                if (back != null) run.Stored.RemoveAt(kept);
                Garage.SwitchVehicle(run, def.ForcedVehicle, back != null ? back.Damage.Clone() : new CarDamage(), run.Fuel, true, def.Location);
                if (back != null)
                    foreach (var id in back.Upgrades)
                        if (!run.Upgrades.Contains(id) && run.Upgrades.Count < run.Spec.UpgradeSlots) run.Upgrades.Add(id);
            }
            run.Fuel = MathX.Clamp(MathX.Min(MathX.Max(run.Fuel, def.MinStartFuel), def.MaxStartFuel), 0f, run.Spec.FuelCapacity);

            Player = new VehicleBody(run.Spec);
            float lane = Track.Main.HalfWidth * 0.5f;
            Player.PlaceOnTrack(Track, 0, MathX.Max(6f, startMainS), lane);
            if (startMainS <= 0f && def.StartSpeed > 0f) Player.Velocity = Player.Forward * def.StartSpeed;   // already running
            RecomputeMods();

            // Solid props.
            for (int i = 0; i < def.Props.Count; i++)
            {
                if (Progress.BrokenProps.Contains(i)) continue;
                var o = PropCatalog.Build(def.Props[i], Track, _obstacleIds++);
                if (o == null) continue;
                o.Placement = i;
                Obstacles.Add(o);
                if (o.Body != null) _dynamic.Add(o); else _static.Add(o);
            }
            _static.Sort((a, b) => a.MainS.CompareTo(b.MainS));

            for (int i = 0; i < def.Pickups.Count; i++)
            {
                var pd = def.Pickups[i];
                var path = Track.Paths[pd.Path];
                var w = path.WorldAt(pd.S, pd.D);
                Pickups.Add(new Pickup
                {
                    Id = i, Kind = pd.Kind, Amount = pd.Amount, Hidden = pd.Hidden,
                    Position = new Vector3(w.X, w.Y + 0.4f, w.Z), MainS = path.MainSAt(pd.S),
                    Collected = Progress.CollectedPickups.Contains(i),
                });
            }

            if (Progress.Finds == null)
            {
                Progress.Finds = new List<SalvageFind>();
                for (int i = 0; i < def.Salvage.Count; i++)
                {
                    var sd = def.Salvage[i];
                    Progress.Finds.Add(SalvageFind.Roll(sd.Id, sd.VehicleId, new Rng(def.Seed * 101 + i), sd.Forced, sd.NeededPart));
                }
            }
            // Abandoned cars are solid until taken.
            for (int i = 0; i < def.Salvage.Count; i++)
            {
                if (Progress.Finds[i].Taken) continue;
                var sd = def.Salvage[i];
                var o = PropCatalog.Build(new PropPlacement { Model = sd.VehicleId, Path = sd.Path, S = sd.S, D = sd.D, YawDeg = sd.YawDeg, Collides = true, Kind = ObstacleKind.Wreck, Tag = "salvage:" + sd.Id }, Track, _obstacleIds++);
                if (o != null) { Obstacles.Add(o); _static.Add(o); }
            }
            _static.Sort((a, b) => a.MainS.CompareTo(b.MainS));

            Zombies = new ZombieSystem(this, startMainS);
            Gangs = new GangSystem(this);
            BossSys = new BossSystem(this);

            foreach (var id in run.ActiveUpgrades())
            {
                var u = UpgradeCatalog.Get(id);
                if (u != null && u.Gear != GearKind.None)
                {
                    GearMax[u.Gear] = u.GearCharges;
                    GearCharges[u.Gear] = u.GearCharges;
                    if (SelectedGear == GearKind.None) SelectedGear = u.Gear;
                }
            }

            Dialogue.GetBond = () => Run.Bond;
            Dialogue.AddBond = AddBond;
            Dialogue.SetFlag = f => Run.SetFlag(f);
            Dialogue.HasFlag = f => Run.HasFlag(f);
            Dialogue.Emit = Emit;

            Section = Math.Max(0, Progress.CheckpointIndex + 1);
            CheckpointS = startMainS;
            if (Progress.CheckpointIndex >= 0 && Progress.CheckpointIndex < def.Checkpoints.Count)
                CheckpointName = def.Checkpoints[Progress.CheckpointIndex].Name;
            CheckpointRun = run.Clone();
            CheckpointProgress = Progress.Clone();
            SectionDamage = 0f;
            if (Def.Radio()) RadioIndex = Math.Max(0, def.RadioStations.IndexOf(run.RadioStation));
        }

        /// <summary>Restart at the last checkpoint with the car's damage as it was there.</summary>
        public LevelSim RestartFromCheckpoint()
        {
            var run = CheckpointRun.Clone();
            // A small mercy so a restart is never a death spiral.
            run.Damage.Engine = MathX.Max(run.Damage.Engine, 0.3f);
            run.Fuel = MathX.Max(run.Fuel, 25f);
            var sim = new LevelSim(Def, run, CheckpointS, CheckpointProgress.Clone());
            sim._started = true;
            sim.Emit(new SimEvent(SimEventType.Checkpoint, sim.Player.Position, 0, Progress.CheckpointIndex, "Back on the road: " + CheckpointName));
            return sim;
        }

        // ------------------------------------------------------------------ tick

        public void Tick(float dt, PlayerCommands cmd)
        {
            if (Outcome != LevelOutcome.Running)
            {
                // The car rolls to a stop under the closing lines (or the fail screen).
                Player.Step(dt, new DriveInput { Brake = Outcome == LevelOutcome.Complete ? 0.5f : 0.25f }, Track);
                Dialogue.Tick(dt);
                return;
            }
            Time += dt;
            ShakeAllLatched = false;
            if (!_started)
            {
                _started = true;
                FireEvent(TriggerKind.LevelStart, null);
                Emit(new SimEvent(SimEventType.SectionStart, Player.Position, 0, 0, Def.Title));
            }

            if (cmd.Choice >= 0)
            {
                if (Dialogue.AwaitingChoice) Progress.JuneHeard = true;   // answered her (Kept)
                Dialogue.Choose(cmd.Choice);
            }
            if (cmd.SkipLine) Dialogue.Skip();

            RunScript();
            UpdatePlayerModifiers();
            Lights(cmd.Lights, dt);
            Collapse(dt);
            Storm(dt);
            Searchlights(dt);

            DriveInput drive = cmd.Drive;
            if (_forceStop) { drive.Throttle = 0f; drive.Brake = 1f; drive.Boost = false; drive.Handbrake = false; }
            _forceStop = false;
            Pedal(drive, dt);
            Circle(drive, dt);
            if (HoldingAtOverlook)
            {
                // At a pump the tank fills in about two and a half seconds; Cal can pull away before it's full.
                bool filling = _holdPump && Run.Fuel < Spec.FuelCapacity - 0.5f;
                if (filling)
                {
                    Run.Fuel = MathX.Min(Spec.FuelCapacity, Run.Fuel + Spec.FuelCapacity * 0.4f * dt);
                    if (Run.Fuel >= Spec.FuelCapacity - 0.5f) Emit(new SimEvent(SimEventType.Refuelled, Player.Position, Run.Fuel, 0, "GLUG"));
                }
                // A forced stop (page 7's garage) plays out: the throttle doesn't pull away from it.
                if (drive.Throttle > 0.6f && !_holding.Forced) _leaveOverlookTimer += dt; else _leaveOverlookTimer = 0f;
                if (_leaveOverlookTimer > 1.2f || (Dialogue.Current == null && !filling))
                {
                    HoldingAtOverlook = false;
                    if (Dialogue.Current != null && Dialogue.Current.HoldCar) Dialogue.Stop();
                    if (_holding != null && _holding.SwapTo != null) SwapCar(_holding.SwapTo);
                    _holding = null;
                }
                // Held on the handbrake: at a standstill the brake pedal backs the car up (VehicleBody), and the car
                // crept away backwards from the pump while "held".
                else { drive.Throttle = 0f; drive.Brake = 0f; drive.Handbrake = true; drive.Boost = false; }
            }
            if (OutOfFuel) { drive.Throttle = 0f; drive.Boost = false; }
            bool tapped = cmd.Drift || (drive.Handbrake && !_driftWas);
            _driftWas = drive.Handbrake;
            bool answered = DriftCue.Step(this, ref drive, tapped, dt);
            if (Def.SideOn || InPanelRun) drive.Steer = _sideSteer.Steer(this, drive);   // side-on: the wheel is steered for the player
            HandOff(ref drive, dt);
            bool canBoost = Rush > 0.02f;
            drive.Boost = drive.Boost && canBoost;
            bool wasBoosting = Player.Boosting;

            float prevFwd = Player.ForwardSpeed;
            bool wasGrounded = Player.Grounded;
            Player.Step(dt, drive, Track);
            if (Circling) Orbit(drive, dt);
            TailWhip(tapped && !answered, dt);
            PlayerDecel = (prevFwd - Player.ForwardSpeed) / dt;
            if (Player.Boosting)
            {
                Rush = MathX.Max(0f, Rush - 0.28f * dt);
                if (!wasBoosting) Emit(new SimEvent(SimEventType.BoostStart, Player.Position, 0, 0, "VRRRM"));
            }
            // A slide (drifting, the car well across its line) fills the Rush meter as rams do, and each one starts with
            // a squeal (owner, 30 Nov 2026: "The roads should be great for drifting").
            bool sliding = Player.Drifting && Player.Grounded && MathX.Abs(Player.SlipAngle) > 0.22f && Player.Speed > 12f;
            if (sliding)
            {
                AddRush(0.06f * dt);
                if (!_sliding) Emit(new SimEvent(SimEventType.DriftStart, Player.Position, Player.Speed, 0, "SKRRRT"));
            }
            _sliding = sliding;
            Score.Tick(this, sliding, dt);
            if (wasGrounded && !Player.Grounded) Emit(new SimEvent(SimEventType.Airborne, Player.Position, Player.VerticalVelocity));
            if (!wasGrounded && Player.Grounded) OnLanded();
            if (Player.WallScrapeSpeed > 5f)
            {
                DamagePlayer(0.012f * Player.WallScrapeSpeed * dt * 4f, Player.Loc.D > 0 ? HitZone.Right : HitZone.Left, false, "scrape");
                Emit(new SimEvent(SimEventType.WallScrape, Player.Position, Player.WallScrapeSpeed));
            }

            Gangs.Update(dt);
            BossSys.Update(dt);
            StepDynamics(dt);
            ResolveCollisions();
            Zombies.Update(dt);
            UpdateHazards(dt);
            UpdatePickups();
            UpdateFuel(dt);
            UpdateGear(cmd, dt);
            UpdateJune(cmd, dt);
            UpdateLeisure(cmd, dt);
            UpdateSalvage();

            float clear = 0.035f + (Player.Drifting ? 0.25f : 0f) + (MathX.Abs(Player.YawRate) > 0.8f ? 0.08f : 0f);
            Gum = MathX.Max(0f, Gum - clear * dt);
            if (Player.Spec.MobileRepair && !Def.IsLeisure) Run.Damage.Repair(Run.Damage.MostDamaged(), 0.004f * dt);

            Dialogue.Tick(dt);
            CheckEnd();
        }

        public void DrainEvents(List<SimEvent> into)
        {
            into.AddRange(Events);
            Events.Clear();
        }

        // ------------------------------------------------------------------ helpers used by systems

        public void Emit(SimEvent e) { Events.Add(e); DiagOnEmit?.Invoke(e); }
        public static System.Action<SimEvent> DiagOnEmit;   // DIAG (diag-grass-capture only): a capture logs every event

        public void AddRush(float x)
        {
            bool wasFull = Rush >= 0.999f;
            Rush = MathX.Min(1f, Rush + x * Mods.RushGainMul);
            if (!wasFull && Rush >= 0.999f) Emit(new SimEvent(SimEventType.RushFull, Player.Position, 1f, 0, "RUSH!"));
        }

        public void AddGum(float x) { Gum = MathX.Min(0.6f, Gum + x); }

        public void AddBond(float amount, string reason)
        {
            if (amount <= 0f) return;
            float before = Run.Bond;
            float mul = Def.IsLeisure ? Spec.LeisureBondBonus : 1f;
            Run.Bond = MathX.Min(June.MaxBond, Run.Bond + amount * mul);
            for (int i = 0; i < June.Thresholds.Length; i++)
            {
                if (before < June.Thresholds[i] && Run.Bond >= June.Thresholds[i])
                    Emit(new SimEvent(SimEventType.BondUp, Player.Position, Run.Bond, i, June.AbilityName(i)));
            }
        }

        /// <summary>Damage taken this level by cause, for the debrief and for balancing.</summary>
        public readonly Dictionary<string, float> DamageBySource = new Dictionary<string, float>();

        public void DamagePlayer(float amount, HitZone zone, bool impact, string source = "other")
        {
            if (Outcome == LevelOutcome.Running) Score.OnHit(this, amount, impact, source);
            if (Def.IsLeisure || Outcome != LevelOutcome.Running || amount <= 0f) return;
            float before = Run.Damage.Integrity;
            CarPart part = DamageModel.Apply(Run.Damage, amount, zone, Spec.ArmorRating, Mods);
            SectionDamage += before - Run.Damage.Integrity;
            DamageBySource.TryGetValue(source, out float acc);
            DamageBySource[source] = acc + (before - Run.Damage.Integrity);
            if (impact && amount > 0.015f) Emit(new SimEvent(SimEventType.PartDamaged, Player.Position, amount, (int)part, DamageModel.PartName(part)));
            if (Run.Damage.Get(part) < 0.25f && !Progress.Called.Contains("crit_" + part))
            {
                Progress.Called.Add("crit_" + part);
                Emit(new SimEvent(SimEventType.PartCritical, Player.Position, Run.Damage.Get(part), (int)part, DamageModel.PartName(part)));
                Bark("heavy_damage", 10f);
            }
            if (Run.Damage.Wrecked) Fail("The engine gives out. The car is wrecked.");
        }

        public void Bark(string key, float cooldown)
        {
            if (Def.Silent) return;   // the silence rule: not a word
            var line = Def.Barks.Pick(key, Run.Bond, Time, cooldown <= 0f ? 4f : cooldown);
            if (line != null) Dialogue.PlayBark(line);
        }

        public void Moment(ComicMoment m, string word)
        {
            float cd = m == ComicMoment.BossEntrance || m == ComicMoment.BossDefeated || m == ComicMoment.VehicleReveal ? 0f : 14f;
            if (_momentCooldown.TryGetValue(m, out float until) && Time < until) return;
            _momentCooldown[m] = Time + cd;
            Emit(new SimEvent(SimEventType.ComicMoment, Player.Position, 0, (int)m, word));
        }

        public void OnBossDefeated()
        {
            if (Progress.BossDefeated) return;
            Progress.BossDefeated = true;
            FireEvent(TriggerKind.BossDefeated, null);
        }

        public void OnZombieKilled(Zombie z)
        {
            if (!_firstKill) { _firstKill = true; FireEvent(TriggerKind.FirstZombieKill, null); }
        }

        public void SpawnBarrel(Vector2 pos, Vector2 vel)
        {
            var spec = new VehicleSpec { Id = "barrel", Mass = 140f, Width = 0.6f, Length = 0.6f, Height = 0.9f };
            var loc = Track.Locate(pos, Player.Loc);
            var o = new Obstacle(pos, 0f)
            {
                Id = _obstacleIds++, Kind = ObstacleKind.Barrel, Model = "oil_drum", Circle = true, Radius = 0.35f,
                HalfX = 0.3f, HalfZ = 0.3f, Height = 0.9f, Pushable = true, Life = 20f, Damage = 0.045f,
                MainS = loc.MainS, GroundY = Track.GroundHeight(pos, loc),
                Body = new VehicleBody(spec) { Position = new Vector3(pos.X, Track.GroundHeight(pos, loc), pos.Y), Velocity = vel, Loc = loc },
            };
            Obstacles.Add(o);
            _dynamic.Add(o);
            Emit(new SimEvent(SimEventType.BarrelDropped, o.Body.Position, 0, o.Id));
        }

        /// <summary>
        /// Shifts a wanted lateral offset on the main road so a vehicle at main distance <paramref name="myS"/>
        /// passes clear of solid things ahead. Used by gang and boss AI.
        /// </summary>
        public float AvoidLine(float myS, float targetD, float speed, float halfWidth, bool ignoreSmashable)
        {
            float ahead = 10f + speed * 0.8f;
            var main = Track.Main;
            foreach (var o in NearbyObstacles(myS + ahead * 0.5f, ahead * 0.6f))
            {
                if (o.Broken || o.MainS < myS - 2f || o.MainS > myS + ahead) continue;
                if (o.Breakable && o.BreakMomentum < 10000f) continue;
                if (ignoreSmashable && BossCanSmash(o)) continue;
                int hint = -1;
                main.Project(o.Center, ref hint, out _, out float od);
                float half = (o.Circle ? o.Radius : MathX.Max(o.HalfX, o.HalfZ * 0.6f)) + halfWidth + 1.2f;
                if (MathX.Abs(targetD - od) < half)
                    targetD = od + (targetD >= od ? half : -half);
            }
            return targetD;
        }

        public static bool BossCanSmash(Obstacle o) =>
            o.Tag == null && (o.Kind == ObstacleKind.Wreck || o.Kind == ObstacleKind.Barrel || o.Kind == ObstacleKind.Barrier
                              || o.Kind == ObstacleKind.Pole || o.Kind == ObstacleKind.Sign || o.Kind == ObstacleKind.Pump);

        /// <summary>Obstacles within range of a main-road distance. Reuses one buffer: don't nest calls.</summary>
        public List<Obstacle> NearbyObstacles(float mainS, float range)
        {
            _nearBuf.Clear();
            float lo = mainS - range - 16f, hi = mainS + range + 16f;
            int a = 0, b = _static.Count;
            while (a < b) { int m = (a + b) >> 1; if (_static[m].MainS < lo) a = m + 1; else b = m; }
            for (int i = a; i < _static.Count && _static[i].MainS <= hi; i++)
                if (!_static[i].Broken) _nearBuf.Add(_static[i]);
            for (int i = 0; i < _dynamic.Count; i++)
            {
                var o = _dynamic[i];
                if (!o.Broken && o.MainS >= lo && o.MainS <= hi) _nearBuf.Add(o);
            }
            return _nearBuf;
        }

        // ------------------------------------------------------------------ script

        private void RunScript()
        {
            float s = Player.Loc.MainS;
            for (int i = 0; i < Def.Triggers.Count; i++)
            {
                var t = Def.Triggers[i];
                if (Progress.FiredTriggers.Contains(i)) continue;
                bool fire = (t.Kind == TriggerKind.Distance && s >= t.MainS) || (t.Kind == TriggerKind.Timer && Time >= t.Seconds);
                if (fire) FireTrigger(i);
            }
            for (int i = 0; i < Def.Prompts.Count; i++)
            {
                if (Progress.FiredPrompts.Contains(i)) continue;
                var p = Def.Prompts[i];
                if (s >= p.MainS)
                {
                    Progress.FiredPrompts.Add(i);
                    Emit(new SimEvent(SimEventType.Prompt, Player.Position, p.Duration, i, p.Text));
                }
            }
            for (int i = 0; i < Def.Gangs.Count; i++)
            {
                if (Progress.FiredWaves.Contains(i)) continue;
                var w = Def.Gangs[i];
                if (s >= w.TriggerMainS)
                {
                    Progress.FiredWaves.Add(i);
                    Gangs.SpawnWave(w);
                    if (!_firstGang) { _firstGang = true; FireEvent(TriggerKind.FirstGang, null); }
                    AmbushCall(w);
                }
            }
            if (Def.Boss != null && Boss == null && !Progress.BossDefeated && s >= Def.Boss.TriggerMainS)
            {
                BossSys.Spawn(Def.Boss);
                FireEvent(TriggerKind.BossEntrance, null);
            }

            for (int i = Progress.CheckpointIndex + 1; i < Def.Checkpoints.Count; i++)
            {
                if (s >= Def.Checkpoints[i].MainS) TakeCheckpoint(i); else break;
            }
        }

        private void FireTrigger(int i)
        {
            var t = Def.Triggers[i];
            Progress.FiredTriggers.Add(i);
            if (Run.Bond < t.MinBond || Run.Bond > t.MaxBond) return;
            if (t.Conversation != null && Def.Conversations.TryGetValue(t.Conversation, out var conv))
                Dialogue.Play(conv);
            else if (t.Conversation != null && Def.Barks.Has(t.Conversation))
                Bark(t.Conversation, 0f);
        }

        public void FireEvent(TriggerKind kind, string key)
        {
            for (int i = 0; i < Def.Triggers.Count; i++)
            {
                var t = Def.Triggers[i];
                if (t.Kind != kind || Progress.FiredTriggers.Contains(i)) continue;
                if (t.Key != null && t.Key != key) continue;
                FireTrigger(i);
            }
        }

        private void TakeCheckpoint(int i)
        {
            var cp = Def.Checkpoints[i];
            if (Def.Watch != null) ReadTheWatch(cp.MainS);
            if (!Def.IsLeisure && SectionDamage < 0.12f) AddBond(2f, "kept her safe");
            Progress.CheckpointIndex = i;
            Section = i + 1;
            SectionName = cp.Name;
            CheckpointName = cp.Name;
            CheckpointS = cp.MainS;
            QuickFixAvailable = true;
            FlaresLeft = 2;
            foreach (var k in new List<GearKind>(GearMax.Keys))
                GearCharges[k] = Math.Min(GearMax[k], GearCharges[k] + 1);
            SectionDamage = 0f;
            CheckpointRun = Run.Clone();
            CheckpointProgress = Progress.Clone();
            Emit(new SimEvent(SimEventType.Checkpoint, Player.Position, 0, i, cp.Name));
            FireEvent(TriggerKind.Checkpoint, cp.Name);
        }

        private void AmbushCall(GangWave w)
        {
            if (!June.CanSpot(Run.Bond)) { Bark("ambush_low_bond", 8f); return; }
            if (w.Announce != null && Def.Barks.Has(w.Announce)) { Bark(w.Announce, 0f); return; }
            bool bikes = w.Units.Contains(GangRole.Bike);
            string key = w.FromAhead ? "ambush_ahead" : (bikes ? "bikes_behind" : "raiders_behind");
            Bark(key, 0f);
        }

        // ------------------------------------------------------------------ player

        public void RecomputeMods()
        {
            Mods = UpgradeCatalog.Compute(Run.ActiveUpgrades());
        }

        private void UpdatePlayerModifiers()
        {
            var d = Run.Damage;
            int latched = Zombies?.LatchedCount ?? 0;
            Player.AccelMul = d.AccelMultiplier * Mods.AccelMul * (1f - Gum * 0.5f);
            Player.TopSpeedMul = d.TopSpeedMultiplier * Mods.TopSpeedMul * (1f - Gum * 0.45f) * (1f - 0.04f * latched);
            Player.GripMul = d.GripMultiplier(Mods.MinTireHealth) * (Def.Wet ? 0.84f : 1f);
            Player.SteerWobble = d.SteerWobble;
            Player.BoostMul = Mods.BoostMul;
            Player.ExtraDrag = 0.015f * latched;
            HeadlightRange = 38f * d.LightReach * Mods.HeadlightRangeMul;
            HeadlightHalfAngle = 22f * MathX.Deg2Rad * Mods.HeadlightConeMul;
        }

        private void OnLanded()
        {
            float v = Player.LastLandingSpeed;
            Emit(new SimEvent(SimEventType.Landed, Player.Position, v, 0, v > 7f ? "WHAM" : null));
            if (v > 7.5f) DamagePlayer((v - 7.5f) * 0.012f, HitZone.Under, true, "landing");
            if (v > 4f) ShakeAllLatched = true;
            if (Spec.RoughPenalty > 0f && v > 4f) DamagePlayer(0.02f * Spec.RoughPenalty, HitZone.Under, false, "rough");
        }

        private void UpdateFuel(float dt)
        {
            float km = Player.Speed * dt / 1000f;
            float use = Spec.FuelPerKm * km * (0.55f + 0.45f * Player.Throttle) * Mods.FuelUseMul * (Player.Boosting ? 1.8f : 1f) + 0.02f * dt;
            float leak = Run.Damage.FuelLeakPerSecond * dt;
            Run.Fuel -= use + leak;
            if (Def.IsLeisure) Run.Fuel = MathX.Max(Run.Fuel, 12f);
            if (Run.Fuel < 22f && !_fuelWarned)
            {
                _fuelWarned = true;
                Emit(new SimEvent(SimEventType.FuelLow, Player.Position, Run.Fuel));
                Bark("low_fuel", 0f);
                FireEvent(TriggerKind.LowFuel, null);
            }
            if (Run.Fuel > 30f) _fuelWarned = false;
            if (Run.Fuel <= 0f)
            {
                Run.Fuel = 0f;
                if (!OutOfFuel) { OutOfFuel = true; Emit(new SimEvent(SimEventType.FuelEmpty, Player.Position)); Bark("out_of_fuel", 0f); }
                if (Player.Speed < 0.6f) _stalledTime += dt; else _stalledTime = 0f;
                if (_stalledTime > 2.5f) Fail("Out of fuel. The dead close in around the car.");
            }
            else OutOfFuel = false;
        }

        // ------------------------------------------------------------------ physics between things

        private void StepDynamics(float dt)
        {
            for (int i = _dynamic.Count - 1; i >= 0; i--)
            {
                var o = _dynamic[i];
                if (o.Broken) continue;
                var b = o.Body;
                b.Velocity = MathX.Damp(b.Velocity, Vector2.Zero, o.Kind == ObstacleKind.Barrel ? 0.9f : 2.2f, dt);
                b.YawRate = MathX.Damp(b.YawRate, 0f, 2.5f, dt);
                b.Yaw = MathX.WrapAngle(b.Yaw + b.YawRate * dt);
                Vector2 p = b.Pos2 + b.Velocity * dt;
                b.Loc = Track.Locate(p, b.Loc);
                float g = Track.GroundHeight(p, b.Loc);
                b.Position = new Vector3(p.X, g, p.Y);
                o.MainS = b.Loc.MainS;
                o.GroundY = g;
                if (o.Life > 0f)
                {
                    o.Life -= dt;
                    if (o.Life <= 0f) o.Broken = true;
                }
            }
        }

        private void ResolveCollisions()
        {
            // Player against solid props and pushables.
            foreach (var o in NearbyObstacles(Player.Loc.MainS, 12f))
            {
                if (o.Broken) continue;
                if (!Player.Grounded && Player.Position.Y > o.GroundY + o.Height) continue;
                Contact c;
                bool hit = o.Circle ? Collision2D.ObbCircle(Player.Box, o.Center, o.Radius, out c) : Collision2D.ObbObb(Player.Box, o.Box, out c);
                if (!hit) continue;
                Vector2 ov = o.Body != null ? o.Body.PointVelocity(c.Point) : Vector2.Zero;
                float closing = Vector2.Dot(Player.PointVelocity(c.Point) - ov, c.Normal);
                HitZone zone = Player.ZoneOf(c.Point);

                if (o.Breakable && closing > 2f)
                {
                    float momentum = Player.Mass * closing * (Player.Boosting ? 1.4f : 1f) / Mods.BruteBreakMul;
                    if (momentum >= o.BreakMomentum && o.BreakMomentum < 10000f)
                    {
                        // Fences and signs: they just go.
                        BreakObstacle(o);
                        Player.Velocity *= 0.97f;
                        Emit(new SimEvent(SimEventType.ObstacleBroken, MathX.X0Z(o.Center, o.GroundY), closing, o.Id, "KRAK"));
                        continue;
                    }
                    if (momentum >= o.BreakMomentum)
                    {
                        BreakObstacle(o);
                        Player.Velocity *= 0.72f;
                        DamagePlayer(0.07f, zone, true, "barricade");
                        AddRush(0.25f);
                        Emit(new SimEvent(SimEventType.ObstacleBroken, MathX.X0Z(o.Center, o.GroundY), closing, o.Id, "KRA-SSH"));
                        Moment(ComicMoment.Barricade, "KRA-SSH!");
                        continue;
                    }
                }
                if (o.Kind == ObstacleKind.Barrel && o.Damage > 0f && closing > 3f)
                {
                    DamagePlayer(o.Damage, zone, true, "barrel");
                    o.Broken = true;
                    Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(o.Center, o.GroundY), closing, o.Id, "BOOM"));
                    continue;
                }
                Collision2D.ResolveBodies(Player, o.Body, c, o.Body != null ? 0.3f : 0.15f, 0.4f);
                if (closing > 4.5f)
                {
                    float massK = o.Body != null ? MathX.Clamp(o.Body.Mass / Player.Mass, 0.1f, 1f) : (o.Kind == ObstacleKind.Pole || o.Kind == ObstacleKind.Sign ? 0.6f : 1f);
                    float dmg = (closing - 4.5f) * 0.006f * massK;
                    DamagePlayer(dmg, zone, true, "crash:" + o.Kind);
                    if (closing > 8f) ShakeAllLatched = true;
                    Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(c.Point, Player.Position.Y + 0.6f), closing, o.Id, closing > 16f ? "KRUNCH" : (closing > 9f ? "WHAM" : "THUNK")));
                }
            }

            // Player against gang cars.
            foreach (var u in Gangs.Units)
            {
                if (u.Removed) continue;
                if (!Collision2D.ObbObb(Player.Box, u.Body.Box, out Contact c)) continue;
                float closing = Vector2.Dot(Player.PointVelocity(c.Point) - u.Body.PointVelocity(c.Point), c.Normal);
                // Measure the hit before the impulse changes the velocities.
                Vector2 rel = Player.PointVelocity(c.Point) - u.Body.PointVelocity(c.Point);
                Collision2D.ResolveBodies(Player, u.Body, c, 0.25f, 0.3f);
                if (closing > 2.5f && u.Active) HandleRam(u, c, closing, rel);
            }

            // Player against the boss.
            var boss = Boss;
            if (boss != null && !boss.Removed && Collision2D.ObbObb(Player.Box, boss.Body.Box, out Contact bc))
            {
                float closing = Vector2.Dot(Player.PointVelocity(bc.Point) - boss.Body.PointVelocity(bc.Point), bc.Normal);
                Collision2D.ResolveBodies(Player, boss.Body, bc, 0.2f, 0.3f);
                if (closing > 2.5f && !boss.Defeated)
                {
                    float ram = Spec.RamPower * Mods.RamDealtMul * (Player.Boosting ? 1.3f : 1f);
                    BossSys.OnPlayerHit(bc, closing, ram);
                    HitZone zone = Player.ZoneOf(bc.Point);
                    float ratio = MathX.Clamp(boss.Body.Mass / Player.Mass, 0.5f, 3f);
                    // A clean nose-first ram into its flank is cheap; getting shouldered by the rig is not.
                    Vector2 bl = boss.Body.ToLocal(bc.Point);
                    bool flank = MathX.Abs(bl.X) > boss.Body.Spec.HalfWidth * 0.6f;
                    float k = zone == HitZone.Front ? (flank ? 0.35f : 0.6f) : (boss.Pattern == BossPattern.SideRam ? 1.3f : 1f);
                    float dmg = closing * ratio * 0.0045f * Mods.RamTakenMul * k;
                    DamagePlayer(dmg, zone, true, "boss_ram");
                    if (closing > 6f) ShakeAllLatched = true;
                    if (closing > 14f) Moment(ComicMoment.BigRam, "WHAM!");
                }
            }

            // Gangs and the boss against each other and the scenery.
            for (int i = 0; i < Gangs.Units.Count; i++)
            {
                var a = Gangs.Units[i];
                if (a.Removed) continue;
                for (int j = i + 1; j < Gangs.Units.Count; j++)
                {
                    var b = Gangs.Units[j];
                    if (b.Removed) continue;
                    if (Collision2D.ObbObb(a.Body.Box, b.Body.Box, out Contact c))
                    {
                        float closing = Vector2.Dot(a.Body.PointVelocity(c.Point) - b.Body.PointVelocity(c.Point), c.Normal);
                        Collision2D.ResolveBodies(a.Body, b.Body, c, 0.25f, 0.3f);
                        if (closing > 8f) { Gangs.DamageUnit(a, closing * 1.5f, "pileup"); Gangs.DamageUnit(b, closing * 1.5f, "pileup"); }
                    }
                }
                if (boss != null && !boss.Removed && Collision2D.ObbObb(a.Body.Box, boss.Body.Box, out Contact gc))
                    Collision2D.ResolveBodies(a.Body, boss.Body, gc, 0.2f, 0.3f);
                foreach (var o in NearbyObstacles(a.Body.Loc.MainS, 10f))
                {
                    Contact c;
                    bool hit = o.Circle ? Collision2D.ObbCircle(a.Body.Box, o.Center, o.Radius, out c) : Collision2D.ObbObb(a.Body.Box, o.Box, out c);
                    if (!hit) continue;
                    float closing = Vector2.Dot(a.Body.PointVelocity(c.Point) - (o.Body != null ? o.Body.PointVelocity(c.Point) : Vector2.Zero), c.Normal);
                    if (o.Kind == ObstacleKind.Barrel && o.Damage > 0f && closing > 3f) { o.Broken = true; Gangs.DamageUnit(a, 25f, "barrel"); continue; }
                    // A fence goes for them as for the car: their line through it ignores it (AvoidLine), so as a wall
                    // it wrecked riders swung wide, once page 5's fence ran end to end (16 Dec 2026).
                    if (o.Breakable && o.BreakMomentum < 10000f && closing > 2f)
                    {
                        BreakObstacle(o);
                        Emit(new SimEvent(SimEventType.ObstacleBroken, MathX.X0Z(o.Center, o.GroundY), closing, o.Id, "KRAK"));
                        continue;
                    }
                    Collision2D.ResolveBodies(a.Body, o.Body, c, 0.2f, 0.4f);
                    if (closing > 9f && a.Active)
                    {
                        Gangs.DamageUnit(a, closing * 3.5f, "crash");
                        Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(c.Point, a.Body.Position.Y + 0.6f), closing, a.Id, "KRUNCH"));
                    }
                }
            }
            if (boss != null && !boss.Removed)
            {
                foreach (var o in NearbyObstacles(boss.Body.Loc.MainS, 12f))
                {
                    if (o.Kind == ObstacleKind.Barrel && o.Damage > 0f) continue; // its own barrels
                    Contact c;
                    bool hit = o.Circle ? Collision2D.ObbCircle(boss.Body.Box, o.Center, o.Radius, out c) : Collision2D.ObbObb(boss.Body.Box, o.Box, out c);
                    if (!hit) continue;
                    if (!boss.Defeated && BossCanSmash(o))
                    {
                        // The war-rig bulldozes junk out of its way.
                        BreakObstacle(o);
                        Emit(new SimEvent(SimEventType.ObstacleBroken, MathX.X0Z(o.Center, o.GroundY), boss.Body.Speed, o.Id, "KRANG"));
                        continue;
                    }
                    Collision2D.ResolveBodies(boss.Body, o.Body, c, 0.2f, 0.4f);
                }
            }
        }

        private void HandleRam(GangUnit u, Contact c, float closing, Vector2 rel)
        {
            HitZone playerZone = Player.ZoneOf(c.Point);
            HitZone gangZone = u.Body.ZoneOf(c.Point);
            float massRatio = MathX.Clamp(Player.Mass / u.Body.Mass, 0.3f, 3f);
            float dmg = closing * massRatio * 6f * Spec.RamPower * Mods.RamDealtMul * (Player.Boosting ? 1.3f : 1f);

            // PIT: the nose clips their rear quarter and shoves it sideways.
            Vector2 local = u.Body.ToLocal(c.Point);
            float lateralPush = Vector2.Dot(rel, u.Body.Right);
            bool pit = playerZone == HitZone.Front && local.Y < -u.Body.Spec.HalfLength * 0.2f && MathX.Abs(local.X) > u.Body.Spec.HalfWidth * 0.3f
                       && MathX.Abs(lateralPush) > 1.0f && u.Body.Speed > 9f && u.Role == GangRole.Raider;
            if (pit)
            {
                u.Body.SpinTimer = 2.4f;
                u.Body.YawRate += -MathX.Sign(lateralPush) * 3.8f;
                dmg *= 1.5f;
                Emit(new SimEvent(SimEventType.Pit, u.Body.Position, closing, u.Id, "SKREEE"));
                Moment(ComicMoment.PerfectPit, "PIT!");
                Bark("pit", 6f);
            }
            Gangs.DamageUnit(u, dmg, pit ? "pit" : "ram");

            float toPlayer = closing / massRatio * 0.0085f * u.Body.Spec.RamPower * Mods.RamTakenMul;
            if (playerZone == HitZone.Front && gangZone != HitZone.Front) toPlayer *= 0.5f;
            DamagePlayer(toPlayer, playerZone, true, "gang_ram");
            if (closing > 6f) ShakeAllLatched = true;
            Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(c.Point, Player.Position.Y + 0.6f), closing, u.Id, closing > 14f ? "KRUNCH" : "SLAM"));
            if (closing > 16f) Moment(ComicMoment.BigRam, "KRUNCH!");
        }

        /// <summary>
        /// The car changed mid-page (Overlook.SwapTo; page 7's Stratos): a fresh car where the old one stands, facing the
        /// same way, the old one left behind. The view rebuilds the car (DriveSession).
        /// </summary>
        public void SwapCar(string id)
        {
            var old = Player;
            Garage.SwitchVehicle(Run, id, new CarDamage(), MathX.Max(Run.Fuel, VehicleCatalog.Get(id).FuelCapacity * 0.8f), false, null);
            Player = new VehicleBody(Run.Spec);
            Player.PlaceOnTrack(Track, old.Loc.Path, old.Loc.S, old.Loc.D);
            Player.Yaw = old.Yaw;
            RecomputeMods();
            Emit(new SimEvent(SimEventType.CarSwapped, Player.Position, 0f, 0, id));
            Moment(ComicMoment.VehicleReveal, Run.Spec.DisplayName.ToUpperInvariant());
        }

        /// <summary>
        /// Hunted (docs/NINE_LEVELS.md page 7): searchlights sweep the lanes from the Syndicate's trucks. In a beam and not
        /// hidden, or showing headlights in a lamp's reach, the alarm rises; hidden is stopped in a wall's shadow with the
        /// lights off ("lights and engine off, and they pass"). Full, the Syndicate's trucks come for the car from behind,
        /// and the alarm rests a while. The hardest skill on this page is standing still.
        /// </summary>
        private void Searchlights(float dt)
        {
            if (Def.Searchlights.Count == 0) return;
            _spottedCool -= dt;
            for (int i = 0; i < Def.Searchlights.Count; i++)
            {
                var l = Def.Searchlights[i];
                var f = Track.Main.Sample(MathX.Clamp(l.S, 0f, Track.Main.Length));
                while (BeamYaw.Count <= i) BeamYaw.Add(0f);
                BeamYaw[i] = f.Yaw + (l.Aim + l.Sweep * MathX.Sin(Time * MathX.TwoPi / l.Period + i * 1.7f)) * MathX.Deg2Rad;
            }
            // How fast they notice: moving in a beam, at once (a third of a second); stopped in one in the open, in two
            // thirds; headlights anywhere in a lamp's reach, in under two seconds. Stopped in a shadow, dark: never.
            float rise = 0f;
            if (!(LightsOff && Player.Speed < 1f && InShadow(Player.Pos2)))
            {
                if (InBeam(Player.Pos2, 0f)) rise = Player.Speed > 1f ? 3f : 1.5f;
                else if (!LightsOff && InBeam(Player.Pos2, 180f)) rise = 0.6f;
            }
            Alarm = rise > 0f ? MathX.Min(1f, Alarm + dt * rise) : MathX.Max(0f, Alarm - dt * 0.3f);
            if (Alarm < 1f || _spottedCool > 0f) return;
            Alarm = 0f;
            _spottedCool = 20f;
            Emit(new SimEvent(SimEventType.Spotted, Player.Position, 0f, 0, "SPOTTED!"));
            Gangs.SpawnWave(new GangWave { FromAhead = false, SpawnGap = 70f, Units = { GangRole.Raider, GangRole.Raider }, Announce = "They've seen us!" });
        }

        /// <summary>June counting from the lightning to its thunder (page 4), by whole seconds.</summary>
        public static readonly string[] Counts = { "One!", "One... two.", "One... two... three.", "One... two... three... four." };

        /// <summary>What June says after the watch's time (page 8): ahead, on it, behind, losing it. Each is voiced on its
        /// own, after the time's own clip (Voicing.Sentences).</summary>
        public static readonly string[] WatchCalls = { "We're ahead of it.", "Right on it.", "We're behind.", "We're losing it, Cal." };

        /// <summary>The watch's time as June reads it: "11:42."</summary>
        public static string WatchClock(int min) => $"{min / 60}:{min % 60:00}.";

        /// <summary>The watch (page 8): the page's time so far, carried over a restart from its checkpoint.</summary>
        public float WatchTime => Progress.WatchAt + Time - _watchSince;

        /// <summary>Seconds behind the watch's pace at a metre (negative: ahead).</summary>
        public float Late(float mainS) => Def.Watch == null ? 0f : WatchTime - mainS / Def.Watch.Pace;

        /// <summary>
        /// The watch at a checkpoint (docs/NINE_LEVELS.md page 8: "June reads the watch aloud at every checkpoint"): she
        /// says the time, and whether they're ahead or behind. A slow run never fails on time ("The time is real but
        /// kind"): far behind, she only says they're losing it.
        /// </summary>
        private void ReadTheWatch(float mainS)
        {
            var w = Def.Watch;
            float late = Late(mainS);
            int min = w.StartMin + (int)(w.SpanMin * WatchTime / (Def.EndMainS / w.Pace));
            string say = WatchCalls[late < -8f ? 0 : late < 8f ? 1 : late < w.Slack ? 2 : 3];
            Dialogue.PlayBark(new DialogueLine { Who = Speaker.June, Text = WatchClock(min) + " " + say });
            Progress.WatchAt = WatchTime;
            _watchSince = Time;
        }

        /// <summary>
        /// The Choice (LevelDef.Pedal; docs/NINE_LEVELS.md page 8): Bishop pulls alongside and makes his offer. The pedal
        /// answers it: the brake held, Cal looks at June (choice 0); the throttle held to the floor, he's already answered
        /// (choice 1). When the talk ends the Prelate rams the car into the barrier, and goes on ahead.
        /// </summary>
        private void Pedal(DriveInput drive, float dt)
        {
            var pc = Def.Pedal;
            if (pc == null || _pedal == 2) return;
            if (_pedal == 0)
            {
                if (Player.Loc.MainS < pc.S || Def.Boss == null) return;
                _pedal = 1;
                var b = Boss != null && !Boss.Removed ? Boss : BossSys.Spawn(Def.Boss);
                b.Pattern = BossPattern.Alongside;
                if (Def.Conversations.TryGetValue(pc.Conversation, out var talk)) Dialogue.Play(talk, true);
                return;
            }
            if (Dialogue.Current != null && Dialogue.Current.Id == pc.Conversation)
            {
                if (!Dialogue.AwaitingChoice) return;
                bool brake = drive.Brake > 0.5f, floor = drive.Throttle > 0.9f && drive.Brake < 0.1f;
                _pedalHold = brake ? MathX.Min(0f, _pedalHold) - dt : floor ? MathX.Max(0f, _pedalHold) + dt : 0f;
                if (_pedalHold < -0.4f) Dialogue.Choose(0);
                else if (_pedalHold > 0.8f) Dialogue.Choose(1);
                return;
            }
            // The talk is over: the ram, into the barrier on the right. The car limps on, steaming (frame 8).
            _pedal = 2;
            BishopRams(0.35f);
            if (Boss != null) Boss.Pattern = BossPattern.Leave;
        }

        /// <summary>
        /// Bishop's Prelate rams the car from the left (page 8 after the Choice, page 9's last ram): shoved across to the
        /// right, the left side dented, the engine down to engineTo.
        /// </summary>
        private void BishopRams(float engineTo)
        {
            Player.Velocity += Player.Right * 7f;
            Player.YawRate += 0.5f;
            DamagePlayer(0.1f, HitZone.Left, true, "bishop_ram");
            Run.Damage.Engine = MathX.Min(Run.Damage.Engine, engineTo);
            Run.Damage.DentLeft = 1f;
            Emit(new SimEvent(SimEventType.CarImpact, Player.Position, 18f, -1, "KRUNCH"));
            Moment(ComicMoment.BigRam, "KRUNCH!");
        }

        /// <summary>Page 9: June has the wheel (LevelDef.HandOffS).</summary>
        public bool HandingOff => Def.HandOffS > 0f && Outcome == LevelOutcome.Running && Player.Loc.Path == 0 && Player.Loc.MainS >= Def.HandOffS;

        /// <summary>
        /// Hand-off (docs/NINE_LEVELS.md page 9): in the last minute June holds the wheel. The player's inputs stay the
        /// same, but the car moves the way a ten-year-old steers: gently, a little late, never in a hurry (12 m/s at
        /// most, no boost, no handbrake). Page 9's last ram, before it: Cal hurt.
        /// </summary>
        private void HandOff(ref DriveInput drive, float dt)
        {
            var b = Def.Boss;
            if (b != null && b.RamAt > 0f && !_rammed && Player.Loc.MainS >= b.RamAt && Boss != null && Boss.Active && !Boss.Defeated
                && Vector2.Distance(Boss.Body.Pos2, Player.Pos2) < 30f)
            {
                _rammed = true;
                BishopRams(0.5f);
                Run.SetFlag("cal_hurt");
            }
            if (!HandingOff) { _juneThrottle = drive.Throttle; _juneSteer = drive.Steer; return; }
            float want = Player.Speed > 12f ? 0f : MathX.Min(drive.Throttle, 0.5f);
            _juneThrottle = MathX.MoveTowards(_juneThrottle, want, dt * 0.8f);
            _juneSteer = MathX.MoveTowards(_juneSteer, drive.Steer * 0.85f, dt * 1.5f);
            drive.Throttle = _juneThrottle;
            drive.Steer = _juneSteer;
            drive.Brake = MathX.Min(drive.Brake, 0.4f) + (Player.Speed > 13.5f ? 0.35f : 0f);
            drive.Boost = false;
            drive.Handbrake = false;
        }

        /// <summary>
        /// Whether a point is in a searchlight's beam, as the beams stand now (within its range, and within its cone
        /// widened by margin degrees: the bot asks with a margin, to see a beam coming).
        /// </summary>
        public bool InBeam(Vector2 p, float marginDeg)
        {
            for (int i = 0; i < Def.Searchlights.Count && i < BeamYaw.Count; i++)
            {
                var l = Def.Searchlights[i];
                var at = Track.Main.WorldAt(l.S, l.D);
                var to = p - new Vector2(at.X, at.Z);
                float dist = to.Length();
                if (dist > l.Range || dist < 1f) continue;
                if (MathX.Abs(MathX.WrapAngle(MathX.YawOf(to) - BeamYaw[i])) < (l.Cone + marginDeg) * MathX.Deg2Rad) return true;
            }
            return false;
        }

        /// <summary>In the shadow of a wall (LevelDef.Shadows), where a searchlight passing over doesn't show the car.</summary>
        public bool InShadow(Vector2 p)
        {
            foreach (var sh in Def.Shadows)
            {
                var w = Track.Main.WorldAt(sh.X, sh.Y);
                if (Vector2.DistanceSquared(p, new Vector2(w.X, w.Z)) < sh.Z * sh.Z) return true;
            }
            return false;
        }

        /// <summary>
        /// Lightning sight and the tornado (docs/NINE_LEVELS.md page 4). A flash every LightningEvery seconds or so, a
        /// little more or less, its thunder one to four seconds after; June counts the seconds out loud (the player's
        /// timer to the next flash, roughly). Each tornado crosses the road when the car comes up to it: inside its funnel
        /// the car is shoved with the wind, lifted and battered, and the dead are taken up.
        /// </summary>
        private void Storm(float dt)
        {
            if (Def.LightningEvery > 0f)
            {
                if (Time >= _nextFlash)
                {
                    var rng = new Rng(Def.Seed * 31 + _flashes * 7);
                    float delay = rng.Range(1f, 4f);
                    Emit(new SimEvent(SimEventType.Lightning, Player.Position, delay, _flashes, null));
                    _thunderAt = Time + delay;
                    int count = (int)System.Math.Round(delay);
                    if (!Dialogue.Busy)
                        Dialogue.PlayBark(new DialogueLine { Who = Speaker.June, Text = Counts[MathX.Clamp(count, 1, Counts.Length) - 1] });
                    _flashes++;
                    _nextFlash = Time + Def.LightningEvery * rng.Range(0.7f, 1.3f);
                }
                if (_thunderAt > 0f && Time >= _thunderAt) { _thunderAt = -1f; Emit(new SimEvent(SimEventType.Thunder, Player.Position, 1f, 0, "KRAKOOM")); }
            }
            for (int i = 0; i < Def.Tornadoes.Count; i++)
            {
                var tw = Def.Tornadoes[i];
                while (Funnels.Count <= i) { Funnels.Add(new Vector2(float.NaN)); _funnelT.Add(-1f); }
                if (_funnelT[i] < 0f)
                {
                    if (Player.Loc.Path != 0 || Player.Loc.MainS < tw.TriggerS) continue;
                    _funnelT[i] = 0f;
                }
                _funnelT[i] += dt;
                float d = tw.FromD + MathX.Sign(-tw.FromD) * tw.Speed * _funnelT[i];
                if (MathX.Abs(d) > MathX.Abs(tw.FromD) + 1f) { Funnels[i] = new Vector2(float.NaN); continue; }
                var w = Track.Main.WorldAt(tw.CrossS, d);
                var at = new Vector2(w.X, w.Z);
                Funnels[i] = at;
                foreach (var z in Zombies.All)
                    if (z.Alive && Vector2.Distance(z.Pos2, at) < tw.Radius) z.Removed = true;
                float r = Vector2.Distance(Player.Pos2, at);
                if (r > tw.Radius) continue;
                float k = 1f - r / tw.Radius;
                if (!Progress.Called.Contains("funnel" + i))
                {
                    // Into its wall of debris: a hit the first time.
                    Progress.Called.Add("funnel" + i);
                    DamagePlayer(0.06f, HitZone.Top, true, "tornado");
                    Emit(new SimEvent(SimEventType.CarImpact, Player.Position, 12f, -1, "WHAM"));
                }
                var across = Track.Main.Sample(tw.CrossS).Right * MathX.Sign(-tw.FromD);
                var round = new Vector2(-(Player.Pos2 - at).Y, (Player.Pos2 - at).X) / MathX.Max(1f, r);
                Player.Velocity += (across * 9f + round * 7f) * (k * dt);
                DamagePlayer(0.14f * k * dt, HitZone.Top, false, "tornado");
                if (k > 0.5f) ShakeAllLatched = true;
            }
        }

        /// <summary>
        /// The road eats itself (docs/NINE_LEVELS.md page 3; LevelDef.Collapse): the bridge falls in behind the car, span
        /// by span, at a steady pace, so speed is life. The dead and the gangs on a span go down with it; the car too, and
        /// that's the page failed. In the Panel Run the collapse closes right up behind the car, as frame 3 has the last
        /// span dropping away behind its rear wheels, and never catches it.
        /// </summary>
        private void Collapse(float dt)
        {
            var c = Def.Collapse;
            if (c == null) return;
            float s = Player.Loc.Path == 0 ? Player.Loc.MainS : -1f;
            if (CollapseFront < 0f)
            {
                if (s < c.TriggerS) return;
                CollapseFront = MathX.Max(c.S0, s - c.Lead);
            }
            CollapseFront = MathX.Min(c.S1, CollapseFront + c.Speed * dt);
            if (InPanelRun) CollapseFront = MathX.Clamp(MathX.Max(CollapseFront, s - 14f), c.S0, s - 9f);
            while (_spansDown < (int)((CollapseFront - c.S0) / c.Span))
            {
                var at = Track.Main.Sample(c.S0 + (_spansDown + 0.5f) * c.Span).Position;
                Emit(new SimEvent(SimEventType.SpanFell, at, 0f, _spansDown, _spansDown == 0 ? "KRRRAKK" : "KRAKK"));
                _spansDown++;
            }
            float front = CollapseFront;
            foreach (var z in Zombies.All)
                if (z.Alive && z.Loc.Path == 0 && z.Loc.MainS > c.S0 && z.Loc.MainS < front) z.Removed = true;   // gone with the span
            foreach (var u in Gangs.Units)
                if (u.Active && u.Body.Loc.Path == 0 && u.Body.Loc.MainS > c.S0 && u.Body.Loc.MainS < front) Gangs.Wreck(u);
            if (s > c.S0 && s < front - 1f && !InPanelRun) Fail("The bridge went down under you.");
        }

        /// <summary>
        /// Lights off (docs/NINE_LEVELS.md page 6). The player switches the headlights; with them off the sky fills with
        /// stars, and after a few seconds of dark driving June names the next constellation (LevelDef.StarTalk, in
        /// order; each is kept, through a restart from a checkpoint). That counts as hearing her, for the Kept tick.
        /// Lights back on stops her mid-sentence. The Panel Run is driven dark, as frame 5 is: the headlights come on
        /// for the frame itself (the view's freeze).
        /// </summary>
        private void Lights(bool toggle, float dt)
        {
            if (!Def.LightsRule) return;
            bool off = LightsOff;
            if (toggle) off = !off;
            if (InPanelRun) off = true;
            if (off != LightsOff)
            {
                LightsOff = off;
                Emit(new SimEvent(SimEventType.LightsSwitched, Player.Position, 0f, off ? 1 : 0, null));
                if (!off && Dialogue.Current != null && Def.StarTalk.Contains(Dialogue.Current.Id)) Dialogue.Stop();
                _darkTime = 0f;
            }
            if (!LightsOff || Progress.StarsNamed >= Def.StarTalk.Count || Dialogue.Busy || Player.Speed < 3f) return;
            _darkTime += dt;
            if (_darkTime < 6f) return;
            _darkTime = 0f;
            if (Def.Conversations.TryGetValue(Def.StarTalk[Progress.StarsNamed], out var talk)) Dialogue.Play(talk);
            Progress.StarsNamed++;
            Progress.JuneHeard = true;
        }

        /// <summary>While a whip lands, the side it swings to (1 right, -1 left); else 0.</summary>
        public float WhipSide => _whipWindow > 0f ? _whipSide : 0f;

        /// <summary>
        /// The tail-whip (docs/NINE_LEVELS.md page 5; side-on there's no steering, so a slide is the weapon). DRIFT pulled
        /// with a gang's rider, buggy or boss alongside kicks the car's tail across toward it; for 0.4 s whatever the
        /// tail's corner reaches is hit, once: a bike goes down, a buggy spins out, a grader's back wheels take a whip.
        /// (Left to the car's own slide and the contact solver, the tail never swept across a lane in the half second
        /// the handbrake is held.) <paramref name="pressed"/> is the player's own press, so a whip still lands in a bend
        /// whose drift the cue holds; not the press that answers the cue (DriftCue).
        /// </summary>
        private void TailWhip(bool pressed, float dt)
        {
            _whipCooldown -= dt;
            if (pressed && _whipCooldown <= 0f && !Circling && Player.Speed > 8f && Player.Grounded)
            {
                float side = SideSteer.Alongside(this);
                if (side != 0f)
                {
                    _whipSide = side;
                    _whipWindow = 0.4f;
                    _whipCooldown = 0.9f;
                    _whipped.Clear();
                    Player.YawRate -= side * 2.2f;                   // the nose away, the tail across,
                    Player.Velocity += Player.Right * (side * 4f);    // and the car sliding over toward it
                }
            }
            if (_whipWindow <= 0f) return;
            _whipWindow -= dt;
            var tail = Player.Pos2 - Player.Forward * (Player.Spec.HalfLength * 0.8f) + Player.Right * (_whipSide * Player.Spec.HalfWidth);
            foreach (var u in Gangs.Units)
            {
                if (!u.Active || _whipped.Contains(u.Id) || !Reaches(u.Body, tail)) continue;
                _whipped.Add(u.Id);
                u.Body.SpinTimer = 1.8f;
                u.Body.YawRate += _whipSide * 3.2f;
                u.Body.Velocity += Player.Right * (_whipSide * 6f);
                Gangs.DamageUnit(u, u.Role == GangRole.Bike ? u.MaxHp + 1f : u.MaxHp * 0.6f, "whip");
                Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(tail, Player.Position.Y + 0.6f), 8f, u.Id, "WHAM"));
                Moment(ComicMoment.BigRam, "WHIP!");
                DamagePlayer(0.008f * Mods.RamTakenMul, _whipSide > 0f ? HitZone.Right : HitZone.Left, true, "whip");
            }
            var b = Boss;
            if (b != null && !b.Removed && !b.Defeated && !_whipped.Contains(-1) && Reaches(b.Body, tail))
            {
                _whipped.Add(-1);
                BossSys.Whip(b, tail);
            }
        }

        private static bool Reaches(VehicleBody body, Vector2 point)
        {
            var local = body.ToLocal(point);
            return MathX.Abs(local.X) < body.Spec.HalfWidth + 1.0f && MathX.Abs(local.Y) < body.Spec.HalfLength + 0.8f;
        }

        /// <summary>
        /// A fuel stop under siege (LevelDef.Donut): with DRIFT held near the pumps the car circles them (SideSteer), and
        /// June fills the tank as it goes round. Releasing DRIFT breaks out.
        /// </summary>
        private void Circle(DriveInput drive, float dt)
        {
            var dn = Def.Donut;
            bool was = Circling;
            Circling = false;
            if (dn == null || Player.Loc.Path != 0 || !drive.Handbrake) return;
            var c = Track.Main.WorldAt(dn.S, dn.D);
            float r = Vector2.Distance(Player.Pos2, new Vector2(c.X, c.Z));
            if (r > (was ? dn.Radius + 10f : dn.Reach)) return;
            Circling = true;
            if (Run.Fuel < Spec.FuelCapacity - 0.5f)
            {
                Run.Fuel = MathX.Min(Spec.FuelCapacity, Run.Fuel + Spec.FuelCapacity * dn.FillPerSecond * dt);
                if (Run.Fuel >= Spec.FuelCapacity - 0.5f) Emit(new SimEvent(SimEventType.Refuelled, Player.Position, Run.Fuel, 0, "GLUG"));
            }
        }

        /// <summary>
        /// The circling held on its circle, as the drift assist holds a slide: the car carried round the pumps at the
        /// stop's radius the way it's going, at a donut's pace (10 m/s with GAS, coasting down without), its nose turned
        /// in. A raw handbrake slide at that radius spun out or ran wide off the forecourt.
        /// </summary>
        private void Orbit(DriveInput drive, float dt)
        {
            var dn = Def.Donut;
            var c3 = Track.Main.WorldAt(dn.S, dn.D);
            Vector2 out_ = Player.Pos2 - new Vector2(c3.X, c3.Z);
            float r = MathX.Max(0.5f, out_.Length());
            out_ /= r;
            var v = Player.Velocity;
            float dir = out_.X * v.Y - out_.Y * v.X >= 0f ? 1f : -1f;          // anticlockwise from above: 1
            var tangent = dir > 0f ? new Vector2(-out_.Y, out_.X) : new Vector2(out_.Y, -out_.X);
            float speed = drive.Throttle > 0.2f ? 10f : MathX.Max(0f, v.Length() - 4f * dt);
            var want = tangent * speed - out_ * MathX.Clamp((r - dn.Radius) * 1.2f, -4f, 4f);
            Player.Velocity = Vector2.Lerp(v, want, 1f - MathX.Exp(-3f * dt));
            float yaw = MathX.YawOf(tangent) - dir * 0.6f;                      // nose in
            Player.Yaw += MathX.WrapAngle(yaw - Player.Yaw) * (1f - MathX.Exp(-4f * dt));
            Player.YawRate = -dir * speed / dn.Radius;
        }

        private void BreakObstacle(Obstacle o)
        {
            o.Broken = true;
            if (o.Placement >= 0) Progress.BrokenProps.Add(o.Placement);
        }

        // ------------------------------------------------------------------ gear and hazards

        private void UpdateGear(PlayerCommands cmd, float dt)
        {
            HarpoonCooldown -= dt;
            if (cmd.CycleGear && GearCharges.Count > 0)
            {
                var kinds = new List<GearKind>(GearCharges.Keys);
                kinds.Sort();
                int idx = kinds.IndexOf(SelectedGear);
                SelectedGear = kinds[(idx + 1) % kinds.Count];
                Emit(new SimEvent(SimEventType.GearUsed, Player.Position, GearCharges[SelectedGear], (int)SelectedGear, "select"));
            }
            if (!cmd.UseGear || SelectedGear == GearKind.None || Def.IsLeisure || NearbyFind != null) return;
            if (!GearCharges.TryGetValue(SelectedGear, out int left) || left <= 0)
            {
                Emit(new SimEvent(SimEventType.GearEmpty, Player.Position, 0, (int)SelectedGear));
                return;
            }
            Vector2 rear = Player.Pos2 - Player.Forward * (Spec.HalfLength + 1.6f);
            Vector3 rear3 = MathX.X0Z(rear, Player.Position.Y);
            switch (SelectedGear)
            {
                case GearKind.OilSlick:
                    Hazards.Add(new Hazard { Kind = HazardKind.OilSlick, Position = rear3, Radius = 3.3f, Life = 14f });
                    break;
                case GearKind.Caltrops:
                    Hazards.Add(new Hazard { Kind = HazardKind.Caltrops, Position = rear3, Radius = 2.8f, Life = 16f });
                    break;
                case GearKind.SmokeScreen:
                    Hazards.Add(new Hazard { Kind = HazardKind.Smoke, Position = rear3, Radius = 9f, Life = 4.5f, Drift = Player.Velocity * 0.35f });
                    break;
                case GearKind.Harpoon:
                    if (HarpoonCooldown > 0f) return;
                    if (!FireHarpoon()) { Emit(new SimEvent(SimEventType.GearEmpty, Player.Position, 0, (int)GearKind.Harpoon, "no target")); return; }
                    HarpoonCooldown = 6f;
                    break;
            }
            if (SelectedGear != GearKind.Harpoon) GearCharges[SelectedGear] = left - 1;
            Emit(new SimEvent(SimEventType.GearUsed, rear3, GearCharges[SelectedGear], (int)SelectedGear, GearWord(SelectedGear)));
        }

        private static string GearWord(GearKind k)
        {
            switch (k)
            {
                case GearKind.OilSlick: return "SPLOOSH";
                case GearKind.Caltrops: return "TINK TINK";
                case GearKind.SmokeScreen: return "FSSSH";
                default: return "THWIP";
            }
        }

        private bool FireHarpoon()
        {
            GangUnit best = null;
            float bestScore = float.MaxValue;
            foreach (var u in Gangs.Units)
            {
                if (!u.Active) continue;
                Vector2 l = Player.ToLocal(u.Body.Pos2);
                if (MathX.Abs(l.X) < 1.2f || MathX.Abs(l.X) > 15f || MathX.Abs(l.Y) > 10f) continue;
                float score = l.Length() - (u.Role == GangRole.Bike ? 6f : 0f);
                if (score < bestScore) { bestScore = score; best = u; }
            }
            if (best != null)
            {
                Vector2 away = MathX.SafeNormalize(best.Body.Pos2 - Player.Pos2, Player.Right);
                Emit(new SimEvent(SimEventType.Harpooned, best.Body.Position, 0, best.Id, "THWIP!"));
                if (best.Role == GangRole.Bike)
                {
                    best.HarpoonTimer = 0.5f;
                    best.Body.ApplyImpulse(away * best.Body.Mass * 9f, best.Body.Pos2 + best.Body.Forward);
                }
                else
                {
                    Gangs.DamageUnit(best, 55f, "harpoon");
                    best.Body.ApplyImpulse(away * best.Body.Mass * 3f, best.Body.Pos2 - best.Body.Forward * 2f);
                }
                return true;
            }
            var boss = Boss;
            if (boss != null && boss.Active && !boss.Defeated)
            {
                Vector2 l = Player.ToLocal(boss.Body.Pos2);
                if (MathX.Abs(l.X) < 16f && MathX.Abs(l.Y) < 12f && MathX.Abs(l.X) > 1.5f)
                {
                    // The tank on the side facing us.
                    Vector2 lb = boss.Body.ToLocal(Player.Pos2);
                    BossSys.HitWeakPoint(boss, lb.X < 0f ? 0 : 1, 25f);
                    Emit(new SimEvent(SimEventType.Harpooned, boss.Body.Position, 0, -1, "THWIP!"));
                    return true;
                }
            }
            return false;
        }

        private void UpdateHazards(float dt)
        {
            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                h.Age += dt;
                h.Position += MathX.X0Z(h.Drift * dt);
                if (h.Dead) { Hazards.RemoveAt(i); continue; }
                Vector2 c = MathX.XZ(h.Position);
                foreach (var u in Gangs.Units)
                {
                    if (!u.Active) continue;
                    if (Vector2.DistanceSquared(u.Body.Pos2, c) > h.Radius * h.Radius) continue;
                    switch (h.Kind)
                    {
                        case HazardKind.OilSlick:
                            if (u.Body.SpinTimer <= 0f && u.Body.Speed > 8f)
                            {
                                u.Body.SpinTimer = 1.6f;
                                u.Body.YawRate = (_rng.Chance(0.5f) ? 1f : -1f) * 4f;
                                Emit(new SimEvent(SimEventType.GangHit, u.Body.Position, 0, u.Id, "oil"));
                            }
                            break;
                        case HazardKind.Caltrops:
                            if (u.TireBlownTimer <= 0f)
                            {
                                u.TireBlownTimer = 7f;
                                Gangs.DamageUnit(u, 10f, "caltrops");
                            }
                            break;
                        case HazardKind.Smoke:
                            u.BlindTimer = MathX.Max(u.BlindTimer, 0.8f);
                            break;
                    }
                }
                var boss = Boss;
                if (boss != null && boss.Active && !boss.Defeated && h.Kind == HazardKind.OilSlick && boss.Body.SpinTimer <= 0f
                    && Vector2.DistanceSquared(boss.Body.Pos2, c) < h.Radius * h.Radius)
                {
                    boss.Body.SpinTimer = 0.6f;
                    boss.Body.YawRate = 1.2f;
                }
            }
        }

        // ------------------------------------------------------------------ pickups and June

        private void UpdatePickups()
        {
            Vector2 p = Player.Pos2;
            foreach (var k in Pickups)
            {
                if (k.Collected) continue;
                if (MathX.Abs(k.MainS - Player.Loc.MainS) > 30f) continue;
                if (Vector2.DistanceSquared(p, MathX.XZ(k.Position)) > k.Radius * k.Radius) continue;
                k.Collected = true;
                Progress.CollectedPickups.Add(k.Id);
                switch (k.Kind)
                {
                    case PickupKind.Fuel:
                    case PickupKind.FuelCache:
                        Run.Fuel = MathX.Min(Spec.FuelCapacity, Run.Fuel + k.Amount);
                        break;
                    case PickupKind.Scrap: Run.Scrap += (int)k.Amount; break;
                    case PickupKind.Battery: Run.AddPart(PartKind.Battery, 1); break;
                    case PickupKind.SpareTire: Run.AddPart(PartKind.Tire, 1); break;
                    case PickupKind.FuelLine: Run.AddPart(PartKind.FuelLine, 1); break;
                }
                Emit(new SimEvent(SimEventType.PickupCollected, k.Position, k.Amount, (int)k.Kind, PickupLabel(k)));
                if (k.Kind == PickupKind.Battery) Bark("found_battery", 0f);
                if (k.Kind == PickupKind.FuelCache) Bark("found_cache", 0f);
            }
        }

        public static string PickupLabel(Pickup k)
        {
            switch (k.Kind)
            {
                case PickupKind.Fuel: return "+" + (int)k.Amount + " FUEL";
                case PickupKind.FuelCache: return "FUEL CACHE +" + (int)k.Amount;
                case PickupKind.Scrap: return "+" + (int)k.Amount + " SCRAP";
                case PickupKind.Battery: return "BATTERY";
                case PickupKind.SpareTire: return "SPARE TIRE";
                default: return "FUEL LINE";
            }
        }

        private void UpdateJune(PlayerCommands cmd, float dt)
        {
            float bond = Run.Bond;
            float s = Player.Loc.MainS;

            // Calls on the big ones ahead.
            if (June.CanSpot(bond) && !Def.IsLeisure)
            {
                foreach (var z in Zombies.All)
                {
                    if (!z.Alive || (z.Type != ZombieType.Brute && z.Type != ZombieType.Bloater) || _calledZombies.Contains(z.Id)) continue;
                    float ahead = z.Loc.MainS - s;
                    if (ahead > 15f && ahead < 75f)
                    {
                        _calledZombies.Add(z.Id);
                        Bark(z.Type == ZombieType.Brute ? "brute_ahead" : "bloater_ahead", 5f);
                    }
                }
            }

            // Fuel and detour spotting.
            if (June.CanSpotFuel(bond))
            {
                foreach (var k in Pickups)
                {
                    if (k.Collected || k.Spotted) continue;
                    if (k.Kind != PickupKind.Fuel && k.Kind != PickupKind.FuelCache) continue;
                    float ahead = k.MainS - s;
                    if (ahead < 10f || ahead > 140f) continue;
                    k.Spotted = true;
                    Emit(new SimEvent(SimEventType.PickupSpotted, k.Position, k.Amount, k.Id));
                    float side = Vector2.Dot(MathX.XZ(k.Position) - Player.Pos2, Player.Right);
                    Bark(side < 0 ? "fuel_left" : "fuel_right", 10f);
                }
                for (int i = 1; i < Track.Paths.Count; i++)
                {
                    var det = Track.Paths[i];
                    string key = "detour_" + det.Id;
                    if (Progress.Called.Contains(key)) continue;
                    float ahead = det.JoinMainS - s;
                    if (ahead > 40f && ahead < 170f)
                    {
                        Progress.Called.Add(key);
                        Bark("detour", 0f);
                    }
                }
            }
            else
            {
                foreach (var k in Pickups) if (!k.Hidden) k.Spotted = false;
            }

            // Detour entered (for scripting and the run tally).
            if (Player.Loc.Path != 0)
            {
                string key = "entered_" + Track.Paths[Player.Loc.Path].Id;
                if (!Progress.Called.Contains(key))
                {
                    Progress.Called.Add(key);
                    Run.Detours++;
                    FireEvent(TriggerKind.DetourEntered, Track.Paths[Player.Loc.Path].Id);
                }
            }

            if (cmd.QuickFix && !Def.IsLeisure)
            {
                if (June.CanQuickFix(bond) && QuickFixAvailable)
                {
                    QuickFixAvailable = false;
                    var part = Run.Damage.MostDamaged();
                    Run.Damage.Repair(part, 0.25f);
                    Emit(new SimEvent(SimEventType.QuickFix, Player.Position, 0.25f, (int)part, DamageModel.PartName(part)));
                    Bark("quickfix", 0f);
                }
                else Emit(new SimEvent(SimEventType.Prompt, Player.Position, 2f, -1, June.CanQuickFix(bond) ? "June already patched this stretch" : "June isn't ready to help with that yet"));
            }

            if (cmd.Flare && !Def.IsLeisure)
            {
                if (June.CanFlare(bond) && FlaresLeft > 0)
                {
                    FlaresLeft--;
                    int hit = 0;
                    foreach (var u in Gangs.Units)
                    {
                        if (!u.Active) continue;
                        float rel = u.Body.Loc.MainS - s;
                        if (rel < 5f && rel > -55f) { u.BlindTimer = 3.5f; hit++; }
                    }
                    Emit(new SimEvent(SimEventType.Flare, Player.Position, hit, 0, "FZZZT"));
                    Bark("flare", 0f);
                }
            }
        }

        private void UpdateLeisure(PlayerCommands cmd, float dt)
        {
            // Photographs of landmarks (any level, but leisure drives are where they matter).
            LandmarkInView = null;
            float best = float.MaxValue;
            foreach (var lm in Def.Landmarks)
            {
                if (Run.Photos.Contains(lm.Id)) continue;
                Vector3 w = Track.Paths[lm.Path].WorldAt(lm.S, lm.D);
                Vector2 to = MathX.XZ(w) - Player.Pos2;
                float dist = to.Length();
                // From 260 m: at 170 a landmark was in view for under four seconds at the speeds the owner drove
                // Level 8 (160 km/h; playtest, 29 Nov 2026).
                if (dist < 10f || dist > 260f) continue;
                // Ahead of the car; side-on, across the road from the camera, abreast of the car or a little either way.
                float cos = Def.SideOn ? Vector2.Dot(to / dist, -Player.Right * CameraSide) : Vector2.Dot(to / dist, Player.Forward);
                if (cos < (Def.SideOn ? 0.35f : 0.5f)) continue;
                if (dist < best) { best = dist; LandmarkInView = lm; }
            }
            if (cmd.Photo)
            {
                if (LandmarkInView != null)
                {
                    var lm = LandmarkInView;
                    Run.Photos.Add(lm.Id);
                    Progress.JuneHeard = true;   // stopped for what she pointed at (Kept)
                    AddBond(2f, "photo");
                    Emit(new SimEvent(SimEventType.PhotoTaken, Track.Paths[lm.Path].WorldAt(lm.S, lm.D), 0, Def.Landmarks.IndexOf(lm), lm.Name));
                    Moment(ComicMoment.Photo, "KLIK!");
                    if (lm.JuneLine != null) Dialogue.PlayBark(new DialogueLine { Who = Speaker.June, Text = lm.JuneLine });
                    FireEvent(TriggerKind.Photo, lm.Id);
                    LandmarkInView = null;
                }
                else Emit(new SimEvent(SimEventType.PhotoTaken, Player.Position, 0, -1, null));
            }

            // Overlooks: pull over and talk.
            NearOverlook = null;
            foreach (var ov in Def.Overlooks)
            {
                if (Progress.UsedOverlooks.Contains(ov.Id)) continue;
                Vector3 w = Track.Main.WorldAt(ov.S, ov.D);
                if (Vector2.DistanceSquared(MathX.XZ(w), Player.Pos2) > ov.Radius * ov.Radius) continue;
                NearOverlook = ov;
                if (ov.Forced && Player.Speed >= 1.6f && !HoldingAtOverlook) _forceStop = true;
                if (!Progress.Called.Contains("ov_" + ov.Id))
                {
                    Progress.Called.Add("ov_" + ov.Id);
                    Emit(new SimEvent(SimEventType.OverlookAvailable, w, 0, 0, ov.Name));
                }
                if (Player.Speed < 1.6f && !HoldingAtOverlook)
                {
                    Progress.UsedOverlooks.Add(ov.Id);
                    HoldingAtOverlook = true;
                    _holding = ov;
                    _holdPump = ov.Pump;
                    if (!ov.Pump) Progress.JuneHeard = true;   // pulled over where she asked (Kept)
                    _leaveOverlookTimer = 0f;
                    AddBond(4f, "overlook");
                    Emit(new SimEvent(SimEventType.OverlookStop, w, 0, 0, ov.Name));
                    if (ov.Conversation != null && Def.Conversations.TryGetValue(ov.Conversation, out var conv)) Dialogue.Play(conv, true);
                    FireEvent(TriggerKind.Overlook, ov.Id);
                }
            }

            // The car radio.
            if (Def.RadioStations.Count > 0)
            {
                if (cmd.RadioNext)
                {
                    RadioIndex = (RadioIndex + 1) % Def.RadioStations.Count;
                    Run.RadioStation = Def.RadioStations[RadioIndex];
                    Emit(new SimEvent(SimEventType.RadioChanged, Player.Position, 0, RadioIndex, Run.RadioStation));
                }
                if (cmd.AskJuneRadio)
                {
                    // She always goes for the surf station, then teases you about it.
                    int pick = Math.Max(0, Def.RadioStations.FindIndex(st => st.Contains("Surf")));
                    RadioIndex = pick;
                    Run.RadioStation = Def.RadioStations[pick];
                    Emit(new SimEvent(SimEventType.RadioChanged, Player.Position, 1, RadioIndex, Run.RadioStation));
                    if (!Progress.Called.Contains("radio_pick"))
                    {
                        Progress.Called.Add("radio_pick");
                        AddBond(3f, "radio");
                        FireEvent(TriggerKind.RadioPick, null);
                    }
                    Bark("radio_pick", 0f);
                }
            }
        }

        private void UpdateSalvage()
        {
            NearbyFind = null;
            for (int i = 0; i < Def.Salvage.Count; i++)
            {
                var f = Progress.Finds[i];
                if (f.Taken || f.Stripped) continue;
                var sd = Def.Salvage[i];
                Vector3 w = Track.Paths[sd.Path].WorldAt(sd.S, sd.D);
                if (Vector2.DistanceSquared(MathX.XZ(w), Player.Pos2) > 10f * 10f) continue;
                if (Player.Speed > 3f) continue;
                NearbyFind = f;
                if (!Progress.Called.Contains("salv_" + f.Id))
                {
                    Progress.Called.Add("salv_" + f.Id);
                    Emit(new SimEvent(SimEventType.SalvageAvailable, w, 0, i, f.Spec.DisplayName));
                    FireEvent(TriggerKind.Salvage, f.Id);
                }
            }
        }

        /// <summary>Pops the hood of the nearby find (the Salvage Check). The view shows the reveal.</summary>
        public SalvageFind PopHood(SalvageFind f)
        {
            if (f == null) return null;
            f.Checked = true;
            if (f.Condition == SalvageCondition.Ready && f.Spec.Rarity >= 2) Moment(ComicMoment.VehicleReveal, "VRRRM!");
            return f;
        }

        /// <summary>Takes the find: swaps the car the sim drives, leaving the old one parked.</summary>
        public bool TakeFind(SalvageFind f)
        {
            if (f == null || f.CanTake(Run) != null) return false;
            int idx = Progress.Finds.IndexOf(f);
            string oldId = Run.VehicleId;
            Vector3 pos = Player.Position;
            float yaw = Player.Yaw;
            if (!f.Take(Run, true, Def.Location)) return false;

            // The found car's obstacle goes away; our old car is parked where the new one was.
            foreach (var o in Obstacles) if (o.Tag == "salvage:" + f.Id) o.Broken = true;
            var sd = Def.Salvage[idx];
            Vector3 w = Track.Paths[sd.Path].WorldAt(sd.S, sd.D);
            var newBody = new VehicleBody(Run.Spec);
            newBody.Position = w;
            newBody.Yaw = Track.Paths[sd.Path].Sample(sd.S).Yaw + sd.YawDeg * MathX.Deg2Rad;
            newBody.Loc = Track.Locate(MathX.XZ(w), Player.Loc);
            var old = new Obstacle(MathX.XZ(pos), yaw)
            {
                Id = _obstacleIds++, Kind = ObstacleKind.Wreck, Model = oldId, Tag = "parked",
                HalfX = VehicleCatalog.Get(oldId).HalfWidth, HalfZ = VehicleCatalog.Get(oldId).HalfLength, Height = VehicleCatalog.Get(oldId).Height,
                GroundY = pos.Y, MainS = Player.Loc.MainS,
            };
            Obstacles.Add(old);
            _static.Add(old);
            _static.Sort((a, b) => a.MainS.CompareTo(b.MainS));
            Player = newBody;
            RecomputeMods();
            Emit(new SimEvent(SimEventType.ComicMoment, w, 0, (int)ComicMoment.VehicleReveal, Run.Spec.DisplayName));
            return true;
        }

        public int StripFind(SalvageFind f)
        {
            if (f == null) return 0;
            int scrap = f.Strip(Run);
            foreach (var o in Obstacles) if (o.Tag == "salvage:" + f.Id) { o.Tag = "stripped"; }
            Emit(new SimEvent(SimEventType.PickupCollected, Player.Position, scrap, (int)PickupKind.Scrap, "+" + scrap + " SCRAP"));
            return scrap;
        }

        // ------------------------------------------------------------------ end

        private void CheckEnd()
        {
            if (Outcome != LevelOutcome.Running) return;
            if (Player.Loc.Path != 0 || Player.Loc.MainS < Def.EndMainS) return;
            // A page ends in its panel whatever is behind it (a boss left behind drops back in the Panel Run).
            bool bossAlive = Def.Boss != null && !Progress.BossDefeated && Def.Panel == null;
            if (bossAlive)
            {
                if (!_gatePrompted)
                {
                    _gatePrompted = true;
                    GateMessage = "The garage won't open with the war-rig on your tail!";
                    Emit(new SimEvent(SimEventType.Prompt, Player.Position, 4f, -2, GateMessage));
                }
                return;
            }
            Outcome = LevelOutcome.Complete;
            Grade = PageScore.Grade(Def, Progress, true);
            Run.LastLevel = Def.Number;
            FireEvent(TriggerKind.LevelEnd, null);
            Emit(new SimEvent(SimEventType.LevelComplete, Player.Position, 0, Def.Number, Def.SafeStopName ?? Def.Title));
        }

        public void Fail(string reason)
        {
            if (Outcome != LevelOutcome.Running || Def.IsLeisure) return;
            Outcome = LevelOutcome.Failed;
            FailReason = reason;
            Emit(new SimEvent(SimEventType.LevelFailed, Player.Position, 0, 0, reason));
        }
    }

    public static class LevelDefExtensions
    {
        public static bool Radio(this LevelDef d) => d.RadioStations != null && d.RadioStations.Count > 0;
    }
}
