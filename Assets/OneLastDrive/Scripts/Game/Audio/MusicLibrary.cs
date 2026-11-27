using System;
using OneLastDrive.Core;

namespace OneLastDrive.Game.Audio
{
    /// <summary>A loop being composed: notes land on beats and wrap around the end, so the loop is seamless.</summary>
    public sealed class Seq
    {
        public readonly float Sr, Bpm;
        public readonly int Bars;
        public readonly float[] Buf;

        public Seq(float sr, float bpm, int bars)
        {
            Sr = sr; Bpm = bpm; Bars = bars;
            Buf = new float[(int)Math.Round(bars * 4 * 60.0 / bpm * sr)];
        }

        public float BeatSec => 60f / Bpm;
        public int At(float beat) => (int)Math.Round(beat * 60.0 / Bpm * Sr);
        public void Put(float beat, float[] note, float gain) => Dsp.Add(Buf, note, At(beat), gain, true);

        /// <summary>Calls f(beat, char) for every non-'.' character of a 16-step-per-bar pattern.</summary>
        public void Steps(int bar, string pattern, Action<float, char> f)
        {
            float step = 4f / pattern.Length;
            for (int i = 0; i < pattern.Length; i++)
                if (pattern[i] != '.' && pattern[i] != ' ') f(bar * 4 + i * step, pattern[i]);
        }

        /// <summary>Runs a stateful effect so its tail wraps over the loop point.</summary>
        public void Fx(Func<float, float> f) => Dsp.Process(Buf, true, f);
    }

    /// <summary>
    /// The score and the car radio, composed in code. Every melody here is original. Battle and Boss
    /// cues are three synchronized layers (drums, distorted guitar, synth score) that the director
    /// crossfades by intensity, as the design doc asks: intensity rising with threat.
    /// </summary>
    public static class MusicLibrary
    {
        public const int Rate = 22050;
        private const float Sr = Rate;

        public static int LayerCount(MusicMode m)
        {
            switch (m)
            {
                case MusicMode.None: return 0;
                case MusicMode.Battle:
                case MusicMode.Boss: return 3;
                default: return 1;
            }
        }

        public static float[] RenderLayer(MusicMode m, int layer)
        {
            float[] b;
            switch (m)
            {
                case MusicMode.Title: b = Title(); break;
                case MusicMode.Battle: b = layer == 0 ? BattleDrums() : (layer == 1 ? BattleGuitar() : BattleScore()); break;
                case MusicMode.Boss: b = layer == 0 ? BossDrums() : (layer == 1 ? BossGuitar() : BossScore()); break;
                case MusicMode.Leisure: b = Leisure(); break;
                case MusicMode.SafeStop: b = SafeStop(); break;
                case MusicMode.Cutscene: b = Cutscene(); break;
                case MusicMode.Ending: b = Ending(); break;
                default: b = new float[Rate]; break;
            }
            return b;
        }

        private static float[] Done(Seq s, float peak)
        {
            Dsp.RemoveDc(s.Buf, true, Sr);
            Dsp.Limit(s.Buf, 1f);
            Dsp.NormalizePeak(s.Buf, peak);
            return s.Buf;
        }

        // ================================================================== Battle: E minor, 140 BPM, 8 bars

        private static readonly float[] BattleRoots = { 40, 40, 36, 38, 40, 40, 43, 35 };

        private static float[] BattleDrums()
        {
            var s = new Seq(Sr, 140, 8);
            var r = new AudioRand(11);
            var kick = Instruments.Kick(Sr);
            var snare = Instruments.Snare(Sr, ref r);
            var hatC = Instruments.Hat(Sr, ref r, false);
            var hatO = Instruments.Hat(Sr, ref r, true);
            var crash = Instruments.Crash(Sr, ref r);
            for (int bar = 0; bar < 8; bar++)
            {
                bool fill = bar == 7;
                s.Steps(bar, fill ? "x..x..x.x......." : "x..x..x.x..x..x.", (b, c) => s.Put(b, kick, 0.9f));
                s.Steps(bar, fill ? "....x...x.xxxxxx" : "....x.......x...", (b, c) => s.Put(b, snare, fill && b % 4 > 2f ? 0.55f : 0.7f));
                s.Steps(bar, "x.x.x.x.x.x.x.x.", (b, c) => s.Put(b, hatC, (b % 1f) < 0.01f ? 0.35f : 0.25f));
                if (bar % 2 == 1 && !fill) s.Put(bar * 4 + 3.5f, hatO, 0.25f);
                if (bar == 0 || bar == 4) s.Put(bar * 4, crash, 0.35f);
                if (fill) { s.Put(31f, Instruments.Tom(Sr, 140f), 0.6f); s.Put(31.5f, Instruments.Tom(Sr, 100f), 0.6f); }
            }
            return Done(s, 0.55f);
        }

