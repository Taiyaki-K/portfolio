using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

using UnityEditor;

namespace Party.AppCore
{
    /// <summary>
    /// 「どのミニゲームでも守らなければならない決まりごと」の一覧(検査項目の定義)。検査ウィンドウはここに並んでいる項目を、
    /// 上から順にすべて表示する。項目を増やす・消すときは、<see cref="All"/> に並べる <see cref="CheckRule"/> を足す・消すだけでよい。
    /// 各項目は、項目名・何をどう調べるかの説明・調べる処理を1つにまとめてあり、ウィンドウの表示と実際の検査が食い違わない。
    /// </summary>
    internal static class MiniGameCheckRules
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string DefinitionSection = "ミニゲームの登録情報(MiniGameDefinition)";
        private const string SceneSection = "本編シーン";
        private const string ScriptSection = "本編スクリプト(MiniGameBase を継承したクラス)";
        private const string RuntimeSection = "Play中に自動で判定される項目(このウィンドウでは検査できません)";

        // MiniGameBase 側の名前。OnTimeLimitReached / CreateFinalResult は protected なので nameof では名前を取れない(名前を変えたらここも直すこと)。
        private const string TimeLimitHandlerName = "OnTimeLimitReached";
        private const string FinalResultFactoryName = "CreateFinalResult";
        private const string FinishGameName = "FinishGame";
        private const string SourceFileFilter = "*.cs";

        // Overview画面の枠に収まる長さ。ここを変えたら、MiniGameDefinition / ControllerGuideEntry のTooltipとガイド文書の数字も直すこと。
        private const int MaxOverviewTextLength = 20;
        private const int MaxControlLabelLength = 4;

        private const string NoGameReason = "本編スクリプトを1つに特定できないため、調べられません(上の項目を先に直してください)。";
        private const string NoTimeLimitReason = "Use Time Limit がOFFなので、対象外です。";

        private const BindingFlags DeclaredInstanceMembers =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // 引数なしの FinishGame() の呼び出し(結果は CreateFinalResult() で後から作る版)。
        private static readonly Regex NoArgumentFinishGameCall = new($@"\b{FinishGameName}\s*\(\s*\)", RegexOptions.Compiled);

        private static readonly char[] LineBreaks = { '\n', '\r' };

        // MiniGameBase が自分で使っているため、継承クラスが定義してはいけないUnityメッセージ。
        private static readonly string[] ReservedUnityMessages = { "Awake", "Start" };

        // 基盤が管理していて、ミニゲームから呼んではいけないメソッド(コントローラーの割り当て・入力の抑止・シーン遷移)。
        private static readonly (Regex Pattern, string Description)[] FoundationApiCalls =
        {
            (new Regex(@"\.\s*(AssignDevice|ReleaseDevice|SetInputSuppressed|AssignKeyboardTestSlot|AssignKeyboardWasdTest|AssignIdleTestSlot|AssignTestKeyboardPlayers)\s*\(", RegexOptions.Compiled),
                "基盤用の PlayerAgent / PlayerAgentRepository のメソッド(AssignDevice / ReleaseDevice / SetInputSuppressed / AssignKeyboardTestSlot / AssignKeyboardWasdTest / AssignIdleTestSlot / AssignTestKeyboardPlayers)を呼んでいます。"
                + "コントローラーの割り当てと入力の抑止は基盤が管理します"),
            (new Regex(@"\.\s*(StartSessionAsync|AdvanceToMiniGameAsync|ProceedFromResultAsync|ReturnToTitleAsync|SetTitleBgmActive|EnterStandaloneOverviewTestAsync|EnterStandaloneMiniGameTestAsync)\s*\(", RegexOptions.Compiled),
                "基盤用の GameSession のメソッド(StartSessionAsync / AdvanceToMiniGameAsync / ProceedFromResultAsync / ReturnToTitleAsync / SetTitleBgmActive / EnterStandalone〜TestAsync)を呼んでいます。"
                + "シーン遷移とタイトルのBGMは基盤が管理します(決着は FinishGame で知らせます)"),
            (new Regex(@"\bSceneLoader\s*\.\s*LoadAsync\s*\(", RegexOptions.Compiled),
                "基盤用の SceneLoader.LoadAsync を呼んでいます。シーン遷移は基盤(GameSession)が管理します"),
        };

