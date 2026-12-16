using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// One level being played (or auto-driven on the title screen): owns the simulation, steps it
    /// at a fixed 60 Hz, interpolates the views between steps, and turns simulation events into
    /// sound, camera shake, print flashes, debris and lettering.
    /// </summary>
    public sealed class DriveSession
    {
        public LevelDef Def { get; private set; }
        public LevelSim Sim { get; private set; }
        public LookPreset Look { get; private set; }
        public VehicleView PlayerView { get; private set; }
        public Hud Hud { get; private set; }
        public bool Attract { get; private set; }
        /// <summary>The robot at the wheel in attract mode (and the look capture), else null.</summary>
        public AutoDriver Bot => _bot;
        /// <summary>
        /// The robot holds the car stopped on the handbrake (the look test's crowd at a stopped car). Not the brake: at a
        /// standstill the brake pedal backs the car up (it ran off at 12 m/s; the Unity check of 30 Nov 2026).
        /// </summary>
        public bool Parked;
        public WorldView World => _world;
        public System.Action<SimEvent> OnEvent;

        private readonly GameObject _root;
        private readonly WorldView _world;
        private readonly EntityViews _entities;
        public EntityViews DiagEntities => _entities;   // DIAG (diag-grass-capture only)
        public int DiagPhotoCmds;   // DIAG: steps whose command carried Photo
        public PlayerCommands? DiagCmd;   // DIAG: a fixed command instead of the driver's
        /// <summary>DIAG (diag-grass-capture only): put the player's car at a world point, stopped, as if it had always been there.</summary>
        public void DiagTeleport(System.Numerics.Vector3 pos, float yaw)
        {
            var b = Sim.Player;
            b.Position = pos; b.Yaw = yaw; b.Velocity = System.Numerics.Vector2.Zero; b.YawRate = 0f; b.VerticalVelocity = 0f;
            b.Loc = Sim.Track.Locate(new System.Numerics.Vector2(pos.X, pos.Z), b.Loc);
            _prev = Copy(b);
        }
        private readonly ChaseCamera _cam;
        public ChaseCamera Camera => _cam;
        private readonly ComicPostFX _post;
        private readonly SkyRig _sky;
        private readonly InputRouter _input;
        private readonly AutoDriver _bot;
        private VehicleBody _prev;
        private VehicleBody _lastPlayerBody;
        private float _acc;
        private readonly List<SimEvent> _events = new List<SimEvent>(64);
        private DialogueLine _lastLine;
        private float _slowMoUntil;
        private float _juneCallUntil;
        // A silent page (SilenceRule): June looking up at Cal after a clean drift (1), or away out of her window after a
        // crash (-1), until the time.
        private int _juneLook;
        private float _juneLookUntil;
        // An authored camera shot in progress (Core/Pages.cs ShotDef), from when, and where a long lens stands.
        private ShotDef _shot;
        private float _shotFrom;
        private System.Numerics.Vector3 _shotSpot;
        private float _lastMainS = -1f;
        private bool _overlookShot;

        public DriveSession(LevelDef def, RunState run, float startS, ChaseCamera cam, ComicPostFX post, SkyRig sky, InputRouter input, bool attract)
        {
            Def = def;
            Attract = attract;
            _cam = cam;
            _post = post;
            _sky = sky;
            _input = input;
            _root = new GameObject("Level " + def.Number + " " + def.Title);
            Look = Palette.For(def);
            ComicMaterials.SetGlobalLook(Look);
            ComicMaterials.SetWet(def.Wet);
            if (_sky != null) _sky.Configure(Look);
            if (_post != null) _post.ApplyLook(Look);

            _world = _root.AddComponent<WorldView>();
            _world.Init(def, Look);
            _entities = _root.AddComponent<EntityViews>();
            _entities.Init(_root.transform, def.HeadlightsOn);
            _world.OnDebris = (p, w) => _entities.Burst(p, new Color(0.5f, 0.4f, 0.3f), 24);

            Sim = new LevelSim(def, run, startS);
            // Side-on levels: the camera alongside (SideRig); the rest behind the car.
            _cam.Side = def.SideOn ? new SideRig(def.Track, _world.LandHeight) : null;
            // Every page ends in its colour-script frame (PanelRig over whichever camera the page has).
            _cam.Panel = def.Panel != null ? new PanelRig(def.Panel, def.Track, _world.LandHeight) : null;
            if (attract)
            {
                _bot = new AutoDriver { ChoiceStyle = 0, TakePhotos = false, StopAtOverlooks = false, DriftBends = def.SideOn };
                _bot.Detours.Add("truck_stop");
            }
            Hud = new Hud { Input = input, Cam = cam.Cam, Minimal = def.IsLeisure, SideOn = def.SideOn, Silent = def.Silent, Lights = def.LightsRule };
            if (def.Wet) _rain = Rain(cam.transform);   // (stood for the lens by FitRain, first in Begin's frame)
            if (def.LightningEvery > 0f || def.Tornadoes.Count > 0) _storm = new StormView(this, _sky, _root.transform);
            if (def.Searchlights.Count > 0) _hunt = new HuntView(this, _root.transform);
            if (def.LookTo != null) _lookTo = Palette.For(def.LookTo, def.LookToTime);
            Bind();
            Trample.Begin(Conv.V(Sim.Player.Position));
            Begin();
        }

        /// <summary>
        /// The first frame of a drive or a restart: the world built round the car, the camera put behind it, then the frame
        /// drawn. The camera outlives the drive (GameFlow keeps one), and it was put behind the car only after that first
        /// frame, whose world streamed round where the camera still stood, the last page's end: the land's tiles just
        /// built round the car were hidden as out of its reach, and until the next frame only the strip along the road
        /// stood, with the scrub on the slopes behind floating in the sky (checker's story run of page 8's outro, shot
        /// on the first frame, 15 Dec 2026).
        /// </summary>
        private void Begin()
        {
            _world.BuildAround(Sim.Player.Loc.MainS);
            PlayerView.Pose(_prev, Sim.Player, 1f, 0f);
            _cam.Snap();
            Render(1f, 0f);
        }

        private void Bind()
        {
            _cam.Side?.Bind(Sim);
            _cam.Panel?.Bind(Sim);
            _world.Bind(Sim);
            _entities.Bind(Sim);
            BuildPlayerView();
            _prev = Copy(Sim.Player);
        }

        private void BuildPlayerView()
        {
            if (PlayerView != null) Object.Destroy(PlayerView.gameObject);
            var spec = Sim.Player.Spec;
            PlayerView = VehicleView.Create(spec, _root.transform, Palette.Hex(spec.PaintHex));
            // The camera holds the car's size on screen, measured on the bare model (before the heroes, upgrades and
            // effects join it): its width, and how far its rear end reaches behind the origin.
            var b = ModelLibrary.MeshBounds(PlayerView.Body);
            var carSize = new Vector2(b.size.x, -(b.center.z - b.extents.z));
            _entities.SetCar(PlayerView.Body, ModelLibrary.MetaOf("cars", spec.Model).deck);
            PlayerView.SeatHeroes(Def.JuneFrontSeat);
            PlayerView.SetUpgrades(Sim.Run.ActiveUpgrades());
            PlayerView.SetRoofDown(Def.RoofDown || spec.RoofRemovable && Def.IsLeisure);
            PlayerView.SetHeadlights(Def.HeadlightsOn && !Sim.LightsOff);   // a car swapped in the dark (page 7) stays dark
            PlayerView.EnableBoostFlame();
            _cam.Target = PlayerView.transform;
            _cam.GroundAt = GroundUnder;
            _cam.NearWheel = spec.Wheelbase * 0.5f;
            _cam.CarWidth = carSize.x > 0.5f ? carSize.x : spec.Width;
            _cam.RearReach = carSize.y > 1f ? carSize.y - 0.3f : spec.Length * 0.5f - 0.3f;
            _lastPlayerBody = Sim.Player;
        }

        /// <summary>The drivable ground's height under a point near the car (the camera's).</summary>
        private float GroundUnder(Vector3 p)
        {
            var xz = new System.Numerics.Vector2(p.x, p.z);
            var loc = Sim.Track.Locate(xz, Sim.Player.Loc);
            return loc.Valid ? Sim.Track.GroundHeight(xz, loc) : p.y - 10f;
        }

        private static VehicleBody Copy(VehicleBody b) => new VehicleBody(b.Spec) { Position = b.Position, Yaw = b.Yaw, Pitch = b.Pitch, Steer = b.Steer, Velocity = b.Velocity };

        // ------------------------------------------------------------ frame

        /// <summary>
        /// Queues the instanced scenery for this frame as seen from <paramref name="eye"/>: a cutscene's panel camera,
        /// which renders while the drive is stopped. Without it the panels had bare land, no city (checker's comic run,
        /// 15 Dec 2026: "the city is burning" over an empty prairie road). The sky and the horizon's rings centre
        /// themselves on whichever camera draws (SkyRig, Horizon).
        /// </summary>
        public void HoldWorld(Vector3 eye) => _world.Hold(eye);

        /// <summary>A frame of the drive; paused, nothing moves, but the scenery is still drawn (WorldView.Hold).</summary>
        public void Update(float dt, bool paused)
        {
            // The clock: a comic moment's brief slow motion, else the drift cue's while it waits for a tap (DriftCue).
            if (!paused) Time.timeScale = Time.unscaledTime < _slowMoUntil ? 0.18f : Attract ? 1f : Sim.DriftCue.TimeScale;
            if (paused) { HoldWorld(_cam.transform.position); return; }

            _acc += dt;
            int steps = 0;
            while (_acc >= LevelSim.FixedDt && steps < 5)
            {
                _prev = Copy(Sim.Player);
                _entities.BeforeStep();
                _entities.BeforeStepBoss();
                _hunt?.BeforeStep();
                _storm?.BeforeStep();
                _input.SteerFor = Sim.Player;
                var cmd = DiagCmd ?? (Parked ? new PlayerCommands { Choice = -1, Drive = new DriveInput { Handbrake = true } }
                        : Attract ? _bot.Drive(Sim, LevelSim.FixedDt) : _input.Consume());   // DIAG: DiagCmd
                if (cmd.Photo && LookCapture.Active) { DiagPhotoCmds++; Debug.Log($"[PhotoDiag] frame {Time.frameCount}: Consume() returned Photo=true; LandmarkInView={(Sim.LandmarkInView != null ? Sim.LandmarkInView.Name : "null")}"); }   // DIAG
                Sim.Tick(LevelSim.FixedDt, cmd);
                _acc -= LevelSim.FixedDt;
                steps++;
                Sim.DrainEvents(_events);
                foreach (var e in _events) Handle(e);
                _events.Clear();
                if (Sim.Player != _lastPlayerBody) { BuildPlayerView(); _prev = Copy(Sim.Player); }
            }
            if (steps == 5) _acc = 0f;
            Render(Mathf.Clamp01(_acc / LevelSim.FixedDt), dt);
            Hud.Tick(dt);
        }

        private void Render(float alpha, float dt)
        {
            _storm?.Tick(alpha);
            _hunt?.Tick(alpha);
            ShiftLook();
            var body = Sim.Player;
            PlayerView.Pose(_prev, body, alpha, dt);
            PlayerView.ShowDamage(Sim.Damage);
            StampPlants(body);
            _entities.Render(alpha, dt);

            // People in the car react.
            var june = PlayerView.Passenger;
            bool stargazing = Sim.Stargazing;   // not at a fuel stop or a hiding place
            if (june != null)
            {
                if (stargazing) june.Pose = PuppetPose.LookUp;
                else if (Time.time < _juneCallUntil) june.Pose = PuppetPose.PassengerPoint;
                else if (Def.IsLeisure && Sim.Dialogue.Current == null && Sim.Run.Bond > 45f && Sim.Player.Loc.MainS > Def.EndMainS * 0.8f) june.Pose = PuppetPose.PassengerSleep;
                else june.Pose = Def.IsLeisure || Def.Silent ? PuppetPose.PassengerSketch : PuppetPose.Passenger;
                june.ShowProp(june.Pose == PuppetPose.PassengerSketch);
                // A silent page: she looks up at Cal from her sketchbook after a clean drift, away out of her window after
                // a crash (SilenceRule), and back down to her drawing.
                june.HasLook = Def.Silent && Time.time < _juneLookUntil;
                if (june.HasLook)
                {
                    var car = PlayerView.transform;
                    june.LookTarget = _juneLook > 0 && PlayerView.Driver != null
                        ? PlayerView.Driver.transform.position + Vector3.up * 0.75f
                        : june.transform.position + car.right * 4f + car.forward * 1.5f + Vector3.up * 0.4f;
                }
            }
            if (PlayerView.Driver != null) PlayerView.Driver.Pose = stargazing ? PuppetPose.LookUp : PuppetPose.Drive;
            UpdateShot(body);

            DialogueActions();

            // From the car as drawn, between the last two steps, as everything the camera frames is (SideRig.Along).
            float ground = PlayerView.transform.position.y;
            var vel = System.Numerics.Vector2.Lerp(_prev.Velocity, body.Velocity, alpha);
            float travel = vel.Length() > 1f ? MathX.YawOf(vel) * Mathf.Rad2Deg : float.NaN;
            _cam.Follow(body.ForwardSpeed, body.Boosting, ground, dt > 0f ? dt : 0.016f, travel);
            // The land and the scenery round the camera where it stands this frame. Ticked before the shot and the camera
            // were placed, they were culled round where it stood the frame before: on a cut to a fixed camera, the
            // short grass (drawn to 56 m on Medium) round the old chase camera's place, 100 m and more off (checker's
            // question, page 2's grass, 16 Dec 2026).
            _world.Tick(body.Loc.MainS, _cam.transform.position, dt);
            if (_rain != null) FitRain(_cam.transform.position, _cam.Cam.fieldOfView);
            if (_post != null)
            {
                // The shutter's smear of the road going by: from about 45 km/h, full by 190, and more while boosting; none
                // from a camera standing by the road (ShotCamera.Stands), which cuts in, so none from its first frame.
                bool stands = _shot != null && ShotCamera.Stands(_shot.Kind);
                _post.Speed = stands ? 0f : Mathf.MoveTowards(_post.Speed, body.Boosting ? 1f : 0f, (dt > 0 ? dt : 0.016f) * 3f);
                _post.Motion = stands ? 0f : Mathf.Clamp01((body.Speed - 12.5f) / 40f);
                _post.Hurt = Def.IsLeisure ? 0f : Mathf.Clamp01((0.5f - Sim.Damage.Integrity) * 2f);
            }

            var audio = AudioDirector.Instance;
            if (audio != null && !Attract)
            {
                audio.SetEngine(body.Spec, body.ForwardSpeed, body.Throttle, body.Brake, body.Boosting, body.Grounded, body.Drifting, 1f - Sim.Damage.Engine);
                audio.SetWind(Mathf.Clamp01(body.Speed / 60f), Def.RoofDown);
                if (!Def.IsLeisure)
                {
                    float threat = Mathf.Clamp01(Sim.Gangs.ActiveCount * 0.25f + (Sim.Boss != null && !Sim.Boss.Defeated ? 1f : 0f) + Sim.Zombies.LatchedCount * 0.2f);
                    audio.SetMusic(Sim.Boss != null && !Sim.Boss.Defeated && !Sim.Boss.Removed ? MusicMode.Boss : MusicMode.Battle, Mathf.Max(0.25f, threat));
                }
            }
        }

        private void DialogueActions()
        {
            var line = Sim.Dialogue.CurrentLine;
            if (line != _lastLine)
            {
                _lastLine = line;
                string act = line?.Action;
                if (act != null && _sky != null)
                {
                    if (act.StartsWith("constellation:"))
                    {
                        string name = act.Substring("constellation:".Length);
                        _sky.ShowConstellation(name);
                        _sky.StarsBoost = 1.5f;
                        // Swing the overlook camera toward the stars she is naming.
                        if (_overlookShot)
                        {
                            var t = PlayerView.transform;
                            Vector3 eye = t.position - t.forward * 4.5f + t.right * 1.2f + Vector3.up * 2.4f;
                            _cam.SetShot(eye, eye + _sky.ConstellationDirection(name) * 60f, 64f);
                        }
                    }
                    else if (act == "look_up") _sky.StarsBoost = 1.5f;
                    else if (act == "stars_fade") { _sky.HideConstellations(); _sky.StarsBoost = 0f; }
                }
            }
            // The overlook: the camera drifts up to the sky while they talk (Overlook.Sky: not at a pump or a hiding place).
            bool want = Sim.Stargazing;
            if (want && !_overlookShot)
            {
                var t = PlayerView.transform;
                _cam.SetShot(t.position - t.forward * 4.5f + t.right * 1.2f + Vector3.up * 2.4f, t.position + t.forward * 20f + Vector3.up * 26f, 62f);
            }
            else if (!want && _overlookShot)
            {
                _cam.ClearShot();
                _sky?.HideConstellations();
                if (_sky != null) _sky.StarsBoost = 0f;
            }
            _overlookShot = want;
        }

        // ------------------------------------------------------------ events

        private void Handle(SimEvent e)
        {
            OnEvent?.Invoke(e);
            if (Attract) return;
            Hud.OnEvent(e, Sim);
            var a = AudioDirector.Instance;
            Vector3 pos = Conv.V(e.Position);
            switch (e.Type)
            {
                case SimEventType.ZombieKilled:
                    a?.SfxAt(e.Value > 25f ? SfxKind.ZombieSplat : SfxKind.ZombieHit, pos, Mathf.Clamp01(0.5f + e.Value / 40f));
                    _entities.Burst(pos + Vector3.up, new Color(0.45f, 0.6f, 0.35f), 6);
                    _cam.Shake(0.05f);
                    break;
                case SimEventType.ZombieLatched: a?.Sfx(SfxKind.MetalClank, 0.8f); _cam.Shake(0.15f); _juneCallUntil = Time.time + 1.5f; break;
                case SimEventType.ZombieShaken: a?.Sfx(SfxKind.ZombieHit); break;
                case SimEventType.BloaterExploded:
                    a?.SfxAt(SfxKind.BloaterPop, pos); _cam.Shake(0.6f); Flash(0.35f);
                    _entities.Burst(pos + Vector3.up, new Color(0.55f, 0.8f, 0.3f), 40);
                    break;
                case SimEventType.BruteStopped: a?.Sfx(SfxKind.BigCrash); _cam.Shake(0.9f); Flash(0.3f); break;
                case SimEventType.BruteSmashed: a?.Sfx(SfxKind.BigCrash); _cam.Shake(0.6f); Flash(0.25f); break;
                case SimEventType.BruteSlam: a?.SfxAt(SfxKind.PanelBang, pos, 1f, 0.7f); a?.SfxAt(SfxKind.ZombieSnarl, pos, 0.9f, 0.7f); _cam.Shake(0.45f); PlayerView.Knock(pos, 2.5f); break;
                case SimEventType.ZombieBlow: a?.SfxAt(SfxKind.PanelBang, pos, 0.8f); _cam.Shake(0.08f); PlayerView.Knock(pos, 0.5f); break;
                case SimEventType.CarImpact:
                    a?.Impact(Mathf.Clamp01(e.Value / 30f), pos);
                    _cam.Shake(Mathf.Clamp(e.Value / 30f, 0.05f, 0.8f));
                    if (e.Value > 12f) { Flash(0.2f); _entities.Burst(pos, new Color(0.9f, 0.75f, 0.4f), 12); }
                    break;
                case SimEventType.WallScrape: a?.Sfx(SfxKind.Scrape, 0.4f); break;
                case SimEventType.DriftStart: a?.Sfx(SfxKind.Skid, Mathf.Clamp01(0.5f + e.Value / 60f)); break;
                case SimEventType.Landed:
                    if (e.Value > 3f) { a?.Sfx(SfxKind.Landing, Mathf.Clamp01(e.Value / 12f)); _cam.Shake(Mathf.Clamp01(e.Value / 15f)); }
                    break;
                case SimEventType.GangWrecked:
                    a?.SfxAt(SfxKind.Explosion, pos); _cam.Shake(0.4f);
                    _entities.Explode(pos + Vector3.up, 0.8f);
                    break;
                case SimEventType.Pit: a?.Sfx(SfxKind.Crash); SlowMo(0.4f); break;
                case SimEventType.Harpooned: a?.Sfx(SfxKind.Harpoon); break;
                case SimEventType.GangSpawned: _juneCallUntil = Time.time + 1.2f; break;
                case SimEventType.BossEntrance: a?.Sfx(SfxKind.Horn); a?.SetMusic(MusicMode.Boss, 1f); SlowMo(0.5f); break;
                case SimEventType.BossTelegraph: a?.Sfx(SfxKind.Horn, 0.6f, 0.8f); _juneCallUntil = Time.time + 1.4f; break;
                case SimEventType.BossHooked: a?.Sfx(SfxKind.Hook); _cam.Shake(0.8f); Flash(0.3f); break;
                case SimEventType.BossWeakPointHit: a?.Sfx(SfxKind.MetalClank); _cam.Shake(0.4f); break;
                case SimEventType.BossWeakPointDestroyed:
                    a?.SfxAt(SfxKind.Explosion, pos); _cam.Shake(0.8f); Flash(0.4f);
                    _entities.Explode(pos + Vector3.up * 1.5f, 1f);
                    break;
                case SimEventType.BossDefeated:
                    a?.SfxAt(SfxKind.Explosion, pos, 1f); _cam.Shake(1.1f); Flash(0.6f); SlowMo(0.7f);
                    _entities.Explode(pos + Vector3.up * 2f, 2.4f);
                    break;
                case SimEventType.BarrelDropped: a?.Sfx(SfxKind.Barrel, 0.7f); break;
                case SimEventType.ObstacleBroken:
                    a?.SfxAt(e.Text == "KRAK" ? SfxKind.Fence : SfxKind.BigCrash, pos);
                    if (e.Text != "KRAK") { _cam.Shake(0.7f); Flash(0.3f); }
                    break;
                case SimEventType.JuneLook: _juneLook = e.Index; _juneLookUntil = Time.time + (e.Index > 0 ? 2.2f : 3f); break;
                case SimEventType.Refuelled: a?.Sfx(SfxKind.Fuel); break;
                case SimEventType.Lightning:
                    // Lightning sight (page 4): the plain lit for a moment, the frame stuttering like a flash photograph,
                    // a fork in the sky.
                    _storm?.Flash();
                    if (_post != null) _post.Flash = Mathf.Max(_post.Flash, 0.3f);
                    SlowMo(0.07f);
                    Hud.Fork(Random.Range(0.12f, 0.88f));
                    break;
                case SimEventType.Spotted:
                    // Hunted (page 7): caught in a beam. A horn from the trucks, a beat of slow motion, June's call.
                    a?.Sfx(SfxKind.Horn, 0.9f, 0.7f);
                    _cam.Shake(0.3f);
                    SlowMo(0.35f);
                    _juneCallUntil = Time.time + 1.5f;
                    break;
                case SimEventType.Thunder:
                    a?.Sfx(SfxKind.BigCrash, 0.55f);
                    _cam.Shake(0.35f);
                    break;
                case SimEventType.SpanFell:
                    // The road eats itself (page 3): a span goes into the river; the first in slow motion.
                    _world.SpanFell(e.Index);
                    a?.SfxAt(SfxKind.BigCrash, Conv.V(e.Position), 1f);
                    _cam.Shake(e.Index == 0 ? 1.2f : 0.5f);
                    if (e.Index == 0) SlowMo(0.9f);
                    break;
                case SimEventType.LightsSwitched:
                    // Lights off (page 6): the headlights out, the stars up; lights on, the named ones' lines put away.
                    PlayerView.SetHeadlights(e.Index == 0);
                    a?.Sfx(SfxKind.UiConfirm);
                    if (_sky != null) { _sky.StarsBoost = e.Index == 1 ? 1.6f : 0f; if (e.Index == 0) _sky.HideConstellations(); }
                    break;
                case SimEventType.PickupCollected:
                    a?.Sfx(e.Index == (int)PickupKind.Scrap ? SfxKind.Scrap : (e.Index == (int)PickupKind.Fuel || e.Index == (int)PickupKind.FuelCache ? SfxKind.Fuel : SfxKind.Part));
                    break;
                case SimEventType.GearUsed:
                    if (e.Text == "select") a?.Sfx(SfxKind.UiMove);
                    else a?.Sfx(e.Index == (int)GearKind.OilSlick ? SfxKind.OilSlick : e.Index == (int)GearKind.Caltrops ? SfxKind.Caltrops : e.Index == (int)GearKind.SmokeScreen ? SfxKind.Smoke : SfxKind.Harpoon);
                    break;
                case SimEventType.BoostStart: a?.Sfx(SfxKind.BoostStart); _cam.Kick(6f); break;
                case SimEventType.Checkpoint: a?.Sfx(SfxKind.Checkpoint); break;
                case SimEventType.LevelFailed: a?.Sfx(SfxKind.Fail); break;
                case SimEventType.BondUp: a?.Sfx(SfxKind.BondUp); break;
                case SimEventType.PhotoTaken: if (e.Text != null) a?.Sfx(SfxKind.CameraShutter); break;
                case SimEventType.RadioChanged: a?.Sfx(SfxKind.RadioStatic, 0.6f); a?.SetRadio(e.Index); break;
                case SimEventType.QuickFix: a?.Sfx(SfxKind.Part); _juneCallUntil = Time.time + 1.5f; break;
                case SimEventType.Flare: a?.Sfx(SfxKind.Smoke); Flash(0.25f); break;
                case SimEventType.PartCritical: a?.Sfx(SfxKind.GlassCrack, 0.7f); break;
                case SimEventType.Line:
                    a?.Voice((Speaker)e.Index, e.Text);
                    a?.Duck(0.35f, e.Value);
                    if ((Speaker)e.Index == Speaker.June) _juneCallUntil = Time.time + Mathf.Min(2f, e.Value);
                    break;
                case SimEventType.ComicMoment: SlowMo(0.45f); break;
            }
        }

        private void Flash(float k) { if (_post != null) _post.Flash = Mathf.Max(_post.Flash, k); }

        private void SlowMo(float seconds)
        {
            if (Attract) return;
            Time.timeScale = 0.18f;
            _slowMoUntil = Time.unscaledTime + seconds;
        }

        // ------------------------------------------------------------ control

        public void RestartFromCheckpoint()
        {
            Time.timeScale = 1f;
            Sim = Sim.RestartFromCheckpoint();
            Bind();
            Begin();
        }

        public void DrawHud()
        {
            if (Attract) return;
            Hud.Draw(Sim);
        }

        public Transform FindProp(string model)
        {
            Transform best = null;
            float bestD = float.MaxValue;
            foreach (Transform chunk in _root.transform.Find("World") ?? _root.transform)
                foreach (Transform t in chunk)
                    if (t.name == model)
                    {
                        float d = (t.position - PlayerView.transform.position).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = t; }
                    }
            return best;
        }

        /// <summary>
        /// Off the road (any of the car past the shoulder), the car flattens the corn and grass it drives over
        /// (Trample, ComicFoliage).
        /// </summary>
        private void StampPlants(VehicleBody body)
        {
            var path = Sim.Track.Paths[body.Loc.Path];
            float halfWidth = body.Spec.Width * 0.5f;
            if (Mathf.Abs(body.Loc.D) + halfWidth > path.HalfWidth + path.Shoulder)
            {
                var t = PlayerView.transform;
                Trample.Stamp(t.position, t.forward, halfWidth + 0.15f, body.Spec.Length * 0.5f);
            }
            Trample.Flush();
        }

        /// <summary>
        /// The page's authored shots (Core/Pages.cs ShotDef; docs/NINE_LEVELS.md, "Shot triggers"): as the car passes a
        /// shot's metre, the camera takes the shot for its seconds, following the car, and goes back to the page's camera
        /// (ChaseCamera's fixed-shot blend) while the player keeps driving. Not during the Panel Run. Where each camera
        /// stands and looks is Core's ShotCamera, which the tests check on every page.
        /// </summary>
        private void UpdateShot(VehicleBody body)
        {
            float ms = body.Loc.Path == 0 ? body.Loc.MainS : _lastMainS;
            var t = PlayerView.transform;
            if (_shot == null && _lastMainS >= 0f && !Sim.InPanelRun)
                foreach (var sh in Def.Shots)
                    if (_lastMainS < sh.MainS && ms >= sh.MainS)
                    {
                        _shot = sh;
                        _shotFrom = Time.time;
                        _shotSpot = ShotCamera.Spot(Sim, sh, ms, body.ForwardSpeed, _world.LandHeight);
                        break;
                    }
            _lastMainS = ms;
            if (_shot == null) return;
            float k = Mathf.Clamp01((Time.time - _shotFrom) / Mathf.Max(0.5f, _shot.Seconds));
            var p = t.position;
            var car = new System.Numerics.Vector3(p.x, p.y, p.z);
            if (k >= 1f || Sim.InPanelRun || ShotCamera.Over(_shot, _shotSpot, car))
            {
                _shot = null;
                _cam.ClearShot();
                return;
            }
            ShotCamera.Pose(_shot, _shotSpot, k, car, t.eulerAngles.y * Mathf.Deg2Rad,
                out var eye, out var look, out float fov);
            _cam.SetShot(Conv.V(eye), Conv.V(look), fov, ShotCamera.Cuts(_shot.Kind), ShotCamera.Stands(_shot.Kind));
        }

        private GameObject _rain;
        private float _rainLens;   // how much farther out and deeper the rain's fall stands than in the chase (FitRain)
        private Vector3 _rainAt = new Vector3(float.MaxValue, 0f, 0f);   // where the camera stood when FitRain last ran
        private StormView _storm;
        private HuntView _hunt;
        private LookPreset _lookTo;
        private float _lookShown = -1f;

        /// <summary>
        /// The light changing along the page (LevelDef.LookTo; page 7's night into first light, docs/NINE_LEVELS.md):
        /// eased from the page's look to the other between LookFromS and LookToS, re-applied only when it has moved.
        /// </summary>
        private void ShiftLook()
        {
            if (Def.LookTo == null) return;
            float t = Mathf.Clamp01((Sim.Player.Loc.MainS - Def.LookFromS) / Mathf.Max(1f, Def.LookToS - Def.LookFromS));
            if (Mathf.Abs(t - _lookShown) < 0.01f) return;
            _lookShown = t;
            var look = Palette.Lerp(Look, _lookTo, t);
            ComicMaterials.SetGlobalLook(look);
            _world.ShiftLand(t);
            if (_sky != null) _sky.Configure(look);
            if (_post != null) _post.ApplyLook(look);
        }

        /// <summary>
        /// Rain (LevelDef.Wet; pages 3 and 4): long thin streaks falling round the camera and moving with it, grey-white
        /// and faint, slanting a little with the wind. Soft streaks, not dots (ComicMaterials.FXRain stretched), none
        /// close enough to the lens to stand as a bar across the frame. Where the fall stands is FitRain's, by the lens.
        /// </summary>
        private static GameObject Rain(Transform camera)
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(camera, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 22f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.86f, 0.88f, 0.9f, 0.32f);
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 1300f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 2f;
            ComicMaterials.UseEffect(r, ComicMaterials.FXRain, 0.5f);
            return go;
        }

        /// <summary>
        /// The rain drawn for the lens. For the chase it falls from a sheet 34 m wide and 22 deep, 6 m over the camera and
        /// 8 m ahead, so the long lens (4 degrees) magnified each drop eightfold into a white needle down the frame (Unity
        /// lens131, page 3 at 1,880 m, 16 Dec 2026). Here the sheet stands as many times farther ahead and deeper (k) as
        /// the lens is narrower than the chase's narrowest, 32 degrees, and its drops fade out nearer than k times 2 m.
        /// Its width and height and the drops stay as they are: a drop k times farther off under a k times longer lens
        /// covers the same pixels, and the frame holds as many. (At first the whole fall was scaled, drops k times bigger
        /// in a sheet k times wider, and the lens saw a k-th as many drops each k times bigger: three to five soft pale
        /// bars down the frame, Unity lens133, 16 Dec 2026.) The sheet leans 10 degrees forward for the chase, so the
        /// drops fall a little away from the camera; it leans a k-th of that, so a deep sheet rises no more over its
        /// depth than the chase's does (1.9 m to its far edge). A cut, or the first frame, refills the fall round where
        /// the camera now stands: the drops already falling are in the world, round where it stood (the checker saw no
        /// rain at all on a page's first frame).
        /// </summary>
        private void FitRain(Vector3 camera, float fov)
        {
            float k = Mathf.Max(1f, Mathf.Tan(16f * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
            bool cut = (camera - _rainAt).sqrMagnitude > 15f * 15f;
            _rainAt = camera;
            if (!cut && Mathf.Abs(k - _rainLens) < 0.02f * k) return;
            var ps = _rain.GetComponent<ParticleSystem>();
            _rain.transform.localPosition = new Vector3(0f, 6f, 8f * k);
            _rain.transform.localRotation = Quaternion.Euler(90f - 10f / k, 0f, 8f);
            var shape = ps.shape;
            shape.scale = new Vector3(34f, 22f * k, 0.5f);
            ComicMaterials.FXRain.SetFloat("_NearFade", 2f * k);
            if (cut || k > _rainLens * 1.5f || k * 1.5f < _rainLens)
            {
                ps.Clear();
                ps.Simulate(ps.main.startLifetime.constant, true, false);
                ps.Play();
            }
            _rainLens = k;
        }

        /// <summary>Where the car is on the screen now, in ComicGui's units (for a balloon over it); null off screen.</summary>
        public Vector2? CarOnScreen()
        {
            if (PlayerView == null || _cam.Cam == null) return null;
            Vector3 p = _cam.Cam.WorldToViewportPoint(PlayerView.transform.position + Vector3.up * 1.2f);
            if (p.z <= 0f) return null;
            return new Vector2(p.x * ComicGui.Width, (1f - p.y) * ComicGui.Height);   // (whatever ComicGui draws into)
        }

        public void Dispose()
        {
            _cam.Side = null;
            _cam.Panel = null;
            if (_rain != null) Object.Destroy(_rain);   // (it rides on the camera, which outlives the session)
            Trample.End();
            Time.timeScale = 1f;
            AudioDirector.Instance?.StopEngine();
            if (_root != null) Object.Destroy(_root);
        }
    }
}
