using RECO.Core;
using System.Linq;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.NPC
{
    [CreateAssetMenu(fileName = "NewNPCScheduleData", menuName = "RECO/Data/NewNPCScheduleData")]
    public class NPCScheduleData : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField]
        private CharacterType _characterType;

        [Title("DefaultPlacementInfo", "条件に合致しない場合のデフォルトPlacementInfo")]
        [SerializeField] private List<NPCPlacementInfo> _defaultPlacementCandidates = new();

        [Searchable]
        [Title("NPCScheduleEntry", "条件ありのPlacementInfo")]
        [TableList(
            ShowIndexLabels = true, 
            AlwaysExpanded = true, 
            ShowPaging = true, 
            NumberOfItemsPerPage = 10)]
        [SerializeField] private List<NPCScheduleEntry> _entries = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public CharacterType CharacterType => _characterType;
        public List<NPCPlacementInfo> DefaultPlacementCandidates
        {
            get
            {
                var list = _defaultPlacementCandidates
                    .Select(item =>
                    {
                        item.PlacementType = NPCPlacementType.Default;
                        return item; // 変更したコピーを返す
                    })
                    .ToList();
                return list;
            }
        }
        public IReadOnlyList<NPCScheduleEntry> Entries => _entries;
    }
}
