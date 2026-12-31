# 鐘の町リュネ

戦士レオンが武具店で剣を買い、旧友ミラを誘って石橋を渡ります。二人を追って森へ進むか、町に残って店主の一日を眺めるか。好きな住人に夢を託したり、魔王に憑依して軍を指揮したりできる、Apple Silicon Mac 向けの箱庭RPGです。

**Unity 版 0.10.3** ・ [遊び始める](#遊び始める) ・ [物語の選び方](#物語の選び方) ・ [操作早見表](#操作早見表) ・ [保存と再開](#保存と再開) ・ [シミュレーション仕様](docs/SimSpec.md) ・ [開発と検証](#開発と検証)

![リュネ城、鐘の広場と街並み、川を渡る石橋、黒曜城を収めたゲーム内の全景](Evidence/Courts/Overview.png)

**0.10.3 の新機能**　全17話で、リュネ城と街、黒曜城を一画面に収められます。ホイールで一番遠くまで引くか、**M → 全景を見る** を選んでください。全景で保存した世界を別の画面比率で開いても、カメラが自動で調整されます。

## 遊び始める

### Mac 用のアプリがある場合

Finder で `Builds/Lune.app` を開きます。アプリの ZIP を受け取った場合は、`Lune-AppleSilicon.zip` を展開してから開いてください。通常のプレイはオフラインで動き、Unity Hub、Editor、ローカルAIの起動は不要です。

```sh
open Builds/Lune.app
```

### リポジトリから始める場合

ビルド済みアプリ、ZIP、動画は Git 管理外です。ソースから遊ぶには次の手順を使います。Unity プロジェクトの ZIP を受け取った場合も、展開してから同じ手順で開けます。

1. Unity Hub から [Lune](Lune) フォルダをプロジェクトとして追加し、[指定バージョン](Lune/ProjectSettings/ProjectVersion.txt)の **Unity 6000.3.31f1** で開きます。
2. [Assets/Scenes/Lune.unity](Lune/Assets/Scenes/Lune.unity) を開き、**▶ Play** を押します。町や人物は再生時にコードで生成されます。Game ビューをクリックするとキー操作ができます。
3. Mac アプリを作るときは再生を止め、**Lune → Build macOS** を選びます。出力先はリポジトリ直下の `Builds/Lune.app` です。[コマンドでのビルドと検証](#開発と検証)もできます。

### 最初の3分

1. 初回は「01 鐘の広場」が始まります。**F** でレオンを追うと、約7秒で80Gの鉄の剣を買い、装備してミラを誘います。**J** で売買や旅立ちの記録を読めます。
2. ホイールで引いて、二人が渡る石橋と両城の位置を見比べてください。追跡したまま寄ると同じ人物に戻ります。**M → 全景を見る** なら追跡を終えてすぐに全体へ移動します。
3. **M → 王城** または **魔王城** を選ぶと、屋根と手前の壁が消えて中庭や部屋を眺められます。**C** で広場に戻ります。地方の町からは **M → 王都の全景** で両城のある王都へ移れます。
4. 気になる相手を右クリックすると、追跡、夢を託す、憑依、人生記録、お気に入りを選べます。新しい物語は **N** から。残したい世界は切替前に **S → 手動セーブに保存** で記録してください。

| [鐘の広場](Evidence/Unity/Plaza.png) | [リュネ城の中庭](Evidence/Courts/Palace.png) | [黒曜城の魔物たち](Evidence/Courts/Fort.png) |
| --- | --- | --- |
| ![噴水と武具店](Evidence/Unity/Plaza.png) | ![中庭を囲む王城](Evidence/Courts/Palace.png) | ![黒曜城と竜の巣](Evidence/Courts/Fort.png) |

## 物語の選び方

[物語選択画面](Evidence/Courts/Stories.png)の17本は、同じ世界の仕組みを異なる初期条件で遊べます。人数と自動攻撃の初期値は[物語一覧](docs/SimSpec.md#物語一覧)にまとめました。

| 見たいもの | おすすめの物語と操作 |
| --- | --- |
| 買い物と暮らし | **01〜04** で店主の外出、予算不足、売り切れを比較。**05 十五人の暮らし** では住人を選び、**I** で仕事と欲求、**G** で[家計](Evidence/Districts/Purse.png)を確認 |
| 冒険と戦闘 | **06 月白の地下回廊** で **F**。二人が森を抜け、[地下の魔物と戦う](Evidence/Unity/Adventure.png)ところまで追えます |
| 進軍と魔王交代 | **07 リュネ王国** で王国と魔王軍の判断を比較。**08 黒曜の継承戦** で **K** を開き、次の魔王を決める[決闘](Evidence/Unity/Crown.png)を観察 |
| 地方と交易 | **09 王都と五つの町** は400体、**10 星渡りの大陸** は1,200体で開始。**B** で[広域図](Evidence/Unity/Atlas.png)を開き、港町ベルナや「交易の記録」へ |
| 出生と蘇生 | **11 小さな手** でエルナの **I → 家系図** から[3世代](Evidence/Unity/Tree.png)を確認。**12 教会の灯** でレオンに憑依し、[青い担架](Evidence/Unity/Chapel.png)を選んでアランの蘇生に不足する21Gを援助 |
| 職業ごとの動き | **13 噴水前の三つの輪** でロッコの[高投げ](Evidence/Motion/HighToss.png)とお辞儀を観察。**14 大剣の稽古** ではレオンが稽古場の大剣で[二打](Evidence/Motion/CrownCut.png)を放ちます |
| ふたつの城 | **15 王女と軍議卓** で[近衛隊長の報告](Evidence/Courts/Council.png)を聞く王女、**16 黒曜城の初鳴き** で[親に寄り添う幼竜](Evidence/Courts/Nuzzle.png)を見られます |
| 王位継承 | **17 王家を継ぐ子** で **R**。老王が[ノエルを養子に迎えて](Evidence/Courts/Legacy.png)から、王族と近衛隊長の合議を経てノエルが成人し即位するまで約1分です |

**13・14** の演技や稽古は、ほかの物語でも遊び人や戦士に憑依し、**A → 本職の仕事をする** で頼めます。**M → 稽古場** で[人形と剣架](Evidence/Motion/Yard.png)を見渡せます。

町の変化を見るなら、**X** で10倍速にしてみてください。同じ広場でも[夕暮れ](Evidence/Unity/Evening.png)や[雪の朝](Evidence/Unity/Snow.png)で違った表情を見せます。

## 操作早見表

画面端にポインターを約0.25秒置くと操作パネルが現れます。軍議の指示画面を開くと時間が止まります。ほかのメニューをゆっくり読むときは **Space** で一時停止してください。

| 操作 | できること |
| --- | --- |
| 左クリック / 左ドラッグ / ホイール | 選択 / 追跡をやめてカメラを移動 / 拡大・縮小。向きは固定 |
| 右クリック / Control ＋ クリック | 選んだ人物や魔物の円形メニューを開く |
| C / F / P | 広場へ戻る / 選んだ相手を追跡 / 住人名簿を開く |
| M / B | [周辺図](Evidence/Courts/Atlas.png)から全景や施設へ / 複数の町がある物語で広域図と交易を開く |
| I / G / J | 人物詳細・職歴・家系図 / 家計簿 / [年表](Evidence/Lands/Almanac.png)と人生記録 |
| 憑依中の A / 左クリック | 行動メニューを開く / 移動先や会話相手を指定。**A → 買い物に行く** で[在庫と価格](Evidence/Districts/Market.png)を確認 |
| 戦闘中の憑依 | 「おまかせ」「攻撃優先」「仲間を守る」「逃げる」を選択。継承決闘は観察のみ |
| R / K / T（王都のみ） | [王家と継承候補](Evidence/Courts/RoyalFamily.png) / [魔王軍](Evidence/Courts/Army.png) / テイマーと相棒の世話・配属 |
| Space / 1・2・5・X | 一時停止と再開 / 1倍・2倍・5倍・10倍。等速で1日15分、1年12日。10倍速なら1年18分 |
| V / U / L | 音量・試聴 / 消音と解除 / ローカルAI |
| N / S / H | 新しい物語 / 保存・再開 / 手引き |
| Esc | 手前のメニューを閉じる。メニューを閉じた状態で押すと憑依を解除 |

## 城の暮らしと指揮

[周辺図](Evidence/Courts/Atlas.png)から、両城の軍議卓や竜の巣に直接移れます。物語01の開始直後に **M → 魔王城** を選ぶと[赤い玉座のザフィール](Evidence/Courts/DarkThrone.png)、物語17の冒頭には[青い玉座のエドガル](Evidence/Courts/RoyalThrone.png)を見られます。王家では兵士と住人の支持が王位継承に影響します。魔王が倒れると、テイマーの相棒を含む候補が決闘で次の魔王を決めます。

- **自動攻撃**　王国は **R**、魔王軍は **K** の右上で個別に切り替えます。両陣営とも **01〜06・11・13・14 は初期OFF**、**07〜10・12・15〜17 は初期ON** です。片方だけONにしてもその設定が続きます。ONの陣営は、軍議で兵力や食料を見て出撃を判断します。
- **帰還と停戦**　ONからOFFにすると、その陣営の出撃部隊は手動命令の分も含めて帰還します。交戦中なら決着を待ちます。相手がONなら直後とその後の等速15秒ごとに停戦を判定します。追撃が始まったら[「追撃を見る」](Evidence/Courts/Truce.png)で両部隊を追えます。
- **自分で指揮する**　国王か魔王に憑依し、**R / K → 軍議卓へ** で卓上の地図をクリックします。[軍議画面](Evidence/Courts/Strategy.png)で隊員、任務、地点、兵糧の割合を指定し、**命令を下す** を押します。OFFのままでも守備、配給、新たな手動命令は使えます。

[両城の遊び方と画面例](Evidence/Courts/README.md) ・ [王位継承と軍議の仕様](docs/SimSpec.md#城と軍議) ・ [停戦と追撃の条件](docs/SimSpec.md#自動攻撃を止めたとき)

## 仕様と記録の読み方

| 知りたいこと | 参照先 |
| --- | --- |
| 種族、能力、性格、8職の条件、夢、記憶 | [キャラクター](docs/SimSpec.md#キャラクター) |
| 食事、結婚、子育て、遺伝、住宅、家計、商品の価格 | [生活](docs/SimSpec.md#生活) |
| 冒険の仲間、戦術、帰還報酬、戦死、教会での蘇生 | [戦闘](docs/SimSpec.md#戦闘) |
| 城内、街道、ギルド、全景、王都と地方を含む全16町の違い | [エリア](docs/SimSpec.md#エリア) |
| 曲芸や大剣の動き、混雑時の立ち位置 | [モーション](Evidence/Motion/README.md) ・ [立ち位置の検証](Evidence/Spacing/README.md) |

**J** で年表を開き、「年・分野で探す」で各地の出来事を絞り込めます。出来事から関係者の人生記録や家系図へ進み、「世界年表で見る」で元の出来事に戻れます。離れた町の住人を調べるときは **B** で現地へ移ります。時刻と再生速度は保たれ、憑依は解除されます。

## 保存と再開

通常起動では前回の自動セーブから再開します。**S** の「旅の記録」から次の3枠を選べます。各枠は一つずつです。

| 枠 | 記録するタイミング | ファイル |
| --- | --- | --- |
| 手動セーブ | 「手動セーブに保存」を押したとき | `journey.json.gz` |
| 自動セーブ | 終了時と、時間を進めている間の実時間3分ごと | `last.json.gz` |
| 場面を切り替える前 | 別の物語を始めるとき、別の記録を読み込むとき | `before-switch.json.gz` |

- Unity の Mac アプリは `~/Library/Application Support/AstraChallenge/Lune/Lune/` に保存し、直前の記録をバックアップに残します。Editor はプロジェクトの会社名と製品名により場所が変わります。同じ場所を使う場合は上書きを避けるため片方ずつ起動してください。
- 以前のセーブで城の住人が未配置の物語には、初回の読み込み時に両城の住人が加わります。自動攻撃の設定がない場合は物語の初期値を使います。
- 開発用の Mac プレビューの保存先は `~/Library/Application Support/AstraChallenge/Lune/` です。Unity 版とは別で、記録の自動移行はありません。

## 音楽とローカルAI

**音楽**　町の昼・夜、冒険、戦闘の[オリジナル4曲](Evidence/Music/README.md)が、時刻とカメラに映る場面で切り替わります。**V** で[音量調整と試聴](Evidence/Music/Music.png)、**U** で消音と解除ができます。設定は全物語で共通です。時間を止めたり10倍速にしたりしても曲の速さは変わりません。

**ローカルAI**　起動時はオフです。**L** で[住人の考え方](Evidence/Unity/Local.png)を開いて有効にすると、観察中の町で初職、出産、帰還、蘇生などの転機に使います。人物を選んで夢の見直しを試すこともできます。[候補の選び方と待ち時間](docs/SimSpec.md#判断の流れ)

この機能を使うときは、同じ Mac で Ollama を起動し、`gpt-oss:20b` を利用できる状態にしてください。[接続処理](Lune/Assets/Scripts/World/Ollama.cs)でモデルの識別子を全桁照合します。接続先は `127.0.0.1:11434` の `/api/tags` と `/api/chat` です。モデルが異なる場合や応答がない場合は通常の判断で進みます。自動ダウンロードや外部サービスへの切替は行いません。

## 映像と配布物

以下は開発用の Mac に保存したファイルです。Git から取得したソースには含まれません。

| 内容 | フォルダ | ファイル名 |
| --- | --- | --- |
| 全景に引く20秒の操作例、玉座、停戦と追撃 | `Evidence/Courts` | `Overview.mp4`、`Thrones.mp4`、`Truce.mp4` |
| 軍議・孵化・手動指揮、養子縁組から即位 | `Evidence/Courts` | `Castle-Life.mp4`、`Royal-Legacy.mp4` |
| 曲芸と大剣の稽古 | `Evidence/Motion` | `Bard.mp4`、`Practice-Yard.mp4` |
| 噴水前で立ち止まる住人の改善前後 | `Evidence/Spacing` | `Fountain-Compare.mp4` |
| BGM付きのプレイ映像 | `Evidence/Music` | `Scene-Reel.mp4` |
| Mac アプリ、Unity プロジェクト、4曲のWAVとMP3 | `Builds` | `Lune-AppleSilicon.zip`、`Lune-Unity-Project.zip`、`Lune-Soundtrack.zip` |

## 開発と検証

確認環境は Apple M4 Pro、メモリ48 GB、macOS 27.3.1、Unity 6000.3.31f1、.NET SDK 10.0.405 です。下記のコマンドはリポジトリのルートで実行します。.NET のスクリプトは `.toolchain/dotnet`、または `PATH` 上の .NET 10 SDK を使います。Unity を標準の場所以外に入れた場合は、`UNITY_APP` に `Unity.app` の絶対パスを指定してください。

| 目的 | 主なソース |
| --- | --- |
| 時間、住人、経済、戦闘、エリア | [World](Lune/Assets/Scripts/World) |
| 建物、人体、装備のメッシュとモーション | [Art](Lune/Assets/Scripts/Art) |
| 操作、画面、保存・再開 | [Play](Lune/Assets/Scripts/Play) |
| Unity の描画と入力、Mac アプリの生成 | [Unity](Lune/Assets/Scripts/Unity) ・ [LuneBuild.cs](Lune/Assets/Editor/LuneBuild.cs) |
| 自動テスト、ビルド、パッケージ作成 | [Tests](Tests) ・ [Tools](Tools) |

### テストとビルド

```sh
./Tools/test.sh
./Tools/check-unity.sh
./Tools/build-unity.sh
./Tools/test-player.sh runtime
./Tools/package-unity.sh
```

1. **テスト**　`test.sh` は .NET でシミュレーションや描画用データを検証します。`check-unity.sh` はインストール済みの Unity のアセンブリを使い、C# のコンパイルを確認します。
2. **ビルド**　`build-unity.sh` は保存済みのプロジェクトを `Artifacts` に複製し、Editor の Play モード、Apple Silicon 向けビルド、署名、アプリの動作を確認します。交換前のアプリは作業先に `Previous.app` として残します。アプリが起動中なら、出力された別の保存先を確認してください。
3. **アプリの検証**　`test-player.sh runtime` は通常のセーブと別の場所で全17話の両城、全景、停戦、買い物、家族、蘇生、保存・復旧などを確認します。ログと画面は `Artifacts/Unity-check.…` に残ります。標準の対象は `Builds/Lune.app` です。別のアプリを使う場合は `LUNE_APP` に絶対パスを指定します。
4. **パッケージ作成**　`package-unity.sh` は現在のアプリと Unity プロジェクトを別々の ZIP にまとめ、展開後の内容を確認してから `Builds` を更新します。ソース変更後は先にビルドしてください。アプリはローカル用のアドホック署名付きで、配布用の署名と公証は行っていません。

[0.10.3 の検証記録](PROGRESS.md)では .NET の158,304件が通過しています。[全景のテスト](Tests/OverviewChecks.cs)は6種類の画面比率に対応し、Editor と ZIP 展開後の Mac アプリでも全17話のズームを確認しています。

<details>
<summary>機能別の検証と長期試験</summary>

| コマンド | 確認内容 |
| --- | --- |
| `./Tools/test.sh --courts` | 両城の移動、継承、軍議、守備、孵化、モーション、マウス操作 |
| `./Tools/test.sh --truce` | 停戦と追撃、保存・再開 |
| `./Tools/test.sh --story-raids` | 全17話で初期設定と自動攻撃ONの各1年 |
| `./Tools/test.sh --court-years 180 91623` | 王家と魔王軍の180年間 |
| `./Tools/test.sh --spacing 10800` | 物語05・07・10で停止中の住人の間隔を各1年測定 |
| `./Tools/test.sh --economy 12` | 家計の推移 |
| `./Tools/test-player.sh music` | BGMの切替、ループ、消音、再生速度 |
| `./Tools/test-player.sh bench` | 75体、400体、1,200体を固定の時間刻みで比較 |
| `./Tools/test-player.sh live` | 1,200体を10倍速で実時間185秒進め、3分後の自動セーブを確認 |
| `./Tools/test-player.sh local` | ローカルの Ollama から返答を1件採用できることを確認 |

次の例では16町を65年進め、保存・再開して180秒先まで結果を照合します。続く2行で、同じ記録を Mac アプリに読み込んで再現性と実時間での動作を確認します。出力先には毎回新しいフォルダ名を使います。

```sh
./Tools/test.sh --years 65 91623 1200 --checkpoint --output Artifacts/age65
./Tools/test-player.sh archive Artifacts/age65
./Tools/test-player.sh live Artifacts/age65
```

</details>

<details>
<summary>開発用の Mac プレビュー</summary>

[MacPreview](MacPreview) は共通の C# コードを Metal と AppKit で表示します。Apple Command Line Tools と .NET 10 SDK を使います。[アイコンの生成](Tools/icon.sh)には [Emblem.mm](Tools/Emblem.mm) を使います。

```sh
./Tools/preview.sh --scene Morning
./Tools/preview.sh --scene Morning --camera overview --out "$PWD/Artifacts/overview.png"
./Tools/package-preview.sh
```

</details>

[シミュレーション仕様](docs/SimSpec.md) ・ [企画時の開発プロンプト](docs/Astra6.3-game-prompt.md) ・ [開発記録](PROGRESS.md)

## 紹介動画

<iframe width="560" height="315" src="https://www.youtube.com/embed/Tri8iH-e7Jg?si=lNf5Ihyaa01os4SH" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube.com/embed/vm3Sn_WZPRg?si=p0TnEJtX9dVfGV5W" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe>

<iframe width="560" height="315" src="https://www.youtube.com/embed/CVzSkMYhJAA?si=aUT7nMngu8UZ_89H" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe>

[!['武具屋の店主がいない。戦士の冒険はどうなる？｜鐘の町リュネ ① 一本の鉄の剣']('docs/images/Thumbnails/01-Life.jpg')]('https://www.youtube.com/watch?v=Tri8iH-e7Jg')

[!['見守る？ 夢を託す？ 国王に憑依する？｜鐘の町リュネ ② 町の歩き方']('docs/images/Thumbnails/02-Play.jpg')]('https://www.youtube.com/watch?v=vm3Sn_WZPRg')

[!['もし、一匹の狼が次の魔王になったら？｜鐘の町リュネ ③ ふたつの王冠']('docs/images/Thumbnails/03-Crowns.jpg')]('https://www.youtube.com/watch?v=CVzSkMYhJAA')
