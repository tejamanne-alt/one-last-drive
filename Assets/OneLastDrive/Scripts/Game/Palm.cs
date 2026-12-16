using System.Collections.Generic;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Los Angeles' street palm, the Mexican fan palm, drawn by the game (page 9, frame 9's silhouettes against the sea
    /// sunset): a slender trunk 12 to 24 m tall, flared at its foot and leaning a little, ringed with old leaf scars; a
    /// shag skirt of dead fronds hanging under the head; and a head of pleated fan fronds on long stalks, the young ones
    /// standing up, the old ones drooping. Fronds are solid both sides, so no leaf cards: the owner's Meshy palm, its
    /// fronds decimated to slivers, drew as dark broken shards in the Unity tour of 14 Dec 2026. Coloured by its vertices
    /// for ComicToon; drawn instanced with the scenery, near as it is, far with fewer sides and fingers, and distant (past
    /// 45 heights, where a crown is a dozen pixels) as a four-sided trunk under two-fingered fans with no stalks: some 250
    /// triangles to the far one's 1,200. Page 9's city stood 3,400 palms in reach, all at 1,200 (checker, 15 Dec 2026:
    /// drawn 1,300 to 6,864). Its foot is sunk 0.3 m. tools/preview/drawn_models.py has the same shape for the cloud
    /// preview: keep the two in step.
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
                ["palm_fan"] = (19f, 0.7f, 26, 2.2f),
                ["palm_fan_tall"] = (24f, 1.4f, 22, 1.6f),
                ["palm_fan_short"] = (12f, 0.3f, 30, 3.2f),
            };

        private static readonly Dictionary<string, Mesh>[] _built = { new Dictionary<string, Mesh>(), new Dictionary<string, Mesh>(), new Dictionary<string, Mesh>() };

        // Each version (near, far, distant): the trunk's sides and rings, the skirt's sides and bands, a fan's fingers, stalks.
        private static readonly (int sides, int rings, int skirtSides, int skirtBands, int fingers, bool stalks)[] Detail =
            { (10, 40, 24, 4, 20, true), (6, 8, 8, 4, 8, true), (4, 3, 6, 1, 2, false) };

        public static bool Is(string model) => Kinds.ContainsKey(model);
        public static float Height(string model) => Kinds[model].height;
        public static Mesh Mesh(string model) => Version(model, 0);
        public static Mesh FarMesh(string model) => Version(model, 1);
        public static Mesh DistantMesh(string model) => Version(model, 2);

        private static Mesh Version(string model, int lod) =>
            _built[lod].TryGetValue(model, out var m) ? m : (_built[lod][model] = Build(model, "OLD_" + model + (lod > 0 ? ".LOD" + lod : ""), lod));

        private static Mesh Build(string model, string name, int lod)
        {
            var (H, lean, fronds, skirt) = Kinds[model];
            var (sides, rings, sk, bands, fingers, stalks) = Detail[lod];
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            // The trunk: flared at the foot, then slender, bowing with its lean; a ring of leaf scars every 0.6 m.
            Vector3 Axis(float y) => new Vector3(lean * Mathf.Pow(y / H, 2f), y, 0f);
            float Radius(float y) => 0.2f + 0.28f * Mathf.Exp(-y / 0.7f);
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
            // The skirt: dead fronds hanging in a thatch round the trunk under the head, widest at the top where they
            // hang from it, in long folds, its hem ragged (a straight shag of 16 sides drew as a box: 14 Dec 2026).
            start = v.Count;
            for (int i = 0; i <= bands; i++)                                     // from the hem up, as the trunk's rings run
            {
                float f = 1f - i / (float)bands;
                for (int s = 0; s <= sk; s++)
                {
                    int j = s % sk;
                    float a = j / (float)sk * Mathf.PI * 2f;
                    float rag = i == 0 ? 0.7f * Hash(j, 3) : 0f;
                    float r = Mathf.Lerp(1.05f, 0.62f, f) * (j % 2 == 0 ? 1f : 0.86f) + 0.1f * Hash(j, i);
                    v.Add(top + new Vector3(Mathf.Cos(a) * r, -0.25f - f * skirt - rag, Mathf.Sin(a) * r));
                    c.Add(Color.Lerp(Skirt, SkirtDark, f * 0.6f + (j % 2 == 0 ? 0f : 0.25f) + 0.15f * Hash(j, i + 7)));
                }
            }
            Strip(t, start, bands, sk);
            // The head: a dense ball of fronds on stalks a metre long, from upright to drooping, each a split fan. (Fewer
            // fronds on 1.7 m stalks stood apart round the crown like a paper star: page 9's side run, 14 Dec 2026.)
            for (int k = 0; k < fronds; k++)
            {
                float az = k * 137.5f * Mathf.Deg2Rad;                        // round the crown, no two in line
                float age = (k + 0.5f) / fronds;                               // 0 the youngest, 1 the oldest
                float tilt = Mathf.Lerp(55f, -58f, age) * Mathf.Deg2Rad;      // above the level, or drooping below it
                var dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(tilt), Mathf.Sin(tilt), Mathf.Sin(az) * Mathf.Cos(tilt));
                var hand = top + dir * 1.1f;                                   // where the stalk ends and the fan opens
                if (stalks) Box(v, c, t, top, hand, 0.045f, Stalk);
                Fan(v, c, t, hand, dir, Color.Lerp(FrondYoung, Frond, age), fingers, k);
            }
            for (int i = 0; i < v.Count; i++) v[i] -= Vector3.up * 0.3f;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            ComicMaterials.SetMatte(mesh);    // bark and fronds, not paint: as the base the trunk was a pale lilac pole
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A fan frond opening from <paramref name="hand"/> over 220 degrees round the stalk's line, about 1.15 m: the
        /// blade joined to half its length, pleated (each crease up, the next down), and split beyond into narrow
        /// segments whose tips hang, the whole fan bowed down off its midrib; drawn both sides, each with its own normals.
        /// </summary>
        private static void Fan(List<Vector3> v, List<Color> c, List<int> t, Vector3 hand, Vector3 dir, Color col, int segs, int seed)
        {
            var side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side.Normalize();
            var face = Vector3.Cross(side, dir).normalized;                    // the fan's face, mostly up
            float len = 1.15f * (0.9f + 0.2f * Hash(seed, 5));
            Vector3 At(float deg, float r, float lift)
            {
                float a = deg * Mathf.Deg2Rad;
                return hand + (dir * Mathf.Cos(a) + side * Mathf.Sin(a)) * r + face * lift
                    - Vector3.up * (0.22f * r * r + 0.2f * r * Mathf.Abs(Mathf.Sin(a)));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                int start = v.Count;
                v.Add(hand);
                c.Add(col * 0.8f);
                for (int i = 0; i <= segs; i++)                                // the joined blade's rim, at its creases
                {
                    v.Add(At(Mathf.Lerp(-110f, 110f, i / (float)segs), len * 0.5f, i % 2 == 0 ? 0.05f : -0.05f));
                    c.Add(col * (i % 2 == 0 ? 1.06f : 0.86f));
                }
                for (int i = 0; i < segs; i++)                                 // each free segment's tip, hanging
                {
                    float r = len * (0.92f + 0.16f * Hash(i, seed));
                    v.Add(At(Mathf.Lerp(-110f, 110f, (i + 0.5f) / segs), r, 0f) - Vector3.up * 0.15f * r);
                    c.Add(col * 0.95f);
                }
                for (int i = 0; i < segs; i++)
                {
                    int a = start + 1 + i, b = a + 1, tip = start + 2 + segs + i;
                    if (pass == 0) { t.Add(start); t.Add(a); t.Add(b); t.Add(a); t.Add(tip); t.Add(b); }
                    else { t.Add(start); t.Add(b); t.Add(a); t.Add(a); t.Add(b); t.Add(tip); }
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