        // ゲームの流れ(シーン遷移・アプリ終了)を壊す、またはシーンをまたいで残ってしまうUnity標準のAPI。
        private static readonly (Regex Pattern, string Description)[] UnityFlowCalls =
        {
            (new Regex(@"\bSceneManager\s*\.\s*(LoadScene|LoadSceneAsync)\s*\(", RegexOptions.Compiled),
                "SceneManager.LoadScene / LoadSceneAsync を呼んでいます。シーン遷移は基盤(GameSession)が管理します(決着は FinishGame で知らせます)"),
            (new Regex(@"\bApplication\s*\.\s*Quit\s*\(", RegexOptions.Compiled),
                "Application.Quit を呼んでいます。アプリの終了は基盤の管轄です"),
            (new Regex(@"\bDontDestroyOnLoad\s*\(", RegexOptions.Compiled),
                "DontDestroyOnLoad を呼んでいます。次のミニゲームやタイトルにも残り続けてしまいます"),
        };

        // 一時停止(Time.timeScale = 0)と衝突する書き方。
        private static readonly (Regex Pattern, string Description)[] PauseConflicts =
        {
            (new Regex(@"\bTime\s*\.\s*timeScale\s*[-+*/]?=(?!=)", RegexOptions.Compiled),
                "Time.timeScale を書き換えています(一時停止の仕組みとぶつかります)"),
            (new Regex(@"\bTime\s*\.\s*(unscaledDeltaTime|unscaledTime|realtimeSinceStartup)\b", RegexOptions.Compiled),
                "一時停止中も進み続ける時間(unscaledDeltaTime / unscaledTime / realtimeSinceStartup)を使っています"),
            (new Regex(@"\.\s*SetUpdate\s*\(\s*(true\b|UpdateType\s*\.\s*\w+\s*,\s*true\b)", RegexOptions.Compiled),
                "DOTween の SetUpdate(true) を使っています(一時停止中も動き続けます)"),
        };