        private static float[] BattleGuitar()
        {
            var s = new Seq(Sr, 140, 8);
            var r = new AudioRand(12);
            string[] pats =
            {
                "O..x.xx.x.xx.x.x", "x.xxx.xxO.....x.", "O..x.xx.x.xx.x.x", "O...O...O..xO...",
                "O..x.xx.x.xx.x.x", "x.xxx.xxO.....x.", "O..O..O.O..O..x.", "O.......O.O.O.O.",
            };
            for (int bar = 0; bar < 8; bar++)
            {
                float root = BattleRoots[bar];
                s.Steps(bar, pats[bar], (b, c) =>
                {
                    bool open = c == 'O';
                    var ch = Instruments.PowerChord(Sr, root, open ? s.BeatSec * 0.9f : 0.1f, !open, ref r);
                    s.Put(b, ch, open ? 1f : 0.85f);
                });
            }
            Cab(s, 5f);
            return Done(s, 0.5f);
        }

        /// <summary>Distortion and a speaker-cabinet curve over the whole guitar layer.</summary>
        private static void Cab(Seq s, float drive)
        {
            var hp = Biquad.HighPass(Sr, 85f, 0.7f);
            var lp = Biquad.LowPass(Sr, 3300f, 0.9f);
            var lp2 = Biquad.LowPass(Sr, 5000f, 0.7f);
            var pk = Biquad.Peak(Sr, 1150f, 1.1f, 4f);
            var scoop = Biquad.Peak(Sr, 420f, 1f, -3f);
            var pre = Biquad.HighPass(Sr, 140f, 0.7f);
            s.Fx(x => lp2.Process(lp.Process(pk.Process(scoop.Process(hp.Process(Dsp.SoftClip(pre.Process(x) * drive)))))));
        }

        private static float[] BattleScore()
        {
            var s = new Seq(Sr, 140, 8);
            float[][] chords =
            {
                new float[] { 52, 55, 59 }, new float[] { 52, 55, 59 }, new float[] { 48, 52, 55 }, new float[] { 50, 54, 57 },
                new float[] { 52, 55, 59 }, new float[] { 52, 55, 59 }, new float[] { 55, 59, 62 }, new float[] { 47, 51, 54 },
            };
            for (int bar = 0; bar < 8; bar++)
                s.Put(bar * 4, Instruments.Pad(Sr, chords[bar], s.BeatSec * 4f, 1500f, 0.25f, 0.4f), 0.8f);
            // Counter-melody over the first half, arpeggios over the second.
            (float beat, float midi, float len)[] line =
            {
                (0, 76, 4), (4, 74, 2), (6, 71, 2), (8, 72, 4), (12, 74, 2), (14, 78, 2),
            };
            foreach (var n in line) s.Put(n.beat, Instruments.Lead(Sr, n.midi, n.len * s.BeatSec * 0.95f, 1f, 2400f), 0.55f);
            int[] arp = { 0, 1, 2, 1 };
            for (int bar = 4; bar < 8; bar++)
                for (int st = 0; st < 16; st++)
                {
                    float midi = chords[bar][arp[st % 4]] + 12f + (st >= 8 ? 12f : 0f) * ((bar % 2 == 1) ? 1f : 0f);
                    s.Put(bar * 4 + st * 0.25f, Instruments.Lead(Sr, midi, s.BeatSec * 0.2f, 0f, 3200f), 0.35f);
                }
            var rv = new Reverb(Sr, 1.2f, 0.75f, 0.4f);
            s.Fx(x => x + rv.Process(x) * 0.25f);
            return Done(s, 0.42f);
        }

