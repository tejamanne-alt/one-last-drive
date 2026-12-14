using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// A saguaro, drawn by the game until there's a model (docs/MODELS_NEEDED.md; page 8, frame 8's foreground): a ribbed
    /// green column 4.6 to 8.4 m tall with a rounded crown, in five kinds: a young spear with no arms, one arm, two (frame
    /// 8's), an old one with four, and one with an arm drooping before it turns up; the arms leave the trunk at
    /// different heights, each its own way. Ribbed by the radius
    /// (twelve ribs, darker in their grooves), coloured by its vertices for ComicToon. The scenery draws it instanced
    /// (SceneryView), near as it is and far as a plain eight-sided one (its ribs are under a pixel there): page 8 has
    /// hundreds through the desert (LandDef.Saguaros). Its foot is sunk 0.2 m. tools/preview/drawn_models.py has the
    /// same shape for the cloud preview: keep the two in step.
    /// </summary>
    public static class Saguaro
    {
        // Olive, as frame 8's: the first green went teal under the desert's blue sky light (1 Dec 2026). The ribs' crests
        // a little paler, where the spines catch the light.
        private static readonly Color Green = new Color(0.44f, 0.47f, 0.25f), Groove = new Color(0.29f, 0.31f, 0.17f),
            Crown = new Color(0.58f, 0.56f, 0.34f), Spines = new Color(0.62f, 0.6f, 0.42f);

        // Each kind's trunk height and arms: (which way it leaves the trunk, degrees; how high; how far out; how far
        // up its tip stands over where it left; does it droop first). No two alike in a stand (owner, 14 Dec 2026:
        // "Don't miss the details of each asset"): until then every saguaro was the same two-armed one.
        private static readonly Dictionary<string, (float height, (float az, float at, float reach, float rise, bool droop)[] arms)> Kinds =
            new Dictionary<string, (float, (float, float, float, float, bool)[])>
            {
                ["saguaro"] = (6.6f, new[] { (0f, 2.9f, 1.12f, 2.3f, false), (165f, 3.8f, 0.95f, 2.0f, false) }),
                ["saguaro_young"] = (4.6f, new (float, float, float, float, bool)[0]),
                ["saguaro_one"] = (6.2f, new[] { (40f, 3.3f, 1.0f, 2.1f, false) }),
                ["saguaro_old"] = (8.4f, new[] { (10f, 3.4f, 1.2f, 2.9f, false), (130f, 4.1f, 1.0f, 2.2f, false),
                                                 (235f, 3.0f, 1.25f, 3.3f, false), (300f, 4.9f, 0.85f, 1.6f, false) }),
                ["saguaro_droop"] = (7.2f, new[] { (70f, 4.6f, 1.05f, 0.6f, true), (250f, 3.6f, 1.1f, 2.4f, false) }),
            };

        private static readonly Dictionary<string, Mesh> _near = new Dictionary<string, Mesh>(), _far = new Dictionary<string, Mesh>();

        /// <summary>Whether a scenery model is one of the saguaros this draws.</summary>
        public static bool Is(string model) => Kinds.ContainsKey(model);

        /// <summary>A kind's trunk height, metres.</summary>
        public static float Height(string model) => Kinds[model].height;

        public static Mesh Mesh(string model) => _near.TryGetValue(model, out var m) ? m : (_near[model] = Build(model, "OLD_" + model, 24, 12));
        public static Mesh FarMesh(string model) => _far.TryGetValue(model, out var m) ? m : (_far[model] = Build(model, "OLD_" + model + ".LOD1", 8, 0));

        private static Mesh Build(string model, string name, int sides, int ribs)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            var (height, arms) = Kinds[model];
            // The trunk, and its arms: out from the trunk, then up (or, drooping, down first and then up).
            Tube(v, c, t, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, height * 0.45f, 0f), new Vector3(0f, height, 0f) }, 0.34f, 0.3f, sides, ribs);
            foreach (var (az, at, reach, rise, droop) in arms)
            {
                var d = Quaternion.Euler(0f, -az, 0f) * Vector3.right;
                var up = Vector3.up;
                Vector3 P(float o, float y) => d * o + up * (at + y);
                var path = droop
                    ? new[] { P(0.1f, 0f), P(0.55f, -0.35f), P(0.9f, -0.75f), P(reach, -0.7f), P(reach * 1.04f, -0.2f), P(reach * 1.04f, rise) }
                    : new[] { P(0.1f, 0f), P(reach * 0.67f, 0.1f), P(reach * 0.94f, 0.45f), P(reach, 1.1f), P(reach, rise) };
                Tube(v, c, t, path, 0.22f, 0.19f, sides, ribs);
            }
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
                    if (ribs > 0) col = Color.Lerp(col, Spines, Mathf.Clamp01(rib - 0.7f) * 0.8f);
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
