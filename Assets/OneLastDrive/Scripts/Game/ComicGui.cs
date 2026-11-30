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

        private static Texture2D _white, _round, _circle, _ring, _thinRing, _tri, _paper, _dots;
        private static GUIStyle _box;
        private static readonly Dictionary<long, GUIStyle> _styles = new Dictionary<long, GUIStyle>();

        /// <summary>
        /// The picture being drawn into, in pixels, when it isn't the screen: a look capture's panel stills
        /// (LookCapture), drawn into a texture of the capture's size. Null: the screen.
        /// </summary>
        public static Vector2? Canvas;
        private static Vector2 Size => Canvas ?? new Vector2(Screen.width, Screen.height);

        public static float Scale => Size.y / 1080f;
        public static float Width => Size.x / Scale;
        public const float Height = 1080f;

        public static Texture2D White => _white != null ? _white : (_white = Solid(Color.white));

        public static void Begin()
        {
            // IMGUI's pixels are the screen's, stretched over whatever it draws into: so a canvas of another size is
            // drawn in its own pixels, scaled back to the screen's.
            var size = Size;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale * Screen.width / size.x, Scale * Screen.height / size.y, 1f));
        }

        /// <summary>Where a click or tap landed this frame (GUI space), until a button takes it.</summary>
        public static Vector2? Tap;

        /// <summary>The mouse in GUI space, for hover highlights; null on touch screens.</summary>
        public static Vector2? Pointer;

        public static Vector2 ScreenToGui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y) / Scale;

        /// <summary>
        /// True once if this frame's click or tap landed in r (GUI space), which then uses it up.
        /// The game's buttons go through this rather than GUI.Button: IMGUI gets no input events at
        /// runtime when Unity runs the Input System package alone, and one source means one press.
        /// </summary>
        public static bool Hit(Rect r)
        {
            if (Tap == null || !r.Contains(Tap.Value)) return false;
            Tap = null;
            return true;
        }

        /// <summary>
        /// The part of the screen clear of notches, the Dynamic Island and the home indicator, in
        /// this GUI space. The whole screen on desktops.
        /// </summary>
        public static Rect SafeRect
        {
            get
            {
                Rect sa = Screen.safeArea;
                float s = Scale;
                if (sa.width < 1f || sa.height < 1f || s <= 0f) return new Rect(0f, 0f, Width, Height);
                return new Rect(sa.x / s, (Screen.height - sa.yMax) / s, sa.width / s, sa.height / s);
            }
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

        // ------------------------------------------------------------ see-through touch controls

        // Touch controls are frosted glass over the road, so the game shows through them: a faint white wash, a thin
        // white ring at a little over half strength, and lettering a little stronger than the ring.
        /// <summary>The faint white wash inside a touch control.</summary>
        public static readonly Color ControlWash = new Color(1f, 1f, 1f, 0.13f);
        /// <summary>A touch control's thin outline.</summary>
        public static readonly Color ControlLine = new Color(1f, 0.98f, 0.94f, 0.62f);
        /// <summary>A touch control's lettering and chevrons.</summary>
        public static readonly Color ControlText = new Color(1f, 0.98f, 0.94f, 0.78f);
        /// <summary>A control that stands out at rest (BOOST, PHOTO): yellow, as see-through as the rest.</summary>
        public static readonly Color ControlAccent = new Color(1f, 0.83f, 0.24f, 0.70f);
        /// <summary>A held control lights yellow: its outline and lettering...</summary>
        public static readonly Color ControlHeld = new Color(1f, 0.83f, 0.24f, 0.95f);
        /// <summary>...and its wash, still see-through.</summary>
        public static readonly Color ControlHeldWash = new Color(1f, 0.83f, 0.24f, 0.26f);

        /// <summary>
        /// Lettering for the see-through controls: the fill over one soft shadow, with no ink outline (eight
        /// overlapping see-through outlines would build up into a dark smudge).
        /// </summary>
        public static void GhostLettering(Vector2 center, string text, int size, Color fill, float angle = 0f)
        {
            var m = GUI.matrix;
            if (angle != 0f) Rotate(angle, center);
            var r = new Rect(center.x - 800f, center.y - size, 1600f, size * 2f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 2.5f, r.width, r.height), text, Style(true, size, new Color(Ink.r, Ink.g, Ink.b, fill.a * 0.35f), TextAnchor.MiddleCenter));
            GUI.Label(r, text, Style(true, size, fill, TextAnchor.MiddleCenter));
            GUI.matrix = m;
        }

        /// <summary>A thin ring hugging the edge of r (about 3 percent of its radius).</summary>
        public static void ThinRing(Rect r, Color c)
        {
            if (_thinRing == null) _thinRing = Disc(256, 0.965f);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _thinRing);
            GUI.color = old;
        }

        /// <summary>A sharp-cornered outline of width w just inside r.</summary>
        public static void Outline(Rect r, Color c, float w)
        {
            Rect(new Rect(r.x, r.y, r.width, w), c);
            Rect(new Rect(r.x, r.yMax - w, r.width, w), c);
            Rect(new Rect(r.x, r.y + w, w, r.height - w * 2f), c);
            Rect(new Rect(r.xMax - w, r.y + w, w, r.height - w * 2f), c);
        }

        /// <summary>A heavy chevron (a "&lt;" or "&gt;") filling r: two slanted bars meeting at the point.</summary>
        public static void Chevron(Rect r, bool left, Color fill, float thickness, float shadow = 0.35f)
        {
            float tipX = left ? r.xMin : r.xMax, tailX = left ? r.xMax : r.xMin;
            var tip = new Vector2(tipX, r.center.y);
            var top = new Vector2(tailX, r.yMin);
            var bottom = new Vector2(tailX, r.yMax);
            // Each bar runs a little past the tip so the two meet in a clean point.
            Vector2 Past(Vector2 from, Vector2 to) => to + (to - from).normalized * thickness * 0.35f;
            Line(top, Past(top, tip), thickness, Ink * new Color(1f, 1f, 1f, shadow));
            Line(bottom, Past(bottom, tip), thickness, Ink * new Color(1f, 1f, 1f, shadow));
            Line(top + new Vector2(0f, -2f), Past(top, tip) + new Vector2(0f, -2f), thickness - 4f, fill);
            Line(bottom + new Vector2(0f, -2f), Past(bottom, tip) + new Vector2(0f, -2f), thickness - 4f, fill);
        }

        public static void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            Rotate(ang, a);
            Rect(new Rect(a.x, a.y - width * 0.5f, len, width), c);
            GUI.matrix = m;
        }

        /// <summary>
        /// Rotates what's drawn next by angle degrees (clockwise) about pivot, both in this GUI space.
        /// GUIUtility.RotateAroundPivot takes its pivot in unscaled screen pixels, so under the scaled
        /// GUI matrix it swings things away from where they belong (by hundreds of pixels for a
        /// 90-degree turn on a phone); this composes the rotation inside the scale instead.
        /// </summary>
        public static void Rotate(float angle, Vector2 pivot)
        {
            GUI.matrix = GUI.matrix
                * Matrix4x4.TRS(new Vector3(pivot.x, pivot.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one)
                * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
        }

        /// <summary>A chunky inked arrowhead filling r, pointing left or right.</summary>
        public static void Arrow(Rect r, bool left, Color fill)
        {
            if (_tri == null) _tri = Triangle(32);
            var m = GUI.matrix;
            // The triangle texture points down; a quarter turn points it left or right.
            Rotate(left ? 90f : -90f, r.center);
            var old = GUI.color;
            GUI.color = Ink;
            GUI.DrawTexture(new Rect(r.x - 9f, r.y - 4f, r.width + 18f, r.height + 14f), _tri);
            GUI.color = fill;
            GUI.DrawTexture(r, _tri);
            GUI.color = old;
            GUI.matrix = m;
        }

        public static void Text(Rect r, string text, GUIStyle style) => GUI.Label(r, text, style);

        /// <summary>Hand-lettered words with a thick ink outline (sound effects, titles).</summary>
        public static void Lettering(Vector2 center, string text, int size, Color fill, float angle = 0f, float outline = 4f, Color? ink = null)
        {
            var m = GUI.matrix;
            if (angle != 0f) Rotate(angle, center);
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
            Rotate(ang, from);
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

        // Segments a-g as bits 0-6, for 0-9.
        private static readonly int[] SegmentMasks = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        /// <summary>
        /// A seven-segment number, right-aligned in <paramref name="digits"/> cells across r and leaning
        /// forward like a car's LCD. Unlit segments stay faintly visible; leading zeros are left dark.
        /// </summary>
        public static void SevenSegment(Rect r, int value, int digits, Color lit, Color unlit, float thickness = 12f, float lean = 0.14f)
        {
            float gap = thickness * 1.1f;
            float w = (r.width - gap * (digits - 1)) / digits;
            float h = r.height;
            float t = thickness;
            value = Mathf.Max(0, value);
            for (int i = 0; i < digits; i++)
            {
                int place = digits - 1 - i;
                int pow = 1;
                for (int k = 0; k < place; k++) pow *= 10;
                bool shown = place == 0 || value >= pow;
                int mask = shown ? SegmentMasks[(value / pow) % 10] : 0;
                float x0 = r.x + i * (w + gap);
                Vector2 P(float x, float y) => new Vector2(x0 + x + (h - y) * lean, r.y + y);
                float e = t * 0.75f, m = t * 0.35f;
                Segment(P(e, t * 0.5f), P(w - e, t * 0.5f), t, (mask & 0x01) != 0, lit, unlit);              // a
                Segment(P(w - t * 0.5f, e), P(w - t * 0.5f, h * 0.5f - m), t, (mask & 0x02) != 0, lit, unlit); // b
                Segment(P(w - t * 0.5f, h * 0.5f + m), P(w - t * 0.5f, h - e), t, (mask & 0x04) != 0, lit, unlit); // c
                Segment(P(e, h - t * 0.5f), P(w - e, h - t * 0.5f), t, (mask & 0x08) != 0, lit, unlit);       // d
                Segment(P(t * 0.5f, h * 0.5f + m), P(t * 0.5f, h - e), t, (mask & 0x10) != 0, lit, unlit);     // e
                Segment(P(t * 0.5f, e), P(t * 0.5f, h * 0.5f - m), t, (mask & 0x20) != 0, lit, unlit);         // f
                Segment(P(e, h * 0.5f), P(w - e, h * 0.5f), t, (mask & 0x40) != 0, lit, unlit);               // g
            }
        }

        private static void Segment(Vector2 a, Vector2 b, float t, bool on, Color lit, Color unlit)
        {
            if (!on) { Line(a, b, t, unlit); return; }
            Line(a, b, t + 4f, Ink);
            Line(a, b, t, lit);
        }

        /// <summary>A row of LCD blocks, lit up to value01; the last block lights partly.</summary>
        public static void SegmentBar(Rect r, float value01, int count, Color lit, Color unlit, float gap = 4f)
        {
            float w = (r.width - gap * (count - 1)) / count;
            float v = Mathf.Clamp01(value01) * count;
            for (int i = 0; i < count; i++)
            {
                var cell = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                float f = Mathf.Clamp01(v - i);
                Rect(cell, unlit);
                if (f > 0.02f) Rect(cell, new Color(lit.r, lit.g, lit.b, lit.a * (f >= 1f ? 1f : 0.35f + 0.5f * f)));
            }
        }

        public static bool Button(Rect r, string text, bool selected, int size = 34)
        {
            bool hover = Pointer.HasValue && r.Contains(Pointer.Value);
            Panel(r, selected || hover ? Caption : Paper, selected ? 6f : 4f);
            GUI.Label(r, text, Style(true, size, Ink, TextAnchor.MiddleCenter));
            return Hit(r);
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
