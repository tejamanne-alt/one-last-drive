using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    public enum GangState { Parked, Approach, Flank, Sideswipe, RamRear, Block, Retreat, Wrecked }

    public sealed class GangUnit
    {
        public int Id;
        public GangRole Role;
        public VehicleBody Body;
        public float Hp, MaxHp;
        public GangState State;
        public float StateTimer;
        public float Side = 1f;         // which side of the player it works
        public float TireBlownTimer;
        public float BlindTimer;
        public float AttackCooldown;
        public float HarpoonTimer;      // being yanked by the harpoon
        public bool Destroyed;
        public bool Removed;
        public float WreckTimer;
        public int Scrap;
        public float LastHitTime = -10f;
        public float StuckTimer, ReverseTimer;

        public bool Active => !Destroyed && !Removed;
    }

    /// <summary>
    /// Gang AI: Rust Saints bikes and raider cars that chase you down, hold alongside, side-swipe,
    /// ram your rear and brake-check you. They drive with the same physics as you, so PITs, oil and
    /// caltrops affect them the way they would affect a real car.
    /// </summary>
    public sealed class GangSystem
    {
        public readonly List<GangUnit> Units = new List<GangUnit>();
        private readonly LevelSim _sim;
        private readonly Rng _rng;
        private int _nextId;

        public GangSystem(LevelSim sim)
        {
            _sim = sim;
            _rng = new Rng(sim.Def.Seed * 17 + 3);
        }

        public int ActiveCount
        {
            get { int n = 0; foreach (var u in Units) if (u.Active) n++; return n; }
        }

        public GangUnit Spawn(GangRole role, float mainS, float d, bool parked, float yawOffset = 0f)
        {
            var spec = VehicleCatalog.Get(role == GangRole.Bike ? _sim.Def.GangBike : _sim.Def.GangRaider);
            var u = new GangUnit
            {
                Id = _nextId++,
                Role = role,
                Body = new VehicleBody(spec),
                MaxHp = role == GangRole.Bike ? 50f : 160f,
                State = parked ? GangState.Parked : GangState.Approach,
                Side = d < 0f ? -1f : 1f,
                Scrap = role == GangRole.Bike ? 8 : 18,
            };
            u.Hp = u.MaxHp;
            float s = MathX.Clamp(mainS, 2f, _sim.Track.Main.Length - 2f);
            u.Body.PlaceOnTrack(_sim.Track, 0, s, d);
            u.Body.Yaw += yawOffset * MathX.Deg2Rad;
            if (!parked)
            {
                // Arrive at speed so they actually catch up.
                u.Body.Velocity = u.Body.Forward * MathX.Max(_sim.Player.Speed + 6f, 22f);
            }
            Units.Add(u);
            _sim.Emit(new SimEvent(SimEventType.GangSpawned, u.Body.Position, 0, u.Id, role.ToString()));
            return u;
        }

        public void SpawnWave(GangWave w)
        {
            var player = _sim.Player;
            float baseS = player.Loc.MainS + (w.FromAhead ? w.SpawnGap : -w.SpawnGap);
            int i = 0;
            foreach (var role in w.Units)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float d = side * (role == GangRole.Bike ? 2.2f : 1.8f);
                float s = baseS + (w.FromAhead ? i * 4f : -i * 9f);
                Spawn(role, s, d, w.FromAhead, w.FromAhead ? side * 70f : 0f);
                i++;
            }
        }

        public void DamageUnit(GangUnit u, float amount, string source)
        {
            if (!u.Active) return;
            u.Hp -= amount;
            u.LastHitTime = _sim.Time;
            _sim.Emit(new SimEvent(SimEventType.GangHit, u.Body.Position, amount, u.Id, source));
            if (u.Hp <= 0f) Wreck(u);
            else if (u.Hp < u.MaxHp * 0.25f && u.State != GangState.Parked) { u.State = GangState.Retreat; u.StateTimer = 6f; }
        }

        public void Wreck(GangUnit u)
        {
            if (u.Destroyed) return;
            u.Destroyed = true;
            u.State = GangState.Wrecked;
            u.WreckTimer = 12f;
            u.Body.SpinTimer = 2.5f;
            if (MathX.Abs(u.Body.YawRate) < 1f) u.Body.YawRate = _rng.Range(2.5f, 4f) * (_rng.Chance(0.5f) ? 1 : -1);
            _sim.Run.Scrap += u.Scrap;
            _sim.Run.GangsWrecked++;
            _sim.AddRush(0.2f);
            _sim.Emit(new SimEvent(SimEventType.GangWrecked, u.Body.Position, u.Scrap, u.Id, u.Role == GangRole.Bike ? "SKRRASH" : "KA-RUNCH"));
            _sim.Bark("gang_wrecked", 7f);
        }

        public void Update(float dt)
        {
            var player = _sim.Player;
            float pMain = player.Loc.MainS;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Removed) continue;
                var b = u.Body;

                b.TopSpeedMul = u.TireBlownTimer > 0f ? 0.5f : 1f;
                b.SteerWobble = u.TireBlownTimer > 0f ? 0.25f : 0f;
                u.TireBlownTimer -= dt;
                u.BlindTimer -= dt;
                u.AttackCooldown -= dt;
                u.StateTimer -= dt;

                DriveInput input;
                if (u.Destroyed)
                {
                    u.WreckTimer -= dt;
                    input = new DriveInput { Brake = 0.6f };
                    if (u.WreckTimer <= 0f || b.Loc.MainS < pMain - 200f) u.Removed = true;
                }
                else if (u.HarpoonTimer > 0f)
                {
                    u.HarpoonTimer -= dt;
                    input = new DriveInput { Brake = 1f };
                    if (u.HarpoonTimer <= 0f) Wreck(u);
                }
                else if (u.ReverseTimer > 0f)
                {
                    u.ReverseTimer -= dt;
                    input = new DriveInput { Brake = 1f, Steer = MathX.Sin(u.Id * 1.7f) };
                }
                else if (_sim.InPanelRun)
                {
                    // A page's Panel Run is the car's alone (docs/PAGES.md), as for a boss: the gang drops back and is
                    // gone. (Page 9's freeze had a Syndicate raider beside the car in the Unity check of 2 Dec 2026.)
                    input = new DriveInput { Brake = 0.6f };
                    if (b.Speed < 1f) u.Removed = true;
                }
                else
                {
                    input = Think(u, dt);
                    if (u.State != GangState.Parked && b.Speed < 1.5f && input.Throttle > 0.3f) u.StuckTimer += dt; else u.StuckTimer = 0f;
                    if (u.StuckTimer > 1.5f) { u.StuckTimer = 0f; u.ReverseTimer = 1.2f; }
                    // Give up if left far behind.
                    if (b.Loc.MainS < pMain - 260f) u.Removed = true;
                }

                // Rubber band so a chase stays a chase.
                float gap = pMain - b.Loc.MainS;
                b.TopSpeedMul *= gap > 35f && u.Active ? 1.25f : 1f;
                b.AccelMul = gap > 35f && u.Active ? 1.4f : 1f;
                b.BoostMul = 1f;
                input.Boost = gap > 50f && u.Active && u.State != GangState.Parked;
                b.Step(dt, input, _sim.Track);
            }
        }

        private DriveInput Think(GangUnit u, float dt)
        {
            var player = _sim.Player;
            var b = u.Body;
            RoadPath main = _sim.Track.Main;
            float pS = player.Loc.MainS;
            float pD = player.Loc.Path == 0 ? player.Loc.D : 0f;
            float myS = b.Loc.MainS;
            float myD = b.Loc.Path == 0 ? b.Loc.D : 0f;
            float relS = myS - pS;
            float pSpeed = MathX.Max(0f, player.ForwardSpeed);

            // Player off on a detour: hang back on the main road and wait at the rejoin.
            bool playerOnDetour = player.Loc.Path != 0;

            float targetRel = -10f, targetD = pD + u.Side * 3.6f;
            switch (u.State)
            {
                case GangState.Parked:
                    if (-relS < 55f && relS > -55f && player.Speed > 3f) { u.State = GangState.Block; u.StateTimer = 4f; }
                    return new DriveInput { Brake = 1f };

                case GangState.Approach:
                    targetRel = -8f; targetD = pD + u.Side * 3.8f;
                    if (MathX.Abs(relS + 8f) < 6f)
                    {
                        if (u.Role == GangRole.Raider && _rng.Chance(0.45f)) { u.State = GangState.RamRear; u.StateTimer = 3.5f; }
                        else { u.State = GangState.Flank; u.StateTimer = _rng.Range(1.2f, 2.6f); }
                    }
                    break;

                case GangState.Flank:
                    targetRel = u.Role == GangRole.Bike ? -0.5f : 0.3f;
                    targetD = pD + u.Side * (u.Role == GangRole.Bike ? 2.6f : 3.3f);
                    if (u.StateTimer <= 0f && u.AttackCooldown <= 0f && MathX.Abs(relS) < 4f)
                    {
                        u.State = GangState.Sideswipe; u.StateTimer = 0.9f;
                        _sim.Emit(new SimEvent(SimEventType.Prompt, b.Position, 0.8f, u.Id, "swipe"));
                    }
                    if (MathX.Abs(relS) > 25f) u.State = GangState.Approach;
                    // Bikers swing chains when tucked in beside the car.
                    if (u.Role == GangRole.Bike && u.AttackCooldown <= 0f && MathX.Abs(relS) < 2.5f && MathX.Abs(myD - pD) < 2.9f)
                    {
                        u.AttackCooldown = 2.2f;
                        _sim.DamagePlayer(0.03f, u.Side < 0 ? HitZone.Left : HitZone.Right, true, "biker_chain");
                        _sim.Emit(new SimEvent(SimEventType.CarImpact, player.Position, 4f, u.Id, "CLANG"));
                    }
                    break;

                case GangState.Sideswipe:
                    targetRel = 0.2f; targetD = pD + u.Side * 0.4f;
                    if (u.StateTimer <= 0f) { u.State = GangState.Flank; u.StateTimer = _rng.Range(1.5f, 3f); u.AttackCooldown = 2.5f; }
                    break;

                case GangState.RamRear:
                    targetRel = 1.5f; targetD = pD;
                    if (u.StateTimer <= 0f) { u.State = GangState.Approach; u.Side = -u.Side; u.AttackCooldown = 2f; }
                    break;

                case GangState.Block:
                    targetRel = 14f; targetD = pD;
                    if (u.StateTimer <= 0f) { u.State = GangState.Flank; u.StateTimer = 2f; }
                    if (relS > 8f && relS < 20f && u.AttackCooldown <= 0f && _rng.Chance(dt * 0.8f))
                    {
                        u.AttackCooldown = 4f; // brake check
                        return new DriveInput { Brake = 1f, Steer = 0f };
                    }
                    break;

                case GangState.Retreat:
                    targetRel = -45f; targetD = pD + u.Side * 6f;
                    if (u.StateTimer <= 0f) { u.State = GangState.Approach; u.Hp = MathX.Max(u.Hp, u.MaxHp * 0.3f); }
                    break;
            }

            if (playerOnDetour)
            {
                RoadPath det = _sim.Track.Paths[player.Loc.Path];
                targetRel = (det.LeaveMainS + 20f) - pS;
                targetD = u.Side * 2.5f;
            }

            if (u.BlindTimer > 0f)
            {
                // Smoke or a flare in the eyes: lift off and wander.
                return new DriveInput { Throttle = 0.2f, Brake = 0.3f, Steer = MathX.Sin(_sim.Time * 3f + u.Id) * 0.6f };
            }

            // Avoid solid obstacles just ahead on the chosen line.
            targetD = AvoidObstacles(myS, targetD, b.Speed);
            float bound = main.HalfWidth + main.Shoulder;
            targetD = MathX.Clamp(targetD, -bound, bound);

            // Pure pursuit toward a point ahead on the main road at the target offset.
            float look = 7f + b.Speed * 0.35f;
            float aimS = MathX.Clamp(myS + look, 0f, main.Length);
            float dAim = MathX.Lerp(myD, targetD, 0.85f);
            Vector3 aim = main.WorldAt(aimS, dAim);
            Vector2 toAim = new Vector2(aim.X, aim.Z) - b.Pos2;
            float err = MathX.WrapAngle(MathX.YawOf(toAim) - b.Yaw);
            float steer = MathX.Clamp(err * 2.4f, -1f, 1f);

            float desiredSpeed = pSpeed + MathX.Clamp((targetRel - relS) * 0.9f, -14f, 24f);
            if (u.State == GangState.Sideswipe || u.State == GangState.RamRear) desiredSpeed += 4f;
            desiredSpeed = MathX.Max(playerOnDetour ? 0f : 15f, desiredSpeed);
            float sp = b.ForwardSpeed;
            float throttle = MathX.Clamp((desiredSpeed - sp) * 0.35f + 0.2f, 0f, 1f);
            float brake = sp > desiredSpeed + 4f ? MathX.Clamp((sp - desiredSpeed) * 0.15f, 0f, 1f) : 0f;
            if (brake > 0f) throttle = 0f;
            return new DriveInput { Throttle = throttle, Brake = brake, Steer = steer };
        }

        private float AvoidObstacles(float myS, float targetD, float speed) => _sim.AvoidLine(myS, targetD, speed, 1f, false);
    }

    public enum BossPattern { Chase, HookWindup, HookSwing, BarrelRun, SideRam, Alongside, Leave }

    /// <summary>
    /// The Rust Saints tow-truck war-rig. Ram its exposed side tanks to bring it down; smash the rear
    /// winch to stop the hook. It swings the hook at anyone tailing it, drops barrels and shoulders
    /// into you from the side.
    /// </summary>
    public sealed class BossUnit
    {
        public BossDef Def;
        public VehicleBody Body;
        public float TankL, TankR, Winch;
        public BossPattern Pattern;
        public float PatternTimer;
        public float Cooldown;
        public bool Active, Defeated, Removed;
        public float DefeatTimer;
        public int BarrelsLeft;
        public float HookAngle;        // view: arm swing, -1..1
        public float LastHitTime = -10f;
        public float StuckTimer, ReverseTimer;
        public int Whips;              // tail-whips taken in its back wheels (a grader's)
        public float Blade;            // a grader's blade swung out to a side, -1 its left .. 1 its right
        public float Ripper;           // a grader's ripper, 0 up .. 1 down in the road
        public float StrikeTimer;      // a grader: till its blade or ripper can hit again

        public bool HookDisabled => Winch <= 0f || Def.Whips > 0;
        public float Health01 => Def.Whips > 0 ? 1f - Whips / (float)Def.Whips
            : MathX.Clamp01((MathX.Max(0, TankL) + MathX.Max(0, TankR)) / (2f * Def.TankHp));
    }

    public sealed class BossSystem
    {
        public BossUnit Boss;
        private readonly LevelSim _sim;
        private readonly Rng _rng;

        public BossSystem(LevelSim sim) { _sim = sim; _rng = new Rng(sim.Def.Seed * 7 + 11); }

        public BossUnit Spawn(BossDef def)
        {
            var spec = VehicleCatalog.Get(def.VehicleId);
            var b = new BossUnit { Def = def, Body = new VehicleBody(spec), TankL = def.TankHp, TankR = def.TankHp, Winch = def.WinchHp, Active = true, Pattern = BossPattern.Chase, PatternTimer = 4f };
            var p = _sim.Player;
            float s = MathX.Max(5f, p.Loc.MainS - 60f);
            b.Body.PlaceOnTrack(_sim.Track, 0, s, 2.5f);
            b.Body.Velocity = b.Body.Forward * MathX.Max(p.Speed + 8f, 26f);
            Boss = b;
            _sim.Emit(new SimEvent(SimEventType.BossEntrance, b.Body.Position, 0, 0, def.Name));
            _sim.Moment(ComicMoment.BossEntrance, "VRRRAAAM!");
            return b;
        }

        public void Update(float dt)
        {
            var b = Boss;
            if (b == null || b.Removed) return;
            var body = b.Body;
            var player = _sim.Player;
            if (b.Defeated)
            {
                b.DefeatTimer += dt;
                body.Step(dt, new DriveInput { Brake = 0.5f }, _sim.Track);
                if (b.DefeatTimer > 15f) b.Removed = true;
                return;
            }

            // A page's Panel Run is the car's alone (docs/PAGES.md): a boss still up drops back and is left behind (one
            // already leaving ahead, Bishop after the Choice, keeps going).
            if (_sim.InPanelRun && b.Pattern != BossPattern.Leave)
            {
                body.Step(dt, new DriveInput { Brake = 0.6f }, _sim.Track);
                if (body.Speed < 1f) b.Removed = true;
                return;
            }
            b.Cooldown -= dt;
            b.PatternTimer -= dt;
            RoadPath main = _sim.Track.Main;
            float pS = player.Loc.MainS, myS = body.Loc.MainS, relS = myS - pS;
            float pD = player.Loc.Path == 0 ? player.Loc.D : 0f;
            float myD = body.Loc.Path == 0 ? body.Loc.D : 0f;
            float targetRel = -4f, targetD = pD + 3.5f;
            bool brakeCheck = false;

            switch (b.Pattern)
            {
                case BossPattern.Chase:
                    // (A grader rides beside the car's tail, where a whip can reach its back wheels.)
                    targetRel = b.Def.Whips > 0 ? -2.5f : b.Def.Heavy ? -7f : relS > 0 ? 10f : -3f;
                    targetD = pD + (myD > pD ? 3.6f : -3.6f);
                    if (b.PatternTimer <= 0f) NextPattern(b, relS);
                    break;
                case BossPattern.HookWindup:
                    targetRel = 11f; targetD = pD;
                    b.HookAngle = MathX.MoveTowards(b.HookAngle, -1f, dt * 1.2f);
                    if (b.PatternTimer <= 0f)
                    {
                        b.Pattern = BossPattern.HookSwing; b.PatternTimer = 0.7f;
                        TryHook(b);
                    }
                    break;
                case BossPattern.HookSwing:
                    targetRel = 11f; targetD = pD;
                    b.HookAngle = MathX.MoveTowards(b.HookAngle, 1f, dt * 5f);
                    if (b.PatternTimer <= 0f) { b.Pattern = BossPattern.Chase; b.PatternTimer = _rng.Range(3f, 5f); }
                    break;
                case BossPattern.BarrelRun:
                    targetRel = 16f; targetD = pD;
                    if (relS > 7f && b.BarrelsLeft > 0 && b.Cooldown <= 0f)
                    {
                        b.BarrelsLeft--;
                        b.Cooldown = 0.6f;
                        Vector2 back = body.Pos2 - body.Forward * (body.Spec.HalfLength + 1.2f) + body.Right * _rng.Range(-1.2f, 1.2f);
                        _sim.SpawnBarrel(back, body.Velocity * 0.6f);
                    }
                    if (b.PatternTimer <= 0f || b.BarrelsLeft <= 0) { b.Pattern = BossPattern.Chase; b.PatternTimer = _rng.Range(3f, 5f); }
                    break;
                case BossPattern.SideRam:
                    targetRel = 0f; targetD = pD + (myD > pD ? 0.5f : -0.5f);
                    if (b.PatternTimer <= 0f || Undodgeable) { b.Pattern = BossPattern.Chase; b.PatternTimer = _rng.Range(3f, 5f); }
                    break;
                case BossPattern.Alongside:
                    // The Choice (page 8): level with the car on its left, door to door, while Bishop talks.
                    targetRel = 0f; targetD = pD - 3.9f;
                    break;
                case BossPattern.Leave:
                    // Gone ahead to wait at the coast.
                    targetRel = 300f; targetD = pD - 3.5f;
                    if (relS > 160f) b.Removed = true;
                    break;
            }
            if (b.Def.RollAt > 0f && myS > b.Def.RollAt)
            {
                // Page 9: the Prelate rolls on the last drift.
                body.YawRate = 3.2f;
                Defeat(b);
                return;
            }
            if (b.Pattern != BossPattern.HookWindup && b.Pattern != BossPattern.HookSwing)
                b.HookAngle = MathX.MoveTowards(b.HookAngle, 0f, dt * 1.5f);
            if (b.Def.Whips > 0) GraderTools(b, dt);

            float bound = main.HalfWidth + 0.5f;
            targetD = MathX.Clamp(targetD, -bound, bound);
            targetD = _sim.AvoidLine(myS, targetD, body.Speed, body.Spec.HalfWidth, true);
            float look = 9f + body.Speed * 0.35f;
            Vector3 aim = main.WorldAt(MathX.Clamp(myS + look, 0, main.Length), MathX.Lerp(myD, targetD, 0.8f));
            float err = MathX.WrapAngle(MathX.YawOf(new Vector2(aim.X, aim.Z) - body.Pos2) - body.Yaw);
            float steer = MathX.Clamp(err * 2.2f, -1f, 1f);
            float desired = MathX.Max(0f, player.ForwardSpeed) + MathX.Clamp((targetRel - relS) * 0.8f, -12f, 22f);
            if (MathX.Abs(relS) < 30f) desired = MathX.Max(desired, 23f); // a war-rig on the highway never crawls
            if (b.Def.Heavy && b.Pattern != BossPattern.Leave)
            {
                // Bishop's Prelate: heavy, fast down a grade (3 m/s more on page 8's 3% one) and clumsy over a crest,
                // where it lifts and has to back off (the script: "use the crests").
                float y0 = main.Sample(MathX.Clamp(myS - 25f, 0f, main.Length)).Position.Y, y1 = main.Sample(myS).Position.Y;
                float y2 = main.Sample(MathX.Clamp(myS + 25f, 0f, main.Length)).Position.Y;
                float crest = y1 - 0.5f * (y0 + y2);
                desired += MathX.Clamp((y1 - y2) / 25f * 100f, -4f, 8f) - MathX.Max(0f, crest) * 9f;
            }
            float sp = body.ForwardSpeed;
            float throttle = MathX.Clamp((desired - sp) * 0.3f + 0.25f, 0f, 1f);
            float brake = sp > desired + 4f ? 0.6f : 0f;
            if (brakeCheck) { throttle = 0f; brake = 1f; }
            float gap = pS - myS;
            body.TopSpeedMul = gap > 30f ? 1.35f : 1f;
            body.AccelMul = gap > 30f ? 1.5f : 1f;
            var input = new DriveInput { Throttle = brake > 0 ? 0 : throttle, Brake = brake, Steer = steer, Boost = gap > 45f };
            if (body.Speed < 1.5f && throttle > 0.3f) b.StuckTimer += dt; else b.StuckTimer = 0f;
            if (b.StuckTimer > 1.5f) { b.StuckTimer = 0f; b.ReverseTimer = 1.4f; }
            if (b.ReverseTimer > 0f) { b.ReverseTimer -= dt; input = new DriveInput { Brake = 1f, Steer = -steer }; }
            body.Step(dt, input, _sim.Track);
        }

        /// <summary>
        /// The car is held in a drift round a bend on a side-on page, where the player has no steering: a ram or a blade
        /// strike then can't be dodged, and threw the car off the road mid-slide (page 5's hairpin, the drift test of
        /// 14 Dec 2026: 9 m out, against the owner's "Whenever there is a curve assist the drift", 10 Dec 2026). The
        /// boss rides beside the tail instead, where the slide's tail-whip lands, and rams on the straights.
        /// </summary>
        private bool Undodgeable => _sim.DriftCue.Holding;

        private void NextPattern(BossUnit b, float relS)
        {
            float r = _rng.Value();
            if (b.Def.Whips > 0 || b.Def.Heavy)
            {
                // A grader, or Bishop's Prelate: no hook and no barrels. It shoulders in from the side, or rides close.
                // Never into a bend the car is drifting on the assist (see Undodgeable).
                if (r < 0.35f && !Undodgeable)
                {
                    b.Pattern = BossPattern.SideRam; b.PatternTimer = 2.2f;
                    _sim.Emit(new SimEvent(SimEventType.BossTelegraph, b.Body.Position, 1f, 2, "ram"));
                    _sim.Bark(b.Def.Whips > 0 ? "boss_blade" : "boss_ram", 0f);
                }
                else b.PatternTimer = _rng.Range(2f, 3.5f);
                return;
            }
            if (!b.HookDisabled && r < 0.42f)
            {
                b.Pattern = BossPattern.HookWindup; b.PatternTimer = 2.6f;
                _sim.Emit(new SimEvent(SimEventType.BossTelegraph, b.Body.Position, 1.4f, 0, "hook"));
                _sim.Bark("boss_hook", 0f);
            }
            else if (r < 0.72f)
            {
                b.Pattern = BossPattern.BarrelRun; b.PatternTimer = 5f; b.BarrelsLeft = 3;
                _sim.Emit(new SimEvent(SimEventType.BossTelegraph, b.Body.Position, 1f, 1, "barrels"));
                _sim.Bark("boss_barrels", 0f);
            }
            else
            {
                b.Pattern = BossPattern.SideRam; b.PatternTimer = 2.2f;
                _sim.Emit(new SimEvent(SimEventType.BossTelegraph, b.Body.Position, 1f, 2, "ram"));
                _sim.Bark("boss_ram", 0f);
            }
        }

        /// <summary>
        /// A grader's blade and ripper (owner, 3 Dec 2026: "the heavy vehicle's wheels, attacking parts are not
        /// functioning"). In a side-ram its blade swings out to the car's side and strikes whatever is level with its front
        /// half, once a ram: drop back beside its back wheels, where the tail-whips land, and it misses. A car tailing it
        /// gets the ripper, dropped into the road and throwing the tarmac back.
        /// </summary>
        private void GraderTools(BossUnit b, float dt)
        {
            var body = b.Body;
            var spec = body.Spec;
            var p = _sim.Player;
            Vector2 local = body.ToLocal(p.Pos2);
            float side = local.X < 0f ? -1f : 1f;
            bool ram = b.Pattern == BossPattern.SideRam;
            b.Blade = MathX.MoveTowards(b.Blade, ram ? side : 0f, dt * (ram ? 1.6f : 0.8f));
            bool tailing = local.Y < -spec.HalfLength && local.Y > -spec.HalfLength - 14f && MathX.Abs(local.X) < spec.HalfWidth + 2.5f;
            if (tailing && b.Ripper <= 0f) _sim.Bark("boss_ripper", 12f);
            b.Ripper = MathX.MoveTowards(b.Ripper, tailing ? 1f : 0f, dt * 1.5f);
            b.StrikeTimer -= dt;
            if (b.StrikeTimer > 0f) return;
            // The blade reaches 1.2 m past the grader's side when swung right out; it spans its front half, 0 to 3 m ahead
            // of its middle.
            float near = MathX.Abs(local.X) - p.Spec.HalfWidth;
            if (!Undodgeable && b.Blade * side > 0.7f && near < spec.HalfWidth + 1.2f * MathX.Abs(b.Blade)
                && local.Y > -p.Spec.HalfLength && local.Y < 3f + p.Spec.HalfLength)
            {
                b.StrikeTimer = 2.4f;
                Vector2 at = p.Pos2 - body.Right * (side * p.Spec.HalfWidth);
                p.Velocity += body.Right * (side * 3f);
                p.YawRate += side * 0.6f;
                _sim.DamagePlayer(0.04f, p.ZoneOf(at), true, "boss_blade");
                _sim.Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(at, p.Position.Y + 0.8f), 18f, -1, "SKRANNG!"));
            }
            else if (b.Ripper > 0.8f)
            {
                b.StrikeTimer = 0.5f;
                _sim.DamagePlayer(0.012f, HitZone.Front, true, "boss_ripper");
                _sim.Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(p.Pos2 + p.Forward * p.Spec.HalfLength, p.Position.Y + 1f), 5f, -1, "TOK"));
            }
        }

        private void TryHook(BossUnit b)
        {
            var player = _sim.Player;
            Vector2 local = b.Body.ToLocal(player.Pos2);
            bool inZone = local.Y < -b.Body.Spec.HalfLength + 1f && local.Y > -b.Body.Spec.HalfLength - 13f && MathX.Abs(local.X) < 3.8f;
            if (!inZone || b.HookDisabled) return;
            player.ControlLockTimer = 1.3f;
            player.Velocity = MathX.Damp(player.Velocity, b.Body.Velocity * 0.9f, 6f, 0.5f);
            _sim.DamagePlayer(0.08f, HitZone.Front, true, "boss_hook");
            _sim.Emit(new SimEvent(SimEventType.BossHooked, player.Position, 1f, 0, "YANK!"));
            _sim.Bark("boss_hooked", 0f);
        }

        /// <summary>Player rammed the boss: weak points take damage from the side and the rear.</summary>
        public void OnPlayerHit(Contact c, float closing, float ramMul)
        {
            var b = Boss;
            if (b == null || !b.Active || b.Defeated) return;
            Vector2 local = b.Body.ToLocal(c.Point);
            var spec = b.Body.Spec;
            float dmg = closing * 7f * ramMul;
            if (closing < 3f) return;
            b.LastHitTime = _sim.Time;
            if (b.Def.Whips > 0 || b.Def.Heavy)
            {
                // A grader shrugs off a ram: only the tail-whip into its back wheels brings it down (Whip). Bishop's
                // armoured Prelate shrugs off everything.
                _sim.Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(c.Point, b.Body.Position.Y + 1f), closing, -1, "CLANK"));
                return;
            }
            if (MathX.Abs(local.X) > spec.HalfWidth * 0.6f && local.Y > -spec.HalfLength * 0.65f && local.Y < spec.HalfLength * 0.35f)
            {
                bool left = local.X < 0f;
                HitWeakPoint(b, left ? 0 : 1, dmg);
            }
            else if (local.Y < -spec.HalfLength * 0.7f)
            {
                HitWeakPoint(b, 2, dmg * 1.2f);
            }
            else
            {
                _sim.Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(c.Point, b.Body.Position.Y + 1f), closing, -1, "CLANK"));
            }
        }

        /// <summary>The car's tail whipped into a grader (LevelSim's tail-whip): it counts in its back wheels.</summary>
        public void Whip(BossUnit b, Vector2 tail)
        {
            if (b.Def.Whips <= 0 || b.Defeated) return;
            var local = b.Body.ToLocal(tail);
            if (local.Y > b.Body.Spec.HalfLength * 0.2f)
            {
                _sim.Emit(new SimEvent(SimEventType.CarImpact, MathX.X0Z(tail, b.Body.Position.Y + 1f), 6f, -1, "CLANK"));
                return;
            }
            b.Whips++;
            b.LastHitTime = _sim.Time;
            b.Body.YawRate += (local.X < 0f ? 1f : -1f) * 0.8f;
            _sim.Emit(new SimEvent(SimEventType.BossWeakPointHit, b.Body.Position, 10f, 3, "WHAM"));
            _sim.AddRush(0.15f);
            if (b.Whips >= b.Def.Whips) Defeat(b);
        }

        public void HitWeakPoint(BossUnit b, int which, float dmg)
        {
            float before;
            if (which == 0) { before = b.TankL; b.TankL -= dmg; }
            else if (which == 1) { before = b.TankR; b.TankR -= dmg; }
            else { before = b.Winch; b.Winch -= dmg; }
            if (before <= 0f) return;
            float after = which == 0 ? b.TankL : (which == 1 ? b.TankR : b.Winch);
            _sim.Emit(new SimEvent(SimEventType.BossWeakPointHit, b.Body.Position, dmg, which, which == 2 ? "KLANG" : "KRUNCH"));
            _sim.AddRush(0.12f);
            if (after <= 0f)
            {
                _sim.Emit(new SimEvent(SimEventType.BossWeakPointDestroyed, b.Body.Position, 0, which, which == 2 ? "SNAP!" : "FWOOSH"));
                _sim.Bark(which == 2 ? "boss_winch_down" : "boss_tank_down", 0f);
            }
            if (b.TankL <= 0f && b.TankR <= 0f) Defeat(b);
        }

        private void Defeat(BossUnit b)
        {
            b.Defeated = true;
            b.Body.SpinTimer = 3f;
            b.Body.YawRate = 2.5f;
            _sim.Run.Scrap += 60;
            _sim.Run.GangsWrecked++;
            _sim.Emit(new SimEvent(SimEventType.BossDefeated, b.Body.Position, 60, 0, b.Def.FallWord));
            _sim.OnBossDefeated();
            _sim.Moment(ComicMoment.BossDefeated, b.Def.FallWord);
        }
    }
}
