using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="SignalCountdownEffect"/> の見た目の参照。
    /// 左から順に点灯していくランプのImage(<c>StartCountdownLamp.png</c> を設定する)と、「GO!」のラベルを持つ。
    /// </summary>
    public sealed class SignalCountdownView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("左から順に点灯するランプ。カウントダウンの秒数と同じ数(既定の3秒なら3つ)を並べる。StartCountdownLamp.png を設定する。")]
        private Image[] _lamps;
        [SerializeField, Tooltip("STARTのときに「GO!」と出すラベル。ランプの下などに置く。")]
        private TextMeshProUGUI _goLabel;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Image[] Lamps => _lamps;
        public TextMeshProUGUI GoLabel => _goLabel;
    }
}
