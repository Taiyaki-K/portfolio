using System.Globalization;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Party.AppCore;

namespace Party.JustStop
{
    /// <summary>
    /// ぴったりストップの画面を、実行時にコードで組み立てる(Canvas・見出し・操作のヒント・参加人数分の列)。
    /// 参加しない人の列は作らないので、画面に出ない。列は画面の中央にそろえて横に並べる。
    /// Canvas は Screen Space - Overlay で、共通HUD(カウントダウン・FINISH!)より奥に描く。
    /// 1列ぶんの表示の切り替えは <see cref="JustStopPlayerColumn"/> が担当する。
    /// </summary>
    public sealed class JustStopBoard
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string CanvasObjectName = "JustStopCanvas";
        // 共通HUD(MiniGameHUD)の Canvas は Sort Order 0。それより小さくして、カウントダウンや FINISH! を手前に出す。
        private const int CanvasSortingOrder = -1;
        private const string HeaderFormat = "{0:0.00}秒ぴったりで止めろ!";
        private const string HintText = "右ボタンでストップ!";
        private const float HeaderFontSize = 72f;
        private const float HintFontSize = 44f;
        private const float NameFontSize = 56f;
        private const float TimeFontSize = 120f;
        private const float SubFontSize = 44f;
        private const float ColumnSpacing = 48f;
        private const float ColumnCenterY = -20f;
        private const float Half = 0.5f;

        private static readonly Vector2 CenterAnchor = new(0.5f, 0.5f);
        private static readonly Vector2 ReferenceResolution = new(1920f, 1080f);
        private static readonly Vector2 HeaderSize = new(1500f, 120f);
        private static readonly Vector2 HeaderPosition = new(0f, 420f);
        private static readonly Vector2 HintSize = new(900f, 80f);
        private static readonly Vector2 HintPosition = new(0f, -410f);
        private static readonly Vector2 ColumnSize = new(380f, 540f);
        private static readonly Vector2 NameBarSize = new(380f, 96f);
        private static readonly Vector2 NameBarPosition = new(0f, 222f);
        private static readonly Vector2 TimeSize = new(360f, 160f);
        private static readonly Vector2 TimePosition = new(0f, 30f);
        private static readonly Vector2 SubSize = new(360f, 70f);
        private static readonly Vector2 SubPosition = new(0f, -150f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color TextColor = Color.white;
        // 名前帯はプレイヤーカラー(黄色もある)で塗るので、文字は暗い色にする。
        private static readonly Color NameTextColor = new(0.1f, 0.1f, 0.1f, 1f);

        private readonly JustStopPlayerColumn[] _columns;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>画面を組み立てる。各列は、数字「0.00」の状態で作られる。</summary>
        /// <param name="parent">Canvas を置く親(<see cref="JustStopGame"/> のオブジェクト)。シーンと一緒に消える。</param>
        /// <param name="playerCount">参加人数。この数だけ列を作る。</param>
        /// <param name="palette">名前帯を塗るプレイヤーカラー。null なら白。</param>
        /// <param name="font">文字のフォント。null なら TextMesh Pro の既定のフォント。</param>
        /// <param name="targetSeconds">見出しに出す目標の秒数。</param>
        public JustStopBoard(Transform parent, int playerCount, PlayerColorPalette palette, TMP_FontAsset font, float targetSeconds)
        {
            RectTransform canvasRect = CreateCanvas(parent);

            Image headerPanel = CreatePanel("Header", canvasRect, HeaderSize, HeaderPosition, PanelColor);
            TextMeshProUGUI headerText = CreateText("HeaderText", headerPanel.transform, font, HeaderFontSize, TextColor, HeaderSize, Vector2.zero);
            headerText.text = string.Format(CultureInfo.InvariantCulture, HeaderFormat, targetSeconds);

            Image hintPanel = CreatePanel("Hint", canvasRect, HintSize, HintPosition, PanelColor);
            TextMeshProUGUI hintText = CreateText("HintText", hintPanel.transform, font, HintFontSize, TextColor, HintSize, Vector2.zero);
            hintText.text = HintText;

            _columns = new JustStopPlayerColumn[playerCount];
            float pitch = ColumnSize.x + ColumnSpacing;
            float firstX = -pitch * (playerCount - 1) * Half;
            for (int i = 0; i < playerCount; i++)
            {
                Vector2 position = new(firstX + pitch * i, ColumnCenterY);
                _columns[i] = CreateColumn(canvasRect, i, palette, font, position);
            }
        }

        /// <summary>指定したプレイヤーの列。参加している人(0〜人数-1)だけ。</summary>
        public JustStopPlayerColumn GetColumn(int playerIndex)
        {
            return _columns[playerIndex];
        }

        private static RectTransform CreateCanvas(Transform parent)
        {
            GameObject canvasObject = new(CanvasObjectName, typeof(RectTransform));
            canvasObject.layer = parent.gameObject.layer;
            canvasObject.transform.SetParent(parent, false);

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            // 共通HUDと同じ拡大のしかた(基準 1920×1080、Shrink)。
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;

            return (RectTransform)canvasObject.transform;
        }

        private static JustStopPlayerColumn CreateColumn(
            Transform canvasRect, int playerIndex, PlayerColorPalette palette, TMP_FontAsset font, Vector2 position)
        {
            string playerLabel = PlayerLabelHelper.For(playerIndex);
            Image panel = CreatePanel($"Column_{playerLabel}", canvasRect, ColumnSize, position, PanelColor);

            Color playerColor = palette != null ? palette.GetColor(playerIndex) : Color.white;
            Image nameBar = CreatePanel("NameBar", panel.transform, NameBarSize, NameBarPosition, playerColor);
            TextMeshProUGUI nameText = CreateText("NameText", nameBar.transform, font, NameFontSize, NameTextColor, NameBarSize, Vector2.zero);
            nameText.text = playerLabel;

            TextMeshProUGUI timeText = CreateText("TimeText", panel.transform, font, TimeFontSize, TextColor, TimeSize, TimePosition);
            TextMeshProUGUI subText = CreateText("SubText", panel.transform, font, SubFontSize, TextColor, SubSize, SubPosition);

            return new JustStopPlayerColumn(timeText, subText);
        }

        /// <summary>空のRectTransformを作る。アンカーとピボットは中央。親と同じLayerにする。</summary>
        private static RectTransform CreateRect(string objectName, Transform parent, Vector2 size, Vector2 position)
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

        /// <summary>単色の四角(スプライトなしのImage)を作る。クリックは拾わない。</summary>
        private static Image CreatePanel(string objectName, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>中央揃え・太字・折り返しなしのTextMeshProを作る。クリックは拾わない。</summary>
        private static TextMeshProUGUI CreateText(
            string objectName, Transform parent, TMP_FontAsset font, float fontSize, Color color, Vector2 size, Vector2 position)
        {
            RectTransform rect = CreateRect(objectName, parent, size, position);

            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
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
