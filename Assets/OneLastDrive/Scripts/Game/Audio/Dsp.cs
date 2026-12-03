using System;

namespace OneLastDrive.Game.Audio
{
    // Plain C# signal processing: no UnityEngine here, so it can run on a worker thread and in the
    // offline test harness. Everything is deterministic for a given seed.

    /// <summary>Deterministic xorshift noise source.</summary>
    public struct AudioRand
    {
        private uint _s;

        public AudioRand(int seed)
        {
            _s = (uint)seed * 2654435761u + 0x6C8E9CF5u;
            if (_s == 0) _s = 0x12345678u;
            for (int i = 0; i < 3; i++) NextUInt();
        }

        public uint NextUInt()
        {
            uint x = _s;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            _s = x;
            return x;
        }

        public float Value() => (NextUInt() >> 8) * (1f / 16777216f);
        public float Signed() => Value() * 2f - 1f;
        public float Range(float a, float b) => a + (b - a) * Value();
        public int Range(int a, int bExclusive) => bExclusive <= a ? a : a + (int)(NextUInt() % (uint)(bExclusive - a));
        public bool Chance(float p) => Value() < p;
    }

    public static class Dsp
    {
        public const float TwoPi = 6.28318530718f;
        public const float Pi = 3.14159265359f;

        public static float MidiHz(float midi) => 440f * (float)Math.Pow(2.0, (midi - 69.0) / 12.0);
        public static float Clamp(float v, float a, float b) => v < a ? a : (v > b ? b : v);
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float SmoothStep(float a, float b, float v)
        {
            float t = Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static float Sine(float phase01) => (float)Math.Sin(phase01 * TwoPi);
        public static float Tri(float p) { p -= (float)Math.Floor(p); return p < 0.5f ? 4f * p - 1f : 3f - 4f * p; }

        /// <summary>PolyBLEP band-limited sawtooth; phase in [0,1), dt = freq / sampleRate.</summary>
        public static float Saw(float p, float dt)
        {
            float v = 2f * p - 1f;
            return v - PolyBlep(p, dt);
        }

        /// <summary>PolyBLEP band-limited pulse.</summary>
        public static float Pulse(float p, float dt, float width)
        {
            float v = p < width ? 1f : -1f;
            v += PolyBlep(p, dt);
            float q = p - width; if (q < 0f) q += 1f;
            v -= PolyBlep(q, dt);
            return v;
        }

        private static float PolyBlep(float t, float dt)
        {
            if (dt <= 0f) return 0f;
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        /// <summary>Cheap tanh-like saturation, safe on the audio thread.</summary>
        public static float SoftClip(float x)
        {
            if (x > 3f) return 1f;
            if (x < -3f) return -1f;
            float x2 = x * x;
            return x * (27f + x2) / (27f + 9f * x2);
        }

        /// <summary>Untouched below 0.8, then bends smoothly to a ceiling of 1: a loud pop rounds off instead of
        /// clipping flat.</summary>
        public static float Limit(float x)
        {
            float m = Math.Abs(x);
            if (m <= 0.8f) return x;
            float y = 0.8f + 0.2f * SoftClip((m - 0.8f) / 0.2f);
            return x < 0f ? -y : y;
        }

        public static float Decay(float t, float tau) => (float)Math.Exp(-t / tau);

        /// <summary>Attack/decay envelope, attack linear, decay exponential.</summary>
        public static float AD(float t, float attack, float decayTau)
        {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            return (float)Math.Exp(-(t - attack) / decayTau);
        }

        /// <summary>Attack, hold, release envelope over a fixed note length.</summary>
        public static float AHR(float t, float attack, float length, float release)
        {
            if (t < 0f) return 0f;
            float a = attack > 0f ? Clamp01(t / attack) : 1f;
            if (t <= length) return a;
            float r = 1f - (t - length) / Math.Max(1e-4f, release);
            return r > 0f ? a * r : 0f;
        }

        public static float Peak(float[] b)
        {
            float p = 0f;
            for (int i = 0; i < b.Length; i++) { float a = Math.Abs(b[i]); if (a > p) p = a; }
            return p;
        }

        public static float Rms(float[] b)
        {
            if (b.Length == 0) return 0f;
            double s = 0;
            for (int i = 0; i < b.Length; i++) s += b[i] * b[i];
            return (float)Math.Sqrt(s / b.Length);
        }

        public static void Scale(float[] b, float g)
        {
            for (int i = 0; i < b.Length; i++) b[i] *= g;
        }

        public static void NormalizePeak(float[] b, float peak)
        {
            float p = Peak(b);
            if (p > 1e-6f) Scale(b, peak / p);
        }

        /// <summary>Removes DC with a one-pole high-pass. Loops are processed twice for a seamless seam.</summary>
        public static void RemoveDc(float[] b, bool loop, float sampleRate)
        {
            float r = 1f - TwoPi * 20f / sampleRate;
            float x1 = 0f, y1 = 0f;
            int passes = loop ? 2 : 1;
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < b.Length; i++)
                {
                    float x = b[i];
                    float y = x - x1 + r * y1;
                    x1 = x; y1 = y;
                    if (pass == passes - 1) b[i] = y;
                }
            }
            if (!loop)
            {
                double mean = 0;
                for (int i = 0; i < b.Length; i++) mean += b[i];
                mean /= Math.Max(1, b.Length);
                for (int i = 0; i < b.Length; i++) b[i] -= (float)mean;
            }
        }

