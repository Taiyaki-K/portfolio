using UnityEngine;
using RECO.Core;
using Sirenix.OdinInspector;

namespace RECO.Location
{
    /// <summary>
    /// このオブジェクト以下の階層が「どのロケーションか」を定義する目印、エディタ拡張でのみ使用する。
    /// </summary>
    public class LocationIdentifier : MonoBehaviour
    {
        [SerializeField] private LocationType _locationType;

        public LocationType LocationType => _locationType;
    }
}