using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Page 7's searchlights in the view (docs/NINE_LEVELS.md, "Hunted"; owner, 30 Nov 2026: "get the best"). Each of the
    /// Syndicate's trucks (LevelDef.Searchlights) has a lamp on a mast throwing a pale shaft and a pool of light on
    /// the road, turned where the sim sweeps it (LevelSim.BeamYaw). As the alarm rises (LevelSim.Alarm), every beam
    /// goes red, so the player can see they've been caught before the trucks come. The walls' shadows to stop in
    /// (LevelDef.Shadows) lie on the road as soft shadows the beams don't light. The lamp is a stand-in until the
    /// searchlight truck has a model of its own (docs/MODELS_NEEDED.md).
    /// </summary>
    public sealed class HuntView
    {
        private const float LampHeight = 4.5f;
        private static readonly Color Pale = new Color(0.95f, 0.95f, 0.85f), Caught = new Color(1f, 0.25f, 0.18f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly DriveSession _session;
        private readonly Transform[] _lamps;
        private readonly Light[] _lights;
        private readonly Renderer[] _shafts;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private float[] _yawWas = new float[0];

        public HuntView(DriveSession session, Transform root)
        {
            _session = session;
            var lights = session.Def.Searchlights;
            _lamps = new Transform[lights.Count];
            _lights = new Light[lights.Count];
            _shafts = new Renderer[lights.Count];
            var road = session.Sim.Track.Main;
            for (int i = 0; i < lights.Count; i++)
            {
                var l = lights[i];
                var go = new GameObject("Searchlight");
                go.transform.SetParent(root, false);
                var at = road.WorldAt(Mathf.Clamp(l.S, 0f, road.Length), l.D);
                go.transform.position = new Vector3(at.X, at.Y + LampHeight, at.Z);
                _lamps[i] = go.transform;

                // Pitched down so the beam's middle meets the road about two thirds of its range out.
                var beam = new GameObject("Beam");
                beam.transform.SetParent(go.transform, false);
                beam.transform.localRotation = Quaternion.Euler(Mathf.Atan2(LampHeight, l.Range * 0.65f) * Mathf.Rad2Deg, 0f, 0f);
                var light = beam.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = l.Cone * 2.6f;
                light.range = l.Range + 15f;
                light.intensity = 7f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                _lights[i] = light;
                beam.AddComponent<MeshFilter>().sharedMesh = Shaft(l.Range, l.Cone);
                var r = beam.AddComponent<MeshRenderer>();
                r.sharedMaterial = ComicMaterials.FXShaft;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _shafts[i] = r;
            }
            foreach (var sh in session.Def.Shadows)
            {
                // Stretched away from the lamp it hides from (the nearest along the lane).
                float ds = 1f, dd = 0f, best = float.MaxValue;
                foreach (var l in lights)
                    if (Mathf.Abs(l.S - sh.X) < best)
                    {
                        best = Mathf.Abs(l.S - sh.X);
                        var dir = new Vector2(sh.X - l.S, sh.Y - l.D).normalized;
                        ds = dir.x; dd = dir.y;
                    }
                var pool = new GameObject("Shadow");
                pool.transform.SetParent(root, false);
                pool.AddComponent<MeshFilter>().sharedMesh = Pool(road, sh.X, sh.Y, sh.Z, ds, dd);
                var pr = pool.AddComponent<MeshRenderer>();
                pr.sharedMaterial = ComicMaterials.Shade;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>The beams' yaw before a sim step, so they turn between steps as the car moves (EntityViews.BeforeStep).</summary>
        public void BeforeStep()
        {
            var yaw = _session.Sim.BeamYaw;
            if (_yawWas.Length != yaw.Count) _yawWas = new float[yaw.Count];
            yaw.CopyTo(_yawWas);
        }

        public void Tick(float alpha)
        {
            var sim = _session.Sim;
            Color c = Color.Lerp(Pale, Caught, Mathf.Clamp01(sim.Alarm * 1.4f));
            var car = Conv.V(sim.Player.Position);
            for (int i = 0; i < _lamps.Length; i++)
            {
                // Only the lamps near the car are lit (a lit spotlight costs a pass on the phone); the trucks are 300 m apart.
                bool near = (_lamps[i].position - car).sqrMagnitude < 170f * 170f;
                _lamps[i].gameObject.SetActive(near);
                if (!near) continue;
                if (i < sim.BeamYaw.Count)
                    _lamps[i].rotation = Quaternion.Euler(0f, i < _yawWas.Length
                        ? Mathf.LerpAngle(_yawWas[i] * Mathf.Rad2Deg, sim.BeamYaw[i] * Mathf.Rad2Deg, alpha)
                        : sim.BeamYaw[i] * Mathf.Rad2Deg, 0f);
                _lights[i].color = c;
                _block.SetColor(ColorId, c * 0.5f);
                _shafts[i].SetPropertyBlock(_block);
            }
        }

        /// <summary>
        /// A wall's shadow on the road at (s, d): a ragged-edged pool as long as the radius along (ds, dd), the way
        /// from its lamp, and half that across, dark at the heart and gone at the edge, each point set on the road
        /// where it lies. (Drawn flat in unlit ink, level only at its middle, the pools stood as black flaps either
        /// side of the car in the Unity tour, 14 Dec 2026; owner, 14 Dec 2026: "Don't miss the details of each asset".)
        /// </summary>
        private static Mesh Pool(RoadPath road, float s, float d, float radius, float ds, float dd)
        {
            const int n = 24;
            const float Heart = 0.6f, Dark = 0.8f;   // the share of the radius at full dark, and how dark
            var v = new Vector3[1 + 2 * n];
            var col = new Color[v.Length];
            var tri = new int[n * 9];
            v[0] = Lie(road, s, d);
            col[0] = new Color(0f, 0f, 0f, Dark);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, wob = 1f + 0.08f * Mathf.Sin(a * 5f + 1.3f);
                float along = Mathf.Cos(a) * radius * wob, across = Mathf.Sin(a) * radius * 0.55f * wob;
                for (int ring = 0; ring < 2; ring++)
                {
                    float k = ring == 0 ? Heart : 1f;
                    v[1 + ring * n + i] = Lie(road, s + (along * ds - across * dd) * k, d + (along * dd + across * ds) * k);
                    col[1 + ring * n + i] = new Color(0f, 0f, 0f, ring == 0 ? Dark : 0f);
                }
                int j = (i + 1) % n, t = i * 9;
                tri[t] = 0; tri[t + 1] = 1 + j; tri[t + 2] = 1 + i;
                tri[t + 3] = 1 + i; tri[t + 4] = 1 + j; tri[t + 5] = 1 + n + j;
                tri[t + 6] = 1 + i; tri[t + 7] = 1 + n + j; tri[t + 8] = 1 + n + i;
            }
            var mesh = new Mesh { name = "OLD_WallShadow", vertices = v, colors = col, triangles = tri };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Lie(RoadPath road, float s, float d) => Conv.V(road.WorldAt(Mathf.Clamp(s, 0f, road.Length), d, 0.03f));

        /// <summary>
        /// The beam's shaft: an open cone from the lamp along +Z, its radius at the end the beam's half-angle, brightest at
        /// the lamp and gone by the end (vertex alpha), its normals out from its axis so FXShaft can soften its edges.
        /// </summary>
        private static Mesh Shaft(float range, float coneDeg)
        {
            const int sides = 16, rings = 6;
            float end = range * Mathf.Tan(coneDeg * Mathf.Deg2Rad), slope = (end - 0.35f) / range;
            var v = new Vector3[(rings + 1) * (sides + 1)];
            var n = new Vector3[v.Length];
            var col = new Color[v.Length];
            var tri = new int[rings * sides * 6];
            for (int r = 0, k = 0; r <= rings; r++)
            {
                float u = r / (float)rings, rad = Mathf.Lerp(0.35f, end, u);
                for (int s = 0; s <= sides; s++, k++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    v[k] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, u * range);
                    n[k] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), -slope).normalized;
                    col[k] = new Color(1f, 1f, 1f, 0.45f * (1f - u) * (1f - u));
                }
            }
            for (int r = 0, t = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = a + sides + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = a + 1;
                    tri[t++] = a + 1; tri[t++] = b; tri[t++] = b + 1;
                }
            var mesh = new Mesh { name = "OLD_SearchlightShaft", vertices = v, normals = n, colors = col, triangles = tri };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
