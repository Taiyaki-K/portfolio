using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 中心から放射状に広がる、光の筋(サンバースト)を描くUI。ゆっくり回り続ける。画像を使わず、三角形のメッシュで描く。
    /// 優勝の演出の背景に使う。<see cref="Create"/> で作ると透明な状態で始まり、<see cref="Reveal"/> でふわっと現れる。
    /// </summary>
    public sealed class SunburstGraphic : MaskableGraphic
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int RayCount = 12;
        private const int WedgeAndGapCount = 2;
        private const float Radius = 2400f;
        private const float SecondsPerTurn = 80f;
        private const float FullTurnDegrees = 360f;
        private const float FullTurnRadians = Mathf.PI * 2f;
        private const float RootSize = 100f;
        private const float HiddenAlpha = 0f;

        private float _visibleAlpha = 1f;
        private Tween _fadeTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>光の筋を作る。透明な状態で始まる。</summary>
        /// <param name="parent">親(Canvas配下のRectTransform)。</param>
        /// <param name="rayColor">光の筋の色。アルファは、現れきったときの濃さになる。</param>
        /// <param name="position">光の中心の位置(親の中心からの距離)。</param>
        public static SunburstGraphic Create(Transform parent, Color rayColor, Vector2 position)
        {
            RectTransform rect = RuntimeUiBuilder.CreateRect("Sunburst", parent, new Vector2(RootSize, RootSize), position);
            SunburstGraphic sunburst = rect.gameObject.AddComponent<SunburstGraphic>();

            sunburst.raycastTarget = false;
            sunburst._visibleAlpha = rayColor.a;
            rayColor.a = HiddenAlpha;
            sunburst.color = rayColor;
            return sunburst;
        }

        /// <summary>光の筋を、時間をかけて現す。</summary>
        public void Reveal(float duration)
        {
            _fadeTween?.Kill();
            _fadeTween = this.DOFade(_visibleAlpha, duration).SetLink(gameObject);
        }

        private void Update()
        {
            rectTransform.Rotate(0f, 0f, -FullTurnDegrees / SecondsPerTurn * Time.deltaTime);
        }

        /// <summary>筋(三角形)と、その間の隙間を交互に並べて、1周ぶんのメッシュを作る。</summary>
        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            float angleStep = FullTurnRadians / (RayCount * WedgeAndGapCount);

            for (int i = 0; i < RayCount; i++)
            {
                float startAngle = i * WedgeAndGapCount * angleStep;
                float endAngle = startAngle + angleStep;
                int firstIndex = vertexHelper.currentVertCount;

                vertex.position = Vector3.zero;
                vertexHelper.AddVert(vertex);

                vertex.position = new Vector3(Mathf.Cos(startAngle), Mathf.Sin(startAngle), 0f) * Radius;
                vertexHelper.AddVert(vertex);

                vertex.position = new Vector3(Mathf.Cos(endAngle), Mathf.Sin(endAngle), 0f) * Radius;
                vertexHelper.AddVert(vertex);

                vertexHelper.AddTriangle(firstIndex, firstIndex + 1, firstIndex + 2);
            }
        }
    }
}
