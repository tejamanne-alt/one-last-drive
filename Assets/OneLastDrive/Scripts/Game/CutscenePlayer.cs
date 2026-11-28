using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Plays a cutscene as animated comic pages: each panel is a live 3D shot of the level, framed
    /// from the car, snapped into a render texture through the comic post effect, then slid,
    /// split or zoomed onto a paper page with captions and speech balloons.
    /// </summary>
    public sealed class CutscenePlayer
    {
        private readonly List<ComicPage> _pages;
        private readonly DriveSession _stage;
        private readonly Camera _panelCam;
        private readonly Dictionary<ComicPanel, RenderTexture> _shots = new Dictionary<ComicPanel, RenderTexture>();
        private int _page;
        private int _panel;
        private float _panelTime;
        private float _pageTime;
        private Texture2D _sketch;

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
        }

        public void Skip() { Done = true; }

        public void Advance()
        {
            if (Done) return;
            var page = _pages[_page];
            if (_panel < page.Panels.Count - 1) { _panel++; _panelTime = 0f; return; }
            if (_page < _pages.Count - 1) { _page++; _panel = 0; _panelTime = 0f; _pageTime = 0f; return; }
            Done = true;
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
                var r = PanelRect(pr, p);
                Shot(p, r.width, r.height);
            }
            if (_panelTime > page.Panels[_panel].Hold) Advance();
        }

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
            foreach (var kv in _shots) if (kv.Value != null) { kv.Value.Release(); Object.Destroy(kv.Value); }
            _shots.Clear();
            if (_panelCam != null) Object.Destroy(_panelCam.gameObject);
            if (_sketch != null) Object.Destroy(_sketch);
        }

        // ------------------------------------------------------------ shots

        private RenderTexture Shot(ComicPanel p, float w, float h)
        {
            if (_shots.TryGetValue(p, out var rt)) return rt;
            int pw = Mathf.Clamp(Mathf.RoundToInt(w * ComicGui.Scale), 64, 2048);
            int ph = Mathf.Clamp(Mathf.RoundToInt(h * ComicGui.Scale), 64, 2048);
            rt = new RenderTexture(pw, ph, 24) { name = "Panel " + p.Shot };
            _shots[p] = rt;
            if (_stage == null || p.Shot == "sketchbook") return rt;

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
                case "car_wide":
                    pos = t.position + t.right * 9f + t.forward * 4f + Vector3.up * 1.6f; look = t.position + Vector3.up * 0.8f; fov = 42f; break;
                case "sky_stars":
                    pos = t.position + Vector3.up * 1.5f; look = pos + Vector3.up * 10f + t.forward * 6f; fov = 70f; break;
                case "garage_wide":
                {
                    var g = _stage.FindProp("garage");
                    if (g != null) { pos = t.position - t.forward * 12f + t.right * 4f + Vector3.up * 4f; look = g.position + Vector3.up * 3f; fov = 50f; }
                    else { pos = t.position + t.right * 9f + Vector3.up * 2f; look = t.position; }
                    break;
                }
                case "lot_gearshift":
                    // June at the wheel, Cal in the passenger seat: the gear-shift lesson.
                    pos = t.position + t.forward * 3.4f + Vector3.up * 1.8f; look = t.position + Vector3.up * 0.9f; fov = 44f;
                    if (june != null) june.Pose = PuppetPose.Cheer;
                    if (cal != null) cal.Pose = PuppetPose.Passenger;
                    break;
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
            return rt;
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
                float t = i == _panel ? Mathf.Clamp01(_panelTime / 0.45f) : 1f;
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
                if (p.Shot == "sketchbook") DrawSketch(dr);
                else
                {
                    // A slow push-in inside the frame.
                    float zoom = 1f - 0.06f * Mathf.Clamp01((i == _panel ? _panelTime : 3f) / 4f);
                    if (_shots.TryGetValue(p, out var rt) && rt != null) GUI.DrawTextureWithTexCoords(dr, rt, new Rect((1f - zoom) * 0.5f, (1f - zoom) * 0.5f, zoom, zoom));
                    else ComicGui.Rect(dr, ComicGui.Paper);
                }
                GUI.color = old;

                if (t >= 1f || i < _panel)
                {
                    if (!string.IsNullOrEmpty(p.Caption))
                    {
                        float cw = Mathf.Min(dr.width - 20f, 160f + p.Caption.Length * 10f);
                        float ch = ComicGui.BalloonHeight(p.Caption, cw, 24);
                        ComicGui.CaptionBox(new Rect(dr.x + 10f, dr.y + 10f, cw, ch), p.Caption, 24);
                    }
                    for (int b = 0; b < p.Balloons.Count; b++)
                    {
                        var bl = p.Balloons[b];
                        float bw = Mathf.Min(dr.width * 0.8f, 140f + bl.Text.Length * 12f);
                        float bh = ComicGui.BalloonHeight(bl.Text, bw, 26);
                        float bx = b == 0 ? dr.xMax - bw - 16f : dr.x + 16f;
                        float by = dr.yMax - bh - 18f - b * (bh + 26f);
                        ComicGui.Balloon(new Rect(bx, by, bw, bh), bl.Text, new Vector2(bx + bw * 0.5f, dr.yMax + 20f), 26, Color.white, bl.Shout);
                    }
                    if (!string.IsNullOrEmpty(p.Sfx)) ComicGui.Lettering(new Vector2(dr.center.x, dr.center.y), p.Sfx, 70, new Color(0.7f, 0.9f, 1f), -10f, 5f);
                }
            }
            GUI.Label(new Rect(W - 380f, H - 46f, 360f, 36f), "Tap / Enter to continue   Esc to skip", ComicGui.Style(false, 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight));
        }

        /// <summary>June's sketchbook: the route so far, drawn in wobbly pencil.</summary>
        private void DrawSketch(Rect r)
        {
            ComicGui.Rect(r, new Color(0.98f, 0.96f, 0.88f));
            if (_sketch == null) _sketch = Sketch(512, 160);
            GUI.DrawTexture(r, _sketch, ScaleMode.ScaleToFit);
            var s = ComicGui.Style(false, 20, new Color(0.25f, 0.2f, 0.3f), TextAnchor.MiddleCenter);
            GUI.Label(new Rect(r.x, r.yMax - 40f, r.width * 0.25f, 30f), "Chicago", s);
            GUI.Label(new Rect(r.x + r.width * 0.2f, r.yMax - 40f, r.width * 0.25f, 30f), "Springfield", s);
            GUI.Label(new Rect(r.x + r.width * 0.42f, r.y + 8f, r.width * 0.25f, 30f), "Oklahoma (stars!)", s);
            GUI.Label(new Rect(r.xMax - r.width * 0.25f, r.y + 8f, r.width * 0.25f, 30f), "Santa Monica?", s);
        }

        private static Texture2D Sketch(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);
            var pencil = new Color(0.25f, 0.2f, 0.32f, 1f);
            var rng = new System.Random(66);
            // The road from Chicago (left) to the sea (right), wobbling across the states.
            float prevY = h * 0.35f;
            for (int x = 8; x < w - 8; x++)
            {
                float t = x / (float)w;
                float y = h * (0.35f + 0.25f * Mathf.Sin(t * 5.2f) * (1f - t * 0.4f)) + (float)(rng.NextDouble() - 0.5) * 1.6f;
                for (float yy = Mathf.Min(prevY, y) - 1.2f; yy <= Mathf.Max(prevY, y) + 1.2f; yy += 0.5f)
                {
                    int yi = Mathf.Clamp(Mathf.RoundToInt(yy), 0, h - 1);
                    px[yi * w + x] = pencil;
                }
                prevY = y;
                bool travelled = t < 0.42f;
                if (!travelled && x % 6 < 3) for (int k = -1; k <= 1; k++) px[Mathf.Clamp(Mathf.RoundToInt(y) + k, 0, h - 1) * w + x] = new Color(0, 0, 0, 0);
            }
            // Stars over Oklahoma and a little car.
            for (int s = 0; s < 14; s++)
            {
                int cx = (int)(w * (0.36f + rng.NextDouble() * 0.14f)), cy = (int)(h * (0.7f + rng.NextDouble() * 0.25f));
                for (int k = -3; k <= 3; k++)
                {
                    px[Mathf.Clamp(cy, 0, h - 1) * w + Mathf.Clamp(cx + k, 0, w - 1)] = pencil;
                    px[Mathf.Clamp(cy + k, 0, h - 1) * w + Mathf.Clamp(cx, 0, w - 1)] = pencil;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
