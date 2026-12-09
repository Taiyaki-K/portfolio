using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Controller Guide」で、操作説明UI(<see cref="ControllerGuide"/>)の見た目一式を
    /// ワンクリックで作る(画像・ラベル・参照の割り当てまで済んだ状態で、選択中のオブジェクトの子に置く)。
    /// 配置は横持ちのコントローラーに合わせて、左にスティック、右にボタン4つ(上・右・下・左)を並べる。
    /// ラベルは丸の外側(上ボタンは上、右ボタンは右、下ボタンは下、左ボタンは左、スティックは下)に置き、隣のラベルとぶつからないようにする。
    /// ラベルの幅は4文字ぶんで、それより長い文字は自動で小さく縮む。
    /// 作った後は、位置や大きさ、ラベルのフォント、光らせる入力(<c>_entries</c>)をInspectorで調整する。
    /// </summary>
    public static class ControllerGuideMenu
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>ラベルを丸のどちら側に置くか。</summary>
        private enum LabelSide
        {
            Above,
            Below,
            Left,
            Right,
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Controller Guide";
        private const int MenuPriority = 10;

        private const string SpriteFolder = "Assets/_Project/AppCore/Sprites/Guide/";
        private const string ButtonSpriteFile = "GuideButton.png";
        private const string StickSpriteFile = "GuideStick.png";
        private const string StickHorizontalSpriteFile = "GuideStickHorizontal.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";

        // 横幅の内訳(左から): スティック120 + すき間10 + 左ラベル116 + 4 + ボタン4つ190 + 4 + 右ラベル116 ≒ 560。
        private const float RootWidth = 560f;
        private const float RootHeight = 280f;
        private const float StickSize = 120f;
        private const float ButtonSize = 58f;
        // ボタン4つの中心から、上・右・下・左の各ボタンの中心までの距離。
        private const float ButtonSpacing = 66f;
        // 4文字(LabelFontSize)が収まる幅。長い文字は LabelMinFontSize まで自動で縮む。
        private const float LabelWidth = 116f;
        private const float LabelHeight = 36f;
        private const float LabelFontSize = 28f;
        private const float LabelMinFontSize = 18f;
        // 丸の縁からラベルまでのすき間。
        private const float LabelGap = 4f;
        private const string PlaceholderLabel = "ラベル";

        private static readonly Vector2 StickPosition = new(-220f, 0f);
        private static readonly Vector2 ButtonCenter = new(65f, 0f);
        private static readonly Vector2 ButtonUpPosition = ButtonCenter + new Vector2(0f, ButtonSpacing);
        private static readonly Vector2 ButtonRightPosition = ButtonCenter + new Vector2(ButtonSpacing, 0f);
        private static readonly Vector2 ButtonDownPosition = ButtonCenter + new Vector2(0f, -ButtonSpacing);
        private static readonly Vector2 ButtonLeftPosition = ButtonCenter + new Vector2(-ButtonSpacing, 0f);

        private static readonly Color LabelColor = new Color32(0x22, 0x20, 0x3A, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            GameObject root = BuildGuide(ResolveParent(menuCommand), false);
            if (root != null)
            {
                Selection.activeGameObject = root;
            }
        }

        /// <summary>
        /// メニューの実行時の親を決める。選択中のオブジェクトがあればそれ、無ければシーン内の最初のCanvas。
        /// </summary>
        internal static GameObject ResolveParent(MenuCommand menuCommand)
        {
            GameObject parent = menuCommand.context as GameObject;
            if (parent == null)
            {
                Canvas canvas = Object.FindFirstObjectByType<Canvas>();
                parent = canvas != null ? canvas.gameObject : null;
            }

            return parent;
        }

        /// <summary>
        /// 操作説明UI(<see cref="ControllerGuide"/>)の見た目一式を <paramref name="parent"/> の子として作って返す。
        /// <paramref name="horizontalStick"/> がtrueなら、スティックの画像を左右だけのもの(<c>GuideStickHorizontal</c>)にする。
        /// 画像が取り込まれていないなど、作れなかった場合はnullを返す。
        /// </summary>
        internal static GameObject BuildGuide(GameObject parent, bool horizontalStick)
        {
            Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + ButtonSpriteFile);
            Sprite stickSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + (horizontalStick ? StickHorizontalSpriteFile : StickSpriteFile));
            if (buttonSprite == null || stickSprite == null)
            {
                Debug.LogError($"[ControllerGuideMenu] {SpriteFolder} の画像が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return null;
            }

            TMP_FontAsset labelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);

            GameObject root = new("ControllerGuide", typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(root, parent);
            Undo.RegisterCreatedObjectUndo(root, "Create Controller Guide");

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(RootWidth, RootHeight);
            rootRect.anchoredPosition = Vector2.zero;

            ControllerGuide guide = root.AddComponent<ControllerGuide>();
            SerializedObject serializedGuide = new(guide);

            CreateGlyph(root.transform, serializedGuide, "_stick", "Stick", stickSprite, StickSize, StickPosition, LabelSide.Below, labelFont);
            CreateGlyph(root.transform, serializedGuide, "_buttonUp", "ButtonUp", buttonSprite, ButtonSize, ButtonUpPosition, LabelSide.Above, labelFont);
            CreateGlyph(root.transform, serializedGuide, "_buttonRight", "ButtonRight", buttonSprite, ButtonSize, ButtonRightPosition, LabelSide.Right, labelFont);
            CreateGlyph(root.transform, serializedGuide, "_buttonDown", "ButtonDown", buttonSprite, ButtonSize, ButtonDownPosition, LabelSide.Below, labelFont);
            CreateGlyph(root.transform, serializedGuide, "_buttonLeft", "ButtonLeft", buttonSprite, ButtonSize, ButtonLeftPosition, LabelSide.Left, labelFont);

            serializedGuide.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        /// <summary>
        /// 丸の画像とラベルを子として作り、<see cref="ControllerGuide"/> のフィールドへ割り当てる。
        /// ラベルは丸の <paramref name="labelSide"/> 側の外に置き、左右に置くときは丸に寄せて揃える(短い文字でも丸から離れない)。
        /// </summary>
        private static void CreateGlyph(
            Transform parent, SerializedObject serializedGuide, string fieldName, string objectName,
            Sprite sprite, float size, Vector2 position, LabelSide labelSide, TMP_FontAsset labelFont)
        {
            GameObject glyphObject = new(objectName, typeof(RectTransform), typeof(Image));
            glyphObject.transform.SetParent(parent, false);

            RectTransform glyphRect = glyphObject.GetComponent<RectTransform>();
            glyphRect.sizeDelta = new Vector2(size, size);
            glyphRect.anchoredPosition = position;

            Image image = glyphObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            GameObject labelObject = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(glyphObject.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.sizeDelta = new Vector2(LabelWidth, LabelHeight);
            PlaceLabel(labelRect, size, labelSide, out TextAlignmentOptions alignment);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            if (labelFont != null) label.font = labelFont;
            label.text = PlaceholderLabel;
            label.fontSize = LabelFontSize;
            label.enableAutoSizing = true;
            label.fontSizeMin = LabelMinFontSize;
            label.fontSizeMax = LabelFontSize;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = alignment;
            label.color = LabelColor;
            label.raycastTarget = false;

            serializedGuide.FindProperty($"{fieldName}._graphic").objectReferenceValue = image;
            serializedGuide.FindProperty($"{fieldName}._label").objectReferenceValue = label;
        }

        /// <summary>
        /// ラベルを、大きさ <paramref name="glyphSize"/> の丸の外側に置く。左右に置くときは、丸の側の端を基準(pivot)にして、
        /// 丸に寄せた揃え方を返す。
        /// </summary>
        private static void PlaceLabel(RectTransform labelRect, float glyphSize, LabelSide side, out TextAlignmentOptions alignment)
        {
            float horizontalOffset = glyphSize * 0.5f + LabelGap;
            float verticalOffset = glyphSize * 0.5f + LabelGap + LabelHeight * 0.5f;

            switch (side)
            {
                case LabelSide.Above:
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(0f, verticalOffset);
                    alignment = TextAlignmentOptions.Center;
                    break;
                case LabelSide.Below:
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(0f, -verticalOffset);
                    alignment = TextAlignmentOptions.Center;
                    break;
                case LabelSide.Left:
                    labelRect.pivot = new Vector2(1f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(-horizontalOffset, 0f);
                    alignment = TextAlignmentOptions.Right;
                    break;
                case LabelSide.Right:
                    labelRect.pivot = new Vector2(0f, 0.5f);
                    labelRect.anchoredPosition = new Vector2(horizontalOffset, 0f);
                    alignment = TextAlignmentOptions.Left;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(side), side, null);
            }
        }
    }
}
