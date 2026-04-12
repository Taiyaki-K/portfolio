using R3;
using VContainer.Unity;

using RECO.Core;

namespace RECO.GameState
{
    public class InputSynchronizer : IStartable, System.IDisposable
    {
        private readonly GameStateModel _gameStateModel;
        private readonly IInputModeController _inputController;
        private DisposableBag _bag = new();

        public InputSynchronizer(GameStateModel gameStateModel, IInputModeController inputController)
        {
            _gameStateModel = gameStateModel;
            _inputController = inputController;
        }

        void IStartable.Start()
        {
            // 状態が変わったら、対応する入力モードに切り替える（GameStateModel => GameInputProvider）
            _gameStateModel.CurrentState
                .Subscribe(state =>
                {
                    InputModeType targetMode = ConvertToInputMode(state);
                    _inputController.SetInputMode(targetMode);
                })
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// 変換ロジック：ここでゲーム状態と入力の対応関係を定義する
        /// </summary>
        private InputModeType ConvertToInputMode(GameStateType state)
        {
            return state switch
            {
                GameStateType.Exploration => InputModeType.Field,
                GameStateType.Dialogue => InputModeType.Message,
                GameStateType.Menu => InputModeType.UI,
                GameStateType.Cutscene => InputModeType.None,
                _ => InputModeType.None,
            };
        }
    }
}
