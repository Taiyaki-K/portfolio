using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 小さい状態から、勢いよく大きくなって定位置に収まる登場演出。Appear に登録して使う。
    /// 遅延を設定すると、待っている間は小さいまま(ほぼ見えない状態)で待機するので、要素を順番に登場させられる。
    /// </summary>
    [Serializable]
    public sealed class PopInEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultStartScale = 0f;
        private const float DefaultDuration = 0.4f;

        [SerializeField, Tooltip("登場前の大きさの倍率。0なら点から膨らむ。")]
        private float _startScale = DefaultStartScale;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private Ease _ease = Ease.OutBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            target.Transform.localScale = target.BaseScale * _startScale;
            return target.Transform.DOScale(target.BaseScale, _duration).SetEase(_ease);
        }
    }
}
