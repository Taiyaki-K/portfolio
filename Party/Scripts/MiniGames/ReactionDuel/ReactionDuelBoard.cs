using System.Collections.Generic;
using System.Globalization;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Party.AppCore;

namespace Party.ReactionDuel
{
    /// <summary>
    /// 早押し対決の画面を、実行時にコードで組み立てる(Canvas・観戦中の札・試合の見出し・中央の合図・参加人数分の列・操作のヒント)。
    /// 列は参加している人の分だけ作り、試合ごとに、出る人の列だけを画面の中央にそろえて横に並べる。出ない人は、画面の上に「観戦中」の札を出す。
    /// Canvas は Screen Space - Overlay で、共通HUD(カウントダウン・FINISH!)より奥に描く。
    /// 中央の表示は <see cref="ReactionDuelSignalPanel"/>、1列ぶんの表示は <see cref="ReactionDuelPlayerColumn"/> が担当する。
    /// </summary>
    public sealed class ReactionDuelBoard
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string CanvasObjectName = "ReactionDuelCanvas";
        // 共通HUD(MiniGameHUD)の Canvas は Sort Order 0。それより小さくして、カウントダウンや FINISH! を手前に出す。
        private const int CanvasSortingOrder = -1;
        private const string HintText = "「!」が出たら右ボタン!";
        private const string SpectatorFormat = "{0} 観戦中";
        private const string ColoredLabelFormat = "<color=#{0}>{1}</color>";
        private const float HeaderFontSize = 60f;
        private const float HintFontSize = 40f;
        private const float SpectatorFontSize = 34f;
        private const float SignalSubFontSize = 44f;
        private const float NameFontSize = 52f;
        private const float MarkFontSize = 80f;
        private const float StatusFontSize = 56f;
        // 自動で縮める文字の、いちばん小さい大きさ。
        private const float MinAutoFontSize = 24f;
        private const float ColumnSpacing = 40f;
        private const float SpectatorSpacing = 24f;
        private const float ColumnCenterY = -245f;
        private const float SpectatorCenterY = 478f;
        // 列の地の色は、プレイヤーカラーをこの割合だけ黒に寄せる(白い文字を読みやすくするため)。
        private const float ColumnDarken = 0.55f;
        private const float ColumnAlpha = 0.9f;
        private const float Half = 0.5f;

