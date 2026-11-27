using System;

namespace OneLastDrive.Game.Audio
{
    /// <summary>What makes one engine sound like itself.</summary>
    public sealed class EngineProfile
    {
        public string Name;
        public int Cylinders = 8;
        public float IdleRpm = 800f, RedlineRpm = 6000f;
        public int Gears = 5;
        public float[] FireAmp = { 1f };       // per firing event, cycles
        public float[] FireTiming = { 1f };    // relative gap before the next firing (mean 1): lope and potato-potato
        public float Res1 = 100f, Q1 = 3f, G1 = 1f;   // exhaust resonances
        public float Res2 = 280f, Q2 = 2.5f, G2 = 0.5f;
        public float BodyGain = 0.5f;          // the raw low-passed pulse train (gives the firing pitch)
        public float LpMin = 700f, LpMax = 3000f;  // muffler opens with load
        public float Drive = 1.8f;
        public float Intake = 0.2f;            // intake/air noise
        public float Clatter;                  // diesel knock per firing
        public float Whine;                    // turbo / supercharger / gear whine amount
        public float WhineBase = 1500f, WhineSpan = 2500f;
        public float Crackle;                  // overrun pops on lift-off
        public float Gain = 0.5f;
        public bool Electric;

        public static readonly EngineProfile[] All = Build();

        public static EngineProfile For(EngineVoice v) => All[(int)v];