        // ================================================================== Boss: D minor, 152 BPM, heavier

        private static readonly float[] BossRoots = { 38, 38, 41, 36, 38, 38, 34, 33 };

        private static float[] BossDrums()
        {
            var s = new Seq(Sr, 152, 8);
            var r = new AudioRand(21);
            var kick = Instruments.Kick(Sr, 0.95f, 1.2f);
            var snare = Instruments.Snare(Sr, ref r, 175f, 1.2f);
            var hatC = Instruments.Hat(Sr, ref r, false);
            var crash = Instruments.Crash(Sr, ref r);
            for (int bar = 0; bar < 8; bar++)
            {
                bool fill = bar == 7;
                s.Steps(bar, fill ? "xxxxxxxx........" : "x.xxx.xxx.xxx.xx", (b, c) => s.Put(b, kick, 0.75f));
                s.Steps(bar, fill ? "....x...xxxxxxxx" : "....x.......x...", (b, c) => s.Put(b, snare, 0.75f));
                s.Steps(bar, "x.x.x.x.x.x.x.x.", (b, c) => s.Put(b, hatC, 0.22f));
                if (bar == 0 || bar == 4) s.Put(bar * 4, crash, 0.4f);
                if (bar % 2 == 1) s.Put(bar * 4 + 2, crash, 0.18f);
            }
            s.Put(30f, Instruments.Tom(Sr, 160f), 0.5f);
            s.Put(30.5f, Instruments.Tom(Sr, 120f), 0.5f);
            s.Put(31f, Instruments.Tom(Sr, 90f), 0.6f);
            return Done(s, 0.58f);
        }

        private static float[] BossGuitar()
        {
            var s = new Seq(Sr, 152, 8);
            var r = new AudioRand(22);
            string[] pats =
            {
                "xxx.xxx.xx.xO...", "xxx.xxx.O...x.x.", "O..xxx.xO..xxx.x", "O...xx.xO...x.xx",
                "xxx.xxx.xx.xO...", "xxx.xxx.O...x.x.", "O..O..O.O..O.xxx", "O...O...O.O.OOOO",
            };
            for (int bar = 0; bar < 8; bar++)
            {
                float root = BossRoots[bar];
                s.Steps(bar, pats[bar], (b, c) =>
                {
                    bool open = c == 'O';
                    var ch = Instruments.PowerChord(Sr, root, open ? s.BeatSec * 0.9f : 0.1f, !open, ref r);
                    s.Put(b, ch, open ? 1f : 0.9f);
                });
            }
            Cab(s, 7f);
            return Done(s, 0.5f);
        }

        private static float[] BossScore()
        {
            var s = new Seq(Sr, 152, 8);
            float[][] chords =
            {
                new float[] { 62, 65, 69 }, new float[] { 62, 65, 69 }, new float[] { 65, 69, 72 }, new float[] { 60, 64, 67 },
                new float[] { 62, 65, 69 }, new float[] { 62, 65, 69 }, new float[] { 58, 62, 65 }, new float[] { 57, 61, 64 },
            };
            // Low drone and brass stabs.
            for (int bar = 0; bar < 8; bar++)
            {
                s.Put(bar * 4, Instruments.Pad(Sr, new[] { chords[bar][0] - 24f, chords[bar][0] - 12f }, s.BeatSec * 4f, 600f, 0.2f, 0.4f), 0.7f);
                foreach (float beat in new[] { 0f, 1.5f })
                    foreach (float n in chords[bar]) s.Put(bar * 4 + beat, Instruments.Brass(Sr, n - 12f, s.BeatSec * 0.6f), 0.35f);
            }
            // The war-rig's motif: a grinding neighbour-note figure that climbs.
            (float beat, float midi, float len)[] motif =
            {
                (16, 74, 1), (17, 76, 1), (18, 77, 1), (19, 76, 1), (20, 74, 2), (22, 69, 2),
                (24, 70, 1), (25, 72, 1), (26, 74, 1), (27, 72, 1), (28, 69, 2), (30, 73, 2),
            };
            foreach (var n in motif) s.Put(n.beat, Instruments.Brass(Sr, n.midi, n.len * s.BeatSec * 0.92f), 0.6f);
            var rv = new Reverb(Sr, 1.1f, 0.72f, 0.45f);
            s.Fx(x => x + rv.Process(x) * 0.2f);
            return Done(s, 0.42f);
        }

