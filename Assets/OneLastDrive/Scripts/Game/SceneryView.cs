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
    /// Nothing pops (owner, 30 Nov 2026: "the assets are glitching and re-rendering... I meant the trees, bushes etc"):
    /// a plant's versions (whole, ".LOD1", ".LOD2") hand over across a band of distance, both drawn there and ComicFoliage
    /// dissolving one into the other pixel by pixel; at its reach each plant fades out on its own, where a whole cell
    /// of them used to appear at once. The cheap plants (grass, corn, the bush) skip the middle version and stay whole
    /// until their picture. The level's own trees, bushes, corn and ranch fence (its Props) are drawn here too, so a
    /// knocked-down tree or a smashed fence bay is hidden (Hide).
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
            public bool Leaves;            // drawn with ComicFoliage, which fades it
            public Vector4 Window;         // metres: drawn from x to y; all of it (no fading) from z to w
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
            public bool SkipMid;           // cheap: the whole model until the picture
            public float LodNear, LodMid;  // metres on the High tier: the whole model nearer than LodNear, ".LOD1" to LodMid, ".LOD2" beyond
        }

        private sealed class Bucket
        {
            public Kind Kind;
            public Matrix4x4[] Instances;          // where each piece stands
            public float[] Phase;
            public int[] Placements;               // the level's own props' indices (-1 for the scenery's), or null
            public Matrix4x4[][] PartMatrices;     // per still part: instance x part, in batches' worth
            public Matrix4x4[] Scratch;            // moving parts, rebuilt each frame
            public Matrix4x4[][] Picked;           // per part: the instances drawn this frame when not all are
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
        private readonly HashSet<int> _hidden = new HashSet<int>();
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionBoost");
        private static readonly int FadeId = Shader.PropertyToID("_OLD_LodFade");
        private static readonly int ViewPosId = Shader.PropertyToID("_OLD_ViewPos");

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

        // DIAG (-sceneryDiag): every Render keeps its own counts and the position it culled from, read with DiagPeek.
        public static bool DiagEvery;
        public static Vector3 DiagCam;
        public static string DiagPeek()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in _diag) sb.Append(kv.Key).Append(": ").Append(kv.Value[0]).Append(" (").Append(kv.Value[1]).Append(" near), ");
            return sb.ToString();
        }

        // DIAG: instances submitted to RenderMeshInstanced since the last read, every frame (the performance comparison).
        public static long DiagDrawn;
        public static long DiagDrawnRead() { long n = DiagDrawn; DiagDrawn = 0; return n; }
        public static long DiagTris;   // DIAG: triangles submitted by the instanced scenery since the last read
        public static long DiagTrisRead() { long n = DiagTris; DiagTris = 0; return n; }

        /// <summary>DIAG (look captures only): the plan's pieces per kind, and each kind's parts, materials and LODs.</summary>
        private void LogKinds(SceneryPlan plan)
        {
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
        }

        /// <param name="props">The level's own plants (WorldView), each with its index in the level's Props.</param>
        public SceneryView(SceneryPlan plan, System.Func<float, float, float> ground, bool night, IList<(ScenePiece piece, int placement)> props = null)
        {
            _mat = ComicMaterials.Toon;
            _night = night;
            var byCell = new Dictionary<long, Dictionary<Kind, (List<Matrix4x4> m, List<float> p, List<int> at)>>();
            var bounds = new Dictionary<long, Bounds>();
            var all = new List<(ScenePiece piece, int placement)>(plan.Pieces.Count + (props?.Count ?? 0));
            foreach (var piece in plan.Pieces) all.Add((piece, -1));
            if (props != null) all.AddRange(props);
            foreach (var (piece, placement) in all)
            {
                var kind = KindOf(piece.Model);
                if (kind == null) continue;
                float y = ground(piece.X, piece.Z);
                var size = new Vector3(piece.Scale, piece.Scale * piece.Rise, piece.Scale);
                var m = Matrix4x4.TRS(new Vector3(piece.X, y, piece.Z), Quaternion.Euler(0f, piece.Yaw, 0f), size);
                if (PlantSlope.Follows(piece.Model))
                {
                    // Its foot on the slope: each point rises by the slope times how far it stands from the middle.
                    var g = PlantSlope.At(ground, piece.X, piece.Z);
                    var shear = Matrix4x4.identity;
                    shear.m10 = g.X;
                    shear.m12 = g.Y;
                    m = Matrix4x4.Translate(new Vector3(piece.X, y, piece.Z)) * shear * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, piece.Yaw, 0f), size);
                }
                int cx = Mathf.FloorToInt(piece.X / CellSize), cz = Mathf.FloorToInt(piece.Z / CellSize);
                long key = ((long)cx << 32) ^ (uint)cz;
                if (!byCell.TryGetValue(key, out var kinds)) byCell[key] = kinds = new Dictionary<Kind, (List<Matrix4x4>, List<float>, List<int>)>();
                if (!kinds.TryGetValue(kind, out var lists)) kinds[kind] = lists = (new List<Matrix4x4>(), new List<float>(), new List<int>());
                lists.m.Add(m);
                lists.p.Add(piece.Phase);
                lists.at.Add(placement);
                bool turbine = piece.Model == "wind_turbine";
                float tall = turbine ? 130f : 30f, wide = turbine ? 100f : 40f;
                var b = new Bounds(new Vector3(piece.X, y + tall * 0.5f, piece.Z), new Vector3(wide, tall + 10f, wide) * piece.Scale);
                if (bounds.TryGetValue(key, out var have)) { have.Encapsulate(b); bounds[key] = have; } else bounds[key] = b;
                PieceCount++;
            }
            if (LookCapture.Active) LogKinds(plan);   // DIAG: captures only
            foreach (var kv in byCell)
            {
                var cell = new Cell { Bounds = bounds[kv.Key], Center = bounds[kv.Key].center };
                foreach (var kk in kv.Value)
                {
                    var kind = kk.Key;
                    var inst = kk.Value.m.ToArray();
                    var bucket = new Bucket { Kind = kind, Instances = inst, Phase = kk.Value.p.ToArray(), PartMatrices = new Matrix4x4[kind.Parts.Count][],
                                              Picked = new Matrix4x4[kind.Parts.Count][] };
                    if (kk.Value.at.Exists(a => a >= 0)) bucket.Placements = kk.Value.at.ToArray();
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

        /// <summary>The tier's reach: the far kinds, and the far versions, come in nearer on the lower tiers.</summary>
        public void SetTier(int tier)
        {
            _reachScale = tier <= GraphicsTier.Low ? 0.55f : (tier == GraphicsTier.Medium ? 0.8f : 1f);
            foreach (var k in _kinds.Values) if (k != null) SetWindows(k);
        }

        /// <summary>A prop of the level's knocked down (a tree the car broke): no longer drawn.</summary>
        public void Hide(int placement) => _hidden.Add(placement);

        /// <summary>Every prop drawn again (a restart, before the broken ones are hidden again).</summary>
        public void ShowAll() => _hidden.Clear();

        /// <summary>
        /// Where each of a kind's parts is drawn, by the tier: its leaves across the bands where versions hand over (20%
        /// of the distance wide: at 30% the dissolve's stipple stood in a crown for two seconds at speed) and fading out
        /// at its reach (20%); its wood (ComicToon, which can't fade) changing at a
        /// band's middle, or kept to the band's far end where no wood follows (the far picture has its own).
        /// </summary>
        private void SetWindows(Kind k)
        {
            float s = _reachScale, reach = k.Reach * s, wR = reach * 0.2f;
            float near = k.LodNear * s, mid = k.LodMid * s, wN = near * 0.2f, wM = mid * 0.2f;
            foreach (var p in k.Parts)
            {
                // The range: lo, its band, hi, its band (no band: a hard edge).
                Vector4 r = !k.Lods ? new Vector4(0f, 0f, reach - wR * 0.5f, wR)
                          : p.Lod == 0 ? new Vector4(0f, 0f, near, wN)
                          : p.Lod == 1 ? (k.SkipMid ? new Vector4(1f, 0f, 0f, 0f) : new Vector4(near, wN, mid, wM))
                          : new Vector4(mid, wM, reach - wR * 0.5f, wR);
                // The last version out at the kind's reach, with none after it: its band negative, so its leaves thin
                // by clumps into the haze rather than dissolve by pixels (ComicFoliage, OLD_LodThin).
                bool last = !k.Lods || p.Lod == 2;
                p.Block.SetVector(FadeId, last ? new Vector4(r.x, r.y, r.z, -r.w) : r);
                if (p.Leaves)
                    p.Window = new Vector4(r.x - r.y * 0.5f, r.z + r.w * 0.5f, r.x + r.y * 0.5f, r.z - r.w * 0.5f);
                else
                {
                    bool woodEnds = !k.Lods || k.SkipMid || (p.Lod == 1 && !k.Parts.Exists(q => q.Lod == 2 && !q.Leaves));
                    float hi = woodEnds ? r.z + r.w * 0.5f : r.z;
                    p.Window = new Vector4(r.x, hi, r.x, hi);
                }
            }
        }

        /// <summary>
        /// How a model's Rotor moves, here and on the level's props (WorldView): 1 spins about its hub (z) at the rate in
        /// degrees a second (the turbines' and windmills' blades), 2 nods about its bearing (x) at the rate in nods a
        /// second (a pumpjack's walking beam), 0 not at all. One rule for both: WorldView spun every prop's Rotor like a
        /// windmill's, so page 5's pumpjacks rolled their beams over, the horsehead lying flat and the pitman arms
        /// sticking out sideways (Unity check, 15 Dec 2026).
        /// </summary>
        public static (int motion, float rate) MotionOf(string model) => model switch
        {
            "wind_turbine" => (1, 50f),
            "windmill" => (1, 70f),
            "pumpjack" => (2, 0.22f),
            _ => (0, 0f),
        };

        /// <summary>A Rotor's turn from its rest at <paramref name="time"/>, starting <paramref name="phase"/> (0 to 1)
        /// of the way round (MotionOf): a nod is 16 degrees either way.</summary>
        public static Quaternion Turn(int motion, float rate, float phase, float time) => motion switch
        {
            1 => Quaternion.Euler(0f, 0f, phase * 360f + time * rate),
            2 => Quaternion.Euler(Mathf.Sin((phase + time * rate) * Mathf.PI * 2f) * 16f, 0f, 0f),
            _ => Quaternion.identity,
        };

        private Kind KindOf(string model)
        {
            if (_kinds.TryGetValue(model, out var k)) return k;
            if (Saguaro.Is(model)) return _kinds[model] = Drawn(model, Saguaro.Mesh(model), Saguaro.FarMesh(model), Saguaro.Height(model));
            if (Palm.Is(model)) return _kinds[model] = Drawn(model, Palm.Mesh(model), Palm.FarMesh(model), Palm.Height(model), Palm.DistantMesh(model));
            string kit = ModelLibrary.KitOf(model);
            var prefab = ModelLibrary.Prefab(kit, model);
            if (prefab == null) { _kinds[model] = null; return null; }
            k = new Kind { Name = model, Reach = ReachOf(model), Casts = CastsShadow(model) };
            (k.Motion, k.Rate) = MotionOf(model);
            k.Beacon = model == "wind_turbine";
            var maps = ModelLibrary.MapsOf(kit, model);
            var root = prefab.transform;
            // As ModelLibrary.Spawn turns a model built facing backwards (its Front marker behind it).
            var front = ModelLibrary.Find(root, "Front");
            var turn = front != null && front.localPosition.z < -0.05f && Mathf.Abs(front.localPosition.z) > Mathf.Abs(front.localPosition.x)
                ? Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) : Matrix4x4.identity;
            float top = 0f;
            int wholeTris = 0;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                string n = mf.transform.name;
                if (n.EndsWith(".Damaged") || n.EndsWith(".Cracked")) continue;
                int lod = n.EndsWith(".LOD1") ? 1 : (n.EndsWith(".LOD2") ? 2 : 0);
                if (lod > 0) k.Lods = true;
                else top = Mathf.Max(top, (turn * root.worldToLocalMatrix * mf.transform.localToWorldMatrix).MultiplyPoint3x4(mf.sharedMesh.bounds.max).y);
                var block = NewBlock();
                maps?.BindTo(block);
                var local = turn * root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                bool moving = n == "Rotor" || (mf.transform.parent != null && mf.transform.parent.name == "Rotor");
                var mat = ComicMaterials.For(n);
                for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                {
                    k.Parts.Add(new Part { Mesh = mf.sharedMesh, Submesh = sm, Local = local, Moving = moving, Block = block, Material = mat,
                                           Lod = lod, Leaves = mat != _mat });
                    if (lod == 0) wholeTris += (int)(mf.sharedMesh.GetIndexCount(sm) / 3);
                }
            }
            if (k.Lods)
            {
                // By the model's height: the whole tree nearer than 14 heights (200 m for a cottonwood), its limbs and
                // larger clusters to 45, its picture beyond (10 and 35 until 30 Nov 2026). The cheap ones, under a
                // thousand triangles whole (grass, corn, the bush), stay whole to 50 heights, then the picture: a bush
                // swapped versions 15 and 52 m from the camera. A model with a far version and no middle one (the
                // part-built buildings, r66_common.build) is whole to 50 heights too: with the middle band empty, a
                // house would have gone missing from 14 to 45 of its heights.
                float h = Mathf.Max(1f, top);
                k.SkipMid = wholeTris <= 1000 || !k.Parts.Exists(q => q.Lod == 1);
                k.LodNear = h * (k.SkipMid ? 50f : 14f);
                k.LodMid = k.SkipMid ? k.LodNear : h * 45f;
            }
            SetWindows(k);
            _kinds[model] = k;
            return k;
        }

        /// <summary>White paint, skin and cloth (the vertex colours as authored), the night's glow, the ink.</summary>
        private MaterialPropertyBlock NewBlock()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(ComicMaterials.PaintId, Color.white);
            block.SetColor(ComicMaterials.SkinId, Color.white);
            block.SetColor(ComicMaterials.ClothId, Color.white);
            block.SetFloat(EmissionId, _night ? 1.6f : 1f);
            block.SetColor(ComicMaterials.TextureTintId, Color.white);
            return block;
        }

        /// <summary>
        /// A model the game draws in code (the saguaro, the palm): whole nearer than 14 of its heights, its plain far
        /// version from there to its reach, or, where it has a distant one (the palm), to 45 heights and the distant
        /// one beyond.
        /// </summary>
        private Kind Drawn(string model, Mesh near, Mesh far, float height, Mesh distant = null)
        {
            var k = new Kind { Name = model, Reach = ReachOf(model), Casts = CastsShadow(model), Lods = true };
            k.Parts.Add(new Part { Mesh = near, Local = Matrix4x4.identity, Block = NewBlock(), Material = _mat, Lod = 0 });
            k.Parts.Add(new Part { Mesh = far, Local = Matrix4x4.identity, Block = NewBlock(), Material = _mat, Lod = 1 });
            if (distant != null)
                k.Parts.Add(new Part { Mesh = distant, Local = Matrix4x4.identity, Block = NewBlock(), Material = _mat, Lod = 2 });
            k.LodNear = height * 14f;
            k.LodMid = distant != null ? Mathf.Min(height * 45f, k.Reach) : k.Reach;
            SetWindows(k);
            return k;
        }

        private static float ReachOf(string model)
        {
            if (Saguaro.Is(model)) return 1100f;
            if (Palm.Is(model)) return 1800f;       // page 9's palms stand against the sunset a long way off
            if (Verges.NearReach(model) > 0f) return Verges.NearReach(model);   // the verge's short grass and the desert's cobbles: only near the car matters
            switch (model)
            {
                case "bush": case "hay_bale": return 520f;
                case "verge_grass": case "prairie_grass": return 380f;
                case "street_light": return 700f;
                case "telephone_pole": return 950f;
                case "tree_cottonwood": case "tree_dead": case "tree_cedar": return 1300f;
                case "rock_granite": return 600f;     // a fieldstone, waist high
                case "fence_segment": return 450f;    // as far as its chunks were built ahead (WorldView, 400 m)
                // A rock cluster's stones (Scenery, 40 m to 1.4 km out) were drawn whole to the default 2.2 km: a knee-high
                // stone a pixel tall at 900 triangles, a sixth of page 7's scenery (preview tally, 15 Dec 2026).
                case "rock_small": return 700f;
                case "rock_large": return 1400f;
                case "yard_light": case "pumpjack": return 1200f;
                case "wind_turbine": return 2700f;
                default: return 2200f;       // the farm buildings, bins, silos and windmills
            }
        }

        private static bool CastsShadow(string model) => model != "bush" && model != "hay_bale" && model != "telephone_pole" && model != "verge_grass" &&
                                                         model != "prairie_grass" && !Verges.IsShort(model) && model != "fence_segment";

        /// <summary>Draws what's in reach of the camera this frame.</summary>
        public void Render(Vector3 cam, float time)
        {
            if (_mat == null) return;
            Shader.SetGlobalVector(ViewPosId, cam);
            if (DiagEvery) { _diag.Clear(); DiagFrame = true; DiagCam = cam; }   // DIAG
            bool blinkOn = Mathf.Repeat(time, 1.6f) < 0.55f;
            foreach (var cell in _cells)
            {
                float dist = Mathf.Sqrt(cell.Bounds.SqrDistance(cam));
                float far = dist + cell.Bounds.extents.magnitude * 2f;
                bool near = dist < 170f;
                foreach (var b in cell.Buckets)
                {
                    var k = b.Kind;
                    if (dist > k.Reach * _reachScale) continue;
                    bool hide = b.Placements != null && _hidden.Count > 0;
                    var shadows = near && k.Casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    for (int pi = 0; pi < k.Parts.Count; pi++)
                    {
                        var part = k.Parts[pi];
                        var w = part.Window;
                        if (far < w.x || dist >= w.y) continue;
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
                                arr[i] = b.Instances[i] * part.Local * Matrix4x4.Rotate(Turn(k.Motion, k.Rate, b.Phase[i], time));
                            }
                        }
                        int count = arr.Length;
                        if (hide || dist < w.z || far > w.w)
                        {
                            // Not all of the cell in the part's window, or some knocked down: those that are, and stand.
                            var dst = b.Picked[pi] ?? (b.Picked[pi] = new Matrix4x4[arr.Length]);
                            count = 0;
                            for (int i = 0; i < arr.Length; i++)
                            {
                                var m = arr[i];
                                float d = Vector3.Distance(cam, new Vector3(m.m03, m.m13, m.m23));
                                if (d < w.x || d >= w.y) continue;
                                if (hide && b.Placements[i] >= 0 && _hidden.Contains(b.Placements[i])) continue;
                                dst[count++] = m;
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
                        DiagDrawn += count;   // DIAG
                        DiagTris += count * (long)(part.Mesh.GetIndexCount(part.Submesh) / 3);   // DIAG
                        for (int start = 0; start < count; start += Batch)
                            Graphics.RenderMeshInstanced(rp, part.Mesh, part.Submesh, arr, Mathf.Min(Batch, count - start), start);
                    }
                }
            }
        }
    }
}
