using System;
using System.Linq;

using UnityEditor;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 新しいミニゲームの一式を、テンプレ(<c>AppCore/_Template*</c>)をコピーして作るEditorウィンドウ。「Party/New Mini Game...」から開く。
    /// ゲーム名(半角英数字)を入れて「作成」を押すと、<c>MiniGames/&lt;ゲーム名&gt;/</c> に、シーン・スクリプト・Prefab・
    /// <see cref="MiniGameDefinition"/> が揃った状態で作られる(実際の処理は <see cref="MiniGameTemplateCopier"/>)。
    /// テンプレのフォルダの中にあったものはコピーされて自分用になり、フォルダの外にあるもの(HUD、背景、色分けの土台Prefab)は共有のまま。
    /// </summary>
    internal sealed class NewMiniGameWindow : EditorWindow
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "Party/New Mini Game...";
        private const string WindowTitle = "New Mini Game";
        private const string ExplanationText =
            "テンプレをコピーして、新しいミニゲームの一式(シーン・スクリプト・Prefab・MiniGameDefinition)を作ります。\n" +
            "テンプレのフォルダの中にあるものはコピーされ、自分用になります。HUDや背景などフォルダの外にあるものは、共有のままです。";
        private const string NoTemplateText = "AppCore の直下に、_Template で始まるフォルダが見つかりません。";
        private const string NameEmptyText = "ゲーム名を入れてください。";

        private string[] _templateFolders = Array.Empty<string>();
        private string[] _templateLabels = Array.Empty<string>();
        private int _templateIndex;
        private string _gameName = string.Empty;
        private string _displayName = string.Empty;
        private string _validatedName;
        private string _validationError;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath)]
        private static void Open()
        {
            GetWindow<NewMiniGameWindow>(WindowTitle);
        }

        private void OnEnable()
        {
            RefreshTemplates();
        }

        private void RefreshTemplates()
        {
            _templateFolders = MiniGameTemplateCopier.FindTemplateFolders();
            _templateLabels = _templateFolders.Select(MiniGameTemplateCopier.GetTemplateToken).ToArray();
            if (_templateIndex >= _templateFolders.Length) _templateIndex = 0;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(ExplanationText, MessageType.Info);

            if (GUILayout.Button("テンプレの一覧を更新")) RefreshTemplates();

            if (_templateFolders.Length == 0)
            {
                EditorGUILayout.HelpBox(NoTemplateText, MessageType.Warning);
                return;
            }

            _templateIndex = EditorGUILayout.Popup("テンプレ", _templateIndex, _templateLabels);
            _gameName = EditorGUILayout.TextField(
                new GUIContent("ゲーム名(半角英数字)", "フォルダ名・名前空間・クラス名・シーン名の元になる。例: Shooting"), _gameName);
            _displayName = EditorGUILayout.TextField(
                new GUIContent("表示名(任意)", "Overview画面などに出る名前。空ならゲーム名と同じ。日本語でもよい。"), _displayName);

            UpdateValidation();
            if (_validationError != null)
            {
                MessageType messageType = string.IsNullOrEmpty(_gameName) ? MessageType.Info : MessageType.Warning;
                EditorGUILayout.HelpBox(_validationError, messageType);
            }
            else
            {
                EditorGUILayout.HelpBox(CreateSummary(), MessageType.None);
            }

            EditorGUILayout.Space();

            bool canCreate = _validationError == null
                && !EditorApplication.isPlayingOrWillChangePlaymode
                && !EditorApplication.isCompiling;
            using (new EditorGUI.DisabledScope(!canCreate))
            {
                if (GUILayout.Button("作成")) CreateMiniGame();
            }
        }

        /// <summary>ゲーム名が変わったときだけ、使える名前かを確認し直す(確認は全クラスを調べるため、描画のたびには行わない)。</summary>
        private void UpdateValidation()
        {
            if (_validatedName == _gameName) return;

            _validatedName = _gameName;
            _validationError = string.IsNullOrEmpty(_gameName) ? NameEmptyText : MiniGameTemplateCopier.Validate(_gameName);
        }

        private string CreateSummary()
        {
            string token = _templateLabels[_templateIndex];
            return $"作られるもの\n" +
                   $"  フォルダ: {MiniGameTemplateCopier.GetGameFolder(_gameName)}\n" +
                   $"  名前空間: {MiniGameTemplateCopier.GetNamespace(_gameName)}\n" +
                   $"  {token} で始まる名前のファイル・クラスは、{_gameName} に置き換わります";
        }

        private void CreateMiniGame()
        {
            string displayName = string.IsNullOrWhiteSpace(_displayName) ? _gameName : _displayName;
            string templateFolder = _templateFolders[_templateIndex];

            try
            {
                string newFolder = MiniGameTemplateCopier.Create(templateFolder, _gameName, displayName);

                Debug.Log($"[NewMiniGame] {newFolder} を作成しました(テンプレ: {templateFolder})。");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(newFolder);
                EditorGUIUtility.PingObject(Selection.activeObject);

                EditorUtility.DisplayDialog(
                    "作成しました",
                    $"{newFolder}\n\n" +
                    "再コンパイルが終わるまで待ち、Console にエラーが無いか確認してください。\n" +
                    "Party > Test Launcher でテストプレイできます(出ないときは「一覧を更新」)。",
                    "OK");

                _gameName = string.Empty;
                _displayName = string.Empty;
                _validatedName = null;
                Repaint();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "作成に失敗しました",
                    "作りかけのフォルダは削除しました。原因は Console を確認してください。\n\n" + exception.Message,
                    "OK");
                _validatedName = null;
            }
        }
    }
}
