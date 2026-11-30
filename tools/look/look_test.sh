#!/bin/bash
# The look test against the game itself (owner, 29 Nov 2026: "prepare Look Art Reference Look Test against the actual game
# visuals. Make it a utility to run at the required time and ad hoc"). It takes the game's own frames (Game/LookCapture.cs:
# each level booted as the game boots it, the robot driver at speed, the real camera with the film and grade, no HUD), then
# measures them against the owner's look references (tools/preview/look_test.py; docs/RENDERING.md, "The look test").
#
#   tools/look/look_test.sh                          the game in the Unity editor: Unity on this machine ($UNITY_PATH or
#                                                    the Hub's 6000.3.28f1), else Unity in Docker (tools/look/unity_docker.sh)
#   tools/look/look_test.sh --source player <app>    a built game (macOS .app, Windows .exe, Linux player), run headless
#   tools/look/look_test.sh --source frames <dir>    frames already taken (a folder with manifest.json, e.g. from the
#                                                    editor's One Last Drive > Look Test > Capture Frames)
#   tools/look/look_test.sh --source preview         the cloud preview's frames (tools/preview): when no Unity can run;
#                                                    a stand-in for the game, not the game
# Options:
#   --shots 3:700,3:1600,3:4200,6:1300,6:2700   level:metres on the main road (these by default)
#   --out <dir>        where the report goes (default Builds/LookTest/<date>-<source>)
#   --max-off <n>      exit 1 when more than n measures are off in all (a gate for CI or before a build)
#   --tier 0|1|2       the graphics tier the game draws at (default 2, High)
# The report: <out>/frames/ (the frames and manifest.json), look_test_day.jpg, look_test_night.jpg, look_test.json, summary.md.
# Exit: 0 done, 1 too many measures off (--max-off), 2 the frames couldn't be taken.
set -uo pipefail
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
SOURCE=unity
ARG=""
SHOTS="3:700,3:1600,3:4200,6:1300,6:2700"
OUT=""
MAXOFF=-1
TIER=2
while [[ $# -gt 0 ]]; do
  case "$1" in
    --source) SOURCE=$2; shift 2; if [[ $SOURCE == player || $SOURCE == frames ]]; then ARG=${1:-}; shift; fi ;;
    --shots) SHOTS=$2; shift 2 ;;
    --out) OUT=$2; shift 2 ;;
    --max-off) MAXOFF=$2; shift 2 ;;
    --tier) TIER=$2; shift 2 ;;
    -h|--help) sed -n 2,25p "$0"; exit 0 ;;
    *) echo "unknown option: $1 (see --help)" >&2; exit 2 ;;
  esac
done
OUT=${OUT:-$ROOT/Builds/LookTest/$(date +%Y%m%d-%H%M%S)-$SOURCE}
mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)
FRAMES=$OUT/frames
CAPTURE=(-lookCapture "$FRAMES" -lookShots "$SHOTS" -lookTier "$TIER")
PY=${PYTHON:-python3}

find_unity() {
  local v=6000.3.28f1
  for u in "${UNITY_PATH:-}" "/Applications/Unity/Hub/Editor/$v/Unity.app/Contents/MacOS/Unity" \
           "$HOME/Unity/Hub/Editor/$v/Editor/Unity" "/c/Program Files/Unity/Hub/Editor/$v/Editor/Unity.exe" \
           "/mnt/c/Program Files/Unity/Hub/Editor/$v/Editor/Unity.exe"; do
    [[ -n $u && -x $u ]] && { echo "$u"; return 0; }
  done
  return 1
}

