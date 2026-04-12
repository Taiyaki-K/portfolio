using UnityEngine;

using R3;

using RECO.Core;

namespace RECO.Input
{
    public class GameInputModel : IInputModeProvider, IInputModeController, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameInput _input;
        private readonly ReactiveProperty<InputModeType> _currentMode;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<InputModeType> CurrentMode => _currentMode;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public GameInputModel(GameInput input)
        {
            _input = input;
            _currentMode = new ReactiveProperty<InputModeType>(InputModeType.None)
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// InputSystemのマップ切替
        /// </summary>
        public void SetInputMode(InputModeType mode)
        {
            // GlobalInputはGlobalInputLogicで処理しているためここでは触らない
            _input.Field.Disable();
            _input.Message.Disable();
            _input.UI.Disable();

            switch (mode)
            {
                case InputModeType.Field:
                    _input.Field.Enable();
                    break;
                case InputModeType.Message:
                    _input.Message.Enable();
                    break;
                case InputModeType.UI:
                    _input.UI.Enable();
                    break;
                case InputModeType.None:
                    // 何も有効化しない
                    break;
            }
            _currentMode.Value = mode;
        }
    }
}
