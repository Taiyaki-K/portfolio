using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="ShutterCountdownEffect"/> の見た目の参照。
    /// 左右の扉(画面を半分ずつ覆うパネル)・中央の光の筋・数字ラベルを持つ。
    /// </summary>
    public sealed class ShutterCountdownView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("左半分を覆う扉。Anchor Min=(0,0)/Max=(0.5,1)、Left/Right/Top/Bottomは0にする。")]
        private RectTransform _leftDoor;
        [SerializeField, Tooltip("右半分を覆う扉。Anchor Min=(0.5,0)/Max=(1,1)、Left/Right/Top/Bottomは0にする。")]
        private RectTransform _rightDoor;
        [SerializeField, Tooltip("画面中央に置く細い縦長のImage(幅6px程度・高さは画面いっぱい)。扉の隙間から漏れる光として使う。扉より手前に置く。")]
        private Image _lightSlit;
        [SerializeField, Tooltip("扉より手前に置く数字ラベル。")]
        private TextMeshProUGUI _countLabel;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public RectTransform LeftDoor => _leftDoor;
        public RectTransform RightDoor => _rightDoor;
        public Image LightSlit => _lightSlit;
        public TextMeshProUGUI CountLabel => _countLabel;
    }
}
