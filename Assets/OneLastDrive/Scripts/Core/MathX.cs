using System;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// Small maths helpers for the simulation. The simulation never touches UnityEngine,
    /// so it can run headless in tests; the view layer converts these types to Unity's.
    /// World axes match Unity: x right, y up, z forward. Yaw 0 faces +Z and positive yaw
    /// turns toward +X (clockwise seen from above), exactly like Unity's Euler Y.
    /// </summary>
    public static class MathX
    {
        public const float Pi = (float)Math.PI;
        public const float TwoPi = Pi * 2f;
        public const float Deg2Rad = Pi / 180f;
        public const float Rad2Deg = 180f / Pi;
        public const float Gravity = 9.81f;

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Math.Abs(b - a) < 1e-6f ? 0f : Clamp01((v - a) / (b - a));
        public static float Sign(float v) => v < 0f ? -1f : 1f;
        public static float Abs(float v) => v < 0f ? -v : v;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Exp(float v) => (float)Math.Exp(v);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float SmoothStep(float a, float b, float v)
        {
            float t = InverseLerp(a, b, v);
            return t * t * (3f - 2f * t);
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>Frame-rate independent exponential approach: fraction of the gap closed per second is 1 - e^-rate.</summary>
        public static float Damp(float current, float target, float rate, float dt) =>
            LerpUnclamped(target, current, (float)Math.Exp(-rate * dt));

        public static Vector2 Damp(Vector2 current, Vector2 target, float rate, float dt) =>
            Vector2.Lerp(target, current, (float)Math.Exp(-rate * dt));

        /// <summary>Wraps an angle in radians to (-pi, pi].</summary>
        public static float WrapAngle(float a)
        {
            while (a > Pi) a -= TwoPi;
            while (a <= -Pi) a += TwoPi;
            return a;
        }

        public static Vector2 Forward(float yaw) => new Vector2(Sin(yaw), Cos(yaw));
        public static Vector2 Right(float yaw) => new Vector2(Cos(yaw), -Sin(yaw));
        public static float YawOf(Vector2 dir) => Atan2(dir.X, dir.Y);

        public static Vector2 XZ(Vector3 v) => new Vector2(v.X, v.Z);
        public static Vector3 X0Z(Vector2 v, float y = 0f) => new Vector3(v.X, y, v.Y);

        public static Vector2 SafeNormalize(Vector2 v, Vector2 fallback)
        {
            float len = v.Length();
            return len > 1e-5f ? v / len : fallback;
        }

        /// <summary>2D cross product (z of the 3D cross).</summary>
        public static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        public static Vector2 ClampLength(Vector2 v, float max)
        {
            float l = v.Length();
            return l > max && l > 1e-6f ? v * (max / l) : v;
        }
    }

    /// <summary>Deterministic xorshift random generator, so a level plays the same from the same seed.</summary>
    public sealed class Rng
    {
        private uint _state;

        public Rng(int seed)
        {
            _state = (uint)seed * 2654435761u + 0x9E3779B9u;
            if (_state == 0) _state = 0xA341316Cu;
            for (int i = 0; i < 4; i++) NextUInt();
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float Value() => (NextUInt() >> 8) * (1f / 16777216f);
        public float Range(float min, float max) => min + (max - min) * Value();
        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        public bool Chance(float p) => Value() < p;
        public float Signed() => Value() * 2f - 1f;

        public Vector2 InsideCircle(float radius)
        {
            float a = Value() * MathX.TwoPi;
            float r = MathX.Sqrt(Value()) * radius;
            return new Vector2(MathX.Cos(a) * r, MathX.Sin(a) * r);
        }
    }

    /// <summary>Cheap smooth 1D value noise, used for terrain bumps and road wobble.</summary>
    public static class Noise
    {
        private static float Hash(int n, int seed)
        {
            unchecked
            {
                uint h = (uint)(n * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float Value1D(float x, int seed)
        {
            int i = (int)Math.Floor(x);
            float f = x - i;
            float u = f * f * (3f - 2f * f);
            return MathX.LerpUnclamped(Hash(i, seed), Hash(i + 1, seed), u) * 2f - 1f;
        }

        public static float Value2D(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx), uy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix + iy * 7919, seed), b = Hash(ix + 1 + iy * 7919, seed);
            float c = Hash(ix + (iy + 1) * 7919, seed), d = Hash(ix + 1 + (iy + 1) * 7919, seed);
            return MathX.LerpUnclamped(MathX.LerpUnclamped(a, b, ux), MathX.LerpUnclamped(c, d, ux), uy) * 2f - 1f;
        }

        public static float Fbm1D(float x, int seed, int octaves = 3)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Value1D(x * freq, seed + o * 31) * amp;
                freq *= 2f;
                amp *= 0.5f;
            }
            return sum;
        }
    }
}
