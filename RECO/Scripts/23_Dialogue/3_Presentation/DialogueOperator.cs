using MessagePipe;
using R3;
using RECO.Core;
using VContainer.Unity;

namespace RECO.Dialogue
{
    public class DialogueOperator : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ISubscriber<AdvanceInputEvent> _advanceSubscriber;
        private readonly DialogueModel _dialogueModel;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public DialogueOperator(ISubscriber<AdvanceInputEvent> advanceSubscriber, DialogueModel dialogueModel)
        {
            _advanceSubscriber = advanceSubscriber;
            _dialogueModel = dialogueModel;
        }

        void IStartable.Start()
        {
            // OnAdvanceが入力されたらModelに通知する
            _advanceSubscriber
                .Subscribe(_ => _dialogueModel.Interact())
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
