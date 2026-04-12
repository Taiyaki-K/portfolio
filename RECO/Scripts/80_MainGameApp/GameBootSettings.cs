using UnityEngine;

using RECO.Core;
using RECO.GameState;

namespace RECO.MainGameApp
{
    [CreateAssetMenu(fileName = "GameBootSettings", menuName = "RECO/System/GameBootSettings")]
    public class GameBootSettings : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Header("Initial State")]
        [SerializeField] private LocationType _startLocation;
        [SerializeField] private GameStateType _startState;
        [SerializeField] private Vector2 _startSpawnPosition;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationType StartLocation => _startLocation;
        public GameStateType StartState => _startState;
        public Vector2 startSpawnPosition => _startSpawnPosition;
    }
}