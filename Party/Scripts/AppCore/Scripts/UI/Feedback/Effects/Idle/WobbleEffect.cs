using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 左右にゆらゆら傾き続けるループ演出。<see cref="UiFeedback"/> の Idle(常時演出)に登録して使う。
    /// </summary>
    [Serializable]
    public sealed class WobbleEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultAngle = 3f;
        private const float DefaultHalfPeriod = 1.2f;
        private const int InfiniteLoops = -1;
        private const int HalfPeriodsPerRound = 2;

        [SerializeField, Tooltip("左右に傾く角度(度)。")]
        private float _angle = DefaultAngle;
        [SerializeField, Tooltip("片側から反対側へ傾くまでの時間(秒)。")]
        private float _halfPeriod = DefaultHalfPeriod;
        [SerializeField, Tooltip("開始位置をランダムにずらす。同じ演出を付けたUIが揃って動くのを防ぐ。")]
        private bool _randomizeStartPhase = true;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            target.Transform.localRotation = target.BaseRotation * Quaternion.Euler(0f, 0f, -_angle);

            Tween tween = target.Transform
                .DOLocalRotateQuaternion(target.BaseRotation * Quaternion.Euler(0f, 0f, _angle), _halfPeriod)
                .SetEase(Ease.InOutSine)
                .SetLoops(InfiniteLoops, LoopType.Yoyo);

            if (_randomizeStartPhase)
            {
                RandomizeLoopPhase(tween, _halfPeriod * HalfPeriodsPerRound);
            }

            return tween;
        }
    }
}
