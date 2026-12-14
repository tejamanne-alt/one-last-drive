using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The water of a level's rivers (Core/Land.cs RiverDef; page 2's Vermilion, page 3's Mississippi): each river's
    /// surface (RiverDef.Surface, which the look preview draws too) at its level, drawn with ComicWater. Built once
    /// with the land.
    /// </summary>
    public static class WaterView
    {
        public static void Build(LandDef land, Transform parent)
        {
            if (land == null || land.Rivers.Count == 0) return;
            foreach (var r in land.Rivers)
            {
                if (r.Points.Count < 2) continue;
                var surface = r.Surface();
                var verts = new List<Vector3>(surface.Count * 2);
                var uvs = new List<Vector3>(surface.Count * 2);     // across 0..1, along (m), the surface's half width (m)
                var tris = new List<int>((surface.Count - 1) * 6);
                for (int i = 0; i < surface.Count; i++)
                {
                    var (left, right, along) = surface[i];
                    verts.Add(new Vector3(left.X, r.Level, left.Y));
                    verts.Add(new Vector3(right.X, r.Level, right.Y));
                    uvs.Add(new Vector3(0f, along, r.Half + 1.5f));
                    uvs.Add(new Vector3(1f, along, r.Half + 1.5f));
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
                mr.sharedMaterial = r.Sea ? ComicMaterials.Sea() : ComicMaterials.Water();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }
}
