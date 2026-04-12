using Cysharp.Threading.Tasks;
using R3;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerInteractionModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private Subject<Unit> _onInteractRequestedSubject;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<Unit> OnInteractRequested => _onInteractRequestedSubject;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public PlayerInteractionModel()
        {
            _onInteractRequestedSubject = new Subject<Unit>()
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// Operatorから呼ばれる
        /// </summary>
        public void RequestInteract()
        {
            _onInteractRequestedSubject.OnNext(Unit.Default);
        }
    }
}
