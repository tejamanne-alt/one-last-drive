using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Page 4's storm in the view (docs/NINE_LEVELS.md, "Lightning sight"): each flash lights the plain for a moment (the
    /// storm look eased toward Palette.StormFlash and back), stutters the frame like a flash photograph, and draws a fork
    /// in the sky (Hud.Fork); the thunder comes after; the tornadoes' funnels stand where the sim has them
    /// (LevelSim.Funnels). In the Panel Run the storm is passing: the plain stays a little lit.
    /// The funnel is a stand-in until there is an effect of its own (docs/MODELS_NEEDED.md): a dark, tapering, turning
    /// column from the ground into the cloud, with dust round its foot.
    /// </summary>
    public sealed class StormView
    {
        private readonly DriveSession _session;
        private readonly SkyRig _sky;
        private readonly LookPreset _dark, _lit;
        private float _flashAt = -99f, _shown = -1f;
        private readonly GameObject[] _funnels;
        private System.Numerics.Vector2[] _funnelWas = new System.Numerics.Vector2[0];

        public StormView(DriveSession session, SkyRig sky, Transform root)
        {
            _session = session;
            _sky = sky;
            _dark = session.Look;
            _lit = Palette.StormFlash(_dark);
            _funnels = new GameObject[session.Def.Tornadoes.Count];
            for (int i = 0; i < _funnels.Length; i++) _funnels[i] = Funnel(root);
        }

        public void Flash() => _flashAt = Time.time;

        /// <summary>The funnels before a sim step, so they move between steps as the car does (EntityViews.BeforeStep).</summary>
        public void BeforeStep()
        {
            var f = _session.Sim.Funnels;
            if (_funnelWas.Length != f.Count) _funnelWas = new System.Numerics.Vector2[f.Count];
            f.CopyTo(_funnelWas);
        }

        public void Tick(float alpha)
        {
            float t = Time.time - _flashAt;
            float f = t < 0.08f ? 1f : Mathf.Exp(-(t - 0.08f) * 9f);
            if (_session.Sim.InPanelRun) f = Mathf.Max(f, 0.35f);
            if (f < 0.01f) f = 0f;
            if (_sky != null && Mathf.Abs(f - _shown) > 0.01f)
            {
                _shown = f;
                _sky.Configure(Palette.Lerp(_dark, _lit, f));
            }
            var funnels = _session.Sim.Funnels;
            for (int i = 0; i < _funnels.Length; i++)
            {
                bool on = i < funnels.Count && !float.IsNaN(funnels[i].X);
                _funnels[i].SetActive(on);
                if (!on) continue;
                var at = funnels[i];
                if (i < _funnelWas.Length && !float.IsNaN(_funnelWas[i].X)) at = System.Numerics.Vector2.Lerp(_funnelWas[i], at, alpha);
                var road = _session.Sim.Track.Main;
                float ground = road.Sample(Mathf.Clamp(_session.Sim.Player.Loc.MainS, 0f, road.Length)).Position.Y;
                _funnels[i].transform.position = new Vector3(at.X, ground - 2f, at.Y);
                _funnels[i].transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.7f + i) * 4f, Time.time * 140f, 0f);
            }
        }

        /// <summary>A funnel: a dark column tapering from the cloud to the ground, 320 m tall, slightly bent; dust at its foot.</summary>
        private static GameObject Funnel(Transform root)
        {
            var go = new GameObject("Funnel");
            go.transform.SetParent(root, false);
            const int sides = 20, rings = 12;
            var v = new System.Collections.Generic.List<Vector3>();
            var tri = new System.Collections.Generic.List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings, y = u * 320f;
                float rad = Mathf.Lerp(14f, 150f, u * u);
                float bend = Mathf.Sin(u * 2.2f) * 30f;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(a) * rad + bend, y, Mathf.Sin(a) * rad));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = a + sides + 1;
                    tri.Add(a); tri.Add(b); tri.Add(a + 1);
                    tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
                    tri.Add(a); tri.Add(a + 1); tri.Add(b);           // both sides
                    tri.Add(a + 1); tri.Add(b + 1); tri.Add(b);
                }
            var mesh = new Mesh { name = "OLD_Funnel" };
            mesh.SetVertices(v);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Rendering.ComicMaterials.Unlit(new Color(0.16f, 0.19f, 0.18f));
            // Dust and debris whirling round its foot.
            var dust = new GameObject("Dust");
            dust.transform.SetParent(go.transform, false);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 3f;
            main.startSize = 12f;
            main.startSpeed = 6f;
            main.startColor = new Color(0.35f, 0.33f, 0.28f, 0.6f);
            main.maxParticles = 120;
            var em = ps.emission;
            em.rateOverTime = 40f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 22f;
            Rendering.ComicMaterials.UseEffect(dust.GetComponent<ParticleSystemRenderer>(), Rendering.ComicMaterials.FX, 0.6f);
            go.SetActive(false);
            return go;
        }
    }
}
