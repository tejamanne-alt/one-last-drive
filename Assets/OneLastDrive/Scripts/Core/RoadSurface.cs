using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The road's surface as ComicRoad paints it: asphalt and its two shoulders in 2 m steps, each corner carrying its
    /// place in the road's own metres (UV0: across from the centre line, along), what it is (UV1.x: 0 paved, 1 gravel
    /// or a dirt road, 2 plus its width a town's shoulder: asphalt to a concrete gutter at the curb, -1 a channel's
    /// concrete bed, lanes and shoulders alike) and the asphalt's
    /// half width (UV1.y; negative where there's no centre line). The game (WorldView) and the look preview
    /// (tools/preview) build the road from this, so they draw the same road.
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
            }
        }
    }
}
