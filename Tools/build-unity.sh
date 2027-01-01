#!/bin/bash
# Build an isolated checkout so Hub can keep the main project open.
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/m_EditorVersion:/{print $2}' Lune/ProjectSettings/ProjectVersion.txt)
for prefix in "$HOME/Applications" /Applications; do
  candidate="$prefix/Unity/Hub/Editor/$version/Unity.app"
  if [[ -d "$candidate" ]]; then break; fi
done
unity="${UNITY_APP:-$candidate}/Contents/MacOS/Unity"
if [[ ! -x "$unity" ]]; then
  echo "Unity $version がありません。UNITY_APP で Unity.app の場所を指定できます。" >&2
  exit 1
fi
mkdir -p Artifacts
stage=$(mktemp -d "$PWD/Artifacts/Unity-build.XXXXXXXX")
project="$stage/Project"
mkdir -p "$project"
cp -pR Lune/Assets Lune/Packages Lune/ProjectSettings "$project/"
echo "Unity ${version}　検証記録 $stage"
trap 'echo "ビルドを中断しました。ログは $stage にあります。" >&2' ERR
"$unity" -batchmode -projectPath "$project" -buildTarget OSXUniversal \
    -executeMethod Lune.Tools.LuneEditorCheck.Run --lune-scene Kingdom --lune-check editor \
    -logFile "$stage/editor.log"
grep -F "LUNE_EDITOR PASS" "$stage/editor.log"
grep -F "LUNE_CHECK PASS" "$stage/editor.log"
"$unity" -batchmode -quit -projectPath "$project" -buildTarget OSXUniversal \
    -executeMethod Lune.Tools.LuneBuild.Mac --lune-output "$stage/Lune.app" -logFile "$stage/build.log"
grep -F "LUNE_BUILD result=Succeeded errors=0" "$stage/build.log"
file "$stage/Lune.app/Contents/MacOS/Lune" | grep -F arm64
/usr/bin/codesign --verify --deep --strict "$stage/Lune.app"
/usr/bin/open -n -g -W "$stage/Lune.app" --args -screen-fullscreen 0 -screen-width 1280 -screen-height 800 \
    -logFile "$stage/player.log" --lune-check runtime --lune-capture "$stage/Plaza.png" \
    --lune-camera square --lune-seconds 8.6 --lune-ui panel
grep -F "LUNE_CHECK PASS" "$stage/player.log"
grep -F "LUNE_CAPTURE" "$stage/player.log"
test -s "$stage/Plaza.png"
if grep -E 'Exception|Shader error|LUNE_CHECK failed' "$stage/player.log"; then exit 1; fi

# Install only the verified player. Keep any previous build intact.
dest="${1:-Builds/Unity}"
mkdir -p "$dest"
dest=$(cd "$dest" && pwd -P)
if [[ -e "$dest/Lune.app" ]]; then
  appid=$(plutil -extract CFBundleIdentifier raw "$dest/Lune.app/Contents/Info.plist" 2>/dev/null || true)
  if [[ "$appid" != local.astrachallenge.lune ]] || /bin/ps -ax -o command= | awk -v bin="$dest/Lune.app/Contents/MacOS/Lune" 'index($0,bin)==1{seen=1} END{exit !seen}'; then
    echo "既存のアプリを保持しました。新しいアプリは $stage/Lune.app です。"
    exit 0
  fi
  mv "$dest/Lune.app" "$stage/Previous.app"
fi
if ! mv "$stage/Lune.app" "$dest/Lune.app"; then
  if [[ -d "$stage/Previous.app" && ! -e "$dest/Lune.app" ]]; then mv "$stage/Previous.app" "$dest/Lune.app"; fi
  exit 1
fi
/usr/bin/codesign --verify --deep --strict "$dest/Lune.app"
echo "検証済みのアプリ $dest/Lune.app"
