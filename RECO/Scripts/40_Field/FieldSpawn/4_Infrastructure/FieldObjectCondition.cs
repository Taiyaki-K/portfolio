using RECO.Condition;
using UnityEngine;

namespace RECO.Field
{
    public class FieldObjectCondition : MonoBehaviour
    {
        [Header("出現条件")]
        [SerializeField] private ConditionReference _condition = new();

        public bool Evaluate(ConditionContext context) => _condition.Evaluate(context);
    }
}