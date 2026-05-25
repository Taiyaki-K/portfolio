using MessagePipe;
using R3;
using RECO.Core;
using VContainer.Unity;

namespace RECO.Menu
{
    public class MenuOperator : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ISubscriber<ToggleMenuInputEvent> _menuSubscriber;
        private readonly Subject<Unit> _onRequestToggleMenu;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<Unit> OnRequestToggleMenu => _onRequestToggleMenu;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MenuOperator(ISubscriber<ToggleMenuInputEvent> menuSubscriber)
        {
            // 代入
            _menuSubscriber = menuSubscriber;

            // 初期化
            _onRequestToggleMenu = new Subject<Unit>()
                .AddTo(ref _bag);
        }

        void IStartable.Start()
        {
            _menuSubscriber
                .Subscribe(_ => _onRequestToggleMenu.OnNext(Unit.Default))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
