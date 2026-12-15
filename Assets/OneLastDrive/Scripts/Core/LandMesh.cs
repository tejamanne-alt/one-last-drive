using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>Ground geometry as plain lists (the view turns it into meshes; the previews draw it as it is).</summary>
    public sealed class GroundData
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector4> Mask = new List<Vector4>();
        /// <summary>Per vertex, its place in the main road's metres: across from the centre line, along it. The strip
        /// beside the road (RoadStrip) and the land's tiles within 140 m of it have one; elsewhere <see cref="NoRoad"/>.
        /// The ground shader lays a town's curb, sidewalk, frontage and yards by it.</summary>
        public readonly List<Vector2> Road = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        /// <summary>No place on the road: further across than any road reaches.</summary>
        public static readonly Vector2 NoRoad = new Vector2(1e4f, 0f);

        public int Add(Vector3 p, Vector3 n, Vector4 mask) => Add(p, n, mask, NoRoad);

        public int Add(Vector3 p, Vector3 n, Vector4 mask, Vector2 road)
        {
            V.Add(p);
            N.Add(n);
            Mask.Add(mask);
            Road.Add(road);
            return V.Count - 1;
        }

        /// <summary>Normals from the triangles (area weighted), for geometry built without its own.</summary>
        public void ComputeNormals()
        {
            var acc = new Vector3[V.Count];
            for (int i = 0; i + 2 < T.Count; i += 3)
            {
                Vector3 a = V[T[i]], b = V[T[i + 1]], c = V[T[i + 2]];
                // Clockwise seen from above is the front (Unity): for (a, b, c) so wound, up is (b - a) x (c - a).
                Vector3 n = Vector3.Cross(b - a, c - a);
                acc[T[i]] += n; acc[T[i + 1]] += n; acc[T[i + 2]] += n;
            }
            for (int i = 0; i < V.Count; i++) N[i] = acc[i].LengthSquared() > 1e-12f ? Vector3.Normalize(acc[i]) : Vector3.UnitY;
        }
    }

    /// <summary>
    /// The land's tiles: a quadtree of squares round the camera, 64 m (4 m cells) near it and each size double the
    /// last further off, out to a reach; each tile a 16 x 16 grid with a skirt. Along the highway the near tiles leave
    /// a hole where the strip beside the road (<see cref="RoadStrip"/>) is drawn instead, and the coarse tiles are held
    /// below the road so their straight sides never stand over it. The view (LandTerrain) streams them.
    /// </summary>
    public sealed class LandTiles
    {
        public const int Cells = 16;
        public const float MinLeaf = 64f;
        public const float SplitK = 1.6f;
        public readonly float RootSize;
        public readonly Vector2 RootMin;
        public readonly int MaxLevel;
        private readonly Landscape _land;
        private readonly float _holeReach;
        private readonly Dictionary<long, bool> _steps = new Dictionary<long, bool>();   // a tile holds a cliff (Collect)

        public LandTiles(Landscape land, float holeReach, float maxReach = 3000f)
        {
            _land = land;
            _holeReach = holeReach;
            float span = MathX.Max(land.Max.X - land.Min.X, land.Max.Y - land.Min.Y) + 2f * (maxReach + 400f);
            RootSize = MinLeaf;
            MaxLevel = 0;
            while (RootSize < span) { RootSize *= 2f; MaxLevel++; }
            var mid = new Vector2((land.Min.X + land.Max.X) * 0.5f, (land.Min.Y + land.Max.Y) * 0.5f);
            RootMin = new Vector2((float)Math.Floor((mid.X - RootSize * 0.5f) / MinLeaf) * MinLeaf,
                                  (float)Math.Floor((mid.Y - RootSize * 0.5f) / MinLeaf) * MinLeaf);
        }

        public static long Key(int level, int ix, int iz) => ((long)level << 48) | ((long)ix << 24) | (long)iz;

        public static void Decode(long key, out int level, out int ix, out int iz)
        {
            level = (int)(key >> 48);
            ix = (int)((key >> 24) & 0xFFFFFF);
            iz = (int)(key & 0xFFFFFF);
        }

        public float SizeAt(int level) => RootSize / (1 << level);

        /// <summary>The tiles wanted for a camera at (x, z) out to <paramref name="reach"/>, nearest first.</summary>
        public void Collect(float x, float z, float reach, List<long> into)
        {
            into.Clear();
            Collect(0, 0, 0, new Vector2(x, z), reach, into);
            var c = new Vector2(x, z);
            into.Sort((a, b) => CenterDist(a, c).CompareTo(CenterDist(b, c)));
        }

        public float CenterDist(long k, Vector2 c)
        {
            Decode(k, out int l, out int ix, out int iz);
            float s = SizeAt(l);
            return Vector2.Distance(c, RootMin + new Vector2((ix + 0.5f) * s, (iz + 0.5f) * s));
        }

        private void Collect(int level, int ix, int iz, Vector2 c, float reach, List<long> into)
        {
            float size = SizeAt(level);
            float x0 = RootMin.X + ix * size, z0 = RootMin.Y + iz * size;
            float dx = MathX.Max(0f, MathX.Max(x0 - c.X, c.X - (x0 + size)));
            float dz = MathX.Max(0f, MathX.Max(z0 - c.Y, c.Y - (z0 + size)));
            float dist = MathX.Sqrt(dx * dx + dz * dz);
            if (dist > reach) return;
            // A canyon's walls and a desert mesa's cliffs are cut finer than their distance asks (Landscape.NearCanyon,
            // NearMesaCliff), so a vertex lies on each step's foot and on its rim (SnapToCliff): 4 m cells out to 320 m
            // (the canyon's), 8 m out to 800 m, 16 m out to 1.8 km. At 16 m cells the canyon's cliffs melted into humps
            // (14 Dec 2026); past 800 m, in 32 and 64 m cells, its walls and the buttes stood as striped tents (preview,
            // page 8 at 470 and 700 m, 15 Dec 2026). Asked once a tile, and only of one its distance leaves whole: asked
            // of every tile, the root's thousands of cells included, it took a millisecond each time the camera moved 8 m.
            bool split = dist < size * SplitK;
            float want = dist < 320f ? MinLeaf : dist < 800f ? 2f * MinLeaf : dist < 1800f ? 4f * MinLeaf : float.MaxValue;
            if (!split && level < MaxLevel && size > want)
            {
                long k = Key(level, ix, iz);
                if (!_steps.TryGetValue(k, out split))
                    _steps[k] = split = _land.NearCanyon(x0, z0, size) || (size > 2f * MinLeaf && _land.NearMesaCliff(x0, z0, size));
            }
            if (level < MaxLevel && split)
            {
                for (int b = 0; b < 2; b++)
                    for (int a = 0; a < 2; a++)
                        Collect(level + 1, ix * 2 + a, iz * 2 + b, c, reach, into);
                return;
            }
            into.Add(Key(level, ix, iz));
        }

        /// <summary>
        /// Behind the main road's start or past its end, where the strip (RoadStrip), square to the road from end to end,
        /// never reaches: no hole there. Past an end means that end is the road's nearest stretch (its first or last
        /// sample, <paramref name="mainS"/>) and the point lies beyond it. Until 14 Dec 2026 the hole ran 63 m round each
        /// end, and from page 5's side-on start the sky showed through it, with the cut tiles' skirts standing in it as a
        /// dark striped wall (owner: "the starting point background isn't realistic"). Then for a day the test was the
        /// end's plane alone, and page 5's road, which comes back east beside its way out, lost its hole along the whole
        /// way out: the land lay over the lanes wherever it rose above them (Unity tour4, page 5 at 1144 m).
        /// </summary>
        private bool PastEnds(float x, float z, float mainS)
        {
            var main = _land.Track.Main;
            RoadFrame a = main.Sample(0f), b = main.Sample(main.Length);
            return (mainS < 0.5f && (x - a.Position.X) * a.Tangent.X + (z - a.Position.Z) * a.Tangent.Y < 0f)
                || (mainS > main.Length - RoadIndex.Step - 0.5f && (x - b.Position.X) * b.Tangent.X + (z - b.Position.Z) * b.Tangent.Y > 0f);
        }

        /// <summary>
        /// A point's place in the main road's metres (across from its centre line, along it), as the strip beside the
        /// road (RoadStrip) has its own: the strip runs on 40 m past the tiles' hole, and where the two overlap they
        /// must paint the same. Until 15 Dec 2026 only the strip had one, and the ground shader's yards (OLD_PaintYard)
        /// drew where the strip lay uppermost and plain lawn where the tile did: page 9's back yards in wiggly blotches.
        /// Nearer another road, or past the main road's ends, it is off the road but keeps its s, so a cell that spans
        /// the change doesn't sweep s through zero.
        /// </summary>
        private Vector2 RoadPlace(float x, float z, RoadNear n)
        {
            if (!n.Found) return GroundData.NoRoad;
            if (n.Path != 0 || PastEnds(x, z, n.MainS)) return new Vector2(GroundData.NoRoad.X, n.MainS);
            RoadFrame f = _land.Track.Main.Sample(n.MainS);
            float dx = x - f.Position.X, dz = z - f.Position.Z;
            return new Vector2(dx * f.Right.X + dz * f.Right.Y, n.MainS + dx * f.Tangent.X + dz * f.Tangent.Y);
        }

        /// <summary>
        /// Puts back on the grid the vertices inside a tile that SnapToCliff moved, in any square the moves turned inside
        /// out (or nearly: a flat sliver is let be), until none is. The plain grid never folds, and the vertices on a
        /// tile's edge slide only along it by under half a cell, so the squares they share always come right.
        /// </summary>
        private static void Unfold(float[,] px, float[,] pz, bool[,] moved, float x0, float z0, float cell)
        {
            float Turn(int ai, int aj, int bi, int bj, int ci, int cj) =>
                (px[bi, bj] - px[ai, aj]) * (pz[ci, cj] - pz[ai, aj]) - (pz[bi, bj] - pz[ai, aj]) * (px[ci, cj] - px[ai, aj]);
            float sliver = -0.02f * cell * cell;
            for (bool changed = true; changed;)
            {
                changed = false;
                for (int j = 1; j <= Cells; j++)
                    for (int i = 1; i <= Cells; i++)
                    {
                        // Each of the square's four triangles, either diagonal, turning the grid's way round.
                        if (Turn(i, j, i + 1, j, i + 1, j + 1) >= sliver && Turn(i, j, i + 1, j + 1, i, j + 1) >= sliver &&
                            Turn(i, j, i + 1, j, i, j + 1) >= sliver && Turn(i + 1, j, i + 1, j + 1, i, j + 1) >= sliver) continue;
                        for (int b = 0; b < 2; b++)
                            for (int a = 0; a < 2; a++)
                            {
                                int vi = i + a, vj = j + b;
                                if (vi == 1 || vi == Cells + 1 || vj == 1 || vj == Cells + 1 || !moved[vi, vj]) continue;
                                px[vi, vj] = x0 + (vi - 1) * cell;
                                pz[vi, vj] = z0 + (vj - 1) * cell;
                                moved[vi, vj] = false;
                                changed = true;
                            }
                    }
            }
        }

        /// <summary>One tile's ground: its grid (with normals from a ring of extra samples, so neighbours match), its
        /// hole along the highway, and its skirt.</summary>
        public GroundData Build(long key)
        {
            Decode(key, out int level, out int ix, out int iz);
            float size = SizeAt(level);
            float cell = size / Cells;
            float x0 = RootMin.X + ix * size, z0 = RootMin.Y + iz * size;
            const int nb = Cells + 3;
            var h = new float[nb, nb];
            var masks = new Vector4[Cells + 1, Cells + 1];
            var road = new Vector2[Cells + 1, Cells + 1];
            var hole = new bool[Cells + 1, Cells + 1];
            var px = new float[nb, nb];
            var pz = new float[nb, nb];
            var faceN = new Vector3[nb, nb];   // a vertex on a cliff's face, foot or rim: the face's normal (else zero)
            var moved = new bool[nb, nb];
            bool fine = cell <= 4.5f;
            // Near a canyon or among the desert's mesas the grid's vertices on their cliffs are moved onto their feet and
            // rims, and lit as the face (Landscape.SnapToCliff). A vertex on the tile's edge (i or j of 1 or Cells + 1)
            // moves only along that edge, by this tile's own cell, so a neighbour of the same size moves it alike; where
            // a neighbour is finer or coarser the skirts close the slit.
            bool canyon = _land.NearCanyon(x0 - cell, z0 - cell, size + 2f * cell), snap = canyon || _land.Mesas;
            for (int j = 0; j < nb; j++)
                for (int i = 0; i < nb; i++)
                {
                    float x = x0 + (i - 1) * cell, z = z0 + (j - 1) * cell;
                    if (snap)
                    {
                        bool lockX = i == 1 || i == Cells + 1, lockZ = j == 1 || j == Cells + 1;
                        moved[i, j] = _land.SnapToCliff(ref x, ref z, cell, lockX, lockZ, out var fn);
                        faceN[i, j] = fn;
                    }
                    px[i, j] = x;
                    pz[i, j] = z;
                }
            if (snap) Unfold(px, pz, moved, x0, z0, cell);
            for (int j = 0; j < nb; j++)
                for (int i = 0; i < nb; i++)
                {
                    float x = px[i, j], z = pz[i, j];
                    var s = _land.Sample(x, z);
                    float y = s.Height;
                    // A coarse cell spanning the road is held under it, so its straight sides never stand over it.
                    if (!fine && s.Road.Found && s.Road.Dist < s.Road.Bounds + cell * 1.5f) y = MathX.Min(y, s.Road.Y - 0.3f - cell * 0.02f);
                    h[i, j] = y;
                    if (i >= 1 && j >= 1 && i <= Cells + 1 && j <= Cells + 1)
                    {
                        masks[i - 1, j - 1] = s.Mask;
                        road[i - 1, j - 1] = RoadPlace(x, z, s.Road);
                        hole[i - 1, j - 1] = fine && s.Road.Found && s.Road.Path == 0 && s.Road.Dist < _holeReach && !PastEnds(x, z, s.Road.MainS);
                    }
                }

            if (snap)
            {
                // A top narrower than two cells (a mesa's upper tier a kilometre off, in 32 or 64 m cells) stood on one
                // vertex as a pyramid, its cliffs' feet moved in round it (preview, page 8 at 900 m from the high camera,
                // 15 Dec 2026): a vertex standing a cliff (12 m) over both its neighbours one way across the grid is let
                // down to the higher of them, and the top rises again once the camera is near enough for finer tiles to
                // hold it. (Judged on the heights as sampled, the ring round the tile included, so a neighbour of the
                // same size judges the vertices they share alike.)
                var was = (float[,])h.Clone();
                for (int j = 1; j <= Cells + 1; j++)
                    for (int i = 1; i <= Cells + 1; i++)
                    {
                        float acrossX = MathX.Max(was[i - 1, j], was[i + 1, j]), acrossZ = MathX.Max(was[i, j - 1], was[i, j + 1]);
                        if (was[i, j] - acrossX > 12f) h[i, j] = MathX.Min(h[i, j], acrossX);
                        if (was[i, j] - acrossZ > 12f) h[i, j] = MathX.Min(h[i, j], acrossZ);
                    }
            }
            // A cliff's vertex is lit as its face where a grid edge steeper than 45 degrees joins it to a neighbour (the
            // steepest such), and so is a vertex left off the cliff but so joined to one of its vertices (a tile's corner
            // never moves, and one on a tile's edge moves only along it): lit as the ground, the ramp from it across the
            // cliff drew a pale streak down the face where a coarser tile met a finer one (preview, page 8 at 900 m, 15
            // Dec 2026). A cliff's vertex with no such edge (round a pyramid let down) is lit as the ground it is.
            Vector3 Lit(int i, int j)
            {
                var n = Vector3.Zero;
                float steep = 1f;
                for (int k = 0; snap && k < 4; k++)
                {
                    int u = i + (k == 0 ? 1 : k == 1 ? -1 : 0), w = j + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (u < 0 || w < 0 || u >= nb || w >= nb) continue;
                    var face = faceN[i, j] != Vector3.Zero ? faceN[i, j] : faceN[u, w];
                    if (face == Vector3.Zero) continue;
                    float run = MathX.Sqrt((px[u, w] - px[i, j]) * (px[u, w] - px[i, j]) + (pz[u, w] - pz[i, j]) * (pz[u, w] - pz[i, j]));
                    float rise = Math.Abs(h[u, w] - h[i, j]) / MathX.Max(run, 1e-3f);
                    if (rise > steep) { steep = rise; n = face; }
                }
                return n;
            }
            var g = new GroundData();
            var idx = new int[Cells + 1, Cells + 1];
            for (int j = 0; j <= Cells; j++)
                for (int i = 0; i <= Cells; i++)
                {
                    // (Across the neighbours on either side, as they stand: the grid's, or where a cliff moved them.)
                    var across = new Vector3(px[i + 2, j + 1] - px[i, j + 1], h[i + 2, j + 1] - h[i, j + 1], pz[i + 2, j + 1] - pz[i, j + 1]);
                    var down = new Vector3(px[i + 1, j + 2] - px[i + 1, j], h[i + 1, j + 2] - h[i + 1, j], pz[i + 1, j + 2] - pz[i + 1, j]);
                    var lit = Lit(i + 1, j + 1);
                    var n = lit != Vector3.Zero ? lit : Vector3.Normalize(Vector3.Cross(down, across));
                    idx[i, j] = g.Add(new Vector3(px[i + 1, j + 1], h[i + 1, j + 1], pz[i + 1, j + 1]), n, masks[i, j], road[i, j]);
                }
            for (int j = 0; j < Cells; j++)
                for (int i = 0; i < Cells; i++)
                {
                    if (hole[i, j] && hole[i + 1, j] && hole[i, j + 1] && hole[i + 1, j + 1]) continue;
                    int a = idx[i, j], b = idx[i + 1, j], c = idx[i + 1, j + 1], d = idx[i, j + 1];
                    // Each square split along its flatter diagonal, so a cliff's rim or foot running through it stays
                    // an edge (with the cliffs' vertices moved onto them, SnapToCliff) instead of being cut across.
                    if (snap && Math.Abs(g.V[a].Y - g.V[c].Y) > Math.Abs(g.V[b].Y - g.V[d].Y))
                    {
                        g.T.Add(a); g.T.Add(d); g.T.Add(b);
                        g.T.Add(b); g.T.Add(d); g.T.Add(c);
                        continue;
                    }
                    g.T.Add(a); g.T.Add(c); g.T.Add(b);
                    g.T.Add(a); g.T.Add(d); g.T.Add(c);
                }
            if (g.T.Count == 0) return g;

            // Skirts: each edge hangs a curtain down past where a coarser neighbour's edge could sag to, both windings,
            // as a crack can be seen from either side. On a canyon's cliffs half the cap rock's height: a coarser
            // neighbour's edge runs straight past the finer one's vertex on the foot or rim, metres off (a pale notch
            // up the cap rock where 4 m tiles met 8 m ones, page 8 at 3100 m, 15 Dec 2026); among mesas half their
            // lower cliff's.
            float drop = 1f + cell * 0.35f;
            if (canyon) drop = MathX.Max(drop, 12f);
            if (_land.Mesas) drop = MathX.Max(drop, 0.2f * _land.Def.ButteHeight);
            void Skirt(int i0, int j0, int di, int dj)
            {
                int prevTop = -1, prevBot = -1;
                for (int t = 0; t <= Cells; t++)
                {
                    int i = i0 + di * t, j = j0 + dj * t;
                    if (hole[i, j]) { prevTop = -1; continue; }
                    int top = idx[i, j];
                    int bot = g.Add(g.V[top] - new Vector3(0f, drop, 0f), g.N[top], g.Mask[top], g.Road[top]);
                    if (prevTop >= 0)
                    {
                        g.T.Add(prevTop); g.T.Add(top); g.T.Add(bot);
                        g.T.Add(prevTop); g.T.Add(bot); g.T.Add(prevBot);
                        g.T.Add(prevTop); g.T.Add(bot); g.T.Add(top);
                        g.T.Add(prevTop); g.T.Add(prevBot); g.T.Add(bot);
                    }
                    prevTop = top;
                    prevBot = bot;
                }
            }
            Skirt(0, 0, 1, 0);
            Skirt(0, Cells, 1, 0);
            Skirt(0, 0, 0, 1);
            Skirt(Cells, 0, 0, 1);
            return g;
        }
    }

    /// <summary>
    /// The strip of ground either side of the main road, following it, from the shoulder's edge out past where the
    /// land's tiles take over: inside the drivable corridor the simulation's own ground (so the wheels sit on what is
    /// drawn), beyond it the land's.
    /// </summary>
    public static class RoadStrip
    {
        // Across the strip, metres out from the shoulder's edge: fine near the road, coarse at its outer edge.
        public static readonly float[] Across = { 0f, 1f, 3f, 6f, 10f, 16f, 24f, 34f, 48f, 64f, 84f };
        public const float Step = 4f;

        public static GroundData Build(TrackNetwork track, Landscape land, float s0, float s1)
        {
            var main = track.Main;
            float edge = main.HalfWidth + main.Shoulder;
            int rows = (int)Math.Ceiling((s1 - s0) / Step) + 1;
            int cols = Across.Length;
            var g = new GroundData();
            var idx = new int[rows, cols * 2];
            var reach = new float[2];
            for (int r = 0; r < rows; r++)
            {
                float s = MathX.Min(s0 + r * Step, s1);
                // Out from the road on each side only as far as this stretch is the nearest: on the inside of a tight bend
                // the strip stops at the bend's centre, and where a switchback's other leg is nearer, which draws its own
                // ground from there (it ran on across the bend and the other leg, and laid land over the road; 30 Nov
                // 2026). The meeting point is found by halving, so the two strips meet there with no gap between.
                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? -1f : 1f;
                    reach[side] = Across[cols - 1];
                    for (int ci = 1; ci < cols; ci++)
                    {
                        if (!Owned(main, land, s, sign * (edge + Across[ci]))) continue;
                        float lo = Across[ci - 1], hi = Across[ci];
                        for (int it = 0; it < 7; it++)
                        {
                            float mid = 0.5f * (lo + hi);
                            if (Owned(main, land, s, sign * (edge + mid))) hi = mid; else lo = mid;
                        }
                        reach[side] = MathX.Min(Across[cols - 1], hi + 0.5f);   // half a metre over, so no sliver opens
                        break;
                    }
                }
                for (int k = 0; k < cols * 2; k++)
                {
                    int ci = k < cols ? cols - 1 - k : k - cols;
                    float sign = k < cols ? -1f : 1f;
                    // Past the meeting point: folded onto it. The edge tucks a quarter metre under the shoulder: the strip's
                    // rows are 4 m apart and the road's 2 m, so on the inside of a bend their chords part by up to 0.2 m
                    // (page 7's 14 m corners) and left a hairline of sky between them (30 Nov 2026).
                    float d = sign * (ci == 0 ? edge - 0.25f : edge + MathX.Min(Across[ci], reach[k < cols ? 0 : 1]));
                    var w = main.WorldAt(s, d);
                    var smp = land.Sample(w.X, w.Z);
                    // The road's edge, then the land as the tiles and the props have it (Landscape.Height: beside one
                    // stretch the simulation's own verge, between two climbing smoothly from one to the other).
                    // (On a bridge the land, all the way in: the strip's edge at the road hung a curtain from the deck.)
                    float y = ci == 0 && land.BridgeAt(s) == null ? w.Y - 0.08f : smp.Height;
                    idx[r, k] = g.Add(new Vector3(w.X, y, w.Z), Vector3.UnitY, smp.Mask, new Vector2(d, s));
                }
            }
            for (int r = 0; r < rows - 1; r++)
                for (int k = 0; k < cols * 2 - 1; k++)
                {
                    if (k == cols - 1) continue; // the road sits between the two halves
                    int a = idx[r, k], b = idx[r, k + 1], c = idx[r + 1, k + 1], d = idx[r + 1, k];
                    g.T.Add(a); g.T.Add(c); g.T.Add(b);
                    g.T.Add(a); g.T.Add(d); g.T.Add(c);
                }
            g.ComputeNormals();
            return g;
        }

        /// <summary>
        /// True when another stretch of the main road is nearer, by <see cref="Overlap"/>, to the point <paramref name="d"/>
        /// off s. Each strip runs that far past the meeting line, so the two overlap: through a tight S the rows fan
        /// out, and their ends zigzag by metres, which an overlap of half a metre left open in slivers (page 2's pump
        /// island, with the return leg 116 m off; 30 Nov 2026). Where they overlap, both are the same land.
        /// </summary>
        private static bool Owned(RoadPath main, Landscape land, float s, float d)
        {
            var w = main.WorldAt(s, d);
            var n = land.NearestRoad(w.X, w.Z, MathX.Abs(d) + 2f);
            return n.Found && n.Path == 0 && MathX.Abs(n.MainS - s) > 12f && n.Dist < MathX.Abs(d) - Overlap;
        }

        private const float Overlap = 3f;
    }
}

