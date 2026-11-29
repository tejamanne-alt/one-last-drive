# Audio

One Last Drive ships with **no audio files**. Every sound is synthesized in C# when the game
starts: the engines run live, everything else is rendered once into `AudioClip`s. The code is in
`Assets/OneLastDrive/Scripts/Game/Audio/` (namespace `OneLastDrive.Game.Audio`).

## How it works

| File | What it does | Unity? |
| --- | --- | --- |
| `AudioTypes.cs` | `SfxKind`, `MusicMode`, `EngineVoice`, station names, `VoiceFor(VehicleClass)` | no |
| `Dsp.cs` | Oscillators (PolyBLEP saw and pulse), envelopes, biquads, one-pole, Schroeder reverb, echo, Karplus-Strong pluck | no |
| `Instruments.cs` | Note renderers: kick, snare, hats, crash, toms, brush, shaker, saw power chords, pad, bass, FM electric piano, brass, pulse lead, glockenspiel, pedal steel, twang guitar, acoustic strum | no |
| `SfxLibrary.cs` | Renders all 36 one-shots | no |
| `MusicLibrary.cs` | Composes the score cues, the four radio stations and the wind loop | no |
| `VoiceLibrary.cs` | Formant-synthesized syllables per speaker, and `VoiceScript`, which turns a line of text into a rhythm of blips | no |
| `EngineSynth.cs` | `EngineProfile` (one per voice), `EngineModel` (gearbox, on the main thread), `EngineSynth` (sample generator, on the audio thread) | no |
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

**Engine.** `EngineModel` runs every frame from `SetEngine`. It picks a gear from speed, works out
RPM inside that gear, lifts the throttle during each upshift, free-revs in the air and adds a little
RPM under boost. `EngineSynth` reads those targets through `volatile` fields on the audio thread and
synthesizes the sound sample by sample:

- **Firing pulses** follow each engine's rhythm: `FireAmp` and `FireTiming` give the cross-plane V8
  its lope and the V-twin its "potato-potato".
- The pulses ring **two exhaust resonances** plus a low-passed **body**, which carries the firing
  pitch.
- **Intake noise** is added, and the diesels get **knock clatter**.
- The mix is **saturated**, then **muffled** by a low-pass that opens with load.
- **Whine** (turbo or gear) is added on top.
- **Boost** adds hiss and a whistle.
- **Damage** brings misfires and a rattle.
- **Lifting off at high RPM** gives overrun crackle.

A 1024-frame stereo buffer costs about 0.05 ms on a desktop, or 0.09 ms for the electric whine.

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

**Voices.** Each speaker has 8 pre-rendered syllables. `Voice(who, text)` schedules a blip per
syllable: words, pauses at punctuation, a rise on questions, louder and higher when shouting. A new
line cuts the previous one off. Lines duck the music a little.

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

| Speaker | Voice |
| --- | --- |
| Cal | About 98 Hz, slow syllables, dry |
| June | About 255 Hz, child formants, quick |
| Kessler | About 178 Hz, radio band-pass with crackle |
| Saint | About 86 Hz, jittery, driven through a CB band |
| Radio | About 120 Hz, radio band |
| Narrator | About 132 Hz, soft and low-passed |

| Engine voice | Character |
| --- | --- |
| Compact | Buzzy, high-revving four-cylinder through a tired aftermarket muffler, 850 to 7600 RPM, 5 gears (the Hoshi Kite) |
| Muscle | Lumpy cross-plane V8, 780 to 6400 RPM, 5 gears, crackles on lift-off |
| Race | V10 scream to 9800 RPM, 6 gears |
| Truck | Diesel I6, 8 gears, knock and turbo whine |
| Pickup | Truck V8 |
| Armored | Turbo-diesel V8, heavy whine |
| Cruiser | Mellow, muffled 1950s V8 with a 3-speed automatic (the Coronet) |
| Coach | Big V8 with a rattle |
| Electric | Inverter whine and road noise, no gears |
| Bike | Chopper V-twin |

## Tweaking

- **Mix balance:** change `SfxLibrary.DefaultGain`, the `0.75f` music master in
  `AudioDirector.UpdateMusic`, the `0.8f` radio level in `UpdateRadio`, or each engine profile's
  `Gain`.
- **A new sound effect:**
  1. Add a `SfxKind`.
  2. Add a `case` in `SfxLibrary.Render` built from the helpers there (`Thud`, `Noise`,
     `SweptNoise`, `Metal`, `Ping`, `Chirp`, `Tone`, `Tick`, `Creak`).
  3. It is queued automatically.
- **A new engine:** add an `EngineVoice` and an `EngineProfile`. The knobs are:
  - `FireTiming` for rhythm.
  - `Res1` and `Res2` for exhaust colour.
  - `LpMin` and `LpMax` for muffling.
  - `Drive`, `Clatter`, `Whine` and `Crackle`.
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

## Wiring notes

- The scene needs exactly **one `AudioListener`**, on the gameplay camera. Positional sounds
  (`SfxAt`, `Impact`) are 3D with logarithmic roll-off (min 8 m, max 260 m). Everything else is 2D.
- Call `SetEngine`, `SetWind` and `SetMusic` every frame while driving. They're cheap: `SetMusic`
  only acts when the mode changes, and intensity is smoothed. Call `StopEngine` in menus and
  cutscenes.
- `EngineRpm01` and `EngineGear` are there for a tachometer.
- `Pause(true)` pauses through `AudioListener.pause`. UI sounds (`UiMove`, `UiConfirm`, `UiBack`)
  still play while paused.
- `OnSimEvent(SimEvent, Vector3 worldPos)` gives a complete default mapping from simulation events
  to sounds, including `Line` → `Voice`. Use either it or your own mapping for a given event, not
  both, or you'll get doubled sounds.
- **Memory:** about 253 s of mono clips (SFX and voices at 32 kHz, music and radio at 22.05 kHz).
  That is about 5.7 M samples, under about 23 MB even if Unity keeps them as 32-bit floats.

## Testing offline

The DSP files have no Unity dependency, so a small console program can render every clip to WAV
and check it:

- No NaN or infinity.
- Peak below 1.
- RMS is sane.
- DC is near zero.
- Loop seams are no sharper than the onsets inside the loop.
- Each engine's CPU cost per buffer.

Spectrograms confirmed that engine harmonics track RPM through each upshift, the V8 crackles on
lift-off, the V-twin idles in distinct pulses, and the talk station shows formant speech with
pauses. To rebuild such a harness, compile `Scripts/Core/**/*.cs` and
`Scripts/Game/Audio/*.cs` (excluding `AudioDirector.cs` and `EngineAudioFilter.cs`) into a .NET
console app and call the `Render*` methods.
