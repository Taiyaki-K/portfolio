using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 文字(TextMeshPro)の後ろに敷く、半透明のカプセルなどの下地。背景の柄や色に負けず、文字を読みやすくする。
    /// 文字の幅に合わせて伸び縮みし、文字が非表示・空のときは一緒に消える(<see cref="ControllerGuide"/> の使わない入力など)。
    /// この部品は下地の Image に付け、下地は、文字と同じ親の、文字より上(先)の兄弟に置く
    /// (UIは、後ろの兄弟・子ほど手前に描かれるので、文字の子にすると、文字より手前に出てしまう)。
    /// 文字の様子は、下地の側で毎フレーム見る。文字の側に付けると、文字が一度も有効にならないまま非表示にされたとき
    /// (シーンの読み込み中に、ほかの部品が文字を SetActive(false) したときなど)に、下地を消す機会が無いため。
    /// 下地の画像は、9分割(Sliced)のカプセル(<c>Sprites/Menu/TextCapsule.png</c>)を想定している。
    /// 両端が半円になるよう、Pixels Per Unit Multiplier を高さから自動で決める。
    /// 文字と下地の大きさ(Scale)・回転は、そろっている前提(同じ親の兄弟なら、ふつうはそろっている)。
    /// 文字の後ろに敷く作業は、メニュー「GameObject > UI > Party > Text Backdrop」でまとめてできる。
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class TextBackdrop : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultHorizontalPadding = 14f;
        private const float DefaultHeight = 40f;
        private const float HalfwayPivot = 0.5f;

        private static readonly Vector2 CenterAnchor = new(HalfwayPivot, HalfwayPivot);

        [SerializeField, Tooltip("この下地を後ろに敷く文字。下地と同じ親の、下地より後ろ(下)の兄弟にある文字を指定する。")]
        private TMP_Text _label;
        [SerializeField, Min(0f), Tooltip("文字の左右に足す余白(片側ぶん)。")]
        private float _horizontalPadding = DefaultHorizontalPadding;
        [SerializeField, Min(1f), Tooltip("下地の高さ。幅は、文字の幅に左右の余白を足した長さ(高さより短くはならない)。")]
        private float _height = DefaultHeight;

        private Image _image;
        private string _fittedText;
        private Vector2 _fittedLabelSize;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>この下地を後ろに敷いている文字。</summary>
        public TMP_Text Label => _label;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        private void LateUpdate()
        {
            bool isVisible = _label != null && _label.isActiveAndEnabled && !string.IsNullOrEmpty(_label.text);
            if (_image.enabled != isVisible) _image.enabled = isVisible;
            if (!isVisible) return;

            Vector2 labelSize = _label.rectTransform.rect.size;
            if (string.Equals(_label.text, _fittedText) && labelSize == _fittedLabelSize) return;

            Fit();
        }

        /// <summary>
        /// 文字の今の幅に合わせて、下地の位置と大きさを決め直す。文字が変わったときは自動で呼ばれる。
        /// エディタのメニューから、敷いた直後の見た目合わせにも使う(再生していなくても動く)。
        /// </summary>
        public void Fit()
        {
            if (_label == null) return;

            // 再生していないとき(エディタのメニューから呼ぶとき)は Awake が呼ばれていないので、ここで取り直す。
            Image image = GetComponent<Image>();
            RectTransform rect = (RectTransform)transform;
            RectTransform labelRect = _label.rectTransform;

            _label.ForceMeshUpdate();
            Bounds textBounds = _label.textBounds;
            Rect labelLocalRect = labelRect.rect;

            // 横は文字の見た目の中心に、縦は文字の枠の中心に合わせる(縦を文字の形で決めると、文字ごとに上下にずれるため)。
            float width = Mathf.Max(textBounds.size.x + _horizontalPadding * 2f, _height);
            Vector3 localCenter = new(textBounds.center.x, labelLocalRect.center.y, 0f);

            rect.anchorMin = CenterAnchor;
            rect.anchorMax = CenterAnchor;
            rect.pivot = CenterAnchor;
            rect.position = labelRect.TransformPoint(localCenter);
            rect.sizeDelta = new Vector2(width, _height);

            ApplyRoundEnds(image);

            _fittedText = _label.text;
            _fittedLabelSize = labelLocalRect.size;
        }

        /// <summary>
        /// 9分割の端(画像の高さの半分)が、表示する高さのちょうど半分になるよう、Pixels Per Unit Multiplier を決める。
        /// こうすると、高さを変えても両端が半円のままになる。
        /// </summary>
        private void ApplyRoundEnds(Image image)
        {
            Sprite sprite = image.sprite;
            if (sprite == null) return;

            float referencePixelsPerUnit = image.canvas != null ? image.canvas.referencePixelsPerUnit : sprite.pixelsPerUnit;
            image.pixelsPerUnitMultiplier = sprite.rect.height / _height * referencePixelsPerUnit / sprite.pixelsPerUnit;
        }
    }
}