        private static EngineProfile[] Build()
        {
            var p = new EngineProfile[10];
            p[(int)EngineVoice.Muscle] = new EngineProfile
            {
                Name = "Muscle V8", Cylinders = 8, IdleRpm = 780, RedlineRpm = 6400, Gears = 5,
                FireAmp = new[] { 1f, 0.72f, 0.95f, 0.6f, 1f, 0.78f, 0.9f, 0.66f },
                FireTiming = new[] { 1.16f, 0.86f, 1.08f, 0.9f, 1.14f, 0.84f, 1.06f, 0.96f },
                Res1 = 105, Q1 = 3.5f, G1 = 1f, Res2 = 290, Q2 = 2.5f, G2 = 0.5f, BodyGain = 0.55f,
                LpMin = 650, LpMax = 3000, Drive = 1.9f, Intake = 0.22f, Whine = 0.03f, WhineBase = 900, WhineSpan = 1800, Crackle = 1f, Gain = 0.55f,
            };
            p[(int)EngineVoice.Race] = new EngineProfile
            {
                Name = "Race V10", Cylinders = 10, IdleRpm = 1700, RedlineRpm = 9800, Gears = 6,
                FireAmp = new[] { 1f, 0.92f, 0.97f, 0.9f, 1f, 0.95f, 0.93f, 0.98f, 0.91f, 0.96f },
                FireTiming = new[] { 1f },
                Res1 = 330, Q1 = 3f, G1 = 0.8f, Res2 = 960, Q2 = 4f, G2 = 0.6f, BodyGain = 0.6f,
                LpMin = 1800, LpMax = 7000, Drive = 2.4f, Intake = 0.32f, Whine = 0.05f, WhineBase = 2200, WhineSpan = 3000, Crackle = 0.6f, Gain = 0.42f,
            };
            p[(int)EngineVoice.Truck] = new EngineProfile
            {
                Name = "Diesel I6", Cylinders = 6, IdleRpm = 620, RedlineRpm = 2300, Gears = 8,
                FireAmp = new[] { 1f, 0.9f, 1f, 0.92f, 1f, 0.88f },
                FireTiming = new[] { 1.03f, 0.97f, 1.02f, 0.99f, 1.01f, 0.98f },
                Res1 = 72, Q1 = 3f, G1 = 1.1f, Res2 = 175, Q2 = 2f, G2 = 0.6f, BodyGain = 0.5f,
                LpMin = 450, LpMax = 1500, Drive = 1.5f, Intake = 0.2f, Clatter = 0.8f, Whine = 0.08f, WhineBase = 1800, WhineSpan = 2600, Gain = 0.6f,
            };
            p[(int)EngineVoice.Pickup] = new EngineProfile
            {
                Name = "Truck V8", Cylinders = 8, IdleRpm = 720, RedlineRpm = 5200, Gears = 5,
                FireAmp = new[] { 1f, 0.8f, 0.95f, 0.72f, 1f, 0.84f, 0.92f, 0.76f },
                FireTiming = new[] { 1.1f, 0.9f, 1.05f, 0.95f, 1.08f, 0.9f, 1.04f, 0.98f },
                Res1 = 90, Q1 = 3f, G1 = 1f, Res2 = 240, Q2 = 2.5f, G2 = 0.5f, BodyGain = 0.5f,
                LpMin = 550, LpMax = 2300, Drive = 1.6f, Intake = 0.3f, Crackle = 0.4f, Gain = 0.55f,
            };
            p[(int)EngineVoice.Armored] = new EngineProfile
            {
                Name = "Turbo diesel V8", Cylinders = 8, IdleRpm = 650, RedlineRpm = 2900, Gears = 6,
                FireAmp = new[] { 1f, 0.9f, 0.97f, 0.88f, 1f, 0.92f, 0.95f, 0.9f },
                FireTiming = new[] { 1f },
                Res1 = 68, Q1 = 3f, G1 = 1.1f, Res2 = 200, Q2 = 2f, G2 = 0.55f, BodyGain = 0.5f,
                LpMin = 420, LpMax = 1400, Drive = 1.5f, Intake = 0.15f, Clatter = 0.5f, Whine = 0.12f, WhineBase = 1500, WhineSpan = 3200, Gain = 0.6f,
            };
            p[(int)EngineVoice.Cruiser] = new EngineProfile
            {
                Name = "1950s V8", Cylinders = 8, IdleRpm = 600, RedlineRpm = 4600, Gears = 3,
                FireAmp = new[] { 1f, 0.88f, 0.96f, 0.86f, 1f, 0.9f, 0.94f, 0.87f },
                FireTiming = new[] { 1.05f, 0.95f, 1.03f, 0.97f, 1.04f, 0.96f, 1.02f, 0.98f },
                Res1 = 85, Q1 = 2.5f, G1 = 1f, Res2 = 210, Q2 = 2f, G2 = 0.45f, BodyGain = 0.45f,
                LpMin = 380, LpMax = 1300, Drive = 1.25f, Intake = 0.14f, Crackle = 0.2f, Gain = 0.5f,
            };
            p[(int)EngineVoice.Coach] = new EngineProfile
            {
                Name = "Coach V8", Cylinders = 8, IdleRpm = 650, RedlineRpm = 3600, Gears = 5,
                FireAmp = new[] { 1f, 0.86f, 0.95f, 0.82f, 1f, 0.88f, 0.93f, 0.85f },
                FireTiming = new[] { 1f },
                Res1 = 80, Q1 = 2.5f, G1 = 1f, Res2 = 190, Q2 = 2f, G2 = 0.5f, BodyGain = 0.5f,
                LpMin = 450, LpMax = 1500, Drive = 1.35f, Intake = 0.2f, Clatter = 0.15f, Gain = 0.55f,
            };
            p[(int)EngineVoice.Electric] = new EngineProfile
            {
                Name = "Electric", Electric = true, Gears = 1, IdleRpm = 0, RedlineRpm = 1, WhineBase = 90, WhineSpan = 1500, Gain = 0.5f,
            };
            p[(int)EngineVoice.Bike] = new EngineProfile
            {
                Name = "V-twin", Cylinders = 2, IdleRpm = 950, RedlineRpm = 5600, Gears = 5,
                FireAmp = new[] { 1f, 0.85f },
                FireTiming = new[] { 0.42f, 1.58f },
                Res1 = 72, Q1 = 3.5f, G1 = 1.2f, Res2 = 180, Q2 = 2.5f, G2 = 0.6f, BodyGain = 0.6f,
                LpMin = 500, LpMax = 2200, Drive = 2f, Intake = 0.3f, Crackle = 0.8f, Gain = 0.6f,
            };
            p[(int)EngineVoice.Compact] = new EngineProfile
            {
                // The Hoshi Kite: a buzzy, high-revving four with a tired aftermarket muffler.
                Name = "Compact I4", Cylinders = 4, IdleRpm = 850, RedlineRpm = 7600, Gears = 5,
                FireAmp = new[] { 1f, 0.93f, 0.97f, 0.9f },
                FireTiming = new[] { 1f },
                Res1 = 230, Q1 = 3f, G1 = 0.85f, Res2 = 760, Q2 = 3.5f, G2 = 0.65f, BodyGain = 0.5f,
                LpMin = 1100, LpMax = 5600, Drive = 2.5f, Intake = 0.4f, Whine = 0.05f, WhineBase = 2100, WhineSpan = 2800, Crackle = 0.3f, Gain = 0.46f,
            };
            return p;
        }
    }

