using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The road's surface as ComicRoad paints it: asphalt and its two shoulders in 2 m steps, each corner carrying its
    /// place in the road's own metres (UV0: across from the centre line, along), what it is (UV1.x: 0 paved, 1 gravel
    /// or a dirt road, 2 plus its width a town's shoulder: asphalt to a concrete gutter at the curb, -1 a channel's
    /// concrete bed, lanes and shoulders alike) and the asphalt's
    /// half width (UV1.y; negative where there's no centre line), and the towns' streets (AddStreet). The game
    /// (WorldView) and the look preview (tools/preview) build the road from this, so they draw the same road.
    /// </summary>
    public sealed class RoadSurface
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> UV0 = new List<Vector2>(), UV1 = new List<Vector2>();
        /// <summary>Per corner: true takes the shoulder's colour, false the asphalt's.</summary>
        public readonly List<bool> Gravel = new List<bool>();
        public readonly List<int> T = new List<int>();

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, bool gravel, float kind, float halfWidth)
        {
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            UV0.Add(ua); UV0.Add(ub); UV0.Add(uc); UV0.Add(ud);
            for (int k = 0; k < 4; k++) { UV1.Add(new Vector2(kind, halfWidth)); Gravel.Add(gravel); }
            T.Add(i); T.Add(i + 2); T.Add(i + 1);
            T.Add(i); T.Add(i + 3); T.Add(i + 2);
        }

        /// <summary>Lays <paramref name="path"/> from s0 to s1. Detours sit a hand's breadth up, over the main road.
        /// <paramref name="land"/>, for the main road: where it runs between curbs (Landscape.KerbAt) its shoulders run
        /// to a gutter, not gravel (page 9's were gravel strips between the lanes and the sidewalks, Unity tour4,
        /// 14 Dec 2026); down a channel (Landscape.InChannel) it is the channel's concrete bed, no lines on it.</summary>
        public void Add(RoadPath path, float s0, float s1, bool isMain, Landscape land = null)
        {
            const float step = 2f;
            float hw = path.HalfWidth, sh = path.Shoulder;
            float lift = isMain ? 0f : 0.04f;
            bool gravelRoad = path.PaveSurface == Surface.Shoulder;
            bool paved = path.PaveSurface == Surface.Asphalt;
            // Negative: no centre line (detours, single-lane roads); the edge lines only on paved roads.
            float signedHalf = isMain && path.Lanes >= 2 ? hw : -hw;
            for (float s = s0; s < s1 - 0.01f; s += step)
            {
                float sb = System.Math.Min(s + step, s1);
                Vector3 W(float ss, float d, float up = 0f) => path.WorldAt(ss, d, lift + up);
                Vector2 U(float ss, float d) => new Vector2(d, ss);
                float mid = 0.5f * (s + sb);
                bool bed = isMain && land != null && land.InChannel(mid);
                Quad(W(s, -hw), W(s, hw), W(sb, hw), W(sb, -hw), U(s, -hw), U(s, hw), U(sb, hw), U(sb, -hw), gravelRoad, bed ? -1f : paved ? 0f : 1f, signedHalf);
                bool town = !bed && isMain && land != null && land.KerbAt(mid);
                float kind = bed ? -1f : town ? 2f + sh : 1f;
                Quad(W(s, -hw - sh, -0.04f), W(s, -hw), W(sb, -hw), W(sb, -hw - sh, -0.04f), U(s, -hw - sh), U(s, -hw), U(sb, -hw), U(sb, -hw - sh), !town && !bed, kind, signedHalf);
                Quad(W(s, hw), W(s, hw + sh, -0.04f), W(sb, hw + sh, -0.04f), W(sb, hw), U(s, hw), U(s, hw + sh), U(sb, hw + sh), U(sb, hw), !town && !bed, kind, signedHalf);
                // The main road's outer edges hang a curtain, painted as the shoulder running on. The ground beside the
                // road (RoadStrip) tucks under the edge a few centimetres low, and from a low camera beside the road the
                // sky under the road showed through between them: a bright orange line along the near edge at last light
                // (page 5's side-on camera at 1,500 m, preview, 16 Dec 2026). Elsewhere the land hides it. Not on a
                // bridge, whose deck runs on past the edge.
                if (!isMain || land == null || land.BridgeAt(mid) != null) continue;
                float e = hw + sh;
                Quad(W(s, -e, -Curtain), W(s, -e, -0.04f), W(sb, -e, -0.04f), W(sb, -e, -Curtain), U(s, -e - Curtain), U(s, -e), U(sb, -e), U(sb, -e - Curtain), !town && !bed, kind, signedHalf);
                Quad(W(s, e, -0.04f), W(s, e, -Curtain), W(sb, e, -Curtain), W(sb, e, -0.04f), U(s, e), U(s, e + Curtain), U(sb, e + Curtain), U(sb, e), !town && !bed, kind, signedHalf);
            }
        }

        /// <summary>How far the main road's edge curtain hangs below the shoulder's edge, metres.</summary>
        public const float Curtain = 0.3f;

        /// <summary>The curb's top past a town street's edge, metres.</summary>
        public const float StreetCurb = 0.6f;

        /// <summary>
        /// A town's street (TownPlan.Streets) from a to b, half metres either side of its middle, laid on the land a
        /// hand's breadth up (height: the land's at x, z): blacktop to a concrete gutter pan at each curb and the curb's
        /// top past it, no lines, as a town's shoulder is painted (kind 2 plus its half width, about a centre of half
        /// width 0). Along runs from a's place on the land, so no two streets' patches start alike. (They were flat
        /// quads of one tone, and from the drone page 7's read as pale slabs beside the painted highway; 14 Dec 2026.)
        /// </summary>
        public void AddStreet(Vector2 a, Vector2 b, float half, Func<float, float, float> height)
        {
            var dir = b - a;
            float len = dir.Length();
            if (len < 0.5f) return;
            dir /= len;
            var right = new Vector2(dir.Y, -dir.X);
            float along0 = (a.X * 0.37f + a.Y * 0.61f) % 997f;
            int n = Math.Max(1, (int)Math.Ceiling(len / 8f));
            Vector3 P(float t, float d)
            {
                var q = a + dir * (len * t) + right * d;
                return new Vector3(q.X, height(q.X, q.Y) + 0.12f, q.Y);
            }
            Vector2 U(float t, float d) => new Vector2(d, along0 + len * t);
            float[] across = { -half - StreetCurb, -half, 0f, half, half + StreetCurb };
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                for (int k = 0; k + 1 < across.Length; k++)
                {
                    float d0 = across[k], d1 = across[k + 1];
                    Quad(P(t0, d0), P(t0, d1), P(t1, d1), P(t1, d0), U(t0, d0), U(t0, d1), U(t1, d1), U(t1, d0), false, 2f + half, 0f);
                }
            }
        }
    }
}
