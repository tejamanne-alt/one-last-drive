using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using OneLastDrive.Core;
using OneLastDrive.Core.Levels;
using Xunit;
using Xunit.Abstractions;

public class CoreTests
{
    private readonly ITestOutputHelper _out;
    public CoreTests(ITestOutputHelper o) { _out = o; }

    private static TrackNetwork StraightTrack(float length = 3000f, float halfWidth = 4.6f)
    {
        var b = new RoadBuilder("test", Vector2.Zero, 0f);
        b.Straight(length);
        var main = b.Build();
        main.HalfWidth = halfWidth;
        main.BoundsHalfWidth = 30f;
        var t = new TrackNetwork();
        t.AddMain(main);
        return t;
    }

    private static VehicleBody Car(TrackNetwork t, string id = VehicleCatalog.Stallion, float s = 20f)
    {
        var c = new VehicleBody(VehicleCatalog.Get(id));
        c.PlaceOnTrack(t, 0, s, 0f);
        return c;
    }

    [Fact]
    public void TrackProjectionRoundTrips()
    {
        var def = Level03Springfield.Build();
        var main = def.Track.Main;
        var loc = default(TrackLocation);
        for (float s = 50; s < main.Length - 50; s += 137f)
        {
            foreach (float d in new[] { -6f, 0f, 3.3f })
            {
                Vector3 w = main.WorldAt(s, d);
                loc = def.Track.Locate(new Vector2(w.X, w.Z), loc);
                if (loc.Path != 0) continue; // detours overlap the main road near junctions
                Assert.InRange(loc.S, s - 0.5f, s + 0.5f);
                Assert.InRange(loc.D, d - 0.3f, d + 0.3f);
            }
        }
        Assert.True(main.Length > 4900f, "main road length " + main.Length);
    }

    [Fact]
    public void DetourRejoinsMainRoad()
    {
        var def = Level03Springfield.Build();
        var det = def.Track.Paths[1];
        Assert.Equal("truck_stop", det.Id);
        Vector3 end = det.Points[det.Points.Count - 1];
        Vector3 join = def.Track.Main.WorldAt(det.LeaveMainS, 0f);
        Assert.True(Vector2.Distance(new Vector2(end.X, end.Z), new Vector2(join.X, join.Z)) < 1f);
        Assert.InRange(det.MainSAt(det.Length * 0.5f), det.JoinMainS, det.LeaveMainS);
    }

