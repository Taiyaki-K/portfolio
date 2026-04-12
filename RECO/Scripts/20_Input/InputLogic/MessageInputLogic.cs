using R3;
using MessagePipe;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Input
{
    public class MessageInputLogic : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameInput.MessageActions _actions;
        private readonly IPublisher<AdvanceInputEvent> _advancePublisher;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MessageInputLogic(GameInput input, IPublisher<AdvanceInputEvent> advancePublisher)
        {
            _actions = input.Message;
            _advancePublisher = advancePublisher;
        }

        void IStartable.Start()
        {
            _actions.Advance.PerformedAsObservable()
                .Subscribe(_ => _advancePublisher.Publish(new AdvanceInputEvent()))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
