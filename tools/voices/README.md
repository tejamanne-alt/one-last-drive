# tools/voices: the voiced lines

Makes a recorded clip for every spoken line in the game (owner, 15 Dec 2026: "Complete the whole game, with all sub
scenes and voices"). How the game plays them, and the cast, are in [docs/AUDIO.md](../../docs/AUDIO.md#voiced-lines).
The comic pages whose captions and balloons are voiced are in [docs/STORY.md](../../docs/STORY.md).

The voices are Kokoro-82M's stock voices (Apache-2.0), run on this machine. No online service is used and no real
person's voice is copied (CLAUDE.md: "never clone a real voice").

## Files

| File | What it does |
| --- | --- |
| `script/` | A small C# program that compiles the game's Core and writes `lines.tsv`: every line, its speaker, how it's heard (in the car, radio or CB), where it's used and its words. |
| `lines.tsv` | The script, made by `script/`. Don't edit it by hand: change the words in the game, then make it again. |
| `voices.py` | Voices each line of `lines.tsv` into `Assets/OneLastDrive/Resources/Voices/<key>.ogg`, writes `lengths.txt`, and removes clips no line uses any more. |
| `check.py` | Hears every clip back with Whisper and compares the words (word error rate). Writes `check.tsv`, worst first. |
| `check.tsv` | The last check's results. |
| `takes.tsv` | The clips `check.py --retake` made again at another speed, and that speed, so `voices.py` makes the same take. |
| `setup.sh` | Sets up the venv, the Kokoro model and voices, and Whisper on a fresh machine. |

## Making the voices

```
tools/voices/setup.sh                                      # once per machine
dotnet run --project tools/voices/script -c Release -- tools/voices/lines.tsv
~/venv-voice/bin/python tools/voices/voices.py             # makes only the clips that are missing
~/venv-voice/bin/python tools/voices/check.py --retake     # hears each clip; retakes or lists those over 25% word error
```

- A clip is named by its speaker and its words (`Voicing.Key`), so changing a line's words makes a new clip, and the
  old one is removed. After changing the cast or the effects in `voices.py`, run it with `--force`.
- To make one clip again: `voices.py --only june_0123abcd` (at its speed in `takes.tsv`, if it has one).
- Set `KOKORO_DIR` if the model isn't in `~/kokoro`.
- Kokoro runs at about 0.5 s a line on four cores; June's lines take longer, as each is resynthesised with WORLD to
  make her ten. All of them take about 25 minutes, and the check about 10.

## How the words are said

`voices.py` (`spoken`) turns the written line into what Kokoro should say:
- Times are said the 24-hour way ("18:20" eighteen twenty, "06:45" oh six forty-five, "16:00" sixteen hundred).
- Interstates are "I fifty-five". Other numbers are spelt out ("1949" nineteen forty-nine).
- "Dr." is Doctor and "St. Louis" Saint Louis.
- A word in capitals ("CAL.", "FLOOR IT") is a shout: said 2 dB louder.
- A leading "..." is dropped, and a line ending in "--" is cut off mid-word.

## The check

Whisper writes down what it hears in each clip, and `check.py` compares it with the line. Names Whisper can't know are
given to it as a prompt. A few words count as the same ("break" and "brake"). Over 25 percent word error, the clip is
listed. With `--retake` it is made again at other speeds (1.2, 1, 0.85, 0.75 and 1.35 times its own) until a take
is heard right: Kokoro sometimes puts a sound before a short line at one speed and not another ("Neat flare" for "Eat
flare!"). A line no take fixes is listed, and its words need changing in the game: June's "How?" was heard as "Cal" at
every speed, so it became "How do they know?".