namespace OneLastDrive.Core
{
    /// <summary>
    /// The horizon's silhouettes, by style: three layers, each further and paler in the haze, as an illustrator would
    /// stack them. Illinois: tree lines and woodlots (the far towns' grain elevators and water towers are models, out
    /// on the land: Scenery's landmarks; cut into a ring 2 km off they came out as sloped green humps);
    /// Oklahoma: long swells, then red buttes and mesas. Heights in metres above the land's base by azimuth.
    /// </summary>
    public static class HorizonPlan
    {
        public struct Layer
        {
            public float Dist;      // how far off it stands, metres
            public float Haze;      // how far into the haze its colour goes, 0..1
            public int Shade;       // which of the style's silhouette colours, 0 near .. 2 far
            public int Kind;        // how ComicHorizon lights it: 0 swells, 1 a tree line, 2 buttes and mesas, 3 a city
            public float Cell;      // a city's slot, degrees: ComicHorizon tells one building from the next by it
            public float[] Height;  // metres, at Segments + 1 azimuths round the circle
        }

        // A sample every eighth of a degree: the city's towers are 0.9 degrees wide, and at a half degree (720 until
        // 1 Dec 2026) each was one or two samples, drawn as a spike, not a tower (the owner's recording of page 1).
        public const int Segments = 2880;

