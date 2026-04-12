using UnityEngine;

namespace RECO.Player
{
    public interface IPlayerInteractionView
    {
        bool TryInteract(Vector2 direction);
    }
}
