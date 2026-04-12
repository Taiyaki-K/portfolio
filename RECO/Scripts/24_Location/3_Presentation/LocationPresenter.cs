using System.Linq;

using MessagePipe;
using R3;
using VContainer.Unity;

using RECO.Core;
using System.Runtime.CompilerServices;

namespace RECO.Location
{
    public class LocationPresenter : IStartable, System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IPortalSettings _settings;
        private readonly LocationModel _model;
        private readonly IPortalManager _portalManager;
        private readonly IPublisher<PlayerWarpEvent> _publisher;
        private readonly ISubscriber<PlayerWarpEvent> _subscriber;
        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public LocationPresenter(
            IPortalSettings settings,
            LocationModel model,
            IPortalManager portalManager,
            IPublisher<PlayerWarpEvent> publisher,
            ISubscriber<PlayerWarpEvent> subscriber // 自分が出したイベントも受け取る
            )
        {
            _settings = settings;
            _model = model;
            _portalManager = portalManager;
            _publisher = publisher;
            _subscriber = subscriber;
        }

        void IStartable.Start()
        {
            // ポータルに入った時の処理(PortalView => Event)
            _portalManager.OnWarpRequested
                .ThrottleFirst(System.TimeSpan.FromSeconds(_settings.PortalCooldown)) // プレイ中に変更してもイベント購読なので
                .Subscribe(x =>                                                       // 適用されないことに注意
                {
                    _publisher.Publish(new PlayerWarpEvent(x.Location, x.Position, x.Direction));
                })
                .AddTo(ref _bag);

            // Event => Model
            _subscriber
                .Subscribe(ev => _model.SetLocation(ev.NextLocation))
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();
    }
}
