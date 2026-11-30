using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Which commit this build was made from, so a screenshot shows the version on the device.
    /// The editor writes Resources/BuildStamp.txt (git commit and build time) on load and before
    /// every build; without it (a fresh checkout before Unity opens) this reads "dev".
    /// </summary>
    public static class BuildInfo
    {
        private static string _stamp;

        public static string Stamp
        {
            get
            {
                if (_stamp != null) return _stamp;
                var t = Resources.Load<TextAsset>("BuildStamp");
                _stamp = t != null && !string.IsNullOrWhiteSpace(t.text) ? t.text.Trim() : "dev";
                return _stamp;
            }
        }

        /// <summary>
        /// What the device is drawing at: the tier, the resolution and the frame rate it's getting, e.g.
        /// "High 85% 58 fps", so a screenshot from the phone says (owner testing on the phone, 29 Nov 2026).
        /// </summary>
        public static string Graphics
        {
            get
            {
                var p = Rendering.FramePacer.Active;
                string fps = p != null && p.AverageFrameMs > 0.1f ? " " + Mathf.RoundToInt(1000f / p.AverageFrameMs) + " fps" : "";
                string cap = Rendering.GraphicsTier.FrameTarget < 60 ? " (30 cap)" : "";
                return Rendering.GraphicsTier.Name(Rendering.GraphicsTier.Current) + " " +
                       Mathf.RoundToInt(Rendering.GraphicsTier.ResolutionScale * 100f) + "%" + fps + cap;
            }
        }

        /// <summary>A small, faint stamp: version, build and graphics, e.g. "v0.1.0 · 9197ccc · 27 Nov 14:02 · High 100% 60 fps".</summary>
        public static void Draw(Rect r, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUI.Label(r, "v" + Application.version + " · " + Stamp + " · " + Graphics, ComicGui.Style(false, 16, new Color(1f, 1f, 1f, 0.6f), anchor));
        }
    }
}
