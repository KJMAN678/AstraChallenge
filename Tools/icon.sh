#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out="${1:-Artifacts}"
mkdir -p "$out/Lune.iconset"
if [[ ! -f "$out/Lune.icns" || Tools/Emblem.mm -nt "$out/Lune.icns" ]];then
    clang++ -std=c++17 -O2 -fobjc-arc -framework AppKit Tools/Emblem.mm -o "$out/emblem"
    "$out/emblem" "$out/Lune.iconset"
    iconutil -c icns -o "$out/Lune.icns" "$out/Lune.iconset"
fi
