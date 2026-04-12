using UnityEngine;

namespace RECO.Core
{
    /// <summary>
    /// プレイヤーがワープすべきタイミングで発行されるイベント
    /// </summary>
    public struct PlayerWarpEvent
    {
        public readonly LocationType NextLocation; // LocationModel更新用
        public readonly Vector2 Position;          // PlayerMovement移動用
        public readonly Vector2 Direction;         // PlayerMovement向き用

        public PlayerWarpEvent(LocationType location, Vector2 position, Vector2 direction)
        {
            NextLocation = location;
            Position = position;
            Direction = direction;
        }
    }
}