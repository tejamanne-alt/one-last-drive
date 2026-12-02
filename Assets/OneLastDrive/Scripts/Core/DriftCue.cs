using System.Collections.Generic;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The drift cue on a side-on page (owner, 2 Dec 2026, by way of the checker: just before each turn, slow motion and
    /// a ripple on the DRIFT button; a tap ends the slow motion and drifts the car; with no tap in about two seconds
    /// time runs on and the bend plays without the drift). The sim decides when the cue waits and how slow time runs;
    /// the session slows the clock by <see cref="TimeScale"/> and the HUD draws the ripple while <see cref="Active"/>.
    /// After a cued tap the drift is held for the player to the end of the bend, so one tap takes the car round.
    /// </summary>
    public sealed class DriftCue
    {
        public const float Slow = 0.25f;       // the clock while the cue waits
        public const float Wait = 2f;          // real seconds it waits for a tap
        public const float MaxRadius = 75f;    // bends this tight or tighter: the ones the robot drifts (AutoDriver)
        public const float MinSpeed = 14f;     // m/s: slower than this a bend needs no drift
        private const float Settle = 0.35f;    // game seconds from the cue's end to the bend, to catch the slide

        private readonly List<RoadBend> _bends;
        private int _next;
        private float _holdTo = -1f;

        public bool Active { get; private set; }
        /// <summary>Real seconds the cue has waited (the HUD's ripple runs on it).</summary>
        public float Waited { get; private set; }
        public float TimeScale => Active ? Slow : 1f;

        public DriftCue(RoadPath main) { _bends = RoadBends.Find(main, MaxRadius, 25f); }

        /// <summary>The bends that get a cue (for tests and the docs).</summary>
        public IReadOnlyList<RoadBend> Bends => _bends;

        /// <summary>
        /// A step of <paramref name="dt"/> game seconds. <paramref name="tapped"/>: DRIFT pressed this step;
        /// <paramref name="held"/>: DRIFT down. Returns true while the drift is held for the player.
        /// </summary>
        public bool Step(LevelSim sim, bool tapped, bool held, float dt)
        {
            var p = sim.Player;
            bool live = sim.Def.SideOn && !sim.InPanelRun && p.Loc.Path == 0 && sim.Outcome == LevelOutcome.Running
                        && !sim.Circling && !sim.HoldingAtOverlook;
            float s = p.Loc.MainS;
            if (!live) { Active = false; _holdTo = -1f; }
            while (_next < _bends.Count && _bends[_next].S0 < s) _next++;     // bends already entered pass uncued

            if (Active)
            {
                Waited += dt / Slow;
                if (tapped) { Active = false; _holdTo = _cued.S1; }
                else if (Waited >= Wait) Active = false;
            }
            else if (live && _holdTo < 0f && _next < _bends.Count)
            {
                // Cue a bend early enough that its wait (Wait real seconds, a quarter of that in game time) and a moment
                // to settle the slide come before the turn-in.
                var b = _bends[_next];
                float v = p.ForwardSpeed;
                if (v >= MinSpeed && b.S0 - s <= v * (Wait * Slow + Settle) + 3f && !held && !p.Drifting && p.Grounded)
                {
                    Active = true;
                    Waited = 0f;
                    _cued = b;
                    _next++;
                }
            }

            if (_holdTo >= 0f && s >= _holdTo) _holdTo = -1f;
            return _holdTo >= 0f;
        }

        private RoadBend _cued;
    }
}
