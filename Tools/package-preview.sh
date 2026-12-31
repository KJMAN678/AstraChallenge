#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
./Tools/preview.sh --build
./Tools/icon.sh
build="$PWD/Artifacts/preview"
out="${LUNE_BUNDLE:-$PWD/Builds/LunePreview.app}"
sdk="${DOTNET_ROOT:-$PWD/.toolchain/dotnet}"
if [[ ! -x "$sdk/dotnet" ]]; then
  sdk="$(dotnet --list-runtimes|awk -F'[][]' '/Microsoft.NETCore.App 10\./{print $2;exit}')/../.."
fi
version="$("$sdk/dotnet" --list-runtimes | awk '/^Microsoft.NETCore.App 10\./{v=$2}END{print v}')"
[[ -n "$version" ]] || { echo "Requires .NET 10 runtime" >&2; exit 1; }
bin="$out/Contents/MacOS"
resources="$out/Contents/Resources"
runtime="$resources/runtime"
mkdir -p "$bin" "$resources" "$runtime"/{host/fxr,shared/Microsoft.NETCore.App}
cp MacPreview/Info.plist "$out/Contents/"
cp Artifacts/Lune.icns "$resources"
cp "$build"/{Lune,libLuneMac.dylib} "$bin/"
ln -sfn ../MacOS/libLuneMac.dylib "$resources/libLuneMac.dylib"
for data in Lune.deps.json Lune.dll Lune.runtimeconfig.json Lune.metal;do
  cp "$build/$data" "$resources/"
  ln -sfn "../Resources/$data" "$bin/$data"
done
for dir in host/fxr shared/Microsoft.NETCore.App; do
  if [[ ! -d "$runtime/$dir/$version" ]];then ditto "$sdk/$dir/$version" "$runtime/$dir/$version";fi
done
cp "$sdk"/{LICENSE.txt,ThirdPartyNotices.txt} "$resources"
codesign --force --sign - --timestamp=none "$out"
codesign --verify --strict "$out"
echo "$out"
