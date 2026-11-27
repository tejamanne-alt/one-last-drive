using System;

namespace OneLastDrive.Game.Audio
{
    /// <summary>
    /// Note renderers for the score and the radio stations. Each returns a short buffer that the
    /// sequencer drops onto a loop. Plain C#, deterministic, worker-thread safe.
    /// </summary>
    public static class Instruments
    {
        public static float[] Kick(float sr, float tune = 1f, float punch = 1f)
        {
            var b = Dsp.Seconds(0.45f, (int)sr);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float f = (45f + 115f * Dsp.Decay(t, 0.035f)) * tune;
                phase += f / sr;
                float body = Dsp.Sine(phase) * Dsp.Decay(t, 0.2f);
                float click = (t < 0.004f ? 1f - t / 0.004f : 0f) * 0.5f * punch;
                b[i] = Dsp.SoftClip((body + click) * 1.6f);
            }
            return b;
        }

        public static float[] Snare(float sr, ref AudioRand rng, float tone = 190f, float noiseAmt = 1f)
        {
            var b = Dsp.Seconds(0.32f, (int)sr);
            var hp = Biquad.HighPass(sr, 1400f, 0.7f);
            var bp = Biquad.BandPass(sr, 4200f, 0.8f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float body = (Dsp.Sine(tone * t) * 0.7f + Dsp.Sine(tone * 1.72f * t) * 0.3f) * Dsp.Decay(t, 0.055f);
                float n = rng.Signed();
                float noise = (hp.Process(n) * 0.8f + bp.Process(n) * 0.5f) * Dsp.Decay(t, 0.11f) * noiseAmt;
                b[i] = Dsp.SoftClip((body * 0.8f + noise) * 1.4f);
            }
            return b;
        }

