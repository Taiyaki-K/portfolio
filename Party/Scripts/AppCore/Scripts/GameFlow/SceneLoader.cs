#if UNITY_EDITOR
using System.IO;
using System.Linq;
#endif

using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Party.AppCore
{
    /// <summary>
    /// シーンを名前で読み込む。ビルドでは、Build Settings(シーンの一覧)に登録されたシーンを通常どおり読み込む。
    /// Editorで再生しているときだけ、Build Settings に無いシーンも、プロジェクト内から同じ名前のシーンを探して読み込む。
    /// これにより、メンバーが自分のミニゲームのシーンを Build Settings に追加しなくても、Test Launcher でテストプレイできる
    /// (<c>EditorBuildSettings.asset</c> を全員が編集してGitで競合するのを避けるため)。
    /// </summary>
    internal static class SceneLoader
    {
        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>シーンを非同期で読み込む(現在のシーンと入れ替える)。</summary>
        public static AsyncOperation LoadAsync(string sceneName)
        {
#if UNITY_EDITOR
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                string scenePath = FindScenePathInProject(sceneName);
                if (scenePath != null)
                {
                    return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
                }
            }
#endif
            return SceneManager.LoadSceneAsync(sceneName);
        }

#if UNITY_EDITOR
        /// <summary>プロジェクト内から、ファイル名(拡張子なし)が <paramref name="sceneName"/> と完全に一致するシーンのパスを探す。無ければ null。</summary>
        private static string FindScenePathInProject(string sceneName)
        {
            string[] matchedPaths = AssetDatabase.FindAssets($"t:Scene {sceneName}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path) == sceneName)
                .ToArray();

            if (matchedPaths.Length > 1)
            {
                Debug.LogWarning($"[SceneLoader] '{sceneName}' という名前のシーンが複数あります。最初の {matchedPaths[0]} を使います。");
            }

            return matchedPaths.Length > 0 ? matchedPaths[0] : null;
        }
#endif
    }
}
