using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Draws a level's scenery (<see cref="SceneryPlan"/>: farmsteads, hedgerows, woodlots, pole lines, bales, a wind
    /// farm and pumpjacks; nine thousand pieces in Illinois) without a GameObject apiece: each model's mesh parts are
    /// taken from its prefab once and drawn instanced with ComicToon, the instances bucketed in 384 m cells so whole
    /// cells drop out of view and out of reach. After drive-2099's PropField (instanced, a draw distance per kind).
    /// Each kind has its own reach, shortened on the lower tiers; only cells near the camera cast shadows. The moving
    /// parts move: the turbines' and windmills' rotors turn, each at its own phase, the pumpjacks' beams nod; at night
    /// the wind farm's red lights blink together, as real ones do.
    /// </summary>
    public sealed class SceneryView
    {
        private const float CellSize = 384f;
        private const int Batch = 1023;

        private sealed class Part
        {
            public Mesh Mesh;
            public int Submesh;
            public Matrix4x4 Local;        // the part in the model's own space
            public bool Moving;            // the model's Rotor
            public MaterialPropertyBlock Block;
            public Material Material;      // ComicToon, or ComicFoliage for its leaves
            public int Lod;                // 0 the whole model, 1 its ".LOD1" parts, 2 its ".LOD2" parts
        }

        private sealed class Kind
        {
            public string Name;
            public readonly List<Part> Parts = new List<Part>();
            public float Reach;            // metres on the High tier
            public bool Casts;             // casts shadows near the camera
            public int Motion;             // 0 none, 1 spins about its hub (z), 2 nods about its bearing (x)
            public float Rate;             // degrees a second (spin) or nods a second
            public bool Beacon;            // its glow blinks at night
            public bool Lods;              // has far versions (the trees, r66_trees.py)
            public float LodNear, LodMid;  // metres: the whole model nearer than LodNear, ".LOD1" to LodMid, ".LOD2" beyond
        }

        private sealed class Bucket
        {
            public Kind Kind;
            public Matrix4x4[] Instances;          // where each piece stands
            public float[] Phase;
            public Matrix4x4[][] PartMatrices;     // per still part: instance x part, in batches' worth
            public Matrix4x4[] Scratch;            // moving parts, rebuilt each frame
            public Matrix4x4[][] LodScratch;       // per part: the instances at its level of detail this frame
        }

        private sealed class Cell
        {
            public Bounds Bounds;
            public Vector3 Center;
            public readonly List<Bucket> Buckets = new List<Bucket>();
        }

        private readonly Dictionary<string, Kind> _kinds = new Dictionary<string, Kind>();
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly Material _mat;
        private readonly bool _night;
        private float _reachScale = 1f;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionBoost");

        public int PieceCount { get; private set; }

        // DIAG (diag-grass-capture only): what each kind drew on the frame LookCapture saved.
        public static bool DiagFrame;
        private static readonly SortedDictionary<string, int[]> _diag = new SortedDictionary<string, int[]>();
        public static string DiagReport()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in _diag) sb.Append(kv.Key).Append(": ").Append(kv.Value[0]).Append(" (").Append(kv.Value[1]).Append(" near), ");
            _diag.Clear();
            DiagFrame = false;
            return sb.ToString();
        }

        public SceneryView(SceneryPlan plan, System.Func<float, float, float> ground, bool night)
        {
            _mat = ComicMaterials.Toon;
            _night = night;
            var byCell = new Dictionary<long, Dictionary<Kind, (List<Matrix4x4> m, List<float> p)>>();
            var bounds = new Dictionary<long, Bounds>();
            foreach (var piece in plan.Pieces)
            {
                var kind = KindOf(piece.Model);
                if (kind == null) continue;
                float y = ground(piece.X, piece.Z);
                var m = Matrix4x4.TRS(new Vector3(piece.X, y, piece.Z), Quaternion.Euler(0f, piece.Yaw, 0f), Vector3.one * piece.Scale);
                int cx = Mathf.FloorToInt(piece.X / CellSize), cz = Mathf.FloorToInt(piece.Z / CellSize);
                long key = ((long)cx << 32) ^ (uint)cz;
                if (!byCell.TryGetValue(key, out var kinds)) byCell[key] = kinds = new Dictionary<Kind, (List<Matrix4x4>, List<float>)>();
                if (!kinds.TryGetValue(kind, out var lists)) kinds[kind] = lists = (new List<Matrix4x4>(), new List<float>());
                lists.m.Add(m);
                lists.p.Add(piece.Phase);
                bool turbine = piece.Model == "wind_turbine";
                float tall = turbine ? 130f : 30f, wide = turbine ? 100f : 40f;
                var b = new Bounds(new Vector3(piece.X, y + tall * 0.5f, piece.Z), new Vector3(wide, tall + 10f, wide) * piece.Scale);
                if (bounds.TryGetValue(key, out var have)) { have.Encapsulate(b); bounds[key] = have; } else bounds[key] = b;
                PieceCount++;
            }
            var perKind = new SortedDictionary<string, int>();
            foreach (var piece in plan.Pieces) perKind[piece.Model] = (perKind.TryGetValue(piece.Model, out int c) ? c : 0) + 1;
            var sbk = new System.Text.StringBuilder();
            foreach (var kv in perKind)
                sbk.Append(kv.Key).Append('=').Append(kv.Value).Append(_kinds.TryGetValue(kv.Key, out var kk) && kk == null ? " (NULL PREFAB)" : "").Append(", ");
            Debug.Log("[SceneryDiag] plan pieces per kind: " + sbk);
            foreach (var kv in _kinds)
            {
                if (kv.Value == null) { Debug.Log("[SceneryDiag] kind " + kv.Key + ": prefab null"); continue; }
                var k = kv.Value;
                var sbp = new System.Text.StringBuilder();
                foreach (var p in k.Parts)
                    sbp.Append($"[{p.Mesh.name} sm{p.Submesh} v{p.Mesh.vertexCount} lod{p.Lod} mat={(p.Material != null ? p.Material.name + "/" + p.Material.shader.name + " supported=" + p.Material.shader.isSupported + " inst=" + p.Material.enableInstancing : "null->Toon")} boundsY={p.Mesh.bounds.size.y:F2}] ");
                Debug.Log($"[SceneryDiag] kind {k.Name}: reach {k.Reach} lods={k.Lods} near={k.LodNear:F0} mid={k.LodMid:F0} parts {k.Parts.Count}: {sbp}");
            }
            foreach (var kv in byCell)
            {
                var cell = new Cell { Bounds = bounds[kv.Key], Center = bounds[kv.Key].center };
                foreach (var kk in kv.Value)
                {
                    var kind = kk.Key;
                    var inst = kk.Value.m.ToArray();
                    var bucket = new Bucket { Kind = kind, Instances = inst, Phase = kk.Value.p.ToArray(), PartMatrices = new Matrix4x4[kind.Parts.Count][] };
                    for (int pi = 0; pi < kind.Parts.Count; pi++)
                    {
                        var part = kind.Parts[pi];
                        if (part.Moving) continue;
                        var arr = new Matrix4x4[inst.Length];
                        for (int i = 0; i < inst.Length; i++) arr[i] = inst[i] * part.Local;
                        bucket.PartMatrices[pi] = arr;
                    }
                    if (kind.Motion != 0) bucket.Scratch = new Matrix4x4[inst.Length];
                    if (kind.Lods) bucket.LodScratch = new Matrix4x4[kind.Parts.Count][];
                    cell.Buckets.Add(bucket);
                }
                _cells.Add(cell);
            }
        }

        /// <summary>The tier's reach: the far kinds come in nearer on the lower tiers.</summary>
        public void SetTier(int tier) => _reachScale = tier <= GraphicsTier.Low ? 0.55f : (tier == GraphicsTier.Medium ? 0.8f : 1f);

        private Kind KindOf(string model)
        {
            if (_kinds.TryGetValue(model, out var k)) return k;
            string kit = ModelLibrary.KitOf(model);
            var prefab = ModelLibrary.Prefab(kit, model);
            if (prefab == null) { _kinds[model] = null; return null; }
            k = new Kind { Name = model, Reach = ReachOf(model), Casts = CastsShadow(model) };
            switch (model)
            {
                case "wind_turbine": k.Motion = 1; k.Rate = 50f; k.Beacon = true; break;
                case "windmill": k.Motion = 1; k.Rate = 70f; break;
                case "pumpjack": k.Motion = 2; k.Rate = 0.22f; break;
            }
            var maps = ModelLibrary.MapsOf(kit, model);
            var root = prefab.transform;
            // As ModelLibrary.Spawn turns a model built facing backwards (its Front marker behind it).
            var front = ModelLibrary.Find(root, "Front");
            var turn = front != null && front.localPosition.z < -0.05f && Mathf.Abs(front.localPosition.z) > Mathf.Abs(front.localPosition.x)
                ? Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) : Matrix4x4.identity;
            float top = 0f;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                string n = mf.transform.name;
                if (n.EndsWith(".Damaged") || n.EndsWith(".Cracked")) continue;
                int lod = n.EndsWith(".LOD1") ? 1 : (n.EndsWith(".LOD2") ? 2 : 0);
                if (lod > 0) k.Lods = true;
                else top = Mathf.Max(top, (turn * root.worldToLocalMatrix * mf.transform.localToWorldMatrix).MultiplyPoint3x4(mf.sharedMesh.bounds.max).y);
                var block = new MaterialPropertyBlock();
                block.SetColor(ComicMaterials.PaintId, Color.white);
                block.SetColor(ComicMaterials.SkinId, Color.white);
                block.SetColor(ComicMaterials.ClothId, Color.white);
                block.SetFloat(EmissionId, _night ? 1.6f : 1f);
                block.SetFloat(ComicMaterials.OutlineWidthId, 1f);
                block.SetColor(ComicMaterials.TextureTintId, Color.white);
                maps?.BindTo(block);
                var local = turn * root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                bool moving = n == "Rotor" || (mf.transform.parent != null && mf.transform.parent.name == "Rotor");
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                    k.Parts.Add(new Part { Mesh = mf.sharedMesh, Submesh = sm, Local = local, Moving = moving, Block = block, Material = ComicMaterials.For(n), Lod = lod });
            }
            if (k.Lods)
            {
                // By the model's height: the whole tree nearer than 10 heights (140 m for a cottonwood), its limbs and
                // larger clusters to 35, its picture beyond.
                float h = Mathf.Max(1f, top);
                k.LodNear = h * 10f;
                k.LodMid = h * 35f;
            }
            _kinds[model] = k;
            return k;
        }

        private static float ReachOf(string model)
        {
            switch (model)
            {
                case "bush": case "hay_bale": return 520f;
                case "verge_grass": case "prairie_grass": return 380f;
                case "grass_tuft": case "grass_tuft_prairie": return 70f;     // the verge's short grass: only near the car matters
                case "street_light": return 700f;
                case "telephone_pole": return 950f;
                case "tree_cottonwood": case "tree_dead": case "tree_cedar": return 1300f;
                case "rock_granite": return 600f;     // a fieldstone, waist high
                case "yard_light": case "pumpjack": return 1200f;
                case "wind_turbine": return 2700f;
                default: return 2200f;       // the farm buildings, bins, silos and windmills
            }
        }

        private static bool CastsShadow(string model) => model != "bush" && model != "hay_bale" && model != "telephone_pole" && model != "verge_grass" &&
                                                         model != "prairie_grass" && !Verges.IsShort(model);

        /// <summary>Draws what's in reach of the camera this frame.</summary>
        public void Render(Vector3 cam, float time)
        {
            if (_mat == null) return;
            bool blinkOn = Mathf.Repeat(time, 1.6f) < 0.55f;
            foreach (var cell in _cells)
            {
                float dist = Mathf.Sqrt(cell.Bounds.SqrDistance(cam));
                bool near = dist < 170f;
                foreach (var b in cell.Buckets)
                {
                    var k = b.Kind;
                    if (dist > k.Reach * _reachScale) continue;
                    var shadows = near && k.Casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    // A tree's version by its distance: one for the whole cell when all of it is past a threshold,
                    // else each tree's own.
                    float cellFar = dist + cell.Bounds.extents.magnitude * 2f;
                    int cellLod = !k.Lods ? -1 : (dist > k.LodMid ? 2 : (dist > k.LodNear && cellFar < k.LodMid ? 1 : -2));
                    for (int pi = 0; pi < k.Parts.Count; pi++)
                    {
                        var part = k.Parts[pi];
                        if (cellLod >= 0 && part.Lod != cellLod) continue;
                        var rp = new RenderParams(part.Material ?? _mat)
                        {
                            worldBounds = cell.Bounds,
                            receiveShadows = true,
                            shadowCastingMode = shadows,
                        };
                        if (k.Beacon && _night) part.Block.SetFloat(EmissionId, blinkOn ? 3f : 0.15f);
                        rp.matProps = part.Block;
                        Matrix4x4[] arr = b.PartMatrices[pi];
                        if (part.Moving)
                        {
                            arr = b.Scratch;
                            for (int i = 0; i < b.Instances.Length; i++)
                            {
                                float ph = b.Phase[i];
                                Quaternion q = k.Motion == 1
                                    ? Quaternion.Euler(0f, 0f, ph * 360f + time * k.Rate)
                                    : Quaternion.Euler(Mathf.Sin((ph + time * k.Rate) * Mathf.PI * 2f) * 16f, 0f, 0f);
                                arr[i] = b.Instances[i] * part.Local * Matrix4x4.Rotate(q);
                            }
                        }
                        int count = arr.Length;
                        if (cellLod == -2)
                        {
                            // Each tree's own version: those of this part's.
                            var dst = b.LodScratch[pi] ?? (b.LodScratch[pi] = new Matrix4x4[arr.Length]);
                            count = 0;
                            for (int i = 0; i < b.Instances.Length; i++)
                            {
                                var m = b.Instances[i];
                                float d = Vector3.Distance(cam, new Vector3(m.m03, m.m13, m.m23));
                                int lod = d < k.LodNear ? 0 : (d < k.LodMid ? 1 : 2);
                                if (lod == part.Lod) dst[count++] = arr[i];
                            }
                            arr = dst;
                        }
                        if (DiagFrame)
                        {
                            string key = k.Name + "/" + pi + "(lod" + part.Lod + ")";
                            if (!_diag.TryGetValue(key, out var st)) _diag[key] = st = new int[2];
                            st[0] += count;
                            for (int i = 0; i < count; i++) if (Vector3.Distance(cam, new Vector3(arr[i].m03, arr[i].m13, arr[i].m23)) < 40f) st[1]++;
                        }
                        for (int start = 0; start < count; start += Batch)
                            Graphics.RenderMeshInstanced(rp, part.Mesh, part.Submesh, arr, Mathf.Min(Batch, count - start), start);
                    }
                }
            }
        }
    }
}
