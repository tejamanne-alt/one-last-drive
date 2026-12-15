using System;
using System.Collections.Generic;
using OneLastDrive.Core;

namespace OneLastDrive.Game.Audio
{
    /// <summary>One syllable of a character's non-verbal "voice", scheduled while a line is on screen.</summary>
    public struct VoiceBlip
    {
        public float Time;    // seconds after the line starts
        public int Grain;     // which pre-rendered syllable
        public float Pitch;   // playback pitch multiplier
        public float Volume;
    }

    /// <summary>
    /// Formant-synthesized syllables, one small set per speaker: Cal low and dry, June high and quick,
    /// Kessler through a radio band-pass with crackle, a Rust Saint gravelly over a CB. No words,
    /// just the music of speech under the comic balloons.
    /// </summary>
    public static class VoiceLibrary
    {
        public const int Rate = 32000;
        public const int GrainsPerSpeaker = 8;

        // F1, F2, F3 for a, e, i, o, u (adult).
        private static readonly float[,] Formants =
        {
            { 730f, 1090f, 2440f }, { 530f, 1840f, 2480f }, { 300f, 2250f, 3000f }, { 570f, 840f, 2410f }, { 330f, 870f, 2240f },
        };

        public struct VoiceStyle
        {
            public float Pitch, FormantScale, Syllable, Gain, Breath;
            public bool RadioBand, Cb, Soft;
        }

        public static VoiceStyle Style(Speaker who)
        {
            switch (who)
            {
                case Speaker.June: return new VoiceStyle { Pitch = 255f, FormantScale = 1.22f, Syllable = 0.085f, Gain = 0.8f, Breath = 0.1f };
                case Speaker.Kessler: return new VoiceStyle { Pitch = 178f, FormantScale = 1.12f, Syllable = 0.1f, Gain = 0.75f, Breath = 0.05f, RadioBand = true };
                case Speaker.Saint: return new VoiceStyle { Pitch = 86f, FormantScale = 0.95f, Syllable = 0.13f, Gain = 0.85f, Breath = 0.2f, Cb = true };
                case Speaker.Bishop: return new VoiceStyle { Pitch = 98f, FormantScale = 0.97f, Syllable = 0.125f, Gain = 0.75f, Breath = 0.04f, RadioBand = true };   // low, unhurried
                case Speaker.Park: return new VoiceStyle { Pitch = 140f, FormantScale = 1.02f, Syllable = 0.11f, Gain = 0.7f, Breath = 0.06f, RadioBand = true };   // the boat, at the end
                case Speaker.Radio: return new VoiceStyle { Pitch = 120f, FormantScale = 1f, Syllable = 0.1f, Gain = 0.6f, Breath = 0.05f, RadioBand = true };
                case Speaker.Narrator: return new VoiceStyle { Pitch = 132f, FormantScale = 1.05f, Syllable = 0.12f, Gain = 0.45f, Breath = 0.08f, Soft = true };
                default: return new VoiceStyle { Pitch = 98f, FormantScale = 1f, Syllable = 0.12f, Gain = 0.9f, Breath = 0.06f };
            }
        }

        public static float[] RenderGrain(Speaker who, int index)
        {
            var st = Style(who);
            var rng = new AudioRand(500 + (int)who * 31 + index * 7);
            int vowel = index % 5;
            int consonant = (index * 3 + (int)who) % 4; // 0 none, 1 fricative, 2 plosive, 3 nasal
            float dur = st.Syllable * (0.8f + 0.4f * rng.Value());
            float pitch = st.Pitch * (0.94f + 0.12f * rng.Value());
            var b = Syllable(Rate, pitch, vowel, dur, st.FormantScale, ref rng, consonant, st.Breath, st.Cb ? 0.03f : 0.008f);
            if (st.RadioBand) RadioBand(b, Rate, ref rng, 380f, 2900f, true);
            if (st.Cb) { Dsp.Drive(b, 4f); RadioBand(b, Rate, ref rng, 320f, 2500f, true); }
            if (st.Soft)
            {
                var lp = Biquad.LowPass(Rate, 2600f, 0.7f);
                for (int i = 0; i < b.Length; i++) b[i] = lp.Process(b[i]);
            }
            Dsp.RemoveDc(b, false, Rate);
            Dsp.FadeOut(b, (int)(0.01f * Rate));
            Dsp.NormalizePeak(b, 0.85f * st.Gain);
            return b;
        }

