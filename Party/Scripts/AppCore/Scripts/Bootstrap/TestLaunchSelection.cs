#if UNITY_EDITOR
using System;
using System.Collections.Generic;

using UnityEditor;

namespace Party.AppCore
{
    /// <summary>テストランチャーでの起動地点。</summary>
    public enum TestEntryPoint
    {
        Overview,
        MiniGame,
    }

    /// <summary>
    /// テストランチャー(Editorウィンドウ)で選んだ内容を、Playモード開始をまたいで
    /// <see cref="BootstrapEntryPoint"/> へ橋渡しするための一時保存領域。
    /// <see cref="SessionState"/> を使うため、Editorを再起動すると消える(意図的)。
    /// TestLauncherWindowはEditorアセンブリ側でコンパイルされるため、internalではアクセスできずpublicにしている。
    /// </summary>
    public static class TestLaunchSelection
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string PendingKey = "Party.TestLauncher.Pending";
        private const string MiniGameGuidKey = "Party.TestLauncher.MiniGameGuid";
        private const string EntryPointKey = "Party.TestLauncher.EntryPoint";
        private const string PlayerCountKey = "Party.TestLauncher.PlayerCount";
        private const string KeyboardLayoutKey = "Party.TestLauncher.KeyboardLayout";
        private const string InputSourceKey = "Party.TestLauncher.InputSource";
        private const string ReuseLastControllersKey = "Party.TestLauncher.ReuseLastControllers";
        private const string LastControllerIdsKey = "Party.TestLauncher.LastControllerIds";
        private const char ControllerIdSeparator = ',';
        private const bool DefaultReuseLastControllers = true;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>
        /// 「全員コントローラー」で、前回の割り当て(<see cref="TryGetLastControllerIds"/>)を再利用するか。
        /// 1回のPlayだけの選択ではなく設定なので、<see cref="TryConsumePending"/> では消えない。
        /// </summary>
        public static bool ReuseLastControllers
        {
            get => SessionState.GetBool(ReuseLastControllersKey, DefaultReuseLastControllers);
            set => SessionState.SetBool(ReuseLastControllersKey, value);
        }

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 「全員コントローラー」の接続画面を抜けたときの割り当て(P1から順のデバイスID)を保存する。
        /// Editorを再起動すると消える。デバイスIDは、コントローラーがスリープや再接続をすると変わることがある。
        /// </summary>
        public static void SaveLastControllerIds(IReadOnlyList<int> deviceIds)
        {
            string[] texts = new string[deviceIds.Count];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = deviceIds[i].ToString();
            }

            SessionState.SetString(LastControllerIdsKey, string.Join(ControllerIdSeparator, texts));
        }

        /// <summary>保存されている前回の割り当て(P1から順のデバイスID)を取り出す。無い・壊れているときは false。</summary>
        public static bool TryGetLastControllerIds(out int[] deviceIds)
        {
            deviceIds = Array.Empty<int>();

            string saved = SessionState.GetString(LastControllerIdsKey, string.Empty);
            if (string.IsNullOrEmpty(saved)) return false;

            string[] texts = saved.Split(ControllerIdSeparator);
            int[] parsed = new int[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                if (!int.TryParse(texts[i], out parsed[i])) return false;
            }

            deviceIds = parsed;
            return true;
        }

        /// <summary>テストランチャーのウィンドウから、次のPlay開始時に使う選択内容を保存する。</summary>
        public static void SetPending(
            MiniGameDefinition miniGame, TestEntryPoint entryPoint, int playerCount,
            TestInputSource inputSource, TestKeyboardLayout keyboardLayout)
        {
            string assetPath = AssetDatabase.GetAssetPath(miniGame);
            string guid = AssetDatabase.AssetPathToGUID(assetPath);

            SessionState.SetString(MiniGameGuidKey, guid);
            SessionState.SetInt(EntryPointKey, (int)entryPoint);
            SessionState.SetInt(PlayerCountKey, playerCount);
            SessionState.SetInt(InputSourceKey, (int)inputSource);
            SessionState.SetInt(KeyboardLayoutKey, (int)keyboardLayout);
            SessionState.SetBool(PendingKey, true);
        }

        /// <summary>
        /// 保存されている選択内容を取り出す。一度取り出すと消費され、次回は false になる
        /// (通常のPlayモード開始やビルドで誤って古い選択を引きずらないため)。
        /// </summary>
        public static bool TryConsumePending(
            out MiniGameDefinition miniGame, out TestEntryPoint entryPoint, out int playerCount,
            out TestInputSource inputSource, out TestKeyboardLayout keyboardLayout)
        {
            miniGame = null;
            entryPoint = TestEntryPoint.MiniGame;
            playerCount = 0;
            inputSource = TestInputSource.Keyboard;
            keyboardLayout = TestKeyboardLayout.Standard;

            if (!SessionState.GetBool(PendingKey, false)) return false;
            SessionState.SetBool(PendingKey, false);

            return TryGetLast(out miniGame, out entryPoint, out playerCount, out inputSource, out keyboardLayout);
        }

        /// <summary>
        /// 最後に <see cref="SetPending"/> で保存された選択内容を、消費せずに取り出す。
        /// テストランチャーのウィンドウが作り直されたとき(再コンパイル・開き直し)に、前回の選択へ戻すために使う。
        /// ミニゲームのアセットが削除されているなどで取り出せないときは false。
        /// </summary>
        public static bool TryGetLast(
            out MiniGameDefinition miniGame, out TestEntryPoint entryPoint, out int playerCount,
            out TestInputSource inputSource, out TestKeyboardLayout keyboardLayout)
        {
            entryPoint = (TestEntryPoint)SessionState.GetInt(EntryPointKey, (int)TestEntryPoint.MiniGame);
            playerCount = SessionState.GetInt(PlayerCountKey, 0);
            inputSource = (TestInputSource)SessionState.GetInt(InputSourceKey, (int)TestInputSource.Keyboard);
            keyboardLayout = (TestKeyboardLayout)SessionState.GetInt(KeyboardLayoutKey, (int)TestKeyboardLayout.Standard);

            string guid = SessionState.GetString(MiniGameGuidKey, string.Empty);
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            miniGame = string.IsNullOrEmpty(assetPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<MiniGameDefinition>(assetPath);

            return miniGame != null;
        }
    }
}
#endif
