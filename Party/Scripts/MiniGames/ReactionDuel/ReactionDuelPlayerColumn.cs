using System.Globalization;

using UnityEngine;

using DG.Tweening;
using TMPro;

namespace Party.ReactionDuel
{
    /// <summary>
    /// 早押し対決の1人分の列の表示。上から、名前帯(プレイヤーカラー)・印(取った本数の「●○」か、決定戦の順位)・一言(反応時間など)。
    /// 列の組み立てと並べ方は <see cref="ReactionDuelBoard"/>、いつ何を出すかは <see cref="ReactionDuelGame"/> が決め、このクラスは見た目だけを担当する。
    /// </summary>
    public sealed class ReactionDuelPlayerColumn
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const char FilledPip = '●';
        private const char EmptyPip = '○';
        // 反応時間は小数第3位まで出す(「0.231秒」)。
        private const string ReactionNumberFormat = "0.000";
        private const string ReactionSuffix = "秒";
        private const string FlyingText = "フライング!";
        private const string WinnerText = "勝ち!";
        private const string ChampionText = "優勝!";
        private const string RankFormat = "{0}位";
        private const float DimmedAlpha = 0.35f;
        private const float NormalAlpha = 1f;
        private const float PunchStrength = 0.25f;
        private const float PunchSeconds = 0.35f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.5f;

        private static readonly Color PipColor = Color.white;
        private static readonly Color RankColor = Color.white;
        private static readonly Color ReactionColor = Color.white;
        private static readonly Color FlyingColor = new Color32(0xFF, 0x6B, 0x6B, 0xFF);
        private static readonly Color WinnerColor = new Color32(0xFF, 0xD8, 0x4D, 0xFF);

        private readonly RectTransform _root;
        private readonly CanvasGroup _canvasGroup;
        private readonly TMP_Text _markText;
        private readonly TMP_Text _statusText;
        private Tween _markPunchTween;
        private Tween _statusPunchTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <param name="root">列全体。表示・非表示と位置を切り替える。</param>
        /// <param name="canvasGroup">列全体を薄くするためのもの(<paramref name="root"/> に付ける)。</param>
        /// <param name="markText">印(取った本数・順位)の文字。</param>
        /// <param name="statusText">一言(反応時間・フライング・勝ち)の文字。</param>
        public ReactionDuelPlayerColumn(RectTransform root, CanvasGroup canvasGroup, TMP_Text markText, TMP_Text statusText)
        {
            _root = root;
            _canvasGroup = canvasGroup;
            _markText = markText;
            _statusText = statusText;

            ResetForMatch();
            Hide();
        }

        /// <summary>列を、指定した位置に出す。</summary>
        public void Place(Vector2 position)
        {
            _root.anchoredPosition = position;
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        /// <summary>試合の始めの状態にする(印と一言を消し、薄くしていたら戻す)。</summary>
        public void ResetForMatch()
        {
            _markText.text = string.Empty;
            _statusText.text = string.Empty;
            SetDimmed(false);
        }

        /// <summary>取った本数を「●○」で出す。1本以上なら弾ませる。</summary>
        /// <param name="points">取った本数。</param>
        /// <param name="pointsToWin">先取本数(●と○の合計の数)。</param>
        public void ShowPoints(int points, int pointsToWin)
        {
            int filledCount = Mathf.Clamp(points, 0, pointsToWin);
            _markText.color = PipColor;
            _markText.text = new string(FilledPip, filledCount) + new string(EmptyPip, pointsToWin - filledCount);

            if (filledCount > 0) Punch(_markText, ref _markPunchTween);
        }

        /// <summary>決定戦の順位を「1位」のように出す。</summary>
        public void ShowRank(int rank)
        {
            _markText.color = RankColor;
            _markText.text = string.Format(CultureInfo.InvariantCulture, RankFormat, rank);
            Punch(_markText, ref _markPunchTween);
        }

        public void ClearStatus()
        {
            _statusText.text = string.Empty;
        }

        /// <summary>合図からの反応時間を「0.231秒」のように出す。</summary>
        public void ShowReaction(float seconds)
        {
            _statusText.color = ReactionColor;
            _statusText.text = seconds.ToString(ReactionNumberFormat, CultureInfo.InvariantCulture) + ReactionSuffix;
            Punch(_statusText, ref _statusPunchTween);
        }

        public void ShowFlying()
        {
            _statusText.color = FlyingColor;
            _statusText.text = FlyingText;
            Punch(_statusText, ref _statusPunchTween);
        }

        /// <summary>試合に勝ったことを出す。</summary>
        public void ShowWinner()
        {
            _statusText.color = WinnerColor;
            _statusText.text = WinnerText;
            Punch(_statusText, ref _statusPunchTween);
        }

        /// <summary>全試合を通しての優勝を出す。</summary>
        public void ShowChampion()
        {
            _statusText.color = WinnerColor;
            _statusText.text = ChampionText;
            Punch(_statusText, ref _statusPunchTween);
        }

        /// <summary>列全体を薄くする(負けた人・今の1本に出ていない人)。</summary>
        public void SetDimmed(bool isDimmed)
        {
            _canvasGroup.alpha = isDimmed ? DimmedAlpha : NormalAlpha;
        }

        /// <summary>文字を「ぽよん」と弾ませる。前の弾みが残っていたら、元の大きさに戻してから始める。</summary>
        private static void Punch(TMP_Text text, ref Tween punchTween)
        {
            if (punchTween != null && punchTween.IsActive()) punchTween.Complete();

            punchTween = text.rectTransform
                .DOPunchScale(Vector3.one * PunchStrength, PunchSeconds, PunchVibrato, PunchElasticity)
                .SetLink(text.gameObject);
        }
    }
}
