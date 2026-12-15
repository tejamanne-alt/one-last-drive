using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The Panel Run's camera (docs/NINE_LEVELS.md, "Every level ends in its panel"; Core/Pages.cs). From the run's start it
    /// eases from the live camera over <see cref="EaseIn"/> seconds into the page's colour-script frame: square to the road
    /// beside the car, at the frame's distance, height and lens. It holds that composition while the player drives the
    /// car into the picture: the car's place across the frame moves from StartX to CarX by the end of the road, where the
    /// game freezes into June's panel. ChaseCamera blends it over whatever camera the page has (chase or side-on).
    /// </summary>
    public sealed class PanelRig
    {
        public const float EaseIn = 3f;   // seconds from the live camera to the frame

        private readonly PanelRunDef _def;
        private readonly TrackNetwork _track;
        private readonly System.Func<float, float, float> _land;
        private LevelSim _sim;
        private float _w;
        private int _hint = -1;

        public PanelRig(PanelRunDef def, TrackNetwork track, System.Func<float, float, float> landHeight)
        {
            _def = def;
            _track = track;
            _land = landHeight;
        }

        public void Bind(LevelSim sim) { _sim = sim; _w = 0f; _hint = -1; }

        /// <summary>How far the camera has eased into the frame, 0 to 1.</summary>
        public float Weight => Mathf.SmoothStep(0f, 1f, _w);

        /// <summary>
        /// This frame's panel camera, and false while the run hasn't begun. Past the end of the road (the page finished,
        /// the car rolling to a stop behind the freeze) it holds where it ended.
        /// </summary>
        public bool Pose(Transform car, float aspect, float dt, out Vector3 pos, out Vector3 look, out float hfov)
        {
            pos = look = Vector3.zero;
            hfov = _def.HFov;
            if (_sim == null) return false;
            bool on = _sim.InPanelRun || (_sim.Outcome == LevelOutcome.Complete && _w > 0f);
            _w = Mathf.MoveTowards(_w, on ? 1f : 0f, dt / EaseIn);
            if (_w <= 0f) return false;
            var body = _sim.Player;
            var road = _track.Paths[0];
            float end = _sim.Def.EndMainS;
            // Where the car is drawn, as the side-on camera has it (SideRig.Along).
            float s = _def.StartS, d = body.Loc.D;
            if (body.Loc.Path == 0) SideRig.Along(road, car.position, ref _hint, out s, out d);
            s = Mathf.Min(s, end);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_def.StartS, end, s));
            float carX = Mathf.Lerp(_def.StartX, _def.CarX, k);
            // The car's place across the frame as how far the camera stands ahead of it: behind the middle on the side
            // it comes from (the left with the camera on the right of the road, as the L2 frames have it).
            float lead = _def.Side * (1f - 2f * carX);
            // No further out than the frame's reach (page 3: inside the near truss), nearer the car while the wheel is still
            // taking it across to the far lane.
            float dist = _def.Reach > 0f ? Mathf.Clamp(_def.Reach - _def.Side * d, 2f, _def.Distance) : _def.Distance;
            SideRig.Rail(road, s, d, _def.Side, dist, _def.Height, _def.HFov, lead, _def.CarLow,
                         aspect > 0.1f ? aspect : 16f / 9f, car.position, _land, out pos, out look);
            return true;
        }
    }
}
