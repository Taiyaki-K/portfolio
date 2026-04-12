using System;

namespace RECO.Condition
{
    [Serializable]
    public abstract class ConditionBase
    {
        public abstract bool Evaluate(ConditionContext context);
    }
}