        private static readonly CheckRule[] AllRules =
        {
            new(DefinitionSection, "Game Name(表示名)が入力されている",
                "MiniGameDefinition の Game Name が空でないかを調べます。Overview画面などに表示される名前です。",
                CheckGameName),
            new(DefinitionSection, "Scene Name(本編シーンの名前)が入力されている",
                "MiniGameDefinition の Scene Name が空でないかを調べます。",
                CheckSceneName),
            new(DefinitionSection, "Overview Text(勝ち条件の一言)が入力されている",
                "MiniGameDefinition の Overview Text が空でないかを調べます。ゲーム開始前のOverview画面に大きく表示される、勝ち条件の一言です。",
                CheckOverviewText),
            new(DefinitionSection, $"Overview Text が1行・{MaxOverviewTextLength}字以内",
                $"MiniGameDefinition の Overview Text に改行が無く、{MaxOverviewTextLength}字以内かを調べます。展示の来場者は長い説明を読まないので、"
                + "勝ち条件だけを一言で書き(例: 最後までリングに残れ!)、細かいルールは Overview Sprite の画像で見せます。",
                CheckOverviewTextLength),
            new(DefinitionSection, "Control Guide(操作説明)が1つ以上入力されている",
                "MiniGameDefinition の Control Guide が空でないかを調べます。Overview画面に、使う入力(スティック・ボタン)とその使い道が図で表示されます。",
                CheckControlGuide),
            new(DefinitionSection, $"Control Guide の Label(使い道)が{MaxControlLabelLength}文字以内",
                $"MiniGameDefinition の Control Guide の各行の Label が{MaxControlLabelLength}文字以内かを調べます。"
                + "それより長いと、Overview画面の図の横に収まらず、文字が小さく縮んで読みにくくなります(例: ジャンプ、いどう、なげる)。",
                CheckControlGuideLabels),
            new(SceneSection, "Scene Name と同じ名前のシーンが、プロジェクト内にちょうど1つある",
                "プロジェクト内から、ファイル名(拡張子なし)が Scene Name と完全に一致するシーンを探します。0個でも2個以上でもダメです。",
                CheckSceneExists),
            new(SceneSection, "シーンに MiniGameBase を継承したスクリプトがちょうど1つ置かれている",
                "本編シーンを開いて(開いていなければ一時的に開いて閉じます)、MiniGameBase を継承したスクリプトの数を数えます。0個でも2個以上でもダメです。",
                CheckSingleGame),
            new(SceneSection, "シーンに BGMAssistant を置いていない",
                "本編シーンを開いて、BGMAssistant が付いたオブジェクトが無いかを調べます。ミニゲームのBGMは GameSession が流す(MiniGameDefinition の Bgm 欄で指定する)ので、"
                + "BGMAssistant を置くと曲が二重に鳴ります。",
                CheckNoBgmAssistant),
            new(ScriptSection, "Awake() / Start() を自分で定義していない",
                "MiniGameBase は Awake / Start で初期化するため、継承クラスが同じ名前を定義すると初期化とぶつかります。準備は OnSceneReady()、開始は OnCountdownFinished() に書きます。",
                CheckNoOwnAwakeOrStart),
            new(ScriptSection, "決着がついたときに呼ぶ FinishGame() が、スクリプトに書かれている",
                "スクリプトのファイルを読んで、FinishGame( の呼び出しがあるかを調べます(コメントと文字列の中は無視します)。",
                CheckCallsFinishGame),
            new(ScriptSection, "引数なしの FinishGame() を使うなら、CreateFinalResult() を override している",
                "スクリプトのファイルを読んで、引数なしの FinishGame() の呼び出しがあるときだけ調べます。引数なしで呼ぶと、結果は結果画面へ進む直前に "
                + "CreateFinalResult() で作られるため、override していないと結果を作れません。",
                CheckOverridesFinalResultFactory),
            new(ScriptSection, "制限時間を使うなら、OnTimeLimitReached() を override している",
                "Use Time Limit がONのときだけ調べます。override していないと、時間切れになっても何も起きません。",
                CheckOverridesTimeLimitHandler),
            new(ScriptSection, "制限時間を使うなら、OnTimeLimitReached() の中で FinishGame() を呼んでいる",
                "Use Time Limit がONのときだけ調べます。OnTimeLimitReached() の中身と、そこから呼ぶ同じファイル内のメソッドをたどって、FinishGame( があるかを調べます。"
                + "条件分岐の中でしか呼ばない場合も「呼んでいる」とみなします。別ファイルや別クラスに処理を移していると、たどれません。",
                CheckTimeLimitHandlerCallsFinishGame),
            new(ScriptSection, "基盤用のメソッド(コントローラーの割り当て・入力の抑止・シーン遷移)を呼んでいない",
                "スクリプトのフォルダ(本編クラスと同じフォルダ以下)の .cs を読んで、PlayerAgent の AssignDevice / ReleaseDevice / SetInputSuppressed / AssignKeyboardTestSlot / AssignKeyboardWasdTest / AssignIdleTestSlot、"
                + "PlayerAgentRepository の AssignTestKeyboardPlayers、GameSession の StartSessionAsync / AdvanceToMiniGameAsync / ProceedFromResultAsync / ReturnToTitleAsync / "
                + "SetTitleBgmActive / EnterStandaloneOverviewTestAsync / EnterStandaloneMiniGameTestAsync、SceneLoader.LoadAsync の呼び出しが無いかを調べます。"
                + "これらは基盤が管理していて、ミニゲームから呼ぶと全体の流れが壊れます。",
                CheckNoFoundationApiCalls),
            new(ScriptSection, "Unity標準のシーン遷移・アプリ終了・常駐化(SceneManager.LoadScene / Application.Quit / DontDestroyOnLoad)をしていない",
                "スクリプトのフォルダ(本編クラスと同じフォルダ以下)の .cs を読んで、SceneManager.LoadScene / LoadSceneAsync、Application.Quit、DontDestroyOnLoad の呼び出しが無いかを調べます。"
                + "シーンの遷移とアプリの終了は基盤が管理していて(決着は FinishGame で知らせます)、DontDestroyOnLoad したものは次のミニゲームやタイトルにも残ってしまいます。"
                + "自分の部品をAdditiveで読み込みたいなど、正当な理由がある場合は、Taiyakiに相談してください。",
                CheckNoUnityFlowCalls),
            new(ScriptSection, "一時停止と衝突する時間の扱いをしていない",
                "スクリプトのフォルダ(本編クラスと同じフォルダ以下)の .cs を読んで、Time.timeScale の書き換え、Time.unscaledDeltaTime / unscaledTime / realtimeSinceStartup、"
                + "DOTween の SetUpdate(true) が無いかを調べます。コントローラーが切れたときの一時停止(timeScale = 0)中に、ゲームだけ動き続けてしまうためです。",
                CheckNoPauseConflict),
            new(RuntimeSection, "時間切れのとき、実際に FinishGame() が呼ばれる",
                "Playして時間切れまで進めると、MiniGameBase が判定します。呼ばれなかった場合は、画面上部の赤い帯とConsoleにエラーが出ます。"
                + "上の「書かれている」の確認と違い、実際に呼ばれたかどうかを見ます。",
                null),
            new(RuntimeSection, "FinishGame() に渡す結果に、参加している全員が1回ずつ含まれている",
                "決着したときに GameSession が判定します。参加人数と合わない(誰かが抜けている / 重複している / 範囲外の番号がある)場合は、画面上部の赤い帯とConsoleにエラーが出ます。",
                null),
            new(RuntimeSection, "引数なしの FinishGame() を使うなら、CreateFinalResult() が結果を返す",
                "結果画面へ進む直前に MiniGameBase が判定します。override していない / null を返した / 中でエラーが起きた場合は、"
                + "画面上部の赤い帯とConsoleにエラーが出て、全員同着として結果画面へ進みます。",
                null),
        };

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>すべての検査項目。ウィンドウはこの順に表示する。</summary>
        public static IReadOnlyList<CheckRule> All => AllRules;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        // ---------- ミニゲームの登録情報 ----------
        private static CheckOutcome CheckGameName(GameFacts facts)
        {
            return string.IsNullOrWhiteSpace(facts.Definition.GameName)
                ? CheckOutcome.Fail("Game Name が空です。MiniGameDefinition の Inspector で入力してください。", facts.Definition)
                : CheckOutcome.Pass();
        }