        public static void FadeIn(float[] b, int n)
        {
            n = Math.Min(n, b.Length);
            for (int i = 0; i < n; i++) b[i] *= i / (float)n;
        }

        public static void FadeOut(float[] b, int n)
        {
            n = Math.Min(n, b.Length);
            for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= i / (float)n;
        }

        /// <summary>Adds src into dst starting at offset; wraps around when the destination is a loop.</summary>
        public static void Add(float[] dst, float[] src, int offset, float gain, bool wrap)
        {
            int n = dst.Length;
            for (int i = 0; i < src.Length; i++)
            {
                int j = offset + i;
                if (wrap) { j %= n; if (j < 0) j += n; }
                else if (j < 0 || j >= n) continue;
                dst[j] += src[i] * gain;
            }
        }

        /// <summary>Soft-knee limiter: anything above the knee is squashed with a tanh curve.</summary>
        public static void Limit(float[] b, float ceiling)
        {
            for (int i = 0; i < b.Length; i++)
            {
                float x = b[i] / ceiling;
                b[i] = ceiling * (Math.Abs(x) < 0.6f ? x : Math.Sign(x) * (0.6f + 0.4f * (float)Math.Tanh((Math.Abs(x) - 0.6f) / 0.4f)));
            }
        }

        public static void Drive(float[] b, float gain)
        {
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * gain);
        }

        /// <summary>
        /// Runs a stateful per-sample process over a buffer. For loops the process runs twice and the
        /// second pass is kept, so filter and reverb tails wrap seamlessly over the loop point.
        /// </summary>
        public static void Process(float[] b, bool loop, Func<float, float> f)
        {
            if (loop)
            {
                for (int i = 0; i < b.Length; i++) f(b[i]);
            }
            for (int i = 0; i < b.Length; i++) b[i] = f(b[i]);
        }

