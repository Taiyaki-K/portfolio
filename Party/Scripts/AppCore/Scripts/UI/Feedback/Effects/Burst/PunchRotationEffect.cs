using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 一瞬ぐらっと傾いて、ぷるぷる揺れながら元の角度へ戻る演出。「ガタッ」とした手応えや、失敗・注目の表現に使う。
    /// </summary>
    [Serializable]
    public sealed class PunchRotationEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultAngle = 15f;
        private const float DefaultDuration = 0.4f;
        private const int DefaultVibrato = 10;
        private const float DefaultElasticity = 0.6f;

        [SerializeField, Tooltip("傾く角度(度)。")]
        private float _angle = DefaultAngle;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField] private int _vibrato = DefaultVibrato;
        [SerializeField, Range(0f, 1f)] private float _elasticity = DefaultElasticity;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            return target.Transform.DOPunchRotation(Vector3.forward * _angle, _duration, _vibrato, _elasticity);
        }
    }
}
