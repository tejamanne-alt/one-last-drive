using System.Collections.Generic;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The drift cue and assist on a side-on page (owner, 2 Dec 2026, by way of the checker: just before each turn, slow
    /// motion and a ripple on the DRIFT button; a tap ends the slow motion and drifts the car; with no tap in about two
    /// seconds time runs on and the bend plays without the drift). The sim decides when the cue waits and how slow time
    /// runs; the session slows the clock by <see cref="TimeScale"/> and the HUD draws the ripple while
    /// <see cref="Active"/>, and lights DRIFT while <see cref="Holding"/>.
    /// <para>Every bend gets it, and bends that follow one another (an S-bend) are one run: one tap holds the drift to
    /// the run's end, and the speed is brought down to what a slide can carry round its tightest bend (owner,
    /// 10 Dec 2026: "Whenever there is a curve assist the drift. The drifts at multi-continuous curves is not rightly
    /// done"). Bends wider than 75 m went uncued and were run off the road flat out; an S-bend's later bends came while
    /// its first was still held, went uncued, and the car slid off on the second.</para>
    /// </summary>
    public sealed class DriftCue
    {
        public const float Slow = 0.25f;       // the clock while the cue waits
        public const float Wait = 2f;          // real seconds it waits for a tap
        public const float MinSpeed = 14f;     // m/s: slower than this a bend needs no drift
        public const float MaxRadius = 400f;   // every curve of the road: up to this wide,
        public const float MinTurnDeg = 12f;   // turning it at least this far (a 160 m, 17 degree curve ran the car off)
        public const float RunGap = 50f;       // curves closer than this together are one run, drifted on one tap
        private const float Settle = 0.35f;    // game seconds from the cue's end to the bend, to catch the slide

        private readonly List<RoadBend> _bends;
        private readonly List<(int First, int Last)> _runs = new List<(int, int)>();
        private int _run;                      // the first run not yet driven through
        private int _cued = -1;                // the last run cued
        private int _held = -1;                // the run the drift is held through

        public bool Active { get; private set; }
        /// <summary>Real seconds the cue has waited (the HUD's ripple runs on it).</summary>
        public float Waited { get; private set; }
        public float TimeScale => Active ? Slow : 1f;
        /// <summary>The drift is held for the player round a run of bends.</summary>
        public bool Holding => _held >= 0;

        public DriftCue(RoadPath main)
        {
            _bends = RoadBends.Find(main, MaxRadius, MinTurnDeg);
            for (int i = 0; i < _bends.Count; i++)
            {
                if (_runs.Count > 0 && _bends[i].S0 - _bends[_runs[_runs.Count - 1].Last].S1 < RunGap)
                    _runs[_runs.Count - 1] = (_runs[_runs.Count - 1].First, i);
                else _runs.Add((i, i));
            }
        }

        /// <summary>The curves that get a cue (for tests and the docs).</summary>
        public IReadOnlyList<RoadBend> Bends => _bends;
        /// <summary>How many runs of bends: one cue each.</summary>
        public int Runs => _runs.Count;

        /// <summary>
        /// The fastest a held drift takes a bend of <paramref name="radius"/> on its line. The slide turns the car's path
        /// by grip x sin(2 slip) / 2 a second, and SideSteer holds the nose at most 0.75 rad inside: half the grip. Run
        /// headless through single bends of 24 to 175 m, it kept the car on the tarmac from any speed in; 0.6 of the
        /// grip took the 70 m bends onto the shoulder (10 Dec 2026).
        /// </summary>
        public static float DriftSpeed(VehicleSpec spec, float radius) => 0.5f * Grip(spec) * radius;

        private static float Grip(VehicleSpec spec) => MathX.Max(0.5f, spec.DriftGrip * 0.8f);

        /// <summary>
        /// A step of <paramref name="dt"/> game seconds. <paramref name="tapped"/>: DRIFT pressed this step. While the
        /// drift is held for the player it holds DRIFT down in <paramref name="drive"/> and eases the pedals to the run's
        /// speed. Returns true when the tap answered the cue (it starts the drift, and is no tail-whip: one beside a
        /// rider kicked the nose the wrong way just before the turn-in).
        /// </summary>
        public bool Step(LevelSim sim, ref DriveInput drive, bool tapped, float dt)
        {
            bool answered = false;
            var p = sim.Player;
            bool live = sim.Def.SideOn && !sim.InPanelRun && p.Loc.Path == 0 && sim.Outcome == LevelOutcome.Running
                        && !sim.Circling && !sim.HoldingAtOverlook;
            float s = p.Loc.MainS, v = p.ForwardSpeed;
            while (_run < _runs.Count && End(_run) <= s) _run++;               // runs driven through
            if (_held >= 0 && s >= End(_held)) _held = -1;
            if (!live) { Active = false; _held = -1; return false; }

            if (Active)
            {
                Waited += dt / Slow;
                if (tapped) { Active = false; _held = _cued; answered = true; }
                else if (Waited >= Wait) Active = false;
            }
            else if (_held < 0 && _run < _runs.Count)
            {
                // Early enough that the wait, the braking down to the run's speed and a moment to catch the slide all
                // come before the turn-in. DRIFT already down: no need to ask. Tapped after the cue ran out, or with no
                // cue (too slow for one, or in the air): still drifted round.
                float ahead = Start(_run) - s, vr = Speed(p.Spec, _run, s);
                float brake = MathX.Max(0f, v * v - vr * vr) / (2f * p.Spec.Brake);
                if (ahead <= v * (Wait * Slow + Settle) + 3f + brake)
                {
                    if (drive.Handbrake || tapped) _held = _run;
                    else if (_cued != _run && ahead > 0f && v >= MinSpeed)
                    {
                        Active = true;
                        Waited = 0f;
                        _cued = _run;
                    }
                }
            }

            if (_held < 0) return answered;
            // Knocked to a crawl (a ram, a crash: under half the slide's speed and under the cue's), the hold lets go and
            // the car drives on: held at a crawl, the handbrake's drag kept it slow and it turned on the spot, out to the
            // verge (the Stratos rammed in page 5's last bend, the lab of 12 Dec 2026). DRIFT pressed again holds it again.
            float vh = Speed(p.Spec, _held, s);
            if (v < MathX.Min(MinSpeed, 0.5f * vh) && !tapped) { _held = -1; return answered; }
            // Held: DRIFT down, the throttle eased off and the brake on as the car runs over the speed the slide can
            // carry round the run's bends still to come.
            drive.Handbrake = true;
            float over = v - vh;
            if (over <= 0f) return answered;
            drive.Throttle *= MathX.Clamp01(1f - over);
            drive.Boost = false;
            drive.Brake = MathX.Max(drive.Brake, MathX.Clamp01(over / 3f));
            return answered;
        }

        private float Start(int run) => _bends[_runs[run].First].S0;
        private float End(int run) => _bends[_runs[run].Last].S1;

        /// <summary>The speed the car may carry at <paramref name="s"/>: braking in time for each bend of the run ahead.</summary>
        private float Speed(VehicleSpec spec, int run, float s)
        {
            float best = float.MaxValue;
            for (int i = _runs[run].First; i <= _runs[run].Last; i++)
            {
                var b = _bends[i];
                if (b.S1 <= s) continue;
                float vb = DriftSpeed(spec, b.Radius);
                best = MathX.Min(best, MathX.Sqrt(vb * vb + 2f * 0.8f * spec.Brake * MathX.Max(0f, b.S0 - s)));
            }
            return best;
        }
    }
}
