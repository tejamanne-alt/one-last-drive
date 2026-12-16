using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;
using N = System.Numerics;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Builds the stretch of Route 66 around the player in 100 m chunks: road ribbons for the main
    /// road and detours, terrain that rises into low hills, the props, ramps and detour signs.
    /// Chunks stream in ahead (one per frame, so there is never a hitch) and are dropped behind.
    /// Ground heights come from the same TrackNetwork the simulation drives on, so wheels and
    /// tarmac always agree.
    /// </summary>
    public sealed class WorldView : MonoBehaviour
    {
        public const float ChunkLength = 100f;
        public float BuildAhead = 900f;
        public float KeepBehind = 220f;
        // And any chunk this near the camera, however far back or on along the road: on a twisty road a hairpin's other
        // leg is a stone's throw away but hundreds of metres back (owner, 30 Nov 2026: "steep corners").
        public float BuildNear = 480f;
        private Vector3[] _chunkMid;      // each chunk's middle, and how far its road and roadside props reach from it
        private float[] _chunkReach;

        private LevelDef _def;
        private LevelSim _sim;
        private LookPreset _look;
        private readonly Dictionary<int, GameObject> _chunks = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, List<int>> _propsByChunk = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, GameObject> _propObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, Obstacle> _obstacleByPlacement = new Dictionary<int, Obstacle>();
        private readonly Dictionary<int, GameObject> _dynamic = new Dictionary<int, GameObject>();
        // The props' moving parts (a pumpjack's beam, a windmill's blades): each turns from its rest as SceneryView.Turn has it.
        private readonly List<(Transform t, Quaternion rest, int motion, float rate, float phase)> _rotors =
            new List<(Transform, Quaternion, int, float, float)>();
        private readonly List<Renderer> _blinkers = new List<Renderer>();
        private readonly HashSet<int> _brokenShown = new HashSet<int>();
        // The level's own plants, drawn with the scenery (SceneryView), not spawned: where each stands.
        private readonly Dictionary<int, Vector3> _plantProps = new Dictionary<int, Vector3>();
        private Transform _root;

        // The land past the road (LandView.cs): its plan, colours, tiles to the horizon and the horizon itself.
        private Landscape _land;
        private LandColors _landColors, _landFrom, _landTo;   // now; the page's own light; the light it turns to (LevelDef.LookTo)
        private LandTerrain _terrain;
        private Horizon _horizon;
        private SceneryView _scenery;
        private int _landTier = -2;

        public System.Action<Vector3, string> OnDebris; // position, word

        /// <summary>The land's height at a point, as drawn (the side-on camera keeps above it).</summary>
        public float LandHeight(float x, float z) => _land.Height(x, z);

        public void Init(LevelDef def, LookPreset look)
        {
            _def = def;
            _look = look;
            _root = new GameObject("World").transform;
            _root.SetParent(transform, false);
            var diagLandSw = System.Diagnostics.Stopwatch.StartNew();
            _land = new Landscape(def);
            if (LookCapture.Active) Debug.Log($"[LoadDiag] landscape={diagLandSw.Elapsed.TotalMilliseconds:F1}ms");   // DIAG: captures only
            // The scenery's plan and the towns' first: they lay the yards' lawns and the pumpjacks' pads into the land's
            // masks. The towns' buildings are drawn with the scenery; their streets are laid here.
            var plan = new SceneryPlan(_land);
            var towns = new TownPlan(def, _land);
            plan.Pieces.AddRange(towns.Pieces);
            plan.Pieces.AddRange(Verges.Plan(def, _land));
            plan.Pieces.AddRange(Crops.Plan(def, _land));
            // Stood on the ground as drawn: the road's corridor near the road, the land beyond (Track.PropGround). The
            // level's own trees, bushes and corn with them: as spawned models they came into being 900 m ahead and
            // swapped versions outright (owner, 30 Nov 2026: "the assets are glitching and re-rendering").
            System.Func<float, float, float> ground = (x, z) => def.Track.PropGround(new N.Vector2(x, z), _land.Height);
            _scenery = new SceneryView(plan, ground, def.Time == TimeOfDay.Night, PlantProps(ground));
            BuildStreets(towns);
            _landColors = _landFrom = Palette.Land(def);
            _landTo = def.LookTo != null ? Palette.Land(def, def.LookToTime) : null;
            BindLand();
            // The land's tiles leave a hole along the highway where the strip beside the road is drawn finely.
            _terrain = new LandTerrain(_land, _landColors, _root, ComicMaterials.Ground(0f), def.Track.Main.BoundsHalfWidth + 44f);
            _horizon = new Horizon(_land, _landColors, look, _root);
            WaterView.Build(def.Land, _root);   // the rivers' water, over the land carved for them
            // The wires on the pole lines: the scenery's, and the level's own along the road.
            var wires = new List<N.Vector3[]>(plan.Wires);
            PowerLines.AddLevelLines(def, (x, z) => def.Track.PropGround(new N.Vector2(x, z), _land.Height), wires);
            WireView.Build(wires, _root);
            var main = def.Track.Main;
            int chunks = Mathf.FloorToInt(main.Length / ChunkLength) + 1;
            _chunkMid = new Vector3[chunks];
            _chunkReach = new float[chunks];
            for (int c = 0; c < chunks; c++)
            {
                float s0 = c * ChunkLength, s1 = Mathf.Min((c + 1) * ChunkLength, main.Length);
                var mid = Conv.V(main.Sample((s0 + s1) * 0.5f).Position);
                float reach = 0f;
                for (float s = s0; s <= s1 + 0.1f; s += 10f) reach = Mathf.Max(reach, Vector3.Distance(mid, Conv.V(main.Sample(Mathf.Min(s, s1)).Position)));
                _chunkMid[c] = mid;
                _chunkReach[c] = reach + 70f;   // its props stand up to about this far out
            }
            for (int i = 0; i < def.Props.Count; i++)
            {
                var p = def.Props[i];
                float ms = def.Track.Paths[p.Path].MainSAt(p.S);
                int c = Mathf.FloorToInt(ms / ChunkLength);
                if (!_propsByChunk.TryGetValue(c, out var list)) _propsByChunk[c] = list = new List<int>();
                list.Add(i);
            }
        }

        /// <summary>
        /// The towns' streets, painted by ComicRoad as the highway is: blacktop to a gutter at each curb (Core's
        /// RoadSurface.AddStreet), laid on the land a hand's breadth up so it never flickers through.
        /// </summary>
        private void BuildStreets(TownPlan towns)
        {
            if (towns.Streets.Count == 0) return;
            var streets = new RoadSurface();
            foreach (var st in towns.Streets) streets.AddStreet(st.A, st.B, st.Half, st.Ground(_land.Height));
            AttachRoad(streets, _root, "Town streets");
        }

        private void BindLand()
        {
            _landTier = GraphicsTier.Current;
            LandPainter.Bind(_land, _landColors, Mathf.Max(0, _landTier), _def.Time == TimeOfDay.Night);
            // The land's reach by tier: the far tiles are cheap, but there's no use drawing past the haze.
            if (_terrain != null) _terrain.MaxDistance = _landTier <= GraphicsTier.Low ? 1500f : (_landTier == GraphicsTier.Medium ? 2200f : 2600f);
            _scenery?.SetTier(_landTier);
        }

        /// <summary>
        /// The land's colours a share t of the way into the light the page turns to (DriveSession.ShiftLook; page 7's night
        /// into first light): the ground's own and the horizon's.
        /// </summary>
        public void ShiftLand(float t)
        {
            if (_landTo == null) return;
            _landColors = Palette.Lerp(_landFrom, _landTo, t);
            LandPainter.Bind(_land, _landColors, Mathf.Max(0, _landTier), _def.Time == TimeOfDay.Night);
            _horizon?.Recolour(_landColors);
        }

        public void Bind(LevelSim sim)
        {
            _sim = sim;
            _obstacleByPlacement.Clear();
            foreach (var o in sim.Obstacles) if (o.Placement >= 0) _obstacleByPlacement[o.Placement] = o;
            foreach (var kv in _dynamic) if (kv.Value != null) Destroy(kv.Value);
            _dynamic.Clear();
            _brokenShown.Clear();
            // Props broken before a checkpoint restart stay broken; pushables snap back.
            _scenery?.ShowAll();
            foreach (var i in _plantProps.Keys)
            {
                bool solid = _def.Props[i].Collides;
                if (solid && !_obstacleByPlacement.ContainsKey(i) && PropCatalog.TryGet(_def.Props[i].Model, out _)) { _scenery?.Hide(i); _brokenShown.Add(i); }
            }
            foreach (var kv in _propObjects)
            {
                if (kv.Value == null) continue;
                bool solid = _def.Props[kv.Key].Collides;
                bool alive = !solid || _obstacleByPlacement.ContainsKey(kv.Key) || !PropCatalog.TryGet(_def.Props[kv.Key].Model, out _);
                kv.Value.SetActive(alive);
                if (!alive) _brokenShown.Add(kv.Key);
            }
        }

        // ------------------------------------------------------------------ streaming

        public void Tick(float playerMainS, Vector3 cameraPos, float dt)
        {
            int first = Mathf.FloorToInt((playerMainS - KeepBehind) / ChunkLength);
            int last = Mathf.FloorToInt((playerMainS + BuildAhead) / ChunkLength);
            int maxChunk = Mathf.FloorToInt(_def.Track.Main.Length / ChunkLength);
            first = Mathf.Max(0, first);
            last = Mathf.Min(maxChunk, last);

            // Drop chunks out of range: well behind or past the window along the road, and not near the camera.
            var drop = new List<int>();
            foreach (var kv in _chunks)
                if ((kv.Key < first - 1 || kv.Key > last + 1) && Gap(kv.Key, cameraPos) > BuildNear + 120f) drop.Add(kv.Key);
            foreach (int c in drop) DestroyChunk(c);

            // Build the nearest missing chunk (one per frame): in the window along the road, or near the camera.
            int pick = -1;
            float best = float.MaxValue;
            for (int c = 0; c <= maxChunk; c++)
            {
                if (_chunks.ContainsKey(c)) continue;
                float gap = Gap(c, cameraPos);
                bool inWindow = c >= first && c <= last;
                if (!inWindow && gap > BuildNear) continue;
                // Along the road, the next ones first (as before); otherwise by how near they are.
                float key = inWindow ? Mathf.Min(gap, Mathf.Abs(c - Mathf.FloorToInt(playerMainS / ChunkLength)) * ChunkLength) : gap;
                if (key < best) { best = key; pick = c; }
            }
            if (pick >= 0) BuildChunk(pick);

            if (GraphicsTier.Current != _landTier) BindLand();
            _terrain.Tick(cameraPos);
            _horizon.Follow(cameraPos);
            _scenery.Render(cameraPos, Time.time);
            FallSpans();

            float t = Time.time;
            foreach (var r in _rotors) if (r.t != null) r.t.localRotation = r.rest * SceneryView.Turn(r.motion, r.rate, r.phase, t);
            foreach (var r in _blinkers) if (r != null) ComicMaterials.Apply(r, Color.white, Color.white, Color.white, Mathf.Sin(t * 3f) > 0f ? 2.5f : 0.15f);

            UpdateObstacles();
        }

        /// <summary>
        /// A still frame (the panel's freeze, the pause menu, a failed run, the salvage check): the instanced scenery
        /// queued again as it stands, nothing built, dropped or moved. It is queued afresh every frame, so a frame
        /// without Tick draws no corn, grass or trees (in the Unity check of 30 Nov 2026 the frozen panel stood the
        /// diner on a bare field). The horizon's rings are centred on the eye, as they are each frame of the drive: a
        /// comic panel's camera 12 m over the roofs, with the rings 50 m round the chase camera below it, saw them sunk
        /// 11 degrees, and page 1's towers stood below the houses (checker's story run, 15 Dec 2026).
        /// </summary>
        public void Hold(Vector3 cameraPos)
        {
            _horizon.Follow(cameraPos);
            _scenery.Render(cameraPos, Time.time);
        }

        /// <summary>How far the camera is from a chunk's road and roadside, metres (0 inside).</summary>
        private float Gap(int c, Vector3 cam) =>
            c < 0 || c >= _chunkMid.Length ? float.MaxValue : Mathf.Max(0f, Vector3.Distance(cam, _chunkMid[c]) - _chunkReach[c]);

        public void BuildAround(float mainS)
        {
            int first = Mathf.Max(0, Mathf.FloorToInt((mainS - KeepBehind) / ChunkLength));
            int last = Mathf.Min(Mathf.FloorToInt(_def.Track.Main.Length / ChunkLength), Mathf.FloorToInt((mainS + 400f) / ChunkLength));
            for (int c = first; c <= last; c++) if (!_chunks.ContainsKey(c)) BuildChunk(c);
            var at = _def.Track.Main.Sample(Mathf.Clamp(mainS, 0f, _def.Track.Main.Length));
            _terrain.BuildAround(Conv.V(at.Position) + Vector3.up * 3f);
        }

        private void DestroyChunk(int c)
        {
            if (_chunks.TryGetValue(c, out var go))
            {
                if (_propsByChunk.TryGetValue(c, out var list))
                    foreach (int i in list) _propObjects.Remove(i);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("OLD_")) Destroy(mf.sharedMesh);
                Destroy(go);
            }
            _chunks.Remove(c);
            _rotors.RemoveAll(r => r.t == null);
            _blinkers.RemoveAll(r => r == null);
        }

        private void BuildChunk(int c)
        {
            var go = new GameObject("Chunk " + c);
            go.transform.SetParent(_root, false);
            _chunks[c] = go;
            float s0 = c * ChunkLength, s1 = Mathf.Min((c + 1) * ChunkLength, _def.Track.Main.Length);

            var road = new RoadSurface();
            var fall = _def.Collapse;
            if (fall == null || fall.S1 <= s0 || fall.S0 >= s1) road.Add(_def.Track.Main, s0, s1, true, _land);
            else
            {
                // A collapsing bridge's spans carry their own stretch of road, to fall with it (BuildSpans).
                if (fall.S0 > s0) road.Add(_def.Track.Main, s0, fall.S0, true, _land);
                if (fall.S1 < s1) road.Add(_def.Track.Main, fall.S1, s1, true, _land);
                BuildSpans(go.transform, Mathf.Max(fall.S0, s0), Mathf.Min(fall.S1, s1));   // (whole spans: they may reach into the next chunk)
            }
            for (int i = 1; i < _def.Track.Paths.Count; i++)
            {
                var det = _def.Track.Paths[i];
                // The stretch of this detour whose main-road progress falls in the chunk.
                float a = -1f, b = -1f;
                for (int k = 0; k < det.Count; k++)
                {
                    float ms = det.MainS[k];
                    if (ms >= s0 && ms < s1) { if (a < 0f) a = det.S[k]; b = det.S[k]; }
                }
                if (a >= 0f) road.Add(det, Mathf.Max(0f, a - 2f), Mathf.Min(det.Length, b + 2f), false);
            }
            AttachRoad(road, go.transform);

            var terrain = RoadStrip.Build(_def.Track, _land, s0, s1);
            if (terrain.T.Count > 0) GroundMesh.Attach(go.transform, "Terrain", GroundMesh.ToMesh(terrain, "Strip", _land, _landColors), ComicMaterials.Ground(-1f));

            var ramps = new MeshBuilder();
            foreach (var r in _def.Track.Ramps)
            {
                float ms = _def.Track.Paths[r.Path].MainSAt(r.S);
                if (ms >= s0 && ms < s1) BuildRamp(r, ramps);
            }
            AddMesh(go, "Ramps", ramps);

            var bridges = new MeshBuilder();
            foreach (var br in _def.Bridges)
            {
                if (br.S1 <= s0 || br.S0 >= s1) continue;
                float a = Mathf.Max(br.S0, s0), e = Mathf.Min(br.S1, s1);
                // (Over a collapsing stretch, the piers only: each span's deck and girders are its own, to fall.)
                if (fall != null && a >= fall.S0 && e <= fall.S1) BuildBridge(br, a, e, bridges, piersOnly: true);
                else BuildBridge(br, a, e, bridges);
            }
            foreach (var cr in _def.Crossings)
                if (cr.S >= s0 && cr.S < s1) AddFrame(BridgeFrame.Crossing(_def.Track, cr, _land), bridges);
            AddMesh(go, "Bridges", bridges, PartBridge);

            for (int i = 1; i < _def.Track.Paths.Count; i++)
            {
                var det = _def.Track.Paths[i];
                float signS = det.JoinMainS - 70f;
                if (signS >= s0 && signS < s1 && !string.IsNullOrEmpty(det.Label))
                {
                    var mid = _def.Track.Main.Sample(det.JoinMainS);
                    var probe = det.WorldAt(Mathf.Min(det.Length, 40f), 0f);
                    float dSide = N.Vector2.Dot(new N.Vector2(probe.X - mid.Position.X, probe.Z - mid.Position.Z), mid.Right) >= 0f ? 1f : -1f;
                    BuildSign(go.transform, signS, dSide * (_def.Track.Main.HalfWidth + _def.Track.Main.Shoulder + 1.2f), det.Label + (dSide > 0 ? "  >" : ""), dSide);
                }
            }

            if (_propsByChunk.TryGetValue(c, out var props))
                foreach (int i in props) SpawnProp(i, go.transform);
        }

        // ------------------------------------------------------------------ meshes

        private sealed class MeshBuilder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Vector2 cell)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                C.Add(ca); C.Add(cb); C.Add(cc); C.Add(cd);
                UV.Add(Cell(cell, 0, 0)); UV.Add(Cell(cell, 1, 0)); UV.Add(Cell(cell, 1, 1)); UV.Add(Cell(cell, 0, 1));
                T.Add(i); T.Add(i + 2); T.Add(i + 1);
                T.Add(i); T.Add(i + 3); T.Add(i + 2);
            }

            /// <summary>A quad seen from both sides, one flat colour.</summary>
            public void Both(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                Quad(a, b, c, d, col, col, col, col, CellFlat);
                Quad(d, c, b, a, col, col, col, col, CellFlat);
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c);
                C.Add(col); C.Add(col); C.Add(col);
                var uv = Cell(CellWood, 0.5f, 0.5f);
                UV.Add(uv); UV.Add(uv); UV.Add(uv);
                T.Add(i); T.Add(i + 1); T.Add(i + 2);
            }

            public static Vector2 Cell(Vector2 cell, float u, float v)
            {
                // 8x8 atlas cells of 32 px, inset 2 px; (0,0) is the top-left cell.
                const float size = 1f / 8f, inset = 2f / 256f;
                float x = cell.x * size + inset + u * (size - 2f * inset);
                float y = 1f - (cell.y + 1f) * size + inset + v * (size - 2f * inset);
                return new Vector2(x, y);
            }
        }

        private static readonly Vector2 CellFlat = new Vector2(0, 0), CellWood = new Vector2(3, 0);
        // The bridges' part (ComicLight's OLD_Weathered): their steel and concrete weathered, not clean flat paint.
        private const float PartBridge = 7f;

        /// <summary>One mesh of a chunk in ComicToon, its faces of one part (UV2.x): 0, or PartBridge.</summary>
        private void AddMesh(GameObject parent, string name, MeshBuilder b, float part = 0f)
        {
            if (b.V.Count == 0) return;
            var mesh = new Mesh { name = "OLD_" + name };
            if (b.V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(b.V);
            mesh.SetColors(b.C);
            mesh.SetUVs(0, b.UV);
            var parts = new List<Vector2>(b.V.Count);
            for (int i = 0; i < b.V.Count; i++) parts.Add(new Vector2(part, 0f));
            mesh.SetUVs(1, parts);
            mesh.SetTriangles(b.T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            ComicMaterials.ApplyDefault(mr);
            mr.receiveShadows = true;
            mr.shadowCastingMode = name == "Ramps" || name == "Bridges" ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// The road's surfaces for ComicRoad: blacktop and shoulders, each vertex carrying the road's own metres (across
        /// from the centre line, along it), its kind and the asphalt's half width, so the shader paints the wear, the
        /// cracks and the lines where they are on the road (ComicRoadPaint.cginc).
        /// </summary>
        /// <summary>The road (Core's RoadSurface) as one mesh in ComicRoad, coloured from the look.</summary>
        private void AttachRoad(RoadSurface road, Transform parent, string name = "Road")
        {
            if (road.V.Count == 0) return;
            var v = new List<Vector3>(road.V.Count);
            var c = new List<Color32>(road.V.Count);
            var uv0 = new List<Vector2>(road.V.Count);
            var uv1 = new List<Vector2>(road.V.Count);
            Color32 asphalt = _look.Asphalt, gravel = _look.Shoulder;
            for (int i = 0; i < road.V.Count; i++)
            {
                v.Add(Conv.V(road.V[i]));
                c.Add(road.Gravel[i] ? gravel : asphalt);
                uv0.Add(new Vector2(road.UV0[i].X, road.UV0[i].Y));
                uv1.Add(new Vector2(road.UV1[i].X, road.UV1[i].Y));
            }
            var mesh = new Mesh { name = "OLD_Road" };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetTriangles(road.T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ComicMaterials.Road();
            mr.receiveShadows = true;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A bridge's structure along [s0, s1] of it (LevelDef.Bridges), as Core's BridgeFrame builds it: the deck,
        /// its piers, and the barriers or the truss along its edges.</summary>
        private void BuildBridge(BridgeDef br, float s0, float s1, MeshBuilder b, bool piersOnly = false, bool deckOnly = false) =>
            AddFrame(BridgeFrame.Build(_def.Track, br, s0, s1, _land.Height, piersOnly, deckOnly), b);

        /// <summary>A bridge's quads (Core's BridgeFrame, a bridge's or a street bridge's: LevelDef.Crossings), seen from both sides.</summary>
        private static void AddFrame(BridgeFrame frame, MeshBuilder b)
        {
            foreach (var q in frame.Quads)
            {
                var c = new Color(q.Colour.X, q.Colour.Y, q.Colour.Z);
                b.Both(Conv.V(q.A), Conv.V(q.B), Conv.V(q.C), Conv.V(q.D), c);
            }
        }

        /// <summary>
        /// Words painted on the road (LevelKit.Words): white road paint, lying on the tarmac, reading along the road to a
        /// driver coming up it, Scale metres tall.
        /// </summary>
        private void PaintWords(PropPlacement p, Transform parent)
        {
            var path = _def.Track.Paths[p.Path];
            var w = path.WorldAt(p.S, p.D);
            float y = _def.Track.PropGround(new N.Vector2(w.X, w.Z), _land.Height) + 0.04f;
            var go = new GameObject("Words " + p.Text);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(w.X, y, w.Z), Quaternion.Euler(90f, path.Sample(p.S).Yaw * Mathf.Rad2Deg + p.YawDeg, 0f));
            const int px = 96;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Fonts.Display;
            tm.fontSize = px;
            tm.characterSize = p.Scale * 10f / px;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.92f, 0.9f, 0.84f, 0.9f);
            tm.text = p.Text;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = tm.font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ a bridge falling in (page 3)

        /// <summary>The spans of a collapsing bridge built so far, by index, and when each started falling.</summary>
        private readonly Dictionary<int, GameObject> _spans = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, float> _spanFell = new Dictionary<int, float>();

        /// <summary>
        /// A collapsing bridge's spans over [s0, s1] (LevelDef.Collapse): each Span metres its own piece, its deck, its
        /// girders and its stretch of road, to fall when the collapse reaches it. Spans already down aren't built again.
        /// </summary>
        private void BuildSpans(Transform parent, float s0, float s1)
        {
            var fall = _def.Collapse;
            var br = _def.Bridges.Find(x => x.S0 <= fall.S0 + 1f && x.S1 >= fall.S1 - 1f) ?? new BridgeDef { S0 = fall.S0, S1 = fall.S1 };
            // Each span whole, in the chunk where it starts (one across a chunk's end was built in halves, the second lost).
            int k0 = Mathf.CeilToInt((s0 - fall.S0) / fall.Span - 0.001f), k1 = Mathf.CeilToInt((s1 - fall.S0) / fall.Span - 0.001f);
            for (int k = k0; k < k1; k++)
            {
                if ((_spans.TryGetValue(k, out var built) && built != null) || _spanFell.ContainsKey(k)) continue;
                float a = fall.S0 + k * fall.Span, e = Mathf.Min(fall.S0 + (k + 1) * fall.Span, fall.S1);
                if (e - a < 0.5f) continue;
                var go = new GameObject("Span " + k);
                go.transform.SetParent(parent, false);
                var road = new RoadSurface();
                road.Add(_def.Track.Main, a, e, true);
                AttachRoad(road, go.transform);
                var m = new MeshBuilder();
                BuildBridge(br, a, e, m, deckOnly: true);
                AddMesh(go, "Bridges", m, PartBridge);
                _spans[k] = go;
            }
        }

        /// <summary>A span of the collapsing bridge goes down (the sim's SpanFell): it drops and tips into the river.</summary>
        public void SpanFell(int k)
        {
            _spanFell[k] = Time.time;
        }

        private void FallSpans()
        {
            foreach (var kv in _spanFell)
            {
                if (!_spans.TryGetValue(kv.Key, out var go) || go == null) continue;
                float t = Time.time - kv.Value;
                if (t > 6f) { go.SetActive(false); continue; }
                go.transform.localPosition = new Vector3(0f, -4.9f * t * t, 0f);
                go.transform.localRotation = Quaternion.Euler(t * 9f * ((kv.Key & 1) == 0 ? 1f : -1f), 0f, t * 6f);
            }
        }

        private void BuildRamp(Ramp r, MeshBuilder b)
        {
            var path = _def.Track.Paths[r.Path];
            Color wood = new Color(0.62f, 0.45f, 0.3f);
            Vector3 W(float s, float d, float y) => Conv.V(path.WorldAt(s, d, y));
            float a = r.S, e = r.S + r.Length, l = r.D - r.HalfWidth, rr = r.D + r.HalfWidth;
            // Plank deck rising to the lip.
            b.Quad(W(a, l, 0.02f), W(a, rr, 0.02f), W(e, rr, r.Height), W(e, l, r.Height), wood, wood, wood * 1.1f, wood * 1.1f, CellWood);
            // The drop at the lip and the two sides, double-sided so they read from any angle.
            b.Quad(W(e, l, r.Height), W(e, rr, r.Height), W(e, rr, 0f), W(e, l, 0f), wood * 0.6f, wood * 0.6f, wood * 0.5f, wood * 0.5f, CellWood);
            b.Quad(W(e, l, 0f), W(e, rr, 0f), W(e, rr, r.Height), W(e, l, r.Height), wood * 0.6f, wood * 0.6f, wood * 0.5f, wood * 0.5f, CellWood);
            b.Tri(W(a, l, 0f), W(e, l, r.Height), W(e, l, 0f), wood * 0.75f);
            b.Tri(W(a, l, 0f), W(e, l, 0f), W(e, l, r.Height), wood * 0.75f);
            b.Tri(W(a, rr, 0f), W(e, rr, r.Height), W(e, rr, 0f), wood * 0.75f);
            b.Tri(W(a, rr, 0f), W(e, rr, 0f), W(e, rr, r.Height), wood * 0.75f);
        }

        private void BuildSign(Transform parent, float s, float d, string text, float side)
        {
            var f = _def.Track.Main.Sample(s);
            var pos = Conv.V(_def.Track.Main.WorldAt(s, d));
            var sign = new GameObject("DetourSign");
            sign.transform.SetParent(parent, false);
            // Faces oncoming traffic.
            sign.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, f.Yaw * Mathf.Rad2Deg + 180f, 0f));
            Color post = new Color(0.4f, 0.3f, 0.22f), board = new Color(0.95f, 0.9f, 0.74f);
            Part(sign.transform, new Vector3(-1.1f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), post);
            Part(sign.transform, new Vector3(1.1f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), post);
            Part(sign.transform, new Vector3(0f, 2.3f, 0f), new Vector3(3f, 1f, 0.08f), board);
            var label = new GameObject("Label");
            label.transform.SetParent(sign.transform, false);
            label.transform.localPosition = new Vector3(0f, 2.3f, 0.06f);
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = label.AddComponent<TextMesh>();
            tm.text = text.ToUpperInvariant();
            tm.font = Fonts.Display;
            tm.fontSize = 64;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.1f, 0.12f);
            if (Fonts.Display != null) label.GetComponent<MeshRenderer>().sharedMaterial = Fonts.Display.material;
        }

        private static void Part(Transform parent, Vector3 pos, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            ComicMaterials.Apply(go.GetComponent<Renderer>(), c, Color.white, Color.white);
        }

        // ------------------------------------------------------------------ props

        /// <summary>
        /// Drawn with the scenery, instanced: the plants, every version handing over smoothly, and the ranch fence's bays,
        /// laid end to end since 16 Dec 2026 (LevelKit.Fences: 2,070 along page 4, 50 to a 100 m chunk), which as a
        /// GameObject apiece cost a renderer each.
        /// </summary>
        private static bool Instanced(string model) =>
            model.StartsWith("tree_") || model == "bush" || model == "corn_patch" || model == "verge_grass" || model == "prairie_grass" || Saguaro.Is(model) || Palm.Is(model) ||
            Verges.IsShort(model) || model == "fence_segment";

        /// <summary>
        /// The level's plants for the scenery, where SpawnProp would have stood them: none on a farm's lawn, drive or
        /// yard; the soft ones thinned on the lower tiers as before.
        /// </summary>
        private List<(ScenePiece, int)> PlantProps(System.Func<float, float, float> ground)
        {
            var list = new List<(ScenePiece, int)>();
            int tier = GraphicsTier.Current < 0 ? GraphicsTier.High : GraphicsTier.Current;
            for (int i = 0; i < _def.Props.Count; i++)
            {
                var p = _def.Props[i];
                if (!Instanced(p.Model)) continue;
                var path = _def.Track.Paths[p.Path];
                var w = path.WorldAt(p.S, p.D);
                _plantProps[i] = new Vector3(w.X, ground(w.X, w.Z), w.Z);
                bool soft = !p.Collides && (p.Model == "corn_patch" || p.Model == "bush");
                if (soft && (tier == GraphicsTier.Low || (tier == GraphicsTier.Medium && (i % 2 == 1 || Mathf.Abs(p.D) > 36f)))) continue;
                if (soft && _land.Cleared(w.X, w.Z)) continue;
                list.Add((new ScenePiece(p.Model, w.X, w.Z, path.Sample(p.S).Yaw * Mathf.Rad2Deg + p.YawDeg, p.Scale), i));
            }
            return list;
        }

        private void SpawnProp(int i, Transform parent)
        {
            if (_plantProps.ContainsKey(i)) return;      // drawn with the scenery
            var p = _def.Props[i];
            if (p.Model == "words") { PaintWords(p, parent); return; }
            if (p.Collides && PropCatalog.TryGet(p.Model, out _) && !_obstacleByPlacement.ContainsKey(i) && _sim != null)
                return; // already broken before a restart
            // Thin out soft scenery on lower graphics tiers.
            if (!p.Collides && (p.Model == "corn_patch" || p.Model == "bush"))
            {
                int tier = GraphicsTier.Current;
                if (tier == 0) return;
                if (tier == 1 && (i % 2 == 1 || Mathf.Abs(p.D) > 36f)) return;
            }
            var path = _def.Track.Paths[p.Path];
            var f = path.Sample(p.S);
            var w = path.WorldAt(p.S, p.D);
            // No corn or bush on a farm's lawn, drive or yard (the scenery's farms by the highway, Farmstead).
            if (!p.Collides && (p.Model == "corn_patch" || p.Model == "bush") && _land.Cleared(w.X, w.Z)) return;
            float y = float.IsNaN(p.Y) ? _def.Track.PropGround(new N.Vector2(w.X, w.Z), _land.Height) : p.Y;
            string kit = ModelLibrary.KitOf(p.Model);
            var go = ModelLibrary.Spawn(kit, p.Model, parent, ModelLibrary.FootprintSize(p.Model));
            // Turned to the road, leant along it about its right (PitchDeg: page 9's pier down the ramp), then its own turn.
            go.transform.SetPositionAndRotation(new Vector3(w.X, y, w.Z),
                Quaternion.Euler(0f, f.Yaw * Mathf.Rad2Deg, 0f) * Quaternion.Euler(p.PitchDeg, 0f, 0f) * Quaternion.Euler(0f, p.YawDeg, 0f));
            go.transform.localScale = Vector3.one * p.Scale;
            if (kit == "cars")
            {
                var spec = VehicleCatalog.Exists(p.Model) ? VehicleCatalog.Get(p.Model) : null;
                Color paint = spec != null ? Color.Lerp(Palette.Hex(spec.PaintHex), new Color(0.45f, 0.4f, 0.36f), 0.45f) : new Color(0.5f, 0.32f, 0.22f);
                ModelLibrary.Paint(go, paint, Color.white, Color.white, 0.2f);
                ModelLibrary.HideSwaps(go.transform);
            }
            var rotor = ModelLibrary.Find(go.transform, "Rotor");
            var (motion, rate) = SceneryView.MotionOf(p.Model);
            if (rotor != null && motion != 0) _rotors.Add((rotor, rotor.localRotation, motion, rate, (i * 0.618f) % 1f));
            if (p.Model == "radio_tower") foreach (var r in go.GetComponentsInChildren<Renderer>()) _blinkers.Add(r);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                // Low clutter doesn't need to cast shadows; buildings and big props do.
                bool big = ModelLibrary.SizeOf(kit, p.Model, ModelLibrary.FootprintSize(p.Model)).y > 2.5f || kit == "cars";
                r.shadowCastingMode = big ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _propObjects[i] = go;
        }

        private void UpdateObstacles()
        {
            if (_sim == null) return;
            // The level's plants are drawn with the scenery: a tree knocked down is hidden there.
            foreach (var kv in _obstacleByPlacement)
            {
                if (!kv.Value.Broken || !_plantProps.TryGetValue(kv.Key, out var at) || !_brokenShown.Add(kv.Key)) continue;
                OnDebris?.Invoke(at + Vector3.up, "KRAK");
                _scenery?.Hide(kv.Key);
            }
            foreach (var kv in _propObjects)
            {
                if (kv.Value == null || !_obstacleByPlacement.TryGetValue(kv.Key, out var o)) continue;
                if (o.Broken)
                {
                    if (_brokenShown.Add(kv.Key))
                    {
                        OnDebris?.Invoke(kv.Value.transform.position + Vector3.up, o.Kind == ObstacleKind.Roadblock ? "KRA-SSH" : "KRAK");
                        kv.Value.SetActive(false);
                    }
                    continue;
                }
                if (o.Body != null)
                {
                    kv.Value.transform.SetPositionAndRotation(new Vector3(o.Center.X, o.GroundY, o.Center.Y), Quaternion.Euler(0f, o.Yaw * Mathf.Rad2Deg + _def.Props[kv.Key].YawDeg * 0f, 0f));
                }
            }

            // Things the simulation spawned: abandoned cars to salvage, boss barrels, the car you left.
            foreach (var o in _sim.Obstacles)
            {
                if (o.Placement >= 0) continue;
                _dynamic.TryGetValue(o.Id, out var go);
                if (o.Broken)
                {
                    if (go != null && go.activeSelf)
                    {
                        if (o.Kind == ObstacleKind.Barrel) OnDebris?.Invoke(go.transform.position + Vector3.up * 0.5f, "BOOM");
                        go.SetActive(false);
                    }
                    continue;
                }
                if (Mathf.Abs(o.MainS - (_sim.Player.Loc.MainS)) > BuildAhead) continue;
                if (go == null)
                {
                    string kit = ModelLibrary.KitOf(o.Model);
                    go = ModelLibrary.Spawn(kit, o.Model, _root, new Vector3(o.HalfX * 2f, o.Height, o.HalfZ * 2f));
                    if (kit == "cars" && VehicleCatalog.Exists(o.Model))
                    {
                        var spec = VehicleCatalog.Get(o.Model);
                        float fade = o.Tag != null && o.Tag.StartsWith("salvage") ? 0.3f : 0f;
                        ModelLibrary.Paint(go, Color.Lerp(Palette.Hex(spec.PaintHex), new Color(0.5f, 0.46f, 0.4f), fade), Color.white, Color.white, 0.3f);
                    }
                    if (o.Kind == ObstacleKind.Barrel) ModelLibrary.Paint(go, new Color(0.75f, 0.25f, 0.15f), Color.white, Color.white);
                    _dynamic[o.Id] = go;
                }
                go.transform.SetPositionAndRotation(new Vector3(o.Center.X, o.GroundY, o.Center.Y), Quaternion.Euler(0f, o.Yaw * Mathf.Rad2Deg, 0f));
            }
        }

        public void Clear()
        {
            foreach (var c in new List<int>(_chunks.Keys)) DestroyChunk(c);
            _terrain?.Clear();
            foreach (var kv in _dynamic) if (kv.Value != null) Destroy(kv.Value);
            _dynamic.Clear();
        }
    }
}