        /// <summary>A height meaning no land at that azimuth (the sea's arc): the ring isn't drawn there.</summary>
        public const float Open = -1e4f;

        /// <summary>
        /// How a ring's faces fall from its crest, per sample (ComicHorizon lights a range's mountains by it): x, y, z the
        /// crest's rise per metre along the ring smoothed over 60, 220 and 800 m; w the crest's relief, metres above its
        /// own run smoothed over 800 m (above it under a summit, below under a saddle). A face just under the crest turns
        /// the way the crest runs there; lower down, the way the larger mass above it runs, so each summit has a spur
        /// under it lit on one flank and shaded on the other, widening downward, and each saddle a ravine.
        /// </summary>
        public static Vector4[] Faces(Layer L)
        {
            int n = Segments;
            float step = MathX.TwoPi / n * L.Dist;
            var h = new float[n];
            for (int i = 0; i < n; i++) h[i] = MathX.Max(L.Height[i], 0.5f);
            float[] Smooth(float metres)
            {
                // A box twice over (a triangle), round the ring.
                int r = Math.Max(1, (int)(metres / step * 0.5f));
                float[] a = h;
                for (int pass = 0; pass < 2; pass++)
                {
                    var b = new float[n];
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += a[((k % n) + n) % n];
                    for (int i = 0; i < n; i++)
                    {
                        b[i] = sum / (2 * r + 1);
                        sum += a[(i + r + 1) % n] - a[((i - r) % n + n) % n];
                    }
                    a = b;
                }
                return a;
            }
            float[] s1 = Smooth(60f), s2 = Smooth(220f), s3 = Smooth(800f);
            var f = new Vector4[n + 1];
            for (int i = 0; i <= n; i++)
            {
                int j = i % n, prev = (j + n - 1) % n, next = (j + 1) % n;
                f[i] = new Vector4((s1[next] - s1[prev]) / (2f * step), (s2[next] - s2[prev]) / (2f * step),
                                   (s3[next] - s3[prev]) / (2f * step), s1[j] - s3[j]);
            }
            return f;
        }

