// Just enough of UnityEngine for Game/Palette.cs to compile outside Unity, so the preview uses the game's own colours.
using System;
using System.Globalization;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f, 1f);
        public static Color magenta => new Color(1f, 0f, 1f, 1f);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static Color operator *(Color x, float k) => new Color(x.r * k, x.g * k, x.b * k, x.a * k);
        public static Color Lerp(Color x, Color y, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
        public float maxColorComponent => Math.Max(r, Math.Max(g, b));
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            c = default;
            if (s == null || s.Length < 7 || s[0] != '#') return false;
            int v(int i) => int.Parse(s.Substring(i, 2), NumberStyles.HexNumber);
            c = new Color(v(1) / 255f, v(3) / 255f, v(5) / 255f, s.Length >= 9 ? v(7) / 255f : 1f);
            return true;
        }
    }
}
