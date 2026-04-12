using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Menu;

namespace RECO.GameState
{
    public class MenuSynchronizer : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameStateModel _gameStateModel;
        private readonly MenuModel _menuModel;
        private readonly MenuOperator _menuOperator;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MenuSynchronizer(
            GameStateModel gameStateModel,
            MenuModel menuModel,
            MenuOperator menuOperator)
        {
            _gameStateModel = gameStateModel;
            _menuModel = menuModel;
            _menuOperator = menuOperator;
        }

        void IStartable.Start()
        {
            // ------------------------------------------------
            // State -> Model (状態が変わったらメニューを開閉する)
            // ------------------------------------------------
            _gameStateModel.CurrentState
                .Subscribe(state =>
                {
                    if (state == GameStateType.Menu)
                        _menuModel.Open();
                    else
                        _menuModel.Close();
                })
                .AddTo(ref _bag);

            // ------------------------------------------------
            // Operator -> State (トグル入力があったらStateを変える)
            // ------------------------------------------------
            _menuOperator.OnRequestToggleMenu
                .Subscribe(_ =>
                {
                    var current = _gameStateModel.CurrentState.CurrentValue;
                    if (current == GameStateType.Menu)
                    {
                        // Menu状態でTabを押されたため、Menu状態を抜ける
                        _gameStateModel.PopState();
                    }
                    else if (current == GameStateType.Exploration || current == GameStateType.Dialogue)
                    {
                        // 通常状態でTabを押されたため、Menu状態に入る
                        _gameStateModel.PushState(GameStateType.Menu);
                    }
                })
                .AddTo(ref _bag);

            // ------------------------------------------------
            // Model -> State (全てのメニューが閉じられたらStateを戻す)
            // ------------------------------------------------
            _menuModel.OnBackOutOfAllMenus
                .Where(_ => _gameStateModel.CurrentState.CurrentValue == GameStateType.Menu)
                .Subscribe(_ => _gameStateModel.PopState())
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}