        // ================================================================== Title: lonely twang, E minor, 84 BPM

        private static float[] Title()
        {
            var s = new Seq(Sr, 84, 8);
            var r = new AudioRand(31);
            float[][] pads =
            {
                new float[] { 40, 47, 52 }, new float[] { 40, 47, 52 }, new float[] { 38, 45, 50 }, new float[] { 40, 47, 52 },
                new float[] { 43, 50, 55 }, new float[] { 40, 47, 52 }, new float[] { 45, 52, 57 }, new float[] { 40, 47, 52 },
            };
            var padSeq = new Seq(Sr, 84, 8);
            for (int bar = 0; bar < 8; bar++)
                padSeq.Put(bar * 4, Instruments.Pad(Sr, pads[bar], padSeq.BeatSec * 4f, 650f, 1.0f, 1.2f), 0.6f);

            (float beat, float midi, float len)[] tune =
            {
                (0, 64, 1.5f), (1.5f, 67, 0.5f), (2, 69, 2),
                (4, 71, 1), (5, 69, 1), (6, 67, 1), (7, 64, 1),
                (8, 62, 1.5f), (9.5f, 64, 0.5f), (10, 67, 2),
                (12, 64, 4),
                (16, 64, 1.5f), (17.5f, 67, 0.5f), (18, 71, 2),
                (20, 74, 1), (21, 72, 1), (22, 71, 1), (23, 67, 1),
                (24, 69, 2), (26, 67, 1), (27, 64, 1),
                (28, 64, 3), (31, 52, 1),
            };
            var g = new Seq(Sr, 84, 8);
            foreach (var n in tune) g.Put(n.beat, Instruments.Twang(Sr, n.midi, n.len * g.BeatSec + 0.6f, ref r, 0.997f), 0.9f);
            // Tremolo, slap echo and a spring tank.
            int tremN = 0;
            var echo = new Echo(Sr, 60f / 84f * 0.75f, 0.35f, 2200f);
            var spring = new Reverb(Sr, 0.8f, 0.8f, 0.25f);
            g.Fx(x =>
            {
                float t = (tremN++ % g.Buf.Length) / Sr;
                float trem = 1f - 0.3f * (0.5f + 0.5f * Dsp.Sine(5.5f * t));
                float y = x * trem;
                y += echo.Process(y) * 0.4f;
                return y + spring.Process(y) * 0.35f;
            });
            for (int i = 0; i < s.Buf.Length; i++) s.Buf[i] = padSeq.Buf[i] * 0.7f + g.Buf[i];
            // A breath of wind across the plains.
            var wind = Wind(s.Buf.Length, 41, 500f);
            for (int i = 0; i < s.Buf.Length; i++) s.Buf[i] += wind[i] * 0.05f;
            return Done(s, 0.6f);
        }

        // ================================================================== Leisure: night pad, A major, 72 BPM

        private static float[] Leisure()
        {
            var s = new Seq(Sr, 72, 4);
            float[][] chords =
            {
                new float[] { 57, 61, 64, 68 }, new float[] { 54, 57, 61, 64 }, new float[] { 50, 54, 57, 61 }, new float[] { 52, 56, 59, 61 },
            };
            for (int bar = 0; bar < 4; bar++) s.Put(bar * 4, Instruments.Pad(Sr, chords[bar], s.BeatSec * 4f, 900f, 0.9f, 1.4f), 0.7f);
            (float beat, float midi)[] stars = { (2, 76), (4, 73), (6.5f, 78), (9, 71), (10.5f, 73), (13, 68), (14, 71) };
            foreach (var n in stars) s.Put(n.beat, Instruments.Glock(Sr, n.midi, 2f), 0.35f);
            var rv = new Reverb(Sr, 1.5f, 0.82f, 0.35f);
            s.Fx(x => x + rv.Process(x) * 0.45f);
            return Done(s, 0.5f);
        }

        // ================================================================== Safe stop: jukebox, G major, 92 BPM

