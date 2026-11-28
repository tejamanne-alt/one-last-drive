// Exports a chase-cam view of a level's land for render_land.py: the land's tiles and the strip beside the road
// (Core's own LandTiles and RoadStrip), the road, the horizon's layers, and the palette, all as the game builds them.
//   dotnet run --project tools/preview -- <level 3|8> <main-road metres> <out dir>
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using OneLastDrive.Core;
using OneLastDrive.Core.Levels;
using OneLastDrive.Game;

static class LandPreview
{
    static string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static string C(UnityEngine.Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)}]";

    static void Main(string[] a)
    {
        int level = int.Parse(a[0]);
        float mainS = float.Parse(a[1], CultureInfo.InvariantCulture);
        string outDir = a[2];
        Directory.CreateDirectory(outDir);
        LevelDef def = level == 8 ? Level08UnderTheStars.Build() : Level03Springfield.Build();
        var land = new Landscape(def);
        var t0 = DateTime.Now;
        var scenery = new SceneryPlan(land);     // first: it lays the farmyards' lawns and the pads into the land
        var towns = new TownPlan(def, land);
        scenery.Pieces.AddRange(towns.Pieces);
        Console.WriteLine($"scenery: {scenery.Pieces.Count} pieces, {scenery.Farmsteads.Count} farmsteads, {(DateTime.Now - t0).TotalMilliseconds:0} ms");
        var counts = new SortedDictionary<string, int>();
        foreach (var p in scenery.Pieces) counts[p.Model] = counts.TryGetValue(p.Model, out int n) ? n + 1 : 1;
        foreach (var kv in counts) Console.WriteLine($"  {kv.Key,-16} {kv.Value}");
        var look = Palette.For(def);
        var colors = Palette.Land(def.Land.Style, def.Time);

        // The chase camera, roughly: behind and above the car, looking down the road.
        var main = def.Track.Main;
        var f = main.Sample(mainS);
        var car = f.Position;
        var fwd = new Vector3(f.Tangent.X, 0f, f.Tangent.Y);
        var eye = car - fwd * 7.5f + new Vector3(0f, 2.9f, 0f);
        var at = car + fwd * 14f + new Vector3(0f, 0.6f, 0f);
        if (a.Length > 3 && a[3] == "farm")
        {
            // The farmstead nearest this spot, seen from its section road's side, from 110 m off.
            Vector2 best = default; float bd = float.MaxValue;
            foreach (var fs in scenery.Farmsteads)
            {
                float d2 = (fs.X - car.X) * (fs.X - car.X) + (fs.Y - car.Z) * (fs.Y - car.Z);
                if (d2 < bd) { bd = d2; best = fs; }
            }
            var fc = new Vector3(best.X, land.Height(best.X, best.Y), best.Y);
            var dir = Vector3.Normalize(new Vector3(car.X - fc.X, 0f, car.Z - fc.Z));
            eye = fc + dir * 110f + new Vector3(0f, 14f, 0f);
            at = fc + new Vector3(0f, 4f, 0f);
        }
        if (a.Length > 3 && a[3] == "high")
        {
            // A look over the land from above and behind, to judge how it's laid out.
            var side = new Vector3(f.Right.X, 0f, f.Right.Y);
            eye = car - fwd * 160f + side * 60f + new Vector3(0f, 95f, 0f);
            at = car + fwd * 420f;
        }

        // Ground: the land's tiles round the camera and the strip beside the road, as WorldView streams them.
        var tiles = new LandTiles(land, main.BoundsHalfWidth + 44f);
        var keys = new List<long>();
        tiles.Collect(eye.X, eye.Z, 2600f, keys);
        var ground = new List<GroundData>();
        foreach (long k in keys) ground.Add(tiles.Build(k));
        int c0 = Math.Max(0, (int)Math.Floor((mainS - 220f) / 100f)), c1 = (int)Math.Floor(Math.Min(main.Length, mainS + 900f) / 100f);
        for (int c = c0; c <= c1; c++) ground.Add(RoadStrip.Build(def.Track, land, c * 100f, Math.Min((c + 1) * 100f, main.Length)));
        WriteGround(Path.Combine(outDir, "ground.bin"), ground);

        // The road: asphalt, shoulders and lines, as WorldView.BuildRoad lays them.
        WriteRoad(Path.Combine(outDir, "road.bin"), def, look, Math.Max(0f, mainS - 220f), Math.Min(main.Length, mainS + 900f), towns, land);

        // The scenery round the camera: model, position on the land, turn, size, the moving part's phase.
        var models = new List<string>();
        using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, "scenery.bin"))))
        {
            var near = scenery.Pieces.FindAll(p => (p.X - eye.X) * (p.X - eye.X) + (p.Z - eye.Z) * (p.Z - eye.Z) < 2600f * 2600f);
            // The level's own props beside the road, stood as WorldView stands them.
            foreach (var pp in def.Props)
            {
                var path = def.Track.Paths[pp.Path];
                var fr = path.Sample(pp.S);
                var wp = path.WorldAt(pp.S, pp.D);
                if ((wp.X - eye.X) * (wp.X - eye.X) + (wp.Z - eye.Z) * (wp.Z - eye.Z) > 1600f * 1600f) continue;
                near.Add(new ScenePiece(pp.Model, wp.X, wp.Z, fr.Yaw * 180f / MathF.PI + pp.YawDeg, pp.Scale));
            }
            w.Write(near.Count);
            foreach (var p in near)
            {
                int mi = models.IndexOf(p.Model);
                if (mi < 0) { models.Add(p.Model); mi = models.Count - 1; }
                w.Write((float)mi); w.Write(p.X); w.Write(land.Height(p.X, p.Z)); w.Write(p.Z); w.Write(p.Yaw); w.Write(p.Scale); w.Write(p.Phase);
            }
        }

        var sb = new StringBuilder();
        sb.Append("{\"eye\":[").Append(F(eye.X)).Append(',').Append(F(eye.Y)).Append(',').Append(F(eye.Z)).Append("],");
        sb.Append("\"at\":[").Append(F(at.X)).Append(',').Append(F(at.Y)).Append(',').Append(F(at.Z)).Append("],");
        sb.Append("\"tiles\":").Append(keys.Count).Append(',');
        sb.Append("\"grid\":[").Append(F(land.Cos)).Append(',').Append(F(land.Sin)).Append(',').Append(F(Landscape.Section)).Append(',').Append(land.Def.Seed).Append("],");
        var table = Landscape.CropTable(land.Def.Style);
        sb.Append("\"crops\":[");
        for (int i = 0; i < table.Length; i++)
        {
            int k = (int)table[i].crop;
            if (i > 0) sb.Append(',');
            sb.Append("{\"upTo\":").Append(F(table[i].upTo)).Append(",\"base\":").Append(C(colors.CropBase[k])).Append(",\"row\":").Append(C(colors.CropRow[k]))
              .Append(",\"spacing\":").Append(F(colors.RowSpacing[k])).Append(",\"mottle\":").Append(F(colors.Mottle[k])).Append('}');
        }
        sb.Append("],");
        sb.Append("\"verge\":").Append(C(colors.Verge)).Append(",\"vergeMottle\":").Append(F(colors.VergeMottle)).Append(',');
        sb.Append("\"gravel\":").Append(C(colors.Gravel)).Append(",\"gravelHalf\":").Append(F(Landscape.FarmRoadHalf)).Append(',');
        sb.Append("\"margin\":").Append(C(colors.Margin)).Append(",\"lawn\":").Append(C(colors.Lawn)).Append(",\"lot\":").Append(C(colors.Lot)).Append(",\"wild\":").Append(C(colors.Wild)).Append(',');
        sb.Append("\"night\":").Append(def.Time == TimeOfDay.Night ? "true" : "false").Append(',');
        sb.Append("\"look\":{\"skyTop\":").Append(C(look.SkyTop)).Append(",\"skyHorizon\":").Append(C(look.SkyHorizon)).Append(",\"fog\":").Append(C(look.FogColor))
          .Append(",\"fogStart\":").Append(F(look.FogStart)).Append(",\"fogEnd\":").Append(F(look.FogEnd)).Append(",\"sun\":").Append(C(look.SunColor))
          .Append(",\"sunIntensity\":").Append(F(look.SunIntensity)).Append(",\"sunDir\":[").Append(F(look.SunDirection.x)).Append(',').Append(F(look.SunDirection.y)).Append(',').Append(F(look.SunDirection.z))
          .Append("],\"ambient\":").Append(C(look.AmbientColor)).Append(",\"shadowTint\":").Append(C(look.ShadowTint)).Append(",\"ink\":").Append(C(look.Ink))
          .Append(",\"skyGround\":").Append(C(look.SkyGround)).Append("},");
        sb.Append("\"horizon\":[");
        var layers = HorizonPlan.For(land.Def);
        for (int i = 0; i < layers.Length; i++)
        {
            var L = layers[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"dist\":").Append(F(L.Dist)).Append(",\"haze\":").Append(F(L.Haze)).Append(",\"color\":").Append(C(colors.Silhouettes[Math.Min(L.Shade, colors.Silhouettes.Length - 1)])).Append(",\"h\":[");
            for (int j = 0; j < L.Height.Length; j++) { if (j > 0) sb.Append(','); sb.Append(F(L.Height[j])); }
            sb.Append("]}");
        }
        sb.Append("],\"models\":[");
        for (int i = 0; i < models.Count; i++) { if (i > 0) sb.Append(','); sb.Append('"').Append(models[i]).Append('"'); }
        sb.Append("],\"baseY\":").Append(F(land.BaseY)).Append('}');
        File.WriteAllText(Path.Combine(outDir, "view.json"), sb.ToString());
        Console.WriteLine($"{def.Title} at {mainS} m: {keys.Count} tiles");
    }

    static void WriteGround(string path, List<GroundData> parts)
    {
        using var w = new BinaryWriter(File.Create(path));
        int nv = 0, nt = 0;
        foreach (var g in parts) { nv += g.V.Count; nt += g.T.Count; }
        w.Write(nv); w.Write(nt);
        foreach (var g in parts)
            for (int i = 0; i < g.V.Count; i++)
            {
                w.Write(g.V[i].X); w.Write(g.V[i].Y); w.Write(g.V[i].Z);
                w.Write(g.N[i].X); w.Write(g.N[i].Y); w.Write(g.N[i].Z);
                w.Write(g.Mask[i].X); w.Write(g.Mask[i].Y); w.Write(g.Mask[i].Z); w.Write(g.Mask[i].W);
            }
        int b = 0;
        foreach (var g in parts) { foreach (int t in g.T) w.Write(t + b); b += g.V.Count; }
    }

    static void WriteRoad(string file, LevelDef def, LookPreset look, float s0, float s1, TownPlan towns, Landscape land)
    {
        var v = new List<float>();
        var t = new List<int>();
        void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, UnityEngine.Color c)
        {
            int i = v.Count / 6;
            foreach (var p in new[] { p0, p1, p2, p3 }) { v.Add(p.X); v.Add(p.Y); v.Add(p.Z); v.Add(c.r); v.Add(c.g); v.Add(c.b); }
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }
        for (int pi = 0; pi < def.Track.Paths.Count; pi++)
        {
            var path = def.Track.Paths[pi];
            float a = pi == 0 ? s0 : 0f, b = pi == 0 ? s1 : path.Length;
            if (pi > 0 && (path.LeaveMainS < s0 || path.JoinMainS > s1)) continue;
            float hw = path.HalfWidth, sh = path.Shoulder, lift = pi == 0 ? 0f : 0.04f;
            for (float s = a; s < b - 0.01f; s += 2f)
            {
                float sb = Math.Min(s + 2f, b);
                Vector3 W(float ss, float d, float up = 0f) => path.WorldAt(ss, d, lift + up);
                Quad(W(s, -hw), W(s, hw), W(sb, hw), W(sb, -hw), look.Asphalt);
                Quad(W(s, -hw - sh, -0.04f), W(s, -hw), W(sb, -hw), W(sb, -hw - sh, -0.04f), look.Shoulder);
                Quad(W(s, hw), W(s, hw + sh, -0.04f), W(sb, hw + sh, -0.04f), W(sb, hw), look.Shoulder);
                var white = new UnityEngine.Color(0.92f, 0.9f, 0.84f);
                float lw = 0.14f, e = hw - 0.3f;
                Quad(W(s, -e - lw, 0.015f), W(s, -e, 0.015f), W(sb, -e, 0.015f), W(sb, -e - lw, 0.015f), white);
                Quad(W(s, e, 0.015f), W(s, e + lw, 0.015f), W(sb, e + lw, 0.015f), W(sb, e, 0.015f), white);
                if (pi == 0 && (s % 9f) < 3.5f) Quad(W(s, -0.09f, 0.016f), W(s, 0.09f, 0.016f), W(sb, 0.09f, 0.016f), W(sb, -0.09f, 0.016f), look.LaneLine);
            }
        }
        // The towns' streets, laid on the land as WorldView.BuildStreets lays them.
        var tar = look.Asphalt * 1.12f;
        foreach (var st in towns.Streets)
        {
            var dir = st.B - st.A;
            float len = dir.Length();
            if (len < 0.5f) continue;
            dir /= len;
            var side = new Vector2(dir.Y, -dir.X);
            int n = Math.Max(1, (int)Math.Ceiling(len / 8f));
            Vector3 P(float tt, float d)
            {
                var q = st.A + dir * (len * tt) + side * d;
                return new Vector3(q.X, land.Height(q.X, q.Y) + 0.12f, q.Y);
            }
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                Quad(P(t0, -st.Half), P(t0, st.Half), P(t1, st.Half), P(t1, -st.Half), tar);
            }
        }
        using var w = new BinaryWriter(File.Create(file));
        w.Write(v.Count / 6); w.Write(t.Count);
        foreach (float x in v) w.Write(x);
        foreach (int x in t) w.Write(x);
    }
}
