using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 初期の角度を基準に、指定した角度まで回転して、その角度を保つ演出。
    /// 「選択中は少し傾ける」ように Select に、選択が外れたら角度 0 で元へ戻すように Deselect に登録して使う。
    /// </summary>
    [Serializable]
    public sealed class RotateToEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultAngle = -3f;
        private const float DefaultDuration = 0.2f;

        [SerializeField, Tooltip("初期の角度からの回転量(度)。0で元の角度。正で反時計回り。")]
        private float _angle = DefaultAngle;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private Ease _ease = Ease.OutBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            return target.Transform
                .DOLocalRotateQuaternion(target.BaseRotation * Quaternion.Euler(0f, 0f, _angle), _duration)
                .SetEase(_ease);
        }
    }
}
