using MessagePipe;
using R3;
using VContainer.Unity;

namespace RECO.Menu
{
    public class MapMenuPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IMapMenuView _view;
        private readonly MenuModel _menuModel;
        private readonly IRequestHandler<FastTravelRequest, FastTravelResponse> _fastTravelHandler;

        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MapMenuPresenter(
            IMapMenuView view,
            MenuModel menuModel,
            IRequestHandler<FastTravelRequest, FastTravelResponse> fastTravelHandler)
        {
            _view = view;
            _menuModel = menuModel;
            _fastTravelHandler = fastTravelHandler;
        }

        void IStartable.Start()
        {
            // Viewからボタン入力が来た時
            _view.OnRequestFastTravel
                .Subscribe(location =>
                {
                    // UseCaseに依頼を投げて結果を受け取る
                    FastTravelResponse response = _fastTravelHandler.Invoke(new FastTravelRequest(location));

                    if (response.IsSuccess)
                    {
                        // 成功時：全メニューを閉じてGameStateをPopさせる
                        _menuModel.RequestCloseAll();
                    }
                    else
                    {
                        // 失敗時：Viewにエラー表示を命令する
                        _view.ShowToast(response.ErrorMessage);
                    }
                })
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}