using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;

namespace Party.AppCore
{
    /// <summary>検査項目1つの判定結果。</summary>
    internal enum CheckStatus
    {
        /// <summary>問題なし。</summary>
        Passed,

        /// <summary>問題あり。</summary>
        Failed,

        /// <summary>対象外。この条件では検査する意味がない、または前提の項目が通っていないので判定できない。</summary>
        Skipped,
    }

    /// <summary>検査で見つかった1件の問題。</summary>
    internal readonly struct CheckProblem
    {
        /// <summary>行番号が無い問題の <see cref="LineNumber"/>。</summary>
        public const int NoLine = 0;

        private readonly string _message;
        private readonly UnityEngine.Object _context;
        private readonly int _lineNumber;

        public CheckProblem(string message, UnityEngine.Object context)
            : this(message, context, NoLine)
        {
        }

        public CheckProblem(string message, UnityEngine.Object context, int lineNumber)
        {
            _message = message;
            _context = context;
            _lineNumber = lineNumber;
        }

        /// <summary>何が悪いか、どう直すか。</summary>
        public string Message => _message;

        /// <summary>ボタンで選ぶ(行番号があれば開く)アセット(定義アセットやシーン、スクリプト)。無ければnull。</summary>
        public UnityEngine.Object Context => _context;

        /// <summary>問題があるスクリプトの行番号(1始まり)。無ければ <see cref="NoLine"/>。あれば、ボタンでIDEのその行を開く。</summary>
        public int LineNumber => _lineNumber;
    }

    /// <summary>検査項目1つを調べた結果。</summary>
    internal readonly struct CheckOutcome
    {
        private static readonly CheckProblem[] NoProblems = Array.Empty<CheckProblem>();

        private readonly CheckStatus _status;
        private readonly string _note;
        private readonly IReadOnlyList<CheckProblem> _problems;

        private CheckOutcome(CheckStatus status, string note, IReadOnlyList<CheckProblem> problems)
        {
            _status = status;
            _note = note;
            _problems = problems;
        }

        public CheckStatus Status => _status;

        /// <summary>問題なし / 対象外のときの補足(対象外なら理由)。</summary>
        public string Note => _note ?? string.Empty;

        /// <summary>問題ありのときの、問題の一覧。それ以外は空。</summary>
        public IReadOnlyList<CheckProblem> Problems => _problems ?? NoProblems;

        public static CheckOutcome Pass(string note = "")
        {
            return new CheckOutcome(CheckStatus.Passed, note, NoProblems);
        }

        public static CheckOutcome Fail(string message, UnityEngine.Object context)
        {
            return new CheckOutcome(CheckStatus.Failed, string.Empty, new[] { new CheckProblem(message, context) });
        }

        public static CheckOutcome Fail(IReadOnlyList<CheckProblem> problems)
        {
            return new CheckOutcome(CheckStatus.Failed, string.Empty, problems);
        }

        public static CheckOutcome Skip(string reason)
        {
            return new CheckOutcome(CheckStatus.Skipped, reason, NoProblems);
        }
    }

    /// <summary>
    /// 検査項目の定義。ウィンドウに出す「項目名」「何をどう調べるか」と、実際に調べる処理を1つにまとめている
    /// (表示と実装が食い違わないように)。調べる処理が無い項目は、Playしないと分からない「実行時判定」の項目。
    /// </summary>
    internal sealed class CheckRule
    {
        private readonly string _section;
        private readonly string _title;
        private readonly string _description;
        private readonly Func<GameFacts, CheckOutcome> _evaluate;

        public CheckRule(string section, string title, string description, Func<GameFacts, CheckOutcome> evaluate)
        {
            _section = section;
            _title = title;
            _description = description;
            _evaluate = evaluate;
        }

        /// <summary>項目のグループ名(ウィンドウの見出し)。</summary>
        public string Section => _section;

        /// <summary>項目名。「〜している」の形で、守れていれば問題なしになる文にする。</summary>
        public string Title => _title;

        /// <summary>何を、どう調べるか(検査がブラックボックスにならないための説明)。</summary>
        public string Description => _description;

        /// <summary>Playしないと分からず、実行中に <see cref="ContractGuard"/> が自動で判定する項目かどうか。</summary>
        public bool IsRuntimeOnly => _evaluate == null;

        public CheckOutcome Evaluate(GameFacts facts)
        {
            return _evaluate(facts);
        }
    }

    /// <summary>1つの項目と、その判定結果の組。</summary>
    internal readonly struct RuleResult
    {
        private readonly CheckRule _rule;
        private readonly CheckOutcome _outcome;

        public RuleResult(CheckRule rule, CheckOutcome outcome)
        {
            _rule = rule;
            _outcome = outcome;
        }

        public CheckRule Rule => _rule;

        public CheckOutcome Outcome => _outcome;
    }

    /// <summary>1つのミニゲームを検査した結果(全項目分)。</summary>
    internal sealed class GameCheckResult
    {
        private readonly MiniGameDefinition _definition;
        private readonly IReadOnlyList<RuleResult> _results;

        public GameCheckResult(MiniGameDefinition definition, IReadOnlyList<RuleResult> results)
        {
            _definition = definition;
            _results = results;
        }

        public MiniGameDefinition Definition => _definition;

        /// <summary>項目ごとの結果。<see cref="MiniGameCheckRules.All"/> と同じ順。</summary>
        public IReadOnlyList<RuleResult> Results => _results;

        /// <summary>問題ありの項目の数。</summary>
        public int FailedCount => _results.Count(result => result.Outcome.Status == CheckStatus.Failed);
    }

    /// <summary>
    /// 検査の前に、ミニゲームの定義・シーン・スクリプトから集めておく「事実」の入れ物。
    /// 検査項目はこの値だけを見て判定する(シーンを開いたままにしないため、開いている間に必要な値を取り出しておく)。
    /// </summary>
    internal sealed class GameFacts
    {
        public MiniGameDefinition Definition;

        /// <summary>SceneNameと同名のシーンのパス。空なら見つからなかった(または SceneName が空)。</summary>
        public string[] ScenePaths = Array.Empty<string>();

        /// <summary>先頭のシーンのアセット。</summary>
        public SceneAsset SceneAsset;

        /// <summary>シーンを開いて調べるのに失敗したときのエラー内容。空なら失敗していない。</summary>
        public string SceneOpenError = string.Empty;

        /// <summary>シーンに置かれていた MiniGameBase 継承スクリプトの数。</summary>
        public int GameCount;

        /// <summary>シーンに置かれていた BGMAssistant が付いたオブジェクトの名前。</summary>
        public string[] BgmAssistantObjectNames = Array.Empty<string>();

        /// <summary>本編スクリプトの型。<see cref="GameCount"/> が1のときだけ入る。</summary>
        public Type GameType;

        /// <summary>本編スクリプトの Use Time Limit の値。</summary>
        public bool HasTimeLimit;

        /// <summary>本編スクリプトのスクリプトアセット。</summary>
        public MonoScript GameScript;

        /// <summary>本編スクリプトのファイルパス(Assets/〜)。</summary>
        public string GameScriptPath = string.Empty;
    }
}
