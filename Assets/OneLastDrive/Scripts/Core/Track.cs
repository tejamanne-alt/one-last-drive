using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    public enum Surface { Asphalt, Shoulder, Dirt }

    /// <summary>A point on a road path: where it is and which way it runs.</summary>
    public struct RoadFrame
    {
        public Vector3 Position;   // centreline, y = road elevation
        public Vector2 Tangent;    // unit, along the road (xz)
        public Vector2 Right;      // unit, to the right of travel (xz)
        public float Yaw;
        public float Curvature;    // signed 1/m, positive = bending right
    }

    /// <summary>Where something is on the road network.</summary>
    public struct TrackLocation
    {
        public int Path;       // index into TrackNetwork.Paths
        public float S;        // distance along that path
        public float D;        // signed lateral offset, positive = right of travel
        public float MainS;    // equivalent distance along the main road (progress)
        public int Hint;       // sample index cache for fast re-projection
        public bool Valid;
    }

    /// <summary>A jump ramp (a plank over a wreck, a collapsed overpass slab).</summary>
    public sealed class Ramp
    {
        public int Path;
        public float S, D, Length, Height, HalfWidth;
    }

    /// <summary>
    /// One drivable road, stored as a dense centreline polyline sampled every couple of metres.
    /// Built from control points in the main road's (s, d) frame, so detours can be authored
    /// as "leave at 1300 m, swing 80 m right, rejoin at 1900 m".
    /// </summary>
    public sealed class RoadPath
    {
        public string Id;
        public float HalfWidth = 4.2f;       // asphalt half width
        public float Shoulder = 2.5f;        // gravel beyond the asphalt
        public float BoundsHalfWidth = 18f;  // hard limit from centreline (ditches, fences, rock)
        // Stretches where the limit is narrower (a bridge's deck, its parapets): x from, y to, z the half width there.
        public readonly List<Vector3> Narrows = new List<Vector3>();

        /// <summary>The hard limit from the centreline at s: BoundsHalfWidth, or a narrower stretch's (a bridge deck).</summary>
        public float BoundsAt(float s)
        {
            float b = BoundsHalfWidth;
            foreach (var n in Narrows) if (s >= n.X && s <= n.Y) b = MathX.Min(b, n.Z);
            return b;
        }
        public int Lanes = 2;
        public Surface PaveSurface = Surface.Asphalt;
        public bool IsDetour;
        public string Label;                 // shown on detour signs ("Dead Truck Stop")
        public float JoinMainS, LeaveMainS;  // for detours: where it leaves and rejoins the main road

        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<float> S = new List<float>();
        public readonly List<Vector2> Tangents = new List<Vector2>();
        public readonly List<float> MainS = new List<float>();
        public float Length;

        public int Count => Points.Count;

        public RoadFrame Sample(float s)
        {
            if (Points.Count < 2) return default;
            s = MathX.Clamp(s, 0f, Length);
            int i = IndexAt(s);
            float s0 = S[i], s1 = S[i + 1];
            float t = s1 > s0 ? (s - s0) / (s1 - s0) : 0f;
            Vector3 p = Vector3.Lerp(Points[i], Points[i + 1], t);
            Vector2 tan = MathX.SafeNormalize(Vector2.Lerp(Tangents[i], Tangents[i + 1], t), Tangents[i]);
            var f = new RoadFrame
            {
                Position = p,
                Tangent = tan,
                Right = new Vector2(tan.Y, -tan.X),
                Yaw = MathX.YawOf(tan),
            };
            int j = Math.Min(i + 2, Points.Count - 1);
            int k = Math.Max(i - 1, 0);
            float ds = S[j] - S[k];
            if (ds > 0.01f)
            {
                float dyaw = MathX.WrapAngle(MathX.YawOf(Tangents[j]) - MathX.YawOf(Tangents[k]));
                f.Curvature = dyaw / ds;
            }
            return f;
        }

        /// <summary>The centreline's height at distance s (cheaper than Sample).</summary>
        public float HeightAt(float s)
        {
            if (Points.Count < 2) return Points.Count == 1 ? Points[0].Y : 0f;
            s = MathX.Clamp(s, 0f, Length);
            int i = IndexAt(s);
            float s0 = S[i], s1 = S[i + 1];
            float t = s1 > s0 ? (s - s0) / (s1 - s0) : 0f;
            return MathX.Lerp(Points[i].Y, Points[i + 1].Y, t);
        }

        /// <summary>The road's rise per metre along +s at s (positive climbing), over 4 m so the 2 m samples don't step it.</summary>
        public float Grade(float s) => (HeightAt(s + 2f) - HeightAt(s - 2f)) * 0.25f;

        /// <summary>
        /// How fast the grade changes at s, 1/m: negative over a crest, positive in a dip. Over 8 m, so the samples'
        /// corners don't count. A car leaves the road over a crest where this times its speed squared is below -g.
        /// </summary>
        public float VerticalBend(float s) => (HeightAt(s + 4f) - 2f * HeightAt(s) + HeightAt(s - 4f)) * (1f / 16f);

        public float MainSAt(float s)
        {
            if (!IsDetour) return s;
            if (Points.Count < 2) return JoinMainS;
            int i = IndexAt(MathX.Clamp(s, 0f, Length));
            float t = S[i + 1] > S[i] ? (s - S[i]) / (S[i + 1] - S[i]) : 0f;
            return MathX.Lerp(MainS[i], MainS[i + 1], t);
        }

        public Vector3 WorldAt(float s, float d, float lift = 0f)
        {
            RoadFrame f = Sample(s);
            return new Vector3(f.Position.X + f.Right.X * d, f.Position.Y + lift, f.Position.Z + f.Right.Y * d);
        }

        /// <summary>Index of the segment containing distance s (binary search).</summary>
        public int IndexAt(float s)
        {
            int lo = 0, hi = S.Count - 2;
            if (hi < 0) return 0;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (S[mid] <= s) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        /// <summary>
        /// Projects a world point onto the centreline. Uses the hint for a local walk, falling back
        /// to a coarse global search. Returns false if the point is past either end of the path.
        /// </summary>
        public bool Project(Vector2 p, ref int hint, out float s, out float d)
        {
            int n = Points.Count;
            s = 0f; d = 0f;
            if (n < 2) return false;
            if (hint < 0 || hint >= n - 1 || DistSqToSegment(p, hint) > 900f)
                hint = CoarseNearest(p);

            // Walk downhill on distance.
            float best = DistSqToSegment(p, hint);
            for (int guard = 0; guard < 4096; guard++)
            {
                bool moved = false;
                if (hint + 1 < n - 1)
                {
                    float f = DistSqToSegment(p, hint + 1);
                    if (f < best) { best = f; hint++; moved = true; }
                }
                if (!moved && hint - 1 >= 0)
                {
                    float b = DistSqToSegment(p, hint - 1);
                    if (b < best) { best = b; hint--; moved = true; }
                }
                if (!moved) break;
            }

            Vector2 a = new Vector2(Points[hint].X, Points[hint].Z);
            Vector2 c = new Vector2(Points[hint + 1].X, Points[hint + 1].Z);
            Vector2 ab = c - a;
            float len2 = ab.LengthSquared();
            float tRaw = len2 > 1e-6f ? Vector2.Dot(p - a, ab) / len2 : 0f;
            float t = MathX.Clamp01(tRaw);
            Vector2 q = a + ab * t;
            s = S[hint] + (S[hint + 1] - S[hint]) * t;
            Vector2 tan = MathX.SafeNormalize(ab, Tangents[hint]);
            Vector2 right = new Vector2(tan.Y, -tan.X);
            d = Vector2.Dot(p - q, right);
            if (hint == 0 && tRaw < 0f) { s = tRaw * MathX.Sqrt(len2); return false; }
            if (hint == n - 2 && tRaw > 1f) { s = Length + (tRaw - 1f) * MathX.Sqrt(len2); return false; }
            return true;
        }

        private float DistSqToSegment(Vector2 p, int i)
        {
            Vector2 a = new Vector2(Points[i].X, Points[i].Z);
            Vector2 b = new Vector2(Points[i + 1].X, Points[i + 1].Z);
            Vector2 ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-6f ? MathX.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.DistanceSquared(p, a + ab * t);
        }

        private int CoarseNearest(Vector2 p)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < Points.Count - 1; i += 8)
            {
                float dd = Vector2.DistanceSquared(p, new Vector2(Points[i].X, Points[i].Z));
                if (dd < bestD) { bestD = dd; best = i; }
            }
            return MathX.Clamp(best, 0, Points.Count - 2);
        }

        /// <summary>Fills the cumulative distance and tangent tables after Points is set.</summary>
        public void Finish()
        {
            S.Clear();
            Tangents.Clear();
            float acc = 0f;
            for (int i = 0; i < Points.Count; i++)
            {
                if (i > 0)
                {
                    Vector3 dp = Points[i] - Points[i - 1];
                    acc += MathX.Sqrt(dp.X * dp.X + dp.Z * dp.Z);
                }
                S.Add(acc);
            }
            Length = acc;
            for (int i = 0; i < Points.Count; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(Points.Count - 1, i + 1);
                Vector2 t = new Vector2(Points[b].X - Points[a].X, Points[b].Z - Points[a].Z);
                Tangents.Add(MathX.SafeNormalize(t, new Vector2(0, 1)));
            }
            if (MainS.Count != Points.Count)
            {
                MainS.Clear();
                for (int i = 0; i < Points.Count; i++) MainS.Add(IsDetour ? MathX.Lerp(JoinMainS, LeaveMainS, S[i] / Math.Max(1f, Length)) : S[i]);
            }
        }
    }

    /// <summary>
    /// Builds the main road with turtle steps (straight, curve, hill), the way a level designer
    /// describes a stretch of Route 66: "straight 300, sweep left 20 degrees over 400 m, climb 6 m".
    /// </summary>
    public sealed class RoadBuilder
    {
        private readonly RoadPath _path;
        private Vector2 _pos;
        private float _yaw;
        private float _s;
        private readonly List<Vector2> _elevKeys = new List<Vector2>(); // (s, y)
        private readonly float _spacing;

        public RoadBuilder(string id, Vector2 start, float yawDeg, float startElevation = 0f, float spacing = 2f)
        {
            _path = new RoadPath { Id = id };
            _pos = start;
            _yaw = yawDeg * MathX.Deg2Rad;
            _spacing = spacing;
            _elevKeys.Add(new Vector2(0f, startElevation));
            _path.Points.Add(new Vector3(start.X, 0f, start.Y));
        }

        public RoadPath Path => _path;
        public float CurrentS => _s;

        public RoadBuilder Straight(float length)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(length / _spacing));
            float step = length / steps;
            for (int i = 0; i < steps; i++) Advance(step, 0f);
            return this;
        }

        /// <summary>
        /// A bend of <paramref name="angleDeg"/> degrees (positive = right) on a circle of <paramref name="radius"/> metres:
        /// the way a corner is described ("a 90 degree left on a 35 m radius"). Under about 60 m it wants the brakes
        /// or a drift (owner, 30 Nov 2026: "have some steep corners ... great for drifting").
        /// </summary>
        public RoadBuilder Bend(float angleDeg, float radius) => Curve(angleDeg, MathX.Abs(angleDeg) * MathX.Deg2Rad * radius);

        /// <summary>Curve by angle (degrees, positive = right) along an arc of the given length.</summary>
        public RoadBuilder Curve(float angleDeg, float length)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(length / _spacing));
            float step = length / steps;
            float dYaw = angleDeg * MathX.Deg2Rad / steps;
            for (int i = 0; i < steps; i++) Advance(step, dYaw);
            return this;
        }

        /// <summary>Gentle S-bends: a sum of a few sine wiggles with the given amplitude in degrees.</summary>
        public RoadBuilder Meander(float length, float amplitudeDeg, float wavelength, int seed)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(length / _spacing));
            float step = length / steps;
            float baseYaw = _yaw;
            float startS = _s;
            for (int i = 0; i < steps; i++)
            {
                float u = (_s - startS) / wavelength;
                float target = baseYaw + amplitudeDeg * MathX.Deg2Rad * Noise.Fbm1D(u, seed, 2);
                Advance(step, MathX.WrapAngle(target - _yaw) * 0.25f);
            }
            return this;
        }

        /// <summary>Sets the road elevation reached at the end of the next stretch (call before the stretch).</summary>
        public RoadBuilder ElevationAt(float s, float y)
        {
            _elevKeys.Add(new Vector2(s, y));
            return this;
        }

        private void Advance(float step, float dYaw)
        {
            _yaw += dYaw * 0.5f;
            _pos += MathX.Forward(_yaw) * step;
            _yaw += dYaw * 0.5f;
            _s += step;
            _path.Points.Add(new Vector3(_pos.X, 0f, _pos.Y));
        }

        public RoadPath Build()
        {
            _path.Finish();
            ApplyElevation(_path, _elevKeys);
            return _path;
        }

        public static void ApplyElevation(RoadPath path, List<Vector2> keys)
        {
            keys.Sort((a, b) => a.X.CompareTo(b.X));
            for (int i = 0; i < path.Points.Count; i++)
            {
                float s = path.S[i];
                float y = Elevation(keys, s);
                Vector3 p = path.Points[i];
                path.Points[i] = new Vector3(p.X, y, p.Z);
            }
        }

        /// <summary>
        /// The road's height through its keys: a smooth curve that runs straight on through a key on a climb or a
        /// descent and levels off only at a key that is a top or a bottom (a monotone cubic, Fritsch and Carlson), so a
        /// long climb laid out in steps climbs smoothly instead of resting at every step (it eased to level at every key
        /// before; owner, 30 Nov 2026: "uphill, downhill"). Level at the first and last keys; never overshoots a key.
        /// </summary>
        private static float Elevation(List<Vector2> keys, float s)
        {
            if (keys.Count == 0) return 0f;
            if (s <= keys[0].X) return keys[0].Y;
            for (int i = 0; i < keys.Count - 1; i++)
            {
                if (s <= keys[i + 1].X)
                {
                    float h = keys[i + 1].X - keys[i].X;
                    if (h < 1e-3f) return keys[i + 1].Y;
                    float t = (s - keys[i].X) / h, t2 = t * t, t3 = t2 * t;
                    float m0 = KeySlope(keys, i) * h, m1 = KeySlope(keys, i + 1) * h;
                    return (2f * t3 - 3f * t2 + 1f) * keys[i].Y + (t3 - 2f * t2 + t) * m0
                         + (-2f * t3 + 3f * t2) * keys[i + 1].Y + (t3 - t2) * m1;
                }
            }
            return keys[keys.Count - 1].Y;
        }

        /// <summary>The curve's slope at key k (rise per metre): level at the ends and at tops and bottoms.</summary>
        private static float KeySlope(List<Vector2> keys, int k)
        {
            if (k <= 0 || k >= keys.Count - 1) return 0f;
            float h0 = keys[k].X - keys[k - 1].X, h1 = keys[k + 1].X - keys[k].X;
            if (h0 < 1e-3f || h1 < 1e-3f) return 0f;
            float d0 = (keys[k].Y - keys[k - 1].Y) / h0, d1 = (keys[k + 1].Y - keys[k].Y) / h1;
            if (d0 * d1 <= 0f) return 0f;
            return 3f * (h0 + h1) / ((2f * h1 + h0) / d0 + (h1 + 2f * h0) / d1);
        }
    }

    /// <summary>The main road plus its detours, with ground height and the drivable corridor.</summary>
    public sealed class TrackNetwork
    {
        public readonly List<RoadPath> Paths = new List<RoadPath>();
        public readonly List<Ramp> Ramps = new List<Ramp>();
        public int TerrainSeed = 7;
        public float OffroadBumpiness = 0.18f;
        public float ScenicHillHeight = 18f;

        public RoadPath Main => Paths[0];

        public void AddMain(RoadPath main)
        {
            Paths.Insert(0, main);
        }

        /// <summary>
        /// Adds a detour from control points given in the main road's (s, d) frame. The first and
        /// last points should sit on the main road (d = 0) so the detour joins cleanly.
        /// </summary>
        public RoadPath AddDetour(string id, string label, IList<Vector2> mainSD, float halfWidth = 3.4f, Surface surface = Surface.Asphalt, float spacing = 2f)
        {
            var path = new RoadPath { Id = id, Label = label, IsDetour = true, HalfWidth = halfWidth, PaveSurface = surface, Shoulder = 1.5f, BoundsHalfWidth = halfWidth + 9f, Lanes = 1 };
            var world = new List<Vector2>();
            foreach (var sd in mainSD)
            {
                Vector3 w = Main.WorldAt(sd.X, sd.Y);
                world.Add(new Vector2(w.X, w.Z));
            }
            // Catmull-Rom through the control points, resampled at even spacing.
            var dense = new List<Vector2>();
            for (int i = 0; i < world.Count - 1; i++)
            {
                Vector2 p0 = world[Math.Max(0, i - 1)], p1 = world[i], p2 = world[i + 1], p3 = world[Math.Min(world.Count - 1, i + 2)];
                int steps = Math.Max(2, (int)(Vector2.Distance(p1, p2) / 0.5f));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    dense.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            dense.Add(world[world.Count - 1]);
            float acc = 0f, next = 0f;
            path.Points.Add(new Vector3(dense[0].X, 0, dense[0].Y));
            for (int i = 1; i < dense.Count; i++)
            {
                acc += Vector2.Distance(dense[i], dense[i - 1]);
                if (acc >= next + spacing || i == dense.Count - 1)
                {
                    path.Points.Add(new Vector3(dense[i].X, 0, dense[i].Y));
                    next = acc;
                }
            }
            path.JoinMainS = mainSD[0].X;
            path.LeaveMainS = mainSD[mainSD.Count - 1].X;
            path.Finish();
            // Elevation and main-road progress come from projecting each sample onto the main road.
            path.MainS.Clear();
            int hint = Main.IndexAt(path.JoinMainS);
            for (int i = 0; i < path.Points.Count; i++)
            {
                Vector3 p = path.Points[i];
                Main.Project(new Vector2(p.X, p.Z), ref hint, out float ms, out _);
                ms = MathX.Clamp(ms, 0f, Main.Length);
                path.MainS.Add(ms);
                path.Points[i] = new Vector3(p.X, Main.Sample(ms).Position.Y, p.Z);
            }
            // Keep main progress monotonic along the detour.
            for (int i = 1; i < path.MainS.Count; i++)
                if (path.MainS[i] < path.MainS[i - 1]) path.MainS[i] = path.MainS[i - 1];
            Paths.Add(path);
            return path;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Finds the road a point belongs to: the path whose corridor it is deepest inside.</summary>
        public TrackLocation Locate(Vector2 p, TrackLocation previous)
        {
            TrackLocation best = default;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Paths.Count; i++)
            {
                RoadPath path = Paths[i];
                // Skip detours we are nowhere near (cheap rejection on main progress).
                if (path.IsDetour && previous.Valid)
                {
                    if (previous.MainS < path.JoinMainS - 120f || previous.MainS > path.LeaveMainS + 120f) continue;
                }
                int hint = (previous.Valid && previous.Path == i) ? previous.Hint : -1;
                bool inside = path.Project(p, ref hint, out float s, out float d);
                float score = MathX.Abs(d) / path.BoundsHalfWidth;
                if (!inside) score += 10f;
                if (path.IsDetour) score += 0.02f; // prefer the main road where corridors overlap
                if (score < bestScore)
                {
                    bestScore = score;
                    best = new TrackLocation { Path = i, S = s, D = d, Hint = hint, Valid = true, MainS = path.MainSAt(s) };
                }
            }
            return best;
        }

        public Surface SurfaceAt(TrackLocation loc)
        {
            if (!loc.Valid) return Surface.Dirt;
            RoadPath path = Paths[loc.Path];
            float ad = MathX.Abs(loc.D);
            if (ad <= path.HalfWidth) return path.PaveSurface;
            if (ad <= path.HalfWidth + path.Shoulder) return Surface.Shoulder;
            // Inside another path's pavement counts as that pavement (junctions).
            return Surface.Dirt;
        }

        /// <summary>Ground height for driving: road elevation, plus ramps, plus bumps off the road.</summary>
        public float GroundHeight(Vector2 p, TrackLocation loc)
        {
            if (!loc.Valid) return 0f;
            RoadPath path = Paths[loc.Path];
            float baseY = path.Sample(loc.S).Position.Y;
            float ad = MathX.Abs(loc.D);
            float edge = path.HalfWidth + path.Shoulder;
            float y = baseY;
            if (ad > edge)
            {
                float k = MathX.SmoothStep(edge, edge + 4f, ad);
                y += k * (OffroadBumpiness * Noise.Value2D(p.X * 0.35f, p.Y * 0.35f, TerrainSeed) - 0.15f);
            }
            for (int i = 0; i < Ramps.Count; i++)
            {
                Ramp r = Ramps[i];
                if (r.Path != loc.Path) continue;
                float u = loc.S - r.S;
                if (u < 0f || u > r.Length) continue;
                if (MathX.Abs(loc.D - r.D) > r.HalfWidth) continue;
                y = MathX.Max(y, baseY + r.Height * (u / r.Length));
            }
            return y;
        }

        /// <summary>
        /// The ground a prop stands on, as the game draws it: the road's surface on the road and its shoulders,
        /// <paramref name="landHeight"/> (the land, which beside one stretch of road is the simulation's terrain, and
        /// between a switchback's legs climbs smoothly from one to the other) beyond.
        /// </summary>
        public float PropGround(Vector2 p, Func<float, float, float> landHeight)
        {
            var loc = Locate(p, default);
            if (!loc.Valid) return landHeight(p.X, p.Y);
            var path = Paths[loc.Path];
            if (Math.Abs(loc.D) <= path.HalfWidth + path.Shoulder) return GroundHeight(p, loc);
            return landHeight(p.X, p.Y);
        }

        /// <summary>
        /// Scenery height for terrain far from the road (the car never drives there). Rises into
        /// low hills with distance so the horizon is not a flat plate.
        /// </summary>
        public float TerrainHeight(Vector2 p, TrackLocation loc)
        {
            if (!loc.Valid) return 0f;
            RoadPath path = Paths[loc.Path];
            float baseY = path.Sample(loc.S).Position.Y;
            float ad = MathX.Abs(loc.D);
            float edge = path.HalfWidth + path.Shoulder;
            if (ad <= edge) return baseY - 0.05f;
            float near = MathX.SmoothStep(edge, edge + 4f, ad) * (OffroadBumpiness * Noise.Value2D(p.X * 0.35f, p.Y * 0.35f, TerrainSeed) - 0.15f);
            float far = MathX.SmoothStep(path.BoundsHalfWidth + 6f, path.BoundsHalfWidth + 140f, ad);
            float hills = far * ScenicHillHeight * (0.55f + 0.45f * Noise.Value2D(p.X * 0.006f, p.Y * 0.006f, TerrainSeed + 3));
            return baseY + near + hills - far * 1.5f;
        }

        /// <summary>
        /// How far outside the drivable corridor a point is (0 when inside), and the direction to
        /// push it back. The corridor is the union of every path's bounds.
        /// </summary>
        public float CorridorPenetration(Vector2 p, TrackLocation loc, out Vector2 pushDir)
        {
            pushDir = Vector2.Zero;
            if (!loc.Valid) return 0f;
            float bestPen = float.MaxValue;
            for (int i = 0; i < Paths.Count; i++)
            {
                RoadPath path = Paths[i];
                if (path.IsDetour && (loc.MainS < path.JoinMainS - 60f || loc.MainS > path.LeaveMainS + 60f)) continue;
                int hint = (loc.Path == i) ? loc.Hint : -1;
                bool inside = path.Project(p, ref hint, out float s, out float d);
                float pen;
                Vector2 dir;
                RoadFrame f = path.Sample(MathX.Clamp(s, 0f, path.Length));
                if (!inside)
                {
                    // Past an end of the path: the main road's start is a wall, its end is open (level end).
                    if (path.IsDetour) continue;
                    if (s < 0f) { pen = -s; dir = f.Tangent; }
                    else { pen = 0f; dir = Vector2.Zero; }
                    float lat = MathX.Abs(d) - path.BoundsAt(s);
                    if (lat > pen) { pen = lat; dir = -MathX.Sign(d) * f.Right; }
                }
                else
                {
                    pen = MathX.Abs(d) - path.BoundsAt(s);
                    dir = -MathX.Sign(d) * f.Right;
                }
                if (pen < bestPen) { bestPen = pen; pushDir = dir; }
            }
            return bestPen > 0f && bestPen < float.MaxValue ? bestPen : 0f;
        }
    }
}
