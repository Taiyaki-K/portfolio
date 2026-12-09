using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// テストランチャーでの、プレイヤーの入力の取り方。
    /// </summary>
    public enum TestInputSource
    {
        /// <summary>
        /// キーボードで最大4人分を操作する(キー配置は <see cref="TestKeyboardLayout"/> で選ぶ)。
        /// P1だけは、接続中のProコン・Joy-Conがあればそれでも操作できる。
        /// </summary>
        [InspectorName("キーボード(P1はコントローラーも可)")]
        Keyboard,

        /// <summary>
        /// Play開始後に接続画面(<c>TestControllerConnectView</c>。Editor専用)を出し、全員が自分のコントローラーのボタンを押して
        /// P1、P2…へ割り当ててから、本編(または選んだ開始地点)へ進む。キーボードは使わない。
        /// </summary>
        [InspectorName("全員コントローラー(接続画面を通す)")]
        AllControllers,
    }
}
