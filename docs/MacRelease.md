# Mac 版のビルドと配布

プレイには Apple Silicon 搭載の Mac と macOS 14 以上が必要です。[Releases](https://github.com/KJMAN678/AstraChallenge/releases) で `Lune-AppleSilicon.zip` を入手し、展開した `Lune.app` を開きます。.NET ランタイムと4曲の BGM はアプリに含まれます。ローカル AI は任意です。[遊び方と操作](../README.md#遊び始める)

## 開発用のアプリを作る

リポジトリのルートで実行します。Command Line Tools for Xcode に同梱される clang、Python 3、Git と、[.NET 10 SDK の macOS Arm64 版](https://dotnet.microsoft.com/download/dotnet/10.0) を使います。SDK は `.toolchain/dotnet/dotnet` または `PATH` から選びます。初回は NuGet から NVorbis と実行用ファイルを取得します。

```sh
./Tools/build-mac.sh
open Builds/Lune.app
```

[ビルド処理](../Tools/mac_build.py) はゲームの C#、Metal、AppKit、音楽、アイコン、配布設定などのファイル名と内容を比較します。説明書だけの変更は再ビルドを省略できます。強制的にテストからやり直すには `./Tools/build-mac.sh --force` を使います。

1. 共通テストと `osx-arm64` の自己完結型ビルドを実行します。Apple Silicon 用のネイティブライブラリ、音源、シェーダー、アイコン、ライセンスをまとめます。
2. 開発時はローカル署名を付けます。外部の .NET を検索しない環境で、17話、両城、屋根、異変の試遊、保存、BGM を検証します。通常の記録は開きません。
3. Metal の画面出力と実ウィンドウの描画が成功したら、直前のアプリを `Artifacts/Metal-build.*/Previous.app` に退避します。入れ替え後の署名検証が失敗した場合は元に戻します。
4. プレイ中は開いているアプリを維持します。表示されたパスに検証済みの新版が残ります。プレイ終了後にビルドを再実行するか、次の復元コマンドでその新版を指定できます。

| 目的 | コマンド |
| --- | --- |
| 現在のアプリを検証 | `./Tools/build-mac.sh --verify Builds/Lune.app` |
| 検証してから以前の Metal 版を復元 | `./Tools/build-mac.sh --restore "Artifacts/Metal-build.実際のフォルダ名/Previous.app"` |
| 音声デバイスで再生位置が進むことを消音して確認 | `Builds/Lune.app/Contents/MacOS/Lune --check output` |
| Git の実際の送信と模擬の外部サービスを使ったローカル試験 | `/usr/bin/python3 -B Tests/test_mac_release.py` |

Metal 版のセーブと設定は `~/Library/Application Support/AstraChallenge/LuneMetal/` に保存します。Unity 版は `Builds/Unity/` に保管し、今後も Unity 版の出力をそこに分けます。旧版のセーブ、Unity のインストール、プロジェクトは維持します。

## 配布元のMacの初回設定

公開処理はこの設定を行ったチェックアウト専用です。通常の開発・プレイでは以下の作業は不要です。

1. キーチェーンアクセスで[証明書署名要求を作成](https://developer.apple.com/help/account/certificates/create-a-certificate-signing-request/)し、Apple Developer で [Developer ID Application 証明書](https://developer.apple.com/help/account/certificates/create-developer-id-certificates/) を発行します。要求を作成した Mac の「ログイン」キーチェーンに登録し、「自分の証明書」で秘密鍵と組になっていることを確認します。中間証明書が不足する場合は [Apple の認証局](https://www.apple.com/certificateauthority/) で発行元に合う Developer ID 中間証明書を入手します。
2. [アプリ用パスワード](https://support.apple.com/ja-jp/102654) を発行し、ターミナルで `xcrun notarytool store-credentials LuneNotary` を実行します。入力は対話画面で行います。登録済みなら再登録は不要です。
3. GitHub CLI の `gh auth login` で `github.com` にログインします。対象は [KJMAN678/AstraChallenge](https://github.com/KJMAN678/AstraChallenge) の `origin/main` です。Git の push と GitHub Releases の公開には書き込み権限が必要です。
4. 以下のコマンドでフックの設定と読み取り確認を行い、配布用の鍵で実際に署名できることも確認します。

```sh
./Tools/build-mac.sh
./Tools/release-mac.sh install
./Tools/release-mac.sh doctor
./Tools/release-mac.sh sign-check
```

`doctor` は証明書、Apple 公証サービスの認証、GitHub の権限とフックを検査します。`sign-check` はアプリのコピーに Developer ID 署名とタイムスタンプを付け、ZIP 展開後の起動まで検査します。このコマンドでは公証申請も GitHub への公開も行いません。

初回の署名でキーチェーンの確認が出たら、要求元と鍵を自分で確認して許可します。無人で署名するには、信頼する `codesign` にその鍵の継続利用を認める必要があります。管理者パスワード、アプリ用パスワード、秘密鍵をリポジトリやチャットに貼り付けないでください。配布アプリの署名には証明書の開発者名が含まれます。

## main への push と公開

[Git のフック仕様](https://git-scm.com/docs/githooks) に従って、`.git/hooks/pre-push` に送信先と旧・新コミット、`.git/hooks/reference-transaction` に同じ Git プロセスによる `refs/remotes/origin/main` の更新確定を確認させます。フックはこのリポジトリ内の `.git/lune-release/bin/` に保存した専用コピーを使います。他のリポジトリやグローバル設定には影響しません。既存の別のフックには上書きしません。

- この Mac の `main` から `origin/main` に送る通常の `git push` が対象です。`--no-verify` やフックを呼び出さない送信方法は対象外です。別ブランチ、タグだけの送信、失敗、dry-run、fetch では公開しません。
- push 完了後、バックグラウンドでゲームの変更を調べます。文書のみなら `skipped` で終了します。GitHub 上の main が送信したコミット、またはその子孫であることを確認します。連続送信は順番に処理し、同じコミットを二重公開しません。
- 初版は `v0.13.0`。以後はタグ、リリース、再試行用の予約を見て末尾を増やします。古い版を再試行しても、より新しい公開版の「Latest」は維持します。
- コミットをリポジトリ外の一時ディレクトリに展開します。未コミットの内容を取り込まず、共通テストとビルドを実行します。各ネイティブライブラリ、アプリの順で Developer ID 署名を付けます。[本体とライブラリの署名チームの一致](https://developer.apple.com/library/archive/documentation/Security/Conceptual/CodeSigningGuide/Procedures/Procedures.html)、Hardened Runtime、[.NET の JIT 権限](https://learn.microsoft.com/en-us/dotnet/core/deploying/macos) を確認し、署名済みアプリを起動します。
- [Apple 公証](https://developer.apple.com/documentation/security/customizing-the-notarization-workflow) が承認されたらチケットを添付します。Gatekeeper で検証し、ZIP にまとめ、日本語と空白のあるパスで展開・再検証します。
- リリースを下書きにしてアップロードし、下書きから再取得した ZIP とローカルの SHA-256 が一致してから[公開します](https://docs.github.com/en/rest/releases/releases)。公開後はバージョン別の URL から認証なしで取得し、再度照合して展開・起動します。検証した ZIP は `Builds/Releases/v0.13.x/Lune-AppleSilicon.zip` に残します。

バージョンを指定せずに入手するときは [最新版の ZIP](https://github.com/KJMAN678/AstraChallenge/releases/latest/download/Lune-AppleSilicon.zip) を使います。処理中はこの Mac をネットワークに接続し、ログインした状態に保ちます。GitHub Actions や常駐サービスは使いません。

## 状況確認と再試行

```sh
./Tools/release-mac.sh status
./Tools/release-mac.sh status HEAD
./Tools/release-mac.sh wait HEAD
```

`HEAD` は対象のコミット ID に置き換えられます。進行中の作業を続ける場合は、push した時点の ID を使ってください。`wait` を中断してもバックグラウンドの処理は続きます。

| 表示 | 対処 |
| --- | --- |
| `queued` / `running` | 順番待ちまたは検証中です。公証は時間がかかることがあります。 |
| `skipped` | ゲームに変更がありません。 |
| `published` | 公開済み ZIP の検証まで完了しています。バージョン別の URL が表示されます。 |
| `failed` | 失敗した段階と理由を確認し、表示された `retry` コマンドで同じコミットを再試行します。 |

記録は `.git/lune-release/jobs/`、ログは `.git/lune-release/worker.log`、公証用のファイルは `Artifacts/Metal-releases/` にあります。失敗してもコードの push は取り消しません。署名や公証やアップロードが完了しなかった場合、既存の公開版は維持されます。公証申請番号が残っていれば同じ申請を再確認します。公開後のダウンロード確認だけが失敗した場合は、既存の公開物を再検証します。

署名が時間切れになった場合は Mac を操作できる状態で `sign-check` を実行し、キーチェーンの確認に応じてください。プログラム自体の修正が必要な場合は、修正を新しいコミットに含めて送信します。古いコミットへの再試行は当時のソースで実行されます。

フックの実装を変更したときは `install` と `doctor` をもう一度実行します。自動公開を解除するには `./Tools/release-mac.sh uninstall` を使います。進行中の処理、過去の記録、GitHub のリリースは保持されます。
