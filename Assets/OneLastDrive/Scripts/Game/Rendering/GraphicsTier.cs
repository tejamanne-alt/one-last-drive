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
                Application.targetFrameRate = 60;
            }
            else
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
            }

            // Print details grow with the screen's density so they read at arm's length on a phone.
            float print = PrintScaleFor(Screen.dpi);
            ComicMaterials.PrintScale = print;
            ComicMaterials.OutlineScale = tier == Low ? 0f : print;
            ComicMaterials.SetHatching(tier >= Medium);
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
            // Keep the orientation the app is currently in.
            bool landscape = Screen.width >= Screen.height;
            int w = landscape ? Mathf.Max(nativeW, nativeH) : Mathf.Min(nativeW, nativeH);
            int h = landscape ? Mathf.Min(nativeW, nativeH) : Mathf.Max(nativeW, nativeH);
            Screen.SetResolution(Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale), true);
            ResolutionScale = scale;
        }
    }

    /// <summary>
    /// Frame-pacing governor for phones: if frames stay over budget for a few seconds, step the tier
    /// down, then the resolution. It never steps back up mid-session and never runs on desktop.
    /// </summary>
    public sealed class FramePacer : MonoBehaviour
    {
        public float TargetFps = 60f;
        [Tooltip("Fraction of the target frame rate below which we count as over budget.")]
        public float Tolerance = 0.9f;
        public float SustainSeconds = 4f;
        public float CooldownSeconds = 6f;
        public bool AllowOnDesktop;

        public float AverageFrameMs { get; private set; }
        public int StepsTaken { get; private set; }

        private float _avg;
        private float _over;
        private float _cooldown = 5f;

        public static FramePacer Ensure(GameObject host)
        {
            var p = host.GetComponent<FramePacer>();
            return p != null ? p : host.AddComponent<FramePacer>();
        }

        private void Update()
        {
            if (!Application.isMobilePlatform && !AllowOnDesktop) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.25f) return; // loading hitch or a pause: ignore
            _avg = _avg <= 0f ? dt : Mathf.Lerp(_avg, dt, 0.05f);
            AverageFrameMs = _avg * 1000f;
            _cooldown -= dt;
            float budget = 1f / Mathf.Max(1f, TargetFps * Tolerance);
            if (_avg > budget) _over += dt;
            else _over = Mathf.Max(0f, _over - dt * 0.5f);
            if (_over > SustainSeconds && _cooldown <= 0f)
            {
                StepDown();
                _over = 0f;
                _cooldown = CooldownSeconds;
            }
        }

        private void StepDown()
        {
            int tier = GraphicsTier.Current < 0 ? GraphicsTier.AutoDetect() : GraphicsTier.Current;
            if (tier > GraphicsTier.Low) GraphicsTier.Apply(tier - 1);
            else if (GraphicsTier.ResolutionScale > 0.71f) GraphicsTier.SetResolutionScale(GraphicsTier.ResolutionScale - 0.15f);
            else return;
            StepsTaken++;
            Debug.Log("[OneLastDrive] FramePacer: " + AverageFrameMs.ToString("0.0") + " ms average, now " +
                      GraphicsTier.Name(GraphicsTier.Current) + " at " + Mathf.RoundToInt(GraphicsTier.ResolutionScale * 100f) + "% resolution");
        }
    }
}
