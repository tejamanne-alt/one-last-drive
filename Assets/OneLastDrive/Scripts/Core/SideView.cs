using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>How a level is filmed and driven.</summary>
    public enum ViewStyle
    {
        Chase,   // behind the car, the player steering
        Side,    // 2.5D: alongside the road, the road running across the screen, the wheel steered for the player
    }

    /// <summary>
    /// The wheel in a side-on (2.5D) level (owner, 30 Nov 2026: "make some levels 2.5D with same controls but without
    /// steering. Exactly the same as in the L2 Look art reference"). The player has the pedals, boost and drift; this
    /// holds the car in the right-hand lane through the bends, swings it for fuel and scrap near the lane, into the
    /// thick of a crowd of the dead near the lane, and round wrecks, brutes and bloaters. It turns no harder than a player's thumb may
    /// (VehicleBody.ThumbSteer), so a bend taken too fast runs wide into the verge and the fence unless the driver
    /// brakes or drifts. With DRIFT held it turns as a drift lets it and holds the nose inside the bend by the slip the
    /// bend needs, so the car slides round on its line ("this 2.5D also should have drift-able roads with curves").
    /// Two more on page 5 (docs/NINE_LEVELS.md, "Tail-whip"): with DRIFT pulled beside a gang's vehicle the nose turns
    /// away from it, so the tail swings across into it; and at a fuel stop under siege (LevelDef.Donut) DRIFT circles
    /// the car round the pumps.
    /// </summary>
    public sealed class SideSteer
    {
        public float Steer(LevelSim sim, DriveInput input)
        {
            var p = sim.Player;
            if (sim.Circling) return Circle(sim);
            var path = sim.Track.Paths[p.Loc.Path];
            float s = p.Loc.S, d = p.Loc.D, v = MathX.Max(0f, p.ForwardSpeed);
            float lane = sim.InPanelRun ? sim.Def.Panel.Lane(path) : path.HalfWidth * 0.45f;
            float targetD = lane;

            // Fuel and scrap a swerve away.
            float nearest = float.MaxValue;
            foreach (var k in sim.Pickups)
            {
                if (k.Collected || k.Hidden) continue;
                int h = -1;
                path.Project(MathX.XZ(k.Position), ref h, out float ks, out float kd);
                float ahead = ks - s;
                if (ahead < 3f || ahead > 45f || MathX.Abs(kd - lane) > 5.5f) continue;
                if (ahead < nearest) { nearest = ahead; targetD = kd; }
            }

            // Into the dead on the road: the player can't aim, so the wheel goes for the thick of a crowd near the lane.
            if (nearest == float.MaxValue)
            {
                float sum = 0f, weight = 0f;
                foreach (var z in sim.Zombies.All)
                {
                    if (!z.Alive || z.LatchSlot >= 0 || (z.Type != ZombieType.Shambler && z.Type != ZombieType.Runner)) continue;
                    int h = -1;
                    path.Project(z.Pos2, ref h, out float zs, out float zd);
                    float ahead = zs - s;
                    if (ahead < 5f || ahead > 32f || MathX.Abs(zd - lane) > 4.5f) continue;
                    float w = 1f - ahead / 40f;
                    sum += zd * w;
                    weight += w;
                }
                if (weight > 0f) targetD = MathX.Lerp(lane, sum / weight, 0.8f);
            }

            // Round anything solid in the way (looking further ahead than the gangs do: the wheel turns only as hard as a
            // thumb), and the brutes (they stop a car dead) and bloaters (they burst).
            if (p.Loc.Path == 0) targetD = sim.AvoidLine(p.Loc.MainS, targetD, v * 1.5f, p.Spec.HalfWidth, false);
            foreach (var z in sim.Zombies.All)
            {
                if (!z.Alive || (z.Type != ZombieType.Brute && z.Type != ZombieType.Bloater)) continue;
                int h = -1;
                path.Project(z.Pos2, ref h, out float zs, out float zd);
                float ahead = zs - s;
                if (ahead < -2f || ahead > 12f + v * 0.9f) continue;
                float half = z.Radius + p.Spec.HalfWidth + (z.Type == ZombieType.Bloater ? 3.5f : 1.4f);
                if (MathX.Abs(targetD - zd) < half) targetD = zd + (targetD >= zd ? half : -half);
            }
            float bound = path.HalfWidth + path.Shoulder - 1f;
            targetD = MathX.Clamp(targetD, -bound, bound);

            // Pure pursuit to a point ahead on the line.
            float aimS = MathX.Min(path.Length, s + 6f + v * 0.45f);
            Vector3 aim = path.WorldAt(aimS, MathX.Lerp(d, targetD, 0.9f));
            float want = MathX.YawOf(MathX.XZ(aim) - p.Pos2);
            if (p.Drifting || input.Handbrake)
            {
                // The slide's grip turns the car's path only about grip x slip a second, so a bend of curvature k at
                // speed v wants the nose k v / grip inside the way it is going.
                float k = path.Sample(MathX.Min(path.Length, s + 4f + v * 0.3f)).Curvature;
                float grip = MathX.Max(0.5f, p.Spec.DriftGrip * 0.8f);
                want += MathX.Clamp(k * v / grip, -0.75f, 0.75f);
            }
            // A whip (DRIFT pressed beside a rider, LevelSim.TailWhip) turns the nose away for its 0.4 s, so the tail
            // swings into the rider. Only then: held for as long as DRIFT was down, a rider coming alongside in a drifted
            // bend spun the car off the road (page 5, 10 Dec 2026).
            want -= sim.WhipSide * 0.6f;
            float err = MathX.WrapAngle(want - p.Yaw);
            float steer = MathX.Clamp(err * 2.6f - p.YawRate * 0.12f, -1f, 1f);
            // Facing well off the road (out of a fuel stop's circling, the wrong way round): full lock to turn back onto
            // it. A thumb's limit is for driving along it.
            if (MathX.Abs(err) > 0.8f) return steer;
            return steer * p.ThumbSteer(input.Handbrake);
        }

        /// <summary>
        /// Which side a gang's bike, buggy or boss is riding alongside, close enough for the tail to reach (1 right, -1
        /// left, 0 none): the nearest along the road, within a car's length or so of the car's middle.
        /// </summary>
        public static float Alongside(LevelSim sim)
        {
            var p = sim.Player;
            var path = sim.Track.Paths[p.Loc.Path];
            float s = p.Loc.S, d = p.Loc.D;
            float best = float.MaxValue, side = 0f;
            void Try(VehicleBody b)
            {
                int h = -1;
                path.Project(b.Pos2, ref h, out float bs, out float bd);
                float along = MathX.Abs(bs - s), across = bd - d;
                if (along > p.Spec.HalfLength + b.Spec.HalfLength + 1.5f || MathX.Abs(across) > 6.5f || MathX.Abs(across) < 0.5f) return;
                if (along < best) { best = along; side = MathX.Sign(across); }
            }
            foreach (var u in sim.Gangs.Units) if (u.Active) Try(u.Body);
            if (sim.Boss != null && !sim.Boss.Removed && !sim.Boss.Defeated) Try(sim.Boss.Body);
            return side;
        }

        /// <summary>
        /// Round the pumps of a fuel stop under siege, at the stop's radius, the way the car is already turning, the nose
        /// held inside the circle by the slip a drift that tight needs. Full lock: a thumb's limit is for the road.
        /// </summary>
        private static float Circle(LevelSim sim)
        {
            var p = sim.Player;
            var dn = sim.Def.Donut;
            var c3 = sim.Track.Main.WorldAt(dn.S, dn.D);
            var c = new Vector2(c3.X, c3.Z);
            Vector2 out_ = p.Pos2 - c;
            float r = MathX.Max(0.5f, out_.Length());
            out_ /= r;
            float turn = Vector2.Dot(c - p.Pos2, p.Right) >= 0f ? 1f : -1f;          // the pumps on the right: turning right
            var tangent = new Vector2(-out_.Y, out_.X) * -turn;                        // round the way it's turning
            if (Vector2.Dot(tangent, p.Forward) < 0f) tangent = -tangent;
            var aim = tangent - out_ * MathX.Clamp((r - dn.Radius) * 0.18f, -0.7f, 0.7f);
            float want = MathX.YawOf(aim);
            float grip = MathX.Max(0.5f, p.Spec.DriftGrip * 0.8f);
            want += turn * MathX.Clamp(MathX.Max(0f, p.ForwardSpeed) / (dn.Radius * grip), 0f, 0.9f);
            float err = MathX.WrapAngle(want - p.Yaw);
            return MathX.Clamp(err * 2.8f - p.YawRate * 0.1f, -1f, 1f);
        }
    }

    /// <summary>A bend in a road: where it starts and ends, its tightest point and which way it turns.</summary>
    public struct RoadBend
    {
        public float S0, S1, Apex;   // along the road
        public float Radius;         // at the apex, metres
        public float TurnDeg;        // signed, positive = right
    }

    public static class RoadBends
    {
        /// <summary>
        /// The bends of a road tighter than <paramref name="maxRadius"/> that turn at least <paramref name="minTurnDeg"/>
        /// in all: the side-on camera's cue to swing round for a better look (SideRig).
        /// </summary>
        public static List<RoadBend> Find(RoadPath path, float maxRadius = 180f, float minTurnDeg = 25f)
        {
            var bends = new List<RoadBend>();
            const float step = 2f;
            float k0 = 1f / maxRadius;
            float start = -1f, turn = 0f, apexK = 0f, apexS = 0f;
            int sign = 0;
            for (float s = 0f; s <= path.Length + step; s += step)
            {
                float k = s <= path.Length ? path.Sample(s).Curvature : 0f;
                int sg = k > k0 ? 1 : (k < -k0 ? -1 : 0);
                if (start >= 0f && sg != sign)
                {
                    if (MathX.Abs(turn) * MathX.Rad2Deg >= minTurnDeg)
                        bends.Add(new RoadBend { S0 = start, S1 = s, Apex = apexS, Radius = 1f / MathX.Max(1e-4f, apexK), TurnDeg = turn * MathX.Rad2Deg });
                    start = -1f;
                }
                if (sg != 0 && start < 0f) { start = s; turn = 0f; apexK = 0f; sign = sg; }
                if (start >= 0f)
                {
                    turn += k * step;
                    if (MathX.Abs(k) > apexK) { apexK = MathX.Abs(k); apexS = s; }
                }
            }
            return bends;
        }
    }
}
