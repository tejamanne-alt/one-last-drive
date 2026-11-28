#!/bin/bash
# Compiles the ground painting's HLSL with glslang (no Unity here): tools/shaders/check_ground.sh
set -e
cd "$(dirname "$0")"
glslangValidator -D -S frag -e main -V check_ground.hlsl -o /dev/null
echo "ComicGroundPaint.cginc compiles"