        /// <summary>The layers, far first (the order they're drawn in).</summary>
        public static Layer[] For(LandDef def)
        {
            var layers = Plan(def);
            if (def.SeaTo > def.SeaFrom)
            {
                // The sea's arc: the hills sink to the water's line over 12 degrees either side, and across it there is
                // no ring at all (Open). The rings stand on the land's base, 20 m over page 9's sea, so sunk to half a
                // metre they still stood a flat wall out of the water past the sea's last 2.8 km, the camera's reach
                // (from the high camera, 15 Dec 2026). With none, the sky's own colour below the horizon shows there,
                // its haze and the low sun's glow: a far sea going into the haze.
                foreach (var l in layers)
                    for (int i = 0; i <= Segments; i++)
                    {
                        float az = i / (float)Segments * 360f;
                        float d = ((az - def.SeaFrom) % 360f + 360f) % 360f, span = def.SeaTo - def.SeaFrom;
                        float past = d <= span ? 0f : MathX.Min(d - span, 360f - d);   // degrees outside the arc
                        l.Height[i] = past <= 0f ? Open : MathX.Max(0.5f, l.Height[i] * MathX.Clamp01(past / 12f));
                    }
            }
            return layers;
        }

        private static Layer[] Plan(LandDef def)
        {
            int seed = def.Seed * 31 + 7;
            if (def.SkylineTo > def.SkylineFrom)
            {
                float a0 = def.SkylineFrom * MathX.Deg2Rad, a1 = def.SkylineTo * MathX.Deg2Rad, pad = 4f * MathX.Deg2Rad;
                var city = new List<Layer>
                {
                    Make(5200f, 0.76f, 2, 1, az => 3f + 4f * Wave(az, seed + 3, 18f)),
                    Make(3200f, 0.6f, 2, 0, az => 5f + 6f * Wave(az, seed + 2, 14f)),
                    // The city in two depths, painted as a city (kind 3), not rock: a denser block of lower towers
                    // behind, paler in the haze, and downtown in front (one row of towers alike had read as grey
                    // cut-outs in the Unity tour of 14 Dec 2026).
                    Cells(Make(3000f, 0.5f, 1, 3, az => Towers(az, a0 - pad, a1 + pad, seed + 9, 0.8f, 0.6f)), 0.8f),
                    Cells(Make(2400f, 0.32f, 0, 3, az => Towers(az, a0, a1, seed + 5, 1.2f, 1f)), 1.2f),
                    // In front, the city going on past its last blocks (LandDef.CityTo): low roofs, not a tree line.
                    def.CityTo > def.CityFrom ? Cells(Make(2000f, 0.42f, 0, 3, az => Roofs(az, seed + 1)), 0.4f)
                                              : Make(2000f, 0.42f, 0, 1, az => TreeLine(az, seed + 1)),
                };
                if (def.MillsTo > def.MillsFrom)
                    city.Insert(4, Cells(Make(2200f, 0.3f, 0, 3, az => Mills(az, def.MillsFrom * MathX.Deg2Rad, def.MillsTo * MathX.Deg2Rad, seed + 11)), 1.1f));
                return city.ToArray();
            }
            if (def.Style == LandStyle.Coast)
            {
                // The coast (page 9's Los Angeles): low brown hills going blue with distance, and its mountains, not the
                // desert's red cliffs, which stood across the Pacific in the Unity check of 2 Dec 2026.
                var coast = new List<Layer>
                {
                    Make(7000f, 0.55f, 2, 0, az => 30f + 110f * Wave(az, seed + 3, 6f)),
                    Make(4200f, 0.4f, 1, 0, az => 8f + 35f * Wave(az, seed + 2, 12f)),
                };
                if (def.RangeTo > def.RangeFrom)
                {
                    float c0 = def.RangeFrom * MathX.Deg2Rad, c1 = def.RangeTo * MathX.Deg2Rad;
                    coast.Insert(0, Make(7600f, 0.5f, 2, 0, az => Range(az, c0, c1, def.RangeHeight, seed + 6)));
                }
                // In front, the city going on past its last blocks (LandDef.CityTo): Los Angeles' low roofs, lower than
                // Chicago's, stucco and palms under the hills.
                if (def.CityTo > def.CityFrom)
                    coast.Add(Cells(Make(2000f, 0.42f, 0, 3, az => 0.55f * Roofs(az, seed + 1)), 0.4f));
                return coast.ToArray();
            }
            if (def.Style == LandStyle.Desert)
            {
                // The desert's clear air (frame 8): the far ranges blue with distance but standing clear, the red cliffs
                // nearer and strong, steep and many-lobed rather than the plains' few flat mesas.
                // (Taller and broken, 1 Dec 2026: at 120 to 160 m they stood a low flat band, 8% of the panel against frame
                // 8's crags at a quarter of it, in the Unity check.)
                var desert = new List<Layer>
                {
                    Make(7000f, 0.45f, 2, 2, az => Mesas(az, seed + 3, 80f, 320f, 9f, 4f)),
                    Make(4400f, 0.28f, 1, 2, az => Mesas(az, seed + 2, 40f, 300f, 15f, 4f)),
                    Make(2800f, 0.16f, 0, 2, az => Mesas(az, seed + 1, 15f, 250f, 8f, 4f)),
                };
                if (def.RangeTo > def.RangeFrom)
                {
                    // Lit as slopes, not walls (as mesas they read as one long flat cliff), and standing clear, little
                    // hazed, as frame 7's Sandias stand. Under them foothills, not mesas: frame 7 has low rounded ridges at
                    // their foot and no mesas before them. (The mesas stood in front as flat banded slabs hiding their
                    // lower half, and at a haze of 0.38 the range was the sky's pink; preview and Unity tour, 14 Dec 2026.)
                    float r0 = def.RangeFrom * MathX.Deg2Rad, r1 = def.RangeTo * MathX.Deg2Rad, pad = 6f * MathX.Deg2Rad;
                    foreach (var mesas in desert)
                        for (int i = 0; i <= Segments; i++)
                        {
                            float az = i / (float)Segments * MathX.TwoPi;
                            float clear = MathX.SmoothStep(r0 - pad, r0 + pad, az) * MathX.SmoothStep(r1 + pad, r1 - pad, az);
                            mesas.Height[i] = MathX.Max(0.5f, mesas.Height[i] * (1f - clear));
                        }
                    desert.Insert(0, Make(7600f, 0.12f, 2, 0, az => Range(az, r0, r1, def.RangeHeight, seed + 6)));
                    desert.Insert(1, Make(6000f, 0.1f, 1, 0, az => Foothills(az, r0 - pad, r1 + pad, def.RangeHeight, seed + 12)));
                }
                return desert.ToArray();
            }
            if (def.Style == LandStyle.RedPlains)
            {
                var red = def.Breaks
                    ? new List<Layer>
                    {
                        // Frame 6's hills: ridges going blue in the haze, lit as slopes (kind 0), no strata or caprock.
                        // Up to 2 degrees, as frame 6's: at 35 to 155 m, a degree at most, the panel's 44-degree lens saw
                        // a flat band (review of 14 Dec 2026).
                        Make(7000f, 0.6f, 2, 0, az => Breaks(az, seed + 3, 50f, 200f, 7f)),
                        Make(4600f, 0.45f, 1, 0, az => Breaks(az, seed + 2, 15f, 110f, 13f)),
                        Make(3000f, 0.38f, 0, 0, az => 6f + 12f * Wave(az, seed + 1, 7f)),
                    }
                    : new List<Layer>
                    {
                        Make(7000f, 0.66f, 2, 2, az => Mesas(az, seed + 3, 30f, 120f, 5f)),
                        Make(4600f, 0.48f, 1, 2, az => Mesas(az, seed + 2, 14f, 70f, 9f)),
                        Make(3000f, 0.38f, 0, 0, az => 6f + 12f * Wave(az, seed + 1, 7f)),
                    };
                if (def.MesasTo > def.MesasFrom)
                {
                    float m0 = def.MesasFrom * MathX.Deg2Rad, m1 = def.MesasTo * MathX.Deg2Rad;
                    red.Insert(2, Make(2600f, 0.3f, 0, 2, az => TwoMesas(az, m0, m1)));
                }
                return red.ToArray();
            }
            return new[]
            {
                Make(5200f, 0.76f, 2, 1, az => 3f + 4f * Wave(az, seed + 3, 18f)),
                Make(3200f, 0.6f, 1, 1, az => 5f + 6f * Wave(az, seed + 2, 14f)),
                Make(2000f, 0.42f, 0, 1, az => TreeLine(az, seed + 1)),
            };
        }

