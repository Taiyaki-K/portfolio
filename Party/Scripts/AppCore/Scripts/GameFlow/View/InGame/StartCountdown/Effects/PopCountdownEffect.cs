using System;

using TMPro;
using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 3→2→1→「START!」を、回転+スケールのポップインで1つずつ大きく表示する基本の演出。
    /// </summary>
    [Serializable]
    public sealed class PopCountdownEffect : StartCountdownEffectBase<PopCountdownView>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultPopInDuration = 0.35f;
        private const float DefaultHoldDuration = 0.3f;
        private const float DefaultPopOutDuration = 0.25f;
        private const float DefaultEntryScale = 2.2f;
        private const float DefaultExitScale = 0.6f;
        private const float DefaultEntryRotationZ = -25f;

        private const float StartPunchScale = 0.35f;
        private const float StartShakeAngle = 15f;
        private const int StartShakeVibrato = 8;
        private const float StartElasticity = 0.9f;
        private const string StartText = "START!";

        [SerializeField] private float _popInDuration = DefaultPopInDuration;
        [SerializeField] private float _holdDuration = DefaultHoldDuration;
        [SerializeField] private float _popOutDuration = DefaultPopOutDuration;
        [SerializeField] private float _entryScale = DefaultEntryScale;
        [SerializeField] private float _exitScale = DefaultExitScale;
        [SerializeField] private float _entryRotationZ = DefaultEntryRotationZ;
        [SerializeField, Tooltip("先頭から「3」「2」「1」「START」に対応する色。要素数は自由に増減してよい。")]
        private Color[] _countColors = StartCountdownEffectUtility.CreateDefaultCountColors();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnBind()
        {
            View.CountLabel.alpha = 0f;
        }

        protected override Sequence BuildSequence(int remaining)
        {
            return remaining > 0 ? BuildCountSequence(remaining) : BuildStartSequence();
        }

        private Sequence BuildCountSequence(int remaining)
        {
            TextMeshProUGUI label = View.CountLabel;
            label.text = remaining.ToString();

            Sequence sequence = DOTween.Sequence();
            AppendPopIn(sequence, label, remaining);
            sequence.AppendInterval(_holdDuration);
            sequence.Append(label.transform.DOScale(Vector3.one * _exitScale, _popOutDuration).SetEase(Ease.InBack));
            sequence.Join(StartCountdownEffectUtility.FadeLabel(label, 0f, _popOutDuration));

            return sequence;
        }

        private Sequence BuildStartSequence()
        {
            TextMeshProUGUI label = View.CountLabel;
            label.text = StartText;

            Sequence sequence = DOTween.Sequence();
            AppendPopIn(sequence, label, 0);
            sequence.Append(label.transform.DOPunchScale(Vector3.one * StartPunchScale, _popInDuration, StartShakeVibrato, StartElasticity));
            sequence.Join(label.transform.DOPunchRotation(Vector3.forward * StartShakeAngle, _popInDuration, StartShakeVibrato, StartElasticity));
            sequence.AppendInterval(_holdDuration);
            sequence.Append(StartCountdownEffectUtility.FadeLabel(label, 0f, _popOutDuration));

            return sequence;
        }

        /// <summary>
        /// 奥に少し傾いた大きい状態からスケール・回転しながら定位置へポップインする、カウント表示/STARTで共通の入り演出。
        /// </summary>
        private void AppendPopIn(Sequence sequence, TextMeshProUGUI label, int remaining)
        {
            label.transform.localScale = Vector3.one * _entryScale;
            label.transform.localRotation = Quaternion.Euler(0f, 0f, _entryRotationZ);
            label.color = StartCountdownEffectUtility.ResolveCountColor(_countColors, remaining, 0f);

            sequence.Append(label.transform.DOScale(Vector3.one, _popInDuration).SetEase(Ease.OutBack));
            sequence.Join(label.transform.DORotate(Vector3.zero, _popInDuration).SetEase(Ease.OutBack));
            sequence.Join(StartCountdownEffectUtility.FadeLabel(label, 1f, _popInDuration));
        }
    }
}
