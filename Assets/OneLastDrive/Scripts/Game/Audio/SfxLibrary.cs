using System;

namespace OneLastDrive.Game.Audio
{
    /// <summary>
    /// Renders every one-shot sound effect from scratch. Impacts are punchy and cartoonish rather
    /// than gory: thuds, bonks, metal and glass, never anything wet and anatomical.
    /// </summary>
    public static class SfxLibrary
    {
        public const int Rate = 32000;
        private const float Sr = Rate;

        /// <summary>Playback gain per kind, so the mix is balanced without re-rendering.</summary>
        public static float DefaultGain(SfxKind k)
        {
            switch (k)
            {
                case SfxKind.ZombieHit: return 0.55f;
                case SfxKind.ZombieSplat: return 0.5f;
                case SfxKind.Scrape: return 0.45f;
                case SfxKind.Skid: return 0.42f;
                case SfxKind.UiMove: return 0.35f;
                case SfxKind.UiConfirm:
                case SfxKind.UiBack: return 0.45f;
                case SfxKind.Caltrops: return 0.55f;
                case SfxKind.Horn: return 0.6f;
                case SfxKind.RadioStatic: return 0.4f;
                case SfxKind.Fence: return 0.5f;
                case SfxKind.ZombieGroan: return 0.6f;
                case SfxKind.ZombieSnarl: return 0.55f;
                case SfxKind.PanelBang: return 0.6f;
                case SfxKind.Explosion:
                case SfxKind.BigCrash: return 0.95f;
                default: return 0.75f;
            }
        }

