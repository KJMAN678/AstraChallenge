#!/bin/bash
# Archives the already built app and the three folders needed by Unity Hub.
set -euo pipefail
cd "$(dirname "$0")/.."
app="${LUNE_APP:-$PWD/Builds/Unity/Lune.app}"
dest="${1:-Builds/Unity}"
if [[ ! -x "$app/Contents/MacOS/Lune" || "${app##*/}" != "Lune.app" ]]; then
  echo "先に ./Tools/build-unity.sh で Lune.app を作成してください。" >&2
  exit 1
fi
/usr/bin/codesign --verify --deep --strict "$app"
/usr/bin/file "$app/Contents/MacOS/Lune" | grep -F arm64
mkdir -p Artifacts "$dest"
stage=$(mktemp -d "$PWD/Artifacts/Unity-package.XXXXXXXX")
echo "確認用の展開先 $stage"
bundle=Lune-AppleSilicon.zip
source_zip=Lune-Unity-Project.zip
/usr/bin/ditto -c -k --sequesterRsrc --keepParent "$app" "$stage/$bundle"
/usr/bin/unzip -tq "$stage/$bundle"
/usr/bin/ditto -x -k "$stage/$bundle" "$stage"
/usr/bin/codesign --verify --deep --strict "$stage/Lune.app"
/usr/bin/diff -qr "$app" "$stage/Lune.app"
/usr/bin/zip -qr "$stage/$source_zip" Lune/Assets Lune/Packages Lune/ProjectSettings -x '*/.DS_Store' '*/._*'
/usr/bin/unzip -tq "$stage/$source_zip"
/usr/bin/unzip -q "$stage/$source_zip" -d "$stage"
for folder in Assets Packages ProjectSettings; do
  /usr/bin/diff -qr -x '.DS_Store' -x '._*' "Lune/$folder" "$stage/Lune/$folder"
done
mv "$stage/$source_zip" "$dest/$source_zip"
mv "$stage/$bundle" "$dest/$bundle"
echo "アプリ $dest/$bundle"
echo "Unity プロジェクト $dest/$source_zip"
