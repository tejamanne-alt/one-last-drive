using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The end of a page (docs/NINE_LEVELS.md, "Every level ends in its panel"). As the car reaches the end of the road in
    /// the page's frame, the game freezes: a shutter flash, and the frame becomes a panel in June's sketchbook.
    /// <list type="bullet">
    /// <item>A paper gutter closes in round the frame with an ink border, and June's pencil construction lines run past
    /// its corners.</item>
    /// <item>The page's caption sits top left, and a line spoken on the panel (page 2: June's first words) in a balloon
    /// over the car.</item>
    /// <item>The three ticks come one by one in the margin: Arrived, Ink, Kept. The frame starts as pencil (grey), and
    /// each tick earned colours it a third of the way in, so three ticks colour it in full and fewer leave pencil showing
    /// through.</item>
    /// </list>
    /// Time stands still under it (Time.timeScale 0: the dead, the dust and the wheels stop). A tap turns the page once
    /// the ticks are in.
    /// </summary>
    public sealed class PanelFreeze
    {
        private const float Close = 0.35f;       // seconds for the gutter to close in
        private const float FirstTick = 0.9f, TickEvery = 0.55f;
        private const float Pencil = 0.9f;       // how grey the frame starts (ComicPostFX.Desaturate)
        public bool Done { get; private set; }

        private readonly DriveSession _session;
        private readonly ComicPostFX _post;
        private readonly PanelRunDef _def;
        private readonly PageGrade _grade;
        private readonly Vector2? _car;          // the car on screen as it froze, GUI units
        // The frame as it froze: the camera and the car, put back every frame while the panel is up. (A Unity check of
        // 30 Nov 2026 found the frozen panel jumping between two camera poses, the car at 0.22 and 0.45 across in turn:
        // the freeze owns its picture, so nothing else can move it.)
        private readonly Vector3 _camPos, _carPos;
        private readonly Quaternion _camRot, _carRot;
        private readonly float _camFov;
        private float _t;
        private int _ticked;

        public PanelFreeze(DriveSession session, ComicPostFX post)
        {
            _session = session;
            _post = post;
            _def = session.Def.Panel;
            _grade = session.Sim.Grade;
            _car = session.CarOnScreen();
            var cam = session.Camera;
            _camPos = cam.transform.position; _camRot = cam.transform.rotation; _camFov = cam.Cam.fieldOfView;
            if (session.PlayerView != null) { _carPos = session.PlayerView.transform.position; _carRot = session.PlayerView.transform.rotation; }
            Time.timeScale = 0f;
            if (_post != null) { _post.Flash = Mathf.Max(_post.Flash, 0.8f); _post.Desaturate = Pencil; }
            AudioDirector.Instance?.StopEngine();
            AudioDirector.Instance?.Sfx(SfxKind.CameraShutter);
            // A lights-off page is driven dark into its frame, and the headlights come on by themselves for it, as frame
            // 5 has them (docs/NINE_LEVELS.md page 6).
            if (_session.Def.LightsRule && _session.PlayerView != null) _session.PlayerView.SetHeadlights(true);
        }

        private bool Earned(int i) => i == 0 ? _grade.Arrived : i == 1 ? _grade.Ink : _grade.Kept;
        private float TickAt(int i) => FirstTick + i * TickEvery;
        private bool CanTurn => _t > TickAt(2) + 0.8f;

        public void Update(float dt)
        {
            _t += dt;
            Hold();
            // Each tick as it comes: a pencil scratch, and the colour comes in by a third if it was earned.
            while (_ticked < 3 && _t >= TickAt(_ticked))
            {
                if (Earned(_ticked)) AudioDirector.Instance?.Sfx(SfxKind.UiConfirm);
                _ticked++;
            }
            int earned = 0;
            for (int i = 0; i < _ticked; i++) if (Earned(i)) earned++;
            if (_post != null) _post.Desaturate = Mathf.MoveTowards(_post.Desaturate, Pencil * (1f - earned / 3f), dt * 1.5f);
        }

        /// <summary>Puts the frozen frame back: the camera where it stood, the car where it stopped.</summary>
        public void Hold()
        {
            var cam = _session.Camera;
            cam.transform.SetPositionAndRotation(_camPos, _camRot);
            cam.Cam.fieldOfView = _camFov;
            if (_session.PlayerView != null) _session.PlayerView.transform.SetPositionAndRotation(_carPos, _carRot);
        }

        /// <summary>A tap: turns the page once the ticks are in (before that, hurries them).</summary>
        public void Advance()
        {
            if (CanTurn) Done = true;
            else _t = Mathf.Max(_t, TickAt(2) + 0.8f);
        }

        public void Dispose()
        {
            Time.timeScale = 1f;
            if (_post != null) _post.Desaturate = 0f;
        }

        public void Draw()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = 1080f;
            float k = Mathf.SmoothStep(0f, 1f, _t / Close);
            float m = Mathf.Lerp(0f, 34f, k);                      // the gutter
            var panel = new Rect(m, m, W - 2f * m, H - 2f * m);
            ComicGui.Rect(new Rect(0f, 0f, W, m), ComicGui.Paper);
            ComicGui.Rect(new Rect(0f, H - m, W, m), ComicGui.Paper);
            ComicGui.Rect(new Rect(0f, m, m, H - 2f * m), ComicGui.Paper);
            ComicGui.Rect(new Rect(W - m, m, m, H - 2f * m), ComicGui.Paper);
            if (k < 0.99f) return;
            // A storm page's panel keeps its fork of lightning on the right, as frame 4 has it.
            if (_session.Def.LightningEvery > 0f) Hud.DrawFork(panel.x + panel.width * 0.8f, panel.y + panel.height * 0.18f, panel.y + panel.height * 0.5f, 4, 0.95f);
            ComicGui.Outline(panel, ComicGui.Ink, 6f);
            PencilLines(panel);

            if (!string.IsNullOrEmpty(_def.Caption))
                ComicGui.CaptionBox(new Rect(panel.x + 26f, panel.y + 22f, 560f, 64f), _def.Caption.ToUpperInvariant(), 30);
            string line = _grade.Ink && !string.IsNullOrEmpty(_def.SayInk) ? _def.SayInk : _def.Say;
            if (!string.IsNullOrEmpty(line) && _t > 0.5f)
            {
                Vector2 car = _car ?? new Vector2(W * _def.CarX, H * (1f - _def.CarLow) - 120f);
                const float bw = 560f;
                float bh = ComicGui.BalloonHeight(line, bw, 30);
                float bx = Mathf.Clamp(car.x - bw * 0.35f, panel.x + 30f, panel.xMax - bw - 30f);
                float by = Mathf.Clamp(car.y - bh - 150f, panel.y + 110f, panel.yMax - bh - 200f);
                ComicGui.Balloon(new Rect(bx, by, bw, bh), line, car + new Vector2(0f, -40f), 30);
            }
            Ticks(new Rect(panel.xMax - 330f, panel.yMax - 230f, 300f, 200f));
            if (CanTurn)
            {
                float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                ComicGui.Lettering(new Vector2(W * 0.5f, panel.yMax - 40f), "TAP TO TURN THE PAGE", 30, new Color(1f, 1f, 1f, a), 0f, 3f);
            }
        }

        /// <summary>June's light pencil construction lines along each edge, running past the corners.</summary>
        private void PencilLines(Rect r)
        {
            var c = new Color(0.32f, 0.3f, 0.3f, 0.55f);
            int seed = (_session.Def.Number * 7919) & 255;
            for (int i = 0; i < 2; i++)
            {
                float j = ((seed >> i) & 3) * 1.5f, o = 8f + i * 7f;
                ComicGui.Line(new Vector2(r.x - 40f - j, r.y - o), new Vector2(r.xMax + 30f, r.y - o + 2f - j * 0.5f), 1.6f, c);
                ComicGui.Line(new Vector2(r.x - 30f, r.yMax + o + j * 0.4f), new Vector2(r.xMax + 45f - j, r.yMax + o), 1.6f, c);
                ComicGui.Line(new Vector2(r.x - o, r.y - 45f + j), new Vector2(r.x - o + 2f, r.yMax + 35f), 1.6f, c);
                ComicGui.Line(new Vector2(r.xMax + o + j * 0.3f, r.y - 30f), new Vector2(r.xMax + o, r.yMax + 40f + j), 1.6f, c);
            }
        }

        /// <summary>The three ticks in June's margin, one by one: a pencil tick for each earned, a dash for each not.</summary>
        private void Ticks(Rect r)
        {
            ComicGui.PaperPanel(r, 5f);
            string[] names = { "ARRIVED", "INK", "KEPT" };
            float row = (r.height - 20f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float y = r.y + 10f + i * row;
                ComicGui.Text(new Rect(r.x + 24f, y, 190f, row), names[i], ComicGui.Style(true, 34, ComicGui.Ink));
                float age = _t - TickAt(i);
                if (age < 0f) continue;
                float g = Mathf.Clamp01(age / 0.25f);   // the stroke drawing in
                var box = new Rect(r.xMax - 82f, y + row * 0.5f - 22f, 48f, 44f);
                if (Earned(i))
                {
                    Vector2 a = new Vector2(box.x, box.y + 24f), b = new Vector2(box.x + 16f, box.yMax), c = new Vector2(box.xMax + 6f, box.y - 6f);
                    float first = Mathf.Clamp01(g * 2.5f), second = Mathf.Clamp01(g * 2.5f - 1f);
                    ComicGui.Line(a, Vector2.Lerp(a, b, first), 6f, ComicGui.Ink);
                    if (second > 0f) ComicGui.Line(b, Vector2.Lerp(b, c, second), 6f, ComicGui.Ink);
                }
                else ComicGui.Line(new Vector2(box.x + 4f, box.center.y), new Vector2(box.x + 4f + 36f * g, box.center.y + 2f), 4f, new Color(0.4f, 0.38f, 0.36f));
            }
        }
    }
}
