using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// UIをコード(実行時)で組み立てるための、小さな生成ヘルパー。人数や同率の組み合わせで形が変わる画面(FinalResultの表彰台など)が使う。
    /// 作るオブジェクトは、親と同じLayerにする(Canvasを映すカメラの対象から外れないように)。
    /// </summary>
    internal static class RuntimeUiBuilder
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private static readonly Vector2 CenterAnchor = new Vector2(0.5f, 0.5f);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>空のRectTransformを作る。アンカーとピボットは中央。</summary>
        public static RectTransform CreateRect(string objectName, Transform parent, Vector2 size, Vector2 position)
        {
            GameObject created = new GameObject(objectName, typeof(RectTransform));
            created.layer = parent.gameObject.layer;

            RectTransform rect = (RectTransform)created.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = CenterAnchor;
            rect.anchorMax = CenterAnchor;
            rect.pivot = CenterAnchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        /// <summary>親いっぱいに広げる。余白は、左下と右上の内側への距離(右上は負の値で内側へ入る)で指定する。</summary>
        public static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        /// <summary>Imageを作る。スプライトが無ければ、単色の四角になる。クリックは拾わない。</summary>
        public static Image CreateImage(string objectName, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 position)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>中央揃え・太字・折り返しなしのTextMeshProを作る。クリックは拾わない。</summary>
        public static TextMeshProUGUI CreateText(
            string objectName, Transform parent, TMP_FontAsset font, float fontSize, Color color, Vector2 size, Vector2 position)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
