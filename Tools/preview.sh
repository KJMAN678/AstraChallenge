#!/bin/bash
# Compile the shared simulation and native player. No Unity or Xcode project.
set -euo pipefail
cd "$(dirname "$0")/.."
tools="${LUNE_TOOLCHAIN:-$PWD/.toolchain}"
if [[ -x "$tools/dotnet/dotnet" ]]; then
  export DOTNET_ROOT="$tools/dotnet" PATH="$tools/dotnet:$PATH"
fi
export DOTNET_CLI_HOME="$tools" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export NUGET_PACKAGES="${NUGET_PACKAGES:-$tools/.nuget/packages}"
output="${LUNE_PREVIEW_OUT:-$PWD/Artifacts/preview}"
mkdir -p "$output"
target=$(plutil -extract LSMinimumSystemVersion raw MacPreview/Info.plist)
[[ "$target" == "14.0" ]] || { echo "Unexpected deployment target: $target" >&2; exit 1; }
lib="$output/libLuneMac.dylib"
if [[ ! -f "$lib" || MacPreview/Renderer.mm -nt "$lib" || MacPreview/Music.mm -nt "$lib" || "$0" -nt "$lib" || MacPreview/Info.plist -nt "$lib" ]]; then
  clang++ -arch arm64 -mmacosx-version-min="$target" -std=c++17 -O2 -dynamiclib -fobjc-arc \
    -framework AppKit -framework Metal -framework MetalKit -framework QuartzCore -framework AVFoundation \
    -install_name @rpath/libLuneMac.dylib MacPreview/Renderer.mm MacPreview/Music.mm -o "$lib"
fi
project=MacPreview/Lune.Preview.csproj
dotnet restore "$project" --locked-mode -v:q
dotnet publish "$project" -c Release --no-restore -o "$output" -p:Version="${LUNE_VERSION:-0.13.0}" -v:q
if [[ "${1-}" == "--build" ]]; then exit 0; fi
exec "$output/Lune" "$@"
