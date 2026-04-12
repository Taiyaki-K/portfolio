using UnityEngine;

using R3;
using MessagePipe;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Input
{
    public class FieldInputLogic : IMovementInput, IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameInput.FieldActions _actions;
        private readonly IPublisher<InteractInputEvent> _interactPublisher;
        private readonly ReactiveProperty<Vector2> _moveDirection;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<Vector2> MoveDirection => _moveDirection;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public FieldInputLogic(GameInput input, IPublisher<InteractInputEvent> interactPublisher)
        {
            _actions = input.Field;
            _interactPublisher = interactPublisher;
            _moveDirection = new ReactiveProperty<Vector2>(Vector2.zero)
                .AddTo(ref _bag);
        }

        void IStartable.Start()
        {
            Observable.EveryUpdate()
                .Select(_ => _actions.Move.ReadValue<Vector2>())
                .Subscribe(vector => _moveDirection.Value = vector)
                .AddTo(ref _bag);

            _actions.Interact.PerformedAsObservable()
                .Subscribe(_ => _interactPublisher.Publish(new InteractInputEvent()))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
