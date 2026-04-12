using VContainer;

using RECO.Core;
using RECO.MenuUseCase;

namespace RECO.GameState
{
    /// <summary>
    /// MenuUseCase層から依存を逆転（DIP）させて呼び出される、FastTravelの実行条件を判定するクラス
    /// </summary>
    public class FastTravelConditionProvider : ICanExecuteFastTravel
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameStateModel _stateModel;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public FastTravelConditionProvider(GameStateModel stateModel)
        {
            _stateModel = stateModel;
        }

        public bool CanFastTravel()
        {
            // 現在のGameStateのスタックの中にDialogueが含まれていなければ実行可能とする
            return !_stateModel.ContainsState(GameStateType.Dialogue);
        }
    }
}
