using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;
using N = System.Numerics;

namespace OneLastDrive.Game
{
    /// <summary>
    /// ComicGround's globals: the land's survey grid, its crop table and its colours (ComicGroundPaint.cginc), so the
    /// shader paints the same fields <see cref="Landscape.FieldAt"/> lays out.
    /// </summary>
    public static class LandPainter
    {
        private static readonly int GridId = Shader.PropertyToID("_OLD_LandGrid");
        private static readonly int UpToId = Shader.PropertyToID("_OLD_CropUpTo");
        private static readonly int BaseId = Shader.PropertyToID("_OLD_CropBase");
        private static readonly int RowId = Shader.PropertyToID("_OLD_CropRow");
        private static readonly int VergeId = Shader.PropertyToID("_OLD_LandVerge");
        private static readonly int GravelId = Shader.PropertyToID("_OLD_LandGravel");
        private static readonly int MarginId = Shader.PropertyToID("_OLD_LandMargin");
        private static readonly int LawnId = Shader.PropertyToID("_OLD_LandLawn");
        private static readonly int LotId = Shader.PropertyToID("_OLD_LandLot");
        private static readonly int WildId = Shader.PropertyToID("_OLD_LandWild");
        private static readonly int DetailId = Shader.PropertyToID("_OLD_LandDetail");
        private static readonly int SandId = Shader.PropertyToID("_OLD_LandSand");
        private static readonly int FrontageId = Shader.PropertyToID("_OLD_Frontage");
        private static readonly int ChannelId = Shader.PropertyToID("_OLD_Channel");
        private static readonly int ChannelBankId = Shader.PropertyToID("_OLD_ChannelBank");
        private static readonly int CapId = Shader.PropertyToID("_OLD_LandCap");
        private static readonly int WashId = Shader.PropertyToID("_OLD_LandWash");

        public static void Bind(Landscape land, LandColors c, int tier, bool night)
        {
            Shader.SetGlobalVector(GridId, new Vector4(land.Cos, land.Sin, Landscape.Section, land.Def.Seed));
            var table = Landscape.CropTable(land.Def);
            var upTo = new Vector4[8];
            var bases = new Vector4[8];
            var rows = new Vector4[8];
            var photos = new Vector4[8];
            for (int i = 0; i < 8; i++)
            {
                int t = Mathf.Min(i, table.Length - 1);
                int crop = (int)table[t].crop;
                // The last real entry takes whatever rounding leaves over; the unused ones are never reached.
                upTo[i] = new Vector4(i < table.Length - 1 ? table[i].upTo : (i == table.Length - 1 ? 1.5f : 2f), 0f, 0f, 0f);
                bases[i] = ComicMaterials.Linear(WithA(c.CropBase[crop], c.RowSpacing[crop]));
                rows[i] = ComicMaterials.Linear(WithA(c.CropRow[crop], c.Mottle[crop]));
                photos[i] = new Vector4(GroundPlan.ForCrop(table[t].crop, land.Def.Style), Crops.Stands(table[t].crop, land.Def.Style), 0f, 0f);
            }
            GroundPhotos.Bind(land.Def.Style, photos);
            Shader.SetGlobalVectorArray(UpToId, upTo);
            Shader.SetGlobalVectorArray(BaseId, bases);
            Shader.SetGlobalVectorArray(RowId, rows);
            // Linear, as every global colour has to be (ComicMaterials.Linear); alpha can carry a number.
            ComicMaterials.SetGlobalLinear(VergeId, WithA(c.Verge, c.VergeMottle));
            ComicMaterials.SetGlobalLinear(GravelId, WithA(c.Gravel, Landscape.FarmRoadHalf));
            ComicMaterials.SetGlobalLinear(MarginId, c.Margin);
            ComicMaterials.SetGlobalLinear(LawnId, c.Lawn);
            // Alpha: 1 on a page with a city, whose streets the shader lays on its town ground (OLD_PaintCity).
            ComicMaterials.SetGlobalLinear(LotId, WithA(c.Lot, land.Def.CityTo > land.Def.CityFrom ? 1f : 0f));
            // Alpha: 1 where the rough ground is rock and scrub country, 0 where it is a farm country river's banks.
            ComicMaterials.SetGlobalLinear(WildId, WithA(c.Wild, land.WildScrub ? 1f : 0f));
            // The sea's beach (RiverDef.Sea): its sand, and in alpha the water's level (none: far below everything).
            var sea = land.Def.Rivers.Find(r => r.Sea);
            ComicMaterials.SetGlobalLinear(SandId, WithA(c.Sand, sea != null ? sea.Level : -1e4f));
            // The ground's close detail (rows, clods, grass) on every tier: the shader works it out either way, so off it
            // saved nothing and left the phone's ground one flat colour (owner, 29 Nov 2026: "The grass, soil ... Their
            // textures are very bad").
            // w: open land, no fields or farm roads (Landscape.Open): 1 the desert's bare ground, 2 the coast's grass.
            Shader.SetGlobalVector(DetailId, new Vector4(1f, night ? 0.45f : 1f, 1f, land.OpenKind));
            var f = land.Frontage();
            Shader.SetGlobalVector(FrontageId, new Vector4(f.X, f.Y, f.Z, f.W));
            var ch = land.Channel();     // a concrete channel the road runs down (page 9's river), and its banks
            var cb = land.ChannelBank();
            Shader.SetGlobalVector(ChannelId, new Vector4(ch.X, ch.Y, ch.Z, ch.W));
            Shader.SetGlobalVector(ChannelBankId, new Vector4(cb.X, cb.Y, cb.Z, cb.W));
            var cap = land.Cap();        // an escarpment's cap rock (page 6's caprock)
            Shader.SetGlobalVector(CapId, new Vector4(cap.X, cap.Y, cap.Z, cap.W));
            var wash = land.WashParams();  // the desert's dry washes (pages 7 and 8)
            Shader.SetGlobalVector(WashId, new Vector4(wash.X, wash.Y, wash.Z, wash.W));
        }

