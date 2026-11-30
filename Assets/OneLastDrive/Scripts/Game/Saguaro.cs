using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// A saguaro, drawn by the game until there's a model (docs/MODELS_NEEDED.md; page 8, frame 8's foreground): a ribbed
    /// green column 7 m tall with a rounded crown, and two arms that leave it level and bend up. Ribbed by the radius
    /// (twelve ribs, darker in their grooves), coloured by its vertices for ComicToon.
    /// </summary>
    public static class Saguaro
    {
        private static Mesh _mesh;
        private const int Sides = 24, Ribs = 12;
        private static readonly Color Green = new Color(0.37f, 0.48f, 0.27f), Groove = new Color(0.25f, 0.34f, 0.2f), Crown = new Color(0.55f, 0.58f, 0.36f);

        public static GameObject Spawn(Transform parent, Vector3 at, float yawDeg, float scale)
        {
            var go = new GameObject("Saguaro");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at - Vector3.up * 0.2f, Quaternion.Euler(0f, yawDeg, 0f));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = Mesh;
            var r = go.AddComponent<MeshRenderer>();
            Rendering.ComicMaterials.ApplyDefault(r);
            return go;
        }

        public static Mesh Mesh
        {
            get
            {
                if (_mesh != null) return _mesh;
                var v = new List<Vector3>();
                var c = new List<Color>();
                var t = new List<int>();
                // The trunk, and two arms: out level from the trunk, then up.
                Tube(v, c, t, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 3f, 0f), new Vector3(0f, 6.6f, 0f) }, 0.34f, 0.3f);
                Tube(v, c, t, new[] { new Vector3(0.1f, 2.9f, 0f), new Vector3(0.75f, 3.0f, 0f), new Vector3(1.05f, 3.35f, 0f), new Vector3(1.12f, 4f, 0f), new Vector3(1.12f, 5.2f, 0f) }, 0.22f, 0.2f);
                Tube(v, c, t, new[] { new Vector3(-0.1f, 3.8f, 0.05f), new Vector3(-0.62f, 3.9f, 0.18f), new Vector3(-0.86f, 4.25f, 0.24f), new Vector3(-0.9f, 4.9f, 0.25f), new Vector3(-0.9f, 5.8f, 0.25f) }, 0.2f, 0.18f);
                _mesh = new Mesh { name = "OLD_Saguaro" };
                _mesh.SetVertices(v);
                _mesh.SetColors(c);
                _mesh.SetTriangles(t, 0);
                _mesh.RecalculateNormals();
                _mesh.RecalculateBounds();
                return _mesh;
            }
        }

        /// <summary>A ribbed tube along a path, its radius going from r0 to r1, closed with a rounded cap at the end.</summary>
        private static void Tube(List<Vector3> v, List<Color> c, List<int> t, Vector3[] path, float r0, float r1)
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
                for (int s = 0; s <= Sides; s++)
                {
                    float ang = s / (float)Sides * Mathf.PI * 2f;
                    float rib = Mathf.Cos(ang * Ribs);                       // +1 on a rib, -1 in a groove
                    float rad = ring.r * (1f + 0.07f * rib);
                    v.Add(ring.at + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * rad);
                    var col = Color.Lerp(Groove, Green, 0.5f + 0.5f * rib);
                    c.Add(Color.Lerp(col, Crown, ring.crown));
                }
            }
            for (int r = 0; r < rings.Count - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = start + r * (Sides + 1) + s, b = a + Sides + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
        }
    }
}
