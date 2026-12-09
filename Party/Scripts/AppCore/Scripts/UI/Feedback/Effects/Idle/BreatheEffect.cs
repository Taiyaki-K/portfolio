using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 呼吸するように、わずかに拡大と縮小を繰り返すループ演出。<see cref="UiFeedback"/> の Idle(常時演出)に登録して使う。
    /// 「ボタンを押して」のような促しの表示に向く。
    /// </summary>
    [Serializable]
    public sealed class BreatheEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultAmount = 0.06f;
        private const float DefaultHalfPeriod = 0.8f;
        private const int InfiniteLoops = -1;
        private const int HalfPeriodsPerRound = 2;

        [SerializeField, Tooltip("大きくなる量。0.06なら最大で6%大きくなる。")]
        private float _amount = DefaultAmount;
        [SerializeField, Tooltip("元の大きさから最大まで膨らむのにかかる時間(秒)。")]
        private float _halfPeriod = DefaultHalfPeriod;
        [SerializeField, Tooltip("開始位置をランダムにずらす。同じ演出を付けたUIが揃って動くのを防ぐ。")]
        private bool _randomizeStartPhase = true;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            Tween tween = target.Transform
                .DOScale(target.BaseScale * (1f + _amount), _halfPeriod)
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