    /// <summary>
    /// Main-thread gearbox: turns speed and throttle into engine RPM and load, with upshifts,
    /// downshifts, free revs in the air and a lift during each shift.
    /// </summary>
    public sealed class EngineModel
    {
        public EngineProfile Profile = EngineProfile.For(EngineVoice.Muscle);
        public int Gear;
        public float Rpm;          // current RPM (Electric: 0..1 motor speed)
        public float Rpm01;        // 0 idle .. 1 redline, for a tachometer
        public float Load;
        private float _shiftTimer;

        public void Update(float dt, float speed01, float throttle, bool boosting, bool grounded)
        {
            var p = Profile;
            throttle = Dsp.Clamp01(throttle);
            float s = Dsp.Clamp(speed01, 0f, 1.25f);
            float targetLoad = boosting ? 1f : throttle;
            float frac;
            if (p.Electric)
            {
                frac = Dsp.Clamp(s, 0f, 1.2f);
                Rpm = Dsp.Lerp(Rpm, frac, 1f - (float)Math.Exp(-dt * 8f));
                Load = Dsp.Lerp(Load, targetLoad, 1f - (float)Math.Exp(-dt * 10f));
                Rpm01 = Dsp.Clamp01(Rpm);
                return;
            }

            int n = Math.Max(1, p.Gears);
            float Top(int g) => (float)Math.Pow((g + 1) / (float)n, 0.8);
            if (Gear >= n) Gear = n - 1;
            if (Gear < n - 1 && s > Top(Gear)) { Gear++; _shiftTimer = 0.16f; }
            else if (Gear > 0 && s < Top(Gear - 1) * 0.9f) Gear--;
            float lo = Gear == 0 ? 0f : Top(Gear - 1);
            float t = (s - lo) / Math.Max(0.01f, Top(Gear) - lo);
            frac = Gear == 0 ? 0.06f + 0.86f * t : 0.42f + 0.52f * t;
            if (s < 0.03f) frac = 0.02f + throttle * 0.32f;            // standing: blip the throttle
            if (!grounded) frac += throttle * 0.25f;                  // wheels spinning free in the air
            if (boosting) frac += 0.04f;
            if (_shiftTimer > 0f)
            {
                _shiftTimer -= dt;
                targetLoad = 0.08f;
                frac *= 0.94f;
            }
            frac = Dsp.Clamp(frac, 0f, 1.04f);
            float target = p.IdleRpm + (p.RedlineRpm - p.IdleRpm) * frac;
            float rate = target > Rpm ? 9f : 6f;
            Rpm = Rpm <= 0f ? p.IdleRpm : Dsp.Lerp(Rpm, target, 1f - (float)Math.Exp(-dt * rate));
            Load = Dsp.Lerp(Load, targetLoad, 1f - (float)Math.Exp(-dt * 12f));
            Rpm01 = Dsp.Clamp01((Rpm - p.IdleRpm) / Math.Max(1f, p.RedlineRpm - p.IdleRpm));
        }
    }

    /// <summary>
    /// The engine voice itself, synthesized sample by sample. Firing pulses (with each engine's own
    /// rhythm: a V8 lope, a V-twin potato-potato) excite two exhaust resonances and a low-passed body,
    /// saturated and muffled by load. Designed for the audio thread: parameters arrive through
    /// volatile fields and nothing here touches Unity or allocates in <see cref="Process"/>.
    /// </summary>
    public sealed class EngineSynth
    {
        // Written by the main thread, read by the audio thread.
        public volatile float TargetRpm;
        public volatile float TargetLoad;
        public volatile float Boost;
        public volatile float Damage;
        public volatile float Volume = 1f;
        public volatile bool Active;
        public volatile int Voice;

