using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 初期の大きさを基準に、指定した倍率までスケールして、その大きさを保つ演出。
    /// 「選択中は少し大きくする」ように Select に、選択が外れたら倍率1で元へ戻すように Deselect に登録して使う。
    /// </summary>
    [Serializable]
    public sealed class ScaleToEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultScaleMultiplier = 1.15f;
        private const float DefaultDuration = 0.2f;

        [SerializeField, Tooltip("初期の大きさに対する倍率。1で元の大きさ。")]
        private float _scaleMultiplier = DefaultScaleMultiplier;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private Ease _ease = Ease.OutBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            return target.Transform.DOScale(target.BaseScale * _scaleMultiplier, _duration).SetEase(_ease);
        }
    }
}