        public static float[] Render(SfxKind kind)
        {
            var r = new AudioRand(1000 + (int)kind * 97);
            float[] b;
            switch (kind)
            {
                case SfxKind.ZombieHit:
                    b = Buf(0.35f);
                    Thud(b, 150f, 55f, 0.09f, 1f);
                    Noise(b, ref r, 60f, 900f, 0.001f, 0.03f, 0.45f);
                    Chirp(b, 640f, 360f, 0.08f, 0.35f, 0.006f); // the cartoon "bonk"
                    Click(b, 0f, 0.4f);
                    break;
                // The dead are heard (owner, 29 Nov 2026: "They are just moving silently"): a low groan that sinks as
                // it goes, a short rough snarl, and a fist on a car panel. Voices, not gore.
                case SfxKind.ZombieGroan:
                    b = Buf(1.7f);
                    Throat(b, ref r, 96f, 72f, 1.45f, 0.18f, 0.6f, 0.22f, Uh);
                    break;
                case SfxKind.ZombieSnarl:
                    b = Buf(0.75f);
                    Throat(b, ref r, 150f, 112f, 0.55f, 0.03f, 0.9f, 0.5f, Ah);
                    break;
                case SfxKind.PanelBang:
                    b = Buf(0.5f);
                    Thud(b, 125f, 60f, 0.07f, 1f);
                    Metal(b, 205f, new[] { 1f, 1.47f, 2.09f, 2.63f, 3.51f }, 0.07f, 0.26f, 0.003f);   // a dull panel, not a bell
                    Noise(b, ref r, 250f, 2600f, 0.0008f, 0.018f, 0.3f);
                    break;
                case SfxKind.ZombieSplat:
                    b = Buf(0.5f);
                    Thud(b, 95f, 45f, 0.12f, 0.7f);
                    Noise(b, ref r, 150f, 1200f, 0.004f, 0.09f, 0.7f);
                    for (int i = 0; i < 5; i++) Chirp(b, r.Range(250f, 380f), r.Range(700f, 1100f), 0.045f, 0.22f, r.Range(0.02f, 0.26f));
                    break;
                case SfxKind.BloaterPop:
                    b = Buf(0.9f);
                    Thud(b, 120f, 35f, 0.25f, 1f);
                    Noise(b, ref r, 400f, 9000f, 0.0005f, 0.045f, 0.9f);
                    Noise(b, ref r, 60f, 600f, 0.01f, 0.3f, 0.35f);
                    for (int i = 0; i < 9; i++) Chirp(b, r.Range(200f, 320f), r.Range(600f, 1300f), 0.05f, 0.2f, r.Range(0.03f, 0.55f));
                    break;
                case SfxKind.Crash:
                    b = Buf(0.75f);
                    Thud(b, 130f, 50f, 0.12f, 0.9f);
                    Noise(b, ref r, 300f, 4200f, 0.001f, 0.14f, 0.8f);
                    Metal(b, 180f, new[] { 1f, 1.47f, 2.09f, 2.56f, 3.91f, 5.3f }, 0.22f, 0.45f, 0f);
                    Debris(b, ref r, 6, 0.05f, 0.5f, 0.12f);
                    break;
                case SfxKind.BigCrash:
                    b = Buf(1.4f);
                    Thud(b, 100f, 33f, 0.26f, 1.2f);
                    Noise(b, ref r, 200f, 4500f, 0.001f, 0.32f, 0.9f);
                    Metal(b, 120f, new[] { 1f, 1.38f, 2.11f, 2.73f, 3.6f, 4.9f }, 0.45f, 0.5f, 0f);
                    Thud(b, 110f, 45f, 0.15f, 0.7f, 0.12f);
                    Metal(b, 205f, new[] { 1f, 1.6f, 2.4f, 3.3f }, 0.3f, 0.3f, 0.12f);
                    Debris(b, ref r, 12, 0.1f, 1.1f, 0.12f);
                    break;
                case SfxKind.Scrape:
                    b = Buf(0.9f);
                    Scrape(b, ref r);
                    break;
                case SfxKind.Skid:
                    b = Buf(1.1f);
                    Skid(b, ref r);
                    break;
                case SfxKind.MetalClank:
                    b = Buf(0.6f);
                    Metal(b, 310f, new[] { 1f, 1.59f, 2.14f, 2.98f, 4.1f }, 0.28f, 1f, 0f);
                    Thud(b, 160f, 90f, 0.05f, 0.4f);
                    Click(b, 0f, 0.5f);
                    break;
                case SfxKind.GlassCrack:
                    b = Buf(0.5f);
                    for (int i = 0; i < 28; i++) Tick(b, ref r, r.Range(0f, 0.16f) * (i < 6 ? 0.2f : 1f), r.Range(0.25f, 0.6f));
                    Noise(b, ref r, 3000f, 12000f, 0.0005f, 0.06f, 0.35f);
                    for (int i = 0; i < 4; i++) Ping(b, r.Range(3200f, 5200f), r.Range(0f, 0.12f), 0.03f, 0.18f);
                    break;
                case SfxKind.Pickup:
                    b = Buf(0.4f);
                    Tone(b, 880f, 0f, 0.09f, 0.45f, true);
                    Tone(b, 1320f, 0.07f, 0.22f, 0.5f, true);
                    break;
                case SfxKind.Fuel:
                    b = Buf(0.8f);
                    for (int i = 0; i < 3; i++) Chirp(b, 170f + i * 25f, 420f + i * 40f, 0.09f, 0.6f, i * 0.16f);
                    Noise(b, ref r, 80f, 700f, 0.02f, 0.2f, 0.25f);
                    Tone(b, 1046f, 0.5f, 0.2f, 0.25f, true);
                    break;
                case SfxKind.Scrap:
                    b = Buf(0.55f);
                    float[] times = { 0f, 0.05f, 0.11f, 0.17f, 0.26f };
                    foreach (float t in times) Metal(b, r.Range(900f, 2000f), new[] { 1f, 2.4f, 3.9f }, 0.07f, 0.35f, t);
                    Metal(b, 300f, new[] { 1f, 1.7f, 2.6f }, 0.1f, 0.4f, 0f);
                    break;
                case SfxKind.Part:
                    b = Buf(0.65f);
                    for (int i = 0; i < 6; i++) Tick(b, ref r, i * 0.03f, 0.6f);
                    Tone(b, 660f, 0.2f, 0.15f, 0.35f, true);
                    Tone(b, 990f, 0.3f, 0.25f, 0.4f, true);
                    break;
                case SfxKind.OilSlick:
                    b = Buf(0.75f);
                    SweptNoise(b, ref r, 3200f, 380f, 0.002f, 0.28f, 0.9f);
                    Thud(b, 210f, 80f, 0.1f, 0.3f);
                    for (int i = 0; i < 4; i++) Chirp(b, r.Range(700f, 900f), r.Range(250f, 350f), 0.06f, 0.2f, r.Range(0.05f, 0.35f));
                    break;
                case SfxKind.Caltrops:
                    b = Buf(0.85f);
                    for (int i = 0; i < 16; i++)
                    {
                        float t = r.Range(0f, 0.62f);
                        Metal(b, r.Range(2600f, 5200f), new[] { 1f, 1.8f }, 0.03f, 0.45f * (1f - t), t);
                    }
                    break;
                case SfxKind.Smoke:
                    b = Buf(1.4f);
                    Noise(b, ref r, 1500f, 7000f, 0.02f, 0.5f, 0.9f);
                    Noise(b, ref r, 60f, 400f, 0.03f, 0.3f, 0.35f);
                    break;
                case SfxKind.Harpoon:
                    b = Buf(0.8f);
                    SweptNoise(b, ref r, 700f, 5200f, 0.002f, 0.06f, 0.8f, true);
                    Metal(b, 520f, new[] { 1f, 1.5f, 2.2f }, 0.06f, 0.5f, 0.06f);
                    {
                        var rr = new AudioRand(77);
                        var tw = Pluck.Render(Sr, 98f, 0.7f, 0.8f, 0.993f, ref rr, 0.1f);
                        Dsp.Add(b, tw, (int)(0.05f * Sr), 0.55f, false);
                    }
                    break;
                case SfxKind.BoostStart:
                    b = Buf(1.0f);
                    SweptNoise(b, ref r, 400f, 6000f, 0.05f, 0.35f, 0.8f, true);
                    Noise(b, ref r, 3000f, 12000f, 0.05f, 0.55f, 0.35f);
                    Chirp(b, 280f, 880f, 0.5f, 0.2f, 0.02f, true);
                    Thud(b, 90f, 45f, 0.1f, 0.5f);
                    break;
                case SfxKind.Hook:
                    b = Buf(0.95f);
                    for (int i = 0; i < 10; i++) Metal(b, r.Range(700f, 1150f), new[] { 1f, 1.62f, 2.7f }, 0.04f, 0.3f, i * 0.04f + r.Range(0f, 0.015f));
                    SweptNoise(b, ref r, 300f, 900f, 0.08f, 0.18f, 0.35f);
                    Metal(b, 160f, new[] { 1f, 1.43f, 2.2f, 3.1f }, 0.3f, 0.9f, 0.45f);
                    Thud(b, 120f, 50f, 0.12f, 0.6f, 0.45f);
                    break;
                case SfxKind.Explosion:
                    b = Buf(1.9f);
                    Thud(b, 85f, 24f, 0.6f, 1.2f);
                    SweptNoise(b, ref r, 2200f, 280f, 0.002f, 0.5f, 1f);
                    Noise(b, ref r, 800f, 12000f, 0.0005f, 0.02f, 0.7f);
                    for (int i = 0; i < 30; i++) Tick(b, ref r, r.Range(0.05f, 1.3f), r.Range(0.05f, 0.25f));
                    break;
                case SfxKind.Barrel:
                    b = Buf(0.75f);
                    Metal(b, 140f, new[] { 1f, 1.5f, 2.33f, 3.2f }, 0.32f, 0.9f, 0f);
                    Thud(b, 115f, 60f, 0.09f, 0.6f);
                    break;
                case SfxKind.Fence:
                    b = Buf(0.5f);
                    Noise(b, ref r, 900f, 3800f, 0.0005f, 0.03f, 0.9f);
                    foreach (float f in new[] { 420f, 690f, 1130f }) Ping(b, f, 0f, 0.06f, 0.35f);
                    for (int i = 0; i < 8; i++) Tick(b, ref r, r.Range(0.01f, 0.2f), 0.3f);
                    break;
                case SfxKind.Landing:
                    b = Buf(0.55f);
                    Thud(b, 95f, 40f, 0.12f, 1f);
                    Noise(b, ref r, 40f, 400f, 0.002f, 0.05f, 0.4f);
                    Creak(b, 160f, 120f, 0.04f, 0.3f, 0.2f);
                    break;
                case SfxKind.Checkpoint:
                    b = Buf(1.0f);
                    Bell(b, 72, 0f, 0.5f); Bell(b, 76, 0.09f, 0.5f); Bell(b, 79, 0.18f, 0.5f); Bell(b, 84, 0.27f, 0.6f);
                    break;
                case SfxKind.Fail:
                    b = Buf(1.4f);
                    Tone(b, Dsp.MidiHz(64), 0f, 0.32f, 0.4f, false);
                    Tone(b, Dsp.MidiHz(61), 0.25f, 0.32f, 0.4f, false);
                    Tone(b, Dsp.MidiHz(57), 0.5f, 0.8f, 0.45f, false);
                    Tone(b, Dsp.MidiHz(45), 0.5f, 0.85f, 0.3f, false);
                    break;
                case SfxKind.BondUp:
                    b = Buf(1.5f);
                    {
                        int[] notes = { 60, 64, 67, 71, 76 };
                        for (int i = 0; i < notes.Length; i++)
                        {
                            var ep = Instruments.EPiano(Sr, notes[i], 0.6f, 0.7f);
                            Dsp.Add(b, ep, (int)((i < 4 ? i * 0.08f : 0.4f) * Sr), 0.5f, false);
                        }
                    }
                    break;
                case SfxKind.CameraShutter:
                    b = Buf(0.3f);
                    Tick(b, ref r, 0f, 1f);
                    Tick(b, ref r, 0.085f, 0.8f);
                    Whirr(b, 0.012f, 0.07f, 0.25f);
                    break;
                case SfxKind.RadioStatic:
                    b = Buf(0.6f);
                    Static(b, ref r);
                    break;
                case SfxKind.UiMove:
                    b = Buf(0.07f);
                    Ping(b, 1400f, 0f, 0.015f, 0.6f);
                    break;
                case SfxKind.UiConfirm:
                    b = Buf(0.2f);
                    Tone(b, 880f, 0f, 0.06f, 0.5f, true);
                    Tone(b, 1320f, 0.06f, 0.11f, 0.5f, true);
                    break;
                case SfxKind.UiBack:
                    b = Buf(0.2f);
                    Tone(b, 880f, 0f, 0.06f, 0.5f, true);
                    Tone(b, 587f, 0.06f, 0.11f, 0.5f, true);
                    break;
                case SfxKind.HoodPop:
                    b = Buf(0.65f);
                    Metal(b, 220f, new[] { 1f, 1.52f, 2.3f }, 0.14f, 0.8f, 0f);
                    Click(b, 0f, 0.6f);
                    Creak(b, 900f, 760f, 0.02f, 0.4f, 0.15f);
                    break;
                case SfxKind.EngineStart:
                    b = Buf(1.5f);
                    Starter(b, ref r);
                    break;
                case SfxKind.Horn:
                    b = Buf(0.65f);
                    Horn(b);
                    break;
                default:
                    b = Buf(0.1f);
                    break;
            }
            Finish(b);
            return b;
        }

