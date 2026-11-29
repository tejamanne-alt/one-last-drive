using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The verges' overgrown grass (the route66 kit's verge_grass): in the owner's look references the road runs between
    /// tall, dry grass and weeds (L1_key_art, L10), where the game had bare ground. Runs of grass every 2.4 m down both
    /// sides of the main road, just beyond its shoulders, with a gap here and there; none in a town (lawns and
    /// pavements there), on another road (a detour, a cross street) or against the level's own props.
    /// </summary>
    public static class Verges
    {
        public static List<ScenePiece> Plan(LevelDef def, Landscape land)
        {
            var pieces = new List<ScenePiece>();
            var main = def.Track.Main;
            var rng = new Rng((def.Land != null ? def.Land.Seed : 1) * 7919 + 61);
            // The level's props, bucketed by 8 m, to keep the grass off them.
            var props = new HashSet<(int, int)>();
            foreach (var pp in def.Props)
            {
                var w = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D);
                props.Add(((int)MathF.Floor(w.X / 8f), (int)MathF.Floor(w.Z / 8f)));
            }
            float edge = main.HalfWidth + main.Shoulder;
            for (float s = 2f; s < main.Length - 2f; s += 2.4f)
            {
                var f = main.Sample(s);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rng.Chance(0.15f)) continue;                       // a gap
                    float d = side * (edge + 0.8f + rng.Range(0f, 2.2f));
                    var w = main.WorldAt(s, d);
                    if (land.TownAt(w.X, w.Z) > 0.05f) continue;
                    if (props.Contains(((int)MathF.Floor(w.X / 8f), (int)MathF.Floor(w.Z / 8f)))) continue;
                    var loc = def.Track.Locate(new Vector2(w.X, w.Z), default);
                    if (loc.Valid && loc.Path != 0 && MathF.Abs(loc.D) < def.Track.Paths[loc.Path].HalfWidth + def.Track.Paths[loc.Path].Shoulder + 1f)
                        continue;                                           // a detour's own road
                    float yaw = f.Yaw * MathX.Rad2Deg + rng.Range(-12f, 12f) + (rng.Chance(0.5f) ? 180f : 0f);
                    pieces.Add(new ScenePiece("verge_grass", w.X, w.Z, yaw, rng.Range(0.8f, 1.2f)));
                }
            }
            return pieces;
        }
    }
}