        private static Layer Make(float dist, float haze, int shade, int kind, Func<float, float> h)
        {
            var hs = new float[Segments + 1];
            for (int i = 0; i <= Segments; i++) hs[i] = MathX.Max(0.5f, h(i / (float)Segments * MathX.TwoPi));
            return new Layer { Dist = dist, Haze = haze, Shade = shade, Kind = kind, Height = hs };
        }

        private static Layer Cells(Layer l, float deg) { l.Cell = deg; return l; }

        /// <summary>Smooth noise round the circle (periodic, 0..1): about <paramref name="lobes"/> swells to the turn.</summary>
        private static float Wave(float az, int seed, float lobes)
        {
            float r = lobes / MathX.TwoPi;
            float x = MathX.Sin(az) * r, z = MathX.Cos(az) * r;
            float n = 0.65f * Noise.Value2D(x, z, seed) + 0.35f * Noise.Value2D(x * 2.7f, z * 2.7f, seed + 1);
            return n * 0.5f + 0.5f;
        }

        /// <summary>
        /// A city's towers between bearings a0 and a1 (radians), one to a slot of <paramref name="cellDeg"/> with a street
        /// either side: blocks of 30 to 90 m, and toward the middle of the range, where downtown is, taller ones, a few to 400 m, most
        /// stepping back as they rise (tiers at 62% and 82% of their height, each narrower), some with a lantern on top
        /// and a quarter with a mast. (A flat-topped block per slot, all one width, read as grey cut-outs in the Unity
        /// tour of 14 Dec 2026, where frame 1 has a tall, detailed skyline.)
        /// </summary>
        private static float Towers(float az, float a0, float a1, int seed, float cellDeg, float scale)
        {
            if (az < a0 || az > a1) return 0f;
            float u = az / (cellDeg * MathX.Deg2Rad);
            int slot = (int)System.Math.Floor(u);
            // Downtown's swell taken at the tower's middle, so its roof is level (taken pixel by pixel, the roofs sloped).
            float t = ((slot + 0.5f) * cellDeg * MathX.Deg2Rad - a0) / (a1 - a0);
            float core = MathX.SmoothStep(0f, 0.35f, t) * MathX.SmoothStep(1f, 0.6f, t);
            float h = Landscape.Hash12(slot * 1.7f, seed * 0.37f);
            if (h < 0.18f) return 0f;   // a gap between towers
            float x = MathX.Abs(u - slot - 0.5f) * 2f;                                       // 0 mid-tower, 1 the slot's edge
            float w = 0.92f - 0.2f * Landscape.Hash12(slot * 2.3f, seed * 0.53f);           // the tower's width in the slot
            if (x > w) return 0f;
            float tall = Landscape.Hash12(slot * 3.1f, seed * 0.11f + 5f);
            float H = scale * (30f + 60f * h + core * (50f + 270f * tall * tall * tall));   // a few supertalls among many
            if (H < 110f) return H;
            // Two setbacks, one or none, each tier a good part of the width (five tiers to a tower, a sample or two each,
            // drew as staircase pyramids in the preview of 14 Dec 2026); on top a lantern, a mast or nothing.
            float r = Landscape.Hash12(slot * 4.7f, seed * 0.29f), tiers = Landscape.Hash12(slot * 6.1f, seed * 0.67f);
            if (tiers > 0.35f && x > w * 0.66f) return H * 0.62f;
            if (tiers > 0.7f && x > w * 0.4f) return H * 0.82f;
            float sample = Segments / 360f * cellDeg;                                          // samples to a slot
            if (r < 0.3f && x < w * 0.22f) return H * 1.06f;                                   // a lantern
            return r > 0.75f && x < 1f / sample ? H * 1.22f : H;                               // a mast, one sample wide
        }

