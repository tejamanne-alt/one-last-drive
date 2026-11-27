using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Hand-drawn UI kit on IMGUI: inked panels, narration captions, speech balloons, outlined
    /// lettering, dials with needles. Everything is drawn in a virtual 1080-pixel-high space and
    /// scaled to the screen, and all textures are generated at startup (no image assets).
    /// </summary>
    public static class ComicGui
    {
        public static readonly Color Ink = new Color(0.1f, 0.08f, 0.12f);
        public static readonly Color Paper = new Color(0.97f, 0.93f, 0.82f);
        public static readonly Color Caption = new Color(1f, 0.86f, 0.38f);
        public static readonly Color Red = new Color(0.82f, 0.2f, 0.16f);
        public static readonly Color Teal = new Color(0.27f, 0.66f, 0.64f);
        public static readonly Color Green = new Color(0.45f, 0.72f, 0.32f);

        private static Texture2D _white, _round, _circle, _ring, _tri, _paper, _dots;
        private static GUIStyle _box;
        private static readonly Dictionary<long, GUIStyle> _styles = new Dictionary<long, GUIStyle>();

        public static float Scale => Screen.height / 1080f;
        public static float Width => Screen.width / Scale;
        public const float Height = 1080f;

        public static Texture2D White => _white != null ? _white : (_white = Solid(Color.white));

        public static void Begin()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        }

        // ------------------------------------------------------------ textures

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            t.SetPixels(new[] { c, c, c, c });
            t.Apply();
            return t;
        }

        private static Texture2D Rounded(int size, int radius)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private static Texture2D Disc(int size, float inner)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d) * (inner > 0f ? Mathf.Clamp01(d - inner * r) : 1f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private static Texture2D Triangle(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Apex at the bottom-centre (IMGUI y grows down, texture y grows up).
                    float half = (y / (float)size) * 0.5f * size;
                    float a = Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - size * 0.5f) + 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private static Texture2D PaperTex()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            var rng = new System.Random(7);
            for (int i = 0; i < px.Length; i++)
            {
                float g = 0.93f + (float)rng.NextDouble() * 0.07f;
                px[i] = new Color(g, g * 0.98f, g * 0.92f, 1f);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private static Texture2D Dots()
        {
            const int n = 16;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(4.2f - d));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private static GUIStyle BoxStyle
        {
            get
            {
                if (_box != null) return _box;
                if (_round == null) _round = Rounded(48, 14);
                _box = new GUIStyle { normal = { background = _round }, border = new RectOffset(16, 16, 16, 16) };
                return _box;
            }
        }

        public static GUIStyle Style(bool display, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
        {
            long key = (display ? 1L : 0L) | ((long)size << 1) | ((long)anchor << 12) | ((wrap ? 1L : 0L) << 20) | ((long)(color.r * 255) << 24) | ((long)(color.g * 255) << 32) | ((long)(color.b * 255) << 40) | ((long)(color.a * 255) << 48);
            if (_styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle
            {
                font = display ? Fonts.Display : Fonts.Body,
                fontSize = size,
                alignment = anchor,
                wordWrap = wrap,
                richText = false,
                normal = { textColor = color },
            };
            _styles[key] = s;
            return s;
        }

        // ------------------------------------------------------------ primitives

        public static void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void RoundRect(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            BoxStyle.Draw(r, false, false, false, false);
            GUI.color = old;
        }

        /// <summary>An inked panel: a thick ink border around a flat fill, very slightly skewed by the outline.</summary>
        public static void Panel(Rect r, Color fill, float border = 5f)
        {
            RoundRect(new Rect(r.x - border, r.y - border, r.width + border * 2f, r.height + border * 2f), Ink);
            RoundRect(r, fill);
        }

        public static void PaperPanel(Rect r, float border = 6f)
        {
            Panel(r, Paper, border);
            if (_paper == null) _paper = PaperTex();
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTextureWithTexCoords(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), _paper, new Rect(0, 0, r.width / 128f, r.height / 128f));
            GUI.color = old;
        }

        public static void Halftone(Rect r, Color c, float cell = 14f)
        {
            if (_dots == null) _dots = Dots();
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, _dots, new Rect(0, 0, r.width / cell, r.height / cell));
            GUI.color = old;
        }

        public static void Circle(Rect r, Color c)
        {
            if (_circle == null) _circle = Disc(128, 0f);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _circle);
            GUI.color = old;
        }

        public static void Ring(Rect r, Color c)
        {
            if (_ring == null) _ring = Disc(128, 0.86f);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _ring);
            GUI.color = old;
        }

        public static void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, a);
            Rect(new Rect(a.x, a.y - width * 0.5f, len, width), c);
            GUI.matrix = m;
        }

        public static void Text(Rect r, string text, GUIStyle style) => GUI.Label(r, text, style);

        /// <summary>Hand-lettered words with a thick ink outline (sound effects, titles).</summary>
        public static void Lettering(Vector2 center, string text, int size, Color fill, float angle = 0f, float outline = 4f, Color? ink = null)
        {
            var m = GUI.matrix;
            if (angle != 0f) GUIUtility.RotateAroundPivot(angle, center);
            var r = new Rect(center.x - 800f, center.y - size, 1600f, size * 2f);
            var o = Style(true, size, ink ?? Ink, TextAnchor.MiddleCenter);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * outline, r.y + Mathf.Sin(a) * outline, r.width, r.height), text, o);
            }
            GUI.Label(new Rect(r.x + outline * 0.6f, r.y + outline * 1.4f, r.width, r.height), text, o);
            GUI.Label(r, text, Style(true, size, fill, TextAnchor.MiddleCenter));
            GUI.matrix = m;
        }

        /// <summary>A yellow narration box, like the top of a comic panel.</summary>
        public static void CaptionBox(Rect r, string text, int size = 30)
        {
            Panel(r, Caption, 4f);
            GUI.Label(new Rect(r.x + 18, r.y + 6, r.width - 36, r.height - 12), text, Style(false, size, Ink, TextAnchor.MiddleCenter, true));
        }

        /// <summary>Speech balloon with a tail pointing toward <paramref name="tail"/>.</summary>
        public static void Balloon(Rect r, string text, Vector2 tail, int size = 28, Color? fill = null, bool shout = false)
        {
            Color f = fill ?? Color.white;
            if (_tri == null) _tri = Triangle(32);
            // Tail first (ink, then fill) so the balloon covers its root.
            Vector2 root = new Vector2(Mathf.Clamp(tail.x, r.x + 30, r.xMax - 30), tail.y > r.center.y ? r.yMax - 4 : r.y + 4);
            DrawTail(root, tail, 30f, Ink);
            DrawTail(root + (tail - root).normalized * 3f, tail - (tail - root).normalized * 7f, 20f, f);
            float b = shout ? 7f : 5f;
            RoundRect(new Rect(r.x - b, r.y - b, r.width + b * 2, r.height + b * 2), Ink);
            RoundRect(r, f);
            GUI.Label(new Rect(r.x + 18, r.y + 8, r.width - 36, r.height - 16), text, Style(shout, shout ? size + 6 : size, Ink, TextAnchor.MiddleCenter, true));
        }

        private static void DrawTail(Vector2 from, Vector2 to, float width, Color c)
        {
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 2f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, from);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(from.x - width * 0.5f, from.y, width, len), _tri);
            GUI.color = old;
            GUI.matrix = m;
        }

        public static float BalloonHeight(string text, float width, int size)
        {
            var s = Style(false, size, Ink, TextAnchor.MiddleCenter, true);
            return s.CalcHeight(new GUIContent(text), width - 36f) + 22f;
        }

        public static void Bar(Rect r, float value, Color fill, Color back)
        {
            Rect(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ink);
            Rect(r, back);
            Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), fill);
        }

        /// <summary>A round gauge with an ink needle sweeping from 225 to -45 degrees.</summary>
        public static void Dial(Rect r, float value01, string label, string[] ticks, Color face, Color needle)
        {
            Circle(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), Ink);
            Circle(r, face);
            Vector2 c = r.center;
            float rad = r.width * 0.5f;
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.Lerp(225f, -45f, i / 10f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                Line(c + dir * rad * (i % 5 == 0 ? 0.74f : 0.82f), c + dir * rad * 0.92f, i % 5 == 0 ? 5f : 3f, Ink);
            }
            if (ticks != null)
                for (int i = 0; i < ticks.Length; i++)
                {
                    float a = Mathf.Lerp(225f, -45f, ticks.Length == 1 ? 0f : i / (float)(ticks.Length - 1)) * Mathf.Deg2Rad;
                    Vector2 p = c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * rad * 0.58f;
                    GUI.Label(new Rect(p.x - 30, p.y - 14, 60, 28), ticks[i], Style(true, Mathf.RoundToInt(r.width * 0.1f), Ink, TextAnchor.MiddleCenter));
                }
            if (!string.IsNullOrEmpty(label))
                GUI.Label(new Rect(c.x - 80, c.y + rad * 0.28f, 160, 40), label, Style(true, Mathf.RoundToInt(r.width * 0.11f), Ink, TextAnchor.MiddleCenter));
            float na = Mathf.Lerp(225f, -45f, Mathf.Clamp01(value01)) * Mathf.Deg2Rad;
            Vector2 tip = c + new Vector2(Mathf.Cos(na), -Mathf.Sin(na)) * rad * 0.84f;
            Line(c, tip, 7f, Ink);
            Line(c, tip, 3.5f, needle);
            Circle(new Rect(c.x - 12, c.y - 12, 24, 24), Ink);
        }

        public static bool Button(Rect r, string text, bool selected, int size = 34)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Panel(r, selected || hover ? Caption : Paper, selected ? 6f : 4f);
            GUI.Label(r, text, Style(true, size, Ink, TextAnchor.MiddleCenter));
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>Converts a world point to this virtual GUI space; false if behind the camera.</summary>
        public static bool WorldToGui(Camera cam, Vector3 world, out Vector2 gui)
        {
            gui = default;
            if (cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0.5f) return false;
            gui = new Vector2(sp.x / Scale, (Screen.height - sp.y) / Scale);
            return true;
        }
    }
}
