using System.Threading;

using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

namespace RECO.Character
{
    public class CharacterActingExecutor : ICharacterActingExecutor, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ICharacterAnimationView _view;
        private readonly CancellationTokenSource _disposeCts;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public CharacterActingExecutor(ICharacterAnimationView view)
        {
            //代入
            _view = view;

            //初期化
            _disposeCts = new CancellationTokenSource()
                .AddToWithCancel(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();


        public async UniTask PlayAnimationAsync(string stateName, CancellationToken ct)
        {
            using var linkedCts = _disposeCts.CreateLinked(ct);

            await _view.PlayStateAsync(stateName, linkedCts.Token); // Viewの実装を呼び出す
        }
    }
}