        public static float[] Hat(float sr, ref AudioRand rng, bool open)
        {
            var b = Dsp.Seconds(open ? 0.4f : 0.08f, (int)sr);
            var hp = Biquad.HighPass(sr, Math.Min(7000f, sr * 0.33f), 0.8f);
            float tau = open ? 0.14f : 0.022f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float metal = Math.Sign(Dsp.Sine(t * 3150f)) * 0.3f + Math.Sign(Dsp.Sine(t * 4560f)) * 0.3f;
                b[i] = hp.Process(rng.Signed() + metal) * Dsp.Decay(t, tau) * 0.7f;
            }
            return b;
        }

        public static float[] Crash(float sr, ref AudioRand rng)
        {
            var b = Dsp.Seconds(1.9f, (int)sr);
            var hp = Biquad.HighPass(sr, Math.Min(4500f, sr * 0.3f), 0.6f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float metal = Math.Sign(Dsp.Sine(t * 2870f)) * 0.25f + Math.Sign(Dsp.Sine(t * 4130f)) * 0.2f;
                b[i] = hp.Process(rng.Signed() + metal) * (Dsp.Decay(t, 0.6f) * 0.6f + Dsp.Decay(t, 0.04f) * 0.5f);
            }
            return b;
        }

        public static float[] Tom(float sr, float freq)
        {
            var b = Dsp.Seconds(0.5f, (int)sr);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                phase += freq * (1f + 0.6f * Dsp.Decay(t, 0.04f)) / sr;
                b[i] = Dsp.SoftClip(Dsp.Sine(phase) * Dsp.Decay(t, 0.2f) * 1.4f);
            }
            return b;
        }

        public static float[] Brush(float sr, ref AudioRand rng, float length = 0.18f)
        {
            var b = Dsp.Seconds(length + 0.05f, (int)sr);
            var bp = Biquad.BandPass(sr, 3200f, 0.6f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                b[i] = bp.Process(rng.Signed()) * Dsp.AD(t, 0.012f, length * 0.45f) * 1.2f;
            }
            return b;
        }

        public static float[] Shaker(float sr, ref AudioRand rng)
        {
            var b = Dsp.Seconds(0.09f, (int)sr);
            var hp = Biquad.HighPass(sr, 5000f, 0.7f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                b[i] = hp.Process(rng.Signed()) * Dsp.AD(t, 0.01f, 0.025f) * 0.6f;
            }
            return b;
        }

        /// <summary>Clean saw power chord (root, fifth, octave). Distortion is applied over the whole guitar layer.</summary>
        public static float[] PowerChord(float sr, float rootMidi, float seconds, bool muted, ref AudioRand rng)
        {
            float len = muted ? 0.11f : seconds;
            var b = Dsp.Seconds(len + 0.08f, (int)sr);
            float[] notes = { rootMidi, rootMidi + 7f, rootMidi + 12f };
            float[] det = { -0.07f, 0.06f };
            var phases = new float[notes.Length * det.Length];
            for (int k = 0; k < phases.Length; k++) phases[k] = rng.Value();
            var lp = Biquad.LowPass(sr, muted ? 1200f : 3600f, 0.8f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float s = 0f;
                int k = 0;
                for (int n = 0; n < notes.Length; n++)
                {
                    for (int d = 0; d < det.Length; d++, k++)
                    {
                        float f = Dsp.MidiHz(notes[n] + det[d]);
                        float dt = f / sr;
                        phases[k] += dt; if (phases[k] >= 1f) phases[k] -= 1f;
                        s += Dsp.Saw(phases[k], dt) * (n == 2 ? 0.6f : 1f);
                    }
                }
                float env = muted ? Dsp.AD(t, 0.002f, 0.045f) : Dsp.AHR(t, 0.004f, len, 0.06f) * (0.55f + 0.45f * Dsp.Decay(t, 0.5f));
                b[i] = lp.Process(s * 0.18f * env);
            }
            return b;
        }

        /// <summary>Detuned saw pad with slow attack and a fixed low-pass.</summary>
        public static float[] Pad(float sr, float[] midis, float seconds, float cutoff, float attack = 0.35f, float release = 0.7f)
        {
            var b = Dsp.Seconds(seconds + release + 0.05f, (int)sr);
            float[] det = { -0.09f, 0f, 0.08f };
            int voices = midis.Length * det.Length;
            var phases = new float[voices];
            var rng = new AudioRand((int)(midis[0] * 7 + seconds * 13));
            for (int k = 0; k < voices; k++) phases[k] = rng.Value();
            var lp = Biquad.LowPass(sr, cutoff, 0.9f);
            var lp2 = Biquad.LowPass(sr, cutoff * 1.4f, 0.7f);
            float gain = 0.5f / voices;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float s = 0f;
                int k = 0;
                for (int n = 0; n < midis.Length; n++)
                    for (int d = 0; d < det.Length; d++, k++)
                    {
                        float f = Dsp.MidiHz(midis[n] + det[d]);
                        float dt = f / sr;
                        phases[k] += dt; if (phases[k] >= 1f) phases[k] -= 1f;
                        s += Dsp.Saw(phases[k], dt);
                    }
                b[i] = lp2.Process(lp.Process(s * gain)) * Dsp.AHR(t, attack, seconds, release);
            }
            return b;
        }

        public static float[] Bass(float sr, float midi, float seconds, float cutoff = 500f, bool pick = false)
        {
            var b = Dsp.Seconds(seconds + 0.06f, (int)sr);
            float f = Dsp.MidiHz(midi), dt = f / sr;
            float p = 0f, ps = 0f;
            var lp = Biquad.LowPass(sr, cutoff, 1.1f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                p += dt; if (p >= 1f) p -= 1f;
                ps += dt; if (ps >= 1f) ps -= 1f;
                float s = Dsp.Saw(p, dt) * 0.5f + Dsp.Sine(ps) * 0.7f;
                float env = Dsp.AHR(t, 0.004f, seconds, 0.04f) * (pick ? 0.6f + 0.4f * Dsp.Decay(t, 0.12f) : 0.8f + 0.2f * Dsp.Decay(t, 0.2f));
                b[i] = lp.Process(s) * env * 0.6f;
            }
            return b;
        }

        /// <summary>Two-operator FM electric piano.</summary>
        public static float[] EPiano(float sr, float midi, float seconds, float velocity = 1f)
        {
            var b = Dsp.Seconds(seconds + 0.5f, (int)sr);
            float f = Dsp.MidiHz(midi);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float index = (1.6f * Dsp.Decay(t, 0.25f) + 0.25f) * velocity;
                float mod = (float)Math.Sin(Dsp.TwoPi * f * t);
                float car = (float)Math.Sin(Dsp.TwoPi * f * t + index * mod);
                float tine = 14f * f < sr * 0.45f ? (float)Math.Sin(Dsp.TwoPi * 14f * f * t) * 0.07f * Dsp.Decay(t, 0.04f) : 0f;
                float env = Dsp.Decay(t, 1.1f) * Dsp.AHR(t, 0.002f, seconds, 0.35f);
                b[i] = (car + tine) * env * 0.35f * velocity;
            }
            return b;
        }

        public static float[] Brass(float sr, float midi, float seconds)
        {
            var b = Dsp.Seconds(seconds + 0.15f, (int)sr);
            float f = Dsp.MidiHz(midi);
            float p1 = 0f, p2 = 0.37f;
            var lp = new Biquad();
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float vib = t > 0.2f ? 1f + 0.004f * Dsp.Sine(5.2f * t) : 1f;
                float d1 = f * vib / sr, d2 = f * 1.004f * vib / sr;
                p1 += d1; if (p1 >= 1f) p1 -= 1f;
                p2 += d2; if (p2 >= 1f) p2 -= 1f;
                if ((i & 31) == 0) lp.SetLowPass(sr, 700f + 2600f * Dsp.AD(t, 0.05f, 0.22f) + 500f, 1.2f);
                float s = (Dsp.Saw(p1, d1) + Dsp.Saw(p2, d2)) * 0.5f;
                b[i] = lp.Process(s) * Dsp.AHR(t, 0.035f, seconds, 0.12f) * 0.5f;
            }
            return b;
        }

        public static float[] Lead(float sr, float midi, float seconds, float vibrato = 1f, float cutoff = 2600f)
        {
            var b = Dsp.Seconds(seconds + 0.1f, (int)sr);
            float f = Dsp.MidiHz(midi);
            float p = 0f;
            var lp = Biquad.LowPass(sr, cutoff, 1f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float vib = 1f + (t > 0.15f ? 0.006f * vibrato * Dsp.Sine(5.5f * t) : 0f);
                float dt = f * vib / sr;
                p += dt; if (p >= 1f) p -= 1f;
                float pw = 0.32f + 0.1f * Dsp.Sine(0.9f * t);
                b[i] = lp.Process(Dsp.Pulse(p, dt, pw)) * Dsp.AHR(t, 0.008f, seconds, 0.07f) * 0.35f;
            }
            return b;
        }

        /// <summary>Glockenspiel / music box: three inharmonic sine partials.</summary>
        public static float[] Glock(float sr, float midi, float length = 1.6f)
        {
            var b = Dsp.Seconds(length, (int)sr);
            float f = Dsp.MidiHz(midi);
            float[] ratio = { 1f, 2.76f, 5.4f };
            float[] amp = { 1f, 0.35f, 0.15f };
            float[] tau = { 0.6f, 0.22f, 0.08f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float s = 0f;
                for (int k = 0; k < 3; k++)
                    if (f * ratio[k] < sr * 0.45f) s += (float)Math.Sin(Dsp.TwoPi * f * ratio[k] * t) * amp[k] * Dsp.Decay(t, tau[k]);
                b[i] = s * 0.4f * Math.Min(1f, t / 0.002f);
            }
            Dsp.FadeOut(b, (int)(0.05f * sr));
            return b;
        }

        /// <summary>Pedal steel: a swelling, vibrato-rich tone that slides into the note.</summary>
        public static float[] Steel(float sr, float midi, float fromMidi, float seconds)
        {
            var b = Dsp.Seconds(seconds + 0.35f, (int)sr);
            float p = 0f;
            var lp = Biquad.LowPass(sr, 2200f, 0.8f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / sr;
                float glide = Dsp.SmoothStep(0f, 0.16f, t);
                float m = Dsp.Lerp(fromMidi, midi, glide) + (t > 0.25f ? 0.12f * Dsp.Sine(5.8f * t) : 0f);
                float f = Dsp.MidiHz(m);
                p += f / sr; if (p >= 1f) p -= 1f;
                float s = Dsp.Sine(p) + 0.3f * Dsp.Tri(p * 2f) + 0.12f * Dsp.Sine(p * 3f);
                b[i] = lp.Process(s) * Dsp.AHR(t, 0.09f, seconds, 0.3f) * 0.32f;
            }
            return b;
        }

        /// <summary>Twangy electric guitar note (Karplus-Strong with a bright pick).</summary>
        public static float[] Twang(float sr, float midi, float seconds, ref AudioRand rng, float sustain = 0.996f)
        {
            var b = Pluck.Render(sr, Dsp.MidiHz(midi), seconds, 0.92f, sustain, ref rng, 0.12f);
            for (int i = 0; i < b.Length; i++) b[i] *= 0.55f;
            return b;
        }

        /// <summary>Acoustic strum: the chord's notes plucked a few milliseconds apart.</summary>
        public static float[] Strum(float sr, float[] midis, float seconds, ref AudioRand rng, bool down = true, float spreadMs = 14f)
        {
            var b = Dsp.Seconds(seconds + 0.1f, (int)sr);
            for (int n = 0; n < midis.Length; n++)
            {
                int idx = down ? n : midis.Length - 1 - n;
                var note = Pluck.Render(sr, Dsp.MidiHz(midis[idx]), seconds, 0.6f, 0.994f, ref rng, 0.25f);
                Dsp.Add(b, note, (int)(n * spreadMs * 0.001f * sr), 0.28f, false);
            }
            return b;
        }
    }
}