        private readonly float _sr;
        private EngineProfile _p;
        private int _voice = -1;
        private float _rpm, _load, _active, _boost;
        private double _toNext;
        private int _fireIdx;
        private AudioRand _rng;
        private Biquad _res1, _res2, _muffler, _clatterBp, _rattleBp, _hiss;
        private OnePole _body, _intake;
        private float _norm1, _norm2;
        private float _clatterEnv, _rattleEnv;
        private float _whinePh, _motorPh, _whistlePh;
        private float _dcX, _dcY;

        public EngineSynth(float sampleRate, int seed = 9)
        {
            _sr = sampleRate;
            _rng = new AudioRand(seed);
            SetProfile(0);
        }

        public float SampleRate => _sr;

        private void SetProfile(int v)
        {
            if (v < 0 || v >= EngineProfile.All.Length) v = 0;
            _voice = v;
            _p = EngineProfile.All[v];
            _res1 = Biquad.BandPass(_sr, _p.Res1, _p.Q1);
            _res2 = Biquad.BandPass(_sr, _p.Res2, _p.Q2);
            _norm1 = 1f / ImpulsePeak(_res1);
            _norm2 = 1f / ImpulsePeak(_res2);
            _res1.Reset(); _res2.Reset();
            _muffler = Biquad.LowPass(_sr, _p.LpMin, 0.8f);
            _clatterBp = Biquad.BandPass(_sr, Math.Min(_sr * 0.4f, 2600f), 2f);
            _rattleBp = Biquad.BandPass(_sr, 950f, 4f);
            _hiss = Biquad.HighPass(_sr, Math.Min(_sr * 0.4f, 3500f), 0.7f);
            _body = new OnePole(_sr, 200f);
            _intake = new OnePole(_sr, 1200f);
            if (_p.Electric) _rpm = 0f;
            else if (_rpm < _p.IdleRpm) _rpm = _p.IdleRpm;
        }

        private static float ImpulsePeak(Biquad f)
        {
            f.Reset();
            float peak = 1e-6f;
            for (int i = 0; i < 4000; i++)
            {
                float y = Math.Abs(f.Process(i == 0 ? 1f : 0f));
                if (y > peak) peak = y;
            }
            return peak;
        }

