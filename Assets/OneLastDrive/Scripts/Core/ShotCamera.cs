using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// Where each authored shot's camera stands and looks (ShotDef; docs/PAGES.md, "Camera shots"). DriveSession draws it and
    /// PlaythroughTests.EveryShotSeesTheCar checks it on every page, so a shot that loses the car fails a test, not a
    /// playtest (the Unity check of every shot, 12 Dec 2026, found five that did; the owner, 12 Dec 2026: "fix all the
    /// cars and all the levels").
    /// </summary>
    public static class ShotCamera
    {
        private const float Clear = 0.4f;   // the line from a fixed camera to the car clears the land and props by this
        /// <summary>The line to the car is checked from this far off it: a wall the car's nose is up against hides it from
        /// any camera beyond (page 3's toll, the last frames before the car breaks through).</summary>
        public const float Near = 6f;
        private const float Grass = 1.4f;   // the verges' tall grass, as a long lens sees it (Spot)

        /// <summary>
        /// Shots whose camera stands ahead of the car or at a fixed spot cut in and out. Eased along a line from behind the
        /// car, the camera flew through it and the car left the screen (page 3's long lens), and easing out of a far fixed
        /// camera swept the car across the screen (page 5's trackside): Unity check of 12 Dec 2026.
        /// </summary>
        public static bool Cuts(ShotKind k) => k == ShotKind.LookBack || k == ShotKind.LongLens || k == ShotKind.Trackside;

        /// <summary>
        /// Shots whose camera stands still at a spot by the road (Pose's fixed camera): nothing of the car's speed or its
        /// knocks moves it, so the frame gets none of the shutter's smear of a camera going by, nor its shake. (Boosting
        /// through page 3's long lens, the whole frame was ghosted, the poles doubled and the rain faint: the boost's
        /// blur from the middle of the frame; Unity lens136, 16 Dec 2026.)
        /// </summary>
        public static bool Stands(ShotKind k) => k == ShotKind.LongLens || k == ShotKind.Trackside;

        /// <summary>
        /// How many times narrower a lens of this vertical field (degrees) is than one of <paramref name="of"/> (the chase
        /// camera's 32 by default), 1 for any wider: what it draws at k times the distance stands as big on the screen.
        /// Anything sized or placed round the camera by its distance goes by this, not by metres alone (the rain, FitRain).
        /// </summary>
        public static float Lens(float vfov, float of = 32f) => MathF.Max(1f, MathF.Tan(of * 0.5f * MathF.PI / 180f) / MathF.Tan(vfov * 0.5f * MathF.PI / 180f));

        /// <summary>
        /// The scenery's reach and versions through this lens (SceneryView.Render, the preview): by how big a plant stands
        /// on the screen, past the side-on camera's 16 degrees, at most 3 times. Page 2's trackside camera through the bend,
        /// 90 m off with a 14-degree lens across, saw the car on a bare verge: the short grass round it was past its 56 m
        /// (Unity grass136, 16 Dec 2026). The reaches were judged in play for the chase and the side-on camera, so neither
        /// changes; past 3 times, a long lens would draw near versions out to kilometres.
        /// </summary>
        public static float SceneryLens(float vfov) => MathF.Min(3f, Lens(vfov, 16f));

        /// <summary>
        /// A fixed camera's spot (long lens, trackside), worked out once as its shot starts, for a car at
        /// <paramref name="mainS"/> doing <paramref name="speed"/> m/s.
        /// <list type="bullet">
        /// <item>A trackside camera stands at its marked spot (AtS, AtD, Height up), and so does a long lens given one.</item>
        /// <item>Any other long lens stands on the road ahead, as far as the car goes in the shot and 60 m more (at least
        /// 100 m), so the car is still far enough off at the end for the lens to hold all of it. It stood along the car's
        /// heading, which on a bend put it in a hillside: page 6's lens saw the car half under a rise (Unity check, 12 Dec
        /// 2026). Past a wall across the road it has to rise to see the car coming up to it: past page 3's toll it stood
        /// 15 m up, looking down on the road with no sky in the frame (Unity check, 16 Dec 2026), so that one is given a
        /// spot just behind the wall, which it then sees over from close by.</item>
        /// <item>Either rises until it sees the car over the land (<paramref name="land"/>) and everything standing on it,
        /// from anywhere across the road the car will drive in the shot: page 3's lens looked at the car through the toll's
        /// barricade of buses (the same check), and a car swerving for a gap in it would have gone behind one again.</item>
        /// </list>
        /// </summary>
        public static Vector3 Spot(LevelSim sim, ShotDef sh, float mainS, float speed, Func<float, float, float> land)
        {
            var main = sim.Track.Main;
            float run = MathX.Max(0f, speed) * sh.Seconds;
            bool marked = sh.Kind == ShotKind.Trackside || sh.AtS > 0f;
            float eyeS = marked ? sh.AtS : mainS + MathX.Max(100f, run + 60f);
            Vector3 eye = marked ? main.WorldAt(sh.AtS, sh.AtD, sh.Height) : main.WorldAt(eyeS, 0f, 1.6f);
            float lo = MathX.Min(mainS, eyeS), hi = MathX.Max(mainS + run, eyeS);
            var near = sim.NearbyObstacles(0.5f * (lo + hi), 0.5f * (hi - lo) + 30f);
            // The car's road through the shot every 6 m, in five lanes out to the verges (page 3's robot went round the
            // barricade 9 m off the middle).
            float need = eye.Y, edge = main.HalfWidth + main.Shoulder, wide = edge + 4f;
            // A long lens stands low, on the road: it sees the car on the road over the verges' tall grass too, which
            // stands 0.8 to 3 m past the shoulders and over a metre high. Across page 6's switchbacks, from the lower leg
            // to the car on the one above, it hid all of the car but its roof (preview, 16 Dec 2026). (Not for the car on
            // the verge, in the outer lanes: the grass would hide its wheels from any camera.)
            Func<float, float, float> seen = land;
            if (sh.Kind == ShotKind.LongLens)
            {
                int hint = -1;
                seen = (x, z) => land(x, z) + (main.Project(new Vector2(x, z), ref hint, out _, out float d)
                                               && MathX.Abs(d) > edge + 0.5f && MathX.Abs(d) < edge + 5f ? Grass : 0f);
            }
            // (Not from where the shot is already over: nearer than the lens can hold the car.)
            int steps = 2 + (int)(run / 6f);
            float over = Nearest(sh);
            for (int i = 0; i <= steps; i++)
                for (int lane = -2; lane <= 2; lane++)
                {
                    Vector3 car = main.WorldAt(mainS + run * i / steps, wide * lane / 2f, 0.7f);
                    if (Vector3.Distance(car, eye) >= over)
                        need = MathX.Max(need, Needed(car, eye, lane * lane <= 1 ? seen : land, near, Clear));
                }
            eye.Y = MathX.Min(need, eye.Y + 60f);
            return eye;
        }

        /// <summary>
        /// Whether a fixed camera's shot (long lens, trackside) is over before its seconds are: the car has come nearer
        /// than the camera's widest lens holds all of it. Boosting through page 3's toll as the prompt asks, faster than
        /// the robot, the car would reach the lens behind the barricade inside the shot's seconds (16 Dec 2026).
        /// </summary>
        public static bool Over(ShotDef sh, Vector3 spot, Vector3 car) => Vector3.Distance(spot, car) < Nearest(sh);

        /// <summary>The nearest a fixed camera holds the car's reach (2.6 m from its middle) inside 0.8 of its widest
        /// lens's half height: 31 m for a long lens. Any other shot follows the car and is never over early.</summary>
        private static float Nearest(ShotDef sh) => sh.Kind == ShotKind.LongLens || sh.Kind == ShotKind.Trackside
            ? 2.6f / (float)Math.Tan(0.4f * Widest(sh) * MathX.Deg2Rad) : 0f;

        /// <summary>A fixed camera's widest lens, vertical degrees: a long lens is 12 at most, a trackside camera its Fov.</summary>
        private static float Widest(ShotDef sh) => sh.Kind == ShotKind.LongLens ? 12f : sh.Fov;

        /// <summary>
        /// How high a camera standing over <paramref name="eye"/>'s place must be to see <paramref name="car"/> over the
        /// land and the props on it, with <paramref name="clear"/> to spare, from Near off the car. The land is smooth and
        /// is sampled every 3 m; a prop is met exactly, where the line enters and leaves its footprint (sampled, the line
        /// stepped over page 3's buses, 2 m deep). A post, pole or sign under a metre across can't hide a car and is let be
        /// (page 6's lens rose 2 m for a Route 66 shield's post).
        /// </summary>
        public static float Needed(Vector3 car, Vector3 eye, Func<float, float, float> land, List<Obstacle> near, float clear)
        {
            float len = Vector3.Distance(car, eye);
            float u0 = MathX.Min(1f, Near / MathX.Max(1f, len)), need = float.MinValue;
            int n = (int)(len / 3f) + 1;
            for (int j = 0; j <= n; j++)
            {
                float u = u0 + (1f - u0) * j / n;   // from the car (0) to the camera (1)
                Vector3 q = car + (eye - car) * u;
                need = Meet(need, car, u, land(q.X, q.Z) + clear);
            }
            Vector2 a = new Vector2(car.X, car.Z), d = new Vector2(eye.X, eye.Z) - a;
            foreach (var o in near)
            {
                if (o.Circle ? o.Radius < 0.5f : o.HalfX < 0.5f && o.HalfZ < 0.5f) continue;
                float ua = u0, ub = 1f;
                bool across;
                if (o.Circle)
                {
                    Vector2 m = a - o.Center;
                    float dd = Vector2.Dot(d, d), md = Vector2.Dot(m, d), disc = md * md - dd * (Vector2.Dot(m, m) - o.Radius * o.Radius);
                    across = dd > 1e-6f && disc >= 0f;
                    if (across)
                    {
                        float root = MathX.Sqrt(disc);
                        ua = MathX.Max(ua, (-md - root) / dd);
                        ub = MathX.Min(ub, (-md + root) / dd);
                    }
                }
                else
                {
                    var box = o.Box;
                    Vector2 p = a - box.Center;
                    across = Slab(Vector2.Dot(p, box.AxisX), Vector2.Dot(d, box.AxisX), box.HalfX, ref ua, ref ub)
                          && Slab(Vector2.Dot(p, box.AxisZ), Vector2.Dot(d, box.AxisZ), box.HalfZ, ref ua, ref ub);
                }
                if (!across || ua > ub) continue;
                float top = o.GroundY + o.Height + clear;
                need = Meet(Meet(need, car, ua, top), car, ub, top);
            }
            return need;
        }

        /// <summary>The camera height that clears <paramref name="top"/> a share <paramref name="u"/> of the way out.</summary>
        private static float Meet(float need, Vector3 car, float u, float top) => MathX.Max(need, car.Y + (top - car.Y) / MathX.Max(1e-3f, u));

        /// <summary>Narrows [ua, ub], the share of the line inside a box, by one of its axes.</summary>
        private static bool Slab(float p, float d, float half, ref float ua, ref float ub)
        {
            if (MathX.Abs(d) < 1e-6f) return MathX.Abs(p) <= half;
            float t0 = (-half - p) / d, t1 = (half - p) / d;
            ua = MathX.Max(ua, MathX.Min(t0, t1));
            ub = MathX.Min(ub, MathX.Max(t0, t1));
            return ua <= ub;
        }

        /// <summary>A point to look at that puts <paramref name="target"/> <paramref name="degrees"/> under the middle of the
        /// frame, as far off as the target.</summary>
        private static Vector3 Above(Vector3 eye, Vector3 target, float degrees)
        {
            Vector3 d = target - eye;
            float flat = MathX.Max(0.01f, MathX.Sqrt(d.X * d.X + d.Z * d.Z));
            float pitch = MathX.Atan2(d.Y, flat) + degrees * MathX.Deg2Rad;
            return eye + (new Vector3(d.X / flat, 0f, d.Z / flat) * MathX.Cos(pitch) + Vector3.UnitY * MathX.Sin(pitch)) * d.Length();
        }

        /// <summary>
        /// The camera of shot <paramref name="sh"/> a share <paramref name="k"/> of the way through it, for a car at
        /// <paramref name="car"/> heading <paramref name="yaw"/> (radians); <paramref name="spot"/> is a fixed camera's
        /// (Spot). The field of view is vertical, degrees. The car's heading is taken flat, so a shot doesn't tip with it
        /// over a crest.
        /// </summary>
        public static void Pose(ShotDef sh, Vector3 spot, float k, Vector3 car, float yaw, out Vector3 eye, out Vector3 look, out float fov)
        {
            Vector2 f2 = MathX.Forward(yaw), r2 = MathX.Right(yaw);
            Vector3 f = new Vector3(f2.X, 0f, f2.Y), r = new Vector3(r2.X, 0f, r2.Y), up = Vector3.UnitY;
            switch (sh.Kind)
            {
                case ShotKind.Drone:
                    eye = car + up * 24f - f * 7f + r * 5f; look = car + f * 5f; fov = 56f;
                    return;
                case ShotKind.Crane:
                    // From 4 m up, over the verge grass (from 1.5 m, then 3 m, it lost the car's wheels in it, Unity checks
                    // of 30 Nov 2026), rising to 11.5 m, tilting down with the car held 10 degrees under the middle of the
                    // frame and the road ahead above it. Aimed 12 m up the road all the way, the car slid off the bottom
                    // of page 1's frame for the shot's last third (Unity check, 12 Dec 2026).
                    eye = car - f * (10f - 4f * k) + up * (4f + 7.5f * k) + r * 3f; look = Above(eye, car + up * 0.7f, 10f); fov = 55f;
                    return;
                case ShotKind.LookBack:
                    eye = car + f * 9f + up * 1.6f + r * 1.5f; look = car - f * 8f + up; fov = 60f;
                    return;
                case ShotKind.LowSide:
                    // Low on the right, behind the rear wheel, up the road past both cars door to door (page 8's Choice).
                    // (Level with the front wheel at 0.6 m, the flank filled half the frame and the road ahead couldn't be
                    // read: Unity check, 1 Dec 2026. From 3 m back the car's tail was cut by the frame's edge: Unity check,
                    // 12 Dec 2026. The barrier on the right leaves no room to pull out sideways.)
                    eye = car + r * 4.2f + up * 1.3f - f * 6.5f; look = car + f * 10f + up * 0.9f; fov = 64f;
                    return;
                default:   // a fixed camera, turning to follow the car and closing in on it while it is far (ShotDef.Frame)
                    eye = spot; look = car + up * 0.8f;
                    float dist = Vector3.Distance(eye, look);
                    fov = MathX.Clamp(2f * (float)Math.Atan(0.5f * sh.Frame / MathX.Max(1f, dist)) * MathX.Rad2Deg, 2f, Widest(sh));
                    return;
            }
        }

        /// <summary>
        /// An outside comic panel's camera round the car (CutscenePlayer.Shot, and the preview's "shot"), for a car at
        /// <paramref name="mainS"/>, <paramref name="carD"/> across the main road, heading <paramref name="yaw"/>:
        /// "car_wide" 9.85 m off on its right and a little ahead, "car_rear" from behind and a little to the right.
        /// False for any other shot. On a bridge the game builds, its railing or truss at the road's edge, the camera
        /// stays on the deck, 0.7 m inside the edge as the Panel Run's does (PanelRunDef.Reach), and stands further
        /// ahead to keep its distance. From 9 m out, page 3's outro ("The Stallion limped across Missouri") looked at the
        /// car through the truss's bottom chord and a gusset plate, with the rail across its doors (preview, 15 Dec 2026).
        /// </summary>
        public static bool Comic(string shot, LevelDef def, float mainS, float carD, Vector3 car, float yaw,
                                 out Vector3 eye, out Vector3 look, out float fov)
        {
            Vector2 f2 = MathX.Forward(yaw), r2 = MathX.Right(yaw);
            Vector3 f = new Vector3(f2.X, 0f, f2.Y), r = new Vector3(r2.X, 0f, r2.Y), up = Vector3.UnitY;
            float side = shot == "car_wide" ? 9f : 2.5f;
            var main = def.Track.Main;
            foreach (var b in def.Bridges)
                if (b.Model == null && mainS >= b.S0 && mainS <= b.S1)
                    side = MathX.Min(side, MathX.Max(0.5f, main.HalfWidth + main.Shoulder - 0.7f - carD));
            switch (shot)
            {
                case "car_wide":
                    eye = car + r * side + f * (float)Math.Sqrt(97f - side * side) + up * 1.6f; look = car + up * 0.8f; fov = 42f;
                    return true;
                case "car_rear":
                    // From behind and a little above, the road running on ahead of the car.
                    eye = car - f * 9f + r * side + up * 2.2f; look = car + f * 6f + up * 0.8f; fov = 44f;
                    return true;
                default:
                    eye = look = car; fov = 45f;
                    return false;
            }
        }
    }
}
