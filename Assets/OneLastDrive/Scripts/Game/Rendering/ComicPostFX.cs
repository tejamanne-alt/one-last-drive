using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The print pass on the main camera: colour plates out of register, ink lines from depth and normals,
    /// a soft glow from emissive parts, paper grain and the per-state grade, plus gameplay overlays
    /// (impact flash, boost speed lines, low-integrity vignette, desaturate for pause and fail).
    ///
    /// Tiers: Low = single tap, no depth-normals, no glow. Medium = ink lines + misregistration + light glow.
    /// High = everything, two-pass glow.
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
        public float Halftone = 1f, Ink = 1f, Misregistration = 1f, Grain = 1f;

        [Tooltip("How fast Flash returns to zero, per second.")]
        public float FlashDecay = 3.5f;
        [Tooltip("Strength of the emissive glow on Medium and High.")]
        public float Glow = 0.9f;
        [Tooltip("Normal difference that starts an ink line.")]
        public float EdgeNormal = 0.55f;
        [Tooltip("Bend in inverse depth that starts an ink line (0 on flat surfaces, about 1 across a silhouette).")]
        public float EdgeDepth = 0.12f;

        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int PaperId = Shader.PropertyToID("_PaperColor");
        private static readonly int GradeId = Shader.PropertyToID("_GradeTint");
        private static readonly int GradeSatId = Shader.PropertyToID("_GradeSat");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int HurtId = Shader.PropertyToID("_Hurt");
        private static readonly int DesatId = Shader.PropertyToID("_Desat");
        private static readonly int HalftoneId = Shader.PropertyToID("_Halftone");
        private static readonly int InkAmtId = Shader.PropertyToID("_InkAmt");
        private static readonly int MisregId = Shader.PropertyToID("_Misreg");
        private static readonly int GrainId = Shader.PropertyToID("_Grain");
        private static readonly int GlowAmtId = Shader.PropertyToID("_GlowAmt");
        private static readonly int GlowTexId = Shader.PropertyToID("_GlowTex");
        private static readonly int BlurId = Shader.PropertyToID("_BlurOffset");
        private static readonly int TimeId = Shader.PropertyToID("_TimeX");
        private static readonly int EdgeNormalId = Shader.PropertyToID("_EdgeNormal");
        private static readonly int EdgeDepthId = Shader.PropertyToID("_EdgeDepth");
        private static readonly int CamFarId = Shader.PropertyToID("_CamFar");

        private Camera _cam;
        private Material _mat;
        private int _appliedTier = -1;
        private Color _ink = new Color(0.12f, 0.1f, 0.14f, 1f);
        private Color _paper = new Color(0.95f, 0.92f, 0.83f, 1f);
        private Color _grade = Color.white;
        private float _saturation = 1f;

        public Camera Camera => _cam;

        /// <summary>Fires a white impact flash (keeps the stronger of the current and new value).</summary>
        public void Kick(float flash) { Flash = Mathf.Max(Flash, Mathf.Clamp01(flash)); }

        public void ApplyLook(LookPreset p)
        {
            _ink = p.Ink;
            _paper = p.Paper;
            _grade = p.GradeTint.maxColorComponent > 0.01f ? p.GradeTint : Color.white;
            _saturation = p.GradeSaturation > 0.01f ? p.GradeSaturation : 1f;
        }

        private void OnEnable()
        {
            _cam = GetComponent<Camera>();
            // LDR keeps an alpha channel in the camera target; the glow reads emissive parts from it.
            _cam.allowHDR = false;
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
            if (Tier >= 1) _cam.depthTextureMode |= DepthTextureMode.DepthNormals;
            else _cam.depthTextureMode &= ~DepthTextureMode.DepthNormals;
            if (_mat == null) return;
            SetKeyword("OLD_EDGES", Tier >= 1);
            SetKeyword("OLD_MISREG", Tier >= 1);
            SetKeyword("OLD_GLOW", Tier >= 1);
        }

        private void SetKeyword(string k, bool on)
        {
            if (on) _mat.EnableKeyword(k); else _mat.DisableKeyword(k);
        }

        private static bool HasAlpha(RenderTextureFormat f)
        {
            switch (f)
            {
                case RenderTextureFormat.RGB111110Float:
                case RenderTextureFormat.RGB565:
                case RenderTextureFormat.R8:
                case RenderTextureFormat.RHalf:
                case RenderTextureFormat.RFloat:
                case RenderTextureFormat.RGHalf:
                case RenderTextureFormat.RGFloat:
                case RenderTextureFormat.RG16:
                    return false;
                default:
                    return true;
            }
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
            _mat.SetFloat(GradeSatId, _saturation);
            _mat.SetFloat(FlashId, Flash);
            _mat.SetFloat(SpeedId, Speed);
            _mat.SetFloat(HurtId, Hurt);
            _mat.SetFloat(DesatId, Desaturate);
            _mat.SetFloat(HalftoneId, Halftone);
            _mat.SetFloat(InkAmtId, Ink);
            _mat.SetFloat(MisregId, Misregistration);
            _mat.SetFloat(GrainId, Grain);
            _mat.SetFloat(TimeId, Time.time);
            _mat.SetFloat(EdgeNormalId, EdgeNormal);
            _mat.SetFloat(EdgeDepthId, EdgeDepth);
            _mat.SetFloat(CamFarId, _cam != null ? _cam.farClipPlane : 1000f);

            RenderTexture glowA = null, glowB = null;
            bool glow = Tier >= 1 && Glow > 0f && HasAlpha(src.format);
            if (glow)
            {
                int w = Mathf.Max(16, src.width / 4), h = Mathf.Max(16, src.height / 4);
                glowA = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                glowB = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                glowA.filterMode = FilterMode.Bilinear;
                glowB.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, glowA, _mat, 1);
                _mat.SetVector(BlurId, new Vector4(1.5f, 1.5f, 0f, 0f));
                Graphics.Blit(glowA, glowB, _mat, 2);
                RenderTexture result = glowB;
                if (Tier >= 2)
                {
                    _mat.SetVector(BlurId, new Vector4(3f, 3f, 0f, 0f));
                    Graphics.Blit(glowB, glowA, _mat, 2);
                    result = glowA;
                }
                _mat.SetTexture(GlowTexId, result);
                _mat.SetFloat(GlowAmtId, Glow);
            }
            else
            {
                _mat.SetTexture(GlowTexId, Texture2D.blackTexture);
                _mat.SetFloat(GlowAmtId, 0f);
            }

            Graphics.Blit(src, dst, _mat, 0);

            if (glowA != null) RenderTexture.ReleaseTemporary(glowA);
            if (glowB != null) RenderTexture.ReleaseTemporary(glowB);
        }
    }
}
