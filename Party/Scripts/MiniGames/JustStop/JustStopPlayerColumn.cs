using System.Globalization;

using UnityEngine;

using DG.Tweening;
using TMPro;

namespace Party.JustStop
{
    /// <summary>
    /// ぴったりストップの1人分の列の表示。タイマーの数字(大)と、その下の一言(小)を切り替える。
    /// 列の組み立ては <see cref="JustStopBoard"/>、いつ何を出すかは <see cref="JustStopGame"/> が決め、このクラスは見た目だけを担当する。
    /// </summary>
    public sealed class JustStopPlayerColumn
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 数字は常に小数第2位まで出す(「10.00」「9.50」)。TMP の SetText("{0:2}") は末尾の0を省くことがあるので、string の書式で作る。
        private const string SecondsNumberFormat = "0.00";
        private const string HiddenTimeText = "??.??";
        private const string StoppedTimeText = "STOP!";
        private const string NoStopTimeText = "--.--";
        private const string NoStopSubText = "ストップなし";
        private const string PerfectSubText = "ぴったり!";
        private const string EarlySubFormat = "{0:0.00}秒はやい";
        private const string LateSubFormat = "{0:0.00}秒おそい";
        private const float InitialSeconds = 0f;
        private const float PunchStrength = 0.25f;
        private const float PunchSeconds = 0.35f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.5f;

        private static readonly Color RunningColor = Color.white;
        private static readonly Color HiddenColor = new(0.65f, 0.65f, 0.65f, 1f);
        private static readonly Color StoppedColor = new Color32(0xFF, 0xD8, 0x4D, 0xFF);
        private static readonly Color ResultColor = Color.white;
        private static readonly Color BestColor = new Color32(0xF7, 0xB5, 0x00, 0xFF);

        private readonly TMP_Text _timeText;
        private readonly TMP_Text _subText;
        private Tween _punchTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public JustStopPlayerColumn(TMP_Text timeText, TMP_Text subText)
        {
            _timeText = timeText;
            _subText = subText;

            _timeText.color = RunningColor;
            _timeText.text = FormatSeconds(InitialSeconds);
            _subText.text = string.Empty;
        }

        /// <summary>動いているタイマーの数字を出す(毎フレーム呼ぶ)。</summary>
        public void ShowRunningTime(float seconds)
        {
            _timeText.text = FormatSeconds(seconds);
        }

        /// <summary>数字を「??.??」にして見えなくする。</summary>
        public void ShowHidden()
        {
            _timeText.color = HiddenColor;
            _timeText.text = HiddenTimeText;
        }

        /// <summary>止めたことだけを「STOP!」で出す(数字は見せない)。</summary>
        public void ShowStopped()
        {
            _timeText.color = StoppedColor;
            _timeText.text = StoppedTimeText;
            Punch();
        }

        /// <summary>止めた数字と、目標との差を出す。</summary>
        /// <param name="stoppedSeconds">止めたときの数字。</param>
        /// <param name="diffSeconds">目標との差(0以上)。</param>
        /// <param name="isEarly">目標より前に止めたか。</param>
        /// <param name="isBest">いちばん目標に近いか(同着を含む)。数字を金色にする。</param>
        public void ShowResult(float stoppedSeconds, float diffSeconds, bool isEarly, bool isBest)
        {
            _timeText.color = isBest ? BestColor : ResultColor;
            _timeText.text = FormatSeconds(stoppedSeconds);

            _subText.text = Mathf.Approximately(diffSeconds, 0f)
                ? PerfectSubText
                : string.Format(CultureInfo.InvariantCulture, isEarly ? EarlySubFormat : LateSubFormat, diffSeconds);

            Punch();
        }

        /// <summary>止めなかった人の列。数字の代わりに「--.--」を出す。</summary>
        public void ShowNoStop()
        {
            _timeText.color = HiddenColor;
            _timeText.text = NoStopTimeText;
            _subText.text = NoStopSubText;
        }

        private static string FormatSeconds(float seconds)
        {
            return seconds.ToString(SecondsNumberFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>数字を「ぽよん」と弾ませる。前の弾みが残っていたら、元の大きさに戻してから始める。</summary>
        private void Punch()
        {
            if (_punchTween != null && _punchTween.IsActive()) _punchTween.Complete();

            _punchTween = _timeText.rectTransform
                .DOPunchScale(Vector3.one * PunchStrength, PunchSeconds, PunchVibrato, PunchElasticity)
                .SetLink(_timeText.gameObject);
        }
    }
}
