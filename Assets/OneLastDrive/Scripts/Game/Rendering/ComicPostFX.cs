using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The film and the print on the main camera, which renders HDR (ComicPostFX.shader, ComicPrint.cginc).
    /// <list type="bullet">
    /// <item>Film: motion blur at speed, bloom from what's brighter than white (the sun, chrome, lamps, neon), an
    /// exposure and a filmic tone curve, the state's grade, a lens vignette and grain: the world as it renders,
    /// photoreal, as the owner's L1_key_art shows it.</item>
    /// <item>The print over it, by <see cref="Comic"/>: the same picture printed as a comic, as L11_key_art_comic
    /// shows it (owner, 29 Nov 2026: "I need this exact comicbook vibe"): flat, rich colour; ink lines from the
    /// picture and from the scene's depth and normals; hatching, cross-hatching and solid black in the shadow; a dot
    /// screen; paper with a grain and a worn, creased edge. Its settings were tuned by printing L1 and laying it
    /// beside L11 (tools/preview/comic_still.py).</item>
    /// <item>The game's beats over both: the colour plates jumping out of register on an impact, speed lines while
    /// boosting, the low-integrity vignette, the impact flash, the faded print for pause and fail.</item>
    /// </list>
    /// Tiers: Low = no depth-normals, no bloom. Medium = scene edges + a one-blur bloom. High = both, two blurs.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class ComicPostFX : MonoBehaviour
    {
        /// <summary>Enabled instances, so GraphicsTier can retier them without scene searches.</summary>
        public static readonly List<ComicPostFX> Active = new List<ComicPostFX>();

        public int Tier = 2;
        public float Flash;
        public float Speed;
        public float Hurt;
        public float Desaturate;
        public float Motion;                    // 0..1: the car's speed, for the motion blur (DriveSession sets it)
        // Grain moves every frame; at full strength it fizzed over the whole phone screen (owner, 29 Nov 2026, on the
        // device: "The game has become even worse"). A trace of it is enough.
        // The scene's edge ink is off with the models' ink hull (ComicMaterials.InkOutlines) while the game is matched
        // to the key art; off, the camera skips its depth-normals pass too. It also inked objects through the leaf
        // cards, which aren't in that pass (a van's outline through the corn).
        public float Ink = 0f, Grain = 0.3f;
        [Tooltip("Exposure before the filmic tone curve.")]
        public float Exposure = 1.25f;
        [Tooltip("Contrast round the middle, after the curve.")]
        public float Contrast = 1.06f;
        [Tooltip("How much light past the threshold blooms.")]
        public float Bloom = 0.55f;
        [Tooltip("Brightness (HDR) past which light blooms.")]
        public float BloomThreshold = 1.1f;
        [Tooltip("The lens's darkening toward the corners.")]
        public float Vignette = 0.28f;

        // The print's settings were fitted to the owner's references (tools/preview/fit_print.py: L1 printed against
        // L11, L7 against its comic); the dot size, the dots' cool cast and the local contrast were set from L11.
        // Off: on the phone the print covered the whole frame in coloured dot noise, cast it red-orange (its colour
        // table) and framed it in a paper border (owner, 29 Nov 2026: "The game has become even worse and [un]viewable.
        // Revert back the comic filter first and let's work on it again"). The game shows the film, with its ink
        // outlines; the print's code and settings stay here while the comic look is worked out again.
        [Header("The print (L11)")]
        [Tooltip("0: the film alone (L1). 1: printed as a comic (L11).")]
        [Range(0f, 1f)] public float Comic = 0f;
        [Tooltip("Each tone pulled from the picture round it, so clouds stand off the sky.")]
        public float LocalContrast = 0.5f;
        [Tooltip("How much of the print's colour table (fitted from the references) to use: 0 the film's colour.")]
        [Range(0f, 1f)] public float PrintColour = 1f;
        [Tooltip("The dot screen's cell, as a share of the screen height (L11's: a 4.5 px period on 1024 lines).")]
        public float DotSize = 0.0045f;
        [Tooltip("How strongly the dots show.")]
        public float Dots = 0.775f;
        [Tooltip("How dark the dots are, against the tint between them.")]
        public float DotDarkness = 0.535f;
        [Tooltip("How blue-violet the dots go where the colour is pale (the sky).")]
        public float DotCoolness = 1.5f;
        [Tooltip("Ink lines drawn from the picture's edges and streaks.")]
        public float Lines = 0.65f;
        [Tooltip("How faint an edge the lines still catch.")]
        public float LineSensitivity = 8f;
        [Tooltip("Hatching in the shadow.")]
        public float Hatching = 2.5f;
        [Tooltip("Print-space lightness under which the picture prints as shadow wherever it is.")]
        public float ShadowLevel = 0.2f;
        [Tooltip("How much darker than the picture round it a place must be to start printing as shadow (1 any darker).")]
        public float ShadowStart = 0.87f;
        [Tooltip("The paper: its grain, its cream, its worn edge.")]
        public float Paper = 1.5f;
        [Tooltip("The worn edge's width, as a share of the screen's short side.")]
        public float PaperEdge = 0.007f;
        [Tooltip("How far the plates sit out of register, pixels on a 1080-line screen.")]
        public float Misregister = 0.8f;
        [Tooltip("The creases at two corners.")]
        public float Creases = 1f;

        [Tooltip("How fast Flash returns to zero, per second.")]
        public float FlashDecay = 3.5f;
        [Tooltip("Normal difference that starts an ink line.")]
        public float EdgeNormal = 0.55f;
        [Tooltip("Bend in inverse depth that starts an ink line (0 on flat surfaces, about 1 across a silhouette).")]
        public float EdgeDepth = 0.12f;

        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int PaperId = Shader.PropertyToID("_PaperColor");
        private static readonly int GradeId = Shader.PropertyToID("_GradeTint");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int HurtId = Shader.PropertyToID("_Hurt");
        private static readonly int DesatId = Shader.PropertyToID("_Desat");
        private static readonly int InkAmtId = Shader.PropertyToID("_InkAmt");
        private static readonly int GlowTexId = Shader.PropertyToID("_GlowTex");
        private static readonly int BlurId = Shader.PropertyToID("_BlurOffset");
        private static readonly int TimeId = Shader.PropertyToID("_TimeX");
        private static readonly int EdgeNormalId = Shader.PropertyToID("_EdgeNormal");
        private static readonly int EdgeDepthId = Shader.PropertyToID("_EdgeDepth");
        private static readonly int CamFarId = Shader.PropertyToID("_CamFar");
        private static readonly int MotionId = Shader.PropertyToID("_Motion");
        private static readonly int ThresholdId = Shader.PropertyToID("_BloomThreshold");
        private static readonly int FilmAId = Shader.PropertyToID("_FilmA");
        private static readonly int FilmBId = Shader.PropertyToID("_FilmB");
        private static readonly int ShadowToneId = Shader.PropertyToID("_ShadowTone");
        private static readonly int LightToneId = Shader.PropertyToID("_LightTone");
        private static readonly int ComicAId = Shader.PropertyToID("_ComicA");
        private static readonly int ComicBId = Shader.PropertyToID("_ComicB");
        private static readonly int ComicCId = Shader.PropertyToID("_ComicC");
        private static readonly int ComicEId = Shader.PropertyToID("_ComicE");
        private static readonly int PrintLutId = Shader.PropertyToID("_PrintLut");
        private static readonly int PrintLutSizeId = Shader.PropertyToID("_PrintLutSize");
        private static readonly int InkToneId = Shader.PropertyToID("_InkTone");
        private static readonly int PaperToneId = Shader.PropertyToID("_PaperTone");

        private Camera _cam;
        private Material _mat;
        private int _appliedTier = -1;
        private Color _ink = new Color(0.12f, 0.1f, 0.14f, 1f);
        private Color _paper = new Color(0.95f, 0.92f, 0.83f, 1f);
        private Color _grade = Color.white;
        private float _saturation = 1f, _lookExposure = 1f, _lookContrast = 1f;
        private Texture2D _lut;
        private string _lutName;
        private Color _shadowTone = Color.white, _lightTone = Color.white;

        public Camera Camera => _cam;

        /// <summary>Fires a white impact flash (keeps the stronger of the current and new value).</summary>
        public void Kick(float flash) { Flash = Mathf.Max(Flash, Mathf.Clamp01(flash)); }

        public void ApplyLook(LookPreset p)
        {
            _ink = p.Ink;
            _paper = p.Paper;
            _grade = p.GradeTint.maxColorComponent > 0.01f ? p.GradeTint : Color.white;
            _saturation = p.GradeSaturation > 0.01f ? p.GradeSaturation : 1f;
            _lookExposure = p.Exposure > 0.01f ? p.Exposure : 1f;
            _lookContrast = p.Contrast > 0.01f ? p.Contrast : 1f;
            LoadLut(string.IsNullOrEmpty(p.PrintLut) ? "day" : p.PrintLut);
            // The cinema split: shadows lean to the state's shadow tint, the light to the sun's colour.
            _shadowTone = Tone(p.ShadowTint);
            _lightTone = Tone(p.SunColor);
        }

        /// <summary>A colour as a tone to lean toward: its hue at unit brightness, so leaning keeps the light level.</summary>
        private static Color Tone(Color c)
        {
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            if (l < 0.001f) return Color.white;
            var t = new Color(c.r / l, c.g / l, c.b / l, 1f);
            return Color.Lerp(Color.white, t, 0.6f);
        }

        private void OnEnable()
        {
            _cam = GetComponent<Camera>();
            // HDR: light past white (the sun, chrome, lamps) survives to be tone-mapped and bloomed like film.
            _cam.allowHDR = true;
            if (!Active.Contains(this)) Active.Add(this);
            if (GraphicsTier.Current >= 0) Tier = GraphicsTier.Current;
            if (ComicMaterials.CurrentLook.Paper.a > 0f) ApplyLook(ComicMaterials.CurrentLook);
            EnsureMaterial();
            _appliedTier = -1;
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
            if (_lut != null) Destroy(_lut);
        }

        /// <summary>
        /// The look's print colour table, Resources/Looks/print_<paramref name="name"/>.bytes: one byte N, then an N*N x N
        /// RGB image, N slices of red across by green up, one per step of blue (as fit_print.py writes it). Linear data,
        /// not a picture: no sRGB conversion, no mipmaps, bilinear, clamped.
        /// </summary>
        private void LoadLut(string name)
        {
            if (name == _lutName && _lut != null) return;
            var asset = Resources.Load<TextAsset>("Looks/print_" + name);
            if (asset == null || asset.bytes.Length < 2) { Debug.LogWarning("ComicPostFX: no print colour table " + name); return; }
            byte[] b = asset.bytes;
            int n = b[0];
            if (b.Length < 1 + n * n * n * 3) { Debug.LogWarning("ComicPostFX: print colour table " + name + " is short"); return; }
            if (_lut != null) Destroy(_lut);
            _lut = new Texture2D(n * n, n, TextureFormat.RGB24, false, true)
            {
                name = "PrintLut " + name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            var data = new byte[n * n * n * 3];
            System.Array.Copy(b, 1, data, 0, data.Length);
            _lut.LoadRawTextureData(data);
            _lut.Apply(false, true);
            _lutName = name;
        }

        private void EnsureMaterial()
        {
            if (_mat != null) return;
            var shader = ComicMaterials.LoadShader("ComicPostFX", "Hidden/OneLastDrive/ComicPostFX");
            if (shader == null || !shader.isSupported || shader.name != "Hidden/OneLastDrive/ComicPostFX") return;
            _mat = new Material(shader) { name = "ComicPostFX (runtime)", hideFlags = HideFlags.DontSave };
        }

        private void Update()
        {
            Flash = Mathf.MoveTowards(Flash, 0f, Time.unscaledDeltaTime * FlashDecay);
            if (Tier != _appliedTier) ApplyTier();
        }

        private void ApplyTier()
        {
            Tier = Mathf.Clamp(Tier, 0, 2);
            _appliedTier = Tier;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (Tier >= 1 && Ink > 0.001f) _cam.depthTextureMode |= DepthTextureMode.DepthNormals;
            else _cam.depthTextureMode &= ~DepthTextureMode.DepthNormals;
            if (_mat == null) return;
            SetKeyword("OLD_EDGES", Tier >= 1 && Ink > 0.001f);
            SetKeyword("OLD_BLOOM", Tier >= 1);
        }

        private void SetKeyword(string k, bool on)
        {
            if (on) _mat.EnableKeyword(k); else _mat.DisableKeyword(k);
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null)
            {
                EnsureMaterial();
                if (_mat == null) { Graphics.Blit(src, dst); return; }
                _appliedTier = -1;
            }
            if (_appliedTier != Tier) ApplyTier();

            _mat.SetColor(InkColorId, _ink);
            _mat.SetColor(PaperId, _paper);
            _mat.SetColor(GradeId, _grade);
            _mat.SetVector(FilmAId, new Vector4(Exposure * _lookExposure, Contrast * _lookContrast, _saturation, Grain));
            _mat.SetVector(FilmBId, new Vector4(Vignette, Bloom, 0.35f, 0f));
            _mat.SetColor(ShadowToneId, _shadowTone);
            _mat.SetColor(LightToneId, _lightTone);
            _mat.SetFloat(FlashId, Flash);
            _mat.SetFloat(SpeedId, Speed);
            _mat.SetFloat(MotionId, Motion);
            _mat.SetFloat(HurtId, Hurt);
            _mat.SetFloat(DesatId, Desaturate);
            _mat.SetFloat(InkAmtId, Ink);
            _mat.SetFloat(TimeId, Time.time);
            _mat.SetFloat(EdgeNormalId, EdgeNormal);
            _mat.SetFloat(EdgeDepthId, EdgeDepth);
            _mat.SetFloat(CamFarId, _cam != null ? _cam.farClipPlane : 1000f);
            _mat.SetFloat(ThresholdId, BloomThreshold);
            // The print works in print space (gamma-encoded): its ink and paper go in as their sRGB values, unconverted.
            bool lut = _lut != null;
            _mat.SetVector(ComicAId, new Vector4(Comic, LocalContrast, lut ? PrintColour : 0f, DotSize));
            _mat.SetVector(ComicBId, new Vector4(Lines, LineSensitivity, Hatching, ShadowLevel));
            _mat.SetVector(ComicEId, new Vector4(Dots, DotDarkness, DotCoolness, ShadowStart));
            if (lut) { _mat.SetTexture(PrintLutId, _lut); _mat.SetVector(PrintLutSizeId, new Vector4(_lut.height, 0f, 0f, 0f)); }
            _mat.SetVector(ComicCId, new Vector4(Paper, PaperEdge, Misregister, Creases));
            _mat.SetVector(InkToneId, new Vector4(_ink.r, _ink.g, _ink.b, 1f));
            _mat.SetVector(PaperToneId, new Vector4(_paper.r, _paper.g, _paper.b, 1f));

            // Bloom: what's brighter than the threshold, at a quarter size, blurred once (twice on High).
            RenderTexture glowA = null, glowB = null;
            if (Tier >= 1 && Bloom > 0f)
            {
                int w = Mathf.Max(16, src.width / 4), h = Mathf.Max(16, src.height / 4);
                var fmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR) ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32;
                glowA = RenderTexture.GetTemporary(w, h, 0, fmt);
                glowB = RenderTexture.GetTemporary(w, h, 0, fmt);
                glowA.filterMode = FilterMode.Bilinear;
                glowB.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, glowA, _mat, 1);
                _mat.SetVector(BlurId, new Vector4(1.5f, 1.5f, 0f, 0f));
                Graphics.Blit(glowA, glowB, _mat, 2);
                RenderTexture result = glowB;
                if (Tier >= 2)
                {
                    _mat.SetVector(BlurId, new Vector4(3.5f, 3.5f, 0f, 0f));
                    Graphics.Blit(glowB, glowA, _mat, 2);
                    result = glowA;
                }
                _mat.SetTexture(GlowTexId, result);
            }
            else
            {
                _mat.SetTexture(GlowTexId, Texture2D.blackTexture);
            }

            Graphics.Blit(src, dst, _mat, 0);

            if (glowA != null) RenderTexture.ReleaseTemporary(glowA);
            if (glowB != null) RenderTexture.ReleaseTemporary(glowB);
        }
    }
}
