using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The verges' overgrown grass (the route66 kit's verge_grass): in the owner's look references the road runs between
    /// tall, dry grass and weeds (L1_key_art, L10), where the game had bare ground. Runs of grass every 2.4 m down both
    /// sides of the main road, just beyond its shoulders, with a gap here and there; none in a town (lawns and
    /// pavements there), on another road (a detour, a cross street) or against the level's own props. Under and
    /// round them, the short grass that covers the verge (grass_tuft) in patches 5 to 15 m out: from a car the ground
    /// beside the road is grass standing up, which no painting on the ground can show (owner, 29 Nov 2026: "Each
    /// and every tree, plant, grass ... should be cinematic and realistic"). Each state's own: Illinois's brome,
    /// foxtail, Queen Anne's lace and chicory; Oklahoma's little bluestem, sideoats grama, yucca and snakeweed over
    /// buffalo grass (from the owner's photographs, 29 Nov 2026). Past the grass, at the fence line where the drivable
    /// corridor ends, what the owner's photographs bring to each state's roadside: in Illinois a pile of the granite
    /// fieldstones the plough turns up, in Oklahoma a lone eastern red cedar ("use them effectively in the demo levels").
    /// The desert's roadside (Arizona, New Mexico) is no wall of grass but bare red dirt: a creosote bush here and there
    /// and a few dry tufts, and at the fence line a saguaro (page 8) or a juniper (page 7). Southern California's
    /// (page 9) is golden grass with chaparral here and there, and at the fence line a live oak.
    /// </summary>
    public static class Verges
    {
        /// <summary>The verge's tall grass and short grass for the land's style.</summary>
        public static string Tall(LandStyle style) => style == LandStyle.RedPlains ? "prairie_grass" : style == LandStyle.Desert || style == LandStyle.Coast ? "bush" : "verge_grass";
        public static string Short(LandStyle style) =>
            style == LandStyle.Cornbelt ? "grass_tuft" : style == LandStyle.Desert ? "grass_bunch_desert" : "grass_tuft_prairie";
        public static bool IsShort(string model) => model == "grass_tuft" || model == "grass_tuft_prairie" || model == "grass_bunch_desert";
        /// <summary>The desert's cobble (a third of a metre to three-quarters across), drawn only near the camera.</summary>
        public const string Stone = "rock_cobble";
        /// <summary>How far off the verge's near-only pieces are drawn (SceneryView, High tier): the short grass, the cobbles.</summary>
        public static float NearReach(string model) => IsShort(model) ? 70f : model == Stone ? 100f : 0f;

        public static List<ScenePiece> Plan(LevelDef def, Landscape land)
        {
            var style = def.Land != null ? def.Land.Style : LandStyle.Cornbelt;
            string tall = Tall(style), low = Short(style);
            var pieces = new List<ScenePiece>();
            var main = def.Track.Main;
            var rng = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 61);
            // The level's props, bucketed by 8 m, to keep the grass off them. Not the ranch fence's bays: grass grows along
            // a fence line, and with the fence laid end to end (LevelKit.Fences) every bucket along it was bare, page 2's
            // tall grass gone from in front of the corn (preview, 16 Dec 2026).
            var props = new HashSet<(int, int)>();
            foreach (var pp in def.Props)
            {
                if (pp.Model == "fence_segment") continue;
                var w = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D);
                props.Add(((int)MathF.Floor(w.X / 8f), (int)MathF.Floor(w.Z / 8f)));
            }
            float edge = main.HalfWidth + main.Shoulder;
            var across = new RoadIndex(def.Track, true);   // a tight bend's other leg (RoadIndex.Across)
            int open = def.Land != null ? def.Land.OpenSide : 0;   // a side-on camera's side: only the short grass there
            bool desert = style == LandStyle.Desert, scrub = desert || style == LandStyle.Coast;   // scrub, not a wall of grass
            float tallStep = scrub ? 7f : 2.4f, tallGap = scrub ? 0.45f : 0.15f;
            bool Clear(Vector3 w)
            {
                if (land.TownAt(w.X, w.Z) > 0.05f || land.Cleared(w.X, w.Z)) return false;   // (a farm's lawn, drive or yard)
                if (land.InWater(w.X, w.Z, 2f)) return false;   // where a bend's verge runs down to a river
                if (props.Contains(((int)MathF.Floor(w.X / 8f), (int)MathF.Floor(w.Z / 8f)))) return false;
                var loc = def.Track.Locate(new Vector2(w.X, w.Z), default);
                return !(loc.Valid && loc.Path != 0 && MathF.Abs(loc.D) < def.Track.Paths[loc.Path].HalfWidth + def.Track.Paths[loc.Path].Shoulder + 1f);
            }
            // Nothing along a bridge: its deck runs on past the road's shoulder, and the grass there stood on it, in tufts
            // between the lane and the railing of page 3's truss (Unity tour4, 14 Dec 2026). Each piece is still drawn
            // from its sequence, so the grass past a bridge stays where it was.
            bool Bridged(float s) => land.BridgeAt(s) != null;
            // The grass is one model, so laid every 2.4 m along the road at one height its tall weeds came round on a beat,
            // and its single gaps cut it into blocks with square ends: past a hairpin it stood as a planted hedge, and far
            // off as a row of bales (page 2, 14 Dec 2026). So the runs come 1.6 to 3.2 m apart, turned up to 35 degrees off
            // the road (and moved out by as much as that brings their ends in), grow taller and shorter over stretches of
            // tens of metres, and break where it is thinnest, shorter and shorter toward each break. A grass verge has no
            // other breaks: a run left out here and there at random left a notch with a full-height square end either
            // side, a block of hay seen across the hairpins (Unity, page 2 at 2391 m, 15 Dec 2026). The desert's scrub
            // still comes and goes at random: its bushes stand alone.
            int seed = (def.Land != null ? def.Land.Seed : 1) * 31 + 7;
            for (int side = -1; side <= 1; side += 2)
            {
                if (side == open) continue;
                // Each side its own: shorter runs come closer together, so thin grass is a low fringe, not a row of
                // tufts set apart.
                for (float s = 2f, thin = 1f; s < main.Length - 2f; s += scrub ? tallStep : rng.Range(1.6f, 3.2f) * MathX.Lerp(0.4f, 1f, thin))
                {
                    float lush = Noise.Fbm1D(s / 24f + side * 57f, seed);      // -0.9..0.9, smooth over tens of metres
                    thin = MathX.SmoothStep(-0.42f, -0.12f, lush);
                    if (scrub ? rng.Chance(tallGap) : lush < -0.42f) continue;   // a break
                    if (def.Panel != null && s > def.Panel.StartS && side == def.Panel.Side) continue;   // the panel camera's side
                    var f = main.Sample(s);
                    float turn = scrub ? rng.Range(-12f, 12f) : rng.Range(-35f, 35f);
                    float d = side * (edge + 0.8f + MathF.Abs(MathF.Sin(turn * MathX.Deg2Rad)) * 1.5f + rng.Range(0f, scrub ? 9f : 2.2f));
                    var w = main.WorldAt(s, d);
                    if (!Clear(w) || across.Across(w.X, w.Z, d)) continue;  // a town, a prop, a detour's own road, a bend
                    float yaw = f.Yaw * MathX.Rad2Deg + turn + (rng.Chance(0.5f) ? 180f : 0f);
                    float scale = scrub ? rng.Range(0.6f, 1.2f)
                                : MathX.Clamp(0.9f + 0.45f * lush + rng.Range(-0.12f, 0.12f), 0.55f, 1.3f) * MathX.Lerp(0.3f, 1f, thin);
                    if (!Bridged(s)) pieces.Add(new ScenePiece(tall, w.X, w.Z, yaw, scale));
                }
            }
            // The short grass: patches 2 m by 1.6 m, about one every 1.8 m along and 1.5 m out, the first a metre past the
            // shoulder's edge (from 0.3 m a patch reached a metre onto the gravel, in front of the side-on camera's lane:
            // page 2, 14 Dec 2026), from a sequence of its own (so the tall grass above stays where it was). In drifts a
            // dozen metres across, close set, the patches overlapping into one cover, with mown ground between: left out
            // evenly at random, the patches stood apart all along the verge, and from page 2's crane each was a pale clump
            // with a dark foot, popcorn strewn on the verge (preview, 15 Dec 2026; owner, 14 Dec 2026: "Don't miss the
            // details of each asset"). The grass reaches 5 to 15 m out, wandering over tens of metres, and grows shorter
            // all the way out, then thins over the last part; a drift too is shorter and thinner to its edge, ragged at a
            // few metres. As thick at 10 m as at 1 m and cut off at 11 m, each drift packed to its edge, it lay beside page
            // 5's road as a bed with straight sides, glowing against the low sun on the bare pasture past it; thinned
            // outward all the way at full height, it was popcorn again round page 2's hairpin (preview, 16 Dec 2026).
            var rt = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 97);
            for (float s = 1f; s < main.Length - 1f; s += 1.8f)
            {
                var f = main.Sample(s);
                for (int side = -1; side <= 1; side += 2)
                {
                    float reach = MathX.Lerp(5f, 15f, MathX.SmoothStep(-0.45f, 0.45f, Noise.Fbm1D(s / 40f + side * 23f, seed + 5)));
                    for (float out_ = 1f; out_ < reach; out_ += 1.5f)
                    {
                        float keep = rt.Value(), dd = rt.Range(-0.4f, 0.4f), ds = rt.Range(-0.7f, 0.7f);
                        float yaw = f.Yaw * MathX.Rad2Deg + rt.Range(0f, 360f), scale = rt.Range(0.7f, 1.25f);
                        float d = side * (edge + (side == open ? 3f : 0f) + out_ + dd);   // (a side-on camera's side: below)
                        var w = main.WorldAt(s + ds, d);
                        // How far into a drift: a ragged noise cut at a narrow band, so a drift is grass all through and
                        // the ground between mown. (Cut across most of the noise's range, nearly every place was partway in,
                        // and a patch stood here and there all over: from page 2's crane at 1,992 m the lawn inside the
                        // hairpin was strewn with them; preview, 16 Dec 2026.)
                        float raw = (Noise.Value2D(w.X * 0.085f, w.Z * 0.085f, 53) + 0.35f * Noise.Value2D(w.X * 0.33f, w.Z * 0.33f, 59)) * 0.37f + 0.5f;
                        float drift = desert ? MathX.SmoothStep(0.28f, 0.72f, raw) : MathX.SmoothStep(0.42f, 0.58f, raw);
                        float height = 1f - MathX.SmoothStep(0.2f * reach, reach, out_);
                        // The desert's grass stands in bunches (grass_bunch_desert) a few metres apart between the scrub, each
                        // near full height: Oklahoma's 2 m patches of sod, in drifts as a grassland's are, overlapped into
                        // pale straw strips beside page 8's road, flat from the chase camera, mats on the dirt (preview,
                        // 16 Dec 2026).
                        float cover = desert ? MathX.Lerp(0.1f, 0.3f, drift) : MathX.Lerp(0.04f, 0.95f, drift);
                        if (keep > (1f - MathX.SmoothStep(0.6f * reach, reach, out_)) * cover) continue;
                        if (!Clear(w) || across.Across(w.X, w.Z, d)) continue;
                        // On a side-on camera's side, mown for 3 m past the shoulder and, beyond, under the camera's sight
                        // of the asphalt's edge (SideRig: 1.4 m up, 21 m out from the car, so 20 m from a wheel at the
                        // edge), as a share of the tallest patch (the tuft's 0.66 m by 1.375). Grown as on the far side, a
                        // drift by the shoulder stood 0.9 m high where that line passes 0.25 m up, over the near lane and
                        // the car's wheels (page 2 at 1740 m, preview tour, 16 Dec 2026; "Nothing may block the view of
                        // the road or the car", LEARNINGS). Only capped, the first metres were bare where the grass
                        // reaches 5 m, and the frame lost its foreground; moved out past the mown strip it keeps it.
                        // There the grass grows taller outward, toward the camera, as the line lets it, and none is
                        // shorter than a third: shorter outward as well, as seen from the road, it was a third high at
                        // most, and from page 2's crane the patches stood as small dark clods (preview, 16 Dec 2026).
                        float under = side == open ? MathF.Min(1f, 1.4f * (MathF.Abs(d) - main.HalfWidth) / 20f / 0.9f) : 1f;
                        float rise = (side == open ? 1f : MathX.Lerp(desert ? 0.8f : 0.45f, 1f, height)) * MathX.Lerp(desert ? 0.85f : 0.6f, 1.1f, drift) * under;
                        if (side == open && scale * rise < 0.35f) continue;
                        // A short patch keeps its ground: its height goes down, its width hardly. (Shrunk whole, a patch
                        // at a third of its height covered a ninth of its ground, and patches 1.8 m apart stood apart as
                        // tufts of pale grass on dark feet: a flock of sheep on the mown verge beside page 2's road at
                        // 1,200 m, at every drift's edge and its far reach; preview, 16 Dec 2026.) The desert's bunches
                        // stand alone, a smaller bunch smaller all over.
                        float wide = desert ? rise : MathF.Max(0.85f, MathF.Min(1f, rise));
                        if (!Bridged(s)) pieces.Add(new ScenePiece(low, w.X, w.Z, yaw, scale * wide, 0f, rise / wide));
                    }
                }
            }
            if (desert) pieces.AddRange(Stones(def, main, edge, Clear, across, Bridged));
            // At the fence line, every few hundred metres, from a sequence of its own (the grass stays where it was).
            var rf = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 131);
            bool corn = style == LandStyle.Cornbelt;
            for (float s = 60f + rf.Range(0f, 200f); s < main.Length - 60f; s += corn ? rf.Range(180f, 420f) : rf.Range(220f, 520f))
            {
                int side = rf.Chance(0.5f) ? 1 : -1;
                if (side == open) continue;
                // Past the corridor's edge (a pile's stones lie up to 2.6 m round its middle, so that is 3.5 m out at least).
                float dd = side * (main.BoundsHalfWidth + (corn ? rf.Range(3.5f, 9f) : rf.Range(4f, 14f)));
                var w = main.WorldAt(s, dd);
                if (!Clear(w) || across.Across(w.X, w.Z, dd)) continue;
                if (!corn)
                {
                    bool saguaro = desert && def.Land.Saguaros;
                    float yaw = rf.Range(0f, 360f), pick = rf.Value();
                    var tree = saguaro ? (SceneryPlan.SaguaroKind(Noise.Value2D(w.X * 0.37f, w.Z * 0.37f, 77) * 0.5f + 0.5f), 0.85f + 0.3f * pick)
                             : style == LandStyle.Coast ? SceneryPlan.OpenTree(style, pick) : ("tree_cedar", 0.6f + 0.55f * pick);
                    if (!Bridged(s)) pieces.Add(new ScenePiece(tree.Item1, w.X, w.Z, yaw, tree.Item2));
                    continue;
                }
                int n = rf.Range(1, 4);
                for (int i = 0; i < n; i++)
                {
                    float a = rf.Range(0f, MathX.Pi * 2f), r = i == 0 ? 0f : rf.Range(1.1f, 2.6f);
                    float yaw = rf.Range(0f, 360f), scale = i == 0 ? rf.Range(0.7f, 1.2f) : rf.Range(0.4f, 0.8f);
                    if (!Bridged(s)) pieces.Add(new ScenePiece("rock_granite", w.X + MathF.Cos(a) * r, w.Z + MathF.Sin(a) * r, yaw, scale));
                }
            }
            return pieces;
        }

        /// <summary>
        /// The desert's loose stones beside the road: knee-low cobbles, most within a few metres of the shoulder and
        /// fewer out to 25 m, in stony patches tens of metres across with barer ground between. The floor by page 8's
        /// road was a smooth brown sheet, and stones drawn in the ground's paint read as dark buttons (15 Dec 2026). From a
        /// sequence of their own, and none on the panel camera's side past its start.
        /// </summary>
        private static IEnumerable<ScenePiece> Stones(LevelDef def, RoadPath main, float edge, Func<Vector3, bool> clear,
                                                       RoadIndex across, Func<float, bool> bridged)
        {
            var rs = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 173);
            for (float s = 1f; s < main.Length - 1f; s += 2f)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        float u = rs.Value(), out_ = 1.2f + 24f * u * u, ds = rs.Range(-1f, 1f), keep = rs.Value();
                        float yaw = rs.Range(0f, 360f), scale = rs.Range(0.6f, 1.5f);
                        if (def.Panel != null && s > def.Panel.StartS && side == def.Panel.Side) continue;
                        float d = side * (edge + out_);
                        var w = main.WorldAt(s + ds, d);
                        float patch = Noise.Value2D(w.X * 0.045f, w.Z * 0.045f, 91) * 0.5f + 0.5f;
                        if (keep > 0.1f + 0.75f * MathX.SmoothStep(0.3f, 0.75f, patch)) continue;
                        if (!clear(w) || across.Across(w.X, w.Z, d) || bridged(s)) continue;
                        yield return new ScenePiece(Stone, w.X, w.Z, yaw, scale);
                    }
        }
    }
}