case "$SOURCE" in
  unity)
    if U=$(find_unity); then
      echo "look test: Unity at $U (the project must not be open in another editor)"
      "$U" -batchmode -projectPath "$ROOT" -logFile "$OUT/unity.log" \
        -executeMethod OneLastDrive.EditorTools.LookCaptureRunner.Run "${CAPTURE[@]}"
      code=$?
    elif command -v docker >/dev/null 2>&1; then
      echo "look test: no Unity here; Unity in Docker (GameCI's editor image)"
      "$ROOT/tools/look/unity_docker.sh" "$OUT/unity.log" \
        -executeMethod OneLastDrive.EditorTools.LookCaptureRunner.Run "${CAPTURE[@]}"
      code=$?
    else
      echo "look test: no Unity editor found (set UNITY_PATH) and no Docker to run one in. Use --source player, frames or preview." >&2
      exit 2
    fi
    grep -E "\[LookCapture\]|error CS|Exception" "$OUT/unity.log" 2>/dev/null | grep -v "^UnityEngine" | tail -20
    [[ $code == 0 && -f $FRAMES/manifest.json ]] || { echo "look test: the game's frames weren't taken (Unity exit $code; see $OUT/unity.log)" >&2; exit 2; }
    ;;
  player)
    [[ -n $ARG ]] || { echo "--source player needs the built game's path" >&2; exit 2; }
    EXE=$ARG
    if [[ -d $ARG && $ARG == *.app ]]; then EXE=$(find "$ARG/Contents/MacOS" -maxdepth 1 -type f -perm -u+x | head -1); fi
    [[ -x $EXE ]] || { echo "not a game I can run: $ARG" >&2; exit 2; }
    echo "look test: the build at $EXE"
    "$EXE" -screen-fullscreen 0 -screen-width 1280 -screen-height 590 -logFile "$OUT/player.log" "${CAPTURE[@]}"
    [[ -f $FRAMES/manifest.json ]] || { echo "look test: the game's frames weren't taken (see $OUT/player.log)" >&2; exit 2; }
    ;;
  frames)
    [[ -f $ARG/manifest.json ]] || { echo "--source frames needs a folder with manifest.json" >&2; exit 2; }
    FRAMES=$(cd "$ARG" && pwd)
    ;;
  preview)
    # The cloud preview: tools/preview's exporter and renderer (see tools/preview/README.md for what it needs). Its models
    # come from PREVIEW_MODELS (baked by tools/preview/bake_models.py with Blender's Python, BLENDER_PY).
    mkdir -p "$FRAMES"
    MODELS=${PREVIEW_MODELS:-$ROOT/tools/preview/out/models}
    dotnet build "$ROOT/tools/preview" -c Release -v q >/dev/null || exit 2
    echo "[" > "$FRAMES/manifest.json"
    first=1
    for shot in ${SHOTS//,/ }; do
      lvl=${shot%%:*}; m=${shot##*:}; name="L${lvl}_${m}"; view="$OUT/views/$name"
      rm -rf "$view"; mkdir -p "$view"
      dotnet run --project "$ROOT/tools/preview" -c Release --no-build -- "$lvl" "$m" "$view" >/dev/null || exit 2
      if [[ -n ${BLENDER_PY:-} ]]; then
        need=$("$PY" -c "import json,sys; print(' '.join(json.load(open(sys.argv[1]))['models']))" "$view/view.json")
        missing=""; for n in $need; do [[ -f $MODELS/$n.bin ]] || missing="$missing $n"; done
        [[ -n $missing ]] && "$BLENDER_PY" "$ROOT/tools/preview/bake_models.py" -- "$MODELS" $missing >/dev/null
      fi
      PREVIEW_MODELS=$MODELS "$PY" "$ROOT/tools/preview/render_look.py" "$view" "$FRAMES/$name.png" >/dev/null || exit 2
      group=$("$PY" -c "import json,sys; print('night' if json.load(open(sys.argv[1]))['night'] else 'day')" "$view/view.json")
      [[ $first == 1 ]] || echo "," >> "$FRAMES/manifest.json"
      printf ' {"path": "%s.png", "group": "%s", "level": %s, "metres": %s}' "$name" "$group" "$lvl" "$m" >> "$FRAMES/manifest.json"
      first=0
    done
    printf '\n]\n' >> "$FRAMES/manifest.json"
    ;;
  *) echo "unknown source: $SOURCE (unity, player, frames, preview)" >&2; exit 2 ;;
esac

"$PY" -I "$ROOT/tools/preview/look_test.py" --frames "$FRAMES" --source "$SOURCE${ARG:+ ($ARG)}" --out "$OUT" --max-off "$MAXOFF"
code=$?
echo "look test report: $OUT/summary.md"
exit $code
