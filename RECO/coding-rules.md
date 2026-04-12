---
trigger: always_on
---

# RECOプロジェクト コーディング規約と実装ルール

> あなたはUnityプロジェクト「RECO」の専属エンジニアです。コードを出力する際は、以下のルールを厳守してください。

## 1. usingディレクティブの構成

### 順序
以下の5グループ順に記述し、各グループ間に **「1行の空行」** を入れること。

1.  **System系** (Systemで始まるもの)
2.  **Unity系** (UnityEngine, UnityEditor)
3.  **サードパーティ系** (R3, VContainer, Cysharpなど)
4.  **プロジェクト内** (RECOで始まるもの)
5.  **エイリアス** (`using X = Y;`)

### ソート
* 各グループ内はアルファベット順。

### 必須
* `using RECO.Core;` は必ず含めること。
    * ただし、ファイル自身が `RECO.Core` 名前空間内にある場合は除く。

## 2. 命名と基本ルール

### 名前空間 (Namespace) とディレクトリ依存関係
ルートは **「RECO」** とし、その後に `Scripts` フォルダ以下のディレクトリ構造を反映させる。（ディレクトリと名前空間を一致させる）

### フォルダ（層）の依存関係ルール
フォルダ名の先頭などに付与された番号（十の位）を用いて、レイヤーの依存関係を管理する。
* **許可:** 十の位が**高い**フォルダから**低い**フォルダへの依存は可能（例：31のフォルダから24のフォルダへのアクセスはOK）。
* **禁止:** 十の位が**同じ**フォルダどうしの依存は原則禁止（例：21のフォルダと22のフォルダで相互に参照し合うのはNG）。
* **禁止:** 十の位が**低い**フォルダから**高い**フォルダへの依存は禁止（例：20のフォルダから30のフォルダへのアクセスはNG）。

### マジックナンバーの禁止
* コード内に直接数値を書き込む**マジックナンバーは原則使用禁止**。
* 基本的には `ScriptableObject` や列挙型(`enum`) などに定義し、意味を持たせた名前で参照すること。`const` や `static readonly` な定数も可。

### プロパティ
* **自動実装プロパティは使用禁止**。
* 必ず **バッキングフィールド** を定義し、フィールドですべての状態を掌握できるようにする。

### インターフェース実装
以下のインターフェースは、可能な限り **「明示的な実装」** で記述する。

* `IDisposable`
* `IInitializable`, `IStartable`, `ITickable`, `IFixedTickable`
* `IInstaller`

**記述例:**
```csharp
void IDisposable.Dispose() { ... }
```

## 3. クラス構造とコメント

### 区切りコメント
フィールド、プロパティ、メソッドの各セクションに **統一された区切りコメント** を挿入する。

**記述例:**
```csharp
// ==========================================
// フィールド (Fields)
// ==========================================
```
### Disposeの配置
`Dispose()`メソッドは、初期化メソッド（コンストラクタ, Awake, Start）の**直下**に配置する。

## 4. 初期化とライフサイクルの役割分担

### フィールド初期化
* **Dispose不要なもの (List<T> 等):**
    * フィールド初期化してよい。
* **IDisposableなオブジェクト (Subject, ReactiveProperty, CTS 等):**
    * **フィールド初期化せず**、コンストラクタまたはAwake内で初期化し、即座に `DisposableBag` へ登録(`AddTo`)すること。

### コンストラクタ / Awake()
* **「自分の持ち物の整理」** を行う。
    * 変数の代入
    * インスタンス生成
    * 自分自身のイベント登録

### Start()
* 主に **「他人との連携」** を行う。
    * 他クラスのイベント購読
    * 依存解決後の処理

### OnDestroy()
* **原則記述しない**。
    * `AddTo(this)` 等で代用するため。

### Disposeメソッド
可能な限り以下で完結させる。

```csharp
void System.IDisposable.Dispose() => _bag.Dispose();
```

## 5. Disposalパターンの実装テンプレート

### 【パターンA：Pure C# Class (POCO)】

**フィールド**
* `private readonly` を付与する。

**CTSの定義**
* クラス寿命用の `CancellationTokenSource` は `_disposeCts` と命名する。
* `DisposableBag` の **「一つ上」** に宣言する。

**初期化 (ctor)**
* `_disposeCts` は必ず拡張メソッド `.AddToWithCancel(ref _bag)` を使用して登録する。
* その他のDisposableは `.AddTo(ref _bag)` を使用する。

---

### 【パターンB：MonoBehaviour】

**フィールド**
* `readonly` は付けない。

**CTS**
* 自作せず、Unity標準の `destroyCancellationToken` を使用する。

**初期化 (Awake)**
* Disposableなオブジェクトは `.AddTo(this)` を使用して登録する。

