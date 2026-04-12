namespace RECO.Core
{
    public enum InputModeType
    {
        Field, // マップ散策
        Message, // 会話送り・選択肢
        UI,       // メニュー操作
        None      // 完全停止（ロード中など）
    }
}
