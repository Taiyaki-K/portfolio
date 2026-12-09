using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// 紙吹雪。色とりどりの小さな四角が、ひらひら回りながら上から降り続ける。画像を使わず、単色のImageで作る。
    /// 優勝の演出に使う。<see cref="Create"/> で作ったあと、<see cref="Play"/> を呼ぶと降り始める(それまでは何も出ない)。
    /// 降る範囲は、このオブジェクトの矩形いっぱい(<see cref="Create"/> は親いっぱいに広げて作る)。
    /// </summary>
    public sealed class ConfettiRain : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        private sealed class Piece
        {
            public RectTransform Rect;
            public float FallSpeed;
            public float SpinSpeed;
            public float Angle;
            public float SwayPhase;
            public float BaseX;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int PieceCount = 70;
        private const float MinPieceWidth = 14f;
        private const float MaxPieceWidth = 28f;
        private const float PieceHeightRatio = 0.55f;
        private const float MinFallSpeed = 140f;
        private const float MaxFallSpeed = 320f;
        private const float MaxSpinSpeed = 240f;
        private const float SwayAmplitude = 40f;
        private const float SwaySpeed = 2.2f;
        private const float OffscreenMargin = 60f;
        private const float FullTurnDegrees = 360f;

        private readonly List<Piece> _pieces = new List<Piece>(PieceCount);
        private Rect _area;
        private bool _isPlaying;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>親いっぱいに広がる紙吹雪の置き場を作る。まだ何も降らない。</summary>
        public static ConfettiRain Create(Transform parent)
        {
            RectTransform rect = RuntimeUiBuilder.CreateRect("Confetti", parent, Vector2.zero, Vector2.zero);
            RuntimeUiBuilder.Stretch(rect, Vector2.zero, Vector2.zero);
            return rect.gameObject.AddComponent<ConfettiRain>();
        }

        /// <summary>紙吹雪を降らせ始める。二度目以降は何もしない。</summary>
        /// <param name="colors">紙吹雪の色(この中から順に使う)。</param>
        public void Play(IReadOnlyList<Color> colors)
        {
            if (_isPlaying || colors == null || colors.Count == 0) return;

            _isPlaying = true;
            _area = ((RectTransform)transform).rect;

            for (int i = 0; i < PieceCount; i++)
            {
                float width = Random.Range(MinPieceWidth, MaxPieceWidth);
                Vector2 size = new Vector2(width, width * PieceHeightRatio);

                Image image = RuntimeUiBuilder.CreateImage("Piece", transform, null, colors[i % colors.Count], size, Vector2.zero);

                Piece piece = new Piece
                {
                    Rect = image.rectTransform,
                    FallSpeed = Random.Range(MinFallSpeed, MaxFallSpeed),
                    SpinSpeed = Random.Range(-MaxSpinSpeed, MaxSpinSpeed),
                    Angle = Random.Range(0f, FullTurnDegrees),
                    SwayPhase = Random.Range(0f, FullTurnDegrees),
                };

                // 最初は、画面の上の外に散らして並べる。上から順に降ってくるように見える。
                piece.BaseX = RandomX();
                piece.Rect.anchoredPosition = new Vector2(piece.BaseX, _area.yMax + OffscreenMargin + Random.Range(0f, _area.height));
                _pieces.Add(piece);
            }
        }

        private void Update()
        {
            if (!_isPlaying) return;

            float bottom = _area.yMin - OffscreenMargin;

            foreach (Piece piece in _pieces)
            {
                float y = piece.Rect.anchoredPosition.y - piece.FallSpeed * Time.deltaTime;
                if (y < bottom)
                {
                    // 下まで落ちたら、上へ戻して、横の位置を引き直す。
                    y = _area.yMax + OffscreenMargin;
                    piece.BaseX = RandomX();
                }

                piece.Angle += piece.SpinSpeed * Time.deltaTime;
                piece.SwayPhase += SwaySpeed * Time.deltaTime;

                float x = piece.BaseX + Mathf.Sin(piece.SwayPhase) * SwayAmplitude;
                piece.Rect.anchoredPosition = new Vector2(x, y);
                piece.Rect.localEulerAngles = new Vector3(0f, 0f, piece.Angle);
            }
        }

        private float RandomX()
        {
            return Random.Range(_area.xMin, _area.xMax);
        }
    }
}
