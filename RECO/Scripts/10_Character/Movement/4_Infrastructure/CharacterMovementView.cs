using UnityEngine;

namespace RECO.Character
{
    public class CharacterMovementView : MonoBehaviour ,ICharacterMovementView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private Rigidbody2D _rb;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public void UpdateVelocity(Vector2 velocity)
        {
            _rb.linearVelocity = velocity;
        }

        public void SetPosition(Vector2 position)
        {
            _rb.position = position;
        }
    }
}
