using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Los Angeles' street palm, the Mexican fan palm, drawn by the game (page 9, frame 9's silhouettes against the sea
    /// sunset): a slender trunk 12 to 24 m tall, flared at its foot and leaning a little, ringed with old leaf scars; a
    /// shag skirt of dead fronds hanging under the head; and a head of pleated fan fronds on long stalks, the young ones
    /// standing up, the old ones drooping. Fronds are solid both sides, so no leaf cards: the owner's Meshy palm, its
    /// fronds decimated to slivers, drew as dark broken shards in the Unity tour of 14 Dec 2026. Coloured by its vertices
    /// for ComicToon; drawn instanced with the scenery, near as it is and far with fewer sides and fingers. Its foot is
    /// sunk 0.3 m. tools/preview/drawn_models.py has the same shape for the cloud preview: keep the two in step.
    /// </summary>
    public static class Palm
    {
        private static readonly Color Bark = new Color(0.47f, 0.42f, 0.36f), Scar = new Color(0.36f, 0.32f, 0.28f),
            Skirt = new Color(0.56f, 0.45f, 0.31f), SkirtDark = new Color(0.4f, 0.31f, 0.21f),
            Frond = new Color(0.33f, 0.43f, 0.2f), FrondYoung = new Color(0.45f, 0.54f, 0.27f), Stalk = new Color(0.5f, 0.48f, 0.3f);

        // Each kind: trunk height, how far it leans (metres at the top), how many fronds, how long its skirt.
        private static readonly Dictionary<string, (float height, float lean, int fronds, float skirt)> Kinds =
            new Dictionary<string, (float, float, int, float)>
            {
                ["palm_fan"] = (19f, 0.7f, 18, 2.2f),
                ["palm_fan_tall"] = (24f, 1.4f, 15, 1.6f),
                ["palm_fan_short"] = (12f, 0.3f, 22, 3.2f),
            };

        private static readonly Dictionary<string, Mesh> _near = new Dictionary<string, Mesh>(), _far = new Dictionary<string, Mesh>();

        public static bool Is(string model) => Kinds.ContainsKey(model);
        public static float Height(string model) => Kinds[model].height;
        public static Mesh Mesh(string model) => _near.TryGetValue(model, out var m) ? m : (_near[model] = Build(model, "OLD_" + model, false));
        public static Mesh FarMesh(string model) => _far.TryGetValue(model, out var m) ? m : (_far[model] = Build(model, "OLD_" + model + ".LOD1", true));

        private static Mesh Build(string model, string name, bool far)
        {
            var (H, lean, fronds, skirt) = Kinds[model];
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            int sides = far ? 6 : 10;
            // The trunk: flared at the foot, then slender, bowing with its lean; a ring of leaf scars every 0.6 m.
            Vector3 Axis(float y) => new Vector3(lean * Mathf.Pow(y / H, 2f), y, 0f);
            float Radius(float y) => 0.2f + 0.28f * Mathf.Exp(-y / 0.7f);
            int rings = far ? 8 : 40;
            int start = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float y = H * i / rings;
                var col = Color.Lerp(Bark, Scar, i % 2 == 0 ? 0f : 0.7f);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    v.Add(Axis(y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Radius(y));
                    c.Add(col);
                }
            }
            Strip(t, start, rings, sides);
            var top = Axis(H);
            // The skirt: dead fronds hanging in a shag round the trunk under the head, its hem ragged.
            int sk = far ? 7 : 16;
            start = v.Count;
            for (int i = 0; i <= 3; i++)                                         // from the hem up, as the trunk's rings run
            {
                float f = 1f - i / 3f;
                for (int s = 0; s <= sk; s++)
                {
                    float a = s / (float)sk * Mathf.PI * 2f;
                    float rag = i == 0 ? 0.55f * Hash(s % sk, 3) : 0f;
                    float r = Mathf.Lerp(0.7f, 0.85f, f) + 0.12f * Hash(s % sk, i);     // hanging straight, flaring a little
                    v.Add(top + new Vector3(Mathf.Cos(a) * r, -0.35f - f * skirt - rag, Mathf.Sin(a) * r));
                    c.Add(Color.Lerp(Skirt, SkirtDark, f * 0.8f + 0.2f * Hash(s % sk, i + 7)));
                }
            }
            Strip(t, start, 3, sk);
            // The head: fronds on long stalks round the crown, from upright to drooping, each a pleated fan.
            for (int k = 0; k < fronds; k++)
            {
                float az = k * 137.5f * Mathf.Deg2Rad;                        // round the crown, no two in line
                float age = (k + 0.5f) / fronds;                               // 0 the youngest, 1 the oldest
                float tilt = Mathf.Lerp(48f, -52f, age) * Mathf.Deg2Rad;      // above the level, or drooping below it
                var dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(tilt), Mathf.Sin(tilt), Mathf.Sin(az) * Mathf.Cos(tilt));
                var hand = top + dir * 1.7f;                                   // where the stalk ends and the fan opens
                Box(v, c, t, top, hand, 0.045f, Stalk);
                Fan(v, c, t, hand, dir, Color.Lerp(FrondYoung, Frond, age), far ? 7 : 17, k);
            }
            for (int i = 0; i < v.Count; i++) v[i] -= Vector3.up * 0.3f;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A fan frond opening from <paramref name="hand"/>: fingers radiating over 200 degrees round the stalk's line,
        /// 1.35 m long, folded like a paper fan (each finger's crease out, the next in), their tips sagging; drawn both
        /// sides, each with its own normals.
        /// </summary>
        private static void Fan(List<Vector3> v, List<Color> c, List<int> t, Vector3 hand, Vector3 dir, Color col, int fingers, int seed)
        {
            var side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side.Normalize();
            var face = Vector3.Cross(side, dir).normalized;                    // the fan's face, mostly up
            for (int pass = 0; pass < 2; pass++)
            {
                int start = v.Count;
                v.Add(hand);
                c.Add(col * 0.85f);
                for (int i = 0; i <= fingers; i++)
                {
                    float a = Mathf.Lerp(-100f, 100f, i / (float)fingers) * Mathf.Deg2Rad;
                    float len = (i % 2 == 0 ? 1.35f : 1.0f) * (0.9f + 0.2f * Hash(i, seed));      // fingers, and the splits between
                    var ray = (dir * Mathf.Cos(a) + side * Mathf.Sin(a)) * len;
                    float fold = (i % 2 == 0 ? 0.07f : -0.07f);
                    var p = hand + ray + face * fold - Vector3.up * 0.35f * len * len * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(a)));
                    v.Add(p);
                    c.Add(col * (i % 2 == 0 ? 1.08f : 0.82f));
                }
                for (int i = 0; i < fingers; i++)
                {
                    if (pass == 0) { t.Add(start); t.Add(start + 1 + i); t.Add(start + 2 + i); }
                    else { t.Add(start); t.Add(start + 2 + i); t.Add(start + 1 + i); }
                }
            }
        }

        /// <summary>A thin square stalk from a to b.</summary>
        private static void Box(List<Vector3> v, List<Color> c, List<int> t, Vector3 a, Vector3 b, float r, Color col)
        {
            var d = (b - a).normalized;
            var s = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up).normalized * r;
            var u = Vector3.Cross(s.normalized, d) * r;
            int start = v.Count;
            foreach (var p in new[] { a, b })
                foreach (var o in new[] { s + u, -s + u, -s - u, s - u, s + u })
                {
                    v.Add(p + o);
                    c.Add(col);
                }
            Strip(t, start, 1, 4);
        }

        /// <summary>Quads between rings of (sides + 1) vertices each.</summary>
        private static void Strip(List<int> t, int start, int rings, int sides)
        {
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + r * (sides + 1) + s, b = a + sides + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
        }

        private static float Hash(int a, int b)
        {
            float x = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
