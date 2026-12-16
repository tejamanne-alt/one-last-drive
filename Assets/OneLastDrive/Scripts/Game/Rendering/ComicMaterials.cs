using System.Collections.Generic;
using OneLastDrive.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The shared comic materials. Every model uses one ComicToon material with GPU instancing; per-object
    /// colour (paint, skin, cloth, emission) goes through a MaterialPropertyBlock whose properties are all
    /// instanced, so identical meshes still batch. Global look (ink, shadow tint, ambient, fog, neon) is
    /// set once per level with <see cref="SetGlobalLook"/>.
    /// </summary>
    public static class ComicMaterials
    {
        public static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        public static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int PaintId = Shader.PropertyToID("_PaintColor");
        public static readonly int SkinId = Shader.PropertyToID("_SkinColor");
        public static readonly int ClothId = Shader.PropertyToID("_ClothColor");
        public static readonly int EmissionId = Shader.PropertyToID("_EmissionBoost");
        public static readonly int TextureTintId = Shader.PropertyToID("_TextureTint");

        private static readonly int InkId = Shader.PropertyToID("_OLD_InkColor");
        private static readonly int ShadowTintId = Shader.PropertyToID("_OLD_ShadowTint");
        private static readonly int AmbientSkyId = Shader.PropertyToID("_OLD_AmbientSky");
        private static readonly int AmbientGroundId = Shader.PropertyToID("_OLD_AmbientGround");
        private static readonly int FogColorId = Shader.PropertyToID("_OLD_FogColor");
        private static readonly int FogParamsId = Shader.PropertyToID("_OLD_FogParams");
        private static readonly int LeafGreyId = Shader.PropertyToID("_OLD_LeafGrey");
        private static readonly int NeonId = Shader.PropertyToID("_OLD_NeonBoost");
        private static readonly int RimId = Shader.PropertyToID("_OLD_RimStrength");
        private static readonly int SunSoftId = Shader.PropertyToID("_OLD_SunSoft");
        private static readonly int WetId = Shader.PropertyToID("_OLD_Wet");
        private static readonly int HalftoneDensityId = Shader.PropertyToID("_OLD_HalftoneDensity");
        private static readonly int PrintScaleId = Shader.PropertyToID("_OLD_PrintScale");
        private static readonly int SkyTopId = Shader.PropertyToID("_OLD_SkyTopC");
        private static readonly int SkyHorizonId = Shader.PropertyToID("_OLD_SkyHorizonC");
        private static readonly int SkyBelowId = Shader.PropertyToID("_OLD_SkyBelowC");
        private static readonly int SunTowardId = Shader.PropertyToID("_OLD_SunTowardC");
        private static readonly int SunColId = Shader.PropertyToID("_OLD_SunColC");
        private static readonly int LaneLineId = Shader.PropertyToID("_OLD_LaneLineC");

        /// <summary>
        /// Marks every vertex of a mesh the game draws in code as ComicToon's matte part (UV2.x 6, as the land: rough,
        /// none of the base part's sky mirror): a plant's skin or bark is not paint. A mesh with no part takes the base,
        /// whose mirror turned a column slate grey under a blue sky (page 8's saguaros) and a palm trunk a pale lilac
        /// pole at dusk (page 9; preview, 16 Dec 2026).
        /// </summary>
        public static void SetMatte(Mesh mesh)
        {
            var parts = new List<Vector2>(mesh.vertexCount);
            for (int i = 0; i < mesh.vertexCount; i++) parts.Add(new Vector2(6f, 0f));
            mesh.SetUVs(1, parts);
        }

        /// <summary>
        /// Dot cell size as a fraction of screen height at print scale 1 (about 4.5 px at 1080p,
        /// about 9 px on a phone): a fine printed texture, like an illustration's stipple.
        /// </summary>
        public const float BaseHalftoneDensity = 1f / 240f;

        /// <summary>The dot cell in use: the base grown by the print scale.</summary>
        public static float HalftoneDensity => BaseHalftoneDensity * _printScale;

        private static float _printScale = 1f;

        /// <summary>
        /// How much bigger the print details (halftone dots, ink lines, plates out of register,
        /// paper grain) are drawn, so they keep a readable physical size on dense phone screens:
        /// 1 on a desktop monitor, about 2 on a phone. Set by GraphicsTier from the screen's DPI.
        /// </summary>
        public static float PrintScale
        {
            get => _printScale;
            set
            {
                _printScale = Mathf.Clamp(value, 1f, 2.5f);
                Shader.SetGlobalFloat(PrintScaleId, _printScale);
                Shader.SetGlobalFloat(HalftoneDensityId, HalftoneDensity);
            }
        }

        /// <summary>The ComicToon LOD with the ink hull pass; below this (Low tier) the hull is skipped.</summary>
        public const int OutlineLod = 300;

        private static Material _toon, _fx, _fxChip, _fxRain, _fxAdditive, _fxGlow, _fxShaft, _shade;
        private static Texture2D _smokeTex, _flameTex;
        private static readonly Dictionary<Color32, Material> _unlit = new Dictionary<Color32, Material>();
        private static MaterialPropertyBlock _mpb;
        private static bool _insideFaces = true;
        private static bool _globalsReady;

        public static LookPreset CurrentLook { get; private set; }

        /// <summary>Shared ComicToon, instancing on, atlas bound.</summary>
        public static Material Toon
        {
            get
            {
                EnsureGlobals();
                if (_toon == null) _toon = CreateToon();
                return _toon;
            }
        }

        // The effects are soft and photographic, as the rest of the world now is: smoke a billow of soft noise, fire a
        // flickering flame, fading out close to the camera (owner's playtest, 29 Nov 2026: a damaged car's smoke drawn
        // in halftone dots filled the screen with dots, and the war-rig's explosion stood as orange dots and bars).

        /// <summary>Alpha-blended smoke and dust: a soft billow (SmokeTexture), gone within 2 m of the camera.</summary>
        public static Material FX => _fx != null ? _fx : (_fx = Effect("ComicFX", false, SmokeTexture, false, 2f));

        /// <summary>Alpha-blended debris chips: small soft dots, gone within 0.6 m of the camera.</summary>
        public static Material FXChip => _fxChip != null ? _fxChip : (_fxChip = Effect("ComicFXChip", false, null, true, 0.6f));

        /// <summary>
        /// Rain: FXChip's soft streaks, gone within 2 m of the camera and faint to 7 m. (With the chips' 0.6 m, drops
        /// passing the lens stood as thick white bars half the screen tall on pages 3 and 4, Unity tour3, 14 Dec 2026.)
        /// </summary>
        public static Material FXRain => _fxRain != null ? _fxRain : (_fxRain = Effect("ComicFXRain", false, null, true, 2f));

        /// <summary>Additive fire (FlameTexture): the boost flame, a burning engine, fireballs. Feeds the post glow.</summary>
        public static Material FXAdditive => _fxAdditive != null ? _fxAdditive : (_fxAdditive = Effect("ComicFXAdditive", true, FlameTexture, false, 1.2f));

        /// <summary>Additive glow with a radial falloff and no texture: the pickups' rings.</summary>
        public static Material FXGlow => _fxGlow != null ? _fxGlow : (_fxGlow = Effect("ComicFXGlow", true, null, true, 0f));

        /// <summary>
        /// A particle renderer drawn with an effect material: the material, the largest a particle may stand on screen
        /// (a share of its height), and the vertex data exactly as ComicUnlit reads it, position, colour, uv, nothing
        /// else. Every effect in the game is set up here, so every one always runs.
        /// </summary>
        public static void UseEffect(ParticleSystemRenderer r, Material material, float maxScreen)
        {
            // Always run: an effect starts empty (a rate of 0 until wanted, or bursts emitted by hand), and an empty
            // system has no bounds to be seen by, so automatic culling could pause it before its first puff. The
            // grader's blade dust and ripper spoil never showed (Unity check, 3 Dec 2026); set here for every effect,
            // not only the cars' ("fix all the cars and all the levels", the owner, 12 Dec 2026).
            var main = r.GetComponent<ParticleSystem>().main;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            r.sharedMaterial = material;
            r.maxParticleSize = maxScreen;
            r.SetActiveVertexStreams(EffectStreams);
        }

        private static readonly List<ParticleSystemVertexStream> EffectStreams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
        };

        private static Material Effect(string name, bool additive, Texture2D tex, bool radial, float nearFade)
        {
            EnsureGlobals();
            var m = additive
                ? CreateUnlit(name, BlendMode.One, BlendMode.One, false, CullMode.Off, ColorWriteMask.All, radial, nearFade, true, true, 3001)
                : CreateUnlit(name, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, CullMode.Off, ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue, radial, nearFade, false, false, 3000);
            if (tex != null) m.SetTexture("_MainTex", tex);
            return m;
        }

        /// <summary>A puff of smoke: soft fractal noise in a round, soft-edged billow (white; the particle tints it).</summary>
        public static Texture2D SmokeTexture => _smokeTex != null ? _smokeTex : (_smokeTex = SoftTexture("Smoke", 17.3f, false));

        /// <summary>A tongue of flame: a hot core, ragged above, in streaks (white; the particle tints it).</summary>
        public static Texture2D FlameTexture => _flameTex != null ? _flameTex : (_flameTex = SoftTexture("Flame", 51.9f, true));

        private static Texture2D SoftTexture(string name, float seed, bool flame)
        {
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float noise = 0f, amp = 0.5f, f = 2.5f;
                    for (int o = 0; o < 4; o++, amp *= 0.5f, f *= 2.1f)
                        noise += Mathf.PerlinNoise(seed + u * f, seed * 0.7f + (flame ? v * 0.45f : v) * f) * amp;   // flame: streaked upward
                    float r;
                    if (flame) r = Mathf.Sqrt(u * u * 1.6f + (v < 0f ? v * v * 1.4f : v * v * 0.55f));                // longer upward
                    else r = Mathf.Sqrt(u * u + v * v);
                    float edge = Mathf.Clamp01(1f - r + (noise - 0.47f) * 0.9f);
                    float a = edge * edge * (3f - 2f * edge) * Mathf.Lerp(0.55f, 1f, noise);
                    a *= Mathf.Clamp01(Mathf.Min(1f - Mathf.Abs(u), 1f - Mathf.Abs(v)) / 0.15f);   // nothing at the border: no straight cut
                    float glow = flame ? Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(1.4f - r * 1.6f)) : Mathf.Lerp(0.8f, 1f, noise);
                    byte g = (byte)(Mathf.Clamp01(glow) * 255f);
                    px[y * n + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(a) * 255f));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave,
            };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>
        /// A light's shaft in the air (page 7's searchlights): additive, as strong as the vertex alpha, and as strong as
        /// the shaft's wall faces the eye, so its edges are soft and it is brightest through its middle; gone within 3 m
        /// of the lens. Drawn flat, a shaft passing near the camera stood as a hard-edged red wedge across a third of the
        /// screen (Unity tour4, page 7 at 700 m, 14 Dec 2026).
        /// </summary>
        public static Material FXShaft
        {
            get
            {
                EnsureGlobals();
                if (_fxShaft == null)
                {
                    _fxShaft = CreateUnlit("ComicFXShaft", BlendMode.One, BlendMode.One, false, CullMode.Off, ColorWriteMask.All, false, 3f, true, true, 3001);
                    _fxShaft.SetFloat("_Soft", 1f);
                }
                return _fxShaft;
            }
        }

        /// <summary>
        /// A shadow laid on the ground: black, as strong as the vertex alpha, over the road with a small polygon
        /// offset, so the road shows through it darkened. Fogged as ComicUnlit fogs, which leaves the fog over it as it
        /// was. Page 7's wall shadows (HuntView).
        /// </summary>
        public static Material Shade
        {
            get
            {
                EnsureGlobals();
                if (_shade == null)
                {
                    _shade = CreateUnlit("ComicShade", BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, false, CullMode.Off,
                        ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue, false, 0f, false, false, 2460);
                    _shade.SetColor(ColorId, Color.black);
                    _shade.SetFloat("_OffsetFactor", -1f);
                    _shade.SetFloat("_OffsetUnits", -1f);
                }
                return _shade;
            }
        }

        /// <summary>Opaque unlit colour, cached per colour, with a small polygon offset for ground decals.</summary>
        /// <summary>
        /// The land's material: ComicGround, painting the fields per pixel (ComicGroundPaint.cginc). zOffset -1 pulls
        /// the strip beside the road in front of the land's tiles where they overlap. If ComicGround can't run here,
        /// ComicToon with the fields' colours baked into the vertices (the ground meshes carry both), so the land
        /// never goes flat white.
        /// </summary>
        public static Material Ground(float zOffset)
        {
            EnsureGlobals();
            if (_ground.TryGetValue(zOffset, out var m) && m != null) return m;
            var shader = Resources.Load<Shader>("Shaders/ComicGround");
            if (shader == null) shader = Shader.Find("OneLastDrive/ComicGround");
            if (shader != null && shader.isSupported)
            {
                m = new Material(shader) { name = "ComicGround " + zOffset };
                m.SetFloat("_ZOffset", zOffset);
            }
            else
            {
                Debug.LogWarning("[OneLastDrive] ComicGround is missing or unsupported here; the land falls back to ComicToon.");
                m = new Material(Toon) { name = "ComicGround fallback " + zOffset };
            }
            _ground[zOffset] = m;
            return m;
        }

        private static readonly Dictionary<float, Material> _ground = new Dictionary<float, Material>();

        /// <summary>
        /// The road's material: ComicRoad, painting the blacktop, shoulders and lines per pixel (ComicRoadPaint.cginc).
        /// If it can't run here, ComicToon with the surfaces' flat colours.
        /// </summary>
        public static Material Road()
        {
            EnsureGlobals();
            if (_road != null) return _road;
            var shader = Resources.Load<Shader>("Shaders/ComicRoad");
            if (shader == null) shader = Shader.Find("OneLastDrive/ComicRoad");
            if (shader != null && shader.isSupported) _road = new Material(shader) { name = "ComicRoad" };
            else
            {
                Debug.LogWarning("[OneLastDrive] ComicRoad is missing or unsupported here; the road falls back to ComicToon.");
                _road = new Material(Toon) { name = "ComicRoad fallback" };
                // The road's UVs are metres, not atlas places: plain white maps, so it shows the surfaces' own colours.
                _road.SetTexture(MainTexId, Texture2D.whiteTexture);
                _road.SetTexture(BaseMapId, Texture2D.whiteTexture);
            }
            return _road;
        }

        private static Material _road;

        /// <summary>
        /// Leaves and twigs (a model's "Leaves" part, r66_trees.py): ComicFoliage, alpha cut, both faces, light through
        /// the leaves. If it can't run here, ComicToon (the cards show square, but the game goes on).
        /// A copy of the material asset (Resources/Materials/ComicFoliage), as ComicToon's: a build keeps a shader's
        /// instanced variants only for a material asset with instancing on, and SceneryView draws every leaf card
        /// instanced. Made only at runtime until 29 Nov 2026, the phone's build had none, and the verges' grass, the
        /// corn and the cedars' crowns never drew (owner's playtest; every one drew in the editor, which strips nothing).
        /// </summary>
        public static Material Foliage
        {
            get
            {
                EnsureGlobals();
                if (_foliage != null) return _foliage;
                var asset = Resources.Load<Material>("Materials/ComicFoliage");
                var shader = LoadShader("ComicFoliage", "OneLastDrive/ComicFoliage");
                if (asset != null && asset.shader != null && asset.shader.isSupported)
                    _foliage = new Material(asset) { name = "ComicFoliage (runtime)", enableInstancing = true };
                else if (shader != null && shader.isSupported)
                    _foliage = new Material(shader) { name = "ComicFoliage (runtime)", enableInstancing = true };
                else
                {
                    Debug.LogWarning("[OneLastDrive] ComicFoliage is missing or unsupported here; leaves fall back to ComicToon.");
                    _foliage = Toon;
                }
                return _foliage;
            }
        }

        private static Material _foliage;

        /// <summary>The pole lines' wires (WireView): ComicWire, opened to at least a pixel on screen. Null if it can't
        /// run here (the wires are then left out).</summary>
        public static Material Wire()
        {
            EnsureGlobals();
            if (_wire != null) return _wire;
            var shader = LoadShader("ComicWire", "OneLastDrive/ComicWire");
            if (shader != null && shader.isSupported) _wire = new Material(shader) { name = "ComicWire" };
            else Debug.LogWarning("[OneLastDrive] ComicWire is missing or unsupported here; the poles stand without wires.");
            return _wire;
        }

        private static Material _wire;

        /// <summary>
        /// An oil slick's meshes drawn with ComicOil: a lit film over the road, glossy, hiding it only where the oil
        /// pools (drawn opaque, the drone and crane saw a black mound: diag/channel, 15 Dec 2026). Their own maps stay
        /// in the renderer's block, set when the model was spawned. Left as ComicToon if the shader can't run here.
        /// </summary>
        public static void UseOil(GameObject root)
        {
            EnsureGlobals();
            if (_oil == null)
            {
                var shader = LoadShader("ComicOil", "OneLastDrive/ComicOil");
                if (shader == null || shader.name != "OneLastDrive/ComicOil") return;
                _oil = new Material(shader) { name = "ComicOil" };
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = _oil;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static Material _oil;

        /// <summary>The material a model's part draws with: its leaves ("Leaves", "Leaves.LOD1"...) with Foliage, the rest Toon.</summary>
        public static Material For(string partName) => partName != null && partName.StartsWith("Leaves") ? Foliage : Toon;

        /// <summary>
        /// A layer of the horizon's silhouettes (Horizon): unlit vertex colour, drawn just after the sky (far layers
        /// first) without writing depth, so everything in the world draws over it and no ink pass sees it.
        /// </summary>
        /// <summary>A horizon ring's material (ComicHorizon): its kind (0 swells, 1 a tree line, 2 buttes and mesas),
        /// haze and true distance. Drawn after the sky, far rings first, without depth.</summary>
        public static Material HorizonLayer(int layer, int kind, float haze, float dist, float cell)
        {
            EnsureGlobals();
            if (!_horizon.TryGetValue(layer, out var m) || m == null)
                _horizon[layer] = m = new Material(LoadShader("ComicHorizon", "OneLastDrive/ComicHorizon")) { name = "ComicHorizon " + layer, renderQueue = SkyRig.SkyQueue + 5 + layer };
            m.SetFloat("_HorizonKind", kind);
            m.SetFloat("_HorizonHaze", haze);
            m.SetFloat("_HorizonDist", dist);
            m.SetFloat("_HorizonCell", cell);
            return m;
        }

        private static readonly Dictionary<int, Material> _horizon = new Dictionary<int, Material>();

        private static Material _water, _sea;

        /// <summary>A river's water (ComicWater; WaterView).</summary>
        public static Material Water()
        {
            EnsureGlobals();
            if (_water != null) return _water;
            _water = new Material(LoadShader("ComicWater", "OneLastDrive/ComicWater")) { name = "ComicWater" };
            return _water;
        }

        /// <summary>The open sea (RiverDef.Sea, page 9): the water shader with a deep blue-green body and waves the same size
        /// every way. As a river, a 6 km sea drew as an olive mudflat streaked across (Unity check, 2 Dec 2026).</summary>
        public static Material Sea()
        {
            EnsureGlobals();
            if (_sea != null) return _sea;
            _sea = new Material(LoadShader("ComicWater", "OneLastDrive/ComicWater")) { name = "ComicSea" };
            _sea.SetColor("_Deep", new Color(0.05f, 0.15f, 0.2f, 1f));
            _sea.SetColor("_Shallow", new Color(0.14f, 0.28f, 0.3f, 1f));
            _sea.SetFloat("_Sea", 1f);
            return _sea;
        }

        public static Material Unlit(Color c)
        {
            EnsureGlobals();
            Color32 key = c;
            if (_unlit.TryGetValue(key, out var m) && m != null) return m;
            m = CreateUnlit("ComicUnlit " + ColorUtility.ToHtmlStringRGBA(c), BlendMode.One, BlendMode.Zero, true, CullMode.Back,
                ColorWriteMask.Red | ColorWriteMask.Green | ColorWriteMask.Blue, false, 0f, false, false, 2010);
            m.SetColor(ColorId, c);
            m.SetFloat("_OffsetFactor", -1f);
            m.SetFloat("_OffsetUnits", -1f);
            _unlit[key] = m;
            return m;
        }

        /// <summary>
        /// Puts ComicToon on every material slot of the renderer and sets its per-object colours.
        /// Paint tints UV2 part 1, skin part 4, cloth part 5; emission scales part 2.
        /// </summary>
        public static void Apply(Renderer r, Color paint, Color skin, Color cloth, float emission = 1f)
        {
            Apply(r, paint, skin, cloth, emission, Color.white);
        }

        /// <summary>
        /// As above, with a tint for a textured model's own faces (the Meshy models: their colour is painted into
        /// their texture, so paint, skin and cloth leave them alone). White leaves them as painted.
        /// </summary>
        public static void Apply(Renderer r, Color paint, Color skin, Color cloth, float emission, Color textureTint)
        {
            // Models' meshes only. A wrecked car is repainted whole (ModelLibrary.Paint), and that reached the smoke
            // and fire burning on it too: they took ComicToon, and every wreck's flames and smoke stood as opaque,
            // sunlit squares (owner's playtests, 29 and 30 Nov 2026; a blast's fireball, on no car, was always soft).
            if (r == null || !(r is MeshRenderer || r is SkinnedMeshRenderer)) return;
            var toon = For(r.gameObject.name);
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length <= 1)
            {
                if (r.sharedMaterial != toon) r.sharedMaterial = toon;
            }
            else
            {
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != toon) { mats[i] = toon; dirty = true; }
                }
                if (dirty) r.sharedMaterials = mats;
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.Clear();
            _mpb.SetColor(PaintId, paint);
            _mpb.SetColor(SkinId, skin);
            _mpb.SetColor(ClothId, cloth);
            _mpb.SetFloat(EmissionId, emission);
            _mpb.SetColor(TextureTintId, textureTint);
            // Textured models (the Meshy ones) carry their own maps; they ride in the block, so those renderers
            // don't instance with others, which they never could anyway (each map is its own).
            if (r.TryGetComponent(out ModelTexture mt) && mt.Maps != null) mt.Maps.BindTo(_mpb);
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>Neutral paint, skin and cloth (white: the vertex colours show as authored).</summary>
        public static void ApplyDefault(Renderer r)
        {
            Apply(r, Color.white, Color.white, Color.white, 1f);
        }

        /// <summary>Applies ComicToon to every mesh renderer under a model root (FBX prefabs, puppets).</summary>
        public static void ApplyAll(GameObject root, Color paint, Color skin, Color cloth, float emission = 1f)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) Apply(r, paint, skin, cloth, emission);
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Apply(r, paint, skin, cloth, emission);
        }

        /// <summary>
        /// Whether models draw their inside: ComicToon's pass of the back faces, dark, so a gap into a shell shows a
        /// dark inside, not the sky (the Kestrel's front arch, 2 Dec 2026). Off on the Low tier for the frame time
        /// (ComicToon drops to its LOD 150 sub-shader). It was the ink outline's hull pass; there is no ink outline
        /// (owner, 2 Dec 2026: "Don't use those sketch markings"), and with the ink went the insides.
        /// </summary>
        public static bool InsideFaces
        {
            get => _insideFaces;
            set
            {
                _insideFaces = value;
                Shader.globalMaximumLOD = value ? int.MaxValue : 200;
            }
        }

        /// <summary>
        /// A colour for a shader global: rgb linear (in the linear colour space), alpha as given, as it can carry a
        /// number. Shader.SetGlobalColor passes a colour's numbers through as they are (only a material's colours are
        /// converted), so until 14 Dec 2026 every global colour reached the shaders as its sRGB numbers. At night the
        /// ambient light was seven times too strong, and the land, lit mostly by it and painted in these colours, came
        /// out pale as snow (Unity's land_bright check; owner, 14 Dec 2026: "It should look amazing.").
        /// </summary>
        public static Vector4 Linear(Color c)
        {
            Color l = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            return new Vector4(l.r, l.g, l.b, c.a);
        }

        /// <summary>Sets a global colour as the shaders read it: linear (<see cref="Linear"/>).</summary>
        public static void SetGlobalLinear(int id, Color c) => Shader.SetGlobalVector(id, Linear(c));

        /// <summary>Global shader values for the current state and time of day.</summary>
        public static void SetGlobalLook(LookPreset p)
        {
            CurrentLook = p;
            _globalsReady = true;
            SetGlobalLinear(InkId, p.Ink);
            SetGlobalLinear(ShadowTintId, p.ShadowTint);
            Color sky = Color.Lerp(p.AmbientColor, p.SkyTop, 0.25f) * 1.1f;
            Color ground = Color.Lerp(p.AmbientColor, p.SkyGround, 0.35f) * 0.75f;
            sky.a = ground.a = 1f;
            SetGlobalLinear(AmbientSkyId, sky);
            // What lights a surface from below: the fill, and the sun thrown back up by the ground (its colour, lit as
            // the sun lights it from its height). Without the sun's part, once the globals went linear, everything's
            // undersides and shaded sides went near black: page 8's shrubs were yellow caps on black balls, and the
            // cars' sides and backs black shapes (Unity tour3; owner, 14 Dec 2026: "Don't miss the details of each
            // asset"). The ground's own shade faces up and takes none of it.
            Shader.SetGlobalVector(AmbientGroundId, Linear(ground) + Vector4.Scale(Linear(p.SkyGround), Linear(p.SunColor))
                * (p.SunIntensity * Mathf.Max(0f, -p.SunDirection.normalized.y)));
            SetGlobalLinear(FogColorId, p.FogColor);
            // The sun (or moon) for the far land (ComicHorizonPaint.cginc): toward it, how strongly it models the
            // land (none in the dark), its colour at its brightest channel 1.
            var toward = -p.SunDirection.normalized;
            Shader.SetGlobalVector(SunTowardId, new Vector4(toward.x, toward.y, toward.z, Mathf.Clamp01(p.SunIntensity / 1.2f)));
            Vector4 sunCol = Linear(p.SunColor);
            sunCol /= Mathf.Max(0.001f, Mathf.Max(sunCol.x, Mathf.Max(sunCol.y, sunCol.z)));
            sunCol.w = 1f;
            Shader.SetGlobalVector(SunColId, sunCol);
            // The sky as shiny things reflect it (ComicLight.cginc's OLD_SkyIn): overhead, the horizon's haze, the land.
            SetGlobalLinear(SkyTopId, p.SkyTop);
            SetGlobalLinear(SkyHorizonId, Color.Lerp(p.SkyHorizon, p.FogColor, 0.5f));
            // What shiny things see below the horizon: the road under them and the land beyond, as bright as the sun or
            // moon lights them. (It was the grass's colour, and once the Meshy maps made chrome a true mirror,
            // 29 Nov 2026, the Stallion's bumper came out olive green, and would have glowed at night.)
            SetGlobalLinear(SkyBelowId, Color.Lerp(p.Asphalt, p.SkyGround, 0.5f) * Mathf.Clamp01(p.SunIntensity));
            SetGlobalLinear(LaneLineId, p.LaneLine);
            bool fog = p.FogEnd > p.FogStart + 0.01f;
            Shader.SetGlobalVector(FogParamsId, new Vector4(p.FogStart, p.FogEnd, fog ? 1f : 0f, 0f));
            Shader.SetGlobalFloat(NeonId, Mathf.Max(1f, p.NeonBoost.maxColorComponent));
            Shader.SetGlobalFloat(RimId, p.Stars > 0.5f ? 0.45f : 0.18f);
            Shader.SetGlobalFloat(SunSoftId, p.SunSoft);
            Shader.SetGlobalFloat(LeafGreyId, p.LeafGrey);
            Shader.SetGlobalFloat(HalftoneDensityId, HalftoneDensity);
            Shader.SetGlobalFloat(PrintScaleId, _printScale);
        }


        /// <summary>The ground and road after rain (LevelDef.Wet: pages 3 and 4), set with each page so a dry page after
        /// a wet one is dry again: the blacktop dark and glossy with water in its ruts, the land a fifth darker
        /// (ComicRoadPaint.cginc's OLD_RoadWet; owner, 14 Dec 2026: "Game should be an artful escape.").</summary>
        public static void SetWet(bool wet) => Shader.SetGlobalVector(WetId, new Vector4(wet ? 1f : 0f, 0f, 0f, 0f));

        private static void EnsureGlobals()
        {
            if (_globalsReady) return;
            SetGlobalLook(Palette.For("illinois", TimeOfDay.Afternoon));
            InsideFaces = _insideFaces;
        }

        internal static Shader LoadShader(string resourceName, string shaderName)
        {
            var s = Resources.Load<Shader>("Shaders/" + resourceName);
            if (s == null) s = Shader.Find(shaderName);
            if (s == null || !s.isSupported)
            {
                Debug.LogWarning("[OneLastDrive] Shader " + shaderName + " is missing or unsupported here; falling back.");
                var fallback = Shader.Find("Unlit/Color");
                if (fallback == null) fallback = Shader.Find("Hidden/InternalErrorShader");
                return fallback;
            }
            return s;
        }

        private static Material CreateToon()
        {
            // The material asset keeps the instancing variants from being stripped in builds; a copy is
            // used at runtime so the asset on disk is never modified from Play mode.
            var asset = Resources.Load<Material>("Materials/ComicToon");
            Material m = asset != null && asset.shader != null && asset.shader.isSupported
                ? new Material(asset)
                : new Material(LoadShader("ComicToon", "OneLastDrive/ComicToon"));
            m.name = "ComicToon (runtime)";
            var atlas = Resources.Load<Texture2D>("Atlases/shared_atlas");
            if (atlas != null)
            {
                atlas.wrapMode = TextureWrapMode.Clamp;
                m.SetTexture(MainTexId, atlas);
            }
            m.enableInstancing = true;
            return m;
        }

        private static Material CreateUnlit(string name, BlendMode src, BlendMode dst, bool zwrite, CullMode cull, ColorWriteMask mask,
            bool radial, float nearFade, bool additive, bool glowMask, int queue)
        {
            var m = new Material(LoadShader("ComicUnlit", "OneLastDrive/ComicUnlit")) { name = name };
            m.SetFloat("_SrcBlend", (float)src);
            m.SetFloat("_DstBlend", (float)dst);
            m.SetFloat("_ZWrite", zwrite ? 1f : 0f);
            m.SetFloat("_Cull", (float)cull);
            m.SetFloat("_ColorMask", (float)mask);
            m.SetFloat("_Radial", radial ? 1f : 0f);
            m.SetFloat("_NearFade", nearFade);
            m.SetFloat("_Additive", additive ? 1f : 0f);
            m.SetFloat("_GlowMask", glowMask ? 1f : 0f);
            if (!zwrite) m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = queue;
            return m;
        }
    }
}
