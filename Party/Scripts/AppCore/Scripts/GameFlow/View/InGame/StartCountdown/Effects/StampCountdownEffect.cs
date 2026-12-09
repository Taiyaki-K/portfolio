using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 巨大な数字が奥から手前へドンと叩きつけられ、画面が揺れて衝撃波とフラッシュが走る演出。
    /// 揺れは残り秒数が少ないほど強くなる。STARTは「STA」と「RT!」が左右から飛んできて中央で合体する。
    /// </summary>
    [Serializable]
    public sealed class StampCountdownEffect : StartCountdownEffectBase<StampCountdownView>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultDropScale = 4f;
        private const float DefaultDropDuration = 0.2f;
        private const float DropFadeRatio = 0.5f;
        private const float DefaultPunchScale = 0.25f;
        private const float DefaultShakeDuration = 0.35f;
        private const float DefaultShakeMinStrength = 10f;
        private const float DefaultShakeMaxStrength = 40f;
        private const float DefaultStartShakeStrength = 50f;
        private const int ShakeVibrato = 25;
        private const float ShakeRandomness = 90f;
        private const float DefaultIntensityReferenceSeconds = 3f;
        private const float DefaultHoldDuration = 0.25f;
        private const float DefaultFadeOutDuration = 0.15f;

        private const float DefaultRingStartScale = 0.5f;
        private const float DefaultRingEndScale = 3f;
        private const float DefaultStartRingEndScale = 6f;
        private const float DefaultRingDuration = 0.5f;
        private const float DefaultRingAlpha = 0.8f;
        private const float RingAppearDuration = 0.03f;

        private const float DefaultFlashAlpha = 0.3f;
        private const float DefaultStartFlashAlpha = 0.6f;
        private const float FlashInDuration = 0.05f;
        private const float DefaultFlashOutDuration = 0.3f;

        private const float DefaultSlideDistance = 1400f;
        private const float DefaultSlideDuration = 0.25f;
        private const float DefaultStartHoldDuration = 0.4f;
        private const float DefaultStartFadeOutDuration = 0.25f;
        private const string StartLeftText = "STA";
        private const string StartRightText = "RT!";

        [SerializeField] private float _dropScale = DefaultDropScale;
        [SerializeField] private float _dropDuration = DefaultDropDuration;
        [SerializeField, Tooltip("着弾の瞬間に数字がふくらむ大きさ。")]
        private float _punchScale = DefaultPunchScale;
        [SerializeField] private float _shakeDuration = DefaultShakeDuration;
        [SerializeField, Tooltip("「3」の数字の揺れの強さ(px)。")]
        private float _shakeMinStrength = DefaultShakeMinStrength;
        [SerializeField, Tooltip("「1」の数字の揺れの強さ(px)。")]
        private float _shakeMaxStrength = DefaultShakeMaxStrength;
        [SerializeField, Tooltip("揺れの強さが最小になる秒数(通常はカウントダウンの開始秒数)。")]
        private float _intensityReferenceSeconds = DefaultIntensityReferenceSeconds;
        [SerializeField] private float _holdDuration = DefaultHoldDuration;
        [SerializeField] private float _fadeOutDuration = DefaultFadeOutDuration;

        [SerializeField] private float _ringStartScale = DefaultRingStartScale;
        [SerializeField] private float _ringEndScale = DefaultRingEndScale;
        [SerializeField] private float _ringDuration = DefaultRingDuration;
        [SerializeField, Range(0f, 1f)] private float _ringAlpha = DefaultRingAlpha;
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = DefaultFlashAlpha;
        [SerializeField] private float _flashOutDuration = DefaultFlashOutDuration;

        [SerializeField, Tooltip("STARTのときだけ使う設定。")]
        private float _slideDistance = DefaultSlideDistance;
        [SerializeField] private float _slideDuration = DefaultSlideDuration;
        [SerializeField] private float _startShakeStrength = DefaultStartShakeStrength;
        [SerializeField] private float _startRingEndScale = DefaultStartRingEndScale;
        [SerializeField, Range(0f, 1f)] private float _startFlashAlpha = DefaultStartFlashAlpha;
        [SerializeField] private float _startHoldDuration = DefaultStartHoldDuration;
        [SerializeField] private float _startFadeOutDuration = DefaultStartFadeOutDuration;

        [SerializeField, Tooltip("先頭から「3」「2」「1」「START」に対応する色。")]
        private Color[] _countColors = StartCountdownEffectUtility.CreateDefaultCountColors();

        private Vector2 _countBasePosition;
        private Vector2 _leftBasePosition;
        private Vector2 _rightBasePosition;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnBind()
        {
            _countBasePosition = View.CountLabel.rectTransform.anchoredPosition;
            _leftBasePosition = View.StartLeftLabel.rectTransform.anchoredPosition;
            _rightBasePosition = View.StartRightLabel.rectTransform.anchoredPosition;

            View.CountLabel.alpha = 0f;
            View.StartLeftLabel.alpha = 0f;
            View.StartRightLabel.alpha = 0f;
            StartCountdownEffectUtility.SetAlpha(View.ShockRing, 0f);
            StartCountdownEffectUtility.SetAlpha(View.Flash, 0f);
        }

        protected override Sequence BuildSequence(int remaining)
        {
            return remaining > 0 ? BuildCountSequence(remaining) : BuildStartSequence();
        }

        private Sequence BuildCountSequence(int remaining)
        {
            TextMeshProUGUI label = View.CountLabel;
            Color color = StartCountdownEffectUtility.ResolveCountColor(_countColors, remaining, 1f);

            float intensity = Mathf.InverseLerp(_intensityReferenceSeconds, 1f, remaining);
            float shakeStrength = Mathf.Lerp(_shakeMinStrength, _shakeMaxStrength, intensity);

            label.text = remaining.ToString();
            label.color = new Color(color.r, color.g, color.b, 0f);
            label.rectTransform.anchoredPosition = _countBasePosition;
            label.transform.localScale = Vector3.one * _dropScale;
            PrepareImpactGraphics(color);

            Sequence sequence = DOTween.Sequence();
            sequence.Insert(0f, label.transform.DOScale(Vector3.one, _dropDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(label, 1f, _dropDuration * DropFadeRatio));

            float impactAt = _dropDuration;
            sequence.Insert(impactAt, label.transform.DOPunchScale(Vector3.one * _punchScale, _shakeDuration));
            sequence.Insert(impactAt, label.rectTransform.DOShakeAnchorPos(_shakeDuration, shakeStrength, ShakeVibrato, ShakeRandomness));
            InsertShockwave(sequence, impactAt, _ringEndScale, _flashAlpha);

            sequence.Insert(
                impactAt + _shakeDuration + _holdDuration,
                StartCountdownEffectUtility.FadeLabel(label, 0f, _fadeOutDuration));

            return sequence;
        }

        private Sequence BuildStartSequence()
        {
            TextMeshProUGUI left = View.StartLeftLabel;
            TextMeshProUGUI right = View.StartRightLabel;
            Color color = StartCountdownEffectUtility.ResolveCountColor(_countColors, 0, 1f);

            left.text = StartLeftText;
            right.text = StartRightText;
            left.color = new Color(color.r, color.g, color.b, 0f);
            right.color = new Color(color.r, color.g, color.b, 0f);
            left.transform.localScale = Vector3.one;
            right.transform.localScale = Vector3.one;
            left.rectTransform.anchoredPosition = _leftBasePosition + Vector2.left * _slideDistance;
            right.rectTransform.anchoredPosition = _rightBasePosition + Vector2.right * _slideDistance;
            PrepareImpactGraphics(color);

            Sequence sequence = DOTween.Sequence();
            sequence.Insert(0f, left.rectTransform.DOAnchorPos(_leftBasePosition, _slideDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, right.rectTransform.DOAnchorPos(_rightBasePosition, _slideDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(left, 1f, _slideDuration * DropFadeRatio));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(right, 1f, _slideDuration * DropFadeRatio));

            float impactAt = _slideDuration;
            sequence.Insert(impactAt, left.transform.DOPunchScale(Vector3.one * _punchScale, _shakeDuration));
            sequence.Insert(impactAt, right.transform.DOPunchScale(Vector3.one * _punchScale, _shakeDuration));
            sequence.Insert(impactAt, left.rectTransform.DOShakeAnchorPos(_shakeDuration, _startShakeStrength, ShakeVibrato, ShakeRandomness));
            sequence.Insert(impactAt, right.rectTransform.DOShakeAnchorPos(_shakeDuration, _startShakeStrength, ShakeVibrato, ShakeRandomness));
            InsertShockwave(sequence, impactAt, _startRingEndScale, _startFlashAlpha);

            float fadeAt = impactAt + _shakeDuration + _startHoldDuration;
            sequence.Insert(fadeAt, StartCountdownEffectUtility.FadeLabel(left, 0f, _startFadeOutDuration));
            sequence.Insert(fadeAt, StartCountdownEffectUtility.FadeLabel(right, 0f, _startFadeOutDuration));

            return sequence;
        }

        /// <summary>衝撃波リングとフラッシュを、色付きで初期状態(見えない・小さい)に戻す。</summary>
        private void PrepareImpactGraphics(Color color)
        {
            View.ShockRing.color = new Color(color.r, color.g, color.b, 0f);
            View.ShockRing.transform.localScale = Vector3.one * _ringStartScale;
            View.Flash.color = new Color(color.r, color.g, color.b, 0f);
        }

        /// <summary>着弾の瞬間に、リングを広げながら消し、画面全体を一瞬光らせる。</summary>
        private void InsertShockwave(Sequence sequence, float at, float ringEndScale, float flashPeakAlpha)
        {
            Image ring = View.ShockRing;
            Image flash = View.Flash;

            sequence.Insert(at, ring.DOFade(_ringAlpha, RingAppearDuration));
            sequence.Insert(at + RingAppearDuration, ring.DOFade(0f, _ringDuration));
            sequence.Insert(at, ring.transform.DOScale(Vector3.one * ringEndScale, _ringDuration).SetEase(Ease.OutCubic));

            sequence.Insert(at, flash.DOFade(flashPeakAlpha, FlashInDuration));
            sequence.Insert(at + FlashInDuration, flash.DOFade(0f, _flashOutDuration));
        }
    }
}
