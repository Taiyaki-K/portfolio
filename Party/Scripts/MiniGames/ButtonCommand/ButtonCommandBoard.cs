using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Party.AppCore;

namespace Party.ButtonCommand
{
    /// <summary>
    /// 指示ボタンの画面を、実行時にコードで組み立てる(Canvas・見出し・参加人数分の列)。
    /// 列は参加している人の分だけ作り、上から P1, P2… の順に、横長の帯で並べる。
    /// 残り5秒の大きな数字(共通HUDの FinalCountdownPanel)は画面の上のほう(y ≒ 307)に帯つきで出るので、列はそれより下に置いて、お題が隠れないようにする。
    /// Canvas は Screen Space - Overlay で、共通HUD(カウントダウン・FINISH!)より奥に描く。
    /// 1列ぶんの表示は <see cref="ButtonCommandLane"/> が担当する。
    /// </summary>
    public sealed class ButtonCommandBoard
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string CanvasObjectName = "ButtonCommandCanvas";
        // 共通HUD(MiniGameHUD)の Canvas は Sort Order 0。それより小さくして、カウントダウンや FINISH! を手前に出す。
        private const int CanvasSortingOrder = -1;
        private const string HeaderText = "左から順にボタンを押せ!";
        private const float HeaderFontSize = 64f;
        private const float LaneSpacing = 16f;
        // 列の並び全体の中心の高さ。4人なら、いちばん上の列の上端が y = 240(残り5秒の数字の帯より下)になる。
        private const float LaneBlockCenterY = -128f;
        private const float Half = 0.5f;

        private static readonly Vector2 ReferenceResolution = new(1920f, 1080f);
        private static readonly Vector2 HeaderSize = new(1100f, 100f);
        private static readonly Vector2 HeaderPosition = new(0f, 430f);
        private static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color TextColor = Color.white;

        private readonly ButtonCommandLane[] _lanes;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>画面を組み立てる。各列は、お題が空・クリア数0回の状態で作られる。</summary>
        /// <param name="parent">Canvas を置く親(<see cref="ButtonCommandGame"/> のオブジェクト)。シーンと一緒に消える。</param>
        /// <param name="playerCount">参加人数。この数だけ列を作る。</param>
        /// <param name="commandLength">1題のボタンの数。</param>
        /// <param name="palette">列を塗るプレイヤーカラー。null なら白。</param>
        /// <param name="font">文字のフォント。null なら TextMesh Pro の既定のフォント。</param>
        /// <param name="buttonSprite">お題のボタンの丸の画像。null なら四角になる。</param>
        public ButtonCommandBoard(
            Transform parent, int playerCount, int commandLength, PlayerColorPalette palette, TMP_FontAsset font, Sprite buttonSprite)
        {
            RectTransform canvasRect = CreateCanvas(parent);

            CreateLabel("Header", canvasRect, font, HeaderFontSize, HeaderSize, HeaderPosition, HeaderText);

            _lanes = new ButtonCommandLane[playerCount];
            float pitch = ButtonCommandLane.LaneSize.y + LaneSpacing;
            float firstY = LaneBlockCenterY + pitch * (playerCount - 1) * Half;
            for (int i = 0; i < playerCount; i++)
            {
                Vector2 position = new(0f, firstY - pitch * i);
                Color playerColor = palette != null ? palette.GetColor(i) : Color.white;
                _lanes[i] = new ButtonCommandLane(canvasRect, i, position, commandLength, playerColor, font, buttonSprite);
            }
        }

        /// <summary>指定したプレイヤーの列。参加している人(0〜人数-1)だけ。</summary>
        public ButtonCommandLane GetLane(int playerIndex)
        {
            return _lanes[playerIndex];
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

        /// <summary>半透明の黒い帯に、白い文字を1行のせる(見出しとルールのひとこと)。</summary>
        private static void CreateLabel(
            string objectName, Transform parent, TMP_FontAsset font, float fontSize, Vector2 size, Vector2 position, string text)
        {
            Image panel = ButtonCommandUiFactory.CreateImage(objectName, parent, null, PanelColor, size, position);
            TextMeshProUGUI label = ButtonCommandUiFactory.CreateText($"{objectName}Text", panel.transform, font, fontSize, TextColor, size, Vector2.zero);
            label.text = text;
        }
    }
}
