using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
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
    /// Options: <c>-lookShots 3:700,3:1600,3:4200,6:1300,6:2700</c> (level:metres on the main road; these by default, the
    /// look test's standing set), <c>-lookSize 2868x1320</c> (iPhone 17 Pro Max), <c>-lookTier 2</c> (High),
    /// <c>-lookSettle 4</c> (seconds driven before each frame), <c>-lookTimeout 900</c> (seconds before it gives up),
    /// <c>-lookBurst 6</c> and <c>-lookEvery 0.5</c> (a run of frames a shot, so many seconds apart, as
    /// &lt;level&gt;_&lt;metres&gt;_&lt;n&gt;.png: how the camera moves through a bend or a drift), <c>-lookDrift 1</c> (the
    /// robot holds the handbrake through tight bends, AutoDriver.DriftBends).
    /// The dead at the car (owner, 30 Nov 2026: "The zombies are not attacking the car sometimes. Also the attacks are not
    /// realistic"): <c>-lookCrowd 16</c> parks the car where each shot starts and brings that many of the dead at it from
    /// 4 to 9 m round it; <c>-lookRiders 1</c> puts one on the bonnet, one on the boot and one at each door (they hold on
    /// five seconds or so, so keep the settle short); <c>-lookOrbit 0,90,180,270</c> renders each frame again from those
    /// angles round the car (degrees from behind it, clockwise from above), <c>-lookOrbitDist 6</c> metres off and
    /// <c>-lookOrbitHeight 1.7</c> up, as &lt;frame&gt;_a&lt;angle&gt;.png.
    /// A page's end (docs/NINE_LEVELS.md): <c>-lookPanel 1</c> drives on after each shot's frames until the page is
    /// finished, taking a frame every <c>-lookEvery</c> seconds through its Panel Run (&lt;frame&gt;_run&lt;n&gt;.png), then
    /// freezes into June's panel and takes it, gutter, balloon and ticks and all, as they come in
    /// (&lt;frame&gt;_panel&lt;n&gt;.png). Start the shot a little before the page's Panel Run. The panel's drawing needs a run
    /// with a screen (OnGUI never runs in batch mode): in batch mode it says so and keeps the frame alone
    /// (&lt;frame&gt;_panel&lt;n&gt;_frame.png).
    /// Time steps by a fixed 1/30 s a frame (Time.captureDeltaTime), so a slow machine takes the same frames as a fast one.
    /// Silent: it makes no audio director and mutes the listener.
    /// </summary>
    public sealed class LookCapture : MonoBehaviour
    {
        public const string DefaultShots = "3:700,3:1600,3:4200,6:1300,6:2700";

        public static string OutDir
        {
            get
            {
                string a = Arg("-lookCapture");
                return !string.IsNullOrEmpty(a) ? a : Environment.GetEnvironmentVariable("OLD_LOOK_CAPTURE");
            }
        }

        public static bool Requested => !string.IsNullOrEmpty(OutDir);

        /// <summary>
        /// Whether this run is a look capture, read once. The Unity checks' diagnostic logs (DIAG: load times, scenery
        /// counts, PHOTO presses) run only then, never in the game itself.
        /// </summary>
        public static readonly bool Active = Requested;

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
            SceneryView.DiagEvery = Arg("-sceneryDiag") != null;   // DIAG: per-frame scenery counts
            int burst = Mathf.Max(1, (int)FloatArg("-lookBurst", 1f));
            float every = FloatArg("-lookEvery", 0.5f);
            bool drift = FloatArg("-lookDrift", 0f) > 0.5f;
            float timeout = FloatArg("-lookTimeout", 900f);
            int tier = (int)FloatArg("-lookTier", GraphicsTier.High);
            int crowd = (int)FloatArg("-lookCrowd", 0f);
            bool riders = FloatArg("-lookRiders", 0f) > 0.5f;
            var orbit = ParseAngles(Arg("-lookOrbit"));
            float orbitDist = FloatArg("-lookOrbitDist", 6f), orbitHeight = FloatArg("-lookOrbitHeight", 1.7f);
            bool panelRun = FloatArg("-lookPanel", 0f) > 0.5f;
            var shots = ParseShots(Arg("-lookShots") ?? Environment.GetEnvironmentVariable("OLD_LOOK_SHOTS") ?? DefaultShots);
            Debug.Log($"[LookCapture] {shots.Count} shots at {w}x{h}, tier {tier}, {settle} s settle, into {outDir}");

            AudioListener.volume = 0f;
            // Keep running without the window's focus: under a virtual screen (Xvfb) nothing gives it focus, and a
            // player that pauses for it never takes a frame (a run with a screen hung, 30 Nov 2026).
            Application.runInBackground = true;
            Time.captureDeltaTime = 1f / 30f;
            float started = Time.realtimeSinceStartup;
            GraphicsTier.Apply(tier);
            if (Arg("-diagInside") != null) { ComicMaterials.InsideFaces = FloatArg("-diagInside", 1f) > 0.5f; Debug.Log($"[LookCapture] DIAG InsideFaces={ComicMaterials.InsideFaces}"); }   // DIAG
            var cam = ChaseCamera.Create(transform);
            cam.Cam.aspect = w / (float)h;          // the phone's frame, whatever this machine's screen is
            var post = cam.gameObject.AddComponent<ComicPostFX>();
            post.Tier = GraphicsTier.Current;
            var sky = SkyRig.Create(transform);
            if (sky != null && sky.Sun != null) RenderSettings.sun = sky.Sun;
            var input = gameObject.AddComponent<InputRouter>();

            var manifest = new StringBuilder("[\n");
            int done = 0, failed = 0;
            if (Arg("-diagVoices") != null) VoiceCheck();   // DIAG
            foreach (var (level, metres) in shots)
            {
                DriveSession session = null;
                string name = $"L{level}_{Mathf.RoundToInt(metres)}";
                try
                {
                    var diagSw = System.Diagnostics.Stopwatch.StartNew(); var diagLv = LevelRegistry.Build(level); long diagBuild = diagSw.ElapsedMilliseconds; // DIAG
                    session = new DriveSession(diagLv, LevelRegistry.StartRun(level), metres, cam, post, sky, input, true);
                    Debug.Log($"[LoadDiag] {name} build={diagBuild}ms session={diagSw.ElapsedMilliseconds - diagBuild}ms total={diagSw.ElapsedMilliseconds}ms"); // DIAG
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LookCapture] {name}: could not start the level: {e}");
                    failed++;
                    continue;
                }
                if (session.Bot != null) session.Bot.DriftBends = drift;
                if (session.Bot != null && Arg("-diagOverlook") != null) session.Bot.StopAtOverlooks = true;   // DIAG: stage the overlook stop
                string diagCar = Arg("-diagCar");   // DIAG: show another car as the player's (page 7's swap, any id)
                if (diagCar != null) { session.Sim.SwapCar(diagCar); session.Update(Time.captureDeltaTime, false); yield return null; }
                string diagUp = Arg("-diagUpgrades");   // DIAG: bolt these upgrades onto the player's car (comma list of ids)
                if (diagUp != null) session.PlayerView.SetUpgrades(diagUp.Split(','));
                if (Arg("-diagGear") != null)   // DIAG: an oil slick, caltrops and a scrap pickup on the road by the parked car
                {
                    var pc = session.Sim.Player; session.Parked = true; pc.Velocity = System.Numerics.Vector2.Zero;
                    System.Numerics.Vector3 At(float side, float fwd) { var q = pc.ToWorld(new System.Numerics.Vector2(side, fwd)); return new System.Numerics.Vector3(q.X, pc.Position.Y, q.Y); }
                    session.Sim.Hazards.Add(new Hazard { Kind = HazardKind.OilSlick, Position = At(-1.8f, 7f), Radius = 3.3f, Life = 999f });
                    session.Sim.Hazards.Add(new Hazard { Kind = HazardKind.Caltrops, Position = At(2.2f, 9f), Radius = 2.8f, Life = 999f });
                    session.Sim.Pickups.Add(new Pickup { Id = 9901, Kind = PickupKind.Scrap, Position = At(0f, 12f), Amount = 10f });
                    Debug.Log("[GearDiag] slick, caltrops and scrap placed ahead of the car");
                }
                if (Arg("-diagStory") != null || Arg("-diagVoiceRun") != null)   // DIAG: the comic pages and the voices
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(1f / 30f, false); yield return null; }
                    if (Arg("-diagStory") != null) yield return StoryCapture(session, outDir, level, w, h);
                    else yield return VoiceRun(session, name, (int)FloatArg("-diagVoiceRun", 1800f));
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-allCars") != null)   // DIAG: every vehicle's lamps and wheels in the air
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(1f / 30f, false); yield return null; }
                    yield return AllCars(session, cam.Cam, outDir, w, h);
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-shotsCapture") != null || Arg("-fxLog") != null)   // DIAG: authored shots' frames and occlusion; effects' state
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(1f / 30f, false); yield return null; }
                    yield return ShotsAndFx(session, cam.Cam, outDir, name, w, h, (int)FloatArg("-shotFrames", 1500f));
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-beamWall") != null)   // DIAG: the low beam on a wall 5 m ahead of the parked car
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(1f / 30f, false); yield return null; }
                    yield return BeamWall(session, cam.Cam, outDir, name, w, h);
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-shakeCapture") != null)   // DIAG: phone-like uneven frames, the car's screen x, the camera's advance and roll
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(Time.captureDeltaTime, false); yield return null; }
                    yield return ShakeCapture(session, cam.Cam, outDir, name, w, h, (int)FloatArg("-shakeCapture", 2000f));
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-driveCapture") != null)   // DIAG (diag-grass-capture only): every frame of a drive, timed
                {
                    for (int f = 0; f < Mathf.RoundToInt(settle * 30f); f++) { session.Update(Time.captureDeltaTime, false); yield return null; }
                    yield return DriveCapture(session, cam.Cam, outDir, name, w, h, (int)FloatArg("-driveCapture", 150f));
                    session.Dispose();
                    yield return null;
                    continue;
                }
                if (Arg("-diagAdobe") != null)   // DIAG: where the level's adobe stands (model, s, d)
                    foreach (var pp in session.Def.Props)
                        if (pp.Model != null && pp.Model.StartsWith("adobe_") && pp.Path == 0)
                            Debug.Log($"[AdobeDiag] {pp.Model} s {pp.S:0.0} d {pp.D:0.0} yaw {pp.YawDeg:0}");
                if (crowd > 0 || riders) Stage(session, crowd, riders);
                for (int n = 0; n < burst; n++)
                {
                    int frames = Mathf.Max(1, Mathf.RoundToInt((n == 0 ? settle : every) * 30f));
                    for (int f = 0; f < frames; f++)
                    {
                        if (Arg("-diagNoGang") != null) foreach (var gu in session.Sim.Gangs.Units) gu.Removed = true;   // DIAG: no gang cars
                        if (Arg("-diagGangAhead") != null)   // DIAG: hold the first gang car this many metres ahead of the player
                        {
                            var pl = session.Sim.Player;
                            foreach (var gu in session.Sim.Gangs.Units)
                            {
                                if (!gu.Active) continue;
                                var at = pl.ToWorld(new System.Numerics.Vector2(0f, FloatArg("-diagGangAhead", 8f) + pl.Spec.HalfLength + gu.Body.Spec.HalfLength));
                                gu.Body.Position = new System.Numerics.Vector3(at.X, pl.Position.Y, at.Y);
                                gu.Body.Yaw = pl.Yaw; gu.Body.Velocity = pl.Velocity; gu.Body.YawRate = 0f;
                                break;
                            }
                        }
                        DiagPin(session);   // DIAG
                        session.Update(Time.captureDeltaTime, false);
                        DiagLand(session, cam.Cam, post, null);   // DIAG
                        yield return null;
                        if (Time.realtimeSinceStartup - started > timeout) break;
                    }
                    // Not WaitForEndOfFrame: in a batch-mode editor (Unity in Docker, 29 Nov 2026) it never resumed and the
                    // capture hung an hour before its first shot. Render() draws the camera into its own target, so the
                    // next frame will do, after one more update: the scenery queues its instanced draws during the
                    // session's update, and the frame that renders must queue them again.
                    yield return null;
                    string frame0 = burst > 1 ? name + "_" + n : name;
                    try
                    {
                        DiagPin(session);   // DIAG
                        session.Update(Time.captureDeltaTime, false);
                        SeatDiag(session, frame0);   // DIAG
                        if (Arg("-diagHeadlightsOff") != null && session.PlayerView != null) session.PlayerView.SetHeadlights(false);   // DIAG: shoot the night with the car dark
                        if (Arg("-diagLights") != null) LightsLog(session, frame0);   // DIAG
                        GraderDiag(session, frame0);   // DIAG
                        int views = orbit.Count > 0 ? orbit.Count : 1;
                        for (int v = 0; v < views; v++)
                        {
                            string frame = frame0;
                            if (orbit.Count > 0)
                            {
                                frame += "_a" + Mathf.RoundToInt(orbit[v]);
                                var car = DiagTarget(session, frame) ?? session.PlayerView.transform;   // DIAG: -diagTarget
                                string camAt = Arg("-diagCamAt");   // DIAG: "s,d,h,lookS,lookD": a camera stood over the road
                                if (camAt != null)
                                {
                                    var q = Array.ConvertAll(camAt.Split(','), x => float.Parse(x, CultureInfo.InvariantCulture));
                                    var tr = session.Def.Track.Main;
                                    cam.transform.position = Conv.V(tr.WorldAt(q[0], q[1], q[2]));
                                    cam.transform.LookAt(Conv.V(tr.WorldAt(q[3], q[4], 0f)));
                                    frame += "_camAt";
                                    string f2 = Path.Combine(outDir, frame + ".png");
                                    File.WriteAllBytes(f2, Render(cam.Cam, w, h)); done++;
                                    Debug.Log($"[LookCapture] {frame}: {f2}");
                                    continue;
                                }
                                var back = Quaternion.Euler(0f, car.eulerAngles.y + orbit[v], 0f) * Vector3.back;
                                cam.transform.position = car.position + back * orbitDist + Vector3.up * orbitHeight;
                                cam.transform.LookAt(car.position + Vector3.up * 0.8f);
                                if (Arg("-lookPitchUp") != null) cam.transform.rotation = Quaternion.Euler(-FloatArg("-lookPitchUp", 35f), cam.transform.eulerAngles.y, 0f);   // DIAG: look up at the sky
                                string pick = Arg("-diagPick");   // DIAG: "x,y" in -lookSize pixels from the top left: the renderer at that pixel
                                if (pick != null) DiagPick(session, cam.Cam, pick, w, h, frame);
                            }
                            string file = Path.Combine(outDir, frame + ".png");
                            DiagLand(session, cam.Cam, post, frame);   // DIAG: -diagLand A..F
                            var dustCopies = DustDiagBefore(session, cam.Cam, frame);   // DIAG: -diagDust
                            File.WriteAllBytes(file, Render(cam.Cam, w, h));
                            DustDiagAfter(dustCopies, frame);   // DIAG
                            if (Arg("-diagGrader") != null) GraderDiag(session, frame + " (after render)");   // DIAG
                            bool night = session.Def.Time == TimeOfDay.Night;
                            if (done > 0) manifest.Append(",\n");
                            manifest.Append($"  {{\"path\": \"{frame}.png\", \"group\": \"{(night ? "night" : "day")}\", \"level\": {level}, " +
                                            $"\"metres\": {metres.ToString(CultureInfo.InvariantCulture)}, \"title\": \"{(session.Def.Title ?? "").Replace("\"", "'")}\"}}");
                            done++;
                            Debug.Log($"[LookCapture] {frame}: {file}");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[LookCapture] {frame0}: could not render or save: {e}");
                        failed++;
                    }
                }
                if (panelRun && session.Def.Panel != null)
                {
                    int runFrames = 0, every30 = Mathf.Max(1, Mathf.RoundToInt(every * 30f)), left = 150 * 30;
                    for (int f = 0; left > 0 && session.Sim.Outcome == LevelOutcome.Running; f++, left--)
                    {
                        session.Update(Time.captureDeltaTime, false);
                        yield return null;
                        if (session.Sim.InPanelRun && f % every30 == 0)
                        {
                            yield return null;
                            session.Update(Time.captureDeltaTime, false);
                            File.WriteAllBytes(Path.Combine(outDir, $"{name}_run{runFrames++}.png"), Render(cam.Cam, w, h));
                        }
                    }
                    var g = session.Sim.Grade;
                    Debug.Log($"[LookCapture] {name}: page {(session.Sim.Outcome == LevelOutcome.Complete ? "finished" : "not finished")}, " +
                              $"{runFrames} run frames; ticks Arrived {g.Arrived} Ink {g.Ink} (best drift {g.BestDrift:0.0} s) Kept {g.Kept}");
                    if (session.Sim.Outcome == LevelOutcome.Complete) yield return PanelScreens(session, cam.Cam, post, outDir, name, w, h);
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

        private PanelFreeze _freeze;
        private RenderTexture _panelShot;   // a frame waiting for the panel to be drawn over it (OnGUI)
        private string _panelFile;

        /// <summary>
        /// The panel's screens as the ticks come in, at the capture's size. The camera's frame (pencil grey, colouring in)
        /// goes into a texture; OnGUI draws the panel's gutter, caption, balloon and ticks over it in that texture's own
        /// pixels (ComicGui.Canvas) and reads it back. Nothing waits for the end of a frame or reads the screen.
        /// OnGUI never runs in batch mode (Unity check, 30 Nov 2026): there it says so and keeps the frame alone, so
        /// the panel's drawing needs a run with a screen (Xvfb, no -batchmode).
        /// </summary>
        private IEnumerator PanelScreens(DriveSession session, Camera cam, ComicPostFX post, string outDir, string name, int w, int h)
        {
            Debug.Log($"[LookCapture] {name}: the panel's screens at {w}x{h} (batch mode {Application.isBatchMode})");
            ComicGui.Canvas = new Vector2(w, h);
            _freeze = new PanelFreeze(session, post);
            {   // DIAG: the panel at the instant it freezes, before the shutter flash and the pencil grey come in
                session.Update(0f, true);
                _freeze.Hold();
                float fl = post != null ? post.Flash : 0f, de = post != null ? post.Desaturate : 0f;
                if (post != null) { post.Flash = 0f; post.Desaturate = 0f; }
                string fs = Path.Combine(outDir, $"{name}_panelstart.png");
                File.WriteAllBytes(fs, Render(cam, w, h));
                if (post != null) { post.Flash = fl; post.Desaturate = de; }
                Debug.Log($"[LookCapture] {name}_panelstart (flash 0, desaturate 0; the freeze set flash {fl:0.00}, desaturate {de:0.00}): {fs}");
            }
            float[] at = { 0.2f, 1.0f, 2.0f, 3.4f };
            float now = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                while (now < at[i]) { _freeze.Update(1f / 30f); now += 1f / 30f; session.Update(0f, true); yield return null; }
                session.Update(0f, true);   // the scenery queued for this frame's render (WorldView.Hold)
                _freeze.Hold();             // the frozen frame, exactly as it froze
                SeatDiag(session, $"{name}_panel{i}");   // DIAG: -diagLights at the freeze
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prev;
                _panelFile = Path.Combine(outDir, $"{name}_panel{i}.png");
                _panelShot = rt;
                for (int f = 0; f < 30 && _panelShot != null; f++) yield return null;
                if (_panelShot != null)
                {
                    _panelShot = null;
                    Debug.LogWarning($"[LookCapture] {name}_panel{i}: OnGUI drew nothing in 30 frames; kept the frame without the panel");
                    File.WriteAllBytes(Path.Combine(outDir, $"{name}_panel{i}_frame.png"), Read(rt));
                }
                RenderTexture.ReleaseTemporary(rt);
            }
            _freeze.Dispose();
            _freeze = null;
            ComicGui.Canvas = null;
        }

        private RenderTexture _hudShot; private DriveSession _hudSession; private string _hudFile;   // DIAG
        private void OnGUI()
        {
            StoryGui();   // DIAG
            if (_hudShot != null && Event.current.type == EventType.Repaint)   // DIAG: the HUD over a held frame
            {
                var active = RenderTexture.active;
                RenderTexture.active = _hudShot;
                ComicGui.Canvas = new Vector2(_hudShot.width, _hudShot.height);
                try { _hudSession.DrawHud(); } catch (Exception e) { Debug.LogWarning("[CueDiag] HUD draw: " + e.Message); }
                ComicGui.Canvas = null;
                File.WriteAllBytes(_hudFile, Read(_hudShot));
                RenderTexture.active = active;
                Debug.Log($"[CueDiag] HUD frame: {_hudFile}");
                _hudShot = null;
            }
            if (_freeze == null) return;
            if (_panelShot != null && Event.current.type == EventType.Repaint)
            {
                // Over the waiting frame instead of the screen, and read back.
                var active = RenderTexture.active;
                RenderTexture.active = _panelShot;
                _freeze.Draw();
                File.WriteAllBytes(_panelFile, Read(_panelShot));
                RenderTexture.active = active;
                Debug.Log($"[LookCapture] {Path.GetFileNameWithoutExtension(_panelFile)}: {_panelFile}");
                _panelShot = null;
            }
        }

        // DIAG (diag-grass-capture only): every frame of a drive at 30 fps, with the session update's time, the render's
        // time, the instances handed to RenderMeshInstanced and each kind's per-version counts.
        private IEnumerator DriveCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h, int frames)
        {
            string dir = Path.Combine(outDir, name + "_drive");
            Directory.CreateDirectory(dir);
            bool cue = Arg("-diagCue") != null;   // DIAG: drive as a player (no robot), log the drift cue each frame
            float tapAt = FloatArg("-diagCueTap", -1f);
            float cueReal = -1f; bool tapped = false; int tapHold = 0; int hudShots = 0;
            bool cueHud = Arg("-diagCueHud") != null;
            if (cueHud) InputRouter.DiagForceTouch = true;
            var drive = new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = FloatArg("-diagThrottle", 0.7f) } };
            float everyM = FloatArg("-driveEveryM", 0f);   // DIAG: render only when the car passes each everyM metres
            var allFrom = ParseAngles(Arg("-driveAll"));     // DIAG: "a,b": render every frame while a <= s <= b
            var hudAt = ParseAngles(Arg("-diagHudAt"));      // DIAG: HUD shots (the DRIFT button) when the car passes these metres
            float prevS = session.Sim.Player.Loc.MainS;
            if (cue) { session.DiagSetAttract(false); session.DiagCmd = drive; }
            int evF = 0; LevelSim.DiagOnEmit = e => Debug.Log($"[EventDiag] {name} f={evF} s={session.Sim.Player.Loc.MainS:F1} type={e.Type} text={e.Text} value={e.Value:F2}");
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                SceneryView.DiagDrawnRead();
                evF = f;
                float t0 = Time.realtimeSinceStartup;
                if (cue)
                {
                    var c = session.Sim.DriftCue;
                    if (c.Active && cueReal < 0f) cueReal = 0f;
                    bool tap = c.Active && tapAt >= 0f && !tapped && cueReal >= tapAt;
                    if (tap) { tapped = true; tapHold = 4; }
                    if (tapHold > 0) { tap = true; tapHold--; }   // held 4 frames: at a quarter speed a frame is less than a sim step
                    var cmd = drive; cmd.Drift = tap; session.DiagCmd = cmd;
                    // the game's own clock: a frame of real time is Time.timeScale of game time
                    session.Update(Time.captureDeltaTime * Time.timeScale, false);
                    if (cueReal >= 0f) cueReal += Time.captureDeltaTime;
                    if (!c.Active && cueReal >= 0f && !tap) { if (cueReal > 0f) Debug.Log($"[CueDiag] {name} cue ended after {cueReal:F2} real s, tapped={tapped}"); cueReal = -1f; tapped = false; }
                    if (cueHud && c.Active && hudShots < 6 && f % 4 == 0)   // DIAG: the screen with the HUD (the DRIFT ripple), as a player sees it
                    {
                        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        var prevT = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prevT;
                        _hudShot = rt; _hudSession = session; _hudFile = Path.Combine(outDir, $"{name}_cuehud{hudShots}.png"); hudShots++;
                        for (int k = 0; k < 30 && _hudShot != null; k++) yield return null;
                        if (_hudShot != null) { Debug.LogWarning("[CueDiag] OnGUI drew nothing (batch mode?)"); _hudShot = null; }
                        RenderTexture.ReleaseTemporary(rt);
                    }
                    var pb = session.Sim.Player;
                    Debug.Log($"[CueDiag] {name} f={f} s={pb.Loc.MainS:F1} d={pb.Loc.D:F2} holding={c.Holding} kmh={pb.ForwardSpeed * 3.6f:F0} active={c.Active} waited={c.Waited:F2} timeScale={Time.timeScale:F2} tap={tap} drifting={pb.Drifting} yawRate={pb.YawRate:F2}");
                }
                else session.Update(Time.captureDeltaTime, false);
                float t1 = Time.realtimeSinceStartup;
                long drawn = SceneryView.DiagDrawnRead();
                long sceneryTris = SceneryView.DiagTrisRead();
                float sNow = session.Sim.Player.Loc.MainS;
                bool want = everyM <= 0f && allFrom.Count < 2;
                if (FloatArg("-driveEveryF", 0f) > 0f) want = f % (int)FloatArg("-driveEveryF", 30f) == 0;
                if (everyM > 0f && Mathf.Floor(sNow / everyM) != Mathf.Floor(prevS / everyM)) want = true;
                if (allFrom.Count >= 2 && sNow >= allFrom[0] && sNow <= allFrom[1]) want = true;
                foreach (float hv in hudAt)
                    if (prevS < hv && sNow >= hv)
                    {
                        var rt2 = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        var pt2 = cam.targetTexture; cam.targetTexture = rt2; cam.Render(); cam.targetTexture = pt2;
                        _hudShot = rt2; _hudSession = session; _hudFile = Path.Combine(outDir, $"{name}_hud_s{Mathf.RoundToInt(hv)}.png");
                        for (int k = 0; k < 30 && _hudShot != null; k++) yield return null;
                        if (_hudShot != null) { Debug.LogWarning("[CueDiag] OnGUI drew nothing (batch mode?)"); _hudShot = null; }
                        RenderTexture.ReleaseTemporary(rt2);
                        Debug.Log($"[CueDiag] {name} HUD at s={sNow:F1} holding={session.Sim.DriftCue.Holding} active={session.Sim.DriftCue.Active}");
                    }
                prevS = sNow;
                if (FloatArg("-driveStopS", 1e9f) < sNow) { Debug.Log($"[CueDiag] {name} stop at s={sNow:F1} f={f}"); break; }
                if (want)
                {
                    File.WriteAllBytes(Path.Combine(dir, $"f{f:0000}.png"), Render(cam, w, h));
                    PoseDiag(session, cam, w, h, name, f);
                    if (Arg("-diagGrader") != null) GraderDiag(session, $"{name}_f{f}");
                }
                float t2 = Time.realtimeSinceStartup;
                var b = session.Sim.Player;
                var vpo = cam.WorldToViewportPoint(session.PlayerView.transform.position + Vector3.up * 0.6f);
                Debug.Log($"[DriveDiag] {name} f={f} t={f / 30f:F2} s={b.Loc.MainS:F1} d={b.Loc.D:F1} kmh={b.ForwardSpeed * 3.6f:F0} holding={session.Sim.HoldingAtOverlook} stargazing={session.Sim.Stargazing} camPitch={Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x):F2} camYaw={cam.transform.eulerAngles.y:F1} carY={vpo.y:F4} carX={vpo.x:F4} carZ={vpo.z:F1} drawn={drawn} updateMs={(t1 - t0) * 1000f:F1} renderMs={(t2 - t1) * 1000f:F0}");
                if (f % 30 == 0) TriDiag(name, f, drawn, sceneryTris);   // DIAG: after the timing
            }
        }

        /// <summary>The camera's frame as the screen would get it, film and all, as a PNG.</summary>

        // DIAG: -diagLand A..F, one change at a time, for the night land's brightness (14 Dec 2026). A as is; B no ground
        // photos (_OLD_GroundOn 0); C the Sun off; D ambient sky and ground black; E every light but the Sun off; F
        // ComicPostFX off. With a frame name it also prints the lighting the frame is drawn with.
        private static Light DiagSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            Light best = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Directional && (best == null || l.intensity > best.intensity)) best = l;
            return best;
        }

        private void DiagLand(DriveSession session, Camera cam, ComicPostFX post, string frame)
        {
            string v = Arg("-diagLand");
            if (v == null) return;
            var sun = DiagSun();
            if (v == "B") Shader.SetGlobalVector("_OLD_GroundOn", Vector4.zero);
            if (v == "C" && sun != null) sun.enabled = false;
            if (v == "D") { Shader.SetGlobalColor("_OLD_AmbientSky", Color.black); Shader.SetGlobalColor("_OLD_AmbientGround", Color.black); }
            if (v == "E") foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l != sun && l.enabled) l.enabled = false;
            if (v == "F" && post != null) post.enabled = false;
            if (frame == null) return;
            var ci = CultureInfo.InvariantCulture;
            string V4(Vector4 x) => string.Format(ci, "({0:0.0000}, {1:0.0000}, {2:0.0000}, {3:0.0000})", x.x, x.y, x.z, x.w);
            var sb = new StringBuilder();
            sb.Append($"[LandDiag] {frame} variant {v}\n");
            if (sun != null) sb.Append($"  Sun '{sun.name}' enabled {sun.enabled} color {V4(sun.color)} intensity {sun.intensity.ToString("0.0000", ci)} colour x intensity linear {V4(sun.color.linear * sun.intensity)}\n");
            else sb.Append("  Sun: none found\n");
            sb.Append($"  lightsUseLinearIntensity {UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity} colorSpace {QualitySettings.activeColorSpace} camera allowHDR {cam.allowHDR} post enabled {(post != null ? post.enabled.ToString() : "none")}\n");
            foreach (var n in new[] { "_OLD_AmbientSky", "_OLD_AmbientGround", "_OLD_FogColor", "_OLD_FogParams", "_OLD_LandDetail", "_OLD_GroundOn", "_OLD_Wet" })
                sb.Append($"  {n} {V4(Shader.GetGlobalVector(n))}\n");
            sb.Append($"  _OLD_RimStrength {Shader.GetGlobalFloat("_OLD_RimStrength").ToString("0.0000", ci)}\n");
            var crop = Shader.GetGlobalVectorArray("_OLD_CropBase");
            if (crop == null) sb.Append("  _OLD_CropBase: not set\n");
            else for (int i = 0; i < crop.Length; i++) sb.Append($"  _OLD_CropBase[{i}] {V4(crop[i])}\n");
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.enabled && l.gameObject.activeInHierarchy)
                    sb.Append($"  light '{l.name}' {l.type} intensity {l.intensity.ToString("0.0000", ci)} color {V4(l.color)} range {l.range.ToString("0.0", ci)} cullingMask {l.cullingMask}\n");
            var land = GameObject.Find("Land");
            if (land == null) sb.Append("  Land: not found\n");
            else
            {
                var mrs = land.GetComponentsInChildren<MeshRenderer>(true);
                sb.Append($"  Land MeshRenderers {mrs.Length}\n");
                for (int i = 0; i < Mathf.Min(4, mrs.Length); i++)
                {
                    var m = mrs[i].sharedMaterial;
                    sb.Append($"  land[{i}] '{mrs[i].name}' enabled {mrs[i].enabled} material '{(m != null ? m.name : "none")}' shader '{(m != null && m.shader != null ? m.shader.name : "none")}'\n");
                }
            }
            Debug.Log(sb.ToString());
        }


        // ================================================================ DIAG: the comic pages and the voices (f552ae7)
        // -diagStory: every page of this level's intro and outro (Cutscenes.For, bond -diagBond, 100 by default), played
        // at fixed 1/30 s steps; a screenshot of the page as each panel has slid in (_in) and once its last line is said
        // (_full; the last panel's is the page's end); a log of every voice cue and each panel's timing. -diagRecord
        // "l1_intro,l2_outro": a second pass of those pages with nothing paused, the mixer's output recorded through
        // AudioRenderer to a WAV. -diagSkipTest: on the first page, a tap (Skip) once a clip is playing.
        private CutscenePlayer _story; private RenderTexture _storyRt; private string _storyFile; private float _storyClock;
        private static readonly System.Reflection.BindingFlags NP = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        private static T Field<T>(object o, string f) => (T)o.GetType().GetField(f, NP).GetValue(o);

        private IEnumerator StoryShot(int w, int h, string file)
        {
            _storyRt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _storyFile = file;
            var rt = _storyRt;
            for (int f = 0; f < 30 && _storyRt != null; f++) yield return null;
            if (_storyRt != null) { _storyRt = null; Debug.LogWarning($"[StoryDiag] OnGUI drew nothing for {file}"); }
            RenderTexture.ReleaseTemporary(rt);
        }

        private void StoryGui()
        {
            if (_storyRt == null || _story == null || Event.current.type != EventType.Repaint) return;
            var active = RenderTexture.active;
            RenderTexture.active = _storyRt;
            GL.Clear(true, true, Color.black);
            ComicGui.Canvas = new Vector2(_storyRt.width, _storyRt.height);
            try { _story.Draw(); } catch (Exception e) { Debug.LogError("[StoryDiag] Draw: " + e); }
            ComicGui.Canvas = null;
            File.WriteAllBytes(_storyFile, Read(_storyRt));
            RenderTexture.active = active;
            Debug.Log($"[StoryDiag] shot {Path.GetFileName(_storyFile)}");
            _storyRt = null;
        }

        private IEnumerator StoryCapture(DriveSession session, string outDir, int level, int w, int h)
        {
            var ad = AudioDirector.Create(transform);
            float t0 = Time.realtimeSinceStartup;
            while (!ad.Ready && Time.realtimeSinceStartup - t0 < 180f) yield return null;
            Debug.Log($"[StoryDiag] audio ready={ad.Ready} after {Time.realtimeSinceStartup - t0:F1} s; output {AudioSettings.outputSampleRate} Hz, {AudioSettings.speakerMode}, driver caps {AudioSettings.driverCapabilities}");
            AudioListener.volume = 1f;
            ad.MasterVolume = 1f;
            AudioDirector.DiagOnVoice = (who, text, key, clip) =>
                Debug.Log($"[VoiceDiag] t={_storyClock:F2} {who} {key} {(clip ? "CLIP" : "BLIPS")} len={Voicing.Length(who, text):F2} \"{text}\"");
            float bond = FloatArg("-diagBond", 100f);
            string rec = Arg("-diagRecord") ?? "";
            const float dt = 1f / 30f;
            foreach (var id in new[] { $"l{level}_intro", $"l{level}_outro" })
            {
                if (Arg("-diagStoryIds") != null && Array.IndexOf(Arg("-diagStoryIds").Split(','), id) < 0) continue;   // DIAG: e.g. only the outro, shot at the level's end
                var pages = Cutscenes.For(id, bond);
                if (pages == null || pages.Count == 0) { Debug.Log($"[StoryDiag] {id}: no pages at bond {bond}"); continue; }
                // Layout: panels inside the page and not overlapping.
                for (int pg = 0; pg < pages.Count; pg++)
                {
                    var ps = pages[pg].Panels;
                    for (int i = 0; i < ps.Count; i++)
                    {
                        var a = ps[i];
                        bool inside = a.X >= -0.001f && a.Y >= -0.001f && a.X + a.W <= 1.001f && a.Y + a.H <= 1.001f;
                        string ov = "";
                        for (int j = i + 1; j < ps.Count; j++)
                        {
                            var b = ps[j];
                            float ox = Mathf.Min(a.X + a.W, b.X + b.W) - Mathf.Max(a.X, b.X), oy = Mathf.Min(a.Y + a.H, b.Y + b.H) - Mathf.Max(a.Y, b.Y);
                            if (ox > 0.001f && oy > 0.001f) ov += $" overlaps panel {j} by {ox:F3}x{oy:F3}";
                        }
                        Debug.Log($"[StoryLayout] {id} page {pg} '{pages[pg].Title}' panel {i} {a.Shot} ({a.X:F2},{a.Y:F2},{a.W:F2},{a.H:F2}) inside={inside}{ov} caption={(a.Caption != null)} balloons={a.Balloons.Count} radio={a.Balloons.FindAll(x => x.Radio).Count}");
                    }
                }
                ad.SetMusic(MusicMode.Cutscene, 0.1f);
                // Pass 1: screenshots and timing.
                _story = new CutscenePlayer(pages, session, transform);
                _storyClock = 0f;
                int lp = 0, ln = 0; float panelStart = 0f, pageStart = 0f, lastCueEnd = 0f; bool tookIn = false, tookFull = false;
                while (!_story.Done && _storyClock < 600f)
                {
                    int pBefore = Field<int>(_story, "_page"), nBefore = Field<int>(_story, "_panel");
                    int cueBefore = Field<int>(_story, "_cue");
                    _story.Update(dt);
                    session.Update(0f, true);
                    _storyClock += dt;
                    int cueAfter = Field<int>(_story, "_cue");
                    if (cueAfter > cueBefore && Field<int>(_story, "_panel") == nBefore && Field<int>(_story, "_page") == pBefore)
                        lastCueEnd = Field<float>(_story, "_cueAt") - 0.25f - Field<float>(_story, "_panelTime") + _storyClock;   // when the cue just started ends
                    int pNow = Field<int>(_story, "_page"), nNow = Field<int>(_story, "_panel");
                    if (pNow != lp || nNow != ln || _story.Done)
                    {
                        float end = _storyClock;
                        bool ok = end + 1e-3f >= lastCueEnd + 0.6f - dt;
                        Debug.Log($"[StoryTime] {id} page {lp} panel {ln}: {end - panelStart:F2} s (ends {end:F2}; last line ends {lastCueEnd:F2}; +0.6 rule {(ok ? "OK" : "SHORT")})");
                        if (pNow != lp || _story.Done) { Debug.Log($"[StoryTime] {id} page {lp} '{pages[lp].Title}': {end - pageStart:F2} s"); pageStart = end; }
                        lp = pNow; ln = nNow; panelStart = end; tookIn = tookFull = false; lastCueEnd = end;
                        if (_story.Done) break;
                    }
                    float pt = Field<float>(_story, "_panelTime");
                    var panel = pages[lp].Panels[ln];
                    int cues = (string.IsNullOrEmpty(panel.Caption) ? 0 : 1) + panel.Balloons.Count;
                    if (!tookIn && pt >= 0.5f) { tookIn = true; yield return StoryShot(w, h, Path.Combine(outDir, $"{id}_p{lp}_n{ln}_in.png")); }
                    if (!tookFull && Field<int>(_story, "_cue") >= cues && _storyClock >= lastCueEnd) { tookFull = true; yield return StoryShot(w, h, Path.Combine(outDir, $"{id}_p{lp}_n{ln}_full.png")); }
                    yield return null;
                }
                _story.Dispose(); _story = null;
                Debug.Log($"[StoryTime] {id}: whole cutscene {_storyClock:F2} s");

                // Pass 2: the sound, nothing paused.
                if (Array.IndexOf(rec.Split(','), id) >= 0) yield return StoryRecord(pages, session, outDir, id);
                if (Arg("-diagSkipTest") != null && id == $"l{level}_intro") yield return SkipTest(pages, session, ad, id, outDir);
                ad.StopVoice();
            }
            AudioDirector.DiagOnVoice = null;
            AudioListener.volume = 0f;
        }

        private IEnumerator StoryRecord(List<ComicPage> pages, DriveSession session, string outDir, string id)
        {
            const float dt = 1f / 30f;
            bool started = AudioRenderer.Start();
            Debug.Log($"[AudioRec] {id}: AudioRenderer.Start() = {started}");
            var samples = new List<float>();
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            var cp = new CutscenePlayer(pages, session, transform);
            _storyClock = 0f;
            while (!cp.Done && _storyClock < 600f)
            {
                cp.Update(dt);
                session.Update(0f, true);
                _storyClock += dt;
                yield return null;
                if (started)
                {
                    int n = AudioRenderer.GetSampleCountForCaptureFrame();
                    if (n > 0)
                    {
                        var buf = new Unity.Collections.NativeArray<float>(n * ch, Unity.Collections.Allocator.Temp);
                        AudioRenderer.Render(buf);
                        samples.AddRange(buf);
                        buf.Dispose();
                    }
                }
            }
            for (int f = 0; f < 45; f++) { yield return null; if (started) { int n = AudioRenderer.GetSampleCountForCaptureFrame(); if (n > 0) { var buf = new Unity.Collections.NativeArray<float>(n * ch, Unity.Collections.Allocator.Temp); AudioRenderer.Render(buf); samples.AddRange(buf); buf.Dispose(); } } }
            cp.Dispose();
            if (started) AudioRenderer.Stop();
            float peak = 0f; double sq = 0; foreach (var s in samples) { peak = Mathf.Max(peak, Mathf.Abs(s)); sq += s * s; }
            Debug.Log($"[AudioRec] {id}: {samples.Count / ch} frames of {AudioSettings.outputSampleRate} Hz x{ch} over {_storyClock:F2} s; peak {peak:F3}, rms {Math.Sqrt(sq / Mathf.Max(1, samples.Count)):F4}");
            if (samples.Count > 0) WriteWav(Path.Combine(outDir, id + ".wav"), samples, ch, AudioSettings.outputSampleRate);
        }

        private static void WriteWav(string path, List<float> s, int ch, int rate)
        {
            using (var bw = new BinaryWriter(File.Create(path)))
            {
                int bytes = s.Count * 2;
                bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + bytes); bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                bw.Write(16); bw.Write((short)1); bw.Write((short)ch); bw.Write(rate); bw.Write(rate * ch * 2); bw.Write((short)(ch * 2)); bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(bytes);
                foreach (var v in s) bw.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
            }
            Debug.Log($"[AudioRec] wrote {path}");
        }

        private IEnumerator SkipTest(List<ComicPage> pages, DriveSession session, AudioDirector ad, string id, string outDir)
        {
            // PlayOneShot voices don't show in AudioSource.isPlaying, so listen instead: the mixer's output through
            // AudioRenderer, its level just before Skip() and just after, and the queue of clips still to say.
            const float dt = 1f / 30f;
            var said = Field<Queue<AudioClip>>(ad, "_said");
            bool clipSeen = false;
            var prevOnVoice = AudioDirector.DiagOnVoice;
            AudioDirector.DiagOnVoice = (who, text, key, clip) => { if (clip) clipSeen = true; Debug.Log($"[VoiceDiag] skiptest {who} {key} {(clip ? "CLIP" : "BLIPS")}"); };
            bool started = AudioRenderer.Start();
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            var samples = new List<float>();
            void Grab() { if (!started) return; int n = AudioRenderer.GetSampleCountForCaptureFrame(); if (n <= 0) return; var buf = new Unity.Collections.NativeArray<float>(n * ch, Unity.Collections.Allocator.Temp); AudioRenderer.Render(buf); samples.AddRange(buf); buf.Dispose(); }
            var cp = new CutscenePlayer(pages, session, transform);
            float t = 0f, seenAt = -1f;
            while (!cp.Done && t < 60f)
            {
                cp.Update(dt); session.Update(0f, true); t += dt;
                yield return null; Grab();
                if (clipSeen && seenAt < 0f) seenAt = t;
                if (seenAt >= 0f && t - seenAt > 0.8f) break;
            }
            int queuedBefore = said != null ? said.Count : -1;
            int skipAt = samples.Count;
            cp.Skip();
            int queuedAfter = said != null ? said.Count : -1;
            for (int f = 0; f < 20; f++) { yield return null; Grab(); }
            if (started) AudioRenderer.Stop();
            int rate = AudioSettings.outputSampleRate;
            double Rms(int a, int b) { a = Mathf.Clamp(a, 0, samples.Count); b = Mathf.Clamp(b, 0, samples.Count); double q = 0; for (int i = a; i < b; i++) q += samples[i] * samples[i]; return b > a ? Math.Sqrt(q / (b - a)) : -1; }
            double pre = Rms(skipAt - (int)(0.3f * rate) * ch, skipAt), post = Rms(skipAt + (int)(0.15f * rate) * ch, skipAt + (int)(0.6f * rate) * ch);
            Debug.Log($"[SkipTest] {id}: clip started at {seenAt:F2} s, Skip at {t:F2} s; output rms 0.3 s before {pre:F4}, 0.15-0.6 s after {post:F4}; clips queued before {queuedBefore}, after {queuedAfter}; Done={cp.Done}");
            if (samples.Count > 0) WriteWav(Path.Combine(outDir, id + "_skiptest.wav"), samples, ch, rate);
            AudioDirector.DiagOnVoice = prevOnVoice;
            cp.Dispose();
        }

        // -diagVoices: every key in Resources/Voices/lengths.txt loads as a mono clip of that length, compressed in memory.
        private static void VoiceCheck()
        {
            var table = Resources.Load<TextAsset>("Voices/lengths");
            if (table == null) { Debug.LogError("[VoiceCheck] Voices/lengths not found"); return; }
            int n = 0, missing = 0, stereo = 0, badLen = 0, badLoad = 0; float worst = 0f;
            foreach (var raw in table.text.Split('\n'))
            {
                var p = raw.Trim().Split(' ');
                if (p.Length != 2 || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float len)) continue;
                n++;
                var c = Resources.Load<AudioClip>("Voices/" + p[0]);
                if (c == null) { missing++; Debug.LogWarning($"[VoiceCheck] missing {p[0]}"); continue; }
                if (c.channels != 1) { stereo++; Debug.LogWarning($"[VoiceCheck] {p[0]} has {c.channels} channels"); }
                float d = Mathf.Abs(c.length - len); worst = Mathf.Max(worst, d);
                if (d > 0.05f) { badLen++; Debug.LogWarning($"[VoiceCheck] {p[0]} length {c.length:F3} vs {len:F3}"); }
                if (c.loadType != AudioClipLoadType.CompressedInMemory) { badLoad++; Debug.LogWarning($"[VoiceCheck] {p[0]} loadType {c.loadType}"); }
                Resources.UnloadAsset(c);
            }
            Debug.Log($"[VoiceCheck] {n} keys: {missing} missing, {stereo} not mono, {badLen} off by > 0.05 s (worst {worst:F3} s), {badLoad} not CompressedInMemory");
        }

        // DIAG: triangles this frame. Instanced scenery: what SceneryView submitted (before the GPU's culling). Renderers:
        // those Unity drew for any camera this frame (isVisible, so shadow casters count too).
        private static readonly Dictionary<Mesh, long> _triCache = new Dictionary<Mesh, long>();
        private static long MeshTris(Mesh m)
        {
            if (m == null) return 0;
            if (_triCache.TryGetValue(m, out var t)) return t;
            t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
            return _triCache[m] = t;
        }
        private void TriDiag(string name, int f, long drawn, long sceneryTris)
        {
            long rTris = 0, rVerts = 0; int rCount = 0;
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.isVisible) continue;
                var mf = mr.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; if (m == null) continue;
                rTris += MeshTris(m); rVerts += m.vertexCount; rCount++;
            }
            foreach (var sr in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (!sr.enabled || !sr.isVisible || sr.sharedMesh == null) continue;
                rTris += MeshTris(sr.sharedMesh); rVerts += sr.sharedMesh.vertexCount; rCount++;
            }
            Debug.Log($"[TriDiag] {name} f={f} sceneryInstances={drawn} sceneryTris={sceneryTris} renderers={rCount} rendererTris={rTris} rendererVerts={rVerts} total={sceneryTris + rTris}");
        }

        // -diagVoiceRun N: N frames of the level from where it starts, not drawn, logging every voice line it says.
        private IEnumerator VoiceRun(DriveSession session, string name, int frames)
        {
            var ad = AudioDirector.Create(transform);
            float t0 = Time.realtimeSinceStartup;
            while (!ad.Ready && Time.realtimeSinceStartup - t0 < 180f) yield return null;
            if (Arg("-diagOverlook") != null && session.Bot != null) session.Bot.StopAtOverlooks = true;
            AudioDirector.DiagOnVoice = (who, text, key, clip) =>
                Debug.Log($"[VoiceRun] {name} t={_storyClock:F2} s={session.Sim.Player.Loc.MainS:F0} {who} {key} {(clip ? "CLIP" : "BLIPS")} \"{text}\"");
            // The capture session drives in attract mode, whose Handle() returns before the voice: say each line here.
            var prevOn = session.OnEvent;
            session.OnEvent = e => { prevOn?.Invoke(e); if (e.Type == OneLastDrive.Core.SimEventType.Line) ad.Voice((Speaker)e.Index, e.Text); };
            _storyClock = 0f;
            for (int f = 0; f < frames; f++)
            {
                session.Update(1f / 30f, false);
                _storyClock += 1f / 30f;
                if (f % 30 == 0) yield return null;
            }
            AudioDirector.DiagOnVoice = null;
            session.OnEvent = prevOn;
            Debug.Log($"[VoiceRun] {name}: {frames} frames, ended at s={session.Sim.Player.Loc.MainS:F0}");
        }

        private static byte[] Render(Camera cam, int w, int h)
        {
            if (Arg("-sceneryDiag") != null)   // DIAG: what the scenery queued for this frame, and from where it culled
            {
                if (!SceneryView.DiagEvery) SceneryView.DiagEvery = true;
                var cp = cam.transform.position; var sp = SceneryView.DiagCam;
                Debug.Log($"[SceneryFrame] cam=({cp.x:F1},{cp.y:F1},{cp.z:F1}) cullFrom=({sp.x:F1},{sp.y:F1},{sp.z:F1}) apart={Vector3.Distance(cp, sp):F1} tier={GraphicsTier.Current} {SceneryView.DiagPeek()}");
            }
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB,
                                                QualitySettings.antiAliasing > 1 ? QualitySettings.antiAliasing : 1);
            var prev = cam.targetTexture;
            float aspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            var diagRs = System.Diagnostics.Stopwatch.StartNew(); // DIAG
            cam.Render();
            cam.targetTexture = prev;
            cam.aspect = aspect;
            byte[] png = Read(rt);
            if (Arg("-sceneryDiag") != null) Debug.Log($"[RenderMs] ms={diagRs.Elapsed.TotalMilliseconds:F0} size={w}x{h}"); // DIAG: render + readback + encode
            RenderTexture.ReleaseTemporary(rt);
            return png;
        }

        /// <summary>A render texture's picture as a PNG.</summary>
        private static byte[] Read(RenderTexture rt)
        {
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            return png;
        }

        /// <summary>
        /// The staged crowd: the car stopped where the shot starts, held on the brake, <paramref name="crowd"/> of the dead
        /// round it coming for it (every seventh a runner), and with <paramref name="riders"/> four on the car.
        /// </summary>
        private static void Stage(DriveSession session, int crowd, bool riders)
        {
            var sim = session.Sim;
            var car = sim.Player;
            car.Velocity = System.Numerics.Vector2.Zero;
            car.YawRate = 0f;
            session.Parked = true;
            Debug.Log($"[ZombieDiag] stage at simT={sim.Time:F2} carPos={car.Pos2} speed={car.Velocity.Length():F2}");   // DIAG
            var rng = new System.Random(7);
            for (int i = 0; i < crowd; i++)
            {
                float a = (i + 0.5f) / crowd * Mathf.PI * 2f, r = 4f + (float)rng.NextDouble() * 5f;
                var p = car.Pos2 + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                var z = Add(sim, i % 7 == 6 ? ZombieType.Runner : ZombieType.Shambler, p);
                Debug.Log($"[ZombieDiag] stage crowd {i}: {(z == null ? "NOT SPAWNED (cap)" : "id=" + z.Id)} active={sim.Zombies.CountActive()}");   // DIAG
                if (z != null) z.State = ZombieState.Chase;
            }
            if (!riders) return;
            float hw = car.Spec.HalfWidth + 0.5f, hl = car.Spec.HalfLength + 0.5f;
            var at = new[] { new System.Numerics.Vector2(0f, hl), new System.Numerics.Vector2(-hw, 0f), new System.Numerics.Vector2(hw, 0f), new System.Numerics.Vector2(0f, -hl) };
            for (int i = 0; i < at.Length; i++)
            {
                var z = Add(sim, i % 2 == 0 ? ZombieType.Runner : ZombieType.Shambler, car.ToWorld(at[i]));
                if (z != null) sim.Zombies.TryLatch(z);
            }
        }

        private static Zombie Add(LevelSim sim, ZombieType type, System.Numerics.Vector2 p)
        {
            int before = sim.Zombies.All.Count;
            sim.Zombies.Spawn(type, p, sim.Player.Loc.Path);
            return sim.Zombies.All.Count > before ? sim.Zombies.All[before] : null;
        }

        private static List<float> ParseAngles(string list)
        {
            var angles = new List<float>();
            if (string.IsNullOrEmpty(list)) return angles;
            foreach (var part in list.Split(','))
                if (float.TryParse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float a)) angles.Add(a);
            return angles;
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

        // DIAG (diag-grass-capture only): -diagHide driver|passenger hides a hero; -diagSeat logs where their leg bones are
        // in the car body's frame, against the body mesh's bounds, so legs below the floor show as numbers.
        private static void SeatDiag(DriveSession session, string frame)
        {
            var view = session.PlayerView;
            if (view == null) return;
            string hide = Arg("-diagHide");
            if (hide != null)
            {
                if (hide.Contains("driver") && view.Driver != null) view.Driver.gameObject.SetActive(false);
                if (hide.Contains("passenger") && view.Passenger != null) view.Passenger.gameObject.SetActive(false);
                if (hide.Contains("wheels"))
                    foreach (var t in view.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("Wheel.") || t.name.StartsWith("Caliper.")) t.gameObject.SetActive(false);
            }
            if (Arg("-diagZombies") != null)   // DIAG: every zombie's state and distance from the car
            {
                var zs = session.Sim.Zombies.All; var cp = session.Sim.Player.Pos2; var zb = new StringBuilder();
                int near = 0;
                foreach (var z in zs)
                {
                    if (z.Removed) continue;
                    float d = System.Numerics.Vector2.Distance(z.Pos2, cp);
                    if (d < 15f) near++;
                    if (d < 15f) zb.Append($"\n[ZombieDiag]   id={z.Id} {z.Type} {z.State} d={d:F1} place={z.Place} slot={z.LatchSlot} blows={z.Blows}");
                }
                Debug.Log($"[ZombieDiag] {frame} simT={session.Sim.Time:F2} carPos={session.Sim.Player.Pos2} parked={session.Parked} active={session.Sim.Zombies.CountActive()} total={zs.Count} within15m={near} carSpeed={session.Sim.Player.Velocity.Length():F2}" + zb);
            }
            if (Arg("-diagWater") != null)   // DIAG: where the river meshes are, against the car
            {
                var car = session.PlayerView.transform.position;
                int n = 0;
                foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (mr.gameObject.name != "River") continue;
                    n++;
                    var b = mr.bounds;
                    Debug.Log($"[WaterDiag] {frame} river {n}: active={mr.gameObject.activeInHierarchy} enabled={mr.enabled} mat={(mr.sharedMaterial != null ? mr.sharedMaterial.shader.name + " supported=" + mr.sharedMaterial.shader.isSupported : "null")} bounds min={b.min:F1} max={b.max:F1} car={car:F1} closest={Vector3.Distance(b.ClosestPoint(car), car):F1} m, verts={mr.GetComponent<MeshFilter>().sharedMesh.vertexCount}");
                }
                if (n == 0) Debug.Log($"[WaterDiag] {frame} no River objects; car={car:F1}");
            }
            if (Arg("-diagLights") != null && session.PlayerView != null)   // DIAG: the car's lights at this frame
            {
                var lb = new StringBuilder($"[LightDiag] {frame}");
                foreach (var l in session.PlayerView.GetComponentsInChildren<Light>(true))
                    lb.Append($"\n[LightDiag]   {l.name} parent={(l.transform.parent != null ? l.transform.parent.name : "-")} active={l.gameObject.activeInHierarchy} enabled={l.enabled} type={l.type} intensity={l.intensity:F2} range={l.range:F1} angle={l.spotAngle:F0}");
                Debug.Log(lb.ToString());
            }
            if (Arg("-diagMem") != null)   // DIAG: texture memory (all textures, and the player car's)
            {
                long all = 0, car = 0; int n = 0;
                foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) { long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); all += b; n++; }
                var seen = new HashSet<Texture>();
                if (session.PlayerView != null)
                    foreach (var r in session.PlayerView.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials)
                        {
                            if (m == null) continue;
                            foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t != null && seen.Add(t)) car += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); }
                        }
                Debug.Log($"[MemDiag] {frame} textures={n} textureMB={all / 1048576f:F1} playerCarTexMB={car / 1048576f:F1} gfxDriverMB={UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576f:F1} totalAllocMB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F1}");
            }
            if (Arg("-diagSeat") == null) return;
            var body = view.Body;
            var bb = ModelLibrary.MeshBounds(body);
            var sb = new StringBuilder();
            sb.Append($"[SeatDiag] {frame} car body bounds (body frame) min={bb.min:F3} max={bb.max:F3}");
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r.GetComponentInParent<CharacterPuppet>() != null) continue;
                var lb = r.bounds; var lo = body.InverseTransformPoint(lb.min); var hi = body.InverseTransformPoint(lb.max);
                sb.Append($"\n[SeatDiag]   car renderer {r.name} active={r.gameObject.activeInHierarchy} worldAABB(body) {lo:F2}..{hi:F2}");
            }
            foreach (var (who, p) in new[] { ("driver", view.Driver), ("passenger", view.Passenger) })
            {
                if (p == null) { sb.Append($"\n[SeatDiag]   {who}: none"); continue; }
                var pt = p.transform;
                sb.Append($"\n[SeatDiag]   {who}: {p.name} parent={pt.parent?.name} local={pt.localPosition:F3} inBody={body.InverseTransformPoint(pt.position):F3} active={p.gameObject.activeInHierarchy} pose={p.Pose} clip={p.Clip} hip={p.HipHeight:F3}");
                foreach (var t in pt.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (!(n.Contains("Leg") || n.Contains("Foot") || n.Contains("Toe") || n.Contains("Hips") || n.Contains("Knee") || n.Contains("Shin") || n.Contains("Thigh"))) continue;
                    sb.Append($"\n[SeatDiag]     bone {n} inBody={body.InverseTransformPoint(t.position):F3}");
                }
                foreach (var r in pt.GetComponentsInChildren<Renderer>(true))
                {
                    var lb = r.bounds;
                    sb.Append($"\n[SeatDiag]     mesh {r.name} {r.GetType().Name} worldMinY-bodyFloor: aabb(body) {body.InverseTransformPoint(lb.min):F3}..{body.InverseTransformPoint(lb.max):F3}");
                    if (r is SkinnedMeshRenderer smr)
                    {
                        var m = new Mesh(); smr.BakeMesh(m, true); var v = m.vertices; float minY = 1e9f; Vector3 lowest = Vector3.zero;
                        foreach (var q in v) { var b = body.InverseTransformPoint(smr.transform.TransformPoint(q)); if (b.y < minY) { minY = b.y; lowest = b; } }
                        int below = 0; foreach (var q in v) if (body.InverseTransformPoint(smr.transform.TransformPoint(q)).y < bb.min.y + 0.15f) below++;
                        sb.Append($"\n[SeatDiag]     baked {smr.name}: {v.Length} verts, lowest vert (body) {lowest:F3}, verts within 0.15 m of body min y: {below}");
                        UnityEngine.Object.Destroy(m);
                    }
                }
            }
            Debug.Log(sb.ToString());
        }

        // DIAG (diag-grass-capture only): what is drawn at a pixel. Temporary MeshColliders on the car's meshes, a ray from
        // the camera through the pixel, every hit along it in order, with its GameObject path.
        private static void DiagPick(DriveSession session, Camera cam, string xy, int w, int h, string frame)
        {
            var parts = xy.Split(',');
            float px = float.Parse(parts[0], CultureInfo.InvariantCulture), py = float.Parse(parts[1], CultureInfo.InvariantCulture);
            var added = new List<Component>();
            var root = session.PlayerView.transform;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(false))
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; added.Add(c); }
            foreach (var sm in root.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            { var m = new Mesh(); sm.BakeMesh(m, true); var c = sm.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = m; added.Add(c); }
            Physics.SyncTransforms();
            float aspect = cam.aspect; cam.aspect = w / (float)h;
            var ray = cam.ViewportPointToRay(new Vector3(px / w, 1f - py / h, 0f));
            cam.aspect = aspect;
            var hits = Physics.RaycastAll(ray, 50f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            var sb = new StringBuilder($"[PickDiag] {frame} pixel ({px},{py}): {hits.Length} hits");
            foreach (var hit in hits)
            {
                string path = hit.transform.name; var t = hit.transform.parent;
                while (t != null && t != root.parent) { path = t.name + "/" + path; t = t.parent; }
                var r = hit.collider.GetComponent<Renderer>();
                string mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name + " (" + r.sharedMaterial.shader.name + ")" : "-";
                sb.Append($"\n[PickDiag]   d={hit.distance:F3} {path} tri={hit.triangleIndex} uv={hit.textureCoord} mat={mat}");
            }
            Debug.Log(sb.ToString());
            foreach (var c in added) UnityEngine.Object.Destroy(c);
        }

        // ---------------------------------------------------------------- DIAG (diag-grass-capture only)

        /// <summary>DIAG: -diagTarget substr: the orbit goes round the nearest object (not the player's car) whose name has substr.</summary>
        private static Transform DiagTarget(DriveSession session, string frame)
        {
            string want = Arg("-diagTarget");
            if (want == null) return null;
            var me = session.PlayerView.transform;
            Transform best = null; float bestD = float.MaxValue;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.Contains(want) || t.IsChildOf(me)) continue;
                if (t.parent != null && t.parent.name.Contains(want)) continue;   // the topmost match
                float d = Vector3.Distance(t.position, me.position);
                if (d < bestD) { bestD = d; best = t; }
            }
            Debug.Log($"[TargetDiag] {frame}: {(best == null ? "no " + want + " in the scene" : best.name + " at " + bestD.ToString("F1") + " m from the car")}");
            return best;
        }

        /// <summary>DIAG: -diagPin side,fwd: hold the player's car at this offset in the boss's own frame, at its speed. -diagRam forces its side-ram.</summary>
        private static void DiagPin(DriveSession session)
        {
            string pin = Arg("-diagPin");
            var b = session.Sim.Boss;
            if (pin == null || b == null || b.Removed) return;
            var xy = pin.Split(',');
            var w = b.Body.ToWorld(new System.Numerics.Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture)));
            var p = session.Sim.Player;
            p.Position = new System.Numerics.Vector3(w.X, b.Body.Position.Y, w.Y);
            p.Yaw = b.Body.Yaw; p.YawRate = 0f; p.Velocity = b.Body.Velocity;
            if (Arg("-diagRam") != null) b.Pattern = BossPattern.SideRam;
        }

        /// <summary>DIAG: the boss's blade, ripper and wheels at this frame.</summary>
        private static void GraderDiag(DriveSession session, string frame)
        {
            var b = session.Sim.Boss;
            if (b == null || Arg("-diagGrader") == null) return;
            var loc = b.Body.ToLocal(session.Sim.Player.Pos2);
            var sb = new StringBuilder($"[GraderDiag] {frame}: active={b.Active} pattern={b.Pattern} speed={b.Body.Velocity.Length():F1} blade={b.Blade:F2} ripper={b.Ripper:F2} strike={b.StrikeTimer:F2} carLocal=({loc.X:F1},{loc.Y:F1})");
            foreach (var v in UnityEngine.Object.FindObjectsByType<VehicleView>(FindObjectsSortMode.None))
            {
                if (v.Spec == null || v.Spec.Id != b.Body.Spec.Id) continue;
                var f = typeof(VehicleView).GetField("_wheels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (var t in (List<Transform>)f.GetValue(v)) sb.Append($" {t.name}={t.localEulerAngles.x:F0},{t.localEulerAngles.y:F0},{t.localEulerAngles.z:F0}");
                foreach (var t in v.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Blade") || t.name.StartsWith("Ripper")) sb.Append($" {t.name}@({t.localPosition.x:F2},{t.localPosition.y:F2},{t.localPosition.z:F2}) rot({t.localEulerAngles.x:F0},{t.localEulerAngles.y:F0},{t.localEulerAngles.z:F0})");
                foreach (var ps in v.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (!ps.name.StartsWith("BladeDust") && ps.name != "Spoil") continue;
                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    sb.Append($" | {ps.name}: count={ps.particleCount} playing={ps.isPlaying} rate={ps.emission.rateOverTime.constant:F1} cull={ps.main.cullingMode} visible={(r != null && r.isVisible)}");
                }
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>DIAG (-diagDust): everything about BladeDust.L at the moment of the shot, plus two unparented copies as controls.</summary>
        private static List<ParticleSystem> DustDiagBefore(DriveSession session, Camera cam, string frame)
        {
            if (Arg("-diagDust") == null) return null;
            ParticleSystem ps = null;
            foreach (var p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.name == Arg("-diagDust")) { ps = p; break; }
            if (ps == null) { Debug.Log($"[DustDiag] {frame}: no {Arg("-diagDust")}"); return null; }
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var sb = new StringBuilder($"[DustDiag] {frame}: {ps.name}");
            sb.Append($"\n  1 enabled={r.enabled} active={ps.gameObject.activeInHierarchy} layer={ps.gameObject.layer}({LayerMask.LayerToName(ps.gameObject.layer)}) camMask=0x{cam.cullingMask:X} inMask={(cam.cullingMask & (1 << ps.gameObject.layer)) != 0} renderMode={r.renderMode}");
            var m = r.sharedMaterial;
            sb.Append($"\n  2 material={(m == null ? "NULL" : m.name)} shader={(m == null || m.shader == null ? "NULL" : m.shader.name)} supported={(m != null && m.shader != null && m.shader.isSupported)} queue={(m == null ? -1 : m.renderQueue)} color={(m != null && m.HasProperty("_Color") ? m.color.ToString() : "-")}");
            var main = ps.main;
            sb.Append($"\n  3 scaling={main.scalingMode} space={main.simulationSpace} lossy={ps.transform.lossyScale} parentLossy={(ps.transform.parent == null ? "-" : ps.transform.parent.lossyScale.ToString())} bounds c={r.bounds.center} s={r.bounds.size} startColor={main.startColor.color}");
            var parts = new ParticleSystem.Particle[ps.particleCount];
            int n = ps.GetParticles(parts);
            var bladeEnd = ps.transform.position;
            for (int i = 0; i < Mathf.Min(3, n); i++)
                sb.Append($"\n  4 p{i} pos={parts[i].position} start={parts[i].startSize:F2} cur={parts[i].GetCurrentSize(ps):F2} left={parts[i].remainingLifetime:F2}s col={parts[i].GetCurrentColor(ps)} fromEmitter={Vector3.Distance(parts[i].position, bladeEnd):F2}m fromCam={Vector3.Distance(parts[i].position, cam.transform.position):F2}m");
            sb.Append($"\n  4 n={n} emitterPos={bladeEnd} camPos={cam.transform.position}");
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            sb.Append($"\n  5 boundsInFrustum={GeometryUtility.TestPlanesAABB(planes, r.bounds)} isVisible(before)={r.isVisible}");
            Debug.Log(sb.ToString());
            // 6: controls. A copy at the scene root, simulated 1 s so it has puffs; and a second with a plain unlit material.
            var copies = new List<ParticleSystem>();
            var c1 = UnityEngine.Object.Instantiate(ps, ps.transform.position, ps.transform.rotation);
            c1.name = "DustCopy"; c1.transform.SetParent(null, true); c1.Simulate(1f, true, true); c1.Play();
            copies.Add(c1);
            var c2 = UnityEngine.Object.Instantiate(ps, ps.transform.position, ps.transform.rotation);
            c2.name = "DustCopyPlain"; c2.transform.SetParent(null, true);
            var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            if (sh != null) c2.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(sh) { color = Color.magenta };
            var m2 = c2.main; m2.startColor = Color.magenta;
            c2.Simulate(1f, true, true); c2.Play();
            copies.Add(c2);
            Debug.Log($"[DustDiag] {frame}: 6 copies made: DustCopy n={c1.particleCount} bounds={c1.GetComponent<ParticleSystemRenderer>().bounds.size}; DustCopyPlain shader={(sh == null ? "none found" : sh.name)} n={c2.particleCount}");
            return copies;
        }

        private static void DustDiagAfter(List<ParticleSystem> copies, string frame)
        {
            if (copies == null) return;
            foreach (var c in copies)
            {
                Debug.Log($"[DustDiag] {frame}: 6 after render {c.name} isVisible={c.GetComponent<ParticleSystemRenderer>().isVisible} n={c.particleCount}");
                UnityEngine.Object.Destroy(c.gameObject);
            }
            foreach (var p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (p.name == Arg("-diagDust")) Debug.Log($"[DustDiag] {frame}: 5 after render original isVisible={p.GetComponent<ParticleSystemRenderer>().isVisible}");
        }

        /// <summary>DIAG: the car's pose in the air, and each wheel's centre on the frame (pixels from the top left).</summary>
        private static void PoseDiag(DriveSession session, Camera cam, int w, int h, string name, int f)
        {
            var b = session.Sim.Player; var v = session.PlayerView;
            var sb = new StringBuilder($"[PoseDiag] {name} f={f} s={b.Loc.MainS:F1} grounded={b.Grounded} vy={b.VerticalVelocity:F2} y={b.Position.Y:F2} root={v.transform.eulerAngles.x:F1},{v.transform.eulerAngles.z:F1} shell={v.Body.localEulerAngles.x:F1},{v.Body.localEulerAngles.z:F1}");
            var fl = typeof(VehicleView).GetField("_wheels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            float sx = w / (float)cam.pixelWidth, sy = h / (float)cam.pixelHeight;
            float aspect = cam.aspect; cam.aspect = w / (float)h;
            foreach (var t in (List<Transform>)fl.GetValue(v))
            {
                var p = cam.WorldToViewportPoint(t.position);
                var top = cam.WorldToViewportPoint(t.position + Vector3.up * 0.4f);
                sb.Append($" {t.name}=({p.x * w:F0},{(1f - p.y) * h:F0}) r={(top.y - p.y) * h / 0.4f * 0.4f:F0}px local=({t.localPosition.x:F2},{t.localPosition.y:F2},{t.localPosition.z:F2})");
            }
            cam.aspect = aspect;
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// DIAG: drive with a phone's frame times (1/60 s, seeded +-1 ms; every 13th frame 22 ms then one 11.3 ms), dt =
        /// Time.deltaTime as GameFlow does (so the drift cue's slow motion applies), and log after each Update the car's
        /// viewport x, the camera's world advance and its roll. Renders the first -shakeRenders frames of slow motion.
        /// </summary>
        private IEnumerator ShakeCapture(DriveSession session, Camera cam, string outDir, string name, int w, int h, int frames)
        {
            string dir = Path.Combine(outDir, name + "_shake");
            Directory.CreateDirectory(dir);
            var rng = new System.Random(1);
            float tapAt = FloatArg("-diagCueTap", -1f), stopS = FloatArg("-driveStopS", 1e9f);
            int maxRenders = (int)FloatArg("-shakeRenders", 0f), renders = 0;
            float cueReal = -1f; bool tapped = false; int tapHold = 0;
            var drive = new PlayerCommands { Choice = -1, Drive = new DriveInput { Throttle = FloatArg("-diagThrottle", 1f) } };
            session.DiagSetAttract(false); session.DiagCmd = drive;
            int evFrame = 0; LevelSim.DiagOnEmit = e => Debug.Log($"[EventDiag] {name} f={evFrame} type={e.Type} text={e.Text} value={e.Value:F2}");
            var ct = cam.transform;
            Vector3 prevCam = ct.position;
            float prevX = cam.WorldToViewportPoint(session.PlayerView.transform.position).x;
            float saved = Time.captureDeltaTime;
            for (int f = 0; f < frames; f++)
            {
                float raw = f % 13 == 12 ? 0.022f : (f % 13 == 0 && f > 0 ? 0.0113f : 1f / 60f + ((float)rng.NextDouble() * 2f - 1f) * 0.001f);
                Time.captureDeltaTime = raw;
                yield return null;
                float dt = Time.deltaTime;
                var c = session.Sim.DriftCue;
                if (c.Active && cueReal < 0f) cueReal = 0f;
                bool tap = c.Active && tapAt >= 0f && !tapped && cueReal >= tapAt;
                if (tap) { tapped = true; tapHold = 4; }
                if (tapHold > 0) { tap = true; tapHold--; }
                var cmd = drive; cmd.Drift = tap; session.DiagCmd = cmd;
                evFrame = f;
                session.Update(dt, false);
                if (cueReal >= 0f) cueReal += raw;
                if (!c.Active && !tap) cueReal = -1f;
                var b = session.Sim.Player;
                var vpc = cam.WorldToViewportPoint(session.PlayerView.transform.position);
                float x = vpc.x; float yv = vpc.y; float dyv = yv - _shakePrevY; _shakePrevY = yv;
                ShakeMovers(session, cam, name, f, dt);
                Vector3 cp = ct.position;
                float adv = new Vector2(cp.x - prevCam.x, cp.z - prevCam.z).magnitude;
                float roll = Mathf.DeltaAngle(0f, ct.eulerAngles.z);
                Debug.Log($"[ShakeDiag] {name} f={f} raw={raw * 1000f:F2} dt={dt * 1000f:F2} ts={Time.timeScale:F2} s={b.Loc.MainS:F2} kmh={b.ForwardSpeed * 3.6f:F1} speed={b.Speed:F3} grounded={b.Grounded} cue={c.Active} holding={c.Holding} tap={tap} x={x:F5} dx={x - prevX:F5} y={yv:F5} dy={dyv:F5} camAdv={adv:F4} roll={roll:F3}");
                prevX = x; prevCam = cp;
                if (renders < maxRenders && Time.timeScale < 0.99f)
                {
                    File.WriteAllBytes(Path.Combine(dir, $"f{f:0000}.png"), Render(cam, w, h));
                    var vp = cam.WorldToViewportPoint(session.PlayerView.transform.position);
                    Debug.Log($"[ShakeDiag] {name} render f={f} carPx=({vp.x * w:F1},{(1f - vp.y) * h:F1})");
                    renders++;
                }
                if (b.Loc.MainS > stopS) break;
            }
            Time.captureDeltaTime = saved;
            LevelSim.DiagOnEmit = null;
        }

        private static float _shakePrevY;
        private static readonly Dictionary<int, Vector3> _zDrawnWas = new Dictionary<int, Vector3>();
        private static Vector3[] _funnelDrawnWas;
        private static float[] _lampYawWas;

        /// <summary>DIAG: the dead in view (drawn advance against sim speed), page 7's lit searchlights' yaw rate, page 4's funnels' speed.</summary>
        private static void ShakeMovers(DriveSession session, Camera cam, string name, int f, float dt)
        {
            if (dt <= 0f) return;
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var ents = session.DiagEntities;
            var views = (Dictionary<int, CharacterPuppet>)typeof(EntityViews).GetField("_zombies", bf).GetValue(ents);
            var sb = new StringBuilder();
            int n = 0;
            var seen = new HashSet<int>();
            foreach (var z in session.Sim.Zombies.All)
            {
                if (!views.TryGetValue(z.Id, out var pup) || pup == null) continue;
                seen.Add(z.Id);
                Vector3 drawn = pup.transform.position;
                bool had = _zDrawnWas.TryGetValue(z.Id, out var was);
                _zDrawnWas[z.Id] = drawn;
                var vp = cam.WorldToViewportPoint(drawn);
                if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;
                bool flung = z.State == ZombieState.Flung;
                float simSpeed = flung ? z.FlingVelocity.Length() : z.Velocity.Length();
                if (simSpeed < 2f || z.State == ZombieState.Latched) continue;
                if (!had) { sb.Append($" z{z.Id}:first"); continue; }
                float ratio = (drawn - was).magnitude / (simSpeed * dt);
                sb.Append($" z{z.Id}:{ratio:F3}:{z.State}:{simSpeed:F1}");
                n++;
            }
            var gone = new List<int>(); foreach (var k in _zDrawnWas.Keys) if (!seen.Contains(k)) gone.Add(k); foreach (var k in gone) _zDrawnWas.Remove(k);
            if (sb.Length > 0) Debug.Log($"[MoverDiag] {name} f={f} ts={Time.timeScale:F2} dead n={n}{sb}");
            var hunt = typeof(DriveSession).GetField("_hunt", bf)?.GetValue(session);
            if (hunt != null)
            {
                var lamps = (Transform[])hunt.GetType().GetField("_lamps", bf).GetValue(hunt);
                var lights = (Light[])hunt.GetType().GetField("_lights", bf).GetValue(hunt);
                if (_lampYawWas == null || _lampYawWas.Length != lamps.Length) _lampYawWas = new float[lamps.Length];
                var lb = new StringBuilder();
                for (int i = 0; i < lamps.Length; i++)
                {
                    if (lamps[i] == null) continue;
                    float yaw = lamps[i].eulerAngles.y;
                    float rate = Mathf.DeltaAngle(_lampYawWas[i], yaw) / dt;
                    _lampYawWas[i] = yaw;
                    bool lit = lights != null && i < lights.Length && lights[i] != null && lights[i].enabled && lights[i].gameObject.activeInHierarchy;
                    if (lit) lb.Append($" L{i}:{rate:F2}");
                }
                if (lb.Length > 0) Debug.Log($"[HuntDiag] {name} f={f} dt={dt * 1000f:F2}{lb}");
            }
            var storm = typeof(DriveSession).GetField("_storm", bf)?.GetValue(session);
            if (storm != null)
            {
                var fun = (GameObject[])storm.GetType().GetField("_funnels", bf).GetValue(storm);
                if (_funnelDrawnWas == null || _funnelDrawnWas.Length != fun.Length) _funnelDrawnWas = new Vector3[fun.Length];
                var fb = new StringBuilder();
                for (int i = 0; i < fun.Length; i++)
                {
                    if (fun[i] == null || !fun[i].activeInHierarchy) continue;
                    var pos = fun[i].transform.position;
                    float sp = new Vector2(pos.x - _funnelDrawnWas[i].x, pos.z - _funnelDrawnWas[i].z).magnitude / dt;
                    _funnelDrawnWas[i] = pos;
                    fb.Append($" F{i}:{sp:F2}");
                }
                if (fb.Length > 0) Debug.Log($"[StormDiag] {name} f={f} dt={dt * 1000f:F2}{fb}");
            }
        }

        /// <summary>
        /// DIAG (-allCars): every vehicle in VehicleCatalog as the player's car, parked on this page: the lamps from the
        /// front quarter and behind, then the view posed in the air (rising, falling) against on the ground, each wheel in
        /// the Body shell's frame, and a side-on frame nose down.
        /// </summary>
        private IEnumerator AllCars(DriveSession session, Camera cam, string outDir, int w, int h)
        {
            var byId = (Dictionary<string, VehicleSpec>)typeof(VehicleCatalog).GetField("_byId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            var ids = new List<string>(byId.Keys);
            string only = Arg("-allCarsOnly");
            Debug.Log($"[AllCars] {ids.Count} vehicles: {string.Join(",", ids)}");
            var wf = typeof(VehicleView).GetField("_wheels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var id in ids)
            {
                if (only != null && !only.Contains(id)) continue;
                try { session.Sim.SwapCar(id); } catch (Exception e) { Debug.LogError($"[AllCars] {id}: swap failed: {e.Message}"); continue; }
                session.Parked = true;
                var pb = session.Sim.Player; pb.Velocity = System.Numerics.Vector2.Zero; pb.YawRate = 0f;
                for (int k = 0; k < 20; k++) { session.Update(1f / 30f, false); yield return null; }
                var spec = session.Sim.Player.Spec;
                var v = session.PlayerView;
                var root = v.transform;
                float dist = spec.Length * 0.9f + 2.5f, hgt = Mathf.Max(1.1f, spec.Height * 0.75f);
                foreach (var (tag, ang) in new[] { ("front", 150f), ("rear", 0f) })
                {
                    var back = Quaternion.Euler(0f, root.eulerAngles.y + ang, 0f) * Vector3.back;
                    cam.transform.position = root.position + back * dist + Vector3.up * hgt;
                    cam.transform.LookAt(root.position + Vector3.up * spec.Height * 0.45f);
                    File.WriteAllBytes(Path.Combine(outDir, $"{id}_lamps_{tag}.png"), Render(cam, w, h));
                }
                // The pose test: no more session updates; PoseRaw alone, as EntityViews/DriveSession call it.
                var body = new VehicleBody(spec) { Position = pb.Position, Yaw = pb.Yaw };
                Vector3 pos = Conv.V(pb.Position); float yawDeg = pb.Yaw * Mathf.Rad2Deg;
                var wheels = (List<Transform>)wf.GetValue(v);
                Vector3[] Measure() { var r = new Vector3[wheels.Count]; for (int i = 0; i < wheels.Count; i++) r[i] = v.Body.InverseTransformPoint(wheels[i].position); return r; }
                Vector3[] Pose(bool grounded, float vy) { body.Grounded = grounded; body.VerticalVelocity = vy; for (int k = 0; k < 45; k++) v.PoseRaw(pos, yawDeg, body, 1f / 30f, 0f); return Measure(); }
                var ground = Pose(true, 0f);
                var up = Pose(false, 8f);
                float rootUp = Mathf.DeltaAngle(0f, root.eulerAngles.x);
                var down = Pose(false, -8f);
                float rootDown = Mathf.DeltaAngle(0f, root.eulerAngles.x);
                float maxShift = 0f; var sbw = new StringBuilder();
                for (int i = 0; i < wheels.Count; i++)
                {
                    float d1 = (up[i] - ground[i]).magnitude, d2 = (down[i] - ground[i]).magnitude;
                    maxShift = Mathf.Max(maxShift, Mathf.Max(d1, d2));
                    sbw.Append($" {wheels[i].name}:{Mathf.Max(d1, d2):F3}");
                }
                bool wheelsUnderBody = wheels.Count > 0 && wheels[0].IsChildOf(v.Body);
                Debug.Log($"[AllCars] {id} class={spec.Class} wheels={wheels.Count} underBody={wheelsUnderBody} rootPitch up={rootUp:F1} down={rootDown:F1} maxWheelShift={maxShift:F3}{sbw}");
                // Side-on, nose down (still posed falling).
                cam.transform.position = root.position + root.right * (spec.Length * 1.1f + 2f) + Vector3.up * (spec.Height * 0.5f);
                cam.transform.LookAt(root.position + Vector3.up * spec.Height * 0.4f);
                File.WriteAllBytes(Path.Combine(outDir, $"{id}_air_side.png"), Render(cam, w, h));
                Pose(true, 0f);
                yield return null;
            }
        }

        /// <summary>
        /// DIAG: the bot drives. -shotsCapture: at 15/50/85% of each authored shot, the frame, a car-only mask and the car
        /// in magenta in the full scene (hidden share = 1 - magenta/mask), the car's box and the road 25 m ahead.
        /// -fxLog: each kind of ParticleSystem's cullingMode once, the tornado dust's count each second, and the fireball and
        /// debris counts after the first blast (one frame saved).
        /// </summary>
        private IEnumerator ShotsAndFx(DriveSession session, Camera cam, string outDir, string name, int w, int h, int frames)
        {
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var shotF = typeof(DriveSession).GetField("_shot", bf); var fromF = typeof(DriveSession).GetField("_shotFrom", bf);
            bool shots = Arg("-shotsCapture") != null, fx = Arg("-fxLog") != null;
            var taken = new HashSet<string>(); var kinds = new HashSet<string>();
            int blastFrames = -1; bool blastSaved = false; float nextSec = 0f;
            bool boostDiag = Arg("-diagBoost") != null;   // DIAG: the bot holds boost flat out (a player boosting through a shot)
            var holdF = typeof(AutoDriver).GetField("_boostHold", bf);
            for (int f = 0; f < frames; f++)
            {
                if (boostDiag && session.Bot != null) { session.Bot.Cruise = 80f; holdF?.SetValue(session.Bot, 1f); session.Sim.Rush = 1f; }
                session.Update(1f / 30f, false);
                yield return null;
                var b = session.Sim.Player;
                if (boostDiag && f % 15 == 0) Debug.Log($"[BoostDiag] f={f} s={b.Loc.MainS:F1} v={b.ForwardSpeed:F1} boosting={b.Boosting}");
                if (shots)
                {
                    var sh = (ShotDef)shotF.GetValue(session);
                    if (sh != null)
                    {
                        float k = (Time.time - (float)fromF.GetValue(session)) / Mathf.Max(0.5f, sh.Seconds);
                        foreach (float tgt in new[] { 0.15f, 0.5f, 0.85f })
                        {
                            string key = $"{sh.Kind}_{Mathf.RoundToInt(sh.MainS)}_{Mathf.RoundToInt(tgt * 100)}";
                            if (k >= tgt && !taken.Contains(key)) { taken.Add(key); ShotMeasure(session, cam, w, h, Path.Combine(outDir, $"{name}_{key}.png"), key, k); }
                        }
                    }
                    // Every frame through the shot and 10 after: the car's screen x, y and dy; the first 3 and the 3 after saved.
                    if (sh != null) { if (_shotIn < 0) { _shotIn = 0; _shotAfter = -1; } _shotKey = $"{sh.Kind}_{Mathf.RoundToInt(sh.MainS)}"; }
                    else if (_shotIn >= 0) { _shotIn = -1; _shotAfter = 0; }
                    if (_shotIn >= 0 || (_shotAfter >= 0 && _shotAfter < 31))
                    {
                        var vp = cam.WorldToViewportPoint(session.PlayerView.transform.position + Vector3.up * 0.6f);
                        bool on = vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
                        string ph = _shotIn >= 0 ? $"in{_shotIn}" : $"after{_shotAfter}";
                        Debug.Log($"[ShotTrack] {_shotKey} {ph} f={f} s={b.Loc.MainS:F1} x={vp.x:F4} y={vp.y:F4} dy={vp.y - _shotPrevY:F4} dx={vp.x - _shotPrevX:F4} onScreen={on} z={vp.z:F1}");
                        if ((_shotIn >= 0 && _shotIn < 3) || (_shotAfter >= 0 && _shotAfter < 8)) File.WriteAllBytes(Path.Combine(outDir, $"{name}_{_shotKey}_{ph}.png"), Render(cam, w, h));
                        if (_shotIn >= 0) _shotIn++; else _shotAfter++;
                    }
                    { var v2 = cam.WorldToViewportPoint(session.PlayerView.transform.position + Vector3.up * 0.6f); _shotPrevX = v2.x; _shotPrevY = v2.y; }
                    if (taken.Count >= 3 && sh == null && FloatArg("-shotStopAfter", 0f) > 0f && _shotAfter >= 31) break;
                }
                if (fx)
                {
                    if (f % 30 == 0)
                        foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                            if (kinds.Add(ps.name)) Debug.Log($"[FxDiag] {name} kind={ps.name} cull={ps.main.cullingMode} parent={(ps.transform.parent == null ? "-" : ps.transform.parent.name)} s={b.Loc.MainS:F0}");
                    if (Time.time >= nextSec)
                    {
                        nextSec = Time.time + 1f;
                        var storm = typeof(DriveSession).GetField("_storm", bf)?.GetValue(session);
                        if (storm != null)
                        {
                            var fun = (GameObject[])storm.GetType().GetField("_funnels", bf).GetValue(storm);
                            var sb = new StringBuilder();
                            for (int i = 0; i < fun.Length; i++)
                            {
                                if (fun[i] == null) continue;
                                int n = 0; foreach (var ps in fun[i].GetComponentsInChildren<ParticleSystem>(true)) n += ps.particleCount;
                                var vp = cam.WorldToViewportPoint(fun[i].transform.position);
                                bool inView = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
                                sb.Append($" F{i}: active={fun[i].activeInHierarchy} particles={n} inView={inView}");
                            }
                            Debug.Log($"[FxDiag] {name} t={Time.time:F1} s={b.Loc.MainS:F0} tornado{sb}");
                        }
                    }
                    if (Arg("-stageBlast") != null && (f == 60 || f == 240))
                    {
                        var t = session.PlayerView.transform;
                        _blastAt = f == 60 ? t.position + t.forward * 12f + Vector3.up : t.position - t.forward * 60f + Vector3.up;
                        session.DiagEntities.Explode(_blastAt, 2.4f);
                        blastFrames = 0; blastSaved = f != 60;
                        Debug.Log($"[FxDiag] {name} staged blast at f={f} {(f == 60 ? "12 m ahead" : "60 m behind")} pos={_blastAt}");
                    }
                    int fire = 0, debris = 0;
                    foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                    {
                        if (ps.name.StartsWith("Fireball")) fire += ps.particleCount;
                        if (ps.name.StartsWith("Debris")) debris += ps.particleCount;
                    }
                    if (blastFrames < 0 && (fire > 0 || debris > 0)) blastFrames = 0;
                    if (blastFrames >= 0 && blastFrames < 45)
                    {
                        var bv = cam.WorldToViewportPoint(_blastAt);
                        Debug.Log($"[FxDiag] {name} blast+{blastFrames} s={b.Loc.MainS:F0} fireball={fire} debris={debris} blastInView={bv.z > 0 && bv.x > 0 && bv.x < 1 && bv.y > 0 && bv.y < 1}");
                        if (!blastSaved && blastFrames == 6) { File.WriteAllBytes(Path.Combine(outDir, $"{name}_blast.png"), Render(cam, w, h)); blastSaved = true; }
                        blastFrames++;
                    }
                }
                if (b.Loc.MainS > FloatArg("-driveStopS", 1e9f)) break;
            }
        }

        private static Vector3 _blastAt;
        private static int _shotIn = -1, _shotAfter = -1; private static string _shotKey = ""; private static float _shotPrevX, _shotPrevY;

        private static Color32[] Pixels(RenderTexture rt)
        {
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = active;
            var px = tex.GetPixels32(); Destroy(tex); return px;
        }

        private static void ShotMeasure(DriveSession session, Camera cam, int w, int h, string file, string key, float k)
        {
            File.WriteAllBytes(file, Render(cam, w, h));
            var rends = session.PlayerView.GetComponentsInChildren<Renderer>();
            var mats = new Material[rends.Length][]; var layers = new int[rends.Length];
            var sh = Shader.Find("Sprites/Default");
            var white = new Material(sh) { color = Color.white }; var mag = new Material(sh) { color = Color.magenta };
            var go = new GameObject("DiagMaskCam"); var mc = go.AddComponent<Camera>(); mc.CopyFrom(cam); mc.aspect = w / (float)h; mc.allowMSAA = false;
            var rt = RenderTexture.GetTemporary(w, h, 24); mc.targetTexture = rt;
            void Paint(Material m, int layer) { for (int i = 0; i < rends.Length; i++) { var a = new Material[rends[i].sharedMaterials.Length]; for (int j = 0; j < a.Length; j++) a[j] = m; rends[i].sharedMaterials = a; rends[i].gameObject.layer = layer; } }
            for (int i = 0; i < rends.Length; i++) { mats[i] = rends[i].sharedMaterials; layers[i] = rends[i].gameObject.layer; }
            Paint(white, 31); mc.cullingMask = 1 << 31; mc.clearFlags = CameraClearFlags.SolidColor; mc.backgroundColor = Color.black; mc.Render();
            var A = Pixels(rt);
            Paint(mag, 31); mc.cullingMask = cam.cullingMask | (1 << 31); mc.clearFlags = cam.clearFlags; mc.backgroundColor = cam.backgroundColor; mc.Render();
            var B = Pixels(rt);
            for (int i = 0; i < rends.Length; i++) { rends[i].sharedMaterials = mats[i]; rends[i].gameObject.layer = layers[i]; }
            RenderTexture.ReleaseTemporary(rt); Destroy(go); Destroy(white); Destroy(mag);
            int all = 0, vis = 0, x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                var a = A[y * w + x]; if (a.r < 128) continue;
                all++; int yy = h - 1 - y; if (x < x0) x0 = x; if (x > x1) x1 = x; if (yy < y0) y0 = yy; if (yy > y1) y1 = yy;
                var c = B[y * w + x]; if (c.r > 200 && c.g < 90 && c.b > 200) vis++;
            }
            var bdy = session.Sim.Player;
            var ahead = Conv.V(session.Def.Track.Main.WorldAt(bdy.Loc.MainS + 25f, 0f, 0f));
            var va = cam.WorldToViewportPoint(ahead);
            bool roadAhead = va.z > 0f && va.x >= 0f && va.x <= 1f && va.y >= 0f && va.y <= 1f;
            float hidden = all > 0 ? 1f - vis / (float)all : 1f;
            Debug.Log($"[ShotDiag] {key} k={k:F2} s={bdy.Loc.MainS:F1} carPx={all} box=({x0},{y0})-({x1},{y1}) boxShare={(all > 0 ? (x1 - x0 + 1) * (y1 - y0 + 1) / (float)(w * h) : 0f):F3} hidden={hidden:F3} roadAhead={roadAhead} roadAheadPx=({va.x * w:F0},{(1f - va.y) * h:F0}) file={Path.GetFileName(file)}");
        }

        /// <summary>DIAG: every Light under the player's car and under the nearest gang car.</summary>
        private static void LightsLog(DriveSession session, string frame)
        {
            var me = session.PlayerView;
            VehicleView near = null; float best = 1e9f;
            foreach (var v in UnityEngine.Object.FindObjectsByType<VehicleView>(FindObjectsSortMode.None))
            {
                if (v == me) continue;
                float d = Vector3.Distance(v.transform.position, me.transform.position);
                if (d < best) { best = d; near = v; }
            }
            foreach (var (tag, v) in new[] { ("player", me), ("nearest", near) })
            {
                if (v == null) { Debug.Log($"[LightsDiag] {frame} {tag}: none"); continue; }
                float road = v.transform.position.y;
                foreach (var l in v.GetComponentsInChildren<Light>(true))
                {
                    var c = l.cookie;
                    string ck = c == null ? "null" : $"{c.name} {(c is Texture2D t2 ? t2.format.ToString() : c.GetType().Name)} {c.width}x{c.height} wrap={c.wrapMode} dim={c.dimension}";
                    var par = l.transform.parent;
                    Debug.Log($"[LightsDiag] {frame} {tag}={v.Spec?.Id} dist={(v == me ? 0f : best):F1} light={l.name} enabled={l.enabled} type={l.type} spot={l.spotAngle:F1} inner={l.innerSpotAngle:F1} range={l.range:F1} intensity={l.intensity:F2} renderMode={l.renderMode} cookie=[{ck}] parent={(par == null ? "-" : par.name)} parentLocalRot={(par == null ? "-" : par.localRotation.eulerAngles.ToString("F1"))} localRot={l.transform.localRotation.eulerAngles:F1} pos={l.transform.position:F2} heightAboveCarRoot={l.transform.position.y - road:F2} fwd={l.transform.forward:F3} up={l.transform.up:F3}");
                }
            }
        }

        /// <summary>DIAG: a white ComicToon wall 5 m ahead of the parked car, lit by its headlights, seen from behind and above.</summary>
        private IEnumerator BeamWall(DriveSession session, Camera cam, string outDir, string name, int w, int h)
        {
            session.Parked = true;
            var pb = session.Sim.Player; pb.Velocity = System.Numerics.Vector2.Zero; pb.YawRate = 0f;
            for (int k = 0; k < 30; k++) { session.Update(1f / 30f, false); yield return null; }
            var car = session.PlayerView.transform;
            LightsLog(session, name + "_wall");
            float dist = FloatArg("-wallDist", 5f);
            Vector3 fwd = Vector3.ProjectOnPlane(car.forward, Vector3.up).normalized;
            float road = car.position.y;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "DiagBeamWall";
            Destroy(wall.GetComponent<Collider>());
            wall.transform.position = car.position + fwd * (session.Sim.Player.Spec.HalfLength + dist) + Vector3.up * 3f;
            wall.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            wall.transform.localScale = new Vector3(14f, 6f, 0.2f);
            var r = wall.GetComponent<MeshRenderer>();
            r.sharedMaterial = OneLastDrive.Game.Rendering.ComicMaterials.Toon;
            OneLastDrive.Game.Rendering.ComicMaterials.Apply(r, Color.white, Color.white, Color.white, 1f, Color.white);
            Debug.Log($"[BeamWall] {name} wall face at {session.Sim.Player.Spec.HalfLength + dist:F1} m ahead of the car's middle, road y={road:F2}, material={r.sharedMaterial.name} shader={r.sharedMaterial.shader.name}");
            string tc = Arg("-beamCookie");   // DIAG: a test cookie: top half lit, bottom dark, a notch in the lit half's first 32 columns
            if (tc != null)
            {
                var fmt = tc == "rgba" ? TextureFormat.RGBA32 : TextureFormat.Alpha8;
                var tex = new Texture2D(128, 128, fmt, false) { wrapMode = TextureWrapMode.Clamp, name = "DiagCookie_" + tc };
                var px = new Color[128 * 128];
                for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    float a = (y < 64 && x >= 32) ? 1f : 0f;
                    px[y * 128 + x] = new Color(1f, 1f, 1f, a);
                }
                tex.SetPixels(px); tex.Apply(false, false);
                foreach (var l in session.PlayerView.GetComponentsInChildren<Light>(true)) { l.cookie = tex; l.intensity = FloatArg("-beamIntensity", 1f); }
                Debug.Log($"[BeamWall] {name} test cookie {tex.name} {tex.format} intensity={FloatArg("-beamIntensity", 1f)}");
            }
            else if (Arg("-beamIntensity") != null) foreach (var l in session.PlayerView.GetComponentsInChildren<Light>(true)) l.intensity = FloatArg("-beamIntensity", 1f);
            for (int k = 0; k < 3; k++) { session.Update(1f / 30f, false); yield return null; }
            cam.transform.position = car.position - fwd * 4f + Vector3.up * 3f;
            cam.transform.LookAt(wall.transform.position - fwd * 0.1f + Vector3.down * 1.5f);
            File.WriteAllBytes(Path.Combine(outDir, name + "_beamwall.png"), Render(cam, w, h));
            // Where heights on the wall fall on the frame (pixel rows), on the wall's centre line.
            Vector3 face = wall.transform.position - fwd * 0.1f; face.y = road;
            var sb = new StringBuilder($"[BeamWall] {name} rows:");
            for (float hh = 0f; hh <= 6.01f; hh += 0.25f) { var v = cam.WorldToViewportPoint(face + Vector3.up * hh); sb.Append($" h{hh:F2}=y{(1f - v.y) * h:F0}"); }
            var vl = cam.WorldToViewportPoint(face + Vector3.left * 0f); 
            sb.Append($" centreX={cam.WorldToViewportPoint(face).x * w:F0}");
            Debug.Log(sb.ToString());
            // Lights off for a reference frame.
            foreach (var l in session.PlayerView.GetComponentsInChildren<Light>(true)) l.enabled = false;
            File.WriteAllBytes(Path.Combine(outDir, name + "_beamwall_off.png"), Render(cam, w, h));
            Destroy(wall);
        }
    }
}