        private static Color WithA(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>
        /// The colour of the ground at a point without the shader's detail: the vertex colour ComicToon shows if
        /// ComicGround can't run, so the land still reads as fields.
        /// </summary>
        public static Color Fallback(Landscape land, LandColors c, float x, float z, N.Vector4 mask)
        {
            var f = land.FieldAt(x, z);
            int crop = (int)f.Crop;
            Color col = Color.Lerp(c.CropBase[crop], c.CropRow[crop], c.RowSpacing[crop] > 0f ? 0.5f : 0.2f) * (0.93f + 0.12f * f.Id);
            if (f.EdgeDist < 2.6f) col = c.Margin;
            if (f.RoadDist < Landscape.FarmRoadHalf + 2.5f) col = f.RoadDist < Landscape.FarmRoadHalf ? c.Gravel : c.Verge;
            col = Color.Lerp(col, c.Wild, mask.W);
            col = Color.Lerp(col, c.Lot, mask.Z);
            col = Color.Lerp(col, c.Lawn, mask.Y);
            col = Color.Lerp(col, Color.Lerp(c.Verge, c.Lot * 1.3f, mask.Z), mask.X);
            col.a = 1f;
            return col;
        }
    }

    /// <summary>Ground geometry (Core's <see cref="GroundData"/>) into a Unity mesh for ComicGround, and its object.</summary>
    public static class GroundMesh
    {
        // ComicToon (the fallback) reads the atlas through UV0: point every vertex at its plain white cell.
        private static readonly Vector2 FlatUv = new Vector2(1f / 16f, 1f - 1f / 16f);

