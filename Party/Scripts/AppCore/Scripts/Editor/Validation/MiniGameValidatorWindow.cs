using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Party.AppCore
{
    /// <summary>
    /// ミニゲームが「どのミニゲームでも守らなければならない決まりごと」を守れているかを、Playせずに調べるEditorウィンドウ。
    /// メニュー「Party/MiniGame Validator」から開く。検査する項目(<see cref="MiniGameCheckRules.All"/>)はすべてこの画面に一覧で出て、
    /// 項目ごとに「OK(問題なし)/ NG(問題あり)/ 対象外 / Play中に判定」が表示される。何を調べているかは、各項目の説明で分かる。
    /// 開いたときは、いま開いているシーンのミニゲームが選ばれる。検査ボタンを押すと、いまの状態(保存前の変更も含む)を調べる。
    /// 自動では走らない。作業の区切りや、Test Launcherで試す前に、必要なときに自分で押す。
    /// </summary>
    internal sealed class MiniGameValidatorWindow : EditorWindow
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float StatusLabelWidth = 64f;
        private const float SelectButtonWidth = 60f;
        private const float SectionSpacing = 8f;

        private const string SelectButtonText = "選択";
        private const string OpenButtonText = "開く";

        private const string PassedText = "OK";
        private const string FailedText = "NG";
        private const string SkippedText = "対象外";
        private const string RuntimeText = "Play中";
        private const string NotCheckedText = "未検査";

        private static readonly Color PassedColor = new(0.25f, 0.75f, 0.3f);
        private static readonly Color FailedColor = new(0.95f, 0.3f, 0.3f);
        private static readonly Color RuntimeColor = new(0.4f, 0.65f, 1f);
        private static readonly Color NeutralColor = new(0.6f, 0.6f, 0.6f);

        private readonly List<GameCheckResult> _results = new();
        private readonly List<bool> _foldouts = new();

        private MiniGameDefinition[] _definitions = Array.Empty<MiniGameDefinition>();
        private string[] _names = Array.Empty<string>();
        private int _selectedIndex;
        private Vector2 _scrollPosition;

        private GUIStyle _titleStyle;
        private GUIStyle _descriptionStyle;
        private GUIStyle _passedStyle;
        private GUIStyle _failedStyle;
        private GUIStyle _runtimeStyle;
        private GUIStyle _neutralStyle;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem("Party/MiniGame Validator")]
        private static void Open()
        {
            GetWindow<MiniGameValidatorWindow>("MiniGame Validator");
        }

        private void OnEnable()
        {
            RefreshDefinitions();
            SelectDefinitionOfActiveScene();
        }

        private void RefreshDefinitions()
        {
            _definitions = MiniGameValidator.FindAllDefinitions()
                .OrderBy(definition => definition.GameName)
                .ToArray();
            _names = _definitions
                .Select(definition => definition.GameName)
                .ToArray();

            if (_selectedIndex >= _definitions.Length) _selectedIndex = 0;
        }

        /// <summary>いま開いている(アクティブな)シーンを本編シーンにしているミニゲームがあれば、それを選ぶ。</summary>
        private void SelectDefinitionOfActiveScene()
        {
            string activeSceneName = SceneManager.GetActiveScene().name;
            int index = Array.FindIndex(_definitions, definition => definition.SceneName == activeSceneName);
            if (index >= 0) _selectedIndex = index;
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (GUILayout.Button("一覧を更新"))
            {
                RefreshDefinitions();
                SelectDefinitionOfActiveScene();
            }

            if (_definitions.Length == 0)
            {
                EditorGUILayout.HelpBox("MiniGameDefinitionアセットが見つかりません。", MessageType.Warning);
                return;
            }

            _selectedIndex = EditorGUILayout.Popup("ミニゲーム", _selectedIndex, _names);

            bool isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;
            if (isPlaying)
            {
                EditorGUILayout.HelpBox("Playモード中は検査できません。Playを止めてから実行してください。", MessageType.Info);
            }

            using (new EditorGUI.DisabledScope(isPlaying))
            {
                if (GUILayout.Button("このミニゲームを検査"))
                {
                    CheckSelected();
                }

                if (GUILayout.Button("すべてのミニゲームを検査"))
                {
                    CheckAll();
                }
            }

            EditorGUILayout.Space();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            if (_results.Count == 0)
            {
                DrawCatalog();
            }
            else
            {
                DrawResults();
            }

            EditorGUILayout.EndScrollView();
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(EditorStyles.label) { wordWrap = true };
            _descriptionStyle = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
            _passedStyle = CreateStatusStyle(PassedColor);
            _failedStyle = CreateStatusStyle(FailedColor);
            _runtimeStyle = CreateStatusStyle(RuntimeColor);
            _neutralStyle = CreateStatusStyle(NeutralColor);
        }

        private static GUIStyle CreateStatusStyle(Color color)
        {
            GUIStyle style = new(EditorStyles.boldLabel);
            style.normal.textColor = color;
            return style;
        }

        // ---------- 検査の実行 ----------
        private void CheckSelected()
        {
            _results.Clear();
            _foldouts.Clear();
            _results.Add(MiniGameValidator.Validate(_definitions[_selectedIndex]));
            _foldouts.Add(true);
        }

        private void CheckAll()
        {
            _results.Clear();
            _foldouts.Clear();
            _results.AddRange(MiniGameValidator.ValidateAll());

            // 問題があるミニゲームだけ、最初から開いておく。
            _foldouts.AddRange(_results.Select(result => result.FailedCount > 0));
        }

        // ---------- 表示 ----------
        /// <summary>まだ検査していないとき、これから何を調べるかの項目一覧を出す(検査がブラックボックスにならないように)。</summary>
        private void DrawCatalog()
        {
            EditorGUILayout.LabelField("検査する項目(まだ検査していません)", EditorStyles.boldLabel);

            string currentSection = null;
            foreach (CheckRule rule in MiniGameCheckRules.All)
            {
                DrawSectionHeader(rule, ref currentSection);
                DrawRule(rule, false, default);
            }
        }

        private void DrawResults()
        {
            if (_results.Count == 1)
            {
                DrawGameResult(_results[0]);
                return;
            }

            for (int i = 0; i < _results.Count; i++)
            {
                GameCheckResult result = _results[i];
                string summary = result.FailedCount == 0 ? "問題なし" : $"{result.FailedCount} 項目に問題あり";

                _foldouts[i] = EditorGUILayout.Foldout(_foldouts[i], $"{result.Definition.GameName}  -  {summary}", true);
                if (!_foldouts[i]) continue;

                EditorGUI.indentLevel++;
                DrawGameResult(result);
                EditorGUI.indentLevel--;
            }
        }

        private void DrawGameResult(GameCheckResult result)
        {
            if (result.FailedCount == 0)
            {
                EditorGUILayout.HelpBox(
                    "このウィンドウで調べられる項目に、問題はありません。(「Play中」の項目は、Playして確認されます)", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"{result.FailedCount} 項目に問題があります。「NG」の項目を直してください。", MessageType.Error);
            }

            string currentSection = null;
            foreach (RuleResult ruleResult in result.Results)
            {
                DrawSectionHeader(ruleResult.Rule, ref currentSection);
                DrawRule(ruleResult.Rule, true, ruleResult.Outcome);
            }
        }

        private static void DrawSectionHeader(CheckRule rule, ref string currentSection)
        {
            if (rule.Section == currentSection) return;

            currentSection = rule.Section;
            GUILayout.Space(SectionSpacing);
            EditorGUILayout.LabelField(currentSection, EditorStyles.boldLabel);
        }

        /// <summary>項目1つを出す。左に判定(OK / NG / 対象外 / Play中 / 未検査)、右に項目名・説明・問題の内容。</summary>
        private void DrawRule(CheckRule rule, bool isChecked, CheckOutcome outcome)
        {
            (string statusText, GUIStyle statusStyle) = GetStatusDisplay(rule, isChecked, outcome);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(statusText, statusStyle, GUILayout.Width(StatusLabelWidth));

                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(rule.Title, _titleStyle);
                    GUILayout.Label(rule.Description, _descriptionStyle);

                    if (isChecked && !rule.IsRuntimeOnly)
                    {
                        DrawOutcomeDetails(outcome);
                    }
                }
            }
        }

        private (string Text, GUIStyle Style) GetStatusDisplay(CheckRule rule, bool isChecked, CheckOutcome outcome)
        {
            if (rule.IsRuntimeOnly) return (RuntimeText, _runtimeStyle);
            if (!isChecked) return (NotCheckedText, _neutralStyle);

            switch (outcome.Status)
            {
                case CheckStatus.Passed:
                    return (PassedText, _passedStyle);
                case CheckStatus.Failed:
                    return (FailedText, _failedStyle);
                default:
                    return (SkippedText, _neutralStyle);
            }
        }

        /// <summary>
        /// 行番号がある問題は、IDEでそのスクリプトの該当行を開く。開けなかった(IDEが設定されていないなど)ときと、
        /// 行番号が無い問題は、Projectウィンドウで該当のアセットを選ぶ。
        /// </summary>
        private static void OpenOrSelect(CheckProblem problem)
        {
            bool hasLine = problem.LineNumber > CheckProblem.NoLine;
            if (hasLine && AssetDatabase.OpenAsset(problem.Context, problem.LineNumber)) return;

            Selection.activeObject = problem.Context;
            EditorGUIUtility.PingObject(problem.Context);
        }

        private void DrawOutcomeDetails(CheckOutcome outcome)
        {
            if (outcome.Status != CheckStatus.Failed)
            {
                if (outcome.Note.Length > 0)
                {
                    GUILayout.Label(outcome.Note, _descriptionStyle);
                }

                return;
            }

            foreach (CheckProblem problem in outcome.Problems)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox(problem.Message, MessageType.Error);

                    using (new EditorGUI.DisabledScope(problem.Context == null))
                    {
                        bool hasLine = problem.LineNumber > CheckProblem.NoLine;
                        if (GUILayout.Button(hasLine ? OpenButtonText : SelectButtonText, GUILayout.Width(SelectButtonWidth)))
                        {
                            OpenOrSelect(problem);
                        }
                    }
                }
            }
        }
    }
}
