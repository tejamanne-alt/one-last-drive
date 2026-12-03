using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using Xunit;
using Xunit.Abstractions;

/// <summary>
/// Each car's engine is its own real engine and turns with the car (owner, 3 Dec 2026: "make sure the each car engine
/// and vroom sound are 100% match in real time relevant cars"). The cars are driven with the game's own physics, and the
/// engine must follow their speed through their real gears. Set ENGINE_WAV to a folder to write each car's run as a WAV.
/// </summary>
public class EngineTests
{
    private readonly ITestOutputHelper _out;
    public EngineTests(ITestOutputHelper o) { _out = o; }

    private const float Dt = LevelSim.FixedDt;

    private static TrackNetwork StraightTrack()
    {
        var b = new RoadBuilder("test", Vector2.Zero, 0f);
        b.Straight(6000f);
        var main = b.Build();
        main.HalfWidth = 6f;
        main.BoundsHalfWidth = 30f;
        var t = new TrackNetwork();
        t.AddMain(main);
        return t;
    }

    private static EngineProfile ProfileOf(VehicleSpec s) => EngineProfile.For(AudioNames.VoiceFor(s));

    [Fact]
    public void EveryCarHasItsOwnRealEngine()
    {
        var players = VehicleCatalog.PlayerVehicles;
        Assert.Equal(players.Count, players.Select(s => AudioNames.VoiceFor(s)).Distinct().Count());
        foreach (EngineVoice v in Enum.GetValues(typeof(EngineVoice)))
        {
            var p = EngineProfile.For(v);
            Assert.Equal(v, p.Voice);
            Assert.False(string.IsNullOrEmpty(p.Name));
            Assert.Equal(p.Fire.Length, p.Bank.Length);
            for (int i = 0; i < p.Fire.Length; i++)
            {
                Assert.InRange(p.Fire[i], 0f, 719.9f);
                if (i > 0) Assert.True(p.Fire[i] > p.Fire[i - 1], v + " firing angles out of order");
            }
            for (int g = 1; g < p.Ratios.Length; g++) Assert.True(p.Ratios[g] < p.Ratios[g - 1], v + " ratios must fall");
            if (p.Electric) continue;
            Assert.True(p.CrankRpm < p.IdleRpm && p.IdleRpm < p.CatchRpm && p.CatchRpm < p.RedlineRpm, v + " crank < idle < catch < redline");
            Assert.True(p.Launch > p.IdleRpm && p.Launch < p.RedlineRpm, v + " launch");
            if (p.Ratios.Length < 2) continue;
            Assert.True(p.IdleRpm < p.ShiftLow && p.ShiftLow < p.ShiftHigh && p.ShiftHigh <= p.RedlineRpm, v + " shift points");
            // After each upshift the next gear must still be above where it would shift back down, flat out and cruising.
            for (int g = 0; g + 1 < p.Ratios.Length; g++)
            {
                float step = p.Ratios[g + 1] / p.Ratios[g];
                Assert.True(p.ShiftHigh * step > p.ShiftHigh * 0.5f, v + " would hunt flat out in gear " + (g + 1));
                Assert.True(p.ShiftLow * step > Math.Max(p.IdleRpm * 1.4f, p.ShiftLow * 0.5f), v + " would hunt cruising in gear " + (g + 1));
            }
        }
        foreach (var id in new[] { VehicleCatalog.SaintsBike, VehicleCatalog.KingsBike }) Assert.Equal(EngineVoice.Chopper, AudioNames.VoiceFor(VehicleCatalog.Get(id)));
    }

    [Fact]
    public void FiringsFollowTheCrank()
    {
        foreach (EngineVoice v in Enum.GetValues(typeof(EngineVoice)))
        {
            var p = EngineProfile.For(v);
            if (p.Electric) continue;
            float rpm = Math.Min(3000f, p.RedlineRpm * 0.8f);
            var s = new EngineSynth(48000f) { Voice = (int)v, TargetRpm = rpm, TargetLoad = 1f, Active = true };
            var buf = new float[1024 * 2];
            for (int i = 0; i < 24; i++) s.Process(buf, 2);              // half a second to settle
            long before = s.Firings;
            int blocks = 94;                                            // two seconds
            for (int i = 0; i < blocks; i++) s.Process(buf, 2);
            float seconds = blocks * 1024 / 48000f;
            float want = rpm / 120f * p.Fire.Length * seconds;          // each entry fires once per two turns
            _out.WriteLine($"{v,-13} {rpm,5:0} rpm: {s.Firings - before} firings, expected {want:0}");
            Assert.InRange(s.Firings - before, want * 0.98f, want * 1.02f + 1);
        }
    }

    private sealed class Run
    {
        public readonly List<string> Log = new List<string>();
        public int GearsUsed, Downshifts, Upshifts;
        public float MaxRpm, TopRpm, TopSpeed, StoppedRpm;
        public int StoppedGear, TopGear;
        public float WorstLock;          // largest relative gap between engine and wheel revs while locked in gear
        public bool CaughtInTime;
    }