        /// <summary>
        /// The city's low roofs going on to the horizon (LandDef.CityTo): flats and works 8 to 22 m, one to a slot of
        /// 0.4 degrees, a gap for a street now and then, and here and there a block of six or eight storeys.
        /// </summary>
        private static float Roofs(float az, int seed)
        {
            float u = az / (0.4f * MathX.Deg2Rad);
            int slot = (int)System.Math.Floor(u);
            float h = Landscape.Hash12(slot * 1.9f, seed * 0.43f);
            if (h < 0.1f) return 2f;                                                             // a street
            float tall = Landscape.Hash12(slot * 5.3f, seed * 0.31f);
            return 8f + 14f * h * Wave(az, seed + 4, 40f) + (tall > 0.93f ? 18f : 0f);
        }

        /// <summary>
        /// The steel mills by the lake south of the city (page 1's Calumet, frame 1's smoke): long low halls in blocks,
        /// blast furnaces standing over them, and stacks, one sample wide, 55 to 95 m up (LandDef.MillsFrom).
        /// </summary>
        private static float Mills(float az, float a0, float a1, int seed)
        {
            if (az < a0 || az > a1) return 0f;
            float t = (az - a0) / (a1 - a0);
            float ends = MathX.SmoothStep(0f, 0.08f, t) * MathX.SmoothStep(1f, 0.92f, t);
            float u = az / (1.1f * MathX.Deg2Rad);
            int slot = (int)System.Math.Floor(u);
            float f = u - slot, sample = Segments / 360f * 1.1f;
            float hall = Wave(az, seed, 90f) > 0.42f ? 14f + 10f * Landscape.Hash12(slot * 1.3f, seed * 0.7f) : 4f;
            float r = Landscape.Hash12(slot * 5.1f, seed * 0.23f);
            float h = hall;
            if (r < 0.25f && MathX.Abs(f - 0.5f) < 1.2f / sample) h = 48f;                      // a blast furnace
            for (int k = 0; k < 2; k++)
                if (Landscape.Hash12(slot * 7.3f + k, seed * 0.41f) < 0.45f && MathX.Abs(f - 0.3f - 0.4f * k) < 0.5f / sample)
                    h = 55f + 40f * Landscape.Hash12(slot * 9.7f + k, seed * 0.17f);            // a stack
            return h * ends;
        }

