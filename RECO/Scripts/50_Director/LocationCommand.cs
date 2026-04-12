using MessagePipe;
using RECO.Core;
using RECO.Location;
using System;
using UnityEngine;
using VContainer;
using Yarn.Unity;

namespace RECO.Director
{
    public class LocationCommand : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static LocationCommand _instance;
        private IPublisher<PlayerWarpEvent> _publisher;
        private LocationSpotManager _spotManager;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(IPublisher<PlayerWarpEvent> publisher, LocationSpotManager spotManager)
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _publisher = publisher;
            _spotManager = spotManager;
        }

        /// <summary>
        /// 方向文字列を Vector2 に変換するヘルパー
        /// </summary>
        private static Vector2 ParseDirection(string dirStr)
        {
            return dirStr.ToLower() switch
            {
                "up" => Vector2.up,
                "down" => Vector2.down,
                "left" => Vector2.left,
                "right" => Vector2.right,
                _ => Vector2.down // デフォルトを下向きなどにしておく
            };
        }

        // ==========================================
        // Yarn Commands
        // ==========================================

        /// <summary>
        /// プレイヤーのロケーションを切り替えつつ指定座標にワープさせる
        /// 呼び出し例: <<location_warp Town 10.5 -5.0 down>>
        /// </summary>
        [YarnCommand("location_warp")]
        public static void WarpPlayerLocation(string locationStr, float x, float y, string directionStr)
        {
            if (_instance == null) return;

            // LocationTypeのパース
            if (!Enum.TryParse<LocationType>(locationStr, out var locationType))
            {
                Debug.LogWarning($"[LocationCommand] LocationType '{locationStr}' は存在しません。タイポの可能性があります。");
                return;
            }

            // 座標と向きの構築
            Vector2 targetPosition = new Vector2(x, y);
            Vector2 targetDirection = ParseDirection(directionStr);

            // イベント構造体の作成
            var warpEvent = new PlayerWarpEvent(locationType, targetPosition, targetDirection);

            // 発行
            _instance._publisher.Publish(warpEvent);
        }

        /// <summary>
        /// ロケーション移動 ＋ SpotName 指定でのワープ
        /// 呼び出し例: <<location_warp_spot F1_E_Club_Lit Desk_A>>
        /// </summary>
        [YarnCommand("location_warp_spot")]
        public static void WarpPlayerLocationToSpot(string locationStr, string spotName)
        {
            if (_instance == null || _instance._spotManager == null) return;

            // LocationTypeのパース
            if (!Enum.TryParse<LocationType>(locationStr, out var locationType))
            {
                Debug.LogWarning($"[LocationCommand] LocationType '{locationStr}' は存在しません。");
                return;
            }

            // 目的地の Root を取得
            var root = _instance._spotManager.GetRoot(locationType);
            if (root == null)
            {
                Debug.LogWarning($"[LocationCommand] ロケーション '{locationType}' の Root が見つかりません。");
                return;
            }

            // SpotName から Transform を取得
            Transform spotTrans = root.GetSpawnPoint(spotName);
            if (spotTrans == null) return;

            // 座標と向きを使って PlayerWarpEvent を発行
            var warpEvent = new PlayerWarpEvent(locationType, spotTrans.position, spotTrans.up);
            _instance._publisher.Publish(warpEvent);
        }
    }
}