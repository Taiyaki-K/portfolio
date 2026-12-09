# Party プロジェクト

> このファイルはAIコーディングツール(Claude Code・Cursor・GitHub Copilot など)が読む、プロジェクトの事実と制約です。コードの書き方(命名・スタイルなど)は縛りません。

## プロジェクト
* Unityバージョン: `6000.3.10f1`
* 2〜4人プレイの対戦型ミニゲーム集。学祭展示向けに、サークルのメンバーで開発している。
* 主要な導入済みライブラリ: `DOTween`, `UniTask`, `R3`, `Alchemy`

## 名前空間
* ルートは `Party`。基盤コードは `Party.AppCore`、各ミニゲームは `Party.<ゲーム名>`。

## ミニゲームの作り方
* 新しいミニゲームは、メニュー `Party > New Mini Game...` でテンプレをコピーして始める。
* 動作確認は `Party > Test Launcher` で行う。
* 手順と注意点は `_Documentation/minigame-author-guide.md`、クラスの一覧と使い方は `_Documentation/minigame-class-reference.md` にある。基盤の使い方で迷ったら、先にここを読むこと。

## 前提・注意
* 表示は **1920×1080(16:9)・Windows** で確定している。Game ビューも 1920×1080 にそろえて作る(Canvas Scaler の基準解像度も 1920×1080)。
* プレイヤーの入力は `PlayerAgent`(`PlayerAgentRepository.Instance.PlayerAgents[プレイヤー番号]`)から受け取る。Unityの入力設定は Input System と旧Input の両方が有効(Active Input Handling = Both)。ただし旧Input(`Input.GetKey` など)が読めるのはキーボードとマウスだけで、展示で使うコントローラー(Joy-Con)は読めない。旧Inputや `Keyboard.current` は、デバッグ用のキー入力にだけ使い、`#if UNITY_EDITOR` で囲む(例: `_Template/Scripts/TemplateGame.cs`)。ゲームの操作を旧Inputで書くと、手元では動いても展示では動かない。
* Enter Play Mode の Domain Reload は **無効**にしている。**`static` のフィールドやイベントは、再生をまたいで値が残る**(前回の再生の値が残ったまま次の再生が始まる)。ミニゲームのクラスでは、書き換わる `static` を避ける。使う場合は `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` のメソッドで初期化する。
* Layer と Tag は全ミニゲームで共有する(`ProjectSettings/TagManager.asset`)。用意済みの名前を使うこと(Layer: `Player` `Ground` `Wall` `Obstacle` `Item` `Enemy` `Projectile` `Hazard`、Tag: `Enemy` `Item` `Goal` `Hazard` `Ground` `Wall` `Obstacle` `Projectile`。プレイヤーのTagはUnity標準の `Player`)。足りないときは自分で追加せず、Taiyakiに相談する。物理の衝突マトリクスも共有。

## 触ってよい場所・相談が要る場所
* 自分のミニゲームのフォルダ(`Assets/_Project/MiniGames/<ゲーム名>/`)は、自由に編集してよい。
* `Assets/_Project/AppCore/` と `Assets/_Project/CommonAssets/` は全員が使う共有部分。変更が必要なときは、先にTaiyakiに相談する。
* 基本的に `ProjectSettings/` と Build Settings は触らない。どうしても変更が必要な場合はTaiyakiに報告する。ゲーム一覧(`GameSession`)への登録は、Taiyakiが取り込み時に行う。
* 基盤の機能が足りない、使いにくい、と感じたときも、遠慮なくTaiyakiに相談する。
