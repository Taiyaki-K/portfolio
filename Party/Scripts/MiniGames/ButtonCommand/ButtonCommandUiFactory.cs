using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace Party.ButtonCommand
{
    /// <summary>
    /// 指示ボタンの画面を実行時に組み立てるための、小さな部品作り(空の枠・画像・文字)。
    /// どれもアンカーとピボットは中央で、親と同じLayerにし、クリックは拾わない。
    /// </summary>
    internal static class ButtonCommandUiFactory
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // 自動で縮める文字の、いちばん小さい大きさ。
        private const float MinAutoFontSize = 24f;

        private static readonly Vector2 CenterAnchor = new(0.5f, 0.5f);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>空のRectTransformを作る。</summary>
        public static RectTransform CreateRect(string objectName, Transform parent, Vector2 size, Vector2 position)
        {
            GameObject created = new(objectName, typeof(RectTransform));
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

        /// <summary>Imageを作る。<paramref name="sprite"/> が null なら、単色の四角になる。スプライトがあれば、縦横比を保つ。</summary>
        public static Image CreateImage(string objectName, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 position)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// 中央揃え・太字・折り返しなしのTextMeshProを作る。
        /// 枠に収まらない長さの文字は、自動で縮める(<paramref name="fontSize"/> がいちばん大きい大きさ)。
        /// </summary>
        /// <param name="font">null なら TextMesh Pro の既定のフォント。</param>
        public static TextMeshProUGUI CreateText(
            string objectName, Transform parent, TMP_FontAsset font, float fontSize, Color color, Vector2 size, Vector2 position)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.enableAutoSizing = true;
            text.fontSizeMin = MinAutoFontSize;
            text.fontSizeMax = fontSize;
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
