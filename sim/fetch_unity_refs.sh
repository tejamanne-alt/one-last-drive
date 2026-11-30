#!/usr/bin/env bash
# Downloads Unity reference assemblies from NuGet into .unityrefs/ (git-ignored) so the C# can be
# compile-checked without the Unity editor:
#   sim/fetch_unity_refs.sh && dotnet build sim/UnityCompileCheck/Game && dotnet build sim/UnityCompileCheck/Editor
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)/.unityrefs"
mkdir -p "$root/modules" "$root/sdk"
curl -sSL -o "$root/modules.nupkg" https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
curl -sSL -o "$root/sdk.nupkg" https://api.nuget.org/v3-flatcontainer/unity3d.sdk/2021.1.14.1/unity3d.sdk.2021.1.14.1.nupkg
(cd "$root/modules" && unzip -q -o ../modules.nupkg)
(cd "$root/sdk" && unzip -q -o ../sdk.nupkg)
# The packages' zip entries carry no read permission: as root (a cloud session) that went unnoticed; GitHub's runner
# user was refused every DLL ("Access to the path ... is denied"), and the compile check has failed on every run.
chmod -R u+rwX,go+rX "$root"
echo "Unity reference assemblies in $root"
