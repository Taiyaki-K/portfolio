using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

using static Party.AppCore.UiMenuBuilderUtility;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Credit Button」で、タイトル画面のクレジット(外部アセットの表記など)の見た目一式を
    /// ワンクリックで作り、<see cref="TitlePanel"/> へ割り当てる。
    /// 作るのは次の3つ。
    /// <list type="bullet">
    /// <item><description>CreditButton: 画面の右下に出る「CREDIT」ボタン(マウスでクリックして開く。上ボタンでも開けることを、上だけ光らせたボタンのアイコンで示す)。</description></item>
    /// <item><description>CreditView: 開いたときに画面いっぱいに出る表示(暗くする幕と、見出し・スクロールする本文を載せたパネル)。最初は非アクティブで、<see cref="TitlePanel"/> が開閉する。<see cref="CreditPanel"/> が付く。</description></item>
    /// <item><description>CreditData(ScriptableObject): 表示する内容(タイトルと本文の2つ)。プロジェクト内に無ければ、外部アセットの表記の例が入ったものを作る。表記の変更は、このアセットを直すだけでよい。</description></item>
    /// </list>
    /// シーン内の <see cref="TitlePanel"/> を探して使う(右クリックしたオブジェクトがその子ならそれを優先)。
    /// 画面の右下や全体に合わせて置くため、<see cref="TitlePanel"/> が画面いっぱいに広がっていない場合は、広がるように直す
    /// (中央基準で配置した既存の子の位置は変わらない)。
    /// 何度実行しても、すでにあるものは作り直さない。すでにあるボタンはそのまま使い、
    /// 本文が固定のTextだった古い形のCreditViewは、見た目はそのままで、スクロールと <see cref="CreditData"/> からの表示に作り変える。
    /// </summary>
    public static class CreditButtonMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Credit Button";
        private const int MenuPriority = 15;

        private const string MenuSpriteFolder = "Assets/_Project/AppCore/Sprites/Menu/";
        private const string PlateSpriteFile = "HoldPlate.png";
        private const string DotSpritePath = "Assets/_Project/AppCore/Sprites/Guide/GuideButton.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";
        private const string PanelSpriteBuiltinPath = "UI/Skin/Background.psd";
        private const string CreditDataPath = "Assets/_Project/CommonAssets/SO/CreditData.asset";

        private const string ViewObjectName = "CreditView";
        private const string PanelObjectName = "Panel";
        private const string HeaderObjectName = "Header";
        private const string BodyObjectName = "Body";
        private const string HintObjectName = "Hint";

        private const string ButtonLabelText = "CREDIT";
        private const string HeaderText = "外部アセット表記";
        private const string BodyPlaceholderText = "CreditData の内容がここに表示されます";
        private const string HintText = "スティックで スクロール / どれかボタンで とじる";
        private const string LegacyHintText = "どれかボタンで とじる";

        // 画面は 1920x1080 の基準解像度で作る(CanvasScalerの基準解像度に合わせている)。
        private static readonly Vector2 BottomRight = new(1f, 0f);
        private static readonly Vector2 ButtonMargin = new(-50f, 50f);
        private static readonly Vector2 ButtonSize = new(390f, 150f);
        private static readonly Vector2 ButtonIconPosition = new(-105f, 6f);
        private static readonly Vector2 ButtonLabelPosition = new(50f, 6f);
        private static readonly Vector2 ButtonLabelSize = new(210f, 80f);
        private const float ButtonLabelFontSize = 54f;
        private const float DotSize = 40f;
        private const float DotOffset = 22f;
        private const float InactiveDotAlpha = 0.3f;

        private const float ButtonSelectScale = 1.08f;
        private const float ButtonSelectTilt = -2f;

        private static readonly Vector2 PanelSize = new(1300f, 840f);
        private static readonly Vector2 PanelShadowOffset = new(14f, -14f);
        private const float PanelBorder = 14f;
        private const float DividerWidth = 1100f;
        private const float DividerHeight = 8f;
        private const float DividerY = 265f;
        private static readonly Vector2 HeaderPosition = new(0f, 335f);
        private static readonly Vector2 HeaderSize = new(1100f, 100f);
        private const float HeaderFontSize = 72f;
        private const float BodyFontSize = 44f;
        private static readonly Vector2 HintPosition = new(0f, -375f);
        private static readonly Vector2 HintSize = new(900f, 56f);
        private const float HintFontSize = 32f;

        // 本文のスクロール領域(パネルの中央からの位置と大きさ)。右端はスクロールバーの分を空けて、本文の表示範囲(Viewport)にする。
        private static readonly Vector2 ScrollPosition = new(0f, -45f);
        private static readonly Vector2 ScrollSize = new(1100f, 560f);
        private const float ScrollbarWidth = 24f;
        private const float ScrollbarGap = 16f;
        private const float BodyLeftMargin = 20f;
        private const float WheelSensitivity = 8f;
        private const float TrackAlpha = 0.15f;

        // 組み込みの角丸スプライト(9スライス)の角の大きさを、枠(外側)は大きく、中身(内側)は小さくして、外側の丸みに沿った太さの縁にする。
        private const float FrameCornerMultiplier = 0.45f;
        private const float FillCornerMultiplier = 2f;
        private const float DimAlpha = 0.8f;
        private const float ShadowAlpha = 0.35f;

        private static readonly Color CreamColor = new Color32(0xFF, 0xF4, 0xD6, 0xFF);
        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            TitlePanel titlePanel = ResolveTitlePanel(menuCommand);
            if (titlePanel == null)
            {
                Debug.LogError("[CreditButtonMenu] シーン内に TitlePanel が見つかりません。Lobbyシーンを開いてから実行してください。");
                return;
            }

            SerializedObject serializedPanel = new(titlePanel);
            SerializedProperty buttonProperty = serializedPanel.FindProperty("_creditButton");
            SerializedProperty panelProperty = serializedPanel.FindProperty("_creditPanel");

            Sprite panelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(PanelSpriteBuiltinPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);

            StretchToParent((RectTransform)titlePanel.transform);

            if (buttonProperty.objectReferenceValue == null)
            {
                RectTransform button = BuildButton(titlePanel.transform, font);
                if (button == null) return;

                buttonProperty.objectReferenceValue = button;
            }

            // CreditView がすでにあれば(古い形を含めて)それを使い、無ければ作る。
            Transform existingView = titlePanel.transform.Find(ViewObjectName);
            GameObject view = existingView != null ? existingView.gameObject : BuildView(titlePanel.transform, panelSprite, font);

            CreditPanel creditPanel = view.GetComponent<CreditPanel>();
            if (creditPanel == null)
            {
                creditPanel = SetUpCreditPanel(view, panelSprite);
                if (creditPanel == null) return;
            }

            AssignDataIfMissing(creditPanel);
            panelProperty.objectReferenceValue = creditPanel;
            serializedPanel.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(titlePanel.gameObject.scene);

            Debug.Log("[CreditButtonMenu] TitlePanel の Credit Button と Credit Panel を割り当てました。表示する内容は、CreditData のアセットで直せます。", titlePanel);
            Selection.activeGameObject = ((RectTransform)buttonProperty.objectReferenceValue).gameObject;
        }

        /// <summary>
        /// 右クリックしたオブジェクトが <see cref="TitlePanel"/> かその子ならそれ、そうでなければシーン内の <see cref="TitlePanel"/>(非アクティブも含む)を返す。無ければnull。
        /// </summary>
        private static TitlePanel ResolveTitlePanel(MenuCommand menuCommand)
        {
            GameObject context = menuCommand.context as GameObject;
            TitlePanel titlePanel = context != null ? context.GetComponentInParent<TitlePanel>(true) : null;

            if (titlePanel == null)
            {
                titlePanel = Object.FindFirstObjectByType<TitlePanel>(FindObjectsInactive.Include);
            }

            return titlePanel;
        }

        /// <summary>
        /// 親いっぱいに広げる(すでに広がっていれば何もしない)。中央を基準にした子の位置は、親の中心が変わらないので動かない。
        /// </summary>
        private static void StretchToParent(RectTransform rect)
        {
            if (rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one && rect.offsetMin == Vector2.zero && rect.offsetMax == Vector2.zero) return;

            Undo.RecordObject(rect, "Stretch Title Panel");
            StretchFull(rect);

            Debug.Log("[CreditButtonMenu] 画面の右下に合わせて置くため、TitlePanel を画面いっぱいに広げました。", rect);
        }

        /// <summary>
        /// 画面右下の「CREDIT」ボタンを作る。土台の画像がマウスの乗った/外れたを受けて(<see cref="UiFeedback"/>)、乗ると少し大きく傾く。
        /// クリックの判定は <see cref="TitlePanel"/> が矩形で行うので、ボタンの部品(Button)は付けない。
        /// 画像が取り込まれていないなど、作れなかった場合はnullを返す。
        /// </summary>
        private static RectTransform BuildButton(Transform parent, TMP_FontAsset font)
        {
            Sprite plateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + PlateSpriteFile);
            Sprite dotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DotSpritePath);
            if (plateSprite == null || dotSprite == null)
            {
                Debug.LogError("[CreditButtonMenu] Sprites/Menu と Sprites/Guide の画像が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return null;
            }

            GameObject root = new("CreditButton", typeof(RectTransform), typeof(Image));
            GameObjectUtility.SetParentAndAlign(root, parent.gameObject);
            Undo.RegisterCreatedObjectUndo(root, "Create Credit Button");

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = BottomRight;
            rootRect.anchorMax = BottomRight;
            rootRect.pivot = BottomRight;
            rootRect.sizeDelta = ButtonSize;
            rootRect.anchoredPosition = ButtonMargin;

            Image plate = root.GetComponent<Image>();
            plate.sprite = plateSprite;
            plate.color = CreamColor;
            plate.preserveAspect = true;
            plate.raycastTarget = true;

            CreateButtonIcon(root.transform, dotSprite);
            CreateText(root.transform, "Label", ButtonLabelText, ButtonLabelFontSize, ButtonLabelPosition, ButtonLabelSize, font, InkColor);

            ConfigureButtonFeedback(root);
            return rootRect;
        }

        /// <summary>ボタン4つのひし形のアイコンを作る。上のボタンだけを光らせ(不透明な白)、他は薄くする。</summary>
        private static void CreateButtonIcon(Transform parent, Sprite dotSprite)
        {
            GameObject icon = new("ButtonIcon", typeof(RectTransform));
            icon.transform.SetParent(parent, false);
            icon.GetComponent<RectTransform>().anchoredPosition = ButtonIconPosition;

            CreateIconDot(icon.transform, "Up", dotSprite, new Vector2(0f, DotOffset), 1f);
            CreateIconDot(icon.transform, "Right", dotSprite, new Vector2(DotOffset, 0f), InactiveDotAlpha);
            CreateIconDot(icon.transform, "Down", dotSprite, new Vector2(0f, -DotOffset), InactiveDotAlpha);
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

        /// <summary>ボタンの演出。表示されたときにポンと出て、マウスが乗ると少し大きく傾き、外れると元へ戻る。</summary>
        private static void ConfigureButtonFeedback(GameObject root)
        {
            UiFeedback feedback = root.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            AddEffect(serializedFeedback, AppearList, new PopInEffect());

            SerializedProperty selectScale = AddEffect(serializedFeedback, SelectList, new ScaleToEffect());
            selectScale.FindPropertyRelative("_scaleMultiplier").floatValue = ButtonSelectScale;
            SerializedProperty selectRotate = AddEffect(serializedFeedback, SelectList, new RotateToEffect());
            selectRotate.FindPropertyRelative("_angle").floatValue = ButtonSelectTilt;

            SerializedProperty deselectScale = AddEffect(serializedFeedback, DeselectList, new ScaleToEffect());
            deselectScale.FindPropertyRelative("_scaleMultiplier").floatValue = 1f;
            SerializedProperty deselectRotate = AddEffect(serializedFeedback, DeselectList, new RotateToEffect());
            deselectRotate.FindPropertyRelative("_angle").floatValue = 0f;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// クレジットの表示の見た目(スクロール前の形)を作る。画面いっぱいの暗い幕(後ろのクリックを遮る)と、その中央のパネル
        /// (見出し・区切り線・本文・閉じ方の案内)。パネルは開いたときにポンと出る。
        /// 本文のスクロールと内容の割り当ては、あとで <see cref="SetUpCreditPanel"/> が足す(古い形のCreditViewにも同じ処理をかけるため)。
        /// 作り終えたら非アクティブにして返す(開閉は <see cref="TitlePanel"/> が行う)。
        /// </summary>
        private static GameObject BuildView(Transform parent, Sprite panelSprite, TMP_FontAsset font)
        {
            GameObject view = new(ViewObjectName, typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(view, parent.gameObject);
            Undo.RegisterCreatedObjectUndo(view, "Create Credit View");
            StretchFull(view.GetComponent<RectTransform>());

            Image dim = CreateStretchedImage(view.transform, "Dim", null, new Color(InkColor.r, InkColor.g, InkColor.b, DimAlpha), Vector2.zero, Vector2.zero);
            dim.raycastTarget = true;

            GameObject panel = new(PanelObjectName, typeof(RectTransform));
            panel.transform.SetParent(view.transform, false);
            panel.GetComponent<RectTransform>().sizeDelta = PanelSize;

            Color shadowColor = new(InkColor.r, InkColor.g, InkColor.b, ShadowAlpha);
            CreateStretchedImage(panel.transform, "Shadow", panelSprite, shadowColor, PanelShadowOffset, PanelShadowOffset).pixelsPerUnitMultiplier = FrameCornerMultiplier;
            CreateStretchedImage(panel.transform, "Frame", panelSprite, InkColor, Vector2.zero, Vector2.zero).pixelsPerUnitMultiplier = FrameCornerMultiplier;
            CreateStretchedImage(panel.transform, "Fill", panelSprite, CreamColor, new Vector2(PanelBorder, PanelBorder), new Vector2(-PanelBorder, -PanelBorder))
                .pixelsPerUnitMultiplier = FillCornerMultiplier;

            CreateText(panel.transform, HeaderObjectName, HeaderText, HeaderFontSize, HeaderPosition, HeaderSize, font, InkColor);
            CreateDivider(panel.transform);
            CreateText(panel.transform, BodyObjectName, BodyPlaceholderText, BodyFontSize, ScrollPosition, ScrollSize, font, InkColor);
            TextMeshProUGUI hint = CreateText(panel.transform, HintObjectName, HintText, HintFontSize, HintPosition, HintSize, font, InkColor);

            ConfigurePanelFeedback(panel);
            ConfigureHintFeedback(hint.gameObject);

            view.SetActive(false);
            return view;
        }

        private static void CreateDivider(Transform parent)
        {
            GameObject divider = new("Divider", typeof(RectTransform), typeof(Image));
            divider.transform.SetParent(parent, false);

            RectTransform rect = divider.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(DividerWidth, DividerHeight);
            rect.anchoredPosition = new Vector2(0f, DividerY);

            Image image = divider.GetComponent<Image>();
            image.color = InkColor;
            image.raycastTarget = false;
        }

        /// <summary>
        /// 親いっぱいに広げた画像を作る。<paramref name="offsetMin"/> / <paramref name="offsetMax"/> は、広げた範囲からの内側へのずれ
        /// (offsetMin は左下、offsetMax は右上。内側へ縮めるなら offsetMax は負)。sprite がnullなら塗りつぶしの四角になる。
        /// </summary>
        private static Image CreateStretchedImage(Transform parent, string objectName, Sprite sprite, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject imageObject = new(objectName, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            RectTransform rect = imageObject.GetComponent<RectTransform>();
            StretchFull(rect);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        /// <summary>親いっぱいに広げる(アンカーを四隅に、ずれを0にする)。</summary>
        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>パネルの演出。開いたときにポンと出る。</summary>
        private static void ConfigurePanelFeedback(GameObject panel)
        {
            UiFeedback feedback = panel.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            AddEffect(serializedFeedback, AppearList, new PopInEffect());

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>案内(「スティックで スクロール / どれかボタンで とじる」)の演出。点滅して、操作を目立たせる。</summary>
        private static void ConfigureHintFeedback(GameObject hint)
        {
            UiFeedback feedback = hint.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            AddEffect(serializedFeedback, IdleList, new BlinkEffect());

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// CreditView に、本文のスクロールと内容(<see cref="CreditData"/>)の表示を足して、<see cref="CreditPanel"/> を付ける。
        /// 本文(Body)のTextを、スクロール領域の中身として入れ直し、見出し(Header)・本文・スクロール領域・パネルの参照を <see cref="CreditPanel"/> に割り当てる。
        /// 案内の文言が古い初期値のままなら、スクロールの操作を含む新しい文言へ直す。
        /// 見出しと本文のTextが見つからないなど、想定した構成でなければ、何もせずnullを返す。
        /// </summary>
        private static CreditPanel SetUpCreditPanel(GameObject view, Sprite panelSprite)
        {
            Transform panel = view.transform.Find(PanelObjectName);
            Transform header = panel != null ? panel.Find(HeaderObjectName) : null;
            Transform body = panel != null ? panel.Find(BodyObjectName) : null;
            TextMeshProUGUI headerText = header != null ? header.GetComponent<TextMeshProUGUI>() : null;
            TextMeshProUGUI bodyText = body != null ? body.GetComponent<TextMeshProUGUI>() : null;
            if (headerText == null || bodyText == null)
            {
                Debug.LogError($"[CreditButtonMenu] {ViewObjectName}/{PanelObjectName} の下に、{HeaderObjectName} と {BodyObjectName} のTextMeshProが見つかりません。" +
                               "想定した構成ではないため、スクロールへの作り変えは行いませんでした。", view);
                return null;
            }

            Undo.RegisterFullObjectHierarchyUndo(view, "Set Up Credit Panel");

            ScrollRect scrollRect = BuildScrollArea(panel, bodyText, panelSprite);

            CreditPanel creditPanel = Undo.AddComponent<CreditPanel>(view);
            SerializedObject serializedCredit = new(creditPanel);
            serializedCredit.FindProperty("_titleText").objectReferenceValue = headerText;
            serializedCredit.FindProperty("_bodyText").objectReferenceValue = bodyText;
            serializedCredit.FindProperty("_scrollRect").objectReferenceValue = scrollRect;
            serializedCredit.FindProperty("_panelRect").objectReferenceValue = (RectTransform)panel;
            serializedCredit.ApplyModifiedPropertiesWithoutUndo();

            Transform hint = panel.Find(HintObjectName);
            TextMeshProUGUI hintText = hint != null ? hint.GetComponent<TextMeshProUGUI>() : null;
            if (hintText != null && hintText.text == LegacyHintText)
            {
                hintText.text = HintText;
            }

            return creditPanel;
        }

        /// <summary>
        /// 本文のスクロール領域を作る。本文のText(<paramref name="body"/>)は、領域の中の表示範囲(Viewport、はみ出しは切る)の下へ
        /// 入れ直し、文字量に合わせて縦に伸びるようにする(伸びた分を、マウスのホイール・ドラッグ・スクロールバーでスクロールできる)。
        /// 内容が収まっていてスクロール不要のときは、スクロールバーは自動で隠れる。
        /// 領域は、もとの本文のTextと同じ場所(同じ並び順)に置く。
        /// </summary>
        private static ScrollRect BuildScrollArea(Transform panel, TextMeshProUGUI body, Sprite panelSprite)
        {
            GameObject scrollObject = new("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(panel, false);
            scrollObject.transform.SetSiblingIndex(body.transform.GetSiblingIndex());

            RectTransform scrollTransform = scrollObject.GetComponent<RectTransform>();
            scrollTransform.sizeDelta = ScrollSize;
            scrollTransform.anchoredPosition = ScrollPosition;

            // 透明な画像で、領域の上にマウスがあることを検出させる(ホイールやドラッグを受け取るため)。
            Image raycastArea = scrollObject.GetComponent<Image>();
            raycastArea.color = Color.clear;
            raycastArea.raycastTarget = true;

            GameObject viewport = new("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            StretchFull(viewportRect);
            viewportRect.offsetMax = new Vector2(-(ScrollbarWidth + ScrollbarGap), 0f);

            RectTransform content = body.rectTransform;
            content.SetParent(viewportRect, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            body.alignment = TextAlignmentOptions.TopLeft;
            body.fontStyle = FontStyles.Normal;
            body.margin = new Vector4(BodyLeftMargin, 0f, 0f, 0f);
            body.raycastTarget = false;

            ContentSizeFitter fitter = body.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = body.gameObject.AddComponent<ContentSizeFitter>();
            }

            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Scrollbar scrollbar = BuildScrollbar(scrollObject.transform, panelSprite);

            ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportRect;
            scrollRect.content = content;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = WheelSensitivity;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scrollRect;
        }

        /// <summary>
        /// 領域の右端に、縦のスクロールバー(細い溝と、つまみ)を作る。つまみの長さと位置は、<see cref="ScrollRect"/> が内容の量に合わせて動かす。
        /// </summary>
        private static Scrollbar BuildScrollbar(Transform parent, Sprite panelSprite)
        {
            GameObject scrollbarObject = new("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            scrollbarObject.transform.SetParent(parent, false);

            RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
            scrollbarRect.anchorMin = BottomRight;
            scrollbarRect.anchorMax = Vector2.one;
            scrollbarRect.pivot = new Vector2(1f, 0.5f);
            scrollbarRect.sizeDelta = new Vector2(ScrollbarWidth, 0f);
            scrollbarRect.anchoredPosition = Vector2.zero;

            Image track = scrollbarObject.GetComponent<Image>();
            ApplyScrollbarSprite(track, panelSprite);
            track.color = new Color(InkColor.r, InkColor.g, InkColor.b, TrackAlpha);

            GameObject slidingArea = new("SlidingArea", typeof(RectTransform));
            slidingArea.transform.SetParent(scrollbarObject.transform, false);
            StretchFull(slidingArea.GetComponent<RectTransform>());

            GameObject handleObject = new("Handle", typeof(RectTransform), typeof(Image));
            handleObject.transform.SetParent(slidingArea.transform, false);
            StretchFull(handleObject.GetComponent<RectTransform>());

            Image handle = handleObject.GetComponent<Image>();
            ApplyScrollbarSprite(handle, panelSprite);
            handle.color = InkColor;

            Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.handleRect = handleObject.GetComponent<RectTransform>();
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            // コントローラーのスティックでのスクロールは CreditPanel が行うので、UIの選択(ナビゲーション)の対象にはしない
            // (クリックで選択されたあとに、スティックで二重にスクロールされるのを避ける)。
            Navigation navigation = new() { mode = Navigation.Mode.None };
            scrollbar.navigation = navigation;
            return scrollbar;
        }

        /// <summary>スクロールバーの溝・つまみ用に、角丸のスプライトを細い幅でもつぶれない大きさ(<see cref="FillCornerMultiplier"/>)で貼る。スプライトが無ければ四角のまま。</summary>
        private static void ApplyScrollbarSprite(Image image, Sprite panelSprite)
        {
            if (panelSprite == null) return;

            image.sprite = panelSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = FillCornerMultiplier;
        }

        /// <summary>
        /// <see cref="CreditPanel"/> に表示する内容(<see cref="CreditData"/>)が未設定なら、プロジェクト内のものを割り当てる。
        /// プロジェクト内に無ければ、外部アセットの表記の例が入ったアセットを作ってから割り当てる。設定済みなら何もしない。
        /// </summary>
        private static void AssignDataIfMissing(CreditPanel creditPanel)
        {
            SerializedObject serializedCredit = new(creditPanel);
            SerializedProperty dataProperty = serializedCredit.FindProperty("_data");
            if (dataProperty.objectReferenceValue != null) return;

            dataProperty.objectReferenceValue = FindOrCreateCreditData();
            serializedCredit.ApplyModifiedProperties();
        }

        private static CreditData FindOrCreateCreditData()
        {
            string[] guids = AssetDatabase.FindAssets("t:CreditData");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<CreditData>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            CreditData data = ScriptableObject.CreateInstance<CreditData>();
            AssetDatabase.CreateAsset(data, CreditDataPath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[CreditButtonMenu] クレジットの内容のアセットを作りました: {CreditDataPath}", data);
            return data;
        }
    }
}
