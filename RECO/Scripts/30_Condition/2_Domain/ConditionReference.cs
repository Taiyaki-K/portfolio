using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Condition
{
    [Serializable]
    public class ConditionReference
    {
        [HorizontalGroup("Type")]
        [LabelText("プリセットを使用する")]
        [SerializeField] private bool _usePreset = true;

        // プリセット使用時
        [ShowIf("_usePreset")]
        [SerializeField] private ConditionPreset _preset;

        // カスタム設定時
        [HideIf("_usePreset")]
        [SerializeReference] private List<ConditionBase> _customConditions = new();

        public bool Evaluate(ConditionContext context)
        {
            if (_usePreset)
            {
                if(_preset != null)
                    Debug.Log($"[ConditionReference] Presetがnullです");

                return _preset != null && _preset.Evaluate(context);
            }
            else
            {
                // カスタム条件のAND判定
                foreach (var cond in _customConditions)
                {
                    if (!cond.Evaluate(context)) return false;
                }
                return true;
            }
        }
    }
}