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
