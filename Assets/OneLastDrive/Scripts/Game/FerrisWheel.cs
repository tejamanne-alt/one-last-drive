using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The pier's Ferris wheel (page 9, frame 9), drawn by the game until there's a model (docs/MODELS_NEEDED.md): a
    /// white steel wheel 26 m across on two A-frames, its hub 16 m over the pier, sixteen cabins in red, yellow and
    /// blue hanging level as it turns, once a minute. It stands on its own deck of planks on piles, off the pier's side,
    /// down to the water. Placed with its face along the road, so a camera beside the road sees it whole.
    /// </summary>
    public sealed class FerrisWheel : MonoBehaviour
    {
        private const float Radius = 13f, Hub = 16f, Gauge = 1.8f;
        private const int Spokes = 16;
        private static readonly Color Steel = new Color(0.9f, 0.88f, 0.84f), Planks = new Color(0.55f, 0.42f, 0.3f), Piles = new Color(0.32f, 0.26f, 0.22f);
        private static readonly Color[] CabinColors = { new Color(0.8f, 0.2f, 0.16f), new Color(0.95f, 0.78f, 0.2f), new Color(0.2f, 0.42f, 0.78f) };

        private Transform _rotor;
        private readonly List<Transform> _cabins = new List<Transform>();

        /// <summary>A wheel standing at deck height <paramref name="at"/>, facing along the road's yaw (degrees).</summary>
        public static GameObject Spawn(Transform parent, Vector3 at, float roadYawDeg, float waterLevel)
        {
            var go = new GameObject("FerrisWheel");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, roadYawDeg + 90f, 0f));   // the wheel turns about its local z: across the road
            var w = go.AddComponent<FerrisWheel>();

            // Its frame and deck, fixed.
            var b = new Builder();
            foreach (float z in new[] { -Gauge - 1.2f, Gauge + 1.2f })
            {
                b.Beam(new Vector3(-7f, 0f, z * 1.6f), new Vector3(0f, Hub, z), 0.55f, Steel);
                b.Beam(new Vector3(7f, 0f, z * 1.6f), new Vector3(0f, Hub, z), 0.55f, Steel);
                b.Beam(new Vector3(-3.5f, Hub * 0.5f, z * 1.3f), new Vector3(3.5f, Hub * 0.5f, z * 1.3f), 0.3f, Steel);
            }
            b.Beam(new Vector3(0f, Hub, -Gauge - 1.4f), new Vector3(0f, Hub, Gauge + 1.4f), 0.7f, Steel);       // the axle
            b.Box(new Vector3(0f, -0.25f, 0f), new Vector3(30f, 0.5f, 14f), Planks);                             // its deck
            float down = at.y - waterLevel + 1.5f;
            for (float x = -13.5f; x <= 13.6f; x += 4.5f)
                foreach (float z in new[] { -6f, 0f, 6f })
                    b.Beam(new Vector3(x, -0.5f, z), new Vector3(x, -down, z), 0.45f, Piles);
            b.Attach(go, "Frame");

            // The wheel, turning: two rims, spokes and ties.
            var rotor = new GameObject("Wheel").transform;
            rotor.SetParent(go.transform, false);
            rotor.localPosition = new Vector3(0f, Hub, 0f);
            var r = new Builder();
            for (int i = 0; i < Spokes * 2; i++)
            {
                float a0 = i / (float)(Spokes * 2) * Mathf.PI * 2f, a1 = (i + 1) / (float)(Spokes * 2) * Mathf.PI * 2f;
                foreach (float z in new[] { -Gauge, Gauge })
                {
                    r.Beam(new Vector3(Mathf.Cos(a0) * Radius, Mathf.Sin(a0) * Radius, z), new Vector3(Mathf.Cos(a1) * Radius, Mathf.Sin(a1) * Radius, z), 0.4f, Steel);
                    r.Beam(new Vector3(Mathf.Cos(a0) * Radius * 0.55f, Mathf.Sin(a0) * Radius * 0.55f, z), new Vector3(Mathf.Cos(a1) * Radius * 0.55f, Mathf.Sin(a1) * Radius * 0.55f, z), 0.2f, Steel);
                }
            }
            for (int i = 0; i < Spokes; i++)
            {
                float a = i / (float)Spokes * Mathf.PI * 2f;
                var rim = new Vector3(Mathf.Cos(a) * Radius, Mathf.Sin(a) * Radius, 0f);
                foreach (float z in new[] { -Gauge, Gauge }) r.Beam(new Vector3(0f, 0f, z * 0.5f), rim + Vector3.forward * z, 0.16f, Steel);
                r.Beam(rim - Vector3.forward * Gauge, rim + Vector3.forward * Gauge, 0.25f, Steel);
                // A cabin hanging from the tie, kept level as the wheel turns.
                var cabin = new GameObject("Cabin").transform;
                cabin.SetParent(rotor, false);
                cabin.localPosition = rim;
                var c = new Builder();
                c.Beam(Vector3.zero, new Vector3(0f, -0.9f, 0f), 0.12f, Steel);
                c.Box(new Vector3(0f, -1.9f, 0f), new Vector3(1.6f, 1.5f, 1.5f), CabinColors[i % CabinColors.Length]);
                c.Box(new Vector3(0f, -1.05f, 0f), new Vector3(1.9f, 0.18f, 1.8f), Steel);      // its roof
                c.Attach(cabin.gameObject, "Cabin");
                w._cabins.Add(cabin);
            }
            r.Attach(rotor.gameObject, "Rim");
            w._rotor = rotor;
            return go;
        }

        private void Update()
        {
            _rotor.localRotation = Quaternion.Euler(0f, 0f, Time.time * 6f);
            foreach (var c in _cabins) c.rotation = transform.rotation;
        }

        /// <summary>Beams and boxes coloured by their vertices, for ComicToon.</summary>
        private sealed class Builder
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Color> _c = new List<Color>();
            private readonly List<int> _t = new List<int>();

            public void Beam(Vector3 a, Vector3 b, float w, Color col)
            {
                var f = (b - a).normalized;
                var up = Mathf.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up;
                var r = Vector3.Cross(up, f).normalized * (w * 0.5f);
                var u = Vector3.Cross(f, r).normalized * (w * 0.5f);
                Quad(a - r - u, a + r - u, b + r - u, b - r - u, col * 0.8f);
                Quad(a + r - u, a + r + u, b + r + u, b + r - u, col);
                Quad(a + r + u, a - r + u, b - r + u, b + r + u, col * 1.05f);
                Quad(a - r + u, a - r - u, b - r - u, b - r + u, col * 0.9f);
            }

            public void Box(Vector3 c, Vector3 size, Color col)
            {
                var h = size * 0.5f;
                Vector3 P(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), col * 1.05f);    // top
                Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), col * 0.7f);  // bottom
                Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), col * 0.95f);     // +z
                Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), col * 0.9f);  // -z
                Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), col);            // +x
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), col * 0.85f); // -x
            }

            /// <summary>A quad seen from both sides: the back has its own vertices, so its normals face out of it.</summary>
            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                Face(a, b, c, d, col);
                Face(d, c, b, a, col);
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                int i = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
                _c.Add(col); _c.Add(col); _c.Add(col); _c.Add(col);
                _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
                _t.Add(i); _t.Add(i + 2); _t.Add(i + 3);
            }

            public void Attach(GameObject go, string name)
            {
                var mesh = new Mesh { name = "OLD_FerrisWheel_" + name };
                mesh.indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(_v);
                mesh.SetColors(_c);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                Rendering.ComicMaterials.ApplyDefault(go.AddComponent<MeshRenderer>());
            }
        }
    }
}
