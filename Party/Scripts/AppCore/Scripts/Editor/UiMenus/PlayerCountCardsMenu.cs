using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

using static Party.AppCore.UiMenuBuilderUtility;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Player Count Cards」で、人数選択画面の見た目一式
    /// (見出し・人数ごとのカード・カーソル・操作説明)をワンクリックで作る。
    /// 選択中のオブジェクトの子(未選択ならシーン内の最初のCanvas)に作り、その親に <see cref="PlayerCountSelectPanel"/> があれば、
    /// 選択肢(ボタンと人数の組)とカーソルの参照まで自動で割り当てる。
    /// 各カードの見た目・演出(選択で明るくなって大きくなり傾く、数字が赤くなる、決定でぷるっと跳ねる、登場でポンと出る)は
    /// <see cref="UiFeedback"/> の設定として作られるので、作った後は Inspector で調整できる。
    /// 既存の「2人 / 3人 / 4人」ボタンは、割り当てが置き換わった後は不要になるので、手動で削除する。
    /// </summary>
    public static class PlayerCountCardsMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Player Count Cards";
        private const int MenuPriority = 11;

        private const string MenuSpriteFolder = "Assets/_Project/AppCore/Sprites/Menu/";
        private const string CardSpriteFile = "MenuCard.png";
        private const string ArrowSpriteFile = "MenuArrow.png";
        private const string DotSpritePath = "Assets/_Project/AppCore/Sprites/Guide/GuideButton.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";

        private const string HeaderText = "何人であそぶ?";
        private const string UnitText = "人";
        private const string GuideStickLabel = "えらぶ";
        private const string GuideConfirmLabel = "きめる";
        private const string GuideBackLabel = "もどる";

        private const float ContainerWidth = 1600f;
        private const float ContainerHeight = 1080f;
        private const float HeaderY = 400f;
        private const float HeaderFontSize = 110f;
        private const float HeaderWidth = 1200f;
        private const float HeaderHeight = 150f;
        private const float RowWidth = 1300f;
        private const float RowHeight = 430f;
        private const float RowSpacing = 70f;
        private const float CardWidth = 330f;
        private const float CardHeight = 412f;
        private const float NumberFontSize = 210f;
        private const float NumberY = 40f;
        private const float NumberWidth = 300f;
        private const float NumberHeight = 240f;
        private const float UnitFontSize = 60f;
        private const float UnitY = -92f;
        private const float UnitWidth = 200f;
        private const float UnitHeight = 80f;
        private const float DotsY = -150f;
        private const float DotSize = 72f;
        private const float DotSpacing = 56f;
        private const float CursorWidth = 120f;
        private const float CursorHeight = 105f;
        private const float CursorOffsetY = 280f;
        private const float GuideY = -390f;

        private const float CardTiltDegrees = 3f;
        private const float SelectScale = 1.1f;
        private const float PunchStrength = 0.1f;
        private const float AppearStagger = 0.08f;
        private const float HeaderWobbleAngle = 1.5f;
        private const float CursorBobDistance = 14f;
        private const float CursorBobHalfPeriod = 0.45f;

        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        private static readonly Color CardDimColor = new Color32(0xEA, 0xDF, 0xC2, 0xFF);
        private static readonly Color AccentColor = new Color32(0xE8, 0x45, 0x3C, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + CardSpriteFile);
            Sprite arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSpriteFolder + ArrowSpriteFile);
            Sprite dotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DotSpritePath);
            if (cardSprite == null || arrowSprite == null || dotSprite == null)
            {
                Debug.LogError("[PlayerCountCardsMenu] Sprites/Menu と Sprites/Guide の画像が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);
            PlayerColorPalette palette = FindPalette();
            if (palette == null)
            {
                Debug.LogWarning("[PlayerCountCardsMenu] PlayerColorPalette のアセットが見つかりません。プレイヤーの丸が白いままになります(作成後にPlayerColorTintへ割り当ててください)。");
            }

            GameObject parent = ControllerGuideMenu.ResolveParent(menuCommand);
            GameObject container = new("PlayerCountCards", typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(container, parent);
            Undo.RegisterCreatedObjectUndo(container, "Create Player Count Cards");
            RectTransform containerRect = container.GetComponent<RectTransform>();
            containerRect.sizeDelta = new Vector2(ContainerWidth, ContainerHeight);
            containerRect.anchoredPosition = Vector2.zero;

            CreateHeader(container.transform, font);

            GameObject row = CreateRow(container.transform);
            int cardCount = PlayerCountRule.Max - PlayerCountRule.Min + 1;
            Button[] cardButtons = new Button[cardCount];
            for (int i = 0; i < cardCount; i++)
            {
                cardButtons[i] = CreateCard(row.transform, PlayerCountRule.Min + i, i, cardSprite, dotSprite, palette, font);
            }

            RectTransform cursor = CreateCursor(container.transform, arrowSprite);
            CreateGuide(container);
            WirePanel(container, cardButtons, cursor);

            Selection.activeGameObject = container;
        }

        private static void CreateHeader(Transform parent, TMP_FontAsset font)
        {
            TextMeshProUGUI header = CreateText(parent, "Header", HeaderText, HeaderFontSize, new Vector2(0f, HeaderY), new Vector2(HeaderWidth, HeaderHeight), font, InkColor);

            GameObject headerObject = header.gameObject;
            UiFeedback feedback = headerObject.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);
            AddEffect(serializedFeedback, AppearList, new PopInEffect());
            SerializedProperty wobble = AddEffect(serializedFeedback, IdleList, new WobbleEffect());
            wobble.FindPropertyRelative("_angle").floatValue = HeaderWobbleAngle;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateRow(Transform parent)
        {
            GameObject row = new("Cards", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(RowWidth, RowHeight);
            rowRect.anchoredPosition = Vector2.zero;

            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = RowSpacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>人数1つ分のカード(枠・数字・「人」・プレイヤーの丸)を作り、決定操作用のButtonを返す。</summary>
        private static Button CreateCard(
            Transform parent, int playerCount, int cardIndex,
            Sprite cardSprite, Sprite dotSprite, PlayerColorPalette palette, TMP_FontAsset font)
        {
            GameObject cardObject = new($"Card_{playerCount}", typeof(RectTransform), typeof(Image), typeof(Button));
            cardObject.transform.SetParent(parent, false);
            cardObject.GetComponent<RectTransform>().sizeDelta = new Vector2(CardWidth, CardHeight);

            Image cardImage = cardObject.GetComponent<Image>();
            cardImage.sprite = cardSprite;
            cardImage.preserveAspect = true;
            cardImage.color = CardDimColor;

            Button button = cardObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = cardImage;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            ConfigureCardFeedback(cardObject, cardIndex);

            TextMeshProUGUI number = CreateText(cardObject.transform, "Number", playerCount.ToString(), NumberFontSize, new Vector2(0f, NumberY), new Vector2(NumberWidth, NumberHeight), font, InkColor);
            ConfigureNumberFeedback(number.gameObject);

            CreateText(cardObject.transform, "Unit", UnitText, UnitFontSize, new Vector2(0f, UnitY), new Vector2(UnitWidth, UnitHeight), font, InkColor);

            CreateDots(cardObject.transform, playerCount, dotSprite, palette);
            return button;
        }

        /// <summary>カード本体の演出。選択で明るく・大きく・傾き、決定でぷるっと跳ね、登場は左から順にポンと出る。</summary>
        private static void ConfigureCardFeedback(GameObject cardObject, int cardIndex)
        {
            UiFeedback feedback = cardObject.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            SerializedProperty popIn = AddEffect(serializedFeedback, AppearList, new PopInEffect());
            popIn.FindPropertyRelative("_delay").floatValue = AppearStagger * cardIndex;

            float tilt = (cardIndex % 2 == 0) ? -CardTiltDegrees : CardTiltDegrees;

            SerializedProperty selectScale = AddEffect(serializedFeedback, SelectList, new ScaleToEffect());
            selectScale.FindPropertyRelative("_scaleMultiplier").floatValue = SelectScale;
            SerializedProperty selectRotate = AddEffect(serializedFeedback, SelectList, new RotateToEffect());
            selectRotate.FindPropertyRelative("_angle").floatValue = tilt;
            SerializedProperty selectColor = AddEffect(serializedFeedback, SelectList, new ColorToEffect());
            selectColor.FindPropertyRelative("_color").colorValue = Color.white;

            SerializedProperty deselectScale = AddEffect(serializedFeedback, DeselectList, new ScaleToEffect());
            deselectScale.FindPropertyRelative("_scaleMultiplier").floatValue = 1f;
            SerializedProperty deselectRotate = AddEffect(serializedFeedback, DeselectList, new RotateToEffect());
            deselectRotate.FindPropertyRelative("_angle").floatValue = 0f;
            SerializedProperty deselectColor = AddEffect(serializedFeedback, DeselectList, new ColorToEffect());
            deselectColor.FindPropertyRelative("_returnToBase").boolValue = true;

            SerializedProperty punch = AddEffect(serializedFeedback, SubmitList, new PunchScaleEffect());
            punch.FindPropertyRelative("_strength").floatValue = PunchStrength;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>数字の演出。選択で赤くなり、外れると元の色(濃紺)へ戻る。</summary>
        private static void ConfigureNumberFeedback(GameObject numberObject)
        {
            UiFeedback feedback = numberObject.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);

            SerializedProperty selectColor = AddEffect(serializedFeedback, SelectList, new ColorToEffect());
            selectColor.FindPropertyRelative("_color").colorValue = AccentColor;

            SerializedProperty deselectColor = AddEffect(serializedFeedback, DeselectList, new ColorToEffect());
            deselectColor.FindPropertyRelative("_returnToBase").boolValue = true;

            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>人数分の丸を、プレイヤーカラー(P1から順)で横に並べる。</summary>
        private static void CreateDots(Transform parent, int playerCount, Sprite dotSprite, PlayerColorPalette palette)
        {
            GameObject dots = new("Dots", typeof(RectTransform));
            dots.transform.SetParent(parent, false);
            dots.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, DotsY);

            for (int i = 0; i < playerCount; i++)
            {
                GameObject dotObject = new($"Dot_P{i + 1}", typeof(RectTransform), typeof(Image));
                dotObject.transform.SetParent(dots.transform, false);

                RectTransform dotRect = dotObject.GetComponent<RectTransform>();
                dotRect.sizeDelta = new Vector2(DotSize, DotSize);
                dotRect.anchoredPosition = new Vector2((i - (playerCount - 1) / 2f) * DotSpacing, 0f);

                Image dotImage = dotObject.GetComponent<Image>();
                dotImage.sprite = dotSprite;
                dotImage.preserveAspect = true;
                dotImage.raycastTarget = false;

                PlayerColorTint tint = dotObject.AddComponent<PlayerColorTint>();
                SerializedObject serializedTint = new(tint);
                serializedTint.FindProperty("_palette").objectReferenceValue = palette;
                serializedTint.FindProperty("_playerIndex").intValue = i;
                serializedTint.ApplyModifiedPropertiesWithoutUndo();

                if (palette != null) tint.Apply(i);
            }
        }

        /// <summary>選択中のカードの上に出るカーソル。動き(スライド)は親のCursorが、その場での上下の揺れは子のArrowが担当する。</summary>
        private static RectTransform CreateCursor(Transform parent, Sprite arrowSprite)
        {
            GameObject cursor = new("Cursor", typeof(RectTransform));
            cursor.transform.SetParent(parent, false);
            RectTransform cursorRect = cursor.GetComponent<RectTransform>();
            cursorRect.sizeDelta = new Vector2(CursorWidth, CursorHeight);
            cursorRect.anchoredPosition = new Vector2(0f, CursorOffsetY);

            GameObject arrow = new("Arrow", typeof(RectTransform), typeof(Image));
            arrow.transform.SetParent(cursor.transform, false);
            arrow.GetComponent<RectTransform>().sizeDelta = new Vector2(CursorWidth, CursorHeight);

            Image arrowImage = arrow.GetComponent<Image>();
            arrowImage.sprite = arrowSprite;
            arrowImage.preserveAspect = true;
            arrowImage.color = AccentColor;
            arrowImage.raycastTarget = false;

            UiFeedback feedback = arrow.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);
            SerializedProperty drift = AddEffect(serializedFeedback, IdleList, new DriftEffect());
            drift.FindPropertyRelative("_offset").vector2Value = new Vector2(0f, CursorBobDistance);
            drift.FindPropertyRelative("_halfPeriod").floatValue = CursorBobHalfPeriod;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();

            return cursorRect;
        }

        /// <summary>下部の操作説明(えらぶ / きめる / もどる)。左右だけのスティックの画像を使う。</summary>
        private static void CreateGuide(GameObject container)
        {
            GameObject guideObject = ControllerGuideMenu.BuildGuide(container, true);
            if (guideObject == null) return;

            guideObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, GuideY);

            SerializedObject serializedGuide = new(guideObject.GetComponent<ControllerGuide>());
            SerializedProperty entries = serializedGuide.FindProperty("_entries");
            entries.arraySize = 3;
            SetEntry(entries, 0, ControllerInput.Stick, GuideStickLabel);
            SetEntry(entries, 1, ControllerInput.ButtonRight, GuideConfirmLabel);
            SetEntry(entries, 2, ControllerInput.ButtonDown, GuideBackLabel);
            serializedGuide.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEntry(SerializedProperty entries, int index, ControllerInput input, string label)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("_input").enumValueIndex = (int)input;
            entry.FindPropertyRelative("_label").stringValue = label;
        }

        /// <summary>親に <see cref="PlayerCountSelectPanel"/> があれば、選択肢とカーソルの参照を割り当てる。</summary>
        private static void WirePanel(GameObject container, Button[] cardButtons, RectTransform cursor)
        {
            PlayerCountSelectPanel panel = container.GetComponentInParent<PlayerCountSelectPanel>();
            if (panel == null)
            {
                Debug.Log("[PlayerCountCardsMenu] 親に PlayerCountSelectPanel が無いので、参照の割り当ては行いませんでした。" +
                          "PlayerCountSelectPanel の Options に各カードのButtonと人数を、Cursor に Cursor を、手動で割り当ててください。");
                return;
            }

            SerializedObject serializedPanel = new(panel);
            SerializedProperty options = serializedPanel.FindProperty("_options");
            options.arraySize = cardButtons.Length;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                SerializedProperty option = options.GetArrayElementAtIndex(i);
                option.FindPropertyRelative("_button").objectReferenceValue = cardButtons[i];
                option.FindPropertyRelative("_playerCount").intValue = PlayerCountRule.Min + i;
            }

            serializedPanel.FindProperty("_cursor").objectReferenceValue = cursor;
            serializedPanel.FindProperty("_cursorOffset").vector2Value = new Vector2(0f, CursorOffsetY);
            serializedPanel.ApplyModifiedProperties();

            Debug.Log("[PlayerCountCardsMenu] PlayerCountSelectPanel の Options と Cursor を割り当てました。既存の「2人 / 3人 / 4人」ボタンは不要になったので削除してください。", panel);
        }

    }
}
