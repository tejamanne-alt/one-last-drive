using System.Collections.Generic;
using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The hand-drawn HUD: a digital dash (speed, fuel, Rush), a comic sketch of the car showing
    /// its five parts, June's speech balloons and calls, dialogue choices, narration captions, a
    /// route strip, and lettered sound effects in the world. Leisure drives get a minimal version:
    /// speed, fuel and photos, radio, the camera viewfinder.
    /// </summary>
    public sealed class Hud
    {
        private struct FloatWord { public Vector3 World; public string Text; public float Age, Life, Size, Angle; public Color Color; public bool Screen; public Vector2 ScreenPos; }
        private struct ToastMsg { public string Text; public float Age, Life; public Color Color; }

        private readonly List<FloatWord> _words = new List<FloatWord>();
        private readonly List<ToastMsg> _toasts = new List<ToastMsg>();
        private string _prompt;
        private float _promptAge, _promptLife;
        private string _radioName;
        private float _radioAge = 99f;
        private float _damageFlash;
        private CarPart _flashPart;
        private float _momentAge = 99f;
        private string _momentWord;
        private int _momentKind;
        private float _rushPulse;
        private float _photoFlash;
        private string _speakerLine;
        private Speaker _speaker;
        private float _lineAge;

        public InputRouter Input;
        public Camera Cam;
        public bool Minimal;   // leisure drives
        public bool SideOn;    // side-on (2.5D) drives: no steering; DRIFT under the left thumb
        public bool Lights;    // a lights-off page: LIGHTS beside RADIO (LevelDef.LightsRule)
        /// <summary>
        /// A silent page (LevelDef.Silent, page 2): the HUD cut to the fuel needle, June's doodles in the corner when
        /// she draws them, and the controls. Nothing else, not a word.
        /// </summary>
        public bool Silent;
        private readonly List<(int Kind, float Age)> _doodles = new List<(int, float)>();
        public float MomentTimeLeft => Mathf.Max(0f, 0.55f - _momentAge);

        // ------------------------------------------------------------ events in

        public void OnEvent(in SimEvent e, LevelSim sim)
        {
            switch (e.Type)
            {
                case SimEventType.ZombieKilled:
                case SimEventType.ZombieShaken:
                    if (e.Text != null && Random.value < 0.55f) Word(e.Position + new System.Numerics.Vector3(0, 1.6f, 0), e.Text, 44 + Mathf.Clamp(e.Value, 0, 40), new Color(0.95f, 0.85f, 0.3f));
                    break;
                case SimEventType.CarImpact:
                case SimEventType.BruteStopped:
                case SimEventType.BruteSmashed:
                case SimEventType.BruteSlam:
                case SimEventType.GangWrecked:
                case SimEventType.Pit:
                case SimEventType.BloaterExploded:
                case SimEventType.ObstacleBroken:
                case SimEventType.BossWeakPointHit:
                case SimEventType.BossWeakPointDestroyed:
                case SimEventType.Harpooned:
                case SimEventType.BossHooked:
                case SimEventType.Landed:
                    if (e.Text != null) Word(e.Position + new System.Numerics.Vector3(0, 1.8f, 0), e.Text, 56 + Mathf.Clamp(e.Value * 1.2f, 0, 50), e.Type == SimEventType.BloaterExploded ? new Color(0.6f, 0.85f, 0.3f) : new Color(1f, 0.55f, 0.2f));
                    break;
                case SimEventType.JuneDoodle:
                    _doodles.Add((e.Index, 0f));
                    break;
                case SimEventType.DriftStart:
                    Word(e.Position + new System.Numerics.Vector3(0, 1.3f, 0), e.Text, 50, new Color(1f, 0.92f, 0.75f));
                    break;
                case SimEventType.GearUsed:
                    if (e.Text != null && e.Text != "select") Word(e.Position + new System.Numerics.Vector3(0, 1.2f, 0), e.Text, 46, new Color(0.6f, 0.85f, 1f));
                    break;
                case SimEventType.PickupCollected:
                    Toast(e.Text, new Color(0.95f, 0.85f, 0.35f));
                    break;
                case SimEventType.PickupSpotted:
                    break;
                case SimEventType.PartDamaged:
                    _damageFlash = 1f;
                    _flashPart = (CarPart)e.Index;
                    break;
                case SimEventType.PartCritical:
                    Toast(e.Text.ToUpperInvariant() + " CRITICAL", ComicGui.Red);
                    break;
                case SimEventType.FuelLow:
                    Toast("FUEL LOW", ComicGui.Red);
                    break;
                case SimEventType.QuickFix:
                    Toast("June patched the " + e.Text.ToLowerInvariant(), ComicGui.Green);
                    break;
                case SimEventType.Prompt:
                    _prompt = Glyphs(e.Text);
                    _promptAge = 0f;
                    _promptLife = Mathf.Max(2f, e.Value);
                    break;
                case SimEventType.Checkpoint:
                    Toast("CHECKPOINT: " + e.Text, Color.white);
                    break;
                case SimEventType.BondUp:
                    Toast("NEW: " + e.Text, new Color(1f, 0.7f, 0.75f));
                    break;
                case SimEventType.RadioChanged:
                    _radioName = e.Text;
                    _radioAge = 0f;
                    break;
                case SimEventType.PhotoTaken:
                    if (e.Text != null) { _photoFlash = 1f; Toast("PHOTO: " + e.Text, Color.white); }
                    break;
                case SimEventType.ComicMoment:
                    _momentAge = 0f;
                    _momentWord = e.Text;
                    _momentKind = e.Index;
                    break;
                case SimEventType.RushFull:
                    _rushPulse = 1f;
                    break;
                case SimEventType.OverlookAvailable:
                    Toast("Pull over and stop: " + e.Text, ComicGui.Caption);
                    break;
                case SimEventType.SalvageAvailable:
                    Toast("An abandoned " + e.Text, ComicGui.Caption);
                    break;
                case SimEventType.Line:
                    _speakerLine = e.Text;
                    _speaker = (Speaker)e.Index;
                    _lineAge = 0f;
                    break;
            }
        }

        private void Word(System.Numerics.Vector3 world, string text, float size, Color color)
        {
            if (_words.Count > 14) _words.RemoveAt(0);
            _words.Add(new FloatWord { World = Conv.V(world), Text = text, Size = size, Life = 0.9f, Angle = Random.Range(-14f, 14f), Color = color });
        }

        private void Toast(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_toasts.Count > 4) _toasts.RemoveAt(0);
            _toasts.Add(new ToastMsg { Text = text, Life = 2.6f, Color = color });
        }

        /// <summary>Replaces {ACCEL}-style tokens with the right glyph for the current controls.</summary>
        public string Glyphs(string s)
        {
            if (s == null) return null;
            bool touch = Input != null && Input.TouchUi;
            bool pad = RawInput.GamepadConnected;
            string Map(string kb, string gp, string tc) => touch ? tc : (pad ? gp : kb);
            return s.Replace("{ACCEL}", Map("W", "RT", "GAS"))
                    .Replace("{STEER}", Map("A / D", "the left stick", "the arrows"))
                    .Replace("{BOOST}", Map("SHIFT", "A", "BOOST"))
                    .Replace("{HANDBRAKE}", Map("SPACE", "B", "DRIFT"))
                    .Replace("{GEAR}", Map("E", "X", "tapping the gear panel"))
                    .Replace("{PHOTO}", Map("C", "BACK", "PHOTO"))
                    .Replace("{RADIO}", Map("T", "Y", "RADIO"))
                    .Replace("{LIGHTS}", Map("L", "the right stick", "LIGHTS OFF"));
        }

        private float _forkX, _forkAge = 99f;
        private int _forkSeed;

        /// <summary>A lightning fork in the sky at x across the screen (0..1), for a quarter of a second (page 4).</summary>
        public void Fork(float x) { _forkX = x; _forkAge = 0f; _forkSeed++; }

        /// <summary>A jagged bolt from the cloud down toward the horizon, branching once, at x (GUI units) (page 4; the panel's too).</summary>
        public static void DrawFork(float x, float top, float bottom, int seed, float alpha)
        {
            var rng = new Rng(seed * 977 + 13);
            var c = new Color(0.9f, 0.95f, 1f, alpha);
            Vector2 p = new Vector2(x, top);
            int steps = 9;
            for (int i = 1; i <= steps; i++)
            {
                var q = new Vector2(x + rng.Range(-38f, 38f) * (1f - i / (float)steps * 0.3f), Mathf.Lerp(top, bottom, i / (float)steps));
                ComicGui.Line(p, q, 5f, c);
                if (i == 4)
                {
                    var b = q;
                    for (int j = 1; j <= 3; j++) { var bq = b + new Vector2(rng.Range(14f, 40f), rng.Range(30f, 60f)); ComicGui.Line(b, bq, 3f, c); b = bq; }
                }
                p = q;
            }
        }

        public void Tick(float dt)
        {
            _forkAge += dt;
            for (int i = 0; i < _doodles.Count; i++) _doodles[i] = (_doodles[i].Kind, _doodles[i].Age + dt);
            for (int i = _words.Count - 1; i >= 0; i--)
            {
                var w = _words[i];
                w.Age += dt;
                _words[i] = w;
                if (w.Age > w.Life) _words.RemoveAt(i);
            }
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var t = _toasts[i];
                t.Age += dt;
                _toasts[i] = t;
                if (t.Age > t.Life) _toasts.RemoveAt(i);
            }
            _promptAge += dt;
            _radioAge += dt;
            _damageFlash = Mathf.MoveTowards(_damageFlash, 0f, dt * 2.5f);
            _momentAge += Time.unscaledDeltaTime;
            _rushPulse = Mathf.MoveTowards(_rushPulse, 0f, dt);
            _photoFlash = Mathf.MoveTowards(_photoFlash, 0f, dt * 3f);
            _lineAge += dt;
        }

        // ------------------------------------------------------------ layout

        // Everything sits inside the screen's safe area (clear of the notch, the Dynamic Island and
        // the home indicator), in the 1080-high GUI space, in fixed zones that never overlap:
        //   top-left       inventory, the damage sketch under it; the pause button beside it on phones
        //   top-centre     route strip, then the boss bar, narration, June's balloon, prompts, stacked
        //   top-right      June's portrait; her FIX and FLARE buttons under it on phones
        //   bottom-left    two big round steering buttons (phones)
        //   bottom-right   BOOST over DRIFT, then BRAKE and GAS as two big pedals, and the digital
        //                  dash right above them (in the corner on desktop)
        //   bottom-centre  the free strip between them: choices, Cal, radio voices, captions, stacked up
        // There is no GEAR button: on phones the inventory panel drops the gear, and the "pop the
        // hood" caption is itself the button when a car can be salvaged.
        private const float Pad = 24f, Gap = 24f, DashHeight = 172f;
        private const float Steer = 330f;                    // steering button diameter
        private const float PedalW = 230f, PedalH = 330f;   // GAS and BRAKE
        private const float StackW = 200f;                   // BOOST over DRIFT (PHOTO over DRIFT)
        private const float Btn = 170f;                      // FIX and FLARE

        private float _W, _L, _T, _R, _B;
        private bool _touch, _steerButtons;
        private Rect _inv, _pause, _sketch, _junePortrait, _fix, _flare, _dash;
        private Rect _steerL, _steerR, _gas, _brake, _boost, _drift;
        private Rect _radio;          // RADIO on leisure drives with touch: a pill beside pause
        private Rect _lights;         // LIGHTS on a lights-off page: a pill beside RADIO
        private Rect _hood;      // the tappable "pop the hood" caption this frame (zero when none)
        private float _topL, _topR, _topY;     // top-centre column and its cursor (stacks down)
        private float _bandL, _bandR, _bandY;  // bottom-centre strip and its cursor (stacks up)

        private void Layout(float W)
        {
            var safe = ComicGui.SafeRect;
            _W = W;
            _L = safe.xMin + Pad; _T = safe.yMin + Pad; _R = safe.xMax - Pad; _B = safe.yMax - Pad;
            _touch = Input != null && Input.TouchUi;
            _steerButtons = _touch && !Input.TiltSteering && !SideOn;

            // Pedal cluster: GAS on the edge, BRAKE the same size beside it, BOOST stacked over DRIFT
            // (PHOTO over DRIFT on leisure drives).
            float gasX = _R - PedalW, brakeX = gasX - Gap - PedalW, stackX = brakeX - Gap - StackW;
            float top = _B - PedalH, half = (PedalH - Gap) * 0.5f;
            _gas = new Rect(gasX, top, PedalW, PedalH);
            _brake = new Rect(brakeX, top, PedalW, PedalH);
            _boost = new Rect(stackX, top, StackW, half);
            _drift = new Rect(stackX, top + half + Gap, StackW, half);

            _steerL = new Rect(_L, _B - Steer, Steer, Steer);
            _steerR = new Rect(_L + Steer + 30f, _B - Steer, Steer, Steer);
            // Side-on there's no wheel to hold: DRIFT goes under the left thumb, as big as a steering button, while the
            // right holds the pedals (owner, 30 Nov 2026: "same controls but without steering").
            if (SideOn) _drift = _steerL;

            // The digital dash, as wide as the cluster: right above it on phones, in the corner otherwise.
            _dash = new Rect(stackX, (_touch ? top - Gap - 4f : _B) - DashHeight, _R - stackX, DashHeight);

            _inv = new Rect(_L, _T, 380f, 128f);
            _pause = Minimal ? new Rect(_L, _T, 96f, 64f) : new Rect(_inv.xMax + 18f, _T, 96f, 64f);
            // Leisure drives: DRIFT under PHOTO, where it is on every drive, for their bends too (owner, 30 Nov 2026: "The
            // roads should be great for drifting"); RADIO moves up beside pause.
            _radio = new Rect(_pause.xMax + 18f, _T, 170f, 64f);
            _lights = Lights ? new Rect(_radio.xMax + 14f, _T, 170f, 64f) : new Rect(_radio.xMax, _T, 0f, 64f);
            _sketch = new Rect(_L + 14f, _inv.yMax + 32f, 120f, 230f);
            _junePortrait = new Rect(_R - 140f, _T, 140f, 140f);
            _fix = new Rect(_R - Btn, _junePortrait.yMax + 48f, Btn, 96f);
            _flare = new Rect(_R - Btn, _fix.yMax + 16f, Btn, 96f);

            float leftOfTop = _touch ? (Minimal ? _lights.xMax : _pause.xMax) : (Minimal ? _L - Pad : _inv.xMax);
            _topL = leftOfTop + 30f;
            _topR = _junePortrait.x - 40f;
            _topY = _T + 78f;

            _bandL = (_steerButtons ? _steerR.xMax : (SideOn && _touch ? _drift.xMax : _L - Pad)) + 30f;
            _bandR = (_touch ? stackX : _dash.x) - 30f;
            _bandY = _B;
            if (BandWidth < 440f)
            {
                // Too narrow between the buttons (4:3 tablets): use the space above the steering
                // buttons instead, right of the damage sketch and left of the dash.
                _bandL = (Minimal ? _L - Pad : _sketch.xMax + 14f) + 30f;
                _bandR = _dash.x - 30f;
                _bandY = (_steerButtons || (SideOn && _touch) ? _steerL.y : _B) - 24f;
            }
            _hood = default;
        }

        private float TopWidth => _topR - _topL;
        private float BandWidth => _bandR - _bandL;

        /// <summary>The next slot down the top-centre column, centred on screen where it fits.</summary>
        private Rect TopSlot(float width, float height, float gapBelow = 14f)
        {
            width = Mathf.Min(width, TopWidth);
            float x = Mathf.Clamp(_W * 0.5f - width * 0.5f, _topL, _topR - width);
            var r = new Rect(x, _topY, width, height);
            _topY = r.yMax + gapBelow;
            return r;
        }

        /// <summary>The next slot up the bottom-centre strip, centred on screen where it fits.</summary>
        private Rect BandSlot(float width, float height, float gapAbove = 16f)
        {
            width = Mathf.Min(width, BandWidth);
            float x = Mathf.Clamp(_W * 0.5f - width * 0.5f, _bandL, _bandR - width);
            var r = new Rect(x, _bandY - height, width, height);
            _bandY = r.y - gapAbove;
            return r;
        }

        // ------------------------------------------------------------ drawing

        public void Draw(LevelSim sim)
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            Layout(W);
            if (_forkAge < 0.25f) DrawFork(_forkX * W, 0f, H * 0.42f, _forkSeed, 1f - _forkAge / 0.25f);
            if (sim.HandingOff)
            {
                // Hand-off (page 9): no HUD, only what's said; the panel draws itself.
                DrawWords();
                DrawDialogue(sim);
                if (_touch) DrawTouch(sim);
                else if (Input != null) Input.Buttons.Clear();
                return;
            }
            if (Silent)
            {
                DrawWords();
                DrawFuelNeedle(sim);
                DrawDoodles();
                DrawClock(sim, W);
                if (_touch) DrawTouch(sim);
                else if (Input != null) Input.Buttons.Clear();
                return;
            }
            DrawClock(sim, W);

            DrawWords();
            if (_photoFlash > 0f) ComicGui.Rect(new Rect(0, 0, W, H), new Color(1f, 1f, 1f, _photoFlash * 0.8f));
            DrawMoment(W, H);

            DrawRoute(sim);
            DrawJune(sim);
            if (!Minimal)
            {
                DrawInventory(sim);
                DrawCarSketch(sim);
                DrawBoss(sim);
            }
            DrawDash(sim);
            DrawDialogue(sim);
            DrawPrompt();
            if (sim.NearbyFind != null && sim.Outcome == LevelOutcome.Running)
            {
                // On phones the caption is the button.
                var r = BandSlot(660f, 64f);
                string name = sim.NearbyFind.Spec.DisplayName;
                if (_touch)
                {
                    _hood = r;
                    bool held = Input.Held.Contains(TouchButton.Gear);
                    ComicGui.Panel(r, held ? Color.white : ComicGui.Caption, 5f);
                    GUI.Label(new Rect(r.x + 18, r.y + 6, r.width - 36, r.height - 12), "TAP HERE: pop the hood on the " + name, ComicGui.Style(true, 30, ComicGui.Ink, TextAnchor.MiddleCenter));
                }
                else ComicGui.CaptionBox(r, Glyphs("{GEAR}: pop the hood on the " + name), 26);
            }
            if (Minimal) DrawLeisure(sim, W, H);
            DrawToasts(W, H);
            // Which build this is, faint, in the free space under the damage sketch.
            BuildInfo.Draw(new Rect(_L, _sketch.yMax + 60f, 700f, 24f));   // room for the graphics state
            if (_touch) DrawTouch(sim);
            else if (Input != null) Input.Buttons.Clear();
        }

        /// <summary>
        /// The page's time and place, as the script stamps it (docs/NINE_LEVELS.md: "Pontiac, Illinois. Saturday, 06:45"),
        /// for its first six seconds.
        /// </summary>
        private void DrawClock(LevelSim sim, float W)
        {
            string text = sim.Def.IntroCaption;
            if (string.IsNullOrEmpty(text) || sim.Time > 6f) return;
            float a = Mathf.Clamp01(sim.Time / 0.4f) * Mathf.Clamp01((6f - sim.Time) / 0.8f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            ComicGui.CaptionBox(new Rect(W * 0.5f - 330f, _T + 6f, 660f, 62f), text.ToUpperInvariant(), 28);
            GUI.color = old;
        }

        /// <summary>
        /// A silent page's only gauge: a fuel needle, where the dash would be. It flashes red near empty, and the pump
        /// mark lights up when a fuel pump is in reach with the tank under half.
        /// </summary>
        private void DrawFuelNeedle(LevelSim sim)
        {
            var r = new Rect(_dash.xMax - 230f, _dash.y + _dash.height - 140f, 220f, 130f);
            ComicGui.Panel(r, DashFace, 5f);
            var c = new Vector2(r.center.x, r.yMax - 22f);
            const float rad = 92f;
            float fuel = Mathf.Clamp01(sim.Run.Fuel / Mathf.Max(1f, sim.Spec.FuelCapacity));
            bool low = fuel < 0.22f, blink = low && Mathf.Repeat(Time.time * 2.5f, 1f) > 0.5f;
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(170f, 10f, i / 8f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                ComicGui.Line(c + d * (rad - (i % 4 == 0 ? 20f : 11f)), c + d * rad, i % 4 == 0 ? 4f : 2.5f, i < 2 ? ComicGui.Red : LcdOn);
            }
            GUI.Label(new Rect(r.x + 14f, r.yMax - 46f, 40f, 34f), "E", ComicGui.Style(true, 28, blink ? ComicGui.Red : LcdOn));
            GUI.Label(new Rect(r.xMax - 40f, r.yMax - 46f, 40f, 34f), "F", ComicGui.Style(true, 28, LcdOn));
            float na = Mathf.Lerp(170f, 10f, fuel) * Mathf.Deg2Rad;
            ComicGui.Line(c, c + new Vector2(Mathf.Cos(na), -Mathf.Sin(na)) * (rad - 8f), 5f, low ? ComicGui.Red : Color.white);
            ComicGui.Circle(new Rect(c.x - 9f, c.y - 9f, 18f, 18f), Color.white);
            bool pump = fuel < 0.5f && (sim.NearOverlook != null && sim.NearOverlook.Pump || sim.AtPump);
            if (pump || sim.AtPump)
            {
                float k = sim.AtPump ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.time * 6f);
                var pr = new Rect(r.center.x - 13f, r.y + 18f, 26f, 34f);
                ComicGui.Rect(pr, new Color(1f, 0.83f, 0.24f, k));
                ComicGui.Rect(new Rect(pr.x + 5f, pr.y + 5f, 16f, 10f), new Color(DashFace.r, DashFace.g, DashFace.b, k));
                ComicGui.Line(new Vector2(pr.xMax, pr.y + 12f), new Vector2(pr.xMax + 10f, pr.y + 22f), 3f, new Color(1f, 0.83f, 0.24f, k));
            }
        }

        /// <summary>
        /// June's doodles on a silent page (SilenceRule), on a scrap of sketchbook paper in the top-left corner, each drawn
        /// stroke by stroke as she draws it: the car, a cow, Cal's frown, then the water tower and the diner sign.
        /// </summary>
        private void DrawDoodles()
        {
            if (_doodles.Count == 0) return;
            var pencil = new Color(0.25f, 0.24f, 0.26f);
            for (int i = 0; i < _doodles.Count; i++)
            {
                var (kind, age) = _doodles[i];
                var r = new Rect(_L + 8f + i * 178f, _T + 84f, 168f, 128f);
                float tilt = (i % 2 == 0 ? -2.5f : 2f);
                var m = GUI.matrix;
                ComicGui.Rotate(tilt, r.center);
                ComicGui.Rect(r, new Color(ComicGui.Paper.r, ComicGui.Paper.g, ComicGui.Paper.b, 0.94f));
                var strokes = Doodle(kind % 5);
                float shown = Mathf.Clamp01(age / 1.6f) * strokes.Length;
                for (int s = 0; s < strokes.Length && s < shown; s++)
                {
                    var (a, b) = strokes[s];
                    float part = Mathf.Clamp01(shown - s);
                    var pa = new Vector2(r.x + a.x * r.width, r.y + a.y * r.height);
                    var pb = new Vector2(r.x + b.x * r.width, r.y + b.y * r.height);
                    ComicGui.Line(pa, Vector2.Lerp(pa, pb, part), 2.6f, pencil);
                }
                GUI.matrix = m;
            }
        }

        /// <summary>A doodle's pencil strokes, in a unit box (x right, y down).</summary>
        private static (Vector2, Vector2)[] Doodle(int kind)
        {
            var l = new List<(Vector2, Vector2)>();
            void Poly(params float[] p) { for (int i = 0; i + 3 < p.Length; i += 2) l.Add((new Vector2(p[i], p[i + 1]), new Vector2(p[i + 2], p[i + 3]))); }
            void Round(float cx, float cy, float rx, float ry, int n = 10, float a0 = 0f, float a1 = 360f)
            {
                for (int i = 0; i < n; i++)
                {
                    float t0 = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)n) * Mathf.Deg2Rad;
                    l.Add((new Vector2(cx + Mathf.Cos(t0) * rx, cy + Mathf.Sin(t0) * ry), new Vector2(cx + Mathf.Cos(t1) * rx, cy + Mathf.Sin(t1) * ry)));
                }
            }
            switch (kind)
            {
                case 0:   // the car: a low muscle coupe, side on
                    Poly(0.08f, 0.66f, 0.1f, 0.52f, 0.3f, 0.48f, 0.42f, 0.34f, 0.66f, 0.33f, 0.78f, 0.47f, 0.92f, 0.5f, 0.93f, 0.66f, 0.08f, 0.66f);
                    Round(0.27f, 0.68f, 0.08f, 0.1f); Round(0.75f, 0.68f, 0.08f, 0.1f);
                    Poly(0.45f, 0.36f, 0.45f, 0.48f); Poly(0.62f, 0.35f, 0.62f, 0.48f);
                    Poly(0.04f, 0.58f, 0.0f, 0.56f); Poly(0.04f, 0.62f, -0.01f, 0.63f);   // speed lines
                    break;
                case 1:   // a cow
                    Round(0.48f, 0.5f, 0.27f, 0.17f, 12);
                    Poly(0.28f, 0.62f, 0.27f, 0.86f); Poly(0.36f, 0.64f, 0.37f, 0.86f); Poly(0.58f, 0.64f, 0.57f, 0.86f); Poly(0.67f, 0.62f, 0.68f, 0.86f);
                    Round(0.82f, 0.4f, 0.09f, 0.1f, 8);
                    Poly(0.77f, 0.3f, 0.74f, 0.24f); Poly(0.87f, 0.3f, 0.9f, 0.24f);
                    Round(0.42f, 0.46f, 0.06f, 0.05f, 6); Round(0.56f, 0.55f, 0.05f, 0.04f, 6);
                    Poly(0.21f, 0.46f, 0.12f, 0.6f, 0.14f, 0.66f);
                    break;
                case 2:   // Cal's frown
                    Round(0.5f, 0.5f, 0.24f, 0.36f, 14);
                    Poly(0.36f, 0.36f, 0.46f, 0.4f); Poly(0.64f, 0.36f, 0.54f, 0.4f);   // the brows, down
                    Poly(0.41f, 0.45f, 0.43f, 0.45f); Poly(0.57f, 0.45f, 0.59f, 0.45f);
                    Round(0.5f, 0.78f, 0.1f, 0.06f, 6, 200f, 340f);                    // the frown
                    Poly(0.33f, 0.68f, 0.34f, 0.7f); Poly(0.66f, 0.68f, 0.65f, 0.7f); Poly(0.4f, 0.82f, 0.41f, 0.84f); Poly(0.6f, 0.82f, 0.59f, 0.84f);
                    break;
                case 3:   // the water tower
                    Round(0.5f, 0.28f, 0.18f, 0.1f, 10);
                    Poly(0.32f, 0.28f, 0.32f, 0.4f, 0.68f, 0.4f, 0.68f, 0.28f);
                    Poly(0.36f, 0.4f, 0.28f, 0.92f); Poly(0.64f, 0.4f, 0.72f, 0.92f); Poly(0.45f, 0.4f, 0.43f, 0.92f); Poly(0.55f, 0.4f, 0.57f, 0.92f);
                    Poly(0.31f, 0.62f, 0.69f, 0.62f); Poly(0.29f, 0.8f, 0.71f, 0.8f);
                    break;
                default:  // the diner's sign
                    Poly(0.12f, 0.3f, 0.88f, 0.3f, 0.88f, 0.62f, 0.12f, 0.62f, 0.12f, 0.3f);
                    Poly(0.22f, 0.38f, 0.22f, 0.54f, 0.3f, 0.5f, 0.3f, 0.42f, 0.22f, 0.38f);           // D
                    Poly(0.38f, 0.38f, 0.38f, 0.54f);                                                  // I
                    Poly(0.46f, 0.54f, 0.46f, 0.38f, 0.56f, 0.54f, 0.56f, 0.38f);                       // N
                    Poly(0.72f, 0.38f, 0.64f, 0.38f, 0.64f, 0.54f, 0.72f, 0.54f); Poly(0.64f, 0.46f, 0.7f, 0.46f);   // E
                    Poly(0.78f, 0.54f, 0.78f, 0.38f, 0.85f, 0.4f, 0.78f, 0.46f, 0.85f, 0.54f);          // R
                    Poly(0.3f, 0.62f, 0.3f, 0.9f); Poly(0.7f, 0.62f, 0.7f, 0.9f);
                    break;
            }
            return l.ToArray();
        }

        private void DrawWords()
        {
            foreach (var w in _words)
            {
                if (!ComicGui.WorldToGui(Cam, w.World, out var p)) continue;
                float t = w.Age / w.Life;
                float pop = t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) / 0.85f);
                var c = w.Color;
                c.a = 1f - Mathf.SmoothStep(0.7f, 1f, t);
                ComicGui.Lettering(p + new Vector2(0f, -t * 30f), w.Text, Mathf.RoundToInt(w.Size * pop), c, w.Angle, 4f, new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, c.a));
            }
        }

        private void DrawMoment(float W, float H)
        {
            if (_momentAge > 0.7f || _momentWord == null) return;
            float t = _momentAge / 0.7f;
            float a = 1f - Mathf.SmoothStep(0.75f, 1f, t);
            // Split-panel gutters cut across the frozen frame.
            Color gutter = new Color(ComicGui.Paper.r, ComicGui.Paper.g, ComicGui.Paper.b, a);
            Color ink = new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, a);
            ComicGui.Line(new Vector2(W * 0.38f, -20), new Vector2(W * 0.3f, H + 20), 34f, ink);
            ComicGui.Line(new Vector2(W * 0.38f, -20), new Vector2(W * 0.3f, H + 20), 22f, gutter);
            if (_momentKind != (int)ComicMoment.Photo)
            {
                ComicGui.Line(new Vector2(W * 0.3f, H * 0.62f), new Vector2(W + 20, H * 0.5f), 34f, ink);
                ComicGui.Line(new Vector2(W * 0.3f, H * 0.62f), new Vector2(W + 20, H * 0.5f), 22f, gutter);
            }
            ComicGui.Rect(new Rect(0, 0, W, 16), ink);
            ComicGui.Rect(new Rect(0, H - 16, W, 16), ink);
            float size = Mathf.Lerp(70f, 130f, Mathf.Min(1f, t * 4f));
            ComicGui.Lettering(new Vector2(W * 0.66f, H * 0.3f), _momentWord, Mathf.RoundToInt(size), new Color(1f, 0.82f, 0.2f, a), -8f, 7f, ink);
        }

        private static readonly Color DashFace = new Color(0.13f, 0.12f, 0.16f, 0.9f);
        private static readonly Color LcdOn = new Color(1f, 0.84f, 0.36f);
        private static readonly Color LcdOff = new Color(1f, 0.84f, 0.36f, 0.1f);
        private static readonly Color LcdBlock = new Color(1f, 1f, 1f, 0.09f);

        /// <summary>
        /// The digital dash: LCD speed in km/h with a drive/reverse light and a rising speed ramp,
        /// then fuel and Rush as block meters (fuel and the photo count on leisure drives).
        /// </summary>
        private void DrawDash(LevelSim sim)
        {
            var r = _dash;
            var p = sim.Player;
            ComicGui.Panel(r, DashFace, 5f);
            ComicGui.Halftone(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), new Color(1f, 1f, 1f, 0.035f), 12f);

            int kmh = Mathf.Clamp(Mathf.RoundToInt(p.SpeedKmh), 0, 999);
            ComicGui.SevenSegment(new Rect(r.x + 22, r.y + 16, 190, 84), kmh, 3, LcdOn, LcdOff, 12f);
            bool reverse = p.ForwardSpeed < -0.5f;
            var gearBox = new Rect(r.x + 232, r.y + 18, 40, 38);
            ComicGui.Rect(gearBox, reverse ? ComicGui.Red : LcdBlock);
            GUI.Label(gearBox, reverse ? "R" : "D", ComicGui.Style(true, 30, reverse ? Color.white : LcdOn, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(r.x + 230, r.y + 62, 90, 40), "KM/H", ComicGui.Style(true, 30, LcdOn));

            // Speed ramp: blocks that grow taller toward the top speed (boost included).
            float frac = kmh / Mathf.Max(1f, sim.Spec.TopSpeed * 3.6f * sim.Spec.BoostTopSpeed);
            const int bars = 12;
            float bx = r.x + 326f, gap = 5f, bw = (r.xMax - 20f - bx - (bars - 1) * gap) / bars;
            for (int i = 0; i < bars; i++)
            {
                float t = (i + 1f) / bars;
                float h = Mathf.Lerp(16f, 74f, t);
                Color c = t > 0.84f ? ComicGui.Red : (t > 0.6f ? LcdOn : ComicGui.Green);
                bool on = frac >= t - 0.5f / bars;
                ComicGui.Rect(new Rect(bx + i * (bw + gap), r.y + 100f - h, bw, h), on ? c : new Color(c.r, c.g, c.b, 0.13f));
            }

            ComicGui.Rect(new Rect(r.x + 18, r.y + 114, r.width - 36, 2), new Color(1f, 1f, 1f, 0.12f));
            float y = r.y + 124f;
            float fuel = sim.Run.Fuel / Mathf.Max(1f, sim.Spec.FuelCapacity);
            bool fuelLow = fuel < 0.22f;
            bool blink = fuelLow && Mathf.Repeat(Time.time * 2.5f, 1f) > 0.5f;
            GUI.Label(new Rect(r.x + 22, y, 72, 36), sim.Spec.Electric ? "CHG" : "FUEL", ComicGui.Style(true, 28, blink ? ComicGui.Red : LcdOn));
            ComicGui.SegmentBar(new Rect(r.x + 96, y + 6, 166, 24), fuel, 8, fuelLow ? ComicGui.Red : ComicGui.Green, LcdBlock);

            float rx = r.x + 290f;
            if (!Minimal)
            {
                float pulse = _rushPulse > 0f || sim.Rush >= 0.999f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 12f)) : 0f;
                Color rush = Color.Lerp(new Color(1f, 0.55f, 0.18f), new Color(1f, 0.95f, 0.5f), pulse);
                GUI.Label(new Rect(rx, y, 80, 36), "RUSH", ComicGui.Style(true, 28, rush));
                ComicGui.SegmentBar(new Rect(rx + 80, y + 6, r.xMax - 20f - rx - 80f, 24), sim.Rush, 10, rush, LcdBlock, 3f);
                if (p.Boosting) ComicGui.Lettering(new Vector2(r.center.x, r.y - 42f), "VRRRM!", 48, new Color(1f, 0.85f, 0.3f), 6f, 3f);
            }
            else
            {
                GUI.Label(new Rect(rx, y, r.xMax - 20f - rx, 36), "PHOTOS " + sim.Run.Photos.Count + "/" + sim.Def.Landmarks.Count, ComicGui.Style(true, 28, LcdOn, TextAnchor.MiddleRight));
            }
        }

        private void DrawCarSketch(LevelSim sim)
        {
            var d = sim.Damage;
            var r = _sketch;
            ComicGui.PaperPanel(new Rect(r.x - 14, r.y - 14, r.width + 28, r.height + 28), 4f);
            Color Health(CarPart part)
            {
                float v = d.Get(part);
                Color c = v > 0.6f ? Color.Lerp(ComicGui.Caption, ComicGui.Green, (v - 0.6f) / 0.4f) : Color.Lerp(ComicGui.Red, ComicGui.Caption, v / 0.6f);
                if (_damageFlash > 0f && _flashPart == part && Mathf.Repeat(Time.time * 10f, 1f) > 0.5f) c = Color.white;
                return c;
            }
            // Armor: the body shell.
            ComicGui.RoundRect(new Rect(r.x + 14, r.y + 6, r.width - 28, r.height - 12), ComicGui.Ink);
            ComicGui.RoundRect(new Rect(r.x + 19, r.y + 11, r.width - 38, r.height - 22), Health(CarPart.Armor));
            // Engine under the hood, glass and lights, fuel tank at the back.
            ComicGui.Rect(new Rect(r.x + 30, r.y + 20, r.width - 60, 52), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 33, r.y + 23, r.width - 66, 46), Health(CarPart.Engine));
            ComicGui.Rect(new Rect(r.x + 30, r.y + 80, r.width - 60, 26), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 33, r.y + 83, r.width - 66, 20), Health(CarPart.Lights));
            ComicGui.Rect(new Rect(r.x + 36, r.y + 170, r.width - 72, 40), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 39, r.y + 173, r.width - 78, 34), Health(CarPart.FuelTank));
            // Four tyres.
            foreach (var w in new[] { new Vector2(r.x + 2, r.y + 28), new Vector2(r.xMax - 18, r.y + 28), new Vector2(r.x + 2, r.y + 160), new Vector2(r.xMax - 18, r.y + 160) })
            {
                ComicGui.Rect(new Rect(w.x, w.y, 16, 42), ComicGui.Ink);
                ComicGui.Rect(new Rect(w.x + 3, w.y + 3, 10, 36), Health(CarPart.Tires));
            }
            if (d.EngineSmoking)
                ComicGui.Lettering(new Vector2(r.xMax + 74f, r.y + 34f), d.EngineOnFire ? "FIRE!" : "SMOKE", 32, d.EngineOnFire ? ComicGui.Red : Color.gray, -8f, 3f);
            // Phones have a FIX button for this.
            if (!_touch && sim.QuickFixAvailable && June.CanQuickFix(sim.Run.Bond))
                GUI.Label(new Rect(r.x - 14, r.yMax + 20, 220, 30), "June fix ready (F)", ComicGui.Style(false, 20, Color.white));
        }

        private void DrawInventory(LevelSim sim)
        {
            var r = _inv;
            float x = r.x, y = r.y;
            // On phones the panel is the gear button: tap it to drop or fire the selected gear.
            bool tapGear = InventoryIsGearButton(sim);
            if (tapGear && Input.Held.Contains(TouchButton.Gear)) ComicGui.Panel(r, ComicGui.Caption, 4f);
            else ComicGui.PaperPanel(r, 4f);
            var big = ComicGui.Style(true, 38, ComicGui.Ink);
            var small = ComicGui.Style(false, 22, ComicGui.Ink);
            GUI.Label(new Rect(x + 18, y + 8, 200, 44), "SCRAP " + sim.Run.Scrap, big);
            string parts = "";
            if (sim.Run.Batteries > 0) parts += "Battery x" + sim.Run.Batteries + "  ";
            if (sim.Run.SpareTires > 0) parts += "Tire x" + sim.Run.SpareTires + "  ";
            if (sim.Run.FuelLines > 0) parts += "Fuel line x" + sim.Run.FuelLines;
            GUI.Label(new Rect(x + 200, y + 14, 170, 40), parts, ComicGui.Style(false, 18, ComicGui.Ink, TextAnchor.MiddleLeft, true));
            string gear = sim.SelectedGear == GearKind.None ? "No gear" : GearName(sim.SelectedGear) + (sim.SelectedGear == GearKind.Harpoon ? (sim.HarpoonCooldown > 0 ? "  (reloading)" : "  ready") : "  x" + (sim.GearCharges.TryGetValue(sim.SelectedGear, out int n) ? n : 0));
            string gearLine = tapGear ? (sim.SelectedGear == GearKind.Harpoon ? "TAP TO FIRE: " : "TAP TO DROP: ") + gear : "GEAR: " + gear;
            GUI.Label(new Rect(x + 18, y + 58, 360, 30), gearLine, tapGear ? ComicGui.Style(false, 22, ComicGui.Red) : small);
            GUI.Label(new Rect(x + 18, y + 88, 360, 30), sim.SectionName != "" ? "Section: " + sim.SectionName : sim.Def.Location, small);
        }

        public static string GearName(GearKind k)
        {
            switch (k)
            {
                case GearKind.OilSlick: return "Oil slick";
                case GearKind.Caltrops: return "Caltrops";
                case GearKind.SmokeScreen: return "Smoke";
                case GearKind.Harpoon: return "Harpoon";
                default: return "None";
            }
        }

        private void DrawBoss(LevelSim sim)
        {
            var b = sim.Boss;
            if (b == null || b.Removed || b.Defeated) return;
            var r = TopSlot(600f, 92f, 18f);
            ComicGui.Panel(r, new Color(0.25f, 0.12f, 0.1f), 4f);
            ComicGui.Lettering(new Vector2(r.center.x, r.y + 22), b.Def.Name.ToUpperInvariant(), 36, new Color(1f, 0.6f, 0.25f), 0f, 3f);
            float bw = (r.width - 80f) / 3f;
            var s = ComicGui.Style(false, 16, Color.white, TextAnchor.MiddleCenter);
            if (b.Def.Whips > 0)
            {
                // A grader: a mark for each tail-whip it has to take in its back wheels.
                float mw = (r.width - 40f - (b.Def.Whips - 1) * 16f) / b.Def.Whips;
                for (int i = 0; i < b.Def.Whips; i++)
                    ComicGui.Bar(new Rect(r.x + 20f + i * (mw + 16f), r.y + 52, mw, 18), i < b.Whips ? 0f : 1f, new Color(1f, 0.7f, 0.2f), new Color(0.15f, 0.1f, 0.1f));
                GUI.Label(new Rect(r.x, r.y + 70, r.width, 20), "WHIP ITS BACK WHEELS: DRIFT INTO IT", s);
                return;
            }
            if (b.Def.Heavy)
            {
                // Bishop's Prelate (pages 8 and 9): too heavy to ram, so no tanks or winch to break; the bar says what
                // to do instead. (The recording of 1 Dec 2026 showed the tow rig's tanks and winch under his name.)
                GUI.Label(new Rect(r.x, r.y + 50, r.width, 34), "TOO HEAVY TO RAM: STAY AHEAD OF HIM", ComicGui.Style(false, 20, Color.white, TextAnchor.MiddleCenter));
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                float bx = r.x + 20f + i * (bw + 20f);
                float v = i == 0 ? b.TankL / b.Def.TankHp : (i == 1 ? b.Winch / b.Def.WinchHp : b.TankR / b.Def.TankHp);
                Color c = i == 1 ? new Color(0.7f, 0.8f, 0.9f) : new Color(1f, 0.7f, 0.2f);
                ComicGui.Bar(new Rect(bx, r.y + 52, bw, 18), v, c, new Color(0.15f, 0.1f, 0.1f));
                string label = i == 0 ? "LEFT TANK" : (i == 1 ? (b.HookDisabled ? "HOOK DOWN" : "WINCH") : "RIGHT TANK");
                GUI.Label(new Rect(bx, r.y + 70, bw, 20), label, s);
            }
        }

        private void DrawRoute(LevelSim sim)
        {
            float x0 = Mathf.Max(_W * 0.5f - 320f, _topL), x1 = Mathf.Min(_W * 0.5f + 320f, _topR);
            var r = new Rect(x0, _T + 6f, Mathf.Max(120f, x1 - x0), 34f);
            ComicGui.Rect(new Rect(r.x, r.center.y - 3, r.width, 6), ComicGui.Ink);
            float end = Mathf.Max(1f, sim.Def.EndMainS);
            foreach (var cp in sim.Def.Checkpoints)
            {
                float x = r.x + r.width * Mathf.Clamp01(cp.MainS / end);
                ComicGui.Rect(new Rect(x - 3, r.y + 4, 6, 26), ComicGui.Ink);
            }
            for (int i = 1; i < sim.Track.Paths.Count; i++)
            {
                var det = sim.Track.Paths[i];
                float a = r.x + r.width * Mathf.Clamp01(det.JoinMainS / end), b = r.x + r.width * Mathf.Clamp01(det.LeaveMainS / end);
                ComicGui.Rect(new Rect(a, r.y - 2, b - a, 6), new Color(0.6f, 0.5f, 0.3f));
            }
            if (sim.Def.Boss != null)
            {
                float x = r.x + r.width * Mathf.Clamp01(sim.Def.Boss.TriggerMainS / end);
                ComicGui.Lettering(new Vector2(x, r.y - 6), "!", 30, ComicGui.Red, 0f, 2f);
            }
            float px = r.x + r.width * sim.Progress01;
            ComicGui.Circle(new Rect(px - 13, r.center.y - 13, 26, 26), ComicGui.Ink);
            ComicGui.Circle(new Rect(px - 9, r.center.y - 9, 18, 18), ComicGui.Red);
            // The destination, under the end of the strip.
            var label = new Rect(r.xMax - 400f, r.yMax + 2f, 400f, 30f);
            string dest = sim.Def.SafeStopName ?? "";
            GUI.Label(new Rect(label.x + 2, label.y + 2, label.width, label.height), dest, ComicGui.Style(true, 26, ComicGui.Ink, TextAnchor.MiddleRight));
            GUI.Label(label, dest, ComicGui.Style(true, 26, Color.white, TextAnchor.MiddleRight));
        }

        private void DrawJune(LevelSim sim)
        {
            // June's portrait: yellow raincoat, a big puff of curly hair.
            var r = _junePortrait;
            ComicGui.Circle(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), ComicGui.Ink);
            ComicGui.Circle(r, new Color(0.55f, 0.75f, 0.85f));
            ComicGui.Circle(new Rect(r.x + 22, r.y + 8, 96, 84), new Color(0.15f, 0.1f, 0.08f));
            ComicGui.Circle(new Rect(r.x + 38, r.y + 34, 64, 70), new Color(0.48f, 0.3f, 0.2f));
            ComicGui.Circle(new Rect(r.x + 14, r.y + 96, 112, 70), new Color(1f, 0.82f, 0.2f));
            ComicGui.Circle(new Rect(r.x + 52, r.y + 58, 9, 11), ComicGui.Ink);
            ComicGui.Circle(new Rect(r.x + 79, r.y + 58, 9, 11), ComicGui.Ink);
            // Abilities she has unlocked (Bond itself stays hidden).
            float bond = sim.Run.Bond;
            string[] icons = { "EYES", "FUEL", "FIX", "FLARE" };
            for (int i = 0; i < icons.Length; i++)
            {
                bool on = bond >= June.Thresholds[i];
                var ir = new Rect(r.xMax - 4 * 38f + 4f + i * 38f, r.yMax + 10, 34, 22);
                ComicGui.Rect(ir, on ? ComicGui.Caption : new Color(0.3f, 0.28f, 0.3f, 0.6f));
                GUI.Label(ir, icons[i], ComicGui.Style(false, 12, on ? ComicGui.Ink : Color.gray, TextAnchor.MiddleCenter));
            }
        }

        private void DrawDialogue(LevelSim sim)
        {
            var dlg = sim.Dialogue;
            DialogueLine line = dlg.CurrentLine ?? dlg.Bark;
            if (line == null) return;

            // Choices take the bottom of the free strip first, so a line from below sits above them.
            if (dlg.AwaitingChoice) DrawChoices(dlg, line.Choices);

            string text = line.Text;
            const int size = 28;
            switch (line.Who)
            {
                case Speaker.June:
                {
                    // From her portrait, down the right of the top column.
                    float right = _junePortrait.x - 46f;
                    float width = Mathf.Min(560f, 140f + text.Length * 11f, right - _topL);
                    float h = ComicGui.BalloonHeight(text, width, size);
                    var r = new Rect(right - width, _topY, width, h);
                    _topY = r.yMax + 16f;
                    ComicGui.Balloon(r, text, new Vector2(_junePortrait.x + 6f, _junePortrait.y + 84f), size, Color.white, text.EndsWith("!"));
                    break;
                }
                case Speaker.Cal:
                {
                    // Cal's lines rise from the car, at the bottom of the screen.
                    float width = Mathf.Min(620f, 140f + text.Length * 11f, BandWidth);
                    float h = ComicGui.BalloonHeight(text, width, size);
                    var r = BandSlot(width, h, 60f);
                    ComicGui.Balloon(r, text, new Vector2(r.center.x + 40f, r.y - 44f), size);
                    break;
                }
                case Speaker.Narrator:
                {
                    float width = Mathf.Min(620f, 140f + text.Length * 11f, TopWidth);
                    float h = ComicGui.BalloonHeight(text, width, 26);
                    ComicGui.CaptionBox(TopSlot(width, h), text, 26);
                    break;
                }
                default:
                {
                    // Radio voices: a boxed transmission with the speaker's name above it.
                    float width = Mathf.Min(620f, 140f + text.Length * 11f, BandWidth);
                    float h = ComicGui.BalloonHeight(text, width, size) + 10f;
                    var slot = BandSlot(width, h + 36f);
                    var r = new Rect(slot.x, slot.y + 36f, slot.width, h);
                    ComicGui.Panel(r, new Color(0.85f, 0.92f, 0.95f), 4f);
                    string who = line.Who == Speaker.Kessler ? "DR. KESSLER (RADIO)" : line.Who == Speaker.Saint ? "RUST SAINT (CB)" : line.Who == Speaker.Bishop ? "BISHOP (RADIO)" : line.Who == Speaker.Park ? "DR. PARK (RADIO)" : "RADIO";
                    GUI.Label(new Rect(slot.x + 16, slot.y + 2, 400, 30), who, ComicGui.Style(true, 26, ComicGui.Ink));
                    GUI.Label(new Rect(slot.x + 14, slot.y, 400, 30), who, ComicGui.Style(true, 26, Color.white));
                    GUI.Label(new Rect(r.x + 16, r.y + 6, r.width - 32, r.height - 12), text, ComicGui.Style(false, size, ComicGui.Ink, TextAnchor.MiddleCenter, true));
                    break;
                }
            }
        }

        /// <summary>Answer cards along the bottom strip: a row when there's room, else a column.</summary>
        private void DrawChoices(DialogueRunner dlg, List<DialogueChoice> choices)
        {
            int n = choices.Count;
            const float gap = 24f;
            bool row = n * 300f + (n - 1) * gap <= BandWidth;
            float bw = row ? Mathf.Min(520f, (BandWidth - (n - 1) * gap) / n) : Mathf.Min(640f, BandWidth);
            float bh = row ? 96f : 72f;
            var area = row ? BandSlot(n * bw + (n - 1) * gap, bh, 22f) : BandSlot(bw, n * bh + (n - 1) * 14f, 22f);
            float timerW = Mathf.Min(400f, area.width);
            ComicGui.Bar(new Rect(area.center.x - timerW * 0.5f, area.y - 24f, timerW, 10f), 1f - dlg.LineTime / DialogueRunner.ChoiceTimeout, ComicGui.Caption, new Color(0.2f, 0.2f, 0.2f));
            _bandY -= 20f;
            for (int i = 0; i < n; i++)
            {
                var br = row ? new Rect(area.x + i * (bw + gap), area.y, bw, bh) : new Rect(area.x, area.y + i * (bh + 14f), bw, bh);
                ComicGui.Panel(br, ComicGui.Paper, 4f);
                GUI.Label(new Rect(br.x + 10, br.y + 4, 40, br.height - 8), (i + 1).ToString(), ComicGui.Style(true, 36, ComicGui.Red));
                GUI.Label(new Rect(br.x + 46, br.y + 4, br.width - 56, br.height - 8), choices[i].Text, ComicGui.Style(false, 24, ComicGui.Ink, TextAnchor.MiddleLeft, true));
                if (ComicGui.Hit(br)) Input?.Choose(i);
            }
        }

        private void DrawPrompt()
        {
            if (_prompt == null || _promptAge > _promptLife) return;
            float a = Mathf.Clamp01((_promptLife - _promptAge) * 3f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            float width = Mathf.Min(900f, 200f + _prompt.Length * 12f, TopWidth);
            float h = Mathf.Max(64f, ComicGui.BalloonHeight(_prompt, width, 26));
            ComicGui.CaptionBox(TopSlot(width, h), _prompt, 26);
            GUI.color = old;
        }

        private void DrawToasts(float W, float H)
        {
            for (int i = 0; i < _toasts.Count; i++)
            {
                var t = _toasts[i];
                float a = Mathf.Clamp01((t.Life - t.Age) * 2f) * Mathf.Clamp01(t.Age * 6f);
                var c = t.Color;
                c.a = a;
                ComicGui.Lettering(new Vector2(W * 0.5f, H * 0.5f - 120f - i * 50f - t.Age * 14f), t.Text, 40, c, 0f, 3f, new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, a));
            }
        }

        private void DrawLeisure(LevelSim sim, float W, float H)
        {
            // Fuel and the photo count live on the dash; the rest stacks up the bottom strip.
            if (sim.HoldingAtOverlook)
                ComicGui.CaptionBox(BandSlot(520f, 60f), Glyphs("Hold {ACCEL} to drive on"), 24);
            if (sim.LandmarkInView != null)
            {
                // Viewfinder corners inside the safe area, and a hint.
                float l = 70f, w = 8f;
                float x0 = _L + 16f, y0 = _T + 16f, x1 = _R - 16f, y1 = _B - 16f;
                Color c = new Color(1f, 1f, 1f, 0.85f);
                ComicGui.Rect(new Rect(x0, y0, l, w), c); ComicGui.Rect(new Rect(x0, y0, w, l), c);
                ComicGui.Rect(new Rect(x1 - l, y0, l, w), c); ComicGui.Rect(new Rect(x1 - w, y0, w, l), c);
                ComicGui.Rect(new Rect(x0, y1 - w, l, w), c); ComicGui.Rect(new Rect(x0, y1 - l, w, l), c);
                ComicGui.Rect(new Rect(x1 - l, y1 - w, l, w), c); ComicGui.Rect(new Rect(x1 - w, y1 - l, w, l), c);
                ComicGui.CaptionBox(BandSlot(560f, 60f), Glyphs("{PHOTO}: photograph " + sim.LandmarkInView.Name), 26);
            }
            if (_radioName != null && _radioAge < 4f)
                ComicGui.CaptionBox(BandSlot(440f, 60f), "RADIO: " + _radioName, 26);
        }

        private bool InventoryIsGearButton(LevelSim sim) =>
            _touch && !Minimal && sim.SelectedGear != GearKind.None && sim.NearbyFind == null && sim.Outcome == LevelOutcome.Running;

        private void DrawTouch(LevelSim sim)
        {
            var b = Input.Buttons;
            b.Clear();
            float s = ComicGui.Scale;
            Rect ToScreen(Rect r) => new Rect(r.x * s, r.y * s, r.width * s, r.height * s);
            // See-through controls over the road, like frosted glass: a faint white wash, a thin white ring and
            // soft lettering, so the game shows through; lit yellow while held. Pedals are tall panels with a
            // sub-label; the rest are rings.
            // PHOTO blinks lit while a landmark is in the viewfinder (owner's playtest, 29 Nov 2026: no photo taken in
            // Level 8, the prompt a small caption under June's choices and the button dim).
            bool photoNow = sim.LandmarkInView != null && Mathf.Repeat(Time.unscaledTime, 0.7f) < 0.45f;
            // DRIFT stays lit while the cue holds the drift round a run of curves for the player (DriftCue.Holding): the
            // tap's drift is seen to last to the run's end.
            bool On(TouchButton id) => Input.Held.Contains(id) || (id == TouchButton.Photo && photoNow)
                                       || (id == TouchButton.Handbrake && sim.DriftCue.Holding);
            Color Wash(TouchButton id) => On(id) ? ComicGui.ControlHeldWash : ComicGui.ControlWash;
            Color Line(TouchButton id, Color idle) => On(id) ? ComicGui.ControlHeld : idle;
            void Pedal(TouchButton id, Rect r, string label, string sub)
            {
                ComicGui.Rect(r, Wash(id));
                ComicGui.Outline(r, Line(id, ComicGui.ControlLine), 3f);
                ComicGui.GhostLettering(new Vector2(r.center.x, r.y + r.height * 0.40f), label, 52, Line(id, ComicGui.ControlText), -4f);
                ComicGui.GhostLettering(new Vector2(r.center.x, r.y + r.height * 0.74f), sub, 24, Line(id, ComicGui.ControlText));
                b[id] = ToScreen(r);
            }
            void Ring(TouchButton id, Rect r, string label, bool accent, int size = 36, bool show = true)
            {
                if (!show) return;
                float d = Mathf.Min(r.width, r.height);
                var c = new Rect(r.center.x - d * 0.5f, r.center.y - d * 0.5f, d, d);
                ComicGui.Circle(c, Wash(id));
                ComicGui.ThinRing(c, Line(id, accent ? ComicGui.ControlAccent : ComicGui.ControlLine));
                ComicGui.GhostLettering(c.center, label, size, Line(id, accent ? ComicGui.ControlAccent : ComicGui.ControlText), -4f);
                b[id] = ToScreen(r);
            }
            // The drift cue (DriftCue): while time runs slow before a bend, DRIFT glows and rings ripple out from it,
            // a new one every half second, so the thumb knows where to go.
            void Ripple(Rect r)
            {
                float d = Mathf.Min(r.width, r.height);
                var c = new Rect(r.center.x - d * 0.5f, r.center.y - d * 0.5f, d, d);
                float t = Time.unscaledTime;
                ComicGui.Circle(c, new Color(1f, 0.83f, 0.24f, 0.18f + 0.12f * Mathf.Sin(t * 12f)));
                ComicGui.ThinRing(c, ComicGui.ControlHeld);
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Repeat(t * 2f + i / 3f, 1f);
                    float rd = d * (1f + 0.9f * k);
                    ComicGui.Ring(new Rect(r.center.x - rd * 0.5f, r.center.y - rd * 0.5f, rd, rd), new Color(1f, 0.83f, 0.24f, 0.8f * (1f - k)));
                }
            }
            void Round(TouchButton id, Rect r, bool left)
            {
                ComicGui.Circle(r, Wash(id));
                ComicGui.ThinRing(r, Line(id, ComicGui.ControlLine));
                float h = r.height * 0.32f, w = h * 0.55f;
                var chevron = new Rect(r.center.x - w * 0.5f + (left ? -4f : 4f), r.center.y - h * 0.5f, w, h);
                ComicGui.Chevron(chevron, left, Line(id, ComicGui.ControlText), 26f, 0.18f);
                b[id] = ToScreen(r);
            }
            void Pause(Rect r)
            {
                // A small glass disc like the rest; the whole rect still takes the tap.
                float d = r.height;
                var c = new Rect(r.center.x - d * 0.5f, r.center.y - d * 0.5f, d, d);
                ComicGui.Circle(c, Wash(TouchButton.Pause));
                ComicGui.ThinRing(c, Line(TouchButton.Pause, ComicGui.ControlLine));
                ComicGui.GhostLettering(c.center, "II", 30, Line(TouchButton.Pause, ComicGui.ControlText));
                b[TouchButton.Pause] = ToScreen(r);
            }
            if (_steerButtons)
            {
                Round(TouchButton.Left, _steerL, true);
                Round(TouchButton.Right, _steerR, false);
            }
            Pedal(TouchButton.Gas, _gas, "GAS", "FORWARD");
            Pedal(TouchButton.Brake, _brake, "BRAKE", "STOP / BACK");
            Pause(_pause);
            if (!Minimal)
            {
                Ring(TouchButton.Boost, _boost, "BOOST", true, 38);
                Ring(TouchButton.Handbrake, _drift, "DRIFT", false, SideOn ? 52 : 38);
                if (sim.DriftCue.Active) Ripple(_drift);
                Ring(TouchButton.QuickFix, _fix, "FIX", false, 30, June.CanQuickFix(sim.Run.Bond));
                Ring(TouchButton.Flare, _flare, "FLARE", false, 28, June.CanFlare(sim.Run.Bond));
                // No GEAR button: the hood caption or the inventory panel stands in for it.
                if (_hood.width > 0f) b[TouchButton.Gear] = ToScreen(_hood);
                else if (InventoryIsGearButton(sim)) b[TouchButton.Gear] = ToScreen(_inv);
            }
            else
            {
                Ring(TouchButton.Photo, _boost, "PHOTO", true, 34);
                Ring(TouchButton.Handbrake, _drift, "DRIFT", false, SideOn ? 52 : 38);
                if (sim.DriftCue.Active) Ripple(_drift);
                ComicGui.Rect(_radio, Wash(TouchButton.Radio));
                ComicGui.Outline(_radio, Line(TouchButton.Radio, ComicGui.ControlLine), 3f);
                ComicGui.GhostLettering(_radio.center, "RADIO", 28, Line(TouchButton.Radio, ComicGui.ControlText));
                b[TouchButton.Radio] = ToScreen(_radio);
                if (Lights)
                {
                    ComicGui.Rect(_lights, Wash(TouchButton.Lights));
                    ComicGui.Outline(_lights, Line(TouchButton.Lights, ComicGui.ControlLine), 3f);
                    ComicGui.GhostLettering(_lights.center, sim.LightsOff ? "LIGHTS ON" : "LIGHTS OFF", 26, Line(TouchButton.Lights, ComicGui.ControlText));
                    b[TouchButton.Lights] = ToScreen(_lights);
                }
            }
        }
    }
}
