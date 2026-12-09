using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

using static Party.AppCore.UiMenuBuilderUtility;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Player Join Background」で、コントローラー接続画面の背景一式
    /// (参加人数分の縦帯・境界線・中央の横線・「GAME START!」・下部の操作説明)をワンクリックで作る。
    /// 選択中のオブジェクトの子(未選択ならシーン内の最初のCanvas)に作り、<see cref="PlayerJoinBackground"/> の
    /// スロット参照まで自動で割り当てる。<b>作った後、Hierarchy上でこのオブジェクトを一番上(兄弟の先頭)へ動かし、
    /// PlayerSlotのカードやPlayerAvatarより奥(背面)に描画されるようにすること</b>(メニューはHierarchy上の親を
    /// 選べないため、描画順の調整は手動)。
    /// 帯の色・ストライプ柄は<see cref="PlayerColorPalette"/>から作成時に焼き込む(実行時に色を変える必要が無いため、
    /// <see cref="PlayerJoinBackground"/> 自体はプレイヤーカラーを扱わない)。
    /// </summary>
    public static class PlayerJoinBackgroundMenu
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>スロット1つぶんの、<see cref="PlayerJoinBackground"/> への参照割り当てに必要なオブジェクト。</summary>
        private readonly struct SlotHandles
        {
            public readonly GameObject Root;
            public readonly RectTransform FillRect;
            public readonly GameObject Divider;

            public SlotHandles(GameObject root, RectTransform fillRect, GameObject divider)
            {
                Root = root;
                FillRect = fillRect;
                Divider = divider;
            }
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Player Join Background";
        private const int MenuPriority = 13;

        private const string StripeTexturePath = "Assets/_Project/AppCore/Sprites/Title/TitleStripeTile.png";
        private const string LabelFontPath = "Assets/_Project/CommonAssets/Fonts/ForDevelopment_NotoSansJP-Medium SDF.asset";

        private const string GuideStartLabel = "はじめる";
        private const string GuideReleaseLabel = "かいじょ";
        private const string GuideBackLabel = "ながおしでもどる";
        private const string GameStartText = "GAME START!";

        private const float RootWidth = 1920f;
        private const float RootHeight = 1080f;
        private const int SlotCount = 4;

        private const float StripeTileCountPerSlot = 2.2f;
        private const float StripeScrollSpeed = 0.03f;
        private const float StripeDarkenAmount = 0.14f;
        private const float DividerWidth = 10f;

        private const float CenterLineHeight = 130f;
        private const float CenterLineShadowHeight = 150f;
        private const float CenterLineShadowOffsetY = -10f;

        private const float GameStartFontSize = 140f;
        private const float GameStartWidth = 1400f;
        private const float GameStartHeight = 220f;
        private const float GameStartShadowOffset = 10f;
        private const float GameStartRotation = -3f;
        private const float GameStartWobbleAngle = 2f;
        private const float GameStartBreatheAmount = 0.04f;

        private const float GuideY = -430f;

        private static readonly Color MutedColor = new Color32(0xB7, 0xAE, 0x9A, 0xFF);
        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        private static readonly Color CreamColor = new Color32(0xFF, 0xF4, 0xD6, 0xFF);
        private static readonly Color WhiteColor = Color.white;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Create(MenuCommand menuCommand)
        {
            Texture2D stripeTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(StripeTexturePath);
            if (stripeTexture == null)
            {
                Debug.LogError($"[PlayerJoinBackgroundMenu] {StripeTexturePath} が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            PlayerColorPalette palette = FindPalette();
            if (palette == null)
            {
                Debug.LogWarning("[PlayerJoinBackgroundMenu] PlayerColorPalette のアセットが見つかりません。帯の色が白いままになります。");
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);

            GameObject parent = ControllerGuideMenu.ResolveParent(menuCommand);
            GameObject root = new("PlayerJoinBackground", typeof(RectTransform));
            GameObjectUtility.SetParentAndAlign(root, parent);
            Undo.RegisterCreatedObjectUndo(root, "Create Player Join Background");

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(RootWidth, RootHeight);
            rootRect.anchoredPosition = Vector2.zero;

            RectTransform bandsRect = CreateBandsContainer(root.transform);
            SlotHandles[] slotHandles = new SlotHandles[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                slotHandles[i] = CreateSlot(bandsRect.transform, i, stripeTexture, palette);
            }

            RectTransform centerLine = CreateCenterLine(root.transform);
            GameObject gameStartLabel = CreateGameStartLabel(root.transform, font);
            CreateGuide(root);

            PlayerJoinBackground background = root.AddComponent<PlayerJoinBackground>();
            WireBackground(background, bandsRect, slotHandles, centerLine, gameStartLabel);

            Selection.activeGameObject = root;
            Debug.Log("[PlayerJoinBackgroundMenu] 作成しました。PlayerSlotのカードやPlayerAvatarより奥(Hierarchyの先頭)へ動かしてください。" +
                      "ControllerConnectPanelと同じ画面に置き、このオブジェクトの PlayerJoinBackground の _flowController に LobbyFlowController を割り当ててください。", root);
        }

        private static RectTransform CreateBandsContainer(Transform parent)
        {
            GameObject bands = new("Bands", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            bands.transform.SetParent(parent, false);

            RectTransform rect = bands.GetComponent<RectTransform>();
            StretchFull(rect);

            HorizontalLayoutGroup layout = bands.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return rect;
        }

        /// <summary>
        /// プレイヤー1人分の帯を作る。「灰色ベース+ストライプ」の上に「プレイヤーカラー+ストライプ」を重ね、
        /// 後者は初期状態で高さ0(下端に潰れた状態)にしておく(実行時に<see cref="PlayerJoinBackground"/>が高さを操作する)。
        /// </summary>
        private static SlotHandles CreateSlot(Transform parent, int playerIndex, Texture2D stripeTexture, PlayerColorPalette palette)
        {
            GameObject slot = new($"Slot_P{playerIndex + 1}", typeof(RectTransform));
            slot.transform.SetParent(parent, false);
            StretchFull(slot.GetComponent<RectTransform>());

            CreateLayer(slot.transform, "Muted", MutedColor, stripeTexture);

            GameObject colorFill = new("ColorFill", typeof(RectTransform));
            colorFill.transform.SetParent(slot.transform, false);
            RectTransform colorFillRect = colorFill.GetComponent<RectTransform>();
            colorFillRect.anchorMin = new Vector2(0f, 0f);
            colorFillRect.anchorMax = new Vector2(1f, 0f);
            colorFillRect.pivot = new Vector2(0.5f, 0f);
            colorFillRect.offsetMin = Vector2.zero;
            colorFillRect.offsetMax = Vector2.zero;

            Color playerColor = palette != null ? palette.GetColor(playerIndex) : WhiteColor;
            CreateLayer(colorFill.transform, "Fill", playerColor, stripeTexture);

            GameObject divider = new("Divider", typeof(RectTransform), typeof(Image));
            divider.transform.SetParent(slot.transform, false);
            RectTransform dividerRect = divider.GetComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0f, 0f);
            dividerRect.anchorMax = new Vector2(0f, 1f);
            dividerRect.pivot = new Vector2(0.5f, 0.5f);
            dividerRect.sizeDelta = new Vector2(DividerWidth, 0f);
            dividerRect.anchoredPosition = Vector2.zero;
            Image dividerImage = divider.GetComponent<Image>();
            dividerImage.color = InkColor;
            dividerImage.raycastTarget = false;
            divider.SetActive(false);

            return new SlotHandles(slot, colorFillRect, divider);
        }

        /// <summary>ベタ塗り+ストライプ柄の1層を作る(灰色ベース・プレイヤーカラーの塗りの両方で使う共通部品)。</summary>
        private static void CreateLayer(Transform parent, string objectName, Color baseColor, Texture2D stripeTexture)
        {
            GameObject layer = new(objectName, typeof(RectTransform), typeof(Image));
            layer.transform.SetParent(parent, false);
            StretchFull(layer.GetComponent<RectTransform>());

            Image image = layer.GetComponent<Image>();
            image.color = baseColor;
            image.raycastTarget = false;

            GameObject stripes = new("Stripes", typeof(RectTransform), typeof(RawImage), typeof(ScrollingPattern));
            stripes.transform.SetParent(layer.transform, false);
            StretchFull(stripes.GetComponent<RectTransform>());

            RawImage rawImage = stripes.GetComponent<RawImage>();
            rawImage.texture = stripeTexture;
            rawImage.color = Darken(baseColor, StripeDarkenAmount);
            rawImage.raycastTarget = false;

            SerializedObject serializedPattern = new(stripes.GetComponent<ScrollingPattern>());
            serializedPattern.FindProperty("_tileCountX").floatValue = StripeTileCountPerSlot;
            serializedPattern.FindProperty("_scrollSpeed").vector2Value = new Vector2(StripeScrollSpeed, -StripeScrollSpeed);
            serializedPattern.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateCenterLine(Transform parent)
        {
            GameObject centerLine = new("CenterLine", typeof(RectTransform));
            centerLine.transform.SetParent(parent, false);
            RectTransform rect = centerLine.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(0f, CenterLineHeight);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(0f, 1f, 1f);

            GameObject shadow = new("Shadow", typeof(RectTransform), typeof(Image));
            shadow.transform.SetParent(centerLine.transform, false);
            RectTransform shadowRect = shadow.GetComponent<RectTransform>();
            shadowRect.anchorMin = new Vector2(0f, 0.5f);
            shadowRect.anchorMax = new Vector2(1f, 0.5f);
            shadowRect.pivot = new Vector2(0.5f, 0.5f);
            shadowRect.sizeDelta = new Vector2(0f, CenterLineShadowHeight);
            shadowRect.anchoredPosition = new Vector2(0f, CenterLineShadowOffsetY);
            shadow.GetComponent<Image>().color = InkColor;
            shadow.GetComponent<Image>().raycastTarget = false;

            GameObject fill = new("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(centerLine.transform, false);
            StretchFull(fill.GetComponent<RectTransform>());
            fill.GetComponent<Image>().color = WhiteColor;
            fill.GetComponent<Image>().raycastTarget = false;

            return rect;
        }

        private static GameObject CreateGameStartLabel(Transform parent, TMP_FontAsset font)
        {
            GameObject holder = new("GameStartLabel", typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            RectTransform holderRect = holder.GetComponent<RectTransform>();
            holderRect.sizeDelta = new Vector2(GameStartWidth, GameStartHeight);
            holderRect.anchoredPosition = Vector2.zero;
            holderRect.localRotation = Quaternion.Euler(0f, 0f, GameStartRotation);

            TextMeshProUGUI shadow = CreateText(holder.transform, "Shadow", GameStartText, GameStartFontSize,
                new Vector2(GameStartShadowOffset, -GameStartShadowOffset), new Vector2(GameStartWidth, GameStartHeight), font, InkColor);
            shadow.raycastTarget = false;

            TextMeshProUGUI label = CreateText(holder.transform, "Label", GameStartText, GameStartFontSize,
                Vector2.zero, new Vector2(GameStartWidth, GameStartHeight), font, CreamColor);
            label.raycastTarget = false;

            UiFeedback feedback = holder.AddComponent<UiFeedback>();
            SerializedObject serializedFeedback = new(feedback);
            AddEffect(serializedFeedback, AppearList, new PopInEffect());
            SerializedProperty wobble = AddEffect(serializedFeedback, IdleList, new WobbleEffect());
            wobble.FindPropertyRelative("_angle").floatValue = GameStartWobbleAngle;
            SerializedProperty breathe = AddEffect(serializedFeedback, IdleList, new BreatheEffect());
            breathe.FindPropertyRelative("_amount").floatValue = GameStartBreatheAmount;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();

            holder.SetActive(false);
            return holder;
        }

        private static void CreateGuide(GameObject root)
        {
            GameObject guideObject = ControllerGuideMenu.BuildGuide(root, false);
            if (guideObject == null) return;

            guideObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, GuideY);

            SerializedObject serializedGuide = new(guideObject.GetComponent<ControllerGuide>());
            SerializedProperty entries = serializedGuide.FindProperty("_entries");
            entries.arraySize = 3;
            SetEntry(entries, 0, ControllerInput.ButtonLeft, GuideStartLabel);
            SetEntry(entries, 1, ControllerInput.ButtonUp, GuideReleaseLabel);
            SetEntry(entries, 2, ControllerInput.ButtonDown, GuideBackLabel);
            serializedGuide.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEntry(SerializedProperty entries, int index, ControllerInput input, string label)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("_input").enumValueIndex = (int)input;
            entry.FindPropertyRelative("_label").stringValue = label;
        }

        private static void WireBackground(
            PlayerJoinBackground background, RectTransform bandsRect, SlotHandles[] slotHandles,
            RectTransform centerLine, GameObject gameStartLabel)
        {
            SerializedObject serializedBackground = new(background);
            serializedBackground.FindProperty("_bandsContainer").objectReferenceValue = bandsRect;

            SerializedProperty slots = serializedBackground.FindProperty("_slots");
            slots.arraySize = slotHandles.Length;
            for (int i = 0; i < slotHandles.Length; i++)
            {
                SerializedProperty slotProperty = slots.GetArrayElementAtIndex(i);
                slotProperty.FindPropertyRelative("_root").objectReferenceValue = slotHandles[i].Root;
                slotProperty.FindPropertyRelative("_fillRect").objectReferenceValue = slotHandles[i].FillRect;
                slotProperty.FindPropertyRelative("_divider").objectReferenceValue = slotHandles[i].Divider;
            }

            serializedBackground.FindProperty("_centerLine").objectReferenceValue = centerLine;
            serializedBackground.FindProperty("_gameStartLabel").objectReferenceValue = gameStartLabel;
            serializedBackground.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
