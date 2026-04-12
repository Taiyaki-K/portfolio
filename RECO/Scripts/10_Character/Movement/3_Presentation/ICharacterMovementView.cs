using UnityEngine;

namespace RECO.Character
{
    public interface ICharacterMovementView
    {
        void UpdateVelocity(Vector2 velocity);
        void SetPosition(Vector2 position);
    }
}
