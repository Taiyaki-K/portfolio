using RECO.Core;
using RECO.Condition;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.NPC
{
    [CreateAssetMenu(fileName = "NewNPCOverrideScenario", menuName = "RECO/Data/NewNPCOverrideScenario")]
    public class NPCOverrideScenario : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Title("Condition")]
        [SerializeField] private ConditionReference _condition;

        [Title("Overrides")]
        [TableList(ShowIndexLabels = true, AlwaysExpanded = true)]
        [SerializeField] private List<NPCOverrideEntry> _overrides = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public IReadOnlyList<NPCOverrideEntry> Overrides => _overrides;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public bool Evaluate(ConditionContext context) => _condition.Evaluate(context);
    }
}
