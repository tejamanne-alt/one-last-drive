using System.Collections.Generic;
using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The side-on (2.5D) camera, framed as the L2 colour script frames its car (owner, 30 Nov 2026: "make some levels
    /// 2.5D with same controls but without steering. Exactly the same as in the L2 Look art reference ... make the
    /// cinematic camera views when there are curves and when drifting"). Three shots, blended:
    /// <list type="bullet">
    /// <item>Alongside, on the straights: a long lens from the right of the road a little above the car, the road running
    /// across the frame, the car in the lower middle going left to right with the country and the sky behind it. It
    /// stands a little ahead of the car, more so with speed, so there's road to see coming.</item>
    /// <item>Trackside, through a bend (RoadBends): it cranes up on the camera's side of the bend's apex (inside a right
    /// bend, outside a left one) and turns to follow the car in, round and out, zooming to hold its size, so the bend's
    /// shape reads before the car is in it.</item>
    /// <item>Sliding: low and close at the car's front quarter, looking back at it sideways on, the frame tipped into the
    /// slide.</item>
    /// </list>
    /// It hands ChaseCamera a pose; the fixed shots, the shake and the foliage's sightline cut stay ChaseCamera's.
    /// </summary>
    public sealed class SideRig
    {
        // As L1 puts its camera, "low at the side of the road, level with the car's door handles": the horizon near the
        // middle of the frame with the sky above, as the L2 frames have it (from 2.1 m the Unity check of 30 Nov 2026
        // found the horizon high, little sky, and the near grass filling the bottom third).
        public float Distance = 21f;      // alongside: from the car's lane, metres
        public float Height = 1.4f;       // above the road
        public float HFov = 34f;          // across the screen, degrees, standing still (wider with speed)
        public float CarLow = 0.33f;      // the car's wheels, share of the screen height up from the bottom
        public float CarShare = 0.30f;    // trackside: the car's length as a share of the screen width

        private readonly TrackNetwork _track;
        private readonly List<RoadBend> _bends;
        private readonly System.Func<float, float, float> _land;
        private LevelSim _sim;
        private float _wBend, _wDrift, _hfov = -1f, _roll;
        private int _hint = -1, _hintPath = -1;
        private bool _fresh = true;

        public SideRig(TrackNetwork track, System.Func<float, float, float> landHeight)
        {
            _track = track;
            _land = landHeight;
            _bends = RoadBends.Find(track.Main);
        }

        public void Bind(LevelSim sim) { _sim = sim; _fresh = true; _hintPath = -1; }

        /// <summary>Starts the next pose where it is, without easing in from the last one (a restart, a cut).</summary>
        public void Reset() { _fresh = true; }

        /// <summary>This frame's camera: where it stands, what it looks at, its field of view across, and its roll.</summary>
        /// <remarks>
        /// No smoothing of where it stands: each shot moves continuously with the car (or stands still), and the shots
        /// cross-fade by their weights, so the camera never jumps; smoothing a pose that follows a car at 30 m/s only
        /// left it trailing metres behind.
        /// </remarks>
        public void Pose(Transform car, float aspect, float dt, out Vector3 pos, out Vector3 look, out float hfov, out float roll)
        {
            var body = _sim.Player;
            var road = _track.Paths[body.Loc.Path];
            Vector3 carPos = car.position;
            if (body.Loc.Path != _hintPath) { _hint = -1; _hintPath = body.Loc.Path; }
            Along(road, carPos, ref _hint, out float s, out float d);
            float speed = Mathf.Max(0f, body.ForwardSpeed);
            aspect = aspect > 0.1f ? aspect : 16f / 9f;
            int side = _sim.CameraSide;   // the camera's side of the road (the L2 frames: the right, the car going left to right)

            // Alongside: square to the road a little ahead of the car, so the car sits a little behind the middle (a
            // tenth of the half-width standing, a quarter at speed: the L2 frames keep it near the middle) with the
            // road it's going to ahead of it; its wheels CarLow up.
            float speed01 = Mathf.Clamp01(speed / 50f);
            float railFov = HFov + speed01 * 10f;
            Rail(road, s, d, side, Distance, Height, railFov, 0.1f + 0.15f * speed01, CarLow, aspect, carPos, _land,
                 out Vector3 railPos, out Vector3 railLook);

            // Trackside through a bend: on the camera's side of its apex, weighted in ahead of the bend and out after
            // it; back-to-back bends share the camera between their spots by their weights.
            float wantBend = 0f, wsum = 0f;
            Vector3 bendSum = Vector3.zero;
            foreach (var b in _bends)
            {
                if (s < b.S0 - 50f || s > b.S1 + 30f) continue;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(b.S0 - 50f, b.S0 - 12f, s))
                        * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(b.S1 + 4f, b.S1 + 30f, s)));
                if (w <= 0f) continue;
                var af = road.Sample(b.Apex);
                var aRight = new Vector3(af.Right.X, 0f, af.Right.Y) * side;
                // When the camera's side is the bend's inside, stand back from the road by under the radius.
                float off = b.TurnDeg * side > 0f ? Mathf.Clamp(b.Radius * 0.6f, 9f, 22f) : 16f + b.Radius * 0.1f;
                var at = Conv.V(road.WorldAt(b.Apex, 0f)) + aRight * off;
                at.y = Mathf.Max(at.y + 4.5f + b.Radius * 0.04f, Ground(at) + 2f);
                bendSum += at * w;
                wsum += w;
                wantBend = Mathf.Max(wantBend, w);
            }
            Vector3 bendPos = wsum > 0f ? bendSum / wsum : railPos;
            float bendDist = Vector3.Distance(bendPos, carPos);
            float bendFov = Mathf.Clamp(2f * Mathf.Atan(4.8f / (2f * CarShare * Mathf.Max(1f, bendDist))) * Mathf.Rad2Deg, 14f, 62f);
            Vector3 bendLook = carPos + Vector3.up * 0.7f;

            // Sliding: ahead of the car on the camera's side of where it's going, low, looking back at it.
            bool sliding = body.Drifting && Mathf.Abs(body.SlipAngle) > 0.18f && body.Grounded;
            var travel = body.Speed > 2f ? new Vector3(body.Velocity.X, 0f, body.Velocity.Y).normalized : car.forward;
            var travelRight = new Vector3(travel.z, 0f, -travel.x) * side;
            Vector3 driftPos = carPos + travel * 7.5f + travelRight * 5f + Vector3.up * 1.1f;
            driftPos.y = Mathf.Max(driftPos.y, Ground(driftPos) + 0.7f);
            Vector3 driftLook = carPos + Vector3.up * 0.6f - travel * 1.2f;
            const float driftFov = 58f;

            if (_fresh) { _wBend = wantBend; _wDrift = sliding ? 1f : 0f; _hfov = -1f; _roll = 0f; _fresh = false; }
            _wBend = Mathf.MoveTowards(_wBend, wantBend, dt * 1.6f);
            _wDrift = Mathf.MoveTowards(_wDrift, sliding ? 1f : 0f, dt * (sliding ? 2.5f : 1.2f));
            float kb = Mathf.SmoothStep(0f, 1f, _wBend), kd = Mathf.SmoothStep(0f, 1f, _wDrift);

            pos = Vector3.Lerp(Vector3.Lerp(railPos, bendPos, kb), driftPos, kd);
            pos.y = Mathf.Max(pos.y, Ground(pos) + 0.6f);
            look = Vector3.Lerp(Vector3.Lerp(railLook, bendLook, kb), driftLook, kd);
            float wantFov = Mathf.Lerp(Mathf.Lerp(railFov, bendFov, kb), driftFov, kd);
            _hfov = _hfov < 0f ? wantFov : Mathf.Lerp(_hfov, wantFov, 1f - Mathf.Exp(-6f * dt));
            hfov = _hfov;
            // The frame tips into the slide by how hard the car is turning, and eases over to the other side when the slide
            // changes direction (an S-bend). It flipped from one side to the other in a frame whenever the yaw rate crossed
            // zero, at every change of direction and as a slide straightened out (owner, 11 Dec 2026: "It should be smooth
            // and realistic").
            _roll = Mathf.Lerp(_roll, -7f * kd * Mathf.Clamp(body.YawRate * 3f, -1f, 1f), 1f - Mathf.Exp(-5f * dt));
            roll = _roll;
        }

        private float Ground(Vector3 p) => _land != null ? _land(p.x, p.z) : p.y - 10f;

        /// <summary>
        /// Where the car is drawn on <paramref name="road"/>, along it and across. The side-on cameras frame the car as it is
        /// drawn, between the last two 60 Hz steps (DriveSession), not where the latest step put it: standing at the latest
        /// step, the camera moved a whole step whenever a frame ran a step, and none in a frame that ran none, while the car
        /// moved by the frame's time, so a frame a few milliseconds long or short jumped the car up to a step (0.8 m at
        /// 170 km/h) forward or back across the screen and the background stuttered (owner, 11 Dec 2026: "When the car is in
        /// motion, it is juggling to left and right. Even when the car is jumping from the up hill").
        /// </summary>
        public static void Along(RoadPath road, Vector3 car, ref int hint, out float s, out float d) =>
            road.Project(new System.Numerics.Vector2(car.x, car.z), ref hint, out s, out d);

        /// <summary>
        /// A camera square to the road beside the car, the side-on shot (and the Panel Run's, PanelRig).
        /// <paramref name="distance"/> metres off the car's lane on <paramref name="side"/> (1 the right, -1 the left),
        /// <paramref name="height"/> above the road (and clear of the ground), <paramref name="hfov"/> degrees across the
        /// screen. It stands <paramref name="lead"/> of the view's half-width ahead of the car, so the car sits that far
        /// behind the middle with the road it's going to ahead of it, and it pitches so the car's wheels sit
        /// <paramref name="carLow"/> of the screen height up from the bottom.
        /// </summary>
        public static void Rail(RoadPath road, float s, float d, int side, float distance, float height, float hfov, float lead,
                                float carLow, float aspect, Vector3 carPos, System.Func<float, float, float> land,
                                out Vector3 pos, out Vector3 look)
        {
            float ahead = lead * distance * Mathf.Tan(hfov * 0.5f * Mathf.Deg2Rad);
            float sa = Mathf.Clamp(s + ahead, 0f, road.Length);
            var f = road.Sample(sa);
            var right = new Vector3(f.Right.X, 0f, f.Right.Y) * side;
            var mid = Conv.V(road.WorldAt(sa, d));
            pos = mid + right * distance;
            pos.y = Mathf.Max(mid.y + height, (land != null ? land(pos.x, pos.z) : pos.y - 10f) + 1.2f);
            float vfov = VFov(hfov, aspect);
            float down = Mathf.Atan2(pos.y - carPos.y, distance);                           // to the car's wheels
            float aim = Mathf.Atan((1f - 2f * carLow) * Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad));
            look = pos - right * distance + Vector3.up * (-Mathf.Tan(down - aim) * distance);
        }

        public static float VFov(float hfov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(hfov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
    }
}