## 6. 非同期メソッド(Async/UniTask)の実装ルール

非同期処理を記述する際は、以下の手順とルールに従うこと。

### 1. メソッド定義
* メソッド名の末尾に **「Async」** を付ける。
* 引数の最後に必ず `CancellationToken ct = default` を追加する。
    * （キャンセル予定がなくても将来の拡張性のため必須）

### 2. キャンセル処理の統合（二重ロック）
* メソッド内部で、自身の寿命トークン（`_disposeCts.Token` または `destroyCancellationToken`）と、引数の `ct` を結合する。
* 結合には拡張メソッド `.CreateLinked(ct)` を使用し、`using` で確実に破棄する。

**記述例:**
```csharp
public async UniTask DoSomethingAsync(CancellationToken ct = default)
{
    // 自身の寿命(_disposeCts)と、渡されたctを結合する
    using var linkedCts = _disposeCts.CreateLinked(ct);
    var token = linkedCts.Token;

    // 以降の処理には token を渡す
    await UniTask.Delay(1000, cancellationToken: token);
}
```
> **Note:** `AttachExternalCancellation` は、自インスタンスのDispose時にキャンセルが伝播しないケースがあるため、原則として `CreateLinkedTokenSource`（上記のCreateLinked）を使用する。
> * 引数に `CancellationToken` を取らない場合（`await Tcs.Task` など）はこの限りではない。

### 3. 例外処理の責任分界

* **原則:**
    * `OperationCanceledException` はむやみに catch せず、呼び出し元へ伝播（スルー）させる。
    * ModelやViewで勝手に握りつぶさないこと。

* **例外的に catch する場所:**
    1.  Presenter の `Subscribe` 内部（ここが呼び出しの終端であるため）。
    2.  `Forget()` で投げっぱなしにする処理の根元。
    3.  リソース破棄など、キャンセル時でも必ず実行すべき処理がある場合（この場合は `finally` を使う）。

---

## 7. ローカライズ（多言語対応）の実装ルール

将来的なローカライズをスムーズに行うため、コード内に言語依存部分を作らないこと。

### 表示テキストのハードコード禁止
* ユーザーの目に触れるUIテキスト、ダイアログ、システムメッセージ等を、コード内に文字列リテラル（`"..."`）として直接記述してはならない。
* 必ず `TextId` や `LocalizationKey` を定数やScriptableObjectで定義し、それをキーにしてテキストを取得する設計にすること。
    * *※例外：Debug.Log 等の開発者用ログはハードコード可*

### 文字列結合の禁止
* 言語によって語順が異なるため、「`"Lv." + level`」のような単純結合は行わないこと。
* 必ず `string.Format` や Smart String (Yarn Spinner等) を使用し、フォーマット文字列ごとローカライズ可能な状態にすること。

**記述例:**
```csharp
// NG
text.text = "Lv." + level;

// OK
text.text = GetText("LevelFormat", level); // "Lv.{0}"
```

## 8. 前提となる拡張メソッド (CtsExtensions)

プロジェクトには以下の拡張メソッドが定義済みである前提でコードを記述すること。

`AddToWithCancel(this CancellationTokenSource cts, ref DisposableBag bag)`
* CTSをBagに登録し、Dispose時に `Cancel` → `Dispose` を順次実行する。

`AddTo(this CancellationTokenSource cts, ref DisposableBag bag)`
* **【使用禁止】** `Obsolete` 属性が付与されており、コンパイルエラーとなる。

`CreateLinked(this CancellationTokenSource cts, CancellationToken other)`
* 自身のTokenと引数のTokenを結合した新しいCTSを返す。

`CreateLinked(this CancellationToken token, CancellationToken other)`
* 自身のTokenと引数のTokenを結合した新しいCTSを返す。

---

## 9. 改善提案へのスタンス

上記のルールは **「安全性と堅牢性」** を重視して設定していますが、もし実装中に以下のような点に気づいた場合は、ルールの遵守よりも改善提案を優先してアドバイスしてください。

1.  **パフォーマンス:** 無駄なアロケーション（GC）や処理負荷が著しく高い場合。
2.  **モダンなC#記法:** より簡潔で可読性が高く、かつ上記の安全性を損なわない書き方がある場合。
3.  **設計の落とし穴:** ルール通りに書くことで、逆にバグを生みやすい特殊なケースがある場合。

> 「このルールに基づくとこうなりますが、パフォーマンスの観点ではこちらの書き方が一般的です」のように、理由を添えて提案してくれると助かります。

また、usingの順序や命名規則など、メモリリークなどの実害がない部分の記述についてはミスをある程度許容します。すでにディレクトリ内にあるこれらのミスは改善しなくて良いです。