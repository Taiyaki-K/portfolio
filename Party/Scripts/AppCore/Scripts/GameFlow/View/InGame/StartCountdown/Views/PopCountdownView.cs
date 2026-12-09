using TMPro;
using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="PopCountdownEffect"/> の見た目の参照。カウントダウンの数字/STARTを表示するTMPを1つ持つ。
    /// </summary>
    public sealed class PopCountdownView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private TextMeshProUGUI _countLabel;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public TextMeshProUGUI CountLabel => _countLabel;
    }
}
