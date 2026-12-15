using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game.Audio
{
    /// <summary>
    /// All of the game's sound, synthesized at startup with no audio files: the engine (live, per
    /// brand), wind, impacts and gear, the layered battle score, the leisure-drive car radio and the
    /// characters' non-verbal voices. Clips are rendered on a worker thread and handed to Unity a
    /// few per frame, so startup never stalls; <see cref="Ready"/> turns true when everything is in.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        /// <summary>Creates the director (once) under the given parent. The scene needs one AudioListener (on the camera).</summary>
        public static AudioDirector Create(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioDirector");
            if (parent != null) go.transform.SetParent(parent, false);
            else DontDestroyOnLoad(go);
            return go.AddComponent<AudioDirector>();
        }

        public bool Ready => _initialized && Volatile.Read(ref _jobsRemaining) == 0;

        /// <summary>How many clips are still being synthesized (for a loading readout).</summary>
        public int PendingClips => Volatile.Read(ref _jobsRemaining);

        public float MasterVolume
        {
            get => _master;
            set { _master = Mathf.Clamp01(value); AudioListener.volume = _master; }
        }

        public float MusicVolume { get => _musicVol; set => _musicVol = Mathf.Clamp01(value); }
        public float SfxVolume { get => _sfxVol; set => _sfxVol = Mathf.Clamp01(value); }

        /// <summary>Engine speed 0 (idle) .. 1 (redline), for a tachometer needle.</summary>
        public float EngineRpm01 => _engineModel.Rpm01;
        public float EngineRpm => _engineModel.Rpm;
        public int EngineGear => _engineModel.Gear + 1;
        public int RadioStation => _radioStation;
        public string RadioStationName => _radioStation >= 0 && _radioStation < AudioNames.Stations.Length ? AudioNames.Stations[_radioStation] : "";
        public MusicMode CurrentMusic => _decks[_activeDeck].Mode;

        private float _master = 1f, _musicVol = 0.8f, _sfxVol = 1f;

        // ---------------------------------------------------------------- sources
        private const int Sfx2DCount = 6, Sfx3DCount = 14;   // room for the dead's voices
        private AudioSource _engineSource, _showSource, _windSource, _radioSource, _radioFx, _voiceSource, _uiSource;
        private readonly AudioSource[] _sfx2D = new AudioSource[Sfx2DCount];
        private readonly AudioSource[] _sfx3D = new AudioSource[Sfx3DCount];
        private int _next2D, _next3D;
        private EngineSynth _engine, _show;
        private readonly EngineModel _engineModel = new EngineModel(), _showModel = new EngineModel();
        private EngineInput _engineIn, _showIn;
        private float _engineFed = -1f, _showAge = -1f, _showCaught = -1f, _showVolume = 1f;

        // ---------------------------------------------------------------- clips
        private readonly Dictionary<SfxKind, AudioClip> _sfx = new Dictionary<SfxKind, AudioClip>();
        private readonly Dictionary<MusicMode, AudioClip[]> _music = new Dictionary<MusicMode, AudioClip[]>();
        private readonly AudioClip[] _radio = new AudioClip[4];
        private readonly Dictionary<Speaker, AudioClip[]> _voices = new Dictionary<Speaker, AudioClip[]>();
        private AudioClip _wind;
        private readonly Dictionary<SfxKind, float> _lastPlayed = new Dictionary<SfxKind, float>();

        // ---------------------------------------------------------------- synthesis jobs
        private sealed class Job
        {
            public string Name;
            public Func<float[]> Render;
            public int Rate;
            public Action<AudioClip> Done;
            public float[] Data;
            public string Error;
            public MusicMode Music = MusicMode.None;
        }

        private readonly List<Job> _jobs = new List<Job>();
        private readonly ConcurrentQueue<Job> _finished = new ConcurrentQueue<Job>();
        private Thread _worker;
        private volatile bool _quit;
        private int _jobsRemaining;
        private bool _initialized;

        // ---------------------------------------------------------------- music
        private sealed class Deck
        {
            public readonly AudioSource[] Src = new AudioSource[3];
            public MusicMode Mode = MusicMode.None;
            public float Fade, FadeTarget;
            public readonly float[] Gain = new float[3];
        }

        private readonly Deck[] _decks = { new Deck(), new Deck() };
        private int _activeDeck;
        private MusicMode _wantMusic = MusicMode.None;
        private float _intensity;
        private float _duck, _duckTarget, _duckUntil;
        private float _radioMix;

        // ---------------------------------------------------------------- radio, wind, voice
        private int _radioStation = -1, _radioPlaying = -1;
        private float _radioSwitchAt = -1f;
        private float _radioEpoch;
        private float _windTarget, _windPitch = 1f;
        private List<VoiceBlip> _blips;
        private readonly Queue<AudioClip> _said = new Queue<AudioClip>();   // a voiced line's clips still to play
        private float _saidNext;
        private int _blipIdx;
        private float _voiceStart;
        private Speaker _voiceSpeaker;

        // ================================================================ lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildSources();
            QueueJobs();
            StartWorker();
            _radioEpoch = Time.unscaledTime;
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigChanged;
            _initialized = true;
        }

        /// <summary>Headphones plugged in, Bluetooth swapped: the output rate may change, so rebuild the engine.</summary>
        private void OnAudioConfigChanged(bool deviceWasChanged)
        {
            int outRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            _engine = Rebuild(_engine, _engineSource, outRate);
            _show = Rebuild(_show, _showSource, outRate);
            if (_wind != null && _windSource.clip != null) _windSource.Play();
            if (_radioPlaying >= 0) { _radioPlaying = -1; _radioSwitchAt = Time.unscaledTime; }
            var deck = _decks[_activeDeck];
            if (deck.Mode != MusicMode.None) { deck.Mode = MusicMode.None; }
        }

        private static EngineSynth Rebuild(EngineSynth old, AudioSource src, int rate)
        {
            var s = new EngineSynth(rate) { Voice = old.Voice, TargetRpm = old.TargetRpm, Volume = old.Volume };
            src.GetComponent<EngineAudioFilter>().Synth = s;
            src.Play();
            return s;
        }

        private void OnDestroy()
        {
            _quit = true;
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigChanged;
            if (Instance == this) Instance = null;
        }

        private AudioSource NewSource(string name, bool loop, float spatial, bool ignorePause = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = spatial;
            s.dopplerLevel = 0f;
            s.ignoreListenerPause = ignorePause;
            if (spatial > 0f)
            {
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 8f;
                s.maxDistance = 260f;
            }
            return s;
        }

        private void BuildSources()
        {
            int outRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            _engine = EngineSource("Engine", outRate, out _engineSource);
            _show = EngineSource("EngineShow", outRate, out _showSource);

            _windSource = NewSource("Wind", true, 0f);
            _windSource.volume = 0f;
            _radioSource = NewSource("Radio", true, 0f);
            _radioFx = NewSource("RadioFx", false, 0f);
            _voiceSource = NewSource("Voice", false, 0f);
            _voiceSource.priority = 32;
            var lengths = Resources.Load<TextAsset>("Voices/lengths");
            Voicing.Load(lengths != null ? lengths.text : null);   // a line on screen lasts as long as it takes to say
            _uiSource = NewSource("UI", false, 0f, true);
            for (int i = 0; i < Sfx2DCount; i++) _sfx2D[i] = NewSource("Sfx2D_" + i, false, 0f);
            for (int i = 0; i < Sfx3DCount; i++) _sfx3D[i] = NewSource("Sfx3D_" + i, false, 1f);
            for (int d = 0; d < 2; d++)
                for (int l = 0; l < 3; l++)
                {
                    var s = NewSource("Music" + d + "_" + l, true, 0f);
                    s.priority = 16;
                    s.volume = 0f;
                    _decks[d].Src[l] = s;
                }
        }

        // A live engine: a source playing a silent loop for the synth to write over. It plays all the time; the synth is
        // silent and nearly free while its engine is off.
        private EngineSynth EngineSource(string name, int rate, out AudioSource src)
        {
            src = NewSource(name, true, 0f);
            src.priority = 0;
            src.clip = AudioClip.Create(name + "_carrier", 1024, 1, rate, false);
            var synth = new EngineSynth(rate);
            src.gameObject.AddComponent<EngineAudioFilter>().Synth = synth;
            src.Play();
            return synth;
        }

        private void QueueJobs()
        {
            // Order matters: what the title screen and the first seconds of play need comes first.
            foreach (SfxKind k in Enum.GetValues(typeof(SfxKind)))
            {
                var kind = k;
                Add("sfx_" + kind, () => SfxLibrary.Render(kind), SfxLibrary.Rate, c => _sfx[kind] = c);
            }
            Add("music_title", () => MusicLibrary.RenderLayer(MusicMode.Title, 0), MusicLibrary.Rate, c => _music[MusicMode.Title] = new[] { c }, MusicMode.Title);
            foreach (Speaker sp in Enum.GetValues(typeof(Speaker)))
            {
                var who = sp;
                _voices[who] = new AudioClip[VoiceLibrary.GrainsPerSpeaker];
                for (int i = 0; i < VoiceLibrary.GrainsPerSpeaker; i++)
                {
                    int idx = i;
                    Add("voice_" + who + "_" + idx, () => VoiceLibrary.RenderGrain(who, idx), VoiceLibrary.Rate, c => _voices[who][idx] = c);
                }
            }
            Add("wind", MusicLibrary.RenderWind, MusicLibrary.Rate, c => _wind = c);
            AddMusic(MusicMode.Battle);
            for (int i = 0; i < 4; i++)
            {
                int st = i;
                Add("radio_" + st, () => MusicLibrary.RenderRadio(st), MusicLibrary.Rate, c => _radio[st] = c);
            }
            AddMusic(MusicMode.Leisure);
            AddMusic(MusicMode.Boss);
            AddMusic(MusicMode.Cutscene);
            AddMusic(MusicMode.SafeStop);
            AddMusic(MusicMode.Ending);
        }

        private void AddMusic(MusicMode m)
        {
            int layers = MusicLibrary.LayerCount(m);
            var arr = new AudioClip[layers];
            _music[m] = arr;
            for (int l = 0; l < layers; l++)
            {
                int layer = l;
                Add("music_" + m + "_" + layer, () => MusicLibrary.RenderLayer(m, layer), MusicLibrary.Rate, c => arr[layer] = c, m);
            }
        }

        private void Add(string name, Func<float[]> render, int rate, Action<AudioClip> done, MusicMode music = MusicMode.None)
        {
            lock (_jobs) _jobs.Add(new Job { Name = name, Render = render, Rate = rate, Done = done, Music = music });
            Interlocked.Increment(ref _jobsRemaining);
        }

        /// <summary>Moves a cue's layers to the front of the synthesis queue.</summary>
        private void Promote(MusicMode m)
        {
            lock (_jobs)
            {
                int insert = 0;
                for (int i = 0; i < _jobs.Count; i++)
                {
                    if (_jobs[i].Music != m) continue;
                    var j = _jobs[i];
                    _jobs.RemoveAt(i);
                    _jobs.Insert(insert++, j);
                }
            }
        }

        private void StartWorker()
        {
            try
            {
                _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "OneLastDrive audio synth", Priority = System.Threading.ThreadPriority.BelowNormal };
                _worker.Start();
            }
            catch (Exception)
            {
                _worker = null; // no threads on this platform: Update renders one clip per frame instead
            }
        }

        private void WorkerLoop()
        {
            while (!_quit)
            {
                Job job = null;
                lock (_jobs)
                {
                    if (_jobs.Count > 0) { job = _jobs[0]; _jobs.RemoveAt(0); }
                }
                if (job == null) return;
                RunJob(job);
            }
        }

        private void RunJob(Job job)
        {
            try { job.Data = job.Render(); }
            catch (Exception e) { job.Error = e.GetType().Name + ": " + e.Message; }
            _finished.Enqueue(job);
        }

        // ================================================================ per frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float now = Time.unscaledTime;

            if (_worker == null)
            {
                Job job = null;
                lock (_jobs) { if (_jobs.Count > 0) { job = _jobs[0]; _jobs.RemoveAt(0); } }
                if (job != null) RunJob(job);
            }
            for (int i = 0; i < 3 && _finished.TryDequeue(out var done); i++) Deliver(done);

            UpdateDuck(dt, now);
            UpdateMusic(dt);
            UpdateRadio(dt, now);
            UpdateWind(dt);
            UpdateEngines(dt, now);
            UpdateVoice(now);
        }

        private void Deliver(Job job)
        {
            Interlocked.Decrement(ref _jobsRemaining);
            if (job.Data == null || job.Data.Length == 0)
            {
                Debug.LogWarning("[Audio] Could not synthesize " + job.Name + ": " + job.Error);
                return;
            }
            var clip = AudioClip.Create(job.Name, job.Data.Length, 1, job.Rate, false);
            clip.SetData(job.Data, 0);
            job.Data = null;
            job.Done(clip);
        }

        private void UpdateDuck(float dt, float now)
        {
            if (now > _duckUntil) _duckTarget = 0f;
            float rate = _duckTarget > _duck ? 8f : 1.5f;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, rate * dt);
        }

        // ================================================================ engine and wind

        /// <summary>
        /// The player's car, every frame while driving: its engine turns with the car's real speed through its gears.
        /// An engine that is off starts with its own starter.
        /// </summary>
        public void SetEngine(VehicleSpec spec, float forwardSpeed, float throttle, float brake, bool boosting, bool grounded, bool drifting, float damage01)
        {
            var p = EngineProfile.For(AudioNames.VoiceFor(spec));
            if (_engineModel.State == EngineModel.Phase.Off || _engineModel.Profile != p) StartEngine(spec);
            _engineIn = new EngineInput
            {
                Speed = forwardSpeed, TopSpeed = spec.TopSpeed, Throttle = throttle, Brake = brake,
                Boosting = boosting, Grounded = grounded, Drifting = drifting,
            };
            _engine.Damage = Mathf.Clamp01(damage01);
            _engineFed = Time.unscaledTime;
        }

        /// <summary>
        /// Turns the key in the player's car (owner, 3 Dec 2026: each car its own engine and its own start): it cranks,
        /// catches and settles to idle. Nothing happens if this car's engine is already running.
        /// </summary>
        public void StartEngine(VehicleSpec spec)
        {
            var p = EngineProfile.For(AudioNames.VoiceFor(spec));
            if (_engineModel.State != EngineModel.Phase.Off && _engineModel.Profile == p) return;
            _engineModel.Stop();
            _engineModel.SetProfile(p);
            _engineModel.Start();
            _engineIn = new EngineInput { TopSpeed = spec.TopSpeed, Grounded = true };
            _engine.Damage = 0f;
            _engineFed = Time.unscaledTime;
        }

        public void StopEngine() => _engineModel.Stop();

        /// <summary>
        /// A found car heard from under its hood: it cranks, catches, takes one blip of the throttle and is switched off,
        /// on a second engine so the player's own keeps idling.
        /// </summary>
        public void ShowEngine(VehicleSpec spec, float volume = 1f)
        {
            _showModel.Stop();
            _showModel.SetProfile(EngineProfile.For(AudioNames.VoiceFor(spec)));
            _showModel.Start();
            _showIn = new EngineInput { TopSpeed = spec.TopSpeed, Grounded = true };
            _showAge = 0f;
            _showCaught = -1f;
            _showVolume = Mathf.Clamp01(volume);
        }

        private void UpdateEngines(float dt, float now)
        {
            // Nobody driving (a menu, a hood up, time stopped): the car stands and idles.
            if (now - _engineFed > 0.25f) _engineIn = new EngineInput { TopSpeed = _engineIn.TopSpeed, Grounded = true };
            Feed(_engine, _engineModel, _engineIn, dt, _sfxVol * 0.9f);

            if (_showAge >= 0f)
            {
                _showAge += dt;
                var m = _showModel;
                if (m.State == EngineModel.Phase.Running && _showCaught < 0f) _showCaught = _showAge;
                float caught = _showCaught < 0f ? -1f : _showAge - _showCaught;
                _showIn.Throttle = caught > 0.7f && caught < 0.95f ? 0.6f : 0f;     // one blip
                if (caught > 2.2f) { m.Stop(); _showAge = -1f; }
            }
            Feed(_show, _showModel, _showIn, dt, _sfxVol * 0.9f * _showVolume);
        }

        private static void Feed(EngineSynth s, EngineModel m, in EngineInput u, float dt, float volume)
        {
            m.Update(dt, u);
            s.Voice = (int)m.Profile.Voice;
            s.TargetRpm = m.Rpm;
            s.TargetLoad = m.Load;
            s.Cranking = m.State == EngineModel.Phase.Cranking;
            s.Cut = m.Cut;
            s.Jake = m.Jake;
            s.Upshifts = m.Upshifts;
            s.Boost = u.Boosting ? 1f : 0f;
            s.Volume = volume;
            s.Active = m.State != EngineModel.Phase.Off;
        }

        public void SetWind(float speed01, bool roofDown)
        {
            float s = Mathf.Clamp01(speed01);
            _windTarget = Mathf.Pow(s, 1.5f) * (roofDown ? 0.6f : 0.22f);
            _windPitch = 0.75f + 0.5f * s + (roofDown ? -0.05f : 0.1f);
        }

        private void UpdateWind(float dt)
        {
            if (_wind == null) return;
            if (_windSource.clip != _wind) { _windSource.clip = _wind; _windSource.Play(); }
            _windSource.volume = Mathf.MoveTowards(_windSource.volume, _windTarget * _sfxVol, dt * 0.8f);
            _windSource.pitch = Mathf.Lerp(_windSource.pitch, _windPitch, dt * 2f);
        }

        // ================================================================ one-shots

        public void Sfx(SfxKind kind, float volume = 1f, float pitch = 1f)
        {
            if (!_sfx.TryGetValue(kind, out var clip) || clip == null || !Throttle(kind)) return;
            float v = volume * SfxLibrary.DefaultGain(kind) * _sfxVol;
            if (kind == SfxKind.UiMove || kind == SfxKind.UiConfirm || kind == SfxKind.UiBack)
            {
                _uiSource.pitch = pitch;
                _uiSource.PlayOneShot(clip, v);
                return;
            }
            var src = _sfx2D[_next2D];
            _next2D = (_next2D + 1) % Sfx2DCount;
            src.pitch = pitch;
            src.PlayOneShot(clip, v);
        }

        public void SfxAt(SfxKind kind, Vector3 worldPos, float volume = 1f, float pitch = 1f)
        {
            if (!_sfx.TryGetValue(kind, out var clip) || clip == null || !Throttle(kind)) return;
            AudioSource src = null;
            for (int i = 0; i < Sfx3DCount; i++)
            {
                var s = _sfx3D[(_next3D + i) % Sfx3DCount];
                if (!s.isPlaying) { src = s; _next3D = (_next3D + i + 1) % Sfx3DCount; break; }
            }
            if (src == null) { src = _sfx3D[_next3D]; _next3D = (_next3D + 1) % Sfx3DCount; }
            src.transform.position = worldPos;
            src.pitch = pitch * UnityEngine.Random.Range(0.94f, 1.06f);
            src.PlayOneShot(clip, volume * SfxLibrary.DefaultGain(kind) * _sfxVol);
        }

        public void Impact(float strength01, Vector3 worldPos)
        {
            float s = Mathf.Clamp01(strength01);
            var kind = s < 0.3f ? SfxKind.MetalClank : (s < 0.7f ? SfxKind.Crash : SfxKind.BigCrash);
            SfxAt(kind, worldPos, 0.55f + 0.45f * s);
            if (s > 0.6f) Duck(0.3f * s, 0.5f);
        }

        /// <summary>Stops the same sound machine-gunning when twenty zombies go down in one frame.</summary>
        private bool Throttle(SfxKind k)
        {
            float gap;
            switch (k)
            {
                case SfxKind.ZombieHit: gap = 0.035f; break;
                case SfxKind.ZombieSplat: gap = 0.08f; break;
                case SfxKind.Scrape: gap = 0.3f; break;
                case SfxKind.Skid: gap = 0.5f; break;
                case SfxKind.Fence: gap = 0.05f; break;
                case SfxKind.ZombieGroan:
                case SfxKind.ZombieSnarl: gap = 0.25f; break;   // a crowd is a murmur, not a wall
                case SfxKind.PanelBang: gap = 0.09f; break;
                case SfxKind.MetalClank:
                case SfxKind.Crash: gap = 0.06f; break;
                default: gap = 0.02f; break;
            }
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(k, out float last) && now - last < gap) return false;
            _lastPlayed[k] = now;
            return true;
        }

        public void Duck(float amount01, float seconds)
        {
            _duckTarget = Mathf.Max(_duckTarget, Mathf.Clamp01(amount01));
            _duckUntil = Mathf.Max(_duckUntil, Time.unscaledTime + seconds);
        }

        public void Pause(bool paused)
        {
            AudioListener.pause = paused;
            if (paused) StopVoice();
        }

        // ================================================================ music

        public void SetMusic(MusicMode mode, float intensity01)
        {
            _intensity = Mathf.Clamp01(intensity01);
            if (mode == _wantMusic) return;
            _wantMusic = mode;
            if (mode != MusicMode.None && !MusicReady(mode)) Promote(mode);
        }

        private bool MusicReady(MusicMode m)
        {
            if (m == MusicMode.None) return true;
            if (!_music.TryGetValue(m, out var clips) || clips == null || clips.Length == 0) return false;
            foreach (var c in clips) if (c == null) return false;
            return true;
        }

        private void UpdateMusic(float dt)
        {
            var cur = _decks[_activeDeck];
            if (_wantMusic != cur.Mode && MusicReady(_wantMusic))
            {
                cur.FadeTarget = 0f;
                _activeDeck = 1 - _activeDeck;
                var next = _decks[_activeDeck];
                foreach (var s in next.Src) s.Stop();
                next.Mode = _wantMusic;
                next.Fade = 0f;
                next.FadeTarget = 1f;
                if (_wantMusic != MusicMode.None)
                {
                    var clips = _music[_wantMusic];
                    double at = AudioSettings.dspTime + 0.06;
                    for (int l = 0; l < 3; l++)
                    {
                        var s = next.Src[l];
                        if (l < clips.Length)
                        {
                            s.clip = clips[l];
                            s.volume = 0f;
                            s.PlayScheduled(at);
                            next.Gain[l] = LayerTarget(_wantMusic, l, _intensity);
                        }
                        else s.clip = null;
                    }
                }
            }

            // Radio replaces the score on leisure drives.
            float radioOn = _radioStation >= 0 ? 1f : 0f;
            _radioMix = Mathf.MoveTowards(_radioMix, radioOn, dt * 2f);
            float master = _musicVol * 0.75f * (1f - _duck) * (1f - _radioMix);
            for (int d = 0; d < 2; d++)
            {
                var deck = _decks[d];
                deck.Fade = Mathf.MoveTowards(deck.Fade, deck.FadeTarget, dt / 1.5f);
                for (int l = 0; l < 3; l++)
                {
                    var s = deck.Src[l];
                    if (s.clip == null) continue;
                    deck.Gain[l] = Mathf.MoveTowards(deck.Gain[l], LayerTarget(deck.Mode, l, _intensity), dt * 1.2f);
                    s.volume = deck.Fade * deck.Gain[l] * master;
                }
                if (deck.Fade <= 0f && deck.FadeTarget <= 0f && d != _activeDeck)
                    foreach (var s in deck.Src) if (s.isPlaying) s.Stop();
            }
        }

        /// <summary>Battle and Boss: drums always, guitar from mid intensity, synth score at high intensity.</summary>
        private static float LayerTarget(MusicMode m, int layer, float intensity)
        {
            if (m != MusicMode.Battle && m != MusicMode.Boss) return layer == 0 ? 1f : 0f;
            switch (layer)
            {
                case 0: return Mathf.Lerp(0.6f, 1f, Mathf.SmoothStep(0f, 1f, intensity / 0.3f));
                case 1: return Mathf.SmoothStep(0f, 1f, (intensity - 0.2f) / 0.3f);
                default: return Mathf.SmoothStep(0f, 1f, (intensity - 0.55f) / 0.3f);
            }
        }

        // ================================================================ radio

        public void SetRadio(int station)
        {
            if (station >= AudioNames.Stations.Length) station = AudioNames.Stations.Length - 1;
            if (station < -1) station = -1;
            if (station == _radioStation) return;
            _radioStation = station;
            if (_sfx.TryGetValue(SfxKind.RadioStatic, out var stat) && stat != null)
                _radioFx.PlayOneShot(stat, 0.45f * _musicVol);
            _radioSwitchAt = Time.unscaledTime + 0.28f;
        }

        private void UpdateRadio(float dt, float now)
        {
            if (_radioSwitchAt >= 0f && now >= _radioSwitchAt)
            {
                if (_radioStation < 0)
                {
                    _radioSource.Stop();
                    _radioPlaying = -1;
                    _radioSwitchAt = -1f;
                }
                else if (_radio[_radioStation] != null)
                {
                    var clip = _radio[_radioStation];
                    _radioSource.clip = clip;
                    // The station kept broadcasting while you were tuned away.
                    _radioSource.time = Mathf.Repeat(now - _radioEpoch + _radioStation * 3.7f, clip.length - 0.05f);
                    _radioSource.Play();
                    _radioPlaying = _radioStation;
                    _radioSwitchAt = -1f;
                }
            }
            float target = _radioPlaying >= 0 ? _musicVol * 0.8f * (1f - _duck * 0.6f) : 0f;
            _radioSource.volume = Mathf.MoveTowards(_radioSource.volume, target, dt * 3f);
        }

        // ================================================================ voices

        /// <summary>
        /// Says a line of dialogue (owner, 15 Dec 2026: "Complete the whole game, with all sub scenes and voices"): its
        /// recorded clip (Resources/Voices, made by tools/voices), or a line made up at run time from its sentences' clips
        /// (the watch read aloud: "11:42." then "Right on it."), or, with neither, the speaker's syllable blips. A new line
        /// cuts off the last one.
        /// </summary>
        public void Voice(Speaker who, string text)
        {
            StopVoice();
            if (!Voicing.Speakable(text)) return;
            var clips = Clips(who, text);
            DiagOnVoice?.Invoke(who, text, Voicing.Key(who, text), clips != null);   // DIAG
            if (clips != null)
            {
                foreach (var c in clips) _said.Enqueue(c);
                _saidNext = Time.unscaledTime;
                Duck(0.45f, Voicing.Length(who, text) + 0.3f);
                return;
            }
            if (!_voices.TryGetValue(who, out var grains) || grains == null) return;
            _blips = VoiceScript.Build(who, text, Hash(text));
            _blipIdx = 0;
            _voiceStart = Time.unscaledTime;
            _voiceSpeaker = who;
            float len = _blips.Count > 0 ? _blips[_blips.Count - 1].Time + 0.3f : 0.5f;
            Duck(0.25f, len);
        }

        public static System.Action<Speaker, string, string, bool> DiagOnVoice;   // DIAG (diag-grass-capture only)

        public void StopVoice()
        {
            _blips = null;
            _said.Clear();
            if (_voiceSource != null) _voiceSource.Stop();
        }

        private static List<AudioClip> Clips(Speaker who, string text)
        {
            var whole = Resources.Load<AudioClip>("Voices/" + Voicing.Key(who, text));
            if (whole != null) return new List<AudioClip> { whole };
            var parts = Voicing.Sentences(text);
            if (parts.Count < 2) return null;
            var list = new List<AudioClip>();
            foreach (var s in parts)
            {
                var c = Resources.Load<AudioClip>("Voices/" + Voicing.Key(who, s));
                if (c == null) return null;
                list.Add(c);
            }
            return list;
        }

        private void UpdateVoice(float now)
        {
            if (_said.Count > 0 && now >= _saidNext)
            {
                var clip = _said.Dequeue();
                _voiceSource.pitch = 1f;
                _voiceSource.PlayOneShot(clip, _sfxVol);
                _saidNext = now + clip.length + Voicing.Gap;
            }
            if (_blips == null) return;
            if (!_voices.TryGetValue(_voiceSpeaker, out var grains)) { _blips = null; return; }
            float t = now - _voiceStart;
            while (_blipIdx < _blips.Count && _blips[_blipIdx].Time <= t)
            {
                var b = _blips[_blipIdx++];
                var clip = grains[b.Grain % grains.Length];
                if (clip == null) continue;
                _voiceSource.pitch = b.Pitch;
                _voiceSource.PlayOneShot(clip, b.Volume * _sfxVol * 0.8f);
            }
            if (_blipIdx >= _blips.Count) _blips = null;
        }

        private static int Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        // ================================================================ simulation events

        /// <summary>
        /// Optional one-stop wiring: plays the right sound for a simulation event. Handles Line events
        /// (character voices) too, so don't also call <see cref="Voice"/> for the same line.
        /// </summary>
        public void OnSimEvent(SimEvent e, Vector3 worldPos)
        {
            switch (e.Type)
            {
                case SimEventType.ZombieKilled:
                    if (e.Index == (int)ZombieType.Brute) { Impact(0.85f, worldPos); break; }
                    SfxAt(SfxKind.ZombieHit, worldPos, Mathf.Clamp(0.5f + e.Value / 50f, 0.5f, 1f));
                    if (e.Value > 28f) SfxAt(SfxKind.ZombieSplat, worldPos, 0.5f);
                    break;
                case SimEventType.ZombieHit: SfxAt(SfxKind.ZombieHit, worldPos, 0.4f); break;
                case SimEventType.ZombieLatched: Sfx(SfxKind.Landing, 0.45f, 1.3f); break;
                case SimEventType.ZombieShaken: Sfx(SfxKind.ZombieHit, 0.7f, 1.1f); break;
                case SimEventType.BloaterExploded: SfxAt(SfxKind.BloaterPop, worldPos, 1f); Duck(0.3f, 0.6f); break;
                case SimEventType.BruteStopped: Impact(0.9f, worldPos); Sfx(SfxKind.Landing, 0.8f, 0.8f); break;
                case SimEventType.BruteSmashed: Impact(0.8f, worldPos); SfxAt(SfxKind.ZombieHit, worldPos, 1f); break;
                case SimEventType.BruteSlam: Impact(0.55f, worldPos); Sfx(SfxKind.MetalClank, 0.9f, 0.7f); break;
                case SimEventType.ZombieBlow: SfxAt(SfxKind.PanelBang, worldPos, 0.8f); break;
                case SimEventType.CarImpact: Impact(e.Value / 25f, worldPos); break;
                case SimEventType.WallScrape: Sfx(SfxKind.Scrape, Mathf.Clamp01(e.Value / 20f)); break;
                case SimEventType.Landed: if (e.Value > 3.5f) Sfx(SfxKind.Landing, Mathf.Clamp01(e.Value / 10f)); break;
                case SimEventType.GangWrecked: Impact(1f, worldPos); SfxAt(SfxKind.Explosion, worldPos, 0.6f); break;
                case SimEventType.Pit: Sfx(SfxKind.Scrape, 0.8f, 1.1f); Impact(0.5f, worldPos); break;
                case SimEventType.Harpooned: Sfx(SfxKind.Harpoon); break;
                case SimEventType.BossEntrance: Sfx(SfxKind.Horn, 1f, 0.55f); Duck(0.4f, 1.5f); break;
                case SimEventType.BossTelegraph: SfxAt(SfxKind.MetalClank, worldPos, 0.7f); break;
                case SimEventType.BossHooked: Sfx(SfxKind.Hook); Duck(0.3f, 0.8f); break;
                case SimEventType.BossWeakPointHit: Impact(0.75f, worldPos); break;
                case SimEventType.BossWeakPointDestroyed: SfxAt(SfxKind.Explosion, worldPos, 0.8f); break;
                case SimEventType.BossDefeated: SfxAt(SfxKind.Explosion, worldPos, 1f); Sfx(SfxKind.BigCrash, 0.7f, 0.8f); Duck(0.6f, 1.5f); break;
                case SimEventType.BarrelDropped: SfxAt(SfxKind.Barrel, worldPos, 0.6f); break;
                case SimEventType.ObstacleBroken:
                    if (e.Text == "KRAK") SfxAt(SfxKind.Fence, worldPos, 0.8f);
                    else if (e.Text == "KRANG") SfxAt(SfxKind.Crash, worldPos, 0.8f);
                    else { SfxAt(SfxKind.BigCrash, worldPos, 1f); Duck(0.35f, 0.6f); }
                    break;
                case SimEventType.PickupCollected:
                    switch ((PickupKind)e.Index)
                    {
                        case PickupKind.Fuel:
                        case PickupKind.FuelCache: Sfx(SfxKind.Fuel); break;
                        case PickupKind.Scrap: Sfx(SfxKind.Scrap); break;
                        default: Sfx(SfxKind.Part); break;
                    }
                    Sfx(SfxKind.Pickup, 0.6f);
                    break;
                case SimEventType.GearUsed:
                    if (e.Text == "select") { Sfx(SfxKind.UiMove); break; }
                    switch ((GearKind)e.Index)
                    {
                        case GearKind.OilSlick: Sfx(SfxKind.OilSlick); break;
                        case GearKind.Caltrops: Sfx(SfxKind.Caltrops); break;
                        case GearKind.SmokeScreen: Sfx(SfxKind.Smoke); break;
                        case GearKind.Harpoon: Sfx(SfxKind.Harpoon); break;
                    }
                    break;
                case SimEventType.GearEmpty: Sfx(SfxKind.UiBack, 0.8f); break;
                case SimEventType.BoostStart: Sfx(SfxKind.BoostStart); break;
                case SimEventType.RushFull: Sfx(SfxKind.Pickup, 0.7f, 1.35f); break;
                case SimEventType.PartDamaged: if (e.Index == (int)CarPart.Lights) Sfx(SfxKind.GlassCrack, 0.8f); break;
                case SimEventType.PartCritical: Sfx(SfxKind.MetalClank, 0.7f, 0.7f); break;
                case SimEventType.FuelLow: Sfx(SfxKind.UiBack, 0.6f, 0.75f); break;
                case SimEventType.QuickFix: Sfx(SfxKind.Part); break;
                case SimEventType.Flare: Sfx(SfxKind.Smoke, 0.6f, 1.6f); break;
                case SimEventType.Checkpoint: Sfx(SfxKind.Checkpoint, 0.8f); break;
                case SimEventType.PhotoTaken: Sfx(SfxKind.CameraShutter); break;
                case SimEventType.RadioChanged: SetRadio(e.Index); break;
                case SimEventType.OverlookAvailable:
                case SimEventType.SalvageAvailable:
                case SimEventType.Choices: Sfx(SfxKind.UiMove); break;
                case SimEventType.ChoiceMade: Sfx(SfxKind.UiConfirm); break;
                case SimEventType.BondUp: Sfx(SfxKind.BondUp); break;
                case SimEventType.LevelComplete: Sfx(SfxKind.Checkpoint, 1f, 0.8f); break;
                case SimEventType.LevelFailed: Sfx(SfxKind.Fail); Duck(0.7f, 2f); break;
                case SimEventType.Line: Voice((Speaker)e.Index, e.Text); break;
            }
        }
    }
}
