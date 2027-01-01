# 鐘の町リュネ

戦士レオンが武具店で剣を買い、旧友ミラを誘って石橋を渡ります。二人を追って森へ進むか、町に残って店主の一日を眺めるか。好きな住人に夢を託したり、魔王に憑依して軍を指揮したりできる、Apple Silicon Mac 向けの箱庭RPGです。

[![Mac版をダウンロード（Apple Silicon用ZIP）](docs/images/Download-Mac.svg)](https://github.com/KJMAN678/AstraChallenge/releases/latest/download/Lune-AppleSilicon.zip)

**Metal 版** ・ Apple Silicon / macOS 14 以上 ・ [公開済みのバージョン](https://github.com/KJMAN678/AstraChallenge/releases)

通常のプレイはオフラインで動きます。Unity と .NET の追加インストールは不要です。

[ビルドと配布](docs/MacRelease.md) ・ [遊び始める](#遊び始める) ・ [物語の選び方](#物語の選び方) ・ [戦闘と仕事のモーション](#戦闘と仕事のモーション) ・ [憑依して指示を出す](#憑依して指示を出す) ・ [仕入れと装備開発](#仕入れと装備開発) ・ [世界の異変](#世界の異変) ・ [操作早見表](#操作早見表) ・ [保存と再開](#保存と再開) ・ [シミュレーション仕様](docs/SimSpec.md) ・ [開発と検証](#開発と検証)

![リュネ城、鐘の広場、石橋、月白の地下回廊と黒曜城を収めたゲーム内の全景](Evidence/Exploration/World.png)

**町と城の屋根**　**O キー** または画面端の **屋根** ボタンで、町・王城・魔王城の屋根と手前の壁をまとめて切り替えられます。初回は屋根を表示します。屋根を隠すと、通りの向こうや宿の食卓、家族の寝床まで見渡せます。[同じ時刻の画面を見比べる](Evidence/Roofs/README.md)

**世界の異変**　全17話の世界に、地震、嵐、第三国の侵攻、疫病、伝説の勇者、赤い月が訪れます。**E** を押すと、いつもの物語をそのままに、[13通りの異変を試す](Evidence/WorldEvents/README.md)ことができます。

**会話と冒険**　レオンの頭上に剣、店主リラの頭上に金貨。住人を選択しなくても、絵だけの吹き出しで会話を追えます。**N → 06 月白の地下回廊** で **F** を押してレオンに憑依すると、彼が魔法使いのミラを誘い、地下書庫から吊り橋を渡って宝物庫を目指す様子を見届けられます。[会話と地下探索の見どころ](Evidence/Exploration/README.md)

| 武具店の会話 | 地下回廊の全景 | 守り狼の奥の宝箱 |
| --- | --- | --- |
| ![剣を選ぶレオン](Evidence/Exploration/Conversation.png) | ![行きは吊り橋、帰りは石橋](Evidence/Exploration/MoonHalls.png) | ![金貨と宝箱の吹き出し](Evidence/Exploration/Treasure.png) |

## 遊び始める

### ダウンロードして遊ぶ

1. ページ上部のボタン、または [GitHub Releases](https://github.com/KJMAN678/AstraChallenge/releases) の **Assets** から **Lune-AppleSilicon.zip** を入手します。
2. ZIP をダブルクリックして展開し、`Lune.app` を「アプリケーション」などに移して開きます。
3. 初回は Metal 版専用の新しい世界が始まります。Unity 版で遊んだ記録はそのまま残ります。

### ソースからビルドする

Apple Silicon 搭載の Mac に Command Line Tools for Xcode と .NET 10 SDK を用意し、リポジトリのルートで実行します。初回の依存パッケージの取得にはインターネット接続が必要です。

```sh
./Tools/build-mac.sh
open Builds/Lune.app
```

共通テスト、Metal 描画、音声、署名、起動の検証が済むと、`Builds/Lune.app` が更新されます。遊んでいる間は開いているアプリを維持し、別の場所に新版を作成します。[ビルドと配布の手順](docs/MacRelease.md)

### 最初の3分

1. 「01 鐘の広場」で **F** を押すとレオンに憑依し、カメラがついていきます。そのまま見守ると、約7秒で80Gの鉄の剣を買い、装備してミラを誘います。**J** で売買や旅立ちの記録を読めます。
2. ホイールで引くと、二人が渡る石橋と両城が一画面に収まります。左ドラッグでカメラを離しても、**F** でレオンの位置に戻れます。**Esc** で憑依を解除します。
3. **O** で屋根を隠し、**M → 王城** または **魔王城** で中庭と部屋を眺めます。憑依中は地名を選んでから **現地を見る** を押してください。**C** で広場に戻ります。
4. 別の人を右クリックして **憑依** を選ぶと、操作する相手が替わります。新しい物語は **N** から。残したい世界は切替前に **S → 手動セーブに保存** で記録してください。

| [鐘の広場](Evidence/Unity/Plaza.png) | [リュネ城の中庭](Evidence/Courts/Palace.png) | [黒曜城の魔物たち](Evidence/Courts/Fort.png) |
| --- | --- | --- |
| ![噴水と武具店](Evidence/Unity/Plaza.png) | ![中庭を囲む王城](Evidence/Courts/Palace.png) | ![黒曜城と竜の巣](Evidence/Courts/Fort.png) |

## 物語の選び方

[物語選択画面](Evidence/Courts/Stories.png)の17本は、同じ世界の仕組みを異なる初期条件で遊べます。人数と自動攻撃の初期値は[物語一覧](docs/SimSpec.md#物語一覧)にまとめました。

| 見たいもの | おすすめの物語と操作 |
| --- | --- |
| 買い物と暮らし | **01〜04** で店主の外出、予算不足、売り切れを比較。**05 十五人の暮らし** では住人を選び、**I** で仕事と欲求、**G** で[家計](Evidence/Districts/Purse.png)を確認 |
| 冒険と戦闘 | **06 月白の地下回廊** で **F**。森と遺跡を抜け、[地下書庫](Evidence/Exploration/Books.png)から宝物庫、水晶の洞窟を巡って帰還。**M → 地下回廊** で全体、**M → 宝物庫** で宝箱の近くへ。憑依中は **現地を見る** を選択 |
| 進軍と魔王交代 | **07 リュネ王国** で王国と魔王軍の判断を比較。**08 黒曜の継承戦** で **K** を開き、次の魔王を決める[決闘](Evidence/Unity/Crown.png)を観察 |
| 地方と交易 | **09 王都と五つの町** は400体、**10 星渡りの大陸** は1,200体で開始。**B** で[広域図](Evidence/Unity/Atlas.png)を開き、港町ベルナや「交易の記録」へ |
| 出生と蘇生 | **11 小さな手** でエルナの **I → 家系図** から[3世代](Evidence/Unity/Tree.png)を確認。**12 教会の灯** でレオンに憑依し、[青い担架](Evidence/Unity/Chapel.png)を選んでアランの蘇生に不足する21Gを援助 |
| 職業ごとの動き | **13 噴水前の三つの輪** でロッコの[高投げ](Evidence/Motion/HighToss.png)とお辞儀を観察。**14 大剣の稽古** ではレオンが稽古場の大剣で[二打](Evidence/Motion/CrownCut.png)を放ちます |
| ふたつの城 | 屋根を非表示にしてから物語を開始。**15 王女と軍議卓** で[近衛隊長の報告](Evidence/Courts/Council.png)を聞く王女、**16 黒曜城の初鳴き** で[親に寄り添う幼竜](Evidence/Courts/Nuzzle.png)を見られます |
| 王位継承 | **17 王家を継ぐ子** で **R**。老王が[ノエルを養子に迎え](Evidence/Courts/Legacy.png)、合議を経て約1分後にノエルが即位します。屋根を隠し、戴冠式のしらせをクリックすると参列者の敬礼や拍手が見られます |

**13・14** の演技や稽古は、ほかの物語でも遊び人や戦士に憑依し、**A → 本職の仕事をする** で頼めます。**M → 稽古場** で[人形と剣架](Evidence/Motion/Yard.png)を見渡せます。憑依中の戦士なら、空いている人形を直接クリックして稽古を頼めます。

町の変化を見るなら、**X** で10倍速にしてみてください。同じ広場でも[夕暮れ](Evidence/Unity/Evening.png)や[雪の朝](Evidence/Unity/Snow.png)で違った表情を見せます。

## 戦闘と仕事のモーション

**N → 06 月白の地下回廊 → F** でレオンを追ってください。森では狼の爪を受けて身を引き、地下の入口では高く跳び上がって剣を振り下ろします。魔法使いのミラが杖を構えたら、足元に浮かぶ印と杖先の光が合図です。

| レオンの跳び斬り | ミラの氷の槍 | ブルーノの鍛冶 |
| --- | --- | --- |
| ![空中から金色の弧を描いて斬り下ろすレオン](Evidence/Motion/JumpCut.png) | ![宝物庫の手前で水色の結晶が弾ける](Evidence/Motion/IceLance.png) | ![熱した鉄を火ばさみで支え、槌で打つ鍛冶屋](Evidence/Motion/Forge.png) |

新しい物語を**等速**で始めて、操作せずに観察したときの目安です。町と城は **O** で屋根を隠し、**M** で行き先を選んでからホイールで寄ると、手元まで見られます。

| 物語 | 開始から | 見どころ |
| --- | --- | --- |
| 01 | 約5〜7秒 | **武具店**でレオンが剣をのぞき込み、店主リラが金貨を受け取って一礼します |
| 01 | 約12秒から | **王城**の訓練場で兵士が剣を抜き、踏み込んで斜めに斬り、切り返します。的がしなって木片が飛び、最後は剣を鞘に戻します |
| 06 | 約17秒 | **ギルド**でニノが魔導書をめくり、空中に印を描きます |
| 06 | 約34秒 | **鍛冶場**でブルーノが鉄を二度軽く打ち、大きく振りかぶって仕上げます |
| 06 | 約35秒、51秒、74秒 | **F** でレオンを追うと、順に森の斬り合い、地下入口の跳び斬り、宝物庫前の氷の槍が見られます |
| 06 | 約50秒 | **教会**で神父が手を合わせ、深く頭を下げてから両手を広げます |
| 17 | 約1分23秒から | **王城の玉座の間**でノエルが王冠を掲げます。兵士の敬礼や家族の拍手に、手を振って応えます |

| 王城での稽古 | 玉座の間の戴冠式 |
| --- | --- |
| ![踏み込んで的を斬る近衛隊長](Evidence/Motion/CastleDrill.png) | ![王冠を戴き、参列者に手を振る新国王](Evidence/Motion/Coronation.png) |

モーションはこのソースからビルドした Metal 版で確認できます。公開済みの ZIP の内容は[各リリース](https://github.com/KJMAN678/AstraChallenge/releases)で確認してください。[戦闘の動きと命中判定](docs/SimSpec.md#戦闘モーション) ・ [職業ごとの動作](docs/SimSpec.md#仕事のモーション)

## 憑依して指示を出す

**右クリック → 憑依** で、カメラの追従と行動の指示をまとめて開始します。住人は指示が届くまで自分の仕事や冒険を続け、指示を終えると自分で次の行動を決めます。しばらく眺めたいときも同じ操作です。

| 左クリックするもの | できること |
| --- | --- |
| 地面、周辺図の空き地 | 行ける場所まで本人が歩きます。遠くの場所は **M** で周辺図を開くと便利です |
| [別の人や魔物](Evidence/Motion/PersonActions.png) | そばへ行く、話しかける、人物詳細を見る。店主には買い物、病人には条件が合えば看病を選べます |
| [周辺図の地名](Evidence/Motion/MapActions.png)、店、道具 | 店を選んで買う、金床で装備を開発する、的で稽古するなど、本人と場所に合った指示が並びます。地名の **現地を見る** はカメラだけを移動します |
| 本人 | **A** と同じ行動一覧。食事や睡眠、本職の仕事、買い物などを選べます |
| 交戦中の敵や味方 | 同じ戦闘の敵には **優先して攻撃する**、味方には **この仲間を守る**。画面下の **おまかせ** で個別指定を外します |

部隊行動中や救助中は単独で移動できません。地図や行動一覧をゆっくり見るなら **Space** で一時停止してください。**Esc** は開いたメニューから順に閉じ、最後に憑依を解除します。

## 仕入れと装備開発

**05 十五人の暮らし** で、リラの店とブルーノの工房を行き来してみてください。**P** で住人を探し、**憑依 → A** でそれぞれの仕事を選べます。

1. **店主リラ → [商品の仕入れ](Evidence/Motion/Stockroom.png)** で、商品と数量を選びます。地元の工房に在庫があれば即納、町外への発注は通常1日後に届きます。支払いは家計からです。
2. **鍛冶屋ブルーノ → [装備の開発](Evidence/Motion/Workshop.png)** で、鋼の剣、鋼の胸当て、月白の剣、月白の鎧を作れます。最初の一品には2〜3工程が必要です。開発後は同じ品を1工程で作れます。
3. **リラ → 商品の仕入れ → 開発装備へ** で工房の完成品を買い付けます。冒険者は店主や店先をクリックして買い物を選び、**開発装備へ** で商品を確認できます。

初めて試すなら、物語05の開始直後にブルーノへ**鋼の剣**を頼むと、初期資金で完成まで進められます。等速で約1分半、材料費は12Gずつ2回です。完成後にリラが70Gで仕入れると、客の **A → 買い物に行く → 開発装備へ** に鋼の剣が並びます。売値の目安は118Gです。

住人も自分で開発や仕入れを進めるため、完成品がすでに別の店へ渡っていることがあります。[材料費・仕入れ値・装備の効果](docs/SimSpec.md#装備の開発と販売)

## 世界の異変

ふだんの物語では、全地域と6種類を合わせて**平均で年に1回**、どこかで異変が起きます。等速なら約3時間、10倍速なら約18分に1回が目安です。絵付きの知らせが出ても、再生速度と視点は変わりません。知らせの **現地を見る** を押すと、被災した町や旅立つ勇者のもとへ移動します。見逃したときは **J → 年・分野で探す → 異変** で記録をたどれます。広域の年表が開く物語では直接 **異変** を選べます。

| 広場へ避難する住人 | 石橋で公国軍を迎え撃つ兵士 | 赤い月の下の黒曜城 |
| --- | --- | --- |
| ![地震の直後](Evidence/WorldEvents/Quake.png) | ![第三国の侵攻](Evidence/WorldEvents/Bridge.png) | ![一晩だけ魔力が高まる](Evidence/WorldEvents/Moon.png) |

### すぐ試すには

1. **E** または **N → 異変を試す** で[試遊画面](Evidence/WorldEvents/Menu.png)を開きます。地震と嵐は規模を、第三国の侵攻は攻め込まれる城を、伝説の勇者は物語の始まり方を選べます。
2. 画面下で被害や看病の人数、部隊の戦況などを確認できます。**現地を見る** で見どころに戻り、**別の異変** で同じ場面のやり直しや別の試遊ができます。
3. **元の世界へ** で、中断した時刻・視点・憑依先・速度に戻ります。試遊のあいだは元の物語が止まり、試遊の結果は通常の3つのセーブ枠に残りません。試遊中にアプリを終了した場合は元の物語を自動保存します。

[異変ごとの見どころ](Evidence/WorldEvents/README.md) ・ [発生条件と影響](docs/SimSpec.md#世界の異変)

## 操作早見表

画面端にポインターを約0.25秒置くと操作パネルが現れます。軍議の指示画面と異変の選択画面を開くと時間が止まります。ほかのメニューをゆっくり読むときは **Space** で一時停止してください。

| 操作 | できること |
| --- | --- |
| 左クリック / 左ドラッグ / ホイール | 人物の選択・憑依先への指示 / 憑依を保ってカメラを移動 / 固定角度で拡大・縮小 |
| 右クリック / Control ＋ クリック | 選んだ人物や魔物の円形メニューを開く |
| **O**（英字）/ 画面端の **屋根** | [町と両城の屋根と手前の壁](Evidence/Roofs/README.md)を表示・非表示。ひさしや露店の天幕は残る |
| C / F / P | 広場へ戻る / 選択中の人物に憑依、または憑依中の本人に戻る / 住人名簿を開く |
| M / B | [周辺図](Evidence/Motion/MapActions.png)で地名・移動先を選ぶ / 複数の町がある物語で広域図と交易を開く |
| I / G / J | 人物詳細・職歴・家系図 / 家計簿 / [年表](Evidence/Lands/Almanac.png)と人生記録 |
| 憑依中の A / 左クリック | 本人の行動一覧 / [人・物・地面に応じた指示](#憑依して指示を出す) |
| 戦闘中の憑依 | 「おまかせ」「攻撃優先」「仲間を守る」「逃げる」。敵や味方の個別指定も可能。継承決闘は観察のみ |
| R / K / T（王都のみ） | [王家と継承候補](Evidence/Courts/RoyalFamily.png) / [魔王軍](Evidence/Courts/Army.png) / テイマーと相棒の世話・配属 |
| Space / 1・2・5・X | 一時停止と再開 / 1倍・2倍・5倍・10倍。等速で1日15分、1年12日。10倍速なら1年18分 |
| V / U / L | 音量・試聴 / 消音と解除 / ローカルAI |
| E | [異変の試遊](#すぐ試すには)を開く。試遊中はここから元の世界にも戻れる |
| N / S / H | 新しい物語 / 保存・再開 / 手引き |
| Esc | 手前のメニューを閉じる。メニューを閉じた状態で押すと憑依を解除 |

## 城の暮らしと指揮

屋根を隠すと、[周辺図](Evidence/Exploration/Map.png)から両城の軍議卓や竜の巣に直接移れます。物語01の開始直後に **M → 魔王城** を選ぶと[赤い玉座のザフィール](Evidence/Courts/DarkThrone.png)、物語17の冒頭には[青い玉座のエドガル](Evidence/Courts/RoyalThrone.png)を見られます。王家では兵士と住人の支持が王位継承に影響します。新国王が即位すると、玉座の間で約12秒の[戴冠式](docs/SimSpec.md#戴冠式)を開きます。魔王が倒れると、テイマーの相棒を含む候補が決闘で次の魔王を決めます。

- **自動攻撃**　王国は **R**、魔王軍は **K** の右上で個別に切り替えます。両陣営とも **01〜06・11・13・14 は初期OFF**、**07〜10・12・15〜17 は初期ON** です。片方だけONにしてもその設定が続きます。ONの陣営は、軍議で兵力や食料を見て出撃を判断します。
- **第三国からの防衛**　両城の自動攻撃がOFFでも、ノルド公国は独自に進軍します。狙われた側は動ける兵を迎撃に向かわせます。両城の自動攻撃の設定はそのままです。
- **帰還と停戦**　ONからOFFにすると、その陣営の出撃部隊は手動命令の分も含めて帰還します。交戦中なら決着を待ちます。相手がONなら直後とその後の等速15秒ごとに停戦を判定します。追撃が始まったら[「追撃を見る」](Evidence/Courts/Truce.png)で両部隊を追えます。
- **自分で指揮する**　屋根を隠して国王か魔王に憑依し、**R / K → 軍議卓へ** で卓上の地図をクリックします。[軍議画面](Evidence/Courts/Strategy.png)で隊員、任務、地点、兵糧の割合を指定し、**命令を下す** を押します。憑依中は **M → 自軍の軍議卓 → 軍議卓を開く** でも指示画面を開けます。OFFのままでも守備、配給、新たな手動命令は使えます。

[両城の遊び方と画面例](Evidence/Courts/README.md) ・ [王位継承と軍議の仕様](docs/SimSpec.md#城と軍議) ・ [停戦と追撃の条件](docs/SimSpec.md#自動攻撃を止めたとき)

## 仕様と記録の読み方

| 知りたいこと | 参照先 |
| --- | --- |
| 種族、能力、性格、基本8職と特別職「勇者」の条件、夢、記憶 | [キャラクター](docs/SimSpec.md#キャラクター) |
| 会話のアイコン、食事、結婚、子育て、遺伝、住宅、家計、商品の価格 | [生活](docs/SimSpec.md#生活) |
| 憑依中のクリック操作、仕入れと装備の開発 | [憑依中の指示](docs/SimSpec.md#憑依中の指示) ・ [装備の開発と販売](docs/SimSpec.md#装備の開発と販売) |
| 冒険の仲間、戦術、帰還報酬、戦死、教会での蘇生 | [戦闘](docs/SimSpec.md#戦闘) |
| 城内、街道、ギルド、全景、王都と地方を含む全16町の違い | [エリア](docs/SimSpec.md#エリア) |
| 斬撃、魔法、仕事、曲芸、大剣の稽古、混雑時の立ち位置 | [戦闘と仕事](#戦闘と仕事のモーション) ・ [曲芸と大剣](Evidence/Motion/README.md) ・ [立ち位置の検証](Evidence/Spacing/README.md) |

**J** で年表を開き、「年・分野で探す」で各地の出来事を絞り込めます。出来事から関係者の人生記録や家系図へ進み、「世界年表で見る」で元の出来事に戻れます。離れた町の住人を調べるときは **B** で現地へ移ります。時刻と再生速度は保たれ、憑依は解除されます。

## 保存と再開

通常起動では前回の自動セーブから再開します。**S** の「旅の記録」から次の3枠を選べます。各枠は一つずつです。

| 枠 | 記録するタイミング | ファイル |
| --- | --- | --- |
| 手動セーブ | 「手動セーブに保存」を押したとき | `journey.json.gz` |
| 自動セーブ | 終了時と、時間を進めている間の実時間3分ごと | `last.json.gz` |
| 場面を切り替える前 | 別の物語を始めるとき、別の記録を読み込むとき | `before-switch.json.gz` |

- Metal 版は `~/Library/Application Support/AstraChallenge/LuneMetal/` に保存します。Finder で **⌘⇧G** を押してこのパスを入力すると開けます。
- `roofs.txt` に屋根の表示、`music.txt` に音量と消音の設定を記録します。全物語と全地域で共通です。古いセーブを開いても最後に選んだ設定を使います。
- Unity 版の保存先は `~/Library/Application Support/AstraChallenge/Lune/Lune/`、旧プレビュー版は `~/Library/Application Support/AstraChallenge/Lune/` です。自動移行は行いません。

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
| 戦闘と仕事の変更前後を並べた比較映像（無音・各7場面） | `Evidence/Motion` | `Combat-Compare.mp4`、`Work-Compare.mp4` |
| 王城の稽古の変更前後、二打の1/4倍速再生、納刀（無音） | `Evidence/Motion` | `Castle-Drill-Compare.mp4` |
| 物語01の兵士の稽古と物語17の戴冠式（等速・固定カメラ・無音） | `Evidence/Motion` | `Story01-Drill.mp4`、`Story17-Coronation.mp4` |
| 王城での稽古と戴冠式の動作確認（撮影用の配置、無音） | `Evidence/Motion` | `Castle-Drill.mp4`、`Coronation.mp4` |
| 曲芸と大剣の稽古 | `Evidence/Motion` | `Bard.mp4`、`Practice-Yard.mp4` |
| 噴水前で立ち止まる住人の改善前後 | `Evidence/Spacing` | `Fountain-Compare.mp4` |
| BGM付きのプレイ映像 | `Evidence/Music` | `Scene-Reel.mp4` |
| 検証済みの Metal 版、4曲のWAVとMP3 | `Builds` | `Lune.app`、`Lune-Soundtrack.zip` |
| 公開後に再取得した ZIP | `Builds/Releases/v0.13.x` | `Lune-AppleSilicon.zip` |
| Unity 版のアプリとプロジェクト | `Builds/Unity` | `Lune.app`、`Lune-AppleSilicon.zip`、`Lune-Unity-Project.zip` |

## 開発と検証

確認環境は Apple M4 Pro、メモリ48 GB、macOS 27.3.1、.NET SDK 10.0.405 です。スクリプトは `.toolchain/dotnet` または `PATH` 上の .NET 10 SDK を使います。通常の開発は Apple の Command Line Tools と .NET SDK で行えます。

| 目的 | 主なソース |
| --- | --- |
| 時間、住人、経済、戦闘、エリア | [World](Lune/Assets/Scripts/World) |
| 建物、人体、装備のメッシュとモーション | [Art](Lune/Assets/Scripts/Art) ・ [戦闘姿勢](Lune/Assets/Scripts/Art/BattlePose.cs) ・ [光の演出](Lune/Assets/Scripts/Art/Sparks.cs) ・ [仕事の手つき](Lune/Assets/Scripts/Art/WorkPose.cs) |
| 操作、画面、保存・再開 | [Play](Lune/Assets/Scripts/Play) |
| Metal の描画、AppKit の入力、AVAudioEngine の再生 | [MacPreview](MacPreview) ・ [アプリの作成](Tools/mac_build.py) |
| 保管用の Unity 版 | [Unity](Lune/Assets/Scripts/Unity) ・ [LuneBuild.cs](Lune/Assets/Editor/LuneBuild.cs) |
| 自動テスト、ビルド、パッケージ作成 | [Tests](Tests) ・ [Tools](Tools) |

### テストとビルド

```sh
./Tools/build-mac.sh
./Tools/build-mac.sh --verify Builds/Lune.app
/usr/bin/python3 -B Tests/test_mac_release.py
```

- [ビルド](Tools/build-mac.sh) はゲームの入力ファイルを比較します。変更がなければ既存アプリの署名を確認して再ビルドを省略します。常に作り直す場合は `--force` を付けます。
- [Metal 版の検証](MacPreview/MacChecks.cs) では全17話、両城、屋根、異変の試遊、保存と再開、4曲のループと消音を調べます。`--verify` はアプリの同梱ランタイムでこれらを実行し、Metal の画像出力とウィンドウ起動も確認します。
- [配布処理のテスト](Tests/test_mac_release.py) は一時リポジトリと模擬サービスを使います。GitHub の公開版や Apple の公証履歴には影響しません。

### GitHub Releases への配布

配布元の Mac でだけ [初回設定](docs/MacRelease.md#配布元のmacの初回設定) を行います。設定後、この Mac から `origin/main` へゲームの変更を push すると、対象コミットを隔離してビルドし、Developer ID 署名、Apple 公証、展開と起動の検証を経て ZIP を公開します。最初のタグは `v0.13.0` です。

```sh
./Tools/release-mac.sh status
./Tools/release-mac.sh wait HEAD
```

文書だけの更新は公開を省略します。失敗しても以前のリリースは残ります。再試行、認証、設定解除については [Mac 版のビルドと配布](docs/MacRelease.md) を参照してください。

[開発記録](PROGRESS.md)には屋根表示、全17話の異変、試遊のセーブ保護、長期試験、Unity での確認結果を載せています。`--events` で[世界の異変](Tests/EventChecks.cs)、`--exploration` で[会話と地下探索](Tests/ExplorationChecks.cs)を個別に確認できます。

<details>
<summary>機能別の検証と長期試験</summary>

| コマンド | 確認内容 |
| --- | --- |
| `./Tools/test.sh --motion` | [戦闘と仕事のモーション](Tests/MotionChecks.cs)、剣と槌の握り、着地、命中と中断、停止・再開、描画の有無による結果の比較 |
| `./Tools/test.sh --coronation` | [戴冠式](Tests/PalaceActionChecks.cs)、物語17、敬礼と拍手、式の途中の保存・再開と中断 |
| `./Tools/test.sh --craft` | [仕入れと装備開発](Tests/EnterpriseChecks.cs)、家計、在庫、戦闘の効果、旧セーブの移行 |
| `./Tools/test.sh --commands` | [憑依とクリック操作](Tests/TargetChecks.cs)、地図、看病、店指定、寄り道後の合流、個別の攻撃と護衛、[旧セーブの再開](Tests/ArchiveChecks.cs) |
| `./Tools/test.sh --roofs` | [屋根の切り替え](Tests/RoofChecks.cs)、設定の保持、混雑した宿での描画位置と人物の選択 |
| `./Tools/test.sh --courts` | 両城の移動、継承、軍議、守備、孵化、モーション、マウス操作 |
| `./Tools/test.sh --truce` | 停戦と追撃、保存・再開 |
| `./Tools/test.sh --story-raids` | 全17話で初期設定と自動攻撃ONの各1年 |
| `./Tools/test.sh --court-years 180 91623` | 王家と魔王軍の180年間 |
| `./Tools/test.sh --spacing 10800` | 物語05・07・10で停止中の住人の間隔を各1年測定 |
| `./Tools/test.sh --economy 12` | 家計の推移 |
| `Builds/Lune.app/Contents/MacOS/Lune --check music` | AVAudioEngine、4曲のループ、再開、音量と消音 |
| `Builds/Lune.app/Contents/MacOS/Lune --check output` | 実際のオーディオ出力を消音して再生位置を確認 |
| `Builds/Lune.app/Contents/MacOS/Lune --scene Continent --bench 180 --rate 10` | 1,200体で始まる物語を10倍速で計測 |

16町を65年進め、保存・再開後の180秒分を照合する例です。出力先には毎回新しいフォルダ名を使います。

```sh
./Tools/test.sh --years 65 91623 1200 --checkpoint --output Artifacts/age65
```

</details>

<details>
<summary>保管している Unity 版</summary>

[Unity プロジェクト](Lune) は Unity 6000.3.31f1 用です。Unity Hub に `Lune` を追加し、[Lune.unity](Lune/Assets/Scenes/Lune.unity) を開いて再生できます。Unity 版専用の作業を行う場合に次のコマンドを使います。

```sh
./Tools/check-unity.sh
./Tools/build-unity.sh
./Tools/test-player.sh runtime
./Tools/package-unity.sh
```

Unity の出力先は `Builds/Unity/` です。Editor のメニュー **Lune → Build macOS** でも同じ場所を使います。`UNITY_APP` で Editor の場所、`LUNE_APP` で検証する Unity アプリを変更できます。Unity のアプリとセーブを保管したまま Metal 版を開発できます。

</details>

<details>
<summary>アプリを組み立てずに描画を確認する</summary>

[MacPreview](MacPreview) は共通の C# コードを Metal と AppKit で表示します。Apple Command Line Tools と .NET 10 SDK を使います。[アイコンの生成](Tools/icon.sh)には [Emblem.mm](Tools/Emblem.mm) を使います。

```sh
./Tools/preview.sh --scene Morning
./Tools/preview.sh --scene Morning --camera overview --out "$PWD/Artifacts/overview.png"
```

</details>

[シミュレーション仕様](docs/SimSpec.md) ・ [企画時の開発プロンプト](docs/Astra6.3-game-prompt.md) ・ [開発記録](PROGRESS.md)

## 紹介動画(YouTube)

<a href="https://www.youtube.com/watch?v=Tri8iH-e7Jg"><img src="./docs/images/Thumbnails/01-Life.jpg" alt="武具屋の店主がいない。戦士の冒険はどうなる？｜鐘の町リュネ ① 一本の鉄の剣" width=600px></a>

<a href="https://www.youtube.com/watch?v=vm3Sn_WZPRg"><img src="./docs/images/Thumbnails/02-Play.jpg" alt="見守る？ 夢を託す？ 国王に憑依する？｜鐘の町リュネ ② 町の歩き方" width=600px></a>

<a href="https://www.youtube.com/watch?v=CVzSkMYhJAA"><img src="./docs/images/Thumbnails/03-Crowns.jpg" alt="もし、一匹の狼が次の魔王になったら？｜鐘の町リュネ ③ ふたつの王冠" width=600px></a>
