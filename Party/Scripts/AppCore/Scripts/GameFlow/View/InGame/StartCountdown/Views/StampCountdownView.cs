using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="StampCountdownEffect"/> の見た目の参照。
    /// 数字ラベル、STARTを左右から合体させる2つのラベル、衝撃波リング、全画面フラッシュを持つ。
    /// </summary>
    public sealed class StampCountdownView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private TextMeshProUGUI _countLabel;
        [SerializeField, Tooltip("STARTの左半分(「STA」)。Anchorは中央、Pivot=(1,0.5)、Alignmentは右寄せ、Anchored Position=(0,0)にする。")]
        private TextMeshProUGUI _startLeftLabel;
        [SerializeField, Tooltip("STARTの右半分(「RT!」)。Anchorは中央、Pivot=(0,0.5)、Alignmentは左寄せ、Anchored Position=(0,0)にする。")]
        private TextMeshProUGUI _startRightLabel;
        [SerializeField, Tooltip("FinalCountdownRing.png を設定した、数字と同じ中心のImage。Raycast Targetはオフにする。")]
        private Image _shockRing;
        [SerializeField, Tooltip("全画面を覆う白系の単色Image。Raycast Targetはオフにする。")]
        private Image _flash;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public TextMeshProUGUI CountLabel => _countLabel;
        public TextMeshProUGUI StartLeftLabel => _startLeftLabel;
        public TextMeshProUGUI StartRightLabel => _startRightLabel;
        public Image ShockRing => _shockRing;
        public Image Flash => _flash;
    }
}