        private static CheckOutcome CheckSceneName(GameFacts facts)
        {
            return string.IsNullOrWhiteSpace(facts.Definition.SceneName)
                ? CheckOutcome.Fail("Scene Name が空です。MiniGameDefinition の Inspector で、本編シーンの名前を入力してください。", facts.Definition)
                : CheckOutcome.Pass();
        }

        private static CheckOutcome CheckOverviewText(GameFacts facts)
        {
            return string.IsNullOrWhiteSpace(facts.Definition.OverviewText)
                ? CheckOutcome.Fail("Overview Text が空です。MiniGameDefinition の Inspector で、勝ち条件の一言(例: 最後までリングに残れ!)を入力してください。", facts.Definition)
                : CheckOutcome.Pass();
        }

        private static CheckOutcome CheckOverviewTextLength(GameFacts facts)
        {
            string text = facts.Definition.OverviewText;
            if (string.IsNullOrWhiteSpace(text)) return CheckOutcome.Skip("Overview Text が空のため、調べられません。");

            List<CheckProblem> problems = new();
            if (text.IndexOfAny(LineBreaks) >= 0)
            {
                problems.Add(new CheckProblem("Overview Text に改行が入っています。1行にしてください。", facts.Definition));
            }

            int length = text.Trim().Length;
            if (length > MaxOverviewTextLength)
            {
                problems.Add(new CheckProblem(
                    $"Overview Text が {length}字あります。{MaxOverviewTextLength}字以内にしてください。"
                    + "勝ち条件だけを一言で書き、細かいルールは Overview Sprite の画像で見せます。",
                    facts.Definition));
            }

            return problems.Count == 0 ? CheckOutcome.Pass() : CheckOutcome.Fail(problems);
        }

