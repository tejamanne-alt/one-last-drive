using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The ground the car has driven over off the road, for ComicFoliage to lay the plants there down: corn, verge
    /// grass and tufts crushed and stamped flat where the car went (owner, 30 Nov 2026: "Upon driving into corn field or
    /// grass, they should get crushed and stamped down"). A 128 m square map, half a metre a cell, follows the car (it
    /// shifts when the car nears its edge, forgetting what falls off); each frame off the road the car's footprint is
    /// pressed into it, and it stays pressed, as crushed corn does. The shader reads it as _OLD_TrampleMap over
    /// _OLD_TrampleArea (the map's corner x, z, one over its size, and 1 while there is a map).
    /// </summary>
    public static class Trample
    {
        private const int N = 256;
        private const float Cell = 0.5f;
        private static readonly int MapId = Shader.PropertyToID("_OLD_TrampleMap");
        private static readonly int AreaId = Shader.PropertyToID("_OLD_TrampleArea");

        private static Texture2D _map;
        private static byte[] _px;
        private static int _cx, _cz;     // the map's corner, in cells
        private static bool _dirty;

        /// <summary>A fresh, flat-free map round <paramref name="at"/> (a level's start).</summary>
        public static void Begin(Vector3 at)
        {
            if (_map == null)
            {
                _map = new Texture2D(N, N, TextureFormat.R8, false, true)
                {
                    name = "Trample", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
                };
                _px = new byte[N * N];
            }
            System.Array.Clear(_px, 0, _px.Length);
            _cx = Mathf.FloorToInt(at.x / Cell) - N / 2;
            _cz = Mathf.FloorToInt(at.z / Cell) - N / 2;
            _dirty = true;
            Flush();
        }

        /// <summary>No map (between levels, the menus): the plants stand.</summary>
        public static void End() => Shader.SetGlobalVector(AreaId, Vector4.zero);

        /// <summary>
        /// Presses a car's footprint into the map: <paramref name="halfWidth"/> by <paramref name="halfLength"/> metres
        /// about <paramref name="pos"/>, along <paramref name="forward"/>, its edge soft over half a metre.
        /// </summary>
        public static void Stamp(Vector3 pos, Vector3 forward, float halfWidth, float halfLength)
        {
            if (_px == null) return;
            Follow(pos);
            Vector2 f = new Vector2(forward.x, forward.z);
            if (f.sqrMagnitude < 1e-6f) return;
            f.Normalize();
            Vector2 r = new Vector2(f.y, -f.x);
            float reach = halfWidth + halfLength + 0.5f;
            int x0 = Mathf.FloorToInt((pos.x - reach) / Cell) - _cx, x1 = Mathf.CeilToInt((pos.x + reach) / Cell) - _cx;
            int z0 = Mathf.FloorToInt((pos.z - reach) / Cell) - _cz, z1 = Mathf.CeilToInt((pos.z + reach) / Cell) - _cz;
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(N - 1, z1); z++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++)
                {
                    float wx = (x + _cx + 0.5f) * Cell - pos.x, wz = (z + _cz + 0.5f) * Cell - pos.z;
                    float along = Mathf.Abs(wx * f.x + wz * f.y), across = Mathf.Abs(wx * r.x + wz * r.y);
                    float k = Mathf.Clamp01((halfLength - along) / 0.5f + 0.5f) * Mathf.Clamp01((halfWidth - across) / 0.5f + 0.5f);
                    byte v = (byte)(k * 255f);
                    int i = z * N + x;
                    if (v > _px[i]) { _px[i] = v; _dirty = true; }
                }
        }

        /// <summary>Sends this frame's pressing to the GPU (once a frame, after the stamps).</summary>
        public static void Flush()
        {
            if (_map == null || !_dirty) return;
            _map.SetPixelData(_px, 0);
            _map.Apply(false);
            _dirty = false;
            Shader.SetGlobalTexture(MapId, _map);
            Shader.SetGlobalVector(AreaId, new Vector4(_cx * Cell, _cz * Cell, 1f / (N * Cell), 1f));
        }

        /// <summary>Keeps the car in the map's middle half: shifts it by whole cells, dropping what falls off.</summary>
        private static void Follow(Vector3 pos)
        {
            int px = Mathf.FloorToInt(pos.x / Cell) - _cx, pz = Mathf.FloorToInt(pos.z / Cell) - _cz;
            if (px > N / 4 && px < N * 3 / 4 && pz > N / 4 && pz < N * 3 / 4) return;
            int dx = px - N / 2, dz = pz - N / 2;
            var moved = new byte[N * N];
            for (int z = 0; z < N; z++)
            {
                int sz = z + dz;
                if (sz < 0 || sz >= N) continue;
                for (int x = 0; x < N; x++)
                {
                    int sx = x + dx;
                    if (sx >= 0 && sx < N) moved[z * N + x] = _px[sz * N + sx];
                }
            }
            _px = moved;
            _cx += dx; _cz += dz;
            _dirty = true;
        }
    }
}
