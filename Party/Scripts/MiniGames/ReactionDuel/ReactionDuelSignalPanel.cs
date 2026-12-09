using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using TMPro;

namespace Party.ReactionDuel
{
    /// <summary>
    /// 早押し対決の画面中央の表示。「READY…」・合図の「!」・試合の紹介や1本の結果の言葉を切り替える。
    /// 「!」だけは白地に赤で出し、待っている間(暗い地)との違いを一目で分かるようにする。
    /// 組み立ては <see cref="ReactionDuelBoard"/>、いつ何を出すかは <see cref="ReactionDuelGame"/> が決め、このクラスは見た目だけを担当する。
    /// </summary>
    public sealed class ReactionDuelSignalPanel
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string ReadyText = "READY…";
        private const string SignalText = "!";
        private const float ReadyFontSize = 110f;
        private const float SignalFontSize = 240f;
        private const float MessageFontSize = 96f;
        private const float PunchStrength = 0.15f;
        private const float PunchSeconds = 0.3f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.5f;

        private static readonly Color IdlePanelColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color ReadyTextColor = new(0.85f, 0.85f, 0.85f, 1f);
        private static readonly Color SignalPanelColor = Color.white;
        private static readonly Color SignalTextColor = new Color32(0xE8, 0x1E, 0x3C, 0xFF);
        private static readonly Color MessageTextColor = Color.white;
        private static readonly Color AlertTextColor = new Color32(0xFF, 0x6B, 0x6B, 0xFF);

        private readonly Image _panel;
        private readonly TMP_Text _mainText;
        private readonly TMP_Text _subText;
        private Tween _punchTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <param name="panel">中央の四角。色を切り替える。</param>
        /// <param name="mainText">大きい文字(「!」や言葉)。大きさは自動で縮む設定にしておく。</param>
        /// <param name="subText">その下の小さい文字。</param>
        public ReactionDuelSignalPanel(Image panel, TMP_Text mainText, TMP_Text subText)
        {
            _panel = panel;
            _mainText = mainText;
            _subText = subText;

            Hide();
        }

        public void Hide()
        {
            _panel.gameObject.SetActive(false);
        }

        /// <summary>合図を待つ「READY…」を出す。弾ませない(合図と見分けやすくするため)。</summary>
        public void ShowReady()
        {
            Show(IdlePanelColor, ReadyText, ReadyTextColor, ReadyFontSize, string.Empty);
        }

        /// <summary>合図の「!」を出す。</summary>
        public void ShowSignal()
        {
            Show(SignalPanelColor, SignalText, SignalTextColor, SignalFontSize, string.Empty);
            Punch();
        }

        /// <summary>言葉を出す(試合の紹介・1本の結果など)。TMP のリッチテキスト(色タグ)が使える。</summary>
        public void ShowMessage(string mainText, string subText)
        {
            Show(IdlePanelColor, mainText, MessageTextColor, MessageFontSize, subText);
            Punch();
        }

        /// <summary>注意の言葉を赤で出す(フライング)。</summary>
        public void ShowAlert(string mainText, string subText)
        {
            Show(IdlePanelColor, mainText, AlertTextColor, MessageFontSize, subText);
            Punch();
        }

        private void Show(Color panelColor, string mainText, Color mainColor, float mainFontSize, string subText)
        {
            _panel.gameObject.SetActive(true);
            _panel.color = panelColor;

            _mainText.text = mainText;
            _mainText.color = mainColor;
            _mainText.fontSizeMax = mainFontSize;
            _mainText.fontSize = mainFontSize;

            _subText.text = subText;
        }

        /// <summary>中央の四角ごと弾ませる。前の弾みが残っていたら、元の大きさに戻してから始める。</summary>
        private void Punch()
        {
            if (_punchTween != null && _punchTween.IsActive()) _punchTween.Complete();

            _punchTween = _panel.rectTransform
                .DOPunchScale(Vector3.one * PunchStrength, PunchSeconds, PunchVibrato, PunchElasticity)
                .SetLink(_panel.gameObject);
        }
    }
}
