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
        }

        private sealed class Bucket
        {
            public Kind Kind;
            public Matrix4x4[] Instances;          // where each piece stands
            public float[] Phase;
            public Matrix4x4[][] PartMatrices;     // per still part: instance x part, in batches' worth
            public Matrix4x4[] Scratch;            // moving parts, rebuilt each frame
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

        public SceneryView(SceneryPlan plan, Landscape land, bool night)
        {
            _mat = ComicMaterials.Toon;
            _night = night;
            var byCell = new Dictionary<long, Dictionary<Kind, (List<Matrix4x4> m, List<float> p)>>();
            var bounds = new Dictionary<long, Bounds>();
            foreach (var piece in plan.Pieces)
            {
                var kind = KindOf(piece.Model);
                if (kind == null) continue;
                float y = land.Height(piece.X, piece.Z);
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
            var tex = ModelLibrary.TextureOf(kit, model);
            var root = prefab.transform;
            // As ModelLibrary.Spawn turns a model built facing backwards (its Front marker behind it).
            var front = ModelLibrary.Find(root, "Front");
            var turn = front != null && front.localPosition.z < -0.05f && Mathf.Abs(front.localPosition.z) > Mathf.Abs(front.localPosition.x)
                ? Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) : Matrix4x4.identity;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                string n = mf.transform.name;
                if (n.EndsWith(".Damaged") || n.EndsWith(".Cracked")) continue;
                var block = new MaterialPropertyBlock();
                block.SetColor(ComicMaterials.PaintId, Color.white);
                block.SetColor(ComicMaterials.SkinId, Color.white);
                block.SetColor(ComicMaterials.ClothId, Color.white);
                block.SetFloat(EmissionId, _night ? 1.6f : 1f);
                block.SetFloat(ComicMaterials.OutlineWidthId, 1f);
                block.SetColor(ComicMaterials.TextureTintId, Color.white);
                if (tex != null) block.SetTexture(ComicMaterials.BaseMapId, tex);
                var local = turn * root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                bool moving = n == "Rotor" || (mf.transform.parent != null && mf.transform.parent.name == "Rotor");
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                    k.Parts.Add(new Part { Mesh = mf.sharedMesh, Submesh = sm, Local = local, Moving = moving, Block = block });
            }
            _kinds[model] = k;
            return k;
        }

        private static float ReachOf(string model)
        {
            switch (model)
            {
                case "bush": case "hay_bale": return 520f;
                case "street_light": return 700f;
                case "telephone_pole": return 950f;
                case "tree_cottonwood": case "tree_dead": return 1300f;
                case "yard_light": case "pumpjack": return 1200f;
                case "wind_turbine": return 2700f;
                default: return 2200f;       // the farm buildings, bins, silos and windmills
            }
        }

        private static bool CastsShadow(string model) => model != "bush" && model != "hay_bale" && model != "telephone_pole";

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
                    var rp = new RenderParams(_mat)
                    {
                        worldBounds = cell.Bounds,
                        receiveShadows = true,
                        shadowCastingMode = near && k.Casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off,
                    };
                    for (int pi = 0; pi < k.Parts.Count; pi++)
                    {
                        var part = k.Parts[pi];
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
                        for (int start = 0; start < arr.Length; start += Batch)
                            Graphics.RenderMeshInstanced(rp, part.Mesh, part.Submesh, arr, Mathf.Min(Batch, arr.Length - start), start);
                    }
                }
            }
        }
    }
}