    // Starts the car, idles, floors it for 28 s, lifts for 3 s, brakes to a stop and idles. `each` sees every step.
    private static Run Drive(VehicleSpec spec, EngineModel m, Action<float, EngineModel, VehicleBody, DriveInput> each = null)
    {
        var p = ProfileOf(spec);
        var t = StraightTrack();
        var car = new VehicleBody(spec);
        car.PlaceOnTrack(t, 0, 20f, 0f);
        m.SetProfile(p);
        m.Start();
        var r = new Run();
        var gears = new HashSet<int>();
        float k = (p.TopRpm > 0f ? p.TopRpm : 0.82f * p.RedlineRpm) / (spec.TopSpeed * p.Ratios[p.Ratios.Length - 1]);
        int lastGear = 0;
        float time = 0f, stoppedAt = -1f;
        while (time < 48f)
        {
            var input = new DriveInput();
            if (time >= 2.5f && time < 30.5f) input.Throttle = 1f;
            else if (time >= 33.5f && stoppedAt < 0f) input.Brake = 1f;
            if (stoppedAt < 0f && time > 33.5f && car.Speed < 0.3f) stoppedAt = time;
            if (stoppedAt > 0f && time > stoppedAt + 3f) break;
            if (stoppedAt > 0f) input = new DriveInput { Handbrake = true };
            car.Step(Dt, input, t);
            m.Update(Dt, new EngineInput
            {
                Speed = car.ForwardSpeed, TopSpeed = spec.TopSpeed, Throttle = car.Throttle, Brake = car.Brake,
                Boosting = car.Boosting, Grounded = car.Grounded, Drifting = car.Drifting,
            });
            time += Dt;
            each?.Invoke(time, m, car, input);
            if (time > 1.6f && time < 1.7f) r.CaughtInTime = m.State == EngineModel.Phase.Running;
            gears.Add(m.Gear);
            if (m.Gear != lastGear)
            {
                r.Log.Add($"{time,6:0.00}s {lastGear + 1}->{m.Gear + 1} at {car.SpeedKmh,5:0} km/h, {m.Rpm,5:0} rpm" + (input.Brake > 0 ? " (braking)" : input.Throttle > 0 ? "" : " (lifted)"));
                if (m.Gear < lastGear) r.Downshifts++; else r.Upshifts++;
                lastGear = m.Gear;
            }
            r.MaxRpm = Math.Max(r.MaxRpm, m.Rpm);
            if (time > 30f && time < 30.5f) { r.TopRpm = m.Rpm; r.TopSpeed = car.ForwardSpeed; r.TopGear = m.Gear; }
            // Locked in gear flat out on a manual or sequential box, well clear of a shift: the engine turns with the wheels.
            bool manual = p.Box == Gearbox.Manual || p.Box == Gearbox.Sequential;
            float wheel = Math.Abs(car.ForwardSpeed) * k * p.Ratios[m.Gear];
            if (manual && input.Throttle > 0f && !m.Shifting && time > 5f && wheel > p.Launch * 1.05f && wheel < p.RedlineRpm * 0.97f)
                r.WorstLock = Math.Max(r.WorstLock, Math.Abs(m.Rpm - wheel) / wheel);
        }
        r.GearsUsed = gears.Count;
        r.StoppedRpm = m.Rpm;
        r.StoppedGear = m.Gear;
        return r;
    }

    [Fact]
    public void EachCarRevsWithItsSpeedThroughItsOwnGears()
    {
        foreach (var spec in VehicleCatalog.PlayerVehicles)
        {
            var p = ProfileOf(spec);
            var m = new EngineModel();
            var r = Drive(spec, m);
            _out.WriteLine($"== {spec.DisplayName}: {p.Name}");
            foreach (var l in r.Log) _out.WriteLine("   " + l);
            _out.WriteLine($"   flat out at {r.TopSpeed * 3.6f:0} km/h: {r.TopRpm:0} rpm in gear {r.TopGear + 1} (max {r.MaxRpm:0}, redline {p.RedlineRpm:0}); "
                           + $"worst lock {r.WorstLock:P1}; stopped at {r.StoppedRpm:0} rpm in gear {r.StoppedGear + 1}");

            Assert.True(r.CaughtInTime, spec.Id + " did not start");
            Assert.True(r.MaxRpm <= p.RedlineRpm * 1.02f, spec.Id + " over the redline");
            if (p.Electric)
            {
                float k = p.TopRpm / spec.TopSpeed;
                Assert.InRange(r.TopRpm, r.TopSpeed * k * 0.99f, r.TopSpeed * k * 1.01f);
                Assert.Equal(0, r.Upshifts + r.Downshifts);
                continue;
            }
            Assert.Equal(p.Ratios.Length, r.GearsUsed);
            Assert.Equal(p.Ratios.Length - 1, r.TopGear);
            if (p.Box == Gearbox.Fluid) Assert.Equal(0, m.Shifts);
            else Assert.True(r.Downshifts > 0, spec.Id + " never shifted down while braking");
            Assert.True(r.WorstLock < 0.03f, spec.Id + " engine drifted off its wheels: " + r.WorstLock);
            // Flat out at top speed in top gear: the revs the gearing gives there (a converter adds its slip).
            float topWheel = r.TopSpeed / spec.TopSpeed * (p.TopRpm > 0 ? p.TopRpm : 0.82f * p.RedlineRpm);
            float slip = p.Box == Gearbox.Automatic || p.Box == Gearbox.Fluid ? 1.25f : 1.02f;
            Assert.InRange(r.TopRpm, topWheel * 0.98f, topWheel * slip);
            Assert.Equal(0, r.StoppedGear);
            Assert.InRange(r.StoppedRpm, p.IdleRpm * 0.95f, p.IdleRpm * 1.1f);
        }
    }

