using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// A saguaro, drawn by the game until there's a model (docs/MODELS_NEEDED.md; page 8, frame 8's foreground): a ribbed
    /// green column 7 m tall with a rounded crown, and two arms that leave it level and bend up. Ribbed by the radius
    /// (twelve ribs, darker in their grooves), coloured by its vertices for ComicToon. The scenery draws it instanced
    /// (SceneryView), near as it is and far as a plain eight-sided one (its ribs are under a pixel there): page 8 has
    /// hundreds through the desert (LandDef.Saguaros). Its foot is sunk 0.2 m. tools/preview/drawn_models.py has the
    /// same shape for the cloud preview: keep the two in step.
    /// </summary>
    public static class Saguaro
    {
        private static Mesh _mesh, _far;
        // Olive, as frame 8's: the first green went teal under the desert's blue sky light (1 Dec 2026).
        private static readonly Color Green = new Color(0.44f, 0.47f, 0.25f), Groove = new Color(0.29f, 0.31f, 0.17f), Crown = new Color(0.58f, 0.56f, 0.34f);

        public static Mesh Mesh => _mesh != null ? _mesh : (_mesh = Build("OLD_Saguaro", 24, 12));
        public static Mesh FarMesh => _far != null ? _far : (_far = Build("OLD_Saguaro.LOD1", 8, 0));

        private static Mesh Build(string name, int sides, int ribs)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            // The trunk, and two arms: out level from the trunk, then up.
            Tube(v, c, t, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 3f, 0f), new Vector3(0f, 6.6f, 0f) }, 0.34f, 0.3f, sides, ribs);
            Tube(v, c, t, new[] { new Vector3(0.1f, 2.9f, 0f), new Vector3(0.75f, 3.0f, 0f), new Vector3(1.05f, 3.35f, 0f), new Vector3(1.12f, 4f, 0f), new Vector3(1.12f, 5.2f, 0f) }, 0.22f, 0.2f, sides, ribs);
            Tube(v, c, t, new[] { new Vector3(-0.1f, 3.8f, 0.05f), new Vector3(-0.62f, 3.9f, 0.18f), new Vector3(-0.86f, 4.25f, 0.24f), new Vector3(-0.9f, 4.9f, 0.25f), new Vector3(-0.9f, 5.8f, 0.25f) }, 0.2f, 0.18f, sides, ribs);
            for (int i = 0; i < v.Count; i++) v[i] -= Vector3.up * 0.2f;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A tube along a path, its radius going from r0 to r1, closed with a rounded cap at the end; ribbed
        /// (darker in the grooves) when it has ribs, else its average green.</summary>
        private static void Tube(List<Vector3> v, List<Color> c, List<int> t, Vector3[] path, float r0, float r1, int sides, int ribs)
        {
            // Rings at each path point, then three more rounding the cap.
            var rings = new List<(Vector3 at, Vector3 dir, float r, float crown)>();
            for (int i = 0; i < path.Length; i++)
            {
                var dir = (i + 1 < path.Length ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
                rings.Add((path[i], dir, Mathf.Lerp(r0, r1, i / (float)(path.Length - 1)), 0f));
            }
            var end = rings[rings.Count - 1];
            foreach (float a in new[] { 0.45f, 0.8f, 0.97f })
                rings.Add((end.at + end.dir * end.r * Mathf.Sin(a * Mathf.PI * 0.5f), end.dir, end.r * Mathf.Cos(a * Mathf.PI * 0.5f) + 0.01f, a));
            int start = v.Count;
            foreach (var ring in rings)
            {
                var side = Vector3.Cross(ring.dir, Mathf.Abs(ring.dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                var up = Vector3.Cross(side, ring.dir);
                for (int s = 0; s <= sides; s++)
                {
                    float ang = s / (float)sides * Mathf.PI * 2f;
                    float rib = ribs > 0 ? Mathf.Cos(ang * ribs) : 0f;      // +1 on a rib, -1 in a groove
                    float rad = ring.r * (1f + 0.07f * rib);
                    v.Add(ring.at + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * rad);
                    var col = Color.Lerp(Groove, Green, 0.5f + 0.5f * rib);
                    c.Add(Color.Lerp(col, Crown, ring.crown));
                }
            }
            for (int r = 0; r < rings.Count - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + r * (sides + 1) + s, b = a + sides + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
        }
    }
}
