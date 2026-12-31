#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p Artifacts/Lune.iconset
if [[ ! -f Artifacts/Lune.icns || Tools/Emblem.mm -nt Artifacts/Lune.icns ]];then
    clang++ -std=c++17 -O2 -fobjc-arc -framework AppKit Tools/Emblem.mm -o Artifacts/emblem
    Artifacts/emblem Artifacts/Lune.iconset
    iconutil -c icns -o Artifacts/Lune.icns Artifacts/Lune.iconset
fi
