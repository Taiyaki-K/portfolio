using UnityEngine;

using RECO.Core;

namespace RECO.Player
{
    public class PlayerTriggerView : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            // 相手が「トリガー機能」を持っているか？
            if (other.TryGetComponent<ITriggerable>(out var trigger))
            {
                trigger.OnEnter();
            }
        }
    }
}
