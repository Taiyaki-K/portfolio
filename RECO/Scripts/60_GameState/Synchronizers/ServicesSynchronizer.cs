using R3;
using VContainer.Unity;

using RECO.Core;
using RECO.Services;

namespace RECO.GameState
{
    /// <summary>
    /// ゲーム全体に関わるルール（時間進行、入力モード）をStateに合わせて管理する
    /// </summary>
    public class ServicesSynchronizer : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly GameStateModel _gameStateModel;
        private readonly TimeScaleService _timeScaleService;
        private DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public ServicesSynchronizer(
            GameStateModel gameStateModel,
            TimeScaleService timeScaleService)
        {
            _gameStateModel = gameStateModel;
            _timeScaleService = timeScaleService;
        }

        void IStartable.Start()
        {
            // State => TimeScaleService
            _gameStateModel.CurrentState
                .Subscribe(state =>
                {
                    if (state == GameStateType.Menu)
                    {
                        _timeScaleService.SetTimeScale(0f);
                    }
                    else
                    {
                        _timeScaleService.SetTimeScale(1f);
                    }
                })
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}