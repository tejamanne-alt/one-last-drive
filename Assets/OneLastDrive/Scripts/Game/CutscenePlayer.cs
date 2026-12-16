using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Plays a cutscene as animated comic pages (Story.cs, Cutscenes), each under its title. Each panel is a live 3D shot
    /// of the level round the car, or a close-up of Cal or June in their seats against the sky, snapped into a render
    /// texture through the comic post effect, then slid, split or zoomed onto a paper page with captions and speech
    /// balloons; or a drawn panel: June's sketchbook, her pencil of a page's frame, or Cal's watch with her tape under it.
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
        private readonly Dictionary<ComicPanel, Vector2[]> _mouths = new Dictionary<ComicPanel, Vector2[]>();   // Cal's, June's in the shot
        private int _page;
        private int _panel;
        private float _panelTime;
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
            else if (_page < _pages.Count - 1) { _page++; _panel = 0; }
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

        private const float TitleBand = 56f;

        private static Rect PageRect()
        {
            float W = ComicGui.Width, H = ComicGui.Height;
            // A band above the page for its title (it was lettered across the page's top edge, half off the paper:
            // checker's comic run, 15 Dec 2026).
            float pageH = H - TitleBand - 30f, pageW = Mathf.Min(W - 60f, pageH * 1.45f);
            return new Rect(W * 0.5f - pageW * 0.5f, TitleBand, pageW, pageH);
        }

        private static Rect PanelRect(Rect pr, ComicPanel p) =>
            new Rect(pr.x + p.X * pr.width + 12f, pr.y + p.Y * pr.height + 12f, p.W * pr.width - 24f, p.H * pr.height - 24f);

        public void Dispose()
        {
            AudioDirector.Instance?.StopVoice();
            foreach (var kv in _shots) if (kv.Value != null) { kv.Value.Release(); Object.Destroy(kv.Value); }
            _shots.Clear();
            _mouths.Clear();
            if (_panelCam != null) Object.Destroy(_panelCam.gameObject);   // (the dash light is its child)
            if (_route != null) Object.Destroy(_route);
            if (_wheel != null) { Object.Destroy(_wheel.GetComponent<MeshFilter>().sharedMesh); Object.Destroy(_wheel); }
        }

        // ------------------------------------------------------------ shots

        // A close-up draws the people and the sky alone, each moved for the moment onto a layer of its own: these two
        // are free (the game sets no other layer).
        private const int PeopleLayer = 30, SkyLayer = 31;
        private readonly List<(GameObject go, int layer)> _lifted = new List<(GameObject, int)>();
        private GameObject _wheel;
        private Light _dash;

        /// <summary>
        /// Snaps a live panel: the camera set up for its shot, the scenery queued from there (it is drawn afresh each
        /// frame, and the drive is stopped), one render through the comic post effect.
        /// <para>
        /// The people's shots (cal_driving, june_seat, june_point, june_sketch, two_shot) are close-ups of them in
        /// their seats against the page's own sky, a little from below, with no car round them and Cal's hands on a
        /// wheel. The cars are Meshy shells with their glass painted on, so no camera outside one sees in, and inside
        /// one is only its dark shell (checker's comic run, 15 Dec 2026: "the panel is mostly black louvre lattice",
        /// "June against a black background with a lattice"; the old camera sat over the windscreen, looking back
        /// along the roof to the rear window's grille).
        /// </para>
        /// </summary>
        private void Shot(ComicPanel p, float w, float h)
        {
            if (_stage == null || _shots.ContainsKey(p)) return;
            int pw = Mathf.Clamp(Mathf.RoundToInt(w * ComicGui.Scale), 64, 2048);
            int ph = Mathf.Clamp(Mathf.RoundToInt(h * ComicGui.Scale), 64, 2048);
            var rt = new RenderTexture(pw, ph, 24) { name = "Panel " + p.Shot };
            _shots[p] = rt;

            var view = _stage.PlayerView;
            var t = view.transform;
            var cal = view.Driver;
            var june = view.Passenger;
            string shot = p.Shot;
            // Someone with no seat in this car: the car instead.
            if ((shot == "cal_driving" && cal == null) || (shot.StartsWith("june_") && june == null) || (shot == "two_shot" && (cal == null || june == null)))
                shot = "car_wide";
            bool close = Close(shot);

            PuppetPose junePose = june != null ? june.Pose : PuppetPose.Passenger;
            bool juneProp = june != null && june.PropShown;
            if (june != null && shot == "june_point") june.Pose = PuppetPose.PassengerPoint;
            if (june != null && shot == "june_sketch") { june.Pose = PuppetPose.PassengerSketch; june.ShowProp(true); }
            // Her sketchbook only when she draws: held at her side it was a red bar cut by the frame (checker's story
            // run, 15 Dec 2026).
            else if (june != null && close) june.ShowProp(false);
            if (cal != null) cal.Refresh();
            if (june != null) june.Refresh();

            // The car's frame, level.
            var fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            var up = Vector3.up;
            Vector3 pos = t.position + up * 1.5f, look = pos + fwd;
            float fov = 45f;
            switch (shot)
            {
                case "road_ahead":
                    pos = t.position - t.forward * 3f + up * 6f; look = t.position + t.forward * 60f + up; fov = 50f; break;
                case "skyline":
                {
                    // The city across the frame from over the roofs: its towers and its smoke (LandDef's skyline and the
                    // look's smoke, bearings from north toward east), for "the city is burning" (page 1).
                    var land = _stage.Def.Land;
                    var smoke = _stage.Look.Smoke;
                    float from = land.SkylineFrom, to = land.SkylineTo;
                    if (smoke.z > 0.5f) { from = to > from ? Mathf.Min(from, smoke.x) : smoke.x; to = Mathf.Max(to, smoke.y); }
                    if (to <= from) goto case "road_ahead";
                    float b = (from + to) * 0.5f * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b));
                    pos = t.position - dir * 4f + up * 12f;
                    look = pos + dir * 100f + up * 12f;   // the horizon a little low, for the smoke's height
                    fov = VerticalFov(Mathf.Clamp(to - from + 12f, 50f, 90f), w / h);
                    break;
                }
                case "cal_driving":
                {
                    var f = Face(cal);
                    look = f - up * 0.05f; pos = f + fwd * 1.25f + right * 0.55f - up * 0.3f; fov = 30f; break;
                }
                case "june_seat":
                case "june_point":
                case "june_sketch":
                {
                    var f = Face(june);
                    look = f - up * 0.05f; pos = f + fwd * 1.15f - right * 0.45f - up * 0.25f; fov = 31f; break;
                }
                case "two_shot":
                {
                    var c = (Face(cal) + Face(june)) * 0.5f;
                    look = c - up * 0.1f; pos = c + fwd * 1.9f - up * 0.35f; fov = 38f; break;
                }
                case "car_wide":
                case "car_rear":
                {
                    var loc = _stage.Sim.Player.Loc;
                    var p0 = t.position;
                    ShotCamera.Comic(shot, _stage.Def, loc.MainS, loc.D, new System.Numerics.Vector3(p0.x, p0.y, p0.z),
                        t.eulerAngles.y * Mathf.Deg2Rad, out var e, out var l, out fov);
                    pos = Conv.V(e); look = Conv.V(l); break;
                }
                case "sky_stars":
                    // The night sky over the land ahead: the horizon a fifth up the frame, what stands on it (page 6's
                    // barn by the road) black against the stars. It looked 59 degrees up, and "A barn near Adrian" was
                    // stars alone (checker's story run, 15 Dec 2026).
                    pos = t.position + up * 2.2f; look = pos + fwd * 10f + up * 3.5f; fov = 60f; break;
            }

            // The camera first: the dash glow rides on it, so placed before it moved, the glow moved with it, away from
            // the face by however far the last panel's camera stood (June's close-up after a road shot stayed a silhouette,
            // L* 0.4 to 1, while Cal's after hers was lit: checker's comic run, 15 Dec 2026).
            _panelCam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            if (close)
            {
                if (cal != null && (shot == "cal_driving" || shot == "two_shot")) { Lift(cal.gameObject, PeopleLayer); HoldWheel(cal, fwd); }
                if (june != null && shot != "cal_driving") Lift(june.gameObject, PeopleLayer);
                if (SkyRig.Instance != null) Lift(SkyRig.Instance.gameObject, SkyLayer);
                _panelCam.cullingMask = (1 << PeopleLayer) | (1 << SkyLayer);
                Dash(look, pos, fwd);
            }
            else _stage.HoldWorld(pos, fov);
            _panelCam.fieldOfView = fov;
            _panelCam.aspect = w / h;
            _mouths[p] = new[] { Mouth(cal), Mouth(june) };
            _panelCam.targetTexture = rt;
            _panelCam.Render();
            _panelCam.targetTexture = null;
            _panelCam.cullingMask = ~0;
            foreach (var (go, layer) in _lifted) if (go != null) go.layer = layer;
            _lifted.Clear();
            if (_wheel != null) _wheel.SetActive(false);
            if (_dash != null) _dash.enabled = false;
            if (june != null) { june.Pose = junePose; june.ShowProp(juneProp); }
        }

        /// <summary>
        /// The dashboard's glow on the faces in a close-up, when the page's light doesn't reach them: warm, from in front
        /// and below, on the people alone. On the night pages the moon stands behind the car (Palette: so the chase
        /// camera sees its tail lit), and the close-ups, which look back at the faces, saw silhouettes against the
        /// Milky Way: June's face at L* 2 to 5 (checker's story run of pages 6 and 7, 15 Dec 2026). By day, or with
        /// the sun on the faces, it is off.
        /// </summary>
        private void Dash(Vector3 face, Vector3 cam, Vector3 fwd)
        {
            var p = ComicMaterials.CurrentLook;
            var toCam = (cam - face).normalized;
            Color amb = p.AmbientColor.linear;
            float front = p.SunIntensity * Mathf.Max(0f, Vector3.Dot(-p.SunDirection.normalized, toCam))
                          + 0.2126f * amb.r + 0.7152f * amb.g + 0.0722f * amb.b;
            float k = Mathf.Clamp01(1f - front / DashFull);
            if (k <= 0f) return;
            if (_dash == null)
            {
                var go = new GameObject("DashGlow");
                go.transform.SetParent(_panelCam.transform, false);
                _dash = go.AddComponent<Light>();
                _dash.type = LightType.Point;
                _dash.color = new Color(1f, 0.78f, 0.55f);
                _dash.range = 2.5f;
                _dash.shadows = LightShadows.None;
                _dash.renderMode = LightRenderMode.ForcePixel;
                _dash.cullingMask = 1 << PeopleLayer;
            }
            _dash.transform.position = face + fwd * 0.6f - Vector3.up * 0.3f;
            _dash.intensity = DashIntensity * k;
            _dash.enabled = true;
        }

        // DashFull: the light on the faces (the sun's or moon's from the camera's side, plus the fill; linear) at which
        // the glow is off, growing as it falls to DashIntensity in the dark. That, from 0.6 m in front and 0.3 m below,
        // gives the faces about what the night's moon (0.36) would face on.
        private const float DashFull = 0.5f, DashIntensity = 1.4f;

        /// <summary>About eye height: the head bone (the top of the neck) and a little.</summary>
        private static Vector3 Face(CharacterPuppet c)
        {
            var hd = ModelLibrary.Find(c.transform, "Head");
            return hd != null ? hd.position + Vector3.up * 0.08f : c.transform.position + Vector3.up * 1.2f;
        }

        private static bool Close(string shot) => shot == "cal_driving" || shot.StartsWith("june_") || shot == "two_shot";

        /// <summary>Where someone's mouth is in the panel camera's frame (0 to 1, y up), or NoMouth out of it: for the
        /// tails of their balloons. In the car's shots it is the car.</summary>
        private Vector2 Mouth(CharacterPuppet c)
        {
            if (c == null) return NoMouth;
            var v = _panelCam.WorldToViewportPoint(Face(c) - Vector3.up * 0.12f);
            return v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f ? new Vector2(v.x, v.y) : NoMouth;
        }

        private static readonly Vector2 NoMouth = new Vector2(-1f, -1f);

        private static float VerticalFov(float horizontal, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;

        private void Lift(GameObject root, int layer)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                _lifted.Add((tr.gameObject, tr.gameObject.layer));
                tr.gameObject.layer = layer;
            }
        }

        /// <summary>
        /// A steering wheel in Cal's hands, held at ten and two: its rim through both palms, leaning back toward him as a
        /// wheel does. The cars have no insides, so the close-ups bring their own (else his hands grip the air).
        /// </summary>
        private void HoldWheel(CharacterPuppet cal, Vector3 fwd)
        {
            if (!cal.Palms(out var l, out var r)) return;
            if (_wheel == null) _wheel = Wheel(_panelCam.transform.parent);
            float rad = Mathf.Clamp(Vector3.Distance(l, r) * 0.577f, 0.16f, 0.22f);   // ten and two: 60 degrees off the top
            var axis = (-fwd + Vector3.up * 0.55f).normalized;
            var wheelUp = Vector3.ProjectOnPlane(Vector3.up, axis).normalized;
            _wheel.transform.SetPositionAndRotation((l + r) * 0.5f - wheelUp * rad * 0.5f, Quaternion.LookRotation(axis, wheelUp));
            _wheel.transform.localScale = Vector3.one * (rad / WheelRadius);
            _wheel.SetActive(true);
            Lift(_wheel, PeopleLayer);
        }

        private const float WheelRadius = 0.19f;

        /// <summary>A plain late-sixties wheel: a thin black rim, three steel spokes, a hub. ComicToon, flat colours.</summary>
        private static GameObject Wheel(Transform parent)
        {
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var tris = new List<int>();
            void Ring(float major, float minor, int seg, int sides, Color32 col)
            {
                int b = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var centre = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    for (int j = 0; j <= sides; j++)
                    {
                        float q = j * Mathf.PI * 2f / sides;
                        v.Add(centre * (major + minor * Mathf.Cos(q)) + Vector3.forward * (minor * Mathf.Sin(q)));
                        c.Add(col);
                    }
                }
                for (int i = 0; i < seg; i++)
                    for (int j = 0; j < sides; j++)
                    {
                        int a0 = b + i * (sides + 1) + j, a1 = a0 + sides + 1;
                        tris.Add(a0); tris.Add(a1); tris.Add(a0 + 1);
                        tris.Add(a0 + 1); tris.Add(a1); tris.Add(a1 + 1);
                    }
            }
            void Bar(Vector3 from, Vector3 to, float half, Color32 col)
            {
                var d = (to - from).normalized;
                var s = Vector3.Cross(d, Vector3.forward) * half;
                var n = Vector3.forward * half * 0.6f;
                int b = v.Count;
                foreach (var e in new[] { from, to })
                    foreach (var k in new[] { -s - n, s - n, s + n, -s + n }) { v.Add(e + k); c.Add(col); }
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    tris.Add(b + i); tris.Add(b + 4 + i); tris.Add(b + j);
                    tris.Add(b + j); tris.Add(b + 4 + i); tris.Add(b + 4 + j);
                }
            }
            var rim = new Color32(0x22, 0x1E, 0x1C, 255);
            var steel = new Color32(0x8A, 0x86, 0x80, 255);
            Ring(WheelRadius, 0.016f, 40, 8, rim);
            Ring(0.035f, 0.02f, 16, 6, steel);
            foreach (float deg in new[] { 0f, 180f, 270f })
            {
                var d = new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0f);
                Bar(d * 0.04f, d * (WheelRadius - 0.01f), 0.012f, steel);
            }
            var mesh = new Mesh { name = "OLD_Wheel" };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            var uv = new List<Vector2>(v.Count);
            var part = new List<Vector2>(v.Count);
            for (int i = 0; i < v.Count; i++) { uv.Add(new Vector2(0.0625f, 0.9375f)); part.Add(Vector2.zero); }   // the atlas's flat cell; part 0
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, part);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Panel wheel");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            ComicMaterials.ApplyDefault(mr);
            go.SetActive(false);
            return go;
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
            if (!string.IsNullOrEmpty(page.Title))
                ComicGui.Lettering(new Vector2(pr.center.x, TitleBand * 0.5f), page.Title.ToUpperInvariant(), 40, ComicGui.Caption, -2f, 3f);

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
                float below = dr.y + 10f;
                if (!string.IsNullOrEmpty(p.Caption))
                {
                    float cw = Mathf.Min(dr.width - 20f, 160f + p.Caption.Length * 10f);
                    float ch = ComicGui.BalloonHeight(p.Caption, cw, 24);
                    if (said > cue) ComicGui.CaptionBox(new Rect(dr.x + 10f, dr.y + 10f, cw, ch), p.Caption, 24);
                    below += ch + 14f;
                    cue++;
                }
                Balloons(p, dr, below, said - cue, i == _panel ? _panelTime : 3f);
                if (!string.IsNullOrEmpty(p.Sfx)) ComicGui.Lettering(new Vector2(dr.center.x, dr.center.y), p.Sfx, 70, new Color(0.7f, 0.9f, 1f), -10f, 5f);
            }
            GUI.Label(new Rect(W - 380f, H - 46f, 360f, 36f), "Tap / Enter to continue   Esc to skip", ComicGui.Style(false, 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight));
        }

        /// <summary>
        /// A panel's balloons, the first said highest, each placed by its real height so none covers another: at the
        /// foot of a close-up (the faces are above), at the head of a shot of the car (it is below). Each stands over
        /// its speaker where the shot shows them, its tail short and toward their mouth; a speaker out of the shot gets a
        /// short tail down, toward the car (to the frame's edge at its foot), and a voice over the radio a short zigzag (checker's story run, 15 Dec 2026: a short
        /// balloon stacked by its own height hid the first word of the taller one under it, and the tails ran down out
        /// of the frame or across it to its corner).
        /// </summary>
        private void Balloons(ComicPanel p, Rect dr, float below, int shown, float time)
        {
            int n = p.Balloons.Count;
            if (n == 0 || shown <= 0) return;
            _mouths.TryGetValue(p, out var mouths);
            bool top = mouths != null && !Close(p.Shot);
            float zoom = 1f - 0.06f * Mathf.Clamp01(time / 4f);
            var rects = new Rect[n];
            var at = new Vector2[n];
            float y = top ? below : dr.yMax - 18f;
            for (int k = 0; k < n; k++)
            {
                int b = top ? k : n - 1 - k;
                var bl = p.Balloons[b];
                float bw = Mathf.Min(dr.width * 0.8f, 140f + bl.Text.Length * 12f);
                float bh = ComicGui.BalloonHeight(bl.Text, bw, 26);
                at[b] = NoMouth;
                int who = bl.Who == Speaker.Cal ? 0 : bl.Who == Speaker.June ? 1 : -1;
                if (!bl.Radio && who >= 0 && mouths != null && mouths[who].x >= 0f)
                {
                    var m = (mouths[who] - Vector2.one * 0.5f) / zoom + Vector2.one * 0.5f;    // the push-in
                    if (m.x > 0f && m.x < 1f && m.y > 0f && m.y < 1f) at[b] = new Vector2(dr.x + m.x * dr.width, dr.yMax - m.y * dr.height);
                }
                float bx = at[b].x >= 0f ? at[b].x - bw * 0.5f : (b % 2 == 0 ? dr.xMax - bw - 16f : dr.x + 16f);
                bx = Mathf.Clamp(bx, dr.x + 16f, dr.xMax - bw - 16f);
                if (!top) y -= bh;
                rects[b] = new Rect(bx, y, bw, bh);
                y += top ? bh + 26f : -26f;
            }
            // A tail running into the next balloon goes under it: drawn from the foot up where the tails rise, from the
            // head down where they fall.
            for (int k = 0; k < n; k++)
            {
                int b = top ? n - 1 - k : k;
                if (b >= shown) continue;
                var bl = p.Balloons[b];
                var r = rects[b];
                Vector2 tip;
                if (bl.Radio)
                {
                    // The radio's zigzag, up and out toward the panel's nearer side, kept in the frame.
                    float sx = r.center.x > dr.center.x ? 1f : -1f, sy = r.y - 36f > dr.y + 4f ? -1f : 1f;
                    var a = new Vector2(sx > 0f ? r.xMax - 34f : r.x + 34f, sy < 0f ? r.y + 2f : r.yMax - 2f);
                    var b1 = a + new Vector2(sx * 14f, sy * 14f);
                    var b2 = a + new Vector2(sx * 6f, sy * 20f);
                    var b3 = a + new Vector2(sx * 24f, sy * 34f);
                    ComicGui.Line(a, b1, 5f, ComicGui.Ink);
                    ComicGui.Line(b1, b2, 5f, ComicGui.Ink);
                    ComicGui.Line(b2, b3, 5f, ComicGui.Ink);
                    tip = new Vector2(r.center.x, r.y + 4f);                                  // no tail of its own
                }
                else if (at[b].x >= 0f)
                {
                    var root = new Vector2(Mathf.Clamp(at[b].x, r.x + 30f, r.xMax - 30f), at[b].y > r.center.y ? r.yMax - 4f : r.y + 4f);
                    var d = at[b] - root;
                    tip = root + d.normalized * Mathf.Clamp(d.magnitude - 16f, 12f, 38f);
                }
                else tip = new Vector2(r.center.x, Mathf.Min(r.yMax + 22f, dr.yMax - 3f));        // down, toward the car
                ComicGui.Balloon(r, bl.Text, tip, 26, bl.Radio ? RadioFill : Color.white, bl.Shout);
            }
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
