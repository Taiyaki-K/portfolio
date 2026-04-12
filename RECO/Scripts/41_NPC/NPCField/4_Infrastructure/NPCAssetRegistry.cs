using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using RECO.Core;

namespace RECO.NPC
{
    // ★ データの保持だけを行う（Stateを持たない）
    [CreateAssetMenu(fileName = "NPCAssetRegistry", menuName = "RECO/System/NPC/NPCAssetRegistry")]
    public class NPCAssetRegistry : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public CharacterType Type;
            public GameObject Prefab;
        }

        [SerializeField] private List<Entry> _entries = new();

        public GameObject GetPrefab(CharacterType type)
        {
            if(type == CharacterType.None || type == CharacterType.Player)
            {
                Debug.LogError($"[NPCAssetRegistry] CharaTypeがNone、PlayerのPrefabは存在しません");
                return null;
            }

            return _entries.FirstOrDefault(x => x.Type == type).Prefab;
        }
    }
}