        public static Mesh ToMesh(GroundData g, string name, Landscape land, LandColors colors)
        {
            int n = g.V.Count;
            var v = new List<Vector3>(n);
            var nrm = new List<Vector3>(n);
            var col = new List<Color32>(n);
            var uv0 = new List<Vector2>(n);
            var uv1 = new List<Vector2>(n);
            var mask = new List<Vector4>(n);
            var road = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                var p = g.V[i];
                var m = g.Mask[i];
                v.Add(new Vector3(p.X, p.Y, p.Z));
                nrm.Add(new Vector3(g.N[i].X, g.N[i].Y, g.N[i].Z));
                col.Add(LandPainter.Fallback(land, colors, p.X, p.Z, m));
                uv0.Add(FlatUv);
                uv1.Add(Vector2.zero);
                mask.Add(new Vector4(m.X, m.Y, m.Z, m.W));
                road.Add(new Vector2(g.Road[i].X, g.Road[i].Y));
            }
            var mesh = new Mesh { name = "OLD_" + name };
            if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetColors(col);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetUVs(2, mask);
            mesh.SetUVs(3, road);
            mesh.SetTriangles(g.T, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject Attach(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
    }

    /// <summary>
    /// The land to the horizon (after drive-2099's island, whose 8 m grid has no far detail; here the far tiles are
    /// coarse instead): streams <see cref="LandTiles"/> round the camera, a couple a frame, nearest first, keeping the
    /// old tiles up until the new ones over their ground are built.
    /// </summary>
    public sealed class LandTerrain
    {
        public float MaxDistance = 2600f;

        private readonly Landscape _land;
        private readonly LandColors _colors;
        private readonly LandTiles _tiles;
        private readonly Transform _root;
        private readonly Material _mat;
        private readonly Dictionary<long, GameObject> _built = new Dictionary<long, GameObject>();
        private readonly Dictionary<long, float> _lastWanted = new Dictionary<long, float>();
        private readonly List<long> _wanted = new List<long>();
        private readonly HashSet<long> _show = new HashSet<long>();
        private readonly List<long> _scratch = new List<long>();
        private Vector2 _lastCam = new Vector2(1e9f, 1e9f);

        public LandTerrain(Landscape land, LandColors colors, Transform parent, Material mat, float holeReach)
        {
            _land = land;
            _colors = colors;
            _mat = mat;
            _tiles = new LandTiles(land, holeReach);
            _root = new GameObject("Land").transform;
            _root.SetParent(parent, false);
        }

        /// <summary>Builds everything round a point at once (level start, checkpoint restart).</summary>
        public void BuildAround(Vector3 cam)
        {
            _lastCam = new Vector2(1e9f, 1e9f);
            Tick(cam, int.MaxValue);
        }

        public void Tick(Vector3 cam, int budget = 2)
        {
            var c = new Vector2(cam.x, cam.z);
            if ((c - _lastCam).sqrMagnitude > 64f)
            {
                _lastCam = c;
                _tiles.Collect(c.x, c.y, MaxDistance, _wanted);
            }
            int made = 0;
            float now = Time.time;
            foreach (long k in _wanted)
            {
                _lastWanted[k] = now;
                if (_built.ContainsKey(k) || made >= budget) continue;
                Build(k);
                made++;
            }

            // A wanted tile shows once built; until then, whatever built tiles cover its ground stay up.
            _show.Clear();
            foreach (long k in _wanted)
            {
                if (_built.ContainsKey(k)) { _show.Add(k); continue; }
                LandTiles.Decode(k, out int l, out int ix, out int iz);
                for (int up = 1; up <= l; up++)
                {
                    long a = LandTiles.Key(l - up, ix >> up, iz >> up);
                    if (_built.ContainsKey(a)) { _show.Add(a); break; }
                }
                foreach (var kv in _built)
                {
                    LandTiles.Decode(kv.Key, out int l2, out int jx, out int jz);
                    if (l2 > l && (jx >> (l2 - l)) == ix && (jz >> (l2 - l)) == iz) _show.Add(kv.Key);
                }
            }
            _scratch.Clear();
            foreach (var kv in _built)
            {
                bool on = _show.Contains(kv.Key);
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
                if (!on && _lastWanted.TryGetValue(kv.Key, out float t) && now - t > 4f) _scratch.Add(kv.Key);
            }
            foreach (long k in _scratch) Free(k);
        }

        public void Clear()
        {
            _scratch.Clear();
            _scratch.AddRange(_built.Keys);
            foreach (long k in _scratch) Free(k);
            _lastCam = new Vector2(1e9f, 1e9f);
        }

        private void Free(long k)
        {
            if (_built.TryGetValue(k, out var go) && go != null)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
                Object.Destroy(go);
            }
            _built.Remove(k);
            _lastWanted.Remove(k);
        }

        private void Build(long key)
        {
            LandTiles.Decode(key, out int level, out int ix, out int iz);
            string name = "Land " + level + "/" + ix + "/" + iz;
            var g = _tiles.Build(key);
            if (g.T.Count == 0)
            {
                // All under the strip beside the road: an empty marker, so it counts as built.
                var empty = new GameObject(name + " (under the road strip)");
                empty.transform.SetParent(_root, false);
                _built[key] = empty;
                return;
            }
            _built[key] = GroundMesh.Attach(_root, name, GroundMesh.ToMesh(g, "Land", _land, _colors), _mat);
        }
    }

    /// <summary>
    /// The horizon past the land's last tile: <see cref="HorizonPlan"/>'s three layers of silhouettes, each further and
    /// paler in the haze. They're drawn just after the sky, as part of it: rings 50 m round the camera, scaled to look
    /// kilometres off, so no far clip has to reach them and everything in the world draws over them.
    /// </summary>
    public sealed class Horizon
    {
        private const float Radius = 50f;
        private static readonly int ColorId = Shader.PropertyToID("_HorizonColor");
        private readonly GameObject _go;
        private readonly float _baseY;
        private readonly HorizonPlan.Layer[] _layers;
        private readonly Material[] _mats;

