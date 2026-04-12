using R3;
using MessagePipe;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Input
{
    public class GlobalInputLogic : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameInput.GlobalActions _actions;
        private readonly IPublisher<ToggleMenuInputEvent> _menuPublisher;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public GlobalInputLogic(GameInput input, IPublisher<ToggleMenuInputEvent> menuPublisher)
        {
            _actions = input.Global;
            _menuPublisher = menuPublisher;
        }

        void IStartable.Start()
        {
            _actions.ToggleMenu.PerformedAsObservable()
                .Subscribe(_ => _menuPublisher.Publish(new ToggleMenuInputEvent()))
                .AddTo(ref _bag);

            // ★重要：Globalはここで有効化し、SetInputModeの影響を受けないようにする
            _actions.Enable();
        }

        void System.IDisposable.Dispose()
        {
            // ★重要：Globalはここで無効化する
            _actions.Disable();
            _bag.Dispose();
        }
    }
}
