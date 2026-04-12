using UnityEngine;

namespace RECO.Location
{
    [CreateAssetMenu(fileName = "PortalSettings", menuName = "RECO/System/PortalSettings")]
    public class PortalSettings : ScriptableObject, IPortalSettings
    {
        [SerializeField] private float _portalCooldown = 0.5f;

        public float PortalCooldown => _portalCooldown;
    }
}
