using System;
using System.IO;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    [Serializable]
    public sealed class GameSettings
    {
        public int GraphicsTier = -1;     // -1 auto
        // Saves from before the FramePacer stepped resolution and frame rate down first held tiers chosen while it
        // didn't (owner, 29 Nov 2026 playtest: "Graphics setting says LOW", on an iPhone 17 Pro Max): below this
        // version a saved tier goes back to AUTO once.
        public int GraphicsVersion;
        public const int CurrentGraphicsVersion = 1;
        public bool TiltSteering;
        public float Master = 0.9f, Music = 0.7f, Sfx = 0.9f;
    }

    [Serializable]
    public sealed class SaveGame
    {
        public RunState Run;
        public bool HasRun;       // JsonUtility never stores null objects, so track it explicitly
        public int NextLevel = 3;
        public bool InSlice = true;
        public GameSettings Settings = new GameSettings();
        // The spread's trophy case: each page's best ticks (index: the page; 0 not yet driven to its end, 1 to 3 ticks).
        public int[] Ticks = new int[10];
    }

    /// <summary>
    /// The whole game on one GameObject: title, level select, cutscenes, driving, pause and
    /// checkpoint restarts, the safe stop, and the end of the vertical slice. Created by
    /// <see cref="GameBoot"/> in any scene, so the project needs no hand-built scene objects.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        private enum State { Title, LevelSelect, Settings, Intro, Driving, Paused, Failed, Panel, Outro, SafeStop, SliceEnd, Salvage }

        public static GameFlow Instance { get; private set; }

        private State _state = State.Title;
        private State _settingsReturn;
        private ChaseCamera _cam;
        private ComicPostFX _post;
        private SkyRig _sky;
        private InputRouter _input;
        private DriveSession _session;
        private CutscenePlayer _cutscene;
        private PanelFreeze _panel;
        private SafeStopScreen _safe;
        private SaveGame _save = new SaveGame();
        private RunState _run;
        private int _level;
        private bool _inSlice;
        private float _stateTime;
        private int _menuIndex;
        private string _failReason;
        private SalvageFind _find;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "one_last_drive_save.json");

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("One Last Drive");
            DontDestroyOnLoad(go);
            go.AddComponent<GameFlow>();
        }

        private void Awake()
        {
            Instance = this;
            LoadSave();
            int tier = _save.Settings.GraphicsTier >= 0 ? _save.Settings.GraphicsTier : GraphicsTier.AutoDetect();
            GraphicsTier.Apply(tier);
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _cam = ChaseCamera.Create(transform);
            _post = _cam.gameObject.AddComponent<ComicPostFX>();
            _post.Tier = GraphicsTier.Current;
            _sky = SkyRig.Create(transform);
            if (_sky != null && _sky.Sun != null) RenderSettings.sun = _sky.Sun;
            _input = gameObject.AddComponent<InputRouter>();
            _input.TiltSteering = _save.Settings.TiltSteering;
            FramePacer.Ensure(gameObject); // phones only: steps quality down if frames run long
            AudioDirector.Create(transform);
            ApplyAudioSettings();
            EnterTitle();
        }

        private void ApplyAudioSettings()
        {
            var a = AudioDirector.Instance;
            if (a == null) return;
            a.MasterVolume = _save.Settings.Master;
            a.MusicVolume = _save.Settings.Music;
            a.SfxVolume = _save.Settings.Sfx;
        }

        // ------------------------------------------------------------ save

        private void LoadSave()
        {
            try
            {
                if (File.Exists(SavePath)) _save = JsonUtility.FromJson<SaveGame>(File.ReadAllText(SavePath)) ?? new SaveGame();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[OneLastDrive] Could not read the save: " + e.Message);
                _save = new SaveGame();
            }
            if (_save.Settings == null) _save.Settings = new GameSettings();
            if (_save.Ticks == null || _save.Ticks.Length < 10) System.Array.Resize(ref _save.Ticks, 10);
            if (_save.Settings.GraphicsVersion < GameSettings.CurrentGraphicsVersion)
            {
                _save.Settings.GraphicsTier = -1;
                _save.Settings.GraphicsVersion = GameSettings.CurrentGraphicsVersion;
                WriteSave();
            }
        }

        private void WriteSave()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(_save, true)); }
            catch (Exception e) { Debug.LogWarning("[OneLastDrive] Could not write the save: " + e.Message); }
        }

        // ------------------------------------------------------------ states

        private void Go(State s)
        {
            _state = s;
            _stateTime = 0f;
            _menuIndex = 0;
            _input?.ClearMenuFlags();
        }

        private void EnterTitle()
        {
            Cleanup();
            Time.timeScale = 1f;
            // Attract mode: the robot driver cruises the Oklahoma plains under the stars.
            _session = new DriveSession(LevelRegistry.Build(6), LevelRegistry.StartRun(6), 300f, _cam, _post, _sky, _input, true);
            AudioDirector.Instance?.SetMusic(MusicMode.Title, 0.5f);
            AudioDirector.Instance?.SetRadio(-1);
            Go(State.Title);
        }

        private void StartLevel(int number, RunState run, bool inSlice)
        {
            Cleanup();
            _level = number;
            _run = run;
            _inSlice = inSlice;
            var def = LevelRegistry.Build(number);
            _session = new DriveSession(def, run, 0f, _cam, _post, _sky, _input, false);
            AudioDirector.Instance?.SetMusic(def.Silent ? MusicMode.None : def.IsLeisure ? MusicMode.Leisure : MusicMode.Cutscene, 0.4f);
            AudioDirector.Instance?.SetRadio(-1);
            var pages = Cutscenes.For("l" + number + "_intro", run.Bond);
            if (pages != null) { _cutscene = new CutscenePlayer(pages, _session, transform); Go(State.Intro); }
            else BeginDriving();
        }

        private void BeginDriving()
        {
            _cutscene?.Dispose();
            _cutscene = null;
            var def = _session.Def;
            var a = AudioDirector.Instance;
            if (a != null)
            {
                a.StartEngine(_session.Sim.Spec);   // the car's own starter, unless it's already running
                if (def.Silent) { a.SetMusic(MusicMode.None, 0.6f); a.SetRadio(-1); }   // the silence rule: not even music
                else if (def.IsLeisure) { a.SetMusic(MusicMode.Leisure, 0.3f); a.SetRadio(-1); }
                else a.SetMusic(MusicMode.Battle, 0.3f);
            }
            Go(State.Driving);
        }

        private void Cleanup()
        {
            _panel?.Dispose();
            _panel = null;
            _cutscene?.Dispose();
            _cutscene = null;
            _safe?.Dispose();
            _safe = null;
            _session?.Dispose();
            _session = null;
            if (_sky != null) _sky.HideConstellations();
            _cam.ClearShot();
        }

        private void LevelComplete()
        {
            AudioDirector.Instance?.StopEngine();
            var pages = Cutscenes.For("l" + _level + "_outro", _session.Sim.Run.Bond);
            if (pages != null) { _cutscene = new CutscenePlayer(pages, _session, transform); Go(State.Outro); AudioDirector.Instance?.SetMusic(MusicMode.Cutscene, 0.5f); }
            else AfterOutro();
        }

        private void AfterOutro()
        {
            _cutscene?.Dispose();
            _cutscene = null;
            var stop = LevelRegistry.SafeStopAfter(_level, _run);
            if (stop != null)
            {
                _run.Damage = _session.Sim.Run.Damage;
                _safe = new SafeStopScreen(stop, _run, _session);
                AudioDirector.Instance?.SetMusic(MusicMode.SafeStop, 0.4f);
                SaveProgress(_level);
                Go(State.SafeStop);
                return;
            }
            NextLevel();
        }

        private void SaveProgress(int finished)
        {
            int idx = Array.IndexOf(LevelRegistry.Slice, finished);
            _save.Run = _run.Clone();
            _save.HasRun = true;
            _save.NextLevel = idx >= 0 && idx + 1 < LevelRegistry.Slice.Length ? LevelRegistry.Slice[idx + 1] : -1;
            _save.InSlice = _inSlice;
            WriteSave();
        }

        private void NextLevel()
        {
            if (_inSlice)
            {
                int idx = Array.IndexOf(LevelRegistry.Slice, _level);
                if (idx >= 0 && idx + 1 < LevelRegistry.Slice.Length)
                {
                    SaveProgress(_level);
                    StartLevel(LevelRegistry.Slice[idx + 1], _run, true);
                    return;
                }
            }
            SaveProgress(_level);
            Cleanup();
            AudioDirector.Instance?.SetMusic(MusicMode.Ending, 0.6f);
            Go(State.SliceEnd);
        }

        // ------------------------------------------------------------ update

        private void Update()
        {
            float dt = Time.deltaTime;
            _stateTime += Time.unscaledDeltaTime;
            switch (_state)
            {
                case State.Title:
                case State.LevelSelect:
                case State.Settings:
                    _session?.Update(dt, false);
                    MenuInput();
                    break;
                case State.Intro:
                case State.Outro:
                    _cutscene.Update(Time.unscaledDeltaTime);
                    if (_input.AdvancePressed || _input.TapPressed) _cutscene.Advance();
                    if (_input.BackPressed) _cutscene.Skip();
                    if (_cutscene.Done) { if (_state == State.Intro) BeginDriving(); else AfterOutro(); }
                    break;
                case State.Driving:
                    if (_input.PausePressed) { Pause(true); break; }
                    if (_session.Sim.NearbyFind != null && _input.ConsumeGearPress()) { OpenSalvage(_session.Sim.NearbyFind); break; }
                    _session.Update(dt, false);
                    var sim = _session.Sim;
                    if (sim.Outcome == LevelOutcome.Failed && _stateTime > 0.1f) { _failReason = sim.FailReason; Time.timeScale = 1f; Go(State.Failed); AudioDirector.Instance?.StopEngine(); }
                    // A page freezes into its panel the moment it's finished (docs/NINE_LEVELS.md): the panel's own line
                    // stands in for any closing talk. A level with no Panel Run drives on until the talk is done.
                    else if (sim.Outcome == LevelOutcome.Complete && _session.Def.Panel != null) { _run = sim.Run; _panel = new PanelFreeze(_session, _post); Go(State.Panel); }
                    else if (sim.Outcome == LevelOutcome.Complete && !sim.Dialogue.Busy) { _run = sim.Run; LevelComplete(); }
                    if (_post != null) _post.Desaturate = Mathf.MoveTowards(_post.Desaturate, 0f, Time.unscaledDeltaTime * 2f);
                    break;
                case State.Panel:
                    _panel.Update(Time.unscaledDeltaTime);
                    _session.Update(0f, true);
                    if (_input.AdvancePressed || _input.TapPressed) _panel.Advance();
                    if (_panel.Done)
                    {
                        // The spread keeps each page's best (docs/NINE_LEVELS.md: "the save file and the trophy case").
                        _save.Ticks[_level] = Mathf.Max(_save.Ticks[_level], _session.Sim.Grade.Ticks);
                        WriteSave();
                        _panel.Dispose(); _panel = null; LevelComplete();
                    }
                    break;
                case State.Paused:
                    _session?.Update(0f, true);
                    if (_input.PausePressed || _input.BackPressed) Pause(false);
                    MenuInput();
                    break;
                case State.Failed:
                    _session?.Update(0f, true);
                    if (_post != null) _post.Desaturate = Mathf.MoveTowards(_post.Desaturate, 0.85f, Time.unscaledDeltaTime);
                    MenuInput();
                    break;
                case State.SafeStop:
                    _safe.Update(Time.unscaledDeltaTime);
                    _session?.Update(0f, true);
                    if (_safe.Done) { _safe.Dispose(); _safe = null; NextLevel(); }
                    break;
                case State.SliceEnd:
                    if ((_input.AdvancePressed || _input.TapPressed) && _stateTime > 1.5f) EnterTitle();
                    break;
                case State.Salvage:
                    _session?.Update(0f, true);
                    MenuInput();
                    if (_input.BackPressed) CloseSalvage();
                    break;
            }
        }

        // ------------------------------------------------------------ the Salvage Check on the road

        private void OpenSalvage(SalvageFind f)
        {
            _find = _session.Sim.PopHood(f);
            Time.timeScale = 0f;
            var a = AudioDirector.Instance;
            a?.Sfx(SfxKind.HoodPop);
            if (f.Condition == SalvageCondition.Ready) a?.ShowEngine(f.Spec, 0.7f);
            Go(State.Salvage);
        }

        private void CloseSalvage()
        {
            Time.timeScale = 1f;
            _find = null;
            Go(State.Driving);
        }

        private void DrawSalvage()
        {
            _session?.DrawHud();
            if (_find == null) return;
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            var sim = _session.Sim;
            float t = Mathf.Clamp01(_stateTime / 0.45f);
            float s = Mathf.Lerp(0.6f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            var r = new Rect(W * 0.5f - 460f * s, H * 0.5f - 300f * s, 920f * s, 600f * s);
            bool big = _find.Condition == SalvageCondition.Ready && _find.Spec.Rarity >= 2;
            ComicGui.PaperPanel(r, 8f);
            if (big) ComicGui.Halftone(r, new Color(1f, 0.7f, 0.2f, 0.15f), 18f);
            if (t < 1f) return;
            GUI.Label(new Rect(r.x + 30, r.y + 20, r.width - 60, 50), "SALVAGE CHECK: " + _find.Spec.DisplayName.ToUpperInvariant(), ComicGui.Style(true, 38, ComicGui.Ink, TextAnchor.MiddleCenter));
            ComicGui.Lettering(new Vector2(r.center.x, r.y + 140f), _find.Verdict().ToUpperInvariant(), 70,
                _find.Condition == SalvageCondition.Dead ? ComicGui.Red : (_find.Condition == SalvageCondition.Ready ? new Color(1f, 0.85f, 0.25f) : Color.white), -4f, 5f);
            GUI.Label(new Rect(r.x + 50, r.y + 210, r.width - 100, 90), _find.Spec.Strengths + ". " + _find.Spec.Weaknesses + ".", ComicGui.Style(false, 24, ComicGui.Ink, TextAnchor.UpperCenter, true));
            string why = _find.CanTake(sim.Run);
            var items = new System.Collections.Generic.List<string>();
            if (why == null) items.Add("TAKE IT");
            items.Add("STRIP IT  (+" + _find.ScrapValue + " SCRAP)");
            items.Add("LEAVE IT");
            if (why != null) GUI.Label(new Rect(r.x + 50, r.y + 290, r.width - 100, 40), why, ComicGui.Style(false, 24, ComicGui.Red, TextAnchor.MiddleCenter));
            if (Menu(items.ToArray(), out int c, r.center.x - 300f, r.y + 340f, 600f))
            {
                string pick = items[c];
                if (pick == "TAKE IT") { sim.TakeFind(_find); AudioDirector.Instance?.StartEngine(_find.Spec); }
                else if (pick.StartsWith("STRIP")) sim.StripFind(_find);
                CloseSalvage();
            }
        }

        private void Pause(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            AudioDirector.Instance?.Pause(on);
            if (_post != null) _post.Desaturate = on ? 0.6f : 0f;
            Go(on ? State.Paused : State.Driving);
        }

        private void MenuInput()
        {
            // On the spread, up and down move a row of three; left and right, a panel.
            int m = _input.MenuMove * (_state == State.LevelSelect ? 3 : 1) + (_state == State.LevelSelect ? _input.MenuSide : 0);
            if (m != 0) { _menuIndex = Mathf.Max(0, _menuIndex + m); AudioDirector.Instance?.Sfx(SfxKind.UiMove); }
        }

        // ------------------------------------------------------------ GUI

        private void OnGUI()
        {
            GUI.depth = 0;
            switch (_state)
            {
                case State.Title: DrawTitle(); break;
                case State.LevelSelect: DrawLevelSelect(); break;
                case State.Settings: DrawSettings(); break;
                case State.Intro:
                case State.Outro: _cutscene?.Draw(); break;
                case State.Driving: _session?.DrawHud(); break;
                case State.Paused: _session?.DrawHud(); DrawPause(); break;
                case State.Failed: DrawFailed(); break;
                case State.Panel: _panel?.Draw(); break;
                case State.SafeStop: _safe?.Draw(); break;
                case State.SliceEnd: DrawSliceEnd(); break;
                case State.Salvage: DrawSalvage(); break;
            }
        }

        private bool Menu(string[] items, out int chosen, float x, float y, float w = 520f)
        {
            chosen = -1;
            _menuIndex = Mathf.Clamp(_menuIndex, 0, items.Length - 1);
            for (int i = 0; i < items.Length; i++)
            {
                if (ComicGui.Button(new Rect(x, y + i * 92f, w, 72f), items[i], i == _menuIndex, 38)) chosen = i;
            }
            if (chosen < 0 && _input.AdvancePressed) chosen = _menuIndex;
            if (chosen >= 0) AudioDirector.Instance?.Sfx(SfxKind.UiConfirm);
            return chosen >= 0;
        }

        private void DrawTitle()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            var safe = ComicGui.SafeRect;
            BuildInfo.Draw(new Rect(safe.xMax - 820f, safe.yMax - 40f, 800f, 30f), TextAnchor.MiddleRight);
            // A vintage "Greetings from" postcard over the attract-mode drive.
            var card = new Rect(60f, 60f, Mathf.Min(980f, W * 0.55f), 560f);
            ComicGui.Panel(card, new Color(0.96f, 0.9f, 0.76f), 8f);
            ComicGui.Halftone(card, new Color(0.85f, 0.35f, 0.2f, 0.1f), 18f);
            GUI.Label(new Rect(card.x + 40f, card.y + 30f, card.width, 60f), "Greetings from", ComicGui.Style(false, 44, ComicGui.Ink));
            ComicGui.Lettering(new Vector2(card.center.x, card.y + 190f), "ONE LAST", 130, new Color(0.9f, 0.32f, 0.2f), -4f, 7f);
            ComicGui.Lettering(new Vector2(card.center.x + 30f, card.y + 330f), "DRIVE", 150, new Color(1f, 0.78f, 0.25f), -4f, 7f);
            GUI.Label(new Rect(card.x + 40f, card.yMax - 120f, card.width - 80f, 90f), "Chicago to Santa Monica. 2,400 miles of dead highway. One driver, one stubborn kid, and the cure riding shotgun.", ComicGui.Style(false, 24, ComicGui.Ink, TextAnchor.UpperLeft, true));

            var items = _save.HasRun && _save.Run != null && _save.NextLevel > 0
                ? new[] { "CONTINUE", "NEW RUN", "CHOOSE A ROAD", "SETTINGS", "QUIT" }
                : new[] { "PLAY", "CHOOSE A ROAD", "SETTINGS", "QUIT" };
            if (Menu(items, out int c, 80f, H - items.Length * 92f - 40f))
            {
                string pick = items[c];
                if (pick == "CONTINUE") StartLevel(_save.NextLevel, _save.Run.Clone(), _save.InSlice);
                else if (pick == "PLAY" || pick == "NEW RUN") StartLevel(LevelRegistry.Slice[0], LevelRegistry.StartRun(LevelRegistry.Slice[0]), true);
                else if (pick == "CHOOSE A ROAD") Go(State.LevelSelect);
                else if (pick == "SETTINGS") { _settingsReturn = State.Title; Go(State.Settings); }
                else Application.Quit();
            }
            GUI.Label(new Rect(W - 820f, H - 50f, 800f, 40f), "Nine pages, Chicago to the Santa Monica pier", ComicGui.Style(false, 20, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleRight));
        }

        private Texture2D _spreadColour, _spreadPencil;

        /// <summary>The colour-script frame a page sits in (pages 5 and 6 swap frames).</summary>
        public static int Frame(int page) => page == 5 ? 6 : page == 6 ? 5 : page;

        /// <summary>A frame's own part of the 1536x1024 colour-script sheet, inside its black gutters.</summary>
        public static Rect FrameUv(int frame)
        {
            int col = (frame - 1) % 3, row = (frame - 1) / 3;
            return new Rect((col * 512f + 8f) / 1536f, 1f - ((row + 1) * 341.3f - 6f) / 1024f, 496f / 1536f, 329f / 1024f);
        }

        /// <summary>
        /// The spread (docs/NINE_LEVELS.md: "The menu is the spread. The 3x3 colour script is the level select, the save
        /// file and the trophy case."): each page in its frame's place on the colour script (pages 5 and 6 swap frames),
        /// a pencil sketch until it's driven to its end, then coloured by its best ticks ("Three ticks colour the panel in
        /// full; fewer leave pencil showing through"). Tap a panel, or pick it with the arrows, to drive that page.
        /// </summary>
        private void DrawLevelSelect()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            if (_spreadColour == null)
            {
                _spreadColour = Resources.Load<Texture2D>("Pages/colour_script");
                _spreadPencil = Resources.Load<Texture2D>("Pages/colour_script_pencil");
            }
            ComicGui.Rect(new Rect(0f, 0f, W, H), new Color(0.13f, 0.12f, 0.11f));
            ComicGui.Lettering(new Vector2(W * 0.5f, 62f), "THE ROAD", 64, ComicGui.Caption, -2f, 5f);
            float gw = Mathf.Min(W - 120f, (H - 200f) * 1.5f), gh = gw / 1.5f;
            var grid = new Rect((W - gw) * 0.5f, 112f, gw, gh);
            _menuIndex = Mathf.Clamp(_menuIndex, 0, 8);
            int drawn = 0, ticks = 0, chosen = -1;
            for (int page = 1; page <= 9; page++)
            {
                int frame = Frame(page);
                int col = (frame - 1) % 3, row = (frame - 1) / 3;
                var cell = new Rect(grid.x + col * gw / 3f, grid.y + row * gh / 3f, gw / 3f, gh / 3f);
                var r = new Rect(cell.x + 6f, cell.y + 6f, cell.width - 12f, cell.height - 12f);
                var uv = FrameUv(frame);
                int t = _save.Ticks != null && page < _save.Ticks.Length ? _save.Ticks[page] : 0;
                if (t > 0) { drawn++; ticks += t; }
                bool sel = _menuIndex == frame - 1;
                ComicGui.Panel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), sel ? ComicGui.Caption : new Color(0.93f, 0.89f, 0.8f), sel ? 7f : 4f);
                if (_spreadPencil != null) GUI.DrawTextureWithTexCoords(r, _spreadPencil, uv);
                if (_spreadColour != null && t > 0)
                {
                    var old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, t / 3f);
                    GUI.DrawTextureWithTexCoords(r, _spreadColour, uv);
                    GUI.color = old;
                }
                ComicGui.CaptionBox(new Rect(r.x + 8f, r.yMax - 52f, Mathf.Min(r.width - 16f, 380f), 44f), page + ". " + LevelRegistry.Name(page).ToUpperInvariant(), 24);
                // The ticks in June's margin, red pen.
                for (int k = 0; k < t; k++)
                {
                    var a = new Vector2(r.xMax - 30f - k * 34f, r.y + 30f);
                    ComicGui.Line(a + new Vector2(-10f, -2f), a + new Vector2(-2f, 8f), 5f, ComicGui.Red);
                    ComicGui.Line(a + new Vector2(-2f, 8f), a + new Vector2(14f, -14f), 5f, ComicGui.Red);
                }
                if (ComicGui.Hit(r)) chosen = page;
                if (chosen < 0 && sel && _input.AdvancePressed) chosen = page;
            }
            // The trophy case.
            string tally = drawn == 9 && ticks == 27 ? "The whole road, in colour." : $"{drawn} of 9 pages drawn. {ticks} of 27 ticks.";
            GUI.Label(new Rect(grid.x, grid.yMax + 14f, gw, 40f), tally, ComicGui.Style(false, 26, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft));
            if (ComicGui.Button(new Rect(grid.xMax - 200f, grid.yMax + 12f, 200f, 56f), "BACK", false, 30) || _input.BackPressed) { Go(State.Title); return; }
            if (chosen > 0)
            {
                AudioDirector.Instance?.Sfx(SfxKind.UiConfirm);
                StartLevel(chosen, LevelRegistry.StartRun(chosen), false);
            }
        }

        private void DrawSettings()
        {
            ComicGui.Begin();
            ComicGui.Lettering(new Vector2(320f, 110f), "SETTINGS", 80, ComicGui.Caption, -3f, 5f);
            var s = _save.Settings;
            // AUTO says what it chose, so a phone on the wrong tier shows it here.
            string tier = s.GraphicsTier < 0 ? "AUTO (" + GraphicsTier.Name(GraphicsTier.AutoDetect()).ToUpperInvariant() + ")"
                                             : GraphicsTier.Name(s.GraphicsTier).ToUpperInvariant();
            string[] items =
            {
                "GRAPHICS: " + tier,
                "STEERING: " + (s.TiltSteering ? "TILT" : "BUTTONS"),
                "MUSIC: " + Mathf.RoundToInt(s.Music * 10f),
                "EFFECTS: " + Mathf.RoundToInt(s.Sfx * 10f),
                "BACK",
            };
            if (Menu(items, out int c, 80f, 220f, 620f))
            {
                switch (c)
                {
                    case 0:
                        s.GraphicsTier = s.GraphicsTier >= 2 ? -1 : s.GraphicsTier + 1;
                        GraphicsTier.Apply(s.GraphicsTier >= 0 ? s.GraphicsTier : GraphicsTier.AutoDetect());
                        if (_post != null) _post.Tier = GraphicsTier.Current;
                        break;
                    case 1: s.TiltSteering = !s.TiltSteering; _input.TiltSteering = s.TiltSteering; break;
                    case 2: s.Music = s.Music >= 1f ? 0f : Mathf.Min(1f, s.Music + 0.1f); break;
                    case 3: s.Sfx = s.Sfx >= 1f ? 0f : Mathf.Min(1f, s.Sfx + 0.1f); break;
                    default: WriteSave(); Go(_settingsReturn); return;
                }
                ApplyAudioSettings();
                WriteSave();
            }
            if (_input.BackPressed) { WriteSave(); Go(_settingsReturn); }
        }

        private void DrawPause()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            ComicGui.Rect(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.35f));
            ComicGui.Lettering(new Vector2(W * 0.5f, 200f), "PAUSED", 110, ComicGui.Caption, -3f, 6f);
            BuildInfo.Draw(new Rect(W * 0.5f - 400f, 270f, 800f, 30f), TextAnchor.MiddleCenter);
            string[] items = { "KEEP DRIVING", "RESTART CHECKPOINT", "SETTINGS", "QUIT TO TITLE" };
            if (Menu(items, out int c, W * 0.5f - 260f, 340f))
            {
                if (c == 0) Pause(false);
                else if (c == 1) { Pause(false); _session.RestartFromCheckpoint(); }
                else if (c == 2) { _settingsReturn = State.Paused; Go(State.Settings); }
                else { Pause(false); EnterTitle(); }
            }
        }

        private void DrawFailed()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            ComicGui.Rect(new Rect(0, 0, W, H), new Color(0.1f, 0.05f, 0.05f, Mathf.Clamp01(_stateTime) * 0.45f));
            ComicGui.Lettering(new Vector2(W * 0.5f, 220f), _failReason != null && _failReason.Contains("fuel") ? "BONE DRY" : "WRECKED", 150, ComicGui.Red, -5f, 8f);
            ComicGui.CaptionBox(new Rect(W * 0.5f - 420f, 330f, 840f, 80f), _failReason ?? "", 28);
            if (_stateTime < 0.8f) return;
            string[] items = { "BACK ON THE ROAD  (" + (_session.Sim.CheckpointName) + ")", "QUIT TO TITLE" };
            if (Menu(items, out int c, W * 0.5f - 360f, 470f, 720f))
            {
                if (c == 0) { _session.RestartFromCheckpoint(); AudioDirector.Instance?.StartEngine(_session.Sim.Spec); Go(State.Driving); }
                else EnterTitle();
            }
        }

        private void DrawSliceEnd()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            ComicGui.Rect(new Rect(0, 0, W, H), new Color(0.08f, 0.08f, 0.16f));
            var card = new Rect(W * 0.5f - 640f, 80f, 1280f, H - 160f);
            ComicGui.PaperPanel(card, 8f);
            ComicGui.Lettering(new Vector2(card.center.x, card.y + 90f), "TO BE CONTINUED...", 96, ComicGui.Red, -3f, 6f);
            var r = _run ?? _save.Run ?? new RunState();
            string stats =
                "Zombies hit: " + r.ZombiesHit + "\n" +
                "Rust Saints wrecked: " + r.GangsWrecked + "\n" +
                "Detours taken: " + r.Detours + "\n" +
                "Photos in June's sketchbook: " + r.Photos.Count + "\n" +
                "Car: " + r.Spec.DisplayName + "\n\n" +
                "June: " + June.Mood(r.Bond);
            GUI.Label(new Rect(card.x + 80f, card.y + 180f, card.width - 160f, 400f), stats, ComicGui.Style(false, 34, ComicGui.Ink, TextAnchor.UpperLeft, true));
            GUI.Label(new Rect(card.x + 80f, card.yMax - 150f, card.width - 160f, 100f), "Thanks for driving the One Last Drive vertical slice. The road goes on to Texas, the desert and the sea.", ComicGui.Style(false, 26, ComicGui.Ink, TextAnchor.UpperLeft, true));
            if (_stateTime > 1.5f && ComicGui.Button(new Rect(card.center.x - 200f, card.yMax - 40f, 400f, 70f), "BACK TO THE TITLE", false, 34)) EnterTitle();
        }
    }

    /// <summary>Starts the game in whatever scene is loaded first.</summary>
    public static class GameBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            // Landscape only, either way round, whatever the phone's rotation lock says (owner, 29 Nov 2026: "The game
            // should always open in landscape mode when phone orientation is locked in portrait mode"). The build
            // declares no portrait orientation (ProjectSetup.ApplyLandscape), so the phone opens the game in landscape;
            // this holds it there, and turns it to landscape if a build ever started in portrait.
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = Screen.width < Screen.height ? ScreenOrientation.LandscapeLeft : ScreenOrientation.AutoRotation;
            }
            // Remove a default scene camera if one exists; the game brings its own.
            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (cam.GetComponentInParent<GameFlow>() == null && cam.gameObject.name == "Main Camera") UnityEngine.Object.Destroy(cam.gameObject);
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.GetComponentInParent<GameFlow>() == null) UnityEngine.Object.Destroy(l.gameObject);
            // The look test's camera instead of the game (-lookCapture <folder>; see LookCapture).
            if (LookCapture.Requested) LookCapture.Begin();
            else GameFlow.Ensure();
        }
    }
}