        private static CheckOutcome CheckControlGuide(GameFacts facts)
        {
            return facts.Definition.ControlGuide.Count == 0
                ? CheckOutcome.Fail("Control Guide が空です。MiniGameDefinition の Inspector で、使う入力とその使い道(例: 右ボタン = ジャンプ)を追加してください。", facts.Definition)
                : CheckOutcome.Pass();
        }

        private static CheckOutcome CheckControlGuideLabels(GameFacts facts)
        {
            IReadOnlyList<ControllerGuideEntry> entries = facts.Definition.ControlGuide;
            if (entries.Count == 0) return CheckOutcome.Skip("Control Guide が空のため、調べられません。");

            List<CheckProblem> problems = new();
            for (int i = 0; i < entries.Count; i++)
            {
                string label = entries[i].Label?.Trim() ?? string.Empty;
                if (label.Length <= MaxControlLabelLength) continue;

                problems.Add(new CheckProblem(
                    $"Control Guide の {i + 1}行目({entries[i].Input})の Label「{label}」が {label.Length}文字あります。"
                    + $"{MaxControlLabelLength}文字以内の言葉にしてください(例: ジャンプ、いどう、なげる)。",
                    facts.Definition));
            }

            return problems.Count == 0 ? CheckOutcome.Pass() : CheckOutcome.Fail(problems);
        }

        // ---------- 本編シーン ----------
        private static CheckOutcome CheckSceneExists(GameFacts facts)
        {
            string sceneName = facts.Definition.SceneName;
            if (string.IsNullOrWhiteSpace(sceneName)) return CheckOutcome.Skip("Scene Name が空のため、調べられません。");

            if (facts.ScenePaths.Length == 0)
            {
                return CheckOutcome.Fail(
                    $"Scene Name '{sceneName}' と同じ名前のシーンがプロジェクト内にありません。シーンのファイル名と完全に同じ名前にしてください。",
                    facts.Definition);
            }

            if (facts.ScenePaths.Length > 1)
            {
                return CheckOutcome.Fail(
                    $"'{sceneName}' という名前のシーンが複数あります({string.Join(", ", facts.ScenePaths)})。シーン名はプロジェクト内で重複しないようにしてください。",
                    facts.Definition);
            }

            return CheckOutcome.Pass(facts.ScenePaths[0]);
        }

        private static CheckOutcome CheckSingleGame(GameFacts facts)
        {
            if (facts.ScenePaths.Length == 0) return CheckOutcome.Skip("シーンが見つからないため、調べられません。");

            if (facts.SceneOpenError.Length > 0)
            {
                return CheckOutcome.Fail($"シーン '{facts.ScenePaths[0]}' を開けませんでした: {facts.SceneOpenError}", facts.SceneAsset);
            }

            if (facts.GameCount != 1)
            {
                return CheckOutcome.Fail(
                    $"シーン '{facts.ScenePaths[0]}' に MiniGameBase を継承したスクリプトが {facts.GameCount} 個あります。必ず1つだけ置いてください。",
                    facts.SceneAsset);
            }

            return CheckOutcome.Pass(facts.GameType.Name);
        }

