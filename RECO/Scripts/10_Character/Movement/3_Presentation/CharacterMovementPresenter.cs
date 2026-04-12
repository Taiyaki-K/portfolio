using System;

using R3;
using VContainer.Unity;

namespace RECO.Character
{
    public class CharacterMovementPresenter : IStartable, IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly CharacterMovementModel _movementModel;
        private readonly ICharacterMovementView _movementView;
        private readonly ICharacterAnimationView _animationView;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public CharacterMovementPresenter(
            CharacterMovementModel movementModel, 
            ICharacterMovementView movementView, 
            ICharacterAnimationView animationView)
        {
            _movementModel = movementModel;
            _movementView = movementView;
            _animationView = animationView;
        }

        void IStartable.Start()
        {
            // movementModelの速度変化をviewに伝える
            _movementModel.MovementVelocity
                .Subscribe(velocity => _movementView.UpdateVelocity(velocity))
                .AddTo(ref _bag);

            // ワープ時の処理をviewに伝える
            _movementModel.OnWarp
                .Subscribe(pos => _movementView.SetPosition(pos))
                .AddTo(ref _bag);

            // アニメーション連携
            Observable.CombineLatest(
                _movementModel.IsMoving,
                _movementModel.FacingDirection,
                (isMoving, dir) => (isMoving, dir) // タプル化
            )
            .Subscribe(tuple =>
            {
                _animationView.UpdateMoveAnimation(tuple.isMoving, tuple.dir);
            })
            .AddTo(ref _bag);
        }

        public void Dispose() => _bag.Dispose();
    }
}
