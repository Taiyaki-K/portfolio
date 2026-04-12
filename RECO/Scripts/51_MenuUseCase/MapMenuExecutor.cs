using System;

using UnityEngine;
using R3;
using MessagePipe;
using VContainer.Unity;

using RECO.Core;
using RECO.Menu;

namespace RECO.MenuUseCase
{
    /// <summary>
    /// UI（Menu層）から発行されるFastTravel要求を受け取り、条件を満たせば実行するクラス
    /// </summary>
    public class MapMenuExecutor : IStartable, IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ISubscriber<FastTravelRequestEvent> _requestSubscriber;
        private readonly IPublisher<PlayerWarpEvent> _warpPublisher;
        private readonly ICanExecuteFastTravel _condition;
        private readonly MenuModel _menuModel;

        private R3.DisposableBag _bag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MapMenuExecutor(
            ISubscriber<FastTravelRequestEvent> requestSubscriber,
            IPublisher<PlayerWarpEvent> warpPublisher,
            ICanExecuteFastTravel condition,
            MenuModel menuModel)
        {
            _requestSubscriber = requestSubscriber;
            _warpPublisher = warpPublisher;
            _condition = condition;
            _menuModel = menuModel;
        }

        void IStartable.Start()
        {
            _requestSubscriber.Subscribe(request => ExecuteFastTravel(request.Location))
                .AddTo(ref _bag);
        }

        void IDisposable.Dispose() => _bag.Dispose();

        private void ExecuteFastTravel(LocationType targetLocation)
        {
            // 60_GameState に実装された判定処理をDIP経由で呼び出す
            // TODO: ワープできない旨を表示しないといけない
            if (!_condition.CanFastTravel())
                return;

            // TODO: Warp先となる正確な座標(Position)は、マップ遷移システム側で調整を行えるように
            // とりあえずVector2.zeroとして発行する
            _warpPublisher.Publish(new PlayerWarpEvent(targetLocation, Vector2.zero, Vector2.down));

            // メニューを閉じて元のゲームプレイ状態へ戻す
            // TODO: ここもGameStateの変更が必要
            _menuModel.Close();
        }
    }
}
