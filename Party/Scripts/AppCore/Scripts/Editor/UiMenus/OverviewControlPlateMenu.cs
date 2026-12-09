using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Overview Control Plate」で、Overview画面の左下の操作の図
    /// (<see cref="ControllerGuide"/>)を目立たせる。図の後ろにクリーム色の板、上端に「操作方法」の札を敷き、
    /// 使う入力の色をオレンジにして、ラベルの下地を不透明にする。
    /// 札はゆっくり脈打つ。図全体は、シーン遷移の幕が開いたところで一度弾む(<see cref="OverviewPanel"/> が Submit を再生する)。
    /// 2回目以降は、板と札を作り直さず、画像・位置・色の設定だけを掛け直す(このファイルの定数を変えたときの反映用)。
    /// 画像(<c>Sprites/Menu/OverviewControlPlate.png</c>・<c>OverviewControlTab.png</c>)は、
    /// <c>_Documentation/Taiyaki_Internal/tools/generate-overview-sprites.ps1</c> で作る。表示は画像の大きさそのまま(1:1)。
    /// </summary>
    public static class OverviewControlPlateMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Overview Control Plate";
        private const int MenuPriority = 17;
        private const string UndoName = "Build Overview Control Plate";

        private const string PlateSpritePath = "Assets/_Project/AppCore/Sprites/Menu/OverviewControlPlate.png";
        private const string TabSpritePath = "Assets/_Project/AppCore/Sprites/Menu/OverviewControlTab.png";

        private const string ControllerGuideField = "_controllerGuide";
        private const string TitleLabelField = "_titleLabel";
        private const string ActiveColorField = "_activeColor";
        private const string ReactToPointerField = "_reactToPointer";
        private const string BackdropPaddingField = "_horizontalPadding";
        private const string GlyphLabelSuffix = "._label";
        private const string GlyphGraphicSuffix = "._graphic";
        private const string StickField = "_stick";
        private const string RightButtonField = "_buttonRight";
        private const string LeftButtonField = "_buttonLeft";

        private const string PlateObjectName = "ControlPlate";
        private const string TabObjectName = "ControlTab";
        private const string TabLabelObjectName = "Label";
        private const string TabText = "操作方法";

        private const int PlateSiblingIndex = 0;
        private const int TabSiblingIndex = 1;

        // 図の位置は、OverviewPanel(画面の中心が原点)から見た値。左の列(吹き出しより下、勝利数の板より左)に板が収まる位置。
        private static readonly Vector2 GuidePosition = new(-665f, -372f);
        // 板と札の位置は、図の中心から見た画像の中心。画像は影のぶんだけ、見える板より右下に広い。
        private static readonly Vector2 PlatePosition = new(4f, 11f);
        private static readonly Vector2 TabPosition = new(-145f, 176f);
        // 札の中の文字は、影を除いた札の中心に置く。
        private static readonly Vector2 TabLabelPosition = new(-5f, 7f);
        private static readonly Vector2 TabLabelSize = new(220f, 56f);
        private const float TabFontSize = 38f;

        // スティックは、板の左の輪郭に重ならないように、少し内側へ寄せる(図の中心から見た位置)。
        private const float StickPositionX = -212f;
        // 左右のボタンのラベルは、下地がボタンに重ならず、板の外にもはみ出にくい位置と余白にする。
        private const float SideLabelOffsetX = 37f;
        private const float BackdropPadding = 8f;
        // 長いラベル(「開ける (長押し)」など)も、ラベルの幅に収まるまで小さくできるようにする。
        private const float LabelMinFontSize = 15f;
        private const float OpaqueAlpha = 1f;

        // 札の脈打ち。
        private const float BreatheAmount = 0.07f;
        private const float BreatheHalfPeriod = 0.6f;
        // 幕が開いたときに、図全体が弾む演出。
        private const float PunchStrength = 0.1f;
        private const float PunchDuration = 0.5f;
        private const int PunchVibrato = 6;
        private const float PunchElasticity = 0.6f;

        private static readonly string[] GlyphFields = { StickField, "_buttonUp", RightButtonField, "_buttonDown", LeftButtonField };

        private static readonly Vector2 CenterAnchor = new(0.5f, 0.5f);
        private static readonly Color AccentColor = new Color32(0xFF, 0x7A, 0x1A, 0xFF);
        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Build()
        {
            Sprite plateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlateSpritePath);
            Sprite tabSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TabSpritePath);
            if (plateSprite == null || tabSprite == null)
            {
                Debug.LogError($"[OverviewControlPlateMenu] {PlateSpritePath} か {TabSpritePath} が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            OverviewPanel panel = Object.FindFirstObjectByType<OverviewPanel>(FindObjectsInactive.Include);
            if (panel == null)
            {
                Debug.LogError("[OverviewControlPlateMenu] OverviewPanel が見つかりません。Overviewシーンを開いてから実行してください。");
                return;
            }

            SerializedObject serializedPanel = new(panel);
            ControllerGuide guide = serializedPanel.FindProperty(ControllerGuideField).objectReferenceValue as ControllerGuide;
            TMP_Text titleLabel = serializedPanel.FindProperty(TitleLabelField).objectReferenceValue as TMP_Text;
            if (guide == null || titleLabel == null)
            {
                Debug.LogError("[OverviewControlPlateMenu] OverviewPanel の _controllerGuide か _titleLabel が未割り当てです。先に割り当ててください。", panel);
                return;
            }

            Undo.SetCurrentGroupName(UndoName);
            int undoGroup = Undo.GetCurrentGroup();

            RectTransform guideRect = (RectTransform)guide.transform;
            Undo.RecordObject(guideRect, UndoName);
            guideRect.anchoredPosition = GuidePosition;

            EnsureImage(guideRect, PlateObjectName, PlateSiblingIndex, plateSprite, PlatePosition);
            RectTransform tab = EnsureImage(guideRect, TabObjectName, TabSiblingIndex, tabSprite, TabPosition);
            EnsureTabLabel(tab, titleLabel.font);

            ApplyGuideStyle(guide);
            ApplyBackdropStyle(guide);
            ApplyTabFeedback(tab.gameObject);
            ApplyGuideFeedback(guide.gameObject);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            Selection.activeGameObject = guide.gameObject;
            Debug.Log("[OverviewControlPlateMenu] Overview の操作の図に、板と札を付けました。シーンを保存してください。", guide);
        }

        /// <summary><paramref name="parent"/> の子の画像を、無ければ作り、画像・位置・並び順を設定して返す。</summary>
        private static RectTransform EnsureImage(
            Transform parent, string objectName, int siblingIndex, Sprite sprite, Vector2 position)
        {
            Transform existing = parent.Find(objectName);
            GameObject target = existing != null ? existing.gameObject : null;
            if (target == null)
            {
                target = new GameObject(objectName, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(target, UndoName);
                target.layer = parent.gameObject.layer;
                target.transform.SetParent(parent, false);
            }

            // 板と札は、丸とラベルより先(奥)に描く。
            target.transform.SetSiblingIndex(siblingIndex);

            RectTransform rect = (RectTransform)target.transform;
            Undo.RecordObject(rect, UndoName);
            rect.anchorMin = CenterAnchor;
            rect.anchorMax = CenterAnchor;
            rect.pivot = CenterAnchor;
            rect.anchoredPosition = position;

            Image image = target.GetComponent<Image>();
            Undo.RecordObject(image, UndoName);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            image.SetNativeSize();
            return rect;
        }

        private static void EnsureTabLabel(RectTransform tab, TMP_FontAsset font)
        {
            Transform existing = tab.Find(TabLabelObjectName);
            TextMeshProUGUI label = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
            if (label == null)
            {
                label = UiMenuBuilderUtility.CreateText(
                    tab, TabLabelObjectName, TabText, TabFontSize, TabLabelPosition, TabLabelSize, font, InkColor);
                label.gameObject.layer = tab.gameObject.layer;
                Undo.RegisterCreatedObjectUndo(label.gameObject, UndoName);
            }

            Undo.RecordObject(label, UndoName);
            Undo.RecordObject(label.rectTransform, UndoName);
            label.text = TabText;
            label.fontSize = TabFontSize;
            label.color = InkColor;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.anchoredPosition = TabLabelPosition;
            label.rectTransform.sizeDelta = TabLabelSize;
        }

        /// <summary>使う入力の色をオレンジにし、スティックの位置、ラベルの最小の文字サイズ、左右のラベルの位置を整える。</summary>
        private static void ApplyGuideStyle(ControllerGuide guide)
        {
            SerializedObject serializedGuide = new(guide);
            serializedGuide.FindProperty(ActiveColorField).colorValue = AccentColor;
            serializedGuide.ApplyModifiedProperties();

            Graphic stick = serializedGuide.FindProperty(StickField + GlyphGraphicSuffix).objectReferenceValue as Graphic;
            if (stick != null) SetAnchoredX(stick.rectTransform, StickPositionX);

            foreach (string glyphField in GlyphFields)
            {
                TMP_Text label = serializedGuide.FindProperty(glyphField + GlyphLabelSuffix).objectReferenceValue as TMP_Text;
                if (label == null) continue;

                Undo.RecordObject(label, UndoName);
                label.fontSizeMin = LabelMinFontSize;

                if (glyphField == RightButtonField) SetAnchoredX(label.rectTransform, SideLabelOffsetX);
                if (glyphField == LeftButtonField) SetAnchoredX(label.rectTransform, -SideLabelOffsetX);
            }
        }

        private static void SetAnchoredX(RectTransform rect, float x)
        {
            Undo.RecordObject(rect, UndoName);
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        /// <summary>ラベルの下地を不透明にして、板の上でも文字がはっきり読めるようにする。</summary>
        private static void ApplyBackdropStyle(ControllerGuide guide)
        {
            foreach (TextBackdrop backdrop in guide.GetComponentsInChildren<TextBackdrop>(true))
            {
                SerializedObject serializedBackdrop = new(backdrop);
                serializedBackdrop.FindProperty(BackdropPaddingField).floatValue = BackdropPadding;
                serializedBackdrop.ApplyModifiedProperties();

                Image image = backdrop.GetComponent<Image>();
                Undo.RecordObject(image, UndoName);
                Color color = image.color;
                color.a = OpaqueAlpha;
                image.color = color;

                Undo.RecordObject(backdrop.transform, UndoName);
                backdrop.Fit();
            }
        }

        private static void ApplyTabFeedback(GameObject tab)
        {
            SerializedObject serializedFeedback = PrepareFeedback(tab, UiMenuBuilderUtility.IdleList);
            SerializedProperty breathe = UiMenuBuilderUtility.AddEffect(
                serializedFeedback, UiMenuBuilderUtility.IdleList, new BreatheEffect());
            breathe.FindPropertyRelative("_amount").floatValue = BreatheAmount;
            breathe.FindPropertyRelative("_halfPeriod").floatValue = BreatheHalfPeriod;
            breathe.FindPropertyRelative("_randomizeStartPhase").boolValue = false;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyGuideFeedback(GameObject guide)
        {
            SerializedObject serializedFeedback = PrepareFeedback(guide, UiMenuBuilderUtility.SubmitList);
            SerializedProperty punch = UiMenuBuilderUtility.AddEffect(
                serializedFeedback, UiMenuBuilderUtility.SubmitList, new PunchScaleEffect());
            punch.FindPropertyRelative("_strength").floatValue = PunchStrength;
            punch.FindPropertyRelative("_duration").floatValue = PunchDuration;
            punch.FindPropertyRelative("_vibrato").intValue = PunchVibrato;
            punch.FindPropertyRelative("_elasticity").floatValue = PunchElasticity;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// <paramref name="target"/> の <see cref="UiFeedback"/> を(無ければ付けて)用意し、マウスへの反応を切って、
        /// これから演出を登録する <paramref name="listName"/> のリストを空にする(2回実行しても演出が重ならないように)。
        /// </summary>
        private static SerializedObject PrepareFeedback(GameObject target, string listName)
        {
            UiFeedback feedback = target.GetComponent<UiFeedback>();
            if (feedback == null)
            {
                feedback = Undo.AddComponent<UiFeedback>(target);
            }

            SerializedObject serializedFeedback = new(feedback);
            serializedFeedback.FindProperty(ReactToPointerField).boolValue = false;
            serializedFeedback.FindProperty(listName).arraySize = 0;
            serializedFeedback.ApplyModifiedProperties();
            serializedFeedback.Update();
            return serializedFeedback;
        }
    }
}
