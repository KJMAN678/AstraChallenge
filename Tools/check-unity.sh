#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/m_EditorVersion:/{print $2}' Lune/ProjectSettings/ProjectVersion.txt)
for dir in "$HOME/Applications" /Applications; do
    path="$dir/Unity/Hub/Editor/$version/Unity.app"
    if [[ -d "$path" ]]; then break; fi
done
U="${UNITY_APP:-$path}/Contents/Resources/Scripting"
if [[ ! -d "$U" ]];then echo "Set UNITY_APP to the editor .app path" >&2;exit 1;fi
if [[ -x .toolchain/dotnet/dotnet ]]; then
  export DOTNET_ROOT="$PWD/.toolchain/dotnet" PATH="$PWD/.toolchain/dotnet:$PATH"
fi
export DOTNET_CLI_HOME="$PWD/.toolchain" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
compiler="$(dotnet --list-sdks |tail -1 |sed -E 's/^([^ ]+) \[(.*)\]$/\2\/\1/')/Roslyn/bincore/csc.dll"
mkdir -p Artifacts
args=(-nologo -target:library -nostdlib+ -langversion:9.0 -define:UNITY_EDITOR,UNITY_STANDALONE_OSX,UNITY_6000_3_OR_NEWER -out:Artifacts/Lune.Check.dll)
for lib in "$U"/NetStandard/ref/2.1.0/*.dll "$U"/NetStandard/compat/2.1.0/shims/netstandard/*.dll "$U"/NetStandard/compat/2.1.0/shims/netfx/*.dll "$U"/Managed/UnityEngine/Unity{Editor,Engine}*.dll; do
    args+=("-reference:$lib")
done
while IFS= read -r src;do args+=("$src");done < <(find Lune/Assets -name '*.cs' -print)
dotnet "$compiler" -noconfig "${args[@]}"
echo "C# compilation with Unity $version assemblies passed."
