using UnityEngine;

using MessagePipe;
using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Character;

namespace RECO.Player
{
    public class PlayerMovementOperator : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IMovementInput _movementInput;
        private readonly CharacterMovementModel _movementModel;
        private readonly ISubscriber<PlayerWarpEvent> _warpSubscriber;
        private readonly ReactiveProperty<bool> _isInputActive;

        private R3.DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>
        /// 外部（Synchronizer）から操作される、入力受付スイッチ
        /// </summary>
        public ReactiveProperty<bool> IsInputActive => _isInputActive;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public PlayerMovementOperator(
                    IMovementInput movementInput,
                    CharacterMovementModel movementModel,
                    ISubscriber<PlayerWarpEvent> warpSubscriber
                    )
        {
            // 代入
            _movementInput = movementInput;
            _movementModel = movementModel;
            _warpSubscriber = warpSubscriber;

            // 初期化
            _isInputActive = new ReactiveProperty<bool>(false)
                .AddTo(ref _bag);
        }

        void IStartable.Start()
        {
            Observable.EveryUpdate(UnityFrameProvider.FixedUpdate)
                .Where(_ => _isInputActive.Value)
                .Subscribe(_ => _movementModel.Move(_movementInput.MoveDirection.CurrentValue))
                .AddTo(ref _bag);

            _isInputActive
                .Subscribe(_ => _movementModel.Move(Vector2.zero))
                .AddTo(ref _bag);

            _warpSubscriber
                .Subscribe(ev => _movementModel.Warp(ev.Position, ev.Direction))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
