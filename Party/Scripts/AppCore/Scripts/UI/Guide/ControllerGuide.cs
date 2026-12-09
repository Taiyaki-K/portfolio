using System;
using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 「スティック + ボタン4つ(上・右・下・左)」を図にして、使う入力だけを光らせ、その横に使い道を書く汎用の操作説明UI。
    /// ミニゲームのOverview(操作説明)、人数選択の「えらぶ / きめる / もどる」の案内など、どの画面でも使い回せる。
    /// 光らせる入力は、Inspectorの <c>_entries</c> で指定するか、コードから <see cref="Show"/> で切り替える(Overviewで
    /// ミニゲームごとに変えるときなど)。指定されなかった入力は薄く表示され、ラベルも出ない。
    /// ボタンの位置は、プレイヤーが持ったときに見える向き(<see cref="ControllerInput"/>)で表す。
    /// 見た目の一式は、メニュー「GameObject > UI > Party > Controller Guide」でワンクリックで作れる。
    /// </summary>
    public sealed class ControllerGuide : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>1つの入力の見た目(丸の画像、ラベル、切り替わったときの演出)。</summary>
        [Serializable]
        private sealed class Glyph
        {
            [SerializeField] private Graphic _graphic;
            [SerializeField] private TMP_Text _label;
            [SerializeField, Tooltip("光ったときに Submit 演出を再生するUiFeedback。任意。")]
            private UiFeedback _feedback;

            public void SetInactive(Color inactiveColor)
            {
                if (_graphic != null) _graphic.color = inactiveColor;
                if (_label != null) _label.gameObject.SetActive(false);
            }

            public void SetActive(Color activeColor, string label, bool playFeedback)
            {
                if (_graphic != null) _graphic.color = activeColor;

                if (_label != null)
                {
                    bool hasLabel = !string.IsNullOrEmpty(label);
                    _label.gameObject.SetActive(hasLabel);
                    if (hasLabel) _label.text = label;
                }

                if (playFeedback && _feedback != null)
                {
                    _feedback.Play(UiFeedbackTrigger.Submit);
                }
            }
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultInactiveAlpha = 0.28f;

        private static readonly ControllerInput[] AllInputs = (ControllerInput[])Enum.GetValues(typeof(ControllerInput));

        [SerializeField] private Glyph _stick;
        [SerializeField] private Glyph _buttonUp;
        [SerializeField] private Glyph _buttonRight;
        [SerializeField] private Glyph _buttonDown;
        [SerializeField] private Glyph _buttonLeft;
        [SerializeField, Tooltip("光っている(使う)入力の色。画像は白なので、この色がそのまま出る。")]
        private Color _activeColor = Color.white;
        [SerializeField, Tooltip("光っていない(使わない)入力の色。透明度を下げて薄く見せる。")]
        private Color _inactiveColor = new(1f, 1f, 1f, DefaultInactiveAlpha);
        [SerializeField, Tooltip("この画面で光らせる入力と、その使い道。コードから Show() で切り替えるなら、空でよい。")]
        private ControllerGuideEntry[] _entries;

        private bool _hasShown;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            Show(_entries);
        }

        /// <summary>
        /// 指定した入力だけを光らせ、そのラベルを表示する。それ以外の入力は薄くして、ラベルを隠す。
        /// 2回目以降の表示では、光った入力に演出(UiFeedback の Submit)を再生する
        /// (最初の表示で全体がいっせいに動いて騒がしくならないよう、初回は演出なし)。
        /// </summary>
        public void Show(IReadOnlyList<ControllerGuideEntry> entries)
        {
            foreach (ControllerInput input in AllInputs)
            {
                GetGlyph(input)?.SetInactive(_inactiveColor);
            }

            bool playFeedback = _hasShown;
            _hasShown = true;

            if (entries == null) return;

            for (int i = 0; i < entries.Count; i++)
            {
                GetGlyph(entries[i].Input)?.SetActive(_activeColor, entries[i].Label, playFeedback);
            }
        }

        /// <summary>すべての入力を薄くして、ラベルを隠す。</summary>
        public void Clear()
        {
            Show(null);
        }

        private Glyph GetGlyph(ControllerInput input)
        {
            switch (input)
            {
                case ControllerInput.Stick: return _stick;
                case ControllerInput.ButtonUp: return _buttonUp;
                case ControllerInput.ButtonRight: return _buttonRight;
                case ControllerInput.ButtonDown: return _buttonDown;
                case ControllerInput.ButtonLeft: return _buttonLeft;
                default: throw new ArgumentOutOfRangeException(nameof(input), input, null);
            }
        }
    }
}
