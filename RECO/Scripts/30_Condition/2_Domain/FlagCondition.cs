using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Condition
{
    [Serializable]
    public class FlagCondition : ConditionBase
    {
        [ValueDropdown("@FlagHelper.GetAllFlagKeys()")]
        [SerializeField] private List<string> _requiredFlags = new();

        [ValueDropdown("@FlagHelper.GetAllFlagKeys()")]
        [SerializeField] private List<string> _forbiddenFlags = new();

        public override bool Evaluate(ConditionContext context)
        {
            return context.FlagModel.Evaluate(_requiredFlags, _forbiddenFlags);
        }
    }
}