        private static float[] SafeStop()
        {
            var s = new Seq(Sr, 92, 4);
            var r = new AudioRand(51);
            float[][] chords =
            {
                new float[] { 55, 59, 62, 66 }, new float[] { 52, 55, 59, 62 }, new float[] { 57, 60, 64, 67 }, new float[] { 50, 54, 57, 60 },
            };
            int[][] walk = { new[] { 43, 47, 50, 47 }, new[] { 40, 43, 47, 43 }, new[] { 45, 48, 52, 48 }, new[] { 38, 42, 45, 48 } };
            var kick = Instruments.Kick(Sr, 1.1f, 0.4f);
            for (int bar = 0; bar < 4; bar++)
            {
                foreach (float beat in new[] { 0f, 1.5f, 3f })
                    foreach (float n in chords[bar]) s.Put(bar * 4 + beat, Instruments.EPiano(Sr, n, s.BeatSec * 0.9f, 0.7f), 0.3f);
                for (int q = 0; q < 4; q++) s.Put(bar * 4 + q, Instruments.Bass(Sr, walk[bar][q], s.BeatSec * 0.85f, 420f, true), 0.6f);
                s.Put(bar * 4, kick, 0.4f);
                s.Put(bar * 4 + 2, kick, 0.3f);
                s.Put(bar * 4 + 1, Instruments.Brush(Sr, ref r), 0.5f);
                s.Put(bar * 4 + 3, Instruments.Brush(Sr, ref r), 0.5f);
                for (int e = 0; e < 8; e++) s.Put(bar * 4 + e * 0.5f, Instruments.Shaker(Sr, ref r), e % 2 == 0 ? 0.25f : 0.15f);
            }
            var rv = new Reverb(Sr, 0.7f, 0.7f, 0.5f);
            s.Fx(x => x + rv.Process(x) * 0.18f);
            return Done(s, 0.5f);
        }

        // ================================================================== Cutscene: music box over a pad, 76 BPM

        private static float[] Cutscene()
        {
            var s = new Seq(Sr, 76, 4);
            float[][] chords = { new float[] { 57, 60, 64 }, new float[] { 53, 57, 60 }, new float[] { 55, 60, 64 }, new float[] { 55, 59, 62 } };
            for (int bar = 0; bar < 4; bar++) s.Put(bar * 4, Instruments.Pad(Sr, chords[bar], s.BeatSec * 4f, 800f, 0.6f, 1f), 0.6f);
            (float beat, float midi)[] box =
            {
                (0, 76), (1, 72), (2, 69), (4, 77), (5, 76), (6, 72), (8, 79), (9.5f, 76), (10, 72), (12, 74), (14, 71),
            };
            foreach (var n in box) s.Put(n.beat, Instruments.Glock(Sr, n.midi, 1.4f), 0.45f);
            var rv = new Reverb(Sr, 1.2f, 0.78f, 0.4f);
            s.Fx(x => x + rv.Process(x) * 0.35f);
            return Done(s, 0.5f);
        }

        // ================================================================== Ending: sunrise, D major, 80 BPM

        private static float[] Ending()
        {
            var s = new Seq(Sr, 80, 4);
            var r = new AudioRand(71);
            float[][] chords =
            {
                new float[] { 50, 54, 57, 62 }, new float[] { 49, 52, 57, 61 }, new float[] { 47, 50, 54, 59 }, new float[] { 47, 50, 55, 59 },
            };
            for (int bar = 0; bar < 4; bar++) s.Put(bar * 4, Instruments.Pad(Sr, chords[bar], s.BeatSec * 4f, 1100f, 0.7f, 1f), 0.6f);
            (float beat, float midi, float len)[] tune =
            {
                (0, 66, 1), (1, 69, 1), (2, 74, 2), (4, 73, 1), (5, 71, 1), (6, 69, 2),
                (8, 71, 1), (9, 74, 1), (10, 78, 2), (12, 76, 1.5f), (13.5f, 74, 0.5f), (14, 74, 2),
            };
            var g = new Seq(Sr, 80, 4);
            foreach (var n in tune) g.Put(n.beat, Instruments.Twang(Sr, n.midi, n.len * g.BeatSec + 0.5f, ref r, 0.997f), 0.8f);
            var echo = new Echo(Sr, 60f / 80f * 0.5f, 0.3f, 2400f);
            var rv = new Reverb(Sr, 1f, 0.78f, 0.3f);
            g.Fx(x => { float y = x + echo.Process(x) * 0.35f; return y + rv.Process(y) * 0.3f; });
            var kick = Instruments.Kick(Sr, 1.1f, 0.3f);
            for (int bar = 0; bar < 4; bar++)
            {
                s.Put(bar * 4, kick, 0.35f);
                s.Put(bar * 4 + 2, Instruments.Brush(Sr, ref r, 0.3f), 0.4f);
            }
            for (int i = 0; i < s.Buf.Length; i++) s.Buf[i] += g.Buf[i];
            return Done(s, 0.55f);
        }

