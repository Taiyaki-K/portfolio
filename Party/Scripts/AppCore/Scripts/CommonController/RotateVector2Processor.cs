#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.InputSystem;

namespace Party.AppCore
{
    /// <summary>
    /// Vector2の入力(スティック)を、指定した角度だけ回転させるInputProcessor。
    /// Joy-Conを1本だけ横向きに持って遊ぶとき、コントローラー基準の上下左右を、プレイヤーから見た上下左右へ合わせるために使う。
    /// バインドの processors に <c>RotateVector2(degrees=90)</c> のように書く。
    /// 角度は反時計回りが正で、コントローラーを反時計回りに90度傾けて持つなら +90、時計回りなら -90 を指定する。
    /// デバイスの値そのものは変えず、Actionを通した値だけが回転するため、Actionを読むコードはそのまま使える。
    /// </summary>
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public sealed class RotateVector2Processor : InputProcessor<Vector2>
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string ProcessorName = "RotateVector2";

        /// <summary>回転角(度)。反時計回りが正。Input Systemがバインドの記述から設定するため、publicなフィールドにしている。</summary>
        public float degrees;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
#if UNITY_EDITOR
        static RotateVector2Processor()
        {
            Register();
        }
#endif

        // Actionが読み込まれる前(最初のシーンのAwakeより前)に登録する。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            InputSystem.RegisterProcessor<RotateVector2Processor>(ProcessorName);
        }

        public override Vector2 Process(Vector2 value, InputControl control)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            return new Vector2(
                value.x * cos - value.y * sin,
                value.x * sin + value.y * cos);
        }
    }
}
