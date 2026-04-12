using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Character
{
    public class CharacterFacade : ICharacterFacade, IInitializable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly CharacterType _characterType;
        private readonly CharacterMovementModel _movementModel;
        private readonly CharacterActingModel _actingModel;
        private readonly CharacterRegistry _registry;

        private readonly CancellationTokenSource _disposeCts;
        private DisposableBag _bag = new();
        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public CharacterFacade(
            CharacterType characterType,
            CharacterMovementModel movementModel,
            CharacterActingModel actingModel,
            CharacterRegistry registry)
        {
            // 代入
            _characterType = characterType;
            _movementModel = movementModel;
            _actingModel = actingModel;
            _registry = registry;

            // 初期化
            _disposeCts = new CancellationTokenSource()
                .AddToWithCancel(ref _bag);
        }

        void IInitializable.Initialize()
        {
            _registry.Register(_characterType, this);
        }

        void System.IDisposable.Dispose()
        {
            _registry.Unregister(_characterType);
            _bag.Dispose();
        }

        // =================================================
        //  演出用API
        // =================================================
        public void Walk(Vector2 direction) => _movementModel.Move(direction);
        public void Stop() => _movementModel.Move(Vector2.zero);
        public void Warp(Vector2 p, Vector2 d) => _movementModel.Warp(p, d);
        public void SetDirection(Vector2 d) => _movementModel.SetFacingDirection(d);

        public async UniTask PlayActingAsync(string stateName, CancellationToken ct = default)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);
            await _actingModel.PlayAsync(stateName, linkedCts.Token);
        }

        public void PlayActingFireAndForget(string stateName)
        {
            _actingModel.PlayAsync(stateName, _disposeCts.Token).Forget();
        }
    }
}
