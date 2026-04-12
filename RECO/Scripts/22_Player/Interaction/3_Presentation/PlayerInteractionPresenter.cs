using UnityEngine;

using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Character;

namespace RECO.Player
{
    public class PlayerInteractionPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly PlayerInteractionModel _interactionModel;
        private readonly CharacterMovementModel _movementModel; // 向きを知るために必要
        private readonly IPlayerInteractionView _interactionView;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public PlayerInteractionPresenter(
            PlayerInteractionModel interactionModel,
            CharacterMovementModel movementModel,
            IPlayerInteractionView interactionView)
        {
            _interactionModel = interactionModel;
            _movementModel = movementModel;
            _interactionView = interactionView;
        }

        void IStartable.Start()
        {
            _interactionModel.OnInteractRequested
                .Subscribe(_ => DetectAndInteract())
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        private void DetectAndInteract()
        {
            // 1. 今向いている方向を取得
            Vector2 direction = _movementModel.FacingDirection.CurrentValue;

            // 2. Viewを使って目の前のオブジェクトを探す
            var target = _interactionView.TryInteract(direction);
        }
    }
}
