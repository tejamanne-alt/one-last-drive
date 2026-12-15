using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The structure of a bridge the game builds (a LevelDef.Bridges entry without its own Model), as flat quads seen from
    /// both sides, each one colour, in the world: the deck's sides and underside, its piers, and along its edges either
    /// concrete barriers with a steel rail and lamp standards (page 1's Skyway) or a riveted through truss (page 3's Chain
    /// of Rocks). WorldView meshes the quads; the cloud preview (tools/preview) draws the same ones, so a bridge can be
    /// looked at without Unity. (Until 14 Dec 2026 this was WorldView's alone, and the preview drew no bridges: the
    /// Unity tour then showed the Skyway's parapets as flat salmon slabs and the truss as plain brown boxes, where frame 3
    /// has dark steel, laced members and gusset plates. The owner, 14 Dec 2026: "Don't miss the details of each asset.")
    /// </summary>
    public sealed class BridgeFrame
    {
        /// <summary>A flat quad, A B C D round its edge, seen from both sides, in one colour (linear-ish sRGB, 0 to 1).</summary>
        public struct Quad { public Vector3 A, B, C, D, Colour; }

        public readonly List<Quad> Quads = new List<Quad>();

        public static readonly Vector3 Concrete = new Vector3(0.6f, 0.58f, 0.54f);
        // Frame 3's truss: painted steel weathered to a blue-grey, its faces L* 20 to 38 against a wet road of 20. At
        // 0.25 it drew near black in the rain's shade (Unity tour3, page 3 at 3240: L* 1.4); vertical faces get half
        // the overcast light the road does, so the paint has to be this pale to read as frame 3's mid grey.
        public static readonly Vector3 Steel = new Vector3(0.6f, 0.63f, 0.66f);
        public static readonly Vector3 Rust = new Vector3(0.31f, 0.24f, 0.2f);
        public static readonly Vector3 Galvanised = new Vector3(0.52f, 0.53f, 0.53f);
        // Page 9's pier: timber weathered silver-brown (art/references/pier_deck_views.png), and its lamps' painted iron.
        public static readonly Vector3 Weathered = new Vector3(0.52f, 0.47f, 0.4f);
        public static readonly Vector3 Iron = new Vector3(0.17f, 0.19f, 0.18f);

        private readonly RoadPath _main;
        private readonly float _edge;

        private BridgeFrame(RoadPath main)
        {
            _main = main;
            _edge = main.HalfWidth + main.Shoulder;
        }

        /// <summary>
        /// The parts of bridge <paramref name="br"/> along [s0, s1] of the main road. <paramref name="ground"/> is the land's
        /// height at a point (the piers go down to it). Over a collapsing stretch the view builds the piers alone
        /// (<paramref name="piersOnly"/>) and each span's deck, edges and truss on their own (<paramref name="deckOnly"/>),
        /// to fall.
        /// </summary>
        public static BridgeFrame Build(TrackNetwork track, BridgeDef br, float s0, float s1, Func<float, float, float> ground,
                                        bool piersOnly = false, bool deckOnly = false)
        {
            var f = new BridgeFrame(track.Main);
            if (br.Model != null)   // a bridge of its own model (page 9's pier), laid as the level's props: its railing alone
            {
                if (br.RailSide != 0 && !piersOnly) f.Timber(br, s0, s1);
                return f;
            }
            if (!piersOnly) f.Deck(br, s0, s1);
            if (!deckOnly) f.Piers(br, s0, s1, ground);
            if (!piersOnly)
            {
                if (br.Truss) f.Truss(br, s0, s1);
                else f.Barriers(br, s0, s1);
            }
            return f;
        }

        /// <summary>
        /// Where a street bridge over the main road at <paramref name="s"/> (LevelDef.Crossings) lands: how far either side
        /// of the road's centre line its deck reaches, to the path along a channel's rim (Landscape.ChannelBank), and the
        /// land's height at its left and right ends, which its street runs straight between (TownStreet.DeckA). Reach 0
        /// where the road isn't down a channel deep enough to pass under one.
        /// </summary>
        public static (float reach, float left, float right) Deck(TrackNetwork track, Landscape land, float s)
        {
            var main = track.Main;
            if (land.ChannelDepth(s, main.Sample(MathX.Clamp(s, 0f, main.Length)).Position.Y) < 6f) return (0f, 0f, 0f);
            float reach = land.ChannelBank().Y;
            Vector3 l = main.WorldAt(s, -reach), r = main.WorldAt(s, reach);
            return (reach, land.Height(l.X, l.Z), land.Height(r.X, r.Z));
        }

        /// <summary>The structure of street bridge <paramref name="cr"/> (LevelDef.Crossings): its street's blacktop is the
        /// town's (TownPlan), the rest is here.</summary>
        public static BridgeFrame Crossing(TrackNetwork track, CrossingDef cr, Landscape land)
        {
            var f = new BridgeFrame(track.Main);
            var (reach, left, right) = Deck(track, land, cr.S);
            if (reach > 0f) f.Street(cr, reach, left, right, land.Height);
            return f;
        }

        // ------------------------------------------------------------------ primitives

        private Vector3 W(float s, float d, float y) => _main.WorldAt(MathX.Clamp(s, 0f, _main.Length), d, y);

        /// <summary>The road's direction and its right, level, at s.</summary>
        private (Vector3 along, Vector3 right) Frame(float s)
        {
            var a = W(s + 0.5f, 0f, 0f) - W(s - 0.5f, 0f, 0f);
            a.Y = 0f;
            a = Vector3.Normalize(a);
            return (a, new Vector3(a.Z, 0f, -a.X));
        }

        private void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 col) => Quads.Add(new Quad { A = a, B = b, C = c, D = d, Colour = col });

        /// <summary>A beam from a to b, w wide along <paramref name="side"/> (across it, if zero: level, square to it) and h deep
        /// square to both: a chord, a column, a strut. Its four faces lit a little differently, as a print would shade them.</summary>
        private void Beam(Vector3 a, Vector3 b, float w, float h, Vector3 col, Vector3 side = default)
        {
            var f = Vector3.Normalize(b - a);
            if (side == default)
            {
                var up = MathF.Abs(f.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY;
                side = Vector3.Cross(up, f);
            }
            var r = Vector3.Normalize(side - f * Vector3.Dot(side, f)) * (w * 0.5f);
            var u = Vector3.Normalize(Vector3.Cross(f, r)) * (h * 0.5f);
            Vector3 a0 = a - r - u, a1 = a + r - u, a2 = a + r + u, a3 = a - r + u;
            Vector3 b0 = b - r - u, b1 = b + r - u, b2 = b + r + u, b3 = b - r + u;
            Add(a0, a1, b1, b0, col * 0.8f);
            Add(a1, a2, b2, b1, col);
            Add(a2, a3, b3, b2, col * 1.1f);
            Add(a3, a0, b0, b3, col * 0.9f);
        }

        /// <summary>A flat bar from a to b, w wide along <paramref name="side"/>: a lacing bar, a plate seen edge on.</summary>
        private void Strip(Vector3 a, Vector3 b, float w, Vector3 side, Vector3 col)
        {
            var f = Vector3.Normalize(b - a);
            var r = Vector3.Normalize(side - f * Vector3.Dot(side, f)) * (w * 0.5f);
            Add(a - r, a + r, b + r, b - r, col);
        }

        private static float Hash(float x, float y)
        {
            float h = MathF.Sin(x * 12.9898f + y * 78.233f) * 43758.547f;
            return h - MathF.Floor(h);
        }

        // ------------------------------------------------------------------ deck and piers

        private void Deck(BridgeDef br, float s0, float s1)
        {
            // A truss stands on the deck past the road's edge, so there the deck runs on under it, 0.7 m: with the deck's
            // edge at the road's, the ground 9 m below showed through a slot along the truss's foot as a strip of grass
            // (page 3, preview, 15 Dec 2026).
            float e = _edge + (br.Truss ? 0.7f : 0f), deck = br.Deck;
            for (float s = s0; s < s1 - 0.01f; s += 4f)
            {
                float t = MathF.Min(s + 4f, s1);
                if (br.Truss)
                    foreach (float side in new[] { -1f, 1f })
                        Add(W(s, side * _edge, -0.04f), W(t, side * _edge, -0.04f), W(t, side * e, -0.04f), W(s, side * e, -0.04f), Concrete * 0.7f);
                // The deck's edge (its fascia, weathered darker at the drip line) and its underside in the shade.
                Add(W(s, -e, 0f), W(t, -e, 0f), W(t, -e, -deck), W(s, -e, -deck), Concrete * 0.8f);
                Add(W(s, e, 0f), W(t, e, 0f), W(t, e, -deck), W(s, e, -deck), Concrete * 0.8f);
                Add(W(s, -e, -deck), W(t, -e, -deck), W(t, e, -deck), W(s, e, -deck), Concrete * 0.55f);
                // Two girders under it, a step down from the slab: the deck reads as a deck from the land, not a plank.
                foreach (float g in new[] { -0.55f, 0.55f })
                    Beam(W(s, g * e, -deck - 0.45f), W(t, g * e, -deck - 0.45f), 0.6f, 0.9f, Concrete * 0.62f);
            }
        }

        private void Piers(BridgeDef br, float s0, float s1, Func<float, float, float> ground)
        {
            // Two columns under each, with a cap beam across, every PierEvery metres.
            float e = _edge, first = br.S0 + br.PierEvery * 0.5f;
            for (float s = first + MathF.Ceiling((s0 - first) / br.PierEvery) * br.PierEvery; s < s1; s += br.PierEvery)
            {
                foreach (float d in new[] { -e + 1.6f, e - 1.6f })
                {
                    var top = W(s, d, -br.Deck - 0.9f);
                    float g = ground(top.X, top.Z) - 1.5f;
                    if (top.Y - g > 0.5f) Beam(top, new Vector3(top.X, g, top.Z), 1.6f, 1.6f, Concrete * 0.9f);
                }
                Beam(W(s, -e, -br.Deck - 0.9f), W(s, e, -br.Deck - 0.9f), 1.4f, 1f, Concrete * 0.85f);
            }
        }

        // ------------------------------------------------------------------ a street over a channel (page 9)

        /// <summary>
        /// A town street's bridge square across a channel, as the Los Angeles River's bridges of the 1920s and 30s are:
        /// a slab on five girders, haunched (deepest over the piers, rising in a long curve to mid-span and to the banks,
        /// so from the bed its fascia reads as an arch), on two pier walls along the walls' toes, out of the drivable
        /// corridor; raised walks either side of the street, a balustrade along each edge with pylons over the piers and
        /// at the ends, and an iron lamp standard on each pier's pylons. The girders run on into the walls' slopes, as a
        /// bridge seat does. Over the road and every metre the car can reach, the soffit stays 4 m up.
        /// </summary>
        private void Street(CrossingDef cr, float reach, float left, float right, Func<float, float, float> ground)
        {
            float s = cr.S, w0 = cr.Half + RoadSurface.StreetCurb, w1 = w0 + cr.Walk, w2 = w1 + 0.36f;
            float pier = _edge + Landscape.ChannelBed - 0.3f;
            var (along, _) = Frame(s);
            float Y(float d) => left + (right - left) * (d + reach) / (2f * reach);     // the land's either end, straight between
            float Soffit(float d)
            {
                float a = MathF.Abs(d);
                float haunch = a <= pier ? MathF.Pow(a / pier, 2.5f) : MathF.Pow(MathF.Max(0f, 1f - (a - pier) / (reach - 4f - pier)), 2f);
                return Y(d) - 0.45f - 1.2f - 1.3f * haunch;
            }
            // A point at d along the street (the road's right), x along the road, y metres up in the world.
            Vector3 P(float x, float d, float y) { var p = W(x, d, 0f); p.Y = y; return p; }

            // The slab and its girders, its fascia either side, and the walks on it, in 2 m lengths along the haunch.
            float[] girders = { -(w2 - 0.25f), -w2 * 0.5f, 0f, w2 * 0.5f, w2 - 0.25f };
            for (float d0 = -reach; d0 < reach - 0.01f; d0 += 2f)
            {
                float d1 = MathF.Min(d0 + 2f, reach);
                float b0 = Y(d0) - 0.45f, b1 = Y(d1) - 0.45f, f0 = Soffit(d0), f1 = Soffit(d1);
                Add(P(s - w2, d0, b0), P(s + w2, d0, b0), P(s + w2, d1, b1), P(s - w2, d1, b1), Concrete * 0.5f);
                foreach (float o in girders)
                {
                    float x0 = s + o - 0.25f, x1 = s + o + 0.25f;
                    if (o > -w2 * 0.75f) Add(P(x0, d0, b0), P(x0, d1, b1), P(x0, d1, f1), P(x0, d0, f0), Concrete * 0.62f);
                    if (o < w2 * 0.75f) Add(P(x1, d0, b0), P(x1, d1, b1), P(x1, d1, f1), P(x1, d0, f0), Concrete * 0.66f);
                    Add(P(x0, d0, f0), P(x1, d0, f0), P(x1, d1, f1), P(x0, d1, f1), Concrete * 0.5f);
                }
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = s + side * w2, a = s + side * w0, b = s + side * w1, top0 = Y(d0) + 0.28f, top1 = Y(d1) + 0.28f;
                    // The fascia, and a ring a hand proud of it along the soffit, so the haunch reads as an arch.
                    Add(P(x, d0, top0), P(x, d1, top1), P(x, d1, f1), P(x, d0, f0), Concrete * 0.86f);
                    float ring = x + side * 0.08f;
                    Add(P(ring, d0, f0), P(ring, d1, f1), P(ring, d1, f1 + 0.55f), P(ring, d0, f0 + 0.55f), Concrete * 0.95f);
                    Add(P(a, d0, top0), P(b, d0, top0), P(b, d1, top1), P(a, d1, top1), Concrete * (0.94f + 0.1f * Hash(d0, side)));
                    Add(P(a, d0, Y(d0) + 0.12f), P(a, d1, Y(d1) + 0.12f), P(a, d1, top1), P(a, d0, top0), Concrete * 0.85f);
                }
            }

            // The piers: walls along the toes, a cap beam across under the girders.
            foreach (float side in new[] { -1f, 1f })
            {
                float d = side * pier, top = Soffit(d) - 0.5f;
                var foot = P(s, d, 0f);
                foot.Y = ground(foot.X, foot.Z) - 0.6f;
                Beam(foot, P(s, d, top), 2f * w2 - 0.6f, 1.1f, Concrete * 0.82f, along);
                Beam(P(s - w2 - 0.05f, d, top + 0.25f), P(s + w2 + 0.05f, d, top + 0.25f), 1.5f, 0.5f, Concrete * 0.78f);
                // Over it on each fascia a pilaster, from the cap up to the pylon on the walk.
                foreach (float face in new[] { -1f, 1f })
                    Beam(P(s + face * (w2 + 0.1f), d, top), P(s + face * (w2 + 0.1f), d, Y(d) + 0.28f), 0.24f, 1f, Concrete * 0.92f, along);
            }

            // Along each edge: a moulding down the fascia, and the balustrade on the walk, a plinth and a cap rail, posts
            // dividing it into bays of 2.6 m or so, four balusters to a bay; pylons over the piers and at the ends, each
            // pier's with its lamp standard.
            float[] pylons = { -reach + 0.5f, -pier, pier, reach - 0.5f };
            foreach (float side in new[] { -1f, 1f })
            {
                float x = s + side * (w1 + 0.18f), m = s + side * (w2 + 0.09f);
                Beam(P(m, -reach, Y(-reach) + 0.1f), P(m, reach, Y(reach) + 0.1f), 0.2f, 0.32f, Concrete * 0.95f);
                Beam(P(x, -reach, Y(-reach) + 0.39f), P(x, reach, Y(reach) + 0.39f), 0.36f, 0.22f, Concrete * 0.92f);
                Beam(P(x, -reach, Y(-reach) + 1.3f), P(x, reach, Y(reach) + 1.3f), 0.44f, 0.16f, Concrete * 1.05f);
                for (int i = 0; i + 1 < pylons.Length; i++)
                {
                    int n = Math.Max(1, (int)MathF.Round((pylons[i + 1] - pylons[i]) / 2.6f));
                    float bay = (pylons[i + 1] - pylons[i]) / n;
                    for (int k = 0; k < n; k++)
                    {
                        float p0 = pylons[i] + k * bay;
                        if (k > 0) Beam(P(x, p0, Y(p0) + 0.28f), P(x, p0, Y(p0) + 1.22f), 0.36f, 0.36f, Concrete * 0.98f, along);
                        for (int j = 1; j <= 4; j++)
                        {
                            float q = p0 + bay * j / 5f;
                            Beam(P(x, q, Y(q) + 0.5f), P(x, q, Y(q) + 1.22f), 0.17f, 0.17f, Concrete * 0.9f, along);
                        }
                    }
                }
                foreach (float p in pylons)
                {
                    float y = Y(p) + 0.28f;
                    Beam(P(x, p, y), P(x, p, y + 1.5f), 0.7f, 0.9f, Concrete * 0.96f, along);
                    Beam(P(x, p, y + 1.5f), P(x, p, y + 1.62f), 0.86f, 1.06f, Concrete * 1.05f, along);
                    if (MathF.Abs(p) > pier + 0.1f) continue;
                    Beam(P(x, p, y + 1.62f), P(x, p, y + 6.4f), 0.16f, 0.16f, Iron, along);
                    Beam(P(x, p, y + 6.4f), P(x, p, y + 7.05f), 0.42f, 0.42f, Iron * 1.4f, along);
                    Beam(P(x, p, y + 7.05f), P(x, p, y + 7.15f), 0.56f, 0.56f, Iron, along);
                }
            }
        }

        // ------------------------------------------------------------------ concrete barriers (page 1's Skyway)

        /// <summary>
        /// Concrete barriers along both edges, in the safety-shape profile (a kerb, a shallow slope, then nearly upright to
        /// a narrow top 0.81 m up), cast in 6 m lengths with a dark joint between and each length a shade of its own, road
        /// grime along the foot; a steel rail on posts above, and a lamp standard every 48 m, by turns either side, its arm
        /// over the road. (A flat slab 0.9 m high was all there was: flat salmon in the Unity tour of 14 Dec 2026.)
        /// </summary>
        private void Barriers(BridgeDef br, float s0, float s1)
        {
            const float pour = 6f, joint = 0.08f;
            // The profile from the road side, (in from the outer face, up): toe, kerb, break, top's inner and outer edge.
            var prof = new[] { (0.61f, 0f), (0.61f, 0.076f), (0.43f, 0.33f), (0.15f, 0.81f), (0f, 0.81f), (0f, 0f) };
            float k0 = br.S0 + MathF.Floor((s0 - br.S0) / pour) * pour;
            for (float s = k0; s < s1 - 0.01f; s += pour)
            {
                float a = MathF.Max(s, s0), b = MathF.Min(s + pour - joint, s1), j = MathF.Min(s + pour, s1);
                if (j - a < 0.05f) continue;
                float tone = 0.94f + 0.1f * Hash(s, 3f);
                foreach (float side in new[] { -1f, 1f })
                {
                    float o = side * _edge;
                    for (int i = 0; i < prof.Length - 1; i++)
                    {
                        // The faces from the road up over the top and down the outside, darker at the foot (grime and spray).
                        float shade = i == 0 ? 0.62f : i == 1 ? 0.8f : i == 2 ? 0.95f : i == 3 ? 1.08f : 0.82f;
                        var (d0, y0) = prof[i];
                        var (d1, y1) = prof[i + 1];
                        float p0 = o - side * d0, p1 = o - side * d1;
                        if (b > a) Add(W(a, p0, y0), W(b, p0, y0), W(b, p1, y1), W(a, p1, y1), Concrete * (tone * shade));
                        // The joint at the length's end: a dark band across every face (a slot showed the faces' insides).
                        float jb = MathF.Max(a, b);
                        if (j > jb) Add(W(jb, p0, y0), W(j, p0, y0), W(j, p1, y1), W(jb, p1, y1), Concrete * (0.55f * shade));
                    }
                }
            }
            // The rail: a galvanised tube on posts every 3 m, 0.35 m over the barrier's top.
            for (float s = MathF.Ceiling(s0 / 3f) * 3f; s < s1 - 0.01f; s += 3f)
            {
                float t = MathF.Min(s + 3f, s1);
                foreach (float side in new[] { -1f, 1f })
                {
                    float d = side * (_edge - 0.08f);
                    Beam(W(s, d, 0.81f), W(s, d, 1.18f), 0.08f, 0.08f, Galvanised * 0.9f);
                    Beam(W(s, d, 1.16f), W(t, d, 1.16f), 0.1f, 0.08f, Galvanised);
                }
            }
            // Lamp standards: a pole off the barrier, a long arm over the lanes, the lamp's head at its end.
            for (float s = br.S0 + 24f + MathF.Ceiling((s0 - br.S0 - 24f) / 48f) * 48f; s < s1; s += 48f)
            {
                float side = ((int)MathF.Round((s - br.S0) / 48f) & 1) == 0 ? 1f : -1f;
                float d = side * (_edge - 0.1f);
                var foot = W(s, d, 0.81f);
                var top = W(s, d, 10.5f);
                Beam(foot, top, 0.22f, 0.22f, Galvanised * 0.85f);
                var tip = W(s, d - side * 3.2f, 10.9f);
                Beam(top, tip, 0.12f, 0.12f, Galvanised * 0.85f);
                Beam(tip, W(s, d - side * 3.9f, 10.85f), 0.36f, 0.16f, Galvanised * 0.6f);
            }
        }

        // ------------------------------------------------------------------ a timber pier's railing (page 9)

        /// <summary>
        /// A pier's railing as frame 9 has it, along one edge: weathered posts every 2.4 m, a cap rail 1.07 m up, two board
        /// rails under it on the deck's side, and every 24 m an iron lamp post 4.4 m tall, its arm reaching out over the
        /// deck to the lamp's shade.
        /// </summary>
        private void Timber(BridgeDef br, float s0, float s1)
        {
            float side = br.RailSide, d = side * br.RailOut, inner = d - side * 0.09f;
            const float bay = 2.4f;
            for (float s = br.S0 + MathF.Floor((s0 - br.S0) / bay) * bay; s < s1 - 0.01f; s += bay)
            {
                float a = MathF.Max(s, s0), b = MathF.Min(s + bay, s1), tone = 0.88f + 0.18f * Hash(s, 7f);
                if (s >= s0) Beam(W(s, d, 0f), W(s, d, 1.1f), 0.14f, 0.14f, Weathered * tone);
                if (b - a < 0.02f) continue;
                Beam(W(a, d, 1.1f), W(b, d, 1.1f), 0.2f, 0.07f, Weathered * 1.08f);
                Beam(W(a, inner, 0.74f), W(b, inner, 0.74f), 0.04f, 0.15f, Weathered * (tone * 0.96f));
                Beam(W(a, inner, 0.4f), W(b, inner, 0.4f), 0.04f, 0.15f, Weathered * (tone * 0.92f));
            }
            for (float s = br.S0 + 12f + MathF.Ceiling((s0 - br.S0 - 12f) / 24f) * 24f; s < s1; s += 24f)
            {
                var top = W(s, d, 4.4f);
                Beam(W(s, d, 0f), top, 0.13f, 0.13f, Iron);
                var tip = W(s, d - side * 0.75f, 4.6f);
                Beam(top, tip, 0.06f, 0.06f, Iron);
                Beam(tip, W(s, d - side * 0.75f, 4.3f), 0.42f, 0.42f, Iron * 1.3f);
            }
        }

        // ------------------------------------------------------------------ the truss (page 3's Chain of Rocks)

        /// <summary>
        /// A through truss each side, as frame 3 has it: bays of 8 m, a vertical at each panel point and one diagonal in
        /// each bay, by turns (Warren); the bottom chord an I-section at the deck, the top chord a box under a cover plate
        /// 6.5 m up. The verticals and diagonals are built-up members, two flats laced together by bars zigzagging between
        /// them on both faces; gusset plates join them at every panel point. Overhead, a strut at each panel point with
        /// knee braces down to the verticals and cross bracing in each bay; along the deck inside it, a pipe railing.
        /// </summary>
        private void Truss(BridgeDef br, float s0, float s1)
        {
            const float bay = 8f, high = 6.5f, foot = 0.85f, depth = 0.42f;
            float out_ = _edge + 0.35f;
            float k0 = br.S0 + MathF.Ceiling((s0 - br.S0) / bay - 0.001f) * bay;
            for (float s = k0; s < s1 - 0.01f; s += bay)
            {
                float e = MathF.Min(s + bay, br.S1);
                var (along, right) = Frame(s);
                bool up = ((int)MathF.Round((s - br.S0) / bay) & 1) == 0;
                foreach (float side in new[] { -1f, 1f })
                {
                    float d = side * out_;
                    float tone = 0.92f + 0.16f * Hash(s, side);
                    var steel = Steel * tone;
                    // The bottom chord: an I, flanges 0.42 m wide on a web 0.75 m deep, the rust worst down here.
                    var low = Vector3.Lerp(steel, Rust, 0.45f);
                    Beam(W(s, d, 0.45f), W(e, d, 0.45f), 0.05f, 0.75f, low * 0.9f);
                    Beam(W(s, d, 0.06f), W(e, d, 0.06f), depth, 0.05f, low);
                    Beam(W(s, d, 0.84f), W(e, d, 0.84f), depth, 0.05f, low);
                    // The top chord: a box, its cover plate a little wider.
                    Beam(W(s, d, high), W(e, d, high), 0.46f, 0.5f, steel);
                    Beam(W(s, d, high + 0.27f), W(e, d, high + 0.27f), 0.6f, 0.04f, steel * 1.05f);
                    // The vertical at the panel point, and the bay's diagonal.
                    Member(W(s, d, foot), W(s, d, high - 0.25f), right * side, along, steel);
                    var (pa, pb) = up ? (W(s, d, foot), W(e, d, high - 0.25f)) : (W(s, d, high - 0.25f), W(e, d, foot));
                    var diag = Vector3.Normalize(pb - pa);
                    Member(pa, pb, right * side, Vector3.Normalize(Vector3.Cross(right * side, diag)), steel * 0.96f);
                    // Gusset plates on both faces at the panel point, top and bottom: wide on the chord, tapering up the
                    // vertical, in the paint of what they join (the bottom ones in the chord's rust). Square, 1.5 m by
                    // 1.5 m and paler than the steel, the bottom ones read as grey boxes standing on the deck (checker's
                    // story run of page 3's outro, 15 Dec 2026: "a flat grey box sits at the right of the top panel").
                    foreach (float face in new[] { -1f, 1f })
                    {
                        float g = d + face * (depth * 0.5f + 0.03f);
                        Add(W(s - 0.7f, g, 0.06f), W(s + 0.7f, g, 0.06f), W(s + 0.3f, g, 1.3f), W(s - 0.3f, g, 1.3f), Vector3.Lerp(steel, Rust, 0.3f));
                        Add(W(s - 0.3f, g, high - 1.1f), W(s + 0.3f, g, high - 1.1f), W(s + 0.7f, g, high + 0.2f), W(s - 0.7f, g, high + 0.2f), steel);
                    }
                }
                // Overhead: the strut, its knee braces, and the bay's cross bracing.
                var strut = Steel * 0.9f;
                Beam(W(s, -out_, high + 0.05f), W(s, out_, high + 0.05f), 0.32f, 0.42f, strut);
                foreach (float side in new[] { -1f, 1f })
                    Beam(W(s, side * out_, high - 1.9f), W(s, side * (out_ - 1.9f), high - 0.1f), 0.16f, 0.16f, strut);
                if (e - s > 1f)
                {
                    Beam(W(s, -out_, high + 0.3f), W(e, out_, high + 0.3f), 0.12f, 0.12f, strut * 0.95f);
                    Beam(W(s, out_, high + 0.3f), W(e, -out_, high + 0.3f), 0.12f, 0.12f, strut * 0.95f);
                }
            }
            // The pipe railing along the deck inside the truss: posts every 2 m, a top rail and a mid rail, in the truss's
            // own paint. (Paler than it, 0.81, the railing beside the lens stood out as the lightest thing on the bridge,
            // L* 39 against the truss's 24: Unity truss check, 14 Dec 2026.)
            var rail = Steel;
            for (float s = MathF.Ceiling(s0 / 2f) * 2f; s < s1 - 0.01f; s += 2f)
            {
                float t = MathF.Min(s + 2f, s1);
                foreach (float side in new[] { -1f, 1f })
                {
                    float d = side * (_edge - 0.12f);
                    Beam(W(s, d, 0f), W(s, d, 1.08f), 0.07f, 0.07f, rail * 0.9f);
                    Beam(W(s, d, 1.05f), W(t, d, 1.05f), 0.07f, 0.07f, rail);
                    Beam(W(s, d, 0.55f), W(t, d, 0.55f), 0.05f, 0.05f, rail * 0.95f);
                }
            }
        }

        /// <summary>
        /// A built-up member from a to b in the truss's plane: two flats <paramref name="across"/> the road deep, a gap
        /// apart along <paramref name="inPlane"/>, and lacing bars zigzagging from one to the other on both faces, the far
        /// face's half a step on, so from an angle they cross as frame 3's do.
        /// </summary>
        private void Member(Vector3 a, Vector3 b, Vector3 across, Vector3 inPlane, Vector3 col)
        {
            const float gap = 0.34f, flat = 0.1f, depth = 0.42f, step = 0.9f;
            var p = inPlane * (gap * 0.5f);
            Beam(a - p, b - p, flat, depth, col, inPlane);
            Beam(a + p, b + p, flat, depth, col, inPlane);
            float len = Vector3.Distance(a, b);
            var f = (b - a) / len;
            int n = Math.Max(1, (int)(len / step));
            float k = len / n;
            foreach (float face in new[] { -1f, 1f })
            {
                var q = across * (face * (depth * 0.5f + 0.01f));
                float shift = face > 0f ? 0f : 0.5f;
                for (int i = 0; i < n; i++)
                {
                    float t0 = MathF.Min((i + shift) * k, len), t1 = MathF.Min((i + shift + 0.5f) * k, len), t2 = MathF.Min((i + shift + 1f) * k, len);
                    var x0 = a + f * t0 - p + q;
                    var x1 = a + f * t1 + p + q;
                    var x2 = a + f * t2 - p + q;
                    if (t1 > t0) Strip(x0, x1, 0.07f, Vector3.Cross(across, x1 - x0), col * 0.92f);
                    if (t2 > t1) Strip(x1, x2, 0.07f, Vector3.Cross(across, x2 - x1), col * 0.92f);
                }
            }
        }
    }
}
