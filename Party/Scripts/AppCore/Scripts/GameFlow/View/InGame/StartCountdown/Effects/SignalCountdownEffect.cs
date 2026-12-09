using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// レースのスタートシグナルのように、1秒ごとにランプが1つずつ赤く点灯し、
    /// STARTで全ランプが一斉に緑へ変わって「GO!」と出る演出。
    /// ランプの数がカウントダウンの秒数より少ない場合は、残り秒数が少なくなった側から点灯する。
    /// </summary>
    [Serializable]
    public sealed class SignalCountdownEffect : StartCountdownEffectBase<SignalCountdownView>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float LampLightDuration = 0.1f;
        private const float DefaultLampPunchScale = 0.3f;
        private const float DefaultLampPunchDuration = 0.3f;
        private const int LampPunchVibrato = 6;
        private const float LampPunchElasticity = 0.8f;
        private const float DefaultGoEntryScale = 2f;
        private const float DefaultGoPopDuration = 0.3f;
        private const float DefaultGoHoldDuration = 0.5f;
        private const float DefaultFadeOutDuration = 0.3f;
        private const string GoText = "GO!";

        [SerializeField] private Color _lampOffColor = new(0.18f, 0.18f, 0.2f);
        [SerializeField] private Color _lampLitColor = new(1f, 0.15f, 0.1f);
        [SerializeField] private Color _lampGoColor = new(0.2f, 1f, 0.35f);
        [SerializeField] private float _lampPunchScale = DefaultLampPunchScale;
        [SerializeField] private float _lampPunchDuration = DefaultLampPunchDuration;
        [SerializeField] private float _goEntryScale = DefaultGoEntryScale;
        [SerializeField] private float _goPopDuration = DefaultGoPopDuration;
        [SerializeField] private float _goHoldDuration = DefaultGoHoldDuration;
        [SerializeField] private float _fadeOutDuration = DefaultFadeOutDuration;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnBind()
        {
            foreach (Image lamp in View.Lamps)
            {
                lamp.color = _lampOffColor;
            }

            View.GoLabel.alpha = 0f;
        }

        protected override Sequence BuildSequence(int remaining)
        {
            return remaining > 0 ? BuildLightSequence(remaining) : BuildGoSequence();
        }

        /// <summary>残り秒数に対応するランプを1つ赤く点灯させる。</summary>
        private Sequence BuildLightSequence(int remaining)
        {
            Image[] lamps = View.Lamps;
            int index = lamps.Length - remaining;

            // 前の演出の途中でKillされてもランプが半端な色・大きさで残らないよう、点灯済みのランプを確定させる
            int litCount = Mathf.Clamp(index, 0, lamps.Length);
            for (int i = 0; i < litCount; i++)
            {
                lamps[i].color = _lampLitColor;
                lamps[i].transform.localScale = Vector3.one;
            }

            Sequence sequence = DOTween.Sequence();
            if (index < 0 || index >= lamps.Length) return sequence;

            Image lamp = lamps[index];
            lamp.transform.localScale = Vector3.one;
            sequence.Insert(0f, lamp.DOColor(_lampLitColor, LampLightDuration));
            sequence.Insert(0f, PunchLamp(lamp));

            return sequence;
        }

        /// <summary>全ランプを一斉に緑にして「GO!」を出し、しばらくして全体を消す。</summary>
        private Sequence BuildGoSequence()
        {
            TextMeshProUGUI goLabel = View.GoLabel;
            goLabel.text = GoText;
            goLabel.color = new Color(_lampGoColor.r, _lampGoColor.g, _lampGoColor.b, 0f);
            goLabel.transform.localScale = Vector3.one * _goEntryScale;

            Sequence sequence = DOTween.Sequence();
            foreach (Image lamp in View.Lamps)
            {
                lamp.transform.localScale = Vector3.one;
                sequence.Insert(0f, lamp.DOColor(_lampGoColor, LampLightDuration));
                sequence.Insert(0f, PunchLamp(lamp));
            }

            sequence.Insert(0f, goLabel.transform.DOScale(Vector3.one, _goPopDuration).SetEase(Ease.OutBack));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(goLabel, 1f, _goPopDuration));

            float fadeAt = _goPopDuration + _goHoldDuration;
            foreach (Image lamp in View.Lamps)
            {
                sequence.Insert(fadeAt, lamp.DOFade(0f, _fadeOutDuration));
            }

            sequence.Insert(fadeAt, StartCountdownEffectUtility.FadeLabel(goLabel, 0f, _fadeOutDuration));

            return sequence;
        }

        private Tween PunchLamp(Image lamp)
        {
            return lamp.transform.DOPunchScale(Vector3.one * _lampPunchScale, _lampPunchDuration, LampPunchVibrato, LampPunchElasticity);
        }
    }
}