        private static readonly Vector2 CenterAnchor = new(0.5f, 0.5f);
        private static readonly Vector2 ReferenceResolution = new(1920f, 1080f);
        private static readonly Vector2 HeaderSize = new(1000f, 100f);
        private static readonly Vector2 HeaderPosition = new(0f, 372f);
        // 「「!」が出たら右ボタン!」(フォント40で約450)に、左右の余白を足した幅。
        private static readonly Vector2 HintSize = new(640f, 70f);
        private static readonly Vector2 HintPosition = new(0f, -470f);
        private static readonly Vector2 SpectatorSize = new(300f, 64f);
        private static readonly Vector2 SignalSize = new(860f, 330f);
        private static readonly Vector2 SignalPosition = new(0f, 120f);
        private static readonly Vector2 SignalMainSize = new(840f, 230f);
        private static readonly Vector2 SignalMainPosition = new(0f, 30f);
        private static readonly Vector2 SignalSubSize = new(840f, 70f);
        private static readonly Vector2 SignalSubPosition = new(0f, -118f);
        // 4人を横に並べても画面(1920)に収まる幅にする(420×4 + 40×3 = 1800)。
        private static readonly Vector2 ColumnSize = new(420f, 300f);
        private static readonly Vector2 NameBarSize = new(420f, 80f);
        private static readonly Vector2 NameBarPosition = new(0f, 110f);
        private static readonly Vector2 MarkSize = new(400f, 100f);
        private static readonly Vector2 MarkPosition = new(0f, 10f);
        private static readonly Vector2 StatusSize = new(400f, 80f);
        private static readonly Vector2 StatusPosition = new(0f, -95f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color TextColor = Color.white;
        private static readonly Color SubTextColor = new(0.85f, 0.85f, 0.85f, 1f);
        // 名前帯・観戦中の札はプレイヤーカラー(黄色もある)で塗るので、文字は暗い色にする。
        private static readonly Color OnPlayerColorTextColor = new(0.1f, 0.1f, 0.1f, 1f);

        private readonly PlayerColorPalette _palette;
        private readonly GameObject _header;
        private readonly TextMeshProUGUI _headerText;
        private readonly ReactionDuelSignalPanel _signal;
        private readonly ReactionDuelPlayerColumn[] _columns;
        private readonly RectTransform[] _spectatorTags;
        private readonly bool[] _isContestant;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>画面中央の表示(READY…・!・?・言葉)。</summary>
        public ReactionDuelSignalPanel Signal => _signal;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>画面を組み立てる。最初は操作のヒントだけを出し、見出し・中央の表示・列・観戦中の札は隠しておく。</summary>
        /// <param name="parent">Canvas を置く親(<see cref="ReactionDuelGame"/> のオブジェクト)。シーンと一緒に消える。</param>
        /// <param name="playerCount">参加人数。この数だけ列と観戦中の札を作る。</param>
        /// <param name="palette">列・札を塗るプレイヤーカラー。null なら白。</param>
        /// <param name="font">文字のフォント。null なら TextMesh Pro の既定のフォント。</param>
        public ReactionDuelBoard(Transform parent, int playerCount, PlayerColorPalette palette, TMP_FontAsset font)
        {
            _palette = palette;
            _isContestant = new bool[playerCount];

            RectTransform canvasRect = CreateCanvas(parent);

            Image headerPanel = CreatePanel("Header", canvasRect, HeaderSize, HeaderPosition, PanelColor);
            _headerText = CreateText("HeaderText", headerPanel.transform, font, HeaderFontSize, TextColor, HeaderSize, Vector2.zero);
            _header = headerPanel.gameObject;
            _header.SetActive(false);

            _signal = CreateSignalPanel(canvasRect, font);

            _columns = new ReactionDuelPlayerColumn[playerCount];
            _spectatorTags = new RectTransform[playerCount];
            for (int i = 0; i < playerCount; i++)
            {
                _columns[i] = CreateColumn(canvasRect, i, font);
                _spectatorTags[i] = CreateSpectatorTag(canvasRect, i, font);
            }

            Image hintPanel = CreatePanel("Hint", canvasRect, HintSize, HintPosition, PanelColor);
            TextMeshProUGUI hintText = CreateText("HintText", hintPanel.transform, font, HintFontSize, TextColor, HintSize, Vector2.zero);
            hintText.text = HintText;
        }

        /// <summary>指定したプレイヤーの列。参加している人(0〜人数-1)だけ。</summary>
        public ReactionDuelPlayerColumn GetColumn(int playerIndex)
        {
            return _columns[playerIndex];
        }

        /// <summary>
        /// 試合の見出しを出し、出る人の列を、渡した順に左から並べる(列は試合の始めの状態に戻す)。
        /// 出ない人の列は隠し、画面の上に「観戦中」の札を出す。
        /// </summary>
        /// <param name="title">見出し(「準決勝 第1試合」など)。</param>
        /// <param name="contestants">出る人のプレイヤー番号。左から並べる順。</param>
        public void ShowMatch(string title, IReadOnlyList<int> contestants)
        {
            _header.SetActive(true);
            _headerText.text = title;

            for (int i = 0; i < _isContestant.Length; i++)
            {
                _isContestant[i] = false;
            }

            float columnPitch = ColumnSize.x + ColumnSpacing;
            float firstColumnX = -columnPitch * (contestants.Count - 1) * Half;
            for (int i = 0; i < contestants.Count; i++)
            {
                int playerIndex = contestants[i];
                _isContestant[playerIndex] = true;

                ReactionDuelPlayerColumn column = _columns[playerIndex];
                column.ResetForMatch();
                column.Place(new Vector2(firstColumnX + columnPitch * i, ColumnCenterY));
            }

            int spectatorCount = _isContestant.Length - contestants.Count;
            float tagPitch = SpectatorSize.x + SpectatorSpacing;
            float tagX = -tagPitch * (spectatorCount - 1) * Half;
            for (int i = 0; i < _isContestant.Length; i++)
            {
                RectTransform tag = _spectatorTags[i];
                if (_isContestant[i])
                {
                    tag.gameObject.SetActive(false);
                    continue;
                }

                _columns[i].Hide();
                tag.anchoredPosition = new Vector2(tagX, SpectatorCenterY);
                tag.gameObject.SetActive(true);
                tagX += tagPitch;
            }
        }

        /// <summary><paramref name="activePlayers"/> に入っている人の列だけを普通に、それ以外の列を薄くする。</summary>
        public void DimAllExcept(IReadOnlyList<int> activePlayers)
        {
            for (int i = 0; i < _columns.Length; i++)
            {
                _columns[i].SetDimmed(!Contains(activePlayers, i));
            }
        }

        /// <summary>「P2」のような名前を、そのプレイヤーの色のリッチテキストにする(中央の言葉に使う)。</summary>
        public string FormatPlayer(int playerIndex)
        {
            string colorCode = ColorUtility.ToHtmlStringRGB(GetPlayerColor(playerIndex));
            return string.Format(CultureInfo.InvariantCulture, ColoredLabelFormat, colorCode, PlayerLabelHelper.For(playerIndex));
        }

        private Color GetPlayerColor(int playerIndex)
        {
            return _palette != null ? _palette.GetColor(playerIndex) : Color.white;
        }

        private static bool Contains(IReadOnlyList<int> values, int value)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] == value) return true;
            }

            return false;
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

        private static ReactionDuelSignalPanel CreateSignalPanel(Transform canvasRect, TMP_FontAsset font)
        {
            Image panel = CreatePanel("Signal", canvasRect, SignalSize, SignalPosition, PanelColor);

            // 大きさは ReactionDuelSignalPanel が表示ごとに決める(ここでは仮の値)。
            TextMeshProUGUI mainText = CreateText("MainText", panel.transform, font, SignalSubFontSize, TextColor, SignalMainSize, SignalMainPosition);
            TextMeshProUGUI subText = CreateText("SubText", panel.transform, font, SignalSubFontSize, SubTextColor, SignalSubSize, SignalSubPosition);

            return new ReactionDuelSignalPanel(panel, mainText, subText);
        }

        private ReactionDuelPlayerColumn CreateColumn(Transform canvasRect, int playerIndex, TMP_FontAsset font)
        {
            string playerLabel = PlayerLabelHelper.For(playerIndex);
            Color playerColor = GetPlayerColor(playerIndex);

            Color columnColor = Color.Lerp(playerColor, Color.black, ColumnDarken);
            columnColor.a = ColumnAlpha;
            Image panel = CreatePanel($"Column_{playerLabel}", canvasRect, ColumnSize, Vector2.zero, columnColor);
            CanvasGroup canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            Image nameBar = CreatePanel("NameBar", panel.transform, NameBarSize, NameBarPosition, playerColor);
            TextMeshProUGUI nameText = CreateText("NameText", nameBar.transform, font, NameFontSize, OnPlayerColorTextColor, NameBarSize, Vector2.zero);
            nameText.text = playerLabel;

            TextMeshProUGUI markText = CreateText("MarkText", panel.transform, font, MarkFontSize, TextColor, MarkSize, MarkPosition);
            TextMeshProUGUI statusText = CreateText("StatusText", panel.transform, font, StatusFontSize, TextColor, StatusSize, StatusPosition);

            return new ReactionDuelPlayerColumn(panel.rectTransform, canvasGroup, markText, statusText);
        }

        private RectTransform CreateSpectatorTag(Transform canvasRect, int playerIndex, TMP_FontAsset font)
        {
            string playerLabel = PlayerLabelHelper.For(playerIndex);
            Image tag = CreatePanel($"Spectator_{playerLabel}", canvasRect, SpectatorSize, Vector2.zero, GetPlayerColor(playerIndex));
            TextMeshProUGUI tagText = CreateText("SpectatorText", tag.transform, font, SpectatorFontSize, OnPlayerColorTextColor, SpectatorSize, Vector2.zero);
            tagText.text = string.Format(CultureInfo.InvariantCulture, SpectatorFormat, playerLabel);

            tag.gameObject.SetActive(false);
            return tag.rectTransform;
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

        /// <summary>
        /// 中央揃え・太字・折り返しなしのTextMeshProを作る。クリックは拾わない。
        /// 枠に収まらない長さの文字は、自動で縮める(<paramref name="fontSize"/> がいちばん大きい大きさ)。
        /// </summary>
        private static TextMeshProUGUI CreateText(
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
