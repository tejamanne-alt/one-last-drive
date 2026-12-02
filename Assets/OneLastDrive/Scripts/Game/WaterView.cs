using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;
using N = System.Numerics;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The water of a level's rivers (Core/Land.cs RiverDef; page 2's Vermilion, page 3's Mississippi): a ribbon along
    /// each river's line at its level, smoothed through the line's points, 1.5 m wider than the water each side so it
    /// runs under the carved banks' edges, drawn with ComicWater. Built once with the land.
    /// </summary>
    public static class WaterView
    {
        public static void Build(LandDef land, Transform parent)
        {
            if (land == null || land.Rivers.Count == 0) return;
            foreach (var r in land.Rivers)
            {
                var mat = r.Sea ? ComicMaterials.Sea() : ComicMaterials.Water();
                if (r.Points.Count < 2) continue;
                var line = Smooth(r.Points, 6f);
                float half = r.Half + 1.5f;
                var verts = new List<Vector3>(line.Count * 2);
                var uvs = new List<Vector2>(line.Count * 2);
                var tris = new List<int>((line.Count - 1) * 6);
                float along = 0f;
                for (int i = 0; i < line.Count; i++)
                {
                    var p = line[i];
                    var d = (i + 1 < line.Count ? line[i + 1] : p) - (i > 0 ? line[i - 1] : p);
                    var side = new Vector2(d.y, -d.x).normalized * half;
                    if (i > 0) along += Vector2.Distance(line[i - 1], p);
                    verts.Add(new Vector3(p.x - side.x, r.Level, p.y - side.y));
                    verts.Add(new Vector3(p.x + side.x, r.Level, p.y + side.y));
                    uvs.Add(new Vector2(0f, along));
                    uvs.Add(new Vector2(1f, along));
                    if (i == 0) continue;
                    int a = (i - 1) * 2;
                    tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
                var mesh = new Mesh { name = "River" };
                mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = new GameObject("River");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        /// <summary>The line through the points, a point every <paramref name="step"/> metres (Catmull-Rom).</summary>
        private static List<Vector2> Smooth(List<N.Vector2> pts, float step)
        {
            var o = new List<Vector2>();
            Vector2 P(int i) { var q = pts[Mathf.Clamp(i, 0, pts.Count - 1)]; return new Vector2(q.X, q.Y); }
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t));
                }
            }
            o.Add(P(pts.Count - 1));
            return o;
        }
    }
}
