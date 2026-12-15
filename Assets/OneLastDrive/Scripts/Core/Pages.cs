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
        // How far from the road's centre line the camera may stand on its side (0: as far as Distance takes it). With one,
        // the wheel holds the car in the far lane, so the camera stands on the road between the car and the near edge:
        // page 3's, inside the near truss as frame 3 has it. (Standing 2 m outside the truss, its girders and gusset
        // plates swept across the lens as the car drove, hiding half the frame: Unity check of 15 Dec 2026.)
        public float Reach;

        /// <summary>The lane the wheel holds the car to through the run (SideSteer): the right, or the far one from the
        /// camera with a <see cref="Reach"/>.</summary>
        public float Lane(RoadPath road) => (Reach > 0f ? -Side : 1) * road.HalfWidth * 0.45f;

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
        /// <summary>A drift has ended: how long it lasted, and whether it touched no wall or car (SilenceRule listens).</summary>
        public System.Action<float, bool> DriftEnded;
        /// <summary>The car hit something hard enough to jolt her: a car, a wall, a barricade, a brute (not the dead it throws).</summary>
        public System.Action Crashed;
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
            DriftEnded?.Invoke(_time, _clean);
        }

        /// <summary>Every hit on the car (LevelSim.DamagePlayer, leisure drives too).</summary>
        public void OnHit(LevelSim sim, float amount, bool impact, string source)
        {
            if (!impact) return;
            bool dead = source == "zombie_hit" || source == "zombie_blow" || source == "brute_slam";   // the dead, not a crash
            if (_drifting && !dead) _clean = false;
            if (!dead && amount >= 0.01f) Crashed?.Invoke();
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

    public enum ShotKind
    {
        Crane,      // rises from low behind the car to high over it, looking down the road
        Drone,      // high up, looking down on the car and what's round it
        LookBack,   // ahead of the car looking back at it, and at what's behind it
        LongLens,   // far up the road, a long lens on the car coming
        LowSide,    // alongside at bumper height, close and wide
        Trackside,  // a camera standing at a marked spot by the road (ShotDef.AtS, AtD), turning to follow the car past it
    }

    /// <summary>
    /// An authored camera held for a few seconds as the car passes a marked metre on the main road (docs/NINE_LEVELS.md,
    /// "Shot triggers"), easing back to the page's camera while the player keeps driving.
    /// </summary>
    public sealed class ShotDef
    {
        public float MainS;
        public ShotKind Kind;
        public float Seconds = 3f;
        // A trackside camera's spot: main-road metres, metres off the road's middle (right positive), height above the
        // road, and its lens (vertical degrees).
        public float AtS, AtD, Height = 3f, Fov = 50f;
        // A long lens or trackside camera closes in on a far car to show at most this much height at it, metres: 10 holds
        // the car a fifth of the frame's height. At 22 m the long lenses and pages 8's and 9's trackside cameras showed it
        // at 0.3 to 1% of the frame (Unity check of 12 Dec 2026). A scene shot shows more.
        public float Frame = 10f;
    }

    /// <summary>
    /// Page 2's bent rule (docs/NINE_LEVELS.md, "Silence"): June hasn't said a word in twelve hours, and the driving is
    /// the conversation.
    /// <list type="bullet">
    /// <item>A clean drift of a second or more (no wall or car touched) makes her look up from her sketchbook.</item>
    /// <item>Three in a row and she draws something in the corner of the screen: the car, a cow, Cal's frown. A drawing
    /// counts as her being heard (the Kept tick).</item>
    /// <item>A crash makes her look away, and the run of clean drifts starts again.</item>
    /// </list>
    /// </summary>
    public sealed class SilenceRule
    {
        public const float CleanDrift = 1f;
        private const int RunOf = 3;
        private int _run;
        private float _lookedAway = -99f;

        public SilenceRule(LevelSim sim)
        {
            sim.Score.DriftEnded = (seconds, clean) =>
            {
                if (seconds < CleanDrift) return;
                if (!clean) { Away(sim); return; }
                _run++;
                sim.Emit(new SimEvent(SimEventType.JuneLook, sim.Player.Position, seconds, 1, null));
                if (_run % RunOf != 0) return;
                sim.Progress.JuneHeard = true;
                sim.Emit(new SimEvent(SimEventType.JuneDoodle, sim.Player.Position, 0f, sim.Progress.Doodles++, null));
            };
            sim.Score.Crashed = () => Away(sim);
        }

        private void Away(LevelSim sim)
        {
            _run = 0;
            if (sim.Time - _lookedAway < 2f) return;
            _lookedAway = sim.Time;
            sim.Emit(new SimEvent(SimEventType.JuneLook, sim.Player.Position, 0f, -1, null));
        }
    }
}
