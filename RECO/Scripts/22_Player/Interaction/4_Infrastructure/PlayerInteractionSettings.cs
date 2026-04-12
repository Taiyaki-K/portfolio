using UnityEngine;

namespace RECO.Player
{
    [CreateAssetMenu(fileName = "PlayerInteractionSettings", menuName = "RECO/System/PlayerInteractionSettings")]
    public class PlayerInteractionSettings : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private float _detectDistance = 1.0f;
        [SerializeField] private LayerMask _interactLayer;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public float DetectDistance => _detectDistance;
        public LayerMask InteractLayer => _interactLayer;
    }
}
