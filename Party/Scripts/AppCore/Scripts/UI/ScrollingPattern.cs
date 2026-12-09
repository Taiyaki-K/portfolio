using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 繰り返しの模様(ストライプ・水玉など)を敷き詰めた <see cref="RawImage"/> を、一定の速さで流し続ける背景用コンポーネント。
    /// 画像の Wrap Mode が Repeat であること(<c>Sprites/Title/</c> のタイル画像は自動で設定される)。
    /// タイルは常に正方形で並べ、画面の縦横比が変わっても模様が歪まない。流す速さはタイルの数で指定するので、解像度に依存しない。
    /// 色は RawImage の Color で変える(タイル画像は白なので、その色がそのまま模様の色になる)。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class ScrollingPattern : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultTileCountX = 6f;
        private const float DefaultScrollSpeedX = 0.04f;
        private const float DefaultScrollSpeedY = -0.04f;
        private const float WrapPeriod = 1f;

        [SerializeField, Tooltip("画面の幅にタイルをいくつ並べるか。小さいほど模様が大きくなる。")]
        private float _tileCountX = DefaultTileCountX;
        [SerializeField, Tooltip("1秒あたりに流れるタイルの数(横, 縦)。斜めストライプ(右上がり)を、ストライプと直角に流したいときは (正, 負) の同じ大きさにする。")]
        private Vector2 _scrollSpeed = new(DefaultScrollSpeedX, DefaultScrollSpeedY);

        private RawImage _rawImage;
        private RectTransform _rectTransform;
        private Vector2 _offset;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _rawImage = GetComponent<RawImage>();
            _rectTransform = (RectTransform)transform;
        }

        private void Update()
        {
            Rect rect = _rectTransform.rect;
            if (rect.width <= 0f) return;

            _offset += _scrollSpeed * Time.unscaledDeltaTime;
            _offset.x = Mathf.Repeat(_offset.x, WrapPeriod);
            _offset.y = Mathf.Repeat(_offset.y, WrapPeriod);

            float tileCountY = _tileCountX * rect.height / rect.width;
            _rawImage.uvRect = new Rect(_offset.x, _offset.y, _tileCountX, tileCountY);
        }
    }
}
