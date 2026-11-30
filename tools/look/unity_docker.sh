#!/bin/bash
# Unity 6000.3.28f1 in Docker (GameCI's editor image), for machines without Unity: a cloud session (claude.ai/code) or a CI
# runner. Adapted from the sibling project's tools/cloud_unity.sh, which has run Unity this way since 26 Nov 2026.
#   tools/look/unity_docker.sh <log file> <Unity arguments...>      e.g. -executeMethod OneLastDrive.EditorTools.X
# It draws (GameCI's virtual screen, Mesa's software OpenGL), as the look test's frames need; never -nographics.
#
# The licence, from the environment (never in this repo, never printed, never returned: returning it would cancel it):
#   UNITY_LICENSE_B64 (a .ulf file, base64) or UNITY_LICENSE (the .ulf file's text, as GameCI's secrets have it), imported; or
#   UNITY_EMAIL and UNITY_PASSWORD: Unity's licensing client signs in once and activates Personal for this machine.
# The machine is always the same to Unity (MACHINE_ID), so repeated runs use one seat. The licence is kept in UNITY_HOME
# (default ~/.old-unity), outside the repo.
set -u
IMAGE=${UNITY_IMAGE:-unityci/editor:ubuntu-6000.3.28f1-base-3}
MACHINE_ID=69fd4c75f81346b680c6400cf4492f0d
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
LOG=$1; shift
H=${UNITY_HOME:-$HOME/.old-unity}
mkdir -p "$H/share" "$H/config" "$(dirname "$LOG")"
chmod 700 "$H"
echo "$MACHINE_ID" > "$H/machine-id"
UNITY_LICENSE=${UNITY_LICENSE:-$(printf '%s' "${UNITY_LICENSE_B64:-}" | base64 -d 2>/dev/null)}
export UNITY_LICENSE
if [[ -z $UNITY_LICENSE && ( -z ${UNITY_EMAIL:-} || -z ${UNITY_PASSWORD:-} ) && ! -s $H/share/Unity/Unity_lic.ulf ]]; then
  echo "No Unity licence: set UNITY_LICENSE_B64 (or UNITY_LICENSE), or UNITY_EMAIL and UNITY_PASSWORD, in the environment." >&2
  exit 2
fi
# A fresh cloud machine has Docker installed but not running.
if ! docker info >/dev/null 2>&1; then
  (nohup dockerd >/tmp/dockerd.log 2>&1 &)
  for _ in $(seq 1 30); do docker info >/dev/null 2>&1 && break; sleep 1; done
  docker info >/dev/null 2>&1 || { echo "Docker isn't running and dockerd didn't start (see /tmp/dockerd.log)." >&2; exit 2; }
fi
# Behind a cloud session's HTTPS proxy, the container uses this machine's network and trusts its CA bundle.
NET=(--network host)
CA=${SSL_CERT_FILE:-/root/.ccr/ca-bundle.crt}
[[ -f "$CA" ]] && NET+=(-e HTTPS_PROXY -e https_proxy -e NO_PROXY -e no_proxy -v "$CA:/etc/ssl/certs/ca-certificates.crt:ro" -e SSL_CERT_FILE=/etc/ssl/certs/ca-certificates.crt)
INNER='
mkdir -p /root/.cache /root/.local/share/unity3d/Unity
ULF=/root/.local/share/unity3d/Unity/Unity_lic.ulf
if [ ! -s "$ULF" ]; then
  if [ -n "$UNITY_LICENSE" ]; then
    printf "%s" "$UNITY_LICENSE" | tr -d "\r" > /tmp/env.ulf
    unity-editor -nographics -quit -logFile /tmp/import.log -manualLicenseFile /tmp/env.ulf >/dev/null 2>&1
    rm -f /tmp/env.ulf
  fi
  if ! unity-editor -nographics -quit -logFile /tmp/check.log >/dev/null 2>&1 && grep -q "No valid Unity Editor license" /tmp/check.log; then
    if [ -n "$UNITY_EMAIL" ] && [ -n "$UNITY_PASSWORD" ]; then
      C=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
      "$C" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/signin.log 2>&1
      F=$(find /root /usr/share /opt/unity -name "*.ulf" -newer /tmp/check.log 2>/dev/null | head -1)
      [ -n "$F" ] && [ "$F" != "$ULF" ] && cp "$F" "$ULF"
    fi
    [ -s "$ULF" ] || { echo "UNITY LICENCE NOT ACTIVATED"; exit 3; }
  fi
fi
unset UNITY_LICENSE UNITY_EMAIL UNITY_PASSWORD
exec unity-editor "$@"
'
exec 9>/tmp/old-unity.lock
flock -n 9 || { echo "waiting for the other Unity run"; flock 9; }
start=$(date +%s)
docker run --rm "${NET[@]}" -e UNITY_LICENSE -e UNITY_EMAIL -e UNITY_PASSWORD -e LIBGL_ALWAYS_SOFTWARE=1 \
  -v "$H/machine-id:/etc/machine-id:ro" -v "$H/share:/root/.local/share/unity3d" -v "$H/config:/root/.config/unity3d" \
  -v "$ROOT:$ROOT" -w "$ROOT" "$IMAGE" bash -c "$INNER" unity \
  -batchmode -projectPath "$ROOT" -logFile "$LOG" -force-glcore "$@" > "$LOG.stdout" 2>&1
code=$?
echo "unity took $(( $(date +%s) - start )) s, exit $code"
[[ $code == 3 ]] && echo "Unity's licence wasn't activated (see UNITY_HOME's logs; nothing naming the account is printed)." >&2
exit $code
