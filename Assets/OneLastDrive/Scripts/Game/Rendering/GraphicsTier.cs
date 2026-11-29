using System;
using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// Three graphics tiers, the same on every platform. Mac and Windows always run High; phones pick a
    /// tier from their hardware and the <see cref="FramePacer"/> steps down if the frame rate sags.
    /// </summary>
    public static class GraphicsTier
    {
        public const int Low = 0, Medium = 1, High = 2;

        public static int Current { get; private set; } = -1;
        public static float ResolutionScale { get; private set; } = 1f;
        /// <summary>The frame rate phones aim for: 60, or 30 once the FramePacer has given up on 60 to keep the look.</summary>
        public static int FrameTarget { get; private set; } = 60;

        public static void SetFrameTarget(int fps)
        {
            FrameTarget = fps;
            if (Application.isMobilePlatform) Application.targetFrameRate = fps;
        }
        public static event Action<int> Changed;

        public static string Name(int tier) => tier <= Low ? "Low" : (tier == Medium ? "Medium" : "High");

        /// <summary>Desktop and editor: High. Phones: by memory, cores and GPU feature level.</summary>
        public static int AutoDetect()
        {
            if (!Application.isMobilePlatform) return High;
            int mem = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            int shaderLevel = SystemInfo.graphicsShaderLevel;
            // Recent iPhones have six cores (two performance, four efficiency) and plenty of GPU;
            // the FramePacer still steps down if a phone can't hold 60 fps.
            if (mem >= 6000 && cores >= 6 && shaderLevel >= 50) return High;
            if (mem >= 3500 && shaderLevel >= 35) return Medium;
            return Low;
        }

        /// <summary>1 up to about 220 dpi (desktop monitors, laptops), rising to 2 at 440 dpi and up (phones).</summary>
        public static float PrintScaleFor(float dpi)
        {
            if (dpi <= 1f) dpi = 96f; // unknown
            return Mathf.Clamp(dpi / 220f, 1f, 2f);
        }

        public static void Apply(int tier)
        {
            tier = Mathf.Clamp(tier, Low, High);
            bool mobile = Application.isMobilePlatform;

            QualitySettings.pixelLightCount = tier == High ? 4 : (tier == Medium ? 2 : 1);
            QualitySettings.shadows = tier == High ? ShadowQuality.All : (tier == Medium ? ShadowQuality.HardOnly : ShadowQuality.Disable);
            QualitySettings.shadowDistance = tier == High ? 80f : (tier == Medium ? 50f : 0f);
            QualitySettings.shadowCascades = tier == High ? (mobile ? 2 : 4) : 0;
            QualitySettings.shadowResolution = tier == High ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.antiAliasing = tier == High ? (mobile ? 2 : 4) : (tier == Medium ? 2 : 0);
            QualitySettings.lodBias = tier == High ? 1.5f : (tier == Medium ? 1f : 0.7f);
            QualitySettings.anisotropicFiltering = tier == High ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;

            if (mobile)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = FrameTarget;
            }
            else
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
            }

            // Print details grow with the screen's density so they read at arm's length on a phone.
            float print = PrintScaleFor(Screen.dpi);
            ComicMaterials.PrintScale = print;
            ComicMaterials.OutlineScale = tier == Low || !ComicMaterials.InkOutlines ? 0f : print;
            if (SkyRig.Instance != null) SkyRig.Instance.ApplyTier(tier);
            for (int i = 0; i < ComicPostFX.Active.Count; i++)
                if (ComicPostFX.Active[i] != null) ComicPostFX.Active[i].Tier = tier;

            Current = tier;
            Changed?.Invoke(tier);
        }

        /// <summary>
        /// Renders phones below native resolution (0.6..1). Desktop is never scaled. The framebuffer is
        /// resized with Screen.SetResolution, which is cheap on iOS and Android.
        /// </summary>
        public static void SetResolutionScale(float scale)
        {
            if (!Application.isMobilePlatform) return;
            scale = Mathf.Clamp(scale, 0.6f, 1f);
            if (Mathf.Abs(scale - ResolutionScale) < 0.01f) return;
            int nativeW = Display.main.systemWidth, nativeH = Display.main.systemHeight;
            if (nativeW <= 0 || nativeH <= 0) return;
            // The game is landscape only (ProjectSetup.ApplyLandscape), so the long side is the width.
            int w = Mathf.Max(nativeW, nativeH), h = Mathf.Min(nativeW, nativeH);
            Screen.SetResolution(Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale), true);
            ResolutionScale = scale;
        }
    }

    /// <summary>
    /// Frame-pacing governor for phones: if frames stay over budget for a few seconds, it gives up pixels first, then
    /// frames, and the look last. Resolution goes to 85%, then 72% (still sharp at a phone's 460 dpi), then the frame
    /// rate from 60 to a steady 30, and only then the tier. It used to drop the tier first: the iPhone 17 Pro Max went to
    /// Low within seconds, with no shadows, flat ground and no corn (owner, 29 Nov 2026: "The grass, soil, and buildings
    /// are not good. Their textures are very bad"). It never steps back up mid-session and never runs on desktop.
    /// </summary>
    public sealed class FramePacer : MonoBehaviour
    {
        [Tooltip("Fraction of the target frame rate below which we count as over budget.")]
        public float Tolerance = 0.9f;
        public float SustainSeconds = 4f;
        public float CooldownSeconds = 6f;
        public bool AllowOnDesktop;

        public static FramePacer Active { get; private set; }
        public float AverageFrameMs { get; private set; }
        public int StepsTaken { get; private set; }

        private float _avg;
        private float _over;
        private float _cooldown = 8f;   // the first seconds hitch while Metal builds its shaders

        public static FramePacer Ensure(GameObject host)
        {
            var p = host.GetComponent<FramePacer>();
            return p != null ? p : host.AddComponent<FramePacer>();
        }

        private void OnEnable() => Active = this;
        private void OnDisable() { if (Active == this) Active = null; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.25f) return; // loading hitch or a pause: ignore
            _avg = _avg <= 0f ? dt : Mathf.Lerp(_avg, dt, 0.05f);
            AverageFrameMs = _avg * 1000f;
            if (!Application.isMobilePlatform && !AllowOnDesktop) return;
            _cooldown -= dt;
            float budget = 1f / Mathf.Max(1f, GraphicsTier.FrameTarget * Tolerance);
            if (_avg > budget) _over += dt;
            else _over = Mathf.Max(0f, _over - dt * 0.5f);
            if (_over > SustainSeconds && _cooldown <= 0f)
            {
                StepDown();
                _over = 0f;
                _avg = 0f;
                _cooldown = CooldownSeconds;
            }
        }

        private void StepDown()
        {
            float scale = GraphicsTier.ResolutionScale;
            int tier = GraphicsTier.Current < 0 ? GraphicsTier.AutoDetect() : GraphicsTier.Current;
            if (scale > 0.9f) GraphicsTier.SetResolutionScale(0.85f);
            else if (scale > 0.75f) GraphicsTier.SetResolutionScale(0.72f);
            else if (GraphicsTier.FrameTarget > 30) GraphicsTier.SetFrameTarget(30);
            else if (tier > GraphicsTier.Low) GraphicsTier.Apply(tier - 1);
            else return;
            StepsTaken++;
            Debug.Log("[OneLastDrive] FramePacer: " + AverageFrameMs.ToString("0.0") + " ms average, now " + BuildInfo.Graphics);
        }
    }
}
