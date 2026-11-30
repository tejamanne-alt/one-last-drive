# The look test against the game itself

Owner, 29 Nov 2026: "prepare Look Art Reference Look Test against the actual game visuals. Make it a utility to run at
the required time and ad hoc."

`look_test.sh` takes the game's own frames and measures them against the owner's look references
(`art/references/look`), as `docs/RENDERING.md` ("The look test") describes: palette, tone, colour, the sky, horizon
and ground bands and detail, each against how far the references are from each other.

The frames are the game's: `Assets/OneLastDrive/Scripts/Game/LookCapture.cs` starts instead of the game when the command
line has `-lookCapture <folder>`. It boots each level as the game does (the robot driver at the wheel), drives on until
the world has streamed in and the chase camera has settled, and saves the real camera's frame (the film, grade and bloom;
no HUD) at the phone's resolution, with a `manifest.json` saying which frames are day and which night. It can also stage
the dead at a stopped car and shoot it from round about (`-lookCrowd`, `-lookRiders`, `-lookOrbit`; see
[docs/ZOMBIES.md](../../docs/ZOMBIES.md#seeing-it-in-unity)), and drive a page through its Panel Run into the
frozen panel (`-lookPanel`; see [docs/PAGES.md](../../docs/PAGES.md#seeing-it-in-unity)).

## Ad hoc

```
tools/look/look_test.sh                               # Unity on this machine (UNITY_PATH, or the Hub's 6000.3.28f1),
                                                      # else Unity in Docker (unity_docker.sh, needs a licence)
tools/look/look_test.sh --source player Builds/macOS/OneLastDrive.app    # a built game
tools/look/look_test.sh --source frames Builds/LookTest/frames-<time>    # frames taken in the editor:
                                                      # One Last Drive > Look Test > Capture Frames
tools/look/look_test.sh --source preview              # the cloud preview, when no Unity can run (a stand-in)
```

Options: `--shots 3:700,3:1600,3:4200,6:1300,6:2700` (level:metres on the main road; these by default), `--out <dir>`,
`--tier 0|1|2` (the graphics tier; High by default), `--max-off <n>` (exit 1 when more than n measures are off: a gate).
The report goes to `Builds/LookTest/<date>-<source>/` (not in git): `summary.md`, `look_test_day.jpg`,
`look_test_night.jpg`, `look_test.json` and the frames. Exit: 0 done, 1 too many measures off, 2 no frames taken.

## At set times

`.github/workflows/look-test.yml` runs the same command on GitHub: by hand (Actions > Look test > Run workflow, with
its shots and gate), every Monday, and on `main` when what the look is made of changes. It needs a Unity licence in the
repository's secrets: `UNITY_LICENSE` (the .ulf file's text) or `UNITY_EMAIL` and `UNITY_PASSWORD`. Without them it says
so on the run's page and stops. The report is the run's artifact and its summary is on the run's page.

## In a cloud session

`unity_docker.sh` runs Unity in GameCI's editor image under Docker, drawing on a virtual screen. It reads the licence from
the environment: `UNITY_LICENSE_B64` (or `UNITY_LICENSE`), or `UNITY_EMAIL` and `UNITY_PASSWORD`, added in the cloud
environment's settings, never in the repo. It never returns the licence (that would cancel it) and never prints the
account.
