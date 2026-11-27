using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    public enum ZombieState { Idle, Wander, Chase, Latched, Flung, Down, Staggered }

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
        public bool PounceRolled;
        public Vector2 WanderTarget;

        public bool Alive => State != ZombieState.Flung && State != ZombieState.Down && !Removed;
        public Vector2 Pos2 => new Vector2(Position.X, Position.Z);
    }

    /// <summary>
    /// Shamblers in crowds, runners that leap onto the car, bloaters that burst, brutes that can stop a
    /// small car dead. Spawned in groups just ahead of the player and cleared once left behind.
    /// </summary>
    public sealed class ZombieSystem
    {
        public const int MaxActive = 180;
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
                Hp = type == ZombieType.Brute ? 3f : 1f,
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

                float aggro = AggroOf(z.Type) * (night ? 1.4f : 1f) * (player.Spec.Silent && night ? 0.55f : 1f);
                if (z.State == ZombieState.Staggered)
                {
                    z.Velocity = MathX.Damp(z.Velocity, Vector2.Zero, 4f, dt);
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
                if (z.State == ZombieState.Chase)
                {
                    float lead = MathX.Clamp(dist / (speed + pSpeed + 1f), 0f, z.Type == ZombieType.Runner ? 1.4f : 0.6f);
                    Vector2 target = pPos + pVel * lead;
                    if (z.Type == ZombieType.Brute && dist < 18f) speed *= 2.6f; // the charge
                    desired = MathX.SafeNormalize(target - zp, Vector2.Zero) * speed;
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
                z.Velocity = MathX.Damp(z.Velocity, desired, z.Type == ZombieType.Runner ? 6f : 2.5f, dt);
                zp += z.Velocity * dt;
                if (z.Velocity.LengthSquared() > 0.04f) z.Yaw = MathX.YawOf(z.Velocity);
                z.Loc = _sim.Track.Locate(zp, z.Loc);
                z.Position = new Vector3(zp.X, _sim.Track.GroundHeight(zp, z.Loc), zp.Y);

                // Runners leap onto the car when they get alongside.
                if (z.Type == ZombieType.Runner && z.State == ZombieState.Chase && dist < 3.6f && player.Grounded && !z.PounceRolled)
                {
                    // Beside the car (not under the nose): pounce. Faster cars are harder to grab.
                    Vector2 local = player.ToLocal(zp);
                    if (local.Y < player.Spec.HalfLength * 0.6f && MathX.Abs(local.X) > player.Spec.HalfWidth * 0.6f)
                    {
                        z.PounceRolled = true;
                        float odds = MathX.Lerp(0.95f, 0.25f, MathX.InverseLerp(10f, 38f, pSpeed));
                        if (_rng.Chance(odds) && TryLatch(z)) continue;
                    }
                }

                CollideWithPlayer(z, dt);
                if (z.Removed || !z.Alive) continue;
                CollideWithGangs(z);
                if (z.Removed || !z.Alive) continue;
                CollideWithPushables(z);
            }

            // Light separation so crowds read as crowds, not one stacked sprite.
            Separate(dt);

            // Drop removed entries occasionally.
            if (All.Count > MaxActive * 2) All.RemoveAll(z => z.Removed);
        }

        private bool TryLatch(Zombie z)
        {
            var player = _sim.Player;
            int used = 0;
            foreach (var o in All) if (!o.Removed && o.State == ZombieState.Latched) used |= 1 << o.LatchSlot;
            Vector2 local = player.ToLocal(z.Pos2);
            int slot = local.Y > player.Spec.HalfLength * 0.4f ? 0 : (local.X < 0 ? 1 : 2);
            if ((used & (1 << slot)) != 0)
            {
                slot = -1;
                for (int s = 0; s < 4; s++) if ((used & (1 << s)) == 0) { slot = s; break; }
                if (slot < 0) return false;
            }
            z.State = ZombieState.Latched;
            z.LatchSlot = slot;
            z.ShakeTimer = 0f;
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
            if (z.ShakeTimer > 0.4f || _sim.ShakeAllLatched) ShakeOff(z);
        }

        public void ShakeOff(Zombie z)
        {
            var player = _sim.Player;
            Vector2 away = MathX.SafeNormalize(z.Pos2 - player.Pos2, player.Right);
            z.State = ZombieState.Flung;
            z.FlingVelocity = new Vector3(player.Velocity.X * 0.7f + away.X * 6f, 4f, player.Velocity.Y * 0.7f + away.Y * 6f);
            z.Spin = _rng.Range(-8f, 8f);
            z.LatchSlot = -1;
            KillCount++;
            _sim.Run.ZombiesHit++;
            _sim.AddRush(0.06f);
            _sim.Emit(new SimEvent(SimEventType.ZombieShaken, z.Position, player.Speed, (int)z.Type, "SHAKE!"));
        }

        private void CollideWithPlayer(Zombie z, float dt)
        {
            var player = _sim.Player;
            if (!player.Grounded && player.Position.Y > z.Position.Y + 1.6f) return; // jumped over them
            if (!Collision2D.ObbCircle(player.Box, z.Pos2, z.Radius, out Contact c)) return;
            Vector2 carVel = player.PointVelocity(c.Point);
            float closing = Vector2.Dot(carVel - z.Velocity, c.Normal);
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
                float momentum = player.Mass * MathX.Max(0f, closing) * (player.Boosting ? 1.35f : 1f);
                float needed = 52000f * mods.BruteBreakMul;
                if (closing > 3f && momentum >= needed)
                {
                    Fling(z, player, c.Normal, closing);
                    Vector2 fwd = player.Forward;
                    player.Velocity -= fwd * Vector2.Dot(player.Velocity, fwd) * 0.22f;
                    _sim.DamagePlayer(0.05f, zone, true, "brute");
                    _sim.AddRush(0.15f);
                    _sim.Emit(new SimEvent(SimEventType.BruteSmashed, z.Position, closing, 0, "KRUNCH"));
                    _sim.Moment(ComicMoment.BigRam, "KRUNCH!");
                }
                else if (closing > 3f)
                {
                    // Stopped dead.
                    player.Velocity *= 0.08f;
                    player.YawRate *= 0.2f;
                    player.StallTimer = 0.7f;
                    _sim.DamagePlayer(0.07f + 0.004f * closing, zone, true, "brute");
                    _sim.ShakeAllLatched = true;
                    z.Hp -= 1f;
                    z.State = ZombieState.Staggered;
                    z.Timer = 1.3f;
                    Vector2 push = c.Normal * 1.6f;
                    z.Position += new Vector3(push.X, 0, push.Y);
                    _sim.Emit(new SimEvent(SimEventType.BruteStopped, z.Position, closing, 0, "WHUMP"));
                    _sim.Bark("brute_stopped", 8f);
                    if (z.Hp <= 0f) Fling(z, player, c.Normal, 6f);
                }
                else
                {
                    PushOut(z, c);
                    _sim.DamagePlayer(0.03f * dt, zone, false, "brute");
                }
                return;
            }

            float killSpeed = 6.5f * mods.ZombieKillSpeedMul;
            if (closing > killSpeed)
            {
                Fling(z, player, c.Normal, closing);
                float slow = closing * 0.055f * (1f - crowdResist);
                Vector2 fwd = player.Forward;
                player.Velocity -= fwd * MathX.Min(slow, MathX.Max(0f, Vector2.Dot(player.Velocity, fwd)) * 0.12f);
                _sim.AddRush((z.Type == ZombieType.Runner ? 0.05f : 0.035f));
                _sim.AddGum(0.045f * mods.GumMul * (1f - crowdResist));
                _sim.DamagePlayer(0.0035f, zone, true, "zombie_hit");
            }
            else
            {
                PushOut(z, c);
                if (player.Speed < 4f) _sim.DamagePlayer(0.012f * dt, zone, false, "zombie_claws"); // clawing at a stopped car
            }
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
                if (closing > 4f) Fling(z, boss.Body, bc.Normal, closing, false); else PushOut(z, bc);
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

        public void Fling(Zombie z, VehicleBody by, Vector2 normal, float speed, bool byPlayer = true)
        {
            Vector2 v = by.Velocity * 0.75f + normal * speed * 0.45f;
            z.State = ZombieState.Flung;
            z.FlingVelocity = new Vector3(v.X, MathX.Clamp(2.5f + speed * 0.18f, 3f, 9f) * (z.Type == ZombieType.Brute ? 0.5f : 1f), v.Y);
            z.Spin = _rng.Range(-10f, 10f);
            z.Hp = 0f;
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
