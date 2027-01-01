#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
tools="${LUNE_TOOLCHAIN:-$PWD/.toolchain}"
if [[ -x "$tools/dotnet/dotnet" ]]; then
  export DOTNET_ROOT="$tools/dotnet" PATH="$tools/dotnet:$PATH"
fi
# This SDK's GitHub Source Link provider rejects 64-character commit IDs.
if [[ "$(git rev-parse --show-object-format 2>/dev/null || true)" == sha256 ]]; then
  export EnableSourceLink=false
fi
export DOTNET_CLI_HOME="$tools" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run --configuration Release --project Tests/Lune.Tests.csproj -- "$@"
