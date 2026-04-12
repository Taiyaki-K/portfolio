using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Character
{
    [CreateAssetMenu(fileName = "CharacterMovementSettings", menuName = "RECO/System/CharacterMovementSettings")]
    public class CharacterMovementSettings : ScriptableObject, ICharacterMovementSettings
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        public enum LookDirection
        {
            Down,
            Up,
            Left,
            Right
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private float _moveSpeed = 5.0f;

        [Tooltip("初期化時、ワープ時などに向きが指定されていなかったときにデフォルトで向く方向")]
        [SerializeField] private LookDirection _defaultDirection = LookDirection.Down;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public float MoveSpeed => _moveSpeed;
        public Vector2 DefaultDirection => _defaultDirection switch
        {
            LookDirection.Down => new Vector2(0, -1),
            LookDirection.Up => new Vector2(0, 1),
            LookDirection.Left => new Vector2(-1, 0),
            LookDirection.Right => new Vector2(1, 0),
            _ => new Vector2(0, -1)
        };
    }
}
