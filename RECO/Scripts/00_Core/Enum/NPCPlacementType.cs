namespace RECO.Core
{
    public enum NPCPlacementType
    {
        None,           // どこにもいない
        Default,        // Layer 3: デフォルトの雑談スポーン（通常アイコン）
        ScheduleEvent,  // Layer 3: フラグ条件付きのスケジュール（小さな！マーク等）
        OverrideEvent,  // Layer 2: 重要なイベント（大きな！マーク等）
        TempEvent       // Layer 1のイベント
    }
}