using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The land's cornfields as the road sees them (owner, 29 Nov 2026: "The plantation and vegetation should look so real
    /// and cinematic. Use art look references"): in L1 and L10 the corn stands in walls taller than a man to the horizon,
    /// where the land's own fields were only painted on the ground, a low striped band. From the road, at a car's eye
    /// height, nothing beyond a cornfield's first rows shows over 2.7 m corn; so along both sides of the main road the
    /// first cornfield out is planted with corn_patch two deep, turned to the field's own rows, from where it starts
    /// (past its grass margin) out to 600 m. None in a town, on rough ground, on a section road, or where the level has
    /// planted its own corn already, and none on a page whose road runs through a city (page 1's Chicago: the corn
    /// stood in walls along the expressway, between it and the city's first streets). From a random sequence of its own.
    /// </summary>
    public static class Crops
    {
        private const float Step = 5.5f;        // along the road
        private const float Reach = 600f;       // how far out a field's wall is planted

        /// <summary>
        /// How much of a field's ground is plants standing up, 0 to 1, for the light through them looking toward a low
        /// sun (the ground shader's OLD_GrassThrough): grass and weeds whole, the corn and soy a little less (seen
        /// between their rows), wheat drilled into its stubble and the stubble itself half, chaparral and scrub less,
        /// ploughed ground and dirt none. The desert's fallow is its bare caliche, the coast's its golden grass. Lit as bare
        /// paint, page 5's pasture lay dark beside its glowing verge at last light (preview, 16 Dec 2026).
        /// </summary>
        public static float Stands(Crop crop, LandStyle style)
        {
            switch (crop)
            {
                case Crop.Pasture: return 1f;
                case Crop.Fallow: return style == LandStyle.Desert ? 0f : 0.9f;
                case Crop.Corn: return 0.8f;
                case Crop.Soy: return 0.7f;
                case Crop.Stubble: case Crop.Wheat: return 0.5f;
                case Crop.Scrub: return style == LandStyle.Desert ? 0f : 0.4f;
                default: return 0f;     // ploughed ground, red dirt
            }
        }

        public static List<ScenePiece> Plan(LevelDef def, Landscape land)
        {
            var pieces = new List<ScenePiece>();
            if (def.Land != null && def.Land.CityTo > def.Land.CityFrom) return pieces;
            var main = def.Track.Main;
            var rng = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 131);
            // The level's own corn, bucketed by 8 m.
            var planted = new HashSet<(int, int)>();
            foreach (var pp in def.Props)
            {
                if (pp.Model != "corn_patch") continue;
                var w = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D);
                planted.Add(((int)MathF.Floor(w.X / 8f), (int)MathF.Floor(w.Z / 8f)));
            }
            bool Planted(float x, float z)
            {
                int bx = (int)MathF.Floor(x / 8f), bz = (int)MathF.Floor(z / 8f);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        if (planted.Contains((bx + i, bz + j))) return true;
                return false;
            }
            float gridYaw = MathF.Atan2(land.Sin, land.Cos) * MathX.Rad2Deg;
            float start = main.HalfWidth + main.Shoulder + 4f;
            var across = new RoadIndex(def.Track, true);   // a tight bend's other leg (RoadIndex.Across)
            int open = def.Land != null ? def.Land.OpenSide : 0;   // a side-on camera's side: no corn walls there
            for (float s = 2f; s < main.Length - 2f; s += Step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (side == open) continue;
                    bool Plantable(float d)
                    {
                        var w = main.WorldAt(s, side * d);
                        var f = land.FieldAt(w.X, w.Z);
                        return f.Crop == Crop.Corn && f.EdgeDist >= 2.8f && f.RoadDist >= 8f && land.Wild(w.X, w.Z) <= 0.3f &&
                               land.LotAt(w.X, w.Z) <= 0.05f && land.YardAt(w.X, w.Z) <= 0.05f;
                    }
                    for (float d0 = start; d0 < Reach; d0 += 3f)
                    {
                        var w = main.WorldAt(s, side * d0);
                        if (land.TownAt(w.X, w.Z) > 0.05f) break;
                        if (!Plantable(d0)) continue;
                        if (Planted(w.X, w.Z) || across.Across(w.X, w.Z, d0)) break;
                        // Where the field starts, to 10 cm: found in 3 m steps, the wall's front came forward and back
                        // by whole steps along a field edge slanting from the road, and from across a hairpin it stood
                        // in blocks a step up or down from the next (Unity batch82, page 2 at 2391 m, 15 Dec 2026).
                        float d = d0;
                        for (float lo = MathF.Max(start, d0 - 3f), i = 0; i < 5 && d0 > start; i++)
                        {
                            float mid = (lo + d) * 0.5f;
                            if (Plantable(mid)) d = mid; else lo = mid;
                        }
                        // The field's first rows, and a second patch behind them.
                        var e = main.WorldAt(s, side * d);
                        float yaw = gridYaw + (land.FieldAt(e.X, e.Z).RowsAlongU ? 0f : 90f);
                        for (int k = 0; k < 2; k++)
                        {
                            float pd = d + 3.3f + k * 6f + rng.Range(0f, 0.5f);
                            var p = main.WorldAt(s + rng.Range(-1f, 1f), side * pd);
                            if (land.FieldAt(p.X, p.Z).Crop != Crop.Corn || across.Across(p.X, p.Z, pd)) break;
                            pieces.Add(new ScenePiece("corn_patch", p.X, p.Z, yaw + (rng.Chance(0.5f) ? 180f : 0f), rng.Range(0.95f, 1.05f)));
                        }
                        break;
                    }
                }
            }
            return pieces;
        }
    }
}
