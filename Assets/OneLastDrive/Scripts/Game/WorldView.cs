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

        private LevelDef _def;
        private LevelSim _sim;
        private LookPreset _look;
        private readonly Dictionary<int, GameObject> _chunks = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, List<int>> _propsByChunk = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, GameObject> _propObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, Obstacle> _obstacleByPlacement = new Dictionary<int, Obstacle>();
        private readonly Dictionary<int, GameObject> _dynamic = new Dictionary<int, GameObject>();
        private readonly List<Transform> _rotors = new List<Transform>();
        private readonly List<Renderer> _blinkers = new List<Renderer>();
        private readonly HashSet<int> _brokenShown = new HashSet<int>();
        private GameObject _farPlane;
        private Transform _root;

        public System.Action<Vector3, string> OnDebris; // position, word

        public void Init(LevelDef def, LookPreset look)
        {
            _def = def;
            _look = look;
            _root = new GameObject("World").transform;
            _root.SetParent(transform, false);
            for (int i = 0; i < def.Props.Count; i++)
            {
                var p = def.Props[i];
                float ms = def.Track.Paths[p.Path].MainSAt(p.S);
                int c = Mathf.FloorToInt(ms / ChunkLength);
                if (!_propsByChunk.TryGetValue(c, out var list)) _propsByChunk[c] = list = new List<int>();
                list.Add(i);
            }
            BuildFarPlane();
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

            // Drop chunks out of range.
            var drop = new List<int>();
            foreach (var kv in _chunks) if (kv.Key < first - 1 || kv.Key > last + 1) drop.Add(kv.Key);
            foreach (int c in drop) DestroyChunk(c);

            // Build the nearest missing chunk (one per frame).
            int playerChunk = Mathf.FloorToInt(playerMainS / ChunkLength);
            int span = Mathf.Max(last - playerChunk, playerChunk - first);
            for (int k = 0; k <= span; k++)
            {
                int ahead = playerChunk + k, behind = playerChunk - k;
                if (ahead >= first && ahead <= last && !_chunks.ContainsKey(ahead)) { BuildChunk(ahead); break; }
                if (k > 0 && behind >= first && behind <= last && !_chunks.ContainsKey(behind)) { BuildChunk(behind); break; }
            }

            if (_farPlane != null)
            {
                float y = Conv.V(_def.Track.Main.Sample(Mathf.Clamp(playerMainS, 0f, _def.Track.Main.Length)).Position).y - 4f;
                _farPlane.transform.position = new Vector3(Mathf.Round(cameraPos.x / 50f) * 50f, y, Mathf.Round(cameraPos.z / 50f) * 50f);
            }

            float t = Time.time;
            foreach (var r in _rotors) if (r != null) r.localRotation = Quaternion.Euler(0f, 0f, t * 70f);
            foreach (var r in _blinkers) if (r != null) ComicMaterials.Apply(r, Color.white, Color.white, Color.white, Mathf.Sin(t * 3f) > 0f ? 2.5f : 0.15f);

            UpdateObstacles();
        }

        public void BuildAround(float mainS)
        {
            int first = Mathf.Max(0, Mathf.FloorToInt((mainS - KeepBehind) / ChunkLength));
            int last = Mathf.Min(Mathf.FloorToInt(_def.Track.Main.Length / ChunkLength), Mathf.FloorToInt((mainS + 400f) / ChunkLength));
            for (int c = first; c <= last; c++) if (!_chunks.ContainsKey(c)) BuildChunk(c);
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
            _rotors.RemoveAll(r => r == null);
            _blinkers.RemoveAll(r => r == null);
        }

        private void BuildChunk(int c)
        {
            var go = new GameObject("Chunk " + c);
            go.transform.SetParent(_root, false);
            _chunks[c] = go;
            float s0 = c * ChunkLength, s1 = Mathf.Min((c + 1) * ChunkLength, _def.Track.Main.Length);

            var road = new MeshBuilder();
            var lines = new MeshBuilder();
            BuildRoad(_def.Track.Main, s0, s1, road, lines, true);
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
                if (a >= 0f) BuildRoad(det, Mathf.Max(0f, a - 2f), Mathf.Min(det.Length, b + 2f), road, lines, false);
            }
            AddMesh(go, "Road", road);
            AddMesh(go, "Lines", lines);

            var terrain = new MeshBuilder();
            BuildTerrain(s0, s1, terrain);
            AddMesh(go, "Terrain", terrain);

            var ramps = new MeshBuilder();
            foreach (var r in _def.Track.Ramps)
            {
                float ms = _def.Track.Paths[r.Path].MainSAt(r.S);
                if (ms >= s0 && ms < s1) BuildRamp(r, ramps);
            }
            AddMesh(go, "Ramps", ramps);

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

        private static readonly Vector2 CellFlat = new Vector2(0, 0), CellAsphalt = new Vector2(0, 1), CellDirt = new Vector2(1, 1),
                                        CellGrass = new Vector2(2, 1), CellWood = new Vector2(3, 0);

        private void AddMesh(GameObject parent, string name, MeshBuilder b)
        {
            if (b.V.Count == 0) return;
            var mesh = new Mesh { name = "OLD_" + name };
            if (b.V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(b.V);
            mesh.SetColors(b.C);
            mesh.SetUVs(0, b.UV);
            var part = new List<Vector2>(b.V.Count);
            for (int i = 0; i < b.V.Count; i++) part.Add(Vector2.zero);
            mesh.SetUVs(1, part);
            mesh.SetTriangles(b.T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            ComicMaterials.ApplyDefault(mr);
            mr.receiveShadows = true;
            mr.shadowCastingMode = name == "Ramps" ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildRoad(RoadPath path, float s0, float s1, MeshBuilder road, MeshBuilder lines, bool isMain)
        {
            float step = 2f;
            float hw = path.HalfWidth, sh = path.Shoulder;
            float lift = isMain ? 0f : 0.04f;
            Color asphalt = path.PaveSurface == Surface.Shoulder ? _look.Shoulder : _look.Asphalt;
            Color shoulder = _look.Shoulder;
            Color dirt = Color.Lerp(_look.Dirt, _look.Shoulder, 0.4f);
            for (float s = s0; s < s1 - 0.01f; s += step)
            {
                float sb = Mathf.Min(s + step, s1);
                Vector3 W(float ss, float d, float up = 0f) => Conv.V(path.WorldAt(ss, d, lift + up));
                // Asphalt (two halves so the vertex colours can wear toward the edges).
                road.Quad(W(s, -hw), W(s, 0f), W(sb, 0f), W(sb, -hw), asphalt * 0.94f, asphalt, asphalt, asphalt * 0.94f, CellAsphalt);
                road.Quad(W(s, 0f), W(s, hw), W(sb, hw), W(sb, 0f), asphalt, asphalt * 0.94f, asphalt * 0.94f, asphalt, CellAsphalt);
                // Gravel shoulders, sloping a touch into the verge.
                road.Quad(W(s, -hw - sh, -0.04f), W(s, -hw), W(sb, -hw), W(sb, -hw - sh, -0.04f), dirt, shoulder, shoulder, dirt, CellDirt);
                road.Quad(W(s, hw), W(s, hw + sh, -0.04f), W(sb, hw + sh, -0.04f), W(sb, hw), shoulder, dirt, dirt, shoulder, CellDirt);

                if (path.PaveSurface != Surface.Asphalt) continue;
                // Edge lines (white) and the dashed centre line (yellow) on two-lane roads.
                Color white = new Color(0.92f, 0.9f, 0.84f);
                float lw = 0.14f, edge = hw - 0.3f;
                lines.Quad(W(s, -edge - lw, 0.015f), W(s, -edge, 0.015f), W(sb, -edge, 0.015f), W(sb, -edge - lw, 0.015f), white, white, white, white, CellFlat);
                lines.Quad(W(s, edge, 0.015f), W(s, edge + lw, 0.015f), W(sb, edge + lw, 0.015f), W(sb, edge, 0.015f), white, white, white, white, CellFlat);
                if (isMain && path.Lanes >= 2 && Mathf.Repeat(s, 9f) < 3.5f)
                    lines.Quad(W(s, -0.09f, 0.016f), W(s, 0.09f, 0.016f), W(sb, 0.09f, 0.016f), W(sb, -0.09f, 0.016f), _look.LaneLine, _look.LaneLine, _look.LaneLine, _look.LaneLine, CellFlat);
            }
        }

        private static readonly float[] TerrainD = { 0f, 1f, 3f, 6f, 10f, 16f, 24f, 34f, 48f, 66f, 90f, 120f, 160f };

        private void BuildTerrain(float s0, float s1, MeshBuilder b)
        {
            var main = _def.Track.Main;
            var track = _def.Track;
            float edge = main.HalfWidth + main.Shoulder;
            float step = 4f;
            int rows = Mathf.CeilToInt((s1 - s0) / step) + 1;
            int cols = TerrainD.Length;
            var grid = new Vector3[rows, cols * 2];
            var col = new Color[rows, cols * 2];
            var loc = default(TrackLocation);
            for (int r = 0; r < rows; r++)
            {
                float s = Mathf.Min(s0 + r * step, s1);
                for (int k = 0; k < cols * 2; k++)
                {
                    int ci = k < cols ? cols - 1 - k : k - cols;
                    float sign = k < cols ? -1f : 1f;
                    float d = sign * (edge + TerrainD[ci]);
                    var w = main.WorldAt(s, d);
                    var p2 = new N.Vector2(w.X, w.Z);
                    loc = track.Locate(p2, loc);
                    float h = track.TerrainHeight(p2, loc);
                    if (ci == 0) h = w.Y - 0.08f;
                    grid[r, k] = new Vector3(w.X, h, w.Z);
                    float n = Mathf.PerlinNoise(w.X * 0.03f + 100f, w.Z * 0.03f);
                    float far = Mathf.InverseLerp(30f, 160f, TerrainD[ci]);
                    Color baseC = Color.Lerp(_look.Grass, _look.Dirt, Mathf.SmoothStep(0.35f, 0.75f, n) * 0.7f);
                    if (ci < 2) baseC = Color.Lerp(_look.Dirt, baseC, 0.4f);
                    baseC = Color.Lerp(baseC, _look.FogColor, far * 0.25f) * (0.92f + 0.08f * n);
                    col[r, k] = baseC;
                }
            }
            for (int r = 0; r < rows - 1; r++)
                for (int k = 0; k < cols * 2 - 1; k++)
                {
                    if (k == cols - 1) continue; // the road sits between the two halves
                    b.Quad(grid[r, k], grid[r, k + 1], grid[r + 1, k + 1], grid[r + 1, k], col[r, k], col[r, k + 1], col[r + 1, k + 1], col[r + 1, k], CellGrass);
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

        private void BuildFarPlane()
        {
            _farPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(_farPlane.GetComponent<Collider>());
            _farPlane.name = "FarGround";
            _farPlane.transform.SetParent(transform, false);
            _farPlane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _farPlane.transform.localScale = new Vector3(6000f, 6000f, 1f);
            var r = _farPlane.GetComponent<Renderer>();
            r.sharedMaterial = ComicMaterials.Unlit(Color.Lerp(_look.Grass, _look.FogColor, 0.55f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ------------------------------------------------------------------ props

        private void SpawnProp(int i, Transform parent)
        {
            var p = _def.Props[i];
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
            var p2 = new N.Vector2(w.X, w.Z);
            var loc = _def.Track.Locate(p2, default);
            float y = _def.Track.TerrainHeight(p2, loc);
            if (loc.Valid && Mathf.Abs(loc.D) <= _def.Track.Paths[loc.Path].HalfWidth + _def.Track.Paths[loc.Path].Shoulder) y = _def.Track.GroundHeight(p2, loc);
            string kit = ModelLibrary.KitOf(p.Model);
            var go = ModelLibrary.Spawn(kit, p.Model, parent, ModelLibrary.FootprintSize(p.Model));
            go.transform.SetPositionAndRotation(new Vector3(w.X, y, w.Z), Quaternion.Euler(0f, (f.Yaw * Mathf.Rad2Deg) + p.YawDeg, 0f));
            go.transform.localScale = Vector3.one * p.Scale;
            if (kit == "cars")
            {
                var spec = VehicleCatalog.Exists(p.Model) ? VehicleCatalog.Get(p.Model) : null;
                Color paint = spec != null ? Color.Lerp(Palette.Hex(spec.PaintHex), new Color(0.45f, 0.4f, 0.36f), 0.45f) : new Color(0.5f, 0.32f, 0.22f);
                ModelLibrary.Paint(go, paint, Color.white, Color.white, 0.2f);
                ModelLibrary.HideSwaps(go.transform);
            }
            var rotor = ModelLibrary.Find(go.transform, "Rotor");
            if (rotor != null) _rotors.Add(rotor);
            if (p.Model == "radio_tower") foreach (var r in go.GetComponentsInChildren<Renderer>()) _blinkers.Add(r);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                // Low clutter doesn't need to cast shadows; buildings and big props do.
                bool big = ModelLibrary.FootprintSize(p.Model).y > 2.5f || kit == "cars";
                r.shadowCastingMode = big ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _propObjects[i] = go;
        }

        private void UpdateObstacles()
        {
            if (_sim == null) return;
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
            foreach (var kv in _dynamic) if (kv.Value != null) Destroy(kv.Value);
            _dynamic.Clear();
        }
    }
}
