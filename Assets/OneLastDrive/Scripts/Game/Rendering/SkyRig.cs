using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The sky: a camera-following dome (ComicSkyPaint.cginc: golden-hour gradient, streaky clouds, the sun past
    /// white or a pale moon), a deterministic starfield with the Milky Way, constellations that draw themselves in
    /// chalk when June names them, and the directional "sun" light (moonlight at night).
    /// </summary>
    public sealed class SkyRig : MonoBehaviour
    {
        public const float DomeRadius = 600f;
        public const float StarRadius = 560f;
        public const float LineRadius = 540f;

        public static SkyRig Instance { get; private set; }

        public static readonly string[] ConstellationNames = { "Big Dipper", "Cassiopeia", "Cygnus", "Lyra", "Scorpius", "Kite" };

        public Light Sun { get; private set; }

        /// <summary>Extra star brightness, e.g. while parked at the overlook looking up.</summary>
        public float StarsBoost
        {
            get => _starsBoost;
            set => _starsBoost = Mathf.Max(0f, value);
        }

        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int SrcId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstId = Shader.PropertyToID("_DstBlend");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int DrawId = Shader.PropertyToID("_Draw");
        private static readonly int StarsId = Shader.PropertyToID("_Stars");
        private static readonly int StarsBoostId = Shader.PropertyToID("_StarsBoost");

        private sealed class Constellation
        {
            public string Name;
            public Vector3 Center;
            public MeshRenderer Renderer;
            public float Fade, Draw;
            public bool Shown;
        }

        private struct StarDef
        {
            public string Name;
            public float X, Y, Brightness;
            public StarDef(string name, float x, float y, float b) { Name = name; X = x; Y = y; Brightness = b; }
        }

        private Material _domeMat, _starMat, _lineMat, _highlightMat;
        private MeshRenderer _domeRenderer, _starRenderer;
        private readonly Dictionary<string, Constellation> _constellations = new Dictionary<string, Constellation>();
        private MaterialPropertyBlock _mpb;
        private float _starsBoost;
        private float _stars;
        private int _tier = GraphicsTier.High;
        private bool _moon;
        private Vector3 _milkyNormal = Vector3.forward;
        private Quaternion _turn = Quaternion.identity;     // the look's turn of the stars (LookPreset.SkyTurn)

        // Gathered while building: every star the field draws (constellation stars included).
        private readonly List<Vector3> _starDirs = new List<Vector3>();
        private readonly List<float> _starBright = new List<float>();
        private readonly List<Color> _starTint = new List<Color>();

        public static SkyRig Create(Transform parent)
        {
            var go = new GameObject("Sky Rig");
            if (parent != null) go.transform.SetParent(parent, false);
            var rig = go.AddComponent<SkyRig>();
            rig.Build();
            return rig;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in new[] { _domeMat, _starMat, _lineMat, _highlightMat })
                if (m != null) Destroy(m);
        }

        // ------------------------------------------------------------------ public API

        public void Configure(LookPreset p)
        {
            _stars = Mathf.Clamp01(p.Stars);
            _moon = p.Moon;
            Vector3 lightDir = p.SunDirection.sqrMagnitude > 1e-6f ? p.SunDirection.normalized : new Vector3(0.3f, -0.7f, 0.6f).normalized;

            Sun.transform.rotation = Quaternion.LookRotation(lightDir, Vector3.up);
            // A light's strength multiplies its linear colour (physically based, and what tools/preview's look renderer
            // does), not its gamma colour before conversion, Unity's legacy default: so SunIntensity is linear.
            GraphicsSettings.lightsUseLinearIntensity = true;
            Sun.color = p.SunColor;
            Sun.intensity = p.SunIntensity;
            Sun.shadowStrength = p.Moon ? 0.55f : 0.8f;
            ApplyTier(_tier);

            Vector3 toward = -lightDir;
            float size = p.Moon ? 2.2f : 1.8f;     // degrees; the bloom spreads the sun past its disc
            Color disc = p.Moon ? new Color(0.93f, 0.94f, 0.98f, 1f) : Color.Lerp(new Color(1f, 0.96f, 0.82f, 1f), p.SunColor, 0.4f);
            _domeMat.SetColor("_SkyTop", p.SkyTop);
            _domeMat.SetColor("_SkyHorizon", p.SkyHorizon);
            _domeMat.SetColor("_SkyGround", p.SkyGround);
            _domeMat.SetColor("_HazeColor", p.FogColor);
            _domeMat.SetVector("_SunDir", new Vector4(toward.x, toward.y, toward.z, 0f));
            _domeMat.SetColor("_DiscColor", disc);
            _domeMat.SetFloat("_DiscCos", Mathf.Cos(size * Mathf.Deg2Rad));
            _domeMat.SetFloat("_MoonMode", p.Moon ? 1f : 0f);
            _domeMat.SetFloat(StarsId, _stars);
            // The stars, constellations and Milky Way turn together as the look has them; the dome's gradient stays level.
            _turn = Quaternion.Euler(p.SkyTurn);
            _starRenderer.transform.localRotation = _turn;
            foreach (var c in _constellations.Values) if (c.Renderer != null) c.Renderer.transform.localRotation = _turn;
            Vector3 mn = NightSky.MilkyNormal(p);
            _domeMat.SetVector("_MilkyNormal", new Vector4(mn.x, mn.y, mn.z, 0f));
            Vector3 mc = NightSky.MilkyCore(p);
            _domeMat.SetVector("_MilkyCore", new Vector4(mc.x, mc.y, mc.z, 0f));
            _domeMat.SetVector("_Clouds", p.Clouds);
            Shader.SetGlobalVector("_OLD_Smoke", p.Smoke);   // the sky's columns and the horizon's fires (ComicHorizon)
            _starMat.SetFloat(StarsId, _stars);
            _highlightMat.SetFloat(StarsId, Mathf.Max(_stars, 0.6f));
            _starRenderer.enabled = _stars > 0.01f;

            RenderSettings.skybox = null;
            RenderSettings.sun = Sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(p.AmbientColor, p.SkyTop, 0.25f) * 1.1f;
            RenderSettings.ambientEquatorColor = p.AmbientColor;
            RenderSettings.ambientGroundColor = Color.Lerp(p.AmbientColor, p.SkyGround, 0.35f) * 0.75f;
            RenderSettings.fog = p.FogEnd > p.FogStart;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = p.FogColor;
            RenderSettings.fogStartDistance = p.FogStart;
            RenderSettings.fogEndDistance = p.FogEnd;

            ComicMaterials.SetGlobalLook(p);
        }

        // Drawn round the eye: each camera, just before it culls, takes the dome, stars and lines round itself. (Moved
        // by the drive round its own camera alone, another camera saw them off-centre: a comic panel's (LEARNINGS G69)
        // and the checker's views round the car on side-on page 5 (G130, 16 Dec 2026).)
        private void OnEnable() => Camera.onPreCull += Centre;
        private void OnDisable() => Camera.onPreCull -= Centre;
        private void Centre(Camera c) => transform.position = c.transform.position;

        public void ShowConstellation(string name)
        {
            if (name == null) return;
            if (_constellations.TryGetValue(name.Trim(), out var c)) c.Shown = true;
            else Debug.LogWarning("[OneLastDrive] No constellation called " + name);
        }

        public void HideConstellations()
        {
            foreach (var c in _constellations.Values) c.Shown = false;
        }

        /// <summary>World direction to a constellation's centre, for aiming the camera at it.</summary>
        public Vector3 ConstellationDirection(string name)
        {
            return name != null && _constellations.TryGetValue(name.Trim(), out var c) ? _turn * c.Center : new Vector3(0f, 0.7f, 0.7f).normalized;
        }

        public bool IsConstellationShown(string name) =>
            name != null && _constellations.TryGetValue(name.Trim(), out var c) && c.Shown;

        /// <summary>Called by GraphicsTier: sun shadows soft on High, hard on Medium, off on Low.</summary>
        public void ApplyTier(int tier)
        {
            _tier = tier;
            if (Sun == null) return;
            Sun.shadows = tier >= GraphicsTier.High ? LightShadows.Soft : (tier == GraphicsTier.Medium ? LightShadows.Hard : LightShadows.None);
        }

        // ------------------------------------------------------------------ frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_starMat != null) _starMat.SetFloat(StarsBoostId, _starsBoost);
            if (_highlightMat != null) _highlightMat.SetFloat(StarsBoostId, 0.6f + _starsBoost);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var c in _constellations.Values)
            {
                if (c.Shown)
                {
                    c.Fade = Mathf.MoveTowards(c.Fade, 1f, dt * 1.2f);
                    if (c.Fade > 0.2f) c.Draw = Mathf.MoveTowards(c.Draw, 1f, dt * 0.45f);
                }
                else
                {
                    c.Fade = Mathf.MoveTowards(c.Fade, 0f, dt * 1.5f);
                    if (c.Fade <= 0f) c.Draw = 0f;
                }
                bool visible = c.Fade > 0.001f;
                if (c.Renderer.enabled != visible) c.Renderer.enabled = visible;
                if (!visible) continue;
                _mpb.Clear();
                _mpb.SetFloat(FadeId, c.Fade);
                _mpb.SetFloat(DrawId, c.Draw);
                c.Renderer.SetPropertyBlock(_mpb);
            }
        }

        // ------------------------------------------------------------------ building

        /// <summary>The sky's draw queue: after the opaque and cut-out scenery, before anything transparent; the horizon's
        /// rings come just after it (ComicMaterials.HorizonLayer).</summary>
        public const int SkyQueue = 2501;

        private void Build()
        {
            Instance = this;
            var shader = ComicMaterials.LoadShader("ComicSky", "OneLastDrive/ComicSky");
            // Drawn after everything solid (SkyQueue), on the far plane, so the sky's clouds are worked out only where the
            // sky shows, not under the land and the car as well.
            _domeMat = MakeMat(shader, "Sky Dome", 0f, BlendMode.One, BlendMode.Zero, CullMode.Off, SkyQueue);
            _starMat = MakeMat(shader, "Sky Stars", 1f, BlendMode.One, BlendMode.One, CullMode.Off, SkyQueue + 1);
            _lineMat = MakeMat(shader, "Sky Constellation Lines", 2f, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, CullMode.Off, SkyQueue + 2);
            _highlightMat = MakeMat(shader, "Sky Constellation Stars", 1f, BlendMode.One, BlendMode.One, CullMode.Off, SkyQueue + 3);

            _domeRenderer = MakeRenderer("Dome", BuildDome(48, 24), _domeMat);

            var constellationData = BuildConstellations();
            BuildMilkyWay();
            _starRenderer = MakeRenderer("Stars", BuildStarMesh(), _starMat);

            foreach (var cd in constellationData)
            {
                var r = MakeRenderer("Constellation " + cd.c.Name, cd.mesh, _lineMat);
                r.sharedMaterials = new[] { _lineMat, _highlightMat };
                r.enabled = false;
                cd.c.Renderer = r;
                _constellations[cd.c.Name] = cd.c;
            }

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            Sun = sunGo.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowBias = 0.05f;
            Sun.shadowNormalBias = 0.4f;
            Sun.renderMode = LightRenderMode.ForcePixel;
            ApplyTier(GraphicsTier.Current >= 0 ? GraphicsTier.Current : GraphicsTier.High);
        }

        private static Material MakeMat(Shader shader, string name, float mode, BlendMode src, BlendMode dst, CullMode cull, int queue)
        {
            var m = new Material(shader) { name = name, renderQueue = queue };
            m.SetFloat(ModeId, mode);
            m.SetFloat(SrcId, (float)src);
            m.SetFloat(DstId, (float)dst);
            m.SetFloat(CullId, (float)cull);
            m.SetFloat(FadeId, 1f);
            m.SetFloat(DrawId, 1f);
            return m;
        }

        private MeshRenderer MakeRenderer(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        private static Mesh BuildDome(int seg, int rings)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float el = Mathf.Lerp(-90f, 90f, v) * Mathf.Deg2Rad;
                for (int s = 0; s <= seg; s++)
                {
                    float az = s / (float)seg * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el)) * DomeRadius);
                }
            }
            int row = seg + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int a = r * row + s, b = a + 1, c = a + row, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var m = new Mesh { name = "Sky Dome" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * DomeRadius * 2f);
            return m;
        }

        private static Vector3 Dir(float azDeg, float elDeg) => NightSky.Dir(azDeg, elDeg);

        private static void Basis(Vector3 f, out Vector3 right, out Vector3 up)
        {
            right = Vector3.Cross(Vector3.up, f);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
            right.Normalize();
            up = Vector3.Cross(f, right).normalized;
        }

        /// <summary>Maps a shape given in degrees around a centre direction onto the sky, rotated by rotDeg.</summary>
        private static Vector3 Place(Vector3 center, float xDeg, float yDeg, float scale, float rotDeg)
        {
            Basis(center, out var right, out var up);
            float rot = rotDeg * Mathf.Deg2Rad;
            float x = (xDeg * Mathf.Cos(rot) - yDeg * Mathf.Sin(rot)) * scale;
            float y = (xDeg * Mathf.Sin(rot) + yDeg * Mathf.Cos(rot)) * scale;
            return (center + right * Mathf.Tan(x * Mathf.Deg2Rad) + up * Mathf.Tan(y * Mathf.Deg2Rad)).normalized;
        }

        private static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Local (x, y) degrees of a sky direction around a centre direction (inverse of Place without rotation).</summary>
        private static Vector2 Local(Vector3 center, Vector3 dir)
        {
            Basis(center, out var right, out var up);
            float f = Vector3.Dot(dir, center);
            if (f < 0.05f) f = 0.05f;
            return new Vector2(Mathf.Atan(Vector3.Dot(dir, right) / f) * Mathf.Rad2Deg, Mathf.Atan(Vector3.Dot(dir, up) / f) * Mathf.Rad2Deg);
        }

        private List<(Constellation c, Mesh mesh)> BuildConstellations()
        {
            var result = new List<(Constellation, Mesh)>();
            Vector3 polaris = Dir(0f, 35f); // the North Star sits at the latitude: about 35 degrees over western Oklahoma

            // Big Dipper: rotate the shape so the two pointer stars (Merak -> Dubhe) aim at Polaris.
            var dipper = new[]
            {
                new StarDef("Alkaid", -12f, -1f, 0.85f), new StarDef("Mizar", -8f, 1f, 0.8f), new StarDef("Alioth", -4.5f, 1.5f, 0.9f),
                new StarDef("Megrez", 0f, 0f, 0.6f), new StarDef("Phecda", 0.5f, -4.5f, 0.75f), new StarDef("Merak", 6f, -4f, 0.8f),
                new StarDef("Dubhe", 6.5f, 1.5f, 0.9f),
            };
            Vector3 dipperCenter = Dir(-34f, 38f);
            const float dipperScale = 1.3f;
            Vector2 pol = Local(dipperCenter, polaris);
            float dipperRot = 0f;
            for (int it = 0; it < 8; it++)
            {
                // Rotating the shape moves Dubhe too, so settle the angle by fixed-point iteration.
                Vector2 dubhe = Rotate(new Vector2(6.5f, 1.5f), dipperRot) * dipperScale;
                Vector2 merak = Rotate(new Vector2(6f, -4f), dipperRot) * dipperScale;
                float want = Mathf.Atan2(pol.y - dubhe.y, pol.x - dubhe.x);
                float have = Mathf.Atan2(dubhe.y - merak.y, dubhe.x - merak.x);
                dipperRot += Mathf.DeltaAngle(have * Mathf.Rad2Deg, want * Mathf.Rad2Deg);
            }
            var dipperLines = new List<(int, int, float)> { (0, 1, 1f), (1, 2, 1f), (2, 3, 1f), (3, 6, 1f), (6, 5, 1f), (5, 4, 1f), (4, 3, 1f), (6, 7, 0.45f) };
            result.Add(MakeConstellation("Big Dipper", dipperCenter, dipperScale, dipperRot, dipper, dipperLines, polaris));

            result.Add(MakeConstellation("Cassiopeia", Dir(33f, 47f), 1.4f, 0f, new[]
            {
                new StarDef("Caph", -6f, -1.5f, 0.8f), new StarDef("Schedar", -3f, 1.5f, 0.85f), new StarDef("Navi", 0f, -1f, 0.9f),
                new StarDef("Ruchbah", 3f, 2f, 0.75f), new StarDef("Segin", 6.5f, 0f, 0.7f),
            }, new List<(int, int, float)> { (0, 1, 1f), (1, 2, 1f), (2, 3, 1f), (3, 4, 1f) }, null));

            Vector3 cygnus = NightSky.Cygnus;
            result.Add(MakeConstellation("Cygnus", cygnus, 1.2f, 0f, new[]
            {
                new StarDef("Deneb", 0f, 8f, 1f), new StarDef("Sadr", 0f, 2f, 0.85f), new StarDef("Eta", 0f, -3f, 0.55f),
                new StarDef("Albireo", 0f, -8.5f, 0.7f), new StarDef("Gienah", -5f, 0.6f, 0.8f), new StarDef("Zeta", -9f, -2f, 0.6f),
                new StarDef("Delta", 4.5f, 3.6f, 0.7f), new StarDef("Iota", 8.5f, 6f, 0.55f),
            }, new List<(int, int, float)> { (0, 1, 1f), (1, 2, 1f), (2, 3, 1f), (5, 4, 1f), (4, 1, 1f), (1, 6, 1f), (6, 7, 1f) }, null));

            result.Add(MakeConstellation("Lyra", Dir(92f, 54f), 1.3f, 0f, new[]
            {
                new StarDef("Vega", 0f, 3f, 1f), new StarDef("Epsilon", 1.6f, 4.6f, 0.5f), new StarDef("Zeta", 1.4f, 1.6f, 0.55f),
                new StarDef("Delta", 2.6f, -1.6f, 0.5f), new StarDef("Gamma", 1f, -2.6f, 0.6f), new StarDef("Beta", -0.2f, -1.3f, 0.6f),
            }, new List<(int, int, float)> { (0, 1, 1f), (0, 2, 1f), (2, 3, 1f), (3, 4, 1f), (4, 5, 1f), (5, 2, 1f) }, null));

            Vector3 scorpius = NightSky.Scorpius;
            result.Add(MakeConstellation("Scorpius", scorpius, 1.2f, 0f, new[]
            {
                new StarDef("Antares", 0f, 0f, 1f), new StarDef("Dschubba", 4.5f, 1.5f, 0.75f), new StarDef("Pi", 4.8f, -0.8f, 0.6f),
                new StarDef("Acrab", 4.2f, 4f, 0.7f), new StarDef("Tau", -1.2f, -1.6f, 0.6f), new StarDef("Epsilon", -2.6f, -4.6f, 0.7f),
                new StarDef("Mu", -3.2f, -7.6f, 0.6f), new StarDef("Zeta", -2.4f, -10.6f, 0.55f), new StarDef("Eta", -0.6f, -12.6f, 0.6f),
                new StarDef("Sargas", 2f, -12.8f, 0.65f), new StarDef("Iota", 4.2f, -11.6f, 0.55f), new StarDef("Shaula", 5.6f, -10f, 0.85f),
                new StarDef("Lesath", 6.4f, -10.8f, 0.6f),
            }, new List<(int, int, float)>
            {
                (3, 1, 1f), (1, 2, 1f), (1, 0, 1f), (0, 4, 1f), (4, 5, 1f), (5, 6, 1f), (6, 7, 1f), (7, 8, 1f), (8, 9, 1f), (9, 10, 1f), (10, 11, 1f), (11, 12, 1f),
            }, null));

            // The one Cal makes up on the spot: a kite with its cross-spar and a tail
            // tumbling down the western sky.
            result.Add(MakeConstellation("Kite", Dir(-78f, 30f), 1.3f, -12f, new[]
            {
                new StarDef("Nose", 0f, 7.5f, 0.8f), new StarDef("Left wing", -4.2f, 1.8f, 0.7f), new StarDef("Right wing", 4.2f, 1.8f, 0.7f),
                new StarDef("Keel", 0f, -4f, 0.75f), new StarDef("Tail 1", 1.4f, -7.2f, 0.55f), new StarDef("Tail 2", -0.6f, -10.2f, 0.55f),
                new StarDef("Tail 3", 1.2f, -13.2f, 0.6f),
            }, new List<(int, int, float)>
            {
                (0, 1, 1f), (1, 3, 1f), (3, 2, 1f), (2, 0, 1f), (0, 3, 0.8f), (1, 2, 0.8f), (3, 4, 1f), (4, 5, 1f), (5, 6, 1f),
            }, null));

            // The Milky Way runs through Cygnus down to Scorpius, as it does in a real summer sky.
            _milkyNormal = Vector3.Cross(cygnus, scorpius).normalized;
            return result;
        }

        private (Constellation c, Mesh mesh) MakeConstellation(string name, Vector3 center, float scale, float rotDeg, StarDef[] stars,
            List<(int a, int b, float alpha)> lines, Vector3? extraStar)
        {
            var dirs = new List<Vector3>();
            var bright = new List<float>();
            foreach (var s in stars)
            {
                dirs.Add(Place(center, s.X, s.Y, scale, rotDeg));
                bright.Add(s.Brightness);
            }
            if (extraStar.HasValue)
            {
                dirs.Add(extraStar.Value.normalized);
                bright.Add(0.95f);
            }
            // These stars also live in the field, a little brighter than the background.
            for (int i = 0; i < dirs.Count; i++)
            {
                _starDirs.Add(dirs[i]);
                _starBright.Add(Mathf.Clamp01(bright[i] * 0.95f + 0.05f));
                _starTint.Add(name == "Scorpius" && i == 0 ? new Color(1f, 0.62f, 0.45f) : new Color(1f, 0.98f, 0.92f));
            }

            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var lineTris = new List<int>();
            var starTris = new List<int>();

            int n = lines.Count;
            float halfWidth = LineRadius * 0.0022f;
            for (int j = 0; j < n; j++)
            {
                Vector3 a = dirs[lines[j].a] * LineRadius, b = dirs[lines[j].b] * LineRadius;
                float ang = Mathf.Max(0.001f, Vector3.Angle(a, b) * Mathf.Deg2Rad);
                float gap = Mathf.Min(0.25f, 0.012f / ang);
                Vector3 pa = Vector3.Lerp(a, b, gap), pb = Vector3.Lerp(a, b, 1f - gap);
                Vector3 side = Vector3.Cross(pb - pa, (pa + pb) * 0.5f).normalized * halfWidth;
                int baseIndex = verts.Count;
                float u0 = j / (float)n, u1 = (j + 1) / (float)n;
                Color c = new Color(1f, 1f, 1f, lines[j].alpha);
                verts.Add(pa - side); uv0.Add(new Vector2(u0, -1f)); cols.Add(c); uv1.Add(Vector2.zero);
                verts.Add(pa + side); uv0.Add(new Vector2(u0, 1f)); cols.Add(c); uv1.Add(Vector2.zero);
                verts.Add(pb + side); uv0.Add(new Vector2(u1, 1f)); cols.Add(c); uv1.Add(Vector2.zero);
                verts.Add(pb - side); uv0.Add(new Vector2(u1, -1f)); cols.Add(c); uv1.Add(Vector2.zero);
                lineTris.Add(baseIndex); lineTris.Add(baseIndex + 1); lineTris.Add(baseIndex + 2);
                lineTris.Add(baseIndex); lineTris.Add(baseIndex + 2); lineTris.Add(baseIndex + 3);
            }

            for (int i = 0; i < dirs.Count; i++)
            {
                float size = LineRadius * (0.006f + 0.006f * bright[i]);
                AddStarQuad(verts, cols, uv0, uv1, starTris, dirs[i] * (LineRadius * 0.998f), dirs[i], size,
                    new Color(1f, 0.97f, 0.9f, Mathf.Clamp01(0.6f + 0.4f * bright[i])), 0.37f * i, 1f);
            }

            var mesh = new Mesh { name = "Constellation " + name };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(lineTris, 0);
            mesh.SetTriangles(starTris, 1);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * LineRadius * 2f);

            Vector3 centroid = Vector3.zero;
            foreach (var d in dirs) centroid += d;
            var c2 = new Constellation { Name = name, Center = centroid.normalized };
            return (c2, mesh);
        }

        private void BuildMilkyWay()
        {
            var rng = new System.Random(1966);
            // Background field over the upper sky: dense, as L7's is, most of it faint.
            for (int i = 0; i < 1500; i++)
            {
                float y = (float)(rng.NextDouble() * 1.05 - 0.05);
                float az = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                _starDirs.Add(new Vector3(r * Mathf.Sin(az), y, r * Mathf.Cos(az)));
                _starBright.Add(Mathf.Pow((float)rng.NextDouble(), 2.6f) * 0.8f + 0.12f);
                _starTint.Add(StarTint(rng));
            }
            // A denser, fainter river of stars along the Milky Way.
            Basis(_milkyNormal, out var e1, out var e2);
            for (int i = 0; i < 1200; i++)
            {
                float t = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float g = Gaussian(rng) * 0.08f;
                Vector3 d = (Mathf.Cos(t) * e1 + Mathf.Sin(t) * e2 + _milkyNormal * g).normalized;
                if (d.y < -0.05f) continue;
                _starDirs.Add(d);
                _starBright.Add(Mathf.Pow((float)rng.NextDouble(), 3f) * 0.5f + 0.08f);
                _starTint.Add(StarTint(rng));
            }
        }

        private static float Gaussian(System.Random rng)
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return (float)(System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Cos(2.0 * System.Math.PI * u2));
        }

        private static Color StarTint(System.Random rng)
        {
            double k = rng.NextDouble();
            if (k < 0.15) return new Color(0.8f, 0.88f, 1f);
            if (k < 0.27) return new Color(1f, 0.92f, 0.78f);
            return new Color(1f, 1f, 0.97f);
        }

        private Mesh BuildStarMesh()
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < _starDirs.Count; i++)
            {
                float b = _starBright[i];
                float size = StarRadius * (0.0025f + 0.0045f * b);
                Color c = _starTint[i];
                c.a = b;
                AddStarQuad(verts, cols, uv0, uv1, tris, _starDirs[i] * StarRadius, _starDirs[i], size, c, (i * 0.618034f) % 1f, b > 0.7f ? 1f : 0f);
            }
            var mesh = new Mesh { name = "Starfield" };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * StarRadius * 2f);
            return mesh;
        }

        private static void AddStarQuad(List<Vector3> verts, List<Color> cols, List<Vector2> uv0, List<Vector2> uv1, List<int> tris,
            Vector3 center, Vector3 dir, float size, Color color, float phase, float sparkle)
        {
            Basis(dir, out var right, out var up);
            int b = verts.Count;
            verts.Add(center + (-right - up) * size);
            verts.Add(center + (right - up) * size);
            verts.Add(center + (right + up) * size);
            verts.Add(center + (-right + up) * size);
            uv0.Add(new Vector2(-1f, -1f)); uv0.Add(new Vector2(1f, -1f)); uv0.Add(new Vector2(1f, 1f)); uv0.Add(new Vector2(-1f, 1f));
            var u = new Vector2(phase, sparkle);
            uv1.Add(u); uv1.Add(u); uv1.Add(u); uv1.Add(u);
            cols.Add(color); cols.Add(color); cols.Add(color); cols.Add(color);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }
    }
}
