using RECO.Core;

namespace RECO.Dialogue
{
    public enum DialogueState
    {
        Idle,           // 会話していない
        Printing,       // 文字送り中
        WaitingForNext, // 読み終わり（入力待ち）
        Selecting       // 選択肢選び中
    }
}
