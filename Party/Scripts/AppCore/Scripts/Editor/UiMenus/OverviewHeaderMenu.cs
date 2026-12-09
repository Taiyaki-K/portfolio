using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Party.AppCore
{
    /// <summary>
    /// メニュー「GameObject &gt; UI &gt; Party &gt; Overview Header」で、Overview画面の左側を
    /// 「濃紺の看板(ゲーム名)+クリーム色の吹き出し(概要文)」に組み替える。
    /// 白い文字を黄色の背景(動く柄・図形)に直接のせると読みにくいため、文字の下に、すき間なく塗った板を敷く。
    /// 新しいラベルは作らない。<see cref="OverviewPanel"/> に割り当て済みのラベル(<c>_titleLabel</c> / <c>_descriptionLabel</c>)を、
    /// 看板(<c>TitleSign</c>)・吹き出し(<c>DescriptionBubble</c>)の子へ移して、位置と文字の設定を整える
    /// (<see cref="OverviewPanel"/> の参照は、そのまま使える)。
    /// 2回目以降は、看板・吹き出しを作り直さず、画像・位置・文字の設定だけを掛け直す(このファイルの定数を変えたときの反映用)。
    /// 画像(<c>Sprites/Menu/OverviewTitleSign.png</c>・<c>OverviewBubble.png</c>)は、
    /// <c>_Documentation/Taiyaki_Internal/tools/generate-overview-sprites.ps1</c> で作る。表示は画像の大きさそのまま(1:1)。
    /// 文字の位置(<c>SignLabelPosition</c> / <c>BubbleLabelPosition</c>)は、画像の「本体」(影としっぽを除いた板)の中心に合わせてある。
    /// </summary>
    public static class OverviewHeaderMenu
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string MenuPath = "GameObject/UI/Party/Overview Header";
        private const int MenuPriority = 16;
        private const string UndoName = "Build Overview Header";

        private const string SignSpritePath = "Assets/_Project/AppCore/Sprites/Menu/OverviewTitleSign.png";
        private const string BubbleSpritePath = "Assets/_Project/AppCore/Sprites/Menu/OverviewBubble.png";

        private const string TitleLabelField = "_titleLabel";
        private const string DescriptionLabelField = "_descriptionLabel";
        private const string SignObjectName = "TitleSign";
        private const string BubbleObjectName = "DescriptionBubble";

        // エディタで見たときの見本の文字(再生すると、MiniGameDefinition の値に置き換わる)。長い側の例にしてある。
        private const string TitleSampleText = "ぴったり\nストップ";
        private const string DescriptionSampleText = "4つのボタンを順に押し切れ!";

        // 位置は OverviewPanel(画面の中心が原点)から見た値。左の列(右側のルール説明の画像より左、操作の図より上)に収める。
        private static readonly Vector2 SignPosition = new(-668f, 300f);
        private const float SignRotationDegrees = 3f;
        private static readonly Vector2 BubblePosition = new(-666f, 28f);
        private const float BubbleRotationDegrees = 0f;

        // 看板の本体(548x296の画像の、(8, 8)から510x262)の中心に、ゲーム名を置く。
        private static readonly Vector2 SignLabelPosition = new(-11f, 9f);
        private static readonly Vector2 SignLabelSize = new(440f, 210f);
        // 吹き出しの本体(548x270の画像の、(10, 56)から510x190)の中心に、概要文を置く。
        private static readonly Vector2 BubbleLabelPosition = new(-9f, -16f);
        private static readonly Vector2 BubbleLabelSize = new(474f, 150f);

        // ゲーム名は折り返さず、自動で文字の大きさを合わせる。1行(5字前後)なら大きく、改行入りの2行なら少し小さくなる。
        // 改行の無い長い名前も、2行に崩れず、1行のまま小さくなる。
        private const float TitleFontSizeMin = 48f;
        private const float TitleFontSizeMax = 92f;
        // 2行のときの行の間(1 = 文字の大きさの1/100)。日本語フォントは行の間が広いので、少し詰める。
        private const float TitleLineSpacing = -15f;

        // 概要文は、1行に全角で約13字入る大きさ。それより長い文は、2行に折り返す(吹き出しは2行が収まる高さ)。
        private const float DescriptionFontSize = 36f;
        private const float DescriptionLineSpacing = 0f;

        private static readonly Vector2 CenterAnchor = new(0.5f, 0.5f);
        private static readonly Color InkColor = new Color32(0x22, 0x20, 0x3A, 0xFF);
        private static readonly Color CreamColor = new Color32(0xFF, 0xF4, 0xD6, 0xFF);

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [MenuItem(MenuPath, false, MenuPriority)]
        private static void Build(MenuCommand menuCommand)
        {
            Sprite signSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SignSpritePath);
            Sprite bubbleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BubbleSpritePath);
            if (signSprite == null || bubbleSprite == null)
            {
                Debug.LogError($"[OverviewHeaderMenu] {SignSpritePath} か {BubbleSpritePath} が見つかりません(まだ取り込まれていない可能性があります。Projectウィンドウで再取り込みしてください)。");
                return;
            }

            OverviewPanel panel = ResolvePanel(menuCommand);
            if (panel == null)
            {
                Debug.LogError("[OverviewHeaderMenu] OverviewPanel が見つかりません。Overviewシーンを開いてから実行してください。");
                return;
            }

            SerializedObject serializedPanel = new(panel);
            TextMeshProUGUI titleLabel = serializedPanel.FindProperty(TitleLabelField).objectReferenceValue as TextMeshProUGUI;
            TextMeshProUGUI descriptionLabel = serializedPanel.FindProperty(DescriptionLabelField).objectReferenceValue as TextMeshProUGUI;
            if (titleLabel == null || descriptionLabel == null)
            {
                Debug.LogError("[OverviewHeaderMenu] OverviewPanel の _titleLabel か _descriptionLabel が未割り当てです。先に割り当ててください。", panel);
                return;
            }

            Undo.SetCurrentGroupName(UndoName);
            int undoGroup = Undo.GetCurrentGroup();

            RectTransform sign = WrapWithPlate(titleLabel, SignObjectName);
            ApplyPlate(sign, signSprite, SignPosition, SignRotationDegrees);
            ApplyLabelRect(titleLabel, SignLabelPosition, SignLabelSize);
            ApplyTitleStyle(titleLabel);

            RectTransform bubble = WrapWithPlate(descriptionLabel, BubbleObjectName);
            ApplyPlate(bubble, bubbleSprite, BubblePosition, BubbleRotationDegrees);
            ApplyLabelRect(descriptionLabel, BubbleLabelPosition, BubbleLabelSize);
            ApplyDescriptionStyle(descriptionLabel);

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = sign.gameObject;
            Debug.Log("[OverviewHeaderMenu] Overview の左側を、看板と吹き出しに組み替えました。シーンを保存してください。", sign);
        }

        /// <summary>
        /// 実行時の対象の <see cref="OverviewPanel"/> を決める。右クリックしたオブジェクト(またはその親)にあればそれ、
        /// 無ければシーン内の最初の <see cref="OverviewPanel"/>。
        /// </summary>
        private static OverviewPanel ResolvePanel(MenuCommand menuCommand)
        {
            GameObject context = menuCommand.context as GameObject;
            OverviewPanel panel = context != null ? context.GetComponentInParent<OverviewPanel>(true) : null;
            return panel != null ? panel : Object.FindFirstObjectByType<OverviewPanel>(FindObjectsInactive.Include);
        }

        /// <summary>
        /// ラベルを、板(<paramref name="plateName"/> という名前の Image)の子にして、その板を返す。
        /// ラベルの親が既にその名前なら、作り直さずにその親を返す(2回目以降の実行)。
        /// 新しい板は、ラベルが居た場所(同じ親・同じ並び順)に作る。
        /// </summary>
        private static RectTransform WrapWithPlate(TextMeshProUGUI label, string plateName)
        {
            Transform labelTransform = label.transform;
            Transform currentParent = labelTransform.parent;
            if (currentParent != null && currentParent.name == plateName)
            {
                return (RectTransform)currentParent;
            }

            GameObject plate = new(plateName, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(plate, UndoName);
            plate.layer = label.gameObject.layer;
            plate.transform.SetParent(currentParent, false);
            plate.transform.SetSiblingIndex(labelTransform.GetSiblingIndex());

            Undo.SetTransformParent(labelTransform, plate.transform, UndoName);
            return (RectTransform)plate.transform;
        }

        private static void ApplyPlate(RectTransform plate, Sprite sprite, Vector2 position, float rotationDegrees)
        {
            Undo.RecordObject(plate, UndoName);
            plate.anchorMin = CenterAnchor;
            plate.anchorMax = CenterAnchor;
            plate.pivot = CenterAnchor;
            plate.anchoredPosition = position;
            plate.localRotation = Quaternion.Euler(0f, 0f, rotationDegrees);
            plate.localScale = Vector3.one;

            Image image = plate.GetComponent<Image>();
            Undo.RecordObject(image, UndoName);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.SetNativeSize();
        }

        private static void ApplyLabelRect(TextMeshProUGUI label, Vector2 position, Vector2 size)
        {
            RectTransform rect = label.rectTransform;
            Undo.RecordObject(rect, UndoName);
            rect.anchorMin = CenterAnchor;
            rect.anchorMax = CenterAnchor;
            rect.pivot = CenterAnchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static void ApplyTitleStyle(TextMeshProUGUI label)
        {
            Undo.RecordObject(label, UndoName);
            label.text = TitleSampleText;
            label.color = CreamColor;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableAutoSizing = true;
            label.fontSizeMin = TitleFontSizeMin;
            label.fontSizeMax = TitleFontSizeMax;
            label.fontSize = TitleFontSizeMax;
            label.lineSpacing = TitleLineSpacing;
            label.raycastTarget = false;
        }

        private static void ApplyDescriptionStyle(TextMeshProUGUI label)
        {
            Undo.RecordObject(label, UndoName);
            label.text = DescriptionSampleText;
            label.color = InkColor;
            label.fontStyle = FontStyles.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableAutoSizing = false;
            label.fontSize = DescriptionFontSize;
            label.lineSpacing = DescriptionLineSpacing;
            label.raycastTarget = false;
        }
    }
}
