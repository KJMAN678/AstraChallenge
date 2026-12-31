#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -x .toolchain/dotnet/dotnet ]]; then
  export DOTNET_ROOT="$PWD/.toolchain/dotnet" PATH="$PWD/.toolchain/dotnet:$PATH"
fi
export DOTNET_CLI_HOME="$PWD/.toolchain" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run --configuration Release --project Tests/Lune.Tests.csproj -- "$@"
