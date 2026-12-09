namespace Party.AppCore
{
    /// <summary>
    /// プレイヤーIndex(0始まり)を画面表示用の名前("P1" 等)に変換する。
    /// 表示上のプレイヤー番号を1始まりに統一するための小さなヘルパー。
    /// </summary>
    public static class PlayerLabelHelper
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int FirstPlayerNumber = 1;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>プレイヤーIndexを "P1" 形式の表示名にする。</summary>
        public static string For(int playerIndex)
        {
            return $"P{playerIndex + FirstPlayerNumber}";
        }
    }
}