        private static CheckOutcome CheckNoBgmAssistant(GameFacts facts)
        {
            if (facts.ScenePaths.Length == 0) return CheckOutcome.Skip("シーンが見つからないため、調べられません。");
            if (facts.SceneOpenError.Length > 0) return CheckOutcome.Skip("シーンを開けなかったため、調べられません。");
            if (facts.BgmAssistantObjectNames.Length == 0) return CheckOutcome.Pass();

            return CheckOutcome.Fail(
                $"シーンに BGMAssistant が付いたオブジェクトがあります({string.Join(", ", facts.BgmAssistantObjectNames)})。"
                + "ミニゲームのBGMは GameSession が流します(MiniGameDefinition の Bgm 欄で指定します)。BGMAssistant を外してください。",
                facts.SceneAsset);
        }

        // ---------- 本編スクリプト ----------
        private static CheckOutcome CheckNoOwnAwakeOrStart(GameFacts facts)
        {
            if (facts.GameType == null) return CheckOutcome.Skip(NoGameReason);

            List<CheckProblem> problems = new();
            for (Type type = facts.GameType; type != null && type != typeof(MiniGameBase); type = type.BaseType)
            {
                foreach (string messageName in ReservedUnityMessages)
                {
                    if (type.GetMethod(messageName, DeclaredInstanceMembers) == null) continue;

                    problems.Add(new CheckProblem(
                        $"{type.Name} が {messageName}() を定義しています。MiniGameBase の初期化とぶつかるので消してください。"
                        + "準備は OnSceneReady()、ゲームの開始は OnCountdownFinished() に書きます。",
                        facts.GameScript));
                }
            }

            return problems.Count == 0 ? CheckOutcome.Pass() : CheckOutcome.Fail(problems);
        }

        private static CheckOutcome CheckCallsFinishGame(GameFacts facts)
        {
            if (!TryReadGameSource(facts, out string source, out CheckOutcome skipped)) return skipped;

            return ScriptSourceAnalyzer.ContainsCall(source, FinishGameName)
                ? CheckOutcome.Pass()
                : CheckOutcome.Fail(
                    $"{facts.GameType.Name} のソースに FinishGame() の呼び出しがありません。決着がついたら FinishGame(結果) を呼んでください。",
                    facts.GameScript);
        }

        private static CheckOutcome CheckOverridesFinalResultFactory(GameFacts facts)
        {
            if (!TryReadGameSource(facts, out string source, out CheckOutcome skipped)) return skipped;
            if (!NoArgumentFinishGameCall.IsMatch(source)) return CheckOutcome.Skip("引数なしの FinishGame() を使っていないので、対象外です。");

            return OverridesBaseMethod(facts.GameType, FinalResultFactoryName)
                ? CheckOutcome.Pass()
                : CheckOutcome.Fail(
                    $"{facts.GameType.Name} は引数なしの FinishGame() を呼んでいますが、CreateFinalResult() を override していません。"
                    + "override して、その中で結果(GameResult)を作って返してください。",
                    facts.GameScript);
        }

        private static CheckOutcome CheckOverridesTimeLimitHandler(GameFacts facts)
        {
            if (facts.GameType == null) return CheckOutcome.Skip(NoGameReason);
            if (!facts.HasTimeLimit) return CheckOutcome.Skip(NoTimeLimitReason);

            return OverridesTimeLimitHandler(facts.GameType)
                ? CheckOutcome.Pass()
                : CheckOutcome.Fail(
                    $"{facts.GameType.Name} は Use Time Limit がONですが、OnTimeLimitReached() を override していません。"
                    + "時間切れになっても決着がつきません。override して、その中で FinishGame() を呼んでください。",
                    facts.GameScript);
        }

