#!/bin/bash
# Preserve the optional preview target. Normal game builds use build-mac.sh.
set -euo pipefail
cd "$(dirname "$0")/.."
exec ./Tools/build-mac.sh --preview
