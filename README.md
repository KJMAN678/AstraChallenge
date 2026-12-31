# 鐘の町リュネ

鐘楼の下で、戦士のレオンが旅支度を始めます。店に寄り、剣を買い、古い友人を誘います。目で追うだけでも、誰かの一日を変えてみても遊べる、Mac 用の箱庭 RPG です。

![Unity 版の武具店と噴水](Evidence/Unity/Plaza.png)

## この Mac で遊ぶ

Finder で [Unity 版 0.10.0 の Lune.app](Builds/Lune.app) を開きます。作業フォルダから `open Builds/Lune.app` でも起動できます。Apple Silicon 向けのローカルビルドです。プレイ時は Unity Hub、Editor、LLM、インターネット接続を使わずに遊べます。

[Apple Silicon 用のアプリ ZIP](Builds/Lune-AppleSilicon.zip) ・ [Unity プロジェクト ZIP](Builds/Lune-Unity-Project.zip) ・ [動作確認と長期試験](PROGRESS.md#unity-版の動作確認)

アプリの ZIP は展開して `Lune.app` を開きます。プロジェクトの ZIP には Unity 用のソースと設定をまとめてあります。開発用のテストやスクリプトはこの作業フォルダの `Tests` と `Tools` にあります。

**ふたつの城を訪ねる**には **N** から「15 王女と軍議卓」または「16 黒曜城の初鳴き」を選び、「新しく始める」を押します。どちらも冒頭から等速で眺めるのがおすすめです。すでに「リュネ王国」で遊んでいれば、その世界のまま **M → 王城 / 魔王城** で見に行けます。[54秒のプレイ動画](Evidence/Courts/Castle-Life.mp4) ・ [城内の地図と軍議の遊び方](Evidence/Courts/README.md)

**リュネの音楽**は、町の昼と夜、石橋の向こうの冒険、画面内の戦闘に合わせて[4曲](Evidence/Music/README.md)が切り替わります。**V** で[音楽画面](Evidence/Music/Music.png)を開き、曲名を押すと試聴できます。**U** で消音と解除を切り替えます。[72秒のプレイ映像](Evidence/Music/Scene-Reel.mp4)と[4曲の WAV・MP3](Builds/Lune-Soundtrack.zip)もこの Mac にあります。

**噴水前で住人が立ち止まる様子**を[改善前後の20秒の動画](Evidence/Spacing/Fountain-Compare.mp4)と[改善後だけの映像](Evidence/Spacing/Fountain-After.mp4)で確認できます。先に場所を取った人はそのまま、あとから来た人は近くの空き場所に立ちます。以前のセーブで同じ場所にいた人も読み込み時に散らばります。歩いてすれ違う途中は、一時的に重なって見えることがあります。

### 最初の3分におすすめの遊び方

**F** を押してレオンを追ってみてください。初回は約7秒で80Gの鉄の剣を買い、装備してからミラを誘い、石橋を渡ります。画面の端にマウスを寄せると操作パネルが現れます。**N** から[17の物語](Evidence/Courts/Stories.png)を選べます。

| 物語 | 見どころ |
| --- | --- |
| [王女と軍議卓](Evidence/Courts/Council.png) | 約15秒。近衛隊長が地図を指し、王女アリシアが父の判断を見守ります。軍議が終わったら **R** で、今回の決定や兵士と町からの支持を確認できます。 |
| [黒曜城の初鳴き](Evidence/Courts/Nuzzle.png) | 約17秒。テイマーが見守る巣で卵が揺れ、幼竜が殻を割って親にすり寄ります。生まれた幼竜を選び、**F** でその後を追えます。 |
| [大剣の稽古](Evidence/Motion/Greatsword.png) | 1倍速で12.8秒。レオンが人形に向き直り、両手で大剣を振ります。最初は胴への斜め斬り、次は[頭上からの振り下ろし](Evidence/Motion/CrownCut.png)です。 |
| [噴水前の三つの輪](Evidence/Motion/Rings.png) | 1倍速で約32秒。ロッコが赤・青・緑の輪を交互に投げ、約15秒で[青い輪を高く投げます](Evidence/Motion/HighToss.png)。最後に[お辞儀と拍手](Evidence/Motion/Bow.png)を見届けてください。 |
| [小さな手](Evidence/Unity/Family.png) | 鍛冶屋のブルーノと店主エルナの家に赤ちゃんが生まれました。エルナを選び、**I → 家系図** で祖父から孫まで[3世代](Evidence/Unity/Tree.png)をたどれます。 |
| [教会の灯](Evidence/Unity/Chapel.png) | 神父のそばで兵士アランが蘇生を待っています。赤いマントのレオンを右クリックし、**憑依** を選んで、左の青い布の担架をクリックします。**21Gを負担して蘇生** を押すまで家計からは引かれません。蘇生後はアランを追跡します。**Esc** でレオンの操作を終えられます。 |
| [王家を継ぐ子](Evidence/Courts/Legacy.png) | 約1分。老王が17歳のノエルを養子に迎えます。**R → 家系図** で養親を確認し、**R** で王位が空く時期と成人後の即位を見届けられます。[41秒の映像](Evidence/Courts/Royal-Legacy.mp4) |
| リュネ王国 | 75体の暮らしと魔王軍を観察します。**K** で軍を見たり、**P** で町の住人を探したりできます。**X** で10倍速、**1** で等速です。 |
| 星渡りの大陸 | 1,200体で始まります。**B** で[16の町](Evidence/Unity/Atlas.png)を開き、港町ベルナを選んで別の町へ移れます。 |

蘇生には死亡からゲーム内3日以内に、家族と援助者が合わせて50Gを用意する必要があります。神父が教会を離れているときは、戻るまで待ちます。別の町や冒険中の救助は **P → 救助中 → 名前 → 救助状況** から確認できます。別の町の名簿を見るには、先に **B** で現地に移動します。

### 城の暮らしと指揮

[王城](Evidence/Courts/Palace.png)と[黒曜城](Evidence/Courts/Fort.png)は町や街道とつながっています。ズームすると屋根と手前の壁が消えます。**M** で[周辺図](Evidence/Courts/Atlas.png)を開くと、軍議卓や竜の巣に直接移れます。**R** は[王家と継承候補](Evidence/Courts/RoyalFamily.png)、**K** は魔王軍です。

国王または魔王を右クリックし、**憑依** を選びます。**R / K → 軍議卓へ** で卓に寄り、卓上の地図をクリックします。[軍議画面](Evidence/Courts/Strategy.png)で部隊と任務を選び、地図上の拠点と兵糧の割合を指定して **命令を下す** を押します。残りの食料は子どもと負傷者に回ります。**Esc** で本人に操作を返せます。

### 町の外と季節の変化

| [夕暮れの王都](Evidence/Unity/Evening.png) | [雪の朝](Evidence/Unity/Snow.png) |
| --- | --- |
| ![夕日に照らされた川と広場](Evidence/Unity/Evening.png) | ![武具店と石畳に積もる雪](Evidence/Unity/Snow.png) |
| [月白の地下回廊](Evidence/Unity/Adventure.png) | [黒曜城の決闘場](Evidence/Unity/Crown.png) |
| ![レオンとミラの戦闘](Evidence/Unity/Adventure.png) | ![魔王の継承をめぐる決闘場](Evidence/Unity/Crown.png) |

### ほかの場面と記録

- **J** で年表を開き、購入前後の剣の在庫と店の売上を確認できます。「年・分野で探す」から[年や分野を絞って各地の出来事](Evidence/Lands/Almanac.png)も探せます。行を選び、関係者の名前から人生記録へ移れます。「世界年表で見る」を押すと、元の出来事が強調されます。
- **N → 大剣の稽古 → 新しく始める** で、レオンの2打を最初から見られます。稽古中の戦士を選んで **I** を押すと、[稽古場の備品](Evidence/Motion/Loan.png)と表示されます。レオンの私物や武具店の在庫は変わりません。ほかの物語では、町の戦士に憑依し、**A → 本職の仕事をする** で稽古を頼めます。**M → 稽古場** で[人形と剣架の全体](Evidence/Motion/Yard.png)が見渡せます。[2打と返却の動画](Evidence/Motion/Practice-Yard.mp4) ・ [斬撃のスロー再生](Evidence/Motion/Warrior-Greatsword-Slow.mp4)
- **N → 噴水前の三つの輪 → 新しく始める** で、ロッコの演技を最初から見られます。[元の録画との比較](Evidence/Motion/Bard-Compare.mp4) ・ [採用した演技の試作映像](Evidence/Motion/Bard.mp4)。ほかの物語でも、遊び人が仕事を始めると同じ芸を披露します。近くに見物人がいれば、開演時にその人を向きます。遊び人に憑依し、**A → 本職の仕事をする** で演技を頼めます。
- **N** で場面を選び直せます。「鐘の広場」「店主の外出」「足りない旅費」「最後の一本」は同じ買い物の条件を変えた短い場面です。「十五人の暮らし」は職業の違う住人が行き交う町です。冒険を見たいときは「月白の地下回廊」を選び、F を押します。等速で約35秒後に森、約50秒後に地下へ到着し、勝てば100秒ほどで町に戻ります。
- **N → リュネ王国** で75体の生活、**N → 黒曜の継承戦** で魔王の座を懸けた決闘を観察できます。**K** で黒曜城と継承候補、**T** でテイマー・相棒・部隊配属を開きます。魔王軍への志願は **I → 職歴・転職** から行えます。
- **N → 王都と五つの町** で400体、**N → 星渡りの大陸** で1,200体の世界を開始できます。人数は魔王軍や動物を含む初期値です。**B** で[広域図](Evidence/Unity/Atlas.png)を開き、町の名前をクリックすると現地へ移ります。憑依中に町を移ると本人に判断を返します。速度と時刻は維持されます。
- 広域図の「交易の記録」で、出荷した店主と注文した店主を追えます。町どうしの注文は発注時に決済し、翌日に入荷します。王都の町、森、地下回廊、魔王城はつながっています。遠くの町どうしは広域図で切り替え、町を結ぶ街道や隊商の道中はまだ描いていません。
- 人物を選んで **G** を押すと[家計簿](Evidence/Districts/Purse.png)が開きます。物を買わせるには住人を右クリックして憑依し、**A → 買い物に行く** を押してください。店の価格、手持ち、在庫、店主の在席を[買い物画面](Evidence/Districts/Market.png)で確認できます。支払いは店に到着したときです。
- **H** で手引き、**S** で保存と再開。軍議の指示画面を開くと時間が止まります。ほかのメニューでは世界が進みます。ゆっくり読みたいときはスペースで一時停止してください。

| 操作 | できること |
| --- | --- |
| 画面の端で 0.25 秒待つ | 日付、天候、時間操作、名簿、年表、物語、保存、音楽、手引き |
| V / U | 音量調整と試聴 / 消音と解除。音量と消音はすべての物語で共通 |
| 人物を右クリック、または Control キーを押しながらクリック | 追跡、夢を託す、憑依、人生記録、お気に入り |
| 左クリック / ドラッグ / ホイール | 選択 / 追跡をやめて平行移動 / ズーム |
| 憑依中に地面や人を左クリック | 移動、会話、戦士なら武具店で剣を買う |
| Esc | 手前のメニューを閉じる。次に憑依を解除する |
| Space / 1 / 2 / 5 / X | 停止と再開 / 1倍 / 2倍 / 5倍 / 10倍 |
| C / F / P | 広場に戻る / 選択した人を追う / 人物を探す |
| B / G | 広域図と交易（6町・16町の物語） / 選択した住人の家計簿 |
| R / K / T | 王家と継承候補 / 魔王軍 / 相棒の世話 |
| L | ローカルAI |
| M / I / A | 地図 / 人物の詳細・職歴・家系図 / 憑依中の行動メニュー |
| 戦闘中に憑依 | 画面下のボタンで「おまかせ」「攻撃優先」「仲間を守る」「逃げる」を選ぶ |

## 保存と再開

終了時と再生中の実時間3分ごとに自動保存し、次回はその世界から再開します。**S** で手動セーブや過去の記録を選べます。世界の切り替え前にも別枠で保存します。切り替え前の枠は一つなので、長く残したい世界は手動セーブを使ってください。書き込みは一時ファイルを経由し、直前の記録をバックアップに残します。

- この Mac の Unity アプリの保存先は `~/Library/Application Support/AstraChallenge/Lune/Lune/` です。`last.json.gz` は自動保存、`journey.json.gz` は手動、`before-switch.json.gz` は場面切り替え前の記録です。
- 以前の [Mac プレビュー](Builds/LunePreview.app) は `~/Library/Application Support/AstraChallenge/Lune/` を使います。記録の自動移行はしません。Editor の保存先はプロジェクトの Company Name と Product Name によって決まります。
- 同じ保存先を使うときは上書きを防ぐため、Editor の再生とアプリの起動は片方ずつにしてください。検証コマンドは専用の一時保存先を使います。

## ローカルAIを試す

**L** で[住人の考え方](Evidence/Unity/Local.png)を開き、上のスイッチをオンにします。人物を選んで「夢を見直す」を押すと、自分の夢について考えます。何も指定しなくても、初めての帰還や出産、蘇生、初職を決めるときに動きます。アプリを起動し直すとオフに戻ります。

この Mac で利用を確認したのは、[OpenAI の gpt-oss-20b](https://openai.com/index/introducing-gpt-oss/) の [Ollama ローカル版](https://ollama.com/library/gpt-oss:20b) です。導入済みの版の識別子 `f38aa0c53da5…` を全桁照合します。照合に失敗した場合や、Ollama が応答しない場合も通常のAIで生活は続きます。ゲームがアクセスするのは `127.0.0.1:11434` の `/api/tags` と `/api/chat` だけです。自動ダウンロード、外部サービスへの切り替えは行いません。

- 推論対象は今見ている町です。ほかの町の転機は通常のAIが判断します。推論は同時に1件。順番待ちを合わせた上限は3件です。追跡中とお気に入りの人物を優先します。実時間15秒またはゲーム内128秒を超えた場合は通常のAIで決定します。
- 入力はゲーム内の架空の人物の出来事、性格、記憶と選択肢です。ゲームは番号と選択範囲、短い日本語の台詞、実行時点の状況を確認します。理由は吹き出しに出しません。セーブから再開するとき、返答待ちだった選択は通常のAIで処理します。

## Unity Hub から開く

1. Hub の「プロジェクト」で既存の **Lune** を開きます。一覧にない場合は「追加」からディスク上の [Lune フォルダ](Lune) を選びます。プロジェクトの目印は `Assets`、`Packages`、`ProjectSettings` の3フォルダです。
2. **Unity 6000.3.31f1** で開き、Project ウィンドウの [Assets/Scenes/Lune.unity](Lune/Assets/Scenes/Lune.unity) をダブルクリックします。
3. 上の **▶ Play** を押します。町とキャラクターは起動時に生成されるので、再生前の Scene ビューは空に見えます。Game ビューを一度クリックするとキーボードを使えます。
4. ビルドする場合は再生を止め、ゲームを終了して、メニューの **Lune → Build macOS** を選びます。出力先は `Builds/Lune.app` です。

## 開発環境と再生成

Apple M4 Pro、48 GB、macOS 27、Apple Command Line Tools、.NET SDK 10.0.405 で作業しています。プレビューは C# と Metal / AppKit を使い、ランタイム 10.0.16 を同梱しています。アプリにはこの Mac で試すためのアドホック署名を付けています。第三者への配布用の署名と公証は行っていません。

- `Lune/Assets/Scripts/World` がシミュレーション、`Art` がコードによるメッシュ生成と姿勢計算、`Play` がカメラ、UI、保存です。いずれも共通コードです。
- `MacPreview` は Apple Silicon 上のプレビュー用描画と入力、`Lune/Assets/Scripts/Unity` は Unity 側の描画と入力です。導入済みの Unity Editor は 6000.3.31f1 です。Editor の Play モードと macOS 用 Unity Player の両方でテストしました。
- 町、装備、人体、動作はアプリ起動時に再生成します。アイコンは `Tools/Emblem.mm` から `Tools/icon.sh` が再生成します。参考画像は実行時に読み込みません。

```sh
./Tools/test.sh
./Tools/test.sh --courts
./Tools/test.sh --court-years 180 91623
./Tools/test.sh --spacing 10800
./Tools/test.sh --years 65 91623 1200 --checkpoint
./Tools/test.sh --economy 12
./Tools/check-unity.sh
./Tools/build-unity.sh
./Tools/test-player.sh runtime
./Tools/test-player.sh music
./Tools/test-player.sh bench
./Tools/test-player.sh live
./Tools/test-player.sh local
./Tools/package-unity.sh
./Tools/preview.sh --scene Morning
./Tools/preview.sh --scene Errand --time 11 --ui follow --out "$PWD/Artifacts/errand.png"
./Tools/package-preview.sh
Builds/LunePreview.app/Contents/MacOS/Lune --bench 150 --width 1920 --height 1080 --rate 10 --ui follow
```

先頭のスクリプトは .NET 10 のテストです。`--courts` では城の移動、継承、軍議、守備、孵化、モーション、マウス操作を検査します。`--court-years 180 91623` は[王家と魔王軍の180年間](Evidence/Courts/README.md)を集計します。`--spacing 10800` は3つの物語を1年ずつ進め、[立ち止まった住人の間隔を測定](Evidence/Spacing/README.md)します。`--years` と `--economy` は描画なしの長期試験と家計分析、`--checkpoint` は最後に保存・復元した結果を180秒先まで比較する指定です。`./Tools/check-unity.sh` はインストール済み Unity の参照アセンブリに対する C# のコンパイルのみを行います。プレビュー版のビルドには Mac のコマンドラインツールが必要です。SDK は `.toolchain/dotnet`、またはコマンド検索パス上の .NET 10 を使います。

**`./Tools/build-unity.sh`** は保存済みのソースを `Artifacts` の一時プロジェクトに複製し、Editor の Play モード、Apple Silicon 向けビルド、署名、画面出力、買い物、家族、蘇生、保存・再開を検証します。Hub で編集中のプロジェクトは閉じずに実行できます。既存のアプリは交換時に検証フォルダの `Previous.app` に残します。ゲームを起動中の場合は出力メッセージで別の保存先を確認してください。Unity.app が標準の場所以外にある場合は `UNITY_APP` で指定できます。

**`./Tools/package-unity.sh`** で現在のアプリと、現在保存されている Unity プロジェクトを2つの ZIP にまとめられます。ソースを変更したときは先にビルドを実行してください。テスト用の場所に展開して署名とファイル内容を検証してから、`Builds` の ZIP を更新します。

### ビルドしたアプリを検証する

`./Tools/test-player.sh` は通常のセーブと分けたテスト用のデータを使います。結果のログと実際の画面は、実行時に表示される `Artifacts/Unity-check.…` に保存します。標準では `Builds/Lune.app` が対象です。ほかの場所に展開した場合は `LUNE_APP` にそのアプリの絶対パスを指定できます。

| コマンドの末尾 | 確認内容 |
| --- | --- |
| `runtime` | 買い物、家族、憑依、蘇生、両城の軍議、孵化、養子縁組から即位、16地域の保存と復旧 |
| `music` | 4曲の読み込み、ループ後の音、一時停止中と10倍速での再生、消音、冒険の再開と次の戦闘の頭出し |
| `bench` | 75体、400体、1,200体の3種類を固定の時間刻みで比較 |
| `live` | 1,200体、10倍速、実時間185秒。180秒後の自動保存からの再現を比較 |
| `archive フォルダ` | 指定したテスト用の世界を読み込み、別の一時フォルダに保存。再開後20秒先まで比較 |
| `local` | Ollama に接続し、指定モデルの返答を1件採用できたことを確認 |

次の例では16地域を65年進めてから、同じデータを Unity アプリで確認します。保存先には毎回新しいフォルダ名を指定してください。手元の Mac で最初の計算に約13分かかりました。

```sh
./Tools/test.sh --years 65 91623 1200 --checkpoint --output Artifacts/age65
./Tools/test-player.sh archive Artifacts/age65
./Tools/test-player.sh live Artifacts/age65
```

[開発記録](PROGRESS.md) ・ [決定したゲーム仕様](docs/Astra6.3-game-prompt.md)