        private static CheckOutcome CheckTimeLimitHandlerCallsFinishGame(GameFacts facts)
        {
            if (facts.GameType == null) return CheckOutcome.Skip(NoGameReason);
            if (!facts.HasTimeLimit) return CheckOutcome.Skip(NoTimeLimitReason);
            if (!OverridesTimeLimitHandler(facts.GameType)) return CheckOutcome.Skip("OnTimeLimitReached() を override していないため、調べられません。上の項目を先に直してください。");
            if (!TryReadGameSource(facts, out string source, out CheckOutcome skipped)) return skipped;

            switch (ScriptSourceAnalyzer.CanReach(source, TimeLimitHandlerName, FinishGameName))
            {
                case ScriptSourceAnalyzer.ReachResult.Reached:
                    return CheckOutcome.Pass();
                case ScriptSourceAnalyzer.ReachResult.MethodNotFound:
                    return CheckOutcome.Skip("OnTimeLimitReached() の定義がスクリプトのファイルに見つからないため、調べられません(別ファイルに分けている場合など)。");
                default:
                    return CheckOutcome.Fail(
                        $"{facts.GameType.Name} の OnTimeLimitReached() の中(から呼ぶメソッド)で FinishGame() が呼ばれていません。"
                        + "時間切れになっても決着がつきません。OnTimeLimitReached() の中で FinishGame(結果) を呼んでください。",
                        facts.GameScript);
            }
        }

        private static CheckOutcome CheckNoFoundationApiCalls(GameFacts facts)
        {
            return ScanGameFolder(facts, FoundationApiCalls);
        }

        private static CheckOutcome CheckNoUnityFlowCalls(GameFacts facts)
        {
            return ScanGameFolder(facts, UnityFlowCalls);
        }

        private static CheckOutcome CheckNoPauseConflict(GameFacts facts)
        {
            return ScanGameFolder(facts, PauseConflicts);
        }

        /// <summary>
        /// 本編クラスと同じフォルダ以下の .cs を読み、パターンに一致する箇所(コメントと文字列の中は除く)をすべて問題として返す。
        /// 1つも無ければ問題なし。
        /// </summary>
        private static CheckOutcome ScanGameFolder(GameFacts facts, (Regex Pattern, string Description)[] patterns)
        {
            if (facts.GameScriptPath.Length == 0) return CheckOutcome.Skip(NoGameReason);

            string folder = Path.GetDirectoryName(facts.GameScriptPath);
            List<CheckProblem> problems = new();

            foreach (string file in Directory.GetFiles(folder, SourceFileFilter, SearchOption.AllDirectories))
            {
                string assetPath = file.Replace('\\', '/');
                string source = ScriptSourceAnalyzer.Strip(File.ReadAllText(assetPath));
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(assetPath);

                foreach ((Regex pattern, string description) in patterns)
                {
                    foreach (int lineNumber in ScriptSourceAnalyzer.FindLineNumbers(source, pattern))
                    {
                        problems.Add(new CheckProblem(
                            $"{Path.GetFileName(assetPath)} の {lineNumber} 行目: {description}。", script, lineNumber));
                    }
                }
            }

            return problems.Count == 0 ? CheckOutcome.Pass() : CheckOutcome.Fail(problems);
        }

        // ---------- 共通 ----------
        /// <summary>OnTimeLimitReached() を、MiniGameBase 以外のクラス(継承クラス)が override しているか。</summary>
        private static bool OverridesTimeLimitHandler(Type gameType)
        {
            return OverridesBaseMethod(gameType, TimeLimitHandlerName);
        }

        /// <summary>MiniGameBase の <paramref name="methodName"/> を、MiniGameBase 以外のクラス(継承クラス)が override しているか。</summary>
        private static bool OverridesBaseMethod(Type gameType, string methodName)
        {
            MethodInfo method = gameType.GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return method != null && method.DeclaringType != typeof(MiniGameBase);
        }

        /// <summary>本編スクリプトのソースを読み、コメントと文字列を消して返す。読めないときは、対象外の結果を返す。</summary>
        private static bool TryReadGameSource(GameFacts facts, out string strippedSource, out CheckOutcome skipped)
        {
            strippedSource = string.Empty;
            skipped = default;

            if (facts.GameType == null || facts.GameScriptPath.Length == 0)
            {
                skipped = CheckOutcome.Skip(NoGameReason);
                return false;
            }

            strippedSource = ScriptSourceAnalyzer.Strip(File.ReadAllText(facts.GameScriptPath));
            return true;
        }
    }
}
