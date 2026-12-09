using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="RingCountdownEffect"/> の見た目の参照。
    /// リング(<c>FinalCountdownRing.png</c> を設定したImage)と数字ラベルを、同じ中心に重ねて置く。
    /// </summary>
    public sealed class RingCountdownView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("FinalCountdownRing.png を設定した、数字と同じ中心のImage。Raycast Targetはオフにする。")]
        private Image _ring;
        [SerializeField] private TextMeshProUGUI _countLabel;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Image Ring => _ring;
        public TextMeshProUGUI CountLabel => _countLabel;
    }
}
