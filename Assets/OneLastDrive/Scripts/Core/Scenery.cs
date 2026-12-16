using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>One thing standing on the land: a model, where, which way it faces (degrees, as Unity turns), how big.</summary>
    public struct ScenePiece
    {
        public string Model;
        public float X, Z, Yaw, Scale;
        public float Phase;     // where a moving part starts (a turbine's blades, a pumpjack's beam), 0..1
        public float Rise;      // its height over Scale's: a patch of grass kept short on the ground it covers (Verges), else 1

        public ScenePiece(string model, float x, float z, float yaw, float scale = 1f, float phase = 0f, float rise = 1f)
        {
            Model = model; X = x; Z = z; Yaw = yaw; Scale = scale; Phase = phase; Rise = rise;
        }
    }

    /// <summary>
    /// The plants whose foot lies on the slope (SceneryView and the preview shear them to it): a cornfield's 6 m patches
    /// and the verge's runs of grass. Stood level, each patch's flat foot hung over the ground downhill and sank into it
    /// uphill, and on a slope a field's edge stood as a stair of blocks, read as stacked hay bales (page 2's hairpins,
    /// 14 Dec 2026). Sheared, not tilted: the stalks stay upright and only their feet follow the ground. Trees, bushes and
    /// cacti stand level on their one trunk.
    /// </summary>
    public static class PlantSlope
    {
        public static bool Follows(string model) =>
            model == "corn_patch" || model == "verge_grass" || model == "prairie_grass" || Verges.IsShort(model);

        /// <summary>The ground's rise per metre along x and along z under a plant, taken 2 m either side of its middle
        /// (a patch's half width), at most 1 in 2.</summary>
        public static Vector2 At(Func<float, float, float> ground, float x, float z)
        {
            const float r = 2f;
            float gx = (ground(x + r, z) - ground(x - r, z)) / (2f * r), gz = (ground(x, z + r) - ground(x, z - r)) / (2f * r);
            return new Vector2(MathX.Clamp(gx, -0.5f, 0.5f), MathX.Clamp(gz, -0.5f, 0.5f));
        }
    }

    /// <summary>
    /// Everything standing on a level's land off the road, laid out once from the land's own grid and seed
    /// (owner, 29 Nov 2026: "Create and place the assets ... build the world for the two levels"; after drive-2099's
    /// island, whose verges, cover, crop fields and farms are laid by rule, never by hand):
    /// <list type="bullet">
    /// <item>farmsteads (Farmstead.Layout) on the section roads, and every kilometre or so along the highway itself,
    /// facing their road: the house behind its lawn, a drive to the barnyard, the barn, shed and bins square round it,
    /// a windbreak behind;</item>
    /// <item>hedgerows along some field edges, and in Illinois woodlots;</item>
    /// <item>pole lines down the section roads;</item>
    /// <item>round bales lying in some pasture and stubble near the road;</item>
    /// <item>in Oklahoma, a wind farm's rows on the high ground and pumpjacks nodding on their gravel pads, and red
    /// sandstone outcrops on the rough ground and in the pastures.</item>
    /// </list>
    /// Nothing stands in the drivable corridor, near the level's own roadside buildings, or in a town (the towns are
    /// laid separately). The view draws it all instanced (SceneryView); the previews draw the same list.
    /// </summary>
    public sealed class SceneryPlan
    {
        public const float Reach = 1700f;          // how far off the road the land is dressed; the horizon takes over
        public readonly List<ScenePiece> Pieces = new List<ScenePiece>();
        public readonly List<Vector2> Farmsteads = new List<Vector2>();
        /// <summary>The wires along the pole lines (PowerLines), each a polyline.</summary>
        public readonly List<Vector3[]> Wires = new List<Vector3[]>();
        private readonly Landscape _land;
        private readonly LandDef _def;
        private readonly Rng _rng;

        public SceneryPlan(Landscape land)
        {
            _land = land;
            _def = land.Def;
            _rng = new Rng(_def.Seed * 7919 + 17);
            float sec = Landscape.Section;
            // Every quarter-mile cell of the grid the dressed land touches.
            var corners = new[]
            {
                land.ToGrid(land.Min.X - Reach, land.Min.Y - Reach), land.ToGrid(land.Max.X + Reach, land.Min.Y - Reach),
                land.ToGrid(land.Min.X - Reach, land.Max.Y + Reach), land.ToGrid(land.Max.X + Reach, land.Max.Y + Reach),
            };
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            foreach (var c in corners) { u0 = MathX.Min(u0, c.X); u1 = MathX.Max(u1, c.X); v0 = MathX.Min(v0, c.Y); v1 = MathX.Max(v1, c.Y); }
            int cu0 = (int)Math.Floor(u0 / sec), cu1 = (int)Math.Floor(u1 / sec), cv0 = (int)Math.Floor(v0 / sec), cv1 = (int)Math.Floor(v1 / sec);
            var cells = new List<(int cu, int cv)>();
            for (int cu = cu0; cu <= cu1; cu++)
                for (int cv = cv0; cv <= cv1; cv++)
                {
                    var mid = land.FromGrid((cu + 0.5f) * sec, (cv + 0.5f) * sec);
                    if (land.OffRoad(mid.X, mid.Y) < Reach + sec * 0.7f) cells.Add((cu, cv));
                }

            Farmsteads.AddRange(land.LevelFarms);          // the level's own farms: the others keep away from them
            HighwayFarms();
            foreach (var (cu, cv) in cells) Farmsteads_(cu, cv);
            if (!_land.Open) foreach (var (cu, cv) in cells) Hedgerows(cu, cv);   // no field edges in the desert
            if (_def.Style == LandStyle.Cornbelt) foreach (var (cu, cv) in cells) Woodlot(cu, cv);
            if (!_land.Open) foreach (var (cu, cv) in cells) Poles(cu, cv);     // the desert has no section roads to line
            foreach (var (cu, cv) in cells) Bales(cu, cv);
            if (_def.WindFarm) foreach (var (cu, cv) in cells) Turbines(cu, cv);
            if (_def.Style == LandStyle.RedPlains) Pumpjacks(cells);
            if (_land.RedRock) Outcrops(cells);
            if (_def.Style == LandStyle.Cornbelt) Landmarks(cells);
            if (_def.Style == LandStyle.RedPlains) Cedars(cells);
            if (_def.ScarpTo > _def.ScarpFrom) ScarpJunipers(cells);
            if (_def.Style == LandStyle.Cornbelt) Fieldstones(cells);
            if (_land.Open) DesertPlants(cells);
            RiverTrees();
            BluffWoods();
            if (_def.OpenSide != 0) Pieces.RemoveAll(p => _land.OnOpenSide(p.X, p.Z, 60f));   // the side-on camera's side
        }

        // ------------------------------------------------------------------ where things may stand

        /// <summary>Clear of the road (and the level's own buildings beside it), of towns, and on farmable ground.</summary>
        private bool Free(float x, float z, float offRoad)
        {
            if (_land.OffRoad(x, z) < offRoad) return false;
            if (_land.TownAt(x, z) > 0.02f) return false;
            if (_land.Wild(x, z) > 0.3f) return false;
            return true;
        }

        /// <summary>
        /// Whether a desert plant can stand somewhere (DesertPlants): as Free, but on the rock too (Land.Rock: the
        /// canyon's talus and ledges, the buttes' and escarpments' slopes) where it is gentler than 31 degrees. Until 16
        /// Dec 2026 Free kept every plant off the rock, and page 8's canyon stood on bare smooth orange skirts.
        /// </summary>
        private bool Grows(float x, float z, float offRoad) =>
            _land.OffRoad(x, z) >= offRoad && _land.TownAt(x, z) <= 0.02f && _land.Wet(x, z) <= 0.3f &&
            (_land.Rock(x, z) <= 0.3f || _land.Steep(x, z) < 0.6f);

        private bool NearFarm(float x, float z, float r)
        {
            foreach (var f in Farmsteads) if (Vector2.DistanceSquared(f, new Vector2(x, z)) < r * r) return true;
            return false;
        }

        private static float Yaw(Vector2 dir) => MathX.Atan2(dir.X, dir.Y) * 180f / MathX.Pi;

        private float H(float a, float b, float salt) => Landscape.Hash12(a * 1.37f + _def.Seed * 3.1f + salt * 7.7f, b * 0.91f - salt * 5.3f);

        private void Tree(float x, float z, bool dryland = false)
        {
            if (!Free(x, z, 70f) || _land.Cleared(x, z)) return;
            // On dry ground (western Oklahoma) eastern red cedar most, as it takes every fence line and draw there, then
            // dead trees and a cottonwood now and then (owner's photographs, 29 Nov 2026); in Illinois cottonwoods.
            float u = _rng.Value();
            string model = dryland ? (u < 0.3f ? "tree_dead" : u < 0.8f ? "tree_cedar" : "tree_cottonwood")
                                   : (u < 0.12f ? "tree_dead" : "tree_cottonwood");
            Pieces.Add(new ScenePiece(model, x, z, _rng.Range(0f, 360f), _rng.Range(0.85f, 1.35f)));
            if (_rng.Chance(0.45f))
                Pieces.Add(new ScenePiece("bush", x + _rng.Range(-4f, 4f), z + _rng.Range(-4f, 4f), _rng.Range(0f, 360f), _rng.Range(0.8f, 1.5f)));
        }

        /// <summary>
        /// Cottonwoods, a dead one now and then, and scrub along each river's banks, as Illinois rivers run through the
        /// fields in a ribbon of trees (page 2's Vermilion, docs/NINE_LEVELS.md). None within 40 m of a road, so the view
        /// of the water from the road stays open (in the Unity check of 30 Nov 2026, trees on the bluff hid the river
        /// from the hairpins), and none in the water where the river winds back on itself.
        /// </summary>
        private void RiverTrees()
        {
            foreach (var r in _def.Rivers)
                for (int i = 0; i + 1 < r.Points.Count && !r.Sea; i++)       // (the sea has its beach: no cottonwoods on the sand)
                {
                    Vector2 a = r.Points[i], along = r.Points[i + 1] - a;
                    float len = along.Length();
                    if (len < 1f) continue;
                    along /= len;
                    var across = new Vector2(along.Y, -along.X);
                    for (float t = 0f; t < len; t += 9f)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            if (_rng.Chance(0.35f)) continue;
                            var p = a + along * (t + _rng.Range(-3f, 3f)) + across * (side * (r.Half + _rng.Range(2f, r.Banks + 6f)));
                            if (_land.InWater(p.X, p.Y, 2f) || _land.OffRoad(p.X, p.Y) < 40f) continue;
                            if (_land.TownAt(p.X, p.Y) > 0.02f || _land.Cleared(p.X, p.Y)) continue;
                            float u = _rng.Value();
                            string model = u < 0.1f ? "tree_dead" : u < 0.35f ? "bush" : "tree_cottonwood";
                            Pieces.Add(new ScenePiece(model, p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(0.85f, 1.35f)));
                        }
                }
        }

        /// <summary>
        /// Woods over a river's bluffs (RiverDef.Bluffs), as they stand over the Mississippi above St. Louis: thick up the
        /// ravines, cottonwoods crowding into groves with a red cedar among them; open glades on the spurs between, grass
        /// with a cedar or a bush here and there; thinner on the bench by the water. The trees come in clumps, and the
        /// clumps thicken and thin over 70 m or so. Until 15 Dec 2026 one tree stood in every 24 m cell, so from the high
        /// shot the bluffs were an orchard on a lawn (owner, 14 Dec 2026: "Don't miss the details of each asset"). Only
        /// within the trees' draw reach of the road (1,300 m, SceneryView), as no other tree is ever seen, and none
        /// within 40 m of a road.
        /// </summary>
        private void BluffWoods()
        {
            const float cell = 24f, reach = 1300f;
            foreach (var r in _def.Rivers)
            {
                if (r.Bluffs <= 0f) continue;
                for (int i = 0; i + 1 < r.Points.Count; i++)
                {
                    Vector2 a = r.Points[i], along = r.Points[i + 1] - a;
                    float len = along.Length();
                    if (len < 1f) continue;
                    along /= len;
                    var out_ = new Vector2(-along.Y, along.X) * r.BluffSide;     // toward the bluffs' bank
                    for (float t = 0f; t < len; t += cell)
                        for (float d = r.Half + 4f; d < r.Half + 1000f; d += cell)
                        {
                            var c = a + along * (t + _rng.Range(-0.4f, 0.4f) * cell) + out_ * (d + _rng.Range(-0.4f, 0.4f) * cell);
                            float rise = r.Bluff(c.X, c.Y, out float woods, out float ravine);
                            float face = MathX.SmoothStep(0.05f, 0.4f, rise);            // 0 on the bench, 1 up the face and on
                            float glade = face * (1f - ravine);
                            float clump = 0.4f + 1.2f * (0.5f + 0.5f * Noise.Value2D(c.X / 70f, c.Y / 70f, 91));
                            // Trees in the cell: 0.9 on the bench, 2 in a ravine, 0.25 on a glade, as the clumps have it.
                            float n = woods * MathX.Lerp(0.9f, MathX.Lerp(0.25f, 2f, ravine), face) * clump;
                            int count = (int)(n + _rng.Value());
                            for (int k = 0; k < count; k++)
                            {
                                var p = c + _rng.InsideCircle(4f + 4f * count);
                                if (_land.InWater(p.X, p.Y, 3f)) continue;
                                float off = _land.OffRoad(p.X, p.Y);
                                if (off < 40f || off > reach || _land.TownAt(p.X, p.Y) > 0.02f || _land.Cleared(p.X, p.Y)) continue;
                                float u = _rng.Value(), bush = MathX.Lerp(0.12f, 0.35f, glade), cedar = bush + 0.12f + 0.38f * glade;
                                string model = u < 0.05f ? "tree_dead" : u < bush ? "bush" : u < cedar ? "tree_cedar" : "tree_cottonwood";
                                float size = model == "tree_cedar" ? _rng.Range(0.7f, 1.2f) : _rng.Range(0.9f, 1.55f) * (1f - 0.25f * glade);
                                Pieces.Add(new ScenePiece(model, p.X, p.Y, _rng.Range(0f, 360f), size));
                            }
                        }
                }
            }
        }

        // ------------------------------------------------------------------ farmsteads

        /// <summary>
        /// Lays a farm's plan (Farmstead.Layout) where at(along, out) puts it, facing the road (face, degrees): its
        /// lawns and gravel into the land, its buildings and trees onto it. Its trees and yard light keep 14 m from every
        /// road's centre line. If any building or bin would stand within 25 m of one, the farm isn't laid at all and this
        /// returns false: the checks before it looked only at the house and the back of the farm, and on page 5, where
        /// the highway doubles back 80 m away, a farm facing the return leg put its barn on the outbound leg (owner,
        /// 14 Dec 2026: "there is house in the middle of the road").
        /// </summary>
        private bool Lay(Farmstead.Plan plan, System.Func<float, float, Vector2> at, float face)
        {
            foreach (var part in plan.Parts)
            {
                var w = at(part.Along, part.Out);
                if (part.Solid && _land.OffRoad(w.X, w.Y) < 25f) return false;
            }
            foreach (var g in plan.Grounds)
            {
                var w = at(g.Along, g.Out);
                (g.Lawn ? _land.Yards : _land.Lots).Add(new Vector3(w.X, w.Y, g.Radius));
            }
            foreach (var part in plan.Parts)
            {
                var w = at(part.Along, part.Out);
                if (!part.Solid && _land.OffRoad(w.X, w.Y) < 14f) continue;
                Pieces.Add(new ScenePiece(part.Model, w.X, w.Y, face + part.Yaw, part.Scale, part.Phase));
            }
            return true;
        }

        /// <summary>
        /// A farmstead on each mile-line side of the cell, now and then, facing its gravel section road.
        /// </summary>
        private void Farmsteads_(int cu, int cv)
        {
            // (Not by the hash alone: at FarmChance 0 a hash of exactly 0 still laid one, in Albuquerque; 1 Dec 2026.)
            if (_def.FarmChance <= 0f || _land.Open) return;
            float sec = Landscape.Section;
            bool corn = _def.Style == LandStyle.Cornbelt;
            for (int side = 0; side < 4; side++)
            {
                // The side's line and whether it's a mile line (a section road runs there).
                bool alongU = side < 2;                       // the side runs along u (it's at a fixed v)
                int line = side == 0 ? cv : side == 1 ? cv + 1 : side == 2 ? cu : cu + 1;
                if (line % Landscape.MileCells != 0) continue;
                if (H(cu, cv, 20 + side) > _def.FarmChance * 0.35f) continue;
                float t = 0.22f + 0.56f * H(cu, cv, 30 + side);
                float inward = side == 0 || side == 2 ? 1f : -1f;
                Vector2 edgeG = alongU ? new Vector2((cu + t) * sec, line * sec) : new Vector2(line * sec, (cv + t) * sec);
                Vector2 inG = alongU ? new Vector2(0f, inward) : new Vector2(inward, 0f);
                Vector2 alongG = alongU ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
                Vector2 oG = edgeG + inG * 64f;
                var o = _land.FromGrid(oG.X, oG.Y);
                if (!Free(o.X, o.Y, 115f) || NearFarm(o.X, o.Y, 360f)) continue;
                // The grid's axes in world xz; the drive starts at the gravel road's edge, 4 m off its line.
                var inW = _land.FromGrid(inG.X, inG.Y);
                var alW = _land.FromGrid(alongG.X, alongG.Y);
                var e = _land.FromGrid(edgeG.X, edgeG.Y);
                if (Lay(Farmstead.Layout(_rng, corn), (a, i) => e + alW * a + inW * (i + 4f), Yaw(-inW))) Farmsteads.Add(o);
            }
        }

        /// <summary>
        /// Farms along the highway itself, as Route 66 has them: one every kilometre or so in the corn belt (fewer out
        /// west), on either side, facing it, its drive off the highway's shoulder. Not in towns, rough country or
        /// near the level's own farms and buildings, and only where the road runs straight enough for the farm to sit
        /// square to it.
        /// </summary>
        private void HighwayFarms()
        {
            // None where the level has no farms (the cities, the desert): until 1 Dec 2026 these were laid regardless,
            // and the owner's recording of page 8 showed farmhouses and hay bales in Arizona.
            if (_def.FarmChance <= 0f || _land.Open) return;
            var main = _land.Track.Main;
            bool corn = _def.Style == LandStyle.Cornbelt;
            var rng = new Rng(_def.Seed * 7919 + 211);
            float edge = main.HalfWidth + main.Shoulder + 2f;
            float gap0 = corn ? 750f : 1300f, gap1 = corn ? 1300f : 2300f;
            for (float s = rng.Range(200f, 600f); s < main.Length - 250f; s += rng.Range(gap0, gap1))
            {
                float sign = rng.Chance(0.5f) ? 1f : -1f;
                var plan = Farmstead.Layout(rng, corn);
                // Straight enough: the road turns under 12 degrees along the farm's front.
                float yaw0 = main.Sample(s - plan.HalfAlong).Yaw, yaw1 = main.Sample(s + plan.HalfAlong).Yaw;
                float turn = MathX.Abs(MathX.Atan2(MathX.Sin(yaw1 - yaw0), MathX.Cos(yaw1 - yaw0)));
                if (turn > 0.21f) continue;
                Vector2 At(float a, float o) { var w = main.WorldAt(s + a, sign * (edge + o)); return new Vector2(w.X, w.Z); }
                var house = At(0f, 24f);
                var back = At(0f, plan.Depth);
                if (_land.TownAt(house.X, house.Y) > 0.02f || _land.TownAt(back.X, back.Y) > 0.02f) continue;
                if (_land.Wild(house.X, house.Y) > 0.3f || NearFarm(house.X, house.Y, 420f) || _land.NearLevelBuilding(house.X, house.Y, 140f)) continue;
                var f = main.Sample(s);
                float face = f.Yaw * MathX.Rad2Deg + (sign > 0 ? -90f : 90f);
                if (Lay(plan, At, face)) Farmsteads.Add(house);
            }
        }

        // ------------------------------------------------------------------ trees

        /// <summary>Now and then a cell's edge (off the mile lines) grows a hedgerow along most of its length.</summary>
        private void Hedgerows(int cu, int cv)
        {
            float sec = Landscape.Section;
            for (int side = 0; side < 2; side++)
            {
                bool alongU = side == 0;
                int line = alongU ? cv : cu;
                if (line % Landscape.MileCells == 0) continue;    // the mile lines carry roads and poles instead
                if (H(cu, cv, 60 + side) > _def.TreeLines) continue;
                float a0 = H(cu, cv, 70 + side) * 0.3f, a1 = a0 + 0.5f + 0.5f * H(cu, cv, 80 + side);
                float step = _def.Style == LandStyle.Cornbelt ? 9f : 14f;
                for (float t = a0 * sec; t < MathX.Min(a1, 1f) * sec; t += step * _rng.Range(0.8f, 1.3f))
                {
                    if (_rng.Chance(0.12f)) { t += step * 2f; continue; }
                    Vector2 g = alongU ? new Vector2(cu * sec + t, line * sec) : new Vector2(line * sec, cv * sec + t);
                    var p = _land.FromGrid(g.X + _rng.Range(-1.5f, 1.5f), g.Y + _rng.Range(-1.5f, 1.5f));
                    if (NearFarm(p.X, p.Y, 110f)) continue;
                    Tree(p.X, p.Y, _def.Style == LandStyle.RedPlains);
                }
            }
        }

        /// <summary>In about one cell in ten, a woodlot in a corner: a clump of cottonwoods and scrub.</summary>
        private void Woodlot(int cu, int cv)
        {
            if (H(cu, cv, 90) > 0.1f) return;
            float sec = Landscape.Section;
            var cG = new Vector2((cu + (H(cu, cv, 91) < 0.5f ? 0.18f : 0.82f)) * sec, (cv + (H(cu, cv, 92) < 0.5f ? 0.18f : 0.82f)) * sec);
            float rx = 40f + 50f * H(cu, cv, 93), ry = 35f + 40f * H(cu, cv, 94);
            int n = 25 + (int)(35 * H(cu, cv, 95));
            for (int i = 0; i < n; i++)
            {
                var d = _rng.InsideCircle(1f);
                var p = _land.FromGrid(cG.X + d.X * rx, cG.Y + d.Y * ry);
                if (NearFarm(p.X, p.Y, 110f) || !Free(p.X, p.Y, 100f)) continue;
                Tree(p.X, p.Y);
            }
        }

        // ------------------------------------------------------------------ poles, bales, turbines, pumpjacks

        /// <summary>A pole line down one side of every section road, a pole every 55 m.</summary>
        private void Poles(int cu, int cv)
        {
            float sec = Landscape.Section;
            for (int side = 0; side < 2; side++)
            {
                bool alongU = side == 0;
                int line = alongU ? cv : cu;
                if (line % Landscape.MileCells != 0) continue;
                var dir = _land.FromGrid(alongU ? 1f : 0f, alongU ? 0f : 1f);
                var poles = new List<PowerLines.Pole>();
                for (float t = 0f; t < sec; t += 55f)
                {
                    Vector2 g = alongU ? new Vector2(cu * sec + t, line * sec + 8.5f) : new Vector2(line * sec + 8.5f, cv * sec + t);
                    var p = _land.FromGrid(g.X, g.Y);
                    if (!Free(p.X, p.Y, 45f) || _land.OffRoad(p.X, p.Y) > 1400f)
                    {
                        PowerLines.AddLine(poles, Wires);     // a pole left out ends the run of wire
                        poles.Clear();
                        continue;
                    }
                    float yaw = Yaw(dir) + _rng.Range(-3f, 3f);
                    Pieces.Add(new ScenePiece("telephone_pole", p.X, p.Y, yaw));
                    poles.Add(new PowerLines.Pole(new Vector3(p.X, _land.Height(p.X, p.Y), p.Y), yaw));
                }
                PowerLines.AddLine(poles, Wires);
            }
        }

        /// <summary>
        /// Round bales left where the baler dropped them in some pasture, stubble and wheat fields near the road: a few
        /// loose rows down the windrows, 30 to 50 m apart along them, each bale wandering off its line, some fields' bales
        /// already hauled to a short stack at the field's corner. (Two to four rows of four to nine bales 22 m apart, as
        /// they lay until 14 Dec 2026, stood on the horizon in Unity as an unbroken wall of bales: a row running away
        /// from the camera stacks its bales one behind another. Owner, 14 Dec 2026: "Don't miss the details of each
        /// asset. It should look amazing.")
        /// </summary>
        private void Bales(int cu, int cv)
        {
            float sec = Landscape.Section;
            for (int k = 0; k < 2; k++)
            {
                if (H(cu, cv, 100 + k) > 0.3f) continue;
                var cG = new Vector2((cu + 0.2f + 0.6f * H(cu, cv, 110 + k)) * sec, (cv + 0.2f + 0.6f * H(cu, cv, 120 + k)) * sec);
                var c = _land.FromGrid(cG.X, cG.Y);
                var f = _land.FieldAt(c.X, c.Y);
                if (f.Crop != Crop.Pasture && f.Crop != Crop.Stubble && f.Crop != Crop.Wheat) continue;
                if (!Free(c.X, c.Y, 60f) || _land.OffRoad(c.X, c.Y) > 900f) continue;
                var rowDir = _land.FromGrid(f.RowsAlongU ? 1f : 0f, f.RowsAlongU ? 0f : 1f);
                var across = new Vector2(-rowDir.Y, rowDir.X);
                if (H(cu, cv, 150 + k) < 0.3f)
                {
                    // Hauled: a line of five to ten at the field's edge, end to end, face to face.
                    int n = 5 + (int)(6 * H(cu, cv, 160 + k));
                    for (int i = 0; i < n; i++)
                    {
                        var p = c + rowDir * (i * 1.58f) + across * _rng.Range(-0.12f, 0.12f);
                        if (Free(p.X, p.Y, 60f))
                            Pieces.Add(new ScenePiece("hay_bale", p.X, p.Y, Yaw(rowDir) + 90f + _rng.Range(-3f, 3f), _rng.Range(0.97f, 1.02f)));
                    }
                    continue;
                }
                int rows = 1 + (int)(2.5f * H(cu, cv, 130 + k)), per = 3 + (int)(4 * H(cu, cv, 140 + k));
                for (int r = 0; r < rows; r++)
                {
                    float start = _rng.Range(0f, 30f), gap = _rng.Range(30f, 50f);
                    for (int i = 0; i < per; i++)
                    {
                        if (_rng.Chance(0.3f)) continue;
                        var p = c + rowDir * (start + i * gap + _rng.Range(-9f, 9f)) + across * (r * 45f + _rng.Range(-6f, 6f));
                        if (!Free(p.X, p.Y, 60f)) continue;
                        Pieces.Add(new ScenePiece("hay_bale", p.X, p.Y, Yaw(rowDir) + 90f + _rng.Range(-40f, 40f), _rng.Range(0.95f, 1.05f)));
                    }
                }
            }
        }

        /// <summary>A wind farm on the high ground: in the cells where the land rises, about 330 m apart, all
        /// facing into the south-west wind.</summary>
        private void Turbines(int cu, int cv)
        {
            float sec = Landscape.Section;
            for (float a = 0.5f; a < 1f; a += 1f)
                for (float b = 0.5f; b < 1f; b += 1f)
                {
                    var p = _land.FromGrid((cu + a) * sec, (cv + b) * sec);
                    if (_land.Relief(p.X, p.Y) < _def.Relief * 0.25f) continue;
                    float off = _land.OffRoad(p.X, p.Y);
                    if (off < 520f || off > 2500f || !Free(p.X, p.Y, 520f)) continue;
                    Pieces.Add(new ScenePiece("wind_turbine", p.X, p.Y, 225f + _rng.Range(-6f, 6f), 1f, _rng.Value()));
                }
        }

        /// <summary>
        /// The far towns' landmarks, as L1_key_art and L10 have them standing in the haze: a grain elevator, and often
        /// a water tower beside it, a kilometre or more off the road (the route66 kit's Meshy models).
        /// </summary>
        private void Landmarks(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            foreach (var (cu, cv) in cells)
            {
                if (H(cu, cv, 190) > 0.05f) continue;
                var p = _land.FromGrid((cu + 0.3f + 0.4f * H(cu, cv, 191)) * sec, (cv + 0.3f + 0.4f * H(cu, cv, 192)) * sec);
                float off = _land.OffRoad(p.X, p.Y);
                if (off < 900f || off > 1650f || !Free(p.X, p.Y, 900f) || NearFarm(p.X, p.Y, 200f)) continue;
                float yaw = _rng.Range(0f, 360f);
                Pieces.Add(new ScenePiece("grain_elevator", p.X, p.Y, yaw));
                if (_rng.Chance(0.6f))
                {
                    float a = (yaw + 90f + _rng.Range(-30f, 30f)) * MathX.Deg2Rad;
                    float r = _rng.Range(45f, 80f);
                    Pieces.Add(new ScenePiece("water_tower", p.X + MathF.Sin(a) * r, p.Y + MathF.Cos(a) * r, _rng.Range(0f, 360f)));
                }
            }
        }

        /// <summary>
        /// Red sandstone outcrops (the route66 kit's sculpted rocks; owner, 29 Nov 2026: "Each and every tree, plant,
        /// grass, mountains, rocks ... should be cinematic and realistic"): a boulder or two with smaller rocks round
        /// them, on the rough ground most, clear of the road's corridor, towns and farmyards.
        /// </summary>
        private void Outcrops(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            foreach (var (cu, cv) in cells)
                for (int k = 0; k < 4; k++)
                {
                    var p = _land.FromGrid((cu + 0.05f + 0.9f * H(cu, cv, 170 + k)) * sec, (cv + 0.05f + 0.9f * H(cu, cv, 180 + k)) * sec);
                    float wild = _land.Wild(p.X, p.Y);
                    if (H(cu, cv, 160 + k) > 0.18f + 0.6f * wild) continue;
                    float off = _land.OffRoad(p.X, p.Y);
                    if (off < 40f || off > 1400f || _land.TownAt(p.X, p.Y) > 0.02f || NearFarm(p.X, p.Y, 120f) || _land.OnBeach(p.X, p.Y)) continue;
                    int big = _rng.Range(1, 3), small = _rng.Range(2, 7);
                    for (int i = 0; i < big + small; i++)
                    {
                        bool large = i < big;
                        float a = _rng.Range(0f, MathX.Pi * 2f), r = i == 0 ? 0f : _rng.Range(large ? 3f : 2.5f, large ? 6f : 9f);
                        Pieces.Add(new ScenePiece(large ? "rock_large" : "rock_small", p.X + MathF.Cos(a) * r, p.Y + MathF.Sin(a) * r,
                            _rng.Range(0f, 360f), large ? _rng.Range(0.6f, 1.3f) : _rng.Range(0.6f, 1.5f)));
                    }
                }
        }

        /// <summary>
        /// Lone eastern red cedars dotting western Oklahoma's pastures and scrub (owner, 29 Nov 2026: "use them
        /// effectively in the demo levels"): a few a cell, never in a ploughed or sown field, a farmyard or a town.
        /// </summary>
        private void Cedars(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            foreach (var (cu, cv) in cells)
                for (int k = 0; k < 6; k++)
                {
                    if (H(cu, cv, 200 + k) > 0.35f) continue;
                    var p = _land.FromGrid((cu + 0.06f + 0.88f * H(cu, cv, 210 + k)) * sec, (cv + 0.06f + 0.88f * H(cu, cv, 220 + k)) * sec);
                    var crop = _land.FieldAt(p.X, p.Y).Crop;
                    if (crop != Crop.Pasture && crop != Crop.Scrub && crop != Crop.Fallow) continue;
                    if (!Free(p.X, p.Y, 80f) || _land.Cleared(p.X, p.Y) || NearFarm(p.X, p.Y, 100f)) continue;
                    Pieces.Add(new ScenePiece("tree_cedar", p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(0.6f, 1.25f)));
                }
        }

        /// <summary>
        /// An escarpment's junipers (Landscape.ScarpFace; page 6's caprock): one-seed junipers 2.5 to 4.5 m tall dotted
        /// down its red slopes in stands, few on the cap rock, as they stand on the caprock's breaks in eastern New
        /// Mexico. (The face was bare until 15 Dec 2026: the rough ground keeps the farm's cedars off it, and the
        /// switchbacks came down past smooth red banks with nothing on them; preview, 6:3800. Scattered evenly they
        /// stood like a ski run's firs, and in a row along the skyline at the rim.) One try to 400 m2, out to 700 m
        /// from the road: beyond, the ground's own paint carries the face.
        /// </summary>
        private void ScarpJunipers(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            var cap = _land.Cap();
            foreach (var (cu, cv) in cells)
                for (int k = 0; k < 400; k++)
                {
                    var p = _land.FromGrid((cu + H(cu, cv, 7000 + k)) * sec, (cv + H(cu, cv, 7500 + k)) * sec);
                    float face = _land.ScarpFace(p.X, p.Y);
                    if (face < 0.3f) continue;
                    float stand = 0.5f + 0.5f * Noise.Value2D(p.X / 55f, p.Y / 55f, _def.Seed * 13 + 61);   // stands 50 m or so across
                    float onCap = MathX.SmoothStep(cap.X - cap.Y, cap.X - 0.4f * cap.Y, _land.Lie(p.X, p.Y));
                    if (H(cu, cv, 8000 + k) > face * MathX.SmoothStep(0.42f, 0.7f, stand) * (1f - 0.85f * onCap)) continue;
                    float off = _land.OffRoad(p.X, p.Y);
                    if (off < 16f || off > 700f || _land.Cleared(p.X, p.Y)) continue;
                    Pieces.Add(new ScenePiece("tree_cedar", p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(0.3f, 0.52f)));
                }
        }

        /// <summary>
        /// Which of the five saguaros (Game/Saguaro.cs) stands somewhere, by a pick 0..1: a young one with no arms, one
        /// arm, two, an old one with four, or one with a drooping arm, in about the shares a stand of them has.
        /// </summary>
        public static string SaguaroKind(float pick) =>
            pick < 0.2f ? "saguaro_young" : pick < 0.4f ? "saguaro_one" : pick < 0.72f ? "saguaro" : pick < 0.9f ? "saguaro_old" : "saguaro_droop";

        /// <summary>Which of the three fan palms (Game/Palm.cs) stands somewhere, by a pick 0..1: most the middle
        /// height, a quarter short and a quarter tall.</summary>
        public static string PalmKind(float pick) => pick < 0.25f ? "palm_fan_short" : pick < 0.75f ? "palm_fan" : "palm_fan_tall";

        /// <summary>The open land's lone tree and its size, by a pick 0..1: New Mexico's small junipers, or on the coast
        /// (page 9) a live oak, round and spreading, 6 to 9.5 m tall (the cottonwood's broad crown, kept small).</summary>
        public static (string model, float scale) OpenTree(LandStyle style, float pick) =>
            style == LandStyle.Coast ? ("tree_cottonwood", 0.42f + 0.23f * pick) : ("tree_cedar", 0.45f + 0.45f * pick);

        /// <summary>
        /// The open land's plants (owner, 1 Dec 2026: the new pages should match the look art; frame 8 is a saguaro over
        /// dense dark scrub under red cliffs): creosote bushes (chaparral on the coast) thick near the road and thinning
        /// out, and in the Sonoran desert (LandDef.Saguaros, page 8) saguaros standing through them, or else New
        /// Mexico's junipers (page 7) or the coast's live oaks (page 9). Fewer the further from the road, where the
        /// ground's own painted scrub (ComicGroundPaint.cginc) carries it.
        /// </summary>
        private void DesertPlants(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            // Where the desert has dry washes (Landscape.Wash), none in their sand, and the flats between thinner (three
            // fifths): the brush grows along their banks (WashBrush), and page 8 draws a tenth more bushes in all.
            bool washes = _def.WashSpacing > 0f;
            foreach (var (cu, cv) in cells)
            {
                // 260 tries a cell, a bush every 25 m or so by the road (160 left it every 32 m, sparse beside frame 8's
                // thick scrub; 14 Dec 2026), on hash salts of their own (the saguaros' are 420 to 533).
                for (int k = 0; k < 260; k++)
                {
                    var p = _land.FromGrid((cu + H(cu, cv, 3000 + k)) * sec, (cv + H(cu, cv, 4000 + k)) * sec);
                    float off = _land.OffRoad(p.X, p.Y);
                    if (off > 380f || (washes && _land.Wash(p.X, p.Y, out _) > 0.3f)) continue;
                    // Thick near, thinning out, and half as thick on the rock as on the flat.
                    float keep = (1f - MathX.SmoothStep(40f, 380f, off)) * (1f - 0.5f * _land.Rock(p.X, p.Y)) * (washes ? 0.6f : 1f);
                    if (H(cu, cv, 5000 + k) > keep) continue;
                    if (!Grows(p.X, p.Y, 18f) || _land.Cleared(p.X, p.Y) || _land.FieldAt(p.X, p.Y).Crop == Crop.RedDirt) continue;
                    // Creosote 1 to 2.5 m tall (the bush model is 1.5 m), and now and then a small juniper.
                    bool tree = H(cu, cv, 6000 + k) < 0.06f;
                    var lone = OpenTree(_def.Style, 0f);
                    Pieces.Add(tree ? new ScenePiece(lone.model, p.X, p.Y, _rng.Range(0f, 360f), lone.scale * _rng.Range(0.75f, 1.1f))
                                    : new ScenePiece("bush", p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(0.75f, 1.5f)));
                }
                if (washes) WashBrush(cu, cv);
                for (int k = 0; k < 24; k++)
                {
                    var p = _land.FromGrid((cu + H(cu, cv, 420 + k)) * sec, (cv + H(cu, cv, 450 + k)) * sec);
                    float off = _land.OffRoad(p.X, p.Y);
                    float keep = _def.Saguaros ? 1f - 0.85f * MathX.SmoothStep(120f, 900f, off) : 0.25f;
                    if (H(cu, cv, 480 + k) > keep || off > 1400f) continue;
                    if (!Grows(p.X, p.Y, 16f) || _land.Cleared(p.X, p.Y) || (washes && _land.Wash(p.X, p.Y, out _) > 0.3f)) continue;
                    float yaw = _rng.Range(0f, 360f), pick = _rng.Value();
                    var lone = _def.Saguaros ? (SaguaroKind(H(cu, cv, 510 + k)), 0.8f + 0.4f * pick) : OpenTree(_def.Style, pick);
                    Pieces.Add(new ScenePiece(lone.Item1, p.X, p.Y, yaw, lone.Item2));
                }
            }
        }

        /// <summary>
        /// The brush along the dry washes' banks (Landscape.Wash): desert broom and creosote half as big again as on the
        /// flats, thick at the sand's edge and thinning out over a dozen metres, with small trees among them, a third at
        /// the edge (on page 8 mesquite, the cottonwood's crown kept low; elsewhere the open land's tree). From above
        /// they line each wash dark on both sides, as washes are seen across the Sonoran desert. Each try is a point
        /// anywhere in the cell taken straight across to the middle of the nearest wash, so they fall evenly along the
        /// washes, about one to every 7 m of each bank by the road, fewer out to 500 m. Then a row of bushes in the two
        /// metres at the sand's edge, one to every 4 m of each bank by the road (8 m in New Mexico), gone by 260 m,
        /// where the ground's painted brush lines them. (Kept by chance from tries anywhere, one in twenty fell on a bank,
        /// and twice as thick there read as no more than the flats round them from page 8's high camera; preview, 16
        /// Dec 2026. Spread over the dozen metres alone, page 8's drone saw banks no thicker than the flats; Unity
        /// wash135, 16 Dec 2026.)
        /// </summary>
        private void WashBrush(int cu, int cv)
        {
            float sec = Landscape.Section;
            float a = _def.WashAngleDeg * MathX.Deg2Rad;
            var acrossD = new Vector2(-MathF.Sin(a), MathF.Cos(a));
            int row = _def.Saguaros ? 340 : 170;
            for (int k = 0; k < row; k++)
            {
                var g = new Vector2((cu + H(cu, cv, 12000 + k)) * sec, (cv + H(cu, cv, 12400 + k)) * sec);
                var w = _land.WashMiddle(ref g);
                if (w.W < 1f) continue;
                // (That side's own bank: each side is ragged on its own, by up to a metre.)
                float side = H(cu, cv, 12800 + k) < 0.5f ? -1f : 1f;
                var e = Landscape.WashAt(g + acrossD * side * w.W, _def.WashSpacing, a, _def.Seed);
                g += acrossD * side * (e.W + 0.3f + 2f * H(cu, cv, 13200 + k));
                var p = _land.FromGrid(g.X, g.Y);
                if (_land.Wash(p.X, p.Y, out _) > 0.3f) continue;
                if (H(cu, cv, 13600 + k) > 1f - MathX.SmoothStep(40f, 260f, _land.OffRoad(p.X, p.Y))) continue;
                if (!Grows(p.X, p.Y, 18f) || _land.Cleared(p.X, p.Y) || _land.FieldAt(p.X, p.Y).Crop == Crop.RedDirt) continue;
                Pieces.Add(new ScenePiece("bush", p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(1.2f, 2.3f)));
            }
            for (int k = 0; k < 180; k++)
            {
                var g = new Vector2((cu + H(cu, cv, 9000 + k)) * sec, (cv + H(cu, cv, 9400 + k)) * sec);
                var w = _land.WashMiddle(ref g);
                if (w.W < 1f) continue;                                    // not running here
                float side = H(cu, cv, 9800 + k) < 0.5f ? -1f : 1f, r = H(cu, cv, 10200 + k);
                g += acrossD * side * (w.W + 0.6f + 11f * r * r);
                var p = _land.FromGrid(g.X, g.Y);
                float bed = _land.Wash(p.X, p.Y, out float bank);
                if (bed > 0.3f || bank < 0.15f) continue;
                float off = _land.OffRoad(p.X, p.Y);
                if (H(cu, cv, 10600 + k) > 1f - MathX.SmoothStep(60f, 500f, off)) continue;
                if (!Grows(p.X, p.Y, 18f) || _land.Cleared(p.X, p.Y) || _land.FieldAt(p.X, p.Y).Crop == Crop.RedDirt) continue;
                bool tree = H(cu, cv, 11000 + k) < 0.35f * (1f - r);
                var t = _def.Saguaros ? ("tree_cottonwood", 0.3f) : OpenTree(_def.Style, 0.5f);
                Pieces.Add(tree ? new ScenePiece(t.Item1, p.X, p.Y, _rng.Range(0f, 360f), t.Item2 * _rng.Range(0.75f, 1.15f))
                                : new ScenePiece("bush", p.X, p.Y, _rng.Range(0f, 360f), _rng.Range(1.1f, 2.1f)));
            }
        }

        /// <summary>
        /// Illinois fieldstones: the granite erratics the plough turns up, which the farmer rolls to the field's corner
        /// (owner, 29 Nov 2026: "use them effectively in the demo levels"). A pile of one to four at about a third of
        /// the cells' corners, in off the section road and its verge, clear of farmyards and the highway.
        /// </summary>
        private void Fieldstones(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            foreach (var (cu, cv) in cells)
            {
                if (H(cu, cv, 230) > 0.35f) continue;
                bool lowU = H(cu, cv, 231) < 0.5f, lowV = H(cu, cv, 232) < 0.5f;
                float gu = (lowU ? cu : cu + 1) * sec + (lowU ? 9f : -9f), gv = (lowV ? cv : cv + 1) * sec + (lowV ? 9f : -9f);
                var p = _land.FromGrid(gu, gv);
                if (!Free(p.X, p.Y, 30f) || _land.Cleared(p.X, p.Y) || NearFarm(p.X, p.Y, 80f)) continue;
                int n = _rng.Range(1, 5);
                for (int i = 0; i < n; i++)
                {
                    float a = _rng.Range(0f, MathX.Pi * 2f), r = i == 0 ? 0f : _rng.Range(1.2f, 3.2f);
                    Pieces.Add(new ScenePiece("rock_granite", p.X + MathF.Cos(a) * r, p.Y + MathF.Sin(a) * r, _rng.Range(0f, 360f),
                        i == 0 ? _rng.Range(0.8f, 1.3f) : _rng.Range(0.45f, 0.9f)));
                }
            }
        }

        /// <summary>Pumpjacks scattered over the fields, each on its own gravel pad.</summary>
        private void Pumpjacks(List<(int cu, int cv)> cells)
        {
            float sec = Landscape.Section;
            foreach (var (cu, cv) in cells)
            {
                if (H(cu, cv, 150) > 0.14f) continue;
                var p = _land.FromGrid((cu + 0.15f + 0.7f * H(cu, cv, 151)) * sec, (cv + 0.15f + 0.7f * H(cu, cv, 152)) * sec);
                float off = _land.OffRoad(p.X, p.Y);
                if (off < 140f || off > 1500f || !Free(p.X, p.Y, 140f) || NearFarm(p.X, p.Y, 150f)) continue;
                _land.Lots.Add(new Vector3(p.X, p.Y, 16f));
                Pieces.Add(new ScenePiece("pumpjack", p.X, p.Y, _rng.Range(0f, 360f), 1f, _rng.Value()));
            }
        }
    }
}