    [Fact]
    public void StallionAcceleratesAndBrakesLikeAMuscleCar()
    {
        var t = StraightTrack();
        var car = Car(t);
        float time = 0f, t100 = -1f;
        while (time < 20f)
        {
            car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 1f }, t);
            time += LevelSim.FixedDt;
            if (t100 < 0f && car.SpeedKmh >= 100f) t100 = time;
        }
        _out.WriteLine($"0-100 km/h {t100:0.00}s, after 20s {car.SpeedKmh:0} km/h");
        Assert.InRange(t100, 3f, 7f);
        Assert.InRange(car.Speed, car.Spec.TopSpeed * 0.85f, car.Spec.TopSpeed * 1.02f);

        // Brake from 100 km/h.
        car = Car(t);
        car.Velocity = car.Forward * (100f / 3.6f);
        Vector2 start = car.Pos2;
        for (int i = 0; i < 600 && car.Speed > 0.3f; i++) car.Step(LevelSim.FixedDt, new DriveInput { Brake = 1f }, t);
        float dist = Vector2.Distance(start, car.Pos2);
        _out.WriteLine($"100-0 braking distance {dist:0.0} m");
        Assert.InRange(dist, 12f, 45f);
    }

    [Fact]
    public void HandbrakeBreaksGripIntoADrift()
    {
        var t = StraightTrack();
        var car = Car(t);
        car.Velocity = car.Forward * 28f;
        float maxSlip = 0f;
        for (int i = 0; i < 90; i++)
        {
            car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 0.6f, Steer = 1f, Handbrake = i < 40 }, t);
            maxSlip = MathX.Max(maxSlip, MathX.Abs(car.SlipAngle));
        }
        _out.WriteLine($"max slip {maxSlip * MathX.Rad2Deg:0.0} deg");
        Assert.True(maxSlip > 12f * MathX.Deg2Rad);

        // Without the handbrake the same steer keeps the car mostly gripped.
        car = Car(t);
        car.Velocity = car.Forward * 28f;
        float gripSlip = 0f;
        for (int i = 0; i < 90; i++)
        {
            car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 0.6f, Steer = 1f }, t);
            gripSlip = MathX.Max(gripSlip, MathX.Abs(car.SlipAngle));
        }
        Assert.True(gripSlip < maxSlip);
    }

    [Fact]
    public void RampLaunchesTheCar()
    {
        var t = StraightTrack();
        t.Ramps.Add(new Ramp { Path = 0, S = 200f, D = 0f, Length = 7f, Height = 1.4f, HalfWidth = 2f });
        var car = Car(t, s: 150f);
        car.Velocity = car.Forward * 32f;
        float air = 0f, maxAir = 0f;
        for (int i = 0; i < 300; i++)
        {
            car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 1f }, t);
            if (!car.Grounded) { air += LevelSim.FixedDt; maxAir = MathX.Max(maxAir, air); } else air = 0f;
        }
        _out.WriteLine($"airtime {maxAir:0.00}s, landing {car.LastLandingSpeed:0.0} m/s");
        Assert.True(maxAir > 0.3f);
        Assert.True(car.Grounded);
    }

    private static TrackNetwork HillTrack(params (float s, float y)[] keys)
    {
        var b = new RoadBuilder("hill", Vector2.Zero, 0f);
        b.Straight(3000f);
        foreach (var k in keys) b.ElevationAt(k.s, k.y);
        var main = b.Build();
        main.BoundsHalfWidth = 30f;
        var t = new TrackNetwork();
        t.AddMain(main);
        return t;
    }

    [Fact]
    public void HillsSlowTheClimbAndSpeedTheDescent()
    {
        // A 30 m rise over 400 m and back down: coasting at 25 m/s, the climb costs speed and the descent gives it back.
        var flat = HillTrack();
        var hill = HillTrack((100f, 0f), (500f, 30f), (900f, 0f));
        float SpeedAt(TrackNetwork t, float stopS)
        {
            var car = Car(t, s: 100f);
            car.Velocity = car.Forward * 25f;
            for (int i = 0; i < 6000 && car.Loc.S < stopS; i++) car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 0.5f }, t);
            return car.ForwardSpeed;
        }
        float flatTop = SpeedAt(flat, 500f), hillTop = SpeedAt(hill, 500f);
        float flatEnd = SpeedAt(flat, 900f), hillEnd = SpeedAt(hill, 900f);
        _out.WriteLine($"at the top {hillTop:0.0} m/s (flat {flatTop:0.0}); at the bottom {hillEnd:0.0} (flat {flatEnd:0.0})");
        Assert.True(hillTop < flatTop - 3f, "the climb should cost speed");
        Assert.True(hillEnd > hillTop + 3f, "the descent should give it back");
    }

    [Fact]
    public void ASharpCrestThrowsAFastCarButNotASlowOne()
    {
        // 8 m up in 60 m and over, the road falling on away beyond: at 35 m/s it falls away faster than gravity, at
        // 15 m/s it doesn't; and the flying car comes down onto the falling road the way it's going, softly.
        var t = HillTrack((300f, 0f), (360f, 8f), (400f, 1f), (600f, -14f));
        float Air(float speed)
        {
            // Coasting from just short of the top, so the speed is what it is told.
            var car = Car(t, s: 345f);
            car.Velocity = car.Forward * speed;
            float air = 0f, most = 0f, fall = 0f;
            for (int i = 0; i < 600 && car.Loc.S < 520f; i++)
            {
                if (!car.Grounded) fall = -car.VerticalVelocity;
                car.Step(LevelSim.FixedDt, new DriveInput(), t);
                if (!car.Grounded) { air += LevelSim.FixedDt; most = MathX.Max(most, air); } else air = 0f;
            }
            if (most > 0f)
            {
                _out.WriteLine($"  came down at {fall:0.0} m/s, {car.LastLandingSpeed:0.0} m/s into the falling road");
                Assert.True(car.LastLandingSpeed < fall - 2f, "the falling road takes some of the landing");
            }
            return most;
        }
        float fast = Air(35f), slow = Air(15f);
        _out.WriteLine($"airtime at 35 m/s {fast:0.00}s, at 15 m/s {slow:0.00}s");
        Assert.True(fast > 0.25f);
        Assert.True(slow < 0.05f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void TheLandNeverStandsInWalls(int level)
    {
        // Off the road the land climbs between a switchback's legs and round climbing bends; it never steps (Level 8's
        // hillsides stood in walls, 30 Nov 2026). Steepest allowed: 0.8 m a metre, about 39 degrees. Within 100 m of the
        // road: beyond it, the corners of the square reached page 8's canyon walls, which are cliffs on purpose
        // (Landscape.Canyon, from 100 m off; 14 Dec 2026).
        var def = LevelRegistry.Build(level);
        var land = new Landscape(def);
        var roads = new RoadIndex(def.Track);
        var main = def.Track.Main;
        float worst = 0f;
        for (float s = 0f; s < main.Length; s += 80f)
        {
            var c = main.Sample(s).Position;
            for (float dx = -96f; dx <= 96f; dx += 8f)
                for (float dz = -96f; dz <= 96f; dz += 8f)
                {
                    float x = c.X + dx, z = c.Z + dz;
                    var n = roads.Nearest(x, z, 200f);
                    if (!n.Found || n.Dist < n.Half + n.Shoulder + 2f || n.Dist > 100f) continue;
                    float h = land.Height(x, z), hx = land.Height(x + 2f, z), hz = land.Height(x, z + 2f);
                    worst = MathX.Max(worst, MathX.Sqrt((hx - h) * (hx - h) + (hz - h) * (hz - h)) / 2f);
                }
        }
        _out.WriteLine($"L{level}: steepest land off the road {worst:0.00} m/m");
        Assert.True(worst < 0.8f, $"steepest {worst:0.00} m/m");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void TheRoadsideStripNeverLaysLandOverTheRoad(int level)
    {
        // The fine ground beside the road stops at a bend's centre and short of another stretch (it ran on across tight
        // bends and laid land over the road; 30 Nov 2026): no triangle of it, chunk by chunk, sits on the tarmac.
        var def = LevelRegistry.Build(level);
        var land = new Landscape(def);
        var roads = new RoadIndex(def.Track, true);
        var main = def.Track.Main;
        int over = 0, tris = 0;
        for (float s0 = 0f; s0 < main.Length; s0 += 100f)
        {
            var g = RoadStrip.Build(def.Track, land, s0, MathX.Min(s0 + 100f, main.Length));
            for (int t = 0; t < g.T.Count; t += 3)
            {
                Vector3 a = g.V[g.T[t]], b = g.V[g.T[t + 1]], c = g.V[g.T[t + 2]];
                if (Vector3.Cross(b - a, c - a).Length() < 0.01f) continue;   // folded onto the last vertex
                tris++;
                var m = (a + b + c) / 3f;
                var n = roads.Nearest(m.X, m.Z, 20f);
                if (n.Found && n.Dist < n.Half - 0.5f) over++;
            }
        }
        _out.WriteLine($"L{level}: {over} of {tris} strip triangles on the tarmac");
        Assert.Equal(0, over);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void TheRoadsideStripLeavesNoHoleInTheGround(int level)
    {
        // The land's tiles leave the ground within the corridor and 44 m of the main road to the strip; where the strip
        // stops (a bend's centre, another stretch) the other stretch's strip must take over, with no gap between (a gap
        // showed the night sky under a sheet of land on Level 8; 30 Nov 2026).
        var def = LevelRegistry.Build(level);
        var land = new Landscape(def);
        var main = def.Track.Main;
        float hole = main.BoundsHalfWidth + 44f;
        var tris = new List<(Vector2 a, Vector2 b, Vector2 c)>();
        var grid = new Dictionary<(int, int), List<int>>();
        for (float s0 = 0f; s0 < main.Length; s0 += 100f)
        {
            var g = RoadStrip.Build(def.Track, land, s0, MathX.Min(s0 + 100f, main.Length));
            for (int t = 0; t < g.T.Count; t += 3)
            {
                var A = g.V[g.T[t]]; var B = g.V[g.T[t + 1]]; var C = g.V[g.T[t + 2]];
                var tri = (new Vector2(A.X, A.Z), new Vector2(B.X, B.Z), new Vector2(C.X, C.Z));
                int i = tris.Count;
                tris.Add(tri);
                for (int gx = (int)MathF.Floor(MathX.Min(A.X, MathX.Min(B.X, C.X)) / 16f); gx <= (int)MathF.Floor(MathX.Max(A.X, MathX.Max(B.X, C.X)) / 16f); gx++)
                    for (int gz = (int)MathF.Floor(MathX.Min(A.Z, MathX.Min(B.Z, C.Z)) / 16f); gz <= (int)MathF.Floor(MathX.Max(A.Z, MathX.Max(B.Z, C.Z)) / 16f); gz++)
                    {
                        if (!grid.TryGetValue((gx, gz), out var list)) grid[(gx, gz)] = list = new List<int>();
                        list.Add(i);
                    }
            }
        }
        static float Cr(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;
        bool Covered(Vector2 p)
        {
            if (!grid.TryGetValue(((int)MathF.Floor(p.X / 16f), (int)MathF.Floor(p.Y / 16f)), out var list)) return false;
            foreach (int i in list)
            {
                var (a, b, c) = tris[i];
                float d1 = Cr(b - a, p - a), d2 = Cr(c - b, p - b), d3 = Cr(a - c, p - c);
                if (!((d1 < -1e-4f || d2 < -1e-4f || d3 < -1e-4f) && (d1 > 1e-4f || d2 > 1e-4f || d3 > 1e-4f))) return true;
            }
            return false;
        }
        int holes = 0, gaps = 0;
        for (float s = 10f; s < main.Length - 10f; s += 40f)
        {
            var c = main.Sample(s).Position;
            for (float dx = -80f; dx <= 80f; dx += 8f)
                for (float dz = -80f; dz <= 80f; dz += 8f)
                {
                    float x = c.X + dx, z = c.Z + dz;
                    var n = land.NearestRoad(x, z, 140f);
                    if (!n.Found || n.Path != 0 || n.Dist >= hole || n.Dist < n.Half + n.Shoulder + 0.3f) continue;
                    if (n.MainS < 6f || n.MainS > main.Length - 6f) continue;
                    holes++;
                    if (!Covered(new Vector2(x, z))) { gaps++; _out.WriteLine($"  bare at ({x:0}, {z:0}), {n.Dist:0} m from the road at {n.MainS:0}"); }
                }
        }
        _out.WriteLine($"L{level}: {gaps} of {holes} points the strip should cover are bare");
        Assert.Equal(0, gaps);
    }

    [Fact]
    public void PropsLaidPastATightBendAreTakenUp()
    {
        // A hairpin: trees laid 40 m inside it would stand on the road's other leg.
        var def = new LevelDef { Track = new TrackNetwork() };
        var b = new RoadBuilder("pin", Vector2.Zero, 0f);
        b.Straight(200).Bend(-180f, 25f).Straight(200);
        var main = b.Build();
        def.Track.AddMain(main);
        var k = new LevelKit(def, 1);
        var inside = k.Prop("tree_cottonwood", 150f, -40f);
        var outside = k.Prop("tree_cottonwood", 150f, 40f);
        var near = k.Prop("tree_cottonwood", 150f, -12f);
        k.ClearBends();
        Assert.DoesNotContain(inside, def.Props);
        Assert.Contains(outside, def.Props);
        Assert.Contains(near, def.Props);
    }

    [Fact]
    public void CorridorKeepsTheCarOnTheRoad()
    {
        var t = StraightTrack();
        t.Main.BoundsHalfWidth = 12f;
        var car = Car(t);
        car.Velocity = car.Forward * 25f;
        for (int i = 0; i < 400; i++) car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 1f, Steer = 0.6f }, t);
        Assert.InRange(car.Loc.D, -12.6f, 12.6f);
    }

    [Fact]
    public void ArmorSoaksAndFrontHitsHurtTheEngine()
    {
        var d = new CarDamage();
        var mods = VehicleMods.Default;
        var part = DamageModel.Apply(d, 0.2f, HitZone.Front, 0.32f, mods);
        Assert.Equal(CarPart.Engine, part);
        Assert.True(d.Engine < 1f && d.Engine > 0.85f, "engine " + d.Engine);
        Assert.True(d.Armor < 1f);
        Assert.True(d.DentFront > 0.3f);
        var heavy = new CarDamage();
        DamageModel.Apply(heavy, 0.2f, HitZone.Front, 0.78f, mods);
        Assert.True(heavy.Engine > d.Engine, "armored car takes less engine damage");
        // Damage changes handling.
        d.Engine = 0.2f; d.Tires = 0.2f;
        Assert.True(d.AccelMultiplier < 0.8f);
        Assert.True(d.GripMultiplier(0f) < 0.8f);
        Assert.True(d.SteerWobble > 0f);
        d.FuelTank = 0.2f;
        Assert.True(d.FuelLeakPerSecond > 0.2f);
    }

    private static LevelDef MiniLevel(Action<LevelKit> dress)
    {
        var def = new LevelDef { Number = 99, Title = "Test", Type = LevelType.Battle, Time = TimeOfDay.Afternoon, EndMainS = 2800f, Seed = 5 };
        def.Track = StraightTrack();
        var k = new LevelKit(def, 1);
        dress?.Invoke(k);
        CommonBarks.AddTo(def.Barks);
        return def;
    }

    /// <summary>A side-on level: 200 m straight, a 90 degree left on a 40 m radius, then straight on.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void TheTailWhipTakesDownABikeAlongside(float side)
    {
        // docs/NINE_LEVELS.md page 5: side-on there's no steering, so DRIFT beside a rider swings the car's tail across
        // into it. A bike riding level with the car's back wheels, a lane over, at the car's speed.
        var sim = SideOnBend();
        var p = sim.Player;
        p.PlaceOnTrack(sim.Track, 0, 40f, 1.6f);
        p.Velocity = p.Forward * 20f;
        var bike = sim.Gangs.Spawn(GangRole.Bike, 38.5f, 1.6f + side * 3.4f, false);
        bike.Body.Velocity = bike.Body.Forward * 20f;
        bool whipped = false;
        for (int i = 0; i < 60 * 3 && !whipped; i++)
        {
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 0.6f, Handbrake = i < 40 } });
            var ev = new List<SimEvent>();
            sim.DrainEvents(ev);
            whipped = ev.Exists(e => e.Type == SimEventType.CarImpact && e.Text == "WHAM");
        }
        _out.WriteLine($"side {side}: whipped {whipped}, bike {(bike.Active ? "up" : "down")}");
        Assert.True(whipped, "the tail caught the bike");
        Assert.False(bike.Active, "the bike went down");
    }

    /// <summary>Page 5's grader on a straight, 60 m up the road, with the car placed at (ahead, across) of its middle.</summary>
    private static (LevelSim, BossUnit) GraderBeside(float ahead, float across)
    {
        var def = new LevelDef { Number = 96, Title = "Grader", Type = LevelType.Battle, Time = TimeOfDay.Afternoon, EndMainS = 2800f, Seed = 5 };
        def.Track = StraightTrack();
        def.Boss = new BossDef { VehicleId = VehicleCatalog.KingsGrader, TriggerMainS = 99999f, Whips = 3, Name = "The Grader" };
        CommonBarks.AddTo(def.Barks);
        var sim = new LevelSim(def, Level03Springfield.FreshRun(), 60f);
        var b = sim.BossSys.Spawn(def.Boss);
        b.Body.PlaceOnTrack(sim.Track, 0, 60f, 2f);
        b.Body.Velocity = b.Body.Forward * 22f;
        sim.Player.PlaceOnTrack(sim.Track, 0, 60f + ahead, 2f + across);
        sim.Player.Velocity = sim.Player.Forward * 22f;
        return (sim, b);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void TheGradersBladeSwingsOutAtACarLevelWithIt(float side)
    {
        // Owner, 3 Dec 2026: "the heavy vehicle's wheels, attacking parts are not functioning". In a side-ram the blade
        // swings out to the car's side and strikes it, once.
        var (sim, b) = GraderBeside(1.5f, side * 3.6f);
        b.Pattern = BossPattern.SideRam; b.PatternTimer = 2.2f;
        var ev = new List<SimEvent>();
        for (int i = 0; i < 60 * 2; i++)
        {
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 0.5f } });
            sim.DrainEvents(ev);
        }
        int strikes = ev.FindAll(e => e.Type == SimEventType.CarImpact && e.Text == "SKRANNG!").Count;
        sim.DamageBySource.TryGetValue("boss_blade", out float dmg);
        _out.WriteLine($"side {side}: blade {b.Blade:0.00}, strikes {strikes}, damage {dmg:0.000}");
        Assert.True(b.Blade * side > 0.7f, "the blade swung out to the car's side");
        Assert.Equal(1, strikes);
        Assert.True(dmg > 0f);
    }

    [Fact]
    public void TheGradersRipperHitsACarTailingIt()
    {
        // A car sitting behind the grader gets its ripper, down in the road and throwing it back; alongside, it's up.
        var (sim, b) = GraderBeside(-10f, 0f);
        sim.Player.Velocity = sim.Player.Forward * 22f;
        var ev = new List<SimEvent>();
        float down = 0f;
        for (int i = 0; i < 60 * 2; i++)
        {
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 0.45f } });
            sim.DrainEvents(ev);
            down = MathX.Max(down, b.Ripper);
        }
        int hits = ev.FindAll(e => e.Type == SimEventType.CarImpact && e.Text == "TOK").Count;
        _out.WriteLine($"ripper {down:0.00}, hits {hits}");
        Assert.True(down > 0.8f, "the ripper went down");
        Assert.True(hits >= 1, "the ripper's spoil hit the car " + hits);
        Assert.DoesNotContain(ev, e => e.Text == "SKRANNG!");
    }

    private static LevelSim SideOnBend()
    {
        var def = new LevelDef { Number = 98, Title = "Side", Type = LevelType.Battle, Time = TimeOfDay.Afternoon, EndMainS = 900f, Seed = 5, View = ViewStyle.Side };
        var b = new RoadBuilder("side", Vector2.Zero, 0f);
        b.Straight(200).Bend(-90f, 40f).Straight(800);
        var main = b.Build();
        main.HalfWidth = 4.4f;
        main.Shoulder = 2.4f;
        main.BoundsHalfWidth = 16f;
        def.Track = new TrackNetwork();
        def.Track.AddMain(main);
        def.Land = new LandDef { OpenSide = 1 };
        CommonBarks.AddTo(def.Barks);
        var sim = new LevelSim(def, Level03Springfield.FreshRun(), 120f);
        return sim;
    }

    /// <summary>A chase page ending in a Panel Run: 200 m straight, a 90 degree left on 45 m, then straight; the run from 160 m.</summary>
    private static LevelSim PanelPage(float inkSeconds = 1f)
    {
        var def = new LevelDef { Number = 97, Title = "Panel", Type = LevelType.Battle, Time = TimeOfDay.Afternoon, EndMainS = 420f, Seed = 5 };
        var b = new RoadBuilder("panel", Vector2.Zero, 0f);
        b.Straight(200).Bend(-90f, 45f).Straight(600);
        var main = b.Build();
        main.HalfWidth = 4.4f;
        main.Shoulder = 2.4f;
        main.BoundsHalfWidth = 16f;
        def.Track = new TrackNetwork();
        def.Track.AddMain(main);
        def.Panel = new PanelRunDef { StartS = 160f, Frame = "test", Caption = "Test" };
        def.InkSeconds = inkSeconds;
        CommonBarks.AddTo(def.Barks);
        return new LevelSim(def, Level03Springfield.FreshRun(), 120f);
    }

    [Fact]
    public void APageEndsInItsPanelWithTheWheelTaken()
    {
        // docs/NINE_LEVELS.md: the last stretch is the Panel Run; the wheel steers itself (the camera is side-on) and the
        // player drives the car into the frame. No steering here at all, through a 90 degree bend.
        var sim = PanelPage();
        sim.Player.Velocity = sim.Player.Forward * 18f;
        bool ran = false;
        float widest = 0f;
        Run(sim, 40f, s =>
        {
            ran |= s.InPanelRun;
            if (s.InPanelRun) widest = MathX.Max(widest, MathX.Abs(s.Player.Loc.D));
            return new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = s.Player.Speed < 18f ? 1f : 0f } };
        });
        _out.WriteLine($"outcome {sim.Outcome}, widest through the run {widest:0.0} m, ticks {sim.Grade.Ticks}");
        Assert.True(ran);
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
        Assert.True(widest < 4.4f, "the wheel holds the road through the bend");
        Assert.True(sim.Grade.Arrived);
        Assert.False(sim.InPanelRun, "the run is over once the page is");
    }

    [Fact]
    public void InkTakesALongCleanDriftThroughABend()
    {
        // The Ink tick: the page's best drift slid through a bend's apex without touching a wall or another car.
        float Drift(bool crash)
        {
            var sim = PanelPage();
            sim.Player.Velocity = sim.Player.Forward * 30f;
            bool hit = false;
            Run(sim, 30f, s =>
            {
                float ms = s.Player.Loc.MainS;
                bool inBend = ms > 192f && ms < 255f;
                if (crash && inBend && ms > 225f && !hit) { hit = true; s.DamagePlayer(0.02f, HitZone.Left, true, "crash:test"); }
                return new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 1f, Brake = ms > 150f && ms < 190f && s.Player.ForwardSpeed > 26f ? 1f : 0f, Handbrake = inBend } };
            });
            _out.WriteLine($"{(crash ? "with" : "without")} a crash mid-drift: best clean drift {sim.Progress.BestDrift:0.00} s, Ink {sim.Grade.Ink}");
            return sim.Progress.BestDrift;
        }
        float clean = Drift(false), crashed = Drift(true);
        Assert.True(clean > 1f, "a drift round the bend counts");
        Assert.Equal(0f, crashed);
    }

    [Fact]
    public void KeptTakesJuneUnhurtAndHeard()
    {
        var sim = PanelPage();
        Assert.False(PageScore.Grade(sim.Def, sim.Progress, true).Kept, "not without answering her or stopping for her");
        sim.Progress.JuneHeard = true;
        Assert.True(PageScore.Grade(sim.Def, sim.Progress, true).Kept);
        sim.DamagePlayer(0.01f, HitZone.Front, true, "barrel");
        Assert.False(sim.Progress.JuneHurt, "a knock doesn't hurt her");
        sim.DamagePlayer(0.07f, HitZone.Front, true, "barricade");
        Assert.True(sim.Progress.JuneHurt, "a hard hit does");
        Assert.False(PageScore.Grade(sim.Def, sim.Progress, true).Kept);
    }

    [Fact]
    public void Page2sRiverRunsUnderTheThirdHairpinAndNothingStandsInIt()
    {
        // docs/NINE_LEVELS.md page 2: "The third hairpin over the river". The land is carved down to the Vermilion; the
        // road keeps its own height above it; nothing the land plants, or the page places, stands in the water.
        var def = Level02Pontiac.Build();
        var land = new Landscape(def);
        var r = def.Land.Rivers[0];
        var mid = r.Points[r.Points.Count / 2];
        Assert.True(land.Height(mid.X, mid.Y) < r.Level - 0.5f, "the bed is under the water");
        var apex = def.Track.Main.Sample(2318f).Position;
        Assert.InRange(land.Height(apex.X, apex.Z), apex.Y - 0.2f, apex.Y + 0.1f);
        float toWater = r.Distance(apex.X, apex.Z) - r.Half;
        _out.WriteLine($"the hairpin's road {apex.Y - r.Level:0.0} m over the water, {toWater:0.0} m from its edge");
        // Close enough to see from the road, and far enough under it to look down on (the Unity check of 30 Nov 2026
        // never saw it at 22 m and 2.5 m down).
        Assert.True(apex.Y > r.Level + 3f, "the hairpin stands over the water");
        Assert.InRange(toWater, 12f, 20f);
        // The trackside camera inside the hairpin stands clear of the land, and the water is beyond the car from it.
        var shot = def.Shots.Find(sh => sh.Kind == ShotKind.Trackside);
        var eye = def.Track.Main.WorldAt(shot.AtS, shot.AtD, shot.Height);
        Assert.True(land.Height(eye.X, eye.Z) < eye.Y - 2f, "the trackside camera is above the ground");
        Assert.True(r.Distance(eye.X, eye.Z) > r.Distance(apex.X, apex.Z) + 10f, "the camera looks across the car to the water");
        var all = new List<ScenePiece>(new SceneryPlan(land).Pieces);
        all.AddRange(Crops.Plan(def, land));
        all.AddRange(Verges.Plan(def, land));
        foreach (var pr in def.Props)
        {
            var w = def.Track.Paths[pr.Path].WorldAt(pr.S, pr.D);
            all.Add(new ScenePiece(pr.Model, w.X, w.Z, 0f));
        }
        var wet = all.FindAll(piece => r.Distance(piece.X, piece.Z) < r.Half + 2f);
        foreach (var w in wet) _out.WriteLine($"  in the water: {w.Model} at ({w.X:0}, {w.Z:0})");
        Assert.Empty(wet);
    }

    [Fact]
    public void CliffTilesMeetTheirNeighboursWithNothingFolded()
    {
        // Landscape.SnapToCliff moves the land grid's vertices onto the cliffs' feet and rims: the canyon's (page 8's cap
        // rock drew as a row of teeth, 15 Dec 2026) and the desert mesas', a kilometre and more off in tiles of 16 to 64 m
        // cells (their faces zigzagged like an accordion, page 8 at 900 m). A vertex on a tile's edge only moves along
        // it, so tiles still meet their neighbours of a size; and no square folds over another (LandTiles.Unfold).
        var def = LevelRegistry.Build(8);
        var land = new Landscape(def);
        var tiles = new LandTiles(land, def.Track.Main.BoundsHalfWidth + 44f);
        var built = new Dictionary<long, GroundData>();
        var keys = new List<long>();
        foreach (var (s, reach) in new[] { (2100f, 400f), (2450f, 400f), (2800f, 400f), (3150f, 400f), (3450f, 400f), (300f, 2000f), (900f, 2000f) })
        {
            var f = def.Track.Main.Sample(s);
            tiles.Collect(f.Position.X, f.Position.Z, reach, keys);
            foreach (long k in keys) if (!built.ContainsKey(k)) built[k] = tiles.Build(k);
        }
        const int row = LandTiles.Cells + 1;
        int moved = 0, shared = 0;
        foreach (var (k, g) in built)
        {
            LandTiles.Decode(k, out int level, out int ix, out int iz);
            float cell = tiles.SizeAt(level) / LandTiles.Cells;
            for (int v = 0; v < row * row; v++)
            {
                float u = (g.V[v].X - tiles.RootMin.X) / cell, w = (g.V[v].Z - tiles.RootMin.Y) / cell;
                if (Math.Abs(u - MathF.Round(u)) > 0.01f || Math.Abs(w - MathF.Round(w)) > 0.01f) moved++;
            }
            for (int t = 0; t < g.T.Count; t += 3)
            {
                Vector3 a = g.V[g.T[t]], b = g.V[g.T[t + 1]], c = g.V[g.T[t + 2]];
                float area2 = (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
                // (Three vertices moved onto the same curving foot or rim make a sliver, all but flat either way.)
                Assert.True(area2 < 0.05f * cell * cell, $"a folded triangle in tile {level}/{ix}/{iz} at {a} {b} {c}");
            }
            if (built.TryGetValue(LandTiles.Key(level, ix + 1, iz), out var right))
            {
                shared++;
                for (int j = 0; j < row; j++)
                    Assert.True(Vector3.Distance(g.V[j * row + LandTiles.Cells], right.V[j * row]) < 1e-3f,
                                $"tile {level}/{ix}/{iz} and the one east of it part at row {j}");
            }
            if (built.TryGetValue(LandTiles.Key(level, ix, iz + 1), out var above))
            {
                shared++;
                for (int i = 0; i < row; i++)
                    Assert.True(Vector3.Distance(g.V[LandTiles.Cells * row + i], above.V[i]) < 1e-3f,
                                $"tile {level}/{ix}/{iz} and the one north of it part at column {i}");
            }
        }
        Assert.True(moved > 100, $"the cliffs' vertices moved onto their feet and rims ({moved})");
        Assert.True(shared > 4, $"neighbours compared ({shared})");
    }

    [Fact]
    public void OpenCountryListsItsScrubFirst()
    {
        // The ground shader draws open country's bushes (OLD_Scrub) in the first crop's colour, _OLD_CropRow[0], whatever
        // cover they stand in: in the red dirt's colour a bush was the ground's, a ghost of a disc (LEARNINGS G47).
        int open = 0;
        for (int page = 1; page <= 9; page++)
        {
            var land = new Landscape(LevelRegistry.Build(page));
            if (!land.Open) continue;
            open++;
            Assert.Equal(Crop.Scrub, Landscape.CropTable(land.Def)[0].crop);
        }
        Assert.True(open >= 2, $"only {open} open pages");   // the desert (7, 8) and the coast (9)
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)]
    public void NoSceneryStandsOnOrBesideARoad(int page)
    {
        // Owner, 14 Dec 2026: "there is house in the middle of the road". On page 5, where the highway doubles back 80 m
        // away, a farm facing the return leg put its barn on the outbound leg. What the scenery lays keeps clear of every
        // road's centre line, whichever road it was laid for: buildings, bins, mills, poles and rocks 25 m, plants 14 m.
        var land = new Landscape(LevelRegistry.Build(page));
        int near = 0;
        foreach (var p in new SceneryPlan(land).Pieces)
        {
            bool plant = p.Model.StartsWith("tree") || p.Model == "bush" || p.Model.StartsWith("saguaro");
            var road = land.NearestRoad(p.X, p.Z, 30f);
            if (!road.Found || road.Dist >= (plant ? 14f : 25f)) continue;
            _out.WriteLine($"page {page}: {p.Model} {road.Dist:0.0} m from path {road.Path} at main S {road.MainS:0}");
            near++;
        }
        Assert.Equal(0, near);
    }

    [Fact]
    public void Page2EndsInFrame2WithTheDinerAndItsTowerBehindTheCar()
    {
        // docs/NINE_LEVELS.md, frame 2: from the far road, the diner at the frame's left (0.13 across), its water tower
        // to its right (0.29), the car at 0.45, nothing tall between the camera and the car. The page starts in the
        // diner's lot, the pumps in it.
        var def = Level02Pontiac.Build();
        var panel = def.Panel;
        var road = def.Track.Main;
        var end = road.Sample(def.EndMainS);
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        float Across(string model)
        {
            var pr = def.Props.Find(p => p.Model == model);
            var w = def.Track.Paths[pr.Path].WorldAt(pr.S, pr.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = -Vector2.Dot(to, right), side = Vector2.Dot(to, new Vector2(-right.Y, right.X));
            return 0.5f + side / depth / (2f * half);
        }
        float diner = Across("diner_brick"), tower = Across("water_tower");
        _out.WriteLine($"diner {diner:0.00} across, tower {tower:0.00}, car {panel.CarX:0.00}");
        Assert.InRange(diner, 0.05f, 0.22f);
        Assert.InRange(tower, 0.22f, 0.38f);
        foreach (var p in def.Props)
        {
            if (p.Model != "corn_patch" && p.Model != "diner_brick" && p.Model != "water_tower" && p.Model != "diner_sign") continue;
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            Assert.True(Vector2.Dot(new Vector2(w.X, w.Z) - eye, right) < -panel.Distance + 4f, $"{p.Model} stands between the camera and the car");
        }
        // The start, the diner and the pumps share the lot.
        var land = new Landscape(def);
        foreach (var (s, d) in new[] { (0f, 0f), (Level02Pontiac.DinerS, Level02Pontiac.DinerD + 8f), (249f, -3.5f), (190f, 9f) })
        {
            var w = road.WorldAt(s, d);
            Assert.True(land.LotAt(w.X, w.Z) > 0.5f, $"({s}, {d}) is in the lot");
        }
    }

    [Fact]
    public void Page5EndsInFrame6WithTheStationBehindAndTheWindmillAhead()
    {
        // docs/NINE_LEVELS.md, frame 6: from the road home, the station behind the car at the frame's left (0.2 across),
        // the car at 0.6, the windmill ahead of it (0.82), nothing between the camera and the car. The pumps of the fuel
        // stop under siege stand in the station's forecourt, clear of the road home.
        var def = Level05Shamrock.Build();
        var panel = def.Panel;
        var road = def.Track.Main;
        var end = road.Sample(def.EndMainS);
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        float Across(PropPlacement pr)
        {
            var w = def.Track.Paths[pr.Path].WorldAt(pr.S, pr.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = -Vector2.Dot(to, right), side = Vector2.Dot(to, new Vector2(-right.Y, right.X));
            return 0.5f + side / depth / (2f * half);
        }
        float station = Across(def.Props.Find(p => p.Model == "gas_station"));
        float windmill = Across(def.Props.FindLast(p => p.Model == "windmill"));
        _out.WriteLine($"station {station:0.00} across, windmill {windmill:0.00}, car {panel.CarX:0.00}");
        Assert.InRange(station, 0.1f, 0.3f);
        Assert.InRange(windmill, 0.72f, 0.92f);
        foreach (var p in def.Props)
        {
            // In the frame and nearer the camera than the car's far side.
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = -Vector2.Dot(to, right), side = Vector2.Dot(to, new Vector2(-right.Y, right.X));
            Assert.False(depth > 0f && depth < panel.Distance - 1f && MathF.Abs(side) < depth * half + 2f, $"{p.Model} at {p.S:0} stands between the camera and the car");
        }
        var pumps = road.WorldAt(def.Donut.S, def.Donut.D);
        var land = new Landscape(def);
        Assert.True(land.LotAt(pumps.X, pumps.Z) > 0.5f, "the pumps stand on the forecourt");
    }

    [Fact]
    public void Page6EndsFacingTheMilkyWayWithNothingInFront()
    {
        // docs/NINE_LEVELS.md, frame 5: the Milky Way rising from the right-hand horizon. The night sky's band (NightSky,
        // the night look's SkyTurn) stands from the horizon south-south-east up through the east, so the panel's camera,
        // on the car's right, looks south-east: the road ends heading south-west. Nothing between the camera and the car.
        var def = Level06Caprock.Build();
        var road = def.Track.Main;
        var end = road.Sample(def.EndMainS);
        float heading = end.Yaw * 180f / MathF.PI;
        _out.WriteLine($"the road ends heading {heading:0} degrees");
        Assert.InRange(heading, -145f, -125f);
        var panel = def.Panel;
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        foreach (var p in def.Props)
        {
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = -Vector2.Dot(to, right), side = Vector2.Dot(to, new Vector2(-right.Y, right.X));
            Assert.False(depth > 0f && depth < panel.Distance - 1f && MathF.Abs(side) < depth * half + 2f, $"{p.Model} at {p.S:0} stands between the camera and the car");
        }
    }

    [Fact]
    public void Page7EndsBesideTheAdobeWallsWithNothingInFront()
    {
        // docs/NINE_LEVELS.md, frame 7: the car small beside adobe walls and a doorway at first light. The camera on the
        // car's right looks across it to the walls standing on the far side; nothing between the camera and the car, and
        // the light is dawn's by the time the Panel Run starts.
        // The Sandias and the dawn are east of the old town: the road ends heading north, the camera on its left looking east.
        var def = Level07OldTown.Build();
        Assert.True(def.LookToS <= def.Panel.StartS, "first light before the panel");
        var road = def.Track.Main;
        Assert.InRange(road.Length, def.EndMainS + LevelDef.RunOut - 1f, def.EndMainS + LevelDef.RunOut + 1f);
        var end = road.Sample(def.EndMainS);
        var look = -new Vector2(end.Right.X, end.Right.Y) * def.Panel.Side;
        _out.WriteLine($"the panel's camera looks along ({look.X:0.00}, {look.Y:0.00})");
        Assert.True(look.X > 0.9f, "the camera looks east");
        var panel = def.Panel;
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        int walls = 0;
        foreach (var p in def.Props)
        {
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = -Vector2.Dot(to, right), side = Vector2.Dot(to, new Vector2(-right.Y, right.X));
            Assert.False(depth > 0f && depth < panel.Distance - 1f && MathF.Abs(side) < depth * half + 2f, $"{p.Model} at {p.S:0} stands between the camera and the car");
            if (depth > panel.Distance && MathF.Abs(side) < depth * half) walls++;
        }
        _out.WriteLine($"{walls} buildings in frame 7 behind the car");
        // One or two: frame 7 has one adobe beside the car and the Sandias over open ground past it (a row of
        // two-storey fronts hid them until 1 Dec 2026).
        Assert.InRange(walls, 1, 2);
    }

    [Fact]
    public void Page7HidingInAShadowLetsTheBeamPassAndTheOpenRoadGetsSeen()
    {
        // docs/NINE_LEVELS.md page 7, "Hunted": stopped in a wall's shadow with the lights off, a searchlight sweeping
        // over the car doesn't see it; stopped at the same spot with the lights on, it does, and the trucks come.
        var def = Level07OldTown.Build();
        // Find a shadow a beam sweeps over: tick a sim with the car parked at the start and watch the beams.
        var probe = new LevelSim(def, LevelRegistry.StartRun(7));
        var hit = new Dictionary<int, int>();
        for (int i = 0; i < 60 * 25; i++)
        {
            probe.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Brake = 1f } });
            for (int k = 0; k < def.Shadows.Count; k++)
            {
                var w = def.Track.Main.WorldAt(def.Shadows[k].X, def.Shadows[k].Y);
                if (probe.InBeam(new Vector2(w.X, w.Z), 0f)) hit[k] = hit.TryGetValue(k, out int c) ? c + 1 : 1;
            }
        }
        Assert.NotEmpty(hit);
        int best = -1;
        foreach (var kv in hit) if (best < 0 || kv.Value > hit[best]) best = kv.Key;
        var sh = def.Shadows[best];
        _out.WriteLine($"shadow at {sh.X:0} m lit {hit[best] / 60f:0.0} s in 25 s; {hit.Count} of {def.Shadows.Count} shadows swept");

        int Spotted(bool dark)
        {
            var sim = new LevelSim(Level07OldTown.Build(), LevelRegistry.StartRun(7));
            sim.Player.PlaceOnTrack(sim.Track, 0, sh.X, sh.Y);
            sim.Player.Yaw = sim.Track.Main.Sample(sh.X).Yaw;
            var events = new List<SimEvent>();
            bool lit = false;
            for (int i = 0; i < 60 * 25; i++)
            {
                // The handbrake holds it (at a standstill the brake pedal reverses).
                var cmd = new PlayerCommands { Choice = -1, Drive = new DriveInput { Handbrake = true }, Lights = dark && i == 0 };
                sim.Tick(LevelSim.FixedDt, cmd);
                sim.DrainEvents(events);
                lit |= sim.InBeam(sim.Player.Pos2, 0f);
            }
            Assert.True(lit, "a beam passed over the car");
            return events.FindAll(e => e.Type == SimEventType.Spotted).Count;
        }
        int hidden = Spotted(true), seen = Spotted(false);

        // And driving fast is wrong: through the lanes with the headlights on and never stopping, the car is seen again
        // as soon as the alarm has rested.
        var fast = new LevelSim(Level07OldTown.Build(), LevelRegistry.StartRun(7));
        var bot = new AutoDriver();
        var evs = new List<SimEvent>();
        for (int i = 0; i < 60 * 300 && fast.Player.Loc.MainS < 1800f && fast.Outcome == LevelOutcome.Running; i++)
        {
            var c = bot.Drive(fast, LevelSim.FixedDt);
            c.Lights = false;
            if (c.Drive.Handbrake && fast.Player.Speed < 2f) c.Drive = new DriveInput { Throttle = 1f, Steer = c.Drive.Steer };
            fast.Tick(LevelSim.FixedDt, c);
            fast.DrainEvents(evs);
        }
        int reckless = evs.FindAll(e => e.Type == SimEventType.Spotted).Count;
        _out.WriteLine($"spotted hidden {hidden}, in the open {seen}, driven through lit {reckless}");
        Assert.Equal(0, hidden);
        Assert.True(seen >= 1, "the lit car was seen");
        Assert.True(reckless >= 4, "driven through lit, seen " + reckless);
    }

    [Fact]
    public void Page8EndsSideOnDrivingTowardTheCliffsPastASaguaro()
    {
        // docs/NINE_LEVELS.md, frame 8: the car side-on, driving the frame's left to right, a saguaro behind it to the
        // frame's left, red rock beyond. The road ends heading west, so the camera is north of it looking south (the
        // late-morning sun high in front of it, backlighting the car as frame 8's sunset does). Nothing stands between
        // the camera and the car. (Until 1 Dec 2026 the camera was south of the road and the car drove right to left,
        // the frame mirrored, past a saguaro 5 m from the lens.)
        var def = Level08BlackCanyon.Build();
        var road = def.Track.Main;
        Assert.InRange(road.Length, def.EndMainS + LevelDef.RunOut - 1f, def.EndMainS + LevelDef.RunOut + 1f);
        var end = road.Sample(def.EndMainS);
        var panel = def.Panel;
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;   // from the car toward the camera
        var look = -right;
        var screenRight = new Vector2(look.Y, -look.X);
        _out.WriteLine($"the panel's camera looks along ({look.X:0.00}, {look.Y:0.00})");
        Assert.True(look.Y < -0.9f, "the camera looks south");
        Assert.True(Vector2.Dot(end.Tangent, screenRight) > 0.9f, "the car drives the frame's left to right");
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        int behind = 0;
        foreach (var p in def.Props)
        {
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = Vector2.Dot(to, look), side = Vector2.Dot(to, screenRight);
            if (depth <= 0f) continue;
            float across = 0.5f + side / depth / (2f * half);
            if (across < -0.05f || across > 1.05f) continue;
            Assert.False(depth < panel.Distance - 1f, $"{p.Model} at {p.S:0} stands between the camera and the car");
            if (p.Model != "saguaro") continue;
            _out.WriteLine($"a saguaro {depth:0} m off, {across:0.00} across the frame");
            if (across > 0.05f && across < 0.4f) behind++;
        }
        Assert.True(behind >= 1, "frame 8's saguaro, beyond the road to the frame's left of the car");
    }

    [Fact]
    public void Page9EndsOnThePierOverTheSeaWithTheWheelBehind()
    {
        // docs/NINE_LEVELS.md, frame 9: the pier at sunset, the Ferris wheel, the sun on the water, the car side-on. The
        // road is on land to the shore and over the sea after it; the panel's camera, off the pier's north side, looks
        // south-south-west across the car to the wheel standing behind it on the frame's left (the sun, south-west, low
        // on its right); nothing between the camera and the car.
        var def = Level09SantaMonica.Build();
        var land = new Landscape(def);
        var road = def.Track.Main;
        Assert.InRange(road.Length, def.EndMainS + 39f, def.EndMainS + 41f);   // to the pier's end (LevelDef.RunOut)
        for (float s = 0f; s < Level09SantaMonica.ShoreS - 60f; s += 20f)
        {
            var w = road.WorldAt(s, 0f);
            Assert.False(land.InWater(w.X, w.Z, 0f), $"the road at {s:0} m is in the sea");
        }
        for (float s = Level09SantaMonica.ShoreS + 60f; s < def.EndMainS; s += 40f)
        {
            var w = road.WorldAt(s, 0f);
            Assert.True(land.InWater(w.X, w.Z, 0f), $"the pier at {s:0} m isn't over the sea");
        }
        var end = road.Sample(def.EndMainS);
        var panel = def.Panel;
        var right = new Vector2(end.Right.X, end.Right.Y) * panel.Side;
        var look = -right;
        float bearing = (MathF.Atan2(look.X, look.Y) * 180f / MathF.PI + 360f) % 360f;
        _out.WriteLine($"the panel's camera looks along bearing {bearing:0}");
        Assert.InRange(bearing, 200f, 220f);
        var eye = new Vector2(end.Position.X, end.Position.Z) + right * panel.Distance;
        float half = MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f);
        bool wheel = false;
        foreach (var p in def.Props)
        {
            var w = def.Track.Paths[p.Path].WorldAt(p.S, p.D);
            var to = new Vector2(w.X, w.Z) - eye;
            float depth = Vector2.Dot(to, look), side = Vector2.Dot(to, new Vector2(look.Y, -look.X));
            if (depth <= 0f) continue;
            float across = 0.5f + side / depth / (2f * half);
            if (depth < panel.Distance - 1f && across > -0.05f && across < 1.05f) Assert.Fail($"{p.Model} at {p.S:0} stands between the camera and the car");
            if (p.Model == "ferris_wheel")
            {
                _out.WriteLine($"the wheel at {across:0.00} across, {depth:0} m off");
                wheel = depth > panel.Distance && across > 0.05f && across < 0.45f;
            }
        }
        Assert.True(wheel, "the Ferris wheel behind the car on the frame's left");
    }

    [Fact]
    public void ABridgeStandsOverTheRiverAndHoldsTheCarToItsDeck()
    {
        // Pages 1 and 3 cross rivers on bridges (LevelDef.Bridges, LevelKit.Bridge): the land falls away under the deck
        // to the water, nothing is held up to the deck, and the car can't drive off its edge.
        var def = new LevelDef { Number = 96, Title = "Bridge", Type = LevelType.Battle, Time = TimeOfDay.Afternoon, EndMainS = 560f, Seed = 5 };
        var rb = new RoadBuilder("bridge", Vector2.Zero, 0f);
        rb.Straight(600);
        var main = rb.Build();
        main.HalfWidth = 4.4f;
        main.Shoulder = 1.6f;
        main.BoundsHalfWidth = 16f;
        def.Track = new TrackNetwork();
        def.Track.AddMain(main);
        def.Land = new LandDef { Style = LandStyle.Cornbelt };
        var river = new RiverDef { Width = 60f, Level = -9f, Depth = 3f, Banks = 14f };
        for (float x = -400f; x <= 400f; x += 50f) river.Points.Add(new Vector2(x, 300f));
        def.Land.Rivers.Add(river);
        var k = new LevelKit(def, 96);
        k.Bridge(230f, 370f, true, "Test");
        var land = new Landscape(def);
        var mid = main.Sample(300f).Position;
        float under = land.Height(mid.X, mid.Z);
        _out.WriteLine($"deck {mid.Y:0.0}, the ground under its middle {under:0.0}, the water {river.Level}");
        Assert.True(under < river.Level, "the river bed under the deck's middle");
        var bank = main.Sample(262f).Position;   // past the abutment's slope
        Assert.True(land.Height(bank.X, bank.Z) < bank.Y - 1.5f, "nothing held up to the deck on the bank");
        // The road's strip of fine ground meets the land under the deck, not the deck's edge.
        var strip = RoadStrip.Build(def.Track, land, 280f, 320f);
        foreach (var v in strip.V) Assert.True(v.Y < mid.Y - 1.5f, $"strip ground at {v.Y:0.0} hangs from the deck");
        // The car is held to the deck: past its edge is out of the corridor, as wide as the road and shoulder.
        var edge = main.WorldAt(300f, main.HalfWidth + main.Shoulder + 1.5f);
        var loc = def.Track.Locate(new Vector2(edge.X, edge.Z), default);
        Assert.True(def.Track.CorridorPenetration(new Vector2(edge.X, edge.Z), loc, out _) > 0.5f, "off the deck's edge is out");
        var verge = main.WorldAt(100f, main.HalfWidth + main.Shoulder + 1.5f);
        loc = def.Track.Locate(new Vector2(verge.X, verge.Z), default);
        Assert.Equal(0f, def.Track.CorridorPenetration(new Vector2(verge.X, verge.Z), loc, out _));
    }

    [Fact]
    public void Page9CarriesAStreetOverTheChannelClearOfTheCar()
    {
        // Page 9's Los Angeles River (LevelDef.Crossings, BridgeFrame.Crossing): a town street crosses the channel on a
        // bridge, its deck level with the banks and the town's street running on from both its ends with nothing built
        // across it; nothing of the bridge stands where the car can go, and over it the bridge is 4 m up or more.
        var def = Level09SantaMonica.Build();
        var land = new Landscape(def);
        var main = def.Track.Main;
        var cr = Assert.Single(def.Crossings);
        Assert.True(land.InChannel(cr.S - 20f) && land.InChannel(cr.S + 20f), "the bridge is over the channel");
        var (reach, left, right) = BridgeFrame.Deck(def.Track, land, cr.S);
        float roadY = main.Sample(cr.S).Position.Y;
        _out.WriteLine($"deck at {cr.S}: {reach:0.0} m either side, {left:0.00} and {right:0.00} up over the road at {roadY:0.00}");
        Assert.True(reach > main.BoundsHalfWidth + 10f, "the deck reaches the banks");
        Assert.True(left - roadY > 6f && right - roadY > 6f, "the deck level with the banks, high over the road");
        int hint = 0;
        float low = float.MaxValue;
        foreach (var q in BridgeFrame.Crossing(def.Track, cr, land).Quads)
            foreach (var v in new[] { q.A, q.B, q.C, q.D })
            {
                main.Project(new Vector2(v.X, v.Z), ref hint, out _, out float d);
                if (MathF.Abs(d) <= main.BoundsHalfWidth + 1f) low = MathF.Min(low, v.Y - roadY);
            }
        _out.WriteLine($"lowest of it over the corridor: {low:0.00} m up");
        Assert.True(low >= 4f, $"the bridge is {low:0.00} m over where the car can go");

        var towns = new TownPlan(def, land);
        var c = main.WorldAt(cr.S, 0f);
        var deck = Assert.Single(towns.Streets, st => !float.IsNaN(st.DeckA));
        Assert.True(Vector2.Distance((deck.A + deck.B) * 0.5f, new Vector2(c.X, c.Z)) < 0.5f, "the street's on the deck");
        foreach (float side in new[] { -1f, 1f })
        {
            var end = main.WorldAt(cr.S, side * reach);
            Assert.Contains(towns.Streets, st => float.IsNaN(st.DeckA) && Vector2.Distance(st.A, new Vector2(end.X, end.Z)) < 0.5f);
            var dir = Vector2.Normalize(new Vector2(end.X - c.X, end.Z - c.Z));
            foreach (var pc in towns.Pieces)
            {
                if (pc.Model.StartsWith("palm") || pc.Model.StartsWith("tree") || pc.Model == "street_light") continue;   // (beside it)
                var o = new Vector2(pc.X - end.X, pc.Z - end.Z);
                float along = Vector2.Dot(o, dir), across = MathF.Abs(o.X * dir.Y - o.Y * dir.X);
                Assert.False(along > -2f && along < 60f && across < cr.Half + 2f, $"{pc.Model} stands in the street off the bridge");
            }
        }
    }

    [Fact]
    public void Page1EndsOnTheBridgeWithTheSkylineAcrossTheFrame()
    {
        // docs/NINE_LEVELS.md, frame 1: from the top of the bridge, the city's towers across the middle and right of the
        // frame and the sun setting in the west (bearing 268, the "chicago" look) near its left edge; the car on the deck,
        // the ground far below.
        var def = Level01Skyway.Build();
        var road = def.Track.Main;
        var end = road.Sample(def.EndMainS);
        var panel = def.Panel;
        float look = MathF.Atan2(-end.Right.X * panel.Side, -end.Right.Y * panel.Side) * 180f / MathF.PI;   // the camera's bearing
        if (look < 0f) look += 360f;
        float half = MathF.Atan(MathF.Tan(panel.HFov * 0.5f * MathF.PI / 180f)) * 180f / MathF.PI;
        float Across(float bearing) => 0.5f + MathF.Tan((bearing - look) * MathF.PI / 180f) / (2f * MathF.Tan(half * MathF.PI / 180f));
        _out.WriteLine($"camera bearing {look:0}; skyline {Across(def.Land.SkylineFrom):0.00} to {Across(def.Land.SkylineTo):0.00}, sun {Across(268f):0.00}");
        Assert.InRange(Across(def.Land.SkylineFrom), 0.25f, 0.5f);
        Assert.InRange(Across(def.Land.SkylineTo), 0.8f, 1.05f);
        Assert.InRange(Across(268f), 0f, 0.25f);
        var land = new Landscape(def);
        Assert.True(land.Height(end.Position.X, end.Position.Z) < end.Position.Y - 15f, "the ground far below the deck");
    }

    [Fact]
    public void Page1sCityFillsTheGroundBetweenTheRoadAndTheTowers()
    {
        // Frame 1 has brick streets from the Skyway out to the towers, where the panel showed green fields until the
        // review of 14 Dec 2026. The city's blocks stand from CityFrom to CityTo off the road, never in the Calumet or
        // on a road, and fill the panel's side of the bridge; no corn grows in it.
        var def = Level01Skyway.Build();
        var land = new Landscape(def);
        var city = new TownPlan(def, land).Pieces.FindAll(p => p.Model.StartsWith("city_"));
        var end = def.Track.Main.Sample(def.EndMainS);
        var r = def.Land.Rivers[0];
        int behind = 0, bad = 0;
        foreach (var p in city)
        {
            float off = land.OffRoad(p.X, p.Z);
            var road = land.NearestRoad(p.X, p.Z, 30f);
            if (off < def.Land.CityFrom || off > def.Land.CityTo || r.Distance(p.X, p.Z) < r.Half + 10f || (road.Found && road.Dist < 25f))
            {
                _out.WriteLine($"  {p.Model} at ({p.X:0}, {p.Z:0}): {off:0} m off the road, {r.Distance(p.X, p.Z) - r.Half:0} m from the water");
                bad++;
            }
            // The panel camera looks across the deck to the side Panel.Side names; the blocks out to 1.5 km on it.
            float across = (p.X - end.Position.X) * -end.Right.X * def.Panel.Side + (p.Z - end.Position.Z) * -end.Right.Y * def.Panel.Side;
            if (across > 0f && Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(end.Position.X, end.Position.Z)) < 1500f) behind++;
        }
        _out.WriteLine($"{city.Count} city blocks, {behind} within 1.5 km behind the panel's car");
        Assert.Equal(0, bad);
        Assert.InRange(city.Count, 3000, 12000);
        Assert.True(behind > 400, "the city stands behind the bridge's top");
        Assert.Empty(Crops.Plan(def, land));
    }

    [Fact]
    public void Page3EndsLookingThroughTheTrussOverTheRiver()
    {
        // docs/NINE_LEVELS.md, frame 3: the camera on the deck inside the bridge's near truss, the car in the far lane
        // with the far truss's girders behind it; the bridge's deck over the river and its floodplain far below. (Until
        // 15 Dec 2026 it stood 2 m outside the near truss, whose girders and plates swept across the lens: Unity check.)
        var def = Level03ChainOfRocks.Build();
        var main = def.Track.Main;
        var panel = def.Panel;
        float lane = panel.Lane(main), edge = main.HalfWidth + main.Shoulder;
        float eye = lane + panel.Side * MathF.Min(panel.Distance, panel.Reach - panel.Side * lane);   // as PanelRig stands it
        _out.WriteLine($"the car {lane:0.0} m from the road's middle, the camera {eye:0.0}, the railing {edge - 0.12f:0.0}");
        Assert.True(panel.Side * lane < 0f, "the car in the far lane");
        Assert.InRange(panel.Side * eye, 0f, edge - 0.6f);
        Assert.True(MathF.Abs(eye - lane) > 6f, "the camera far enough off to frame the car");
        Assert.Contains(def.Bridges, b => b.Truss && b.S0 <= panel.StartS && b.S1 >= def.EndMainS);
        var land = new Landscape(def);
        var end = main.Sample(def.EndMainS).Position;
        Assert.True(land.Height(end.X, end.Z) < end.Y - 6f, "the bridge high over the ground");
        // Behind the car, down the river: water from the far truss out into the rain's haze all through the Panel Run,
        // and past the end the far bank's wooded bluffs rising 40 m and more over the water (frame 3: the river between
        // wooded hills). Until 14 Dec 2026 the river crossed 700 m before the panel, which looked across fields.
        var river = def.Land.Rivers[0];
        for (float s = panel.StartS; s <= def.EndMainS; s += 50f)
        {
            var c = main.Sample(s);
            for (float d = 30f; d <= 400f; d += 30f)
            {
                var q = c.Position - new Vector3(c.Right.X, 0f, c.Right.Y) * (d * panel.Side);
                Assert.True(land.InWater(q.X, q.Z), $"water behind the car at {s:0} m, {d:0} m off");
            }
        }
        var e = main.Sample(def.EndMainS);
        float crest = 0f;
        for (float k = 100f; k <= 600f; k += 25f)
        {
            var q = e.Position + new Vector3(e.Tangent.X, 0f, e.Tangent.Y) * k;
            crest = MathF.Max(crest, land.Height(q.X, q.Z) - river.Level);
        }
        _out.WriteLine($"the far bank's bluffs {crest:0} m over the water");
        Assert.True(crest > 40f, "wooded bluffs over the far bank");
    }

    [Fact]
    public void SideOnWheelTakesTheBendButNotFlatOut()
    {
        // No steering from the player: the wheel holds the lane. Flat out it runs wide; braking holds the lane;
        // drifting carries more speed round than braking does, and stays on the road.
        float Through(Func<LevelSim, DriveInput> drive, out float widest, out float exit)
        {
            var sim = SideOnBend();
            sim.Player.Velocity = sim.Player.Forward * 30f;
            widest = 0f;
            float scraped = 0f;
            exit = 0f;
            for (int i = 0; i < 60 * 12 && sim.Player.Loc.MainS < 400f; i++)
            {
                sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = drive(sim) });
                if (sim.Player.Loc.MainS > 190f && sim.Player.Loc.MainS < 290f) widest = MathX.Max(widest, MathX.Abs(sim.Player.Loc.D));
                if (sim.Player.Loc.MainS > 262f && exit == 0f) exit = sim.Player.ForwardSpeed;
                scraped += sim.Player.WallScrapeSpeed > 0f ? LevelSim.FixedDt : 0f;
            }
            return scraped;
        }
        float bendStart = 200f;
        Through(s => new DriveInput { Throttle = 1f }, out float flatWide, out _);
        Through(s => new DriveInput { Throttle = 1f, Brake = s.Player.Loc.MainS > bendStart - 60f && s.Player.ForwardSpeed > 19f ? 1f : 0f, Steer = 1f },
            out float brakeWide, out float brakeExit);
        Through(s =>
        {
            float ms = s.Player.Loc.MainS;
            bool inBend = ms > bendStart - 8f && ms < bendStart + 55f;
            return new DriveInput { Throttle = 1f, Brake = ms > bendStart - 45f && ms < bendStart && s.Player.ForwardSpeed > 26f ? 1f : 0f, Handbrake = inBend };
        }, out float driftWide, out float driftExit);
        _out.WriteLine($"flat out widest {flatWide:0.0} m; braking widest {brakeWide:0.0} m, out at {brakeExit:0.0} m/s; drifting widest {driftWide:0.0} m, out at {driftExit:0.0} m/s");
        Assert.True(flatWide > 7f, "flat out runs wide of the road");
        Assert.True(brakeWide < 4.4f, "braking for it keeps it on the tarmac (the player's steer is ignored)");
        Assert.True(driftWide < 6.8f, "a drift stays on the road");
        Assert.True(driftExit > brakeExit, "a drift carries more speed round than braking does");
    }

    /// <summary>Drives SideOnBend at 25 m/s; <paramref name="tapAfter"/> game seconds into the cue a single DRIFT tap
    /// (none if negative). Returns where the cue began, its game seconds waiting, and whether the car slid in the bend.</summary>
    private static (float at, float waited, bool slid, bool slowWhileWaiting) DriftCueRun(float tapAfter)
    {
        var sim = SideOnBend();
        sim.Player.Velocity = sim.Player.Forward * 25f;
        float at = -1f, waited = 0f;
        bool slid = false, slow = true, tapped = false;
        for (int i = 0; i < 60 * 12 && sim.Player.Loc.MainS < 300f; i++)
        {
            bool tap = tapAfter >= 0f && !tapped && sim.DriftCue.Active && waited >= tapAfter;
            tapped |= tap;
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drift = tap, Drive = new DriveInput { Throttle = 0.7f } });
            if (sim.DriftCue.Active)
            {
                if (at < 0f) at = sim.Player.Loc.MainS;
                waited += LevelSim.FixedDt;
                slow &= sim.DriftCue.TimeScale == DriftCue.Slow;
            }
            float ms = sim.Player.Loc.MainS;
            if (ms > 205f && ms < 262f && sim.Player.Drifting && MathX.Abs(sim.Player.SlipAngle) > 0.15f) slid = true;
        }
        return (at, waited, slid, slow);
    }

    [Fact]
    public void ASideOnBendWaitsInSlowMotionForDriftThenGoesOnWithoutIt()
    {
        // Owner, 2 Dec 2026: before each turn of a side-on page, slow motion and a ripple on DRIFT; no tap in about two
        // seconds and time runs on and the bend plays without the drift.
        var (at, waited, slid, slow) = DriftCueRun(-1f);
        _out.WriteLine($"cue at {at:0.0} m, waited {waited:0.00} s game time, slid {slid}");
        Assert.InRange(at, 160f, 199f);   // the bend starts at 200 m: a car length or so plus the wait's distance before it
        Assert.True(slow, "time runs at a quarter while the cue waits");
        Assert.InRange(waited, DriftCue.Wait * DriftCue.Slow - 0.05f, DriftCue.Wait * DriftCue.Slow + 0.05f);
        Assert.False(slid, "untapped, the bend is taken without a drift");
    }

    [Fact]
    public void ATapOnTheDriftCueDriftsTheCarRound()
    {
        var (at, waited, slid, _) = DriftCueRun(0.2f);
        _out.WriteLine($"cue at {at:0.0} m, waited {waited:0.00} s game time, slid {slid}");
        Assert.InRange(waited, 0.18f, 0.25f);   // the tap ends the slow motion at once
        Assert.True(slid, "one tap and the car slides round the bend");
    }

    [Fact]
    public void TheDriftCueIsOnlyOnSideOnPages()
    {
        var sim = PanelPage();
        sim.Player.Velocity = sim.Player.Forward * 25f;
        bool cued = false;
        for (int i = 0; i < 60 * 8; i++)
        {
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 0.7f } });
            cued |= sim.DriftCue.Active;
        }
        Assert.False(cued, "a chase page (and its Panel Run) has no cue");
        foreach (int n in new[] { 2, 5 })
        {
            var cue = new LevelSim(LevelRegistry.Build(n), LevelRegistry.StartRun(n)).DriftCue;
            _out.WriteLine($"page {n}: {cue.Bends.Count} bends cued");
            Assert.NotEmpty(cue.Bends);
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void EveryCurveOfASideOnPageIsCuedAndDriftedRoundOnTheRoad(int n)
    {
        // Owner, 10 Dec 2026: "Whenever there is a curve assist the drift. The drifts at multi-continuous curves is not
        // rightly done." A player with the gas held who taps DRIFT on each cue drifts every curve and stays on the road;
        // page 2's opening S-bend (three curves back to back) takes one cue. Before, curves wider than 75 m had no cue and
        // were run off flat out, and the S-bend's second curve came uncued while the first was held.
        var sim = new LevelSim(LevelRegistry.Build(n), LevelRegistry.StartRun(n));
        sim.Run.Fuel = sim.Player.Spec.FuelCapacity;   // page 2's tank is filled at the diner, which this player drives past
        var curves = sim.DriftCue.Bends;
        var held = new bool[curves.Count];
        var widest = new float[curves.Count];
        var cues = new List<float>();
        float waited = 0f;
        for (int i = 0; i < 60 * 600 && sim.Outcome == LevelOutcome.Running; i++)
        {
            bool before = sim.DriftCue.Active;
            waited = before ? waited + LevelSim.FixedDt / DriftCue.Slow : 0f;
            bool tap = before && waited >= 0.3f && waited < 0.3f + LevelSim.FixedDt / DriftCue.Slow;
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = sim.Dialogue.AwaitingChoice ? 0 : -1, Drift = tap, Drive = new DriveInput { Throttle = 1f } });
            if (sim.DriftCue.Active && !before) cues.Add(sim.Player.Loc.MainS);
            float ms = sim.Player.Loc.MainS;
            for (int k = 0; k < curves.Count; k++)
            {
                if (ms < curves[k].S0 || ms > curves[k].S1 || sim.Player.Loc.Path != 0) continue;
                held[k] |= sim.DriftCue.Holding;
                widest[k] = MathX.Max(widest[k], MathX.Abs(sim.Player.Loc.D));
            }
        }
        var main = sim.Track.Main;
        for (int k = 0; k < curves.Count; k++)
            _out.WriteLine($"page {n} curve {curves[k].S0:0}-{curves[k].S1:0} m, r {curves[k].Radius:0} m, {curves[k].TurnDeg:0} deg: held {held[k]}, widest {widest[k]:0.0} m");
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
        Assert.Equal(sim.DriftCue.Runs, cues.Count);
        Assert.All(held, Assert.True);
        Assert.All(widest, w => Assert.True(w < main.HalfWidth + main.Shoulder, "off the road in a curve: " + w));
        if (n == 2)
        {
            Assert.InRange(curves[0].S0, 140f, 150f);
            Assert.Single(cues, c => c < curves[2].S1);   // the S-bend: one cue, held through all three curves
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void EveryCarFinishesASideOnPageWithTheDriftCue(int n)
    {
        // Owner, 12 Dec 2026: "fix all the cars and all the levels". Every car the player can drive, tapping each cue:
        // it finishes the page, and on page 2 (driven in whatever car the run has) every curve stays on the road. Before
        // 12 Dec the hold stayed on at a crawl: the RV never got past page 2's S-bend, the RV and the Bulwark never
        // finished page 5, and a Stratos rammed in page 5's last bend turned on the spot out to the verge. Page 5 always
        // gives the Kestrel; there a light car can still be pushed wide by a gang's bike, which isn't the drift.
        var failed = new List<string>();
        foreach (var spec in VehicleCatalog.PlayerVehicles)
        {
            var def = LevelRegistry.Build(n);
            if (def.ForcedVehicle != null) def.ForcedVehicle = spec.Id;
            var run = LevelRegistry.StartRun(n);
            run.VehicleId = spec.Id;
            var sim = new LevelSim(def, run);
            sim.Run.Fuel = sim.Player.Spec.FuelCapacity;
            var curves = sim.DriftCue.Bends;
            float waited = 0f, widest = 0f;
            for (int i = 0; i < 60 * 600 && sim.Outcome == LevelOutcome.Running; i++)
            {
                bool before = sim.DriftCue.Active;
                waited = before ? waited + LevelSim.FixedDt / DriftCue.Slow : 0f;
                bool tap = before && waited >= 0.3f && waited < 0.3f + LevelSim.FixedDt / DriftCue.Slow;
                sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = sim.Dialogue.AwaitingChoice ? 0 : -1, Drift = tap, Drive = new DriveInput { Throttle = 1f } });
                float ms = sim.Player.Loc.MainS;
                if (sim.Player.Loc.Path == 0)
                    foreach (var c in curves) if (ms >= c.S0 && ms <= c.S1) widest = MathX.Max(widest, MathX.Abs(sim.Player.Loc.D));
            }
            var main = sim.Track.Main;
            _out.WriteLine($"page {n} {spec.Id}: {sim.Outcome}, widest in a curve {widest:0.0} m (edge {main.HalfWidth + main.Shoulder:0.0})");
            if (sim.Outcome != LevelOutcome.Complete) failed.Add(spec.Id + " " + sim.Outcome);
            else if (n == 2 && widest >= main.HalfWidth + main.Shoulder) failed.Add(spec.Id + $" off the road ({widest:0.0} m)");
        }
        Assert.Empty(failed);
    }

    private static void Run(LevelSim sim, float seconds, Func<LevelSim, PlayerCommands> input)
    {
        int steps = (int)(seconds / LevelSim.FixedDt);
        for (int i = 0; i < steps && sim.Outcome == LevelOutcome.Running; i++) sim.Tick(LevelSim.FixedDt, input(sim));
    }

    private static PlayerCommands Floor(float steer = 0f, bool boost = false) =>
        new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 1f, Steer = steer, Boost = boost } };

    [Fact]
    public void RammingShamblersKillsThemAndFillsRush()
    {
        var def = MiniLevel(k => k.Horde(ZombieType.Shambler, 150, 2.3f, 8, 2f));
        var sim = new LevelSim(def, Level03Springfield.FreshRun());
        sim.Player.Velocity = sim.Player.Forward * 25f;
        Run(sim, 8f, s => Floor());
        _out.WriteLine($"kills {sim.Zombies.KillCount} rush {sim.Rush:0.00} gum {sim.Gum:0.00} integrity {sim.Damage.Integrity:0.00}");
        Assert.True(sim.Zombies.KillCount >= 3);
        Assert.True(sim.Rush > 0.08f);
        Assert.True(sim.Damage.Integrity > 0.9f, "a few shamblers should barely scratch the car");
    }

    [Fact]
    public void BruteStopsEvenABoostedCarAndIsNeverThrown()
    {
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Brute, 300, 2.3f, 1, 0.1f)), Level03Springfield.FreshRun());
        sim.Rush = 1f;
        sim.Player.Velocity = sim.Player.Forward * 38f;
        var events = new List<SimEvent>();
        bool hit = false;
        float speedAfter = 99f;
        Run(sim, 8f, s =>
        {
            int before = events.Count;
            s.DrainEvents(events);
            for (int i = before; i < events.Count; i++)
                if (events[i].Type == SimEventType.BruteStopped && !hit) { hit = true; speedAfter = s.Player.Speed; }
            return hit ? new PlayerCommands { Choice = -1 } : Floor(0f, true);
        });
        var brute = sim.Zombies.All.Find(z => z.Type == ZombieType.Brute);
        _out.WriteLine($"speed after the hit {speedAfter:0.0}, brute {brute.State} hp {brute.Hp}");
        Assert.True(hit, "a boosted ram still stops against a brute");
        Assert.True(speedAfter < 5f, "the car is stopped dead");
        Assert.DoesNotContain(events, e => e.Type == SimEventType.ZombieKilled);
        Assert.NotEqual(ZombieState.Flung, brute.State);
        Assert.True(brute.Hp > 0f && brute.Hp < ZombieSystem.BruteHp);
    }

    [Fact]
    public void BruteAttacksAStoppedCarUntilItGetsAway()
    {
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Brute, 200, 2.3f, 1, 0.1f)), Level03Springfield.FreshRun());
        sim.Player.Velocity = sim.Player.Forward * 18f;
        var events = new List<SimEvent>();
        bool hit = false;
        // Ram it, then sit there.
        Run(sim, 12f, s =>
        {
            s.DrainEvents(events);
            hit |= events.Exists(e => e.Type == SimEventType.BruteStopped);
            return hit ? new PlayerCommands { Choice = -1 } : Floor();
        });
        int slams = events.FindAll(e => e.Type == SimEventType.BruteSlam).Count;
        float integrity = sim.Damage.Integrity;
        _out.WriteLine($"slams {slams} integrity {integrity:0.00}");
        Assert.True(slams >= 4, "a brute at a stopped car keeps pounding on it");

        // Back off fast and turn away: the pounding stops.
        events.Clear();
        Run(sim, 2.5f, s => { s.DrainEvents(events); return new PlayerCommands { Choice = -1, Drive = new DriveInput { Brake = 1f, Steer = 0.6f } }; });
        Run(sim, 4f, s => { s.DrainEvents(events); return Floor(-0.4f); });
        events.Clear();
        Run(sim, 3f, s => { s.DrainEvents(events); return Floor(); });
        Assert.DoesNotContain(events, e => e.Type == SimEventType.BruteSlam);
    }

    [Fact]
    public void ShamblersBeatOnAStoppedCarAndChaseItWhenItLeaves()
    {
        // Owner, 29 Nov 2026: "The zombies are not attacking the car. They are just moving silently."
        // A few of them 25 m up the road from a parked car (groups nearer the start than 30 m aren't spawned).
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Shambler, 31, 2.3f, 4, 2f)), Level03Springfield.FreshRun());
        var events = new List<SimEvent>();
        Run(sim, 28f, s => { s.DrainEvents(events); return new PlayerCommands { Choice = -1 }; });
        int blows = events.FindAll(e => e.Type == SimEventType.ZombieBlow).Count;
        int atCar = sim.Zombies.All.FindAll(z => z.State == ZombieState.Attacking).Count;
        _out.WriteLine($"blows {blows}, at the car {atCar}, integrity {sim.Damage.Integrity:0.00}");
        Assert.True(atCar >= 2, "the dead that reach a parked car stay at it");
        Assert.True(blows >= 6, "and beat on it");
        Assert.True(sim.Damage.Integrity < 1f);
        Assert.DoesNotContain(events, e => e.Type == SimEventType.ZombieKilled);   // walking into a parked car throws no one

        // Drive off: the blows stop, and they come after the car.
        events.Clear();
        Run(sim, 4f, s => { s.DrainEvents(events); return Floor(); });
        events.Clear();
        Run(sim, 2f, s => { s.DrainEvents(events); return Floor(); });
        Assert.DoesNotContain(events, e => e.Type == SimEventType.ZombieBlow);
        Assert.DoesNotContain(sim.Zombies.All, z => z.State == ZombieState.Attacking);
    }

    [Fact]
    public void ACrowdFromOneSideClosesRoundAParkedCar()
    {
        // Owner, 30 Nov 2026: "The zombies are not attacking the car sometimes." Twelve of them in a knot off the car's
        // left front: the first few at the car used to hold the rest off behind them, five standing about for good.
        var sim = new LevelSim(MiniLevel(null), Level03Springfield.FreshRun());
        sim.Player.PlaceOnTrack(sim.Track, 0, 100f, 0f);
        var rng = new Rng(3);
        Vector2 knot = sim.Player.ToWorld(new Vector2(-7f, 1.5f));
        for (int i = 0; i < 12; i++) sim.Zombies.Spawn(ZombieType.Shambler, knot + rng.InsideCircle(1.5f), 0);
        foreach (var z in sim.Zombies.All) z.State = ZombieState.Chase;
        Run(sim, 16f, s => new PlayerCommands { Choice = -1 });
        int inReach = 0, farSide = 0;
        foreach (var z in sim.Zombies.All)
        {
            if (z.State != ZombieState.Attacking) continue;
            float gap = Vector2.Distance(z.Pos2, sim.Player.Box.ClosestPoint(z.Pos2)) - z.Radius;
            if (gap < ZombieSystem.WalkerReach) inReach++;
            if (sim.Player.ToLocal(z.Pos2).X > sim.Player.Spec.HalfWidth) farSide++;
        }
        _out.WriteLine($"at the car and in reach {inReach} of 12, round on the far side {farSide}");
        Assert.Equal(12, inReach);
        Assert.True(farSide >= 3, "the ones that find the near side full go round");
    }

    [Fact]
    public void EachBlowLandsAsTheSwingComesRound()
    {
        // The view swings the fists down as Zombie.AttackPhase comes round to 1: the blow has to land then.
        var sim = new LevelSim(MiniLevel(null), Level03Springfield.FreshRun());
        sim.Player.PlaceOnTrack(sim.Track, 0, 100f, 0f);
        sim.Zombies.Spawn(ZombieType.Shambler, sim.Player.ToWorld(new Vector2(-4f, 0f)), 0);
        var z = sim.Zombies.All[0];
        z.State = ZombieState.Chase;
        var events = new List<SimEvent>();
        int blows = 0;
        float last = 0f;
        Run(sim, 12f, s =>
        {
            s.DrainEvents(events);
            bool blow = events.Exists(e => e.Type == SimEventType.ZombieBlow);
            events.Clear();
            if (blow)
            {
                blows++;
                Assert.True(last > 0.9f && z.AttackPhase < 0.15f, $"the blow landed at phase {last:0.00} (now {z.AttackPhase:0.00})");
            }
            last = z.AttackPhase;
            return new PlayerCommands { Choice = -1 };
        });
        Assert.True(blows >= 6);
    }

    [Fact]
    public void RammingACrowdCostsSpeedByHowManyAreHit()
    {
        // Owner, 30 Nov 2026: "the car impact with number of zombies should affect the car speed accordingly". Coasting at
        // 180 km/h through a line of shamblers in the lane: each costs its share of the car's momentum.
        float Loss(int n, out int killed)
        {
            var sim = new LevelSim(MiniLevel(null), Level03Springfield.FreshRun());
            sim.Player.PlaceOnTrack(sim.Track, 0, 200f, 0f);
            sim.Player.Velocity = sim.Player.Forward * 50f;
            for (int i = 0; i < n; i++)
            {
                Vector3 w = sim.Track.Main.WorldAt(262f + i * 3f, (i % 3 - 1) * 0.5f);
                sim.Zombies.Spawn(ZombieType.Shambler, new Vector2(w.X, w.Z), 0);
            }
            Run(sim, 2.2f, s => new PlayerCommands { Choice = -1 });
            killed = sim.Zombies.KillCount;
            return (50f - sim.Player.Speed) * 3.6f;
        }
        float drag = Loss(0, out _);
        float one = Loss(1, out int k1) - drag;
        float ten = Loss(10, out int k10) - drag;
        _out.WriteLine($"one hit costs {one:0.0} km/h, ten {ten:0.0} km/h (killed {k1} and {k10})");
        Assert.Equal(1, k1);
        Assert.Equal(10, k10);
        Assert.InRange(one, 4f, 9f);
        Assert.True(ten > 40f, "ten of them take a big bite out of the car's speed");
        Assert.True(ten > one * 7f, "by how many are hit");
    }

    [Fact]
    public void ACarCrawlingIntoACrowdIsHeldBackAndGrabbed()
    {
        // A car nosing into a crowd used to push them aside like skittles and lose nothing to them.
        LevelSim Crowd(bool crowd) => new LevelSim(MiniLevel(crowd ? k => k.Horde(ZombieType.Shambler, 140, 0f, 14, 3f) : null), Level03Springfield.FreshRun());
        // Rolling into them at a jog with the foot off: the bodies against the bumper stop it short.
        float Rolled(bool crowd)
        {
            var sim = Crowd(crowd);
            sim.Player.PlaceOnTrack(sim.Track, 0, 128f, 0f);
            sim.Player.Velocity = sim.Player.Forward * 6f;
            Run(sim, 8f, s => new PlayerCommands { Choice = -1 });
            return sim.Player.Loc.MainS - 128f;
        }
        float clear = Rolled(false), packed = Rolled(true);
        // Driving through at a jog: some grab hold.
        var through = Crowd(true);
        through.Player.PlaceOnTrack(through.Track, 0, 120f, 0f);
        var events = new List<SimEvent>();
        Run(through, 12f, s =>
        {
            s.DrainEvents(events);
            return new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = s.Player.Speed < 6f ? 0.5f : 0f } };
        });
        int grabbed = events.FindAll(e => e.Type == SimEventType.ZombieLatched).Count;
        _out.WriteLine($"rolled {clear:0.0} m on an empty road, {packed:0.0} m into the crowd; driving through, {grabbed} grabbed on");
        Assert.True(packed < clear - 3f, "the crowd holds the car back");
        Assert.True(grabbed >= 1, "and some of them grab hold of a car crawling through");
    }

    [Fact]
    public void ARunnerSprintingAtAParkedCarGoesForItInsteadOfBouncingOff()
    {
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Runner, 45, 0f, 1, 0.1f)), Level03Springfield.FreshRun());
        var events = new List<SimEvent>();
        Run(sim, 10f, s => { s.DrainEvents(events); return new PlayerCommands { Choice = -1 }; });
        var runner = sim.Zombies.All.Find(z => z.Type == ZombieType.Runner);
        _out.WriteLine($"runner {runner.State}, blows {events.FindAll(e => e.Type == SimEventType.ZombieBlow).Count}");
        Assert.DoesNotContain(events, e => e.Type == SimEventType.ZombieKilled);
        Assert.True(runner.State == ZombieState.Attacking || runner.State == ZombieState.Latched, "on the car or at it");
    }

    [Fact]
    public void RammingABruteAgainAndAgainDropsItWhereItStands()
    {
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Brute, 200, 2.3f, 1, 0.1f)), Level03Springfield.FreshRun());
        var events = new List<SimEvent>();
        var brute = (Zombie)null;
        float backUntil = 0f;
        bool flung = false;
        // Ram; on each stop back up for a second and a half, then ram again.
        Run(sim, 40f, s =>
        {
            int before = events.Count;
            s.DrainEvents(events);
            brute ??= s.Zombies.All.Find(z => z.Type == ZombieType.Brute);
            flung |= brute != null && brute.State == ZombieState.Flung;
            for (int i = before; i < events.Count; i++)
                if (events[i].Type == SimEventType.BruteStopped) backUntil = s.Time + 1.5f;
            if (events.Exists(e => e.Type == SimEventType.BruteSmashed)) return new PlayerCommands { Choice = -1 };
            if (s.Time < backUntil) return new PlayerCommands { Choice = -1, Drive = new DriveInput { Brake = 1f } };
            return Floor();
        });
        int rams = events.FindAll(e => e.Type == SimEventType.BruteStopped).Count;
        _out.WriteLine($"rams before it fell {rams + 1}, state {brute?.State}, collapsed {brute?.Collapsed}");
        Assert.Contains(events, e => e.Type == SimEventType.BruteSmashed);
        Assert.True(rams >= 2, "it takes more than one ram");
        Assert.False(flung, "a brute is never thrown");
        Assert.True(brute.Collapsed && (brute.State == ZombieState.Down || brute.Removed));
    }

    [Fact]
    public void ABumpTooSlowToThrowAShamblerStaggersIt()
    {
        var sim = new LevelSim(MiniLevel(k => k.Horde(ZombieType.Shambler, 120, 2.3f, 1, 0.1f)), Level03Springfield.FreshRun());
        sim.Player.PlaceOnTrack(sim.Track, 0, 112f, 2.3f);
        bool staggered = false;
        Run(sim, 4f, s =>
        {
            staggered |= s.Zombies.All.Exists(z => z.State == ZombieState.Staggered);
            return new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = s.Player.Speed < 3f ? 0.6f : 0f } };
        });
        Assert.True(staggered);
        Assert.Equal(0, sim.Zombies.KillCount);
    }

    [Fact]
    public void BarricadeBreaksOnlyWithMomentum()
    {
        Func<LevelDef> make = () => MiniLevel(k =>
        {
            var b = k.Prop("roadblock_junk", 260, 0f);
            b.Kind = ObstacleKind.Roadblock; b.Breakable = true; b.BreakMomentum = 62000f; b.Tag = "roadblock";
        });
        var slow = new LevelSim(make(), Level03Springfield.FreshRun());
        slow.Player.PlaceOnTrack(slow.Track, 0, 200f, 0f);
        Run(slow, 6f, s => new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = s.Player.Speed < 18f ? 1f : 0f } });
        Assert.DoesNotContain(slow.Obstacles, o => o.Tag == "roadblock" && o.Broken);
        Assert.True(slow.Player.Loc.MainS < 260f);

        var fast = new LevelSim(make(), Level03Springfield.FreshRun());
        fast.Player.PlaceOnTrack(fast.Track, 0, 100f, 0f);
        fast.Player.Velocity = fast.Player.Forward * 34f;
        fast.Rush = 1f;
        Run(fast, 6f, s => Floor(0f, true));
        Assert.Contains(fast.Obstacles, o => o.Tag == "roadblock" && o.Broken);
        Assert.True(fast.Player.Loc.MainS > 270f);
    }

    [Fact]
    public void PitManeuverSpinsARaider()
    {
        var def = MiniLevel(null);
        var sim = new LevelSim(def, Level03Springfield.FreshRun());
        var raider = sim.Gangs.Spawn(GangRole.Raider, 300f, 0f, false);
        raider.Body.Velocity = raider.Body.Forward * 22f;
        raider.State = GangState.Flank;
        raider.StateTimer = 10f;
        // Player behind and to the left, nosing into its rear-left corner.
        sim.Player.PlaceOnTrack(sim.Track, 0, 292f, -2.4f);
        sim.Player.Velocity = sim.Player.Forward * 27f;
        var events = new List<SimEvent>();
        Run(sim, 2f, s => { s.DrainEvents(events); return Floor(s.Time > 0.5f ? 0.35f : 0f); });
        foreach (var e in events) if (e.Type == SimEventType.Pit || e.Type == SimEventType.CarImpact) _out.WriteLine(e.ToString());
        Assert.Contains(events, e => e.Type == SimEventType.Pit);
        Assert.True(raider.Hp < raider.MaxHp);
    }

    [Fact]
    public void BloaterBurstsAndHurtsTires()
    {
        var def = MiniLevel(k => k.Horde(ZombieType.Bloater, 150, 2.3f, 1, 0.1f));
        var sim = new LevelSim(def, Level03Springfield.FreshRun());
        sim.Player.Velocity = sim.Player.Forward * 20f;
        var events = new List<SimEvent>();
        Run(sim, 7f, s => { s.DrainEvents(events); return Floor(); });
        Assert.Contains(events, e => e.Type == SimEventType.BloaterExploded);
        Assert.True(sim.Damage.Tires < 0.95f);
    }

    [Fact]
    public void RunnersLatchOnAndSwervingShakesThemOff()
    {
        var def = MiniLevel(null);
        var sim = new LevelSim(def, Level03Springfield.FreshRun());
        sim.Player.Velocity = sim.Player.Forward * 10f;
        Vector2 side = sim.Player.Pos2 + sim.Player.Right * 2.6f;
        sim.Zombies.Spawn(ZombieType.Runner, side, 0);
        sim.Zombies.All[0].State = ZombieState.Chase;
        sim.Zombies.All[0].Velocity = sim.Player.Velocity;
        var events = new List<SimEvent>();
        Run(sim, 1.5f, s => { s.DrainEvents(events); return Floor(); });
        Assert.Contains(events, e => e.Type == SimEventType.ZombieLatched);
        Run(sim, 4f, s => { s.DrainEvents(events); return new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 1f, Steer = MathX.Sin(s.Time * 5f), Handbrake = true } }; });
        Assert.Contains(events, e => e.Type == SimEventType.ZombieShaken);
    }

    [Fact]
    public void SalvageCheckRules()
    {
        var run = Level03Springfield.FreshRun();
        run.Upgrades.Add("turbo");
        var f = SalvageFind.Roll("x", VehicleCatalog.Coronet, new Rng(1), SalvageCondition.NeedsPart, PartKind.Battery);
        Assert.NotNull(f.CanTake(run)); // not checked yet
        f.Checked = true;
        Assert.Contains("battery", f.CanTake(run));
        run.Batteries = 1;
        Assert.Null(f.CanTake(run));
        float fuelBefore = run.Fuel;
        Assert.True(f.Take(run, true, "test"));
        Assert.Equal(VehicleCatalog.Coronet, run.VehicleId);
        Assert.Equal(0, run.Batteries);
        Assert.True(run.Fuel >= fuelBefore, "fuel is siphoned across");
        // The Kite and the Coronet share the Medium chassis: body upgrades carry over. Gear always does.
        Assert.Contains("turbo", run.Upgrades);
        Assert.Contains("oil_dropper", run.OwnedGear);

        // A Light chassis drops Medium body upgrades.
        var f2 = SalvageFind.Roll("y", VehicleCatalog.Stratos, new Rng(2), SalvageCondition.Ready, PartKind.Battery);
        f2.Checked = true;
        Assert.True(f2.Take(run, true, "test"));
        Assert.Empty(run.Upgrades);
        Assert.Contains("oil_dropper", run.OwnedGear);
        Assert.True(run.Stored.Count == 2);

        var dead = SalvageFind.Roll("z", VehicleCatalog.Bulwark, new Rng(3), SalvageCondition.Dead, PartKind.Battery);
        dead.Checked = true;
        Assert.NotNull(dead.CanTake(run));
        int scrap = run.Scrap;
        Assert.True(dead.Strip(run) > 0);
        Assert.True(run.Scrap > scrap);
    }

    [Fact]
    public void SalvageRollsAreAGamble()
    {
        var counts = new Dictionary<SalvageCondition, int>();
        var rng = new Rng(77);
        for (int i = 0; i < 2000; i++)
        {
            var f = SalvageFind.Roll("r", VehicleCatalog.Bulwark, rng, null, PartKind.Battery);
            counts.TryGetValue(f.Condition, out int c);
            counts[f.Condition] = c + 1;
        }
        foreach (var kv in counts) _out.WriteLine(kv.Key + " " + kv.Value);
        Assert.Equal(4, counts.Count);
        Assert.True(counts[SalvageCondition.Ready] < counts[SalvageCondition.Dead], "a rare Bulwark rarely runs");
    }

    [Fact]
    public void GarageRepairsAndUpgrades()
    {
        var run = Level03Springfield.FreshRun();
        run.Scrap = 500;
        run.Damage.Engine = 0.5f;
        int cost = DamageModel.RepairCost(run.Damage, CarPart.Engine);
        Assert.Equal(30, cost);
        Assert.True(Garage.Repair(run, CarPart.Engine));
        Assert.Equal(1f, run.Damage.Engine);
        Assert.Equal(470, run.Scrap);
        Assert.NotNull(Garage.CanBuy(run, UpgradeCatalog.Get("nitrous"))); // needs turbo first
        Assert.True(Garage.Buy(run, "turbo"));
        Assert.True(Garage.Buy(run, "nitrous"));
        Assert.True(Garage.Buy(run, "harpoon"));
        Assert.Contains("harpoon", run.OwnedGear);
        var mods = UpgradeCatalog.Compute(run.ActiveUpgrades());
        Assert.True(mods.AccelMul > 1.1f);
        Assert.True(mods.BoostMul > 1.3f);
    }

    [Fact]
    public void BondUnlocksJunesAbilities()
    {
        var def = MiniLevel(null);
        var run = Level03Springfield.FreshRun();
        run.Bond = 5f;
        var sim = new LevelSim(def, run);
        var events = new List<SimEvent>();
        sim.AddBond(30f, "test");
        sim.DrainEvents(events);
        Assert.Contains(events, e => e.Type == SimEventType.BondUp && e.Index == 0);
        Assert.Contains(events, e => e.Type == SimEventType.BondUp && e.Index == 1);
        Assert.DoesNotContain(events, e => e.Type == SimEventType.BondUp && e.Index == 2);
        Assert.True(June.CanSpotFuel(run.Bond));
        Assert.False(June.CanQuickFix(run.Bond));
    }

    [Fact]
    public void DialogueChoicesTimeOutToTheFirstOption()
    {
        var conv = new Conversation("t")
            .Ask(Speaker.June, "Question?", Conversation.Choice("A", 3f, "a"), Conversation.Choice("B", 1f, "b"))
            .Line(new DialogueLine { Id = "a", Who = Speaker.June, Text = "picked a", Next = "end" })
            .Line(new DialogueLine { Id = "b", Who = Speaker.June, Text = "picked b", Next = "end" })
            .Line(new DialogueLine { Id = "end", Who = Speaker.Cal, Text = "done" });
        float bond = 0f;
        var seen = new List<string>();
        var r = new DialogueRunner { GetBond = () => bond, AddBond = (a, _) => bond += a, Emit = e => { if (e.Type == SimEventType.Line) seen.Add(e.Text); } };
        r.Play(conv);
        for (int i = 0; i < 60 * 30 && r.Current != null; i++) r.Tick(1f / 60f);
        Assert.Equal(new[] { "Question?", "A", "picked a", "done" }, seen);   // Cal says the answer picked for him
        Assert.Equal(3f, bond);
    }

    [Fact]
    public void ActionChoicesAreNotSaid()
    {
        // The pedal on page 8 is an action, and "(Say nothing.)" says nothing: neither becomes a line of Cal's.
        Assert.True(Voicing.Said("I don't know any."));
        Assert.True(Voicing.Said("A person. Always a person."));
        Assert.False(Voicing.Said("BRAKE: look at June"));
        Assert.False(Voicing.Said("FLOOR IT"));
        Assert.False(Voicing.Said("(Say nothing.)"));
        Assert.Equal(new[] { "11:42.", "Right on it." }, Voicing.Sentences("11:42. Right on it."));
    }

    [Fact]
    public void EveryPageHasItsComicPages()
    {
        // Owner, 15 Dec 2026: "Complete the whole game, with all sub scenes and voices". A page before and a page after
        // every page of the road, and the post-credits page only for a high Bond.
        foreach (int n in LevelRegistry.Slice)
        {
            Assert.NotNull(Cutscenes.For("l" + n + "_intro", 0f));
            Assert.NotNull(Cutscenes.For("l" + n + "_outro", 0f));
        }
        Assert.Equal(Cutscenes.Get("l9_outro").Count - 1, Cutscenes.For("l9_outro", 10f).Count);
        Assert.Equal(Cutscenes.Get("l9_outro").Count, Cutscenes.For("l9_outro", 80f).Count);
        // June says nothing until page 2's panel: not on the comic pages before it, and not on page 1's road.
        foreach (var p in Cutscenes.Get("l1_intro").Concat(Cutscenes.Get("l1_outro")).Concat(Cutscenes.Get("l2_intro")))
            foreach (var panel in p.Panels) Assert.DoesNotContain(panel.Balloons, b => b.Who == Speaker.June);
        var page1 = LevelRegistry.Build(1);
        Assert.DoesNotContain(page1.Barks.All, l => l.Who == Speaker.June);
        foreach (var c in page1.Conversations.Values) Assert.DoesNotContain(c.Lines, l => l.Who == Speaker.June);
    }

    [Fact]
    public void CheckpointRestartKeepsTheDamageYouHadThere()
    {
        var def = Level03Springfield.Build();
        var run = Level03Springfield.FreshRun();
        var sim = new LevelSim(def, run, 1090f);
        Run(sim, 2f, s => Floor());
        Assert.Equal(0, sim.Progress.CheckpointIndex);
        float atCheckpoint = sim.CheckpointRun.Damage.Engine;
        sim.Run.Damage.Engine = 0.01f;
        sim.DamagePlayer(0.5f, HitZone.Front, true);
        Assert.Equal(LevelOutcome.Failed, sim.Outcome);
        var again = sim.RestartFromCheckpoint();
        Assert.Equal(LevelOutcome.Running, again.Outcome);
        Assert.InRange(again.Player.Loc.MainS, 1099f, 1101f);
        Assert.Equal(MathX.Max(0.3f, atCheckpoint), again.Run.Damage.Engine);
    }

    [Fact]
    public void SimulationIsDeterministic()
    {
        string Play()
        {
            var sim = new LevelSim(Level03Springfield.Build(), Level03Springfield.FreshRun());
            var bot = new AutoDriver();
            for (int i = 0; i < 60 * 60; i++) sim.Tick(LevelSim.FixedDt, bot.Drive(sim, LevelSim.FixedDt));
            return $"{sim.Player.Position.X:0.000},{sim.Player.Position.Z:0.000},{sim.Run.Fuel:0.000},{sim.Zombies.KillCount},{sim.Damage.Integrity:0.0000}";
        }
        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void LeisureDriveHasNoFailState()
    {
        var def = Level06Caprock.Build();
        var sim = new LevelSim(def, Level06Caprock.StandaloneRun());
        Assert.Equal(VehicleCatalog.Coronet, sim.Run.VehicleId);
        sim.DamagePlayer(5f, HitZone.Front, true);
        sim.Run.Fuel = 0f;
        Run(sim, 5f, s => Floor());
        Assert.Equal(LevelOutcome.Running, sim.Outcome);
        Assert.True(sim.Run.Fuel >= 12f);
        Assert.Equal(1f, sim.Damage.Engine);
    }

    [Fact]
    public void ForcedCoronetStoresTheOldCar()
    {
        var run = Level03Springfield.FreshRun();
        var sim = new LevelSim(Level06Caprock.Build(), run);
        Assert.Equal(VehicleCatalog.Coronet, run.VehicleId);
        Assert.Contains(run.Stored, v => v.VehicleId == VehicleCatalog.Stallion);
    }

    [Fact]
    public void AllPropModelsHaveFootprintsOrAreScenery()
    {
        foreach (var def in new[] { Level03Springfield.Build(), Level06Caprock.Build() })
            foreach (var p in def.Props)
                if (p.Collides) Assert.True(PropCatalog.TryGet(p.Model, out _), "no footprint for " + p.Model);
    }

    [Fact]
    public void TruckStopPickupCanBeSalvagedMidLevel()
    {
        var def = Level03Springfield.Build();
        var run = Level03Springfield.FreshRun();
        var sim = new LevelSim(def, run, 1500f);
        var spot = def.Salvage[0];
        // Park next to the Ridgeback in the truck stop lot.
        var w = def.Track.Main.WorldAt(spot.S - 9f, spot.D - 3f);
        sim.Player.Position = w;
        sim.Player.Loc = def.Track.Locate(new Vector2(w.X, w.Z), sim.Player.Loc);
        sim.Player.Velocity = Vector2.Zero;
        Run(sim, 0.2f, s => PlayerCommands.None);
        Assert.NotNull(sim.NearbyFind);
        var find = sim.PopHood(sim.NearbyFind);
        Assert.Equal(SalvageCondition.NeedsFuel, find.Condition);
        float fuel = sim.Run.Fuel;
        Assert.True(sim.TakeFind(find));
        Assert.Equal(VehicleCatalog.Ridgeback, sim.Player.Spec.Id);
        Assert.Equal(VehicleCatalog.Ridgeback, sim.Run.VehicleId);
        Assert.True(sim.Run.Fuel >= fuel, "the old tank is siphoned across");
        Assert.Contains(sim.Obstacles, o => o.Tag == "parked" && o.Model == VehicleCatalog.Stallion);
        // And it drives (turning back toward the road, away from the pumps).
        var start = sim.Player.Pos2;
        Run(sim, 3f, s => Floor(-0.6f));
        _out.WriteLine($"moved {Vector2.Distance(start, sim.Player.Pos2):0.0} m, speed {sim.Player.Speed:0.0}");
        Assert.True(Vector2.Distance(start, sim.Player.Pos2) > 8f);
    }

    [Fact]
    public void EveryRunStartsInTheStallion()
    {
        var run = Level03Springfield.FreshRun();
        Assert.Equal(VehicleCatalog.Stallion, run.VehicleId);
        var stallion = VehicleCatalog.Get(VehicleCatalog.Stallion);
        var kite = VehicleCatalog.Get(VehicleCatalog.Kite);
        var stratos = VehicleCatalog.Get(VehicleCatalog.Stratos);
        var bulwark = VehicleCatalog.Get(VehicleCatalog.Bulwark);
        Assert.Equal("#8C1C13", stallion.PaintHex);
        Assert.Equal(VehicleClass.Muscle, stallion.Class);
        // Armoured by hand: well clear of the race car, nowhere near the armoured truck.
        Assert.InRange(stallion.ArmorRating, stratos.ArmorRating + 0.2f, bulwark.ArmorRating - 0.2f);
        // A muscle car: faster, heavier and harder-ramming than the compact, and thirstier.
        Assert.True(stallion.TopSpeed > kite.TopSpeed);
        Assert.True(stallion.Mass > kite.Mass);
        Assert.True(stallion.RamPower > kite.RamPower);
        Assert.True(stallion.FuelPerKm > kite.FuelPerKm);

        var t = StraightTrack();
        var car = Car(t, VehicleCatalog.Stallion);
        float time = 0f, t100 = -1f;
        while (time < 20f)
        {
            car.Step(LevelSim.FixedDt, new DriveInput { Throttle = 1f }, t);
            time += LevelSim.FixedDt;
            if (t100 < 0f && car.SpeedKmh >= 100f) t100 = time;
        }
        _out.WriteLine($"Stallion 0-100 km/h {t100:0.00}s, after 20s {car.SpeedKmh:0} km/h");
        Assert.InRange(t100, 3f, 7f);
        Assert.InRange(car.SpeedKmh, 180f, 220f);

        // Its welded armour soaks more of a side-swipe than the race car's bare panels do.
        var ds = new CarDamage();
        var dr = new CarDamage();
        DamageModel.Apply(ds, 0.2f, HitZone.Left, stallion.ArmorRating, VehicleMods.Default);
        DamageModel.Apply(dr, 0.2f, HitZone.Left, stratos.ArmorRating, VehicleMods.Default);
        Assert.True(ds.Tires > dr.Tires && ds.FuelTank > dr.FuelTank);
    }

    [Fact]
    public void GroundPlanGivesEveryFieldAPhotoAndEveryPhotoItsTiles()
    {
        // The shaders' table holds 16 layers; each layer's tiles are baked (tools/textures/ground_tiles.py), or the game
        // would leave the whole ground painted.
        Assert.InRange(GroundPlan.Layers.Length, 1, 16);
        string dir = Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/OneLastDrive/Resources/Ground");
        foreach (var t in GroundPlan.Layers)
        {
            Assert.True(t.Size > 0.2f && t.Size < 5f && t.Pull >= 0f && t.Pull <= 1f, t.Name);
            foreach (var suffix in new[] { "_color.jpg", "_normal.jpg" })
                Assert.True(File.Exists(Path.Combine(dir, t.Name + suffix)), t.Name + suffix + " isn't baked");
        }
        // Every crop a level grows has the ground under it, and the verges, lawns, lots, gravel and road theirs.
        foreach (LandStyle style in Enum.GetValues(typeof(LandStyle)))
        {
            foreach (var city in new[] { 0f, 1500f })
                foreach (var entry in Landscape.CropTable(new LandDef { Style = style, CityFrom = 30f, CityTo = city }))
                    Assert.True(GroundPlan.ForCrop(entry.crop, style) >= 0, style + " " + entry.crop);
            Assert.True(GroundPlan.Verge(style) >= 0, style.ToString());
        }
        foreach (int layer in new[] { GroundPlan.Lawn, GroundPlan.TownLot, GroundPlan.Gravel, GroundPlan.Asphalt, GroundPlan.Shoulder })
            Assert.True(layer >= 0);
        // Oklahoma's plowed ground is red; Illinois's verge is mown grass, Oklahoma's shortgrass.
        Assert.Equal("ground_red_plowed", GroundPlan.Layers[GroundPlan.ForCrop(Crop.Plowed, LandStyle.RedPlains)].Name);
        Assert.NotEqual(GroundPlan.Verge(LandStyle.Cornbelt), GroundPlan.Verge(LandStyle.RedPlains));
    }

    [Fact]
    public void EachStateGrowsItsOwnVergeGrass()
    {
        // Illinois's brome, foxtail and weeds; Oklahoma's bluestem, grama, yucca and buffalo grass (29 Nov 2026).
        // At the fence line, Illinois's fieldstones and Oklahoma's cedars, just past the drivable corridor.
        foreach (var (def, tall, low, fence) in new[] { (Level03Springfield.Build(), "verge_grass", "grass_tuft", "rock_granite"),
                                                       (Level06Caprock.Build(), "prairie_grass", "grass_tuft_prairie", "tree_cedar") })
        {
            var pieces = Verges.Plan(def, new Landscape(def));
            Assert.Contains(pieces, p => p.Model == tall);
            Assert.Contains(pieces, p => p.Model == low);
            Assert.Contains(pieces, p => p.Model == fence);
            Assert.All(pieces, p => Assert.True(p.Model == tall || p.Model == low || p.Model == fence, p.Model));
            foreach (var p in pieces.FindAll(q => q.Model == fence))
            {
                var loc = def.Track.Locate(new Vector2(p.X, p.Z), default);
                Assert.True(!loc.Valid || loc.Path != 0 || MathF.Abs(loc.D) > def.Track.Main.BoundsHalfWidth, $"{fence} in the corridor");
            }
        }
    }

    [Fact]
    public void OklahomaGrowsCedarsAndIllinoisPilesFieldstones()
    {
        var l3 = new SceneryPlan(new Landscape(Level03Springfield.Build())).Pieces;
        var l8 = new SceneryPlan(new Landscape(Level06Caprock.Build())).Pieces;
        int Count(List<ScenePiece> ps, string m) => ps.FindAll(p => p.Model == m).Count;
        _out.WriteLine($"L3: {Count(l3, "rock_granite")} fieldstones; L8: {Count(l8, "tree_cedar")} cedars");
        Assert.True(Count(l8, "tree_cedar") > 20);
        Assert.True(Count(l3, "rock_granite") > 10);
        Assert.Equal(0, Count(l3, "tree_cedar"));
        Assert.Equal(0, Count(l8, "rock_granite"));
    }
}
