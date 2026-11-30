using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The look test's camera: the actual game's frames, for tools/look/look_test.sh to measure against the owner's look
    /// references (owner, 29 Nov 2026: "prepare Look Art Reference Look Test against the actual game visuals. Make it a
    /// utility to run at the required time and ad hoc").
    ///
    /// Started instead of the game when the command line has <c>-lookCapture &lt;folder&gt;</c> (the editor in batch mode
    /// through LookCaptureRunner, or any desktop build), or the OLD_LOOK_CAPTURE environment variable names a folder (the
    /// editor's menu). For each shot it boots the level as the game does (DriveSession, the robot driver at the wheel),
    /// drives on for a few seconds so the world streams in and the chase camera settles at speed, then renders the real
    /// camera, with the film, grade and bloom (ComicPostFX) and no HUD, at the phone's resolution into
    /// &lt;folder&gt;/&lt;level&gt;_&lt;metres&gt;.png. It writes &lt;folder&gt;/manifest.json (each frame, and whether it is
    /// day or night) and quits (in the editor: leaves play mode, or exits in batch mode).
    ///
    /// Options: <c>-lookShots 3:700,3:1600,3:4200,8:900,8:2400</c> (level:metres on the main road; these by default, the
    /// look test's standing set), <c>-lookSize 2868x1320</c> (iPhone 17 Pro Max), <c>-lookTier 2</c> (High),
    /// <c>-lookSettle 4</c> (seconds driven before each frame), <c>-lookTimeout 900</c> (seconds before it gives up).
    /// Time steps by a fixed 1/30 s a frame (Time.captureDeltaTime), so a slow machine takes the same frames as a fast one.
    /// Silent: it makes no audio director and mutes the listener.
    /// </summary>
    public sealed class LookCapture : MonoBehaviour
    {
        public const string DefaultShots = "3:700,3:1600,3:4200,8:900,8:2400";

        public static string OutDir
        {
            get
            {
                string a = Arg("-lookCapture");
                return !string.IsNullOrEmpty(a) ? a : Environment.GetEnvironmentVariable("OLD_LOOK_CAPTURE");
            }
        }

        public static bool Requested => !string.IsNullOrEmpty(OutDir);

        public static void Begin(Transform parent = null)
        {
            var go = new GameObject("Look Capture");
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<LookCapture>();
        }

        private static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
                if (string.Equals(a[i], name, StringComparison.OrdinalIgnoreCase)) return a[i + 1];
            return null;
        }

        private static float FloatArg(string name, float fallback) =>
            float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

        private IEnumerator Start()
        {
            string outDir = Path.GetFullPath(OutDir);
            Directory.CreateDirectory(outDir);
            int w = 2868, h = 1320;
            string size = Arg("-lookSize");
            if (!string.IsNullOrEmpty(size))
            {
                var p = size.ToLowerInvariant().Split('x');
                if (p.Length == 2) { int.TryParse(p[0], out w); int.TryParse(p[1], out h); }
            }
            float settle = FloatArg("-lookSettle", 4f);
            float timeout = FloatArg("-lookTimeout", 900f);
            int tier = (int)FloatArg("-lookTier", GraphicsTier.High);
            var shots = ParseShots(Arg("-lookShots") ?? Environment.GetEnvironmentVariable("OLD_LOOK_SHOTS") ?? DefaultShots);
            Debug.Log($"[LookCapture] {shots.Count} shots at {w}x{h}, tier {tier}, {settle} s settle, into {outDir}");

            AudioListener.volume = 0f;
            Time.captureDeltaTime = 1f / 30f;
            float started = Time.realtimeSinceStartup;
            GraphicsTier.Apply(tier);
            var cam = ChaseCamera.Create(transform);
            cam.Cam.aspect = w / (float)h;          // the phone's frame, whatever this machine's screen is
            var post = cam.gameObject.AddComponent<ComicPostFX>();
            post.Tier = GraphicsTier.Current;
            var sky = SkyRig.Create(transform);
            if (sky != null && sky.Sun != null) RenderSettings.sun = sky.Sun;
            var input = gameObject.AddComponent<InputRouter>();

            var manifest = new StringBuilder("[\n");
            int done = 0, failed = 0;
            foreach (var (level, metres) in shots)
            {
                DriveSession session = null;
                string name = $"L{level}_{Mathf.RoundToInt(metres)}";
                try
                {
                    session = new DriveSession(LevelRegistry.Build(level), LevelRegistry.StartRun(level), metres, cam, post, sky, input, true);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LookCapture] {name}: could not start the level: {e}");
                    failed++;
                    continue;
                }
                int frames = Mathf.Max(1, Mathf.RoundToInt(settle * 30f));
                for (int f = 0; f < frames; f++)
                {
                    session.Update(Time.captureDeltaTime, false);
                    yield return null;
                    if (Time.realtimeSinceStartup - started > timeout) break;
                }
                // Not WaitForEndOfFrame: in a batch-mode editor (Unity in Docker, 29 Nov 2026) it never resumed and the
                // capture hung an hour before its first shot. Render() draws the camera into its own target, so the
                // next frame will do, after one more update: the scenery queues its instanced draws during the
                // session's update, and the frame that renders must queue them again.
                Debug.Log($"[LookCapture] {name}: settled after {Time.realtimeSinceStartup - started:F0} s; rendering");   // DIAG
                yield return null;
                if (Arg("-cornCapture") != null)   // DIAG: the car in the corn and the tall grass
                {
                    yield return CornCapture(session, cam.Cam, outDir, name, w, h);
                    session.Dispose();
                    break;
                }
                if (Arg("-wreckCapture") != null)   // DIAG: a wreck's smoke and fire after ShowWrecked repaints it
                {
                    yield return WreckCapture(session, cam.Cam, outDir, name, w, h);
                    session.Dispose();
                    break;
                }
                if (Arg("-fxCapture") != null)   // DIAG: the fire-squares test
                {
                    yield return FxCapture(session, cam.Cam, outDir, name, w, h);
                    session.Dispose();
                    break;
                }
                string file = Path.Combine(outDir, name + ".png");
                try
                {
                    SceneryView.DiagFrame = true;   // DIAG
                    session.Update(Time.captureDeltaTime, false);
                    File.WriteAllBytes(file, Render(cam.Cam, w, h));
                    Debug.Log($"[SceneryDiag] {name} cam={cam.Cam.transform.position} drawn (kind: instances, within 40 m): {SceneryView.DiagReport()}");
                    bool night = session.Def.Time == TimeOfDay.Night;
                    if (done > 0) manifest.Append(",\n");
                    manifest.Append($"  {{\"path\": \"{name}.png\", \"group\": \"{(night ? "night" : "day")}\", \"level\": {level}, " +
                                    $"\"metres\": {metres.ToString(CultureInfo.InvariantCulture)}, \"title\": \"{(session.Def.Title ?? "").Replace("\"", "'")}\"}}");
                    done++;
                    Debug.Log($"[LookCapture] {name}: {file}");
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LookCapture] {name}: could not render or save: {e}");
                    failed++;
                }
                session.Dispose();
                yield return null;
                if (Time.realtimeSinceStartup - started > timeout)
                {
                    Debug.LogError($"[LookCapture] gave up after {timeout} s");
                    failed++;
                    break;
                }
            }
            manifest.Append("\n]\n");
            File.WriteAllText(Path.Combine(outDir, "manifest.json"), manifest.ToString());
            Debug.Log($"[LookCapture] done: {done} frames, {failed} failed");
            Time.captureDeltaTime = 0f;
            Finish(failed == 0 && done > 0 ? 0 : 1);
        }

        // DIAG (diag-grass-capture only): the fire particles drawn as big hard squares on the owner's iPhone. With the sim
        // held (dt 0: the car and camera stay put) and Unity's clock running, blow up EntityViews.Explode(pos, 2.4) 8 m
        // ahead and take frames at 0.05, 0.2, 0.4 and 0.7 s, then set the player's engine on fire and take one more.
        private IEnumerator FxCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            var t = cam.transform;
            Vector3 pos = t.position + Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized * 8f + Vector3.up * 0.5f;
            File.WriteAllBytes(Path.Combine(outDir, name + "_fx_before.png"), Render(cam, w, h));
            session.DiagEntities.Explode(pos, 2.4f);
            LogFx("after Explode");
            float since = 0f;
            foreach (float at in new[] { 0.05f, 0.2f, 0.4f, 0.7f })
            {
                while (since + 0.001f < at) { yield return null; since += Time.captureDeltaTime; session.Update(0f, false); }
                File.WriteAllBytes(Path.Combine(outDir, $"{name}_fx_{Mathf.RoundToInt(at * 100):000}.png"), Render(cam, w, h));
                Debug.Log($"[FxDiag] frame at {since:F2} s");
            }
            LogFx("at 0.7 s");
            session.Sim.Damage.Engine = 0.1f;
            for (int i = 0; i < 30; i++) { yield return null; session.Sim.Damage.Engine = 0.1f; session.Update(0f, false); }
            File.WriteAllBytes(Path.Combine(outDir, name + "_fx_engine_fire.png"), Render(cam, w, h));
            LogFx("engine on fire");
            var dmg = session.Sim.Damage;
            for (int i = 0; i < 10; i++)
            {
                dmg.Engine = dmg.Armor = dmg.Tires = dmg.FuelTank = dmg.Lights = 0.1f;   // Integrity 0.1: Hurt 0.8
                yield return null;
                session.Update(0f, false);
            }
            var post = cam.GetComponent<ComicPostFX>();
            Debug.Log($"[FxDiag] hurt frame: Integrity={dmg.Integrity:F2} Hurt={(post != null ? post.Hurt : -1f):F2}");
            File.WriteAllBytes(Path.Combine(outDir, name + "_fx_hurt.png"), Render(cam, w, h));
        }

        // DIAG (diag-grass-capture only): the owner's clip of the car driven off the road into Level 3's corn, the screen all
        // corn. Finds the corn wall (Crops.Plan, as WorldView plants it) and a verge_grass clump (Verges.Plan) a little up the
        // road, puts the car there stopped and turned out into the field, lets the chase camera settle with the sim held, and
        // renders: corn at the sim's own reach (17 m from the centreline, the most a car can get), corn 12 m past the field's
        // edge (deeper than a car can get, as asked), and the tall verge grass.
        private IEnumerator CornCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            var def = session.Def;
            var land = new Landscape(def);
            var main = def.Track.Main;
            var corn = Crops.Plan(def, land);
            int planned = corn.Count;
            foreach (var pp in def.Props)   // the level's own corn (Crops leaves those fields to it)
                if (pp.Model == "corn_patch")
                {
                    var wp = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D);
                    corn.Add(new ScenePiece("corn_patch", wp.X, wp.Z, 0f));
                }
            Debug.Log($"[CornDiag] corn: {planned} from Crops.Plan, {corn.Count - planned} from the level's props");
            var grass = Verges.Plan(def, land).FindAll(p => p.Model == "verge_grass");
            float s0 = session.Sim.Player.Loc.MainS;
            Debug.Log($"[CornDiag] at s={s0:F0}: {corn.Count} corn_patch, {grass.Count} verge_grass in the plan");
            bool Near(List<ScenePiece> list, System.Numerics.Vector3 p, float r)
            {
                foreach (var q in list) { float dx = q.X - p.X, dz = q.Z - p.Z; if (dx * dx + dz * dz < r * r) return true; }
                return false;
            }
            // The corn patch nearest the road within 30..330 m ahead of the shot: its s and d by scanning the road.
            float cs = -1f, cd = 0f; int cside = 0; float best = 1e9f;
            foreach (var q in corn)
            {
                float bs = -1f, bdist = 1e9f;
                for (float t = s0 + 30f; t < s0 + 330f && t < main.Length - 2f; t += 2f)
                {
                    var c = main.WorldAt(t, 0f);
                    float dx = q.X - c.X, dz = q.Z - c.Z, dd = dx * dx + dz * dz;
                    if (dd < bdist) { bdist = dd; bs = t; }
                }
                if (bs < 0f || bs <= s0 + 31f || bs >= s0 + 328f) continue;
                if (bdist < best)
                {
                    best = bdist; cs = bs; cd = Mathf.Sqrt(bdist);
                    var r = main.WorldAt(bs, 10f); var c0 = main.WorldAt(bs, 0f);
                    cside = (q.X - c0.X) * (r.X - c0.X) + (q.Z - c0.Z) * (r.Z - c0.Z) > 0f ? 1 : -1;
                }
            }
            float gs = -1f, gd = 0f; int gside = 0;
            for (float s = s0 + 30f; s < s0 + 250f && gs < 0f; s += 3f)
                for (int side = -1; side <= 1 && gs < 0f; side += 2)
                    for (float d = 5f; d < 16f; d += 0.5f)
                        if (Near(grass, main.WorldAt(s, side * d), 1.2f)) { gs = s; gd = d; gside = side; break; }
            Debug.Log($"[CornDiag] corn wall at s={cs:F0} side={cside} first patch d={cd:F1}; verge_grass at s={gs:F0} side={gside} d={gd:F1}");

            var shots = new List<(string, float, float, int, float)>();
            if (cs > 0f)
            {
                if (cd > 17.5f) shots.Add(("corn_reach17m", cs, 17f, cside, 40f));   // as far as the sim lets a car go
                shots.Add(("corn_in_first_patch", cs, cd, cside, 45f));
                shots.Add(("corn_deep10m", cs + 3f, cd + 10f, cside, 55f));
            }
            if (gs > 0f) shots.Add(("verge_grass", gs, gd, gside, 20f));
            foreach (var (tag, s, d, side, turn) in shots)
            {
                var at = main.WorldAt(s, side * d);
                var c0 = main.WorldAt(s, 0f);
                var c1 = main.WorldAt(s + 1f, 0f);
                var o = main.WorldAt(s, side * 10f) - c0;
                var fwd = System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(c1.X - c0.X, c1.Z - c0.Z));
                var outw = System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(o.X, o.Z));
                float k = turn * Mathf.Deg2Rad;
                var dir = fwd * Mathf.Cos(k) + outw * Mathf.Sin(k);
                float yaw = Mathf.Atan2(dir.X, dir.Y);
                var pos = new System.Numerics.Vector3(at.X, land.Height(at.X, at.Z), at.Z);
                session.DiagTeleport(pos, yaw);
                for (int i = 0; i < 90; i++) { yield return null; session.DiagTeleport(pos, yaw); session.Update(0f, false); }
                var focus = Shader.GetGlobalVector("_OLD_ViewFocus");
                Debug.Log($"[CornDiag] {tag}: car at ({pos.X:F1}, {pos.Y:F1}, {pos.Z:F1}) s={s:F0} d={side * d:F1} yaw={yaw * Mathf.Rad2Deg:F0}; camera {cam.transform.position}; _OLD_ViewFocus={focus}; corn within 6 m of the car: {(Near(corn, pos, 6f) ? "yes" : "no")}");
                File.WriteAllBytes(Path.Combine(outDir, $"{name}_{tag}.png"), Render(cam, w, h));
            }
        }

        // DIAG (diag-grass-capture only): the fire squares over the wrecked tow-rig. A car's view 12 m ahead of the chase
        // camera, broadside, wrecked as EntityViews wrecks one: ShowWrecked again each time its wreck amount moves (0.2,
        // 0.6, 1), so the repaint after the first call finds the smoke and fire that the first call made. Frames 1 s after.
        private IEnumerator WreckCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            var spec = session.Sim.Player.Spec;
            var v = VehicleView.Create(spec, transform, Palette.Hex(spec.PaintHex));
            var t = cam.transform;
            var fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            var pos = t.position + fwd * 12f;
            pos.y = session.PlayerView.transform.position.y;
            v.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Cross(Vector3.up, fwd)));
            foreach (float k in new[] { 0.2f, 0.6f, 1f })
            {
                v.ShowWrecked(k);
                for (int i = 0; i < 15; i++) { yield return null; session.Update(0f, false); }
            }
            for (int i = 0; i < 30; i++) { yield return null; session.Update(0f, false); }
            foreach (var r in v.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var m = r.sharedMaterial; var ps = r.GetComponent<ParticleSystem>();
                Debug.Log($"[WreckDiag] {r.name} (under {r.transform.parent?.name}): particles={(ps != null ? ps.particleCount : -1)} " +
                          $"material={(m != null ? m.name : "null")} shader={(m != null ? m.shader.name : "null")} " +
                          $"mainTex={(m != null && m.mainTexture != null ? m.mainTexture.name : "null")}");
            }
            File.WriteAllBytes(Path.Combine(outDir, name + "_wreck_1s.png"), Render(cam, w, h));
            Debug.Log("[WreckDiag] rendered");
        }

        private static void LogFx(string when)
        {
            var streams = new List<ParticleSystemVertexStream>();
            foreach (var r in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
            {
                var ps = r.GetComponent<ParticleSystem>();
                var m = r.sharedMaterial;
                if (ps == null || m == null || ps.particleCount == 0) continue;
                streams.Clear();
                r.GetActiveVertexStreams(streams);
                var tex = m.mainTexture;
                Debug.Log($"[FxDiag] {when}: {r.name} particles={ps.particleCount} renderMode={r.renderMode} alignment={r.alignment} " +
                          $"streams=[{string.Join(",", streams)}] maxParticleSize={r.maxParticleSize} minParticleSize={r.minParticleSize} " +
                          $"shader={m.shader.name} supported={m.shader.isSupported} instancing={m.enableInstancing} queue={m.renderQueue} " +
                          $"mainTex={(tex != null ? $"{tex.name} {tex.width}x{tex.height} mips={(tex is Texture2D t2 ? t2.mipmapCount : -1)} fmt={(tex is Texture2D t3 ? t3.format.ToString() : "?")}" : "null")} " +
                          $"_MainTex_ST={m.GetVector("_MainTex_ST")} _Radial={m.GetFloat("_Radial")} _NearFade={m.GetFloat("_NearFade")} _Additive={m.GetFloat("_Additive")} " +
                          $"keywords=[{string.Join(",", m.shaderKeywords)}] tsa={ps.textureSheetAnimation.enabled} customData={ps.customData.enabled}");
            }
        }

        /// <summary>The camera's frame as the screen would get it, film and all, as a PNG.</summary>
        private static byte[] Render(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB,
                                                QualitySettings.antiAliasing > 1 ? QualitySettings.antiAliasing : 1);
            var prev = cam.targetTexture;
            float aspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            cam.targetTexture = prev;
            cam.aspect = aspect;
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            return png;
        }

        private static List<(int, float)> ParseShots(string list)
        {
            var shots = new List<(int, float)>();
            foreach (var part in list.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Split(':');
                if (p.Length == 2 && int.TryParse(p[0], out int level) &&
                    float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float m))
                    shots.Add((level, m));
                else
                    Debug.LogWarning($"[LookCapture] not a shot (level:metres): {part}");
            }
            return shots;
        }

        private static void Finish(int code)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(code);
            else UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit(code);
#endif
        }
    }
}