        // ================================================================== The car radio

        /// <summary>One looping broadcast per station, already squeezed through a car speaker.</summary>
        public static float[] RenderRadio(int station)
        {
            float[] b;
            switch (station)
            {
                case 0: b = Country(); break;
                case 1: b = Soul(); break;
                case 2: b = Surf(); break;
                default: b = Talk(); break;
            }
            var r = new AudioRand(900 + station);
            var hp = Biquad.HighPass(Sr, 260f, 0.8f);
            var lp = Biquad.LowPass(Sr, 4200f, 0.8f);
            var pk = Biquad.Peak(Sr, 1600f, 1f, 3f);
            Dsp.Process(b, true, x => Dsp.SoftClip(pk.Process(lp.Process(hp.Process(x))) * 1.6f) * 0.8f + r.Signed() * 0.004f);
            Dsp.RemoveDc(b, true, Sr);
            Dsp.NormalizePeak(b, 0.6f);
            return b;
        }

        private static float[] Country()
        {
            var s = new Seq(Sr, 124, 8);
            var r = new AudioRand(81);
            float[][] chords =
            {
                new float[] { 55, 59, 62, 67 }, new float[] { 55, 59, 62, 67 }, new float[] { 55, 60, 64, 67 }, new float[] { 55, 59, 62, 67 },
                new float[] { 54, 57, 62, 66 }, new float[] { 55, 60, 64, 67 }, new float[] { 55, 59, 62, 67 }, new float[] { 54, 57, 62, 66 },
            };
            float[] roots = { 43, 43, 48, 43, 50, 48, 43, 50 };
            var kick = Instruments.Kick(Sr, 1.1f, 0.5f);
            for (int bar = 0; bar < 8; bar++)
            {
                // Boom-chick: bass on 1 and 3 (root, then fifth), strums on 2 and 4.
                s.Put(bar * 4, Instruments.Bass(Sr, roots[bar], s.BeatSec * 0.9f, 600f, true), 0.7f);
                s.Put(bar * 4 + 2, Instruments.Bass(Sr, roots[bar] + 7, s.BeatSec * 0.9f, 600f, true), 0.65f);
                s.Put(bar * 4 + 1, Instruments.Strum(Sr, chords[bar], s.BeatSec * 0.8f, ref r, true), 0.8f);
                s.Put(bar * 4 + 3, Instruments.Strum(Sr, chords[bar], s.BeatSec * 0.8f, ref r, false), 0.7f);
                s.Put(bar * 4, kick, 0.35f);
                s.Put(bar * 4 + 2, kick, 0.3f);
                for (int e = 0; e < 8; e++) s.Put(bar * 4 + e * 0.5f, Instruments.Brush(Sr, ref r, 0.1f), e % 2 == 1 ? 0.35f : 0.2f);
            }
            (float beat, float midi, float from, float len)[] steel =
            {
                (0, 71, 69, 2), (2, 74, 72, 2), (4, 71, 72, 4), (8, 72, 71, 2), (10, 76, 74, 2), (12, 74, 74, 4),
                (16, 74, 72, 2), (18, 78, 76, 2), (20, 76, 76, 2), (22, 72, 74, 2), (24, 71, 71, 3), (27, 67, 69, 1), (28, 74, 73, 4),
            };
            foreach (var n in steel) s.Put(n.beat, Instruments.Steel(Sr, n.midi, n.from, n.len * s.BeatSec), 0.7f);
            var rv = new Reverb(Sr, 0.9f, 0.7f, 0.4f);
            s.Fx(x => x + rv.Process(x) * 0.15f);
            return Done(s, 0.7f);
        }

