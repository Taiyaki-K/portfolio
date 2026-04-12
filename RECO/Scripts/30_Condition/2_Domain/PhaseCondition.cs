using RECO.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Condition
{
    [Serializable]
    public class PhaseCondition : ConditionBase
    {
        [SerializeField] private List<StoryPhase> _validPhases = new();

        public override bool Evaluate(ConditionContext context)
        {
            return context.PhaseModel.IsPhaseValid(_validPhases);
        }
    }
}
