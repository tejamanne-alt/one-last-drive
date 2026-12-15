using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Plays a cutscene as animated comic pages (Story.cs, Cutscenes). Each panel is a live 3D shot of the level, framed
    /// from the car, snapped into a render texture through the comic post effect, then slid, split or zoomed onto a paper
    /// page with captions and speech balloons; or a drawn panel: June's sketchbook, her pencil of a page's frame, or Cal's
    /// watch with her tape under it.
    /// Every caption is read by the narrator and every balloon said by its speaker, one after another once the panel has
    /// slid in, and each balloon appears as it's said. A panel holds until its last word, so the voices are never cut
    /// off (owner, 15 Dec 2026: "Complete the whole game, with all sub scenes and voices").
    /// </summary>
    public sealed class CutscenePlayer
    {
        private const float SlideIn = 0.45f, Between = 0.25f, After = 0.6f;

        private readonly List<ComicPage> _pages;
        private readonly DriveSession _stage;
        private readonly Camera _panelCam;
        private readonly Dictionary<ComicPanel, RenderTexture> _shots = new Dictionary<ComicPanel, RenderTexture>();
        private int _page;
        private int _panel;
        private float _panelTime;
        private float _pageTime;
        private int _cue;            // the current panel's voices started so far (its caption, then its balloons)
        private float _cueAt;        // when the next one starts, in panel time
        private Texture2D _route, _pencil;

        public bool Done { get; private set; }

        public CutscenePlayer(List<ComicPage> pages, DriveSession stage, Transform parent)
        {
            _pages = pages ?? new List<ComicPage>();
            _stage = stage;
            var go = new GameObject("PanelCamera");
            go.transform.SetParent(parent, false);
            _panelCam = go.AddComponent<Camera>();
            _panelCam.enabled = false;
            _panelCam.farClipPlane = 2800f;   // the land's far tiles reach 2.6 km (LandTerrain)
            _panelCam.clearFlags = CameraClearFlags.Skybox;
            var fx = go.AddComponent<ComicPostFX>();
            fx.Tier = GraphicsTier.Current;
            if (stage != null) fx.ApplyLook(stage.Look);
            if (_pages.Count == 0) Done = true;
            StartPanel();
        }

        public void Skip()
        {
            Done = true;
            AudioDirector.Instance?.StopVoice();
        }

        public void Advance()
        {
            if (Done) return;
            var page = _pages[_page];
            if (_panel < page.Panels.Count - 1) _panel++;
            else if (_page < _pages.Count - 1) { _page++; _panel = 0; _pageTime = 0f; }
            else { Skip(); return; }
            StartPanel();
        }

        private void StartPanel()
        {
            _panelTime = 0f;
            _cue = 0;
            _cueAt = SlideIn;
        }

        public void Update(float dt)
        {
            if (Done) return;
            _panelTime += dt;
            _pageTime += dt;
            var page = _pages[_page];
            // Snap the shots outside OnGUI: rendering a camera mid-GUI is asking for trouble.
            var pr = PageRect();
            for (int i = 0; i <= _panel && i < page.Panels.Count; i++)
            {
                var p = page.Panels[i];
                if (Drawn(p.Shot)) continue;
                var r = PanelRect(pr, p);
                Shot(p, r.width, r.height);
            }
            var panel = page.Panels[_panel];
            var cues = Cues(panel);
            while (_cue < cues.Count && _panelTime >= _cueAt)
            {
                var (who, text) = cues[_cue++];
                AudioDirector.Instance?.Voice(who, text);
                _cueAt = _panelTime + Spoken(who, text) + Between;
            }
            if (_cue >= cues.Count && _panelTime > Mathf.Max(panel.Hold, _cueAt - Between + After)) Advance();
        }

        /// <summary>What a panel says, in order: its caption (the narrator), then its balloons.</summary>
        private static List<(Speaker who, string text)> Cues(ComicPanel p)
        {
            var list = new List<(Speaker, string)>();
            if (!string.IsNullOrEmpty(p.Caption)) list.Add((Speaker.Narrator, p.Caption));
            foreach (var b in p.Balloons) list.Add((b.Who, b.Text));
            return list;
        }

        /// <summary>Seconds a line takes: its clip, or, with none, as long as it takes to read.</summary>
        private static float Spoken(Speaker who, string text)
        {
            float s = Voicing.Length(who, text);
            return s > 0f ? s : Mathf.Clamp(0.6f + text.Length * 0.05f, 1.2f, 5f);
        }

        private static bool Drawn(string shot) => shot == "sketchbook" || shot.StartsWith("sketch:") || shot.StartsWith("watch:");

        private static Rect PageRect()
        {
            float W = ComicGui.Width, H = ComicGui.Height;
            float pageH = H - 60f, pageW = Mathf.Min(W - 60f, pageH * 1.45f);
            return new Rect(W * 0.5f - pageW * 0.5f, 30f, pageW, pageH);
        }

        private static Rect PanelRect(Rect pr, ComicPanel p) =>
            new Rect(pr.x + p.X * pr.width + 12f, pr.y + p.Y * pr.height + 12f, p.W * pr.width - 24f, p.H * pr.height - 24f);

        public void Dispose()
        {
            AudioDirector.Instance?.StopVoice();
            foreach (var kv in _shots) if (kv.Value != null) { kv.Value.Release(); Object.Destroy(kv.Value); }
            _shots.Clear();
            if (_panelCam != null) Object.Destroy(_panelCam.gameObject);
            if (_route != null) Object.Destroy(_route);
        }

        // ------------------------------------------------------------ shots

        private void Shot(ComicPanel p, float w, float h)
        {
            if (_stage == null || _shots.ContainsKey(p)) return;
            int pw = Mathf.Clamp(Mathf.RoundToInt(w * ComicGui.Scale), 64, 2048);
            int ph = Mathf.Clamp(Mathf.RoundToInt(h * ComicGui.Scale), 64, 2048);
            var rt = new RenderTexture(pw, ph, 24) { name = "Panel " + p.Shot };
            _shots[p] = rt;

            var view = _stage.PlayerView;
            var t = view.transform;
            Vector3 pos = t.position, look = t.position + Vector3.up;
            float fov = 45f;
            Vector3 Head(CharacterPuppet c) { var hd = c != null ? ModelLibrary.Find(c.transform, "Head") : null; return hd != null ? hd.position + Vector3.up * 0.12f : t.position + Vector3.up * 1.2f; }
            var cal = view.Driver;
            var june = view.Passenger;
            PuppetPose calPose = cal != null ? cal.Pose : PuppetPose.Drive, junePose = june != null ? june.Pose : PuppetPose.Passenger;
            switch (p.Shot)
            {
                case "road_ahead":
                    pos = t.position - t.forward * 3f + Vector3.up * 6f; look = t.position + t.forward * 60f + Vector3.up; fov = 50f; break;
                case "cal_driving":
                    look = Head(cal); pos = look + t.right * 1.1f + t.forward * 0.9f + Vector3.up * 0.1f; fov = 38f; break;
                case "june_seat":
                    look = Head(june); pos = look + t.forward * 1.5f - t.right * 0.5f + Vector3.up * 0.15f; fov = 38f;
                    if (june != null) june.Pose = PuppetPose.PassengerPoint;
                    break;
                case "two_shot":
                    // Both of them through the windscreen, from just off the bonnet.
                    look = (Head(cal) + Head(june)) * 0.5f; pos = look + t.forward * 2.3f + Vector3.up * 0.25f; fov = 40f; break;
                case "car_wide":
                    pos = t.position + t.right * 9f + t.forward * 4f + Vector3.up * 1.6f; look = t.position + Vector3.up * 0.8f; fov = 42f; break;
                case "car_rear":
                    // From behind and a little above, the road running on ahead of the car.
                    pos = t.position - t.forward * 9f + t.right * 2.5f + Vector3.up * 2.2f; look = t.position + t.forward * 6f + Vector3.up * 0.8f; fov = 44f; break;
                case "sky_stars":
                    pos = t.position + Vector3.up * 1.5f; look = pos + Vector3.up * 10f + t.forward * 6f; fov = 70f; break;
            }
            if (cal != null) cal.Refresh();
            if (june != null) june.Refresh();
            _panelCam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            _panelCam.fieldOfView = fov;
            _panelCam.aspect = w / h;
            _panelCam.targetTexture = rt;
            _panelCam.Render();
            _panelCam.targetTexture = null;
            if (cal != null) cal.Pose = calPose;
            if (june != null) june.Pose = junePose;
        }

        // ------------------------------------------------------------ drawing

        public void Draw()
        {
            if (Done || _pages.Count == 0) return;
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            var page = _pages[_page];
            // The page: paper, centred, comic proportions.
            var pr = PageRect();
            ComicGui.Rect(new Rect(0, 0, W, H), new Color(0.12f, 0.1f, 0.14f));
            ComicGui.PaperPanel(pr, 3f);
            if (!string.IsNullOrEmpty(page.Title) && _pageTime < 2.5f)
                ComicGui.Lettering(new Vector2(pr.center.x, pr.y - 4f), page.Title.ToUpperInvariant(), 40, ComicGui.Caption, -2f, 3f);

            for (int i = 0; i <= _panel && i < page.Panels.Count; i++)
            {
                var p = page.Panels[i];
                float t = i == _panel ? Mathf.Clamp01(_panelTime / SlideIn) : 1f;
                float e = 1f - Mathf.Pow(1f - t, 3f);
                var r = PanelRect(pr, p);
                var dr = r;
                switch (p.Motion)
                {
                    case PanelMotion.SlideLeft: dr.x += (1f - e) * 260f; break;
                    case PanelMotion.SlideRight: dr.x -= (1f - e) * 260f; break;
                    case PanelMotion.SlideUp: dr.y += (1f - e) * 200f; break;
                    case PanelMotion.Zoom: { float s = Mathf.Lerp(0.6f, 1f, e); dr = new Rect(r.center.x - r.width * s * 0.5f, r.center.y - r.height * s * 0.5f, r.width * s, r.height * s); break; }
                    case PanelMotion.Split: dr.width *= e; break;
                }
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, p.Motion == PanelMotion.Fade ? e : Mathf.Clamp01(e * 2f));
                ComicGui.Rect(new Rect(dr.x - 6, dr.y - 6, dr.width + 12, dr.height + 12), ComicGui.Ink);
                if (p.Shot == "sketchbook") DrawRoute(dr);
                else if (p.Shot.StartsWith("sketch:")) DrawPencil(dr, int.TryParse(p.Shot.Substring(7), out int n) ? n : 1);
                else if (p.Shot.StartsWith("watch:")) DrawWatch(dr, p.Shot.Substring(6), true);
                else
                {
                    // A slow push-in inside the frame.
                    float zoom = 1f - 0.06f * Mathf.Clamp01((i == _panel ? _panelTime : 3f) / 4f);
                    if (_shots.TryGetValue(p, out var rt) && rt != null) GUI.DrawTextureWithTexCoords(dr, rt, new Rect((1f - zoom) * 0.5f, (1f - zoom) * 0.5f, zoom, zoom));
                    else ComicGui.Rect(dr, ComicGui.Paper);
                }
                GUI.color = old;
                if (t < 1f) continue;

                // The words, as they're said: cue 0 is the caption when there is one, then each balloon.
                int said = i < _panel ? int.MaxValue : _cue, cue = 0;
                if (!string.IsNullOrEmpty(p.Caption))
                {
                    if (said > cue)
                    {
                        float cw = Mathf.Min(dr.width - 20f, 160f + p.Caption.Length * 10f);
                        float ch = ComicGui.BalloonHeight(p.Caption, cw, 24);
                        ComicGui.CaptionBox(new Rect(dr.x + 10f, dr.y + 10f, cw, ch), p.Caption, 24);
                    }
                    cue++;
                }
                for (int b = 0; b < p.Balloons.Count; b++, cue++)
                {
                    if (said <= cue) break;
                    var bl = p.Balloons[b];
                    float bw = Mathf.Min(dr.width * 0.8f, 140f + bl.Text.Length * 12f);
                    float bh = ComicGui.BalloonHeight(bl.Text, bw, 26);
                    float bx = b % 2 == 0 ? dr.xMax - bw - 16f : dr.x + 16f;
                    float by = dr.yMax - bh - 18f - b * (bh + 26f);
                    // A voice over the radio is a pale-blue balloon whose tail points up and out, to the set.
                    var tail = bl.Radio ? new Vector2(b % 2 == 0 ? dr.xMax + 10f : dr.x - 10f, dr.y + 20f) : new Vector2(bx + bw * 0.5f, dr.yMax + 20f);
                    ComicGui.Balloon(new Rect(bx, by, bw, bh), bl.Text, tail, 26, bl.Radio ? RadioFill : Color.white, bl.Shout);
                }
                if (!string.IsNullOrEmpty(p.Sfx)) ComicGui.Lettering(new Vector2(dr.center.x, dr.center.y), p.Sfx, 70, new Color(0.7f, 0.9f, 1f), -10f, 5f);
            }
            GUI.Label(new Rect(W - 380f, H - 46f, 360f, 36f), "Tap / Enter to continue   Esc to skip", ComicGui.Style(false, 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight));
        }

        private static readonly Color RadioFill = new Color(0.85f, 0.92f, 1f);
        private static readonly Color SketchPaper = new Color(0.98f, 0.96f, 0.88f);
        private static readonly Color PencilInk = new Color(0.25f, 0.2f, 0.3f);

        /// <summary>June's pencil of a page (the colour script's pencil sheet, her drawing of that page's frame), on a
        /// sketchbook leaf set a little crooked in the panel.</summary>
        private void DrawPencil(Rect r, int page)
        {
            ComicGui.Rect(r, new Color(0.2f, 0.17f, 0.16f));
            if (_pencil == null) _pencil = Resources.Load<Texture2D>("Pages/colour_script_pencil");
            float aspect = 496f / 329f;
            float w = Mathf.Min(r.width * 0.86f, r.height * 0.86f * aspect), h = w / aspect;
            var leaf = new Rect(r.center.x - w * 0.5f - 14f, r.center.y - h * 0.5f - 14f, w + 28f, h + 28f);
            var m = GUI.matrix;
            ComicGui.Rotate(-2.5f, r.center);
            ComicGui.Rect(leaf, SketchPaper);
            if (_pencil != null) GUI.DrawTextureWithTexCoords(new Rect(leaf.x + 14f, leaf.y + 14f, w, h), _pencil, GameFlow.FrameUv(GameFlow.Frame(page)));
            GUI.matrix = m;
        }

        /// <summary>
        /// Cal's watch on its leather strap, its hands at the time given ("7@11:15"), and June's strip of masking tape
        /// under it with the hours left to sunset in marker (docs/NINE_LEVELS.md, page 7: "June writes the hours left on a
        /// strip of tape under Cal's watch").
        /// </summary>
        private static void DrawWatch(Rect r, string spec, bool backdrop)
        {
            string tape = spec;
            int hour = 18, min = 30;
            int at = spec.IndexOf('@');
            if (at >= 0)
            {
                tape = spec.Substring(0, at);
                var hm = spec.Substring(at + 1).Split(':');
                if (hm.Length == 2) { int.TryParse(hm[0], out hour); int.TryParse(hm[1], out min); }
            }
            float s = Mathf.Min(r.width * 0.62f, r.height * 0.6f);
            var c = new Vector2(r.center.x, r.y + r.height * 0.42f);
            if (backdrop)
            {
                // His forearm on the wheel, in shade: a dark warm ground and a band of strap across the panel.
                ComicGui.Rect(r, new Color(0.3f, 0.2f, 0.15f));
                ComicGui.Halftone(r, new Color(0f, 0f, 0f, 0.25f), 16f);
                var strap = new Rect(c.x - s * 0.24f, r.y, s * 0.48f, r.height);
                ComicGui.Rect(strap, new Color(0.38f, 0.23f, 0.13f));
                ComicGui.Outline(strap, ComicGui.Ink, 3f);
            }
            ComicGui.Circle(new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s), ComicGui.Ink);
            float b = s * 0.9f;
            ComicGui.Circle(new Rect(c.x - b * 0.5f, c.y - b * 0.5f, b, b), new Color(0.7f, 0.69f, 0.66f));
            float f = s * 0.78f;
            ComicGui.Circle(new Rect(c.x - f * 0.5f, c.y - f * 0.5f, f, f), new Color(0.95f, 0.93f, 0.86f));
            ComicGui.ThinRing(new Rect(c.x - f * 0.5f, c.y - f * 0.5f, f, f), ComicGui.Ink);
            Vector2 Dir(float deg) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), -Mathf.Cos(deg * Mathf.Deg2Rad));
            for (int k = 0; k < 12; k++)
            {
                var d = Dir(k * 30f);
                bool main = k % 3 == 0;
                ComicGui.Line(c + d * f * (main ? 0.36f : 0.4f), c + d * f * 0.46f, main ? 4f : 2f, ComicGui.Ink);
            }
            ComicGui.Line(c, c + Dir((hour % 12 + min / 60f) * 30f) * f * 0.25f, 6f, ComicGui.Ink);
            ComicGui.Line(c, c + Dir(min * 6f) * f * 0.38f, 4f, ComicGui.Ink);
            ComicGui.Circle(new Rect(c.x - 5f, c.y - 5f, 10f, 10f), ComicGui.Ink);
            // The tape, a little crooked, below the face.
            var tr = new Rect(c.x - s * 0.3f, c.y + s * 0.56f, s * 0.6f, s * 0.24f);
            var m = GUI.matrix;
            ComicGui.Rotate(-4f, tr.center);
            ComicGui.Rect(tr, new Color(0.93f, 0.88f, 0.72f));
            GUI.Label(tr, tape, ComicGui.Style(true, Mathf.RoundToInt(tr.height * 0.8f), ComicGui.Ink, TextAnchor.MiddleCenter));
            GUI.matrix = m;
        }

        /// <summary>June's last drawing (docs/NINE_LEVELS.md, "The Pier"): the whole road from Chicago to the sea in
        /// wobbly pencil, the places she drew along it, and the watch with its tape at 0 in the corner.</summary>
        private void DrawRoute(Rect r)
        {
            ComicGui.Rect(r, SketchPaper);
            if (_route == null) _route = Route(512, 256);
            var inner = new Rect(r.x + r.width * 0.04f, r.y + r.height * 0.06f, r.width * 0.92f, r.height * 0.62f);
            GUI.DrawTexture(inner, _route, ScaleMode.StretchToFill);
            var s = ComicGui.Style(false, 20, PencilInk, TextAnchor.MiddleCenter);
            string[] names = { "Chicago", "St. Louis", "Oklahoma", "Texas (stars!)", "Albuquerque", "the sea" };
            float[] at = { 0.06f, 0.24f, 0.4f, 0.55f, 0.72f, 0.93f };
            for (int i = 0; i < names.Length; i++)
            {
                float y = inner.y + (1f - RouteY(at[i])) * inner.height;
                float x = Mathf.Clamp(inner.x + at[i] * inner.width - 70f, r.x, r.xMax - 140f);
                GUI.Label(new Rect(x, y + (i % 2 == 0 ? 10f : -40f), 140f, 30f), names[i], s);
            }
            float ws = Mathf.Min(r.width, r.height) * 0.3f;
            DrawWatch(new Rect(r.xMax - ws * 1.3f, r.yMax - ws * 1.35f, ws, ws * 1.2f), "0@18:29", false);
        }

        /// <summary>The road's height on the sketch (0 bottom, 1 top) at a fraction t of the way to the sea.</summary>
        private static float RouteY(float t) => 0.45f + 0.28f * Mathf.Sin(t * 5.2f) * (1f - t * 0.4f);

        private static Texture2D Route(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            var pencil = new Color(PencilInk.r, PencilInk.g, PencilInk.b, 1f);
            var rng = new System.Random(66);
            void Dot(int x, int y) { if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = pencil; }
            // The road from Chicago (left) to the sea (right), wobbling across the states: all of it driven now.
            float prevY = h * RouteY(8f / w);
            for (int x = 8; x < w - 30; x++)
            {
                float y = h * RouteY(x / (float)w) + (float)(rng.NextDouble() - 0.5) * 1.6f;
                for (float yy = Mathf.Min(prevY, y) - 1.2f; yy <= Mathf.Max(prevY, y) + 1.2f; yy += 0.5f) Dot(x, Mathf.RoundToInt(yy));
                prevY = y;
            }
            // Stars over Texas, where she taught him their names.
            for (int k = 0; k < 14; k++)
            {
                int cx = (int)(w * (0.48f + rng.NextDouble() * 0.14f)), cy = (int)(h * (0.78f + rng.NextDouble() * 0.18f));
                for (int d = -3; d <= 3; d++) { Dot(cx + d, cy); Dot(cx, cy + d); }
            }
            // The sea at the end: three wavy lines.
            for (int line = 0; line < 3; line++)
                for (int x = w - 34; x < w - 4; x++)
                    Dot(x, (int)(h * (0.3f + line * 0.1f) + 3f * Mathf.Sin(x * 0.5f)));
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
