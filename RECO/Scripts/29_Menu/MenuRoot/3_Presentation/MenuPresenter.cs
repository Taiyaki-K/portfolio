using R3;
using VContainer.Unity;

using RECO.Core;

namespace RECO.Menu
{
    public class MenuPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly MenuModel _menuModel;
        private readonly IMenuCanvasView _menuView;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MenuPresenter(
            MenuModel menuModel,
            IMenuCanvasView menuView
            )
        {
            _menuModel = menuModel;
            _menuView = menuView;
        }

        void IStartable.Start()
        {
            // ---------------------------------------------
            // Model => View
            // ---------------------------------------------
            // ModelのCurrentが変わったらViewのパネルを切り替える
            _menuModel.CurrentMenu
                .Subscribe(type =>
                {
                    bool isVisible = (type != MenuType.None);
                    _menuView.SetVisible(isVisible);

                    if (isVisible)
                        _menuView.UpdatePanel(type);
                })
                .AddTo(ref _bag);

            // ---------------------------------------------
            // View => Model
            // ---------------------------------------------
            _menuView.OnRequestOpen
                .Subscribe(type => _menuModel.Push(type))
                .AddTo(ref _bag);

            _menuView.OnRequestBack
                .Subscribe(_ => _menuModel.Back())
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
