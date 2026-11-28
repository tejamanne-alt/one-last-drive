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

        /// <summary>A small, faint stamp: version and build, e.g. "v0.1.0 · 9197ccc · 27 Nov 14:02".</summary>
        public static void Draw(Rect r, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUI.Label(r, "v" + Application.version + " · " + Stamp, ComicGui.Style(false, 16, new Color(1f, 1f, 1f, 0.6f), anchor));
        }
    }
}
