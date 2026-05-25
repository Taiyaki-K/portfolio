using UnityEngine;

using R3;
using Sirenix.OdinInspector;

using RECO.Core;

namespace RECO.Location
{
    public class PortalView : MonoBehaviour, ITriggerable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Header("自身の情報")]
        [AutoLocationSetup]
        [SerializeField, ReadOnly] private LocationType _myLocation; // このPortalが存在する場所の名前
        [SerializeField] private Transform _spawnPoint; // ここに到着した時にプレイヤーが立つ位置

        private Subject<PortalView> _onEnterPortal;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationPoint MyLocationPoint => new LocationPoint(_myLocation, _spawnPoint.position, _spawnPoint.up);
        public Transform SpawnPointTransform => _spawnPoint; // SpotName用
        public Observable<PortalView> OnEnterPortal => _onEnterPortal;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _onEnterPortal = new Subject<PortalView>()
                .AddTo(this);
        }

        /// <summary>
        /// ITriggerableの実装: プレイヤーに踏まれたら呼ばれる
        /// </summary>
        public void OnEnter()
        {
            _onEnterPortal.OnNext(this);
        }
    }
}