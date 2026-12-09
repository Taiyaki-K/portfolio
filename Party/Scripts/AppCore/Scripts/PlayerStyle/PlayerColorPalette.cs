using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// P1〜P4 のプレイヤーカラーを保持するScriptableObject。
    /// Lobby・Result・キャラクターの色分けなど、「プレイヤーごとの色」が必要な箇所はすべてこのアセットを参照する
    /// (色の定義を1か所に集約し、画面ごとに色がずれないようにするため)。
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerColorPalette", menuName = "Party/Player Color Palette")]
    public sealed class PlayerColorPalette : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("先頭からP1, P2, P3, P4の色。最大参加人数(4人)以上の要素数にすること。")]
        private Color[] _colors = CreateDefaultColors();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>登録されている色の数。</summary>
        public int Count => _colors.Length;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// プレイヤーIndex(0始まり)に対応する色を返す。範囲外なら白を返す。
        /// </summary>
        public Color GetColor(int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= _colors.Length) return Color.white;
            return _colors[playerIndex];
        }

        /// <summary>初期値。彩度の高い、青・赤・緑・黄(Wiiのプレイヤーカラーを意識した並び)。</summary>
        private static Color[] CreateDefaultColors()
        {
            return new Color[]
            {
                new Color32(0x2D, 0x7F, 0xF9, 0xFF), // P1: 青
                new Color32(0xE8, 0x45, 0x3C, 0xFF), // P2: 赤
                new Color32(0x3B, 0xB2, 0x73, 0xFF), // P3: 緑
                new Color32(0xFF, 0xC8, 0x3D, 0xFF), // P4: 黄
            };
        }
    }
}
