using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

using static Party.AppCore.UiMenuBuilderUtility;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Back Hold Gauge」で、「下ボタン長押しで戻る」の案内ゲージの見た目一式を、
    /// 画面の左上に置く形でワンクリックで作る。
    /// 下ボタンを光らせたボタンのアイコンを中に載せた輪と、その右のラベル(「ながおし / もどる」)でできていて、
    /// 長押しすると輪が時計回りに赤く満たされていく。選択中のオブジェクトの子(未選択ならシーン内の最初のCanvas)に作り、
    /// その親に <see cref="ControllerConnectPanel"/> があれば、<c>_backHoldGauge</c> と <c>_backHoldFeedback</c> まで自動で割り当てる。
    /// 左上に置くため、親は画面いっぱいに広がっていること(画面全体のパネル)が前提。
    /// </summary>
    public static class BackHoldGaugeMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Back Hold Gauge";
        private const int MenuPriority = 12;

        private const string MenuSpriteFolder = "Assets/_Project/AppCore/Sprites/Menu/";
        private const string TrackSpriteFile = "HoldRingTrack.png";
        private const string FillSpriteFile = "HoldRingFill.png";
        private const string PlateSpriteFile = "HoldPlate.png";
        private const string DotSpritePath = "Assets/_Project/AppCore/Sprites/Guide/GuideButton.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";

        private const string HintText = "ながおし";
        private const string LabelText = "もどる";

        private static readonly Vector2 TopLeft = new(0f, 1f);
        private static readonly Vector2 ScreenMargin = new(50f, -50f);
        private const float RootWidth = 390f;
        private const float RootHeight = 190f;
        private const float RingSize = 190f;
        private const float PlateWidth = 285f;
        private const float PlateHeight = 107f;
        private const float PlateLeft = 105f;
        private const float DotSize = 48f;
        private const float DotOffset = 26f;
        private const float InactiveDotAlpha = 0.3f;
        private const float HintFontSize = 26f;
        private const float LabelFontSize = 52f;
        private const float TextCenterX = 300f;
        private const float HintY = -68f;
        private const float LabelY = -112f;
        private const float TextWidth = 170f;
        private const float TextHeight = 60f;

        private const float SelectScale = 1.12f;
        private const float SelectTilt = -2f;

        private static readonly Color CreamColor = new Color32(0xFF, 0xF4, 0xD6, 0xFF);
        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        private static readonly Color AccentColor = new Color32(0xE8, 0x45, 0x3C, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            Sprite trackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + TrackSpriteFile);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + FillSpriteFile);
            Sprite plateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + PlateSpriteFile);
            Sprite dotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DotSpritePath);
            if (trackSprite == null || fillSprite == null || plateSprite == null || dotSprite == null)
            {
                Debug.LogError("[BackHoldGaugeMenu] Sprites/Menu と Sprites/Guide の画像が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);

            GameObject parent = ControllerGuideMenu.ResolveParent(menuCommand);
            GameObject root = new("BackHoldGauge", typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(root, parent);
            Undo.RegisterCreatedObjectUndo(root, "Create Back Hold Gauge");

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = TopLeft;
            rootRect.anchorMax = TopLeft;
            rootRect.pivot = TopLeft;
            rootRect.sizeDelta = new Vector2(RootWidth, RootHeight);
            rootRect.anchoredPosition = ScreenMargin;

            CreateImage(root.transform, "Plate", plateSprite, CreamColor, new Vector2(PlateLeft, -(RingSize - PlateHeight) / 2f), new Vector2(PlateWidth, PlateHeight));
            CreateImage(root.transform, "RingTrack", trackSprite, CreamColor, Vector2.zero, new Vector2(RingSize, RingSize));
            Image fill = CreateImage(root.transform, "RingFill", fillSprite, AccentColor, Vector2.zero, new Vector2(RingSize, RingSize));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;

            CreateButtonIcon(root.transform, dotSprite);
            CreateText(root.transform, "Hint", HintText, HintFontSize, new Vector2(TextCenterX, HintY), new Vector2(TextWidth, TextHeight), font, InkColor)
                .rectTransform.SetTopLeftAnchor();
            CreateText(root.transform, "Label", LabelText, LabelFontSize, new Vector2(TextCenterX, LabelY), new Vector2(TextWidth, TextHeight), font, InkColor)
                .rectTransform.SetTopLeftAnchor();

            UiFeedback feedback = ConfigureFeedback(root);
            WirePanel(root, fill, feedback);

            Selection.activeGameObject = root;
        }

        /// <summary>
        /// 左上を基準にした位置・大きさで、画像を作る(輪や土台のように、左上を原点に並べる部品用)。
        /// </summary>
        private static Image CreateImage(Transform parent, string objectName, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new(objectName, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = TopLeft;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            Image image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>輪の中心に、ボタン4つのひし形のアイコンを作る。下のボタンだけを光らせ(不透明な白)、他は薄くする。</summary>
        private static void CreateButtonIcon(Transform parent, Sprite dotSprite)
        {
            GameObject icon = new("ButtonIcon", typeof(RectTransform));
            icon.transform.SetParent(parent, false);

            RectTransform iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = TopLeft;
            iconRect.anchorMax = TopLeft;
            iconRect.anchoredPosition = new Vector2(RingSize / 2f, -RingSize / 2f);
            iconRect.sizeDelta = Vector2.zero;

            CreateIconDot(icon.transform, "Up", dotSprite, new Vector2(0f, DotOffset), InactiveDotAlpha);
            CreateIconDot(icon.transform, "Right", dotSprite, new Vector2(DotOffset, 0f), InactiveDotAlpha);
            CreateIconDot(icon.transform, "Down", dotSprite, new Vector2(0f, -DotOffset), 1f);
            CreateIconDot(icon.transform, "Left", dotSprite, new Vector2(-DotOffset, 0f), InactiveDotAlpha);
        }

        private static void CreateIconDot(Transform parent, string objectName, Sprite dotSprite, Vector2 position, float alpha)
        {
            GameObject dotObject = new(objectName, typeof(RectTransform), typeof(Image));
            dotObject.transform.SetParent(parent, false);

            RectTransform rect = dotObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(DotSize, DotSize);
            rect.anchoredPosition = position;

            Image image = dotObject.GetComponent<Image>();
            image.sprite = dotSprite;
            image.color = new Color(1f, 1f, 1f, alpha);
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        /// <summary>ゲージ全体の演出。表示されたときにポンと出て、長押し中は少し大きく傾き、離すと元へ戻る。</summary>
        private static UiFeedback ConfigureFeedback(GameObject root)
        {
            UiFeedback feedback = root.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            AddEffect(serializedFeedback, AppearList, new PopInEffect());

            SerializedProperty selectScale = AddEffect(serializedFeedback, SelectList, new ScaleToEffect());
            selectScale.FindPropertyRelative("_scaleMultiplier").floatValue = SelectScale;
            SerializedProperty selectRotate = AddEffect(serializedFeedback, SelectList, new RotateToEffect());
            selectRotate.FindPropertyRelative("_angle").floatValue = SelectTilt;

            SerializedProperty deselectScale = AddEffect(serializedFeedback, DeselectList, new ScaleToEffect());
            deselectScale.FindPropertyRelative("_scaleMultiplier").floatValue = 1f;
            SerializedProperty deselectRotate = AddEffect(serializedFeedback, DeselectList, new RotateToEffect());
            deselectRotate.FindPropertyRelative("_angle").floatValue = 0f;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
            return feedback;
        }

        /// <summary>親に <see cref="ControllerConnectPanel"/> があれば、ゲージの塗りと演出の参照を割り当てる。</summary>
        private static void WirePanel(GameObject root, Image fill, UiFeedback feedback)
        {
            ControllerConnectPanel panel = root.GetComponentInParent<ControllerConnectPanel>();
            if (panel == null)
            {
                Debug.Log("[BackHoldGaugeMenu] 親に ControllerConnectPanel が無いので、参照の割り当ては行いませんでした。" +
                          "ControllerConnectPanel の Back Hold Gauge に RingFill を、Back Hold Feedback に BackHoldGauge を、手動で割り当ててください。");
                return;
            }

            SerializedObject serializedPanel = new(panel);
            serializedPanel.FindProperty("_backHoldGauge").objectReferenceValue = fill;
            serializedPanel.FindProperty("_backHoldFeedback").objectReferenceValue = feedback;
            serializedPanel.ApplyModifiedProperties();

            Debug.Log("[BackHoldGaugeMenu] ControllerConnectPanel の Back Hold Gauge と Back Hold Feedback を割り当てました。", panel);
        }

        /// <summary>
        /// テキストを、左上を基準にした配置にする(位置を、ゲージ全体の左上からの座標で指定できるようにするため)。
        /// </summary>
        private static void SetTopLeftAnchor(this RectTransform rect)
        {
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
        }
    }
}