        /// <summary>A glottal buzz through three formant filters, with an optional consonant onset.</summary>
        public static float[] Syllable(float sr, float pitch, int vowel, float dur, float formantScale, ref AudioRand rng,
            int consonant, float breath, float jitter)
        {
            int n = (int)((dur + 0.05f) * sr);
            var b = new float[n];
            vowel = ((vowel % 5) + 5) % 5;
            var f1 = Biquad.BandPass(sr, Formants[vowel, 0] * formantScale, 6f);
            var f2 = Biquad.BandPass(sr, Formants[vowel, 1] * formantScale, 9f);
            var f3 = Biquad.BandPass(sr, Math.Min(sr * 0.44f, Formants[vowel, 2] * formantScale), 12f);
            var tilt = new OnePole(sr, 1800f);
            var fric = Biquad.BandPass(sr, Math.Min(sr * 0.44f, 4200f * formantScale), 1.5f);
            float p = 0f;
            float onset = consonant == 0 ? 0f : (consonant == 1 ? 0.035f : (consonant == 2 ? 0.008f : 0.03f));
            for (int i = 0; i < n; i++)
            {
                float t = i / sr;
                float voicedT = t - onset;
                float s = 0f;
                if (voicedT >= 0f)
                {
                    float glide = 1.05f - 0.1f * Dsp.Clamp01(voicedT / dur);
                    float f = pitch * glide * (1f + jitter * rng.Signed());
                    float dt = f / sr;
                    p += dt; if (p >= 1f) p -= 1f;
                    float src = tilt.Process(Dsp.Saw(p, dt)) + rng.Signed() * breath;
                    s = f1.Process(src) * 1.0f + f2.Process(src) * 0.7f + f3.Process(src) * 0.35f;
                    if (consonant == 3 && voicedT < 0.03f) s *= 0.4f; // nasal onset: muffled
                    s *= Dsp.AHR(voicedT, 0.012f, dur, 0.04f) * 3f;
                }
                if (consonant == 1 && t < onset + 0.01f) s += fric.Process(rng.Signed()) * 0.5f * Dsp.AHR(t, 0.008f, onset, 0.01f);
                if (consonant == 2 && t < 0.006f) s += rng.Signed() * 0.6f * (1f - t / 0.006f);
                b[i] = s;
            }
            return b;
        }

        /// <summary>Telephone/radio band with a little crackle and saturation.</summary>
        public static void RadioBand(float[] b, float sr, ref AudioRand rng, float lo, float hi, bool crackle)
        {
            var hp = Biquad.HighPass(sr, lo, 0.8f);
            var hp2 = Biquad.HighPass(sr, lo, 0.8f);
            var lp = Biquad.LowPass(sr, hi, 0.8f);
            var lp2 = Biquad.LowPass(sr, hi, 0.8f);
            var pk = Biquad.Peak(sr, 1400f, 1.2f, 4f);
            for (int i = 0; i < b.Length; i++)
            {
                float x = lp2.Process(lp.Process(hp2.Process(hp.Process(b[i]))));
                x = pk.Process(x);
                if (crackle && rng.Chance(0.0015f)) x += rng.Signed() * 0.3f;
                b[i] = Dsp.SoftClip(x * 1.5f) * 0.8f;
            }
        }
    }

    /// <summary>Turns a line of dialogue into a rhythm of syllable blips.</summary>
    public static class VoiceScript
    {
        public static List<VoiceBlip> Build(Speaker who, string text, int seed)
        {
            var list = new List<VoiceBlip>();
            if (string.IsNullOrEmpty(text)) return list;
            var st = VoiceLibrary.Style(who);
            var rng = new AudioRand(seed);
            float t = 0.02f;
            float syl = st.Syllable;
            bool shout = text.IndexOf('!') >= 0 || IsMostlyUpper(text);
            float maxLen = Dsp.Clamp(text.Length * 0.06f, 0.35f, 6f);
            int letters = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool endOfWord = i == text.Length - 1 || !char.IsLetter(text[i + 1]);
                if (char.IsLetter(c)) letters++;
                if (endOfWord && letters > 0)
                {
                    int syllables = Math.Max(1, (int)Math.Round(letters / 2.4f));
                    for (int k = 0; k < syllables; k++)
                    {
                        float pitch = 1f + 0.07f * rng.Signed();
                        if (shout) pitch *= 1.1f;
                        list.Add(new VoiceBlip
                        {
                            Time = t,
                            Grain = rng.Range(0, VoiceLibrary.GrainsPerSpeaker),
                            Pitch = pitch,
                            Volume = (shout ? 1f : 0.8f) * (0.85f + 0.15f * rng.Value()),
                        });
                        t += syl * (0.85f + 0.3f * rng.Value());
                    }
                    t += syl * 0.6f;
                    letters = 0;
                }
                if (c == ',' || c == ';' || c == ':') t += 0.12f;
                else if (c == '.' || c == '?' || c == '!') t += 0.22f;
                if (t > maxLen) break;
            }
            // Questions rise at the end; statements fall a touch.
            if (list.Count > 0)
            {
                var last = list[list.Count - 1];
                last.Pitch *= text.TrimEnd().EndsWith("?") ? 1.18f : 0.93f;
                list[list.Count - 1] = last;
            }
            return list;
        }

        private static bool IsMostlyUpper(string s)
        {
            int up = 0, low = 0;
            foreach (char c in s) { if (char.IsUpper(c)) up++; else if (char.IsLower(c)) low++; }
            return up > 3 && up > low;
        }
    }
}