        public static float[] Seconds(float seconds, int sampleRate) => new float[Math.Max(1, (int)(seconds * sampleRate))];
    }

    /// <summary>RBJ biquad, transposed direct form II.</summary>
    public struct Biquad
    {
        private float _b0, _b1, _b2, _a1, _a2, _z1, _z2;

        public float Process(float x)
        {
            float y = _b0 * x + _z1;
            _z1 = _b1 * x - _a1 * y + _z2;
            _z2 = _b2 * x - _a2 * y;
            if (float.IsNaN(y) || float.IsInfinity(y)) { _z1 = _z2 = 0f; return 0f; }
            return y;
        }

        public void Reset() { _z1 = _z2 = 0f; }

        private void Set(float b0, float b1, float b2, float a0, float a1, float a2)
        {
            _b0 = b0 / a0; _b1 = b1 / a0; _b2 = b2 / a0; _a1 = a1 / a0; _a2 = a2 / a0;
        }

        private static void Prep(float sr, float f, float q, out float cos, out float alpha)
        {
            f = Dsp.Clamp(f, 10f, sr * 0.45f);
            float w0 = Dsp.TwoPi * f / sr;
            cos = (float)Math.Cos(w0);
            alpha = (float)Math.Sin(w0) / (2f * Math.Max(0.05f, q));
        }

        public void SetLowPass(float sr, float f, float q)
        {
            Prep(sr, f, q, out float c, out float a);
            Set((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a);
        }

        public void SetHighPass(float sr, float f, float q)
        {
            Prep(sr, f, q, out float c, out float a);
            Set((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a);
        }

        /// <summary>Band-pass with 0 dB peak gain.</summary>
        public void SetBandPass(float sr, float f, float q)
        {
            Prep(sr, f, q, out float c, out float a);
            Set(a, 0, -a, 1 + a, -2 * c, 1 - a);
        }

        public void SetPeak(float sr, float f, float q, float gainDb)
        {
            Prep(sr, f, q, out float c, out float a);
            float A = (float)Math.Pow(10, gainDb / 40.0);
            Set(1 + a * A, -2 * c, 1 - a * A, 1 + a / A, -2 * c, 1 - a / A);
        }

        public static Biquad LowPass(float sr, float f, float q = 0.707f) { var b = new Biquad(); b.SetLowPass(sr, f, q); return b; }
        public static Biquad HighPass(float sr, float f, float q = 0.707f) { var b = new Biquad(); b.SetHighPass(sr, f, q); return b; }
        public static Biquad BandPass(float sr, float f, float q) { var b = new Biquad(); b.SetBandPass(sr, f, q); return b; }
        public static Biquad Peak(float sr, float f, float q, float db) { var b = new Biquad(); b.SetPeak(sr, f, q, db); return b; }
    }

    /// <summary>One-pole low-pass, the cheapest smoother there is.</summary>
    public struct OnePole
    {
        private float _a, _z;
        public OnePole(float sr, float f) { _a = 1f - (float)Math.Exp(-Dsp.TwoPi * f / sr); _z = 0f; }
        public void SetCutoff(float sr, float f) { _a = 1f - (float)Math.Exp(-Dsp.TwoPi * Dsp.Clamp(f, 1f, sr * 0.49f) / sr); }
        public float Process(float x) { _z += _a * (x - _z); return _z; }
        public float Value => _z;
    }

    /// <summary>Small Schroeder reverb: four combs and two all-passes. Good enough for a spring tank or a room.</summary>
    public sealed class Reverb
    {
        private readonly float[][] _comb;
        private readonly int[] _combIdx;
        private readonly float[] _combLp;
        private readonly float[][] _ap;
        private readonly int[] _apIdx;
        private readonly float _feedback, _damp;

        public Reverb(float sr, float size, float feedback = 0.78f, float damp = 0.3f)
        {
            int[] combMs = { 297, 371, 411, 437 };
            int[] apMs = { 50, 17 };
            _comb = new float[4][]; _combIdx = new int[4]; _combLp = new float[4];
            for (int i = 0; i < 4; i++) _comb[i] = new float[Math.Max(8, (int)(combMs[i] * 0.1f * size * sr / 1000f))];
            _ap = new float[2][]; _apIdx = new int[2];
            for (int i = 0; i < 2; i++) _ap[i] = new float[Math.Max(8, (int)(apMs[i] * 0.1f * sr / 1000f))];
            _feedback = feedback;
            _damp = damp;
        }

        public float Process(float x)
        {
            float o = 0f;
            for (int i = 0; i < 4; i++)
            {
                var buf = _comb[i];
                int k = _combIdx[i];
                float y = buf[k];
                _combLp[i] = y * (1f - _damp) + _combLp[i] * _damp;
                buf[k] = x + _combLp[i] * _feedback;
                _combIdx[i] = (k + 1) % buf.Length;
                o += y;
            }
            o *= 0.25f;
            for (int i = 0; i < 2; i++)
            {
                var buf = _ap[i];
                int k = _apIdx[i];
                float b = buf[k];
                float y = -o + b;
                buf[k] = o + b * 0.5f;
                _apIdx[i] = (k + 1) % buf.Length;
                o = y;
            }
            return o;
        }
    }

    /// <summary>A delay line with feedback, for slap-back echo and tape echo.</summary>
    public sealed class Echo
    {
        private readonly float[] _buf;
        private int _i;
        private readonly float _fb;
        private OnePole _tone;

        public Echo(float sr, float seconds, float feedback, float toneHz = 2500f)
        {
            _buf = new float[Math.Max(1, (int)(seconds * sr))];
            _fb = feedback;
            _tone = new OnePole(sr, toneHz);
        }

        public float Process(float x)
        {
            float d = _buf[_i];
            _buf[_i] = x + _tone.Process(d) * _fb;
            _i = (_i + 1) % _buf.Length;
            return d;
        }
    }

    /// <summary>Karplus-Strong plucked string with all-pass tuning: twangy guitar, strums, harp.</summary>
    public static class Pluck
    {
        /// <param name="brightness">0 dull .. 1 bright (excitation colour).</param>
        /// <param name="sustain">feedback loss per period, 0.98 short .. 0.9995 long.</param>
        public static float[] Render(float sr, float freq, float seconds, float brightness, float sustain, ref AudioRand rng, float pickPosition = 0.2f)
        {
            int n = Math.Max(1, (int)(seconds * sr));
            var outp = new float[n];
            float delay = sr / Math.Max(20f, freq);
            int len = Math.Max(2, (int)Math.Floor(delay - 0.6f));
            float frac = delay - 0.5f - len;                 // what the all-pass must add (0.1 .. 1.1)
            float c = (1f - frac) / (1f + frac);
            var ring = new float[len];
            var lp = new OnePole(sr, 600f + 9000f * brightness);
            for (int i = 0; i < len; i++) ring[i] = lp.Process(rng.Signed());
            int pick = Math.Max(1, (int)(len * pickPosition));
            for (int i = len - 1; i >= pick; i--) ring[i] -= ring[i - pick] * 0.7f;
            float loss = Dsp.Clamp(sustain, 0.9f, 0.99995f);
            float lastR = 0f, apX1 = 0f, apY1 = 0f;
            int idx = 0;
            for (int i = 0; i < n; i++)
            {
                float r = ring[idx];
                float avg = 0.5f * (r + lastR) * loss;
                lastR = r;
                float ap = c * avg + apX1 - c * apY1;
                apX1 = avg; apY1 = ap;
                outp[i] = r;
                ring[idx] = ap;
                idx++; if (idx >= len) idx = 0;
            }
            int fade = Math.Min(n, (int)(0.01f * sr));
            for (int i = 0; i < fade; i++) outp[n - 1 - i] *= i / (float)fade;
            return outp;
        }
    }
}
