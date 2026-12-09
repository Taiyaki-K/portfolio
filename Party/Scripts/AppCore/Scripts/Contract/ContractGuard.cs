using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 実行中に見つかった「決まりごと」の違反(例: 時間切れの処理で <c>FinishGame</c> を呼び忘れた)を報告する窓口。
    /// ConsoleへのエラーログはどのビルドでもLogErrorとして出し、EditorとDevelopment Buildでは画面上部に赤い帯も出す
    /// (Consoleを見ていなくても気づけるように。実体は <see cref="ContractViolationOverlay"/>)。
    /// 報告しても処理は止めない。違反の検知側は <c>ContractGuard.Report("何が悪いか、どう直すか", this)</c> を1行呼ぶだけでよい。
    /// Playしなくても分かる種類のミスは、Editorの検査ウィンドウ(MiniGameValidatorWindow)が見つける。
    /// </summary>
    public static class ContractGuard
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string LogPrefix = "[ルール違反]";

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 違反を報告する。Consoleにエラーを出し、EditorとDevelopment Buildでは画面にも赤い帯を出す。
        /// </summary>
        /// <param name="message">何が悪いか、どう直すか(1行で)。</param>
        /// <param name="context">Consoleでクリックしたときに選択されるオブジェクト。不要ならnull。</param>
        public static void Report(string message, Object context = null)
        {
            Debug.LogError($"{LogPrefix} {message}", context);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ContractViolationOverlay.Show(message);
#endif
        }
    }
}
