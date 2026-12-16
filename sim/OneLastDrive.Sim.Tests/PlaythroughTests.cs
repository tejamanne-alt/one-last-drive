using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneLastDrive.Core;
using OneLastDrive.Core.Levels;
using Xunit;
using Xunit.Abstractions;

/// <summary>
/// Headless playthroughs: the robot driver plays each level start to finish. If a level can't be
/// finished, or the fail states trigger for a competent driver, these fail. Set OLD_TRACE_DIR to
/// dump a CSV trace (player, gangs, boss, zombies) for the top-down plot in tools/sim/plot_trace.py.
/// </summary>
public class PlaythroughTests
{
    private readonly ITestOutputHelper _out;
    public PlaythroughTests(ITestOutputHelper o) { _out = o; }

    private sealed class Result
    {
        public LevelSim Sim;
        public float Seconds;
        public List<SimEvent> Events = new List<SimEvent>();
        public int Count(SimEventType t) { int n = 0; foreach (var e in Events) if (e.Type == t) n++; return n; }
    }

    private Result Play(LevelDef def, RunState run, AutoDriver bot, float maxSeconds, string trace = null, Action<LevelSim> each = null)
    {
        var sim = new LevelSim(def, run);
        var res = new Result { Sim = sim };
        StringBuilder csv = null;
        string dir = Environment.GetEnvironmentVariable("OLD_TRACE_DIR");
        if (trace != null && !string.IsNullOrEmpty(dir)) { csv = new StringBuilder(); csv.AppendLine("t,kind,id,x,z,extra"); }
        int steps = (int)(maxSeconds / LevelSim.FixedDt);
        int restarts = 0;
        for (int i = 0; i < steps; i++)
        {
            sim.Tick(LevelSim.FixedDt, bot.Drive(sim, LevelSim.FixedDt));
            sim.DrainEvents(res.Events);
            each?.Invoke(sim);
            res.Seconds += LevelSim.FixedDt;
            if (csv != null && i % 15 == 0)
            {
                var p = sim.Player;
                csv.AppendLine($"{sim.Time:0.00},player,0,{p.Position.X:0.0},{p.Position.Z:0.0},{p.SpeedKmh:0}");
                foreach (var u in sim.Gangs.Units) if (!u.Removed) csv.AppendLine($"{sim.Time:0.00},{(u.Role == GangRole.Bike ? "bike" : "raider")},{u.Id},{u.Body.Position.X:0.0},{u.Body.Position.Z:0.0},{(u.Destroyed ? 1 : 0)}");
                if (sim.Boss != null && !sim.Boss.Removed) csv.AppendLine($"{sim.Time:0.00},boss,0,{sim.Boss.Body.Position.X:0.0},{sim.Boss.Body.Position.Z:0.0},{(sim.Boss.Defeated ? 1 : 0)}");
                if (i % 60 == 0) foreach (var z in sim.Zombies.All) if (!z.Removed) csv.AppendLine($"{sim.Time:0.00},zombie,{z.Id},{z.Position.X:0.0},{z.Position.Z:0.0},{(int)z.Type}");
            }
            if (sim.Outcome == LevelOutcome.Failed)
            {
                var parts = new List<string>();
                foreach (var kv in sim.DamageBySource) parts.Add($"{kv.Key} {kv.Value:0.00}");
                _out.WriteLine($"  FAILED at {sim.Player.Loc.MainS:0} m: {sim.FailReason} [{string.Join(", ", parts)}]");
                if (++restarts > 5) break;
                sim = sim.RestartFromCheckpoint();
                res.Sim = sim;
            }
            if (sim.Outcome == LevelOutcome.Complete) break;
        }
        if (csv != null)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, trace + ".csv"), csv.ToString());
            var props = new StringBuilder("kind,x,z,model\n");
            foreach (var o in sim.Obstacles) props.AppendLine($"obstacle,{o.Center.X:0.0},{o.Center.Y:0.0},{o.Model}");
            foreach (var path in sim.Track.Paths)
                for (int k = 0; k < path.Points.Count; k += 3) props.AppendLine($"road_{path.Id},{path.Points[k].X:0.0},{path.Points[k].Z:0.0},{path.HalfWidth}");
            File.WriteAllText(Path.Combine(dir, trace + "_world.csv"), props.ToString());
        }
        return res;
    }

    private void Report(string name, Result r)
    {
        var s = r.Sim;
        _out.WriteLine($"{name}: {s.Outcome} in {r.Seconds / 60f:0.0} min, reached {s.Player.Loc.MainS:0}/{s.Def.EndMainS:0} m");
        _out.WriteLine($"  car {s.Run.VehicleId} integrity {s.Damage.Integrity:0.00} (eng {s.Damage.Engine:0.00} tires {s.Damage.Tires:0.00} armor {s.Damage.Armor:0.00} tank {s.Damage.FuelTank:0.00} lights {s.Damage.Lights:0.00})");
        _out.WriteLine($"  fuel {s.Run.Fuel:0.0} scrap {s.Run.Scrap} bond {s.Run.Bond:0.0} zombies {s.Run.ZombiesHit} gangs wrecked {s.Run.GangsWrecked} photos {s.Run.Photos.Count}");
        var dmg = new List<string>();
        foreach (var kv in s.DamageBySource) dmg.Add($"{kv.Key} {kv.Value:0.00}");
        dmg.Sort();
        _out.WriteLine("  damage: " + string.Join(", ", dmg));
        _out.WriteLine($"  events: kills {r.Count(SimEventType.ZombieKilled)}, rams {r.Count(SimEventType.CarImpact)}, PITs {r.Count(SimEventType.Pit)}, latched {r.Count(SimEventType.ZombieLatched)}, bloaters {r.Count(SimEventType.BloaterExploded)}, boss hits {r.Count(SimEventType.BossWeakPointHit)}, pickups {r.Count(SimEventType.PickupCollected)}, lines {r.Count(SimEventType.Line)}, fails {r.Count(SimEventType.LevelFailed)}");
    }

    [Fact]
    public void Level3IsCompletableOnTheMainRoad()
    {
        var bot = new AutoDriver();
        var r = Play(Level03Springfield.Build(), Level03Springfield.FreshRun(), bot, 900f, "l3_main");
        Report("L3 main road", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.True(r.Sim.Progress.BossDefeated);
        Assert.True(r.Count(SimEventType.ZombieKilled) > 40);
        Assert.True(r.Sim.Run.GangsWrecked >= 2);
    }

    [Fact]
    public void Level3TruckStopDetourPaysOff()
    {
        var bot = new AutoDriver();
        bot.Detours.Add("truck_stop");
        var r = Play(Level03Springfield.Build(), Level03Springfield.FreshRun(), bot, 900f, "l3_detour");
        Report("L3 with detour", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.True(r.Sim.Run.Detours >= 1);
        Assert.True(r.Sim.Run.Batteries >= 1, "the battery is in the truck stop");
    }

    [Fact]
    public void Page6LightsOffCompletesWithTheStarsAndTheOverlook()
    {
        // docs/NINE_LEVELS.md page 6: driving dark on the plain, June names the constellations one by one; the overlook
        // on the caprock's edge (the gear lesson, Cal's hour of sleep); lights on for the switchbacks down; the page ends
        // in its panel, driven dark.
        var bot = new AutoDriver();
        var run = Level06Caprock.StandaloneRun();
        float bond0 = run.Bond;
        var r = Play(Level06Caprock.Build(), run, bot, 900f, "p6");
        Report("P6 lights off", r);
        int off = r.Events.FindAll(e => e.Type == SimEventType.LightsSwitched && e.Index == 1).Count;
        _out.WriteLine($"  lights off {off} times, stars named {r.Sim.Progress.StarsNamed}, ticks: arrived {r.Sim.Grade.Arrived}, ink {r.Sim.Grade.Ink}, kept {r.Sim.Grade.Kept}");
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.True(off >= 2, "the lights went off on the plain and into the frame");
        Assert.True(r.Sim.Progress.StarsNamed >= 4, "stars named " + r.Sim.Progress.StarsNamed);
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Cassiopeia"));
        Assert.Contains(r.Events, e => e.Type == SimEventType.OverlookStop);
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("It crunched"));
        Assert.True(r.Sim.Run.Photos.Count >= 3, "photos " + r.Sim.Run.Photos.Count);
        Assert.True(r.Sim.Run.Bond > bond0 + 8f, "bond " + r.Sim.Run.Bond);
        Assert.True(r.Sim.LightsOff, "driven dark into the frame");
    }

    [Fact]
    public void Page7HuntedEndsInTheStratosAtFirstLight()
    {
        // docs/NINE_LEVELS.md page 7: through Old Town's lanes in the dark, shadow to shadow under the searchlights; the
        // forced stop in the locked garage (Cal sleeps, Kessler's last call, the tape made 15); out in the Stratos, and
        // the chase into first light and the panel.
        var r = Play(Level07OldTown.Build(), LevelRegistry.StartRun(7), new AutoDriver(), 900f, "p7");
        Report("P7 hunted", r);
        int spotted = r.Count(SimEventType.Spotted);
        _out.WriteLine($"  spotted {spotted} times; ticks: arrived {r.Sim.Grade.Arrived}, ink {r.Sim.Grade.Ink}, kept {r.Sim.Grade.Kept}");
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Contains(r.Events, e => e.Type == SimEventType.OverlookStop);
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Park's boat"));
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("makes it 15"));
        Assert.Contains(r.Events, e => e.Type == SimEventType.CarSwapped);
        Assert.Equal(VehicleCatalog.Stratos, r.Sim.Run.VehicleId);
        Assert.True(spotted <= 3, "a careful driver is seen a few times at most: " + spotted);
    }

    [Fact]
    public void Page8TheWatchIsReadAtEveryCheckpointAndTheChoiceIsThePedal()
    {
        // docs/NINE_LEVELS.md page 8: down the grade with Bishop's Prelate behind, through the canyon against the watch
        // (June reads it at every checkpoint), the Choice at noon answered with the pedal (the robot keeps it floored:
        // already answered), the Prelate's ram into the barrier, and the Stratos limping on into the panel.
        var r = Play(Level08BlackCanyon.Build(), LevelRegistry.StartRun(8), new AutoDriver(), 900f, "p8");
        Report("P8 the watch", r);
        var readings = r.Events.FindAll(e => e.Type == SimEventType.Line && e.Text != null && (e.Text.Contains("ahead of it") || e.Text.Contains("Right on it") || e.Text.Contains("behind.")));
        foreach (var e in readings) _out.WriteLine("  June: " + e.Text);
        int ci = r.Events.FindIndex(e => e.Type == SimEventType.ChoiceMade);
        _out.WriteLine($"  the Choice: {(ci >= 0 ? r.Events[ci].Text : "none")}; engine {r.Sim.Run.Damage.Engine:0.00}");
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Equal(VehicleCatalog.Stratos, r.Sim.Run.VehicleId);
        Assert.True(readings.Count >= 4, "watch readings " + readings.Count);
        Assert.Contains(r.Events, e => e.Type == SimEventType.BossEntrance);
        Assert.True(ci >= 0, "the Choice was made");
        Assert.Equal(1, r.Events[ci].Index);   // floored it
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("already answered"));
        Assert.Contains(r.Events, e => e.Type == SimEventType.CarImpact && e.Text == "KRUNCH" && e.Index == -1);
        Assert.True(r.Sim.Boss == null || r.Sim.Boss.Removed, "Bishop gone ahead");
        Assert.True(r.Sim.Run.Damage.Engine <= 0.36f, "the Stratos steaming");
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Will we make it?"));
    }

    [Fact]
    public void Page8BrakingAtTheChoiceLooksAtJune()
    {
        // The brake answers the Choice the other way: Cal looks at June, and she tells him to floor it.
        var sim = new LevelSim(Level08BlackCanyon.Build(), LevelRegistry.StartRun(8));
        var bot = new AutoDriver();
        var events = new List<SimEvent>();
        float braking = 0f;
        for (int i = 0; i < 60 * 600 && sim.Outcome == LevelOutcome.Running; i++)
        {
            var cmd = bot.Drive(sim, LevelSim.FixedDt);
            bool asked = sim.Dialogue.AwaitingChoice && sim.Dialogue.Current?.Id == "l8_choice";
            if (asked || braking > 0f && braking < 1f) { cmd.Drive = new DriveInput { Brake = 1f, Steer = cmd.Drive.Steer }; braking += LevelSim.FixedDt; }
            sim.Tick(LevelSim.FixedDt, cmd);
            sim.DrainEvents(events);
            if (sim.Outcome == LevelOutcome.Failed) sim = sim.RestartFromCheckpoint();
        }
        int ci = events.FindIndex(e => e.Type == SimEventType.ChoiceMade);
        _out.WriteLine($"P8 braked: {sim.Outcome}, the Choice: {(ci >= 0 ? events[ci].Text : "none")}");
        Assert.True(ci >= 0, "the Choice was made");
        Assert.Equal(0, events[ci].Index);
        Assert.Contains(events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Cal looks at June"));
        Assert.Contains(events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Floor it"));
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
    }

    [Fact]
    public void Page8ASlowRunIsBehindTheWatchButNeverFails()
    {
        // Driven no faster than 20 m/s (72 km/h), the car falls behind the watch, and June says they're losing it; but
        // a slow run never fails on time (docs/NINE_LEVELS.md: "The game clock is the story's, not a countdown the
        // player can lose to").
        var sim = new LevelSim(Level08BlackCanyon.Build(), LevelRegistry.StartRun(8));
        var bot = new AutoDriver();
        var events = new List<SimEvent>();
        for (int i = 0; i < 60 * 600 && sim.Outcome == LevelOutcome.Running; i++)
        {
            var cmd = bot.Drive(sim, LevelSim.FixedDt);
            if (sim.Player.Speed > 20f) { cmd.Drive.Throttle = 0f; cmd.Drive.Brake = 0.4f; }
            cmd.Drive.Boost = false;
            sim.Tick(LevelSim.FixedDt, cmd);
            sim.DrainEvents(events);
        }
        _out.WriteLine($"P8 slow: {sim.Outcome} at {sim.Player.Loc.MainS:0} m in {sim.Time / 60f:0.0} min");
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
        Assert.Contains(events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("losing it"));
    }

    [Fact]
    public void Page9HandOffJuneDrivesOntoThePier()
    {
        // docs/NINE_LEVELS.md page 9: the last chase across Los Angeles with Bishop behind, his last ram, the Prelate
        // rolling on the last drift, the quiet boulevard, and June at the wheel down the ramp and onto the pier: gently,
        // never in a hurry, however hard the pedal is pressed.
        var sim = new LevelSim(Level09SantaMonica.Build(), LevelRegistry.StartRun(9));
        var bot = new AutoDriver();
        var events = new List<SimEvent>();
        float handOff = 0f, fastest = 0f;
        bool boosted = false;
        for (int i = 0; i < 60 * 900 && sim.Outcome != LevelOutcome.Complete; i++)
        {
            var cmd = bot.Drive(sim, LevelSim.FixedDt);
            if (sim.HandingOff) { cmd.Drive.Throttle = 1f; cmd.Drive.Boost = true; }   // floored: she still won't hurry
            sim.Tick(LevelSim.FixedDt, cmd);
            sim.DrainEvents(events);
            if (sim.HandingOff)
            {
                handOff += LevelSim.FixedDt;
                if (handOff > 6f) fastest = MathX.Max(fastest, sim.Player.Speed);   // once she's eased it down
                boosted |= sim.Player.Boosting;
            }
            if (sim.Outcome == LevelOutcome.Failed) sim = sim.RestartFromCheckpoint();
        }
        _out.WriteLine($"P9 hand-off: {sim.Outcome} at {sim.Player.Loc.MainS:0} m in {sim.Time / 60f:0.0} min; June drove {handOff:0} s, fastest {fastest:0.0} m/s");
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
        Assert.Equal(VehicleCatalog.Thoroughbred, sim.Run.VehicleId);
        Assert.Contains(events, e => e.Type == SimEventType.BossEntrance);
        Assert.Contains(events, e => e.Type == SimEventType.CarImpact && e.Text == "KRUNCH" && e.Index == -1);   // his last ram
        Assert.Contains(events, e => e.Type == SimEventType.BossDefeated && e.Text == "KRA-KOOM!");               // rolled on the drift
        Assert.Contains(events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Take the wheel"));
        Assert.True(handOff > 45f, "June drove " + handOff);
        Assert.True(fastest < 14f, "fastest in her hands " + fastest);
        Assert.False(boosted);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(9)]
    public void EveryShotSeesTheCar(int n)
    {
        // Every authored shot on the page, driven by the robot, step by step, as DriveSession poses it (Core's
        // ShotCamera): the car is all inside a 16:9 frame, clear of its edges, and the line from the
        // camera to it clears the land and the props on it. Other cars may cross it for a moment, not for long. The
        // Unity check of every shot (12 Dec 2026) found the car off the frame on pages 1 and 2, behind the toll's buses
        // on page 3, under a rise on page 6 and behind the convoy on page 9 (the owner, 12 Dec 2026: "fix all the cars
        // and all the levels"; LEARNINGS.md C6, C9).
        var def = LevelRegistry.Build(n);
        var land = new Landscape(def);
        var failed = new List<string>();
        ShotDef shot = null;
        System.Numerics.Vector3 spot = default;
        float from = 0f, last = -1f, smallest = 9f, startY = 0f;
        int frames = 0, outside = 0, scenery = 0, cars = 0, seen = 0;
        string first = "";
        var r = Play(def, LevelRegistry.StartRun(n), new AutoDriver(), 900f, each: sim =>
        {
            var body = sim.Player;
            float ms = body.Loc.Path == 0 ? body.Loc.MainS : last;
            if (shot == null && last >= 0f && !sim.InPanelRun)
                foreach (var sh in def.Shots)
                    if (last < sh.MainS && ms >= sh.MainS)
                    {
                        shot = sh; from = sim.Time; seen++;
                        spot = ShotCamera.Spot(sim, sh, ms, body.ForwardSpeed, land.Height);
                        frames = outside = scenery = cars = 0; smallest = 9f; startY = body.Position.Y; first = "";
                        break;
                    }
            last = ms;
            if (shot == null) return;
            float k = (sim.Time - from) / MathX.Max(0.5f, shot.Seconds);
            if (k >= 1f || sim.InPanelRun || ShotCamera.Over(shot, spot, body.Position))
            {
                string name = $"{shot.Kind} at {shot.MainS:0} m";
                string fixedCam = ShotCamera.Cuts(shot.Kind) && shot.Kind != ShotKind.LookBack ? $", camera {spot.Y - startY:0.0} m over the car at the start" : "";
                _out.WriteLine($"page {n} {name}: {frames} frames, outside {outside}, behind scenery {scenery}, behind cars {cars}, car at least {smallest:0.00} of the frame's height{fixedCam}{first}");
                if (outside > 0) failed.Add($"{name}: the car left the frame in {outside} of {frames} frames");
                if (scenery > 0) failed.Add($"{name}: the car was behind the land or a prop in {scenery} of {frames} frames");
                if (cars > frames / 10) failed.Add($"{name}: the car was behind other cars in {cars} of {frames} frames");
                shot = null;
                return;
            }
            ShotCamera.Pose(shot, spot, k, body.Position, body.Yaw, out var eye, out var look, out float fov);
            var target = body.Position + System.Numerics.Vector3.UnitY * 0.7f;
            var fwd = System.Numerics.Vector3.Normalize(look - eye);
            var right = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, fwd));
            var up = System.Numerics.Vector3.Cross(fwd, right);
            var c = target - eye;
            float z = System.Numerics.Vector3.Dot(c, fwd), dist = c.Length();
            // Inside the frame with the car's reach (2.6 m from its middle) clear of the outer twentieth of it.
            float reach = MathX.Atan2(2.6f, dist) * MathX.Rad2Deg;
            float halfV = fov * 0.5f, halfH = (float)Math.Atan(Math.Tan(halfV * MathX.Deg2Rad) * 16.0 / 9.0) * MathX.Rad2Deg;
            float ax = MathX.Atan2(System.Numerics.Vector3.Dot(c, right), z) * MathX.Rad2Deg;
            float ay = MathX.Atan2(System.Numerics.Vector3.Dot(c, up), z) * MathX.Rad2Deg;
            frames++;
            if (z <= 0f || MathX.Abs(ax) + reach > 0.95f * halfH || MathX.Abs(ay) + reach > 0.95f * halfV)
            {
                if (outside++ == 0) first += $"; first outside at {k:0.00}: {ax:0.0}, {ay:0.0} degrees off the middle, {dist:0} m off, lens {fov:0.0}";
            }
            smallest = MathX.Min(smallest, body.Spec.Length / (2f * MathX.Max(0.1f, z) * (float)Math.Tan(halfV * MathX.Deg2Rad)));
            // The line from the camera to the car, up to ShotCamera.Near short of it, over the land and props and past the
            // other cars.
            bool byLand = ShotCamera.Needed(target, eye, land.Height, sim.NearbyObstacles(body.Loc.MainS, 200f), 0f) > eye.Y, byCar = false;
            int steps = (int)MathX.Max(8f, dist * 2f);
            for (int i = 0; i < steps; i++)
            {
                float u = i / (float)steps;
                if ((1f - u) * dist < ShotCamera.Near) break;
                var q = eye + (target - eye) * u;
                var xz = new System.Numerics.Vector2(q.X, q.Z);
                foreach (var g in sim.Gangs.Units)
                    if (!g.Removed && Blocks(g.Body, xz, q.Y)) byCar = true;
                if (sim.Boss != null && !sim.Boss.Removed && Blocks(sim.Boss.Body, xz, q.Y)) byCar = true;
            }
            if (byLand && scenery++ == 0) first += $"; first behind scenery at {k:0.00}, car at {body.Loc.MainS:0} m, {body.Loc.D:0.0} off the middle, {dist:0} m off";
            if (!byLand && byCar && cars++ == 0) first += $"; first behind a car at {k:0.00}";
        });
        _out.WriteLine($"page {n}: {r.Sim.Outcome}, {seen} of {def.Shots.Count} shots seen");
        Assert.Equal(def.Shots.Count, seen);
        Assert.Empty(failed);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    public void LongLensHoldsAFastCar(int n)
    {
        // Each long lens placed for a car boosting flat out (70 m/s, twice the robot) up the middle of the road: the car
        // stays whole in the frame and in sight over the land and props until the shot is over, early once the car is
        // nearer than the lens holds it (ShotCamera.Over). Boosting through page 3's toll as the prompt asks, the car
        // would have reached the lens behind the barricade inside the shot's seconds (16 Dec 2026).
        const float speed = 70f;
        var def = LevelRegistry.Build(n);
        var land = new Landscape(def);
        var sim = new LevelSim(def, LevelRegistry.StartRun(n));
        var main = sim.Track.Main;
        int shots = 0;
        foreach (var sh in def.Shots)
        {
            if (sh.Kind != ShotKind.LongLens) continue;
            shots++;
            var spot = ShotCamera.Spot(sim, sh, sh.MainS, speed, land.Height);
            float t = 0f;
            for (; t < sh.Seconds; t += 1f / 60f)
            {
                float s = sh.MainS + speed * t;
                var car = main.WorldAt(s, 0f, 0f);
                if (ShotCamera.Over(sh, spot, car)) break;
                ShotCamera.Pose(sh, spot, t / sh.Seconds, car, 0f, out var eye, out var look, out float fov);
                var target = car + System.Numerics.Vector3.UnitY * 0.7f;
                float dist = System.Numerics.Vector3.Distance(eye, target);
                Assert.True(MathX.Atan2(2.6f, dist) * MathX.Rad2Deg < 0.95f * fov * 0.5f, $"page {n} {sh.Kind} at {sh.MainS:0}: the car overfills the frame at {s:0} m, {dist:0} m off, lens {fov:0.0}");
                Assert.True(ShotCamera.Needed(target, eye, land.Height, sim.NearbyObstacles(s, 200f), 0f) <= eye.Y, $"page {n} {sh.Kind} at {sh.MainS:0}: the car is hidden at {s:0} m");
            }
            _out.WriteLine($"page {n} {sh.Kind} at {sh.MainS:0} m at {speed} m/s: over after {t:0.00} of {sh.Seconds} s, camera {spot.Y - main.WorldAt(sh.MainS, 0f, 0f).Y:0.0} m over the car at the start");
        }
        Assert.True(shots > 0);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    public void LongLensSeesTheDeadWhole(int n)
    {
        // A long lens on the road ahead sees the dead between it and the car, and its frame is only a few degrees tall: a
        // walker near the lens stands across the frame's foot as a big head and shoulders, cut off at the chest (Unity
        // lens133, page 3's horde 36 to 52 m from the lens, 16 Dec 2026). Every horde on the road, anywhere it can spawn
        // (half its radius across, 1.6 times along), is either whole in the frame or wholly under it, for the robot's
        // speed and a car boosting flat out, until the shot is over. (Phone frames are 2.17 times as wide as tall.)
        var def = LevelRegistry.Build(n);
        var land = new Landscape(def);
        var sim = new LevelSim(def, LevelRegistry.StartRun(n));
        var main = sim.Track.Main;
        var up = System.Numerics.Vector3.UnitY;
        foreach (var sh in def.Shots)
        {
            if (sh.Kind != ShotKind.LongLens) continue;
            foreach (float speed in new[] { 33f, 70f })
            {
                var spot = ShotCamera.Spot(sim, sh, sh.MainS, speed, land.Height);
                for (float t = 0f; t < sh.Seconds; t += 1f / 30f)
                {
                    var car = main.WorldAt(sh.MainS + speed * t, 0f, 0f);
                    if (ShotCamera.Over(sh, spot, car)) break;
                    ShotCamera.Pose(sh, spot, t / sh.Seconds, car, 0f, out var eye, out var look, out float fov);
                    var fwd = System.Numerics.Vector3.Normalize(look - eye);
                    var right = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(up, fwd));
                    var camUp = System.Numerics.Vector3.Cross(fwd, right);
                    float half = MathF.Tan(0.5f * fov * MathX.Deg2Rad);
                    foreach (var g in def.Zombies)
                    {
                        if (g.Path != 0 || !g.OnRoad) continue;
                        for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            float d = MathX.Clamp(g.D + j * g.Radius, -main.HalfWidth - 1.5f, main.HalfWidth + 1.5f);
                            var feet = main.WorldAt(g.S + i * 1.6f * g.Radius, d, 0f) - eye;
                            var head = feet + up * 1.7f;
                            float z = System.Numerics.Vector3.Dot(feet, fwd);
                            if (z < 1f || MathF.Abs(System.Numerics.Vector3.Dot(feet, right) / z) > 2.17f * half) continue;
                            float yf = System.Numerics.Vector3.Dot(feet, camUp) / z, yh = System.Numerics.Vector3.Dot(head, camUp) / System.Numerics.Vector3.Dot(head, fwd);
                            Assert.False(yf < -half && yh > -half,
                                $"page {n} long lens at {sh.MainS:0}, {speed} m/s, {t:0.0} s: the horde at {g.S:0} m stands cut by the frame's foot ({z:0} m from the lens)");
                        }
                    }
                }
            }
        }
    }

    private static bool Blocks(VehicleBody b, System.Numerics.Vector2 xz, float y) =>
        y < b.Position.Y + b.Spec.Height && y > b.Position.Y - 0.5f && new Obb(b.Pos2, b.Yaw, b.Spec.Width * 0.5f, b.Spec.Length * 0.5f).Contains(xz);

    [Fact]
    public void Page1TheLongWayOutIsCompletable()
    {
        // docs/NINE_LEVELS.md page 1: from a running start on the South Side, through four lanes of abandoned cars facing
        // the car, round the jackknifed truck on the ramp, and up over the Calumet on the bridge into the panel.
        var r = Play(Level01Skyway.Build(), Level03Springfield.FreshRun(), new AutoDriver(), 600f, "p1");
        Report("P1 the long way out", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Equal(VehicleCatalog.Stallion, r.Sim.Run.VehicleId);
        Assert.True(r.Sim.Damage.Integrity > 0.4f, "integrity " + r.Sim.Damage.Integrity);
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.Contains("Handbrake"));
    }

    [Fact]
    public void Page3TheRoadEatsItselfIsCompletable()
    {
        // docs/NINE_LEVELS.md page 3: through the Rust Saints' toll, onto the Chain of Rocks Bridge, which falls in behind
        // the car span by span; through its bend on a wet deck and into the panel, the last span dropping behind.
        var r = Play(Level03ChainOfRocks.Build(), Level03Springfield.FreshRun(), new AutoDriver(), 600f, "p3");
        Report("P3 the road eats itself", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        int spans = r.Count(SimEventType.SpanFell);
        _out.WriteLine($"  spans down {spans}, the front {r.Sim.CollapseFront:0} m at the end");
        Assert.True(spans >= 20, "spans down " + spans);
        Assert.True(r.Sim.CollapseFront > Level03ChainOfRocks.End - 20f, "the last span went down right behind the car");
    }

    [Fact]
    public void TheCollapseCatchesACarThatDawdles()
    {
        // The road eats itself: a car crawling across the bridge goes down with it.
        var def = Level03ChainOfRocks.Build();
        var sim = new LevelSim(def, Level03Springfield.FreshRun(), 2470f);
        for (int i = 0; i < 60 * 40 && sim.Outcome == LevelOutcome.Running; i++)
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = sim.Player.Speed > 8f ? 0f : 0.4f } });
        _out.WriteLine($"{sim.Outcome}: {sim.FailReason} at {sim.Player.Loc.MainS:0} m, the front at {sim.CollapseFront:0}");
        Assert.Equal(LevelOutcome.Failed, sim.Outcome);
    }

    [Fact]
    public void Page4LightningSightIsCompletable()
    {
        // docs/NINE_LEVELS.md page 4: the Kestrel from the storm chasers' garage, the dark turnpike lit only by lightning
        // (June counting to the thunder), the tornado crossing the road twice.
        var r = Play(Level04Storm.Build(), Level03Springfield.FreshRun(), new AutoDriver(), 600f, "p4");
        Report("P4 lightning sight", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Equal(VehicleCatalog.Kestrel, r.Sim.Run.VehicleId);
        int flashes = r.Count(SimEventType.Lightning), thunder = r.Count(SimEventType.Thunder);
        _out.WriteLine($"  {flashes} flashes, {thunder} thunderclaps");
        Assert.True(flashes >= 10, "flashes " + flashes);
        Assert.True(thunder >= flashes - 1, "thunder after each flash");
        Assert.Contains(r.Events, e => e.Type == SimEventType.Line && e.Text != null && e.Text.StartsWith("One"));
    }

    [Fact]
    public void ATornadoShovesAndBattersACarInItsPath()
    {
        // The funnel crossing the road (LevelDef.Tornadoes): a car sitting where it crosses is shoved and hurt. (No input:
        // held on the brake, a stopped car reverses, and it backed out of the funnel's path once no wreck stood behind it.)
        var def = Level04Storm.Build();
        var sim = new LevelSim(def, Level03Springfield.FreshRun(), 3399f);
        var tw = def.Tornadoes[0];
        float before = sim.Damage.Integrity;
        var start = sim.Player.Pos2;
        bool met = false;
        for (int i = 0; i < 60 * 40 && sim.Outcome == LevelOutcome.Running; i++)
        {
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput() });
            if (sim.Funnels.Count > 0 && !float.IsNaN(sim.Funnels[0].X) && System.Numerics.Vector2.Distance(sim.Funnels[0], sim.Player.Pos2) < tw.Radius) met = true;
        }
        _out.WriteLine($"met the funnel {met}; shoved {System.Numerics.Vector2.Distance(sim.Player.Pos2, start):0.0} m; integrity {before:0.00} -> {sim.Damage.Integrity:0.00}");
        Assert.True(met, "the funnel crossed over the car");
        Assert.True(sim.Damage.Integrity < before - 0.02f, "it was battered");
        Assert.True(System.Numerics.Vector2.Distance(sim.Player.Pos2, start) > 3f, "it was shoved");
    }

    [Fact]
    public void Page2SilenceIsCompletable()
    {
        // Page 2, Silence (docs/NINE_LEVELS.md): the tank starts nearly dry, so the robot has to fill it at the diner's
        // pump to finish; not a word is said; June answers the driving; the page ends in its panel.
        var bot = new AutoDriver { DriftBends = true };
        var r = Play(Level02Pontiac.Build(), Level03Springfield.FreshRun(), bot, 600f, "p2");
        Report("P2 silence", r);
        _out.WriteLine($"ticks: arrived {r.Sim.Grade.Arrived}, ink {r.Sim.Grade.Ink} (best drift {r.Sim.Grade.BestDrift:0.0} s), kept {r.Sim.Grade.Kept}; " +
                       $"June looked up {r.Events.FindAll(e => e.Type == SimEventType.JuneLook && e.Index > 0).Count}, away {r.Events.FindAll(e => e.Type == SimEventType.JuneLook && e.Index < 0).Count}, drew {r.Count(SimEventType.JuneDoodle)}");
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Contains(r.Events, e => e.Type == SimEventType.Refuelled);
        Assert.DoesNotContain(r.Events, e => e.Type == SimEventType.Line);   // not a word
        Assert.True(r.Sim.Grade.Arrived);
        Assert.Contains(r.Events, e => e.Type == SimEventType.JuneLook);
    }

    [Fact]
    public void Page5TailWhipIsCompletable()
    {
        // docs/NINE_LEVELS.md page 5: in the Kestrel, side-on, the Dust Kings whipped off by the car's tail, the tank
        // filled circling the pumps under siege, the grader brought down by three whips in its back wheels.
        var bot = new AutoDriver();
        var run = Level06Caprock.StandaloneRun();
        var r = Play(Level05Shamrock.Build(), run, bot, 900f, "p5");
        Report("P5 tail-whip", r);
        Assert.Equal(LevelOutcome.Complete, r.Sim.Outcome);
        Assert.Equal(VehicleCatalog.Kestrel, r.Sim.Run.VehicleId);
        Assert.True(r.Sim.Progress.BossDefeated, "the grader is down");
        Assert.Contains(r.Events, e => e.Type == SimEventType.Refuelled);
        Assert.True(r.Count(SimEventType.ZombieKilled) > 20, "kills " + r.Count(SimEventType.ZombieKilled));
        int whips = r.Events.FindAll(e => e.Type == SimEventType.CarImpact && e.Text == "WHAM").Count;
        _out.WriteLine($"  whips on riders {whips}, gangs wrecked {r.Count(SimEventType.GangWrecked)}");
        Assert.True(whips >= 2, "the tail whipped riders " + whips);
        // The Dust Kings' barricade on the way to the grader (owner, 14 Dec 2026: "items to smash through"): the wheel
        // drives through it, not round it.
        var barricade = r.Sim.Obstacles.FindAll(o => o.MainS > 3690f && o.MainS < 3750f && o.Breakable);
        int smashed = barricade.FindAll(o => o.Broken).Count;
        _out.WriteLine($"  barricade: {smashed} of {barricade.Count} smashed");
        Assert.Contains(barricade, o => o.Model == "roadblock_junk" && o.Broken);
        Assert.True(smashed >= 3, "smashed " + smashed);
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
    public void EveryRoadCanBeDriftedThrough(int level)
    {
        // A robot that holds the handbrake through every tight bend still gets to the end, and spends a good while sideways.
        var bot = new AutoDriver { DriftBends = true, Detours = { "truck_stop" } };
        var def = LevelRegistry.Build(level);
        var sim = new LevelSim(def, LevelRegistry.StartRun(level));
        float sideways = 0f;
        var events = new List<SimEvent>();
        for (int i = 0; i < 60 * 900 && sim.Outcome == LevelOutcome.Running; i++)
        {
            sim.Tick(LevelSim.FixedDt, bot.Drive(sim, LevelSim.FixedDt));
            sim.DrainEvents(events);
            if (sim.Player.Drifting && MathX.Abs(sim.Player.SlipAngle) > 0.15f) sideways += LevelSim.FixedDt;
            if (sim.Outcome == LevelOutcome.Failed) sim = sim.RestartFromCheckpoint();
        }
        _out.WriteLine($"L{level} drifting: {sim.Outcome} at {sim.Player.Loc.MainS:0} m, {sideways:0.0} s sideways, integrity {sim.Damage.Integrity:0.00}");
        Assert.Equal(LevelOutcome.Complete, sim.Outcome);
        Assert.True(sideways > 8f, "sideways " + sideways);
    }

    [Fact]
    public void WholeSliceCarriesTheRunThroughTheSafeStop()
    {
        var run = Level03Springfield.FreshRun();
        var bot = new AutoDriver();
        bot.Detours.Add("truck_stop");
        var r3 = Play(Level03Springfield.Build(), run, bot, 900f);
        Report("slice L3", r3);
        run = r3.Sim.Run;
        Assert.Equal(LevelOutcome.Complete, r3.Sim.Outcome);

        var stop = LevelRegistry.SafeStopAfter(3, run);
        Assert.NotNull(stop);
        Garage.Repair(run, CarPart.Engine);
        var coronet = stop.Lot.Find(f => f.VehicleId == VehicleCatalog.Coronet);
        stop.PopHood(coronet);
        Assert.Equal(SalvageCondition.NeedsPart, coronet.Condition);
        if (run.Batteries == 0) Assert.True(stop.BuyPart(run, PartKind.Battery) || run.Scrap < stop.BatteryPrice);
        Assert.True(coronet.Take(run, true, stop.Name), coronet.CanTake(run) ?? "");
        _out.WriteLine($"  safe stop: took the Coronet, scrap left {run.Scrap}, stored {run.Stored.Count}");

        var r8 = Play(Level06Caprock.Build(), run, new AutoDriver(), 900f);
        Report("slice L8", r8);
        Assert.Equal(LevelOutcome.Complete, r8.Sim.Outcome);
        Assert.True(run.Bond >= June.FuelSpotBond);
    }

    [Fact]
    public void ACarelessDriverCanStillLose()
    {
        // Floors it straight down the road, never steers round anything, never boosts.
        var sim = new LevelSim(Level03Springfield.Build(), Level03Springfield.FreshRun());
        var events = new List<SimEvent>();
        bool failed = false;
        for (int i = 0; i < 60 * 600 && sim.Outcome == LevelOutcome.Running; i++)
        {
            var road = sim.Track.Main;
            var f = road.Sample(sim.Player.Loc.MainS + 15f);
            float err = MathX.WrapAngle(f.Yaw - sim.Player.Yaw);
            sim.Tick(LevelSim.FixedDt, new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = 1f, Steer = MathX.Clamp(err * 2f, -1, 1) } });
            sim.DrainEvents(events);
            if (sim.Outcome == LevelOutcome.Failed) failed = true;
        }
        _out.WriteLine($"careless: {sim.Outcome} at {sim.Player.Loc.MainS:0} m ({sim.FailReason}), integrity {sim.Damage.Integrity:0.00}");
        Assert.True(failed || sim.Damage.Integrity < 0.8f, "ignoring everything should hurt");
    }
}
