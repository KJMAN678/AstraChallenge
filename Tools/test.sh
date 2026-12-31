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
dotnet run --configuration Release --project Tests/Lune.Tests.csproj -- "$@"
