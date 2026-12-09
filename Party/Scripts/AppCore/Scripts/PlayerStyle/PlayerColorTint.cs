using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 同じオブジェクトの<see cref="Graphic"/>(Image / TextMeshProUGUI)を、指定したプレイヤーのカラー(<see cref="PlayerColorPalette"/>)で染める。
    /// 人数選択カードの「プレイヤーの丸」や、Resultの順位表示など、UIをプレイヤーカラーにしたいときに付ける。
    /// 注意: 同じオブジェクトに <see cref="UiFeedback"/> を付けないこと。<see cref="UiFeedback"/> は有効化時の色を初期状態として記憶し、
    /// 演出のたびにそこへ戻すため、このコンポーネントが染めた色が戻されてしまう(演出を付けたいときは親か子のオブジェクトに付ける)。
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class PlayerColorTint : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private PlayerColorPalette _palette;
        [SerializeField, Tooltip("染めるプレイヤーの番号(0始まり: 0=P1, 3=P4)。")]
        private int _playerIndex;

        private Graphic _graphic;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            Apply(_playerIndex);
        }

        /// <summary>
        /// プレイヤー番号を設定し、その番号のプレイヤーカラーで染める。
        /// </summary>
        public void Apply(int playerIndex)
        {
            _playerIndex = playerIndex;

            if (_palette == null)
            {
                Debug.LogWarning($"[PlayerColorTint] '{name}': PlayerColorPalette が未設定です。", this);
                return;
            }

            if (_graphic == null) _graphic = GetComponent<Graphic>();

            // アルファ(透明度)は、Inspectorで設定した値を保つ。
            Color color = _palette.GetColor(playerIndex);
            color.a = _graphic.color.a;
            _graphic.color = color;
        }

        /// <summary>エディタ上で、再生せずに色を確認するための操作(右上の︙メニューから実行)。</summary>
        [ContextMenu("色を反映する(プレビュー)")]
        private void PreviewColor()
        {
            Apply(_playerIndex);
        }
    }
}
