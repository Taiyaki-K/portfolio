using RECO.Core;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RECO.NPC
{
    [System.Serializable]
    public class NPCPlacementInfo
    {
        // Locationが変更されたら、SpotNameに "" (空文字) を代入する
        [OnValueChanged("@SpotName = \"\"")]
        public LocationType Location;

        [ValueDropdown("@LocationSpotHelper.GetSpotsForLocation(Location)")]
        public string SpotName;

        [ValueDropdown("@YarnNodeHelper.GetAllNodeNames()")]
        public string YarnNode;

        [HideInInspector]
        public NPCPlacementType PlacementType; // 各クラスのプロパティで設定される

        public static NPCPlacementInfo None => new NPCPlacementInfo
        {
            Location = LocationType.None,
            SpotName = string.Empty,
            YarnNode = string.Empty,
            PlacementType = NPCPlacementType.None
        };
    }
}
