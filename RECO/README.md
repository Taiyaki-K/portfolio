# RECO
**インタラクティブアドベンチャー**

| 項目 | 内容 |
| --- | --- |
| **制作時期** | 2026年1月 ～ 2026年5月（大学1～2年次）/ **開発途中** |
| **開発体制** | **個人制作** |
| **担当領域** | 企画・プログラミング・ゲーム内実装の全般（※） |
| **開発環境** | Unity 6000.3.10f1, C# |
| **主な使用技術** | UniTask, R3, VContainer, MessagePipe, YarnSpinner |
| **動画URL** | [YouTubeでプレイ動画を見る](https://youtu.be/4ZVjvhLdwCA) |
| **プレイURL** | 鋭意制作中 |

※企画・プログラミング・キャラクター素材等は自作し、背景や開発ツールには**Odin Inspector**など市販アセットを活用して開発効率を高めています。

## 作品概要
私が最も好きなゲームジャンルであるアドベンチャーゲームで、「こういうシステムやゲーム性があればいいのに！」と感じていたことを実現しようとしている作品です。プレイヤーの選択によって物語に影響を与えるという「インタラクティブ性」をコンセプトにしています。

**現時点（2026/05）の作品の完成度はシステムが30%程度です。**（シナリオやその他デザイン作業除く）

## アピールポイント
### 1. クリーンアーキテクチャを基にした実装
本プロジェクトは **Domain/Presentation/Infrastructure** の三層に各クラスを配置し、ロジック部分とシーン部分を切り離しています。

#### この構成にした理由
1. 素材やUIの配置が決まっていなくても**仮素材で開発を進めやすい**
2. 後々の**機能拡張に対応しやすい**
3. 責務が減ることで、**依存の理由がわかりやすくなる**

### 2. モジュールを意識した実装
本プロジェクトはScripts直下のフォルダ別に名前空間を設定しています。番号の規則として、`00_Core`などの数字が小さいものを基盤とし、**十の位の数字が大きい上位レイヤーから、小さい下位レイヤーへの依存のみ許可**しています。
* **許可：** 十の位が**高い**フォルダから**低い**フォルダへの依存は可能（例：31のフォルダから24のフォルダへのアクセスはOK）。
* **禁止：** 十の位が**同じ**フォルダどうしの依存は禁止（例：22のフォルダから21のフォルダへのアクセスはNG）。
* **禁止：** 十の位が**低い**フォルダから**高い**フォルダへの依存は禁止（例：20のフォルダから30のフォルダへのアクセスはNG）。

こうすることでモジュールの循環依存を防いでいます。また、モジュールの汎用性、使いまわしも意識しています。一例として、**当初Playerモジュール内にあったロジックをNPCにも使いまわせるよう、Characterモジュールに切り出すリファクタリング**をしました。  
また、Installerを各モジュールごとに用意して、LifetimeScopeに登録しています。これにより、DI登録がわかりやすく、修正しやすくなっています。

### 3. 徹底した寿命管理
本プロジェクトでは`IDisposable`, `Cancellation`について以下の規約を課しています。
- `IDisposable`を継承しているクラスはフィールド初期化をせず、`ctor`か`Awake`で初期化して、`DisposableBag`または`this`に`AddTo()`する。
- `private readonly CancellationTokenSource _disposeCts;`でクラスの寿命によるキャンセル処理を統一させる。コンストラクタで初期化して、自作した拡張クラスの`AddToWithCancel()`を用いて`DisposableBag`または`this`に登録する。（[拡張クラスのスクリプト](./Scripts/00_Core/Extensions/CtsExtensions.cs)）

これにより、いつシーンがロードされてもエラーを吐きません。

## 見ていただきたい実装
### エディタ拡張
[LevelDesignDashboard](./Scripts/90_DevTools/Editor/Dashboard/)

**Odin Inspector**を利用して、レベルデザインにかかわる部分を一つのウィンドウに集約させました。

![alt text](Images/Dashboard_ProjectOverview.png)
![alt text](Images/Dashboard_Flag.png)
![alt text](Images/Dashboard_FieldSpawnOverview.png)

### NPCの居場所
[NPCPlacementModel](./Scripts/41_NPC/NPCPlacement/2_Domain/NPCPlacementModel.cs)  
[NPCPlacementCalculator](./Scripts/41_NPC/NPCPlacement/2_Domain/NPCPlacementCalculator.cs)

NPCが配置される場所を、「イベント時のYarnスクリプト（シナリオを書くスクリプト）からの上書き」と「通常時のシステムからの計算」の二つに対応させています。前者がLayer1、後者がLayer2,3に当たります。これにより、柔軟なストーリー展開を可能にします。

### 条件判定
[30_Condition](./Scripts/30_Condition/2_Domain/)

条件の設定に抽象クラスを利用しています。**今後、条件になりえるパラメーターが増えたとしても条件を利用しているクラス（FieldObjectConditionなど）を書き換える必要がありません。**

![alt text](Images/ClassDiagram_Condition.png)

### LifetimeScope
[MainGameSceneScope](./Scripts/80_MainGameApp/MainGameSceneScope.cs)

現在存在するほとんどすべてのInstallerを持っており、DIの登録を行っています。

## その他ファイルについて
[coding-policy.md](coding-policy.md)  
AIに読み込ませている、制作のポリシーとコーディング規約です。ポリシーにおいては、**オーバーエンジニアリングにならず、将来の拡張に困らない設計**を目指しています。コーディング規約では、先述の破棄のパターンや依存のルールなどの重要なものから、スクリプトの見栄えの一貫性を保つために定めた、あまり重要ではないものまでさまざまあります。チーム制作ではこの規約を全てそのまま適用するつもりはありません。

[RECO_ClassDiagram.drawio.svg](RECO_ClassDiagram.drawio.svg)  
プロジェクト全体のクラス関係を網羅したクラス図（2026/04時点のもの）です。開発初期は全体を1ページにまとめていましたが、プロジェクトの肥大化に伴い管理が困難になったため、現在はモジュールごとにページを分割して管理する運用へと移行しました。目標としていることは**忘れたときに見れば大体のクラスの関係がわかる**ということです。  
下のスクショは、ページ分割後のイメージです。下のタブからモジュールを切り替えられます。
![alt text](Images/ClassDiagram_MenuUseCase.png)

[Prologue.yarn](Prologue.yarn)  
物語のスクリプトのサンプルです。<<>>内の関数は、[50_Director](./Scripts/50_Director/)ディレクトリで定義した関数を呼んでいます。