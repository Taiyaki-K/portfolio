using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 大きなリングが1秒ごとに数字へ向かって縮み、収束した瞬間に数字がドンと弾けてリングが外へ広がる演出。
    /// STARTではリングが一気に収束し、画面いっぱいに爆発的に広がる。
    /// </summary>
    [Serializable]
    public sealed class RingCountdownEffect : StartCountdownEffectBase<RingCountdownView>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultConvergeDuration = 0.55f;
        private const float DefaultStartConvergeDuration = 0.35f;
        private const float DefaultRingStartScale = 4f;
        private const float DefaultStartRingStartScale = 3f;
        private const float DefaultBurstScale = 1.8f;
        private const float DefaultStartBurstScale = 6f;
        private const float DefaultBurstDuration = 0.35f;
        private const float DefaultStartBurstDuration = 0.5f;
        private const float DefaultRingAlpha = 0.9f;
        private const float RingFadeInRatio = 0.3f;
        private const float DefaultImpactScale = 1.5f;
        private const float DefaultStartImpactScale = 1.8f;
        private const float ImpactRiseDuration = 0.06f;
        private const float DefaultImpactSettleDuration = 0.2f;
        private const float PreLabelScale = 0.6f;
        private const float PreLabelAlpha = 0.35f;
        private const float DefaultHoldDuration = 0.05f;
        private const float DefaultStartHoldDuration = 0.35f;
        private const float DefaultFadeOutDuration = 0.15f;
        private const float DefaultStartFadeOutDuration = 0.25f;
        private const string StartText = "START!";

        [SerializeField] private float _convergeDuration = DefaultConvergeDuration;
        [SerializeField] private float _ringStartScale = DefaultRingStartScale;
        [SerializeField] private float _burstScale = DefaultBurstScale;
        [SerializeField] private float _burstDuration = DefaultBurstDuration;
        [SerializeField, Range(0f, 1f)] private float _ringAlpha = DefaultRingAlpha;
        [SerializeField, Tooltip("収束した瞬間に数字が一瞬ふくらむ倍率。")]
        private float _impactScale = DefaultImpactScale;
        [SerializeField] private float _impactSettleDuration = DefaultImpactSettleDuration;
        [SerializeField] private float _holdDuration = DefaultHoldDuration;
        [SerializeField] private float _fadeOutDuration = DefaultFadeOutDuration;

        [SerializeField, Tooltip("STARTのときだけ使う、より派手な設定。")]
        private float _startConvergeDuration = DefaultStartConvergeDuration;
        [SerializeField] private float _startRingStartScale = DefaultStartRingStartScale;
        [SerializeField] private float _startBurstScale = DefaultStartBurstScale;
        [SerializeField] private float _startBurstDuration = DefaultStartBurstDuration;
        [SerializeField] private float _startImpactScale = DefaultStartImpactScale;
        [SerializeField] private float _startHoldDuration = DefaultStartHoldDuration;
        [SerializeField] private float _startFadeOutDuration = DefaultStartFadeOutDuration;

        [SerializeField, Tooltip("先頭から「3」「2」「1」「START」に対応する色。")]
        private Color[] _countColors = StartCountdownEffectUtility.CreateDefaultCountColors();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnBind()
        {
            View.CountLabel.alpha = 0f;
            StartCountdownEffectUtility.SetAlpha(View.Ring, 0f);
        }

        protected override Sequence BuildSequence(int remaining)
        {
            bool isStart = remaining <= 0;
            TextMeshProUGUI label = View.CountLabel;
            Image ring = View.Ring;

            float converge = isStart ? _startConvergeDuration : _convergeDuration;
            float burstScale = isStart ? _startBurstScale : _burstScale;
            float burstDuration = isStart ? _startBurstDuration : _burstDuration;
            float impactScale = isStart ? _startImpactScale : _impactScale;
            float hold = isStart ? _startHoldDuration : _holdDuration;
            float fadeOut = isStart ? _startFadeOutDuration : _fadeOutDuration;

            Color color = StartCountdownEffectUtility.ResolveCountColor(_countColors, remaining, 1f);

            label.text = isStart ? StartText : remaining.ToString();
            label.color = new Color(color.r, color.g, color.b, PreLabelAlpha);
            label.transform.localScale = Vector3.one * PreLabelScale;

            ring.color = new Color(color.r, color.g, color.b, 0f);
            ring.transform.localScale = Vector3.one * (isStart ? _startRingStartScale : _ringStartScale);

            Sequence sequence = DOTween.Sequence();

            // 収束: リングが数字に向かって縮む
            sequence.Append(ring.transform.DOScale(Vector3.one, converge).SetEase(Ease.InQuad));
            sequence.Join(ring.DOFade(_ringAlpha, converge * RingFadeInRatio));

            // 衝撃: 収束した瞬間に数字が弾け、リングが外へ広がって消える
            sequence.Append(label.transform.DOScale(Vector3.one * impactScale, ImpactRiseDuration).SetEase(Ease.OutQuad));
            sequence.Join(StartCountdownEffectUtility.FadeLabel(label, 1f, ImpactRiseDuration));
            sequence.Insert(converge, ring.transform.DOScale(Vector3.one * burstScale, burstDuration).SetEase(Ease.OutCubic));
            sequence.Insert(converge, ring.DOFade(0f, burstDuration));

            // Insertしたリングの広がりがシーケンス末尾を延ばすため、数字側は時刻を明示して配置する
            float settleAt = converge + ImpactRiseDuration;
            sequence.Insert(settleAt, label.transform.DOScale(Vector3.one, _impactSettleDuration).SetEase(Ease.OutBack));
            sequence.Insert(settleAt + _impactSettleDuration + hold, StartCountdownEffectUtility.FadeLabel(label, 0f, fadeOut));

            return sequence;
        }
    }
}
