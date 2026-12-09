using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 画面を左右の扉で閉ざした状態でカウントし、数字のたびに扉の隙間から光が漏れ、
    /// STARTで扉が勢いよく開いてゲーム画面が現れる演出。
    /// </summary>
    [Serializable]
    public sealed class ShutterCountdownEffect : StartCountdownEffectBase<ShutterCountdownView>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultCrackRatio = 0.03f;
        private const float CrackOpenDuration = 0.08f;
        private const float DefaultCrackCloseDuration = 0.25f;
        private const float DefaultSlitFlashScaleX = 3f;
        private const float SlitFlashInDuration = 0.08f;
        private const float DefaultSlitFlashOutDuration = 0.3f;
        private const float DefaultEntryScale = 1.6f;
        private const float DefaultPopInDuration = 0.25f;
        private const float DefaultHoldDuration = 0.45f;
        private const float DefaultFadeOutDuration = 0.2f;
        private const float DefaultStartOpenDelay = 0.3f;
        private const float DefaultStartOpenDuration = 0.55f;
        private const float DefaultStartSlitFlashScaleX = 8f;
        private const float StartLabelFadeRatio = 0.7f;
        private const string StartText = "START!";

        [SerializeField, Range(0f, 0.2f), Tooltip("数字のたびに扉が開く隙間の大きさ(扉の幅に対する割合)。")]
        private float _crackRatio = DefaultCrackRatio;
        [SerializeField] private float _crackCloseDuration = DefaultCrackCloseDuration;
        [SerializeField] private float _slitFlashScaleX = DefaultSlitFlashScaleX;
        [SerializeField] private float _slitFlashOutDuration = DefaultSlitFlashOutDuration;
        [SerializeField] private float _entryScale = DefaultEntryScale;
        [SerializeField] private float _popInDuration = DefaultPopInDuration;
        [SerializeField] private float _holdDuration = DefaultHoldDuration;
        [SerializeField] private float _fadeOutDuration = DefaultFadeOutDuration;

        [SerializeField, Tooltip("STARTのときだけ使う設定。数字を見せてから扉が開き始めるまでの待ち時間。")]
        private float _startOpenDelay = DefaultStartOpenDelay;
        [SerializeField] private float _startOpenDuration = DefaultStartOpenDuration;
        [SerializeField] private float _startSlitFlashScaleX = DefaultStartSlitFlashScaleX;

        [SerializeField, Tooltip("先頭から「3」「2」「1」「START」に対応する色(数字と光の筋の色)。")]
        private Color[] _countColors = StartCountdownEffectUtility.CreateDefaultCountColors();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnBind()
        {
            SetDoorX(View.LeftDoor, 0f);
            SetDoorX(View.RightDoor, 0f);
            StartCountdownEffectUtility.SetAlpha(View.LightSlit, 0f);
            View.CountLabel.alpha = 0f;
        }

        protected override Sequence BuildSequence(int remaining)
        {
            bool isStart = remaining <= 0;
            TextMeshProUGUI label = View.CountLabel;
            RectTransform leftDoor = View.LeftDoor;
            RectTransform rightDoor = View.RightDoor;
            Image slit = View.LightSlit;

            Color color = StartCountdownEffectUtility.ResolveCountColor(_countColors, remaining, 1f);
            float doorWidth = leftDoor.rect.width;

            label.text = isStart ? StartText : remaining.ToString();
            label.color = new Color(color.r, color.g, color.b, 0f);
            label.transform.localScale = Vector3.one * _entryScale;

            // 前の演出の途中でKillされても扉が半端な位置に残らないよう、毎回閉じた状態から始める
            SetDoorX(leftDoor, 0f);
            SetDoorX(rightDoor, 0f);
            slit.color = new Color(color.r, color.g, color.b, 0f);
            slit.transform.localScale = Vector3.one;

            Sequence sequence = DOTween.Sequence();
            sequence.Insert(0f, label.transform.DOScale(Vector3.one, _popInDuration).SetEase(Ease.OutBack));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(label, 1f, _popInDuration));

            if (isStart)
            {
                InsertStartOpen(sequence, leftDoor, rightDoor, slit, label, doorWidth);
            }
            else
            {
                InsertCrackLeak(sequence, leftDoor, rightDoor, slit, label, doorWidth);
            }

            return sequence;
        }

        /// <summary>扉を一瞬だけ細く開けて光を漏らし、すぐ閉じる(数字ごとの演出)。</summary>
        private void InsertCrackLeak(
            Sequence sequence, RectTransform leftDoor, RectTransform rightDoor, Image slit, TextMeshProUGUI label, float doorWidth)
        {
            float crack = doorWidth * _crackRatio;

            sequence.Insert(0f, leftDoor.DOAnchorPosX(-crack, CrackOpenDuration).SetEase(Ease.OutCubic));
            sequence.Insert(0f, rightDoor.DOAnchorPosX(crack, CrackOpenDuration).SetEase(Ease.OutCubic));
            sequence.Insert(CrackOpenDuration, leftDoor.DOAnchorPosX(0f, _crackCloseDuration).SetEase(Ease.InCubic));
            sequence.Insert(CrackOpenDuration, rightDoor.DOAnchorPosX(0f, _crackCloseDuration).SetEase(Ease.InCubic));

            InsertSlitFlash(sequence, slit, 0f, _slitFlashScaleX);

            sequence.Insert(_popInDuration + _holdDuration, StartCountdownEffectUtility.FadeLabel(label, 0f, _fadeOutDuration));
        }

        /// <summary>STARTの数字を見せたあと、扉を左右へ勢いよく開き切って画面を現す。</summary>
        private void InsertStartOpen(
            Sequence sequence, RectTransform leftDoor, RectTransform rightDoor, Image slit, TextMeshProUGUI label, float doorWidth)
        {
            sequence.Insert(_startOpenDelay, leftDoor.DOAnchorPosX(-doorWidth, _startOpenDuration).SetEase(Ease.InCubic));
            sequence.Insert(_startOpenDelay, rightDoor.DOAnchorPosX(doorWidth, _startOpenDuration).SetEase(Ease.InCubic));

            InsertSlitFlash(sequence, slit, _startOpenDelay, _startSlitFlashScaleX);

            sequence.Insert(
                _startOpenDelay,
                StartCountdownEffectUtility.FadeLabel(label, 0f, _startOpenDuration * StartLabelFadeRatio));
        }

        private void InsertSlitFlash(Sequence sequence, Image slit, float at, float scaleX)
        {
            sequence.Insert(at, slit.DOFade(1f, SlitFlashInDuration));
            sequence.Insert(at, slit.transform.DOScaleX(scaleX, SlitFlashInDuration));
            sequence.Insert(at + SlitFlashInDuration, slit.DOFade(0f, _slitFlashOutDuration));
            sequence.Insert(at + SlitFlashInDuration, slit.transform.DOScaleX(1f, _slitFlashOutDuration));
        }

        private static void SetDoorX(RectTransform door, float x)
        {
            Vector2 position = door.anchoredPosition;
            door.anchoredPosition = new Vector2(x, position.y);
        }
    }
}
