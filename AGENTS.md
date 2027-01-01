# 鐘の町リュネの開発手順

標準のゲーム本体は Apple Silicon 向けの Metal 版です。共通の C# は `Lune/Assets/Scripts/{World,Art,Play}`、Mac の描画・入力・音声は `MacPreview` にあります。Unity 版のソース、`Builds/Unity/`、Unity 版の保存先は保持してください。

## ゲームを変更したとき

1. ゲーム、描画、音楽、同梱ファイル、ビルドや配布設定を変更したら、作業の最後にリポジトリ直下で `./Tools/build-mac.sh` を実行します。変更の判定は `Tools/mac_build.py` の `is_input` と `fingerprint` に従います。新しい種類の入力を増やしたら両方に反映します。
2. 共通テスト、全17話、両城、屋根、音声、署名、Metal 描画、実ウィンドウの起動の成功を確認します。失敗時には原因を直して再実行し、直前の正常版を保持します。プレイ中のアプリは終了させず、検証済みの新版のパスを伝えます。
3. ビルドや公開処理を変更したら `/usr/bin/python3 -B Tests/test_mac_release.py` で一時リポジトリのテストも実行します。この Mac で公開フックが設定済みなら `./Tools/release-mac.sh install` で専用コピーを更新し、`./Tools/release-mac.sh doctor` で確認します。
4. README、ドキュメント、説明用の画像だけを変更したときはビルドを省略し、変更したリンクや表記を確認します。

## 送信と配布

- コミットや push はユーザーの依頼に従います。この Mac からのゲーム変更を含む `origin/main` への push は、署名、公証、GitHub Releases への一般公開につながります。
- push を依頼されたときは送信先とコミットを確認します。送信したコミットの ID を使って `./Tools/release-mac.sh wait <コミットID>` を実行し、公開結果と検証済みの ZIP の URL、またはスキップ理由を報告します。
- 公開に失敗した場合は `status` とローカルのログで原因を特定します。問題を解消してから同じコミットを `retry` し、結果を確認します。既存のタグや公開アセットは上書きしません。
- 認証情報は Mac のキーチェーンに保管します。パスワードや秘密鍵をチャット、Git、GitHub、ログに記載しません。配布手順は [Mac 版のビルドと配布](docs/MacRelease.md) を参照してください。
