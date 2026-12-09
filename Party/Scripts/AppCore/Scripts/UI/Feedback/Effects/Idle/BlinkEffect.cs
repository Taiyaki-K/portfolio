using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 文字や画像を、消えたり点いたりして点滅させ続けるループ演出。<see cref="UiFeedback"/> の Idle(常時演出)に登録して使う。
    /// 既定ではアーケードゲームの「PRESS START」のように、ぱっと消えてぱっと点く。
    /// 対象に<see cref="UnityEngine.UI.Graphic"/>(Image / TextMeshProUGUI)が付いていない場合は何もしない。
    /// </summary>
    [Serializable]
    public sealed class BlinkEffect : UiFeedbackEffectBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultOnDuration = 0.6f;
        private const float DefaultOffDuration = 0.4f;
        private const float DefaultFadeDuration = 0.05f;
        private const float MinFadeDuration = 0.01f;
        private const float DefaultOffAlpha = 0f;
        private const int InfiniteLoops = -1;

        [SerializeField, Tooltip("点いている時間(秒)。")]
        private float _onDuration = DefaultOnDuration;
        [SerializeField, Tooltip("消えている時間(秒)。")]
        private float _offDuration = DefaultOffDuration;
        [SerializeField, Tooltip("点く/消えるときの切り替えにかける時間(秒)。小さいほど「ぱっ」と切り替わり(アーケード風)、大きいほど「ふわっ」と光る。")]
        private float _fadeDuration = DefaultFadeDuration;
        [SerializeField, Range(0f, 1f), Tooltip("消えている間の透明度。0で完全に消える。")]
        private float _offAlpha = DefaultOffAlpha;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override Tween CreateTween(UiFeedbackTarget target)
        {
            if (target.Graphic == null) return null;

            float fadeDuration = Mathf.Max(_fadeDuration, MinFadeDuration);
            float onAlpha = target.BaseColor.a;

            Sequence sequence = DOTween.Sequence();
            sequence.AppendInterval(_onDuration);
            sequence.Append(target.Graphic.DOFade(_offAlpha, fadeDuration));
            sequence.AppendInterval(_offDuration);
            sequence.Append(target.Graphic.DOFade(onAlpha, fadeDuration));
            sequence.SetLoops(InfiniteLoops, LoopType.Restart);
            return sequence;
        }
    }
}
