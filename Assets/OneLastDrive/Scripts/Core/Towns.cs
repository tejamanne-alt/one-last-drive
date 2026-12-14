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
        public TownStreet(Vector2 a, Vector2 b, float half) { A = a; B = b; Half = half; }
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
        }

        /// <summary>Whether a lot is free: off everything taken, and <paramref name="r"/> off every detour's corridor
        /// (the truck stop, the motel lot).</summary>
        private bool Clear(in Lot lot, float r)
        {
            foreach (var t in _taken) if (t.Overlaps(lot)) return false;
            var n = _land.NearestRoad(lot.C.X, lot.C.Y, 60f);
            return !(n.Found && n.Path != 0 && n.Dist < n.Bounds + r);
        }

        private static float Yaw(Vector2 dir) => MathX.Atan2(dir.X, dir.Y) * 180f / MathX.Pi;

        /// <summary>A building on its lot, facing <paramref name="face"/>, if the lot is clear.</summary>
        private bool Build(string model, Vector2 c, Vector2 face, bool lawn, bool coastal = false)
        {
            var sz = Size[model];
            face = Vector2.Normalize(face);
            // Its walls and 0.25 m round them: neighbours at least half a metre apart.
            var lot = new Lot(c, face, sz.X * 0.5f + 0.25f, sz.Y * 0.5f + 0.25f);
            if (!Clear(lot, 0.5f * MathX.Max(sz.X, sz.Y) + 1f)) return false;
            _taken.Add(lot);
            Pieces.Add(new ScenePiece(model, c.X, c.Y, Yaw(face)));
            if (lawn)
            {
                _land.Yards.Add(new Vector3(c.X, c.Y, 16f));
                if (_rng.Chance(0.65f))
                {
                    var side = new Vector2(face.Y, -face.X) * (sz.X * 0.5f + 3f) * (_rng.Chance(0.5f) ? 1f : -1f);
                    var tree = c + side + face * _rng.Range(-3f, 6f);
                    // (A coast town's yard tree is a fan palm, as Los Angeles' streets have them.)
                    string kind = coastal ? SceneryPlan.PalmKind(_rng.Value()) : _rng.Chance(0.85f) ? "tree_cottonwood" : "tree_dead";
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
            // Cross streets every 90 m or so along the town's stretch.
            var cross = new List<float>();
            for (float s = t.S0 + 45f; s < t.S1 - 30f; s += 85f + _rng.Range(0f, 15f)) cross.Add(s);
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
            for (float d = 96f; d < t.Depth - 30f; d += 92f) backs.Add(d);

            foreach (float c in cross)
                for (int side = -1; side <= 1; side += 2)
                {
                    float far = backs.Count > 0 ? backs[backs.Count - 1] + 30f : t.Depth;
                    Streets.Add(new TownStreet(At(c, side * (bounds + 1f)), At(c, side * far), 4f));
                }
            foreach (float d in backs)
                for (int side = -1; side <= 1; side += 2)
                    for (float s = t.S0 + 10f; s < t.S1 - 10f; s += 20f)
                        Streets.Add(new TownStreet(At(s, side * d), At(MathX.Min(s + 20f, t.S1 - 10f), side * d), 4f));

            for (int side = -1; side <= 1; side += 2)
            {
                // The front row along Route 66, set back past the corridor and a pavement's width.
                for (float s = t.S0 + 12f; s < t.S1 - 12f;)
                {
                    string m = t.Downtown || _rng.Chance(0.5f) ? Store(t.Downtown, t.Adobe, t.Coastal) : House(t.Adobe, t.Coastal);
                    var sz = Size[m];
                    if (NearCross(s, sz.X * 0.5f)) { s += 8f; continue; }
                    float d = side * (bounds + 5f + sz.Y * 0.5f);
                    bool ok = Build(m, At(s + sz.X * 0.5f, d), -side * RightAt(s), !IsShop(m), t.Coastal);
                    s += sz.X + (ok ? (t.Downtown ? _rng.Range(0.5f, 3f) : _rng.Range(4f, 14f)) : 6f);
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
                            if (NearCross(s, sz.X * 0.5f)) { s += 8f; continue; }
                            float d = side * (bd + face * (4.5f + 3f + sz.Y * 0.5f));
                            if (MathX.Abs(d) > t.Depth) break;
                            var faceDir = side * face * -RightAt(s);
                            bool ok = Build(m, At(s + sz.X * 0.5f, d), faceDir, !shop, t.Coastal);
                            if (ok && m == "church") church = true;
                            s += sz.X + (ok ? (shop ? _rng.Range(0.5f, 2.5f) : _rng.Range(5f, 10f)) : 6f);
                        }
                    }
                // Street lights down the cross streets.
                foreach (float c in cross)
                    for (float d = bounds + 12f; d < t.Depth - 20f; d += 38f)
                    {
                        var p = At(c - 6f, side * d);
                        Pieces.Add(new ScenePiece("street_light", p.X, p.Y, Yaw(AlongAt(c))));
                    }
            }
        }
    }
}
