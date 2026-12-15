#!/bin/bash
# Compiles the shaders' plain-HLSL includes with glslang (no Unity here): tools/shaders/check_ground.sh
#   ComicGroundPaint.cginc (the land's fields), ComicRoadPaint.cginc (the road; both with ComicGroundPhoto.cginc and
#   ComicChannelPaint.cginc),
#   ComicLight.cginc (how light falls), ComicPrint.cginc (the film pass).
set -e
cd "$(dirname "$0")"
for f in check_ground.hlsl check_road.hlsl check_light.hlsl check_print.hlsl; do
  [ -f "$f" ] || continue
  glslangValidator -D -S frag -e main -V "$f" -o /dev/null > /tmp/check_$$.log || { cat /tmp/check_$$.log; exit 1; }
  echo "${f#check_} compiles"
done
