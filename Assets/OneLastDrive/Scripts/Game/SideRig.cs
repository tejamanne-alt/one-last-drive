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
        private float _wBend, _wDrift, _hfov = -1f;
        private bool _fresh = true;

        public SideRig(TrackNetwork track, System.Func<float, float, float> landHeight)
        {
            _track = track;
            _land = landHeight;
            _bends = RoadBends.Find(track.Main);
        }

        public void Bind(LevelSim sim) { _sim = sim; _fresh = true; }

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
            float s = body.Loc.S, speed = Mathf.Max(0f, body.ForwardSpeed);
            Vector3 carPos = car.position;
            aspect = aspect > 0.1f ? aspect : 16f / 9f;
            int side = _sim.CameraSide;   // the camera's side of the road (the L2 frames: the right, the car going left to right)

            // Alongside: square to the road a little ahead of the car, so the car sits a little left of the middle (a
            // tenth of the half-width standing, a quarter at speed: the L2 frames keep it near the middle) with the
            // road it's going to ahead of it; its wheels CarLow up.
            float speed01 = Mathf.Clamp01(speed / 50f);
            float railFov = HFov + speed01 * 10f;
            float lead = (0.1f + 0.15f * speed01) * Distance * Mathf.Tan(railFov * 0.5f * Mathf.Deg2Rad);
            float sa = Mathf.Clamp(s + lead, 0f, road.Length);
            var f = road.Sample(sa);
            var right = new Vector3(f.Right.X, 0f, f.Right.Y) * side;
            var mid = Conv.V(road.WorldAt(sa, body.Loc.D));
            Vector3 railPos = mid + right * Distance;
            railPos.y = Mathf.Max(mid.y + Height, Ground(railPos) + 1.2f);
            float vfov = VFov(railFov, aspect);
            float down = Mathf.Atan2(railPos.y - carPos.y, Distance);                       // to the car's wheels
            float aim = Mathf.Atan((1f - 2f * CarLow) * Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad));
            Vector3 railLook = railPos - right * Distance + Vector3.up * (-Mathf.Tan(down - aim) * Distance);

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

            if (_fresh) { _wBend = wantBend; _wDrift = sliding ? 1f : 0f; _hfov = -1f; _fresh = false; }
            _wBend = Mathf.MoveTowards(_wBend, wantBend, dt * 1.6f);
            _wDrift = Mathf.MoveTowards(_wDrift, sliding ? 1f : 0f, dt * (sliding ? 2.5f : 1.2f));
            float kb = Mathf.SmoothStep(0f, 1f, _wBend), kd = Mathf.SmoothStep(0f, 1f, _wDrift);

            pos = Vector3.Lerp(Vector3.Lerp(railPos, bendPos, kb), driftPos, kd);
            pos.y = Mathf.Max(pos.y, Ground(pos) + 0.6f);
            look = Vector3.Lerp(Vector3.Lerp(railLook, bendLook, kb), driftLook, kd);
            float wantFov = Mathf.Lerp(Mathf.Lerp(railFov, bendFov, kb), driftFov, kd);
            _hfov = _hfov < 0f ? wantFov : Mathf.Lerp(_hfov, wantFov, 1f - Mathf.Exp(-6f * dt));
            hfov = _hfov;
            roll = -7f * kd * Mathf.Sign(body.YawRate);
        }

        private float Ground(Vector3 p) => _land != null ? _land(p.x, p.z) : p.y - 10f;

        private static float VFov(float hfov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(hfov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
    }
}
