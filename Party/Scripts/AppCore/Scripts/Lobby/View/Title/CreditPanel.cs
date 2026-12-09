using System.Threading;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;
using R3;
using TMPro;

namespace Party.AppCore
{
    /// <summary>
    /// タイトル画面のクレジット表示。<see cref="CreditData"/> のタイトルと本文を、開くたびに読み直してそのまま表示する
    /// (本文のTextMeshProのリッチテキストも、そのまま効く)。本文が長くなっても、スクロールして全部読める。
    /// スクロールの操作は、マウスのホイール、マウスでのドラッグ・スクロールバー(<see cref="ScrollRect"/>の標準の挙動)と、
    /// コントローラーのスティックの上下(開いている間だけ全デバイスのスティックを読む)に対応する。
    /// 開閉(<see cref="Open"/> / <see cref="Close"/>)は、このコンポーネントが付いたGameObjectのアクティブを切り替えるだけで、
    /// どの入力で開閉するかは <see cref="TitlePanel"/> が決める(「どのボタンでも遷移」の入力処理と同じ場所で振り分けるため)。
    /// 開いた直後は、先頭が見えるようにスクロール位置を一番上に戻す。
    /// </summary>
    public sealed class CreditPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultStickScrollSpeed = 900f;
        private const float StickDeadZone = 0.2f;
        private const float ScrollTop = 1f;

        [SerializeField, Tooltip("表示する内容。")]
        private CreditData _data;
        [SerializeField, Tooltip("大見出しを表示するText。")]
        private TMP_Text _titleText;
        [SerializeField, Tooltip("本文を表示するText(スクロールする中身)。")]
        private TMP_Text _bodyText;
        [SerializeField, Tooltip("本文のスクロール領域。")]
        private ScrollRect _scrollRect;
        [SerializeField, Tooltip("見えているパネルの矩形。マウスでこの中を押したときは、スクロールのドラッグかもしれないので閉じない判定に使う。")]
        private RectTransform _panelRect;
        [SerializeField, Tooltip("スティックを倒しきったときのスクロール速度(1秒あたりに動く画面上の距離)。")]
        private float _stickScrollSpeed = DefaultStickScrollSpeed;

        private DisposableBag _inputBag = new();
        private InputAction _stickAction;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>クレジットを表示している最中か。</summary>
        public bool IsOpen => gameObject.activeSelf;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            ApplyData();

            // クレジットを開いている間だけ、スクロール用に全デバイスのスティックを読む(人数選択画面と同じく、専用の入力を持つ)。
            PartyGameActions actions = new();
            actions.Enable();
            _stickAction = actions.Player.Stick;
            actions.DisableAndDispose().AddTo(ref _inputBag);

            ResetScrollAsync(destroyCancellationToken).Forget();
        }

        private void OnDisable()
        {
            _inputBag.Dispose();
            _inputBag = new DisposableBag();
            _stickAction = null;
        }

        /// <summary>クレジットを開く(表示する)。</summary>
        public void Open()
        {
            gameObject.SetActive(true);
        }

        /// <summary>クレジットを閉じる(隠す)。</summary>
        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>画面上の点(マウスの位置など)が、見えているパネルの中かを返す。パネルが未設定なら常にfalse。</summary>
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            return _panelRect != null && _panelRect.ContainsScreenPoint(screenPoint);
        }

        private void Update()
        {
            if (_stickAction == null || _scrollRect == null) return;

            float vertical = _stickAction.ReadValue<Vector2>().y;
            if (Mathf.Abs(vertical) < StickDeadZone) return;

            // 内容が表示領域に収まっているときは、動かすものが無い。
            float scrollableHeight = _scrollRect.content.rect.height - _scrollRect.viewport.rect.height;
            if (scrollableHeight <= 0f) return;

            // スティックを上に倒すと上の内容が見えるように、位置(1が一番上)を増やす。距離を、スクロールできる範囲に対する割合へ直して足す。
            float delta = vertical * _stickScrollSpeed * Time.unscaledDeltaTime / scrollableHeight;
            _scrollRect.verticalNormalizedPosition = Mathf.Clamp01(_scrollRect.verticalNormalizedPosition + delta);
        }

        /// <summary>
        /// <see cref="CreditData"/> の内容を、見出しと本文のTextへ反映する。
        /// 開くたびに呼ぶので、実行中にアセットを書き換えても、次に開いたときから反映される。
        /// </summary>
        private void ApplyData()
        {
            if (_data == null)
            {
                Debug.LogWarning("[CreditPanel] CreditData が割り当てられていません。", this);
                return;
            }

            if (_titleText != null)
            {
                _titleText.text = _data.Title;
            }

            if (_bodyText != null)
            {
                _bodyText.text = _data.Body;
            }
        }

        /// <summary>
        /// スクロール位置を一番上へ戻す。本文の高さ(TextMeshProの文字数に応じた高さ)は、
        /// 有効になった同じフレームには確定しないため、1フレーム待ってレイアウトを更新してから戻す。
        /// </summary>
        private async UniTaskVoid ResetScrollAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            await UniTask.NextFrame(linkedCts.Token);

            // 待っている間に閉じられた場合は、何もしない。
            if (!isActiveAndEnabled || _scrollRect == null) return;

            LayoutRebuilder.ForceRebuildLayoutImmediate(_scrollRect.content);
            _scrollRect.verticalNormalizedPosition = ScrollTop;
        }
    }
}
