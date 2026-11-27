using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>The two comic fonts (SIL OFL, see Resources/Fonts/FONTS_LICENSE_OFL.txt).</summary>
    public static class Fonts
    {
        private static Font _display, _body;

        /// <summary>Bangers: hand-lettered sound effects, titles, the HUD numbers.</summary>
        public static Font Display => _display != null ? _display : (_display = Load("Fonts/Bangers"));

        /// <summary>Comic Neue Bold: speech balloons, captions, menus.</summary>
        public static Font Body => _body != null ? _body : (_body = Load("Fonts/ComicNeue-Bold"));

        private static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f != null) return f;
            foreach (var name in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
            {
                try { f = Resources.GetBuiltinResource<Font>(name); } catch (System.Exception) { f = null; }
                if (f != null) return f;
            }
            return null;
        }
    }
}
