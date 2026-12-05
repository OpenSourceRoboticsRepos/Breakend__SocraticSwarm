#!/bin/bash
# Compile the upstream simulation scripts (unchanged) + Unity shim + headless harness
# into one Mono executable. Usage: docker/build.sh <repo_root> <out.exe>
set -euo pipefail
ROOT=${1:-.}; OUT=${2:-/opt/swarm/SocraticSwarmHeadless.exe}
# Excluded: GUI/editor/networking/camera scripts and the unused rigid-body quadrotor
# controller (Agent.cs uses the kinematic NewFlightController).
EXCLUDE='World/(CameraController|HUDFPS|DetectLeaksWindow|ServerListener|NetworkManager)\.cs|FlightController/(AttitudeControl|Engine|FlightControlScript|SimFlightController)\.cs'
mapfile -t SRC < <(find "$ROOT/Assets/Scripts" -name '*.cs' | grep -v -E "$EXCLUDE" | sort)
echo "[build] compiling ${#SRC[@]} upstream .cs files + shim + harness"
mkdir -p "$(dirname "$OUT")"
mcs -nowarn:0168,0169,0219,0414,0472,0649,0660,0661,0108,0114 -optimize+ -r:System.Net.Http.dll -out:"$OUT" \
    "$ROOT/docker/unity_shim/UnityEngine.cs" "$ROOT/docker/harness/Harness.cs" "${SRC[@]}"
echo "[build] OK -> $OUT"
