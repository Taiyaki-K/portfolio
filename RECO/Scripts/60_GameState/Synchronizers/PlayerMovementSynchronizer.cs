using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Player;

namespace RECO.GameState
{
    public class PlayerMovementSynchronizer : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameStateModel _gameStateModel;
        private readonly PlayerMovementOperator _playerMovementOperator;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public PlayerMovementSynchronizer(
            GameStateModel gameStateModel,
            PlayerMovementOperator playerOperator)
        {
            _gameStateModel = gameStateModel;
            _playerMovementOperator = playerOperator;
        }

        void IStartable.Start()
        {
            _gameStateModel.CurrentState
                .Subscribe(state =>
                {
                    // 探索中のみPlayer操作を許可する
                    // (Facadeからの操作はOperator外で行うため、これはユーザー入力の許可フラグとなる)
                    bool isInputActive = (state == GameStateType.Exploration);
                    _playerMovementOperator.IsInputActive.Value = isInputActive;
                })
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}