        public Horizon(Landscape land, LandColors colors, LookPreset look, Transform parent)
        {
            _baseY = land.BaseY;
            _go = new GameObject("Horizon");
            _go.transform.SetParent(parent, false);
            _layers = HorizonPlan.For(land.Def);
            _mats = new Material[_layers.Length];
            for (int li = 0; li < _layers.Length; li++)
            {
                var L = _layers[li];
                var go = new GameObject("Horizon " + Mathf.RoundToInt(L.Dist) + " m");
                go.transform.SetParent(_go.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = Ring(L);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _mats[li] = ComicMaterials.HorizonLayer(li, L.Kind, L.Haze, L.Dist, L.Cell);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            Recolour(colors);
            Camera.onPreCull += Centre;
        }

        /// <summary>
        /// Each silhouette's own colour (ComicHorizon lights it as the land it stands for, then hazes it), set again as
        /// the page's light changes (WorldView.ShiftLand).
        /// </summary>
        public void Recolour(LandColors colors)
        {
            for (int li = 0; li < _layers.Length; li++)
                _mats[li].SetVector(ColorId, ComicMaterials.Linear(colors.Silhouettes[Mathf.Min(_layers[li].Shade, colors.Silhouettes.Length - 1)]));
        }

        /// <summary>
        /// The rings round each camera as it draws, just before it culls: the chase camera, a comic panel's, a
        /// cutscene's, the checker's. (Placed by the drive round its own camera alone, another camera drew them
        /// off-centre: a panel's 10 m over it saw them sunk 11 degrees (LEARNINGS G69); the checker's views 6 m round the
        /// car on side-on page 5, whose camera rides a rail some 20 to 40 m off, saw them hung over the land as a lilac
        /// curtain with sky under it (G130, 16 Dec 2026).)
        /// </summary>
        private void Centre(Camera c)
        {
            if (_go == null) { Camera.onPreCull -= Centre; return; }     // the page's world is gone
            var p = c.transform.position;
            // The land's base sits a little below the eye; the rings are scaled by Radius / distance, so it barely moves.
            _go.transform.position = new Vector3(p.x, p.y + (_baseY - p.y) * (Radius / 3500f), p.z);
        }

        private static Mesh Ring(HorizonPlan.Layer L)
        {
            int seg = HorizonPlan.Segments;
            float k = Radius / L.Dist;
            float step = Mathf.PI * 2f / seg * L.Dist;      // metres along the ring at its true distance, per segment
            var v = new List<Vector3>(seg * 4 + 2);
            var uv0 = new List<Vector2>(seg * 4 + 2);
            var uv1 = new List<Vector2>(seg * 4 + 2);
            var uv2 = new List<Vector4>(seg * 4 + 2);
            var faces = HorizonPlan.Faces(L);
            var t = new List<int>(seg * 12);
            // A city's buildings stand square: each sample's height held to the next, so the profile steps there.
            // (Joined sample to sample, every setback sloped and the towers drew as rounded bullets; preview, 14 Dec 2026.)
            bool square = L.Kind == 3;
            int cols = square ? seg * 2 : seg + 1;
            var open = new List<bool>(cols);                // no land in that column (HorizonPlan.Open: the sea)
            float H(int j) => Mathf.Max(L.Height[j], 0.5f);
            for (int c2 = 0; c2 < cols; c2++)
            {
                int i = square ? (c2 + 1) / 2 : c2;
                float az = i / (float)seg * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(az), 0f, Mathf.Cos(az));
                float top = square ? L.Height[c2 / 2] : L.Height[i];
                open.Add(top <= HorizonPlan.Open * 0.5f);
                top = Mathf.Max(top, 0.5f);
                float slope = square ? 0f : (H(Mathf.Min(seg, i + 1)) - H(Mathf.Max(0, i - 1))) / (step * ((i > 0 && i < seg) ? 2f : 1f));
                v.Add(dir * Radius + Vector3.up * (top * k));
                v.Add(dir * Radius + Vector3.down * (60f * k));
                uv0.Add(new Vector2(i / (float)seg, top));
                uv0.Add(new Vector2(i / (float)seg, -60f));
                uv1.Add(new Vector2(top, slope));
                uv1.Add(new Vector2(top, slope));
                var f = faces[i];
                uv2.Add(new Vector4(f.X, f.Y, f.Z, f.W));
                uv2.Add(new Vector4(f.X, f.Y, f.Z, f.W));
            }
            for (int i = 0; i < cols - 1; i++)
            {
                if (open[i] || open[i + 1]) continue;
                int a = i * 2, b = a + 1, cc = a + 2, d = a + 3;
                t.Add(a); t.Add(cc); t.Add(b);
                t.Add(b); t.Add(cc); t.Add(d);
            }
            var m = new Mesh { name = "OLD_Horizon" };
            m.SetVertices(v);
            m.SetUVs(0, uv0);
            m.SetUVs(1, uv1);
            m.SetUVs(2, uv2);
            m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * (Radius * 2f + 10f));
            return m;
        }
    }
}
