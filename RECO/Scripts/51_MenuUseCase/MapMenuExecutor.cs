using System;

using UnityEngine;
using R3;
using MessagePipe;
using VContainer.Unity;

using RECO.Core;
using RECO.Menu;
using RECO.Location;

namespace RECO.MenuUseCase
{
    /// <summary>
    /// UI（Menu層）から発行されるFastTravel要求を受け取り、条件を満たせば実行するクラス
    /// </summary>
    public class MapMenuExecutor : IRequestHandler<FastTravelRequest, FastTravelResponse>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly IPublisher<PlayerWarpEvent> _warpPublisher;
        private readonly ICanExecuteFastTravel _condition;
        private readonly LocationSpotManager _spotManager;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public MapMenuExecutor(
            IPublisher<PlayerWarpEvent> warpPublisher,
            ICanExecuteFastTravel condition,
            LocationSpotManager spotManager)
        {
            _warpPublisher = warpPublisher;
            _condition = condition;
            _spotManager = spotManager;
        }

        public FastTravelResponse Invoke(FastTravelRequest request)
        {
            // システム的に不可能な場合
            if (!_condition.CanFastTravel())
                return new FastTravelResponse(false, "今はワープできない");

            LocationSpotRoot root = _spotManager.GetRoot(request.Target);
            Transform spotTrans = (root != null) ? root.DefaultSpawnPoint : null;

            // 意図しないエラー
            if (spotTrans == null)
            {
                Debug.LogError($"ワープ先のデフォルトスポーンポイントが見つかりません: {request.Target}");
                return new FastTravelResponse(false, "ワープ先のスポットが見つかりませんでした");
            }

            // 成功時
            _warpPublisher.Publish(new PlayerWarpEvent(request.Target, spotTrans.position, spotTrans.up));
            return new FastTravelResponse(true);
        }
    }
}
