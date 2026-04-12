using MessagePipe;
using R3;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerInteractionOperator : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ISubscriber<InteractInputEvent> _interactSubscriber;
        private readonly PlayerInteractionModel _interactionModel;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public PlayerInteractionOperator(ISubscriber<InteractInputEvent> interactSubscriber, PlayerInteractionModel interactionModel)
        {
            _interactSubscriber = interactSubscriber;
            _interactionModel = interactionModel;
        }

        void IStartable.Start()
        {
            // Interactが入力されたらModelに通知する
            _interactSubscriber
                .Subscribe(_ => _interactionModel.RequestInteract())
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
