using System.Collections.Generic;
using UnityEngine;

namespace RECO.Condition
{
    [CreateAssetMenu(fileName = "NewConditionPreset", menuName = "RECO/Data/NewConditionPreset")]
    public class ConditionPreset : ScriptableObject
    {
        // [SerializeReference] をつけると、Odin側でどの継承クラスにするかを選べる。
        [SerializeReference]
        private List<ConditionBase> _conditions = new();

        public bool Evaluate(ConditionContext context)
        {
            // 全ての条件を満たすか (AND判定)
            foreach (var condition in _conditions)
            {
                if (!condition.Evaluate(context)) return false;
            }
            return true;
        }
    }
}
