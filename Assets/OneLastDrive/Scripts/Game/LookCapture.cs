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
                    session = new DriveSession(LevelRegistry.Build(level), LevelRegistry.StartRun(level), metres, cam, post, sky, input, Arg("-photoCapture") == null);   // DIAG: played, not attract, for the photo test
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
                if (Arg("-trampleCapture") != null)   // DIAG: the corn and grass the car drives through
                {
                    if (!_diagTrampled)
                    {
                        yield return TrampleCapture(session, cam.Cam, outDir, name, w, h);
                        session.Dispose();
                        Debug.Log($"[TrampleDiag] after Dispose (menus): _OLD_TrampleArea={Shader.GetGlobalVector("_OLD_TrampleArea")}");
                        _diagTrampled = true;
                        yield return null;
                        continue;
                    }
                    Debug.Log($"[TrampleDiag] the level started again: _OLD_TrampleArea={Shader.GetGlobalVector("_OLD_TrampleArea")}");
                    for (int i = 0; i < 20; i++) { yield return null; session.Update(0f, false); }
                    cam.Cam.transform.SetPositionAndRotation(_diagView, Quaternion.LookRotation(_diagLook - _diagView));
                    File.WriteAllBytes(Path.Combine(outDir, name + "_trample_restart_raised.png"), Render(cam.Cam, w, h));
                    Debug.Log($"[TrampleDiag] restart frame rendered; _OLD_TrampleArea={Shader.GetGlobalVector("_OLD_TrampleArea")}");
                    session.Dispose();
                    break;
                }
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
                if (Arg("-photoCapture") != null)   // DIAG: the PHOTO button in Level 8
                {
                    yield return PhotoCapture(session, input, cam.Cam, outDir, name, w, h);
                    _diagHud = null;
                    session.Dispose();
                    break;
                }
                if (Arg("-fadeCapture") != null)   // DIAG: the crossfade bands, and a tree broken
                {
                    yield return FadeCapture(session, cam.Cam, outDir, name, w, h);
                    yield return BreakCapture(session, cam.Cam, outDir, name, w, h);
                    session.Dispose();
                    break;
                }
                if (Arg("-driveCapture") != null)   // DIAG: every frame of a drive, for the pop check
                {
                    yield return DriveCapture(session, cam.Cam, outDir, name, w, h, (int)FloatArg("-driveCapture", 540f));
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

        // DIAG (diag-grass-capture only): the owner's PHOTO taps in Level 8 that never took a photo. The level played (not
        // attract), the HUD drawn from OnGUI as GameFlow draws it, touch UI on as on a phone, the car 150 m short of the
        // first landmark facing it; then a real tap on PHOTO through the Input System's Touchscreen, alone, then with a
        // second finger already on GAS. Every frame logged.
        // DIAG: OnGUI only runs in a windowed player, and under Xvfb that window never has focus, which pauses the game
        // (ProjectSetup sets runInBackground off): keep running for the photo test.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void DiagRunInBackground()
        {
            if (Arg("-photoCapture") != null) { Application.runInBackground = true; Debug.Log("[PhotoDiag] runInBackground on"); }
        }

        private DriveSession _diagHud;
        private InputRouter _diagInput;

        private void OnGUI()
        {
            if (_diagHud == null) return;
            _diagHud.DrawHud();
            if (Event.current.type == EventType.Repaint && _diagInput != null)
            {
                bool has = _diagInput.Buttons.TryGetValue(TouchButton.Photo, out Rect r);
                Debug.Log($"[PhotoDiag] frame {Time.frameCount}: OnGUI Repaint drew the HUD; Buttons[Photo]={(has ? r.ToString() : "none")} ({_diagInput.Buttons.Count} buttons)");
            }
        }

        private IEnumerator PhotoCapture(DriveSession session, InputRouter input, Camera cam, string outDir, string name, int w, int h)
        {
#if ENABLE_INPUT_SYSTEM && OLD_INPUTSYSTEM_PACKAGE
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(InputRouter).GetField("_touchSeen", bf).SetValue(input, true);
            var latchedField = typeof(InputRouter).GetField("_latched", bf);
            bool Latched() => ((PlayerCommands)latchedField.GetValue(input)).Photo;
            _diagHud = session; _diagInput = input;
            // Under Xvfb the window never has focus, and by default the Input System resets and disables devices while the
            // app is in the background, dropping the queued touches: let it ignore focus, as a phone in the hand has it.
            var bb = UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            var ts = UnityEngine.InputSystem.Touchscreen.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Touchscreen>();
            if (!ts.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(ts);
            Debug.Log($"[PhotoDiag] backgroundBehavior was {bb}, now IgnoreFocus; Touchscreen enabled={ts.enabled}; focused={Application.isFocused}; updateMode={UnityEngine.InputSystem.InputSystem.settings.updateMode}");
            Debug.Log($"[PhotoDiag] Touchscreen {ts.name} added={UnityEngine.InputSystem.Touchscreen.current == ts}; screen {Screen.width}x{Screen.height}; TouchUi={input.TouchUi}; mobile={Application.isMobilePlatform}");
            void Touch(int id, UnityEngine.InputSystem.TouchPhase ph, Vector2 p) =>
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(ts, new UnityEngine.InputSystem.LowLevel.TouchState { touchId = id, phase = ph, position = p, pressure = 1f });

            var def = session.Def;
            var lm = def.Landmarks.Count > 0 ? def.Landmarks[0] : null;
            if (lm == null) { Debug.LogError("[PhotoDiag] no landmarks"); yield break; }
            var path = def.Track.Paths[lm.Path];
            void Place()
            {
                float s = Mathf.Max(5f, lm.S - 150f);
                var at = path.WorldAt(s, 2f); var a1 = path.WorldAt(s + 1f, 2f);
                session.DiagTeleport(at, Mathf.Atan2(a1.X - at.X, a1.Z - at.Z));
            }
            Debug.Log($"[PhotoDiag] landmark 0: {lm.Name} id={lm.Id} path={lm.Path} s={lm.S:F0} d={lm.D:F0}; landmarks={def.Landmarks.Count}");

            IEnumerator Frames(int n, string label)
            {
                for (int i = 0; i < n; i++)
                {
                    yield return null;   // InputSystem update, InputRouter.Update (order -100) and the rest have run this frame
                    bool heldPhoto = input.Held.Contains(TouchButton.Photo), heldGas = input.Held.Contains(TouchButton.Gas);
                    bool latchedBefore = Latched();
                    int cmds = session.DiagPhotoCmds;
                    session.Update(Time.captureDeltaTime, false);   // as GameFlow.Update does in Driving
                    var t0 = ts.touches[0]; var t1 = ts.touches[1];
                    Debug.Log($"[PhotoDiag] frame {Time.frameCount} {label}: touch0 pressed={t0.press.isPressed} pos={t0.position.ReadValue()} touch1 pressed={t1.press.isPressed}; " +
                              $"RawInput.TouchCount={RawInput.TouchCount}; Held=[{string.Join(",", input.Held)}] photo={heldPhoto} gas={heldGas}; _latched.Photo after Router.Update={latchedBefore}; " +
                              $"Photo consumed this frame={session.DiagPhotoCmds > cmds}; LandmarkInView={(session.Sim.LandmarkInView != null ? session.Sim.LandmarkInView.Name : "null")}; Photos={session.Sim.Run.Photos.Count}; speed={session.Sim.Player.ForwardSpeed:F1}");
                }
            }

            Place();
            yield return Frames(20, "warm-up");
            if (!input.Buttons.TryGetValue(TouchButton.Photo, out Rect photo)) { Debug.LogError("[PhotoDiag] no PHOTO button registered"); yield break; }
            input.Buttons.TryGetValue(TouchButton.Gas, out Rect gas);
            var pPhoto = new Vector2(photo.center.x, Screen.height - photo.center.y);
            var pGas = new Vector2(gas.center.x, Screen.height - gas.center.y);
            Debug.Log($"[PhotoDiag] PHOTO rect {photo} -> tap at {pPhoto} (bottom-left px); GAS rect {gas} -> {pGas}");

            // A: a tap on PHOTO alone.
            Touch(1, UnityEngine.InputSystem.TouchPhase.Began, pPhoto);
            yield return Frames(6, "A tap held");
            Touch(1, UnityEngine.InputSystem.TouchPhase.Ended, pPhoto);
            yield return Frames(8, "A released");
            File.WriteAllBytes(Path.Combine(outDir, name + "_photo_A.png"), Render(cam, w, h));

            // B: GAS held by one thumb, then a tap on PHOTO with the other.
            session.Sim.Run.Photos.Remove(lm.Id);
            Place();
            yield return Frames(5, "B reset");
            Touch(2, UnityEngine.InputSystem.TouchPhase.Began, pGas);
            yield return Frames(5, "B gas held");
            Touch(3, UnityEngine.InputSystem.TouchPhase.Began, pPhoto);
            yield return Frames(6, "B gas+photo held");
            Touch(3, UnityEngine.InputSystem.TouchPhase.Ended, pPhoto);
            yield return Frames(6, "B photo released");
            Touch(2, UnityEngine.InputSystem.TouchPhase.Ended, pGas);
            yield return Frames(4, "B all released");
            File.WriteAllBytes(Path.Combine(outDir, name + "_photo_B.png"), Render(cam, w, h));

            // C: a quick tap, down and up within one frame (one input update), as a brisk tap on a phone at 30 fps or in a
            // slow frame can be. D: the same, with RawInput counting wasPressedThisFrame too.
            foreach (bool quick in new[] { false, true })
            {
                string tag = quick ? "D" : "C";
                RawInput.DiagCountQuickTaps = quick;
                session.Sim.Run.Photos.Remove(lm.Id);
                Place();
                yield return Frames(5, tag + " reset");
                Touch(4, UnityEngine.InputSystem.TouchPhase.Began, pPhoto);
                Touch(4, UnityEngine.InputSystem.TouchPhase.Ended, pPhoto);
                yield return Frames(6, tag + " quick tap (down+up in one frame)" + (quick ? ", counting wasPressedThisFrame" : ""));
            }
            RawInput.DiagCountQuickTaps = false;
            Debug.Log($"[PhotoDiag] done: photos={session.Sim.Run.Photos.Count}, photo commands consumed={session.DiagPhotoCmds}");
#else
            Debug.LogError("[PhotoDiag] built without the Input System package");
            yield break;
#endif
        }

        // DIAG (diag-grass-capture only): the trampled lane. The car moved by small steps per frame (the sim held, so the
        // road bounds don't stop it) from the road ~20 m into Level 3's corn, then through tall verge grass; StampPlants
        // runs on each frame's render as in play. Frames from the chase camera and from a raised side view.
        private static bool _diagTrampled;
        private static Vector3 _diagView, _diagLook;

        private IEnumerator TrampleCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            var def = session.Def;
            var land = new Landscape(def);
            var main = def.Track.Main;
            var corn = Crops.Plan(def, land);
            foreach (var pp in def.Props)
                if (pp.Model == "corn_patch") { var wp = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D); corn.Add(new ScenePiece("corn_patch", wp.X, wp.Z, 0f)); }
            var grass = Verges.Plan(def, land).FindAll(p => p.Model == "verge_grass");
            float s0 = session.Sim.Player.Loc.MainS;
            // The corn nearest the road 30..330 m ahead (as -cornCapture), and a verge_grass clump.
            float cs = -1f, cd = 0f; int cside = 1; float best = 1e9f;
            foreach (var q in corn)
            {
                float bs = -1f, bdist = 1e9f;
                for (float t = s0 + 30f; t < s0 + 330f && t < main.Length - 2f; t += 2f)
                { var c = main.WorldAt(t, 0f); float dx = q.X - c.X, dz = q.Z - c.Z, dd = dx * dx + dz * dz; if (dd < bdist) { bdist = dd; bs = t; } }
                if (bs <= s0 + 31f || bs >= s0 + 328f) continue;
                if (bdist < best)
                {
                    best = bdist; cs = bs; cd = Mathf.Sqrt(bdist);
                    var r = main.WorldAt(bs, 10f); var c0 = main.WorldAt(bs, 0f);
                    cside = (q.X - c0.X) * (r.X - c0.X) + (q.Z - c0.Z) * (r.Z - c0.Z) > 0f ? 1 : -1;
                }
            }
            bool Near(List<ScenePiece> list, float x, float z, float rad)
            { foreach (var q in list) { float dx = q.X - x, dz = q.Z - z; if (dx * dx + dz * dz < rad * rad) return true; } return false; }
            float gs = -1f, gd = 0f; int gside = 0;
            for (float s = s0 + 30f; s < s0 + 250f && gs < 0f; s += 3f)
                for (int side = -1; side <= 1 && gs < 0f; side += 2)
                    for (float d = 5f; d < 16f; d += 0.5f)
                    { var p = main.WorldAt(s, side * d); if (Near(grass, p.X, p.Z, 1.2f)) { gs = s; gd = d; gside = side; break; } }
            Debug.Log($"[TrampleDiag] corn edge at s={cs:F0} side={cside} d={cd:F1}; verge_grass at s={gs:F0} side={gside} d={gd:F1}");

            // Drive (s, d) from a to b in steps of `step` m, a frame each, facing along the path; then stop.
            IEnumerator Drive(float sa, float da, float sb, float db, float step)
            {
                var a = main.WorldAt(sa, da); var b = main.WorldAt(sb, db);
                float len = Mathf.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));
                int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n;
                    float s = Mathf.Lerp(sa, sb, k), d = Mathf.Lerp(da, db, k);
                    var p = main.WorldAt(s, d);
                    var q = main.WorldAt(Mathf.Lerp(sa, sb, k + 0.01f), Mathf.Lerp(da, db, k + 0.01f));
                    float yaw = Mathf.Atan2(q.X - p.X, q.Z - p.Z);
                    session.DiagTeleport(new System.Numerics.Vector3(p.X, land.Height(p.X, p.Z), p.Z), yaw);
                    yield return null;
                    session.Update(0f, false);
                }
                for (int i = 0; i < 45; i++) { yield return null; session.Update(0f, false); }   // the chase camera settles
            }
            void Raised(string tag, float sa, float da, float sb, float db)
            {
                // From the side of the lane, 12 m off it and 9 m up, looking down at its middle.
                var a = main.WorldAt(sa, da); var b = main.WorldAt(sb, db);
                var mid = new Vector3((a.X + b.X) * 0.5f, 0f, (a.Z + b.Z) * 0.5f);
                mid.y = land.Height(mid.x, mid.z) + 0.5f;
                var along = new Vector3(b.X - a.X, 0f, b.Z - a.Z).normalized;
                var side = Vector3.Cross(Vector3.up, along);
                _diagView = mid - side * 12f - along * 4f + Vector3.up * 9f; _diagLook = mid;
                var keep = cam.transform.position; var keepR = cam.transform.rotation;
                cam.transform.SetPositionAndRotation(_diagView, Quaternion.LookRotation(_diagLook - _diagView));
                File.WriteAllBytes(Path.Combine(outDir, $"{name}_trample_{tag}_raised.png"), Render(cam, w, h));
                cam.transform.SetPositionAndRotation(keep, keepR);
            }

            if (cs > 0f)
            {
                float sa = cs - 30f, da = cside * 3f, sb = cs + 6f, db = cside * (cd + 20f);
                yield return Drive(sa, da, sb, db, 0.35f);
                Debug.Log($"[TrampleDiag] corn: drove ({sa:F0},{da:F1}) -> ({sb:F0},{db:F1}); _OLD_TrampleArea={Shader.GetGlobalVector("_OLD_TrampleArea")}");
                File.WriteAllBytes(Path.Combine(outDir, name + "_trample_corn_chase.png"), Render(cam, w, h));
                Raised("corn", sa + 12f, da + cside * 9f, sb, db);
                var cornView = _diagView; var cornLook = _diagLook;
                if (gs > 0f)
                {
                    float ga = gs - 18f, gda = gside * 2.5f, gb = gs + 4f, gdb = gside * (gd + 3f);
                    yield return Drive(ga, gda, gb, gdb, 0.35f);
                    Debug.Log($"[TrampleDiag] verge grass: drove ({ga:F0},{gda:F1}) -> ({gb:F0},{gdb:F1})");
                    File.WriteAllBytes(Path.Combine(outDir, name + "_trample_grass_chase.png"), Render(cam, w, h));
                    Raised("grass", ga, gda, gb, gdb);
                }
                _diagView = cornView; _diagLook = cornLook;   // the restart frame looks at the corn lane again
            }
        }

        // DIAG (diag-grass-capture only): the owner's "trees and bushes glitch and re-render". The robot driver drives
        // the level on (the real sim, attract), and every frame is saved at 30 fps with what it cost: the time of the
        // session's update and of the render, the instances handed to RenderMeshInstanced, and each kind's per-version
        // counts (SceneryView.DiagReport).
        private IEnumerator DriveCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h, int frames)
        {
            string dir = Path.Combine(outDir, "drive");
            Directory.CreateDirectory(dir);
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                SceneryView.DiagDrawnRead();
                SceneryView.DiagFrame = true;
                float t0 = Time.realtimeSinceStartup;
                session.Update(Time.captureDeltaTime, false);
                float t1 = Time.realtimeSinceStartup;
                long drawn = SceneryView.DiagDrawnRead();
                File.WriteAllBytes(Path.Combine(dir, $"f{f:0000}.png"), Render(cam, w, h));
                float t2 = Time.realtimeSinceStartup;
                var b = session.Sim.Player;
                Debug.Log($"[DriveDiag] f={f} t={f / 30f:F2} s={b.Loc.MainS:F1} d={b.Loc.D:F1} kmh={b.ForwardSpeed * 3.6f:F0} drawn={drawn} updateMs={(t1 - t0) * 1000f:F1} renderMs={(t2 - t1) * 1000f:F0} kinds: {SceneryView.DiagReport()}");
            }
        }

        // DIAG (diag-grass-capture only): the screen-door crossfade between a plant's versions. The car is put so the chase
        // camera stands at the distance asked from a cottonwood (190 m, 630 m) or a bush (75 m), facing it, with the sim
        // held; a frame as the game shows it and one zoomed in (a narrow field of view: the versions go by distance, so the
        // zoom shows the same choice larger).
        private IEnumerator FadeCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            var def = session.Def;
            var land = new Landscape(def);
            var plan = new SceneryPlan(land);
            var all = new List<ScenePiece>(plan.Pieces);
            foreach (var pp in def.Props) { var wp = def.Track.Paths[pp.Path].WorldAt(pp.S, pp.D); all.Add(new ScenePiece(pp.Model, wp.X, wp.Z, 0f)); }
            var main = def.Track.Main;
            float s0 = session.Sim.Player.Loc.MainS;
            float Ground(float x, float z) => def.Track.PropGround(new System.Numerics.Vector2(x, z), land.Height);
            // A plant near the road ahead, as alone as can be found: nothing of its kind within 25 m.
            ScenePiece? Pick(string model, float minS)
            {
                ScenePiece? best = null; float bestD = 1e9f;
                foreach (var q in all)
                {
                    if (q.Model != model) continue;
                    bool lonely = true;
                    foreach (var o in all) { if (o.Model != model || (o.X == q.X && o.Z == q.Z)) continue; float dx = o.X - q.X, dz = o.Z - q.Z; if (dx * dx + dz * dz < 625f) { lonely = false; break; } }
                    if (!lonely) continue;
                    for (float t = minS; t < minS + 1500f && t < main.Length - 2f; t += 25f)
                    {
                        var c = main.WorldAt(t, 0f); float dx = q.X - c.X, dz = q.Z - c.Z, dd = dx * dx + dz * dz;
                        if (dd < 40f * 40f && dd < bestD) { bestD = dd; best = q; }
                    }
                }
                return best;
            }
            IEnumerator Shot(string tag, ScenePiece p, float dist, float height)
            {
                var c = main.WorldAt(main.Length * 0.5f, 0f);   // look from the land's middle side of the plant
                var dir = new Vector3(p.X - c.X, 0f, p.Z - c.Z).normalized;
                float camBack = 5.5f;   // the chase camera sits about this far behind the car
                var carAt = new Vector3(p.X, 0f, p.Z) - dir * (dist - camBack);
                carAt.y = Ground(carAt.x, carAt.z);
                session.DiagTeleport(new System.Numerics.Vector3(carAt.x, carAt.y, carAt.z), Mathf.Atan2(dir.x, dir.z));
                for (int i = 0; i < 60; i++) { yield return null; session.DiagTeleport(new System.Numerics.Vector3(carAt.x, carAt.y, carAt.z), Mathf.Atan2(dir.x, dir.z)); session.Update(0f, false); }
                var plantAt = new Vector3(p.X, Ground(p.X, p.Z) + height * 0.5f, p.Z);
                float real = Vector3.Distance(cam.transform.position, new Vector3(p.X, cam.transform.position.y, p.Z));
                File.WriteAllBytes(Path.Combine(outDir, $"{name}_fade_{tag}.png"), Render(cam, w, h));
                float fov = cam.fieldOfView; var rot = cam.transform.rotation; var at = cam.transform.position;
                // Raised 15 m over the corn walls between (the distance changes by under 1%; the versions were chosen
                // for this spot in the update just run).
                cam.transform.position = at + Vector3.up * 15f;
                cam.transform.rotation = Quaternion.LookRotation(plantAt - cam.transform.position);
                cam.fieldOfView = Mathf.Clamp(Mathf.Rad2Deg * 2f * Mathf.Atan(height * 0.9f / real), 0.5f, 60f);
                File.WriteAllBytes(Path.Combine(outDir, $"{name}_fade_{tag}_zoom.png"), Render(cam, w, h));
                cam.fieldOfView = fov; cam.transform.rotation = rot; cam.transform.position = at;
                Debug.Log($"[FadeDiag] {tag}: {p.Model} at ({p.X:F0},{p.Z:F0}); camera {real:F0} m from it (asked {dist}); zoom fov {Mathf.Rad2Deg * 2f * Mathf.Atan(height * 0.9f / real):F1}");
            }
            var tree = Pick("tree_cottonwood", s0 + 50f);
            var bush = Pick("bush", s0 + 50f);
            Debug.Log($"[FadeDiag] cottonwood {(tree.HasValue ? $"({tree.Value.X:F0},{tree.Value.Z:F0})" : "none")}; bush {(bush.HasValue ? $"({bush.Value.X:F0},{bush.Value.Z:F0})" : "none")}");
            if (tree.HasValue)
            {
                foreach (float d in new[] { 150f, 190f, 230f, 630f }) yield return Shot($"cottonwood_{d:F0}m", tree.Value, d, 16f);
            }
            if (bush.HasValue)
            {
                foreach (float d in new[] { 60f, 75f, 90f }) yield return Shot($"bush_{d:F0}m", bush.Value, d, 2.5f);
            }
        }

        // DIAG: a roadside tree broken by driving into it (the real sim, full throttle, straight), then a checkpoint restart.
        private IEnumerator BreakCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            float s0 = session.Sim.Player.Loc.MainS;
            Obstacle target = null;
            foreach (var o in session.Sim.Obstacles)
                if (o.Placement >= 0 && o.Breakable && !o.Broken && o.Model != null && o.Model.StartsWith("tree") && o.MainS > s0 - 200f && o.MainS < s0 + 2000f)
                { target = o; break; }
            if (target == null) { Debug.Log("[BreakDiag] no breakable tree found"); yield break; }
            var main = session.Def.Track.Main;
            var c = target.Center;
            var on = main.WorldAt(target.MainS - 30f, 0f);
            var dir = new Vector2(c.X - on.X, c.Y - on.Z).normalized;
            var start = new System.Numerics.Vector3(c.X - dir.x * 22f, on.Y, c.Y - dir.y * 22f);
            float yaw = Mathf.Atan2(dir.x, dir.y);
            Debug.Log($"[BreakDiag] target {target.Model} placement={target.Placement} at ({c.X:F1},{c.Y:F1}) s={target.MainS:F0} momentum to break={target.BreakMomentum}");
            session.DiagTeleport(start, yaw);
            for (int i = 0; i < 30; i++) { yield return null; session.DiagTeleport(start, yaw); session.Update(0f, false); }
            File.WriteAllBytes(Path.Combine(outDir, $"{name}_break_0_before.png"), Render(cam, w, h));
            session.Sim.Player.Velocity = new System.Numerics.Vector2(dir.x, dir.y) * 26f;
            session.DiagCmd = new PlayerCommands { Drive = new DriveInput { Throttle = 1f } };
            bool shot = false;
            for (int f = 0; f < 75; f++)
            {
                yield return null;
                session.Update(Time.captureDeltaTime, false);
                if (target.Broken && !shot) { shot = true; Debug.Log($"[BreakDiag] broken at frame {f}"); File.WriteAllBytes(Path.Combine(outDir, $"{name}_break_1_impact.png"), Render(cam, w, h)); }
                if (f == 30) File.WriteAllBytes(Path.Combine(outDir, $"{name}_break_2_after1s.png"), Render(cam, w, h));
            }
            session.DiagCmd = null;
            Debug.Log($"[BreakDiag] after the run: broken={target.Broken}; BrokenProps has it={session.Sim.Progress.BrokenProps.Contains(target.Placement)}");
            session.RestartFromCheckpoint();
            bool stillThere = false;
            foreach (var o in session.Sim.Obstacles) if (o.Placement == target.Placement && !o.Broken) stillThere = true;
            Debug.Log($"[BreakDiag] after RestartFromCheckpoint ({session.Sim.CheckpointName}): the tree's obstacle back={stillThere}");
            session.DiagTeleport(start, yaw);
            for (int i = 0; i < 45; i++) { yield return null; session.DiagTeleport(start, yaw); session.Update(0f, false); }
            File.WriteAllBytes(Path.Combine(outDir, $"{name}_break_3_after_restart.png"), Render(cam, w, h));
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