        private static float[] Soul()
        {
            var s = new Seq(Sr, 88, 6);
            var r = new AudioRand(82);
            float[][] chords =
            {
                new float[] { 50, 53, 57, 60 }, new float[] { 50, 53, 55, 59 }, new float[] { 48, 52, 55, 59 },
                new float[] { 48, 52, 55, 57 }, new float[] { 50, 53, 57, 60 }, new float[] { 48, 52, 55, 59 },
            };
            float[] roots = { 38, 43, 36, 45, 38, 36 };
            var kick = Instruments.Kick(Sr, 1f, 0.6f);
            var snare = Instruments.Snare(Sr, ref r, 200f, 0.8f);
            var hat = Instruments.Hat(Sr, ref r, false);
            for (int bar = 0; bar < 6; bar++)
            {
                foreach (float beat in new[] { 0f, 1.5f, 3.5f })
                    foreach (float n in chords[bar]) s.Put(bar * 4 + beat, Instruments.EPiano(Sr, n, s.BeatSec * 0.7f, 0.8f), 0.28f);
                (float b, float d, float len)[] bass = { (0, 0, 0.7f), (0.75f, 12, 0.2f), (1.5f, 7, 0.4f), (2.5f, 0, 0.4f), (3.5f, 10, 0.4f) };
                foreach (var n in bass) s.Put(bar * 4 + n.b, Instruments.Bass(Sr, roots[bar] + n.d, n.len * s.BeatSec, 520f, true), 0.6f);
                s.Steps(bar, "x......x..x.....", (b, c) => s.Put(b, kick, 0.55f));
                s.Steps(bar, "....x.......x...", (b, c) => s.Put(b, snare, 0.45f));
                s.Steps(bar, "x.x.x.x.x.x.x.x.", (b, c) => s.Put(b, hat, 0.18f));
                if (bar % 2 == 1)
                    foreach (float n in chords[bar]) s.Put(bar * 4 + 3f, Instruments.Brass(Sr, n + 12f, s.BeatSec * 0.45f), 0.25f);
            }
            var rv = new Reverb(Sr, 0.9f, 0.72f, 0.45f);
            s.Fx(x => x + rv.Process(x) * 0.18f);
            return Done(s, 0.7f);
        }

        private static float[] Surf()
        {
            var s = new Seq(Sr, 160, 8);
            var r = new AudioRand(83);
            float[] roots = { 40, 40, 36, 35, 40, 40, 45, 40 };
            var kick = Instruments.Kick(Sr, 1f, 0.8f);
            var snare = Instruments.Snare(Sr, ref r, 210f, 1f);
            for (int bar = 0; bar < 8; bar++)
            {
                s.Steps(bar, "x.......x.......", (b, c) => s.Put(b, kick, 0.6f));
                s.Steps(bar, "....x.......x...", (b, c) => s.Put(b, snare, 0.55f));
                s.Steps(bar, "x.x.x.x.x.x.x.x.", (b, c) => s.Put(b, Instruments.Tom(Sr, 95f), 0.18f));
                for (int e = 0; e < 8; e++) s.Put(bar * 4 + e * 0.5f, Instruments.Bass(Sr, roots[bar], s.BeatSec * 0.4f, 700f, true), 0.5f);
            }
            // Tremolo-picked lead: rapid sixteenth-note plucks through a drippy spring.
            (float beat, float midi, float len)[] tune =
            {
                (0, 76, 2), (2, 75, 1), (3, 76, 1), (4, 79, 2), (6, 76, 2), (8, 72, 2), (10, 74, 1), (11, 76, 1), (12, 75, 4),
                (16, 76, 2), (18, 79, 1), (19, 83, 1), (20, 81, 2), (22, 79, 2), (24, 72, 2), (26, 75, 2), (28, 76, 4),
            };
            var g = new Seq(Sr, 160, 8);
            foreach (var n in tune)
                for (float b = 0; b < n.len - 0.01f; b += 0.25f)
                    g.Put(n.beat + b, Instruments.Twang(Sr, n.midi, 0.2f, ref r, 0.99f), b == 0 ? 0.9f : 0.65f + 0.1f * r.Value());
            var spring = new Reverb(Sr, 0.7f, 0.86f, 0.15f);
            g.Fx(x => x + spring.Process(x) * 0.5f);
            for (int i = 0; i < s.Buf.Length; i++) s.Buf[i] += g.Buf[i];
            return Done(s, 0.7f);
        }

