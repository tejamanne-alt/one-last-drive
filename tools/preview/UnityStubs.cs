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
        /// <summary>A plain blend, normalised: the preview only lerps sun directions a few degrees apart.</summary>
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            float x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, z = a.z + (b.z - a.z) * t;
            float m = MathF.Sqrt(x * x + y * y + z * z);
            return m > 1e-6f ? new Vector3(x / m, y / m, z / m) : a;
        }
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public static class Mathf
    {
        public static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
    }

    public static class Debug
    {
        public static void Log(object o) => Console.Error.WriteLine(o);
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
        public static string ToHtmlStringRGB(Color c)
        {
            int b(float v) => (int)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f);
            return $"{b(c.r):X2}{b(c.g):X2}{b(c.b):X2}";
        }
    }
}
