using RECO.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace RECO.NPC
{
    [Serializable]
    public class NPCOverrideEntry
    {
        [VerticalGroup("Character")]
        [HideLabel]
        [SerializeField] private CharacterType _characterType;

        [VerticalGroup("PlacementInfo")]
        [HideLabel]
        [SerializeField] private NPCPlacementInfo _placementInfo;

        public CharacterType CharacterType => _characterType;
        public NPCPlacementInfo PlacementInfo
        {
            get
            {
                var info = _placementInfo;
                info.PlacementType = NPCPlacementType.OverrideEvent;
                return info;
            }
        }
    }
}
