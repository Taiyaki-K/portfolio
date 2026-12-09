using System;
using System.Linq;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// Lobbyを経由せず、任意のミニゲームをOverviewまたは本編から直接テストプレイするためのEditorウィンドウ。
    /// 「Party/Test Launcher」から開く。選んだ内容は<see cref="TestLaunchSelection"/>経由で
    /// Playモード開始後の<see cref="BootstrapEntryPoint"/>に渡される。
    /// </summary>
    internal sealed class TestLauncherWindow : EditorWindow
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string BootstrapScenePath = "Assets/_Project/AppCore/Scenes/Bootstrap.unity";
        private const int DefaultPlayerCount = 2;
        private const string StandardHelp =
            "P1=1〜8 / P2=Q〜I / P3=A〜K / P4=Z〜,(移動4つ+ボタン4つ)。\n"
            + "接続中のProコン・Joy-Conがあれば、P1はそれでも操作できます(複数あれば最初の1台)。";
        private const string P1WasdHelp =
            "P1=WASD・矢印キー(移動)+ZXCV(ボタン)。P2〜P4は操作できません(接続済みのまま、入力を受けません)。\n"
            + "接続中のProコン・Joy-Conがあれば、P1はそれでも操作できます(複数あれば最初の1台)。";
        private const string P1WasdOverviewWarning =
            "Overview・Resultは「参加者全員が右ボタンを押す」まで進みません。P2〜P4を操作できないこの配置では、"
            + "そこで止まります。開始地点は MiniGame にしてください。";
        private const string AllControllersHelp =
            "Play開始後に接続画面が出ます。各自のコントローラー(Proコン・Joy-Con・ゲームパッド)のボタンを押すと、"
            + "空いているP1〜へ順に割り当てられます。全員そろったら、いずれかのプレイヤーが左ボタン(ProコンはY、右Joy-ConはB、左Joy-Conは十字キー上)かEnterで開始します。\n"
            + "上ボタン(ProコンはX、右Joy-ConはY、左Joy-Conは十字キー右)で、割り当て済みのコントローラーを外せます。この入力ではキーボードは使えません。";
        private const string ReuseLastControllersLabel = "前回の割り当てを使う";
        private const string ReuseLastControllersTooltip =
            "ONにすると、前回の割り当てのうち、まだ接続中のコントローラーを同じプレイヤー番号へ自動で割り当てます。"
            + "全員分そろえば接続画面を飛ばし、足りない分(スリープで外れたものなど)だけ画面で押し直します。Editorを再起動すると忘れます。";

        private MiniGameDefinition[] _miniGameDefinitions = Array.Empty<MiniGameDefinition>();
        private string[] _miniGameNames = Array.Empty<string>();
        private int _selectedIndex;
        private TestEntryPoint _entryPoint = TestEntryPoint.MiniGame;
        private int _playerCount = DefaultPlayerCount;
        private TestInputSource _inputSource = TestInputSource.Keyboard;
        private TestKeyboardLayout _keyboardLayout = TestKeyboardLayout.Standard;
        private bool _reuseLastControllers;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// エディタ起動・スクリプト再コンパイルのたびに、開いているシーンに関わらず
        /// Playを押したら必ずBootstrapシーンから始まるようにする。
        /// </summary>
        [InitializeOnLoadMethod]
        private static void PinPlayModeStartScene()
        {
            SceneAsset bootstrapScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapScenePath);
            if (bootstrapScene == null) return;
            if (EditorSceneManager.playModeStartScene == bootstrapScene) return;

            EditorSceneManager.playModeStartScene = bootstrapScene;
        }

        [MenuItem("Party/Test Launcher")]
        private static void Open()
        {
            GetWindow<TestLauncherWindow>("Test Launcher");
        }

        private void OnEnable()
        {
            _reuseLastControllers = TestLaunchSelection.ReuseLastControllers;
            RefreshMiniGameList();
            RestoreLastSelection();
        }

        /// <summary>
        /// 再コンパイルやウィンドウの開き直しで、private フィールドの選択内容が初期値に戻るため、
        /// 最後にテストプレイした内容を<see cref="TestLaunchSelection"/>から戻す。
        /// </summary>
        private void RestoreLastSelection()
        {
            if (!TestLaunchSelection.TryGetLast(
                    out MiniGameDefinition miniGame, out TestEntryPoint entryPoint, out int playerCount,
                    out TestInputSource inputSource, out TestKeyboardLayout keyboardLayout))
            {
                return;
            }

            SelectDefinition(miniGame);
            _entryPoint = entryPoint;
            _playerCount = playerCount;
            _inputSource = inputSource;
            _keyboardLayout = keyboardLayout;
        }

        /// <summary>一覧の中から指定のミニゲームを選ぶ。一覧に無いときは選択を変えない。</summary>
        private void SelectDefinition(MiniGameDefinition definition)
        {
            int index = Array.IndexOf(_miniGameDefinitions, definition);
            if (index >= 0) _selectedIndex = index;
        }

        private void RefreshMiniGameList()
        {
            // 並びが変わっても同じミニゲームを選び続けるため、更新前の選択を覚えておく。
            MiniGameDefinition previous = _selectedIndex < _miniGameDefinitions.Length
                ? _miniGameDefinitions[_selectedIndex]
                : null;

            string[] guids = AssetDatabase.FindAssets("t:MiniGameDefinition");
            _miniGameDefinitions = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MiniGameDefinition>)
                .Where(definition => definition != null)
                .OrderBy(definition => definition.GameName)
                .ToArray();
            _miniGameNames = _miniGameDefinitions
                .Select(definition => definition.GameName)
                .ToArray();

            _selectedIndex = 0;
            if (previous != null) SelectDefinition(previous);
        }

        private void OnGUI()
        {
            if (GUILayout.Button("一覧を更新")) RefreshMiniGameList();

            if (_miniGameDefinitions.Length == 0)
            {
                EditorGUILayout.HelpBox("MiniGameDefinitionアセットが見つかりません。", MessageType.Warning);
                return;
            }

            _selectedIndex = EditorGUILayout.Popup("ミニゲーム", _selectedIndex, _miniGameNames);
            MiniGameDefinition selected = _miniGameDefinitions[_selectedIndex];

            _entryPoint = (TestEntryPoint)EditorGUILayout.EnumPopup("開始地点", _entryPoint);

            _playerCount = EditorGUILayout.IntSlider(
                "人数", _playerCount, selected.MinPlayerCount, selected.MaxPlayerCount);

            _inputSource = (TestInputSource)EditorGUILayout.EnumPopup("入力", _inputSource);
            if (_inputSource == TestInputSource.Keyboard)
            {
                _keyboardLayout = (TestKeyboardLayout)EditorGUILayout.EnumPopup("P1のキー配置", _keyboardLayout);
                EditorGUILayout.HelpBox(KeyboardLayoutHelp(_keyboardLayout), MessageType.None);

                if (_keyboardLayout == TestKeyboardLayout.P1Wasd && _entryPoint == TestEntryPoint.Overview)
                {
                    EditorGUILayout.HelpBox(P1WasdOverviewWarning, MessageType.Warning);
                }
            }
            else
            {
                _reuseLastControllers = EditorGUILayout.Toggle(
                    new GUIContent(ReuseLastControllersLabel, ReuseLastControllersTooltip), _reuseLastControllers);
                EditorGUILayout.HelpBox(AllControllersHelp, MessageType.None);
            }

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (GUILayout.Button("このミニゲームをテストプレイ"))
                {
                    TestLaunchSelection.ReuseLastControllers = _reuseLastControllers;
                    TestLaunchSelection.SetPending(selected, _entryPoint, _playerCount, _inputSource, _keyboardLayout);
                    PinPlayModeStartScene();
                    EditorApplication.isPlaying = true;
                }
            }
        }

        private static string KeyboardLayoutHelp(TestKeyboardLayout layout)
        {
            return layout == TestKeyboardLayout.P1Wasd ? P1WasdHelp : StandardHelp;
        }
    }
}
