using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 一瞬だけ指定した色に光って、元の色へ戻る演出。対象に<see cref="UnityEngine.UI.Graphic"/>(Image / TextMeshProUGUI)が
    /// 付いていない場合は何もしない。
    /// </summary>
    [Serializable]
    public sealed class ColorFlashEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultDuration = 0.25f;
        private const float FlashInRatio = 0.3f;

        [SerializeField] private Color _flashColor = Color.white;
        [SerializeField, Tooltip("光って戻るまでの合計時間(秒)。")]
        private float _duration = DefaultDuration;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            if (target.Graphic == null) return null;

            Sequence sequence = DOTween.Sequence();
            sequence.Append(target.Graphic.DOColor(_flashColor, _duration * FlashInRatio));
            sequence.Append(target.Graphic.DOColor(target.BaseColor, _duration * (1f - FlashInRatio)));
            return sequence;
        }
    }
}
