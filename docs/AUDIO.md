# Audio

One Last Drive ships with **no audio files**. Every sound is synthesized in C# when the game
starts: the engines run live, everything else is rendered once into `AudioClip`s. The code is in
`Assets/OneLastDrive/Scripts/Game/Audio/` (namespace `OneLastDrive.Game.Audio`).

## How it works

| File | What it does | Unity? |
| --- | --- | --- |
| `AudioTypes.cs` | `SfxKind`, `MusicMode`, `EngineVoice`, station names, `VoiceFor(VehicleSpec)` (each car its own engine) | no |
| `Dsp.cs` | Oscillators (PolyBLEP saw and pulse), envelopes, biquads, one-pole, Schroeder reverb, echo, Karplus-Strong pluck | no |
| `Instruments.cs` | Note renderers: kick, snare, hats, crash, toms, brush, shaker, saw power chords, pad, bass, FM electric piano, brass, pulse lead, glockenspiel, pedal steel, twang guitar, acoustic strum | no |
| `SfxLibrary.cs` | Renders all 35 one-shots (the engines' starters are live, in `EngineSynth`) | no |
| `MusicLibrary.cs` | Composes the score cues, the four radio stations and the wind loop | no |
| `VoiceLibrary.cs` | Formant-synthesized syllables per speaker, and `VoiceScript`, which turns a line of text into a rhythm of blips | no |
| `EngineSynth.cs` | `EngineProfile` (one real engine per car), `EngineModel` (starter, gearbox and revs, on the main thread), `EngineSynth` (sample generator, on the audio thread) | no |
| `EngineAudioFilter.cs` | `OnAudioFilterRead` bridge that pours `EngineSynth` into the mixer | yes |
| `AudioDirector.cs` | The `MonoBehaviour`: sources, background synthesis, music decks, radio, voices, ducking | yes |

Everything marked "no" is plain C# with no `UnityEngine` dependency. That means it can run on a worker
thread, and it can be rendered to WAV offline for listening and testing.

**Startup.** `AudioDirector.Create(parent)` builds its `AudioSource`s and queues about 110 synthesis
jobs. A background thread renders them in priority order: sound effects first, then the title cue,
the voices, wind, Battle, the radio, Leisure, Boss, Cutscene, SafeStop and Ending. The main thread
turns up to three finished buffers per frame into clips (`AudioClip.Create` + `SetData`). If a
platform can't start threads, `Update` renders one job per frame instead. `Ready` turns true when
every clip has arrived (about 2.5 s of CPU on a desktop). Anything asked for before its clip exists
stays silent. `SetMusic` moves a requested cue to the front of the queue.

**Engine.** Each car has its own real engine and gearbox (owner, 3 Dec 2026: "make sure each car engine and vroom
sound are 100% match in real time relevant cars"). The table under [Cues and voices](#cues-and-voices) lists them.

`EngineModel` runs every frame on the main thread, fed by `SetEngine` with the car's real speed, throttle and brake:

- **Revs come from road speed through the real gear ratios.** At the car's top speed in top gear the engine turns at
  `TopRpm` (82% of the redline unless set), and every other gear scales by its ratio. Boost pushes past that, up to the
  redline.
- **Gear changes** happen at the revs a driver would choose: early when the throttle is light, near the redline flat
  out, and down a gear as the car slows (sooner under braking). Near top speed, flat out and no longer pulling, it
  takes the next gear anyway.
- **Each gearbox behaves like the real one:**
  - *Manual:* the clutch slips in first until the wheels catch up; the throttle lifts for each upshift; a downshift
    gets a blip.
  - *Sequential* (the Stratos): the ignition cuts, the revs snap down and the exhaust cracks.
  - *Automatic:* a torque converter lets the engine run ahead of the wheels, and the revs slur between gears.
  - *Fluid* (the Coronet's Dynaflow): no shifts at all, just slip.
  - *Direct* (the Volta): the motor turns with the wheels.
- **The top:** a petrol engine bounces off its rev limiter; a diesel's governor holds it.
- **Off the ground or drifting**, the engine runs free of the road.
- **The start:** the starter cranks for the engine's own time (a 6-volt starter is slow, a gear-reduction one whines
  high). The engine catches, flares and settles to idle. `StartEngine(spec)` turns the key when a drive begins or a
  car is taken; `SetEngine` starts an engine that is off. `ShowEngine(spec)` plays a found car's start on a second
  engine: crank, catch, one blip, off.

`EngineSynth` reads the model's revs and load through `volatile` fields on the audio thread and builds the sound sample
by sample:

- **The crank turns through the engine's real firing angles.** The cross-plane V8s use their real firing orders
  (Ford 1-5-4-2-6-3-7-8, GM 1-8-4-3-6-5-7-2, the Boss 1-3-7-2-6-5-4-8), so each bank's pipe gets the uneven pulses that
  make the burble. The V-twin fires at 0° and 315°; the V12, the straight-eight and the inline engines fire evenly.
- **Each firing is a pressure pulse** a fixed crank angle wide, so it sharpens as the revs rise. It runs down its
  bank's **pipe**, a comb filter tuned to the pipe's length. With true duals, each bank leans to its own side.
- **Intake roar** follows the intake strokes. Diesels add **knock**; solid-lifter V8s add **valve tick**; carburetted
  cams add **lope** at idle.
- The mix is **saturated**, then **muffled** by a low-pass that opens with load and revs.
- **Extras by engine:** turbo spool, whistle and sigh; the Roots blower's whine; the compression brake's bark; the
  starter motor; the EV's motor and gear whine.
- **Overrun pops** come for a moment after the throttle shuts, or after a downshift blip.
- **Damage** brings misfires and a rattle.
- The output has a soft limiter, so a loud pop rounds off instead of clipping.

One engine costs under 1% of one CPU core in real time (a .NET Debug build on a desktop).

**Music.** Battle and Boss are three synchronized loops (drums, distorted guitar and synth score)
started with `PlayScheduled` at the same DSP time. The director crossfades layers by intensity:

| Layer | Gain |
| --- | --- |
| Drums | 0.6 → 1, rising with intensity from 0 to 0.3 |
| Guitar | Fades in between intensity 0.2 and 0.5 |
| Synth score | Fades in between intensity 0.55 and 0.85 |

Changing cue crossfades two decks over 1.5 s. Notes that run past the end of a loop wrap to its
start, and every stateful effect (filters, reverb, echo) runs over the loop twice, so tails cross
the loop point seamlessly.

**Radio.** On leisure drives the radio replaces the score: while a station plays, the music decks
fade to silence. `SetRadio` plays a burst of static and retunes 0.28 s later. Each station keeps
"broadcasting" while you're tuned away: it resumes at the right point in its loop.

**Voices.** Every line is spoken in a recorded voice ([Voiced lines](#voiced-lines)). `Voice(who, text)` plays the
line's clip, or a line made up at run time from its sentences' clips. A line with neither falls back to the speaker's
syllable blips: each speaker has 8 pre-rendered syllables, and a blip is scheduled per syllable, with pauses at
punctuation, a rise on questions, and louder and higher when shouting. A new line cuts the previous one off
(`StopVoice`). A voiced line ducks the music by 45 percent, the blips by 25.

## Cues and voices

| Music mode | Key, tempo | What you hear |
| --- | --- | --- |
| Title | E minor, 84 BPM, 8 bars | A lonely twangy guitar (tremolo, slap echo, spring reverb) over a low pad, with a breath of wind |
| Battle | E minor, 140 BPM, 8 bars | Syncopated kick and hats with a tom fill. Palm-muted saw power chords through a cab. A pad, a counter-melody, then arpeggios |
| Boss | D minor, 152 BPM, 8 bars | Double-kick drums and heavier chugs. Brass stabs and the war-rig's climbing neighbour-note motif |
| Leisure | A major, 72 BPM | A warm night pad with sparse glockenspiel "stars" |
| SafeStop | G major, 92 BPM | A jukebox: electric piano, walking bass, brushes and shaker |
| Cutscene | A minor / C, 76 BPM | A music box over a pad (comic pages) |
| Ending | D major, 80 BPM | Sunrise: a rising twang melody over a pad |

| Station | What plays |
| --- | --- |
| 0, KRTE 66 Country | Boom-chick bass, acoustic strums, a train beat on brushes, pedal-steel slides |
| 1, WSOL Midnight Soul | Electric-piano minor-seventh chords, a syncopated bass, a backbeat, horn stabs |
| 2, KSRF Surf Rock | Driving drums with floor tom, tremolo-picked twang through a drippy spring |
| 3, Late Night with Dusty | A station jingle, then a host murmuring (formant speech) over a faint lounge bed |

Every station is run through a car-speaker chain: band-pass, presence peak, saturation and hiss.

The syllable blips, the fallback for a line with no clip:

| Speaker | Blips |
| --- | --- |
| Cal | About 98 Hz, slow syllables, dry |
| June | About 255 Hz, child formants, quick |
| Kessler | About 178 Hz, radio band-pass with crackle |
| Saint | About 86 Hz, jittery, driven through a CB band |
| Bishop | About 98 Hz, unhurried, radio band |
| Park | About 140 Hz, radio band |
| Radio | About 120 Hz, radio band |
| Narrator | About 132 Hz, soft and low-passed |

| Car | Engine (`EngineVoice`) | Idle to redline (rpm) | Gearbox |
| --- | --- | --- | --- |
| Hoshi Kite | 1.6 SOHC inline-four (`Kite`) | 750 to 6800 | 5-speed manual |
| Vance Stallion GT | 390 FE big-block V8, true duals (`Stallion`) | 700 to 5800 | 4-speed manual |
| Meridian Kestrel | 302 small-block V8, solid lifters (`Kestrel`) | 950 to 7000 | Close-ratio 4-speed |
| Vance Thoroughbred | Boss 302 V8, 6150 limiter (`Thoroughbred`) | 900 to 6150 | Close-ratio 4-speed |
| Stratos R9 | 6.5 V12 (`Stratos`) | 1000 to 8500 | 7-speed single-clutch sequential |
| Halvorsen Titan 18 | 15 litre turbodiesel six, compression brake (`Titan`) | 600 to 2100, governed | Top 7 of a 10-speed |
| Ridgeback Outlaw 4x4 | 350 small-block V8 (`Ridgeback`) | 700 to 5000 | 3-speed automatic |
| Bulwark M7 | 6.7 turbodiesel V8 (`Bulwark`) | 650 to 3600, governed | 6-speed automatic |
| Coronet Skyliner | 248 straight-eight, 6-volt starter (`Coronet`) | 450 to 3800 | Dynaflow (no shifts) |
| Pioneer Wanderer RV | 440 big-block V8 (`Wanderer`) | 650 to 4400 | 3-speed automatic |
| Volta Arc | Electric motor (`Volta`) | to 12000 | Single reduction |
| Gang bikes | 45° V-twin (`Chopper`) | 950 to 5500 | 5-speed |
| Rust Saints raider | 350 V8 through a side pipe (`Raider`) | 750 to 5200 | 3-speed automatic |
| Dust Kings buggy | Air-cooled 1.6 flat-four (`Buggy`) | 850 to 4800 | 4-speed |
| Rust Saints war-rig | Two-stroke diesel six with a Roots blower (`WarRig`) | 500 to 2100, governed | 5-speed |
| Dust Kings grader | Diesel six (`Grader`) | 650 to 2200, governed | 6-speed powershift |
| Dominion Prelate | 460 big-block V8 (`Prelate`) | 600 to 4800 | 3-speed automatic |

The levels are set by A-weighted loudness flat out (roughly as the ear hears it), against the Stallion. The V12 is
2 dB louder, the Kestrel and the Boss 1 dB louder. The trucks are 1 to 2 dB quieter, the Kite 3 dB, the Coronet, RV
and hearse 4 to 5 dB, and the electric 9 dB.

## Tweaking

- **Mix balance:** change `SfxLibrary.DefaultGain`, the `0.75f` music master in
  `AudioDirector.UpdateMusic`, the `0.8f` radio level in `UpdateRadio`, or each engine profile's
  `Gain`.
- **A new sound effect:**
  1. Add a `SfxKind`.
  2. Add a `case` in `SfxLibrary.Render` built from the helpers there (`Thud`, `Noise`,
     `SweptNoise`, `Metal`, `Ping`, `Chirp`, `Tone`, `Tick`, `Creak`).
  3. It is queued automatically.
- **A new engine:** add an `EngineVoice`, an `EngineProfile` in `EngineProfile.Build`, and a case in
  `AudioNames.VoiceFor`. The knobs are:
  - `Fire` and `Bank` (the firing angles and which pipe each cylinder uses; `V8()` and `Even()` fill them).
  - `IdleRpm`, `RedlineRpm`, `Governor`, `RevUp`, `RevDown`.
  - `CrankRpm`, `CrankTime`, `CatchRpm`, `StarterHz` for the start.
  - `Box`, `Ratios`, `TopRpm`, `ShiftTime`, `ShiftLow`, `ShiftHigh`, `Launch` for the gearbox.
  - `Pulse`, `PipeHz`, `PipeFb`, `Detune`, `Spread` for the exhaust.
  - `MuffleHz`, `OpenHz`, `Body`, `Ring`, `Drive` for colour.
  - `Intake`, `Lope`, `Tick`, `Clatter`, `Turbo`, `Jake`, `Crackle`, `Blower` for the extras.
  - `Gain` for the level.

  The tests below check every profile, so run them after a change.
- **Music:** each cue is one method in `MusicLibrary`. Notes are `(beat, midi, length)` lists, and
  rhythms are 16-step strings (`x` hit, `O` open chord, `.` rest). All melodies are original. Keep
  every layer of a cue the same tempo and bar count, or they drift apart.

## The dead

The zombies are heard (owner, 29 Nov 2026: "They are just moving silently"). `EntityViews` gives each one near the
car (within 34 m) a voice:
- a low groan (`ZombieGroan`) now and then;
- a snarl (`ZombieSnarl`) from a runner on its way in, and from any of them at the car or on it.

Both are synthesized by `SfxLibrary.Throat`: a buzz with a growl an octave down, unsteady pitch and breath, through vowel
formants. Brutes and bloaters play lower, runners higher. One new voice starts every 0.3 s at most, so a crowd is a
murmur. Every blow on the car is a dull `PanelBang`; a brute's is deeper and comes with a snarl.

## Voiced lines

The owner asked on 15 Dec 2026: "Complete the whole game, with all sub scenes and voices". Every spoken line has a
recorded clip: the conversations in the car, the barks, June calling the thunder and reading the watch, the panel's
line, Cal's answers to the choices, and every caption and balloon on the comic pages ([STORY.md](STORY.md)).

**Where the clips come from.** They are made by `tools/voices` ([README](../tools/voices/README.md)) with Kokoro-82M
(Apache-2.0), run in the cloud from its stock voices. No online service is used and no real person's voice is copied
(CLAUDE.md: "never clone a real voice"). Kokoro has no child's voice, so June's is a young woman's voice made younger:
its pitch is raised by a third and its formants by 15 percent, resynthesised with the WORLD vocoder.

| Speaker | Kokoro voice | Heard |
| --- | --- | --- |
| Cal, 41 | `am_michael`, a little slow | In the car |
| June, 10 | `af_bella`, pitch ×1.33 and formants ×1.15 (about 280 Hz) | In the car |
| The narrator | `af_heart` | The comic pages' captions and the narrator's lines in the car |
| Dr. Kessler | `af_sarah`, a little quick | Over the radio, except in person on the first comic page |
| Bishop | `am_onyx`, slow | Over the radio |
| Dr. Park | `bm_george` | Over the radio, at the pier |
| The Saints | `am_fenrir` | Over a CB (they have no lines yet) |

The radio is a speaker's band (320 to 3,300 Hz) driven a little hard under a hiss, with a squelch either side. The CB
is narrower (500 to 2,700 Hz) and dirtier. A line ending in "--" is cut off mid-word, as Kessler's last call is.

**What there is.** 501 clips, 15 minutes of speech, 8.5 MB: June 316, Cal 102, the narrator 68, Kessler 9, Bishop 5
and Dr. Park 1. June has most because she reads the watch at every minute a page can end on. Each clip was heard back
by Whisper and its words compared with the line's: a mean word error of 0.5 percent, and none over 25 percent
(`tools/voices/check.tsv`, 15 Dec 2026). None has been heard in Unity yet.

**How a clip is found.** A clip is named by its speaker and a hash of its words (`Core/Voicing.cs`, `Voicing.Key`:
FNV-1a over "Speaker|words"), so no line needs an id, and changing a line's words simply needs a new clip. The clips
are in `Resources/Voices/<key>.ogg`, mono Vorbis at 24 kHz, kept compressed in memory (`ProjectSetup`'s import rule).
`lengths.txt` lists each clip's length, and `AudioDirector` loads it at start, so a line stays on screen as long as it
takes to say (`DialogueLine.AutoDuration`), and a comic panel holds until its last word.

**Lines made at run time.** June reads the watch as two sentences, the time and how they stand ("11:42. Right on
it."). Each sentence has a clip, and the line plays them one after another (`Voicing.Sentences`). June calls the
thunder from a fixed set of counts (`LevelSim.Counts`).

**Choices.** The answer you pick for Cal is said in his voice before the talk goes on (`DialogueRunner.Choose`). An
action in capitals ("BRAKE: look at June", "FLOOR IT") isn't said, and neither is "(Say nothing.)" (`Voicing.Said`).

## Wiring notes

- The scene needs exactly **one `AudioListener`**, on the gameplay camera. Positional sounds
  (`SfxAt`, `Impact`) are 3D with logarithmic roll-off (min 8 m, max 260 m). Everything else is 2D.
- Call `SetEngine`, `SetWind` and `SetMusic` every frame while driving. They're cheap: `SetMusic`
  only acts when the mode changes, and intensity is smoothed. If `SetEngine` stops coming (a menu,
  the hood up), the engine idles. Call `StopEngine` to switch it off (a failed run, the panel
  freeze, the end of a drive).
- `EngineRpm`, `EngineRpm01` and `EngineGear` are there for a tachometer.
- `Pause(true)` pauses through `AudioListener.pause`. UI sounds (`UiMove`, `UiConfirm`, `UiBack`)
  still play while paused.
- `OnSimEvent(SimEvent, Vector3 worldPos)` gives a complete default mapping from simulation events
  to sounds, including `Line` → `Voice`. Use either it or your own mapping for a given event, not
  both, or you'll get doubled sounds.
- **Memory:** about 253 s of mono clips (SFX and voices at 32 kHz, music and radio at 22.05 kHz).
  That is about 5.7 M samples, under about 23 MB even if Unity keeps them as 32-bit floats.

## Testing offline

The DSP files have no Unity dependency. `sim/OneLastDrive.Sim.Tests` compiles them (`Scripts/Game/Audio/*.cs` except
`AudioDirector.cs` and `EngineAudioFilter.cs`) and `EngineTests.cs` checks the engines. Each player car is driven down
a straight in the real car physics: started, idled, floored for 28 s, lifted, braked to a stop. The tests check:

- every car has its own engine, and no gearbox can hunt between two gears;
- the synth fires exactly as often as the crank says (revs ÷ 120 × cylinders);
- the engine uses every gear, reaches top gear, never passes the redline, turns with its wheels when in gear (within
  3%), and stops in first at idle;
- the Coronet never shifts, and the Volta's motor turns in step with the wheels;
- each run (17 vehicles) has no NaN, never reaches full scale, has a starter you can hear, and has no firings while
  cranking.

Set `ENGINE_WAV` to a folder to write each run as a WAV for listening:

```
cd sim/OneLastDrive.Sim.Tests && ENGINE_WAV=/tmp/engines dotnet test --filter EngineTests
```

Spectrograms of those runs (3 Dec 2026) show the harmonics following the revs through every shift, the starter's
compression chug and the catch flare, a short burst of pops on the lift, and the turbo whistle falling as the Titan
lifts. `sim/UnityCompileCheck` compile-checks the Unity side (`sim/fetch_unity_refs.sh`, then `dotnet build
sim/UnityCompileCheck/Game`).
