using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The wires strung between telephone poles: in the owner's look references every pole line carries them, sagging
    /// pole to pole (L1_key_art, L2, L10), and without them the poles stood bare. Each line of poles (in order along
    /// it) gets four wires, from the insulators on the pole's two crossarms (the route66 kit's telephone_pole), each
    /// span hanging in a curve that sags 2.5% of its length. A gap in a line (a pole left out, more than
    /// <see cref="MaxSpan"/>) leaves that span unwired. A pole the storm threw down (power_pole_down, page 4) stays in
    /// its line: the spans each side run down to the insulators on its fallen crossarm. The game (WorldView) and the
    /// look preview draw the same wires.
    /// </summary>
    public static class PowerLines
    {
        /// <summary>The insulators on telephone_pole, in its own metres: (across the crossarm, up).</summary>
        public static readonly (float X, float Y)[] Insulators = { (-0.73f, 8.52f), (0.73f, 8.52f), (-0.53f, 7.72f), (0.53f, 7.72f) };
        /// <summary>The insulators on power_pole_down, in its own metres (x along the fallen pole, its top at -x; up; z
        /// along the crossarm, upright in the grass), in the order of <see cref="Insulators"/>: the outer two, the inner two.</summary>
        public static readonly Vector3[] Fallen = { new Vector3(-4.9f, 1.9f, -1.7f), new Vector3(-4.9f, 1.9f, 1.45f), new Vector3(-4.9f, 1.9f, -0.75f), new Vector3(-4.9f, 1.9f, 0.5f) };
        public const float MaxSpan = 75f;
        public const float Sag = 0.025f;
        public const int Segments = 8;

        public struct Pole
        {
            public Vector3 Base;      // where it stands, on the ground
            public float YawDeg;      // Unity's yaw: its crossarm runs along its local x
            public float Scale;
            public bool Down;         // power_pole_down: its insulators are Fallen's
            public Pole(Vector3 at, float yawDeg, float scale = 1f, bool down = false) { Base = at; YawDeg = yawDeg; Scale = scale; Down = down; }

            public Vector3 Insulator(int i)
            {
                float a = YawDeg * MathX.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a);
                var l = Down ? Fallen[i] : new Vector3(Insulators[i].X, Insulators[i].Y, 0f);
                // Unity's turn about y: local x goes to (cos a, 0, -sin a), local z to (sin a, 0, cos a).
                return Base + new Vector3(c * l.X + s * l.Z, l.Y, -s * l.X + c * l.Z) * Scale;
            }
        }

        /// <summary>Adds the wires of one line of poles, in order along it: each wire a polyline of
        /// <see cref="Segments"/> + 1 points.</summary>
        public static void AddLine(IList<Pole> line, List<Vector3[]> wires)
        {
            for (int k = 0; k + 1 < line.Count; k++)
            {
                Pole a = line[k], b = line[k + 1];
                var flat = new Vector2(b.Base.X - a.Base.X, b.Base.Z - a.Base.Z);
                float span = flat.Length();
                if (span < 2f || span > MaxSpan) continue;
                for (int w = 0; w < Insulators.Length; w++)
                {
                    // The far pole may stand turned the other way round: join each insulator to its nearer twin.
                    Vector3 p = a.Insulator(w);
                    int wb = w;
                    Vector3 q = b.Insulator(w), q2 = b.Insulator(w ^ 1);
                    if (Vector3.DistanceSquared(p, q2) < Vector3.DistanceSquared(p, q)) { q = q2; wb = w ^ 1; }
                    var pts = new Vector3[Segments + 1];
                    for (int i = 0; i <= Segments; i++)
                    {
                        float t = i / (float)Segments;
                        pts[i] = Vector3.Lerp(p, q, t) - new Vector3(0f, 4f * Sag * span * t * (1f - t), 0f);
                    }
                    wires.Add(pts);
                }
            }
        }

        /// <summary>The level's own pole lines: its telephone_pole and power_pole_down props, one line per road and side,
        /// in order along the road. <paramref name="height"/> gives the ground's height where a pole stands.</summary>
        public static void AddLevelLines(LevelDef def, Func<float, float, float> height, List<Vector3[]> wires)
        {
            var lines = new Dictionary<(int, int), List<(float s, Pole p)>>();
            foreach (var pp in def.Props)
            {
                bool down = pp.Model == "power_pole_down";
                if (pp.Model != "telephone_pole" && !down) continue;
                var path = def.Track.Paths[pp.Path];
                var f = path.Sample(pp.S);
                var at = path.WorldAt(pp.S, pp.D);
                at.Y = height(at.X, at.Z);
                var key = (pp.Path, pp.D < 0f ? -1 : 1);
                if (!lines.TryGetValue(key, out var list)) lines[key] = list = new List<(float, Pole)>();
                list.Add((pp.S, new Pole(at, f.Yaw * MathX.Rad2Deg + pp.YawDeg, pp.Scale, down)));
            }
            foreach (var list in lines.Values)
            {
                list.Sort((x, y) => x.s.CompareTo(y.s));
                var line = new List<Pole>(list.Count);
                foreach (var e in list) line.Add(e.p);
                AddLine(line, wires);
            }
        }
    }
}