        /// <summary>"Late Night with Dusty": a host murmuring over a lounge bed, with a station jingle.</summary>
        private static float[] Talk()
        {
            var s = new Seq(Sr, 90, 6);
            var r = new AudioRand(84);
            // Station jingle at the top.
            s.Put(0f, Instruments.Glock(Sr, 72, 1.2f), 0.6f);
            s.Put(0.5f, Instruments.Glock(Sr, 76, 1.2f), 0.6f);
            s.Put(1f, Instruments.Glock(Sr, 79, 1.6f), 0.7f);
            foreach (float n in new float[] { 60, 64, 67 }) s.Put(1f, Instruments.Brass(Sr, n, 0.6f), 0.3f);
            // A soft lounge bed under the talk.
            float[][] bed = { new float[] { 53, 57, 60, 64 }, new float[] { 52, 55, 59, 62 } };
            for (int bar = 1; bar < 6; bar++)
                foreach (float n in bed[bar % 2]) s.Put(bar * 4, Instruments.EPiano(Sr, n, s.BeatSec * 3.5f, 0.5f), 0.06f);
            // The host: sentences of formant syllables with a falling contour.
            float t = 2.6f;
            float end = s.Buf.Length / Sr - 0.8f;
            while (t < end)
            {
                int words = r.Range(3, 9);
                float basePitch = r.Range(105f, 122f);
                for (int w = 0; w < words && t < end; w++)
                {
                    int syl = r.Range(1, 4);
                    for (int k = 0; k < syl; k++)
                    {
                        float contour = 1f - 0.12f * (w / (float)Math.Max(1, words - 1));
                        float d = r.Range(0.09f, 0.16f);
                        var g = VoiceLibrary.Syllable(Sr, basePitch * contour * r.Range(0.95f, 1.06f), r.Range(0, 5), d, 1f, ref r, r.Range(0, 4), 0.05f, 0.01f);
                        Dsp.Add(s.Buf, g, (int)(t * Sr), 0.5f, true);
                        t += d * 0.95f;
                    }
                    t += r.Range(0.05f, 0.12f);
                }
                t += r.Range(0.4f, 0.8f);
            }
            var rv = new Reverb(Sr, 0.5f, 0.6f, 0.5f);
            s.Fx(x => x + rv.Process(x) * 0.08f);
            return Done(s, 0.7f);
        }

        // ================================================================== Ambience

        /// <summary>Seamless wind loop (3 s): filtered noise with slow gusts.</summary>
        public static float[] RenderWind() => Wind((int)(3f * Sr), 61, 900f);

        private static float[] Wind(int n, int seed, float cutoff)
        {
            var b = new float[n];
            var r = new AudioRand(seed);
            for (int i = 0; i < n; i++) b[i] = r.Signed();
            var lp = Biquad.LowPass(Sr, cutoff, 0.6f);
            var lp2 = Biquad.LowPass(Sr, cutoff * 1.6f, 0.6f);
            var hp = Biquad.HighPass(Sr, 70f, 0.7f);
            var bp = Biquad.BandPass(Sr, cutoff * 0.7f, 2f);
            int i2 = 0;
            Dsp.Process(b, true, x =>
            {
                float t = (i2++ % n) / (float)n;
                // Gusts complete whole cycles over the loop so the seam is invisible.
                float gust = 0.65f + 0.25f * Dsp.Sine(t * 2f) + 0.1f * Dsp.Sine(t * 5f + 0.3f);
                float y = lp2.Process(lp.Process(hp.Process(x)));
                return (y + bp.Process(x) * 0.3f * gust) * gust;
            });
            Dsp.RemoveDc(b, true, Sr);
            Dsp.NormalizePeak(b, 0.6f);
            return b;
        }
    }
}
