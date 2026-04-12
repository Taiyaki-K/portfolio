using System;

using UnityEngine;

using RECO.Core;

namespace RECO.Location
{
    /// <summary>
    /// 現在、LocationViewとLocationPresenterでのみ使用されている。
    /// </summary>
    [Serializable]
    public struct LocationPoint : IEquatable<LocationPoint>
    {
        public LocationType Location;
        public Vector2 Position;
        public Vector2 Direction;

        public LocationPoint(LocationType location, Vector2 position, Vector2 direction)
        {
            Location = location;
            Position = position;
            Direction = direction;
        }

        // ReactivePropertyで値の変化を検知するためにEqualsの実装推奨
        public bool Equals(LocationPoint other)
        {
            return Location == other.Location && Position == other.Position;
        }

        // 静的な「無効値」を持っておくと便利
        public static LocationPoint None => new LocationPoint(LocationType.None, Vector2.zero, Vector2.down);
    }
}
