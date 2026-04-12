using UnityEngine;

using R3;

namespace RECO.Core
{
    public interface IMovementInput
    {
        ReadOnlyReactiveProperty<Vector2> MoveDirection { get; }
    }
}
