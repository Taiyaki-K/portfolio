using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 指定した方向へ、ゆっくり行ったり来たりして漂い続けるループ演出。背景の図形向け。
    /// <see cref="UiFeedback"/> の Idle(常時演出)に登録して使う。位置を動かす演出なので、レイアウトグループ配下のUIには使わないこと。
    /// </summary>
    [Serializable]
    public sealed class DriftEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultOffsetX = 0f;
        private const float DefaultOffsetY = 24f;
        private const float DefaultHalfPeriod = 2.5f;
        private const int InfiniteLoops = -1;
        private const int HalfPeriodsPerRound = 2;

        [SerializeField, Tooltip("初期位置から、どれだけ離れたところまで漂うか(UI座標)。初期位置を中心に、この量だけ両側へ動く。")]
        private Vector2 _offset = new(DefaultOffsetX, DefaultOffsetY);
        [SerializeField, Tooltip("片側の端から反対側の端まで動くのにかかる時間(秒)。")]
        private float _halfPeriod = DefaultHalfPeriod;
        [SerializeField, Tooltip("開始位置をランダムにずらす。同じ演出を付けたUIが揃って動くのを防ぐ。")]
        private bool _randomizeStartPhase = true;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            Vector3 basePosition = target.TrackPosition();
            Vector3 offset = new(_offset.x, _offset.y, 0f);
            target.SetPosition(basePosition - offset);

            Tween tween = target.MoveTo(basePosition + offset, _halfPeriod)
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
