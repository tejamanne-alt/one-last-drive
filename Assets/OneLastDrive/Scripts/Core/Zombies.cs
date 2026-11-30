using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// What one of the dead is doing. Attacking: at the car, pounding on it (a brute, or any of them at a slow car). Down: dead on the road, thrown
    /// there (Flung, then Down) or, for a brute, collapsed where it stood (<see cref="Zombie.Collapsed"/>).
    /// </summary>
    public enum ZombieState { Idle, Wander, Chase, Latched, Flung, Down, Staggered, Attacking }

    public sealed class Zombie
    {
        public int Id;
        public ZombieType Type;
        public ZombieState State;
        public Vector3 Position;
        public Vector2 Velocity;
        public Vector3 FlingVelocity;
        public float Yaw;
        public float Spin;            // fling tumble, rad/s (view only)
        public float Hp = 1f;
        public float Timer;
        public float Radius = 0.45f;
        public int LatchSlot = -1;    // 0 hood, 1 left, 2 right, 3 trunk
        public float ShakeTimer;
        public int Variant;           // outfit colour index for the view
        public float AnimSeed;
        public bool Blinded;          // caught in headlights this tick
        public TrackLocation Loc;
        public bool Removed;
        public float GrabAt;          // sim time before which it won't try again to get on the car
        public Vector2 WanderTarget;
        public bool Collapsed;        // killed where it stood (a brute), not thrown
        public float AttackTimer;     // attacking: time to its next blow on the car
        public float AttackPeriod = 1f; // attacking: seconds from one blow to the next
        public int Blows;             // attacking: blows struck so far (the view swings the other arm each time)
        public int Place = -1;        // its place at a slow car (ZombieSystem's ring), or -1
        public float Grip;            // latched: seconds of hold left before it slips off

        public bool Alive => State != ZombieState.Flung && State != ZombieState.Down && !Removed;
        public Vector2 Pos2 => new Vector2(Position.X, Position.Z);
        /// <summary>Attacking: how far through the swing to its next blow, 0 just after one lands to 1 as the next does.</summary>
        public float AttackPhase => AttackPeriod > 0f ? MathX.Clamp01(1f - AttackTimer / AttackPeriod) : 0f;
    }

    /// <summary>
    /// Shamblers in crowds, runners that leap onto the car, bloaters that burst, and brutes: too heavy to throw,
    /// a brute stops the car dead whatever hits it, staggers, then comes at the car and pounds on it. Drive away
    /// or back off and ram it again; it falls after a few rams. Spawned in groups just ahead of the player and
    /// cleared once left behind.
    /// </summary>
    public sealed class ZombieSystem
    {
        public const int MaxActive = 180;
        public const float BruteHp = 3f;
        public const float BruteReach = 0.9f;        // gap to the car within which a brute pounds on it
        public const float BruteSlamEvery = 1.3f;    // seconds between blows
        public const float BruteSlamDamage = 0.035f;
        /// <summary>
        /// The rest of the dead go for a slow or stopped car too (owner, 29 Nov 2026: "The zombies are not attacking the
        /// car. They are just moving silently"): under <see cref="AttackSpeed"/> one that reaches the car stops at it and
        /// beats on the panels and glass, a blow every second or so (a runner faster), until the car pulls away.
        /// </summary>
        public const float AttackSpeed = 4f;
        public const float WalkerReach = 0.35f;
        public const float WalkerBlowEvery = 1.05f;
        public const float RunnerBlowEvery = 0.75f;
        public const float WalkerBlowDamage = 0.011f;
        /// <summary>
        /// How long a rider holds on before it slips off by itself, at most (and less the faster the car goes). With no
        /// limit, one that got on rode the bonnet until the driver swerved it off, and on a straight it seemed stuck to
        /// the car (owner, 29 Nov 2026: "Sometimes these are getting stuck").
        /// </summary>
        public const float GripSeconds = 5f;
        /// <summary>
        /// One of the dead brushed by a car slower than this grabs hold now and then and hangs on (a car crawling through a
        /// crowd used to push them aside like skittles); the faster the car, the less often.
        /// </summary>
        public const float GrabSpeed = 11f;
        public readonly List<Zombie> All = new List<Zombie>();
        private int _nextGroup;
        private int _nextId;
        private readonly List<ZombieGroup> _groups;
        private readonly LevelSim _sim;
        private readonly Rng _rng;
        public int KillCount;
        public int LatchedCount;

        public ZombieSystem(LevelSim sim, float startMainS)
        {
            _sim = sim;
            _rng = new Rng(sim.Def.Seed * 31 + 5);
            _groups = new List<ZombieGroup>(sim.Def.Zombies);
            _groups.Sort((a, b) => GroupMainS(a).CompareTo(GroupMainS(b)));
            // Skip groups that are behind a checkpoint restart.
            while (_nextGroup < _groups.Count && GroupMainS(_groups[_nextGroup]) < startMainS + 30f) _nextGroup++;
        }

        private float GroupMainS(ZombieGroup g) => _sim.Track.Paths[g.Path].MainSAt(g.S);

        public static float SpeedOf(ZombieType t)
        {
            switch (t)
            {
                case ZombieType.Runner: return 7.6f;
                case ZombieType.Bloater: return 0.9f;
                case ZombieType.Brute: return 2.3f;
                default: return 1.25f;
            }
        }

        /// <summary>
        /// Weight, kg: what a car hitting one of the dead passes on to it, and so loses itself (owner, 30 Nov 2026: "the car
        /// impact with number of zombies should affect the car speed accordingly").
        /// </summary>
        public static float MassOf(ZombieType t)
        {
            switch (t)
            {
                case ZombieType.Brute: return 260f;
                case ZombieType.Bloater: return 140f;
                case ZombieType.Runner: return 65f;
                default: return 75f;
            }
        }

        /// <summary>How hard one of the dead leans into a car that's pushing it, newtons: a crowd against the bumper bogs a slow car down.</summary>
        public static float HoldOf(ZombieType t)
        {
            switch (t)
            {
                case ZombieType.Brute: return 14000f;
                case ZombieType.Runner: return 1800f;
                default: return 2400f;
            }
        }

        private static float BlowPeriodOf(Zombie z)
        {
            if (z.Type == ZombieType.Brute) return BruteSlamEvery;
            // Out of step with each other: a crowd at the car drums on it rather than hitting as one.
            return (z.Type == ZombieType.Runner ? RunnerBlowEvery : WalkerBlowEvery) * (0.9f + z.AnimSeed * 0.02f);
        }

        public static float AggroOf(ZombieType t)
        {
            switch (t)
            {
                case ZombieType.Runner: return 70f;
                case ZombieType.Brute: return 40f;
                default: return 26f;
            }
        }

        public void Spawn(ZombieType type, Vector2 p, int pathHint)
        {
            if (CountActive() >= MaxActive) return;
            var z = new Zombie
            {
                Id = _nextId++,
                Type = type,
                State = ZombieState.Idle,
                Yaw = _rng.Range(-MathX.Pi, MathX.Pi),
                Variant = _rng.Range(0, 6),
                AnimSeed = _rng.Value() * 10f,
                Radius = type == ZombieType.Brute ? 0.95f : (type == ZombieType.Bloater ? 0.75f : 0.42f),
                Hp = type == ZombieType.Brute ? BruteHp : 1f,
                Timer = _rng.Range(0f, 2f),
            };
            z.Loc = _sim.Track.Locate(p, default);
            z.Position = new Vector3(p.X, _sim.Track.GroundHeight(p, z.Loc), p.Y);
            z.WanderTarget = p;
            All.Add(z);
        }

        public int CountActive()
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++) if (!All[i].Removed) n++;
            return n;
        }

        public void Update(float dt)
        {
            var player = _sim.Player;
            float pMain = player.Loc.MainS;

            // Activate groups as the player approaches.
            while (_nextGroup < _groups.Count && GroupMainS(_groups[_nextGroup]) < pMain + 230f)
            {
                var g = _groups[_nextGroup++];
                int count = (int)System.Math.Round(g.Count * _sim.Def.ZombieCountMul);
                if (g.Type == ZombieType.Brute || g.Type == ZombieType.Bloater) count = g.Count;
                RoadPath path = _sim.Track.Paths[g.Path];
                for (int i = 0; i < count; i++)
                {
                    Vector2 off = _rng.InsideCircle(g.Radius);
                    float d = g.D + off.X;
                    if (g.OnRoad) d = MathX.Clamp(d, -path.HalfWidth - 1.5f, path.HalfWidth + 1.5f);
                    Vector3 w = path.WorldAt(g.S + off.Y * 1.6f, d);
                    Spawn(g.Type, new Vector2(w.X, w.Z), g.Path);
                }
            }

            float speedMul = _sim.Def.ZombieSpeedMul;
            bool night = _sim.Def.HeadlightsOn;
            float lightRange = _sim.HeadlightRange;
            float lightCos = MathX.Cos(_sim.HeadlightHalfAngle);
            Vector2 pPos = player.Pos2, pVel = player.Velocity, pFwd = player.Forward;
            float pSpeed = player.Speed;
            LatchedCount = 0;
            bool ringOpen = KeepRing(player);
            // The din of the dead beating on the car carries: the rest of the crowd comes too.
            float din = _attackers > 0 ? 1.6f : 1f;
            int attackers = 0;

            for (int i = 0; i < All.Count; i++)
            {
                var z = All[i];
                if (z.Removed) continue;
                z.Timer -= dt;

                switch (z.State)
                {
                    case ZombieState.Flung: UpdateFlung(z, dt); continue;
                    case ZombieState.Down:
                        if (z.Timer <= 0f) z.Removed = true;
                        continue;
                    case ZombieState.Latched:
                        LatchedCount++;
                        UpdateLatched(z, dt);
                        continue;
                }

                Vector2 zp = z.Pos2;
                Vector2 toCar = pPos - zp;
                float dist = toCar.Length();

                // Clean up the ones left far behind.
                if (z.Loc.Valid && z.Loc.MainS < pMain - 110f) { z.Removed = true; continue; }

                // Headlights slow them down at night.
                z.Blinded = false;
                if (night && dist < lightRange && dist > 0.5f)
                {
                    Vector2 fromCar = -toCar / dist;
                    if (Vector2.Dot(fromCar, pFwd) > lightCos) z.Blinded = true;
                }

                float aggro = AggroOf(z.Type) * din * (night ? 1.4f : 1f) * (player.Spec.Silent && night ? 0.55f : 1f);
                if (z.State == ZombieState.Attacking)
                {
                    if (UpdateAttacking(z, dt)) { attackers++; continue; }
                }
                else if (z.State == ZombieState.Staggered)
                {
                    if (z.Timer <= 0f) z.State = ZombieState.Chase;
                }
                else if (dist < aggro && !_sim.Def.IsLeisure)
                {
                    z.State = ZombieState.Chase;
                }
                else if (z.State == ZombieState.Chase && dist > aggro * 1.6f)
                {
                    z.State = ZombieState.Wander;
                }

                float speed = SpeedOf(z.Type) * speedMul * (z.Blinded ? 0.55f : 1f);
                Vector2 desired;
                float steer = z.Type == ZombieType.Runner ? 6f : 2.5f;
                bool staggered = z.State == ZombieState.Staggered;
                if (staggered)
                {
                    // Rocked back on its heels: it slows to a stop facing the way it was, and only then comes on again
                    // (it used to start wandering off mid-stagger, the wander overriding the stop).
                    desired = Vector2.Zero;
                    steer = 4f;
                }
                else if (z.State == ZombieState.Chase)
                {
                    if (ringOpen && z.Place < 0 && dist < RingReach && (z.Type == ZombieType.Shambler || z.Type == ZombieType.Runner)) TakePlace(z);
                    if (z.Type == ZombieType.Brute && dist < 18f) speed *= 2.6f; // the charge
                    else if (z.Type == ZombieType.Shambler && dist < 4f) speed *= 1.7f; // the lunge at the car
                    Vector2 target;
                    if (z.Place >= 0) target = RoundTheCar(zp, player.ToWorld(_ring[z.Place]));
                    else
                    {
                        float lead = MathX.Clamp(dist / (speed + pSpeed + 1f), 0f, z.Type == ZombieType.Runner ? 1.4f : 0.6f);
                        target = pPos + pVel * lead;
                    }
                    Vector2 to = target - zp;
                    // Slowing into its place rather than overshooting it.
                    desired = MathX.SafeNormalize(to, Vector2.Zero) * (z.Place >= 0 ? MathX.Min(speed, 0.6f + to.Length() * 2f) : speed);
                }
                else
                {
                    if (z.Timer <= 0f)
                    {
                        z.Timer = _rng.Range(2f, 5f);
                        z.WanderTarget = zp + _rng.InsideCircle(5f);
                    }
                    desired = MathX.SafeNormalize(z.WanderTarget - zp, Vector2.Zero) * speed * 0.4f;
                    if (Vector2.Distance(z.WanderTarget, zp) < 0.5f) desired = Vector2.Zero;
                }
                z.Velocity = MathX.Damp(z.Velocity, desired, steer, dt);
                zp += z.Velocity * dt;
                if (!staggered && z.Velocity.LengthSquared() > 0.04f) z.Yaw = MathX.YawOf(z.Velocity);
                z.Loc = _sim.Track.Locate(zp, z.Loc);
                z.Position = new Vector3(zp.X, _sim.Track.GroundHeight(zp, z.Loc), zp.Y);

                // Runners leap onto the car when they get alongside; one that misses tries again a moment later.
                if (z.Type == ZombieType.Runner && z.State == ZombieState.Chase && dist < 3.6f && player.Grounded && _sim.Time >= z.GrabAt)
                {
                    // Beside the car (not under the nose): pounce. Faster cars are harder to grab.
                    Vector2 local = player.ToLocal(zp);
                    if (local.Y < player.Spec.HalfLength * 0.6f && MathX.Abs(local.X) > player.Spec.HalfWidth * 0.6f)
                    {
                        z.GrabAt = _sim.Time + 1.2f;
                        float odds = MathX.Lerp(0.95f, 0.25f, MathX.InverseLerp(10f, 38f, pSpeed));
                        if (_rng.Chance(odds) && TryLatch(z)) continue;
                    }
                }

                // At a slow car: at its place, or pressed up behind the ones at it, it beats on the car (the second rank
                // reaches over the first).
                if (z.State == ZombieState.Chase && ringOpen && pSpeed < AttackSpeed)
                {
                    float gap = Vector2.Distance(zp, player.Box.ClosestPoint(zp)) - z.Radius;
                    bool there = z.Place >= 0 ? Vector2.DistanceSquared(zp, player.ToWorld(_ring[z.Place])) < 0.4f * 0.4f : gap < 0.9f;
                    if (there) BeginAttack(z, 0.3f + z.AnimSeed * 0.04f);
                }

                CollideWithPlayer(z, dt);
                if (z.Removed || !z.Alive) continue;
                CollideWithGangs(z);
                if (z.Removed || !z.Alive) continue;
                CollideWithPushables(z);
            }
            _attackers = attackers;

            // Light separation so crowds read as crowds, not one stacked sprite.
            Separate(dt);

            // Drop removed entries occasionally.
            if (All.Count > MaxActive * 2) All.RemoveAll(z => z.Removed);
        }

        // ------------------------------------------------------------ places round a slow car

        /// <summary>
        /// Places round a slow or stopped car for the dead to beat on it from, a body's width apart along its sides, nose
        /// and tail, in the car's frame (x right, y forward). Each one coming for the car takes the nearest free place, so a
        /// crowd closes round the whole car. They used to walk at its middle, and the first few at it held the rest off
        /// behind them, standing about (owner, 30 Nov 2026: "The zombies are not attacking the car sometimes").
        /// </summary>
        private Vector2[] _ring = new Vector2[0];
        private Zombie[] _ringBy = new Zombie[0];
        private VehicleSpec _ringFor;
        private int _attackers;
        public const float RingSpeed = 6f;     // a car faster than this is getting away: no places at it
        public const float RingReach = 12f;    // the dead this near a slow car take a place at it

        private void BuildRing(VehicleSpec spec)
        {
            const float gap = 0.9f, inset = 0.45f, off = 0.47f;   // between places; in from the corners; out from the body
            var ring = new List<Vector2>();
            float hw = spec.HalfWidth, hl = spec.HalfLength;
            int sides = 1 + (int)((2f * hl - 2f * inset) / gap);
            for (int i = 0; i < sides; i++)
            {
                float y = sides == 1 ? 0f : MathX.Lerp(-hl + inset, hl - inset, i / (float)(sides - 1));
                ring.Add(new Vector2(-hw - off, y));
                ring.Add(new Vector2(hw + off, y));
            }
            int ends = 1 + (int)((2f * hw - 2f * inset) / gap);
            for (int i = 0; i < ends; i++)
            {
                float x = ends == 1 ? 0f : MathX.Lerp(-hw + inset, hw - inset, i / (float)(ends - 1));
                ring.Add(new Vector2(x, hl + off));
                ring.Add(new Vector2(x, -hl - off));
            }
            _ring = ring.ToArray();
            _ringBy = new Zombie[_ring.Length];
            _ringFor = spec;
        }

        /// <summary>Frees the places of the dead no longer coming for the car, or all of them when the car gets away; true while the car is slow enough to have them.</summary>
        private bool KeepRing(VehicleBody player)
        {
            if (_ringFor != player.Spec) BuildRing(player.Spec);
            bool open = player.Speed < RingSpeed && player.Grounded && !_sim.Def.IsLeisure;
            float far = RingReach * 1.3f;
            for (int i = 0; i < _ringBy.Length; i++)
            {
                var o = _ringBy[i];
                if (o == null) continue;
                bool keep = open && !o.Removed && o.Place == i && (o.State == ZombieState.Chase || o.State == ZombieState.Attacking)
                            && Vector2.DistanceSquared(o.Pos2, player.Pos2) < far * far;
                if (keep) continue;
                if (o.Place == i) o.Place = -1;
                _ringBy[i] = null;
            }
            return open;
        }

        private void TakePlace(Zombie z)
        {
            var player = _sim.Player;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < _ring.Length; i++)
            {
                if (_ringBy[i] != null) continue;
                float d = Vector2.DistanceSquared(z.Pos2, player.ToWorld(_ring[i]));
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return;   // all taken: it presses in behind the others
            _ringBy[best] = z;
            z.Place = best;
        }

        /// <summary>
        /// Where to head for a place at the car: straight for it, or, with the car in the way, round it the shorter way to
        /// the next of its corners. The corners stand out past the ones already at the car, so the way round doesn't run
        /// through them.
        /// </summary>
        private Vector2 RoundTheCar(Vector2 from, Vector2 spot)
        {
            var player = _sim.Player;
            Vector2 a = player.ToLocal(from), b = player.ToLocal(spot);
            float hw = player.Spec.HalfWidth, hl = player.Spec.HalfLength;
            if (!CrossesBox(a, b, hw + 0.2f, hl + 0.2f)) return spot;
            const float clear = 1.4f;
            float cw = hw + clear, cl = hl + clear;
            // Angles round the car's box, squared up so its corners sit at 45, 135, 225 and 315 degrees.
            float angA = MathX.Atan2(a.Y / cl, a.X / cw), angB = MathX.Atan2(b.Y / cl, b.X / cw);
            float way = MathX.Sign(Wrap(angB - angA));
            if (way == 0f) way = 1f;
            float best = float.MaxValue, corner = 0f;
            for (int i = 0; i < 4; i++)
            {
                float c = MathX.Pi * 0.25f + i * MathX.Pi * 0.5f;
                float ahead = Wrap(c - angA) * way;
                if (ahead < 0f) ahead += 2f * MathX.Pi;
                if (ahead > 0.12f && ahead < best) { best = ahead; corner = c; }   // just past one: on to the next
            }
            var at = new Vector2(MathX.Sign(MathX.Cos(corner)) * cw, MathX.Sign(MathX.Sin(corner)) * cl);
            return player.ToWorld(at);
        }

        private static float Wrap(float a)
        {
            while (a > MathX.Pi) a -= 2f * MathX.Pi;
            while (a <= -MathX.Pi) a += 2f * MathX.Pi;
            return a;
        }

        /// <summary>Whether the segment a-b passes through the box of half-sizes (hw, hl) about the origin.</summary>
        private static bool CrossesBox(Vector2 a, Vector2 b, float hw, float hl)
        {
            float t0 = 0f, t1 = 1f;
            return Slab(a.X, b.X - a.X, hw, ref t0, ref t1) && Slab(a.Y, b.Y - a.Y, hl, ref t0, ref t1);
        }

        private static bool Slab(float p, float d, float h, ref float t0, ref float t1)
        {
            if (MathX.Abs(d) < 1e-6f) return p > -h && p < h;
            float u = (-h - p) / d, v = (h - p) / d;
            if (u > v) { float w = u; u = v; v = w; }
            t0 = MathX.Max(t0, u);
            t1 = MathX.Min(t1, v);
            return t0 < t1;
        }

        private void BeginAttack(Zombie z, float first)
        {
            z.State = ZombieState.Attacking;
            z.AttackPeriod = BlowPeriodOf(z);
            z.AttackTimer = MathX.Min(first, z.AttackPeriod);   // the first blow comes soon: arms already up as it gets there
        }

        /// <summary>Gets one of the dead on the car, on the bonnet, the boot or a door by where it is, if that place (or another) is free.</summary>
        public bool TryLatch(Zombie z)
        {
            var player = _sim.Player;
            int used = 0;
            foreach (var o in All) if (!o.Removed && o.State == ZombieState.Latched) used |= 1 << o.LatchSlot;
            Vector2 local = player.ToLocal(z.Pos2);
            float hl = player.Spec.HalfLength;
            int slot = local.Y > hl * 0.4f ? 0 : local.Y < -hl * 0.75f ? 3 : (local.X < 0 ? 1 : 2);
            if ((used & (1 << slot)) != 0)
            {
                slot = -1;
                for (int s = 0; s < 4; s++) if ((used & (1 << s)) == 0) { slot = s; break; }
                if (slot < 0) return false;
            }
            z.State = ZombieState.Latched;
            z.LatchSlot = slot;
            z.Place = -1;
            z.ShakeTimer = 0f;
            z.Grip = GripSeconds + z.AnimSeed * 0.3f;   // 5 to 8 s, from a number it already drew
            _sim.Emit(new SimEvent(SimEventType.ZombieLatched, z.Position, 0, slot, _sim.Mods.CageWindows ? "CLANG" : "THUD"));
            _sim.Bark("zombie_on_car", 6f);
            return true;
        }

        public static Vector2 LatchOffset(VehicleSpec spec, int slot)
        {
            switch (slot)
            {
                case 0: return new Vector2(0f, spec.HalfLength * 0.45f);
                case 1: return new Vector2(-spec.HalfWidth - 0.15f, 0.2f);
                case 2: return new Vector2(spec.HalfWidth + 0.15f, -0.2f);
                default: return new Vector2(0f, -spec.HalfLength * 0.7f);
            }
        }

        private void UpdateLatched(Zombie z, float dt)
        {
            var player = _sim.Player;
            Vector2 lp = player.ToWorld(LatchOffset(player.Spec, z.LatchSlot));
            float lift = z.LatchSlot == 0 || z.LatchSlot == 3 ? player.Spec.Height * 0.75f : 0.4f;
            z.Position = new Vector3(lp.X, player.Position.Y + lift, lp.Y);
            z.Yaw = player.Yaw + (z.LatchSlot == 1 ? MathX.Pi * 0.5f : (z.LatchSlot == 2 ? -MathX.Pi * 0.5f : MathX.Pi));
            z.Loc = player.Loc;

            // Claws on the glass and panels.
            float claw = _sim.Mods.CageWindows ? 0.006f : 0.022f;
            _sim.DamagePlayer(claw * dt, z.LatchSlot == 0 ? HitZone.Top : (z.LatchSlot == 1 ? HitZone.Left : HitZone.Right), false, "runner_claws");

            // Swerve, drift or slam the brakes to shake them off.
            bool shaking = MathX.Abs(player.YawRate) > 1.0f || MathX.Abs(player.SlipAngle) > 0.22f || player.SpinTimer > 0f || _sim.PlayerDecel > 11f || !player.Grounded;
            z.ShakeTimer = shaking ? z.ShakeTimer + dt : MathX.Max(0f, z.ShakeTimer - dt * 0.5f);
            // Wind tears at them: past 20 m/s the grip goes up to twice as fast.
            z.Grip -= dt * (1f + MathX.Clamp01((player.Speed - 20f) / 15f));
            if (z.ShakeTimer > 0.4f || _sim.ShakeAllLatched) ShakeOff(z);
            else if (z.Grip <= 0f) ShakeOff(z, "SLIP!");
        }

        /// <summary>
        /// One of the dead at the car: it stands at its place (or pressed in behind the ones at it), facing the car, and
        /// beats on it, a brute every <see cref="BruteSlamEvery"/> seconds (a blow that rocks the car), the rest faster and
        /// lighter, until the car gets away (then it gives chase) or hits it. Its swing runs to the blow
        /// (<see cref="Zombie.AttackPhase"/>), so the view lands the fists as the blow lands. Returns true when it's
        /// handled for this tick.
        /// </summary>
        private bool UpdateAttacking(Zombie z, float dt)
        {
            var player = _sim.Player;
            bool brute = z.Type == ZombieType.Brute;
            float reach = brute ? BruteReach : WalkerReach;
            Vector2 zp = z.Pos2;
            Vector2 edge = player.Box.ClosestPoint(zp);
            float gap = Vector2.Distance(zp, edge) - z.Radius;
            if (gap > reach + 0.8f || (!brute && player.Speed > AttackSpeed * 1.5f))
            {
                z.State = ZombieState.Chase;   // the car got away: after it
                return false;
            }
            // One pressed in behind the ones at the car (no place left for it) stands a body back, reaching over them
            // (it used to lean in to the car through their backs; the Unity check of 30 Nov 2026), and steps into the
            // first place that comes free.
            bool behind = z.Place < 0 && (z.Type == ZombieType.Shambler || z.Type == ZombieType.Runner);
            if (behind && player.Speed < RingSpeed)
            {
                TakePlace(z);
                if (z.Place >= 0) { z.State = ZombieState.Chase; return false; }
            }
            // Lean in to stay at its place (or the car, or a body back from it), facing the car.
            Vector2 spot = z.Place >= 0 ? player.ToWorld(_ring[z.Place]) : edge;
            Vector2 to = spot - zp;
            float off = to.Length() - (z.Place >= 0 ? 0f : behind ? 0.8f : 0.12f);
            Vector2 want = off > 0.06f ? to / MathX.Max(1e-3f, to.Length()) * MathX.Min(brute ? 1.2f : 1.6f, off * 4f) : Vector2.Zero;
            // A place moves with a creeping car: it keeps up as fast as it can lunge.
            if (z.Place >= 0) want += player.Velocity;
            float most = SpeedOf(z.Type) * 1.7f;
            if (want.LengthSquared() > most * most) want = MathX.SafeNormalize(want, Vector2.Zero) * most;
            z.Velocity = MathX.Damp(z.Velocity, want, 6f, dt);
            zp += z.Velocity * dt;
            z.Yaw = MathX.YawOf(MathX.SafeNormalize(edge - zp, MathX.SafeNormalize(player.Pos2 - zp, player.Forward)));
            z.Loc = _sim.Track.Locate(zp, z.Loc);
            z.Position = new Vector3(zp.X, _sim.Track.GroundHeight(zp, z.Loc), zp.Y);
            z.AttackTimer -= dt;
            if (z.AttackTimer <= 0f)
            {
                z.AttackPeriod = BlowPeriodOf(z);
                z.AttackTimer = MathX.Max(0.05f, z.AttackTimer + z.AttackPeriod);
                z.Blows++;
                if (gap < reach)
                {
                    HitZone zone = player.ZoneOf(edge);
                    if (brute)
                    {
                        _sim.DamagePlayer(BruteSlamDamage, zone, true, "brute_slam");
                        _sim.ShakeAllLatched = true;
                        // The blow rocks the car and checks any creep forward.
                        player.Velocity *= 0.6f;
                        _sim.Emit(new SimEvent(SimEventType.BruteSlam, z.Position, 1f, (int)zone, "BANG"));
                    }
                    else
                    {
                        // Fists and nails on the panels and glass; the window grilles take most of it.
                        _sim.DamagePlayer(WalkerBlowDamage * (_sim.Mods.CageWindows ? 0.45f : 1f), zone, false, "zombie_blow");
                        _sim.Emit(new SimEvent(SimEventType.ZombieBlow, z.Position, 0.4f, (int)zone, null));
                    }
                }
            }
            CollideWithPlayer(z, dt);
            return true;
        }

        public void ShakeOff(Zombie z, string word = "SHAKE!")
        {
            var player = _sim.Player;
            Vector2 away = MathX.SafeNormalize(z.Pos2 - player.Pos2, player.Right);
            z.State = ZombieState.Flung;
            z.FlingVelocity = new Vector3(player.Velocity.X * 0.7f + away.X * 6f, 4f, player.Velocity.Y * 0.7f + away.Y * 6f);
            z.Yaw = MathX.YawOf(-away);   // facing the car as it goes, so the blown-back clip throws it away from it
            z.Spin = _rng.Range(-8f, 8f) * 0.3f;
            z.LatchSlot = -1;
            KillCount++;
            _sim.Run.ZombiesHit++;
            _sim.AddRush(0.06f);
            _sim.Emit(new SimEvent(SimEventType.ZombieShaken, z.Position, player.Speed, (int)z.Type, word));
        }

        private void CollideWithPlayer(Zombie z, float dt)
        {
            var player = _sim.Player;
            if (!player.Grounded && player.Position.Y > z.Position.Y + 1.6f) return; // jumped over them
            if (!Collision2D.ObbCircle(player.Box, z.Pos2, z.Radius, out Contact c)) return;
            Vector2 carVel = player.PointVelocity(c.Point);
            float closing = Vector2.Dot(carVel - z.Velocity, c.Normal);
            // The car driving into it, not it walking (or a runner sprinting) into the car: a parked car doesn't throw
            // the dead that come at it, they get to beat on it.
            float ram = Vector2.Dot(carVel, c.Normal);
            var mods = _sim.Mods;
            float crowdResist = MathX.Clamp01(player.Spec.CrowdResistance + mods.CrowdResistBonus);
            HitZone zone = player.ZoneOf(c.Point);

            if (z.Type == ZombieType.Bloater)
            {
                Explode(z);
                return;
            }

            if (z.Type == ZombieType.Brute)
            {
                if (ram > 3f)
                {
                    // Too heavy to throw, whatever hits it: the car stops dead and the brute takes the blow. A boost
                    // or a ram plate hits harder.
                    float blow = 1f + (player.Boosting ? 1f : 0f) + (mods.BruteBreakMul < 0.99f ? 1f : 0f);
                    player.Velocity *= 0.06f;
                    player.YawRate *= 0.2f;
                    player.StallTimer = 0.9f;
                    _sim.DamagePlayer(0.06f + 0.004f * ram, zone, true, "brute");
                    _sim.ShakeAllLatched = true;
                    z.Hp -= blow;
                    Vector2 push = c.Normal * 1.4f;
                    z.Position += new Vector3(push.X, 0, push.Y);
                    z.Velocity = Vector2.Zero;
                    if (z.Hp <= 0f)
                    {
                        Collapse(z, ram);
                        return;
                    }
                    z.State = ZombieState.Staggered;
                    z.Timer = 1.2f;
                    _sim.Emit(new SimEvent(SimEventType.BruteStopped, z.Position, ram, (int)z.Hp, "WHUMP"));
                    _sim.Bark("brute_stopped", 8f);
                }
                else
                {
                    PushOut(z, c);
                    Hold(z, c, ram, crowdResist, dt);
                    if (z.State != ZombieState.Staggered && z.State != ZombieState.Attacking) BeginAttack(z, 0.45f);   // the first blow comes quickly
                }
                return;
            }

            float killSpeed = 6.5f * mods.ZombieKillSpeedMul;
            float carSpeed = carVel.Length();
            bool square = ram > killSpeed;
            // Clipped by the side of a car going by fast (a mirror, a door) it's thrown too, spun aside rather than carried.
            bool clipped = !square && carSpeed > killSpeed && (carVel - z.Velocity).Length() > killSpeed;
            if (square || clipped)
            {
                float carry = square ? 0.92f : 0.3f;   // the share of the car's pace it's thrown at
                Fling(z, player, c.Normal, closing, true, carry);
                // The car pays for the weight it throws, its share of the car's momentum (owner, 30 Nov 2026: "the car
                // impact with number of zombies should affect the car speed accordingly"; a crowd taken at 180 km/h used
                // to cost a few km/h): ten shamblers at 180 km/h take about 55 km/h off the Stallion. A car built to part
                // crowds (and a ram plate) turns some of it aside. Hit off centre, the car is pulled round a little.
                float dv = carry * carSpeed * MassOf(z.Type) / player.Mass * (1f - 0.3f * crowdResist);
                Vector2 travel = MathX.SafeNormalize(carVel, player.Forward);
                player.ApplyImpulse(-travel * (dv * player.Mass), player.Pos2 + (c.Point - player.Pos2) * 0.2f);
                _sim.AddRush((z.Type == ZombieType.Runner ? 0.05f : 0.035f));
                _sim.AddGum(0.045f * mods.GumMul * (1f - crowdResist));
                _sim.DamagePlayer(0.0035f, zone, true, "zombie_hit");
                return;
            }
            PushOut(z, c);
            Hold(z, c, ram, crowdResist, dt);
            if (TryGrab(z, player)) return;
            if (ram > 1.5f && z.State != ZombieState.Staggered)
            {
                // A nudge too slow to throw them rocks them back on their heels.
                z.State = ZombieState.Staggered;
                z.Timer = 0.7f;
                z.Velocity = c.Normal * MathX.Min(ram, 3f);
            }
            // At a slow or stopped car they stop and beat on it (UpdateAttacking), the first blow soon; one on its way
            // round to its place goes on round.
            else if (player.Speed < AttackSpeed && z.State == ZombieState.Chase
                     && (z.Place < 0 || Vector2.DistanceSquared(z.Pos2, player.ToWorld(_ring[z.Place])) < 1f))
            {
                BeginAttack(z, 0.3f + z.AnimSeed * 0.04f);
            }
        }

        /// <summary>
        /// A body the car pushes leans back into it: the car loses pace into it by the body's hold over the car's weight
        /// (only what it was pushing it with, never more). Into a crowd a slow car bogs down, and pushes through only
        /// once it's going fast enough to throw them.
        /// </summary>
        private void Hold(Zombie z, Contact c, float ram, float crowdResist, float dt)
        {
            if (ram <= 0f) return;
            var player = _sim.Player;
            float hold = HoldOf(z.Type) * (1f - 0.5f * crowdResist) / player.Mass * dt;
            player.Velocity -= c.Normal * MathX.Min(ram, hold);
        }

        /// <summary>
        /// One of the dead the car brushes slowly past grabs hold and hangs on (a car crawling through a crowd used to push
        /// them aside): good odds at a crawl, poor near <see cref="GrabSpeed"/>; one try a second.
        /// </summary>
        private bool TryGrab(Zombie z, VehicleBody player)
        {
            if (_sim.Def.IsLeisure || z.State == ZombieState.Staggered || _sim.Time < z.GrabAt || !player.Grounded) return false;
            if (z.Type != ZombieType.Shambler && z.Type != ZombieType.Runner) return false;
            float sp = player.Speed;
            if (sp < AttackSpeed || sp > GrabSpeed) return false;
            z.GrabAt = _sim.Time + 1f;
            float odds = MathX.Lerp(0.55f, 0.1f, MathX.InverseLerp(AttackSpeed, GrabSpeed, sp));
            return _rng.Chance(odds) && TryLatch(z);
        }

        /// <summary>A brute's last ram: it drops where it stands (too heavy to throw).</summary>
        private void Collapse(Zombie z, float speed)
        {
            z.State = ZombieState.Down;
            z.Collapsed = true;
            z.Timer = 8f;
            z.Hp = 0f;
            z.Velocity = Vector2.Zero;
            KillCount++;
            _sim.Run.ZombiesHit++;
            _sim.OnZombieKilled(z);
            _sim.AddRush(0.15f);
            _sim.Emit(new SimEvent(SimEventType.ZombieKilled, z.Position, speed, (int)z.Type, "KRUNCH"));
            _sim.Emit(new SimEvent(SimEventType.BruteSmashed, z.Position, speed, 0, "KRUNCH"));
            _sim.Moment(ComicMoment.BigRam, "KRUNCH!");
        }

        private void PushOut(Zombie z, Contact c)
        {
            Vector2 p = z.Pos2 + c.Normal * c.Depth;
            z.Position = new Vector3(p.X, z.Position.Y, p.Y);
            float into = Vector2.Dot(z.Velocity, -c.Normal);
            if (into > 0f) z.Velocity += c.Normal * into;
        }

        private void CollideWithGangs(Zombie z)
        {
            foreach (var g in _sim.Gangs.Units)
            {
                if (g.Destroyed && g.Body.Speed < 2f) continue;
                if (!Collision2D.ObbCircle(g.Body.Box, z.Pos2, z.Radius, out Contact c)) continue;
                if (z.Type == ZombieType.Bloater) { Explode(z); return; }
                float closing = Vector2.Dot(g.Body.PointVelocity(c.Point) - z.Velocity, c.Normal);
                if (z.Type == ZombieType.Brute && closing > 3f)
                {
                    g.Body.Velocity *= 0.1f;
                    _sim.Gangs.DamageUnit(g, 30f + closing * 2f, "brute");
                    z.State = ZombieState.Staggered; z.Timer = 1f;
                    return;
                }
                if (closing > 7f) { Fling(z, g.Body, c.Normal, closing, false); return; }
                PushOut(z, c);
            }
            var boss = _sim.Boss;
            if (boss != null && boss.Active && Collision2D.ObbCircle(boss.Body.Box, z.Pos2, z.Radius, out Contact bc))
            {
                if (z.Type == ZombieType.Bloater) { Explode(z); return; }
                float closing = Vector2.Dot(boss.Body.PointVelocity(bc.Point) - z.Velocity, bc.Normal);
                if (closing > 4f && z.Type == ZombieType.Brute) { PushOut(z, bc); z.State = ZombieState.Staggered; z.Timer = 1f; }
                else if (closing > 4f) Fling(z, boss.Body, bc.Normal, closing, false);
                else PushOut(z, bc);
            }
        }

        private void CollideWithPushables(Zombie z)
        {
            foreach (var o in _sim.NearbyObstacles(z.Loc.MainS, 15f))
            {
                if (o.Broken) continue;
                bool hit = o.Circle
                    ? Collision2D.CircleCircle(o.Center, o.Radius, z.Pos2, z.Radius, out Contact c)
                    : Collision2D.ObbCircle(o.Box, z.Pos2, z.Radius, out c);
                if (!hit) continue;
                if (o.Body != null && o.Body.Speed > 3f)
                {
                    // A wreck shoved into them: the safe way to pop a bloater.
                    if (z.Type == ZombieType.Bloater) { Explode(z, true); return; }
                    if (z.Type != ZombieType.Brute) { Fling(z, o.Body, c.Normal, o.Body.Speed, false); return; }
                }
                PushOut(z, c);
            }
        }

        /// <summary>
        /// Thrown by a vehicle: up, and off the side it was hit on, at near the vehicle's own pace. Thrown straight on at
        /// more than the car's speed, a body hung a few metres in front of the bonnet for a second, standing, and looked
        /// stuck to the car (owner, 29 Nov 2026). Hit dead centre, it goes off whichever side its id says (no new draw,
        /// so a level's run stays as it was).
        /// </summary>
        public void Fling(Zombie z, VehicleBody by, Vector2 normal, float speed, bool byPlayer = true, float carry = 0.92f)
        {
            Vector2 fwd = by.Forward, right = by.Right;
            float side = Vector2.Dot(z.Pos2 - by.Pos2, right);
            float sign = MathX.Abs(side) > 0.2f ? MathX.Sign(side) : ((z.Id & 1) == 0 ? 1f : -1f);
            float along = Vector2.Dot(by.Velocity, fwd);
            Vector2 lateral = by.Velocity - fwd * along;
            Vector2 v = fwd * (along * carry + MathX.Max(0f, Vector2.Dot(normal, fwd)) * 1.5f) + lateral * 0.8f
                      + right * sign * (4f + speed * 0.3f);
            z.State = ZombieState.Flung;
            // Up about as a body hit by a car goes: a metre or two over the bonnet, not over the trees (thrown at up to
            // 9 m/s they went 6 to 10 m up; the Unity check of 30 Nov 2026).
            z.FlingVelocity = new Vector3(v.X, MathX.Clamp(1.8f + speed * 0.11f, 2.5f, 6f) * (z.Type == ZombieType.Brute ? 0.5f : 1f), v.Y);
            // Facing back the way it was hit from, so the blown-back clip throws it the way it flies.
            z.Yaw = MathX.YawOf(MathX.SafeNormalize(by.Velocity - v, -fwd));
            z.Spin = _rng.Range(-10f, 10f) * 0.25f;
            z.Hp = 0f;
            z.Place = -1;
            if (byPlayer)
            {
                KillCount++;
                _sim.Run.ZombiesHit++;
                _sim.OnZombieKilled(z);
            }
            _sim.Emit(new SimEvent(SimEventType.ZombieKilled, z.Position, speed, (int)z.Type, byPlayer ? SfxWord(speed) : null));
        }

        private static string SfxWord(float speed)
        {
            if (speed > 30f) return "KRUNCH";
            if (speed > 18f) return "THWACK";
            return "BONK";
        }

        public void Explode(Zombie z, bool remote = false)
        {
            var player = _sim.Player;
            Vector2 c = z.Pos2;
            z.State = ZombieState.Down;
            z.Timer = 0.1f;
            z.Removed = true;
            _sim.Emit(new SimEvent(SimEventType.BloaterExploded, z.Position, 5f, remote ? 1 : 0, "SPLORCH"));
            const float radius = 5.5f;
            float dp = Vector2.Distance(c, player.Box.ClosestPoint(c));
            if (dp < radius)
            {
                float k = 1f - dp / radius;
                _sim.DamagePlayer(0.17f * k, HitZone.Under, true, "bloater");
                player.Velocity *= 1f - 0.35f * k;
                _sim.Bark("bloater_hit", 6f);
            }
            if (remote) _sim.AddRush(0.12f);
            foreach (var g in _sim.Gangs.Units)
            {
                float dg = Vector2.Distance(c, g.Body.Pos2);
                if (dg < radius) _sim.Gangs.DamageUnit(g, 70f * (1f - dg / radius), "bloater");
            }
            foreach (var o in All)
            {
                if (!o.Alive || o == z) continue;
                Vector2 d = o.Pos2 - c;
                float l = d.Length();
                if (l < radius && o.State != ZombieState.Latched && o.Type != ZombieType.Brute)
                {
                    o.State = ZombieState.Flung;
                    Vector2 n = MathX.SafeNormalize(d, new Vector2(1, 0));
                    o.FlingVelocity = new Vector3(n.X * 9f, 6f, n.Y * 9f);
                    o.Spin = 6f;
                }
            }
        }

        private void UpdateFlung(Zombie z, float dt)
        {
            z.FlingVelocity.Y -= MathX.Gravity * dt;
            z.Position += z.FlingVelocity * dt;
            z.Yaw += z.Spin * dt;
            Vector2 p = z.Pos2;
            z.Loc = _sim.Track.Locate(p, z.Loc);
            float g = _sim.Track.GroundHeight(p, z.Loc);
            if (z.Position.Y <= g && z.FlingVelocity.Y < 0f)
            {
                z.Position = new Vector3(z.Position.X, g, z.Position.Z);
                if (z.FlingVelocity.Y < -4f)
                {
                    z.FlingVelocity = new Vector3(z.FlingVelocity.X * 0.4f, -z.FlingVelocity.Y * 0.25f, z.FlingVelocity.Z * 0.4f);
                }
                else
                {
                    z.State = ZombieState.Down;
                    z.Timer = 5f;
                    z.Spin = 0f;
                }
            }
        }

        private void Separate(float dt)
        {
            // Cheap O(n^2) over nearby live zombies only; counts stay small (spawned in groups).
            for (int i = 0; i < All.Count; i++)
            {
                var a = All[i];
                if (!a.Alive || a.State == ZombieState.Latched) continue;
                for (int j = i + 1; j < All.Count; j++)
                {
                    var b = All[j];
                    if (!b.Alive || b.State == ZombieState.Latched) continue;
                    Vector2 d = b.Pos2 - a.Pos2;
                    float r = a.Radius + b.Radius;
                    float l2 = d.LengthSquared();
                    if (l2 >= r * r || l2 < 1e-6f) continue;
                    float l = MathX.Sqrt(l2);
                    Vector2 n = d / l * ((r - l) * 0.5f);
                    a.Position -= new Vector3(n.X, 0, n.Y);
                    b.Position += new Vector3(n.X, 0, n.Y);
                }
            }
        }
    }
}
