using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// RectTransformの拡張メソッド。
    /// </summary>
    public static class RectTransformExtensions
    {
        /// <summary>
        /// 画面上の点(スクリーン座標。マウスの位置など)が、このUIの矩形の中にあるかを返す。
        /// UIの拡大・回転も含めた、いま見えている矩形で判定する。
        /// CanvasがScreen Space - Cameraなどカメラを使う設定でも、そのカメラを使って正しく判定する。
        /// EventSystemを介さずに、入力(押された位置)から直接UIの上かを知りたいときに使う。
        /// </summary>
        public static bool ContainsScreenPoint(this RectTransform rect, Vector2 screenPoint)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera uiCamera = null;

            if (canvas != null)
            {
                Canvas rootCanvas = canvas.rootCanvas;
                uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            }

            return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, uiCamera);
        }
    }
}