        /// <summary>Fills an interleaved buffer (any channel count) with the engine. Audio-thread safe.</summary>
        public void Process(float[] data, int channels)
        {
            int v = Voice;
            if (v != _voice) SetProfile(v);
            var p = _p;
            float tRpm = TargetRpm, tLoad = TargetLoad, tBoost = Boost, damage = Damage, vol = Volume;
            float tActive = Active ? 1f : 0f;
            int frames = data.Length / Math.Max(1, channels);
            float dtS = 1f / _sr;
            float kR = 1f - (float)Math.Exp(-dtS / 0.05f);
            float kL = 1f - (float)Math.Exp(-dtS / 0.03f);
            float kA = 1f - (float)Math.Exp(-dtS / 0.15f);
            float kB = 1f - (float)Math.Exp(-dtS / 0.12f);

            // Per-buffer filter updates (cheap and plenty smooth at ~20 ms buffers).
            float rpm01 = p.Electric ? Dsp.Clamp01(_rpm) : Dsp.Clamp01((_rpm - p.IdleRpm) / Math.Max(1f, p.RedlineRpm - p.IdleRpm));
            float fireHz = p.Electric ? 0f : Math.Max(1f, _rpm / 60f * p.Cylinders * 0.5f);
            float cut = Dsp.Lerp(p.LpMin, p.LpMax, Dsp.Clamp01(0.25f * rpm01 + 0.75f * _load * (0.5f + 0.5f * rpm01)));
            _muffler.SetLowPass(_sr, cut, 0.75f);
            _body.SetCutoff(_sr, Math.Max(40f, fireHz * 2.5f));
            float bodyNorm = 1f / Math.Max(1e-4f, 1f - (float)Math.Exp(-Dsp.TwoPi * Math.Max(40f, fireHz * 2.5f) / _sr));
            float misfire = damage > 0.3f ? (damage - 0.3f) * 0.35f : 0f;
            float clatterDecay = (float)Math.Exp(-dtS / 0.004f);
            float rattleDecay = (float)Math.Exp(-dtS / 0.01f);

            for (int f = 0; f < frames; f++)
            {
                _rpm += (tRpm - _rpm) * kR;
                _load += (tLoad - _load) * kL;
                _active += (tActive - _active) * kA;
                _boost += (tBoost - _boost) * kB;
                float n = _rng.Signed();
                float s;

                if (p.Electric)
                {
                    float m = Dsp.Clamp(_rpm, 0f, 1.3f);
                    float mf = p.WhineBase + p.WhineSpan * m;
                    _motorPh += mf / _sr; if (_motorPh >= 1f) _motorPh -= 1f;
                    float whine = Dsp.Sine(_motorPh) * 0.5f + Dsp.Sine(_motorPh * 2f) * 0.22f + Dsp.Sine(_motorPh * 3.07f) * 0.1f;
                    float pwm = Dsp.Sine(_motorPh * 21f) * 0.03f * _load;
                    s = (whine * (0.2f + 0.8f * _load) * (0.3f + 0.7f * m) + pwm) * 0.8f + _intake.Process(n) * 0.25f * m;
                }
                else
                {
                    fireHz = Math.Max(1f, _rpm / 60f * p.Cylinders * 0.5f);
                    float x = 0f;
                    _toNext -= 1.0;
                    if (_toNext <= 0.0)
                    {
                        _fireIdx = (_fireIdx + 1) % p.FireAmp.Length;
                        float amp = p.FireAmp[_fireIdx] * (0.55f + 0.7f * _load) * (1f + 0.07f * _rng.Signed());
                        if (misfire > 0f && _rng.Chance(misfire)) amp *= 0.08f;
                        if (p.Crackle > 0f && _load < 0.15f && rpm01 > 0.35f && _rng.Chance(0.05f * p.Crackle)) amp += 1.3f + _rng.Value();
                        x = amp;
                        _clatterEnv = p.Clatter * (0.35f + 0.65f * _load);
                        if (damage > 0.35f) _rattleEnv = (damage - 0.35f) * 1.6f;
                        float timing = p.FireTiming[_fireIdx % p.FireTiming.Length];
                        _toNext += _sr / fireHz * timing;
                    }
                    float r1 = _res1.Process(x) * _norm1 * p.G1;
                    float r2 = _res2.Process(x) * _norm2 * p.G2;
                    float body = _body.Process(x * bodyNorm) * p.BodyGain;
                    float intake = _intake.Process(n) * p.Intake * (0.25f + _load) * (0.3f + rpm01);
                    _clatterEnv *= clatterDecay;
                    _rattleEnv *= rattleDecay;
                    float clatter = _clatterBp.Process(n) * _clatterEnv * 3f;
                    float rattle = _rattleBp.Process(_rng.Signed()) * _rattleEnv * 2f;
                    s = Dsp.SoftClip((r1 + r2 + body + intake + clatter + rattle) * p.Drive * 0.6f);
                    s = _muffler.Process(s);
                    if (p.Whine > 0f)
                    {
                        _whinePh += (p.WhineBase + p.WhineSpan * rpm01) / _sr; if (_whinePh >= 1f) _whinePh -= 1f;
                        s += Dsp.Sine(_whinePh) * p.Whine * (0.3f + 0.7f * _load) * (0.2f + rpm01);
                    }
                }

                if (_boost > 0.01f)
                {
                    _whistlePh += (2600f + 1400f * _boost) / _sr; if (_whistlePh >= 1f) _whistlePh -= 1f;
                    s += (_hiss.Process(n) * 0.12f + Dsp.Sine(_whistlePh) * 0.04f) * _boost;
                }

                // DC blocker.
                float y = s - _dcX + 0.995f * _dcY;
                _dcX = s; _dcY = y;
                float o = y * p.Gain * _active * vol;
                if (o > 1f) o = 1f; else if (o < -1f) o = -1f;
                int baseIdx = f * channels;
                for (int c = 0; c < channels; c++) data[baseIdx + c] = o;
            }
        }
    }
}
