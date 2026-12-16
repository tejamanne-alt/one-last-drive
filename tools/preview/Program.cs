// Exports a view of a level for render_look.py: the land's tiles and the strip beside the road (Core's LandTiles and
// RoadStrip), the road (Core's RoadSurface), the towns' streets, the scenery and props, Cal's car in its lane, the
// horizon's layers and the look (Game/Palette.cs), all as the game builds them.
//   dotnet run --project tools/preview -- <page 1-9, or 0 for the old Springfield> <main-road metres> <out dir> [chase|high|drone|crane|farm|tree|panel|side|bend|shot <road_ahead|car_rear|car_wide>]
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
        LevelDef def = level == 0 ? Level03Springfield.Build() : LevelRegistry.Build(level);
        // PREVIEW_TIME=Afternoon (any TimeOfDay) draws the level at another hour: to see its land by daylight.
        var hour = Environment.GetEnvironmentVariable("PREVIEW_TIME");
        if (!string.IsNullOrEmpty(hour)) def.Time = (TimeOfDay)Enum.Parse(typeof(TimeOfDay), hour);
        var land = new Landscape(def);
        var t0 = DateTime.Now;
        var scenery = new SceneryPlan(land);     // first: it lays the farmyards' lawns and the pads into the land
        var towns = new TownPlan(def, land);
        scenery.Pieces.AddRange(towns.Pieces);
        scenery.Pieces.AddRange(Verges.Plan(def, land));
        scenery.Pieces.AddRange(Crops.Plan(def, land));
        Console.WriteLine($"scenery: {scenery.Pieces.Count} pieces, {scenery.Farmsteads.Count} farmsteads, {(DateTime.Now - t0).TotalMilliseconds:0} ms");
        var counts = new SortedDictionary<string, int>();
        foreach (var p in scenery.Pieces) counts[p.Model] = counts.TryGetValue(p.Model, out int n) ? n + 1 : 1;
        foreach (var kv in counts) Console.WriteLine($"  {kv.Key,-16} {kv.Value}");
        var look = Palette.For(def);
        // The light changing along the page (LevelDef.LookTo), eased as DriveSession.ShiftLook eases it.
        if (def.LookTo != null)
            look = Palette.Lerp(look, Palette.For(def.LookTo, def.LookToTime),
                Math.Clamp((mainS - def.LookFromS) / Math.Max(1f, def.LookToS - def.LookFromS), 0f, 1f));
        var colors = Palette.Land(def);
        // ... and the land's colours with it, as WorldView.ShiftLand eases them.
        if (def.LookTo != null)
            colors = Palette.Lerp(colors, Palette.Land(def, def.LookToTime),
                Math.Clamp((mainS - def.LookFromS) / Math.Max(1f, def.LookToS - def.LookFromS), 0f, 1f));

        // Cal's car in the right-hand lane; the chase camera is placed behind it by render_look.py, as ChaseCamera
        // places it. The other views set their own eye.
        var main = def.Track.Main;
        var f = main.Sample(mainS);
        bool panel = a.Length > 3 && a[3] == "panel" && def.Panel != null;
        // (The Panel Run's wheel holds its own lane, to the page's end: the outros' shots are posed there too.)
        bool inRun = def.Panel != null && (panel || (a.Length > 3 && a[3] == "shot" && mainS >= def.Panel.StartS));
        float carD = inRun ? def.Panel.Lane(main) : main.HalfWidth * 0.5f;
        var car = main.WorldAt(mainS, carD);
        var fwd = new Vector3(f.Tangent.X, 0f, f.Tangent.Y);
        var eye = car - fwd * 9f + new Vector3(0f, 2f, 0f);
        var at = car + fwd * 6f + new Vector3(0f, 1.1f, 0f);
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
        if (a.Length > 3 && (a[3] == "tree" || (a[3] == "near" && a.Length > 4)))
        {
            // The cottonwood ("tree") or the given model ("near <model> [metres]") nearest this spot, from 26 m (or
            // the given distance) off at eye height: to judge the model itself.
            string want = a[3] == "tree" ? "tree_cottonwood" : a[4];
            float back = a[3] == "near" && a.Length > 5 ? float.Parse(a[5], CultureInfo.InvariantCulture) : 26f;
            ScenePiece best = default; float bd = float.MaxValue;
            foreach (var p in scenery.Pieces)
            {
                if (p.Model != want) continue;
                float d2 = (p.X - car.X) * (p.X - car.X) + (p.Z - car.Z) * (p.Z - car.Z);
                if (d2 < bd) { bd = d2; best = p; }
            }
            var tc = new Vector3(best.X, land.Height(best.X, best.Z), best.Z);
            var dir = Vector3.Normalize(new Vector3(car.X - tc.X, 0f, car.Z - tc.Z));
            eye = tc + dir * back;
            eye.Y = MathF.Max(tc.Y, land.Height(eye.X, eye.Z)) + 1.7f; // above the land where it stands, on a slope too
            at = tc + new Vector3(0f, back * 0.25f, 0f);
        }
        if (a.Length > 4 && a[3] == "prop")
        {
            // The level's own prop of that model (the diner, the gas station), from part way to it off the road (16 m
            // back along it, or the metres given): to judge the building itself.
            var pp = def.Props.Find(q => q.Model == a[4]);
            float pback = a.Length > 5 ? float.Parse(a[5], CultureInfo.InvariantCulture) : 16f;
            if (pp != null)
            {
                var path = def.Track.Paths[pp.Path];
                var pc = path.WorldAt(pp.S, pp.D);
                var from = path.WorldAt(pp.S - pback, pp.D * 0.45f);
                eye = new Vector3(from.X, def.Track.PropGround(new Vector2(from.X, from.Z), land.Height) + 1.7f, from.Z);
                at = new Vector3(pc.X, def.Track.PropGround(new Vector2(pc.X, pc.Z), land.Height) + MathF.Min(3.5f, pback * 0.2f), pc.Z);
            }
        }
        float hfov = 64f;
        if (panel)
        {
            // The Panel Run's camera at the end of the page, as PanelRig and SideRig.Rail place it (within the frame's
            // reach), with the car where the frame has it (CarX across, CarLow up) and at the frame's lens.
            var pr = def.Panel;
            float aspect = 2868f / 1320f;
            float lead = pr.Side * (1f - 2f * pr.CarX);
            float dist = pr.Reach > 0f ? Math.Clamp(pr.Reach - pr.Side * carD, 2f, pr.Distance) : pr.Distance;
            float sa = Math.Clamp(mainS + lead * dist * MathF.Tan(pr.HFov * 0.5f * MathF.PI / 180f), 0f, main.Length);
            var fr = main.Sample(sa);
            var right = new Vector3(fr.Right.X, 0f, fr.Right.Y) * pr.Side;
            var mid = main.WorldAt(sa, carD);
            eye = mid + right * dist;
            eye.Y = MathF.Max(mid.Y + pr.Height, def.Track.PropGround(new Vector2(eye.X, eye.Z), land.Height) + 1.2f);
            float vfov = 2f * MathF.Atan(MathF.Tan(pr.HFov * 0.5f * MathF.PI / 180f) / aspect);
            float down = MathF.Atan2(eye.Y - car.Y, dist);
            float aim = MathF.Atan((1f - 2f * pr.CarLow) * MathF.Tan(vfov * 0.5f));
            at = eye - right * dist + Vector3.UnitY * (-MathF.Tan(down - aim) * dist);
            hfov = pr.HFov;
        }
        if (a.Length > 3 && a[3] == "side")
        {
            // A side-on page's own camera, standing (SideRig.Rail with SideRig's defaults: 21 m off, 1.4 m up, 34 degrees
            // across, the car a tenth of the half-width behind the middle, its wheels a third up).
            float aspect = 2868f / 1320f, dist = 21f, fovS = 34f;
            int sideOn = def.Land != null && def.Land.OpenSide != 0 ? def.Land.OpenSide : 1;
            float sa = Math.Clamp(mainS + 0.1f * dist * MathF.Tan(fovS * 0.5f * MathF.PI / 180f), 0f, main.Length);
            var fr = main.Sample(sa);
            var right = new Vector3(fr.Right.X, 0f, fr.Right.Y) * sideOn;
            var mid = main.WorldAt(sa, main.HalfWidth * 0.5f);
            eye = mid + right * dist;
            eye.Y = MathF.Max(mid.Y + 1.4f, land.Height(eye.X, eye.Z) + 1.2f);
            float vfov = 2f * MathF.Atan(MathF.Tan(fovS * 0.5f * MathF.PI / 180f) / aspect);
            float down = MathF.Atan2(eye.Y - car.Y, dist);
            float aim = MathF.Atan((1f - 2f * 0.33f) * MathF.Tan(vfov * 0.5f));
            at = eye - right * dist + Vector3.UnitY * (-MathF.Tan(down - aim) * dist);
            hfov = fovS;
        }
        if (a.Length > 3 && a[3] == "bend")
        {
            // A side-on page's trackside camera through the bend round this spot, as SideRig stands it at full weight: on
            // the camera's side of the apex, looking at the car, zoomed to hold its size. (Page 5's land over its road was
            // seen only from here: Unity tour4, 14 Dec 2026.)
            int sideOn = def.Land != null && def.Land.OpenSide != 0 ? def.Land.OpenSide : 1;
            RoadBend best = default; float bd = float.MaxValue;
            foreach (var b in RoadBends.Find(main))
            {
                float dd = mainS < b.S0 - 50f ? b.S0 - 50f - mainS : (mainS > b.S1 + 30f ? mainS - b.S1 - 30f : 0f);
                if (dd < bd) { bd = dd; best = b; }
            }
            var af = main.Sample(best.Apex);
            var aRight = new Vector3(af.Right.X, 0f, af.Right.Y) * sideOn;
            float off = best.TurnDeg * sideOn > 0f ? Math.Clamp(best.Radius * 0.6f, 9f, 22f) : 16f + best.Radius * 0.1f;
            eye = main.WorldAt(best.Apex, 0f) + aRight * off;
            eye.Y = MathF.Max(eye.Y + 4.5f + best.Radius * 0.04f, land.Height(eye.X, eye.Z) + 2f);
            at = car + new Vector3(0f, 0.7f, 0f);
            hfov = Math.Clamp(2f * MathF.Atan(4.8f / (2f * 0.3f * MathF.Max(1f, Vector3.Distance(eye, car)))) * 180f / MathF.PI, 14f, 62f);
            Console.WriteLine($"bend: apex {best.Apex:0} m ({best.S0:0} to {best.S1:0}), radius {best.Radius:0} m, turn {best.TurnDeg:0} deg");
        }
        if (a.Length > 3 && a[3] == "high")
        {
            // A look over the land from above and behind, to judge how it's laid out.
            var side = new Vector3(f.Right.X, 0f, f.Right.Y);
            eye = car - fwd * 160f + side * 60f + new Vector3(0f, 95f, 0f);
            at = car + fwd * 420f;
        }
        if (a.Length > 4 && a[3] == "look")
        {
            // The horizon at one bearing (degrees clockwise from north, as HorizonPlan counts them), from 30 m over the car:
            // to judge a far ring the road never faces (page 9's coast range, 15 Dec 2026). A pitch in degrees after it
            // tips the view up, to judge the clouds.
            float b = float.Parse(a[4], CultureInfo.InvariantCulture) * MathF.PI / 180f;
            float up = a.Length > 5 ? MathF.Tan(float.Parse(a[5], CultureInfo.InvariantCulture) * MathF.PI / 180f) : -0.02f;
            eye = car + new Vector3(0f, 30f, 0f);
            at = eye + new Vector3(MathF.Sin(b), up, MathF.Cos(b)) * 1000f;
        }
        if (a.Length > 4 && a[3] == "shot")
        {
            // A comic page's outside shot as CutscenePlayer.Shot poses it round the car (road_ahead, car_rear, car_wide), at
            // its lens: the outros are drawn where the page ends, so this shows what lies past End.
            if (!ShotCamera.Comic(a[4], def, mainS, carD, car, f.Yaw, out eye, out at, out float vfov))
            {
                vfov = 50f;
                if (a[4] == "skyline" && def.Land.SkylineTo > def.Land.SkylineFrom)
                {
                    // The city and its smoke across the frame (page 1's first panel), as CutscenePlayer poses it; drawn
                    // here at the phone's shape, so the panel is the middle band of it.
                    float from = def.Land.SkylineFrom, to = def.Land.SkylineTo;
                    if (look.Smoke.z > 0.5f) { from = MathF.Min(from, look.Smoke.x); to = MathF.Max(to, look.Smoke.y); }
                    float b = (from + to) * 0.5f * MathF.PI / 180f;
                    var dir = new Vector3(MathF.Sin(b), 0f, MathF.Cos(b));
                    eye = car - dir * 4f + Vector3.UnitY * 12f;
                    at = eye + dir * 100f + Vector3.UnitY * 12f;
                    hfov = Math.Clamp(to - from + 12f, 50f, 90f);
                }
                else { eye = car - fwd * 3f + Vector3.UnitY * 6f; at = car + fwd * 60f + Vector3.UnitY; }
            }
            if (a[4] != "skyline") hfov = 2f * MathF.Atan(MathF.Tan(vfov * 0.5f * MathF.PI / 180f) * 2868f / 1320f) * 180f / MathF.PI;
        }
        if (a.Length > 3 && (a[3] == "drone" || a[3] == "crane" || a[3] == "story"))
        {
            // A shot's camera as ShotCamera poses it, at its lens: "drone" and "crane" (half way up) to judge the land from
            // above, "story <i> [k]" the page's own shot i (Def.Shots) a share k (0.5) of the way through, the car at the
            // metres given. A fixed camera's spot (long lens, trackside) is worked out as the shot starts at its own metre,
            // the car at 30 m/s: the look-back, low side, long lens and trackside shots weren't seen outside Unity
            // (15 Dec 2026).
            var sh = new ShotDef { Kind = a[3] == "drone" ? ShotKind.Drone : ShotKind.Crane };
            float k = 0.5f;
            Vector3 spot = default;
            if (a[3] == "story")
            {
                sh = def.Shots[int.Parse(a[4])];
                if (a.Length > 5) k = float.Parse(a[5], CultureInfo.InvariantCulture);
                var sim = new LevelSim(def, LevelRegistry.StartRun(level), sh.MainS);
                spot = ShotCamera.Spot(sim, sh, sh.MainS, 30f, land.Height);
                Console.WriteLine($"story: {sh.Kind} at {sh.MainS:0} m, {sh.Seconds:0.#} s, the car {mainS - sh.MainS:0} m on; spot {spot}");
            }
            ShotCamera.Pose(sh, spot, k, car, f.Yaw, out eye, out at, out float vfov);
            hfov = 2f * MathF.Atan(MathF.Tan(vfov * 0.5f * MathF.PI / 180f) * 2868f / 1320f) * 180f / MathF.PI;
        }

        // PREVIEW_EYE="ex,ey,ez,ax,ay,az[,hfov]" stands the camera exactly where a Unity capture's log puts it (its
        // [SceneryFrame] cam), looking at the point given: to see the same frame as the checker.
        var pin = Environment.GetEnvironmentVariable("PREVIEW_EYE");
        if (!string.IsNullOrEmpty(pin))
        {
            var e = Array.ConvertAll(pin.Split(','), x => float.Parse(x, CultureInfo.InvariantCulture));
            eye = new Vector3(e[0], e[1], e[2]);
            at = new Vector3(e[3], e[4], e[5]);
            if (e.Length > 6) hfov = e[6];
        }

        // The scenery's reach and versions through this lens, as SceneryView takes them (ShotCamera.SceneryLens). The
        // chase's own (drawn by render_look.py) is 1.
        bool chaseView = string.IsNullOrEmpty(pin) && (a.Length <= 3 || a[3] == "chase");
        float lens = chaseView ? 1f : ShotCamera.SceneryLens(2f * MathF.Atan(MathF.Tan(hfov * 0.5f * MathF.PI / 180f) * 1320f / 2868f) * 180f / MathF.PI);

        // Ground: the land's tiles round the camera and the strip beside the road, as WorldView streams them.
        var tiles = new LandTiles(land, main.BoundsHalfWidth + 44f);
        var keys = new List<long>();
        tiles.Collect(eye.X, eye.Z, 2600f, keys);
        var ground = new List<GroundData>();
        foreach (long k in keys) ground.Add(tiles.Build(k));
        // The road's chunks WorldView builds: 220 m behind the car to 900 m ahead along it, and any other within 480 m of
        // the camera (WorldView.Tick, Gap). With the window alone, page 2's other leg 200 m off had no strip of ground, and
        // its corn and verge stood over the sky in the hole the land's tiles leave for it (14 Dec 2026).
        var chunks = new List<int>();
        int c0 = Math.Max(0, (int)Math.Floor((mainS - 220f) / 100f)), c1 = (int)Math.Floor(Math.Min(main.Length, mainS + 900f) / 100f);
        for (int c = 0; c * 100f < main.Length; c++)
        {
            float s0 = c * 100f, s1 = Math.Min(s0 + 100f, main.Length);
            var mid = main.Sample((s0 + s1) * 0.5f).Position;
            float reach = 0f;
            for (float s = s0; s <= s1 + 0.1f; s += 10f) reach = MathF.Max(reach, Vector3.Distance(mid, main.Sample(MathF.Min(s, s1)).Position));
            if ((c >= c0 && c <= c1) || Vector3.Distance(eye, mid) - reach - 70f <= 480f) chunks.Add(c);
        }
        foreach (int c in chunks) ground.Add(RoadStrip.Build(def.Track, land, c * 100f, Math.Min((c + 1) * 100f, main.Length)));
        WriteGround(Path.Combine(outDir, "ground.bin"), ground);

        // The road, as WorldView lays it (RoadSurface), and the towns' streets as WorldView.BuildStreets lays them.
        WriteRoad(Path.Combine(outDir, "road.bin"), def, look, land, chunks, towns);
        // The bridges over the same stretch, as WorldView builds them chunk by chunk (Core's BridgeFrame).
        WriteBridges(Path.Combine(outDir, "bridges.bin"), def, land, chunks);
        // The rivers' water, as WaterView lays it (RiverDef.Surface).
        WriteWater(Path.Combine(outDir, "water.bin"), def.Land);

        // The scenery round the camera: model, position on the land, turn, size, the moving part's phase, the lean along the road,
        // the slope under its foot.
        var models = new List<string>();
        using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, "scenery.bin"))))
        {
            // (The verge's short grass and the desert's cobbles only within their reach, as SceneryView draws them: farther
            // through a narrower lens, ShotCamera.SceneryLens.)
            var near = scenery.Pieces.FindAll(p =>
            {
                float r = Verges.NearReach(p.Model) > 0f ? Verges.NearReach(p.Model) * lens : 2600f;
                return (p.X - eye.X) * (p.X - eye.X) + (p.Z - eye.Z) * (p.Z - eye.Z) < r * r;
            });
            var fixedY = new Dictionary<int, float>();   // the level's props that stand at a height of their own (PropPlacement.Y)
            var lean = new Dictionary<int, (float, float)>();   // ... and those leant along the road: degrees, the road's yaw
            // The level's own props beside the road, stood as WorldView stands them.
            foreach (var pp in def.Props)
            {
                var path = def.Track.Paths[pp.Path];
                var fr = path.Sample(pp.S);
                var wp = path.WorldAt(pp.S, pp.D);
                if ((wp.X - eye.X) * (wp.X - eye.X) + (wp.Z - eye.Z) * (wp.Z - eye.Z) > 1600f * 1600f) continue;
                if (!pp.Collides && (pp.Model == "corn_patch" || pp.Model == "bush") && land.Cleared(wp.X, wp.Z)) continue;   // as WorldView
                if (!float.IsNaN(pp.Y)) fixedY[near.Count] = pp.Y;
                if (pp.PitchDeg != 0f) lean[near.Count] = (pp.PitchDeg, fr.Yaw * 180f / MathF.PI);
                near.Add(new ScenePiece(pp.Model, wp.X, wp.Z, fr.Yaw * 180f / MathF.PI + pp.YawDeg, pp.Scale));
            }
            w.Write(near.Count);
            for (int pi = 0; pi < near.Count; pi++)
            {
                var p = near[pi];
                int mi = models.IndexOf(p.Model);
                if (mi < 0) { models.Add(p.Model); mi = models.Count - 1; }
                // Stood as the game stands them (Track.PropGround: the road's ground near it, the land beyond).
                float gy = fixedY.TryGetValue(pi, out float fy) ? fy : def.Track.PropGround(new Vector2(p.X, p.Z), land.Height);
                var (pitch, roadYaw) = lean.TryGetValue(pi, out var l) ? l : (0f, 0f);
                // A corn patch's or a grass run's foot on the slope under it, as SceneryView shears it.
                var slope = PlantSlope.Follows(p.Model) ? PlantSlope.At((x, z) => def.Track.PropGround(new Vector2(x, z), land.Height), p.X, p.Z) : Vector2.Zero;
                w.Write((float)mi); w.Write(p.X); w.Write(gy); w.Write(p.Z); w.Write(p.Yaw); w.Write(p.Scale); w.Write(p.Phase); w.Write(p.Rise); w.Write(pitch); w.Write(roadYaw);
                w.Write(slope.X); w.Write(slope.Y);
            }
        }

        // The pole lines' wires, as WorldView strings them (PowerLines).
        var wires = new List<Vector3[]>(scenery.Wires);
        PowerLines.AddLevelLines(def, (x, z) => def.Track.PropGround(new Vector2(x, z), land.Height), wires);
        using (var w = new BinaryWriter(File.Create(Path.Combine(outDir, "wires.bin"))))
        {
            var near = wires.FindAll(x => (x[0].X - eye.X) * (x[0].X - eye.X) + (x[0].Z - eye.Z) * (x[0].Z - eye.Z) < 1800f * 1800f);
            w.Write(near.Count); w.Write(PowerLines.Segments + 1);
            foreach (var x in near) foreach (var q in x) { w.Write(q.X); w.Write(q.Y); w.Write(q.Z); }
        }

        var sb = new StringBuilder();
        sb.Append("{\"car\":{\"model\":\"").Append(def.ForcedVehicle ?? VehicleCatalog.Stallion).Append("\",\"pos\":[").Append(F(car.X)).Append(',').Append(F(car.Y)).Append(',').Append(F(car.Z))
          .Append("],\"yaw\":").Append(F(f.Yaw * 180f / MathF.PI)).Append(",\"fwd\":[").Append(F(fwd.X)).Append(",0,").Append(F(fwd.Z)).Append("]},");
        sb.Append("\"view\":\"").Append(!string.IsNullOrEmpty(pin) ? "pinned" : a.Length > 3 ? a[3] : "chase").Append("\",\"hfov\":").Append(F(hfov)).Append(",\"lens\":").Append(F(lens)).Append(',');
        sb.Append("\"eye\":[").Append(F(eye.X)).Append(',').Append(F(eye.Y)).Append(',').Append(F(eye.Z)).Append("],");
        sb.Append("\"at\":[").Append(F(at.X)).Append(',').Append(F(at.Y)).Append(',').Append(F(at.Z)).Append("],");
        sb.Append("\"tiles\":").Append(keys.Count).Append(',');
        sb.Append("\"grid\":[").Append(F(land.Cos)).Append(',').Append(F(land.Sin)).Append(',').Append(F(Landscape.Section)).Append(',').Append(land.Def.Seed).Append("],");
        var table = Landscape.CropTable(land.Def);
        sb.Append("\"crops\":[");
        for (int i = 0; i < table.Length; i++)
        {
            int k = (int)table[i].crop;
            if (i > 0) sb.Append(',');
            sb.Append("{\"upTo\":").Append(F(table[i].upTo)).Append(",\"base\":").Append(C(colors.CropBase[k])).Append(",\"row\":").Append(C(colors.CropRow[k]))
              .Append(",\"spacing\":").Append(F(colors.RowSpacing[k])).Append(",\"mottle\":").Append(F(colors.Mottle[k]))
              .Append(",\"photo\":").Append(GroundPlan.ForCrop(table[i].crop, land.Def.Style))
              .Append(",\"stands\":").Append(F(Crops.Stands(table[i].crop, land.Def.Style))).Append('}');
        }
        sb.Append("],");
        // The ground photos (GroundPlan, as GroundPhotos.Bind sets them).
        sb.Append("\"photos\":{\"layers\":[");
        for (int i = 0; i < GroundPlan.Layers.Length; i++)
        {
            var t = GroundPlan.Layers[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"name\":\"").Append(t.Name).Append("\",\"size\":").Append(F(t.Size)).Append(",\"pull\":").Append(F(t.Pull))
              .Append(",\"rows\":").Append(t.Rows ? 1 : 0).Append(",\"stained\":").Append(t.Stained ? 1 : 0).Append('}');
        }
        sb.Append("],\"land\":[").Append(GroundPlan.Verge(land.Def.Style)).Append(',').Append(GroundPlan.Lawn).Append(',').Append(GroundPlan.TownLot)
          .Append(',').Append(GroundPlan.Gravel).Append("],\"road\":[").Append(GroundPlan.Asphalt).Append(',').Append(GroundPlan.Shoulder).Append("]},");
        sb.Append("\"verge\":").Append(C(colors.Verge)).Append(",\"vergeMottle\":").Append(F(colors.VergeMottle)).Append(',');
        sb.Append("\"gravel\":").Append(C(colors.Gravel)).Append(",\"gravelHalf\":").Append(F(Landscape.FarmRoadHalf)).Append(',');
        sb.Append("\"margin\":").Append(C(colors.Margin)).Append(",\"lawn\":").Append(C(colors.Lawn)).Append(",\"lot\":").Append(C(colors.Lot)).Append(",\"wild\":").Append(C(colors.Wild)).Append(',');
        sb.Append("\"wildScrub\":").Append(land.WildScrub ? 1 : 0).Append(',');
        var sea = land.Def.Rivers.Find(r => r.Sea);     // the beach's sand and the sea's level, as LandPainter.Bind
        sb.Append("\"sand\":").Append(C(colors.Sand)).Append(",\"seaLevel\":").Append(F(sea != null ? sea.Level : -1e4f)).Append(',');
        sb.Append("\"night\":").Append(def.Time == TimeOfDay.Night ? "true" : "false").Append(',');
        sb.Append("\"wet\":").Append(def.Wet ? "true" : "false").Append(',');
        sb.Append("\"open\":").Append(F(land.OpenKind)).Append(',');
        sb.Append("\"city\":").Append(land.Def.CityTo > land.Def.CityFrom ? 1 : 0).Append(',');
        var front = land.Frontage();   // a town's frontage, as LandPainter.Bind sets _OLD_Frontage
        sb.Append("\"frontage\":[").Append(F(front.X)).Append(',').Append(F(front.Y)).Append(',').Append(F(front.Z)).Append(',').Append(F(front.W)).Append("],");
        var ch = land.Channel();      // a concrete channel the road runs down, and its banks (_OLD_Channel, _OLD_ChannelBank)
        var cb = land.ChannelBank();
        sb.Append("\"channel\":[").Append(F(ch.X)).Append(',').Append(F(ch.Y)).Append(',').Append(F(ch.Z)).Append(',').Append(F(ch.W)).Append("],");
        sb.Append("\"channelBank\":[").Append(F(cb.X)).Append(',').Append(F(cb.Y)).Append(',').Append(F(cb.Z)).Append(',').Append(F(cb.W)).Append("],");
        var cap = land.Cap();         // an escarpment's cap rock (_OLD_LandCap)
        sb.Append("\"cap\":[").Append(F(cap.X)).Append(',').Append(F(cap.Y)).Append(',').Append(F(cap.Z)).Append(',').Append(F(cap.W)).Append("],");
        var wash = land.WashParams(); // the desert's dry washes (_OLD_LandWash)
        sb.Append("\"wash\":[").Append(F(wash.X)).Append(',').Append(F(wash.Y)).Append(',').Append(F(wash.Z)).Append(',').Append(F(wash.W)).Append("],");
        var mn = NightSky.MilkyNormal(look);
        var mc = NightSky.MilkyCore(look);
        sb.Append("\"look\":{\"milkyNormal\":[").Append(F(mn.x)).Append(',').Append(F(mn.y)).Append(',').Append(F(mn.z))
          .Append("],\"milkyCore\":[").Append(F(mc.x)).Append(',').Append(F(mc.y)).Append(',').Append(F(mc.z)).Append("],\"skyTop\":").Append(C(look.SkyTop)).Append(",\"skyHorizon\":").Append(C(look.SkyHorizon)).Append(",\"fog\":").Append(C(look.FogColor))
          .Append(",\"fogStart\":").Append(F(look.FogStart)).Append(",\"fogEnd\":").Append(F(look.FogEnd)).Append(",\"sun\":").Append(C(look.SunColor))
          .Append(",\"sunIntensity\":").Append(F(look.SunIntensity)).Append(",\"sunSoft\":").Append(F(look.SunSoft)).Append(",\"sunDir\":[").Append(F(look.SunDirection.x)).Append(',').Append(F(look.SunDirection.y)).Append(',').Append(F(look.SunDirection.z))
          .Append("],\"ambient\":").Append(C(look.AmbientColor)).Append(",\"shadowTint\":").Append(C(look.ShadowTint)).Append(",\"ink\":").Append(C(look.Ink))
          .Append(",\"skyGround\":").Append(C(look.SkyGround)).Append(",\"grass\":").Append(C(look.Grass)).Append(",\"asphalt\":").Append(C(look.Asphalt)).Append(",\"laneLine\":").Append(C(look.LaneLine))
          .Append(",\"paper\":").Append(C(look.Paper)).Append(",\"grade\":").Append(C(look.GradeTint)).Append(",\"saturation\":").Append(F(look.GradeSaturation)).Append(",\"leafGrey\":").Append(F(look.LeafGrey))
          .Append(",\"neon\":").Append(F(look.NeonBoost.maxColorComponent)).Append(",\"stars\":").Append(F(look.Stars)).Append(",\"moon\":").Append(look.Moon ? "true" : "false")
          .Append(",\"exposure\":").Append(F(look.Exposure)).Append(",\"contrast\":").Append(F(look.Contrast))
          .Append(",\"clouds\":[").Append(F(look.Clouds.x)).Append(',').Append(F(look.Clouds.y)).Append(',').Append(F(look.Clouds.z)).Append(',').Append(F(look.Clouds.w)).Append(']')
          .Append(",\"smoke\":[").Append(F(look.Smoke.x)).Append(',').Append(F(look.Smoke.y)).Append(',').Append(F(look.Smoke.z)).Append(',').Append(F(look.Smoke.w)).Append("]},");
        sb.Append("\"horizon\":[");
        var layers = HorizonPlan.For(land.Def);
        for (int i = 0; i < layers.Length; i++)
        {
            var L = layers[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"dist\":").Append(F(L.Dist)).Append(",\"kind\":").Append(L.Kind).Append(",\"haze\":").Append(F(L.Haze)).Append(",\"cell\":").Append(F(L.Cell)).Append(",\"color\":").Append(C(colors.Silhouettes[Math.Min(L.Shade, colors.Silhouettes.Length - 1)])).Append(",\"h\":[");
            for (int j = 0; j < L.Height.Length; j++) { if (j > 0) sb.Append(','); sb.Append(F(L.Height[j])); }
            sb.Append("],\"faces\":[");
            var fc = HorizonPlan.Faces(L);
            for (int j = 0; j < fc.Length; j++)
                sb.Append(j > 0 ? ",[" : "[").Append(F(fc[j].X)).Append(',').Append(F(fc[j].Y)).Append(',').Append(F(fc[j].Z)).Append(',').Append(F(fc[j].W)).Append(']');
            sb.Append("]}");
        }
        sb.Append("],\"models\":[");
        for (int i = 0; i < models.Count; i++) { if (i > 0) sb.Append(','); sb.Append('"').Append(models[i]).Append('"'); }
        sb.Append("],\"baseY\":").Append(F(land.BaseY)).Append('}');
        File.WriteAllText(Path.Combine(outDir, "view.json"), sb.ToString());
        int landTris = 0;
        for (int i = 0; i < keys.Count; i++) landTris += ground[i].T.Count / 3;
        Console.WriteLine($"{def.Title} at {mainS} m: {keys.Count} tiles, {landTris} land triangles");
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
                w.Write(g.Road[i].X); w.Write(g.Road[i].Y);
            }
        int b = 0;
        foreach (var g in parts) { foreach (int t in g.T) w.Write(t + b); b += g.V.Count; }
    }

    static void WriteRoad(string file, LevelDef def, LookPreset look, Landscape land, List<int> chunks, TownPlan towns)
    {
        // As WorldView.BuildChunk, chunk by chunk: the main road, and the detours whose stretch falls in it.
        var road = new RoadSurface();
        foreach (int c in chunks)
        {
            float s0 = c * 100f, s1 = MathF.Min(s0 + 100f, def.Track.Main.Length);
            road.Add(def.Track.Main, s0, s1, true, land);
            for (int i = 1; i < def.Track.Paths.Count; i++)
            {
                var det = def.Track.Paths[i];
                float a = -1f, b = -1f;
                for (int k = 0; k < det.Count; k++)
                {
                    float ms = det.MainS[k];
                    if (ms >= s0 && ms < s1) { if (a < 0f) a = det.S[k]; b = det.S[k]; }
                }
                if (a >= 0f) road.Add(det, Math.Max(0f, a - 2f), Math.Min(det.Length, b + 2f), false);
            }
        }
        foreach (var st in towns.Streets) road.AddStreet(st.A, st.B, st.Half, st.Ground(land.Height));
        using var w = new BinaryWriter(File.Create(file));
        w.Write(road.V.Count); w.Write(road.T.Count);
        for (int i = 0; i < road.V.Count; i++)
        {
            var c = road.Gravel[i] ? look.Shoulder : look.Asphalt;
            w.Write(road.V[i].X); w.Write(road.V[i].Y); w.Write(road.V[i].Z);
            w.Write(c.r); w.Write(c.g); w.Write(c.b);
            w.Write(road.UV0[i].X); w.Write(road.UV0[i].Y); w.Write(road.UV1[i].X); w.Write(road.UV1[i].Y);
        }
        foreach (int t in road.T) w.Write(t);
    }

    static void WriteBridges(string file, LevelDef def, Landscape land, List<int> chunks)
    {
        // Each quad both ways, in the order WorldView's MeshBuilder.Both winds them, as (position, colour) per corner.
        var v = new List<float>();
        void Put(Vector3 p, Vector3 c) { v.Add(p.X); v.Add(p.Y); v.Add(p.Z); v.Add(c.X); v.Add(c.Y); v.Add(c.Z); }
        foreach (var br in def.Bridges)
            foreach (int ci in chunks)
            {
                float c = ci * 100f;
                float a = MathF.Max(br.S0, c), e = MathF.Min(br.S1, MathF.Min(c + 100f, def.Track.Main.Length));
                if (e <= a) continue;
                Frame(BridgeFrame.Build(def.Track, br, a, e, land.Height));
            }
        // The street bridges (LevelDef.Crossings), in the chunk WorldView builds them with.
        foreach (var cr in def.Crossings)
            if (chunks.Contains((int)(cr.S / 100f))) Frame(BridgeFrame.Crossing(def.Track, cr, land));
        void Frame(BridgeFrame f)
        {
            foreach (var q in f.Quads)
                foreach (var p in new[] { q.A, q.C, q.B, q.A, q.D, q.C, q.D, q.B, q.C, q.D, q.A, q.B })
                    Put(p, q.Colour);
        }
        using var w = new BinaryWriter(File.Create(file));
        w.Write(v.Count / 6);
        foreach (float x in v) w.Write(x);
    }

    static void WriteWater(string file, LandDef land)
    {
        // Triangles as WaterView winds them, each corner (position, across 0..1, along in metres, half the surface's
        // width, sea 0 or 1).
        var v = new List<float>();
        foreach (var r in land?.Rivers ?? new List<RiverDef>())
        {
            if (r.Points.Count < 2) continue;
            var sf = r.Surface();
            void Put(int i, int side)
            {
                var q = side == 0 ? sf[i].Left : sf[i].Right;
                v.Add(q.X); v.Add(r.Level); v.Add(q.Y); v.Add(side); v.Add(sf[i].Along); v.Add(r.Half + 1.5f); v.Add(r.Sea ? 1f : 0f);
            }
            for (int i = 1; i < sf.Count; i++)
            {
                Put(i - 1, 0); Put(i, 0); Put(i - 1, 1);
                Put(i - 1, 1); Put(i, 0); Put(i, 1);
            }
        }
        using var w = new BinaryWriter(File.Create(file));
        w.Write(v.Count / 7);
        foreach (float x in v) w.Write(x);
    }
}