        /// <summary>
        /// Two great mesas between bearings a0 and a1 (radians), one a fifth of the way in from each end: flat tops 150
        /// and 120 m up over steep flanks, nothing between them (LandDef.MesasFrom).
        /// </summary>
        private static float TwoMesas(float az, float a0, float a1)
        {
            if (az < a0 || az > a1) return 0f;
            float t = (az - a0) / (a1 - a0), h = 0f;
            foreach (var (c, top) in new[] { (0.2f, 150f), (0.8f, 120f) })
            {
                float off = MathX.Abs(t - c);
                h = MathX.Max(h, top * MathX.Clamp01((0.13f - off) / 0.05f));   // the top 0.16 wide, its flanks 0.05
            }
            return h;
        }

        /// <summary>
        /// A mountain range between two bearings (radians), as frame 7's Sandias: one massif, rising from both ends over
        /// a quarter of its width, its crest broken at every size from great summits a few degrees apart down to crags a
        /// sample or two wide, each size about half as high as the one above (as real ridgelines are), so the crest is
        /// ragged but no size of peak repeats evenly. (Until 15 Dec 2026 three sizes, each stretched and clipped, drew
        /// rows of like triangles, teeth along a plateau; preview and Unity tour of 14 Dec 2026.)
        /// </summary>
        private static float Range(float az, float a0, float a1, float height, int seed)
        {
            if (az < a0 || az > a1) return 0f;
            float t = (az - a0) / (a1 - a0);
            float mass = MathX.SmoothStep(0f, 0.25f, t) * MathX.SmoothStep(1f, 0.75f, t);
            float crest = mass * (0.7f + 0.5f * (Wave(az, seed + 5, 14f) - 0.5f))
                        + MathX.Sqrt(mass) * (0.6f * (Wave(az, seed, 45f) - 0.5f) + 0.25f * (Wave(az, seed + 1, 120f) - 0.5f)
                                            + 0.1f * (Wave(az, seed + 2, 320f) - 0.5f) + 0.05f * (Wave(az, seed + 3, 900f) - 0.5f));
            return height * MathX.Max(0f, crest);
        }

