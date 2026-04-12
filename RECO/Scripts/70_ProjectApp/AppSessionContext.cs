namespace RECO.ProjectApp
{
    /// <summary>
    /// アプリケーション起動中、常に保持しておきたい一時データを管理するクラス。
    /// シーン遷移時のデータの受け渡し（手紙の受け渡し）場所として機能する。
    /// </summary>
    public class AppSessionContext
    {
        // =================================================
        // 次のシーンへ渡したいデータ (Request)
        // =================================================

        /// <summary>
        /// 次のシーンでロードすべきセーブデータのID。
        /// null の場合は「ニューゲーム」として扱う。
        /// </summary>
        public string TargetSaveDataId { get; set; } = null;

        /// <summary>
        /// デバッグ起動（特定の地点からスタートなど）かどうか
        /// </summary>
        public bool IsDebugLaunch { get; set; } = false;


        // =================================================
        // アプリ全体で共有したい設定 (Global State)
        // =================================================

        // 例: オプション設定の一時キャッシュなど
        // public float MasterVolume { get; set; } = 1.0f;


        /// <summary>
        /// データをリセットする（タイトルに戻った時などに呼ぶ）
        /// </summary>
        public void Clear()
        {
            TargetSaveDataId = null;
            IsDebugLaunch = false;
        }
    }
}