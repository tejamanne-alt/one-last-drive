using System.Collections.Generic;

namespace OneLastDrive.Core
{
    /// <summary>
    /// How a page ends (docs/NINE_LEVELS.md, "Every level ends in its panel"; owner, 30 Nov 2026: "get the best"). Its
    /// last stretch is the Panel Run. The camera eases side-on into the page's colour-script frame and holds it there,
    /// the wheel steers itself, and the player drives or drifts the car into the picture. At the end of the road the game
    /// freezes into June's panel, and the page is graded.
    /// </summary>
    public sealed class PanelRunDef
    {
        public float StartS;          // main-road metres where the run begins (the level ends at LevelDef.EndMainS)
        public string Frame;          // the colour-script frame it ends in: "frame2"
        public string Caption;        // June's caption on the panel: "Pontiac, Saturday 06:45"
        // The frame's composition. The camera's side of the road (1 right, -1 left), its distance from the car's lane and
        // height above the road (metres), the field of view across the screen (degrees), and the car's place in the frame
        // when it freezes: across, 0 left to 1 right, and its wheels up from the bottom. StartX is where the car is
        // across the frame as the camera eases in, so the road it's going to is in view ahead of it.
        public int Side = 1;
        public float Distance = 16f, Height = 1.4f, HFov = 44f;
        public float CarX = 0.42f, CarLow = 0.3f, StartX = 0.25f;
        // A line spoken on the frozen panel, in a balloon over the car (page 2: June's first words), and its other
        // reading when the page earned Ink (she says it with a grin). Null: the panel is silent.
        public Speaker Who = Speaker.June;
        public string Say, SayInk;
    }

    /// <summary>A page's three ticks in June's margin. Three colour the panel in full; fewer leave pencil showing.</summary>
    [System.Serializable]
    public struct PageGrade
    {
        public bool Arrived;      // the page was finished
        public bool Ink;          // its best drift was long and clean: through a bend's apex, no wall or car hit
        public bool Kept;         // June came to no harm, and was answered (or stopped for) at least once
        public float BestDrift;   // seconds of that drift

        public int Ticks => (Arrived ? 1 : 0) + (Ink ? 1 : 0) + (Kept ? 1 : 0);
    }

    /// <summary>
    /// Keeps a page's score as it's driven. Drifts: one counts for Ink when it slides through a bend's apex without
    /// touching a wall or another car. June: hurt by any hit hard enough to shake a child (an impact taking 5% of the
    /// car or more: a brute, a barricade, a crash, a boss's ram), heard when the player answers her or stops where she
    /// asks. Kept in LevelProgress, so a restart from a checkpoint keeps what was earned before it.
    /// </summary>
    public sealed class PageScore
    {
        public const float HurtImpact = 0.05f;
        private readonly List<RoadBend> _bends;
        private bool _drifting, _clean, _apex;
        private float _time, _from;

        public PageScore(TrackNetwork track) { _bends = RoadBends.Find(track.Main); }

        /// <summary>Each tick, with whether the car is sliding (LevelSim's test for a drift).</summary>
        public void Tick(LevelSim sim, bool sliding, float dt)
        {
            var p = sim.Player;
            var prog = sim.Progress;
            float s = p.Loc.Path == 0 ? p.Loc.MainS : -1f;
            if (sliding && !_drifting)
            {
                _drifting = true;
                _clean = true;
                _apex = false;
                _time = 0f;
                _from = s;
            }
            if (!_drifting) return;
            if (sliding)
            {
                _time += dt;
                if (p.WallScrapeSpeed > 0f) _clean = false;
                if (s >= 0f && _from >= 0f)
                    foreach (var b in _bends)
                        if (_from <= b.Apex && s >= b.Apex) { _apex = true; break; }
                return;
            }
            _drifting = false;
            if (_clean && _apex && _time > prog.BestDrift) prog.BestDrift = _time;
        }

        /// <summary>Every hit on the car (LevelSim.DamagePlayer, leisure drives too).</summary>
        public void OnHit(LevelSim sim, float amount, bool impact, string source)
        {
            if (!impact) return;
            bool dead = source == "zombie_hit" || source == "zombie_blow" || source == "brute_slam";   // the dead, not a crash
            if (_drifting && !dead) _clean = false;
            if (amount >= HurtImpact) sim.Progress.JuneHurt = true;
        }

        public static PageGrade Grade(LevelDef def, LevelProgress prog, bool arrived) => new PageGrade
        {
            Arrived = arrived,
            Ink = prog.BestDrift >= def.InkSeconds,
            Kept = !prog.JuneHurt && prog.JuneHeard,
            BestDrift = prog.BestDrift,
        };
    }
}