        /// <summary>Foothills under a range (between bearings a0 and a1, radians): low rounded ridges, a fifth to a third
        /// of the range's height, fading out at both ends.</summary>
        private static float Foothills(float az, float a0, float a1, float rangeHeight, int seed)
        {
            if (az < a0 || az > a1) return 0f;
            float t = (az - a0) / (a1 - a0);
            float ends = MathX.SmoothStep(0f, 0.12f, t) * MathX.SmoothStep(1f, 0.88f, t);
            return ends * rangeHeight * (0.12f + 0.22f * Wave(az, seed, 60f) + 0.06f * Wave(az, seed + 1, 200f));
        }

        /// <summary>Breaks: the eroded country along the plains' rivers (frame 6, east of the caprock): ridges with rounded
        /// crests and saddles between them, at three sizes, no cliffs.</summary>
        private static float Breaks(float az, int seed, float low, float high, float lobes)
        {
            float W(int k, float l) => MathX.Clamp01((Wave(az, seed + k, l) - 0.5f) * 2.2f + 0.5f);
            // (Most of it in the middle size, a ridge every few degrees: with the long ridges alone they stood as one flat
            // band across the side-on camera's 34 degrees.)
            return low + high * (0.3f * W(0, lobes) + 0.45f * W(1, lobes * 4f) + 0.25f * W(2, lobes * 13f));
        }

        /// <summary>A tree line: hedgerows and shelterbelts with woodlots standing above them.</summary>
        private static float TreeLine(float az, int seed)
        {
            float w = Wave(az, seed, 40f);
            float clump = MathX.SmoothStep(0.55f, 0.7f, Wave(az, seed + 9, 22f));
            return 8f + 8f * w + 9f * clump;
        }

        /// <summary>Buttes and mesas: flat tops on cliffs over talus slopes, in two steps, between low swells; their
        /// rims notched and their tops a little uneven, as eroded caprock is.</summary>
        /// <param name="jag">How broken the rims are: 1 the plains' eroded caprock, 4 the desert's crags.</param>
        private static float Mesas(float az, int seed, float low, float high, float lobes, float jag = 1f)
        {
            float m = Wave(az, seed, lobes);
            // The talus: a gentle ramp up to the cliff's foot; then the cliff, steep.
            float talus = MathX.SmoothStep(0.5f, 0.58f, m) * 0.35f;
            float cliff = MathX.SmoothStep(0.575f, 0.59f, m) * 0.4f + MathX.SmoothStep(0.69f, 0.70f, m) * 0.25f;
            // The rims: benches stepping up and down by steep risers, as cap rock breaks back in blocks (frame 8's buttes),
            // each bench tilted a little, and a fine grain along them. (Smooth noise at 40 and 140 times the lobes, as
            // until 15 Dec 2026, drew every rim as a row of even teeth: preview, pages 7 and 8. Sheer risers 14 times
            // the lobes apart drew battlements.)
            float b = Wave(az, seed + 7, lobes * 8f);
            float blocks = MathX.SmoothStep(0.4f, 0.44f, b) + MathX.SmoothStep(0.52f, 0.56f, b) + MathX.SmoothStep(0.63f, 0.67f, b);
            float rough = ((blocks - 1.5f) * 0.022f + (Wave(az, seed + 9, lobes * 24f) - 0.5f) * 0.01f
                         + (Wave(az, seed + 8, lobes * 140f) - 0.5f) * 0.004f) * jag;
            float step = talus + cliff + (talus + cliff) * rough;
            return low * (0.4f + 0.6f * Wave(az, seed + 4, lobes * 3f)) + step * high;
        }
    }
}
