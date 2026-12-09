using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 一瞬ぽよんと膨らんで、元の大きさへ戻る演出。ボタンの決定や選択の手応えに使う基本の演出。
    /// </summary>
    [Serializable]
    public sealed class PunchScaleEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultStrength = 0.25f;
        private const float DefaultDuration = 0.3f;
        private const int DefaultVibrato = 8;
        private const float DefaultElasticity = 0.8f;

        [SerializeField, Tooltip("膨らむ量。0.25なら最大で25%大きくなる。")]
        private float _strength = DefaultStrength;
        [SerializeField] private float _duration = DefaultDuration;
        [SerializeField, Tooltip("揺れ戻しの回数の目安。")]
        private int _vibrato = DefaultVibrato;
        [SerializeField, Range(0f, 1f), Tooltip("大きいほど行き過ぎて戻る(ぷるぷるする)。")]
        private float _elasticity = DefaultElasticity;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            return target.Transform.DOPunchScale(Vector3.one * _strength, _duration, _vibrato, _elasticity);
        }
    }
}