        // ------------------------------------------------------------------ building blocks

        private static float[] Buf(float seconds) => Dsp.Seconds(seconds, Rate);

        private static void Finish(float[] b)
        {
            Dsp.RemoveDc(b, false, Sr);
            Dsp.FadeIn(b, (int)(0.0008f * Sr));
            Dsp.FadeOut(b, (int)(0.012f * Sr));
            Dsp.NormalizePeak(b, 0.89f);
        }

        /// <summary>Sine with a falling pitch: the body of every impact.</summary>
        private static void Thud(float[] b, float f0, float f1, float tau, float gain, float start = 0f)
        {
            int s0 = (int)(start * Sr);
            float phase = 0f;
            for (int i = s0; i < b.Length; i++)
            {
                float t = (i - s0) / Sr;
                float f = f1 + (f0 - f1) * Dsp.Decay(t, tau * 0.35f);
                phase += f / Sr;
                b[i] += Dsp.SoftClip(Dsp.Sine(phase) * 1.3f) * Dsp.AD(t, 0.002f, tau) * gain;
            }
        }

        private static void Noise(float[] b, ref AudioRand r, float hp, float lp, float attack, float tau, float gain, float start = 0f)
        {
            var h = Biquad.HighPass(Sr, hp, 0.7f);
            var l = Biquad.LowPass(Sr, Math.Min(lp, Sr * 0.45f), 0.7f);
            int s0 = (int)(start * Sr);
            for (int i = s0; i < b.Length; i++)
            {
                float t = (i - s0) / Sr;
                b[i] += l.Process(h.Process(r.Signed())) * Dsp.AD(t, attack, tau) * gain;
            }
        }