    [Fact]
    public void ARunSoundsCleanAndStartsWithItsOwnStarter()
    {
        string dir = Environment.GetEnvironmentVariable("ENGINE_WAV");
        foreach (var spec in VehicleCatalog.PlayerVehicles.Concat(new[]
                 {
                     VehicleCatalog.Get(VehicleCatalog.SaintsBike), VehicleCatalog.Get(VehicleCatalog.SaintsRaider), VehicleCatalog.Get(VehicleCatalog.KingsBuggy),
                     VehicleCatalog.Get(VehicleCatalog.SaintsTowRig), VehicleCatalog.Get(VehicleCatalog.KingsGrader), VehicleCatalog.Get(VehicleCatalog.BishopPrelate),
                 }))
        {
            var p = ProfileOf(spec);
            const int sr = 48000, block = 800;                           // the director feeds the synth once a frame (60 Hz)
            var synth = new EngineSynth(sr) { Voice = (int)p.Voice };
            var m = new EngineModel();
            var outL = new List<float>(sr * 50);
            var buf = new float[block * 2];
            long firingsWhileCranking = -1;
            var watch = Stopwatch.StartNew();
            double synthTime = 0;
            Drive(spec, m, (time, mm, car, input) =>
            {
                synth.TargetRpm = mm.Rpm; synth.TargetLoad = mm.Load; synth.Cranking = mm.State == EngineModel.Phase.Cranking;
                synth.Cut = mm.Cut; synth.Jake = mm.Jake; synth.Upshifts = mm.Upshifts; synth.Boost = car.Boosting ? 1f : 0f;
                synth.Active = mm.State != EngineModel.Phase.Off;
                long t0 = Stopwatch.GetTimestamp();
                synth.Process(buf, 2);
                synthTime += (Stopwatch.GetTimestamp() - t0) / (double)Stopwatch.Frequency;
                if (mm.State == EngineModel.Phase.Cranking) firingsWhileCranking = synth.Firings;
                for (int i = 0; i < buf.Length; i++) outL.Add(buf[i]);
            });
            watch.Stop();
            var a = outL.ToArray();
            float peak = 0f;
            double sumCrank = 0, sumRun = 0;
            int nCrank = 0, nRun = 0;
            for (int i = 0; i < a.Length; i++)
            {
                Assert.False(float.IsNaN(a[i]) || float.IsInfinity(a[i]), spec.Id + " NaN");
                peak = Math.Max(peak, Math.Abs(a[i]));
                float t = i / 2f / sr;
                if (t > 0.05f && t < 0.5f) { sumCrank += a[i] * a[i]; nCrank++; }
                if (t > 6f && t < 20f) { sumRun += a[i] * a[i]; nRun++; }
            }
            float rmsCrank = (float)Math.Sqrt(sumCrank / Math.Max(1, nCrank)), rmsRun = (float)Math.Sqrt(sumRun / Math.Max(1, nRun));
            double audioSeconds = a.Length / 2.0 / sr;
            _out.WriteLine($"{spec.Id,-20} {p.Voice,-13} peak {peak:0.00}  crank rms {rmsCrank:0.000}  flat-out rms {rmsRun:0.000}  synth {synthTime / audioSeconds * 100:0.00}% of real time");
            Assert.True(peak < 0.97f, spec.Id + " hits full scale: " + peak);    // the output limiter tops out at 1
            Assert.True(rmsRun > 0.02f, spec.Id + " too quiet flat out");
            Assert.True(rmsCrank > 0.005f, spec.Id + " no starter heard");
            if (p.Electric) Assert.Equal(0, synth.Firings);
            else Assert.Equal(0, firingsWhileCranking);
            if (!string.IsNullOrEmpty(dir)) WriteWav(Path.Combine(dir, spec.Id + ".wav"), a, sr);
        }
    }

    private static void WriteWav(string path, float[] stereo, int sr)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var w = new BinaryWriter(File.Create(path));
        int bytes = stereo.Length * 2;
        w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVE".ToCharArray());
        w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(bytes);
        foreach (float x in stereo) w.Write((short)Math.Round(Math.Clamp(x, -1f, 1f) * 32767f));
    }
}
