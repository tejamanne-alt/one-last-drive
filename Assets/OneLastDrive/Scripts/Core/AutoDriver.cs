using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// A competent robot driver. Used by the headless playthrough tests to prove each level can be
    /// finished, and by the game's attract mode on the title screen. It follows the road, swerves
    /// round wrecks and swollen bloaters, rams everything else, takes detours it is told to, boosts
    /// through barricades and brutes, and fights the boss by ramming its side tanks.
    /// </summary>
    public sealed class AutoDriver
    {
        public readonly HashSet<string> Detours = new HashSet<string>();
        public float Cruise = 33f;
        public float LeisureCruise = 22f;
        public bool UseGear = true;
        public bool StopAtOverlooks = true;
        public bool TakePhotos = true;
        /// <summary>Hold the handbrake through tight bends at speed, braking less for them (attract mode on side-on roads,
        /// and the look capture's drift shots).</summary>
        public bool DriftBends;
        private float _whipFor, _whipCool, _circledFull, _hideFor;
        public int ChoiceStyle;          // 0 = kindest answer, 1 = first answer, 2 = coldest answer

        private int _targetPath;
        private float _gearCooldown;
        private float _attackTimer;
        private float _boostHold;
        private float _reverseTimer;
        private float _stuckTimer;
        private float _overlookWait;
        private bool _askedRadio;
        private float _jabTimer, _jabDir;
        private bool _ramBarricade;
        private float _reverseSteer, _lastSteer;
        private int _stuckCount;
        private readonly List<Vector3> _blockers = new List<Vector3>(); // (d, half width, distance ahead)

        public PlayerCommands Drive(LevelSim sim, float dt)
        {
            var cmd = PlayerCommands.None;
            var p = sim.Player;
            var track = sim.Track;
            _gearCooldown -= dt;
            _attackTimer -= dt;
            _boostHold -= dt;

            // Dialogue choices.
            if (sim.Dialogue.AwaitingChoice && sim.Dialogue.LineTime > 1.2f)
            {
                var ch = sim.Dialogue.CurrentLine.Choices;
                int pick = 0;
                if (ChoiceStyle == 0) { float best = -1; for (int i = 0; i < ch.Count; i++) if (ch[i].Bond > best) { best = ch[i].Bond; pick = i; } }
                else if (ChoiceStyle == 2) { float worst = 999; for (int i = 0; i < ch.Count; i++) if (ch[i].Bond < worst) { worst = ch[i].Bond; pick = i; } }
                cmd.Choice = pick;
            }

            // Unstick: if pinned against something, back up for a moment.
            if (_reverseTimer > 0f)
            {
                // Back out with the wheel turned the other way, so the nose swings clear.
                _reverseTimer -= dt;
                cmd.Drive = new DriveInput { Brake = 1f, Steer = _reverseSteer };
                return cmd;
            }
            if (sim.Def.Type == LevelType.Battle || !sim.HoldingAtOverlook)
            {
                if (p.Speed < 1.5f && !sim.HoldingAtOverlook && _overlookWait <= 0f) _stuckTimer += dt; else _stuckTimer = 0f;
                if (_stuckTimer > 1.2f)
                {
                    _stuckTimer = 0f;
                    _stuckCount++;
                    _reverseTimer = 1.2f + 0.4f * (_stuckCount % 3);
                    _reverseSteer = _lastSteer >= 0f ? -1f : 1f;
                    if (_stuckCount % 2 == 0) _reverseSteer = -_reverseSteer;
                }
            }

            // Pick the road to follow.
            ChoosePath(sim);
            RoadPath path = track.Paths[_targetPath];
            int hint = -1;
            path.Project(p.Pos2, ref hint, out float s, out float d);
            float laneD = _targetPath == 0 ? path.HalfWidth * 0.45f : 0f;
            float targetD = laneD;
            float targetSpeed = sim.Def.IsLeisure ? LeisureCruise : Cruise;
            bool boost = false;

            // Grab fuel and scrap that's within a swerve.
            float bestPick = float.MaxValue;
            foreach (var k in sim.Pickups)
            {
                if (k.Collected || k.Hidden) continue;
                int h = -1;
                path.Project(MathX.XZ(k.Position), ref h, out float ks, out float kd);
                float ahead = ks - s;
                if (ahead < 4f || ahead > 70f || MathX.Abs(kd - laneD) > 9f) continue;
                bool wanted = k.Kind == PickupKind.Fuel ? sim.Run.Fuel < sim.Spec.FuelCapacity - k.Amount * 0.5f : true;
                if (wanted && ahead < bestPick) { bestPick = ahead; targetD = kd; }
            }

            // Pick the clearest line through what's ahead: score candidate offsets against every
            // obstacle, bloater and (un-boosted) brute on the way, nearer ones weighing more.
            float look = 14f + p.Speed * 1.0f;
            _blockers.Clear();
            foreach (var o in sim.NearbyObstacles(p.Loc.MainS + look * 0.5f, look * 0.7f))
            {
                if (o.Broken) continue;
                if (o.Breakable && o.BreakMomentum < 10000f) continue; // fences: drive through
                int h = -1;
                path.Project(o.Center, ref h, out float os, out float od);
                float ahead = os - s;
                if (ahead < -3f || ahead > look) continue;
                if (o.Kind == ObstacleKind.Roadblock && o.Breakable && _ramBarricade && sim.Rush > 0.1f)
                {
                    if (ahead < 110f) { boost = true; targetSpeed = 60f; targetD = od; }
                    continue; // ram it
                }
                // Half the obstacle's extent across the road, whatever its rotation.
                float yawRel = o.Yaw - path.Sample(MathX.Max(0f, os)).Yaw;
                float across = o.Circle ? o.Radius : MathX.Abs(MathX.Cos(yawRel)) * o.HalfX + MathX.Abs(MathX.Sin(yawRel)) * o.HalfZ;
                _blockers.Add(new Vector3(od, across + p.Spec.HalfWidth + 0.7f, ahead));
            }
            foreach (var z in sim.Zombies.All)
            {
                if (!z.Alive || z.Type == ZombieType.Shambler || z.Type == ZombieType.Runner) continue;
                int h = -1;
                path.Project(z.Pos2, ref h, out float zs, out float zd);
                float ahead = zs - s;
                if (ahead < -2f || ahead > look + 10f) continue;
                // Brutes can't be thrown: steer round them, like bloaters.
                _blockers.Add(new Vector3(zd, z.Radius + p.Spec.HalfWidth + (z.Type == ZombieType.Bloater ? 4.8f : 1.6f), ahead));
            }
            if (_blockers.Count > 0)
            {
                float bound0 = path.BoundsHalfWidth - 2f;
                float bestScore = float.MaxValue, bestD = targetD;
                for (float cand = -bound0; cand <= bound0; cand += 0.5f)
                {
                    float score = MathX.Abs(cand - targetD) * 0.6f + MathX.Abs(cand - d) * 0.25f;
                    foreach (var bl in _blockers)
                    {
                        float gap = MathX.Abs(cand - bl.X) - bl.Y;
                        if (gap < 0f) score += (30f - gap * 6f) * (1.6f - MathX.Clamp01(bl.Z / look));
                    }
                    if (score < bestScore) { bestScore = score; bestD = cand; }
                }
                targetD = bestD;
            }

            // Shake off hitchhikers.
            if (sim.Zombies.LatchedCount > 0 && p.Speed > 8f) targetD += MathX.Sin(sim.Time * 4.5f) * 3.5f;

            // Gangs: swipe at anything alongside, oil anything behind.
            GangUnit nearest = null;
            float nearestDist = float.MaxValue;
            foreach (var u in sim.Gangs.Units)
            {
                if (!u.Active) continue;
                Vector2 l = p.ToLocal(u.Body.Pos2);
                float dist = l.Length();
                if (dist < nearestDist) { nearestDist = dist; nearest = u; }
                if (UseGear && _gearCooldown <= 0f && l.Y < -4f && l.Y > -28f && MathX.Abs(l.X) < 4f && sim.SelectedGear != GearKind.None && sim.SelectedGear != GearKind.Harpoon)
                {
                    cmd.UseGear = true;
                    _gearCooldown = 3f;
                }
                if (UseGear && sim.SelectedGear == GearKind.Harpoon && _gearCooldown <= 0f && MathX.Abs(l.X) > 1.5f && MathX.Abs(l.X) < 12f && MathX.Abs(l.Y) < 6f)
                {
                    cmd.UseGear = true;
                    _gearCooldown = 2f;
                }
            }
            if (nearest != null && nearestDist < 9f)
            {
                Vector2 l = p.ToLocal(nearest.Body.Pos2);
                if (MathX.Abs(l.Y) < 4.5f && MathX.Abs(l.X) < 7f)
                {
                    // Lean into it.
                    int h = -1;
                    path.Project(nearest.Body.Pos2, ref h, out _, out float gd);
                    targetD = gd;
                    _attackTimer = 0.5f;
                }
                else if (l.Y > 3f && l.Y < 20f)
                {
                    // It's ahead: run it down.
                    int h = -1;
                    path.Project(nearest.Body.Pos2, ref h, out _, out float gd);
                    targetD = gd + (l.X > 0 ? -0.8f : 0.8f);
                    targetSpeed = MathX.Max(targetSpeed, nearest.Body.Speed + 8f);
                }
            }

            // The boss: get alongside, then turn into a tank that still has fuel in it.
            var boss = sim.Boss;
            if (boss != null && boss.Active && !boss.Defeated && !boss.Def.Heavy)   // Bishop's Prelate can't be hurt: just drive
            {
                var bb = boss.Body;
                Vector2 bl = p.ToLocal(bb.Pos2);
                int h = -1;
                path.Project(bb.Pos2, ref h, out float bs, out float bd);
                // Boss-left is the side to sit on to hit TankL. Prefer a live tank on the side with room.
                float room = path.HalfWidth + path.Shoulder - 0.5f;
                float off = bb.Spec.HalfWidth + p.Spec.HalfWidth + 1.4f;
                bool leftOk = boss.TankL > 0f && bd - off > -room;
                bool rightOk = boss.TankR > 0f && bd + off < room;
                float side = leftOk ? -1f : (rightOk ? 1f : (boss.TankL > 0f ? -1f : 1f));
                float wantD = bd + side * off;
                float rel = s - bs;
                targetD = wantD;
                targetSpeed = MathX.Max(bb.ForwardSpeed, 20f) + MathX.Clamp((-0.5f - rel) * 1.2f, -10f, 14f);
                // Alongside a live tank: jab the wheel into it.
                if (MathX.Abs(rel + 0.5f) < 3f && MathX.Abs(d - wantD) < 2.2f && _jabTimer <= -0.6f)
                {
                    _jabTimer = 0.4f;
                    _jabDir = -side; // toward the boss
                }
                if (boss.Pattern == BossPattern.HookWindup && rel < -3f) targetSpeed = bb.Speed + 10f; // don't sit behind the hook
                if (sim.Rush > 0.5f && MathX.Abs(rel + 0.5f) < 6f) boost = true;
                if (boss.Pattern == BossPattern.BarrelRun) targetD = bd + side * 5f;
            }

            // A fuel pump with the tank under half: pull in and fill up, on any page (the look capture's robot too, or a
            // page that starts nearly dry runs out before its end).
            // It looks for the pump from well up the road: one only seen inside its radius came up too fast to stop at.
            if (!sim.HoldingAtOverlook && sim.Run.Fuel < sim.Spec.FuelCapacity * 0.5f && p.Loc.Path == 0)
            {
                foreach (var stop in sim.Def.Overlooks)
                {
                    if (!stop.Pump || sim.Progress.UsedOverlooks.Contains(stop.Id)) continue;
                    float ahead = stop.S - p.Loc.MainS;
                    if (ahead < -stop.Radius * 0.5f || ahead > 90f) continue;
                    targetD = stop.D;
                    targetSpeed = MathX.Min(targetSpeed, MathX.Sqrt(2f * 5f * MathX.Max(0f, ahead)));   // brake to stop at it
                    _overlookWait = 2f;
                    break;
                }
            }
            if (sim.AtPump) { cmd.Drive = new DriveInput { Handbrake = true }; return cmd; }

            // A fuel stop under siege (page 5): slow in, then circle the pumps on DRIFT until the tank is nearly full.
            var dn = sim.Def.Donut;
            // Full, it breaks out once facing up the road, or after a few more seconds round.
            if (sim.Circling && sim.Run.Fuel >= sim.Spec.FuelCapacity - 2f)
            {
                _circledFull += dt;
                bool facing = Vector2.Dot(p.Forward, path.Sample(s).Tangent) > 0.75f;
                if (!facing && _circledFull < 5f) { cmd.Drive = new DriveInput { Handbrake = true, Throttle = 0.5f }; return cmd; }
            }
            else _circledFull = 0f;
            if (dn != null && p.Loc.Path == 0 && sim.Run.Fuel < sim.Spec.FuelCapacity - 2f && (sim.Circling || sim.Run.Fuel < sim.Spec.FuelCapacity * 0.6f))
            {
                float toPumps = Vector2.Distance(p.Pos2, MathX.XZ(track.Main.WorldAt(dn.S, dn.D)));
                if (sim.Circling || toPumps < dn.Reach - 4f) { cmd.Drive = new DriveInput { Handbrake = true, Throttle = 0.5f }; return cmd; }
                float ahead = dn.S - p.Loc.MainS;
                if (ahead > 0f && ahead < 80f) targetSpeed = MathX.Min(targetSpeed, 9f + ahead * 0.15f);
            }

            // Leisure: photos, the overlook, the radio.
            if (sim.Def.IsLeisure)
            {
                if (TakePhotos && sim.LandmarkInView != null) cmd.Photo = true;
                if (!_askedRadio && sim.Def.RadioStations.Count > 0 && sim.Time > 20f) { cmd.AskJuneRadio = true; _askedRadio = true; }
                if (StopAtOverlooks && sim.NearOverlook != null && !sim.HoldingAtOverlook)
                {
                    Vector3 w = track.Main.WorldAt(sim.NearOverlook.S, sim.NearOverlook.D);
                    int h = -1;
                    path.Project(MathX.XZ(w), ref h, out float os, out float od);
                    targetD = od;
                    targetSpeed = MathX.Clamp((os - s) * 0.6f, 0f, 10f);
                    _overlookWait = 2f;
                }
                if (sim.HoldingAtOverlook) { cmd.Drive = new DriveInput { Brake = 1f }; return cmd; }
                _overlookWait -= dt;
            }

            // Lights off: on page 6 dark on the plain and into the frame, on for the switchbacks down; on page 7 dark
            // wherever the searchlights hunt.
            var lamps = sim.Def.Searchlights;
            if (sim.Def.LightsRule && p.Loc.Path == 0)
            {
                float ms = p.Loc.MainS;
                bool dark = lamps.Count > 0 ? ms < lamps[lamps.Count - 1].S + 120f : ms > 200f && (ms < 3460f || ms > 4100f);
                if (dark != sim.LightsOff) cmd.Lights = true;
            }

            // Hunted (page 7): shadow to shadow. With a beam coming, make for the next wall's shadow and stop in it until
            // the beam has passed (a while at most: a beam that never leaves is driven through).
            if (lamps.Count > 0 && p.Loc.Path == 0 && !sim.InPanelRun && !sim.HoldingAtOverlook && p.Loc.MainS < lamps[lamps.Count - 1].S + 120f)
            {
                float ms = p.Loc.MainS;
                bool coming = sim.InBeam(p.Pos2, 30f);
                if (sim.InShadow(p.Pos2) && coming && _hideFor < 12f)
                {
                    _hideFor += dt;
                    cmd.Drive = new DriveInput { Brake = p.Speed > 1.5f ? 1f : 0f, Handbrake = true };   // at a standstill the brake reverses
                    return cmd;
                }
                if (!coming) _hideFor = 0f;
                foreach (var sh in sim.Def.Shadows)
                {
                    float ahead = sh.X - ms;
                    if (ahead < -sh.Z * 0.5f || ahead > 35f) continue;
                    if (coming) { targetD = sh.Y; targetSpeed = MathX.Min(targetSpeed, MathX.Sqrt(2f * 6f * MathX.Max(0f, ahead))); }
                    break;
                }
                targetSpeed = MathX.Min(targetSpeed, 13f);   // slow enough to stop in the next shadow
            }

            if (sim.QuickFixAvailable && June.CanQuickFix(sim.Run.Bond) && sim.Damage.Integrity < 0.55f) cmd.QuickFix = true;

            // Steering: pure pursuit to a point ahead at the target offset.
            float bound = path.HalfWidth + path.Shoulder + (_targetPath == 0 ? 6f : 4f);
            targetD = MathX.Clamp(targetD, -bound, bound);
            float aimS = MathX.Min(path.Length, s + 6f + p.Speed * 0.45f);
            Vector3 aim = path.WorldAt(aimS, MathX.Lerp(d, targetD, 0.9f));
            Vector2 to = MathX.XZ(aim) - p.Pos2;
            float err = MathX.WrapAngle(MathX.YawOf(to) - p.Yaw);
            float steer = MathX.Clamp(err * 2.6f - p.YawRate * 0.12f, -1f, 1f);

            // Corner speed: keep lateral g sane, braking in time for the tightest bend in braking distance (drifting, a
            // bend is taken half again as fast, with the handbrake held while the road is bending hard).
            float fwd = p.ForwardSpeed;
            targetSpeed = MathX.Min(targetSpeed, CornerSpeed(path, s, fwd) * (DriftBends ? 1.25f : 1f));
            bool drift = DriftBends && fwd > 15f && MathX.Abs(path.Sample(MathX.Min(path.Length, s + 3f)).Curvature) > 1f / 75f;
            // Side-on, a gang's rider or boss alongside: a short slide swings the tail into it (the tail-whip).
            _whipCool -= dt;
            if (sim.Def.SideOn && _whipCool <= 0f && fwd > 13f && SideSteer.Alongside(sim) != 0f) { _whipFor = 0.6f; _whipCool = 1.6f; }
            _whipFor -= dt;
            if (_whipFor > 0f) drift = true;
            float throttle = MathX.Clamp((targetSpeed - fwd) * 0.25f + 0.15f, 0f, 1f);
            float brake = fwd > targetSpeed + 3f ? MathX.Clamp((fwd - targetSpeed) * 0.12f, 0f, 1f) : 0f;
            if (brake > 0f) throttle = 0f;
            if (boost) _boostHold = 0.8f;
            _jabTimer -= dt;
            if (_jabTimer > 0f) { steer = _jabDir * 0.85f; throttle = 1f; brake = 0f; }
            _lastSteer = steer;
            cmd.Drive = new DriveInput { Throttle = drift ? MathX.Max(throttle, 0.6f) : throttle, Brake = drift ? 0f : brake, Steer = steer,
                                         Handbrake = drift, Boost = _boostHold > 0f && throttle > 0.2f && !drift };
            return cmd;
        }

        /// <summary>
        /// The fastest the robot can go now and still be down to each bend's speed by the time it gets there (9 m/s^2
        /// across in the bend, 9 m/s^2 of braking before it).
        /// </summary>
        public static float CornerSpeed(RoadPath path, float s, float speed)
        {
            const float lat = 9f, decel = 9f;
            float best = float.MaxValue;
            float reach = 24f + speed * speed / (2f * decel);
            for (float x = 0f; x <= reach && s + x <= path.Length; x += 4f)
            {
                float c = MathX.Abs(path.Sample(s + x).Curvature);
                if (c < 1e-4f) continue;
                float vc = lat / c;
                best = MathX.Min(best, MathX.Sqrt(vc + 2f * decel * MathX.Max(0f, x - 10f)));
            }
            return best;
        }

        private void ChoosePath(LevelSim sim)
        {
            var p = sim.Player;
            var track = sim.Track;
            float ms = p.Loc.MainS;
            if (_targetPath != 0)
            {
                var det = track.Paths[_targetPath];
                if (ms > det.LeaveMainS - 5f) _targetPath = 0;
                return;
            }
            for (int i = 1; i < track.Paths.Count; i++)
            {
                var det = track.Paths[i];
                bool want = Detours.Contains(det.Id);
                // At a barricade bypass, commit: smash through with a full Rush meter, else go round.
                if (det.Id.Contains("motel") && ms > det.JoinMainS - 10f && ms < det.JoinMainS + 25f)
                {
                    _ramBarricade = sim.Rush >= 0.5f;
                    if (!_ramBarricade) want = true;
                }
                if (want && ms > det.JoinMainS - 10f && ms < det.JoinMainS + 25f) { _targetPath = i; return; }
            }
        }
    }
}
