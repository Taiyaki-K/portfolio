using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// テストランチャーでの、キーボードの使い方(<see cref="TestInputSource.Keyboard"/> のとき)。
    /// どちらの場合も、接続中のProコン・Joy-Conがあれば、P1はそれでも操作できる。
    /// </summary>
    public enum TestKeyboardLayout
    {
        /// <summary>P1〜P4が、それぞれ専用のテスト配置(P1は数字キー 1〜8)で操作する。4人分のキーが重ならない標準の配置。</summary>
        [InspectorName("標準(P1〜P4とも専用のキー)")]
        Standard,

        /// <summary>
        /// P1だけが、通常のキーボード配置(WASD・矢印キーで移動、ZXCVでボタン)で操作する。
        /// P2〜P4のテスト配置とキーが重なる(W / A S D / Z X C V)ため、P2〜P4は操作できない(接続済みのまま入力を受けない)。
        /// </summary>
        [InspectorName("P1だけ WASD + ZXCV(P2〜P4は操作しない)")]
        P1Wasd,
    }
}
