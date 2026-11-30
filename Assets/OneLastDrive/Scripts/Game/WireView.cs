using System.Collections.Generic;
using OneLastDrive.Game.Rendering;
using UnityEngine;
using N = System.Numerics;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The pole lines' wires (Core's PowerLines) as meshes for ComicWire, one per 384 m cell so Unity culls them by
    /// cell. Each wire is a strip with two vertices at each point of its curve: the point itself, its direction along
    /// the wire (normal) and which side of the line it goes to (uv.x, -1 or 1). The shader opens the strip to the
    /// wire's width on screen, never thinner than a pixel, and fades a wire that would be thinner.
    /// </summary>
    public static class WireView
    {
        private const float CellSize = 384f;

        public static void Build(List<N.Vector3[]> wires, Transform parent)
        {
            if (wires.Count == 0) return;
            var cells = new Dictionary<long, (List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)>();
            foreach (var w in wires)
            {
                var mid = w[w.Length / 2];
                long key = ((long)Mathf.FloorToInt(mid.X / CellSize) << 32) ^ (uint)Mathf.FloorToInt(mid.Z / CellSize);
                if (!cells.TryGetValue(key, out var c)) cells[key] = c = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                int b = c.v.Count;
                for (int i = 0; i < w.Length; i++)
                {
                    var p = new Vector3(w[i].X, w[i].Y, w[i].Z);
                    var a = w[Mathf.Max(0, i - 1)];
                    var z = w[Mathf.Min(w.Length - 1, i + 1)];
                    var dir = new Vector3(z.X - a.X, z.Y - a.Y, z.Z - a.Z).normalized;
                    c.v.Add(p); c.n.Add(dir); c.uv.Add(new Vector2(-1f, 0f));
                    c.v.Add(p); c.n.Add(dir); c.uv.Add(new Vector2(1f, 0f));
                    if (i == 0) continue;
                    int k = b + 2 * i;
                    c.t.Add(k - 2); c.t.Add(k - 1); c.t.Add(k + 1);
                    c.t.Add(k - 2); c.t.Add(k + 1); c.t.Add(k);
                }
            }
            var mat = ComicMaterials.Wire();
            if (mat == null) return;
            var root = new GameObject("Wires").transform;
            root.SetParent(parent, false);
            foreach (var c in cells.Values)
            {
                var mesh = new Mesh { name = "OLD_Wires" };
                if (c.v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(c.v);
                mesh.SetNormals(c.n);
                mesh.SetUVs(0, c.uv);
                mesh.SetTriangles(c.t, 0);
                mesh.RecalculateBounds();
                // The strip is opened on screen, so the bounds grow a little to keep a wire from being culled early.
                var bnd = mesh.bounds;
                bnd.Expand(2f);
                mesh.bounds = bnd;
                var go = new GameObject("Wires");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }
}
