#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -x .toolchain/dotnet/dotnet ]]; then
  export DOTNET_ROOT="$PWD/.toolchain/dotnet" PATH="$PWD/.toolchain/dotnet:$PATH"
fi
# This SDK's GitHub Source Link provider rejects 64-character commit IDs.
if [[ "$(git rev-parse --show-object-format 2>/dev/null || true)" == sha256 ]]; then
  export EnableSourceLink=false
fi
export DOTNET_CLI_HOME="$PWD/.toolchain" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
output="$PWD/Artifacts/preview"
mkdir -p "$output"
target="$(plutil -extract LSMinimumSystemVersion raw MacPreview/Info.plist)"
[[ "$target" == "14.0" ]] || { echo "Unexpected deployment target: $target" >&2; exit 1; }
if [[ ! -f "$output/libLuneMac.dylib" || MacPreview/Renderer.mm -nt "$output/libLuneMac.dylib" || "$0" -nt "$output/libLuneMac.dylib" || MacPreview/Info.plist -nt "$output/libLuneMac.dylib" ]]; then
  clang++ -mmacosx-version-min="$target" -std=c++17 -O2 -dynamiclib -fobjc-arc -framework AppKit -framework Metal -framework MetalKit -framework QuartzCore MacPreview/Renderer.mm -o "$output/libLuneMac.dylib"
fi
cp MacPreview/Lune.metal "$output"
dotnet publish MacPreview/Lune.Preview.csproj --no-self-contained --configuration Release --output "$output" --nologo -v:q
if [[ "${1-}" == "--build" ]]; then exit 0; fi
exec dotnet "$output/Lune.dll" "$@"
