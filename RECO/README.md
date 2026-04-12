# RECO
**インタラクティブアドベンチャー**

| 項目 | 内容 |
| --- | --- |
| **制作時期** | 2026年1月 ～ 2026年3月（大学1年次）/ **開発途中** |
| **プレイURL**| 鋭意制作中（READMEの最下部に動画あり） |
| **開発体制** | 個人制作 |
| **担当領域** | 企画・プログラミング・ゲーム内実装の全般（※） |
| **開発環境** | Unity 6000.3.10f1, C# |
| **主な使用技術** | UniTask, R3, VContainer, MessagePipe, YarnSpinner |

※企画・プログラミング・キャラクター素材等は自作し、背景や開発ツール（Odin Inspector）には市販アセットを活用して開発効率を高めています。

## 作品概要
私が最も好きなゲームジャンルであるアドベンチャーゲームで、「こういうシステムやゲーム性があればいいのに！」と感じていたことを実現しようとしている作品です。プレイヤーの選択によって物語に影響を与えているという「インタラクティブ性」をコンセプトにしています。

## アピールポイント
### 1. クリーンアーキテクチャを基にした実装
本プロジェクトは 「Domain/Presentation/Infrastructure」 の三層に各クラスを配置し、ロジック部分とシーン部分を切り離しています。

#### この構成にした理由
1. 素材やUIの配置が決まっていなくても仮素材で開発を進めやすい
2. 後々の機能拡張に対応しやすい
3. 責務が減ることで、依存の理由がわかりやすくなる

### 2. モジュールを意識した実装
本プロジェクトはScripts直下のフォルダ別に名前空間を設定しています。番号の規則として、00_Coreなどの数字が小さいものを基盤とし、十の位の数字が大きい上位レイヤーから、小さい下位レイヤーへの依存のみ許可しています。
- 十の位が大きいフォルダから小さいフォルダへの依存を許可（例：31から24への依存は可能）
- 十の位が同じフォルダどうしは依存させない（例：21から22への依存は禁止）
- 十の位が小さいフォルダから大きいフォルダへの依存は禁止（例：20から30への依存は禁止）

こうすることでモジュールの循環依存を防いでいます。また、モジュールの汎用性、使いまわしも意識しています。一例として、当初Playerモジュール内にあったロジックをNPCにも使いまわせるよう、Characterモジュールに切り出すリファクタリングをしました。  
また、Installerを各モジュールごとに用意して、LifetimeScopeに登録しています。これにより、DI登録がわかりやすく、修正しやすくなっています。

### 3. 徹底した寿命管理
本プロジェクトではIDisposable、Cancellationについて以下の規約を課しています。
- IDisposableを継承しているクラスはフィールド初期化をせず、ctorかawakeで初期化して、DisposableBagまたはthisにAddTo()する。
- private readonly CancellationTokenSource _disposeCts;でクラスの寿命によるキャンセル処理を統一させる。コンストラクタで初期化して、自作した拡張クラスのAddToWithCancel を用いてDisposableBagまたはthisに登録する。（[拡張クラスのスクリプト](./Scripts/00_Core/Extensions/CtsExtensions.cs)）

これにより、いつシーンがロードされてもエラーを吐きません。

## 見ていただきたい実装
### エディタ拡張
[LevelDesignDashboard](./Scripts/90_DevTools/Editor/Dashboard/)

OdinInspectorを利用して、レベルデザインにかかわる部分を一つのWindowに集約させました。

![alt text](Images/Dashboard_ProjectOverview.png)
![alt text](Images/Dashboard_Flag.png)
![alt text](Images/Dashboard_FieldSpawnOverview.png)

### NPCの居場所
[NPCPlacementModel](./Scripts/41_NPC/NPCPlacement/2_Domain/NPCPlacementModel.cs)  
[NPCPlacementCalculator](./Scripts/41_NPC/NPCPlacement/2_Domain/NPCPlacementCalculator.cs)

NPCが配置される場所を、「通常時のシステムからの計算」と「イベント時のYarnスクリプト（シナリオを書くスクリプト）からの上書き」の二つに対応させています。前者がLayer1、後者がLayer2,3に当たります。これにより、柔軟なストーリー展開を可能にします。

### 条件判定
[30_Condition](./Scripts/30_Condition/2_Domain/)

条件の設定に抽象クラスを利用しています。今後、条件になりえるパラメーターが増えたとしても条件を利用しているクラス（FieldObjectConditionなど）を書き換える必要がありません。

![alt text](Images/ClassDiagram_Condition.png)

### LifetimeScope
[MainGameSceneScope](./Scripts/80_MainGameApp/MainGameSceneScope.cs)

現在存在するほとんどすべてのInstallerを持っており、DIの登録を行っています。

## その他ファイルについて
[coding-rules.md](coding-rules.md)  
AIに読み込ませているコーディングルールです。自分の指針のためにも作成しました。「自動実装プロパティの禁止」など、やりすぎているかなと思う事項もありますし、厳密に守り切っているわけではありません。

[development-policy.md](development-policy.md)  
AIとのコーディングで、どのようなスタンスで設計に臨んでいくかを言語化したものになっています。一言でまとめると、「オーバーエンジニアリングにならず、将来の拡張に困らない」設計を目指しています。

[RECO_ClassDiagram.drawio.svg](RECO_ClassDiagram.drawio.svg)  
ほとんどのクラスを網羅したクラス図です。独自の書き方をしているのでかなり読みにくいかと思いますが、目標としていることは「忘れたときに見れば大体のクラスの関係がわかる」ということです。DirectorやInstallerなど一部のクラスは書いていません。

[Prologue.yarn](Prologue.yarn)  
以下のテスト動画における、物語のスクリプトです。<<>>内の関数は、[50_Director](./Scripts/50_Director/)ディレクトリで定義した関数を呼んでいます。

## テスト動画
https://github.com/user-attachments/assets/2fc6c26a-7a9b-4c06-b13c-0c5de14d431c

響子に話しかける前はフラグが立っておらず、隣の教室に絵の具がありませんでしたが、話しかけた後はフラグが立ち、絵の具が出現します。（[30_Condition](./Scripts/30_Condition/)と[40_Field/FieldSpawn](./Scripts/40_Field/FieldSpawn/)のテスト）

※無音です。
