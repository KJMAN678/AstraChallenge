#!/bin/bash
# Run the signed macOS player without reading or overwriting personal save slots.
set -euo pipefail
cd "$(dirname "$0")/.."
app="${LUNE_APP:-$PWD/Builds/Unity/Lune.app}"
mode="${1:-runtime}"
source_dir=""
case "$mode" in
  runtime|bench|local|music) max=1 ;;
  live|archive) max=2 ;;
  *) max=-1 ;;
esac
if (( $# > max )); then
  echo "Usage: ./Tools/test-player.sh [runtime|live [FOLDER]|bench|archive FOLDER|local|music]" >&2
  exit 2
fi
if [[ "$mode" == archive || ( "$mode" == live && $# == 2 ) ]]; then
  if [[ -z "${2:-}" || ( ! -f "$2/last.json.gz" && ! -f "$2/last.json" ) ]]; then
    echo "検証用の保存フォルダを指定してください。" >&2
    exit 2
  fi
  source_dir=$(cd "$2" && pwd -P)
fi
if [[ ! -x "$app/Contents/MacOS/Lune" ]]; then
  echo "先に ./Tools/build-unity.sh で Lune.app を作成してください。" >&2
  exit 1
fi
mkdir -p Artifacts
out=$(mktemp -d "$PWD/Artifacts/Unity-check.XXXXXXXX")
echo "テスト記録 $out"
/usr/bin/codesign --verify --deep --strict "$app"
run_player_case() {
  local name="$1" expected="$2"
  shift 2
  /usr/bin/open -n -g -W "$app" --args -screen-fullscreen 0 -screen-width 1440 -screen-height 900 \
      -logFile "$out/$name.log" --lune-capture "$out/$name.png" "$@"
  grep '^LUNE_' "$out/$name.log"
  if grep -E 'Exception|Shader error|LUNE_CHECK failed' "$out/$name.log"; then return 1; fi
  grep -Fq "$expected" "$out/$name.log"
  test -s "$out/$name.png"
}
case "$mode" in
  music)
    run_player_case music 'LUNE_MUSIC PASS' --lune-check music --lune-scene Kingdom --lune-camera square --lune-ui music
    ;;
  runtime)
    run_player_case runtime 'LUNE_CHECK PASS runtime' --lune-check runtime --lune-scene Chapel --lune-seconds 1.4
    ;;
  live)
    set -- --lune-check live --lune-scene Continent --lune-camera wide --lune-rate 10
    if [[ -n "${source_dir:-}" ]]; then set -- "$@" --lune-from "$source_dir"; fi
    run_player_case live 'LUNE_LIVE PASS' "$@"
    ;;
  bench)
    for scene in Kingdom Provinces Continent; do
      run_player_case "$scene" 'LUNE_BENCH' --lune-scene "$scene" --lune-camera wide --lune-rate 10 --lune-bench 720
    done
    ;;
  archive)
    run_player_case archive 'LUNE_ARCHIVE OK' --lune-check archive --lune-from "$source_dir" --lune-camera wide --lune-rate 10 --lune-bench 720
    grep -Fq "backup=False" "$out/archive.log"
    grep -Fq "LUNE_BENCH" "$out/archive.log"
    ;;
  local)
    run_player_case local 'accepted=1' --lune-scene Kingdom --lune-ai on --lune-ui ai
    ;;
esac