        private static void SweptNoise(float[] b, ref AudioRand r, float f0, float f1, float attack, float tau, float gain, bool bandPass = false)
        {
            var f = new Biquad();
            float len = b.Length / Sr;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                if ((i & 15) == 0)
                {
                    float k = Dsp.Clamp01(t / Math.Max(0.01f, Math.Min(len, tau * 2f)));
                    float fc = f0 * (float)Math.Pow(f1 / f0, k);
                    if (bandPass) f.SetBandPass(Sr, fc, 1.5f); else f.SetLowPass(Sr, fc, 0.9f);
                }
                b[i] += f.Process(r.Signed()) * Dsp.AD(t, attack, tau) * gain * (bandPass ? 2f : 1f);
            }
        }

        /// <summary>Inharmonic partials: car panels, barrels, chains, bells of junk.</summary>
        private static void Metal(float[] b, float baseF, float[] ratios, float tau, float gain, float start)
        {
            int s0 = (int)(start * Sr);
            for (int k = 0; k < ratios.Length; k++)
            {
                float f = baseF * ratios[k];
                if (f > Sr * 0.45f) continue;
                float a = gain / (1f + k * 0.6f);
                float tk = tau / (1f + k * 0.35f);
                float ph = k * 0.13f;
                for (int i = s0; i < b.Length; i++)
                {
                    float t = (i - s0) / Sr;
                    float env = Dsp.AD(t, 0.0008f, tk);
                    if (env < 0.0005f && t > 0.01f) break;
                    b[i] += (float)Math.Sin(Dsp.TwoPi * (f * t + ph)) * env * a;
                }
            }
        }

