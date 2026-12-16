using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>A town street: a straight run of asphalt between two points, and its half width.</summary>
    public struct TownStreet
    {
        public Vector2 A, B;
        public float Half;
        /// <summary>Over a bridge (LevelDef.Crossings): its deck's height at A and at B, the street straight between; NaN
        /// where it lies on the land.</summary>
        public float DeckA, DeckB;
        public TownStreet(Vector2 a, Vector2 b, float half) { A = a; B = b; Half = half; DeckA = DeckB = float.NaN; }

        /// <summary>What it lies on at (x, z): the land (<paramref name="land"/>), or its bridge's deck.</summary>
        public Func<float, float, float> Ground(Func<float, float, float> land)
        {
            if (float.IsNaN(DeckA)) return land;
            Vector2 a = A, ab = B - A;
            float ya = DeckA, yb = DeckB, len2 = MathX.Max(1e-4f, ab.LengthSquared());
            return (x, z) => ya + (yb - ya) * MathX.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / len2);
        }
    }

    /// <summary>
    /// The towns along a level's road (its <see cref="LandDef.Towns"/>), laid in blocks either side of it (owner,
    /// 29 Nov 2026: "Drive 2099 has large world and whole city with buildings and landscape are built"):
    /// <list type="bullet">
    /// <item>a front row facing Route 66 along the town's stretch: Main Street stores in a downtown, a mix of shops and
    /// houses in a small town, wherever the level's own roadside businesses, detours and cross streets leave room;</item>
    /// <item>cross streets running out from the highway every 90 m or so, and back streets parallel to it;</item>
    /// <item>behind, rows of lots facing the back streets: stores near the middle of a downtown, frame houses with lawns
    /// and a yard tree further out, and one church.</item>
    /// </list>
    /// Its buildings join the scenery (drawn instanced, like it) and its lawns the land's yards; the view lays its streets.
    /// </summary>
    public sealed class TownPlan
    {
        public readonly List<ScenePiece> Pieces = new List<ScenePiece>();
        public readonly List<TownStreet> Streets = new List<TownStreet>();
        /// <summary>How far past the drivable corridor the front row along the highway stands, metres.</summary>
        public const float FrontSetback = 5f;

        /// <summary>The first back street's middle, metres from the highway's centre line (the ground shader's
        /// OLD_PaintYard lays the yards' lots and fences by it).</summary>
        public const float FirstBack = 96f;
        private readonly LevelDef _def;
        private readonly Landscape _land;
        private readonly Rng _rng;
        private readonly List<Lot> _taken = new List<Lot>();

        /// <summary>
        /// A footprint taken: a rectangle about its centre, its depth along <see cref="Face"/> and its frontage across
        /// it. (Each building's lot was a circle as wide as its longest side until 14 Dec 2026: a store 8 m wide and
        /// 18 m deep kept every neighbour 19 m off, so a downtown's stores, laid 0.5 to 3 m apart as a Main Street's
        /// are, stood 14 to 20 m apart and showed their bare party walls to the road (Unity tour4, page 1 at 368 m).)
        /// </summary>
        private readonly struct Lot
        {
            public readonly Vector2 C, Face;
            public readonly float HalfW, HalfD;
            public Lot(Vector2 c, Vector2 face, float halfW, float halfD) { C = c; Face = face; HalfW = halfW; HalfD = halfD; }

            /// <summary>How far the rectangle reaches from its centre along a unit axis.</summary>
            public float Reach(Vector2 axis) =>
                HalfW * MathX.Abs(Face.Y * axis.X - Face.X * axis.Y) + HalfD * MathX.Abs(Vector2.Dot(Face, axis));

            /// <summary>Whether two rectangles overlap: they don't if any of their four side directions parts them.</summary>
            public bool Overlaps(in Lot o)
            {
                var d = o.C - C;
                return !Parts(d, Face, o) && !Parts(d, new Vector2(Face.Y, -Face.X), o)
                    && !Parts(d, o.Face, o) && !Parts(d, new Vector2(o.Face.Y, -o.Face.X), o);
            }

            private bool Parts(Vector2 d, Vector2 axis, in Lot o) => MathX.Abs(Vector2.Dot(d, axis)) >= Reach(axis) + o.Reach(axis);
        }

        // Each building's frontage (along its street) and depth, metres, as the models are built (r66_town.py).
        private static readonly Dictionary<string, Vector2> Size = new Dictionary<string, Vector2>
        {
            { "store_brick", new Vector2(8f, 18f) }, { "store_buff", new Vector2(10f, 20f) }, { "store_corner", new Vector2(12f, 22f) },
            { "store_low", new Vector2(14f, 16f) }, { "house_bungalow", new Vector2(10f, 14.6f) },
            { "house_foursquare", new Vector2(10f, 13.2f) }, { "church", new Vector2(9.7f, 24f) },
            { "adobe_house", new Vector2(10.5f, 6.3f) }, { "adobe_portal", new Vector2(16f, 13.85f) },
            { "adobe_block", new Vector2(13f, 12.6f) }, { "adobe_casita", new Vector2(12.6f, 10.5f) },
            { "adobe_casita_rose", new Vector2(11.6f, 8.6f) },
            { "stucco_house", new Vector2(10f, 14.3f) }, { "stucco_house_peach", new Vector2(9f, 13.3f) },
            { "stucco_shop", new Vector2(12f, 16f) }, { "stucco_block", new Vector2(10f, 18f) },
        };

        public TownPlan(LevelDef def, Landscape land)
        {
            _def = def;
            _land = land;
            _rng = new Rng(def.Seed * 4099 + 3);
            // The level's own props stand where they stand: nothing is built over them.
            foreach (var p in def.Props)
            {
                var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
                float r = PropCatalog.TryGet(p.Model, out var fp) ? 0.5f * MathX.Max(fp.Width, fp.Length) + 3f : 3f;
                _taken.Add(new Lot(new Vector2(w.X, w.Z), Vector2.UnitY, r, r));
            }
            if (def.Land == null) return;
            foreach (var t in def.Land.Towns) Lay(t);
            LayCity();
        }

        // ------------------------------------------------------------------ the city (LandDef.CityFrom)

        // Chicago's grid: blocks a sixteenth of a mile east to west and an eighth north to south between the streets'
        // centre lines, so the land's section roads, on the mile lines, run down its streets; each block's lots back to
        // back across an alley down its middle, LotDepth deep from the street, a row model (r66: city_*, 44 m) to each
        // RowStep of a block side.
        private const float BlockU = Landscape.Section / 4f, BlockV = Landscape.Section / 2f;
        private const float StreetHalf = 10f, LotDepth = 37f, RowStep = (BlockV - 2f * StreetHalf) / 4f;

        /// <summary>
        /// A city (LandDef.CityFrom: page 1's Chicago) from the towns' backs and the highway's edge out to CityTo: each side
        /// of each block a row of two- and three-flats or of bungalows by its neighbourhood, a six-storey block on the
        /// corners of the half-mile streets, and within 450 m of a river the works instead, steel sheds and tank farms;
        /// now and then a block left a park. A tree in front of most rows within 900 m of the road, where they tell. Each
        /// model is a whole block side or a works, so a city 3 km across is a few thousand pieces. (Frame 1 has streets
        /// of brick from the Skyway to the towers, where page 1's panel showed green fields: review of 14 Dec 2026.)
        /// On the coast (page 9's Los Angeles) the same grid in stucco: Spanish bungalows in most blocks (two rows of them,
        /// under tile, shingle and flat roofs), fifties ranch houses in some, two-storey apartments over their carports in
        /// others, a pool in some back yards, a strip of shops down each side of the half-mile boulevards, no works
        /// (the sea is its "river"), and fan palms lining the boulevards and some streets out to 1100 m, in pairs within 600 m,
        /// and here and there one alone. (From the high camera page 9's town was 160 m of houses in golden grass, where the basin
        /// is city to the hills; 15 Dec 2026. Then one row of red tile roofs repeated to the hills, in bare yards.)
        /// </summary>
        private void LayCity()
        {
            var def = _def.Land;
            if (def.CityTo <= def.CityFrom) return;
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            foreach (var c in new[] { new Vector2(_land.Min.X, _land.Min.Y), new Vector2(_land.Max.X, _land.Min.Y),
                                      new Vector2(_land.Min.X, _land.Max.Y), new Vector2(_land.Max.X, _land.Max.Y) })
            {
                var g = _land.ToGrid(c.X, c.Y);
                u0 = MathX.Min(u0, g.X - def.CityTo); u1 = MathX.Max(u1, g.X + def.CityTo);
                v0 = MathX.Min(v0, g.Y - def.CityTo); v1 = MathX.Max(v1, g.Y + def.CityTo);
            }
            Vector2 east = _land.FromGrid(1f, 0f), north = _land.FromGrid(0f, 1f);
            int seed = def.Seed * 59 + 5;
            bool coast = def.Style == LandStyle.Coast;
            var laid = new List<Lot>();
            for (int cu = (int)Math.Floor(u0 / BlockU); cu <= (int)Math.Ceiling(u1 / BlockU); cu++)
                for (int cv = (int)Math.Floor(v0 / BlockV); cv <= (int)Math.Ceiling(v1 / BlockV); cv++)
                {
                    float bu = cu * BlockU, bv = cv * BlockV;
                    var mid = _land.FromGrid(bu + BlockU * 0.5f, bv + BlockV * 0.5f);
                    if (_land.OffRoad(mid.X, mid.Y) > def.CityTo + 120f) continue;
                    float h = Landscape.Hash12(cu * 1.37f + seed, cv * 2.11f - seed);
                    bool works = !coast && RiverEdge(mid) < 450f;
                    if (!works && h < 0.04f)
                    {
                        for (int k = 0; k < 8; k++)                                       // a park: trees on its lawn
                        {
                            var p = mid + east * (Landscape.Hash12(cu + k * 3.1f + seed, cv * 1.3f) - 0.5f) * 70f
                                        + north * (Landscape.Hash12(cu * 1.7f - seed, cv + k * 2.7f) - 0.5f) * 170f;
                            if (CityLot(p, east, 2f, 2f, def))
                                Pieces.Add(coast ? new ScenePiece(SceneryPlan.PalmKind(Landscape.Hash12(k, cu + cv)), p.X, p.Y, k * 47f)
                                                 : new ScenePiece("tree_cottonwood", p.X, p.Y, k * 47f, 0.9f + 0.05f * k));
                        }
                        continue;
                    }
                    // The neighbourhood: bungalows in some, flats in most, changing over half a mile or so.
                    float hood = Noise.Value2D(cu * BlockU / 800f, cv * BlockV / 800f, seed);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var face = east * side;
                        bool boulevard = ((cu & 7) == 0 && side < 0) || ((cu & 7) == 7 && side > 0);
                        float street = side < 0 ? bu + StreetHalf : bu + BlockU - StreetHalf;   // the lot line on its street
                        for (int k = 0; k < 4; k++)
                        {
                            float r = Landscape.Hash12(cu * 3.3f + side + k * 0.61f + seed, cv * 1.9f + k);
                            float along = bv + StreetHalf + RowStep * (k + 0.5f);
                            string model;
                            float depth = LotDepth * 0.5f, frontage = 22f;
                            if (works)
                            {
                                if (k % 2 == 1) continue;                                // two works to a block side
                                if (r < 0.15f) continue;                                 // a yard of scrap and cinders
                                model = r < 0.7f ? "city_hall" : "city_tanks";
                                depth = 19f;
                                frontage = 32f;
                                along += RowStep * 0.5f;
                            }
                            else if (coast)
                            {
                                // Ranch tracts where the neighbourhood runs low, apartments where it runs high, the
                                // bungalows' two rows between, mixed block side by block side.
                                float v = hood + (r - 0.5f) * 0.6f;
                                model = boulevard ? "city_la_shops" : v >= 0.12f ? "city_la_apartments" : v < -0.3f ? "city_la_ranch"
                                      : Landscape.Hash12(cu * 0.83f + k + seed, cv * 3.7f - side) < 0.5f ? "city_la_bungalows" : "city_la_bungalows_b";
                            }
                            else if ((((cv & 3) == 0 && k == 0) || ((cv & 3) == 3 && k == 3))
                                     && (((cu & 7) == 0 && side < 0) || ((cu & 7) == 7 && side > 0) || r < 0.12f))
                            {
                                // On the corners where the half-mile streets cross, and now and then along them. (On
                                // every corner of the east-west ones they stood as a wall across page 1's panel.)
                                model = "city_block_tall";
                                depth = 12.5f;
                                frontage = 15f;
                                along += k == 0 ? -(RowStep * 0.5f - 15f) : RowStep * 0.5f - 15f;
                            }
                            else if (hood + (r - 0.5f) * 0.6f < -0.15f)
                                // two orders of the row, its houses and its garages (one row everywhere stood as a line of
                                // identical garages where page 1's road runs down an alley: preview, 16 Dec 2026)
                                model = Landscape.Hash12(cu * 0.83f + k + seed, cv * 3.7f - side) < 0.5f ? "city_bungalows" : "city_bungalows_b";
                            else
                                model = r < 0.5f ? "city_flats" : "city_flats_buff";
                            var g = new Vector2(street - side * depth, along + (r - 0.5f) * 2f);
                            var p = _land.FromGrid(g.X, g.Y);
                            if (!CityLot(p, face, frontage, depth, def)) continue;
                            Pieces.Add(new ScenePiece(model, p.X, p.Y, Yaw(face)));
                            laid.Add(new Lot(p, Vector2.Normalize(face), frontage, depth));
                            // its street tree, in the parkway between the walk and the curb: on the coast a palm, two within
                            // 600 m (a palm is 19 to 24 m tall: far off its crown still tells against the sky). Los Angeles
                            // plants a street with one tree its length, so palms line the boulevards and about a street in
                            // three, half a mile at a time, and stand alone on a lot in seven of the rest. (A palm on four
                            // lots in five stood 3,400 in reach, Unity's scenery drawn 1,300 to 6,864: checker, 15 Dec 2026.)
                            float off = _land.OffRoad(p.X, p.Y);
                            int line = cu + (side > 0 ? 1 : 0);                                // the street it faces
                            bool lined = coast && ((line & 7) == 0 || Landscape.Hash12(line * 0.73f + seed, (cv >> 2) * 1.31f) < 0.3f);
                            if (works || r > (coast ? (lined ? 0.95f : 0.15f) : 0.6f) || off > (coast ? 1100f : 900f)) continue;
                            if (coast)
                            {
                                for (int j = -1; j <= 1; j += 2)
                                {
                                    if (j > 0 && (off > 600f || !lined)) break;
                                    var q = _land.FromGrid(street - side * -2.5f, along + j * 11f + (r - 0.5f) * 3f);
                                    Pieces.Add(new ScenePiece(SceneryPlan.PalmKind(Landscape.Hash12(r * 7f + j, k)), q.X, q.Y, r * 360f + j * 90f));
                                }
                                continue;
                            }
                            var t = _land.FromGrid(street - side * -3f, along + (r - 0.3f) * 40f);
                            Pieces.Add(new ScenePiece("tree_cottonwood", t.X, t.Y, r * 360f, 0.8f + 0.4f * r));
                        }
                    }
                }
            if (!coast) RightOfWay(def, laid, seed);
        }

        /// <summary>
        /// The highway's right of way grown over, between its verge and the first rows: cottonwoods come up in clumps,
        /// a dead one among them now and then, with scrub under them, as along Chicago's expressways; off the streets,
        /// the lots and the bridges, from 24 m out so none stands over the road on a bend. (Beside the whole jam bare
        /// mown ground lay between the verge's weeds and the first rows, 100 m wide where the grid's block sides don't
        /// fit the curving road: preview, 15 Dec 2026.) Clumps over about a third of the way, so the rows still show
        /// between, half their pieces scrub: over half the way, four in five of them trees, they cost page 1's drive 15%
        /// more render time (checker, 53d0c9b, 15 Dec 2026).
        /// </summary>
        private void RightOfWay(LandDef def, List<Lot> laid, int seed)
        {
            var main = _def.Track.Main;
            var grown = new List<Vector2>();
            for (float s = 0f; s < main.Length; s += 4f)
            {
                bool bridge = false;
                foreach (var b in _def.Bridges) bridge |= s > b.S0 - 60f && s < b.S1 + 60f;
                if (bridge) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float r = Landscape.Hash12(s * 0.173f + side * 5.1f + seed, s * 0.071f - seed);
                    var w = main.WorldAt(s + (r - 0.5f) * 4f, side * (24f + 80f * r));
                    var p = new Vector2(w.X, w.Z);
                    if (Noise.Value2D(p.X / 90f, p.Y / 90f, seed + 17) < 0.3f) continue;
                    var g = _land.ToGrid(p.X, p.Y);
                    float fu = g.X - BlockU * (float)Math.Floor(g.X / BlockU), fv = g.Y - BlockV * (float)Math.Floor(g.Y / BlockV);
                    if (MathX.Min(fu, BlockU - fu) < StreetHalf + 3f || MathX.Min(fv, BlockV - fv) < StreetHalf + 3f) continue;
                    if (_land.OffRoad(p.X, p.Y) < 24f || _land.StripAt(p.X, p.Y) > 0.05f || _land.InWater(p.X, p.Y, 25f) ||
                        _land.Wild(p.X, p.Y) > 0.3f) continue;
                    var lot = new Lot(p, Vector2.UnitY, 3f, 3f);
                    if (grown.Exists(q => Vector2.DistanceSquared(q, p) < 49f) || _taken.Exists(l => l.Overlaps(lot)) ||
                        laid.Exists(l => Vector2.DistanceSquared(l.C, p) < 3600f && l.Overlaps(lot))) continue;
                    grown.Add(p);
                    float u = Landscape.Hash12(r * 13.7f, s * 0.37f + side);
                    Pieces.Add(u < 0.5f ? new ScenePiece("bush", p.X, p.Y, u * 1600f, 0.9f + 1.6f * u)
                             : new ScenePiece(u < 0.56f ? "tree_dead" : "tree_cottonwood", p.X, p.Y, u * 1600f, 0.45f + 0.6f * u));
                }
            }
        }

        /// <summary>Whether a city lot is clear: off the road by CityFrom, within CityTo, out of the towns, the rivers and
        /// their banks, and clear of the towns' own buildings and the level's props.</summary>
        private bool CityLot(Vector2 p, Vector2 face, float halfW, float halfD, LandDef def)
        {
            float reach = MathX.Max(halfW, halfD);
            float off = _land.OffRoad(p.X, p.Y);
            if (off < def.CityFrom + reach || off > def.CityTo) return false;
            if (_land.StripAt(p.X, p.Y) > 0.05f || _land.InWater(p.X, p.Y, 30f + reach) || _land.Wild(p.X, p.Y) > 0.3f) return false;
            var lot = new Lot(p, Vector2.Normalize(face), halfW, halfD);
            foreach (var t in _taken) if (t.Overlaps(lot)) return false;
            return true;
        }

        /// <summary>Metres from a point to the nearest river's water (the rivers' own Distance gives up outside their box).</summary>
        private float RiverEdge(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (var r in _def.Land.Rivers)
                for (int i = 0; i + 1 < r.Points.Count; i++)
                {
                    Vector2 a = r.Points[i], d = r.Points[i + 1] - a, q = p - a;
                    float t = MathX.Clamp01(Vector2.Dot(q, d) / MathX.Max(1e-4f, d.LengthSquared()));
                    best = MathX.Min(best, (q - d * t).Length() - r.Half);
                }
            return best;
        }

        /// <summary>Whether a lot is free: off everything taken, and <paramref name="r"/> off every detour's corridor
        /// (the truck stop, the motel lot).</summary>
        private bool Clear(in Lot lot, float r)
        {
            foreach (var t in _taken) if (t.Overlaps(lot)) return false;
            var n = _land.NearestRoad(lot.C.X, lot.C.Y, 60f);
            return !(n.Found && n.Path != 0 && n.Dist < n.Bounds + r);
        }

        /// <summary>
        /// A street, its paving taken: nothing is built or planted on it. (Only the lots were taken until 15 Dec 2026, and
        /// where a back street bent with the highway an adobe stood across its edge: Unity, page 7 at 1,000 m.)
        /// </summary>
        private void Street(TownStreet st)
        {
            Streets.Add(st);
            var d = st.B - st.A;
            float len = d.Length();
            if (len > 0.01f) _taken.Add(new Lot((st.A + st.B) * 0.5f, new Vector2(-d.Y, d.X) / len, len * 0.5f, st.Half));
        }

        private static float Yaw(Vector2 dir) => MathX.Atan2(dir.X, dir.Y) * 180f / MathX.Pi;

        /// <summary>
        /// A building on its lot, facing <paramref name="face"/>, if the lot is clear. A house's lawn rounds it; with
        /// <paramref name="backYard"/> its back yard runs on behind it toward the block's middle, where the yards of the
        /// row behind meet it. (Behind every row lay the town lot's bare dirt, 40 m of it to the next row: from the
        /// high camera page 9's Los Angeles stood in a dirt field; 15 Dec 2026.)
        /// </summary>
        private bool Build(string model, Vector2 c, Vector2 face, bool lawn, bool coastal = false, bool backYard = false)
        {
            var sz = Size[model];
            face = Vector2.Normalize(face);
            // Its walls and 0.25 m round them: neighbours at least half a metre apart.
            var lot = new Lot(c, face, sz.X * 0.5f + 0.25f, sz.Y * 0.5f + 0.25f);
            if (!Clear(lot, 0.5f * MathX.Max(sz.X, sz.Y) + 1f)) return false;
            _taken.Add(lot);
            Pieces.Add(new ScenePiece(model, c.X, c.Y, Yaw(face)));
            // An Old Town house's walled yard (r66 adobe_yard, 10.4 m by 11, 502 triangles) against its back wall, where
            // nothing else stands: from the high camera the houses stood apart on one bare sheet of town ground, like
            // models on a table (preview, page 7 at 1,400 m, 15 Dec 2026). The rose casitas' in rose plaster, the other
            // houses' either (by a hash, so the rest of the town is drawn from the same sequence as before).
            if (model == "adobe_house" || model.StartsWith("adobe_casita"))
            {
                var yc = c - face * (sz.Y * 0.5f + 5.5f);
                var yard = new Lot(yc, face, 5.2f, 5.2f);
                if (Clear(yard, 1f))
                {
                    _taken.Add(yard);
                    bool rose = model == "adobe_casita_rose" || (model == "adobe_house" && Landscape.Hash12(c.X * 0.37f, c.Y * 0.61f) < 0.5f);
                    Pieces.Add(new ScenePiece(rose ? "adobe_yard_b" : "adobe_yard", yc.X, yc.Y, Yaw(face)));
                }
            }
            if (lawn)
            {
                _land.Yards.Add(new Vector3(c.X, c.Y, 16f));
                if (backYard)
                {
                    // Lawn all the way 2 to 22 m behind the back wall, fading out by 30 m: the rows' yards overlap at
                    // the block's middle, and the next house's along the row.
                    var back = c - face * (sz.Y * 0.5f + 12f);
                    _land.Yards.Add(new Vector3(back.X, back.Y, 18f));
                }
                // An adobe yard's tree is mostly a juniper, as Albuquerque's are, and only one yard in three has one: a
                // cottonwood (8,700 triangles whole) in two yards of three took page 7's scenery from 4.0 to 9.5 M triangles
                // once its back streets came (Unity, 15 Dec 2026).
                bool adobe = model.StartsWith("adobe");
                if (_rng.Chance(adobe ? 0.35f : 0.65f))
                {
                    var side = new Vector2(face.Y, -face.X) * (sz.X * 0.5f + 3f) * (_rng.Chance(0.5f) ? 1f : -1f);
                    var tree = c + side + face * _rng.Range(-3f, 6f);
                    // (A coast town's yard tree is a fan palm, as Los Angeles' streets have them.)
                    string kind = coastal ? SceneryPlan.PalmKind(_rng.Value())
                                : adobe && _rng.Chance(0.7f) ? "tree_cedar" : _rng.Chance(0.85f) ? "tree_cottonwood" : "tree_dead";
                    float yaw = _rng.Range(0f, 360f), scale = coastal ? _rng.Range(0.85f, 1.1f) : _rng.Range(0.8f, 1.15f);
                    // Its trunk clear of the next house, which is built round it: lots are as close as their walls now.
                    var trunk = new Lot(tree, face, 1.5f, 1.5f);
                    if (Clear(trunk, 0f))
                    {
                        _taken.Add(trunk);
                        Pieces.Add(new ScenePiece(kind, tree.X, tree.Y, yaw, scale));
                    }
                }
            }
            return true;
        }

        private string Store(bool downtown, bool adobe = false, bool coastal = false)
        {
            float r = _rng.Value();
            // A coast town (TownZone.Coastal) is stucco: Los Angeles was built of the Midwest's brick stores and
            // clapboard houses until the Unity tour of 14 Dec 2026.
            if (coastal) return r < 0.3f ? "stucco_shop" : r < 0.6f ? "stucco_block" : r < 0.8f ? "store_low" : "store_corner";
            // An adobe town (TownZone.Adobe: Old Town, Albuquerque) is adobe and flat roofs, not brick: shops under their
            // portals, two-storey blocks over terraces. (Every desert town was, until the Unity check of 2 Dec 2026 found
            // Los Angeles built as New Mexico; and one Meshy house stood the length of Old Town until the Unity tour of
            // 14 Dec 2026.)
            if (adobe) return r < 0.4f ? "adobe_portal" : r < 0.7f ? "adobe_block" : r < 0.85f ? "adobe_house" : "adobe_casita";
            if (!downtown) return r < 0.6f ? "store_low" : "store_brick";
            return r < 0.36f ? "store_brick" : r < 0.66f ? "store_buff" : r < 0.82f ? "store_corner" : "store_low";
        }

        private string House(bool adobe = false, bool coastal = false) =>
            adobe ? AdobeHouse(_rng.Value()) : coastal ? (_rng.Chance(0.55f) ? "stucco_house" : "stucco_house_peach")
            : _rng.Chance(0.55f) ? "house_bungalow" : "house_foursquare";

        private static string AdobeHouse(float r) => r < 0.36f ? "adobe_casita" : r < 0.72f ? "adobe_casita_rose" : "adobe_house";

        /// <summary>A store, with no lawn round it (a house has one).</summary>
        private static bool IsShop(string m) =>
            m.StartsWith("store") || m == "stucco_shop" || m == "stucco_block" || m == "adobe_portal" || m == "adobe_block";

        private void Lay(TownZone t)
        {
            var main = _def.Track.Main;
            float bounds = main.BoundsHalfWidth;
            float mid = (t.S0 + t.S1) * 0.5f;
            // Cross streets every 90 m or so along the town's stretch, or where the level has left their mouths open
            // (TownZone.Streets).
            var cross = t.Streets != null ? new List<float>(t.Streets) : new List<float>();
            if (t.Streets == null) for (float s = t.S0 + 45f; s < t.S1 - 30f; s += 85f + _rng.Range(0f, 15f)) cross.Add(s);
            // A channel's ends (LandDef.ChannelFrom) are crossings, so the walks end at a corner and the ramp down into it
            // begins past the street, as a city's river access does (they ended in a straight cut across the walks, the
            // car parks and the lawns: preview, 14 Dec 2026). The crossings within 40 m of them give way.
            foreach (float e in new[] { _def.Land.ChannelFrom - 7f, _def.Land.ChannelTo + 7f })
                if (_def.Land.ChannelTo > _def.Land.ChannelFrom && e > t.S0 && e < t.S1)
                {
                    cross.RemoveAll(c => MathX.Abs(c - e) < 40f);
                    cross.Add(e);
                }
            // A street bridged over the road (LevelDef.Crossings) is one of the cross streets, and those within 40 m of
            // it give way.
            foreach (var x in _def.Crossings)
                if (x.S > t.S0 && x.S < t.S1)
                {
                    cross.RemoveAll(c => MathX.Abs(c - x.S) < 40f);
                    cross.Add(x.S);
                }
            bool NearCross(float s, float half)
            {
                foreach (float c in cross) if (MathX.Abs(s - c) < half + 6f) return true;
                return false;
            }
            Vector2 At(float s, float d)
            {
                var w = main.WorldAt(MathX.Clamp(s, 0f, main.Length), d);
                return new Vector2(w.X, w.Z);
            }
            Vector2 RightAt(float s) => main.Sample(MathX.Clamp(s, 0f, main.Length)).Right;
            Vector2 AlongAt(float s) => main.Sample(MathX.Clamp(s, 0f, main.Length)).Tangent;

            // The back streets' offsets from the highway: one block deep each, as deep as the town reaches.
            var backs = new List<float>();
            for (float d = FirstBack; d < t.Depth - 30f; d += 92f) backs.Add(d);

            // Where the road runs down a channel (LandDef.ChannelFrom) the town stands back on its banks, past the path
            // along the rim (Landscape.ChannelTownFrom), so nothing is built down the walls (page 9's Los Angeles was laid along the Los Angeles River
            // as along a street, its sidewalks and shops down in the concrete: 14 Dec 2026).
            bool Channel(float s0, float s1) => _land.InChannel(s0) || _land.InChannel(s1);
            float Front(float s0, float s1) => Channel(s0, s1)
                ? MathX.Max(bounds + FrontSetback, _land.ChannelRim + Landscape.ChannelTownFrom) : bounds + FrontSetback;

            // Everything is laid at a distance off the highway, and only where it is that far from it: round the inside of
            // a corner (page 7's highway turns its grid's corners at 14 to 48 m) the line that far off folds back over
            // itself, and the back streets and rows ran across the corner's block and over each other and the cross
            // streets (Unity, page 7 at 1,000 m, 15 Dec 2026). Round a corner's outside, a row's lots are spaced by the
            // metres along it, not along the highway.
            bool Off(Vector2 p, float d) => _land.OffRoad(p.X, p.Y) > MathX.Abs(d) - 2f;
            float Stretch(float s, float d) => MathX.Max(0.25f, (At(s + 1f, d) - At(s - 1f, d)).Length() * 0.5f);

            // The cross streets run in to the highway's curb, across the walk (they stopped a corridor's width short,
            // and the sidewalk ran on across their mouths; 14 Dec 2026); by a channel, to the path along its rim, or on
            // over its bridge (BridgeFrame.Deck), bank to bank at the land's height either end. Out to the last back
            // street, or to where they come nearer the highway's other leg than their own.
            foreach (float c in cross)
            {
                var bridge = _def.Crossings.Find(x => x.S == c);
                var (reach, left, right) = bridge != null ? BridgeFrame.Deck(_def.Track, _land, c) : (0f, 0f, 0f);
                if (reach > 0f) Street(new TownStreet(At(c, -reach), At(c, reach), bridge.Half) { DeckA = left, DeckB = right });
                for (int side = -1; side <= 1; side += 2)
                {
                    float far = backs.Count > 0 ? backs[backs.Count - 1] + 30f : t.Depth;
                    float near = reach > 0f ? reach : Channel(c - 4f, c + 4f) ? _land.ChannelBank().Z : main.HalfWidth + main.Shoulder;
                    float end = near;
                    while (end < far && Off(At(c, side * (end + 2f)), end + 2f)) end += 2f;
                    if (end > near + 20f) Street(new TownStreet(At(c, side * near), At(c, side * end), bridge?.Half ?? 4f));
                }
            }
            // The back streets in links of about 20 m: round a corner's outside, an arc (a link to each 20 m of the
            // highway cut it as one 100 m diagonal), and inside it, broken where its two legs meet.
            foreach (float d in backs)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 a = default, last = default;
                    bool open = false;
                    for (float s = t.S0 + 10f; s <= t.S1 - 10f; s += 1f)
                    {
                        var p = At(s, side * d);
                        if (!Off(p, d))
                        {
                            if (open && last != a) Street(new TownStreet(a, last, 4f));
                            open = false;
                        }
                        else if (!open) { a = last = p; open = true; }
                        else if (Vector2.Distance(a, last = p) >= 20f) { Street(new TownStreet(a, p, 4f)); a = p; }
                    }
                    if (open && last != a) Street(new TownStreet(a, last, 4f));
                }

            for (int side = -1; side <= 1; side += 2)
            {
                // The front row along Route 66, set back past the corridor and a pavement's width.
                for (float s = t.S0 + 12f; s < t.S1 - 12f;)
                {
                    string m = t.Downtown || _rng.Chance(0.5f) ? Store(t.Downtown, t.Adobe, t.Coastal) : House(t.Adobe, t.Coastal);
                    var sz = Size[m];
                    float d = Front(s, s + sz.X) + sz.Y * 0.5f, k = Stretch(s, side * d), sc = s + sz.X * 0.5f / k;
                    if (NearCross(sc, sz.X * 0.5f / k)) { s += 8f / k; continue; }
                    var c = At(sc, side * d);
                    bool ok = Off(c, d) && Build(m, c, -side * RightAt(sc), !IsShop(m), t.Coastal, !IsShop(m) && !t.Adobe);
                    s += (sz.X + (ok ? (t.Downtown ? _rng.Range(0.5f, 3f) : _rng.Range(4f, 14f)) : 6f)) / k;
                }
                // The rows behind, each side of every back street, facing it.
                bool church = false;
                foreach (float bd in backs)
                    for (int face = -1; face <= 1; face += 2)
                    {
                        // face -1: the lot is on the highway's side of the back street, facing out to it.
                        for (float s = t.S0 + 16f; s < t.S1 - 16f;)
                        {
                            float centreness = 1f - MathX.Abs(s - mid) / MathX.Max(1f, (t.S1 - t.S0) * 0.5f);
                            bool shop = t.Downtown && bd < 150f && centreness > 0.35f;
                            string m = !church && bd > 150f && centreness > 0.6f ? "church" : shop ? Store(true, t.Adobe, t.Coastal) : House(t.Adobe, t.Coastal);
                            var sz = Size[m];
                            float d = bd + face * (4.5f + 3f + sz.Y * 0.5f), k = Stretch(s, side * d), sc = s + sz.X * 0.5f / k;
                            if (d > t.Depth) break;
                            if (NearCross(sc, sz.X * 0.5f / k)) { s += 8f / k; continue; }
                            var c = At(sc, side * d);
                            bool ok = Off(c, d) && Build(m, c, side * face * -RightAt(sc), !shop, t.Coastal, !shop && !t.Adobe && m != "church");
                            if (ok && m == "church") church = true;
                            // (An adobe town's houses stand further apart, each in its own walled yard.)
                            s += (sz.X + (ok ? (shop ? _rng.Range(0.5f, 2.5f) : t.Adobe ? _rng.Range(8f, 16f) : _rng.Range(5f, 10f)) : 6f)) / k;
                        }
                    }
                // Street lights down the cross streets.
                foreach (float c in cross)
                    for (float d = MathX.Max(bounds + 12f, Front(c - 6f, c - 6f)); d < t.Depth - 20f; d += 38f)
                    {
                        var p = At(c - 6f, side * d);
                        if (Off(p, d)) Pieces.Add(new ScenePiece("street_light", p.X, p.Y, Yaw(AlongAt(c))));
                    }
            }
        }
    }
}
