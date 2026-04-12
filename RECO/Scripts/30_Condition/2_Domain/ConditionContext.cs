using RECO.Story;
using R3;

namespace RECO.Condition
{
    /// <summary>
    /// 条件評価に必要なモデル一式を渡すためのクラス
    /// </summary>
    public class ConditionContext
    {
        public StoryPhaseModel PhaseModel { get; }
        public StoryFlagModel FlagModel { get; }

        // 将来的に追加するもの:
        // public InventoryModel InventoryModel { get; }
        // public RelationshipModel RelationshipModel { get; }

        public Observable<Unit> OnConditionChanged { get; } // 条件に関するデータが更新されたら発行されるイベント

        public ConditionContext(StoryPhaseModel phaseModel, StoryFlagModel flagModel)
        {
            PhaseModel = phaseModel;
            FlagModel = flagModel;

            // 各モデルの更新イベントをここで一つにまとめる
            OnConditionChanged = Observable.Merge(
                phaseModel.CurrentPhase.AsUnitObservable(),
                flagModel.OnFlagsChanged
            );
        }
    }
}