        private static void Ping(float[] b, float f, float start, float tau, float gain)
        {
            int s0 = (int)(start * Sr);
            for (int i = s0; i < b.Length; i++)
            {
                float t = (i - s0) / Sr;
                float env = Dsp.AD(t, 0.0005f, tau);
                if (env < 0.0005f && t > 0.01f) break;
                b[i] += (float)Math.Sin(Dsp.TwoPi * f * t) * env * gain;
            }
        }

        private static void Chirp(float[] b, float f0, float f1, float dur, float gain, float start, bool saw = false)
        {
            int s0 = (int)(start * Sr), n = (int)(dur * Sr);
            float phase = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)n;
                float f = f0 * (float)Math.Pow(f1 / f0, t);
                phase += f / Sr;
                if (phase >= 1f) phase -= 1f;
                float w = saw ? Dsp.Saw(phase, f / Sr) * 0.6f : Dsp.Sine(phase);
                b[s0 + i] += w * (float)Math.Sin(Math.PI * t) * gain;
            }
        }

        private static void Tone(float[] b, float f, float start, float dur, float gain, bool bright)
        {
            int s0 = (int)(start * Sr), n = (int)((dur + 0.1f) * Sr);
            float p = 0f;
            var lp = Biquad.LowPass(Sr, bright ? 6000f : 2000f, 0.7f);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / Sr;
                p += f / Sr; if (p >= 1f) p -= 1f;
                float w = bright ? Dsp.Pulse(p, f / Sr, 0.5f) * 0.4f + Dsp.Sine(p) * 0.6f : Dsp.Saw(p, f / Sr) * 0.5f + Dsp.Sine(p) * 0.5f;
                b[s0 + i] += lp.Process(w) * Dsp.AHR(t, 0.004f, dur, 0.08f) * Dsp.Decay(t, dur * 1.5f + 0.05f) * gain;
            }
        }

        private static void Bell(float[] b, int midi, float start, float gain)
        {
            var g = Instruments.Glock(Sr, midi, 0.9f);
            Dsp.Add(b, g, (int)(start * Sr), gain * 1.4f, false);
        }

        private static void Click(float[] b, float at, float gain)
        {
            int s0 = (int)(at * Sr);
            for (int i = 0; i < 40 && s0 + i < b.Length; i++) b[s0 + i] += (i % 2 == 0 ? 1f : -1f) * gain * (1f - i / 40f);
        }

        private static void Tick(float[] b, ref AudioRand r, float at, float gain)
        {
            int s0 = (int)(at * Sr), n = (int)(0.0015f * Sr);
            var hp = Biquad.HighPass(Sr, 2500f, 0.7f);
            for (int i = 0; i < n * 3 && s0 + i < b.Length; i++)
                b[s0 + i] += hp.Process(r.Signed()) * gain * Dsp.Decay(i / Sr, 0.0015f);
        }

        private static void Debris(float[] b, ref AudioRand r, int count, float from, float to, float gain)
        {
            for (int i = 0; i < count; i++)
            {
                float t = r.Range(from, to);
                Metal(b, r.Range(1200f, 3200f), new[] { 1f, 1.9f }, 0.03f, gain * (1f - (t - from) / (to - from + 0.01f) * 0.6f), t);
            }
        }

        // Formants (centre Hz, Q, gain) of an open, slack throat: "uh" for the groan, "ah" for the snarl, set lower than
        // a living voice's.
        private static readonly float[] Uh = { 520f, 5f, 1f, 940f, 6f, 0.55f, 2300f, 8f, 0.22f };
        private static readonly float[] Ah = { 700f, 4.5f, 1f, 1100f, 5f, 0.6f, 2450f, 7f, 0.28f };

        /// <summary>
        /// A throat with no one behind it: a buzz at a pitch sliding from f0 to f1, with a growl an octave down (rough,
        /// 0..1), unsteady pitch, and breath (0..1), through the vowel's formants. Swells, then dies away.
        /// </summary>
        private static void Throat(float[] b, ref AudioRand r, float f0, float f1, float dur, float attack, float rough, float breath, float[] vowel)
        {
            int bands = vowel.Length / 3;
            var fs = new Biquad[bands];
            for (int k = 0; k < bands; k++) fs[k] = Biquad.BandPass(Sr, vowel[k * 3], vowel[k * 3 + 1]);
            var air = Biquad.LowPass(Sr, 3200f, 0.7f);
            float p1 = r.Value() * 6.3f, p2 = r.Value() * 6.3f;
            float phase = 0f, sub = 0f, jitter = 0f;
            int step = (int)(0.03f * Sr);
            int n = Math.Min(b.Length, (int)((dur + 0.2f) * Sr));
            for (int i = 0; i < n; i++)
            {
                float t = i / Sr;
                float k01 = Dsp.Clamp01(t / dur);
                // Unsteady: a slow wobble and a random drift, re-aimed every 30 ms.
                if (i % step == 0) jitter = r.Signed();
                float wobble = 0.05f * (float)(Math.Sin(Dsp.TwoPi * 4.7f * t + p1) * 0.6 + Math.Sin(Dsp.TwoPi * 7.9f * t + p2) * 0.4);
                float f = (f0 + (f1 - f0) * k01) * (1f + (wobble + jitter * 0.03f) * (0.5f + rough));
                phase += f / Sr; if (phase >= 1f) phase -= 1f;
                sub += 0.5f * f / Sr; if (sub >= 1f) sub -= 1f;
                float buzz = Dsp.Saw(phase, f / Sr) + rough * 0.7f * Dsp.Saw(sub, 0.5f * f / Sr);
                float x = buzz * (1f - breath * 0.5f) + r.Signed() * breath * 1.4f;
                float y = 0f;
                for (int j = 0; j < bands; j++) y += fs[j].Process(x) * vowel[j * 3 + 2];
                float env = Dsp.AHR(t, attack, dur - 0.22f, 0.22f) * (0.75f + 0.25f * (float)Math.Sin(Math.PI * k01));
                b[i] += Dsp.SoftClip(air.Process(y) * 2.2f) * env;
            }
        }

        private static void Creak(float[] b, float f0, float f1, float tau, float gain, float start)
        {
            int s0 = (int)(start * Sr);
            float p = 0f;
            var lp = Biquad.LowPass(Sr, 1800f, 1.5f);
            for (int i = s0; i < b.Length; i++)
            {
                float t = (i - s0) / Sr;
                float env = Dsp.AD(t, 0.02f, tau * 3f);
                if (env < 0.001f && t > 0.05f) break;
                float f = Dsp.Lerp(f0, f1, Dsp.Clamp01(t / (tau * 6f))) * (1f + 0.04f * Dsp.Sine(31f * t));
                p += f / Sr; if (p >= 1f) p -= 1f;
                b[i] += lp.Process(Dsp.Pulse(p, f / Sr, 0.15f)) * env * gain;
            }
        }

        private static void Whirr(float[] b, float start, float dur, float gain)
        {
            int s0 = (int)(start * Sr), n = (int)(dur * Sr);
            float p = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                p += 70f / Sr; if (p >= 1f) p -= 1f;
                b[s0 + i] += Dsp.Pulse(p, 70f / Sr, 0.3f) * gain * (float)Math.Sin(Math.PI * i / n);
            }
        }

        private static void Scrape(float[] b, ref AudioRand r)
        {
            var bp1 = Biquad.BandPass(Sr, 900f, 6f);
            var bp2 = Biquad.BandPass(Sr, 1700f, 8f);
            var bp3 = Biquad.BandPass(Sr, 2600f, 9f);
            float rasp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                if (i % (int)(Sr / 32f) == 0) rasp = r.Range(0.4f, 1f);
                float n = r.Signed();
                float s = bp1.Process(n) * 1.2f + bp2.Process(n) + bp3.Process(n) * 0.8f;
                b[i] += s * 2.5f * rasp * Dsp.AHR(t, 0.03f, 0.7f, 0.15f);
            }
        }

        /// <summary>
        /// Tyres sliding sideways: a rubber squeal (a wavering tone near 1.1 kHz with its harmonics, stuttering as the tread
        /// grips and lets go) over a hiss of grit. For the start of a drift (owner, 30 Nov 2026: "great for drifting").
        /// </summary>
        private static void Skid(float[] b, ref AudioRand r)
        {
            var hiss = Biquad.BandPass(Sr, 3200f, 1.5f);
            float phase = 0f, grip = 1f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                if (i % (int)(Sr / 40f) == 0) grip = r.Range(0.65f, 1f);
                float f = 1080f + 70f * MathF.Sin(2f * MathF.PI * 7f * t) + 25f * MathF.Sin(2f * MathF.PI * 19f * t) - 120f * t;
                phase += 2f * MathF.PI * f / Sr;
                float tone = MathF.Sin(phase) + 0.45f * MathF.Sin(2f * phase + 0.6f) + 0.2f * MathF.Sin(3f * phase + 1.3f);
                float env = Dsp.AHR(t, 0.04f, 0.7f, 0.3f);
                b[i] += (tone * 0.32f * grip + hiss.Process(r.Signed()) * 0.5f) * env;
            }
        }

        private static void Static(float[] b, ref AudioRand r)
        {
            var bp = new Biquad();
            float p = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                if ((i & 31) == 0) bp.SetBandPass(Sr, 1000f + 2200f * Dsp.Sine(1.3f * t) * Dsp.Sine(1.3f * t), 0.8f);
                float crackle = r.Chance(0.004f) ? r.Signed() * 3f : 0f;
                float f = 2000f - 1400f * t / 0.6f;
                p += f / Sr; if (p >= 1f) p -= 1f;
                b[i] += (bp.Process(r.Signed()) * 1.2f + crackle * 0.3f + Dsp.Sine(p) * 0.08f) * Dsp.AHR(t, 0.01f, 0.5f, 0.09f);
            }
        }

        private static void Starter(float[] b, ref AudioRand r)
        {
            var lp = Biquad.LowPass(Sr, 900f, 1f);
            float p = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                float s = 0f;
                if (t < 0.75f)
                {
                    // Cranking: a whirring starter motor with compression pulses.
                    float crank = 0.55f + 0.45f * Math.Max(0f, Dsp.Sine(6.5f * t));
                    p += (55f + 10f * Dsp.Sine(6.5f * t)) / Sr; if (p >= 1f) p -= 1f;
                    s = (Dsp.Pulse(p, 60f / Sr, 0.3f) * 0.5f + r.Signed() * 0.25f) * crank * 0.6f;
                }
                else
                {
                    // Catch: a few firing pulses settling to idle.
                    float tt = t - 0.75f;
                    float f = 38f + 30f * Dsp.Decay(tt, 0.15f);
                    p += f / Sr; if (p >= 1f) p -= 1f;
                    s = Dsp.SoftClip(Dsp.Saw(p, f / Sr) * 2.2f) * Dsp.AD(tt, 0.01f, 0.35f) * 0.9f;
                }
                b[i] += lp.Process(s);
            }
        }

        private static void Horn(float[] b)
        {
            float p1 = 0f, p2 = 0f;
            var lp = Biquad.LowPass(Sr, 2400f, 1.2f);
            var pk = Biquad.Peak(Sr, 1100f, 2f, 6f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / Sr;
                p1 += 352f / Sr; if (p1 >= 1f) p1 -= 1f;
                p2 += 441f / Sr; if (p2 >= 1f) p2 -= 1f;
                float s = Dsp.Pulse(p1, 352f / Sr, 0.45f) + Dsp.Pulse(p2, 441f / Sr, 0.45f);
                b[i] += pk.Process(lp.Process(s * 0.4f)) * Dsp.AHR(t, 0.012f, 0.5f, 0.06f);
            }
        }
    }
}
